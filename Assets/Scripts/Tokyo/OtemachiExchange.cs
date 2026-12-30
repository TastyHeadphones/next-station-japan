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
            readonly float towardTrain,alight,entry,turnSign,radius,straight,walkTime;
            const float Start=.42f,Stop=.55f,Pace=1.18f,WaitOffset=1.16f,PivotTime=1.48f;
            public readonly int Direction;
            public readonly float Door;
            public double QueueAt=>alight+path.Period;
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
                path.To(d.World(approach,Door));
                path.To(d.World(approach,bottom));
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
                float length=straight+radius*Mathf.PI*.5f+across-radius;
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

            Walker Board(float t)
            {
                float left=walkTime-t;
                float speed=Pace*Mathf.SmoothStep(0,1,t/Start)*Mathf.SmoothStep(0,1,left/Stop);
                float length=Pace*(walkTime-(Start+Stop)*.5f);
                float d=t<Start?Pace*Ramp(t,Start):
                        left<Stop?length-Pace*Ramp(left,Stop):Pace*(t-Start*.5f);
                float turn=Turn(d);
                float angle=(1-turn)*Mathf.PI*.5f;
                var site=d<straight?queue+downLine*d:
                    turn>0?queue+downLine*(straight+radius*Mathf.Sin(angle))+inward*(radius*(1-Mathf.Cos(angle))):
                    aboard-inward*(length-d);
                // The gaze finds the opening first. After crossing the sill
                // the passenger slows, turns towards the aisle, then faces
                // back out. The turn continues past the last forward step.
                float start=Mathf.SmoothStep(0,1,(t+.45f)/.7f);
                float pivot=Mathf.Clamp01(-left/PivotTime);
                float settle=Mathf.SmoothStep(0,1,pivot);
                float yaw=towardTrain+turnSign*(90*turn*start+180*settle);
                float look=turnSign*(25*(Mathf.SmoothStep(0,1,(t+.7f)/.55f)-start)
                    +55*(Turn(d+.25f)-turn)+36*Mathf.Sin(settle*Mathf.PI));
                return new(site,yaw,speed,d,0,Surface.Floor,Pace,look,turnSign*pivot);
            }

            // Seconds are relative to the call this person arrived on. With
            // a negative time the person is still inside the approaching car.
            public Walker At(double seconds,double interval,float offset)
            {
                if(seconds<alight || seconds>=interval+InsideAt+PivotTime)
                    return new(aboard+axis*offset,towardTrain+180,0,0,0,Surface.Floor);
                if(seconds<QueueAt)return path.At(seconds-alight,false);
                if(seconds<interval+entry-.7)return new(queue,towardTrain,0,0,0,Surface.Floor);
                return Board((float)(seconds-interval-entry));
            }
        }
    }
}
