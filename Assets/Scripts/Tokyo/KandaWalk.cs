using UnityEngine;

namespace Shiosai
{
    // X runs south (away from the river), Z east toward Akihabara. The
    // two timetable tables run in opposite directions. Track 1 is the
    // westbound rapid and 4 the eastbound rapid, with locals between.
    public sealed class KandaWalk : ITransferWalk
    {
        public const float Outer=14.68f,Inner=1.84f,Island=8.26f,Stairs=64,Landing=72;
        readonly TokyoTrip trip;
        public static bool Available(TokyoLine line,TokyoStop stop)=>
            stop.Name=="御茶ノ水" && line.Code is "JC" or "JB";
        internal KandaWalk(TokyoTrip trip)=>this.trip=trip;
        public static float Rail(string code,int sign)=>code=="JC"?sign*Outer:-sign*Inner;
        public static int Number(string code,int sign)=>code=="JC"?(sign>0?1:4):(sign>0?3:2);
        public static int Axis(string code)=>code=="JC"?-1:1;
        public static int PlatformSide(string code,int sign)=>code=="JC"?sign:-sign;
        // Looking up the east stairs reverses left and right relative to
        // the west end. Keep the track pair in numerical order at both ends.
        public static (int first,int second,int arrow) BridgeSign(int island,int end)
        {
            int rapid=Number("JC",island);
            int local=Number("JB",-island);
            return (Mathf.Min(rapid,local),Mathf.Max(rapid,local),island*end);
        }

        public static (string name,string roman) TrackDestination(int track)=>track switch
        {
            1=>("四ツ谷","Yotsuya"), 2=>("水道橋","Suidōbashi"),
            3=>("秋葉原","Akihabara"), 4=>("神田","Kanda"),
            _=>throw new System.ArgumentOutOfRangeException(nameof(track))
        };
        public Vector3 Position=>Site(trip.Line.Code,trip.Direction,trip.Feet);
        public bool OnPlatform=>trip.Feet.y<.001f;
        public int Level=>OnPlatform?1:2;
        public int Bearing=>trip.Line.Code=="JC"?180:0;
        public static Vector3 Site(string code,int sign,Vector3 p)
            =>new(Rail(code,sign)+Axis(code)*p.x,p.y,Axis(code)*p.z);
        public static Vector3 Track(string code,int sign,Vector3 p)
            =>new(Axis(code)*(p.x-Rail(code,sign)),p.y,Axis(code)*p.z);
        public Vector3 Local(Vector3 p)=>Track(trip.Line.Code,trip.Direction,p);

        // Two-way circulation on each footbridge. A half circuit starts
        // between the 54 and 60 m columns and ends on the other platform.
        // Round the landings and take the 26 treads more slowly than the deck.
        static Vector3 Bridge(int end,int slot,float hour,out float yaw)
        {
            const float lane=.75f,bend=1.4f,arc=bend*Mathf.PI*.5f,steps=13.6f;
            float offset=slot switch {3=>17,4=>55,7=>26,_=>77};
            float phase=Mathf.Repeat((hour-11)*360+offset+(end<0?23:0),108);
            int direction=phase<54?1:-1;
            float half=phase<54?phase:phase-54;
            int side=half<27?-1:1;
            float cross=direction>0?77.65f:74.87f;
            float approach=cross-bend-Landing;
            float length=Island-bend+arc+approach+steps+7+lane*Mathf.PI*.5f;
            float along=Mathf.Abs(half-27)*length/27;
            float angle=Mathf.Clamp((along-Island+bend)/bend,0,Mathf.PI*.5f);
            float x=Mathf.Min(along,Island-bend)+bend*Mathf.Sin(angle);
            float z=cross-bend*(1-Mathf.Cos(angle));
            float run=along-(Island-bend+arc);
            z-=Mathf.Clamp(run,0,approach);
            run-=approach;
            z-=Mathf.Clamp01(run/steps)*(Landing-Stairs);
            run-=steps;
            z-=Mathf.Clamp(run,0,7);
            float turn=Mathf.Clamp((run-7)/lane,0,Mathf.PI*.5f);
            z-=lane*Mathf.Sin(turn);
            x=direction*(side*x+lane*Mathf.Cos(turn));
            yaw=direction*(90+(side*angle+turn)*Mathf.Rad2Deg);
            if(end<0)yaw=180-yaw;
            return new(x,Mathf.Clamp((z-Stairs)*.5f,0,4),end*z);
        }

        // Keep the same walkers when the player changes rail coordinates.
        public static Vector3 PassengerSite(int island,int slot,float hour,out float yaw,out bool walking)
        {
            walking=slot is 2 or 3 or 4 or 5 or 7 or 8;
            if(slot is 3 or 4 or 7 or 8)return Bridge(island,slot,hour,out yaw);
            if(walking)
            {
                // A full day contains a whole number of 216 m round trips.
                float phase=Mathf.Repeat(hour*(slot==2?360:432)+island*43+slot*17,216);
                yaw=phase<108?0:180;
                return new(island*(KandaWalk.Island+(slot==2?1.31f:-1.52f)),0,Mathf.PingPong(phase,108)-54);
            }
            (float offset,float z,float glance)=slot switch
            {
                0=>(3.32f,-5.51f,11f),
                1=>(-3.53f,-9.96f,-6f),
                _=>(3.14f,-25.24f,-9f)
            };
            yaw=island*Mathf.Sign(offset)*90+glance*island;
            return new(island*(KandaWalk.Island+offset),0,island*z);
        }

        static bool Clear(Vector3 p)
        {
            float x=Mathf.Abs(p.x),z=Mathf.Abs(p.z),dx=Mathf.Abs(x-Island);
            if(p.y>=4)
                return z>=Landing && z<=79.9f && x<=12.6f && (z>=72.65f || dx<=1.18f);
            if(p.y>0)return dx<=1.18f && z>Stairs && z<Landing;
            if(dx>4.48f || z>103.25f)return false;
            if(z>Stairs && z<Landing+.65f && dx<1.75f)return false;
            if(z<Stairs && dx<.49f && Mathf.Abs(z-Mathf.Round(z/6)*6)<.53f)return false;
            return true;
        }

        // Both route frames are legal in the centre aisle. Outside this band
        // the walk switches to the nearest track before a pose can be sent.
        static string Edge(float x,string current)=>x<6.44f?"JB":x>10.08f?"JC":current;

        internal static bool ValidWalker(TokyoLine line,Pose p)
        {
            float z=Mathf.Abs(p.feet.z);
            if(!Clear(p.feet) || p.feet.y<0 || p.feet.y>4 || Mathf.Abs(p.yaw)>=1000000)return false;
            if(p.feet.y==4)return true;
            if(p.feet.y>0 && Mathf.Abs((z-Stairs)*.5f-p.feet.y)>.012f)return false;
            float rail=Rail(line.Code,p.direction);
            return p.feet.x*rail>0 && Edge(Mathf.Abs(p.feet.x),line.Code)==line.Code;
        }

        static bool TryStep(Vector3 p,ref Vector3 q)
        {
            float z=Mathf.Abs(q.z),before=Mathf.Abs(p.z);
            bool stair=p.y is >0 and <4 || p.y==4 && z<Landing ||
                p.y==0 && before<=Stairs && z>Stairs && Mathf.Abs(Mathf.Abs(q.x)-Island)<=1.18f;
            if(stair)
            {
                if(Mathf.Abs(Mathf.Abs(q.x)-Island)>1.18f)return false;
                q.y=Mathf.Clamp((z-Stairs)*.5f,0,4);
            }
            if(p.y==4 && before>=Landing && z<Landing && !stair)return false;
            return Clear(q);
        }

        internal void Move(Vector3 offset)
        {
            int axis=Axis(trip.Line.Code);
            var p=Position;
            int n=Mathf.Max(1,Mathf.CeilToInt(offset.magnitude/.095f));
            var step=new Vector3(offset.x*axis,0,offset.z*axis)/n;
            for(int i=0;i<n;i++)
            {
                var q=p+step;
                if(!TryStep(p,ref q))
                {
                    q=p+Vector3.forward*step.z;
                    if(!TryStep(p,ref q))q=p;
                    var side=q+Vector3.right*step.x;
                    if(TryStep(q,ref side))q=side;
                }
                p=q;
            }
            if(p.y<4)
            {
                float x=Mathf.Abs(p.x);
                string code=Edge(x,trip.Line.Code);
                int sign=(p.x>0?1:-1)*(code=="JC"?1:-1);
                if(code!=trip.Line.Code || sign!=trip.Direction)
                {
                    int before=Bearing;
                    trip.KandaEdge(code,sign);
                    trip.Yaw=Mathf.DeltaAngle(0,trip.Yaw+before-Bearing);
                }
            }
            trip.Feet=Local(p);
        }

        // Both timetables keep running while walking across the island.
        internal float TimeFor(string code,int direction)
        {
            if(code==trip.Line.Code && direction==trip.Direction)return trip.Time;
            if(trip.Shared)
            {
                var line=trip.Line.Network.Line(code);
                return line.Timetable.Phase(line.Index("御茶ノ水"),direction,trip.SyncSeconds);
            }
            float offset=(Number(code,direction)-Number(trip.Line.Code,trip.Direction))*24;
            return Mathf.Repeat(trip.Time+offset,trip.Dwell+83);
        }

        public bool Meet(Pose peer)
        {
            if(trip.Kanda!=this || trip.Riding || trip.Seated || peer.riding ||
                TokyoPresence.Line(trip.Line.Network,peer)!=trip.Line || peer.stop!=trip.Index ||
                peer.direction!=trip.Direction || !TokyoPresence.Valid(trip.Line.Network,peer,trip.SyncSeconds))return false;
            // Preserve the exact stair tread and try both sides. Walking into
            // the closer handrail used to leave a guest directly on the host.
            bool stair=peer.feet.y is >0 and <4;
            for(int i=stair?2:0;i<4;i++)
            {
                Vector3 offset=(i<2?Vector3.forward:Vector3.right)*((i&1)==0?.85f:-.85f);
                var candidate=peer;
                candidate.feet+=offset;
                if(!ValidWalker(trip.Line,candidate) || !Clear(peer.feet+offset*.5f))continue;
                trip.Feet=Local(candidate.feet);
                trip.Yaw=Mathf.DeltaAngle(Bearing,peer.yaw);
                return true;
            }
            return false;
        }

        // Sweep the camera boom in station space. Reuse the stair transitions
        // so the camera can descend a flight without slipping through its side.
        public Vector3 Camera(Vector3 eye)
        {
            Vector3 start=Position,foot=start,target=trip.Feet+Vector3.up*1.609f;
            Vector3 end=Site(trip.Line.Code,trip.Direction,eye);
            int samples=Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(target,eye)/.065f),1,128);
            var result=target;
            for(int i=1;i<=samples;i++)
            {
                float fraction=i/(float)samples;
                var q=Vector3.Lerp(start,end,fraction);
                q.y=foot.y;
                if(!TryStep(foot,ref q))break;
                float y=Mathf.Lerp(target.y,eye.y,fraction);
                if(y<q.y+.24f)break;
                foot=q;
                // Allow for the hanging name boards and both gallery headers.
                q.y=Mathf.Min(y,q.y+2.09f);
                result=Local(q);
            }
            return result;
        }

        public string GuideTo(string code,int direction)
        {
            if(code is not ("JC" or "JB") || direction is not (1 or -1) || trip.Riding)return "";
            var p=Position;
            float rail=Rail(code,direction),island=Mathf.Sign(rail)*Island;
            float edge=rail+Mathf.Sign(island-rail)*2.83f;
            float end=Mathf.Sign(p.z),z=Mathf.Abs(p.z);
            bool across=p.x*rail<0;
            const float flight=8.94427f; // 8 m in plan, 4 m rise.
            string Arrow(float x,float depth,float distance)
            {
                float bearing=Mathf.Atan2(x-p.x,end*depth-p.z)*Mathf.Rad2Deg;
                int k=Mathf.RoundToInt((bearing-trip.Yaw-Bearing)/45f)&7;
                return "↑↗→↘↓↙←↖"[k]+" "+Mathf.CeilToInt(distance)+" m";
            }
            float finish=Mathf.Abs(edge-island);
            if(p.y==4)
            {
                float dx=Mathf.Abs(p.x-island);
                if(dx<1.04f)return Arrow(island,63,z-Landing+flight+finish);
                return Arrow(z<73?p.x:island,75,Mathf.Abs(75-z)+dx+3+flight+finish);
            }
            if(p.y>0)
            {
                float remaining=across?(1-p.y/4)*flight+6+2*Island+flight:p.y/4*flight;
                return Arrow(across?-island:island,across?75:63,remaining+finish);
            }
            float centre=Mathf.Sign(p.x)*Island;
            float lane=centre+Mathf.Sign(p.x-centre)*.8f;
            if(across)
            {
                float approach=Vector2.Distance(new(p.x,z),new(lane,63));
                return Arrow(z>63?p.x:lane,z>63?62:68,approach+1+2*flight+6+2*Island+finish);
            }
            if(Mathf.Abs(edge-p.x)<1.4f)return "0 m";
            float distance=Mathf.Abs(edge-p.x);
            if((edge-centre)*(p.x-centre)<0)
            {
                // Pass outside the stair case and steer around the closest post.
                if(z>63)return Arrow(p.x,62,z-62+distance);
                float post=Mathf.Round(z/6)*6;
                if(Mathf.Abs(z-post)<.78f)return Arrow(p.x,post+Mathf.Sign(z-post),distance+1);
            }
            return Arrow(edge,z,distance);
        }
    }
}
