using UnityEngine;

namespace Shiosai
{
    // The same walk for the local eye and the friend watching from the
    // platform. Measure distance along the path, independent of the camera.
    internal readonly struct DoorWalk
    {
        readonly Vector3 start,aligned,end,across,lateral,tangent;
        readonly float straight,radius,approach;
        public readonly float Length,Seconds;

        public DoorWalk(Vector3 start,Vector3 aligned,Vector3 end)
        {
            this=default;
            this.start=start;
            this.aligned=aligned;
            this.end=end;
            across=(end-aligned).normalized;
            Vector3 offset=start-aligned;
            float depth=-Vector3.Dot(offset,across);
            Vector3 along=offset+depth*across;
            float width=along.magnitude;
            float angle=0;
            lateral=along.normalized;
            radius=0;
            straight=approach=offset.magnitude;
            tangent=aligned;
            if(width>.0001f && depth>=0)
            {
                // A circle tangent to the centre line at 'aligned'. Approach
                // it on the other tangent from the passenger's starting point.
                // Leave a little straight run even right beside the jamb.
                radius=Mathf.Min(.53f,.44f*offset.sqrMagnitude/width);
                straight=Mathf.Sqrt(Mathf.Max(0,offset.sqrMagnitude-2*width*radius));
                angle=Mathf.Atan2(width-radius,depth)+Mathf.Atan2(radius,straight);
                approach=straight+angle*radius;
                tangent=Arc(angle);
            }
            Length=approach+(end-aligned).magnitude;
            // Slow for a tight turn. The dwell deadline is applied afterwards.
            float speed=Mathf.Lerp(2.63f,1.64f,Mathf.SmoothStep(0,1,angle/1.5f));
            Seconds=Mathf.Max(1.07f,1.2f*Length/speed);
        }

        Vector3 Arc(float a)=>aligned+radius*((1-Mathf.Cos(a))*lateral-Mathf.Sin(a)*across);

        public Vector3 Position(float t)
        {
            if(t<=0)return start;
            if(t>=1)return end;
            float d=Length*TokyoDoorStep.Stride(t);
            if(d<straight)return Vector3.Lerp(start,tangent,d/straight);
            if(d<approach)return Arc((approach-d)/radius);
            return Vector3.Lerp(aligned,end,(d-approach)/(Length-approach));
        }
    }

    // The timetable and shared pose commit at the open-door input. During
    // the short crossing the local eye and body pass through the actual gap.
    // We never send an impossible on-train position outside the carriage.
    public struct TokyoDoorStep
    {
        readonly TokyoTrip owner;
        readonly Vector3 to;
        readonly DoorWalk path;
        readonly Vector2 startLook,endLook;
        readonly float walk,shoulder;
        readonly bool aboard;
        readonly int side;
        readonly Vector3 oldEye;
        readonly Quaternion oldRotation;
        public float Elapsed { get; private set; }
        public float Duration=>walk+2*shoulder;
        public bool Active=>Elapsed<Duration;
        public bool Walking=>Active && Elapsed>=shoulder && Elapsed<shoulder+walk;

        public TokyoDoorStep(TokyoTrip trip,Vector3 start,float yaw,float pitch,
            bool thirdPerson,Vector3 eye,Quaternion rotation)
        {
            owner=trip;
            aboard=trip.Riding;
            side=trip.Side;
            to=trip.Feet;
            oldEye=eye;
            oldRotation=rotation;
            startLook=new Vector2(yaw,pitch);
            endLook=new Vector2(trip.Yaw,trip.Pitch);

            // Get in line with the opening before crossing the jamb. A player
            // beside the frame may have to walk almost parallel to the train.
            var aligned=new Vector3(side*(aboard?1.91f:1.13f),0,to.z);
            path=new DoorWalk(start,aligned,to);
            float seconds=path.Seconds;
            float arm=thirdPerson?.29f:0;
            float available=Mathf.Max(.42f,trip.Remaining-2.11f);
            float scale=Mathf.Min(1,available/(seconds+2*arm));
            walk=seconds*scale;
            shoulder=arm*scale;
            Elapsed=0;
        }

        public bool Matches(TokyoTrip trip)=>Active && owner==trip && trip.Riding==aboard &&
            trip.Side==side && !trip.Seated && !trip.Moving && trip.DoorOpen>.5f &&
            (trip.Feet-to).sqrMagnitude<.000001f;

        public void Advance(TokyoTrip trip,float dt)
        {
            if(!Matches(trip)){this=default;return;}
            Elapsed=Mathf.Min(Duration,Elapsed+Mathf.Max(0,dt));
        }

        public static float Stride(float t)
        {
            t=Mathf.Clamp01(t);
            if(t<1f/6)return 3.6f*t*t;
            if(t>5f/6)return 1-3.6f*(1-t)*(1-t);
            return 1.2f*t-.1f;
        }

        public Vector3 Position(float t)=>path.Position(t);

        public void Frame(float motion,ref Vector3 eye,ref Quaternion rotation,
            out Vector3 feet,out float facing)
        {
            float t=Mathf.Clamp01((Elapsed-shoulder)/walk);
            feet=Position(t);
            // Keep live look input. Ease towards the direction of travel while
            // stepping into the aisle, or face out when leaving the train.
            float turn=Mathf.SmoothStep(0,1,t);
            facing=Mathf.LerpAngle(startLook.x,endLook.x,turn)+Mathf.DeltaAngle(endLook.x,owner.Yaw);
            float pitch=Mathf.Lerp(startLook.y,endLook.y,turn)+owner.Pitch-endLook.y;
            var view=Quaternion.Euler(Mathf.Clamp(pitch,-70,74),facing,0);
            float lift=.016f*motion*Mathf.Sin(t*Mathf.PI)*Mathf.Sin(Stride(t)*path.Length*8.3f);
            var head=feet+Vector3.up*(1.609f+lift);
            // Pull a trailing camera up to eye level before crossing. Extend
            // it on the far side only after the rider clears the doorway.
            if(Elapsed<shoulder)
            {
                float w=Mathf.SmoothStep(0,1,Elapsed/shoulder);
                eye=Vector3.Lerp(oldEye,head,w);
                rotation=Quaternion.Slerp(oldRotation,view,w);
            }
            else
            {
                float w=shoulder>0?Mathf.SmoothStep(0,1,(Elapsed-shoulder-walk)/shoulder):0;
                eye=Vector3.Lerp(head,eye,w);
                rotation=Quaternion.Slerp(view,rotation,w);
            }
        }
    }
}
