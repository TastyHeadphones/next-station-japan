using UnityEngine;

namespace Shiosai
{
    public readonly struct CompanionBearing
    {
        public readonly float Degrees;
        public readonly int Metres,Level;
        public CompanionBearing(Vector3 delta,float cameraYaw)
        {
            Metres=Mathf.RoundToInt(delta.magnitude);
            Level=delta.y>2?1:delta.y< -2?-1:0;
            Degrees=delta.x*delta.x+delta.z*delta.z<.01f?0:
                Mathf.DeltaAngle(cameraYaw,Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg);
        }

        // Screen Y increases downwards. Give the tip a long, unambiguous
        // shaft even when a diagonal bearing puts one arm nearly horizontal.
        public void Arrow(Vector2 centre,out Vector2 tail,out Vector2 tip,out Vector2 left,out Vector2 right)
        {
            float angle=Degrees*Mathf.Deg2Rad;
            var forward=new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle));
            var wing=new Vector2(-forward.y,forward.x)*7.5f;
            tail=centre-12*forward;
            tip=centre+12*forward;
            left=tip-9*forward-wing;
            right=tip-9*forward+wing;
        }

        // The name is 198 px wide and starts 35 px above the head anchor.
        public static bool ClearsPanel(float centre,float top,float panelX,float panelBottom)=>
            centre+99+8<=panelX || top-35>=panelBottom+8;
    }

    public sealed partial class Journey
    {
        void BearingArrow(CompanionBearing bearing,Vector2 centre,int ink)
        {
            bearing.Arrow(centre,out var tail,out var tip,out var left,out var right);
            var saved=GUI.matrix;
            void Stroke(Vector2 end,float weight,int colour)
            {
                var d=end-tip;
                GUI.matrix=saved;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,tip*scale);
                float r=weight*.5f;
                Box(tip.x-r,tip.y-r,d.magnitude+weight,weight,colour,1,r);
            }
            void Layer(float weight,int colour)
            {
                Stroke(tail,weight,colour);
                Stroke(left,weight,colour);
                Stroke(right,weight,colour);
            }
            try
            {
                Layer(6.5f,0x071517);
                Layer(3.75f,ink);
            }
            finally { GUI.matrix=saved; }
        }

        // Compass uses the avatar's smoothed world position. There is no
        // heading between unrelated station or train coordinate systems.
        void CompanionHud()
        {
            if(Event.current.type!=EventType.Repaint || Page!=Page.Ride || hidden)return;
            var p=Partner;
            if(!CompanionAllowed(p))return;
            float x=width-349,y=InTokyo?132:148;
            bool paired=companion.State==CompanionState.Paired;
            int ink=paired?Mint:Brass;
            Box(x,y,321,77,Charcoal,.93f,6);
            Box(x,y+7,4,63,ink);
            CoatMark(p,x+15,y+14,19);
            bool shortcut=(!CompactHud || !InTokyo) && !HasInvitation && !Recovering;
            Write(p.Info.name,x+42,y+6,shortcut?185:264,34,18,Linen,true);
            if(shortcut)Right("P  /  R3",x+232,y+7,74,31,14,Fog);
            if(!paired)
            {
                Write(L(companion.State==CompanionState.Received?"companionAsked":"companionSent"),x+15,y+36,290,33,16,ink,true);
                Box(x,y+74,321*Mathf.Clamp01((float)(companionUntil-Time.unscaledTimeAsDouble)/30),3,ink);
                return;
            }
            if(CompanionSignalLost)
            {
                Write(L("pairSignal"),x+15,y+37,290,32,16,Brass);
                return;
            }
            var departure=ReadConnection(out var status);
            bool nearby=NearbySeat(out var seat);
            if(status is null or "pairAboard" or "pairOnTrain")
            {
                if(SittingTogether)status="pairSeated";
                else if(nearby)status="pairBench";
            }
            float boardY=y+81;
            if(status!=null)
            {
                int colour=status is "pairReady" or "pairAboard" or "pairOnTrain" or "pairBench" or "pairSeated" or "pairPhoto"?Mint:
                    status is "pairWalking" or "pairRiding"?Linen:Brass;
                Box(x,boardY,321,37,Charcoal,.95f,5);
                Box(x,boardY+6,4,25,colour);
                if((status=="pairPhoto" || status=="pairSeated" && inspect<=0) && !ReadingMap && !HasInvitation && !Recovering)
                {
                    // The viewfinder follows the actual camera, including
                    // the temporary return to first person while zoomed in.
                    bool framed=status=="pairPhoto" || BenchPortrait;
                    Center(L(status),x+7,boardY,207,37,16,colour);
                    float u=x+219,v=boardY+12;
                    Box(u,v,19,14,Mint,1,2);
                    Box(u+5,v-3,9,4,Mint,1,1);
                    Box(u+4,v+1,11,11,Charcoal,1,6);
                    Box(u+7,v+4,5,5,Mint,1,3);
                    Center(framed?"C / L3":"Tab / Y",u+19,boardY,78,37,15,Linen,true);
                }
                else Center(L(status),x+10,boardY,301,37,17,colour);
                boardY+=41;
            }
            float panelBottom=boardY-4;
            if(departure!=DepartureCue.None)
            {
                float drawn=DepartureBoard(departure,x,boardY);
                if(drawn>0)panelBottom=boardY+drawn;
            }
            string cue=departure==DepartureCue.None?PairCue(p):null;
            if(cue!=null && status==null)
            {
                Box(x,y+81,321,37,Charcoal,.95f,5);
                Center(cue,x+10,y+81,301,37,17,Brass);
                panelBottom=y+118;
            }
            // A hall inherits the last platform's route in the pose. Give
            // its station instead of naming a line the walker has left.
            string location=status=="pairWalking"?Call(CurrentTicket.Ticket.First.Stops[CurrentTicket.Ticket.FirstHub]):
                CompanionLocation(p);
            // A receding platform and train use different moving frames.
            // Once separated, use the service location instead of a bearing.
            if(!CompanionVisible || departure is DepartureCue.NextService or DepartureCue.Regroup or DepartureCue.FinishApart)
            {
                Write(location,x+15,y+37,290,32,16,ink,true);
                return;
            }
            if(nearby)SeatPointer(seat,x,panelBottom);
            var bearing=new CompanionBearing(p.Display-MyFeet,View.transform.eulerAngles.y);
            string distance=bearing.Metres+" m";
            string level=bearing.Level>0?L("companionUp"):bearing.Level<0?L("companionDown"):null;
            Write(distance,x+49,y+36,87,33,19,ink,true);
            Right(level??location,x+130,y+37,175,33,15,Fog);
            BearingArrow(bearing,new Vector2(x+25,y+52),ink);
            Vector3 point=View.WorldToViewportPoint(p.Display+Vector3.up*(p.Pose.seat>=0?1.55f:1.98f));
            if(point.z<.2f || point.x<.02f || point.x>.98f || point.y<.03f || point.y>.97f)return;
            float center=point.x*width,top=(1-point.y)*height;
            if(top<155 || top>height-130 || top<399 && center<548 ||
                !CompanionBearing.ClearsPanel(center,top,x,panelBottom) ||
                NameOverTicket(center,top-35))return;
            float left=Mathf.Clamp(center-99,10,width-208);
            Box(left,top-35,198,32,Charcoal,.91f,5);
            Center(p.Info.name,left+9,top-35,180,32,16,Mint);
            Center("▼",center-11,top-9,22,24,18,Mint);
        }
    }
}
