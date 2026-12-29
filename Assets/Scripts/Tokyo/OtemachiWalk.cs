using UnityEngine;
using static Shiosai.OtemachiPlan;

namespace Shiosai
{
    // Keep the player in station coordinates through a transfer, including when
    // the rolling stock, longitudinal axis and origin change under the camera.
    public sealed partial class OtemachiWalk : ITransferWalk
    {
        readonly TokyoTrip trip;
        Deck deck;
        Flight flight;
        int hall;
        const float Margin=.235f;
        public bool OnPlatform => hall==0 && flight==null;
        public bool OnStairs => flight!=null || hall==2 && CrossingSteps(Position);
        public bool OnEscalator => flight!=null && flight.OnBelt(Position);
        internal void Carry(float seconds)
        {
            if(OnEscalator)Move(deck.Local(deck.Origin+flight.Forward*(seconds*.48f)));
        }
        public int Level => flight==null ? (hall==0?deck.Level:hall) :
            (flight.Distance(Position)>Run*.5f?flight.Upper:flight.Upper+1);
        public int Bearing => deck.Yaw;
        public Vector3 Position => Station(trip.Feet);
        Vector3 Station(Vector3 local) => deck.World(local.x-trip.Side*deck.Mid,local.z)+Vector3.up*local.y;
        internal Vector3 Track(Vector3 site) => deck.Local(site)+Vector3.right*(trip.Side*deck.Mid);

        internal OtemachiWalk(TokyoTrip trip)
        {
            this.trip=trip;
            deck=Find(trip.Line.Code,trip.Direction);
        }

        internal void Move(Vector3 delta)
        {
            var p=Position;
            int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.12f));
            Vector3 d=(deck.Right*delta.x+deck.Forward*delta.z)/steps;
            for(int i=0;i<steps;i++)
            {
                if(Mathf.Abs(d.x)>.000001f)Step(ref p,p+Vector3.right*d.x);
                if(Mathf.Abs(d.z)>.000001f)Step(ref p,p+Vector3.forward*d.z);
            }
            if(OnPlatform && !deck.Pair)
            {
                float across=deck.Local(p).x;
                if(across*trip.Direction>deck.Width*.5f-2.60f)trip.ChangeEdge();
            }
            trip.Feet=Track(p);
        }

        bool FloorClear(Vector3 p,float pad) => FloorClear(deck,hall,p,pad);

        static bool FloorClear(Deck deck,int hall,Vector3 p,float pad)
        {
            if(hall==0)
            {
                var a=deck.Local(p);
                return !deck.Blocked(a.x,a.z,pad);
            }
            return Clear(hall,p,pad) && InHall(hall,p+new Vector3(pad,0,pad))
                && InHall(hall,p+new Vector3(pad,0,-pad)) && InHall(hall,p+new Vector3(-pad,0,pad))
                && InHall(hall,p+new Vector3(-pad,0,-pad));
        }

        static bool InLane(Flight f,float x,float pad) =>
            Mathf.Abs(x)<=f.Width*.5f-pad-.095f && (!f.Shared || Mathf.Abs(x)>pad+.055f)
            && (!f.Escalator || Mathf.Abs(x-Flight.Divider)>pad+.092f);

        void Step(ref Vector3 p,Vector3 q)
        {
            if(flight!=null)
            {
                float d=flight.Distance(q);
                if(!InLane(flight,flight.Across(q),Margin))return;
                q.y=flight.Bottom.y+flight.Elevation(q);
                if(d>=Run || d<=0)
                {
                    hall=d>=Run?flight.Upper:flight.Shared?2:0;
                    flight=null;
                }
                p=q;
                return;
            }

            foreach(var f in Flights)
            {
                bool below=hall==0 ? f.Platform==deck : hall==2 && f.Shared;
                if(!below && hall!=f.Upper)continue;
                float a=f.Distance(p), b=f.Distance(q),x=Mathf.Abs(f.Across(q));
                if(x>f.Width*.5f+Margin+.08f || b<-.34f || b>Run+.34f)continue;
                bool entry=InLane(f,f.Across(q),Margin) && (below?a<=0:a>=Run);
                if(entry && b>0 && b<Run)
                {
                    if(!below && !f.Shared && deck!=f.Platform)
                    {
                        trip.Yaw+=deck.Yaw-f.Platform.Yaw;
                        deck=f.Platform;
                        trip.JoinPlatform(deck.Code,deck.Direction);
                    }
                    flight=f;
                    q.y=f.Bottom.y+f.Elevation(q);
                    p=q;
                    return;
                }
                if(entry && f.Shared){p=q;return;}
                if(!entry && (below?b>0:b<Run))return;
                if(!entry && (below?b>-.32f:b<Run+.32f) && !InLane(f,f.Across(q),Margin)
                   && x<f.Width*.5f+.06f && (below?b>a:b<a))return;
            }
            if(FloorClear(q,Margin))
            {
                if(hall!=0)q.y=HallHeight(hall,q);
                p=q;
            }
        }

        // Shorten the third person boom at an inside corner or a stair rail.
        internal Vector3 Camera(Vector3 eye)
        {
            // Trace from the head. Tracing from the feet pulls the lens
            // toward the floor when a pillar shortens the camera arm.
            var p=Position+Vector3.up*1.609f;
            var end=Station(eye);
            Vector3 result=trip.Feet+Vector3.up*1.609f;
            for(int i=1;i<=16;i++)
            {
                var q=Vector3.Lerp(p,end,i/16f);
                if(flight==null)
                {
                    if(!FloorClear(q,.13f))break;
                    if(hall==2)
                    {
                        float ceiling=Mathf.Abs(q.x-Crossing)<TunnelHalf+.2f?SoffitY:Ceiling;
                        q.y=Mathf.Clamp(q.y,HallHeight(2,q)+.19f,ceiling-.32f);
                    }
                    foreach(var f in Flights)
                        if((hall==0?f.Platform==deck:hall==f.Upper)&&f.Inside(q))return result;
                }
                else if(!InLane(flight,flight.Across(q),.12f))break;
                result=Track(q);
            }
            return result;
        }
    }
}
