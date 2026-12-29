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
    }

    public sealed partial class Journey
    {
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
            if(!CompanionFresh(p))
            {
                Write(L("pairSignal"),x+15,y+37,290,32,16,Brass);
                return;
            }
            var departure=ReadConnection(out var status);
            float boardY=y+81;
            if(status!=null)
            {
                int colour=status is "pairReady" or "pairAboard" or "pairOnTrain"?Mint:
                    status is "pairWalking" or "pairRiding"?Linen:Brass;
                Box(x,boardY,321,37,Charcoal,.95f,5);
                Box(x,boardY+6,4,25,colour);
                Center(L(status),x+10,boardY,301,37,17,colour);
                boardY+=41;
            }
            if(departure!=DepartureCue.None)DepartureBoard(departure,x,boardY);
            string cue=departure==DepartureCue.None?PairCue(p):null;
            if(cue!=null)
            {
                Box(x,y+81,321,37,Charcoal,.95f,5);
                Center(cue,x+10,y+81,301,37,17,Brass);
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
            var bearing=new CompanionBearing(p.Display-MyFeet,View.transform.eulerAngles.y);
            string distance=bearing.Metres+" m";
            string level=bearing.Level>0?L("companionUp"):bearing.Level<0?L("companionDown"):null;
            Write(distance,x+49,y+36,87,33,19,ink,true);
            Right(level??location,x+130,y+37,175,33,15,Fog);
            // The wedge turns around the player's view, including behind them.
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(bearing.Degrees,new Vector2(x+25,y+52)*scale);
            Center("▲",x+10,y+36,30,30,20,ink);
            GUI.matrix=matrix;
            Vector3 point=View.WorldToViewportPoint(p.Display+Vector3.up*(p.Pose.seat>=0?1.55f:1.98f));
            if(point.z<.2f || point.x<.02f || point.x>.98f || point.y<.03f || point.y>.97f)return;
            float center=point.x*width,top=(1-point.y)*height;
            if(top<155 || top>height-130 || top<399 && center<548 || top<465 && center>width-449 ||
                NameOverTicket(center,top-35))return;
            float left=Mathf.Clamp(center-99,10,width-208);
            Box(left,top-35,198,32,Charcoal,.91f,5);
            Center(p.Info.name,left+9,top-35,180,32,16,Mint);
            Center("▼",center-11,top-9,22,24,18,Mint);
        }
    }
}
