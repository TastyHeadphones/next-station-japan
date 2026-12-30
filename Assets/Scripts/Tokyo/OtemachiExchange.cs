using System;
using UnityEngine;
using static Shiosai.OtemachiPlan;

namespace Shiosai
{
    public sealed partial class OtemachiTraffic
    {
        // Each door has one arriving traveller and one waiting for this train.
        // One walk spans two calls. Between calls they circulate past the gates
        // and rejoin the queue. The crowd never claims a seat or moves the player.
        public sealed class Exchange
        {
            readonly Circuit path;
            readonly Vector3 aboard,queue,axis,downLine,inward;
            readonly float towardTrain,alight,entry,turnSign,radius,straight,walkTime,length;
            const float Start=.42f,Stop=.55f,Pace=1.18f,WaitOffset=1.16f,PivotTime=1.48f;
            public readonly int Direction;
            public readonly float Door;
            public double AlightAt=>alight-Start*.5f;
            public double QueueAt=>alight+path.Period+Stop*.5f;
            public double InsideAt=>entry+walkTime;
            public double BoardAt=>entry;

            public Exchange(TokyoLine line,int direction,int lane)
            {
                Direction=direction;
                var d=Find(line.Code,direction);
                int side=d.Pair?-direction:direction;
                int end=lane%2==0?-1:1;
                var f=d.Stairs[end<0?0:d.Stairs.Count-1];
                float foot=d.Local(f.Bottom).z;
                float bottom=foot-end*(d.Code=="T"?1.15f:1.35f);
                Door=line.DoorNear(foot-end*(lane<2?17.2f:31.1f));
                float edge=-side*d.Width*.5f;
                float approach=edge+side*(d.Pair?.73f:1.02f);
                float returnLane=edge+side*(d.Pair?.94f:1.77f);
                alight=2.75f+lane*.74f+(direction==1?0:.42f);
                entry=11.6f+lane*3.6f;
                float pace=lane<2?1.27f:1.42f;
                axis=d.Forward;
                towardTrain=d.Yaw-side*90;
                aboard=d.World(side*(.66f-d.Mid),Door);
                path=new Circuit(pace,aboard);
                // On an island, alighters from the farther door pass behind
                // the nearer queue on the clear return path. Step straight
                // out through the door first. Marunouchi's columns rule out
                // that path and its wider door spacing already separates them.
                float exitLane=lane>=2 && !d.Pair?returnLane:approach;
                path.To(d.World(exitLane,Door));
                path.To(d.World(exitLane,bottom));
                path.Stair(f,-f.Right*.605f,true);
                // Pass through the next gate in the row on the way back.
                path.Stair(f,f.Right*.605f,false);
                path.To(d.World(returnLane,bottom));
                path.To(d.World(returnLane,Door-end*WaitOffset));
                queue=d.World(approach,Door-end*WaitOffset);
                path.To(queue);
                // Round the corner on the platform. The last straight must
                // reach the centre of the door before crossing the edge.
                radius=d.Pair?.39f:.53f;
                downLine=axis*end;
                inward=-side*d.Right;
                turnSign=side*end;
                straight=WaitOffset-radius;
                float across=Vector3.Dot(aboard-queue,inward);
                length=straight+radius*Mathf.PI*.5f+across-radius;
                walkTime=length/Pace+(Start+Stop)*.5f;
            }

            // Integrate a smooth velocity ramp. Use the resulting arc length
            // to drive both the position and the phase of the planted shoe.
            static float Ramp(float t,float duration)
            {
                float u=Mathf.Clamp01(t/duration);
                return duration*u*u*u*(1-.5f*u);
            }
            float Turn(float distance)=>1-Mathf.Clamp01((distance-straight)/(radius*Mathf.PI*.5f));

            Vector3 AtDistance(float d)
            {
                if(d<straight)return queue+downLine*d;
                float turn=Turn(d);
                if(turn<=0)return aboard-inward*(length-d);
                float angle=(1-turn)*Mathf.PI*.5f;
                return queue+downLine*(straight+radius*Mathf.Sin(angle))+inward*(radius*(1-Mathf.Cos(angle)));
            }

            // Queue turn, approach, two shorter steps around the corner,
            // then one longer step across the gap. The last two close the
            // stance before the separate four-step turn in the vestibule.
            float Footfall(float t,float d)
            {
                if(t<-.09f)return Mathf.InverseLerp(-.51f,-.09f,t);
                if(t<0)return 1+.22f*Mathf.InverseLerp(-.09f,0,t);
                if(d<.15f)return 1.22f+.78f*d/.15f;
                if(d<.555f)return 2+Mathf.InverseLerp(.15f,.555f,d);
                if(d<.5f*length-.475f)return 3+Mathf.InverseLerp(.555f,.5f*length-.475f,d);
                if(d<length-1.48f)return 4+Mathf.InverseLerp(.5f*length-.475f,length-1.48f,d);
                if(d<length-.89f)return 5+Mathf.InverseLerp(length-1.48f,length-.89f,d);
                if(d<length-.27f)return 6+Mathf.InverseLerp(length-.89f,length-.27f,d);
                return 7+Mathf.InverseLerp(length-.27f,length,d);
            }

            internal int FirstFoot=>(int)turnSign;

            // Landing centres are in the station frame. The edge is .96 m
            // short of the final position. Leave room for both the toe of
            // the trailing shoe and the heel of the leading one at the sill.
            internal Vector3 Landing(int step,int side,float scale,float rest,out float yaw)
            {
                float d=step switch
                {
                    <=0=>0,1=>.03f,2=>.35f,3=>.725f,4=>length-1.70f,
                    5=>length-1.24f,6=>length-.54f,_=>length
                };
                bool parked=step<=0 || step>=7;
                yaw=towardTrain+turnSign*(step<=0?0:step==1?69:90*Turn(d));
                var offset=new Vector3(parked?.09f:.073f,0,parked?rest:0);
                var centre=AtDistance(d)+Quaternion.Euler(0,yaw,0)*offset*(side*scale);
                yaw+=side*(parked?8:3);
                return centre;
            }

            internal float Vinyl(Vector3 site)=>Mathf.SmoothStep(0,1,
                (Vector3.Dot(site-aboard,inward)+.94f)/.32f);

            Walker Board(float t)
            {
                float left=walkTime-t;
                float speed=Pace*Mathf.SmoothStep(0,1,t/Start)*Mathf.SmoothStep(0,1,left/Stop);
                float d=t<Start?Pace*Ramp(t,Start):
                        left<Stop?length-Pace*Ramp(left,Stop):Pace*(t-Start*.5f);
                float turn=Turn(d);
                var site=AtDistance(d);
                // The gaze finds the opening first. After crossing the sill
                // the passenger slows, turns towards the aisle, then faces
                // back out. The turn continues past the last forward step.
                float start=Mathf.SmoothStep(0,1,(t+.45f)/.7f);
                float pivot=Mathf.Clamp01(-left/PivotTime);
                float settle=Mathf.SmoothStep(0,1,pivot);
                float yaw=towardTrain+turnSign*(90*turn*start+180*settle);
                float look=turnSign*(25*(Mathf.SmoothStep(0,1,(t+.7f)/.55f)-start)
                    +55*(Turn(d+.25f)-turn)+36*Mathf.Sin(settle*Mathf.PI));
                return new(site,yaw,speed,d,0,Surface.Floor,Pace,look,turnSign*pivot,Footfall(t,d));
            }

            // Seconds are relative to the call this person arrived on. With
            // a negative time the person is still inside the approaching car.
            public Walker At(double seconds,double interval,float offset)
            {
                if(seconds<AlightAt || seconds>=interval+InsideAt+PivotTime)
                    return new(aboard+axis*offset,towardTrain+180,0,0,0,Surface.Floor);
                if(seconds<QueueAt)
                {
                    // Centre the ramps on the old start and stop instants.
                    // The first step begins after the doors open. Across the
                    // sill and past the waiting group the timetable is unchanged.
                    float elapsed=(float)(seconds-AlightAt),left=(float)(QueueAt-seconds);
                    if(elapsed<Start)return path.At(Ramp(elapsed,Start),false,Mathf.SmoothStep(0,1,elapsed/Start));
                    if(left<Stop)return path.At(path.Period-Ramp(left,Stop),false,Mathf.SmoothStep(0,1,left/Stop));
                    return path.At(seconds-alight,false);
                }
                if(seconds<interval+entry-.7)return new(queue,towardTrain,0,0,0,Surface.Floor);
                return Board((float)(seconds-interval-entry));
            }
        }
    }
}
