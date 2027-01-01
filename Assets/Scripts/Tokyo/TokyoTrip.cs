using UnityEngine;

namespace Shiosai
{
    public enum PlatformCue { None, Wait, Opening, Approach, Board, Closing, Hold, Departing, Arriving }

    // The world advances past the occupied train. Coordinates therefore remain
    // precise even on the long main line and on repeated Yamanote circuits.
    public sealed class TokyoTrip
    {
        public TokyoLine Line {get;private set;}
        public OtemachiWalk Hub {get;private set;}
        public ShinjukuWalk West {get;private set;}
        public KandaWalk Kanda {get;private set;}
        public CentralWalk Central {get;private set;}
        public AkasakaWalk Akasaka {get;private set;}
        public ITransferWalk Transfer=>Akasaka!=null?Akasaka:Hub!=null?Hub:West!=null?West:Central!=null?Central:Kanda;
        internal double SyncSeconds=>lastSync;
        public bool InPassage => !Riding && (Hub!=null && !Hub.OnPlatform ||
            Kanda!=null && !Kanda.OnPlatform || Akasaka!=null && !Akasaka.OnPlatform ||
            Central!=null && (Central.Hall || Feet.z>0 && !Central.OnPlatform) ||
            West!=null && (West.Hall || Feet.z>0 && !West.OnPlatform));
        public int Index {get;private set;}
        public int Direction {get;private set;}
        public TokyoStop Stop => Line.Stops[Index];
        public int Target => Line.Neighbour(Index,Direction);
        public TokyoStop Next => Line.Stops[Target];
        public float Distance => Line.Metres(Index,Target);
        public float Time {get;private set;}
        public float Travel {get;private set;}
        public float Speed {get;private set;}

        // Equilibrium deflection of a freely suspended strap. Differentiate
        // the same half-cosine velocity profile used for train travel. Pitch
        // reverses under braking. A small lateral roll follows track distance.
        // Sampling the timetable also works after a seek or a shared late join.
        public Vector2 StrapAngles
        {
            get
            {
                if(!Riding || !Moving || Speed<=0)return default;
                float t=Time-Dwell,run=Run;
                float phase=Mathf.Clamp01(Mathf.Min(t,run-t)/Ramp);
                float acceleration=.34f*Mathf.PI*Mathf.Sin(Mathf.PI*phase);
                float pitch=Mathf.Atan(acceleration/9.81f)*Direction*(t<run*.5f?1:-1);
                float roll=(.014f*Mathf.Sin(Travel*.297f)+.008f*Mathf.Sin(Travel*.549f))*Mathf.Clamp01(Speed/12);
                return new(pitch,roll);
            }
        }
        public float TrainZ {get;private set;}
        internal const float HubDwell=43;
        internal static float DwellAt(TokyoStop stop)=>stop.Name is "新宿" or "東京" or "大手町"?HubDwell:31;
        public float Dwell => DwellAt(Stop);
        public int PlatformDirection {get;private set;}
        public int Side => SideAt(Stop,PlatformDirection);
        public int SideAt(TokyoStop s,int sign)=>AkasakaWalk.Available(Line,s)?AkasakaWalk.Side(Line.Code):KandaWalk.Available(Line,s)?
            KandaWalk.PlatformSide(Line.Code,sign):sign*(s.SidePlatforms?-1:1);
        // Shinjuku is our western turnback. Model the arriving train crossing
        // to track 5 before the station comes into view. Riders, new arrivals
        // and walkers from the west gates then see one train on the same edge.
        public int ApproachDirection => Line.Code=="S" && Next.Name=="新宿"?1:Direction;
        public TokyoLayout Layout => TokyoLayout.At(Line,Stop);
        public float Width => Layout.Width;
        public float Mid => 1.62f+Width*.5f;
        internal float PassingTrack => Stop.SidePlatforms?Direction*3.92f:Side*Mid*2;
        public float Half => LengthAt(Stop);
        public float LengthAt(TokyoStop stop) => AkasakaWalk.Available(Line,stop)?AkasakaWalk.Half:stop.Name=="大手町"?OtemachiPlan.Find(Line.Code,Direction).Half:Line.HalfLength;
        public float DoorOpen => DoorsAt(Time);
        public bool Boarding => DoorOpen>.97f && TrainZ==0;
        public bool Moving => Time>=Dwell;
        public bool Closing=>!Moving && Remaining<5;
        // The timetable already counts down to the next arrival while the
        // old train is moving away. Use the active track's actual footprint
        // and signed displacement, including a reversed platform view.
        PlatformCue PassingTrain=>Mathf.Abs(TrainZ)>Half+Line.Cars*Line.CarLength*.5f?PlatformCue.Wait:
            Shared && !Through(Line,Index)?(Time-Dwell>Wait*.5f?PlatformCue.Arriving:PlatformCue.Departing):
            TrainZ*Direction>0 || TrainZ==0 && Time-Dwell<Wait*.5f?PlatformCue.Departing:PlatformCue.Arriving;
        public PlatformCue AtPlatform=>Riding || InPassage?PlatformCue.None:
            Moving?PassingTrain:Closing?PlatformCue.Closing:!Boarding?PlatformCue.Opening:
            Prompt==Action.Board?PlatformCue.Board:PlatformCue.Approach;
        public bool Riding, Seated;
        public int Journeys;
        public Vector3 Feet;
        public float Yaw,Pitch;
        static float PeakAt(TokyoLine line,float distance)=>Mathf.Min(line.National?24.5f:17.5f,Mathf.Sqrt(distance*.675f));
        public float Peak => PeakAt(Line,Distance);
        float Ramp => Peak/.68f;
        public float Run => Distance/Peak+Ramp;
        public float Remaining => Moving?(Riding?Run:Wait)-Time+Dwell:Dwell-Time;
        double? service;
        double lastSync;
        public bool Shared {get;private set;}
        public double RunStart => service ?? Line.Timetable.Arrival(Index,Direction,lastSync);
        float Wait=>Shared?(float)Line.Timetable.Interval-Dwell:83;
        public float FromZ => -Direction*Travel;
        public float ToZ => Direction*(Distance-Travel);
        public float Stair => Layout.Flight(Feet.z);
        public float Edge => Mathf.Abs(Feet.x)-1.62f;
        public float DoorGap => Mathf.Abs(Feet.z-Line.DoorNear(Feet.z));
        public bool AtStairs => Hub==null && !InPassage && !Riding && Mathf.Abs(Feet.y-4)<.1f;

        public TokyoTrip(TokyoLine line,int index,int direction)
        {
            Line=line;Index=index;Direction=direction;
            if(Target<0)Direction=-Direction;
            Arrive();
        }

        void EnterStation()
        {
            Akasaka=AkasakaWalk.Available(Line,Stop)?new AkasakaWalk(this):null;
            Central=CentralWalk.Available(Line,Stop)?new CentralWalk(this):null;
            Hub=Stop.Name=="大手町"?new OtemachiWalk(this):null;
            Kanda=KandaWalk.Available(Line,Stop)?new KandaWalk(this):null;
            West=ShinjukuWalk.Available(Line,Stop)?new ShinjukuWalk(this):null;
        }

        public void Arrive()
        {
            PlatformDirection=Direction;
            EnterStation();
            Time=5;Travel=TrainZ=Speed=0;
            Feet=new Vector3(Side*3.98f,0,Line.DoorNear(-Direction*5.4f)-Direction*.91f);
            Yaw=Side>0?-60:60;
            if(Direction<0)Yaw=180-Yaw;
            if(Hub!=null && Line.Code=="M")Yaw=-Direction*(Direction>0?1.45f:1.68f);
            Pitch=2;
        }

        public void Reverse()
        {
            if(Riding||Transfer!=null||Line.Neighbour(Index,-Direction)<0)return;
            Direction=-Direction; Arrive();
        }

        // Ordinary stations use train-relative metres. The deck continues
        // under the upper landing, so an X/Z match alone can miss by a storey.
        public bool TryMeetPlatform(Pose walker)
        {
            if(Riding || Seated || Transfer!=null || walker.riding || walker.stop!=Index ||
                walker.direction!=Direction || TokyoPresence.Line(Line.Network,walker)!=Line ||
                !TokyoPresence.Valid(Line.Network,walker,lastSync) || Mathf.Abs(walker.yaw)>1000000)return false;
            int side=walker.feet.x>0?1:-1;
            // Passengers who alight after a turnback leave on the arrival
            // side even though their next departure has already reversed.
            int edge=Direction;
            if(SideAt(Stop,edge)!=side)
            {
                if(Through(Line,Index))return false;
                edge=-Direction;
            }
            var layout=Layout;
            float mid=Mid;
            bool Clear(Vector3 p)=>p.x*side>=1.939f && p.x*side<=1.62f+layout.Width-.329f &&
                Mathf.Abs(p.z)<=Line.HalfLength-.729f &&
                CentralWalk.PlatformClear(Line,false,layout,p.x*side-mid,p.z,p.y,.3f);
            if(!Clear(walker.feet))return false;
            bool raised=walker.feet.y>0,landing=walker.feet.y>=4;
            float bearing=Mathf.DeltaAngle(0,walker.yaw);
            // Follow one metre behind if possible. Trace the entire offset
            // so a rail, column or ticket gate cannot separate the two riders.
            for(int i=0;i<32;i++)
            {
                int spoke=(i%2==0?-1:1)*((i%16+1)/2);
                var step=Quaternion.Euler(0,bearing+spoke*22.5f,0)*Vector3.back*(i<16?.1f:.065f);
                for(int j=1;j<=10;j++)
                {
                    var p=walker.feet+step*j;
                    if(raised)
                    {
                        p.y=Mathf.Clamp((Mathf.Abs(p.z)-layout.Flight(p.z))*.5f,0,4);
                        if(p.y==0 || (p.y==4)!=landing)break;
                    }
                    if(!Clear(p))break;
                    if(j<10)continue;
                    PlatformDirection=edge;
                    Feet=p;
                    Yaw=bearing;
                    Pitch=2;
                    if(Shared)AlignTurnback();
                    return true;
                }
            }
            return false;
        }

        internal void JoinPlatform(string code,int direction,string station="大手町")
        {
            Line=Line.Network.Line(code);
            Index=Line.Index(station);
            Direction=PlatformDirection=direction;
            Time=5;
            Travel=TrainZ=Speed=0;
        }

        // Opposing trains run half a service interval apart. Crossing an island
        // changes the active track, preserving the visible phase of both trains.
        internal float OppositeTime => Shared && Transfer!=null?
            Line.Timetable.Phase(Index,-Direction,lastSync):Mathf.Repeat(Time+(Wait+Dwell)*.5f,Wait+Dwell);
        internal static float DoorsAt(float time,float dwell) => Mathf.SmoothStep(0,1,Mathf.Min(time-.7f,dwell-1.2f-time)/1.6f);
        internal float DoorsAt(float time) => DoorsAt(time,Dwell);
        internal float OffsetAt(float time,int direction)
        {
            // The platform and the passenger inside the car share a curve.
            if(Shared && Line.Neighbour(Index,direction)>=0)return SharedOffset(Line,Index,direction,time,out _);
            float t=Mathf.Max(0,time-Dwell);
            float part=Mathf.Min(t,Wait-t);
            return direction*(t<Wait*.5f?1:-1)*(.475f*part*part);
        }

        internal static bool Through(TokyoLine line,int index)=>
            line.Neighbour(index,1)>=0 && line.Neighbour(index,-1)>=0;

        // A boarded passenger still names the preceding stop during approach.
        // Train and avatar rendering use the same frame on either side of arrival.
        internal int OtemachiIndex=>Hub!=null?Index:Target;
        internal float OtemachiZ=>Hub!=null?FromZ:ToZ;
        internal bool OverlapsOtemachi(float offset)=>
            Mathf.Abs(offset)<=OtemachiPlan.Find(Line.Code,Direction).Half+Line.Cars*Line.CarLength*.5f;
        public bool OtemachiInView=>Shared && (Hub!=null || Riding && Next.Name=="大手町") &&
            (!InPassage || Mathf.Abs(Feet.z)<Half+24) && OverlapsOtemachi(OtemachiZ);

        // The braking curve is the time reverse of acceleration. Use the
        // incoming leg's length for braking and the outgoing one on departure.
        internal static float SharedOffset(TokyoLine line,int station,int direction,float phase,out bool incoming)
        {
            float interval=(float)line.Timetable.Interval,dwell=DwellAt(line.Stops[station]);
            incoming=phase>(interval+dwell)*.5f;
            // At a turnback the arriving car comes from the same neighbour
            // as the departing car goes to. Both offsets have the same sign.
            int step=incoming && line.Neighbour(station,-direction)>=0?-direction:direction;
            float elapsed=incoming?interval-phase:phase-dwell;
            float distance=line.Metres(station,line.Neighbour(station,step));
            return step*DistanceAt(line,elapsed,distance);
        }

        internal Vector3 OtemachiTrain(int direction,out double arrival,out float phase)
        {
            int station=OtemachiIndex;
            arrival=Line.Timetable.Arrival(station,direction,lastSync);
            phase=(float)(lastSync-arrival);
            float offset=SharedOffset(Line,station,direction,phase,out bool incoming);
            if(incoming)arrival+=Line.Timetable.Interval;
            // The train carrying the viewer is the origin, even if its
            // floating-point position rounds across a timetable boundary.
            if(Riding && direction==Direction)return Vector3.zero;
            var deck=OtemachiPlan.Find(Line.Code,Direction);
            var other=OtemachiPlan.Find(Line.Code,direction);
            float x=deck.Local(other.Origin).x+deck.Mid*(deck.Pair?-1:1)*(Direction-direction);
            return new Vector3(x,0,OtemachiZ+offset);
        }

        internal void AkasakaEdge(string code,int sign,float phase)
        {
            JoinPlatform(code,sign,AkasakaWalk.Station);
            Time=phase;
            TrainZ=OffsetAt(phase,sign);
        }

        internal void KandaEdge(string code,int sign)
        {
            float time=Kanda.TimeFor(code,sign);
            JoinPlatform(code,sign,"御茶ノ水");
            Time=time;
            TrainZ=OffsetAt(time,sign);
        }

        internal void ChangeEdge()
        {
            Time=OppositeTime;
            Direction=PlatformDirection=-Direction;
            TrainZ=OffsetAt(Time,Direction);
            Speed=0;
        }

        // A through rider keeps the edge they arrived on when the train
        // reverses. Direct visitors and late joins must open those same doors.
        // The S train already crosses to its departure edge before Shinjuku.
        void AlignTurnback()
        {
            if(PlatformDirection!=Direction || West!=null || Line.Neighbour(Index,-Direction)>=0)return;
            PlatformDirection=-Direction;
            // Keep an existing walker in the same place on the mirrored deck.
            // Car coordinates, including the side of a bench, never reverse.
            if(Riding)return;
            Feet.x=-Feet.x;
            Yaw=-Yaw;
        }

        // An online passenger waiting on the platform sees the latest service.
        // A boarded passenger keeps their own run even on legs longer than one headway.
        public void SyncTo(double now,float dt=0)
        {
            if(!double.IsFinite(now))return;
            AlignTurnback();
            Shared=true;
            lastSync=now;
            if(!Riding)
            {
                service=null;
                Hub?.Carry(dt);
                West?.Carry(dt);Central?.Carry(dt);
                Time=Line.Timetable.Phase(Index,Direction,now);
                Travel=0;
                TrainZ=OffsetAt(Time,Direction);
                float time=Time-Dwell;
                Speed=Moving?Mathf.Min(17,Mathf.Min(time,Wait-time)*.95f):0;
                return;
            }
            // A late join first synchronizes the platform, where the nearest
            // train may already be many metres away. Once aboard, the car is
            // the origin even when rendezvous skips the entire dwell.
            TrainZ=0;
            service??=Line.Timetable.Arrival(Index,Direction,now);
            // Cap catch-up work after system sleep. A stale ride can resume at a platform.
            for(int i=0;i<128;i++)
            {
                float duration=Dwell+Run;
                Time=Mathf.Max(0,(float)(now-service.Value));
                if(!Moving){Travel=TrainZ=Speed=0;return;}
                if(!Advance(0))return;
                service+=duration;
            }
            Riding=Seated=false;
            Arrive();
            SyncTo(now);
        }

        internal void AnchorRun(double arrival)=>service=arrival;

        public bool Rendezvous(double now,double arrival)
        {
            if(!double.IsFinite(now) || !double.IsFinite(arrival) ||
               now-arrival < -1 || now-arrival>Dwell+Run+2 ||
               System.Math.Abs(Line.Timetable.Arrival(Index,Direction,arrival+.1)-arrival)>.05)
                return false;
            service=arrival;
            Riding=true; Seated=false;
            Feet=new Vector3(0,0,Line.DoorNear(-4));
            Yaw=0;
            SyncTo(now);
            return true;
        }

        public void LeaveGroup()
        {
            if(!Riding && Time>=Dwell+83)Time=0;
            Shared=false;service=null;
        }

        public void Skip()
        {
            if(Shared)return;
            if(!Riding){ Time=3;TrainZ=Speed=0;return; }
            if(!Moving)Time=Dwell-.1f;
            else if(Remaining>8)Time=Dwell+Run-8;
            else Time=Dwell+Run;
        }

        // Integrate a half-cosine velocity curve analytically, including braking.
        public float Path(float t)=>DistanceAt(Line,t,Distance);
        static float DistanceAt(TokyoLine line,float t,float distance)
        {
            if(t<=0)return 0;
            float peak=PeakAt(line,distance),ramp=peak/.68f,run=distance/peak+ramp;
            if(t>=run)return distance;
            if(t>run-ramp)return distance-DistanceAt(line,run-t,distance);
            if(t>=ramp)return peak*(t-ramp*.5f);
            return peak*.5f*(t-ramp/Mathf.PI*Mathf.Sin(Mathf.PI*t/ramp));
        }

        public bool Advance(float dt)
        {
            if(!Riding){Hub?.Carry(dt);West?.Carry(dt);Central?.Carry(dt);}
            Time+=dt;
            if(!Moving)return false;
            float t=Time-Dwell;
            if(!Riding)
            {
                if(t>=Wait){Time=Speed=TrainZ=0;return false;}
                float part=Mathf.Min(t,Wait-t);
                Speed=Mathf.Min(17,part*.95f);
                TrainZ=OffsetAt(Time,Direction);
                return false;
            }
            if(Time>=Dwell+Run)
            {
                PlatformDirection=ApproachDirection;
                Index=Target;
                EnterStation();
                if(Target<0)Direction=-Direction;
                Time=Travel=TrainZ=Speed=0;
                Journeys++;
                return true;
            }
            Travel=Path(t);
            Speed=Peak*.5f*(1-Mathf.Cos(Mathf.PI*Mathf.Clamp01(Mathf.Min(t,Run-t)/Ramp)));
            return false;
        }

        public float SeatSide=>Mathf.Sign(Feet.x+.32f*Mathf.Sin(Yaw*Mathf.Deg2Rad));

        public Action Prompt
        {
            get
            {
                if(InPassage)return Action.None;
                if(!Riding)
                    return Boarding && Edge<2.6f && DoorGap<1.38f && Feet.y<.1f?Action.Board:Action.None;
                if(Seated)return Action.Stand;
                if(Boarding && DoorGap<1.22f && Feet.x*Side>-.66f)return Action.Leave;
                float local=Mathf.Abs(Feet.z-Line.Centre(Line.Car(Feet.z)));
                return DoorGap>1.12f && local<Line.CarLength*.5f-2.3f &&
                    !TokyoPassengers.Occupied(Line,Feet.z,SeatSide)?Action.Sit:Action.None;
            }
        }

        public Action Use()
        {
            Action a=Prompt;
            switch(a)
            {
                case Action.Board:
                    Feet=new Vector3(.28f*Side,0,Line.DoorNear(Feet.z));
                    if(Shared)service=RunStart;
                    Riding=true;Yaw=Line.Centre(Line.Car(Feet.z))>=Feet.z?0:180; Pitch=2;break;
                case Action.Leave:
                    Feet=new Vector3(2.77f*Side,0,Line.DoorNear(Feet.z));
                    Riding=false;service=null;Yaw=Side*90;Pitch=0;break;
                case Action.Sit:
                    float s=SeatSide;
                    Feet.x=.988f*s; Seated=true;Yaw=-s*90;Pitch=1;break;
                case Action.Stand:Seated=false;Feet.x=0;break;
            }
            return a;
        }

        public void Walk(Vector2 input,float amount)
        {
            if(Seated)return;
            var p=Feet+Quaternion.Euler(0,Yaw,0)*new Vector3(input.x,0,input.y)*amount;
            if(Riding)
            {
                if(p.x*Side>1.15f && Prompt==Action.Leave){Use();return;}
                p.z=Mathf.Clamp(p.z,-Line.Cars*Line.CarLength*.5f+1.62f,Line.Cars*Line.CarLength*.5f-1.62f);
                float local=Mathf.Abs(p.z-Line.Centre(Line.Car(p.z)));
                float width=local>Line.CarLength*.5f-.9f?.36f:Mathf.Abs(p.z-Line.DoorNear(p.z))<.74f?1.11f:.59f;
                p.x=Mathf.Clamp(p.x,-width,width);
            }
            else
            {
                if(Central!=null && Central.TryHall(p-Feet))return;
                if(West!=null && West.TryHall(p-Feet))return;
                if(p.x*Side<1.94f && Prompt==Action.Board){Use();return;}
                if(Akasaka!=null){Akasaka.Move(p-Feet);return;}
                if(Kanda!=null){Kanda.Move(p-Feet);return;}
                if(Hub!=null){Hub.Move(p-Feet);return;}
                p.x=Side*Mathf.Clamp(p.x*Side,1.94f,1.62f+Width-.33f);
                p.z=Mathf.Clamp(p.z,-Half+.73f,Half-(West!=null && Feet.y>=3.99f?.1f:.73f));
                var layout=Layout;
                float x=p.x*Side-Mid, oldX=Feet.x*Side-Mid;
                float depth=Mathf.Abs(p.z)-layout.Flight(p.z);
                float prev=Mathf.Abs(Feet.z)-layout.Flight(Feet.z);
                void Avoid(float dx,float z,float rx,float rz)
                {
                    if(Mathf.Abs(x-dx)>=rx || Mathf.Abs(p.z-z)>=rz)return;
                    if(Mathf.Abs(oldX-dx)>=rx){p.x=Feet.x;x=oldX;}
                    else {p.z=Feet.z;depth=prev;}
                }

                // The stair enclosure separates three walkable surfaces. Enter from
                // a landing only, never sideways through a rail or under the risers.
                float sign=Mathf.Sign(p.z);
                if(Feet.y>0 || (prev<=0 && depth>0 && Mathf.Abs(x)<=1.08f))
                {
                    if(depth<9.06f && Mathf.Abs(x)>1.08f)
                    {
                        if(prev>=9.06f){depth=prev;p.z=Feet.z;}
                        else {x=oldX;p.x=Feet.x;}
                    }
                    p.y=Mathf.Clamp01(depth/8)*4;
                    if(p.y>=4 && !(sign>0 && (West!=null && Line.Code=="S" || Central!=null && Line.Code=="JO")))
                    {
                        for(int i=-2;i<=2;i++)Avoid(1.175f*i,sign*(layout.Flight(p.z)+12),.37f,.77f);
                        // The ticket window and the area behind its counter.
                        if(layout.Kiosk!=0)Avoid((Central!=null?Side:1)*(layout.Width*.5f-1.1f),sign*(layout.Flight(p.z)+14.6f),1.33f,3.59f);
                    }
                }
                else
                {
                    Avoid(0,sign*(layout.Flight(p.z)+4.55f),1.72f,4.55f);
                    if(depth<-1)
                    {
                        float post=Mathf.Round(p.z/5.4f)*5.4f;
                        if(Mathf.Abs(post)<layout.Flight(post)-1)
                        {
                            Avoid(-layout.Posts,post,.68f,.66f);
                            if(layout.Posts>0)Avoid(layout.Posts,post,.68f,.66f);
                        }
                        if(layout.Kiosk!=0)Avoid(0,layout.Kiosk,1.09f,2.06f);
                    }
                }
            }
            if((West!=null || Central!=null) && Line.Code=="M" && !Riding && p.y<.001f &&
                p.x*Side>Mid+Width*.5f-2.6f)
            {
                p.x-=2*Side*Mid;
                ChangeEdge();
            }
            Feet=p;
        }
    }
}
