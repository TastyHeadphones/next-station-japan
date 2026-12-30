using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Unity.Cinemachine;
using TMPro;
using static Shiosai.Geometry;

namespace Shiosai
{
    public enum Page { Title, Ride, Pause, Options, Languages, Together, Chat, Board, Atlas, Other, Journal, Graphics, Signals, Tickets, Passenger, Album }

    public sealed partial class Journey : MonoBehaviour
    {
        public Page Page { get; private set; }
        public Passenger Rider { get; private set; }
        public Words Text { get; private set; }
        public double Clock { get; private set; }
        public Line.State Train => Line.At(Clock);
        public int Weather, Season, Hour, Coat, Style;
        public float VolumeLevel = .65f, Look = 1;
        public bool Silent { get; private set; }
        string[] arguments;
        RidePreferences prefs;
        public static bool RequestsSilence(string[] args)=>args!=null &&
            Array.Exists(args,arg=>string.Equals(arg,"-noaudio",StringComparison.OrdinalIgnoreCase));

        public bool ThirdPerson, Playing;
        // A temporary passenger-eye view for reading signs and paper maps.
        // Keep the chosen camera mode, seat and graphics settings intact.
        float inspect;
        bool Shoulder=>ThirdPerson && inspect<=0;
        float PassengerFov=>Mathf.Lerp(Video.FieldOfView-(Shoulder?2:0),21,inspect);
        float AimRate=>Mathf.Tan(PassengerFov*Mathf.Deg2Rad*.5f)/
            Mathf.Tan((Video.FieldOfView-(Shoulder?2:0))*Mathf.Deg2Rad*.5f);

        void CloseLook(Gamepad pad)
        {
            if(Page!=Page.Ride || overlayActive || !Application.isFocused && !Application.isBatchMode)
            {
                inspect=0;
                return;
            }
            bool held=Down(Key.Z) || Mouse.current?.rightButton.isPressed==true || pad?.leftTrigger.isPressed==true;
            inspect=Mathf.MoveTowards(inspect,held?1:0,Time.unscaledDeltaTime*5.8f);
        }
        // Rolling the focus ring during a close look is a temporary override.
        // Never write it into a saved setup, or send it to other passengers.
        int focusOverride=-1;
        float wheelReady;
        public float LensDistance=>sky.FocusDistance;

        void FocusLens(Gamepad pad)
        {
            bool inspectNow=Page==Page.Ride && inspect>0 && !overlayActive && !ReadingMap;
            if(!inspectNow)focusOverride=-1;
            else
            {
                int tick=0;
                float wheel=Mouse.current?.scroll.ReadValue().y??0;
                if(Mathf.Abs(wheel)>.01f && Time.unscaledTime>=wheelReady)
                {
                    tick=wheel>0?1:-1;
                    wheelReady=Time.unscaledTime+.07f;
                }
                if(Press(Key.RightBracket) || pad?.dpad.right.wasPressedThisFrame==true)tick=1;
                if(Press(Key.LeftBracket) || pad?.dpad.left.wasPressedThisFrame==true)tick=-1;
                if(tick!=0)
                {
                    int start=focusOverride<0?Video.focus:focusOverride;
                    // From the all-sharp view, either direction can engage the lens.
                    if(start==0 && tick<0)start=VideoSettings.Distances.Length;
                    focusOverride=Mathf.Clamp(start+tick,0,VideoSettings.Distances.Length-1);
                }
            }
            float distance=focusOverride<0?Video.FocusMetres:VideoSettings.Distances[focusOverride];
            // Preserve the full printed route guide and the portrait preview.
            sky.Focus(ReadingMap || Page==Page.Passenger?0:distance,Video.FStop,rig.Lens.FieldOfView);
        }

        public Vector3 Position => Rider.World(Train);
        const int DayRate=10;
        public float TimeOfDay => (Atmosphere.Start[Hour] + (float)(Clock*DayRate/3600.0)) % 24;
        public Camera View { get; private set; }
        public Transform Car => carriage.Body;
        public int Wait => Mathf.CeilToInt(Line.NextTrain(Clock,Rider.Station,out _));

        readonly Station[] stations = new Station[3];
        Carriage carriage;
        CinemachineCamera rig;
        Atmosphere sky;
        float step, waveUntil, noticeUntil;
        string notice;
        bool moving, hidden;
        Page back;
        static Keyboard Keys => Keyboard.current;
        static bool Press(Key key) => Keys!=null && Keys[key].wasPressedThisFrame;
        static bool Down(Key key) => Keys!=null && Keys[key].isPressed;
        bool online;
        string steamLanguage;

        void Awake()
        {
            // Apply launch options before the demo and offline network paths
            // can return. Silence belongs to this process, not the save file.
            arguments=Environment.GetCommandLineArgs();
            Silent=RequestsSilence(arguments);
            Application.runInBackground=true;
            InitNetwork();
            prefs=new RidePreferences(localTest);
            Text=new Words(steamLanguage,prefs);
            Weather=Mathf.Clamp(prefs.GetInt("Weather"),0,3);
            Season=Mathf.Clamp(prefs.GetInt("Season"),0,3);
            Hour=Mathf.Clamp(prefs.GetInt("Hour"),0,3);
            LoadPassenger();
            Look=prefs.GetFloat("Look",1f);
            VolumeLevel=Silent?0:prefs.GetFloat("Sound",.64f);
            if(!Silent)AudioListener.volume=VolumeLevel;
            View=Camera.main;
            var brain=View.gameObject.AddComponent<CinemachineBrain>();
            brain.UpdateMethod=CinemachineBrain.UpdateMethods.LateUpdate;
            rig=Root("Passenger camera",transform).gameObject.AddComponent<CinemachineCamera>();
            rig.Lens.NearClipPlane=.043f;
            rig.Lens.FarClipPlane=400;
            Surface=new Material(Resources.Load<Shader>("Railway"));
            Pane=new Material(Resources.Load<Shader>("Pane"));
            Tailor=new PassengerTailor();
            Signs=TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("Shiosai800"));
            TMP_Settings.defaultFontAsset=Signs;
            sky=new Atmosphere(View,FindAnyObjectByType<Light>(),FindAnyObjectByType<Volume>());
            original=Root("Shiosai",transform);
            new Landscape(original);
            for(int i=0;i<3;i++) stations[i]=new Station(original,i);
            carriage=new Carriage(original);
            Rider=NewRider();
            Clock=5;
            PrepareHud();
            InitLife();
            SetupCity();
            InitVideo();
            LoadJournal();
            Show(Page.Title);
            UpdateView();
            StartNetwork();
        }

        Passenger NewRider()
        {
            int bits=prefs.GetInt(Profile("Stamps")),trips=prefs.GetInt(Profile("Journeys"));
            // Masking -1 or clamping a damaged count would publish permanent
            // maxima to Steam. Let a good local sibling or Cloud record survive.
            if(!Passenger.ValidStamps(bits))bits=0;
            if(!Passenger.ValidJourneys(trips))trips=0;
            // Home and Begin replace the passenger, even during a failed
            // local merge. Keep the pending gains in this Steam session so
            // an offline retry cannot overwrite them with stale preferences.
            if(progress?.Passport==ProgressSyncState.LocalFailure && Rider!=null)
            {
                if(Passenger.ValidStamps(Rider.Stamps))bits|=Rider.Stamps;
                if(Passenger.ValidJourneys(Rider.Journeys))trips=Math.Max(trips,Rider.Journeys);
            }
            return new Passenger {Stamps=bits,Journeys=trips};
        }

        void StagePassport(System.Action<string,int> write)
        {
            string stamps=Profile("Stamps"),journeys=Profile("Journeys");
            int bits=prefs.GetInt(stamps),trips=prefs.GetInt(journeys);
            // Keep the last unreadable integers locally, in this profile only.
            // Do not touch preferences just because a save was opened.
            // Stage both backups first so a failed backup leaves both originals.
            if(!Passenger.ValidStamps(bits))write(stamps+".invalid",bits);
            if(!Passenger.ValidJourneys(trips))write(journeys+".invalid",trips);
            write(stamps,Rider.Stamps);
            write(journeys,Rider.Journeys);
        }

        public void Begin()
        {
            if(SampleTrip.Active)return;
            ClearTicket();
            InTokyo=false;
            if(visitor!=null)visitor.Body.gameObject.SetActive(false);
            city.SetVisible(false);original.gameObject.SetActive(true);
            sound?.Attach(Car);
            Rider=NewRider();
            Clock=3;
            Playing=true;
            ThirdPerson=false; hidden=false;
            noticeUntil=0;
            Show(Page.Ride);
        }

        public void Home()
        {
            StopNetwork();
            Playing=false;
            Clock=5;
            Rider=NewRider();
            SetTitle();
            Show(Page.Title);
        }

        public void Show(Page next)
        {
            if(next==Page.Other && SampleTrip.Active || next==Page.Together && (SampleTrip.Solo || TokyoNetwork.Demo))return;
            if(next!=Page.Ride)inspect=0;
            if(Page==Page.Journal || next==Page.Journal)SetDemoOffer(next==Page.Journal);
            if(Page==Page.Album && next!=Page.Album)CloseRoll();
            if(Page==Page.Tickets && next!=Page.Tickets && Journey11Page!=0)PreviewJourney11(0);
            if(next==Page.Album)OpenRoll();
            if(Page==Page.Passenger && next!=Page.Passenger)ClosePortrait();
            if(Page!=Page.Passenger && next==Page.Passenger)OpenPortrait();
            if(Page==Page.Graphics && next!=Page.Graphics)CancelPreview();
            if(next==Page.Graphics)OpenGraphics();
            CloseManagement();
            safetyOpen=false;
            pairPreview=null;
            shownTicket=-1;
            ticketsFromPair=false;
            companionsOpen=false;
            companionChoice=confirmMeet=null;
            if(next==Page.Tickets && Page!=Page.Tickets)PrepareTickets();
            if(next==Page.Board || next==Page.Journal && Page!=Page.Tickets)back=Page;
            if(next==Page.Together && !HasInvitation && !SharedClock)
            {
                TokyoLobby=SampleTrip.Pair || InTokyo || !Playing && Page!=Page.Other;
                matches.Clear();
                status=null;
            }
            if(next is Page.Pause or Page.Chat or Page.Signals)hidden=false;
            if(next==Page.Options || next==Page.Together) back=Playing?Page.Pause:Page.Title;
            Page=next;
            bool look=next==Page.Ride;
            Cursor.lockState=look?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!look;
            MenuPadPage();
            GUIFocusReset();
        }

        void Back()
        {
            switch(Page)
            {
                case Page.Signals: case Page.Chat: case Page.Pause: Show(Page.Ride); break;
                case Page.Ride: Show(Page.Pause); break;
                case Page.Album: Show(Page.Pause); break;
                case Page.Journal when reviewingDemo: CancelDemoReview(); break;
                case Page.Board: case Page.Journal: Show(back); break;
                case Page.Atlas: Show(prior); break;
                case Page.Tickets:
                    if(Journey11Details)ToggleJourney11Details();
                    else if(Journey11Page!=0)PreviewJourney11(0);
                    else if(confirmTrip)confirmTrip=false;
                    else if(ticketsFromPair)
                    {
                        bool fromRide=companionShortcut;
                        if(OpenCompanions())companionShortcut=fromRide;
                        else Show(Page.Ride);
                    }
                    else Show(ticketBack);
                    break;
                case Page.Other: Show(Page.Title); break;
                case Page.Together:
                    if(companionsOpen && !HasInvitation && !Recovering)
                    {
                        if(pairPreview!=null)pairPreview=null;
                        else if(companionChoice!=null)companionChoice=null;
                        else CloseCompanions();
                        break;
                    }
                    if(confirmMeet!=null){confirmMeet=null;break;}
                    if(managed!=null){CloseManagement();break;}
                    if(safetyOpen){safetyOpen=false;break;}
                    if(!Recovering)CancelConnection();
                    Show(back);break;
                case Page.Graphics:
                    if(displayDeadline>0)RevertDisplay();
                    else Show(Page.Options);
                    break;
                case Page.Options: Save(); Show(back); break;
                case Page.Passenger: case Page.Languages: Show(Page.Options); break;
            }
        }

        public void Say(string key,float seconds=3)
        {
            notice=key;
            noticeUntil=Time.unscaledTime+seconds;
        }

        public void SkipWait()
        {
            if(!SharedClock && !Rider.Riding && Rider.Inside && Wait>0)
                Clock+=Line.NextTrain(Clock,Rider.Station,out _)+2.5;
        }

        public Action Interact()
        {
            var result=Rider.Use(Train);
            if(result!=Action.None) Feedback(result);
            return result;
        }

        void Feedback(Action result)
        {
            PlayEffect(result);
            if(result==Action.Buy) Say("pass");
            if(result==Action.Stamp) Say(Rider.Stamps==7?"collection":"stamps");
            if(result==Action.Leave && Rider.Station!=Rider.Origin) Say("complete",4.5f);
            if(result==Action.Leave || result==Action.Stamp) Save();
        }

        void Save()
        {
            if(!SharedClock)
            {
                prefs.SetInt("Weather",Weather);
                prefs.SetInt("Hour",Hour);
                prefs.SetInt("Season",Season);
            }
            prefs.SetFloat("Look",Look);
            if(!Silent)prefs.SetFloat("Sound",VolumeLevel);
            StagePassport(prefs.SetInt);
            prefs.Save();
            SaveCloud();
        }

        void Update()
        {
            if(SteamAccountExit())return;
            VideoTick();
            TickCompanion();
            float dt=Time.deltaTime;
            if(doorStep.Active)
                doorStep.Advance(InTokyo?Trip:null,SharedClock || Page==Page.Ride?dt:0);
            var pad=Gamepad.current;
            MenuPadTick(pad);
#if NSJ_STEAM_PLAYTEST
            if(!steam)
            {
                if(Press(Key.Escape) || Press(Key.Enter) || pad?.buttonEast.wasPressedThisFrame==true)
                    Application.Quit();
                return;
            }
#endif
            CloseLook(pad);
            if(Playing && (SharedClock || Page==Page.Ride)) Clock+=dt;
            moving=false;
            if(Press(Key.Escape) || pad?.startButton.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true) Back();
            else if(Page==Page.Board && (Press(Key.M)||pad?.selectButton.wasPressedThisFrame==true))Back();
            else if(Overview && (Press(Key.M)||pad?.selectButton.wasPressedThisFrame==true))Back();
            else if(Page==Page.Title && Press(Key.M))OpenAtlas();
            else if((Page==Page.Title || Page==Page.Ride && InTokyo) && Press(Key.K))Show(Page.Tickets);
            else if(Page==Page.Tickets)TicketKeys();
            else if(Page==Page.Journal && reviewingDemo && (Press(Key.Enter) || Press(Key.NumpadEnter)))ConfirmDemoStamps();
            else if(Page==Page.Journal && Press(Key.I) && !reviewingDemo)ReviewDemoStamps();
            else if(Page==Page.Passenger)PortraitKeys();
            else if(Page==Page.Album)AlbumKeys(pad);
            else if(Page==Page.Pause && Press(Key.C))Show(Page.Album);
            else if((Page==Page.Title || Overview) && Press(Key.Enter) && pad?.buttonSouth.wasPressedThisFrame!=true)
                StartSelection();
            else if(online && (Page==Page.Ride || companionsOpen) && !HasInvitation && !Recovering &&
                (Press(Key.P) || pad?.rightStickButton.wasPressedThisFrame==true))
            {
                if(companionsOpen)Show(Page.Ride);
                else OpenCompanions();
            }
            else if(Page==Page.Ride && online && textEnabled && Press(Key.T))Show(Page.Chat);
            else if(Page==Page.Ride && online && textEnabled && (Press(Key.Q)||pad?.rightShoulder.wasPressedThisFrame==true))Show(Page.Signals);
            else if(Page==Page.Signals && (Press(Key.Q)||pad?.rightShoulder.wasPressedThisFrame==true))Back();
            else if(Page==Page.Signals && Keyboard.current!=null)
            {
                for(int i=0;i<QuickChat.Count;i++)
                    if(Press((Key)((int)Key.Digit1+i)) && SendSignal((byte)(i+1))){Show(Page.Ride);break;}
            }
            else if(Page==Page.Ride && InTokyo && Press(Key.J))Show(Page.Journal);
            else if(Page==Page.Ride && InTokyo)CityInput(pad,dt);
            else if(Page==Page.Ride)
            {
                if(Press(Key.M) || pad?.selectButton.wasPressedThisFrame==true) { Show(Page.Board);return; }
                if(Press(Key.Tab)||pad?.buttonNorth.wasPressedThisFrame==true) ThirdPerson=!ThirdPerson;
                if(Press(Key.H)) hidden=!hidden;
                if(Press(Key.G) || pad?.leftShoulder.wasPressedThisFrame==true) waveUntil=Time.time+2.5f;
                if(Press(Key.F) || pad?.buttonWest.wasPressedThisFrame==true) SkipWait();
                Vector2 mouse=Mouse.current?.delta.ReadValue() ?? Vector2.zero;
                var turn=Vector2.ClampMagnitude(mouse,230)*.106f + (pad?.rightStick.ReadValue()??Vector2.zero)*dt*147;
                turn.x+=((Down(Key.RightArrow)?1:0)-(Down(Key.LeftArrow)?1:0))*dt*103;
                turn.y+=((Down(Key.UpArrow)?1:0)-(Down(Key.DownArrow)?1:0))*dt*85;
                turn*=AimRate;
                Rider.Yaw+=turn.x*Look;
                Rider.Pitch=Mathf.Clamp(Rider.Pitch-turn.y*Look,-71,73);
                bool use=Press(Key.E) || pad?.buttonSouth.wasPressedThisFrame==true;
                if(use) Interact();
                Vector2 v=new((Down(Key.D)?1:0)-(Down(Key.A)?1:0),(Down(Key.W)?1:0)-(Down(Key.S)?1:0));
                v=Vector2.ClampMagnitude(v+(pad?.leftStick.ReadValue()??Vector2.zero),1);
                if(v.sqrMagnitude>.02f && !use && Rider.Seat<0)
                {
                    float d=Mathf.Min(dt,.08f)*(Down(Key.LeftShift)?4.6f:2.67f);
                    bool before=Rider.Riding;
                    Vector3 old=Rider.Feet;
                    Rider.Walk(v,d,Train);
                    if(before!=Rider.Riding) Feedback(Rider.Riding?Action.Board:Action.Leave);
                    moving=(old-Rider.Feet).sqrMagnitude>.000001f;
                    if(moving) step+=d*4.15f;
                }
            }
            if(!Playing && !InTokyo)Trip.Advance(dt);
            if(InTokyo && SharedClock)Trip.SyncTo(RailTime,dt);
            if(InTokyo){ObserveTicket();ObserveFare();}
            TickNetwork();
            if(SteamAccountLost)return;
            if(Page==Page.Passenger)UpdatePortrait();
            UpdateView();
            if(online)
            {
                Vector3 eye=rig.transform.position;
                foreach(var peer in peers.Values)
                    if(peer.Visible && peer.Model!=null)peer.Model.ClearLens(eye);
            }
            FocusLens(pad);
            CameraTick(pad);
        }

        void UpdateView()
        {
            if(CityVisible)
            {
                CityView();
                Shader.SetGlobalFloat("_PassengerInside",city.BelowGround || Trip.Riding?1:0);
                return;
            }
            OtemachiStructure.ClearPassengerLights();
            Shader.SetGlobalFloat("_PassengerInside",Rider.Riding?1:0);
            var state=Train;
            if(!Playing) state = new Line.State(2,5);
            carriage.Update(state,Text);
            for(int i=0;i<stations.Length;i++) stations[i].OpenGate(Playing && Rider.Ticket && Rider.Station==i);
            if(!Playing)
            {
                rig.Lens.FieldOfView=48;
                rig.transform.SetPositionAndRotation(new(-4.94f,1.55f,Line.Stops[2]-16.85f),
                    Quaternion.Euler(-.8f,16.4f+Mathf.Sin(Time.time*.125f)*.66f,0));
            }
            else
            {
                rig.Lens.FieldOfView=PassengerFov;
                float sway=Rider.Riding?state.Speed*.00066f*Video.Motion:0;
                Vector3 eye=Position+Rider.Eye + new Vector3(Mathf.Sin(Time.time*1.8f)*sway,
                    (moving?Mathf.Sin(step*2)*.024f:Mathf.Sin(Time.time*1.7f)*.004f)*Video.Motion,0);
                var q=Quaternion.Euler(Rider.Pitch,Rider.Yaw,sway*18*Mathf.Sin(Time.time*1.33f));
                if(Shoulder)
                {
                    var offset=q*new Vector3(.24f,.454f,Rider.Riding?-1.27f:-2.43f);
                    eye+=offset;
                    eye.y=Mathf.Clamp(eye.y,Rider.Seat<0?1.03f:.71f,Rider.Riding?2.18f:2.89f);
                    if(Rider.Riding)
                    {
                        eye.x=Mathf.Clamp(eye.x,-1.168f,1.168f);
                        eye.z=Mathf.Clamp(eye.z,state.Z-8.398f,state.Z+8.398f);
                    }
                    else eye.x=Mathf.Min(eye.x,-1.727f);
                    q=Quaternion.LookRotation(Position+Vector3.up*(Rider.Eye.y-.25f)-eye);
                }
                rig.transform.SetPositionAndRotation(eye,q);
            }
            sky.Set(rig.transform.position,state.Z,TimeOfDay,Weather,Season,Clock);
            UpdateLife();
        }

        void OnDestroy()
        {
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            DisposeInkStamps();
            CloseRoll();
            DisposeVideo();
            ClosePortrait();
            Tailor?.Dispose();
            Tailor=null;
            city?.Dispose();
            EndNetwork();
            Text?.Dispose();
            if(Signs) { TMP_Settings.defaultFontAsset=null; Destroy(Signs); }
            if(shade)Destroy(shade);
            if(Surface) Destroy(Surface);
            if(Pane) Destroy(Pane);
        }

        partial void InitLife();
        partial void UpdateLife();
        partial void PlayEffect(Action action);
        partial void InitNetwork();
        partial void StartNetwork();
        partial void TickNetwork();
        partial void StopNetwork();
        partial void EndNetwork();
        partial void SaveCloud();
    }
}
