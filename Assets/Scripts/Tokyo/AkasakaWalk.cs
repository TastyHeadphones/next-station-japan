using UnityEngine;

namespace Shiosai
{
    // Both lines travel toward Shibuya / Ogikubo along +Z. Looking that
    // way, Ginza is on the left. B1 is y=0. B2 runs back below the same rails.
    public sealed class AkasakaWalk : ITransferWalk
    {
        public const string Station="赤坂見附";
        public const float Half=58,Rail=5.45f,Rise=4.8f,Bottom=16,Top=Bottom+Rise*2;
        readonly TokyoTrip trip;
        public static bool Available(TokyoLine line,TokyoStop stop)=>
            stop.Name==Station && line.Code is "G" or "M" && line.Network.Line("G")!=null;
        internal AkasakaWalk(TokyoTrip trip)=>this.trip=trip;
        public static int Side(string code)=>code=="G"?1:-1;
        public static Vector3 Origin(string code,int sign)=>new(-Side(code)*Rail,sign>0?0:-Rise,0);
        public static int Number(string code,int sign)=>(sign>0?0:2)+(code=="G"?1:2);
        public int Bearing=>0;
        public int Level=>trip.Direction>0?1:2;
        public Vector3 Position=>trip.Feet+Origin(trip.Line.Code,trip.Direction);
        public Vector3 Track(Vector3 site)=>site-Origin(trip.Line.Code,trip.Direction);
        public bool OnPlatform=>trip.Feet.y==0;

        // Physical posts come in pairs on the original Ginza side of the
        // widened island. Leave room for shoulders and stair cheek walls.
        public static bool Pier(int row)=>Mathf.Abs(row) is not (3 or 4 or 5);
        const float Lane=.94f,Guard=1.54f,Switch=1.63f;
        static bool Clear(Vector3 p)
        {
            float x=Mathf.Abs(p.x),z=Mathf.Abs(p.z);
            if(z>Half-.88f || x>Rail-1.94f || p.y < -Rise || p.y>0)return false;
            if(p.y!=0 && p.y!=-Rise)
                return x<=Lane && z>Bottom && z<Top && Mathf.Abs(p.y-(z-Top)*.5f)<.003f;
            if(x<Guard && (p.y==0?z>Bottom-.39f && z<Top:z>Bottom && z<Top+.39f))return false;
            int i=Mathf.RoundToInt(z/5.4f);
            return !Pier(i) || Mathf.Abs(z-i*5.4f)>.63f ||
                p.x < -1.575f || p.x > .815f;
        }

        static string Edge(float x,string last)=>x>Switch?"M":x < -Switch?"G":last;
        internal static bool ValidWalker(TokyoLine line,Pose pose)
        {
            var p=pose.feet;
            return Mathf.Abs(pose.yaw)<1000000 && Clear(p) &&
                pose.direction==(p.y>=-Rise/2?1:-1) && Edge(p.x,line.Code)==line.Code;
        }

        static bool Sweep(Vector3 p,ref Vector3 q)
        {
            float z=Mathf.Abs(q.z),old=Mathf.Abs(p.z);
            bool step=p.y!=0 && p.y!=-Rise;
            bool enter=p.y==0?old>=Top && z<Top:old<=Bottom && z>Bottom;
            if(step || enter && Mathf.Abs(q.x)<=Lane)
            {
                if(Mathf.Abs(q.x)>Lane)return false;
                q.y=z>=Top?0:z<=Bottom?-Rise:(z-Top)*.5f;
            }
            return Clear(q);
        }

        internal void Move(Vector3 motion)
        {
            var p=Position;
            int steps=Mathf.Max(1,Mathf.CeilToInt(motion.magnitude/.08f));
            var dz=Vector3.forward*(motion.z/steps);
            var dx=Vector3.right*(motion.x/steps);
            for(int i=0;i<steps;i++)
            {
                var q=p+dz;
                if(Sweep(p,ref q))p=q;
                q=p+dx;
                if(Sweep(p,ref q))p=q;
            }
            int sign=p.y>=-Rise/2?1:-1;
            string code=Edge(p.x,trip.Line.Code);
            if(sign!=trip.Direction || code!=trip.Line.Code)
            {
                float phase=TimeFor(code,sign);
                trip.AkasakaEdge(code,sign,phase);
            }
            trip.Feet=Track(p);
        }

        // Preserve the headway when crossing the island. In a local ride
        // both doors are usually open together. Online, use the actual run.
        internal float TimeFor(string code,int sign)
        {
            if(trip.Line.Code==code && trip.Direction==sign)return trip.Time;
            if(trip.Shared)
            {
                var other=trip.Line.Network.Line(code);
                return other.Timetable.Phase(other.Index(Station),sign,trip.SyncSeconds);
            }
            float Offset(string line,int direction)=>(line=="G"?2:0)+(direction<0?12:0);
            return Mathf.Repeat(trip.Time+Offset(code,sign)-Offset(trip.Line.Code,trip.Direction),trip.Dwell+83);
        }

        public bool Meet(Pose peer)
        {
            if(trip.Akasaka!=this || trip.Riding || peer.riding || peer.stop!=trip.Index ||
                peer.direction!=trip.Direction || TokyoPresence.Line(trip.Line.Network,peer)!=trip.Line ||
                !TokyoPresence.Valid(trip.Line.Network,peer,trip.SyncSeconds))return false;
            for(int i=0;i<4;i++)
            {
                var q=peer;
                q.feet+=(i<2?Vector3.right:Vector3.forward)*((i&1)==0?.76f:-.76f);
                if(!ValidWalker(trip.Line,q) || !Clear((q.feet+peer.feet)*.5f))continue;
                trip.Feet=Track(q.feet);
                trip.Yaw=Mathf.DeltaAngle(0,peer.yaw);
                return true;
            }
            return false;
        }

        public Vector3 Camera(Vector3 target)
        {
            var p=Position;
            var start=p;
            var localEye=trip.Feet+Vector3.up*1.609f;
            var delta=target-localEye;
            int n=Mathf.Clamp(Mathf.CeilToInt(delta.magnitude/.065f),1,128);
            var result=localEye;
            for(int i=1;i<=n;i++)
            {
                var q=start+delta*((float)i/n);
                float eye=q.y+1.609f;
                q.y=p.y;
                if(!Sweep(p,ref q) || eye<q.y+.24f)break;
                p=q;
                q.y=Mathf.Min(q.y+2.07f,eye);
                result=Track(q);
            }
            return result;
        }

        public string GuideTo(string code,int sign)
        {
            if(code is not ("M" or "G") || sign is not (1 or -1) || trip.Riding)return "";
            var p=Position;
            float x=-Side(code)*2.68f,z=Mathf.Abs(p.z),end=Mathf.Sign(p.z);
            string Arrow(float a,float depth,float metres)
            {
                float bearing=Mathf.Atan2(a-p.x,end*depth-p.z)*Mathf.Rad2Deg;
                int k=Mathf.RoundToInt((bearing-trip.Yaw)/45f)&7;
                return "↑↗→↘↓↙←↖"[k]+" "+Mathf.CeilToInt(metres)+" m";
            }
            float landing=sign==1?Top+1:Bottom-1;
            if(!OnPlatform)return Arrow(0,z+sign*1.3f,Mathf.Abs(z-landing)*1.118f+2.68f);
            if(sign!=trip.Direction)
            {
                float approach=sign>0?Bottom-1:Top+1;
                float lane=Mathf.Sign(p.x)*2.23f;
                float distance=Mathf.Abs(z-approach)+Mathf.Abs(p.x)+15.42f;
                if(Mathf.Abs(p.x)<=.68f && (sign>0?z>=approach-.48f:z<=approach+.48f))
                    return Arrow(0,landing,distance);
                if(Mathf.Abs(z-approach)<.48f)
                    return Mathf.Abs(p.x)>.68f?Arrow(0,approach,distance):Arrow(0,landing,distance);
                return Arrow(Mathf.Abs(p.x)<1.65f && z>Bottom-1.6f && z<Top+1.6f?0:lane,approach,distance);
            }
            if(trip.Line.Code==code && Mathf.Abs(x-p.x)<1.24f)return "0 m";
            float across=Mathf.Abs(x-p.x);
            if(x*p.x<=0 || Mathf.Abs(p.x)<Switch)
            {
                if(z>Bottom-.8f && z<Top+.8f)
                {
                    float to=z<(Bottom+Top)*.5f?Bottom-1:Top+1;
                    return Arrow(p.x,to,across+Mathf.Abs(z-to));
                }
                float post=Mathf.Round(z/5.4f)*5.4f;
                if(Pier(Mathf.RoundToInt(z/5.4f)) && Mathf.Abs(z-post)<.85f)return Arrow(p.x,post+Mathf.Sign(z-post)*1.25f,across+1);
            }
            return Arrow(x,z,across);
        }
    }
}
