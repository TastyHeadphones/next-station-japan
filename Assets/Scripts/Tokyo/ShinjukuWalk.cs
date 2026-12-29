using UnityEngine;

namespace Shiosai
{
    public interface ITransferWalk
    {
        bool OnPlatform {get;}
        Vector3 Position {get;}
        int Level {get;}
        int Bearing {get;}
        string GuideTo(string code,int direction);
    }

    // Outside the fare controls, the site axes are east and north. Y=0 is
    // the B1 public passage. Both lines share this coordinate frame, including
    // on different clients approaching from opposite ends of the interchange.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class ShinjukuWalk : ITransferWalk
    {
        readonly TokyoTrip trip;
        const float Margin=.26f,SwitchAt=-270;
        internal const float Divider=-89.94f,Upper=-393,Lower=-433;
        public static bool Available(TokyoLine line,TokyoStop station)=>
            station.Name=="新宿" && (line.Code=="S" || line.Code=="M" && line.Network.Line("S")!=null);
        internal ShinjukuWalk(TokyoTrip trip){this.trip=trip;}
        bool Metro=>trip.Line.Code=="M";
        public bool Hall {get;private set;}
        public bool OnPlatform=>!Hall && trip.Feet.y<.001f;
        public int Bearing=>Metro?-90:90;
        public bool OnStairs=>Hall?Position.z is <Upper and >Lower:trip.Feet.y is >0 and <4;
        public bool OnEscalator=>Hall && OnStairs && Position.x<Divider;
        public int Level=>Hall?1+Mathf.RoundToInt(-Position.y/6):(Metro?2:5)-(trip.Feet.y>2?1:0);

        static Vector3 East(bool metro,Vector3 p)=>metro?new(-p.z,p.y-4,p.x):new(p.z-174,p.y-22,-p.x-443);
        static Vector3 Local(bool metro,Vector3 p)=>metro?new(p.z,p.y+4,-p.x):new(-443-p.z,p.y+22,174+p.x);
        public Vector3 Position=>East(Metro,trip.Feet-Vector3.right*(trip.Side*trip.Mid));
        internal Vector3 Track(Vector3 site)=>Local(Metro,site)+Vector3.right*(trip.Side*trip.Mid);
        internal static Vector3 RiderFrame(TokyoLine l,int sign,Vector3 site)=>
            Local(l.Code=="M",site)+Vector3.right*(sign*(1.62f+.5f*TokyoLayout.At(l,l.Stops[l.Index("新宿")]).Width));

        static bool Floor(float x,float z)=>
            x>=-75 && x<=-56 && Mathf.Abs(z)<=4.8f ||
            x>=-124 && x<=-75 && Mathf.Abs(z)<=3.6f ||
            x>=-124 && x<=-114 && z>=-381.6f && z<=3.6f ||
            x>=-124 && x<=-85.4f && Mathf.Abs(z+378)<=3.6f ||
            x>=-92.6f && x<=-85.4f && z>=-448.6f && z<=-374.4f ||
            x>=-112 && x<=-85.4f && Mathf.Abs(z+443)<=5.6f;

        internal static float Elevation(float x,float z)
        {
            float d=Upper-z;
            if(x<Divider)return -18*Mathf.Clamp01(d/40);
            return -.5f*(Mathf.Clamp(d,0,12)+Mathf.Clamp(d-14,0,12)+Mathf.Clamp(d-28,0,12));
        }

        static bool AlongsidePier(float z,float pad)
        {
            int row=Mathf.RoundToInt(-z/24);
            return row is >=1 and <=15 && Mathf.Abs(z+24*row)<.37f+pad;
        }

        static bool Clear(Vector3 p,float pad)
        {
            float x=p.x,z=p.z;
            if(!Floor(x-pad,z-pad)||!Floor(x+pad,z-pad)||!Floor(x-pad,z+pad)||!Floor(x+pad,z+pad))return false;
            // Bronze-clad piers on the two outer lanes of the shopping arcade.
            if(AlongsidePier(z,pad) && Mathf.Abs(Mathf.Abs(x+119)-2.9f)<.37f+pad)return false;
            if(Mathf.Abs(z+390)<.59f+pad)
                for(int i=-2;i<=2;i++)
                    if(Mathf.Abs(x+89-i*1.175f)<.184f+pad)return false;
            if(z<=Upper+pad && z>=Lower-pad && (Mathf.Abs(x-Divider)<.12f+pad ||
                x< -92.6f+.18f+pad || x> -85.4f-.18f-pad))return false;
            return true;
        }

        internal bool TryHall(Vector3 delta)
        {
            if(!Hall && !(trip.Feet.y>=3.99f && trip.Feet.z+delta.z>=trip.Half-.5f))return false;
            var p=Position;
            Vector3 d=Metro?new(-delta.z,0,delta.x):new(delta.z,0,-delta.x);
            int count=Mathf.Max(1,Mathf.CeilToInt(d.magnitude/.105f));
            d/=count;
            for(int i=0;i<count;i++)
            {
                var q=p+Vector3.right*d.x;
                if(Clear(q,Margin))p=q;
                q=p+Vector3.forward*d.z;
                if(Clear(q,Margin))p=q;
            }
            p.y=Elevation(p.x,p.z);
            // Rebase just once, on a straight section remote from both rail
            // alignments. Preserve the compass, world position and camera.
            if(Metro && p.z<SwitchAt-1 || !Metro && p.z>SwitchAt+1)
            {
                int before=Bearing;
                trip.JoinPlatform(Metro?"S":"M",1,"新宿");
                trip.Yaw+=before-Bearing;
            }
            Hall=InHall(Metro,p);
            trip.Feet=Track(p);
            return true;
        }

        internal void Carry(float seconds)
        {
            if(!OnEscalator)return;
            TryHall(Vector3.left*(.49f*Mathf.Min(seconds,.2f)));
        }

        public Vector3 Camera(Vector3 eye)
        {
            if(Hall)
            {
                Vector3 p=Position,d=eye-trip.Feet;
                Vector3 step=(Metro?new Vector3(-d.z,d.y,d.x):new Vector3(d.z,d.y,-d.x))/20;
                var target=trip.Feet+Vector3.up*1.61f;
                for(int i=1;i<=20;i++)
                {
                    var q=p+step*i;
                    if(!Clear(q,.13f))break;
                    target=Vector3.Lerp(trip.Feet+Vector3.up*1.61f,eye,i*.05f);
                }
                return target;
            }
            eye.x=trip.Side*Mathf.Clamp(trip.Side*eye.x,1.75f,trip.Width+1.5f);
            eye.z=Mathf.Clamp(eye.z,-trip.Half+.22f,trip.Half-.22f);
            if(trip.Feet.y is >0 and <4)
                eye.x=Mathf.Clamp(eye.x,trip.Side*trip.Mid-1.18f,trip.Side*trip.Mid+1.18f);
            return eye;
        }

        // Guide along the west public passage and stair lanes, never through
        // the surface railway's paid area. Offsets pass between the ticket boxes.
        public string GuideTo(string code,int direction)
        {
            if(trip.Riding || code is not ("M" or "S") || Mathf.Abs(direction)!=1)return "";
            bool toMetro=code=="M";
            if(OnPlatform && Metro==toMetro && trip.Direction==direction)return "0 m";
            var p=Position;
            Vector3 aim;
            float distance;
            if(!Hall)
            {
                float z=trip.Feet.z,x=trip.Feet.x-trip.Side*trip.Mid;
                float flight=trip.Layout.South;
                bool arriving=Metro==toMetro;
                float centre=.59f*trip.Side;
                if(OnPlatform && arriving)
                {
                    float free=Mathf.Clamp(z,-trip.Layout.North+1.5f,flight-1.5f);
                    if(Mathf.Abs(free-trip.Layout.Kiosk)<2.2f)free=trip.Layout.Kiosk+2.35f;
                    free=Mathf.Floor(free/5.4f)*5.4f+2.7f;
                    aim=East(Metro,new(-direction*(trip.Width*.5f-1.2f),0,free));
                    distance=Vector3.Distance(p,aim);
                }
                else
                {
                    float targetZ=arriving?flight-1.6f:trip.Half+1;
                    if(!arriving && trip.Feet.y>0 && z<0)
                    {
                        targetZ=-trip.Layout.North+1.6f;
                    }
                    else if(!arriving && OnPlatform)
                    {
                        float lane=Mathf.Sign(x)*(trip.Width*.5f-1.32f);
                        if(Mathf.Abs(z-(flight-1.6f))>1.3f){targetZ=flight-1.6f;centre=lane;}
                        else if(Mathf.Abs(x-centre)>.24f)targetZ=flight-1.6f;
                    }
                    // Keep the bearing inside a clear gap at the manual gates.
                    // A far target alone points straight through a ticket box.
                    float gate=flight+12;
                    if(Metro && z>flight+7 && (arriving?z>gate+.72f:z<gate-.72f))
                    {
                        centre=x<0?-.59f:.59f;
                        if(Mathf.Abs(x-centre)>.14f)targetZ=arriving?Mathf.Max(z-.18f,gate+.87f):Mathf.Min(z+.18f,gate-.87f);
                    }
                    else if(arriving && z>=flight+9 && Mathf.Abs(x-centre)>.78f)targetZ=flight+9.5f;
                    aim=East(Metro,new(centre,0,targetZ));
                    distance=arriving?Mathf.Abs(z-flight)+2:
                        Mathf.Abs(z-trip.Half)+RouteLength(Metro?0:Route.Length-1,toMetro);
                }
            }
            else
            {
                int near=0;
                float best=float.PositiveInfinity;
                for(int i=0;i<Route.Length-1;i++)
                {
                    var a=Route[i];var v=Route[i+1]-a;
                    float fraction=Mathf.Clamp01(Vector3.Dot(p-a,v)/v.sqrMagnitude);
                    float gap=(p-a-fraction*v).sqrMagnitude;
                    if(gap>=best)continue;
                    best=gap;
                    near=toMetro?i:i+1;
                }
                if((Route[near]-p).sqrMagnitude<1.33f)near=Mathf.Clamp(near+(toMetro?-1:1),0,Route.Length-1);
                aim=Route[near];
                distance=Vector3.Distance(p,aim)+RouteLength(near,toMetro);
                // A distant waypoint rounds to a straight arrow even when a
                // pier is directly ahead. Keep the full distance, but steer
                // into the centre aisle after clearing any pier at our side.
                if(p.x<=-114 && p.z is < -4 and > -374 && Mathf.Abs(p.x+119)>1.5f)
                {
                    bool outside=Mathf.Abs(p.x+119)>=2.9f+.37f+Margin && AlongsidePier(p.z,Margin+.1f);
                    aim=new(outside?p.x:-119,0,p.z+(toMetro?1.5f:-1.5f));
                }
                if(!toMetro && OnEscalator)aim=Route[7];
                if(p.z is < -384 and > -392.8f && (toMetro?p.z< -390.82f:p.z> -389.18f))
                {
                    float gap=-89+Mathf.Clamp(Mathf.Round((p.x+89)/1.175f-.5f),-2,1)*1.175f+.5875f;
                    if(Mathf.Abs(p.x-gap)>.11f)aim=new(gap,0,p.z+(toMetro?.12f:-.12f));
                }
            }
            float relative=Mathf.Atan2(aim.x-p.x,aim.z-p.z)*Mathf.Rad2Deg-trip.Yaw-Bearing;
            return "↑↗→↘↓↙←↖"[Mathf.RoundToInt(relative/45)&7]+"   "+Mathf.Max(1,Mathf.RoundToInt(distance))+" m";
        }

        static float RouteLength(int start,bool toMetro)
        {
            float distance=toMetro?24:39;
            int end=toMetro?0:Route.Length-1,step=toMetro?-1:1;
            for(int i=start;i!=end;i+=step)distance+=Vector3.Distance(Route[i],Route[i+step]);
            return distance;
        }
        static readonly Vector3[] Route={
            new(-56,0,.59f),new(-79,0,0),new(-119,0,0),new(-119,0,-150),
            new(-119,0,-260),new(-119,0,-378),new(-88.41f,0,-378),
            new(-88.41f,0,-392),new(-88.41f,-18,-434),new(-88.41f,-18,-443),
            new(-112,-18,-443.59f)
        };
    }
}
