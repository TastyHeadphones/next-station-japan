using UnityEngine;

namespace Shiosai
{
    public sealed partial class ShinjukuWalk
    {
        static bool InHall(bool metro,Vector3 p)=>metro?p.x<=-57.5f:p.z>=-437.4f || p.x>=-110.5f;

        // Evaluate the received site coordinates against the same physical
        // gate, column, escalator and deck constraints as a walking passenger.
        static bool Surface(TokyoLine line,int stop,int direction,Vector3 p,float pad,out bool hall)
        {
            bool metro=line.Code=="M";
            var a=Local(metro,p);
            hall=InHall(metro,p) && a.y>3.98f;
            if(hall)
            {
                if(metro?p.z<SwitchAt-1.01f:p.z>SwitchAt+1.01f)return false;
                return Clear(p,pad) && Mathf.Abs(Elevation(p.x,p.z)-p.y)<.024f;
            }
            var layout=TokyoLayout.At(line,line.Stops[stop]);
            float x=a.x*direction,z=a.z;
            if(Mathf.Abs(x)>layout.Width*.5f-.30f || Mathf.Abs(z)>line.HalfLength-.47f)return false;
            float depth=Mathf.Abs(z)-layout.Flight(z);
            if(a.y>.001f)
            {
                if(depth<=0 || Mathf.Abs(a.y-Mathf.Min(depth*.5f,4))>.025f)return false;
                if(depth<9.04f && Mathf.Abs(x)>1.09f)return false;
                if(metro || z<0)
                {
                    if(Mathf.Abs(depth-12)<.76f)
                        for(int j=-2;j<=2;j++)if(Mathf.Abs(x-j*1.175f)<.36f)return false;
                    if(Mathf.Abs(x-layout.Width*.5f+1.1f)<1.32f && Mathf.Abs(depth-14.6f)<3.58f)return false;
                }
                return true;
            }
            if(Mathf.Abs(a.y)>.001f || depth>0 && depth<9.09f && Mathf.Abs(x)<1.71f)return false;
            if(depth>=-1)return true;
            if(Mathf.Abs(x)<1.08f && Mathf.Abs(z-layout.Kiosk)<2.05f)return false;
            float post=Mathf.Round(z/5.4f)*5.4f;
            return Mathf.Abs(post)>=layout.Flight(post)-1 || Mathf.Abs(z-post)>=.65f ||
                Mathf.Abs(Mathf.Abs(x)-layout.Posts)>=.67f;
        }

        public static bool ValidWalker(TokyoNetwork n,Pose pose)
        {
            var line=TokyoPresence.Line(n,pose);
            return line!=null && pose.stop<line.Count && Available(line,line.Stops[pose.stop]) &&
                !pose.riding && pose.seat==-1 && Mathf.Abs(pose.direction)==1 &&
                line.Neighbour(pose.stop,pose.direction)>=0 && float.IsFinite(pose.feet.sqrMagnitude) &&
                float.IsFinite(pose.yaw) && Mathf.Abs(pose.yaw)<1000000 &&
                Surface(line,pose.stop,pose.direction,pose.feet,Margin-.004f,out _);
        }

        public static bool TryMeet(TokyoTrip guest,Pose anchor)
        {
            if(guest?.West==null || guest.Riding || guest.Seated || !ValidWalker(guest.Line.Network,anchor)
                || TokyoPresence.Line(guest.Line.Network,anchor)!=guest.Line || guest.Direction!=anchor.direction)
                return false;
            var walk=guest.West;
            var p=anchor.feet;
            bool hall=InHall(walk.Metro,p) && Local(walk.Metro,p).y>3.98f;
            float bearing=anchor.yaw;
            for(int radius=0;radius<2;radius++)
            for(int i=0;i<16;i++)
            {
                int spoke=(i%2==0?-1:1)*((i+1)/2);
                var delta=Quaternion.Euler(0,bearing+spoke*22.5f,0)*Vector3.back*(radius==0?1:.62f);
                bool valid=true;
                Vector3 q=default;
                for(int j=1;j<=10;j++)
                {
                    q=p+delta*(j*.1f);
                    if(hall)q.y=Elevation(q.x,q.z);
                    else if(guest.West.Track(p).y>.01f)
                    {
                        float z=Local(walk.Metro,q).z;
                        q.y=Mathf.Clamp((Mathf.Abs(z)-guest.Layout.Flight(z))*.5f,0,4)-(walk.Metro?4:22);
                    }
                    if(!Surface(guest.Line,guest.Index,guest.Direction,q,Margin,out var outside) || outside!=hall)
                    {valid=false;break;}
                }
                if(!valid)continue;
                walk.Hall=hall;
                guest.Feet=walk.Track(q);
                guest.Yaw=Mathf.DeltaAngle(walk.Bearing,bearing);
                guest.Pitch=2;
                return true;
            }
            return false;
        }
    }
}
