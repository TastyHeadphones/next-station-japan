using System.Collections.Generic;
using UnityEngine;

namespace Shiosai
{
    // One station coordinate system for the meshes, the walking surfaces and
    // the train reference frames. X runs east along the Tōzai corridor, Z north.
    // See Docs/Otemachi.md for the dated evidence and estimated dimensions.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class OtemachiPlan
    {
        public const float Rise=5.28f, Run=11.2f, Span=5.12f, Ceiling=3.12f;
        public static float Floor(int level) => (2-level)*Rise;

        // The east-west B2 passage ducks below the Marunouchi running tunnels.
        // Keep both flights on B2. Walk the nosings' centre line continuously.
        public const float Crossing=254, Landing=5.6f, StepLength=.32f, StepRise=.16f;
        public const int Risers=6;
        public const float Drop=Risers*StepRise, Shoulder=Landing+Risers*StepLength;
        public const float RailEnd=.36f, SideRail=3.91f, TunnelHalf=5, SoffitY=1.84f;

        public static float HallHeight(int level,Vector3 site)
        {
            if(level!=2)return Floor(level);
            float depth=Shoulder-Mathf.Abs(site.x-Crossing);
            return Floor(level)-Mathf.Clamp(depth*StepRise/StepLength,0,Drop);
        }

        public static bool CrossingSteps(Vector3 site)
        {
            float d=Mathf.Abs(site.x-Crossing);
            return d>Landing && d<Shoulder;
        }

        public sealed class Deck
        {
            public readonly string Code;
            public readonly Vector3 Origin,Forward,Right;
            public readonly int Yaw,Direction,Level;
            public readonly float Half,Width,PostX;
            public float Mid => Width*.5f+1.62f;
            public bool Pair => Code=="M";
            public float Height => Pair?4.8f:Code=="I"?3.24f:3.42f;
            public readonly List<Flight> Stairs=new();
            public readonly List<float> Posts=new();
            public readonly List<float> Benches=new();

            public Deck(string code,int direction,float x,float z,int yaw,float width,float half,
                        float postX,params int[] stairs)
            {
                Code=code;Direction=direction;Yaw=yaw;Half=half;Width=width;PostX=postX;
                Level=code=="T"?3:2;
                Origin=new(x,Floor(Level),z);
                Forward=yaw==180?Vector3.back:yaw==90?Vector3.right:Vector3.forward;
                Right=Vector3.Cross(Vector3.up,Forward);
                foreach(int start in stairs)
                {
                    // The centre Chiyoda flight rises towards the south.
                    int sign=start==-21?1:(int)Mathf.Sign(start);
                    Stairs.Add(new(this,World(0,start),Forward*sign,Pair?2.94f:start==-21?5.12f:3.72f));
                }
                for(int i=-(int)(half/5.4f);i<=half/5.4f;i++)
                {
                    float p=i*5.4f;
                    if(Mathf.Abs(p)>half-2 || Stairs.Exists(s=>s.Distance(World(0,p)) is >-2 and <13))continue;
                    Posts.Add(p);
                    if((i+2)%5==0 && Mathf.Abs(p)<half-5 &&
                       !Stairs.Exists(s=>s.Distance(World(0,p+2.7f)) is >-2 and <14))Benches.Add(p+2.7f);
                }
            }

            public Vector3 World(float x,float z) => Origin+Right*x+Forward*z;
            public Vector3 Local(Vector3 p) => new(Vector3.Dot(p-Origin,Right),p.y-Origin.y,Vector3.Dot(p-Origin,Forward));
            public float BenchX => Pair?-Direction*(Width*.5f-.51f):0;
            public bool Blocked(float x,float z,float pad)
            {
                if(Mathf.Abs(x)>Width*.5f-pad || Mathf.Abs(z)>Half-.42f-pad)return true;
                if(Mathf.Abs(x-PostX)<.37f+pad)
                    foreach(float post in Posts)
                        if((post-z)*(post-z)+(x-PostX)*(x-PostX)<Mathf.Pow(.37f+pad,2))return true;
                if(Mathf.Abs(x-BenchX)<.38f+pad)
                    foreach(float bench in Benches)if(Mathf.Abs(z-bench)<1.56f+pad)return true;
                return false;
            }
        }

        public sealed class Flight
        {
            public readonly Deck Platform;
            public readonly Vector3 Bottom,Forward,Right;
            public readonly float Width;
            public Vector3 Top => Bottom+Forward*Run+Vector3.up*Rise;
            public int Upper => (Platform?.Level??2)-1;
            public bool Shared => Platform==null;
            public bool Escalator => Platform?.Code=="C" && Bottom.z==21;
            public const float Divider=1.04f;
            public bool OnBelt(Vector3 p) => Escalator && Across(p)>Divider;
            public float Elevation(Vector3 p)
            {
                float d=Distance(p);
                return OnBelt(p)?Rise*Mathf.Clamp01(d/Run):Height(d);
            }
            public float Distance(Vector3 p) => Vector3.Dot(p-Bottom,Forward);
            public float Across(Vector3 p) => Vector3.Dot(p-Bottom,Right);
            public static float Height(float d) => Rise*.5f*(Mathf.Clamp01(d/Span)+Mathf.Clamp01((d-Run+Span)/Span));
            public Flight(Deck platform,Vector3 origin,Vector3 forward,float width)
            {
                Platform=platform;Bottom=origin;Forward=forward;Width=width;
                Right=Vector3.Cross(Vector3.up,forward);
            }
            public bool Inside(Vector3 p) => Distance(p)>0 && Distance(p)<Run && Mathf.Abs(Across(p))<Width*.5f;
        }

        // Mita island, 建設の機械化 (Dec 1972), p. 47 table 1.
        // The same width locates the trains in TokyoLayout.
        public const float MitaWidth=9f, MitaLength=165f;

        // Marunouchi has two facing platforms. The other three lines have islands.
        static Deck Marunouchi(int s) => new("M",s,212+s*(1.96f+1.62f+3.15f),238,180,6.3f,58,s*1.49f,-36,36);
        public static readonly Deck[] Decks={
            Marunouchi(1),Marunouchi(-1),
            new("C",1,0,0,180,9.34f,105,0,-77,-21,77),
            new("I",1,-28,-142,0,MitaWidth,MitaLength*.5f,0,-57,57),
            new("T",1,256,0,90,10.4f,105,0,-36,76)
        };
        public static Deck Find(string code,int sign) => code switch {
            "M"=>Decks[sign>0?0:1], "C"=>Decks[2],"I"=>Decks[3],"T"=>Decks[4],
            _=>throw new System.ArgumentOutOfRangeException(nameof(code))
        };
        public static readonly Vector3 TokyoGate=Decks[0].Stairs[1].Top+Decks[0].Stairs[1].Forward*2.73f;
        public static readonly Flight Link=new(null,new(196.2f,0,-4),Vector3.left,5.6f);
        public static readonly List<Flight> Flights=new(){Link};
        public static readonly List<Rect>[] Halls={null,new(),new()};
        public static readonly List<Vector3> Gates=new();
        public static readonly Vector3[] HallColumns={
            new(201.5f,Rise,179),new(212,Rise,179),new(222.5f,Rise,179),
            new(201.5f,Rise,193),new(209.35f,Rise,193),new(214.65f,Rise,193),new(222.5f,Rise,193),
            new(201.5f,Rise,287),new(212,Rise,287),new(222.5f,Rise,287),
            new(170,Rise,-5.9f),new(182,Rise,1.29f)
        };

        static OtemachiPlan()
        {
            void Hall(float x0,float x1,float z0,float z1,int level=1)
                => Halls[level].Add(Rect.MinMaxRect(x0,z0,x1,z1));
            Hall(-2.8f,2.8f,-104,105);
            Hall(-30.8f,-25.2f,-227,-61);
            Hall(-28,0,-69.8f,-64.2f);
            // Ōtemachi Building passage, Marunouchi ticket halls and former bank link.
            Hall(0,32.5f,93.5f,98.5f);
            Hall(27.5f,32.5f,96,185.5f);
            Hall(30,212,180.5f,185.5f);
            Hall(199,225,176,207);
            Hall(199,225,269,300);
            Hall(169.2f,174.8f,0,183);
            // 8.2 m promenade and the offset, divided flight in the 1977 survey.
            Hall(0,173,-4.1f,4.1f);
            Hall(168,185,-8,4.1f);
            Hall(196.2f,207,-8,4.1f,2);
            Hall(205,361,-4.1f,4.1f,2);
            foreach(var deck in Decks)
            foreach(var stair in deck.Stairs)
            {
                Flights.Add(stair);
                Vector3 a=stair.Bottom,b=stair.Top;
                Hall(Mathf.Min(a.x,b.x)-4.15f,Mathf.Max(a.x,b.x)+4.15f,
                     Mathf.Min(a.z,b.z)-4.15f,Mathf.Max(a.z,b.z)+4.15f,stair.Upper);
                for(int i=-2;i<=2;i++)Gates.Add(b+stair.Forward*2.73f+stair.Right*(i*1.21f));
            }
        }

        public static bool InHall(int level,Vector3 p)
        {
            foreach(Rect room in Halls[level])if(room.Contains(new Vector2(p.x,p.z)))return true;
            return false;
        }

        public static bool Clear(int level,Vector3 p,float margin)
        {
            if(level==2)
            {
                float d=Mathf.Abs(p.x-Crossing);
                if(d<Shoulder+RailEnd+margin)
                {
                    float z=Mathf.Abs(p.z);
                    if(z>SideRail-margin-.05f)return false;
                    if(d>Landing-RailEnd-margin && z<margin+.06f)return false;
                }
            }
            if(level==1)
            {
                foreach(var post in HallColumns)
                    if(Mathf.Abs(post.x-p.x)<.373f+margin && Mathf.Abs(post.z-p.z)<.373f+margin)return false;
                if(p.x>208.45f-margin && p.x<215.55f+margin && p.z>197.3f-margin && p.z<207+margin)return false;
            }
            foreach(var gate in Gates)
            {
                if(Mathf.Abs(gate.y-Floor(level))>1)continue;
                bool east=gate.y==0;
                if(Mathf.Abs(gate.x-p.x)<margin+(east?.5f:gate==TokyoGate?.275f:.16f) &&
                   Mathf.Abs(gate.z-p.z)<margin+(east?.16f:.5f))return false;
            }
            return true;
        }
    }
}
