using System;
using UnityEngine;

namespace Shiosai
{
    // One small history per peer. Keep the sender's station or train frame
    // until projection so a moving train never drags a passenger behind it.
    public sealed class PassengerMotion
    {
        const double Tick=1.0/15, Delay=1.5*Tick, Stale=.35;
        const int Capacity=6;

        struct Frame
        {
            public Vector3 feet;
            public float yaw;
            public double time;
        }

        readonly Frame[] frames=new Frame[Capacity];
        int head,count;
        Pose last;
        double received;

        public void Clear()=>count=0;

        // Call only for accepted poses, using the receiver's unscaled clock.
        // Several other messages also advance sequence, so gaps are not time.
        public void Push(Pose pose,double now)
        {
            if(!double.IsFinite(now) || !float.IsFinite(pose.feet.sqrMagnitude) ||
               !float.IsFinite(pose.yaw) || !double.IsFinite(pose.arrival))return;

            double stamp=now;
            if(count!=0 && last.id==pose.id)
            {
                if(!RideSession.Newer(pose.sequence,last.sequence) || now<received)return;
                double gap=now-received;
                // Allow for running, stairs and a lost update. Larger changes
                // are jumps, even when both ends are in the same station.
                float reach=Mathf.Clamp(.5f+7*(float)gap,1.25f,2.25f);
                if(gap>=Stale || last.seat>=0 || pose.seat>=0 || last.riding!=pose.riding ||
                   !TokyoPresence.SameTrain(last,pose) || (last.feet-pose.feet).sqrMagnitude>reach*reach)
                    Clear();
                else if(gap<2*Tick)
                {
                    // Smooth arrival jitter toward the expected cadence, but
                    // bound clock drift even at low frame rates or in bursts.
                    double expected=frames[head].time+Tick;
                    stamp=Math.Clamp(expected+.2*(now-expected),now-Tick*.5,now+Tick*.5);
                }
            }
            else Clear();

            // Collapse excess packets delivered together instead of building
            // latency or introducing zero-length interpolation segments.
            if(count==0 || stamp>frames[head].time)
            {
                head=(head+1)%Capacity;
                if(count<Capacity)count++;
            }
            frames[head]=new Frame {feet=pose.feet,yaw=pose.yaw%360f,time=stamp};
            last=pose;
            received=now;
        }

        // Return a display copy. Never write it back to the roster or use it
        // for proximity, seat ownership, reconnect anchors or other decisions.
        public Pose Sample(Pose latest,double now)
        {
            if(latest.seat>=0)latest.walking=false;
            if(count==0 || latest.id!=last.id || latest.sequence!=last.sequence ||
                !double.IsFinite(now) || now-received>=Stale)
            {
                latest.walking=latest.wave=latest.reading=false;
                return latest;
            }
            double target=now-Delay;
            var right=frames[head];
            if(target>=right.time)return latest; // No prediction through walls or doors.
            for(int i=1;i<count;i++)
            {
                var left=frames[(head-i+Capacity)%Capacity];
                if(target>=left.time)
                {
                    float t=(float)((target-left.time)/(right.time-left.time));
                    latest.feet=Vector3.Lerp(left.feet,right.feet,t);
                    latest.yaw=Mathf.LerpAngle(left.yaw,right.yaw,t);
                    return latest;
                }
                right=left;
            }
            latest.feet=right.feet;
            latest.yaw=right.yaw;
            return latest;
        }
    }
}
