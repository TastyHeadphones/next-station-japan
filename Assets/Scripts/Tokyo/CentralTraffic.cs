using UnityEngine;

namespace Shiosai
{
    // Closed paths in Tokyo Station metres. Each straight and tangent arc
    // is sampled by distance so a pedestrian never snaps through a U-turn.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CentralTraffic
    {
        public const int Capacity=32;
        const float Axis=CentralWalk.Axis,Offset=2.565f,Upper=CentralWalk.Upper,Lower=CentralWalk.Lower;
        public const double PitchSeconds=.4/.48,Period=280*PitchSeconds;

        public readonly struct Walker
        {
            public readonly Vector3 Feet;
            public readonly float Yaw,Speed;
            public readonly double StrideTime;
            public readonly bool OnBelt;
            public Walker(Vector3 p,float yaw,float speed,double strideTime=0,bool belt=false)
            {Feet=p;Yaw=yaw;Speed=speed;StrideTime=strideTime;OnBelt=belt;}
        }

        readonly struct Leg
        {
            readonly Vector3 start;
            readonly float heading,curvature;
            public readonly float Length;
            public Leg(Vector3 start,float yaw,float distance,float turn)
            {
                this.start=start;
                heading=yaw;
                curvature=turn/distance;
                Length=distance;
            }
            public Vector3 At(float d,out float yaw)
            {
                yaw=heading+curvature*d;
                float a=heading*Mathf.Deg2Rad,b=yaw*Mathf.Deg2Rad;
                if(curvature==0)return start+d*new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                float radius=Mathf.Rad2Deg/curvature;
                return start+radius*new Vector3(Mathf.Cos(a)-Mathf.Cos(b),0,Mathf.Sin(b)-Mathf.Sin(a));
            }
        }

        sealed class Route
        {
            readonly Leg[] path;
            readonly float length;
            public Route(Vector3 start,float yaw,params (float run,float turn)[] instructions)
            {
                path=new Leg[instructions.Length];
                for(int i=0;i<path.Length;i++)
                {
                    var (run,turn)=instructions[i];
                    float distance=turn==0?run:Mathf.Abs(turn)*Mathf.Deg2Rad*run;
                    path[i]=new(start,yaw,distance,turn);
                    length+=distance;
                    start=path[i].At(distance,out yaw);
                }
            }
            public Walker Sample(double time,double duration)
            {
                float speed=length/(float)duration,remaining=(float)time*speed;
                for(int i=0;i<path.Length;i++)
                {
                    var leg=path[i];
                    if(remaining<=leg.Length || i==path.Length-1)
                    {
                        var feet=leg.At(Mathf.Min(remaining,leg.Length),out float yaw);
                        return new(feet,yaw,speed,time);
                    }
                    remaining-=leg.Length;
                }
                throw new System.InvalidOperationException("An empty station route cannot be sampled.");
            }
        }

        // Pass through separate gate gaps at +/- 1.77 m and +/- 0.59 m.
        static readonly Route Arcade=new(new(Axis+Offset,0,Upper),0,
            (2.23f,0),(2,90),(45.435f,0),(1.77f,-180),(50.565f,0),(2,-90),(5.77f,0));
        static readonly Route Short=new(new(-53,0,51.41f),90,
            (43,0),(.59f,-180),(43,0),(.59f,-180));
        static readonly Route Gallery=new(new(Axis-Offset,-14,Lower),180,
            (1.75f,0),(2,90),(3.06f,0),(2,-180),(15.25f,0),(2,-180),(3.06f,0),(2,90),(1.75f,0));

        // One revolution lasts an integer number of 400 mm tread pitches.
        // Half a pitch puts both shoes over the centre of a moving tread.
        static Walker Belt(double ticks,bool up)
        {
            float z=(float)(up?Lower+.4*ticks:Upper-.4*ticks);
            float y=Mathf.Min(0,(z-Upper)*.5f+.1f*Mathf.Clamp01((z-Lower)/.32f));
            return new(new(Axis+(up?Offset:-Offset),y,z),up?0:180,0,0,true);
        }

        public static Walker Sample(int index,double seconds)
        {
            int group=index/8,slot=index%8;
            if(slot==7)
            {
                // Visitors browsing the windows stay outside the column rows.
                float hand=group%2==0?1:-1;
                float glance=Mathf.Sin((float)(seconds*.49%6.283185)+group);
                return new(new(-13.2f-group*6.84f,0,52+hand*5.06f),(hand>0?0:180)+glance*13,0);
            }
            if(slot>=5)
            {
                int k=(group*2+slot-5)*3%8;
                return Short.Sample((seconds+9.5*k+2.6)%76,76);
            }
            int id=group*5+slot;
            double tick=((seconds%Period)/PitchSeconds+279.5+(id*7%20)*14)%280;
            if(tick<70)return Belt(tick,true);
            if(tick<178)return Arcade.Sample((tick-70)*PitchSeconds,108*PitchSeconds);
            if(tick<248)return Belt(tick-178,false);
            return Gallery.Sample((tick-248)*PitchSeconds,32*PitchSeconds);
        }
    }
}
