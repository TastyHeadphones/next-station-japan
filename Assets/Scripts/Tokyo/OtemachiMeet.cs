using UnityEngine;
using static Shiosai.OtemachiPlan;

namespace Shiosai
{
    public sealed partial class OtemachiWalk
    {
        // A wire pose contains station coordinates. The same X and Z can refer
        // to a platform, the hall above it, or a stair connecting the two.
        readonly struct Surface
        {
            public readonly Deck Deck;
            public readonly int Hall;
            public readonly Flight Flight;

            public Surface(Deck deck,int hall,Flight flight=null)
            {
                Deck=deck;
                Hall=hall;
                Flight=flight;
            }

            public float Height(Vector3 p) => Flight!=null ? Flight.Bottom.y+Flight.Elevation(p)
                : Hall==0 ? Deck.Origin.y : HallHeight(Hall,p);

            public bool ClearAt(Vector3 p,float pad)
            {
                if(Flight!=null)return Flight.Inside(p) && InLane(Flight,Flight.Across(p),pad);
                // The B1/B2 rooms end flush with the divided flight. A walker
                // can have one foot over this opening while on the landing.
                bool mouth=false;
                foreach(var f in Flights)
                {
                    bool lower=Hall==0?f.Platform==Deck:Hall==2 && f.Shared;
                    if(!lower && Hall!=f.Upper)continue;
                    float d=f.Distance(p),across=f.Across(p);
                    if(d<-.34f || d>Run+.34f || Mathf.Abs(across)>f.Width*.5f+pad+.08f)continue;
                    if(lower?d>0:d<Run)return false;
                    if(f.Shared && InLane(f,across,pad))mouth=true;
                }
                return mouth || FloorClear(Deck,Hall,p,pad);
            }

            public bool Accepts(Vector3 p) =>
                Mathf.Abs(p.y-Height(p))<.015f && ClearAt(p,Margin-.002f);

            // Follow a short continuous path on the same surface. Checking
            // only the destination could put a guest across a rail or gate.
            public bool Beside(Vector3 origin,Vector3 delta,int direction,out Vector3 site)
            {
                site=origin+delta;
                if(Flight!=null && (Flight.Distance(origin)>Run*.5f)!=(Flight.Distance(site)>Run*.5f))
                    return false;
                if(Flight==null && Hall==0 && !Deck.Pair &&
                   Deck.Local(site).x*direction>Deck.Width*.5f-2.60f)return false;
                for(int i=1;i<=10;i++)
                    if(!ClearAt(origin+delta*(i*.1f),Margin))return false;
                site.y=Height(site);
                return true;
            }
        }

        static bool Locate(TokyoNetwork network,Pose anchor,out Surface found)
        {
            found=default;
            if(network==null || anchor.riding || anchor.seat!=-1 || anchor.coat>=6 ||
               !double.IsFinite(anchor.arrival) || !float.IsFinite(anchor.feet.sqrMagnitude) ||
               !float.IsFinite(anchor.yaw) || Mathf.Abs(anchor.yaw)>1000000 ||
               (anchor.direction!=1 && anchor.direction!=-1) || !TokyoPresence.Hub(network,anchor))return false;
            var line=TokyoPresence.Line(network,anchor);
            if(line.Neighbour(anchor.stop,anchor.direction)<0)return false;
            Deck deck=Find(line.Code,anchor.direction);
            Vector3 p=anchor.feet;
            foreach(var f in Flights)
            {
                if(!f.Shared && f.Platform!=deck || !f.Inside(p))continue;
                found=new Surface(deck,0,f);
                if(found.Accepts(p))return true;
            }
            // A transfer hall is shared by all four lines. A platform and its
            // staircase are tied to their physical deck (and side on the M).
            found=new Surface(deck,0);
            if(found.Accepts(p))return true;
            for(int level=1;level<=2;level++)
            {
                found=new Surface(deck,level);
                if(found.Accepts(p))return true;
            }
            return false;
        }

        internal static bool AtPlatform(TokyoNetwork network,Pose anchor)=>
            Locate(network,anchor,out var floor) && floor.Hall==0 && floor.Flight==null;

        public static bool ValidWalker(TokyoNetwork network,Pose anchor)=>Locate(network,anchor,out _);

        public static bool TryMeet(TokyoTrip target,Pose anchor)
        {
            if(target?.Hub==null || target.Riding || target.Seated ||
               !Locate(target.Line.Network,anchor,out var surface))return false;
            float compass=anchor.yaw%360f;
            // Prefer following the other passenger. At stairs, stay in the
            // same lane and move along the run rather than across its rails.
            Vector3 behind=Quaternion.Euler(0,compass,0)*Vector3.back;
            if(surface.Flight!=null)
            {
                Vector3 axis=surface.Flight.Forward;
                behind=Vector3.Dot(behind,axis)<0?-axis:axis;
            }
            for(int range=0;range<2;range++)
            for(int i=0;i<16;i++)
            {
                int spoke=(i%2==0?-1:1)*((i+1)/2);
                Vector3 delta=Quaternion.Euler(0,spoke*22.5f,0)*behind*(range==0?1.02f:.68f);
                if(!surface.Beside(anchor.feet,delta,anchor.direction,out Vector3 site))continue;
                // Commit only after the complete restoration has passed. A
                // failed meet leaves the current view and timetable untouched.
                var hub=target.Hub;
                if(hub.deck!=surface.Deck || target.Direction!=anchor.direction)
                    target.JoinPlatform(surface.Deck.Code,anchor.direction);
                hub.deck=surface.Deck;
                hub.hall=surface.Hall;
                hub.flight=surface.Flight;
                target.Feet=hub.Track(site);
                target.Yaw=Mathf.DeltaAngle(hub.Bearing,compass);
                target.Pitch=2;
                return true;
            }
            return false;
        }
    }
}
