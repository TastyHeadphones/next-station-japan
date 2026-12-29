using System.Collections.Generic;
using UnityEngine;
using static Shiosai.OtemachiPlan;

namespace Shiosai
{
    public sealed partial class OtemachiWalk
    {
        // Separate nodes for the hall and deck above one another. Only a real
        // flight connects two levels. Waypoints follow the open lanes between
        // ticket boxes and the outside of the longer stair enclosures.
        sealed class GuidePoint
        {
            public Vector3 Site;
            public int Hall;
            public Deck Deck;
            public readonly List<GuidePoint> Neighbours=new();
            public float Cost=float.PositiveInfinity;
            public GuidePoint Next;

            public void Link(GuidePoint other)
            {
                Neighbours.Add(other);
                other.Neighbours.Add(this);
            }
        }

        sealed class TransferGuide
        {
            readonly List<GuidePoint> points=new();
            readonly Dictionary<Flight,(GuidePoint low,GuidePoint high)> stairs=new();
            Deck target;
            readonly GuidePoint counter,gate;
            int sign;
            GuidePoint Add(int floor,Vector3 p,Deck d=null)
            {
                if(floor>0)p.y=HallHeight(floor,p);
                var node=new GuidePoint{Site=p,Hall=floor,Deck=d};
                points.Add(node);
                return node;
            }
            GuidePoint Room(int level,float x,float z)=>Add(level,new Vector3(x,0,z));
            void Path(params GuidePoint[] path)
            {
                for(int i=1;i<path.Length;i++)
                {
                    var a=path[i-1];var b=path[i];var prev=a;
                    int steps=Mathf.CeilToInt(Vector3.Distance(a.Site,b.Site)/4);
                    for(int j=1;j<steps;j++)
                    {
                        var node=Add(a.Hall,Vector3.Lerp(a.Site,b.Site,(float)j/steps),a.Deck);
                        prev.Link(node);prev=node;
                    }
                    prev.Link(b);
                }
            }

            public TransferGuide()
            {
                foreach(var f in Flights)
                {
                    // 1.21 m gate centres. Use one gap, away from the escalator
                    // divider. The shared B1/B2 flight has two 2.8 m lanes.
                    Vector3 lane=f.Shared?Vector3.forward*1.4f:f.Platform.Code=="T"?
                        Vector3.forward*.605f:Vector3.right*(f.Platform.Code=="I"?-.605f:.605f);
                    var low=Add(f.Shared?2:0,f.Bottom+lane-f.Forward*1.3f,f.Platform);
                    var high=Add(f.Upper,f.Top+lane+f.Forward*.9f);
                    low.Link(high);
                    var outside=Add(f.Upper,f.Top+lane+f.Forward*3.7f);
                    high.Link(outside);
                    stairs[f]=(low,high);
                    exits[f]=outside;
                }
                // Keep a route past the end of every staircase on either side.
                foreach(var d in Decks)
                foreach(int side in new[]{-1,1})
                {
                    if(side==1 && d.Pair)Path(stairs[d.Stairs[0]].low,stairs[d.Stairs[1]].low);
                    float x=side*(d.Pair?(d.Direction==side?2.42f:1.90f):d.Width*.5f-1.18f);
                    GuidePoint At(float z)=>Add(0,d.World(x,z),d);
                    var previous=At(-d.Half+2);
                    foreach(var stair in d.Stairs)
                    {
                        var foot=stairs[stair].low;
                        var landing=At(d.Local(foot.Site).z);
                        Path(previous,landing);
                        Path(landing,foot);
                        previous=landing;
                    }
                    Path(previous,At(d.Half-2));
                }
                GuidePoint A(float x,float z)=>Room(1,x,z);
                GuidePoint B(float x,float z)=>Room(2,x,z);
                GuidePoint Exit(int platform,int stair)=>exits[Decks[platform].Stairs[stair]];

                // The two M bridges. The north bridge has no through passage.
                var bank=A(172,183);var north=A(.605f,96);var south=A(205.875f,183);
                Path(Exit(0,0),Exit(1,0));
                var centre=A(212,183);
                gate=Exit(0,1);
                counter=A(212,196.27f);
                Path(gate,A(219.335f,183),centre,south,bank,A(30,183),A(30,96),north);
                Path(centre,counter);
                Path(Exit(1,1),south);
                var corner=A(172,0);var hub=A(.605f,0);
                Path(bank,corner,hub);
                Path(corner,A(172,-2.6f),exits[Link]);
                var junction=A(.605f,-67);
                Path(hub,junction,A(-28.605f,-67),Exit(3,1));
                // Chiyoda's local Z points south. Stair 0 opens onto the
                // north passage at +91.9, stair 2 onto the south at -91.9.
                // Use the wider B1 landings to pass ticket boxes and rails.
                Path(Exit(2,2),A(3.33f,-91.9f),A(3.33f,-75),A(.605f,-75),junction);
                Path(hub,Exit(2,1),A(3.33f,6.1f),A(3.33f,23),A(.605f,23),
                    A(.605f,75),A(3.33f,75),A(3.33f,91.9f),Exit(2,0),north);
                Path(Exit(3,0),A(-24.67f,-213.9f),A(-24.67f,-197),A(-28.605f,-197),
                    A(-28.605f,-87),A(-24.67f,-87),A(-24.67f,-70.1f),Exit(3,1));
                // Follow the B2 underpass outside the central handrails.
                var west=B(201,.605f);
                Path(stairs[Link].low,B(201,-2.6f),west,Exit(4,0));
                Path(west,B(201,3.2f),B(346.9f,3.2f),Exit(4,1));
            }
            readonly Dictionary<Flight,GuidePoint> exits=new();

            // Reverse shortest-path distances are reused as the passenger walks.
            void Route(Deck destination,int direction)
            {
                if(target==destination && sign==direction)return;
                target=destination;sign=direction;
                var queue=new Queue<GuidePoint>();
                foreach(var p in points)
                {
                    p.Next=null;
                    p.Cost=float.PositiveInfinity;
                    if(target==null ? p==(sign==1?counter:gate) :
                       p.Deck==target && (target.Pair || target.Local(p.Site).x*sign<2.60f-target.Width*.5f))
                    {p.Cost=0;queue.Enqueue(p);}
                }
                while(queue.Count>0)
                {
                    var current=queue.Dequeue();
                    foreach(var neighbour in current.Neighbours)
                    {
                        float cost=current.Cost+Vector3.Distance(current.Site,neighbour.Site);
                        if(cost>=neighbour.Cost)continue;
                        neighbour.Cost=cost;
                        neighbour.Next=current;
                        queue.Enqueue(neighbour);
                    }
                }
            }

            public GuidePoint Start {get;private set;}

            public Vector3 Next(OtemachiWalk walk,Deck destination,int direction,out float distance)
            {
                Route(destination,direction);
                var position=walk.Position;
                if(walk.flight!=null)
                {
                    var f=walk.flight;
                    var ends=stairs[f];
                    float low=ends.low.Cost+Vector3.Distance(position,ends.low.Site);
                    float high=ends.high.Cost+Vector3.Distance(position,ends.high.Site);
                    Start=high<=low?ends.high:ends.low;
                    distance=Mathf.Min(low,high);
                    // Hold the current lane while using a divided flight.
                    return high<=low?f.Forward:-f.Forward;
                }
                var surface=new Surface(walk.deck,walk.hall);
                distance=float.PositiveInfinity;
                GuidePoint goal=null,nearest=null;
                float near=float.PositiveInfinity;
                foreach(var p in points)
                {
                    if(p.Hall!=walk.hall || p.Hall==0 && p.Deck!=walk.deck)continue;
                    Vector3 delta=p.Site-position;
                    float d=delta.sqrMagnitude;
                    if(d<near){near=d;nearest=p;}
                    if(d>100)continue;
                    float length=Mathf.Sqrt(d);
                    if(length+p.Cost>=distance)continue;
                    int samples=Mathf.CeilToInt(length/.23f);
                    bool clear=true;
                    for(int i=1;i<samples;i++)
                        if(!surface.ClearAt(position+delta*((float)i/samples),Margin))
                        {clear=false;break;}
                    if(!clear)continue;
                    distance=length+p.Cost;
                    goal=p;
                }
                if(goal==null){goal=nearest;distance=Mathf.Sqrt(near)+goal.Cost;}
                if(goal.Next!=null)
                {
                    // Between the approach node and the first riser the nearest
                    // node is behind us. Continue into the lane until Step()
                    // transfers the traveller onto the actual stair.
                    Vector3 delta=position-goal.Site;
                    Vector3 path=goal.Next.Site-goal.Site;
                    path.y=0;
                    float along=Vector3.Dot(delta,path.normalized);
                    if(delta.sqrMagnitude<.16f || goal.Hall!=goal.Next.Hall && along>0 &&
                        (delta-path.normalized*along).sqrMagnitude<.16f)goal=goal.Next;
                }
                Start=goal;
                return goal.Site-position;
            }
        }

        TransferGuide transferGuide;
        Vector3 guideOrigin,guideStep;
        Deck guideGoal;
        int guideDirection;
        float guideRemaining;
        const string Compass="↑↗→↘↓↙←↖";
        string guideLabel;
        int lastMetres=-1,lastArrow=-1;
        public string GuideTo(string code,int direction)
        {
            if(trip.Riding || (direction!=1 && direction!=-1) || code is not ("M" or "C" or "I" or "T"))return "";
            var target=Find(code,direction);
            if(OnPlatform && target==deck && trip.Direction==direction)return "0 m";
            return Guide(target,direction);
        }

        // Aim at the public side of the barrier first, then into the lane.
        public string GuideWindow(bool returning)
        {
            if(trip.Riding)return "";
            if(returning && hall==1 && Mathf.Abs(Position.x-TokyoGate.x-.605f)<.38f &&
                Position.z>TokyoGate.z-1.42f && Position.z<TokyoGate.z)
                return GuideTo("M",1);
            return Guide(null,returning?-1:1);
        }

        string Guide(Deck target,int direction)
        {
            transferGuide??=new TransferGuide();
            if(guideGoal!=target || guideDirection!=direction || (Position-guideOrigin).sqrMagnitude>.0064f)
            {
                guideStep=transferGuide.Next(this,target,direction,out guideRemaining);
                guideOrigin=Position;
                guideGoal=target;
                guideDirection=direction;
            }
            float yaw=Mathf.Atan2(guideStep.x,guideStep.z)*Mathf.Rad2Deg-trip.Yaw-Bearing;
            int arrow=Mathf.RoundToInt(yaw/45f)&7,metres=Mathf.Max(1,Mathf.RoundToInt(guideRemaining));
            if(arrow!=lastArrow || metres!=lastMetres)
            {
                guideLabel=Compass[arrow]+"   "+metres+" m";
                lastArrow=arrow;lastMetres=metres;
            }
            return guideLabel;
        }
    }
}
