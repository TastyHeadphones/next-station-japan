using UnityEngine;

namespace Shiosai
{
    // Resolve the camera in the rider's own car before projecting onto any
    // curved track. No scene colliders, allocations or changes to look input.
    public static class TokyoCarCamera
    {
        const float HalfOpening=.325f,Header=1.94f,FrameDepth=.285f;

        // Straps hang at ±.65 m, below the luggage rack. Ease the lens
        // under the bottom of the rings before reaching either row.
        internal static float OverheadClearance(float x)
            =>Mathf.SmoothStep(1.88f,1.51f,(Mathf.Abs(x)-.18f)/.34f);

        // The ceiling already limits the height of the third-person lens.
        // Continuing to pitch the arm down past 42 degrees would shorten
        // it below the obstruction cutoff even in an empty aisle. Keep the
        // actual input pitch intact for first person and window clearance.
        public static Quaternion ShoulderAim(TokyoTrip trip,float roll)
        {
            float pitch=trip.Pitch;
            if(pitch>30) pitch=30+8*(1-Mathf.Exp(-(pitch-30)/8));
            return Quaternion.Euler(pitch,trip.Yaw,roll);
        }

        // A pair on the same bench has clear sight lines to the middle of
        // the aisle. Work in the car's frame, before the bend at Kanda.
        // The normal shoulder orbit can pass behind the nearer passenger.
        public static float Portrait(TokyoTrip trip,float otherZ,float aspect,
            out Vector3 eye,out Quaternion rotation)
        {
            float side=Mathf.Sign(trip.Feet.x);
            var target=trip.Feet;
            target.z=(target.z+otherZ)*.5f;
            target.y+=.971f;
            float arc=(trip.Yaw+side*90)*Mathf.Deg2Rad;
            eye=target+new Vector3(-side*1.308f,
                .212f+.27f*Mathf.Sin(trip.Pitch*Mathf.Deg2Rad),
                side*.29f*Mathf.Sin(arc));
            rotation=Quaternion.LookRotation(target-eye);
            // Protect the centre 16:9 crop of the print on a wide monitor.
            float halfHeight=Mathf.Max(.637f,.97f/Mathf.Clamp(aspect,.75f,16f/9));
            return 2*Mathf.Rad2Deg*Mathf.Atan(halfHeight/1.308f);
        }

        public static Vector3 Resolve(TokyoTrip trip,Vector3 target,Vector3 proposed)
        {
            var line=trip.Line;
            if(trip.Seated)
            {
                // A conventional trailing camera ends up behind the bench.
                // Orbit in the open aisle instead, with a three-quarter view
                // at the natural seated bearing. Keep clear of the end rails.
                float side=Mathf.Sign(target.x);
                float angle=(trip.Yaw+side*90+28)*Mathf.Deg2Rad;
                proposed.x=-side*.29f*Mathf.Cos(angle);
                proposed.y=target.y+.17f+.52f*Mathf.Sin(trip.Pitch*Mathf.Deg2Rad);
                float reach=Mathf.Abs(proposed.x-target.x);
                float arm=Mathf.Clamp((trip.DoorGap-.91f)*reach/.4f,0,1.44f);
                proposed.z=target.z+side*arm*Mathf.Sin(angle);
            }
            float end=line.Cars*line.CarLength*.5f-.61f;
            proposed.x=Mathf.Clamp(proposed.x,-1.171f,1.171f);
            proposed.y=Mathf.Clamp(proposed.y,1.05f,OverheadClearance(proposed.x));
            proposed.z=Mathf.Clamp(proposed.z,-end,end);

            // A single camera arm is shorter than half the shortest car.
            // Only the nearest pair of end walls can intersect its segment.
            float seam=Mathf.Round(target.z/line.CarLength+line.Cars*.5f);
            float boundary=(seam-line.Cars*.5f)*line.CarLength;
            if(Mathf.Abs(target.z-boundary)<2)
                proposed=ClipFrame(target,proposed,boundary);

            // Vertical clearance alone cannot keep a shoulder view out of
            // hair or a hat. Returning the eye point preserves the bearing.
            float dx=proposed.x-target.x,dz=proposed.z-target.z;
            return dx*dx+dz*dz<.55f*.55f?target:proposed;
        }

        static Vector3 ClipFrame(Vector3 head,Vector3 eye,float boundary)
        {
            // Intersect the arm with the full thickness of the jambs, including
            // their trim and lens clearance. The player can start in the opening.
            Vector3 arm=eye-head;
            float enter=0,exit=1;
            if(Mathf.Abs(arm.z)<.0001f)
            {
                if(Mathf.Abs(head.z-boundary)>FrameDepth)return eye;
            }
            else
            {
                float mid=(boundary-head.z)/arm.z;
                float half=FrameDepth/Mathf.Abs(arm.z);
                enter=Mathf.Max(0,mid-half);
                exit=Mathf.Min(1,mid+half);
                if(enter>exit)return eye;
            }
            var start=head+enter*arm;
            if(Mathf.Abs(start.x)>HalfOpening || start.y>Header)return start;
            var finish=head+exit*arm;
            if(Mathf.Abs(finish.x)>HalfOpening)
                exit=(Mathf.Sign(finish.x)*HalfOpening-head.x)/arm.x;
            if(finish.y>Header)exit=Mathf.Min(exit,(Header-head.y)/arm.y);
            return Mathf.Abs(finish.x)>HalfOpening || finish.y>Header?head+exit*arm:eye;
        }
    }
}
