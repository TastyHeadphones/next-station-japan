using System.Collections.Generic;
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
                if(Flight==null && Hall==0)
                {
                    float x=Deck.Local(site).x;
                    if(Mathf.Abs(x)>Deck.Width*.5f-.40f ||
                       !Deck.Pair && x*direction>Deck.Width*.5f-2.60f)return false;
                }
                int steps=Mathf.Max(10,Mathf.CeilToInt(delta.magnitude/.1f));
                for(int i=1;i<=steps;i++)
                    if(!ClearAt(origin+delta*((float)i/steps),Margin))return false;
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

        // The first 144 codes belong to train vestibules. On foot the
        // same byte names one exact offset from a verified station pose.
        const int FirstWalker=145,Spokes=16,Rings=6;

        static bool Free(TokyoNetwork network,IReadOnlyList<Pose> nearby,Vector3 site)
        {
            if(nearby==null)return true;
            for(int i=0;i<nearby.Count;i++)
            {
                var p=nearby[i];
                if(p.riding || !TokyoPresence.Hub(network,p))continue;
                var d=site-p.feet;
                // Keep shoulders apart on the same stairs, but ignore
                // people on a different floor at the same map coordinates.
                if(Mathf.Abs(d.y)<1.9f && d.x*d.x+d.z*d.z<.60f*.60f)return false;
            }
            return true;
        }

        static byte Choose(TokyoNetwork network,Pose anchor,Surface surface,
            IReadOnlyList<Pose> nearby,byte assigned,out Vector3 site,Flight exit=null)
        {
            site=default;
            int start=assigned==0?0:assigned-FirstWalker;
            if(start<0 || start>=Spokes*Rings)return 0;
            int end=assigned==0?Spokes*Rings:start+1;
            // Prefer following the other passenger. At stairs, stay in the
            // same lane and move along the run rather than across its rails.
            Vector3 behind=Quaternion.Euler(0,anchor.yaw%360f,0)*Vector3.back;
            if(surface.Flight!=null)
            {
                Vector3 axis=surface.Flight.Forward;
                behind=Vector3.Dot(behind,axis)<0?-axis:axis;
            }
            for(int index=start;index<end;index++)
            {
                int i=index%Spokes,range=index/Spokes;
                int spoke=(i%2==0?-1:1)*((i+1)/2);
                float distance=range==0?1.02f:range==1?.68f:1.02f+.66f*(range-1);
                Vector3 delta=Quaternion.Euler(0,spoke*22.5f,0)*behind*distance;
                if(!surface.Beside(anchor.feet,delta,anchor.direction,out site))continue;
                if(exit!=null)
                {
                    // Leave the last tread clear. Upstairs, stop before the
                    // gates even when a candidate lines up with a gap.
                    bool upper=surface.Hall==exit.Upper;
                    float beyond=upper?exit.Distance(site)-Run:-exit.Distance(site);
                    if(beyond<.65f || upper && !exit.Shared && beyond>1.95f)continue;
                    if(upper && exit.Escalator && exit.Across(site)>Flight.Divider-.3f &&
                        beyond<1.3f)continue;
                }
                if(Free(network,nearby,site))return (byte)(FirstWalker+index);
            }
            return 0;
        }

        internal static byte WalkingSpot(TokyoNetwork network,Pose anchor,IReadOnlyList<Pose> nearby,
            byte assigned,out Vector3 site)
        {
            site=default;
            return Locate(network,anchor,out var surface)?Choose(network,anchor,surface,nearby,assigned,out site):(byte)0;
        }

        // A narrow flight can run out of room before the lobby fills. Move
        // only the meeting reference to its connected landing. The guest
        // still receives a normal protocol-19 point and one checked offset.
        internal static byte LandingSpot(TokyoNetwork network,Pose anchor,IReadOnlyList<Pose> nearby,
            out Pose meeting,out Vector3 site)
        {
            meeting=anchor;
            site=default;
            if(!Locate(network,anchor,out var surface) || surface.Flight==null)return 0;
            var f=surface.Flight;
            float across=f.Across(anchor.feet);
            if(!InLane(f,across,Margin))return 0;
            bool upper=f.OnBelt(anchor.feet) || f.Distance(anchor.feet)>Run*.5f;
            var floor=new Surface(surface.Deck,upper?f.Upper:f.Shared?2:0);
            var end=(upper?f.Top:f.Bottom)+f.Right*across;
            var outward=upper?f.Forward:-f.Forward;
            // Follow the fixed lane straight out, without crossing a divider.
            Pose landing=anchor;
            for(int i=1;i<=8;i++)
            {
                landing.feet=end+outward*(.1f*i);
                landing.feet.y=floor.Height(landing.feet);
                if(!floor.ClearAt(landing.feet,Margin))return 0;
            }
            // Looking only along the lane can exhaust all 96 offsets while
            // most of the landing to one side is still empty. Try the lane
            // first, then step across the clear floor towards the centre
            // and outwards. Trace each path from the original landing so
            // an intervening wall or gate cannot be skipped.
            for(int i=0;i<=4;i++)
            {
                Pose reference=landing;
                if(i!=0)
                {
                    int step=(i+1)/2*(i%2==0?1:-1);
                    var delta=f.Right*(step*1.8f*Mathf.Sign(across));
                    if(!floor.Beside(landing.feet,delta,anchor.direction,out reference.feet))continue;
                }
                if(!Locate(network,reference,out var found) || found.Flight!=null || found.Hall!=floor.Hall)continue;
                byte slot=Choose(network,reference,floor,nearby,0,out site,f);
                if(slot==0)continue;
                meeting=reference;
                return slot;
            }
            return 0;
        }

        public static bool TryMeet(TokyoTrip target,Pose anchor,IReadOnlyList<Pose> nearby=null,byte assigned=0)
        {
            if(target?.Hub==null || target.Riding || target.Seated ||
               !Locate(target.Line.Network,anchor,out var surface))return false;
            if(Choose(target.Line.Network,anchor,surface,nearby,assigned,out var site)==0)
            {
                // Never reinterpret an invalid assignment. Only a manual
                // roster meeting has nearby positions and no host allocation.
                if(assigned!=0 || nearby==null ||
                   LandingSpot(target.Line.Network,anchor,nearby,out var landing,out site)==0 ||
                   !Locate(target.Line.Network,landing,out surface))return false;
            }
            // Commit only after the complete restoration has passed. A
            // failed meet leaves the current view and timetable untouched.
            var hub=target.Hub;
            if(hub.deck!=surface.Deck || target.Direction!=anchor.direction)
                target.JoinPlatform(surface.Deck.Code,anchor.direction);
            hub.deck=surface.Deck;
            hub.hall=surface.Hall;
            hub.flight=surface.Flight;
            target.Feet=hub.Track(site);
            target.Yaw=Mathf.DeltaAngle(hub.Bearing,anchor.yaw%360f);
            target.Pitch=2;
            return true;
        }
    }
}
