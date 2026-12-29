using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shiosai
{
    public sealed partial class OtemachiWalk
    {
        // The same projection is used for the six wall plates, stair
        // landings and pocket plan. Keep the Tōzai dip on its own B2 path.
        public static Vector2 OnPlan(Vector3 site,float floor)=>new(
            172+1.9f*site.x+30*Mathf.Clamp01(floor-1),
            307-.76f*site.z+51*Mathf.Clamp01(floor-2));

        public Vector2 PlanPosition=>OnPlan(Position,flight==null?Level:
            flight.Upper+1-Mathf.Clamp01(flight.Distance(Position)/OtemachiPlan.Run));

        // Rotate around the pin in paper coordinates before enlarging the
        // sheet. A screen-space pivot drifts away from the pin at the edges.
        public Matrix4x4 PlanHeading(Matrix4x4 sheet,Vector2 pin)=>
            sheet*Matrix4x4.TRS(pin,Quaternion.Euler(0,0,trip.Yaw+Bearing),Vector3.one)*
                Matrix4x4.Translate(-pin);

        // Follow the current shortest-path tree, never a second pathfinder.
        // Only the local passenger's own ticket is consulted.
        public void TracePlan(string code,int direction,List<Vector2> points)
        {
            points.Clear();
            if(GuideTo(code,direction) is "" or "0 m")return;
            points.Add(PlanPosition);
            for(var node=transferGuide.Start;node!=null;node=node.Next)
                points.Add(OnPlan(node.Site,node.Hall==0?node.Deck.Level:node.Hall));
        }
    }

    public sealed partial class Journey
    {
        Texture2D stationPlan;
        readonly List<Vector2> trail=new(256);
        bool ViewingPlan=>Page==Page.Ride && !hidden && !recording && !overlayActive &&
            InTokyo && Trip is {Riding:false,Hub:not null} &&
            (Application.isFocused || Application.isBatchMode) &&
            (Down(Key.N) || Gamepad.current?.dpad.down.isPressed==true);

        void PlanHint()
        {
            if(recording || Event.current.type!=EventType.Repaint)return;
            float y=height-(Trip.InPassage?72:122);
            Box(26,y,349,41,Charcoal,.87f,4);
            Center((Gamepad.current==null?"N":"N  /  D-pad ↓")+"    "+L("holdPlan"),34,y,333,41,17,Linen);
        }

        void StationPlan()
        {
            if(Event.current.type!=EventType.Repaint)return;
            Box(0,0,width,height,Charcoal,.49f);
            var old=GUI.matrix;
            GUIUtility.ScaleAroundPivot(new(1.18f,1.18f),new Vector2(width,height)*(.5f*scale));
            try { DrawStationPlan(); }
            finally { GUI.matrix=old; }
        }

        void DrawStationPlan()
        {
            stationPlan??=Resources.Load<Texture2D>("Showa/StationPlan");
            var hub=Trip.Hub;
            float x=width*.5f-500,y=height*.5f-304;
            Box(x+3,y+8,1002,610,0x090801,.45f,4);
            // Match the contrast of the printed plate in linear colour.
            UnityEngine.Graphics.DrawTexture(R(x,y,1000,550),stationPlan);
            Box(x,y+550,1000,58,Charcoal,.99f);
            var here=hub.PlanPosition;
            void Dot(Vector2 p,float radius,int ink)=>
                Box(x+p.x-radius,y+p.y-radius,2*radius,2*radius,ink,1,radius);
            var run=CurrentTicket;
            bool onward=TicketActive && run.Ticket.Second.Stops[run.Ticket.SecondHub].Name=="大手町";
            bool changing=onward && run.NeedsTransferWalk;
            if(changing)
            {
                hub.TracePlan(run.NextLine.Code,run.NextDirection,trail);
                // Equal spacing on paper even where the scale changes.
                float next=0;
                for(int i=1;i<trail.Count;i++)
                {
                    Vector2 a=trail[i-1],d=trail[i]-a;
                    float span=d.magnitude;
                    for(;next<span;next+=8)Dot(a+d*(next/span),2.4f,Charcoal);
                    next-=span;
                }
                if(trail.Count>1)
                {
                    var end=trail[^1];
                    // On the narrow side of an island the two symbols
                    // can coincide. Lead the number out past the pin.
                    if((here-end).sqrMagnitude<26*26)
                    {
                        float sign=end.x<here.x?-1:1;
                        for(int j=0;j<5;j++)Dot(end+new Vector2(j*5*sign,0),2,run.NextLine.Colour);
                        end.x+=32*sign;
                    }
                    Dot(end,13,Paper);
                    Dot(end,11,run.NextLine.Colour);
                    Center(OnwardTrack(run.Ticket).ToString(),x+end.x-10,y+end.y-11,20,22,15,Paper);
                }
            }
            Dot(here,11,Paper);
            Dot(here,8,Rust);
            Dot(here,3,Paper);
            var matrix=GUI.matrix;
            GUI.matrix=hub.PlanHeading(matrix,new Vector2(x+here.x,y+here.y)*scale);
            Center("▲",x+here.x-10,y+here.y-27,20,20,14,Rust);
            GUI.matrix=matrix;

            Write("●  "+L("planHere")+"    B"+hub.Level+"F",x+20,y+557,247,42,18,Linen,true);
            if(changing || onward && run.Phase==TransferPhase.BoardSecond && !run.WrongWay)
            {
                var line=run.NextLine;
                string track=TrackText(OnwardTrack(run.Ticket));
                string aim=Route(line)+"   →   "+Towards(line,run.Ticket.SecondHub,run.NextDirection);
                Box(x+280,y+564,6,30,line.Colour);
                Write(track+"     "+aim,x+301,y+557,416,42,18,Linen,true);
                string cue=changing?hub.GuideTo(line.Code,run.NextDirection):
                    MissingBoardingSignal || Connection==DepartureCue.WaitHere?L(HoldMessage):
                    L("ticketRide")+"  "+Call(line.Stops[run.NextIndex]);
                Right(cue,x+725,y+557,254,42,18,Brass);
            }
            else Right(L("tour")+"    "+walk.Count+" / 4",x+403,y+557,576,42,18,Brass);
        }
    }
}
