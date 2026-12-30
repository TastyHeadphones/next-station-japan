using UnityEngine;
using UnityEngine.InputSystem;
using static Shiosai.Geometry;

namespace Shiosai
{
    public sealed partial class Journey
    {
        public TokyoNetwork Network1980 {get;private set;}
        public TokyoTrip Trip {get;private set;}
        public bool InTokyo {get;private set;}
        TokyoWorld city;
        Transform original;
        Commuter visitor;
        public bool ReadingMap=>InTokyo && Page==Page.Ride && Trip is {Riding:true,Seated:true} &&
            !overlayActive && (Application.isFocused || Application.isBatchMode) && Time.time>=waveUntil &&
            (Down(Key.B) || Gamepad.current?.dpad.up.isPressed==true);
        bool CityVisible => InTokyo || !Playing;
        public bool BenchPortrait=>Shoulder && Page==Page.Ride && !ReadingMap && SittingTogether;
        bool Overview => Page==Page.Atlas;
        TokyoLine selected;
        int start,sign=-1;
        Page prior;
        float routeScroll,stopScroll;

        void SetupCity()
        {
            Network1980=new TokyoNetwork();
            city=new TokyoWorld(transform,View);
            SetTitle();
        }

        void SetTitle()
        {
            ClearTicket();
            InTokyo=false;
            original.gameObject.SetActive(false);
            city.SetVisible(true);
            selected=Network1980.Line("M");
            start=selected.Index("大手町");sign=1;
            Trip=new TokyoTrip(selected,start,sign);
            hidden=false;
            if(visitor!=null)visitor.Body.gameObject.SetActive(false);
        }

        public void Visit(string route,string stop,int direction=1)
        {
            if(SharedClock && !InTokyo)return;
            var line=Network1980.Line(route);
            int index=line?.Index(stop)??-1;
            if(index<0)return;
            selected=line;start=index;sign=direction>=0?1:-1;
            ClearTicket();
            Trip=new TokyoTrip(line,index,sign);
            OpenWindow();
            walkingTour=false;
            sign=Trip.Direction;
            InTokyo=Playing=true;ThirdPerson=hidden=false;
            original.gameObject.SetActive(false);
            city.SetVisible(true);
            if(SharedClock)Trip.SyncTo(RailTime);
            else Clock=0;
            noticeUntil=0;
            Show(Page.Ride);
            CityView();
        }

        void OpenAtlas()
        {
            prior=Page;
            if(InTokyo){selected=Trip.Line;start=Trip.Index;sign=Trip.Direction;}
            routeScroll=Mathf.Clamp((Network1980.Lines.IndexOf(selected)-3)*47,0,1000);
            stopScroll=Mathf.Max(0,(start-4)*43);
            Show(Page.Atlas);
        }

        TokyoDoorStep doorStep;
        TokyoBenchMotion benchMotion;
        public bool CrossingDoor=>doorStep.Matches(Trip);

        void StartBenchMotion(Vector3 start,float yaw)
        {
            if(rig==null || Video.Motion<=0 || !InTokyo || Page!=Page.Ride || CrossingDoor || inspect>0)return;
            // The lens was projected into the curving JB car on the last
            // render. Work in that car's frame throughout the movement.
            var origin=Vector3.zero;
            var inverse=Quaternion.Inverse(KandaScene.CarPoint(Trip,ref origin,start.z));
            benchMotion.Begin(Trip,start,yaw,Shoulder,inverse*(rig.transform.position-origin),
                inverse*rig.transform.rotation);
        }

        void StartDoorStep(Vector3 start,float yaw,float pitch)
        {
            if(rig==null || Video.Motion<=0 || !InTokyo)return;
            doorStep=new TokyoDoorStep(Trip,start,yaw,pitch,Shoulder,rig.transform.position,rig.transform.rotation);
        }

        void CityInput(Gamepad pad,float dt)
        {
            if(OpenNextTicket(pad) || ArrivalPreviewInput(pad))return;
            if(Press(Key.M)||pad?.selectButton.wasPressedThisFrame==true){OpenAtlas();return;}
            if(Press(Key.H))hidden=!hidden;
            if(!CrossingDoor && (Press(Key.Tab)||pad?.buttonNorth.wasPressedThisFrame==true))ThirdPerson=!ThirdPerson;
            if(Press(Key.G)||pad?.leftShoulder.wasPressedThisFrame==true)waveUntil=Time.time+2.5f;
            if(!CrossingDoor && !SharedClock && (Press(Key.F)||pad?.buttonWest.wasPressedThisFrame==true))Trip.Skip();
            if(!CrossingDoor && Press(Key.R))Trip.Reverse();
            Vector2 mouse=Mouse.current?.delta.ReadValue()??Vector2.zero;
            var turn=Vector2.ClampMagnitude(mouse,230)*.106f+(pad?.rightStick.ReadValue()??Vector2.zero)*dt*146;
            turn.x+=((Down(Key.RightArrow)?1:0)-(Down(Key.LeftArrow)?1:0))*dt*102;
            turn.y+=((Down(Key.UpArrow)?1:0)-(Down(Key.DownArrow)?1:0))*dt*85;
            turn*=ReadingMap?0:AimRate;
            Trip.Yaw+=turn.x*Look;
            Trip.Pitch=Mathf.Clamp(Trip.Pitch-turn.y*Look,-70,74);
            if(city.WindowTime>=0)city.WindowTime+=dt;
            bool aboard=Trip.Riding;
            bool use=Press(Key.E)||pad?.buttonSouth.wasPressedThisFrame==true;
            if(CrossingDoor)
            {
                moving=doorStep.Walking;
                if(moving)step+=dt*9.4f;
            }
            else if(!ArrivalDoorInput(pad,use))
            {
                if(use)
                {
                    if(Trip.AtStairs){OpenAtlas();return;}
                    if(!TakeTicket())UseTokyoAction();
                }
                else
                {
                    Vector2 v=new((Down(Key.D)?1:0)-(Down(Key.A)?1:0),(Down(Key.W)?1:0)-(Down(Key.S)?1:0));
                    v=Vector2.ClampMagnitude(v+(pad?.leftStick.ReadValue()??Vector2.zero),1);
                    if(v.sqrMagnitude>.02f&&!Trip.Seated)
                    {
                        float d=Mathf.Min(dt,.08f)*(Down(Key.LeftShift)?4.87f:2.63f);
                        Vector3 old=Trip.Feet;
                        float yaw=Trip.Yaw,pitch=Trip.Pitch;
                        Trip.Walk(v,d);
                        if(aboard!=Trip.Riding)StartDoorStep(old,yaw,pitch);
                        moving=(old-Trip.Feet).sqrMagnitude>.000001f;
                        if(moving)step+=d*4.15f;
                    }
                }
            }
            ObserveTicket();
            ObserveFare();
            if(aboard&&!Trip.Riding&&Trip.Journeys>0)
            {
                bool stamped=journal.Collect(Trip);
                if(stamped)StoreJournal();
                Rider.CompleteJourney();Trip.Journeys=0;
                Save();Say(stamped?"newStamp":"complete");
            }
            if(!SharedClock)Trip.Advance(dt);
            TrackPlatforms();
        }

        void CityView()
        {
            city.Update(Trip,TimeOfDay,InTokyo?Clock:Time.timeAsDouble,Video.CrowdLimit);
            bool title=!InTokyo;
            if(title)
            {
                benchMotion=default;
                rig.Lens.FieldOfView=61;
                rig.transform.SetPositionAndRotation(new(-4.28f,1.48f,-31.25f),Quaternion.Euler(.5f,22+.59f*Mathf.Sin(Time.time*.133f),0));
            }
            else
            {
                rig.Lens.FieldOfView=PassengerFov;
                float sway=Trip.Riding?Trip.Speed*.00059f*Video.Motion:0;
                Vector3 target=Trip.Feet+Vector3.up*(Trip.Seated?1.198f:1.609f);
                Vector3 eye=target+new Vector3(Mathf.Sin(Time.time*2.3f)*sway,moving?.021f*Mathf.Sin(step*2)*Video.Motion:0,0);
                float roll=sway*16*Mathf.Sin(Time.time*2);
                var q=Quaternion.Euler(Trip.Pitch,Trip.Yaw,roll);
                bool reading=ReadingMap;
                if(BenchPortrait)
                    rig.Lens.FieldOfView=TokyoCarCamera.Portrait(Trip,Partner.Pose.feet.z,View.aspect,out eye,out q);
                else if(Shoulder && !reading)
                {
                    var arm=Trip.Riding?TokyoCarCamera.ShoulderAim(Trip,roll):q;
                    eye+=arm*new Vector3(.16f,.427f,Trip.Riding?-1.097f:-2.16f);
                    eye.y=Mathf.Clamp(eye.y,Trip.Feet.y+1.05f,Trip.Feet.y+(Trip.Riding?2.19f:2.61f));
                    if(Trip.Riding)eye=TokyoCarCamera.Resolve(Trip,target,eye);
                    else if(Trip.Hub!=null)eye=city.UnderSigns(Trip.Hub.Camera(eye));
                    else if(Trip.Central!=null)eye=Trip.Central.Camera(eye);
                    else if(Trip.West!=null)eye=Trip.West.Camera(eye);
                    else if(Trip.Akasaka!=null)eye=Trip.Akasaka.Camera(eye);
                    else if(Trip.Kanda!=null)eye=Trip.Kanda.Camera(eye);
                    else
                    {
                        eye.x=Trip.Side*Mathf.Clamp(Trip.Side*eye.x,1.75f,Trip.Width+1.5f);
                        eye.z=Mathf.Clamp(eye.z,-Trip.Half+.22f,Trip.Half-.22f);
                    }
                    // Keep the player's bearing when a corner or stair rail
                    // leaves too little space to frame the body. Resume the
                    // shoulder view as soon as the obstruction clears.
                    if((target-eye).sqrMagnitude<.55f*.55f)
                        eye=target;
                    else
                        q=Quaternion.LookRotation(target-eye-Vector3.up*.265f);
                }
                float facing=Trip.Seated?(Trip.Feet.x<0?90:-90):Trip.Yaw;
                var feet=Trip.Feet;
                // A new view, map, rejected seat, move or journey always
                // wins. Never keep stale interpolation across a camera cut.
                if(benchMotion.Active && (!benchMotion.Matches(Trip,Shoulder) || reading ||
                    BenchPortrait || CrossingDoor || Page!=Page.Ride || inspect>0 || Video.Motion<=0))
                    benchMotion=default;
                if(CrossingDoor)
                {
                    doorStep.Frame(Video.Motion,ref eye,ref q,out feet,out facing);
                    target=feet+Vector3.up*1.609f;
                }
                else if(benchMotion.Active)
                {
                    benchMotion.Frame(ref eye,ref q,target);
                    target=benchMotion.Target;
                    feet=benchMotion.Position;
                    facing=benchMotion.Facing;
                }
                if(reading || Shoulder || city.ReflectPassenger(Trip))
                {
                    visitor??=new Commuter(transform,Palette[Coat],Style);
                    visitor.InSaloon(Trip.Riding);
                    visitor.Dress(Palette[Coat],Style);
                    if(Trip.Riding)facing+=KandaScene.CarPoint(Trip,ref feet,feet.z).eulerAngles.y;
                    visitor.ReadMap(reading?Trip.Line:null,reading);
                    visitor.Thank(MyThankYou);
                    bool wave=Time.time<waveUntil || MySignalWave;
                    if(benchMotion.Active)visitor.PoseBench(feet,facing,benchMotion,wave);
                    else visitor.PoseTraveller(Trip,feet,facing,moving,wave);
                }
                if(benchMotion.Active)benchMotion.Advance(Time.deltaTime);
                if(visitor!=null)
                {
                    if(!reading && !Shoulder)visitor.ReadMap(null);
                    visitor.Body.gameObject.SetActive(reading || Shoulder&&(target-eye).sqrMagnitude>.16f);
                }
                if(Trip.Riding)q=KandaScene.CarPoint(Trip,ref eye,Trip.Feet.z)*q;
                if(reading)
                {
                    Vector3 offset=visitor.GuideCentre-eye;
                    q=Quaternion.LookRotation(offset);
                    float margin=Mathf.Max(.178f,.288f/Mathf.Max(.5f,View.aspect));
                    rig.Lens.FieldOfView=2*Mathf.Rad2Deg*Mathf.Atan(margin/offset.magnitude);
                }
                rig.transform.SetPositionAndRotation(eye,q);
            }
            city.KeepClear(rig.transform.position,true);
            if(online)foreach(var peer in peers.Values)
                if(peer.Visible && peer.Pose.riding && peer.Model!=null)
                    city.KeepClear(peer.Model.Body.position,false);
            sky.Set(rig.transform.position,Trip.TrainZ,TimeOfDay,city.BelowGround?0:Weather,Season,Clock,Trip);
            if(sky.Weather!=0)city.Shelter(Trip);
            if(!Silent)
            {
                AudioListener.volume=VolumeLevel;
                sound.City(Trip,city.BelowGround,sky.Weather,moving,step,!title&&Page==Page.Ride);
            }
        }

        void LateUpdate()
        {
            if(city==null)return;
            if(CityVisible && city.WaterVisible)city.Reflect(true,city.WaterLevel);
            // An exposed, dry deck has no mirror layer. Keep the river,
            // underground transfer halls and rain on outdoor platforms.
            else if(CityVisible && !Trip.Riding && Trip.Stop.Daylight && sky.Weather!=1 &&
                Trip.West?.Hall!=true && Trip.Central?.Hall!=true)
                city.Reflect(false,0);
            else city.Reflect(CityVisible&&!Trip.Riding&&(Trip.Hub!=null?!Trip.Hub.OnStairs:Trip.West!=null?!Trip.West.OnStairs:Trip.Central!=null?!Trip.Central.OnStairs:Trip.Akasaka!=null?Trip.Akasaka.OnPlatform:Trip.Feet.y<.2f),Trip.Feet.y);
            if(InTokyo && CityVisible && !ReadingMap && city.ReflectPassenger(Trip))
                city.ReflectWindows(Trip,visitor?.Body);
        }
    }
}
