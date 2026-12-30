using UnityEngine;

namespace Shiosai
{
    // Tokyo Station. One continuous frame in metres, +X west and +Z south.
    // B1 is zero. The long lift between B1 and B4 bypasses the two plant floors.
    public sealed class CentralWalk : ITransferWalk
    {
        readonly TokyoTrip trip;
        const float Radius=.25f;
        public const float Axis=-60, Split=9, Upper=46, Lower=18, Landing=8;
        public static bool Available(TokyoLine l,TokyoStop s)=>
            s.Name=="東京" && (l.Code=="JO" || l.Code=="M" && l.Network.Line("JO")!=null);
        internal CentralWalk(TokyoTrip trip){this.trip=trip;}
        bool Metro=>trip.Line.Code=="M";
        static Vector3 Origin(bool metro,int dir,float mid)=>metro?
            new(-dir*mid,-4,0):new(Axis-dir*(Split+mid),-18,-19);
        public static Vector3 RiderFrame(TokyoLine line,int dir,Vector3 site)=>
            site-Origin(line.Code=="M",dir,1.62f+TokyoLayout.At(line,line.Stops[line.Index("東京")]).Width*.5f);
        public Vector3 Track(Vector3 site)=>site-Origin(Metro,trip.Direction,trip.Mid);
        public Vector3 Position=>trip.Feet+Origin(Metro,trip.Direction,trip.Mid);
        public int Bearing=>0;
        public bool Hall {get;private set;}
        public bool OnPlatform=>!Hall && trip.Feet.y<.001f;
        public bool OnStairs=>Hall?Position.z is >Lower and <Upper:trip.Feet.y is >0 and <4;
        public int Level=>Hall?1+Mathf.RoundToInt(-Position.y*3/14):(Metro?2:5)-(trip.Feet.y>2?1:0);
        public bool OnEscalator=>Hall && OnStairs && Mathf.Abs(Position.x-Axis)>1.65f;
        internal static float Height(float z)=>.5f*Mathf.Clamp(z-Upper,-28,0);

        static bool Inside(float x,float z)=>
            x>=-69 && x<=-5.1f && z>=46 && z<=58 ||
            x>=-5.1f && x<=-3.8f && z>=48 && z<=56 ||
            Mathf.Abs(x-Axis)<=3.6f && z>=18 && z<=46 ||
            Mathf.Abs(x-Axis)<=14.4f && z>=8 && z<=18 ||
            Mathf.Abs(Mathf.Abs(x-Axis)-Split)<=1.28f && z>=6 && z<=8;

        // A single footprint is shared by movement, shoulder camera, network
        // admission and companion rendezvous. Walk only between the ticket tubs.
        static bool Clear(Vector3 p,float r)
        {
            float x=p.x,z=p.z;
            if(!Inside(x-r,z-r)||!Inside(x-r,z+r)||!Inside(x+r,z-r)||!Inside(x+r,z+r))return false;
            if(z>Lower-r && z<Upper+r && Mathf.Abs(Mathf.Abs(x-Axis)-1.65f)<.13f+r)return false;
            if(z>=46-r)
            {
                if(Mathf.Abs(x+44)<.62f+r)
                    for(int i=-4;i<=4;i++)
                        if(Mathf.Abs(z-52-i*1.18f)<.18f+r)return false;
                if(Mathf.Abs(Mathf.Abs(z-52)-3.73f)<.44f+r)
                    for(int i=0;i<6;i++)if(Mathf.Abs(x+11+8*i)<.44f+r)return false;
            }
            return true;
        }

        // At both ends the hall and platform head overlap. Resolve walking
        // on the platform until the player actually passes through the portal.
        static bool InHall(bool m,Vector3 p)=>m?(p.x< -5.11f || p.x< -4.62f && p.y>-.02f && p.z>=48 && p.z<=56):
            p.z>=Landing && p.y>=-14.02f;
        internal bool TryHall(Vector3 delta)
        {
            var p=Position;
            if(!Hall && !(trip.Feet.y>(Metro?3.98f:3.66f) && (Metro?
                p.z>=48.25f && p.z<=55.75f && p.x+delta.x< -4.5f:p.z+delta.z>=7.3f)))return false;
            int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.095f));
            delta/=steps;
            for(int i=0;i<steps;i++)
            {
                var q=p+Vector3.right*delta.x;
                if(Clear(q,Radius))p=q;
                q=p+Vector3.forward*delta.z;
                if(Clear(q,Radius))p=q;
            }
            p.y=Height(p.z);
            // Rebase inside the shaft, out of sight of either platform.
            if(Metro && p.z<31)Switch("JO",1);
            else if(!Metro && p.z>33)Switch("M",1);
            if(!Metro && p.z<=Lower && (p.x-Axis)*trip.Direction>1)Switch("JO",-trip.Direction);
            Hall=Metro?p.x< -4.62f:p.z>7.65f;
            if(!Metro && p.z<8)p.y=-18+p.z*.5f;
            trip.Feet=Track(p);
            return true;
        }

        void Switch(string code,int dir)
        {
            trip.JoinPlatform(code,dir,"東京");
            if(trip.Shared)trip.SyncTo(trip.SyncSeconds);
        }

        internal void Carry(float dt)
        {
            if(dt>0 && OnEscalator)
                TryHall(Vector3.forward*(Mathf.Sign(Position.x-Axis)*.48f*Mathf.Min(dt,.2f)));
        }

        public Vector3 Camera(Vector3 eye)
        {
            var start=trip.Feet+Vector3.up*1.61f;
            var result=start;
            for(int i=1;i<=24;i++)
            {
                var a=Vector3.Lerp(start,eye,i/24f);
                if(Hall)
                {
                    var p=Position+a-trip.Feet;
                    if(!Clear(p,.12f) || p.y-Height(p.z)>2.92f)break;
                }
                else
                {
                    float x=a.x-trip.Side*trip.Mid,z=a.z;
                    if(Mathf.Abs(x)>trip.Width*.5f-.16f || Mathf.Abs(z)>trip.Half-.27f)break;
                    if(!OnPlatform)
                    {
                        float d=Mathf.Abs(z)-trip.Layout.Flight(z);
                        if(d<9 && Mathf.Abs(x)>1.13f || a.y>Mathf.Clamp(d*.5f,0,4)+2.69f)break;
                    }
                    else if(!PlatformClear(trip.Line,true,trip.Layout,x,z,0,.13f))break;
                }
                result=a;
            }
            return result;
        }

        internal static bool PlatformClear(TokyoLine line,bool central,TokyoLayout l,float x,float z,float y,float pad)
        {
            if(Mathf.Abs(x)>l.Width*.5f-pad || Mathf.Abs(z)>line.HalfLength-pad)return false;
            float depth=Mathf.Abs(z)-l.Flight(z);
            if(y>.001f || y>0 && depth>0 && Mathf.Abs(x)<=1.09f)
            {
                if(depth<=0 || Mathf.Abs(Mathf.Min(4,depth*.5f)-y)>.025f)return false;
                if(depth<9.04f && Mathf.Abs(x)>1.09f)return false;
                // Only Tokyo Station has a through hall instead of this landing.
                if(central && line.Code=="JO" && z>0)return depth<=8.01f;
                if(Mathf.Abs(depth-12)<.76f)
                    for(int i=-2;i<=2;i++)if(Mathf.Abs(x-i*1.175f)<.36f)return false;
                return l.Kiosk==0 || Mathf.Abs(x-l.Width*.5f+1.1f)>=1.32f || Mathf.Abs(depth-14.6f)>=3.58f;
            }
            if(y<-.001f || depth>0 && depth<9.09f && Mathf.Abs(x)<1.71f)return false;
            if(depth>=-1)return true;
            if(l.Kiosk!=0 && Mathf.Abs(z-l.Kiosk)<2.05f && Mathf.Abs(x)<1.08f)return false;
            float post=Mathf.Round(z/5.4f)*5.4f;
            return Mathf.Abs(post)>=l.Flight(post)-1 || Mathf.Abs(z-post)>=.65f ||
                Mathf.Abs(Mathf.Abs(x)-l.Posts)>=.67f;
        }

        static bool Surface(TokyoLine l,int dir,Vector3 p,bool hall)
        {
            if(hall)
            {
                if(l.Code=="M"?p.z<30.99f:p.z>33.01f || p.z<=18 && (p.x-Axis)*dir>1.01f)return false;
                return Clear(p,Radius-.004f) && Mathf.Abs(p.y-(p.z<8?-18+p.z*.5f:Height(p.z)))<.022f;
            }
            var a=RiderFrame(l,dir,p);
            var layout=TokyoLayout.At(l,l.Stops[l.Index("東京")]);
            return PlatformClear(l,true,layout,a.x-dir*(1.62f+.5f*layout.Width),a.z,a.y,.29f);
        }

        public static bool ValidWalker(TokyoLine line,Pose p)=>
            line!=null && p.stop<line.Count && Available(line,line.Stops[p.stop]) && !p.riding &&
            p.seat==-1 && p.direction is 1 or -1 && float.IsFinite(p.feet.sqrMagnitude) &&
            Mathf.Abs(p.yaw)<1000000 && Surface(line,p.direction,p.feet,InHall(line.Code=="M",p.feet));

        // The descent to the national lines crosses the Marunouchi floor
        // elevation inside the shaft. Height alone would count it as a deck.
        internal static bool AtPlatform(TokyoLine line,Pose p)=>
            !InHall(line.Code=="M",p.feet) && p.feet.y==Origin(line.Code=="M",p.direction,0).y;

        public bool Meet(Pose peer)
        {
            if(trip.Riding || trip.Seated || TokyoPresence.Line(trip.Line.Network,peer)!=trip.Line ||
                peer.direction!=trip.Direction || !ValidWalker(trip.Line,peer))return false;
            bool hall=InHall(Metro,peer.feet);
            for(int i=0;i<32;i++)
            {
                var d=Quaternion.Euler(0,peer.yaw+i*67.5f,0)*Vector3.back*(i<16?1:.6f);
                for(int n=1;n<=10;n++)
                {
                    var q=peer.feet+d*(n*.1f);
                    if(hall)q.y=Height(q.z);
                    else if(Track(peer.feet).y>.001f)
                    {
                        float z=Track(q).z;
                        q.y=Mathf.Clamp(.5f*(Mathf.Abs(z)-trip.Layout.Flight(z)),0,4)-(Metro?4:18);
                    }
                    if(InHall(Metro,q)!=hall || !Surface(trip.Line,peer.direction,q,hall))break;
                    if(n<10)continue;
                    Hall=hall;trip.Feet=Track(q);trip.Yaw=Mathf.DeltaAngle(0,peer.yaw);
                    trip.Pitch=2;
                    return true;
                }
            }
            return false;
        }

        public string GuideTo(string code,int dir)
        {
            if(trip.Riding || code is not ("M" or "JO") || dir is not (1 or -1))return "";
            bool toM=code=="M";
            if(OnPlatform && Metro==toM && trip.Direction==dir)return "0 m";
            var p=Position;
            float x=p.x,z=p.z;
            Vector3 aim;
            float left;
            if(!Hall)
            {
                bool arrive=Metro==toM && (Metro || trip.Direction==dir);
                float centre=Metro?0:Axis-trip.Direction*Split;
                float foot=Metro?29:0;
                float lane=centre+(Metro?.59f:0);
                float targetZ=foot-(Metro?3:1.6f);
                if(arrive && OnPlatform)
                {
                    targetZ=Mathf.Clamp(z,-31,27);
                    targetZ=Mathf.Floor(targetZ/5.4f)*5.4f+2.7f;
                    if(Mathf.Abs(targetZ-13.5f)<2)targetZ-=5.4f;
                    lane=-dir*3.7f;
                }
                else if(!OnPlatform && trip.Feet.z<0)
                {
                    targetZ=foot-trip.Layout.South-trip.Layout.North+1.6f;
                    lane=centre+.59f;
                }
                else if(!arrive && OnPlatform && Mathf.Abs(z-targetZ)>.49f && (Mathf.Abs(x-centre)>1 || z<targetZ-.49f))
                {
                    lane=centre+Mathf.Sign(x-centre)*3.55f;
                    if(Mathf.Abs(x-centre)<2.3f)targetZ=z;
                }
                else if(!arrive && (!OnPlatform || Mathf.Abs(x-lane)<.51f && z>=targetZ-.49f))
                {
                    targetZ=Metro?52:13;
                    if(Metro && z>51.55f)lane=-7;
                }
                if(Metro && !OnPlatform && z>36 && (arrive?z>41.75f:z<40.25f))
                {
                    lane=x<0?-.59f:.59f;
                    if(Mathf.Abs(x-lane)>.12f)targetZ=z+(arrive?-.11f:.11f);
                }
                if(Mathf.Abs(lane-x)<1.35f)targetZ=Mathf.Clamp(targetZ,z-1,z+1);
                else if(Mathf.Abs(targetZ-z)<.56f)lane=Mathf.Clamp(lane,x-.9f,x+.9f);
                aim=new(lane,0,targetZ);
                left=arrive?Mathf.Abs(z-foot)+Mathf.Abs(x-lane)+2:Mathf.Abs(z-foot)+
                    (toM==Metro?32:Metro?133:123);
            }
            else if(z>Upper)
            {
                float lane=52.59f;
                float dest=toM?.59f:Axis;
                dest=Mathf.Clamp(dest,x-.81f,x+.81f);
                if(!toM && x< -59.56f)aim=new(Axis,0,z-.97f);
                else if(Mathf.Abs(z-lane)>.13f && (toM?x< -44.83f:x> -43.17f))
                    aim=new(x+(toM?.1f:-.1f),0,lane);
                else aim=new(dest,0,lane);
                left=toM?Mathf.Abs(x)+24:Mathf.Abs(x-Axis)+60;
            }
            else if(z>=Lower)
            {
                aim=new(Axis+Mathf.Clamp(Mathf.Round((x-Axis)/2.55f),-1,1)*2.55f,0,z+(toM?1:-1));
                left=toM?Upper-z+90:z-Lower+27;
            }
            else
            {
                float stair=Axis-dir*Split;
                aim=toM?new(Axis,0,Mathf.Abs(x-Axis)>.65f?13:Upper+2):
                    new(stair,0,Mathf.Abs(x-stair)>.64f?13:-2);
                if(Mathf.Abs(aim.x-x)>.7f && Mathf.Abs(aim.z-z)<.7f)aim.x=Mathf.Clamp(aim.x,x-1,x+1);
                if(Mathf.Abs(aim.x-x)<.7f)aim.z=Mathf.Clamp(aim.z,z-1,z+1);
                left=toM?Mathf.Abs(x-Axis)+Upper-z+87:Mathf.Abs(x-stair)+z;
            }
            return "↑↗→↘↓↙←↖"[Mathf.RoundToInt((Mathf.Atan2(aim.x-x,aim.z-z)*Mathf.Rad2Deg-trip.Yaw)/45)&7]+
                "   "+Mathf.Max(1,Mathf.RoundToInt(left))+" m";
        }
    }
}
