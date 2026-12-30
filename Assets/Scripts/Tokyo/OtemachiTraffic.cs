using System;
using System.Collections.Generic;
using UnityEngine;
using static Shiosai.OtemachiPlan;

namespace Shiosai
{
    // Station-space circuits. All timings are absolute so the same second gives
    // the same position on each client, even after joining a moving group.
    public sealed partial class OtemachiTraffic
    {
        public enum Surface { Floor, Steps, Belt }

        public readonly struct Walker
        {
            public readonly Vector3 Site;
            public readonly Surface Ground;
            public readonly float Yaw,Speed,Along,Riser,Span;
            public readonly float CadenceSpeed,Look,Pivot,BoardStep;
            public readonly bool Alighting;
            internal Walker(Vector3 site,float yaw,float speed,float along,float riser,Surface ground,
                            float cadenceSpeed=0,float look=0,float pivot=0,float boardStep=0,float span=0,bool alighting=false)
            {
                Site=site;Yaw=yaw;Speed=speed;Along=along;Riser=riser;Ground=ground;Span=span;
                CadenceSpeed=cadenceSpeed;Look=look;Pivot=pivot;BoardStep=boardStep;Alighting=alighting;
            }
        }

        readonly struct Leg
        {
            public readonly Vector3 Start,End;
            public readonly float Yaw,Speed,Length,Riser,DistanceBefore;
            public readonly double Begin,Until;
            public readonly Surface Ground;
            public Leg(Vector3 start,Vector3 end,float speed,double begin,Surface ground,float distanceBefore)
            {
                Start=start;End=end;Speed=speed;Begin=begin;Ground=ground;
                DistanceBefore=distanceBefore;
                Vector3 dir=end-start;
                dir.y=0;
                Length=dir.magnitude;
                Yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
                Until=begin+Length/speed;
                Riser=ground==Surface.Steps?(end.y-start.y)*StepLength/Length:0;
            }
        }

        sealed class Circuit
        {
            readonly List<Leg> legs=new();
            readonly float pace;
            readonly Vector3 start;
            Vector3 cursor;
            public double Period=>legs[^1].Until;
            public Circuit(float speed,Vector3 origin){start=origin;cursor=origin;pace=speed;}
            public void To(Vector3 target,Surface surface=Surface.Floor)
            {
                if((cursor-target).sqrMagnitude<.00001f)return;
                float speed=surface switch {Surface.Steps=>.68f,Surface.Belt=>.48f,_=>pace};
                float before=legs.Count==0?0:legs[^1].DistanceBefore+legs[^1].Length;
                legs.Add(new Leg(cursor,target,speed,legs.Count==0?0:Period,surface,before));
                cursor=target;
            }
            public void Hall(float x,float z,int level=1)=>To(new(x,Floor(level),z));
            public void Close()=>To(start);
            public Circuit Return()
            {
                Close();
                var back=new Circuit(pace,start);
                for(int i=legs.Count-1;i>=0;i--)back.To(legs[i].Start,legs[i].Ground);
                return back;
            }

            // A lane continues straight through the gap between ticket boxes.
            public void Stair(Flight f,Vector3 lane,bool up)
            {
                var a=f.Bottom+lane;
                var b=f.Top+lane;
                var axis=f.Forward;
                float apron=f.Platform?.Code=="T"?1.15f:1.35f;
                bool belt=f.OnBelt(a);
                if(belt && !up)throw new InvalidOperationException("Downward escalator route");
                To(up?a-axis*apron:b+axis*3.74f);
                To(up?a:b);
                if(belt)To(b,Surface.Belt);
                else
                {
                    var low=a+axis*Span+Vector3.up*(Rise*.5f);
                    var high=b-axis*Span-Vector3.up*(Rise*.5f);
                    To(up?low:high,Surface.Steps);
                    To(up?high:low);
                    To(up?b:a,Surface.Steps);
                }
                To(up?b+axis*3.74f:a-axis*apron);
            }

            public void Dip(float z,int sign)
            {
                Hall(Crossing-sign*Shoulder,z,2);
                To(new(Crossing-sign*Landing,-Drop,z),Surface.Steps);
                To(new(Crossing+sign*Landing,-Drop,z));
                To(new(Crossing+sign*Shoulder,0,z),Surface.Steps);
            }

            public Walker At(double time,bool loop=true,float effort=1)
            {
                // A rounded final deceleration sample belongs to the queue,
                // never back in the carriage at the start of the open path.
                double t=loop?time%Period:Math.Clamp(time,0,Period);
                if(t<0)t+=Period;
                int lo=0,hi=legs.Count-1;
                while(lo<hi)
                {
                    int mid=(hi+lo)/2;
                    if(t>=legs[mid].Until)lo=mid+1;
                    else hi=mid;
                }
                var leg=legs[lo];
                float metres=(float)(t-leg.Begin)*leg.Speed;
                var site=Vector3.Lerp(leg.Start,leg.End,metres/leg.Length);
                // Turn the shoulders through corners without rounding the path
                // through a wall. Shorten the blend on very short segments.
                float turn=Mathf.Min(.43f,leg.Length*.5f);
                float yaw=leg.Yaw;
                if(metres<turn && (loop || lo!=0))
                    yaw+=Mathf.DeltaAngle(yaw,legs[lo==0?legs.Count-1:lo-1].Yaw)*(.5f-.5f*metres/turn);
                if(leg.Length-metres<turn && (loop || lo!=legs.Count-1))
                    yaw+=Mathf.DeltaAngle(yaw,legs[(lo+1)%legs.Count].Yaw)*(.5f-.5f*(leg.Length-metres)/turn);
                // Keep one stride phase through the turn out of the door.
                // Stair treads still use distance from their own landing.
                if(!loop && leg.Ground==Surface.Floor)
                    return new(site,yaw,leg.Speed*effort,leg.DistanceBefore+metres,0,leg.Ground,
                        leg.Speed,span:leg.Length,alighting:true);
                return new(site,yaw,leg.Speed,metres,leg.Riser,leg.Ground,span:leg.Length);
            }
        }

        readonly List<Circuit> circuits=new();
        readonly List<(Circuit path,double offset)> flow=new();
        public int Count=>flow.Count;
        public int Routes=>circuits.Count;
        public double Duration(int route)=>circuits[route].Period;
        public Walker Trace(int route,double seconds)=>circuits[route].At(seconds);
        public Walker Sample(int index,double seconds)
        {
            var (path,offset)=flow[index];
            return path.At(seconds+offset);
        }

        // Tokyo Statistical Yearbook, FY1980, table 79 pp. 200–202 (thousands).
        // Boardings + alightings are a relative activity cue for each line's
        // own loops. They give neither transfer shares nor peak densities.
        const int Marunouchi=12778+12446, Tozai=22606+22972,
                  Chiyoda=16549+16310, Mita=12373+12546;

        void Add(Circuit path,int? activity=null)
        {
            path.Close();
            int number=circuits.Count;
            circuits.Add(path);
            // Keep the original spacing on the busiest line and common halls.
            // Scale walkers per second, so a longer loop doesn't run emptier.
            const float spacing=10.6f;
            int count=activity.HasValue && activity.Value<Tozai
                ? Math.Max(1,(int)Math.Round(path.Period/spacing*activity.Value/Tozai))
                : Mathf.CeilToInt((float)path.Period/spacing);
            // Slightly irregular spacing, independent of frame rate and camera.
            for(int i=0;i<count;i++)
            {
                var fraction=(i+.41+.21*Math.Sin(i*2.71+number*.61))/count;
                flow.Add((path,path.Period*fraction));
            }
        }

        public OtemachiTraffic()
        {
            static Vector3 B1(float x,float z)=>new(x,Rise,z);
            static Vector3 B2(float x,float z)=>new(x,0,z);
            var c=Decks[2].Stairs;
            var m=Decks[3].Stairs;
            var t=Decks[4].Stairs;
            foreach(int d in new[]{1,-1})
            {
                var lane=Vector3.right*(.605f*d);
                // Change Marunouchi directions using the two bridges.
                var red=new Circuit(d>0?1.27f:1.38f,B1(212,186f+d*.72f));
                red.Hall(212+d*6.73f+lane.x,186f+d*.72f);
                red.Stair(Decks[d>0?0:1].Stairs[1],lane,false);
                red.Stair(Decks[d>0?0:1].Stairs[0],lane,true);
                red.Hall(212+d*6.73f+lane.x,291.5f+d);
                red.Hall(212-d*6.73f+lane.x,291.5f+d);
                red.Stair(Decks[d>0?1:0].Stairs[0],lane,false);
                red.Stair(Decks[d>0?1:0].Stairs[1],lane,true);
                red.Hall(212-d*6.73f+lane.x,186f+d*.72f);
                Add(red,Marunouchi);

                // Return above each island via the public passage.
                var blue=new Circuit(d>0?1.34f:1.24f,B1(-28+d*1.28f,-146));
                void End(int s)
                {
                    blue.Hall(-28+d*1.28f,-142+s*54);
                    blue.Hall(-28+d*3.31f,-142+s*54);
                    blue.Hall(-28+d*3.31f,-142+s*71.94f);
                }
                End(d);
                blue.Stair(m[d>0?1:0],lane,false);
                blue.To(B2(-28+d*1.64f,-142+d*55.65f));
                blue.To(B2(-28+d*1.64f,-142-d*55.65f));
                blue.Stair(m[d>0?0:1],lane,true);
                blue.Hall(-28+d*3.31f,-142-d*71.94f);
                blue.Hall(-28+d*3.31f,-142-d*54);
                blue.Hall(-28+d*1.28f,-142-d*54);
                Add(blue,Mita);

                var cyanLane=Vector3.forward*(d*.605f);
                float near=d>0?205.06f:346.94f,far=d>0?346.94f:205.06f;
                var cyan=new Circuit(d>0?1.37f:1.24f,B2(near,d*3.2f));
                cyan.Dip(d*3.2f,d);
                cyan.Hall(far,d*3.2f,2);
                cyan.Stair(t[d>0?1:0],cyanLane,false);
                cyan.To(new(d>0?330.85f:221.15f,-Rise,d*1.51f));
                cyan.To(new(d>0?221.15f:330.85f,-Rise,d*1.51f));
                cyan.Stair(t[d>0?0:1],cyanLane,true);
                Add(cyan,Tozai);
            }

            // From the central escalator to the north gates. Another stream
            // takes the stairs down and heads for the south ticket hall.
            var north=new Circuit(1.24f,B1(-1.815f,6.06f));
            north.Hall(-3.30f,6.06f);
            north.Hall(-3.30f,23);
            north.Hall(-1.47f,23);
            north.Hall(-1.47f,74);
            north.Hall(-3.3f,74);
            north.Hall(-3.3f,91.94f);
            north.Stair(c[0],Vector3.left*.605f,false);
            north.To(B2(-1.815f,75.65f));
            north.Stair(c[1],Vector3.left*1.815f,true);
            Add(north,Chiyoda);
            var south=new Circuit(1.31f,B1(.605f,6.06f));
            south.Stair(c[1],Vector3.right*.605f,false);
            south.To(B2(3.56f,22.35f));
            south.To(B2(3.56f,-75.65f));
            south.Stair(c[2],Vector3.right*.605f,true);
            south.Hall(3.3f,-91.94f);
            south.Hall(3.3f,-74);
            south.Hall(1.22f,-74);
            south.Hall(1.22f,4);
            Add(south,Chiyoda);

            // Ōtemachi Building, the former bank passage, divided stair and
            // the B2 turn by the Tōzai ticket office. Keep each flow on its side.
            foreach(int d in new[]{1,-1})
            {
                var p=new Circuit(d>0?1.34f:1.23f,B1(172+d*.88f,182-d*.62f));
                p.Hall(30+d,182-d*.62f);
                p.Hall(30+d,96+d*.93f);
                p.Hall(1.21f*d,96+d*.93f);
                p.Hall(.605f*d,91.94f);
                p.Hall(d*3.34f,91.94f);
                p.Hall(d*3.34f,74.5f);
                p.Hall(.61f*d,74.5f);
                p.Hall(.61f*d,23.1f);
                p.Hall(d*3.34f,23.1f);
                p.Hall(d*3.34f,6.06f);
                p.Hall(.61f*d,6.06f);
                p.Hall(.61f*d,1.42f*d);
                p.Hall(170+d,1.42f*d);
                p.Hall(170+d,-2.64f+d*.53f);
                p.Stair(Link,Vector3.forward*(1.36f+d*.53f),false);
                p.Hall(201,-2.64f+d*.53f,2);
                p.Hall(201,.605f,2);
                p.Hall(203.2f,.605f,2);
                p.Hall(203.2f,-5.36f-d*.53f,2);
                p.Stair(Link,Vector3.back*(1.36f+d*.53f),true);
                p.Hall(174,-5.36f-d*.53f);
                p.Hall(172+d*.88f,2.5f);
                Add(d>0?p:p.Return());
            }
        }
    }
}
