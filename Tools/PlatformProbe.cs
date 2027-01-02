// check_platforms.py installs this only in the isolated, audio-disabled test build.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Shiosai
{
    public sealed partial class Journey
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartPlatformTrial()
        {
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"-nsj-platforms");
            if(Application.identifier!="jp.shiosai.windowtrial" || at<0 || at+1>=args.Length ||
               Array.IndexOf(args,"-noaudio")<0 || Array.IndexOf(args,"-nsj-offline")<0 ||
               Array.IndexOf(args,"-nsj-window-test")<0 || !Directory.Exists(args[at+1]))
            {
                Application.Quit(2);
                return;
            }
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            var game=FindAnyObjectByType<Journey>();
            if(Array.IndexOf(args,"-nsj-road-timing")>=0)
            {
                game.StartCoroutine(game.RoadTiming(args[at+1]));
                return;
            }
            if(Array.IndexOf(args,"-nsj-road")>=0)
            {
                game.StartCoroutine(game.RoadViews(args[at+1]));
                return;
            }
            if(Array.IndexOf(args,"-nsj-stride")>=0)
            {
                game.StartCoroutine(game.StrideViews(args[at+1]));
                return;
            }
            if(Array.IndexOf(args,"-nsj-press")>=0)
            {
                game.StartCoroutine(game.PeopleReel(args[at+1],true,true));
                return;
            }
            if(Array.IndexOf(args,"-nsj-firsttrip")>=0)
            {
                game.StartCoroutine(game.FirstTripViews(args[at+1]));
                return;
            }
            if(Array.IndexOf(args,"-nsj-doorwalk")>=0)
            {
                game.StartCoroutine(game.DoorWalkReel(args[at+1]));
                return;
            }
            if(Array.IndexOf(args,"-nsj-sway")>=0)
            {
                game.StartCoroutine(game.SwayReel(args[at+1]));
                return;
            }
            if(Array.IndexOf(args,"-nsj-seatturn")>=0)
            {
                game.StartCoroutine(game.SeatTurnReel(args[at+1]));
                return;
            }
            bool onward=Array.IndexOf(args,"-nsj-onward")>=0;
            if(onward || Array.IndexOf(args,"-nsj-rail")>=0)
            {
                game.StartCoroutine(game.RailViews(args[at+1],onward));
                return;
            }
            if(Array.IndexOf(args,"-nsj-courtesy")>=0)
            {
                game.StartCoroutine(game.CourtesyReel(args[at+1]));
                return;
            }
            if(Array.IndexOf(args,"-nsj-benchviews")>=0)
            {
                game.StartCoroutine(game.BenchViews(args[at+1]));
                return;
            }
            bool reverse=Array.IndexOf(args,"-nsj-hair")>=0;
            bool glass=Array.IndexOf(args,"-nsj-glass")>=0;
            bool tailoring=Array.IndexOf(args,"-nsj-tailoring")>=0;
            bool glance=Array.IndexOf(args,"-nsj-glance")>=0;
            bool profiles=glance || tailoring || glass || reverse || Array.IndexOf(args,"-nsj-profiles")>=0;
            if(profiles || Array.IndexOf(args,"-nsj-greetings")>=0)
            {
                game.StartCoroutine(game.GreetingViews(args[at+1],profiles,reverse,glass,tailoring,glance));
                return;
            }
            if(Array.IndexOf(args,"-nsj-bench")>=0)
            {
                game.StartCoroutine(game.BenchReel(args[at+1]));
                return;
            }
            if(Array.IndexOf(args,"-nsj-boarding")>=0)
            {
                game.StartCoroutine(game.PeopleReel(args[at+1],true));
                return;
            }
            if(Array.IndexOf(args,"-nsj-people")>=0)
            {
                game.StartCoroutine(game.PeopleReel(args[at+1]));
                return;
            }
            if(Array.IndexOf(args,"-nsj-wall")>=0)
            {
                game.StartCoroutine(game.TrackWall(args[at+1]));
                return;
            }
            if(Array.IndexOf(args,"-nsj-straps")>=0)
            {
                game.StartCoroutine(game.StrapReel(args[at+1]));
                return;
            }
            if(Array.IndexOf(args,"-nsj-reel")>=0)
            {
                game.StartCoroutine(game.PlatformReel(args[at+1]));
                return;
            }
            bool livery=Array.IndexOf(args,"-nsj-livery")>=0;
            game.StartCoroutine(livery || Array.IndexOf(args,"-nsj-edge")>=0?game.EdgeViews(args[at+1],livery):
                Array.IndexOf(args,"-nsj-saloon")>=0?game.SaloonViews(args[at+1]):
                Array.IndexOf(args,"-nsj-walkers")>=0?
                game.PlatformWalkers(args[at+1]):game.PlatformViews(args[at+1]));
        }

        // Start with an empty journal in the isolated window trial. Route
        // the normal keyboard actions through the title and ticket book.
        IEnumerator FirstTripViews(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null ||
               Page!=Page.Title || Playing || SampleTrip.Active)
                throw new InvalidOperationException("Expected the ordinary offline title");
#if NSJ_OTEMACHI_DEMO
            const string mode="DemoFirstTrip";
#else
            const string mode="FirstTrip";
#endif
            journal=new TravelJournal(Network1980);
            journalKey="WindowTrial."+Guid.NewGuid().ToString("N");
            var empty=journal.Export();
            var expectedBook=empty;
            int expectedTicket=0;
            var startTrip=Trip;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            IEnumerator Tap(Key key)
            {
                InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
                InputSystem.Update();
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());
                InputSystem.Update();
                yield return null;
            }
            IEnumerator Record(string key,Page page,int locale)
            {
                for(int i=0;i<5;i++)yield return null;
                yield return new WaitForEndOfFrame();
                if(Page!=page || Trip!=startTrip || Playing || TicketActive || confirmTrip ||
                   Text.Current!=locale || (page==Page.Tickets && (chosenTicket!=expectedTicket || Journey11Page!=0)) ||
                   TitleTripCard(journal,SampleTrip.Current)!=journal.Tickets[expectedTicket] ||
                   journal.Export()!=expectedBook ||
                   Screen.width!=1920 || Screen.height!=1080 || online || !Silent)
                    throw new InvalidOperationException("Unexpected first trip state at "+key+" page="+Page);
                var shot=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder,key+".png"),shot.EncodeToPNG());
                Destroy(shot);
                Debug.Log("[WindowTest] "+mode+" "+key);
            }
            var language=typeof(Words).GetProperty("Current");
            IEnumerator Review(string titleSuffix)
            {
                for(int i=0;i<Words.Codes.Length;i++)
                {
                    language.SetValue(Text,i);
                    yield return Record(Words.Codes[i]+titleSuffix,Page.Title,i);
                }
                string ticket="Ticket"+Serial(expectedTicket+1);
                for(int i=0;i<Words.Codes.Length;i++)
                {
                    language.SetValue(Text,i);
                    yield return Tap(Key.K);
                    string suffix=Words.Codes[i]=="en"?"":"-"+Words.Codes[i];
                    yield return Record(ticket+suffix,Page.Tickets,i);
                    yield return Tap(Key.Escape);
                    if(Page!=Page.Title || journal.Export()!=expectedBook || Trip!=startTrip || Playing || TicketActive)
                        throw new InvalidOperationException("Back from "+ticket+suffix);
                }
                language.SetValue(Text,0);
            }
            yield return Review("");
            // Give a returning passenger one transfer stamp in memory.
            // The preview and Back must leave that same book intact.
            var fresh=journal;
            journal=new TravelJournal(Network1980);
            journal.Merge("@Tnihombashi-tokyo");
            if(journal.TicketCount!=1)throw new InvalidOperationException("Expected ticket 01");
            expectedBook=journal.Export();
            expectedTicket=TokyoNetwork.Demo?1:12;
            yield return Review("-return");
            journal=fresh;
            yield return Tap(Key.Enter);
            if(!Playing || !InTokyo || TicketActive || Page!=Page.Ride || journal.Export()!=empty)
                throw new InvalidOperationException("Unable to start a free ride");
            InputSystem.RemoveDevice(keyboard);
            PlayerPrefs.DeleteKey(journalKey);
            Debug.Log("[WindowTest] PASS-"+mode+" "+Application.version);
            Application.Quit(0);
        }

        // Compare the same seats and real strap anchors at each crowd level.
        // The receipt uses an in-memory ticket book in the isolated player.
        IEnumerator RailViews(string folder,bool onward)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
                FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Hour=1;Season=2;Weather=0;
            var video=VideoSettings.Preset(3);
            video.angleStep=-3;
            ApplyVideo(video);
            var end=new WaitForEndOfFrame();
            IEnumerator Capture(string name)
            {
                for(int i=0;i<5;i++)yield return null;
                yield return end;
                if(!Silent || online || Screen.width!=1920 || Screen.height!=1080 || Video.Quality!=3)
                    throw new InvalidOperationException("Carriage settings changed");
                var shot=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder,name+".png"),shot.EncodeToPNG());
                Destroy(shot);
                Debug.Log("[WindowTest] Carriage "+name);
            }
#if NSJ_OTEMACHI_DEMO
            // The demo deliberately ignores the local network profile flag.
            // Use its actual save path with a private key in the probe domain.
            if(!onward || Application.identifier!="jp.shiosai.windowtrial" || profilePrefix!="OtemachiDemo")
                throw new InvalidOperationException("Expected isolated demo");
            journal=new TravelJournal(Network1980);
            journalKey="WindowTrial."+Guid.NewGuid().ToString("N");
#else
            prefs=new RidePreferences(true);
            if(!prefs.Temporary)throw new InvalidOperationException("Expected temporary journal");
            LoadJournal();
#endif
            if(!StartTicket(1))throw new InvalidOperationException("Ticket 01");
            var t=Trip;
            var run=CurrentTicket;
            void Walk(float x,float z)
            {
                var d=new Vector3(x,0,z)-t.Hub.Position;
                d.y=0;
                int n=Mathf.CeilToInt(d.magnitude/.19f);
                t.Yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg-t.Hub.Bearing;
                for(int i=0;i<n;i++)
                {
                    t.Walk(Vector2.up,d.magnitude/n);
                    run.Observe(t);
                }
            }
            IEnumerator FirstLeg()
            {
                if(t.Use()!=Action.Board)throw new InvalidOperationException("First train");
                yield return null;
                t.Yaw=0;
                t.Walk(Vector2.up,t.Line.DoorNear(3)-t.Feet.z);
                t.Advance(t.Dwell+t.Run);
                t.Advance(4);
                yield return null;
                if(t.Use()!=Action.Leave)throw new InvalidOperationException("Interchange");
                yield return null;
                Walk(t.Hub.Position.x,.72f);Walk(201,.72f);Walk(201,-2.6f);Walk(172,-2.6f);
                yield return null;
            }
            IEnumerator SecondLeg()
            {
                Walk(172,183);Walk(219.34f,183);Walk(219.34f,241);Walk(216.73f,241);
                yield return null;
                if(t.Use()!=Action.Board)throw new InvalidOperationException("Second train");
                yield return null;
                t.Advance(t.Dwell+t.Run);
                t.Advance(4);
                yield return null;
                if(t.Use()!=Action.Leave)throw new InvalidOperationException("Destination");
                yield return null;
                if(run.Phase!=TransferPhase.Complete || Page!=Page.Ride || t.Stop.Name!="東京" || journal.TicketCount!=1)
                    throw new InvalidOperationException("Ticket receipt");
            }
            yield return FirstLeg();
            yield return SecondLeg();
            if(onward)
            {
                // Keep the original trip and the world visible. Set the
                // receipt expiry explicitly when crossing the boundary so
                // the run is independent of the PNG encoding speed.
                Time.timeScale=0;
                var language=typeof(Words).GetProperty("Current");
                var controller=InputSystem.AddDevice<Gamepad>("onwardvirtual");
                var keyboard=InputSystem.AddDevice<Keyboard>();
                keyboard.MakeCurrent();
                IEnumerator Face(UnityEngine.InputSystem.LowLevel.GamepadButton button)
                {
                    InputSystem.QueueStateEvent(controller,new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(button));
                    InputSystem.Update();
                    yield return null;
                    InputSystem.QueueStateEvent(controller,new UnityEngine.InputSystem.LowLevel.GamepadState());
                    InputSystem.Update();
                    yield return null;
                }
                IEnumerator Tap(Key key)
                {
                    InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
                    InputSystem.Update();
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());
                    InputSystem.Update();
                    yield return null;
                }
                string stamps=journal.Export();
#if NSJ_OTEMACHI_DEMO
                var foot=t.Feet;
                void CheckPreview(string code,int selected,bool pad,int row=-1)
                {
                    if(Page!=Page.Tickets || !ArrivalPreview || Journey11Page!=4 || !Journey11Details ||
                       Journey11Pad!=pad || menuPad.Active || Journey11Alternate || enlargedRow!=row ||
                       row>=0 && (Journey11Focus!=row || TransferExample(row).number!=7+2*row) ||
                       chosenTicket!=selected || confirmTrip || Trip!=t || t.Riding || TicketActive || CurrentTicket!=run ||
                       journal.Export()!=stamps || PlayerPrefs.GetString(journalKey)!=stamps)
                        throw new InvalidOperationException($"Invalid arrival guide {code} pad={pad} expected={row} "+
                            $"page={Page} preview={ArrivalPreview} guide={Journey11Page} details={Journey11Details} "+
                            $"controller={Journey11Pad} row={enlargedRow} selected={chosenTicket}");
                }
                void CheckReturn(string code,int selected,bool browsed)
                {
                    if(Page!=Page.Ride || !CanPreviewArrival || ArrivalPreview || Journey11Details || Journey11Page!=0 ||
                       Trip!=t || t.Feet!=foot || t.Riding || CurrentTicket!=run || run.Phase!=TransferPhase.Complete ||
                       chosenTicket!=selected || browsedCompletion!=browsed || journal.Export()!=stamps ||
                       PlayerPrefs.GetString(journalKey)!=stamps || online || SharedClock)
                        throw new InvalidOperationException("Arrival guide changed trip or save "+code);
                }
#else
                if(CanPreviewArrival || OpenArrivalPreview(true) || Page!=Page.Ride)
                    throw new InvalidOperationException("Demo preview available in full game");
#endif
                controller.MakeCurrent();
                try
                {
                    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-signs")>=0)
                    {
                        language.SetValue(Text,0);
                        receiptUntil=0;
                        if(!CanReplayBySigns)throw new InvalidOperationException("Missing replay");
                        yield return Capture("Offer");
                        for(int pass=0;pass<2;pass++)
                        {
                            if(pass==0)yield return Tap(Key.L);
                            else yield return Face(UnityEngine.InputSystem.LowLevel.GamepadButton.RightStick);
                            if(Trip==t || CurrentTicket==run || CurrentTicket?.Ticket.Ordinal!=1 ||
                               !BySigns || FindingBySigns || CanReplayBySigns)
                                throw new InvalidOperationException("Did not restart ticket 01 "+pass);
                            t=Trip;
                            run=CurrentTicket;
                            if(pass==0)yield return Capture("Depart");
                            yield return FirstLeg();
                            if(!FindingBySigns || run.BoardingTrack<=0 || ShowTrainClock)
                                throw new InvalidOperationException("Expected unguided transfer");
                            if(pass==0)
                            {
                                yield return Capture("Signs");
                                var position=t.Hub.Position;
                                yield return Face(UnityEngine.InputSystem.LowLevel.GamepadButton.RightStick);
                                if(BySigns || !GuidingTransfer || Trip!=t || t.Hub.Position!=position || CurrentTicket!=run)
                                    throw new InvalidOperationException("Directions changed the journey");
                                yield return Capture("Help");
                            }
                            yield return SecondLeg();
                            if(!CanReplayBySigns || journal.Export()!=stamps || SharedClock || online)
                                throw new InvalidOperationException("Replay changed progress");
                            Debug.Log("[WindowTest] Replay "+(pass==0?"L help=R3":"R3 help=none")+" stamps=1");
                        }
                        receiptUntil=Time.unscaledTime+9;
                        yield return Capture("Return");
#if NSJ_OTEMACHI_DEMO
                        if(journal.Tickets.Length!=8 || PlayerPrefs.GetString(journalKey)!=stamps)
                            throw new InvalidOperationException("Demo save changed after replay");
                        PlayerPrefs.DeleteKey(journalKey);
                        PlayerPrefs.Save();
                        Debug.Log("[WindowTest] PASS-DemoSigns "+Application.version);
#else
                        if(journal.Tickets.Length!=16)throw new InvalidOperationException("Full ticket count");
                        Debug.Log("[WindowTest] PASS-Signs "+Application.version);
#endif
                        Application.Quit(0);
                        yield break;
                    }
                    for(int i=0;i<Words.Codes.Length;i++)
                    {
                        language.SetValue(Text,i);
                        receiptUntil=Time.unscaledTime+9;
                        string code=Words.Codes[i];
                        if(!ShowingReceipt)throw new InvalidOperationException("Missing receipt "+code);
                        yield return Capture(code+"-stamp");
                        receiptUntil=0;
                        if(ShowingReceipt || !NextRideAvailable)throw new InvalidOperationException("Lost shortcut");
                        yield return Capture(code+"-platform");
#if NSJ_OTEMACHI_DEMO
                        // Send press and release through the real ride and
                        // menu updates. Neither preview path may select a trip.
                        int selectedBefore=chosenTicket;
                        bool browsedBefore=browsedCompletion;
                        CheckReturn(code,selectedBefore,browsedBefore);
                        yield return Face(UnityEngine.InputSystem.LowLevel.GamepadButton.RightShoulder);
                        CheckPreview(code,selectedBefore,true);
                        if(Journey11Focus!=0)throw new InvalidOperationException("Preselected a route on entry in "+code);
                        yield return Capture(code+"-guide");
                        yield return Face(UnityEngine.InputSystem.LowLevel.GamepadButton.South);
                        CheckPreview(code,selectedBefore,true);
                        if(Journey11Focus!=1)throw new InvalidOperationException("First A did not focus Shinjuku in "+code);
                        yield return Capture(code+"-preview");
                        CheckPreview(code,selectedBefore,true);
                        yield return Face(UnityEngine.InputSystem.LowLevel.GamepadButton.North);
                        CheckPreview(code,selectedBefore,true,2);
                        yield return Capture(code+"-example");
                        CheckPreview(code,selectedBefore,true,2);
                        yield return Face(UnityEngine.InputSystem.LowLevel.GamepadButton.East);
                        CheckPreview(code,selectedBefore,true);
                        foreach(int row in new[]{3,4,1,2})
                        {
                            yield return Face(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadDown);
                            if(Journey11Focus!=row)throw new InvalidOperationException($"Lost focus at {row} in {code}");
                            yield return Face(UnityEngine.InputSystem.LowLevel.GamepadButton.South);
                            CheckPreview(code,selectedBefore,true,row);
                            if(row!=2)yield return Capture(code+"-transfer"+row);
                            yield return Face(UnityEngine.InputSystem.LowLevel.GamepadButton.East);
                            CheckPreview(code,selectedBefore,true);
                        }
                        yield return Face(UnityEngine.InputSystem.LowLevel.GamepadButton.East);
                        CheckReturn(code,selectedBefore,browsedBefore);
                        yield return Tap(Key.P);
                        yield return Tap(Key.Enter);
                        CheckPreview(code,selectedBefore,false);
                        yield return Capture(code+"-keyboard");
                        for(int row=1;row<=4;row++)
                        {
                            yield return Tap((Key)((int)Key.Digit1+row-1));
                            CheckPreview(code,selectedBefore,false,row);
                            yield return Tap(Key.Escape);
                            CheckPreview(code,selectedBefore,false);
                        }
                        yield return Tap(Key.P);
                        CheckPreview(code,selectedBefore,false,2);
                        yield return Tap(Key.Escape);
                        CheckPreview(code,selectedBefore,false);
                        yield return Tap(Key.Escape);
                        CheckReturn(code,selectedBefore,browsedBefore);
                        yield return Face(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadUp);
#else
                        InputSystem.QueueStateEvent(controller,new UnityEngine.InputSystem.LowLevel.GamepadState()
                            .WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadUp));
                        InputSystem.Update();
                        if(!OpenNextTicket(controller))throw new InvalidOperationException("D-pad "+code);
                        InputSystem.QueueStateEvent(controller,new UnityEngine.InputSystem.LowLevel.GamepadState());
                        InputSystem.Update();
#endif
                        yield return Capture(code+"-book");
                        if(!Journey11Pad || Page!=Page.Tickets || chosenTicket!=1 ||
                            TicketActive || Trip!=t || Trip.Riding || journal.TicketCount!=1)
                            throw new InvalidOperationException("Unexpected trip start "+code);
                        Show(Page.Ride);
                    }
                }
                finally
                {
                    language.SetValue(Text,0);
                    InputSystem.RemoveDevice(keyboard);
                    InputSystem.RemoveDevice(controller);
                }

                // Pose one ordinary walker at the same height and distance.
                // Reuse the real bag mesh and game material on this platform.
                ClearTicket();
                Visit("T","大手町");
                hidden=true;
                ThirdPerson=false;
                Trip.Yaw=0;
                Trip.Pitch=19;
                for(int i=0;i<6;i++)yield return null;
                MeshFilter source=null;
                foreach(var candidate in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
                    if(candidate.name=="通勤鞄" && candidate.sharedMesh){source=candidate;break;}
                if(!source)throw new InvalidOperationException("Missing commuter case");
                var rider=new Commuter(transform,Palette[0],0);
                var item=new GameObject("Case").transform;
                item.SetParent(rider.Body,false);
                item.gameObject.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;
                item.gameObject.AddComponent<MeshRenderer>().sharedMaterial=source.GetComponent<MeshRenderer>().sharedMaterial;
                var feet=Trip.Feet+new Vector3(.18f,0,2.16f);
                for(int i=0;i<4;i++)
                {
                    rider.Dress(Palette[i],i);
                    rider.Carrying=true;
                    for(int j=0;j<3;j++)
                    {
                        Trip.Pitch=j==2?37:19;
                        var mark=j==2?Trip.Feet+new Vector3(.19f,0,1.18f):feet;
                        rider.PoseAlong(mark,119,2.3,26,j==1?.86f:.28f,1.25f,1);
                        rider.CarryCase(item);
                        yield return Capture($"Case{i}-{j}");
                        if(Vector3.Distance(item.position,rider.RightGrip)>.0001f)
                            throw new InvalidOperationException("Case handle slipped");
                    }
                }
#if NSJ_OTEMACHI_DEMO
                if(journal.Tickets.Length!=8 || !PlayerPrefs.HasKey(journalKey))
                    throw new InvalidOperationException("Demo ticket count or save");
                PlayerPrefs.DeleteKey(journalKey);
                PlayerPrefs.Save();
                Debug.Log("[WindowTest] PASS-DemoOnward "+Application.version);
#else
                if(journal.Tickets.Length!=16)throw new InvalidOperationException("Full ticket count");
                Debug.Log("[WindowTest] PASS-Onward "+Application.version);
#endif
                Application.Quit(0);
                yield break;
            }
            yield return Capture("Receipt");
            var pad=InputSystem.AddDevice<Gamepad>();
            try {yield return Capture("Pad");}
            finally {InputSystem.RemoveDevice(pad);}
            Show(Page.Tickets);
            yield return Capture("Book");
            if(chosenTicket!=1 || Trip!=t || TicketActive)throw new InvalidOperationException("Suggested ride");
            Show(Page.Ride);
            ClearTicket();
            Time.timeScale=0;
            var hooks=new Vector3[4];
            foreach(string code in new[]{"M","T","C","I"})
            {
                Visit(code,"大手町");
                hidden=true;
                ThirdPerson=false;
                if(Trip.Use()!=Action.Board)throw new InvalidOperationException("Missed train "+code);
                var line=Trip.Line;
                int car=line.Car(Trip.Feet.z);
                float z=line.Centre(car);
                for(int level=-1;level<=1;level++)
                {
                    video.crowd=level;
                    ApplyVideo(video);
                    Trip.Feet=new Vector3(0,0,z-line.CarLength*.5f+1.3f);
                    Trip.Yaw=0;
                    Trip.Pitch=5;
                    yield return Capture(code+"-"+(level<0?"low":level==0?"mid":"high"));
                    int riders=TokyoPassengers.RailPlan(line,car,Video.CrowdLimit,hooks,0);
                    var hands=UnityEngine.Object.FindObjectsByType<MeshFilter>();
                    var grips=new MeshRenderer[riders];
                    for(int i=0;i<riders;i++)
                    {
                        var expected=hooks[i]+TokyoPassengers.Tilt(Trip.StrapAngles)*Vector3.down*.351f;
                        string name=(i%2==0?"Grip":"LeftGrip")+" • ";
                        foreach(var m in hands)
                        {
                            if(!m.sharedMesh || !m.sharedMesh.name.StartsWith(name))continue;
                            var r=m.GetComponent<MeshRenderer>();
                            if(r && r.enabled && !r.forceRenderingOff &&
                               Vector3.Distance(m.transform.TransformPoint(0,-.34f,0),expected)<.001f)
                                grips[i]=r;
                        }
                        if(!grips[i])throw new InvalidOperationException($"Missing {name} {code} rider {i} at {expected}");
                    }
                    Debug.Log($"[WindowTest] Anchors {code} car={car} limit={Video.CrowdLimit} grips={riders}");
                    if(level==1 && riders>1)
                    {
                        float side=Mathf.Sign(hooks[1].x);
                        Trip.Feet=new Vector3(-side*.16f,0,hooks[1].z-1.95f);
                        Trip.Yaw=side*17;
                        Trip.Pitch=7;
                        yield return Capture(code+"-left");
                        Trip.Feet=new Vector3(-side*.09f,0,hooks[1].z-side*1.24f);
                        Trip.Yaw=side>0?28:208;
                        Trip.Pitch=4;
                        yield return Capture(code+"-face");

                        // Follow these specific hands through one run, including
                        // both signs of acceleration, without reselecting meshes.
                        float worst=0,low=0,high=0;
                        float start=Trip.Dwell;
                        float duration=Trip.Run;
                        for(int k=1;k<=60;k++)
                        {
                            float delta=start+duration*k/61-Trip.Time;
                            Trip.Advance(delta);
                            Clock+=delta;
                            yield return null;
                            yield return end;
                            var angles=Trip.StrapAngles;
                            low=Mathf.Min(low,angles.x);
                            high=Mathf.Max(high,angles.x);
                            for(int j=0;j<riders;j++)
                            {
                                var h=grips[j];
                                if(!h || !h.enabled || h.forceRenderingOff || !h.gameObject.activeInHierarchy)
                                    throw new InvalidOperationException($"Lost grip {code} {k}/{j}");
                                var actual=h.transform.TransformPoint(0,-.34f,0);
                                var target=hooks[j]+TokyoPassengers.Tilt(angles)*Vector3.down*.351f;
                                worst=Mathf.Max(worst,Vector3.Distance(actual,target));
                            }
                        }
                        Debug.Log(FormattableString.Invariant($"[WindowTest] Moving {code} hands={riders} range={low:F4}..{high:F4} gap={worst:F7}"));
                        if(!(worst<.001f && low<-.04f && high>.04f))throw new InvalidOperationException("Grip drift on "+code);
                    }
                }
            }
            Debug.Log("[WindowTest] PASS-Rail "+Application.version);
            Application.Quit(0);
        }

        // Feed real boarding and exit packets to the remote passenger rig
        // at 15 Hz and film from a fixed, independent platform camera.
        IEnumerator DoorWalkReel(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.captureFramerate=30;
            Hour=1;Season=2;Weather=0;
            var settings=VideoSettings.Preset(3);
            settings.crowd=0;
            settings.motionReduction=0;
            ApplyVideo(settings);
            var end=new WaitForEndOfFrame();
            int n=0;
            foreach(bool board in new[]{true,false})
            {
                Visit("T","大手町");
                hidden=true;
                ThirdPerson=false;
                var line=Trip.Line;
                var rider=new TokyoTrip(line,Trip.Index,1);
                var observer=new TokyoTrip(line,Trip.Index,1);
                double clock=line.Timetable.Arrival(Trip.Index,1,4500)+5;
                rider.SyncTo(clock);
                observer.SyncTo(clock);
                float z=line.DoorNear(rider.Feet.z);
                if(!board && rider.Use()!=Action.Board)throw new InvalidOperationException("No train");
                rider.Feet=new Vector3((board?2.18f:.43f)*rider.Side,0,z-1.19f);
                rider.Yaw=board?-rider.Side*12:rider.Side*20;
                var pose=TokyoPresence.Describe(rider);
                pose.id=11;
                if(!TokyoPresence.Valid(line.Network,pose,clock))throw new InvalidOperationException("Invalid start");
                var motion=new PassengerMotion();
                var model=new Commuter(transform,Palette[board?0:2],board?3:4);
                Trip.Feet=new Vector3(Trip.Side*4.14f,0,z+1.79f);
                var eye=Trip.Feet+Vector3.up*1.609f;
                var look=Quaternion.LookRotation(new Vector3(Trip.Side*1.48f,.86f,z-.36f)-eye).eulerAngles;
                Trip.Yaw=look.y;Trip.Pitch=look.x;
                int inDoor=0;
                var previous=rider.Feet;
                for(int i=-8;i<120;i++)
                {
                    double now=(i+8)/30d;
                    // One final 15 Hz walking packet. At the next packet
                    // the observer is only halfway through this 16 cm step.
                    if(i==12)
                    {
                        rider.Feet.z+=.16f;
                        rider.Yaw+=24;
                    }
                    if(i==14 && rider.Use()!=(board?Action.Board:Action.Leave))
                        throw new InvalidOperationException("Missing action");
                    if(i%2==0)
                    {
                        pose=TokyoPresence.Describe(rider);
                        pose.id=11;pose.sequence=(uint)(i+10);
                        pose.walking=i==12;
                        motion.Push(pose,now,observer);
                    }
                    var sample=motion.Sample(pose,now);
                    if(!TokyoPresence.TryProject(observer,sample,out var at,out float yaw))
                        throw new InvalidOperationException("Invisible passenger");
                    bool walking=motion.StepThroughDoor(observer,now,ref at,ref yaw);
                    if(i==14 && (Mathf.Abs(at.z-z+1.11f)>.001f ||
                        Mathf.Abs(Mathf.DeltaAngle((board?-rider.Side*12:rider.Side*20)+12,yaw))>.01f))
                        throw new InvalidOperationException("Skipped approach at "+at+" yaw="+yaw);
                    if(i==14 && !walking || i>=110 && walking || sample.riding!=rider.Riding ||
                       Vector3.Distance(at,previous)>.091f)
                        throw new InvalidOperationException("Discontinuous step at "+i+" "+at+" from "+previous);
                    if(at.x*Trip.Side is >1.14f and <1.9f)
                    {
                        if(Mathf.Abs(at.z-z)>.001f)throw new InvalidOperationException("Missed door");
                        inDoor++;
                    }
                    previous=at;
                    sample.walking|=walking;
                    model.InSaloon(sample.riding);
                    model.PosePeer(line.Network,sample,at,yaw,motion.FloorTravel(sample,yaw,walking));
                    yield return null;
                    yield return end;
                    if(i<0)continue;
                    if(!hidden || !Trip.Boarding || Trip.Riding || Screen.width!=1920 || Screen.height!=1080 ||
                       Vector3.Distance(View.transform.position,eye)>.005f || Video.Quality!=3 || Video.Motion!=1)
                        throw new InvalidOperationException("Changed door view at "+n);
                    if(i is 0 or 14 or 119)
                        Debug.Log(FormattableString.Invariant(
                            $"[WindowTest] DoorWalk {n} board={board} step={walking} opening={inDoor} feet={at:F3}"));
                    var image=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder,n.ToString("D4")+".jpg"),image.EncodeToJPG(97));
                    Destroy(image);
                    n++;
                }
                if(inDoor<8 || Vector3.Distance(previous,rider.Feet)>.001f)
                    throw new InvalidOperationException("Missing crossing");
                Destroy(model.Body.gameObject);
            }
            Debug.Log($"[WindowTest] PASS-DoorWalk {Application.version} {n}");
            Application.Quit(0);
        }

        // Sample the same gesture envelope and rig as a received quick
        // message. The network exchange is tested separately in CompanionLab.
        IEnumerator CourtesyReel(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
                FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.captureFramerate=30;
            Hour=1;Season=2;Weather=0;
            var settings=VideoSettings.Preset(3);
            settings.crowd=0;
            settings.angleStep=-3;
            ApplyVideo(settings);
            Visit("T","大手町");
            hidden=true;
            ThirdPerson=false;
            Trip.Yaw=0;
            var actor=new Commuter(transform,Palette[0],0);
            var end=new WaitForEndOfFrame();
            int number=0;
            for(int profile=0;profile<6;profile++)
            {
                actor.Dress(Palette[profile],profile);
                float distance=profile switch {0 or 4=>1.38f,1 or 3=>.93f,_=>2.74f};
                Trip.Pitch=distance>2?16:10;
                float yaw=profile switch {1=>155,2=>225,4=>164,5=>136,_=>180};
                var feet=Trip.Feet+Vector3.forward*distance;
                var gesture=new SignalGesture();
                for(int i=-10;i<120;i++)
                {
                    double t=i/30d;
                    if(i is 3 or 62)gesture.Begin(i==3?(byte)1:(byte)7,new Pose{seat=-1},t);
                    var cue=gesture.Sample(t);
                    actor.Thank(cue.thanks);
                    actor.Pose(feet,yaw,false,false,cue.wave);
                    yield return null;
                    yield return end;
                    if(i<0)continue;
                    if(!hidden || !Trip.Hub.OnPlatform || Trip.Riding || Trip.Line.Code!="T" ||
                        Screen.width!=1920 || Screen.height!=1080 || !Silent || online ||
                        Video.Quality!=3 || !actor.Body.gameObject.activeInHierarchy)
                        throw new InvalidOperationException("Changed gesture view");
                    if(i==24 || i==82)
                    {
                        bool wave=i==24;
                        if(wave!=cue.wave || (wave?cue.thanks!=0:cue.thanks<.99f))
                            throw new InvalidOperationException("Missing gesture");
                        Debug.Log(FormattableString.Invariant(
                            $"[WindowTest] Courtesy {number} T{profile} {(wave?"wave":"bow")} yaw={yaw:F1} distance={distance:F2}"));
                    }
                    var image=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder,number.ToString("D4")+".jpg"),image.EncodeToJPG(97));
                    Destroy(image);
                    number++;
                }
            }
            Debug.Log($"[WindowTest] PASS-Courtesy {Application.version} {number}");
            Application.Quit(0);
        }

        // Four six-second windows in the normal timetable. Only the observer
        // is scripted. The boarding passenger is drawn from the live pool.
        IEnumerator PeopleReel(string folder,bool boarding=false,bool press=false)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.captureFramerate=30;
            Hour=1;Season=2;Weather=0;
            var settings=VideoSettings.Preset(3);
            settings.motionReduction=2;
            settings.crowd=1;
            settings.angleStep=boarding?0:-2;
            string shot=press?"Press":boarding?"Boarding":"People";
            ApplyVideo(settings);
            var end=new WaitForEndOfFrame();
            int number=0;
            foreach(string line in new[]{"T","M","C","I"})
            {
                Visit(line,"大手町");
                hidden=true;
                ThirdPerson=false;
                bool bench=!boarding && (line=="C" || line=="I");
                if(bench)
                {
                    if(Trip.Use()!=Action.Board)throw new InvalidOperationException("No coach");
                    int car=Trip.Line.Car(Trip.Feet.z);
                    var seat=TokyoPassengers.Seat(Trip.Line,car,line=="C"?2:0);
                    Trip.Feet=new(-.17f*Mathf.Sign(seat.x),0,seat.z-.96f);
                    Trip.Yaw=Mathf.Sign(seat.x)*54;
                    Trip.Pitch=18;
                }
                else if(boarding || line=="M")
                {
                    var door=new OtemachiTraffic.Exchange(Trip.Line,1,0);
                    float advance=10-Trip.Time;
                    Trip.Advance(advance);
                    Clock+=advance;
                    Trip.Feet=!boarding?new(-2.73f,0,door.Door-2.58f):
                        line=="M"?new(-3.08f,0,door.Door-1.38f):new(Trip.Side*3.84f,0,door.Door-1.14f);
                    Trip.Yaw=7;
                    Trip.Pitch=12;
                }
                else
                {
                    Trip.Feet=Trip.Hub.Track(OtemachiPlan.Find(line,1).World(-.77f,6.25f));
                    Trip.Yaw=-7;
                    Trip.Pitch=9;
                }
                for(int i=-12;i<180;i++)
                {
                    float f=Mathf.Max(0,i)/180f;
                    if(line=="T")Trip.Yaw=-7-66*Mathf.SmoothStep(0,1,(f-.55f)*2.4f);
                    if(boarding)
                    {
                        // Track the queue, the sill and the first turn from
                        // the platform. The lower edge must include the shoes.
                        float crossing=Mathf.SmoothStep(0,1,(f-.18f)*2.52f);
                        Trip.Yaw=-Trip.Side*(line=="M"?17+43*crossing:32+39*crossing);
                        Trip.Pitch=31-12*crossing;
                    }
                    else if(line=="M")
                    {
                        // Follow from the platform so the door jamb clears
                        // the passenger's feet during the turn in the car.
                        Trip.Yaw=0;
                        if(i>=35 && i<111)Trip.Walk(Vector2.up,.032f);
                        Trip.Yaw=7+77*Mathf.SmoothStep(0,1,(f-.25f)*2.65f);
                    }
                    if(bench)Trip.Pitch=25-10*Mathf.SmoothStep(0,1,f);
                    yield return null;
                    yield return end;
                    if(i<0)continue;
                    if(!hidden || Screen.width!=1920 || Screen.height!=1080 ||
                       !Silent || online || ThirdPerson || Trip.Riding!=bench || !Trip.Boarding ||
                       Trip.Line.Code!=line || Video.Quality!=3 || Video.CrowdLimit!=36)
                        throw new InvalidOperationException("Unexpected viewpoint in passenger reel");
                    if(press)
                    {
                        if(i is 24 or 62 or 86 or 114)
                        {
                            // Keep the native first-person frame intact.
                            // Render the same scene again at library aspect
                            // without stretching a 16:9 frame into a banner.
                            string id=line+"-"+i;
                            var screen=ScreenCapture.CaptureScreenshotAsTexture();
                            File.WriteAllBytes(Path.Combine(folder,id+".png"),screen.EncodeToPNG());
                            Destroy(screen);
                            Debug.Log(FormattableString.Invariant(
                                $"[WindowTest] Press {id} eye={View.transform.position:F3} time={Trip.Time:F3}"));
                        }
                        number++;
                        continue;
                    }
                    var image=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder,number.ToString("D4")+".jpg"),image.EncodeToJPG(97));
                    Destroy(image);
                    if(i==0 || i==179)Debug.Log(FormattableString.Invariant(
                        $"[WindowTest] {shot} {number} {line} eye={View.transform.position:F3} time={Trip.Time:F3}"));
                    number++;
                }
            }
            if(press)
            {
                Visit("M","大手町");
                hidden=true;
                ThirdPerson=false;
                var door=new OtemachiTraffic.Exchange(Trip.Line,1,0);
                float advance=10-Trip.Time;
                Trip.Advance(advance);
                Clock+=advance;
                Trip.Feet=new(-3.08f,0,door.Door-1.38f);
                Trip.Pitch=9;
                var target=new RenderTexture(3840,1240,24,RenderTextureFormat.ARGB32);
                var previous=View.targetTexture;
                var oldAspect=View.aspect;
                try
                {
                    View.targetTexture=target;
                    View.aspect=3840f/1240;
                    for(int i=-12;i<=114;i++)
                    {
                        float crossing=Mathf.SmoothStep(0,1,(i/180f-.18f)*2.52f);
                        Trip.Yaw=-Trip.Side*(17+43*crossing);
                        yield return null;
                        yield return end;
                        if(i is not (24 or 62 or 86 or 114))continue;
                        if(!hidden || !Silent || online || ThirdPerson || Trip.Riding || !Trip.Boarding ||
                           Trip.Line.Code!="M" || Video.Quality!=3 || View.targetTexture!=target ||
                           !target.IsCreated() || Mathf.Abs(View.aspect-3840f/1240)>.001f)
                            throw new InvalidOperationException("Unexpected library camera");
                        var old=RenderTexture.active;
                        var picture=new Texture2D(3840,1240,TextureFormat.RGB24,false);
                        try
                        {
                            RenderTexture.active=target;
                            picture.ReadPixels(new Rect(0,0,3840,1240),0,0,false);
                            picture.Apply(false);
                            File.WriteAllBytes(Path.Combine(folder,"Library-"+i+".png"),picture.EncodeToPNG());
                        }
                        finally { RenderTexture.active=old;Destroy(picture); }
                        Debug.Log(FormattableString.Invariant(
                            $"[WindowTest] Library M-{i} eye={View.transform.position:F3} time={Trip.Time:F3}"));
                    }
                }
                finally
                {
                    View.targetTexture=previous;
                    View.aspect=oldAspect;
                    target.Release();
                    Destroy(target);
                }
            }
            Debug.Log($"[WindowTest] PASS-{shot} {Application.version} {number}");
            Application.Quit(0);
        }

        // Exercise the normal seat action, including the shoulder-camera
        // collision check and the return to the aisle. Do not pose a double.
        IEnumerator BenchReel(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.captureFramerate=30;
            Hour=1;Season=2;Weather=0;
            var settings=VideoSettings.Preset(3);
            settings.motionReduction=0;
            settings.crowd=1;
            ApplyVideo(settings);
            var end=new WaitForEndOfFrame();
            int number=0;
            foreach(bool shoulder in new[]{true,false})
            {
                Visit("C","大手町");
                if(Trip.Use()!=Action.Board)throw new InvalidOperationException("No coach");
                ThirdPerson=shoulder;
                hidden=true;
                Trip.Yaw=shoulder?18:-55;
                Trip.Pitch=9;
                float centre=Trip.Line.Centre(Trip.Line.Car(Trip.Feet.z));
                for(int i=0;i<=40;i++)
                {
                    Trip.Feet=new(shoulder?.24f:-.21f,0,centre+(i%2==0?i:-i)*.156f);
                    if(Trip.Prompt==Action.Sit)break;
                }
                if(Trip.Prompt!=Action.Sit)throw new InvalidOperationException("No empty seat");
                for(int i=-8;i<150;i++)
                {
                    if(i==15 && UseTokyoAction()!=Action.Sit)throw new InvalidOperationException("Sit");
                    if(i==90 && UseTokyoAction()!=Action.Stand)throw new InvalidOperationException("Stand");
                    yield return null;
                    yield return end;
                    if(i<0)continue;
                    if(!hidden || !Trip.Riding || Trip.Seated!=(i>=15 && i<90) || !Silent || online ||
                        ThirdPerson!=shoulder || Screen.width!=1920 || Screen.height!=1080 ||
                        Video.Motion!=1 || (i==38 || i==105) && (!benchMotion.Active ||
                        benchMotion.Fold<=.02f || benchMotion.Fold>=.99f) ||
                        (i==65 || i==140) && benchMotion.Active)
                        throw new InvalidOperationException($"Unexpected bench pose {number}, fold {benchMotion.Fold}");
                    var image=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder,number.ToString("D4")+".jpg"),image.EncodeToJPG(97));
                    Destroy(image);
                    if(i==38 || i==65 || i==105 || i==140)Debug.Log(FormattableString.Invariant(
                        $"[WindowTest] Bench {number} shoulder={shoulder} seated={Trip.Seated} eye={View.transform.position:F3}"));
                    number++;
                }
            }
            Debug.Log($"[WindowTest] PASS-Bench {Application.version} {number}");
            Application.Quit(0);
        }

        // Stand on the public side of the lip opposite the stopped train.
        // The first view resolves the courses. The second tests their fade
        // and the reflected fluorescent streak at an oblique angle.
        IEnumerator TrackWall(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.timeScale=0;
            Hour=1; Season=2; Weather=0;
            var settings=VideoSettings.Preset(3);
            settings.motionReduction=2;
            settings.crowd=0;
            ApplyVideo(settings);
            Visit("T","大手町");
            hidden=true;
            ThirdPerson=false;
            var deck=OtemachiPlan.Find("T",1);
            foreach(var (name,z,angle,pitch) in new[]{("Sign",-15.45f,72f,1f),("Lamps",-22f,21f,4f)})
            {
                float x=Trip.Side*(deck.Width*.5f-1.13f);
                if(deck.Blocked(x,z,.235f))throw new InvalidOperationException("Track wall viewpoint obstructed");
                var site=deck.World(x,z);
                Trip.Feet=Trip.Hub.Track(site);
                Trip.Yaw=Trip.Side*angle;
                Trip.Pitch=pitch;
                for(int i=0;i<24;i++)yield return null;
                yield return new WaitForEndOfFrame();
                if(!Trip.Hub.OnPlatform || Trip.Line.Code!="T" || Trip.Riding || !hidden ||
                   Vector3.Distance(Trip.Hub.Position,site)>.001f || !Video.Equals(settings) ||
                   Screen.width!=1920 || Screen.height!=1080 || Clock!=0 || Time.timeScale!=0)
                    throw new InvalidOperationException("Expected stationary Tōzai platform");
                var image=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder,name+".png"),image.EncodeToPNG());
                Destroy(image);
                Debug.Log($"[WindowTest] {name} site={site:F3} eye={View.transform.position:F3} angles={View.transform.eulerAngles:F3}");
            }
            Debug.Log("[WindowTest] PASS-Wall "+Application.version);
            Application.Quit(0);
        }

        // Observe a closed hand against the rendered hoop during a real
        // departure and approach. Reconstruct the shader transform here
        // independently of the animation code and check all 480 frames.
        IEnumerator StrapReel(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.captureFramerate=30;
            Hour=1;Season=2;Weather=0;
            var video=VideoSettings.Preset(3);
            video.crowd=1;
            video.angleStep=-3;
            ApplyVideo(video);
            int number=0;
            var end=new WaitForEndOfFrame();
            foreach(string code in new[]{"I","C"})
            {
                Visit(code,"大手町");
                hidden=true;
                ThirdPerson=false;
                if(Trip.Use()!=Action.Board)throw new InvalidOperationException("Missed train "+code);
                int car=Trip.Line.Car(Trip.Feet.z);
                if(!TokyoPassengers.Strap(Trip.Line,car,Video.CrowdLimit,out var pivot))
                    throw new InvalidOperationException("No standing passenger on "+code);
                bool depart=code=="I";
                float advance=Trip.Dwell-Trip.Time+(depart?-1.65f:Trip.Run-9.6f);
                Trip.Advance(advance);
                Clock+=advance;
                float side=Mathf.Sign(pivot.x);
                Trip.Feet=new Vector3(-side*(depart?.19f:.18f),0,pivot.z-(depart?2.54f:1.98f));
                MeshRenderer hand=null;
                float worst=0,peak=0,initial=Trip.Speed;
                for(int i=-12;i<240;i++)
                {
                    float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(i/239f));
                    Trip.Yaw=side*(depart?5+11*t:18-13*t);
                    Trip.Pitch=depart?9-10*t:-4+13*t;
                    yield return null;
                    yield return end;
                    if(i<0)continue;
                    if(!hidden || !Trip.Riding || Trip.Line.Code!=code || Screen.width!=1920 ||
                        Screen.height!=1080 || Video.Quality!=3 || !Silent || online || ThirdPerson)
                        throw new InvalidOperationException("Carriage view changed");
                    var a=Trip.StrapAngles;
                    float y=-.351f*Mathf.Cos(a.x);
                    Vector3 expected=pivot+new Vector3(-y*Mathf.Sin(a.y),y*Mathf.Cos(a.y),-.351f*Mathf.Sin(a.x));
                    var grip=new Vector3(0,-.34f,0);
                    if(i==0)
                        foreach(var m in UnityEngine.Object.FindObjectsByType<MeshFilter>())
                            if(m.sharedMesh && m.sharedMesh.name.StartsWith("Grip • ") &&
                                Vector3.Distance(m.transform.TransformPoint(grip),expected)<.01f)
                                hand=m.GetComponent<MeshRenderer>();
                    if(!hand || !hand.enabled || hand.forceRenderingOff || !hand.gameObject.activeInHierarchy)
                        throw new InvalidOperationException("Missing passenger on "+code);
                    float gap=Vector3.Distance(hand.transform.TransformPoint(grip),expected);
                    var screen=View.WorldToViewportPoint(expected);
                    if(!(gap<.001f && screen.x>.01f && screen.x<.99f && screen.y>.01f && screen.y<.99f && screen.z>0))
                        throw new InvalidOperationException($"Grip {code} {i} gap={gap} viewport={screen}");
                    worst=Mathf.Max(worst,gap);
                    peak=Mathf.Max(peak,Mathf.Abs(a.x));
                    var image=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder,number.ToString("D4")+".jpg"),image.EncodeToJPG(97));
                    Destroy(image);
                    number++;
                }
                if(peak<.04f || (Trip.Speed-initial)*(depart?1:-1)<.5f)
                    throw new InvalidOperationException("No acceleration or braking on "+code);
                Debug.Log(FormattableString.Invariant($"[WindowTest] Grip {code} frames=240 start={initial:F3} end={Trip.Speed:F3} peak={peak:F4} gap_mm={worst*1000:F4}"));
            }
            Debug.Log($"[WindowTest] PASS-Straps {Application.version} {number}");
            Application.Quit(0);
        }

        // A short motion study. Each shot starts at an authored eye position
        // in the ordinary player. All movement uses the passenger walk and
        // boarding code. There is no audio or interpolation between stills.
        IEnumerator PlatformReel(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.captureFramerate=30;
            Hour=1;Season=2;Weather=0;
            var settings=VideoSettings.Preset(3);
            settings.motionReduction=2;
            settings.angleStep=-2;
            settings.crowd=1;
            ApplyVideo(settings);
            int number=0;
            var end=new WaitForEndOfFrame();
            foreach(string line in new[]{"T","C","I","M"})
            {
                Visit(line,"大手町");
                hidden=true;
                ThirdPerson=false;
                // Board through a middle door, clear of the gangway.
                float door=Trip.Line.DoorNear(line=="M"?-9f:-5.4f);
                if(line=="T")
                {
                    Trip.Feet=new Vector3(Trip.Mid+.94f,0,-33);
                    Trip.Yaw=180;
                    Trip.Walk(Vector2.up,14.95f);
                }
                else
                {
                    Trip.Feet=new Vector3(line=="M"?-2.55f:3.37f,0,door-(line=="M"?5.65f:3.94f));
                    float advance=line=="I"?Trip.Dwell+3.3f-Trip.Time:line=="M"?8:0;
                    Trip.Advance(advance);
                    Clock+=advance;
                }
                int count=line=="T"?240:line=="M"?300:120;
                for(int i=-12;i<count;i++)
                {
                    float f=Mathf.Max(0,i);
                    float Sweep(float a,float b)=>Mathf.SmoothStep(0,1,(f-a)/(b-a));
                    void Forward(float metres)
                    {
                        if(i<=0)return;
                        Trip.Yaw=0;
                        Trip.Walk(Vector2.up,metres);
                    }
                    switch(line)
                    {
                        case "T":
                            Forward(.062f);
                            Trip.Pitch=9+11*Sweep(0,62)-18*Sweep(108,207);
                            Trip.Yaw=37*Sweep(168,242);
                            break;
                        case "C":
                            Forward(.021f);
                            Trip.Pitch=6+6*Sweep(6,116);
                            Trip.Yaw=-17-40*Sweep(-12,133);
                            break;
                        case "I":
                            Trip.Pitch=4;
                            Trip.Yaw=-45+32*Sweep(-10,132);
                            break;
                        case "M":
                            if(i==165 && Trip.Use()!=Action.Board)
                                throw new InvalidOperationException("Missed the Marunouchi door at "+Trip.Feet);
                            if(!Trip.Riding)
                            {
                                Forward(.032f);
                                Trip.Yaw=18+49*Sweep(31,169);
                                Trip.Pitch=6+5*Sweep(0,106)-4*Sweep(126,165);
                            }
                            else
                            {
                                Forward(.018f);
                                Trip.Yaw=4-45*Sweep(207,314);
                                Trip.Pitch=5+12*Sweep(192,303);
                            }
                            break;
                    }
                    yield return null;
                    yield return end;
                    if(i<0)continue;
                    if(!hidden || Screen.width!=1920 || Screen.height!=1080 || !Silent ||
                       online || Trip.Line.Code!=line || Video.Quality!=3 || ThirdPerson)
                        throw new InvalidOperationException("Changed reel settings");
                    var image=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder,number.ToString("D4")+".jpg"),image.EncodeToJPG(97));
                    Destroy(image);
                    if(i==0 || i==count-1 || i==165)
                        Debug.Log($"[WindowTest] Reel {number} {line} eye={View.transform.position:F3} aboard={Trip.Riding}");
                    number++;
                }
                if(line=="T" && (!Trip.Hub.OnPlatform || Trip.Feet.z< -35))
                    throw new InvalidOperationException("Stair descent incomplete");
            }
            Debug.Log($"[WindowTest] PASS-Reel {Application.version} {number}");
            Application.Quit(0);
        }

        IEnumerator EdgeViews(string folder,bool livery)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.timeScale=0;
            Hour=1; Season=2; Weather=0;
            var settings=VideoSettings.Preset(3);
            settings.motionReduction=2;
            settings.angleStep=livery?-2:0;
            settings.crowd=-2;
            ApplyVideo(settings);
            foreach(string code in new[]{"M","T","C","I"})
            {
                Visit(code,"大手町");
                hidden=true;
                ThirdPerson=false;
                float z=Trip.Line.DoorNear(-5.4f);
                for(int sample=0;sample<2;sample++)
                {
                    // Look diagonally into an open door, then up the lamp run.
                    Trip.Feet=new Vector3(Trip.Side*(sample==0?2.89f:code=="M"?2.48f:3.43f),0,z-(sample==0?1.65f:2.8f));
                    // For the body finish, stand off the nearest door and turn
                    // toward the enamel broadside, then along the window sills.
                    if(livery && sample==0 && code=="M")Trip.Feet=new Vector3(Trip.Side*3.07f,0,z-1.61f);
                    var deck=OtemachiPlan.Find(code,1);
                    var local=deck.Local(Trip.Hub.Position);
                    if(deck.Blocked(local.x,local.z,.235f))throw new InvalidOperationException("Obstructed camera on "+code);
                    Trip.Yaw=-Trip.Side*(sample==0?37:code=="M"?3:12);
                    Trip.Pitch=sample==0?39:-19;
                    if(livery)
                    {
                        Trip.Yaw=-Trip.Side*(sample==0?87:28);
                        Trip.Pitch=sample==0?24:11;
                    }
                    for(int frame=0;frame<24;frame++)yield return null;
                    yield return new WaitForEndOfFrame();
                    if(!hidden || Trip.Riding || Trip.Line.Code!=code || !Trip.Boarding || ThirdPerson ||
                       Screen.width!=1920 || Screen.height!=1080 || Clock!=0 || Time.timeScale!=0 ||
                       Video.Quality!=3 || !Mathf.Approximately(View.fieldOfView,Video.FieldOfView))
                        throw new InvalidOperationException("Camera, platform or timetable changed");
                    var image=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder,code+sample+".png"),image.EncodeToPNG());
                    Destroy(image);
                    string subject=livery?"livery":"edge";
                    Debug.Log($"[WindowTest] {code}{sample} {subject}={Trip.Side} eye={View.transform.position:F3} angles={View.transform.eulerAngles:F3} fov={View.fieldOfView:F1}");
                }
            }
            Debug.Log("[WindowTest] PASS-"+(livery?"Livery ":"Edge ")+Application.version);
            Application.Quit(0);
        }

        IEnumerator SaloonViews(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.timeScale=0;
            Hour=1; Season=2; Weather=0;
            var settings=VideoSettings.Preset(3);
            settings.motionReduction=2;
            settings.crowd=1;
            settings.angleStep=0;
            ApplyVideo(settings);
            foreach(string code in new[]{"M","T","C","I"})
            {
                Visit(code,"大手町");
                hidden=true;
                ThirdPerson=false;
                if(Trip.Use()!=Action.Board)throw new InvalidOperationException("Boarding failed for "+code);
                var line=Trip.Line;
                float centre=line.Centre(line.Car(Trip.Feet.z));
                // Both views are inside the aisle, one at a door and the
                // other looking across the end of the first bench.
                for(int sample=0;sample<2;sample++)
                {
                    Trip.Feet=new Vector3(0,0,centre+line.Door(0)+(sample==0?0:1.55f));
                    Trip.Yaw=sample==0?0:Trip.Side*116;
                    Trip.Pitch=sample==0?13:36;
                    for(int i=0;i<24;i++)yield return null;
                    yield return new WaitForEndOfFrame();
                    if(!hidden || !Trip.Riding || Trip.Line.Code!=code || !Trip.Boarding || ThirdPerson ||
                       Screen.width!=1920 || Screen.height!=1080 || Clock!=0 || Time.timeScale!=0 ||
                       Video.Quality!=3 || !Mathf.Approximately(View.fieldOfView,Video.FieldOfView))
                        throw new InvalidOperationException("Camera, quality or timetable changed");
                    string key=code+sample;
                    var image=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder,key+".png"),image.EncodeToPNG());
                    Destroy(image);
                    Debug.Log($"[WindowTest] {key} doors={line.Doors} eye={View.transform.position:F3} angles={View.transform.eulerAngles:F3} fov={View.fieldOfView:F1}");
                }
            }
            Debug.Log("[WindowTest] PASS-Saloon "+Application.version);
            Application.Quit(0);
        }

        // Compare both ends of the wave on the same frame of a stopped
        // timetable. Use the gameplay head, never the studio portrait.
        // A normally vacant seat in the first car. Freeze the timetable and
        // the animation clock independently for matched hand and face views.
        // The regular shoulder camera orbits above the knees. For a view
        // down to the vinyl, observe a second rider from across the aisle.
        IEnumerator SwayReel(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.timeScale=0;
            Hour=1;Season=2;Weather=0;
            var settings=VideoSettings.Preset(3);
            settings.crowd=-1;
            settings.motionReduction=0;
            ApplyVideo(settings);
            Visit("C","大手町");
            if(Trip.Use()!=Action.Board)throw new InvalidOperationException("No coach");
            hidden=true;
            ThirdPerson=false;
            var end=new WaitForEndOfFrame();
            int frame=0;
            var actor=new Commuter(transform,Palette[0],0);
            actor.InSaloon(true);
            // Freeze the camera, background and idle clock between runs.
            // Sample the actual traction and brake profiles, skipping cruise.
            var loads=new Vector2[120];
            for(int i=0;i<loads.Length;i++)
            {
                var t=new TokyoTrip(Trip.Line,0,1){Riding=true};
                float ramp=t.Peak/.68f;
                float run=i<60?i/59f*ramp:t.Run-(119-i)/59f*ramp;
                t.Advance(t.Dwell-t.Time+run);
                loads[i]=t.StrapAngles;
            }
            foreach(bool baseline in new[]{true,false})
            {
                actor.Outfit(Palette[0],0,false);
                actor.SeatManner(0);
                var point=TokyoPassengers.Seat(Trip.Line,0,0)+Vector3.forward*(1.02f+Trip.TrainZ);
                var eye=point+new Vector3(1.112f,1.142f,.094f);
                var target=point+new Vector3(.163f,1.009f,0);
                var rotation=Quaternion.LookRotation(target-eye).eulerAngles;
                Trip.Feet=eye-Vector3.up*1.609f;
                Trip.Pitch=rotation.x;Trip.Yaw=rotation.y;
                Transform head=actor.Body.Find("Hips/Jacket/Head");
                for(int i=-8;i<loads.Length;i++)
                {
                    var angles=loads[Mathf.Max(i,0)];
                    double seconds=4.25+i/30.0;
                    actor.RideBench(point,90,seconds,71,-1,baseline?default:angles);
                    yield return null;
                    yield return end;
                    if(i<0)continue;
                    if(!hidden || !Trip.Riding || Trip.Line.Code!="C" || Time.timeScale!=0 ||
                       Video.Quality!=3 || Video.Motion!=1 || Screen.width!=1920 || Screen.height!=1080 ||
                       !actor.Body.gameObject.activeInHierarchy || Vector3.Distance(View.transform.position,eye)>.005f)
                        throw new InvalidOperationException($"Camera at {frame} expected {eye} found {View.transform.position}");
                    var image=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder,frame.ToString("D4")+".jpg"),image.EncodeToJPG(98));
                    Destroy(image);
                    if(i is 0 or 30 or 59 or 60 or 90 or 119)
                        Debug.Log(FormattableString.Invariant($"[WindowTest] Sway {frame} baseline={baseline} step={i} head={(head.position-point):F5} load={angles:F5}"));
                    frame++;
                }
            }
            Debug.Log($"[WindowTest] PASS-Sway {Application.version} {frame}");
            Application.Quit(0);
        }

        IEnumerator SeatTurnReel(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.timeScale=0;
            Hour=1;Season=2;Weather=0;
            var settings=VideoSettings.Preset(3);
            settings.crowd=-1;
            settings.motionReduction=0;
            ApplyVideo(settings);
            Visit("C","大手町");
            if(Trip.Use()!=Action.Board)throw new InvalidOperationException("No coach");
            hidden=true;
            ThirdPerson=false;
            var end=new WaitForEndOfFrame();
            int frame=0;
            var actor=new Commuter(transform,Palette[0],0);
            actor.InSaloon(true);
            foreach(int side in new[]{-1,1})
            {
                actor.Outfit(Palette[side<0?0:2],side<0?0:4,false);
                // The end car has a different reader on each side. Check the
                // actual interaction before staging the view across the aisle.
                float z=TokyoPassengers.Seat(Trip.Line,0,side<0?0:1).z-side*.89f;
                var aisle=new Pose {feet=new(.24f*side,0,z),yaw=side*18,seat=-1,riding=true};
                Trip.Feet=aisle.feet;
                Trip.Yaw=aisle.yaw;
                if(Trip.Use()!=Action.Sit || Trip.Feet.x*side<.98f)
                    throw new InvalidOperationException("Unavailable seat at "+aisle.feet);
                var seat=new Pose {feet=Trip.Feet,yaw=Trip.Yaw,seat=1,riding=true};
                if(Trip.Use()!=Action.Stand)throw new InvalidOperationException("Cannot leave seat");
                var eye=new Vector3(-.61f*side,1.07f,z+1.69f);
                var target=new Vector3(.56f*side,.835f,z);
                var rotation=Quaternion.LookRotation(target-eye).eulerAngles;
                Trip.Feet=eye-Vector3.up*1.609f;
                Trip.Pitch=rotation.x;Trip.Yaw=rotation.y;
                var motion=new TokyoBenchMotion();
                motion.BeginPeer(aisle,seat);
                for(int i=-8;i<75;i++)
                {
                    if(i==40)motion.BeginPeer(seat,aisle);
                    actor.PoseBench(motion.Position,motion.Facing,motion,false);
                    yield return null;
                    yield return end;
                    if(i<0)continue;
                    if(!hidden || !Trip.Riding || Trip.Line.Code!="C" || Time.timeScale!=0 ||
                       Video.Quality!=3 || Video.Motion!=1 || Screen.width!=1920 || Screen.height!=1080 ||
                       !actor.Body.gameObject.activeInHierarchy || Vector3.Distance(View.transform.position,eye)>.005f)
                        throw new InvalidOperationException($"Changed bench camera at {frame}");
                    var image=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder,frame.ToString("D4")+".jpg"),image.EncodeToJPG(97));
                    Destroy(image);
                    if(i is 0 or 12 or 37 or 52 or 74)Debug.Log(FormattableString.Invariant(
                        $"[WindowTest] SeatTurn {frame} side={side} seated={motion.Fold==1} eye={eye:F3}"));
                    motion.Advance(1/30f);
                    frame++;
                }
            }
            Debug.Log($"[WindowTest] PASS-SeatTurn {Application.version} {frame}");
            Application.Quit(0);
        }

        IEnumerator BenchViews(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.timeScale=0;
            Hour=1;Season=2;Weather=0;
            var video=VideoSettings.Preset(3);
            video.crowd=-1;
            video.motionReduction=2;
            video.angleStep=-4;
            ApplyVideo(video);
            var actor=new Commuter(transform,Palette[0],0);
            actor.InSaloon(true);
            var end=new WaitForEndOfFrame();
            int profile=0;
            foreach(var code in new[]{"M","T","C","I"})
            {
                Visit(code,"大手町");
                if(Trip.Use()!=Action.Board)throw new InvalidOperationException("No coach");
                hidden=true;
                ThirdPerson=false;
                var seat=TokyoPassengers.Seat(Trip.Line,0,0)+Vector3.forward*(1.02f+Trip.TrainZ);
                for(int pose=0;pose<3;pose++,profile++)
                {
                    actor.Outfit(Palette[profile%6],profile%6,profile>=6);
                    actor.ReadPaper(pose==1);
                    actor.SeatManner(pose==2?0:1);
                    actor.PoseAt(seat,90,true,false,4.25,71+profile,0);
                    for(int angle=0;angle<2;angle++)
                    {
                        var eye=seat+(angle==0?new Vector3(1.23f,1.17f,.61f):new Vector3(.63f,.867f,.42f));
                        var target=seat+(angle==0?new Vector3(.17f,.928f,0):new Vector3(.313f,pose==1?.827f:.647f,0));
                        var rotation=Quaternion.LookRotation(target-eye).eulerAngles;
                        Trip.Feet=eye-Vector3.up*1.609f;
                        Trip.Pitch=rotation.x;Trip.Yaw=rotation.y;
                        for(int repeat=0;repeat<6;repeat++)yield return null;
                        yield return end;
                        if(!hidden || !Trip.Riding || Trip.Line.Code!=code || Time.timeScale!=0 || Video.Quality!=3 ||
                            Screen.width!=1920 || Screen.height!=1080 || !actor.Body.gameObject.activeInHierarchy ||
                            Vector3.Distance(View.transform.position,eye)>.005f)
                            throw new InvalidOperationException($"Changed seat view {code} {eye:F3} {View.transform.position:F3}");
                        string key=$"{code}{pose}-{angle}";
                        var image=ScreenCapture.CaptureScreenshotAsTexture();
                        File.WriteAllBytes(Path.Combine(folder,key+".png"),image.EncodeToPNG());
                        Destroy(image);
                        Debug.Log($"[WindowTest] {key} profile={profile} eye={eye:F3}");
                    }
                }
            }
            Debug.Log("[WindowTest] PASS-BenchViews "+Application.version);
            Application.Quit(0);
        }

        IEnumerator StrideViews(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.timeScale=0;
            Hour=1;Season=2;Weather=0;
            var settings=VideoSettings.Preset(3);
            settings.motionReduction=2;
            settings.crowd=0;
            settings.angleStep=-3;
            ApplyVideo(settings);
            Visit("T","大手町");
            hidden=true;
            ThirdPerson=false;
            var origin=Trip.Feet;
            var actor=new Commuter(transform,Palette[0],0);
            var end=new WaitForEndOfFrame();
            foreach(int profile in new[]{0,4})
            {
                bool close=profile==4;
                actor.Outfit(Palette[profile],profile,false);
                float speed=close?.92f:1.24f;
                float range=close?1.34f:2.72f;
                Trip.Yaw=(close?-41:23)*Mathf.Sign(origin.x);
                Trip.Pitch=close?20:14;
                // Move the observer in parallel, keeping the same focal
                // distance. Do not attach the lens to the moving skeleton.
                var offset=Quaternion.Euler(0,Trip.Yaw,0)*Vector3.forward*range;
                for(int j=-4;j<90;j++)
                {
                    double t=Math.Max(j,0)/30.0;
                    float travel=(float)t*speed;
                    var feet=origin+Vector3.forward*(2.8f-travel);
                    Trip.Feet=feet-offset;
                    actor.PoseAt(feet,180,false,true,t,profile+71,speed);
                    yield return null;
                    yield return end;
                    if(j<0)continue;
                    if(!Silent || online || !hidden || !Trip.Hub.OnPlatform || Trip.Riding ||
                        Trip.Line.Code!="T" || Video.Quality!=3 || Clock!=0 || Time.timeScale!=0 ||
                        Screen.width!=1920 || Screen.height!=1080 || (Trip.Feet+offset-feet).sqrMagnitude>.00001f)
                        throw new InvalidOperationException("Changed tracking view");
                    var shot=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder,$"{profile}-{j:D3}.jpg"),shot.EncodeToJPG(97));
                    Destroy(shot);
                    if(j%15==0 || j==89)
                        Debug.Log(FormattableString.Invariant($"[WindowTest] Stride {profile} {j} travel={travel:F5} yaw={Trip.Yaw:F2} pitch={Trip.Pitch:F2}"));
                }
            }
            Debug.Log("[WindowTest] PASS-Stride "+Application.version);
            Application.Quit(0);
        }

        static void CheckTraffic(double span)
        {
            // Even opposing speed extremes must leave clearance when the
            // leading car wraps. Evaluate after clock seeks as well.
            var positions=new float[6];
            for(int lane=0;lane<4;lane++)
            {
                float slow=10,fast=0;
                for(int tick=0;tick<720;tick++)
                {
                    double clock=tick*.5+(tick>=360?86400:0);
                    for(int slot=0;slot<positions.Length;slot++)
                    {
                        float Z(double time)=>TokyoScenery.RoadZ(lane,slot,time,0,span);
                        float z=positions[slot]=Z(clock);
                        float dz=Z(clock+.5)-z;
                        dz-=(float)span*Mathf.Round(dz/(float)span);
                        float speed=dz*(lane%2==0?2:-2);
                        if(!(speed>=6 && speed<=10))throw new InvalidOperationException("Traffic changed direction or speed");
                        if(slot==0){slow=Mathf.Min(slow,speed);fast=Mathf.Max(fast,speed);}
                    }
                    Array.Sort(positions);
                    float gap=(float)span+positions[0]-positions[5];
                    for(int j=1;j<6;j++)gap=Mathf.Min(gap,positions[j]-positions[j-1]);
                    if(gap<15 || gap>span*.08)throw new InvalidOperationException("Traffic bunching or uniform spacing");
                }
                if(fast-slow<.7f)throw new InvalidOperationException("Flat traffic speed");
            }
        }

        static void CheckRoadGrid(TokyoNetwork network)
        {
            int links=0,rejoins=0;
            foreach(var line in network.Lines)
            {
                var grid=new TokyoScenery.AlignmentGrid(line);
                if(line.Circular || line.Code=="M")CheckTraffic(grid.TrafficSpan);
                for(int from=0;from<line.Count;from++)
                for(int sign=-1;sign<=1;sign+=2)
                {
                    int to=line.Neighbour(from,sign);
                    if(to<0)continue;
                    double a=grid.Position(from,sign,line.Metres(from,to));
                    double b=grid.Position(to,sign,0);
                    int i=grid.Nearest(a),j=grid.Nearest(b);
                    if(TokyoScenery.AlignmentGrid.Slot(i)!=TokyoScenery.AlignmentGrid.Slot(j) ||
                        Mathf.Abs(grid.Centre(i,a)-grid.Centre(j,b))>.001f)
                        throw new InvalidOperationException($"Street jump {line.Code} {from} to {to}");
                    for(int lane=0;lane<4;lane++)
                    for(int slot=0;slot<6;slot++)
                    {
                        float Z(double origin)=>TokyoScenery.RoadZ(lane,slot,541.125,origin,grid.TrafficSpan);
                        if(Mathf.Abs(Z(a)-Z(b))>.001f)
                            throw new InvalidOperationException($"Car jump {line.Code} {from} to {to}");
                    }
                    if(line.Circular || line.Neighbour(to,sign)<0)
                    {
                        // Compare a rider restored from a previous run with
                        // a second client already on the departing train.
                        var restored=new TokyoTrip(line,from,sign){Riding=true};
                        var current=new TokyoTrip(line,to,sign){Riding=true};
                        double start=2000d+restored.Dwell+restored.Run;
                        double now=start+current.Dwell+9;
                        restored.AnchorRun(2000);
                        current.AnchorRun(start);
                        restored.SyncTo(now);
                        current.SyncTo(now);
                        double Position(TokyoTrip ride)=>grid.Position(ride.Index,ride.Direction,ride.Travel);
                        if(restored.Index!=to || restored.Direction!=current.Direction || restored.Travel<=0 ||
                           Math.Abs(Position(restored)-Position(current))>.01)
                            throw new InvalidOperationException($"Changed street on shared-clock resume {line.Code} {from}");
                        rejoins++;
                    }
                    links++;
                }
            }
            Debug.Log($"[Trackside] Matched {links} directed links on {network.Lines.Count} lines, {rejoins} shared-clock resumes");
        }

        // Sample the ordinary moving camera. No frame capture, time scaling
        // or file writes in either timed section. Seek only between sections.
        IEnumerator RoadTiming(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || SampleTrip.GroupRides || online || Application.isBatchMode ||
               SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected a silent solo Metal player");
            int draws=0;
            void Draw(ScriptableRenderContext context,Camera camera)
            {
                if(camera==View)draws++;
            }
            var intervals=new int[16384];
            var phases=new int[intervals.Length];
            RenderPipelineManager.endCameraRendering+=Draw;
            try
            {
                for(int level=0;level<4;level++)
                {
                    Hour=1;Season=2;Weather=0;
                    ApplyVideo(VideoSettings.Preset(level,5));
                    Visit("JY","原宿");
                    if(Trip.Use()!=Action.Board)throw new InvalidOperationException("Cannot board at Harajuku");
                    Trip.Feet=new Vector3(-1.12f,0,Trip.Line.DoorNear(0)+.34f);
                    Trip.Yaw=-68;Trip.Pitch=7;
                    hidden=true;
                    for(int part=0;part<2;part++)
                    {
                        bool arrival=part==1;
                        float skip=Trip.Dwell+Trip.Run-Trip.Time-(arrival?6f:Trip.Run*.55f);
                        if(skip<=0 || Trip.Advance(skip))throw new InvalidOperationException("Missed timing segment");
                        Clock+=skip;
                        double settle=Time.realtimeSinceStartupAsDouble+1.5;
                        while(Time.realtimeSinceStartupAsDouble<settle)yield return null;
                        if(!Trip.Moving || Trip.Stop.Name!="原宿" || (arrival && Trip.Remaining<3))
                            throw new InvalidOperationException("Unexpected start of timing segment");
                        int cars=0;
                        foreach(Transform child in city.Body.parent.Find("Alignment"))
                            if(child.gameObject.activeInHierarchy &&
                               child.name.StartsWith("Street traffic ",StringComparison.Ordinal))cars++;
                        if(cars!=24)throw new InvalidOperationException("Missing moving traffic");
                        int before=draws,count=0;
                        double previous=Time.realtimeSinceStartupAsDouble;
                        float initial=Trip.Travel;
                        // Frame and clock checks include the arrival update itself.
                        while(arrival?Trip.Stop.Name=="原宿" || Trip.Time<2:Trip.Travel-initial<120)
                        {
                            yield return null;
                            double now=Time.realtimeSinceStartupAsDouble;
                            if(!Trip.Riding || Page!=Page.Ride || online || !Silent || Time.timeScale!=1 ||
                               Time.captureDeltaTime!=0 || Screen.width!=1920 || Screen.height!=1080 ||
                               Video.Quality!=level || QualitySettings.vSyncCount!=0 || Application.targetFrameRate!=-1 ||
                               count>=intervals.Length || (!arrival && !Trip.Moving))
                                throw new InvalidOperationException("Changed road timing conditions");
                            intervals[count]=(int)Math.Round((now-previous)*1000000);
                            phases[count++]=Trip.Stop.Name=="渋谷"?2:arrival?1:0;
                            previous=now;
                        }
                        if(draws-before!=count || Trip.Stop.Name!=(arrival?"渋谷":"原宿"))
                            throw new InvalidOperationException("Missed camera draw or wrong stop");
                        using(var file=new StreamWriter(Path.Combine(folder,$"ride-{level}-{part}.csv")))
                        {
                            file.WriteLine("phase,microseconds");
                            for(int j=0;j<count;j++)file.WriteLine($"{phases[j]},{intervals[j]}");
                        }
                        Debug.Log($"[WindowTest] RideTiming {level} {part} {count} {cars}");
                    }
                }
            }
            finally {RenderPipelineManager.endCameraRendering-=Draw;}
            Debug.Log("[WindowTest] PASS-RideTiming "+Application.version);
            Application.Quit(0);
        }

        IEnumerator CheckRoadArrival(Transform alignment)
        {
            float toStop=Trip.Dwell+Trip.Run-Trip.Time-.025f;
            if(toStop<=0 || Trip.Advance(toStop))throw new InvalidOperationException("Early arrival");
            Clock+=toStop;
            yield return null;
            yield return new WaitForEndOfFrame();
            Transform Nearest(string prefix)
            {
                Transform match=null;
                foreach(Transform child in alignment)
                    if(child.name.StartsWith(prefix,StringComparison.Ordinal) && child.gameObject.activeSelf &&
                        (!match || Mathf.Abs(child.localPosition.z)<Mathf.Abs(match.localPosition.z)))match=child;
                return match?match:throw new InvalidOperationException("Missing "+prefix);
            }
            var street=Nearest("Shōwa shopfronts");
            var car=Nearest("Street traffic ");
            float road=street.localPosition.z,vehicle=car.localPosition.z;
            if(!Trip.Advance(.05f) || Trip.Stop.Name!="渋谷")throw new InvalidOperationException("Missed Shibuya");
            Clock+=.05;
            yield return null;
            yield return new WaitForEndOfFrame();
            float moved=car.localPosition.z-vehicle;
            if(!street.gameObject.activeSelf || !car.gameObject.activeSelf ||
                Mathf.Abs(street.localPosition.z-road)>.01f || moved*car.forward.z<.3f || Mathf.Abs(moved)>.5f)
                throw new InvalidOperationException("Road discontinuity on arrival");
            Debug.Log(FormattableString.Invariant($"[Trackside] Shibuya street={street.localPosition.z-road:F4} car={moved:F4}"));
        }

        // Staged exterior inspection and two standing passenger views.
        // Advance the real timetable and camera together, without audio.
        IEnumerator RoadViews(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.timeScale=0;
            bool night=Array.IndexOf(arguments,"-nsj-road-night")>=0;
            Hour=night?2:1;Season=2;Weather=0;
            var settings=VideoSettings.Preset(3);
            settings.motionReduction=2;settings.crowd=-1;
            ApplyVideo(settings);
            if(Array.IndexOf(arguments,"-nsj-solo")>=0)
            {
                if(SampleTrip.Active || SampleTrip.GroupRides || Page!=Page.Title ||
                   net || localTest || Profile("TokyoJournal1")!="TokyoJournal1")
                    throw new InvalidOperationException("Expected standard solo profile without a session");
                Show(Page.Together);
                if(Page!=Page.Title)throw new InvalidOperationException("Solo accepted a group menu");
                StartYamanote();
                if(Page!=Page.Ride || !InTokyo || Trip.Line.Code!="JY" || Trip.Stop.Name!="原宿" ||
                   Trip.Line.Stops[Trip.Line.Neighbour(Trip.Index,Trip.Direction)].Name!="渋谷")
                    throw new InvalidOperationException("Wrong solo route or direction");
                Debug.Log("[SoloRide] Harajuku to Shibuya");
            }
            else Visit("JY","原宿");
            CheckRoadGrid(Network1980);
            hidden=true;ThirdPerson=false;
            Trip.Riding=true;
            float delta=Trip.Dwell+Trip.Run*.48f-Trip.Time;
            Trip.Advance(delta);Clock+=delta;
            if(!Trip.Moving || Trip.Next.Name!="渋谷" || Trip.Travel<300)
                throw new InvalidOperationException("Expected Harajuku to Shibuya");
            var wait=new WaitForEndOfFrame();
            IEnumerator Shot(string name,Vector3 eye,float yaw,float pitch)
            {
                Trip.Feet=eye-Vector3.up*1.609f;
                Trip.Yaw=yaw;Trip.Pitch=pitch;
                for(int i=0;i<10;i++)yield return null;
                yield return wait;
                if(Screen.width!=1920 || Screen.height!=1080 || !hidden || !Trip.Riding || !Trip.Moving)
                    throw new InvalidOperationException("Changed road view");
                var screen=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder,name+".png"),screen.EncodeToPNG());
                Destroy(screen);
                Debug.Log(FormattableString.Invariant($"[WindowTest] Road {name} travel={Trip.Travel:F3}"));
            }
            float car=Trip.Line.Centre(Trip.Line.Cars/2);
            float bogie=car+(Trip.Line.CarLength-.27f)*.342f;
            float front=Trip.Line.CarLength*Trip.Line.Cars*.5f;
            yield return Shot("Bogie",new(-4.45f,-.04f,bogie-.76f),77,7);
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-cab-close")>=0)
                yield return Shot("Train",new(-.91f,1.45f,front+2.96f),163,2);
            else yield return Shot("Train",new(-7.25f,1.37f,front+8),151,3);
            var alignment=city.Body.parent.Find("Alignment");
            if(!alignment)throw new InvalidOperationException("Missing alignment");
            // Inspect the nearest working truck in its actual lane, from
            // the railway side. Only the development camera moves.
            Transform truck=null;
            int trucks=0;
            foreach(Transform child in alignment)
            {
                if(!child.gameObject.activeInHierarchy ||
                   !child.name.StartsWith("Street traffic 4",StringComparison.Ordinal))continue;
                trucks++;
                if(!truck || Mathf.Abs(child.localPosition.z)<Mathf.Abs(truck.localPosition.z))truck=child;
            }
            if(trucks<4)throw new InvalidOperationException("Incomplete delivery fleet");
            var centre=truck.localPosition+Vector3.up*.9f;
            var offset=new Vector3(-Mathf.Sign(centre.x)*4.25f,2.35f,Mathf.Sign(truck.forward.z)*4.85f);
            var aim=Quaternion.LookRotation(-offset).eulerAngles;
            yield return Shot("Road",centre+offset,aim.y,aim.x);
            var truckStart=truck.localPosition;
            float door=Trip.Line.DoorNear(0);
            yield return Shot("Left",new(-1.12f,1.609f,door+.34f),-68,7);
            Transform vehicle=null;
            int count=0;
            foreach(Transform child in alignment)
            {
                if(!child.name.StartsWith("Street traffic ") || !child.gameObject.activeInHierarchy)continue;
                count++;
                if(!vehicle || Mathf.Abs(child.localPosition.z)<Mathf.Abs(vehicle.localPosition.z))vehicle=child;
            }
            if(count!=24)throw new InvalidOperationException("Expected four occupied lanes, got "+count);
            var before=vehicle.localPosition;
            float distance=Trip.Travel;
            Trip.Advance(1);Clock+=1;
            yield return Shot("LeftLater",new(-1.12f,1.609f,door+.34f),-68,7);
            var displacement=truck.localPosition-truckStart;
            float forward=displacement.z+(Trip.Travel-distance)*Trip.Direction;
            if(displacement.x!=0 || Mathf.Abs(forward)<6 || Mathf.Abs(forward)>10 ||
               Mathf.Sign(forward)!=Mathf.Sign(truck.forward.z))throw new InvalidOperationException("Delivery truck drifted");
            float moved=vehicle.localPosition.z-before.z+(Trip.Travel-distance)*Trip.Direction;
            if(Mathf.Abs(moved)<6 || Mathf.Abs(moved)>10 || Mathf.Sign(moved)!=Mathf.Sign(vehicle.forward.z) ||
                vehicle.localPosition.x!=before.x)throw new InvalidOperationException("Traffic drifted");
            yield return Shot("Right",new(1.12f,1.609f,door+.34f),68,7);
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-road-film")>=0)
            {
                // Three four-second shots. Integrate distance from the
                // timetable, independently of how long GPU readback takes.
                string film=Directory.CreateDirectory(Path.Combine(folder,"Ride")).FullName;
                const int rate=30,frames=rate*4;
                float initial=Trip.Travel;
                for(int frame=0;frame<frames*3;frame++)
                {
                    int shot=frame/frames,tick=frame%frames;
                    float travel=Trip.Travel-initial;
                    Vector3 eye=shot switch {
                        0=>new(-6.1f,1.49f,front+58-travel),
                        1=>new(-1.12f,1.609f,door+.34f),
                        _=>new(-11.8f,4.5f,-12)
                    };
                    Trip.Feet=eye-Vector3.up*1.609f;
                    Trip.Yaw=shot switch {0=>161,1=>-67,_=>-38};
                    Trip.Pitch=shot switch {0=>3,1=>6,_=>16};
                    if(tick==0)for(int settle=0;settle<8;settle++)yield return null;
                    yield return null;
                    yield return wait;
                    if(!Trip.Moving || !Trip.Riding || !hidden || online || !Silent ||
                       Mathf.Abs(travel-frame*24.5f/rate)>.08f)
                        throw new InvalidOperationException("Changed Yamanote take "+frame);
                    var screen=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(film,frame.ToString("D4")+".jpg"),screen.EncodeToJPG(96));
                    Destroy(screen);
                    Trip.Advance(1f/rate);Clock+=1d/rate;
                }
            }
            yield return CheckRoadArrival(alignment);
            Debug.Log("[WindowTest] PASS-Road "+Application.version);
            Application.Quit(0);
        }

        IEnumerator GreetingViews(string folder,bool profiles,bool reverse,bool glass,bool tailoring,bool glance)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
                FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.timeScale=0;
            Hour=1;Season=2;Weather=0;
            var settings=VideoSettings.Preset(3);
            settings.motionReduction=2;
            settings.crowd=0;
            settings.angleStep=-4;
            ApplyVideo(settings);
            Visit("T","大手町");
            hidden=true;
            ThirdPerson=false;
            Trip.Yaw=0;
            Trip.Pitch=profiles?3:6;
            var feet=Trip.Feet+Vector3.forward*(tailoring?.82f:profiles?.475f:.68f);
            var actor=new Commuter(transform,Palette[0],0);
            var end=new WaitForEndOfFrame();
            for(int profile=0;profile<(profiles?12:6);profile++)
            {
                actor.Outfit(Palette[(profile+(tailoring && profile>=6?3:0))%6],profile%6,profile>=6);
                if(glance && profile is not (1 or 6))continue;
                if(glass && profile is not (0 or 3 or 7 or 11))continue;
                int seed=71+profile;
                double time=1.5;
                if(Commuter.Focus(time,seed,false,false,0,0).z>0)time+=.32;
                for(int view=0;view<(profiles?3:2);view++)
                {
                    // Keep the idle animation at the same instant while turning.
                    int angle=reverse?view switch {1=>180,2=>307,_=>133}:
                        profiles?view switch {1=>43,2=>82,_=>0}:0;
                    // At 82 degrees a swaying bob can hide the entire
                    // opening. Keep that silhouette in the profile set.
                    // For the transmission measurement expose a full rim.
                    if(glass && view==2)angle=60;
                    if(glance)angle=profile==1?0:36;
                    if(tailoring)angle=view switch {1=>32,2=>156,_=>0};
                    actor.PoseAt(feet,180+angle,false,false,time,seed,0,!profiles && view==1);
                    if(profiles)
                    {
                        var head=actor.Body.Find("Hips/Jacket/Head");
                        if(glass && view==0)head.localRotation*=Quaternion.Euler(-13,0,0);
                        // Frame the nape and part from the back. Use the
                        // same eye anchor on either side of the face.
                        var eye=head.TransformPoint(reverse && view!=2?new Vector3(0,.032f,-.083f):
                            new Vector3(0,.018f,.080f));
                        // Keep the collar, breast pocket and lower flaps in the
                        // same frame as the shoulders turn away from the lamp.
                        if(tailoring)eye=actor.Body.Find("Hips/Jacket").TransformPoint(new Vector3(0,.32f,0));
                        Trip.Pitch=-Mathf.Atan2(eye.y-Trip.Feet.y-1.609f,eye.z-Trip.Feet.z)*Mathf.Rad2Deg;
                    }
                    if(glance)
                    {
                        // Lock the lens and both feet for the entire take.
                        // Only the passenger's idle clock advances.
                        for(int j=0;j<180;j++)
                        {
                            double t=time+j/30.0;
                            actor.PoseAt(feet,180+angle,false,false,t,seed,0,false);
                            yield return null;
                            yield return end;
                            if(!Silent || online || !hidden || !Trip.Hub.OnPlatform || Trip.Riding ||
                               Trip.Line.Code!="T" || Video.Quality!=3 || Clock!=0 || Time.timeScale!=0 ||
                               Screen.width!=1920 || Screen.height!=1080)
                                throw new InvalidOperationException("Changed close-up view");
                            var near=ScreenCapture.CaptureScreenshotAsTexture();
                            File.WriteAllBytes(Path.Combine(folder,$"{profile}-{j:D3}.jpg"),near.EncodeToJPG(97));
                            Destroy(near);
                            if(j%30==0 || j==179)
                                Debug.Log(FormattableString.Invariant($"[WindowTest] Close {profile} {j} {t:F5} seed={seed} pitch={Trip.Pitch:F4}"));
                        }
                        break;
                    }
                    if(glass)
                    {
                        yield return LensPair(actor,folder,profile,angle);
                        continue;
                    }
                    for(int i=0;i<(profiles?6:16);i++)yield return null;
                    yield return end;
                    if(!hidden || !Trip.Hub.OnPlatform || Trip.Riding || Trip.Line.Code!="T" ||
                        Screen.width!=1920 || Screen.height!=1080 || Time.timeScale!=0 || Clock!=0 ||
                        Video.Quality!=3 || !actor.Body.gameObject.activeInHierarchy)
                        throw new InvalidOperationException("Changed greeting view");
                    string key=profiles?$"Face{profile}-{angle}":"T"+profile+(view==0?"-idle":"-wave");
                    var image=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder,key+".png"),image.EncodeToPNG());
                    Destroy(image);
                    Debug.Log($"[WindowTest] {key} seed={seed} feet={feet:F3}");
                }
            }
            Debug.Log("[WindowTest] PASS-"+(glance?"Glance ":tailoring?"Tailoring ":glass?"Glass ":reverse?"Hair ":profiles?"Profiles ":"Greetings ")+Application.version);
            Application.Quit(0);
        }

        // Hold both camera and passenger still. Omit the transparent
        // submesh on the second exposure, keeping the frame and shadow.
        IEnumerator LensPair(Commuter actor,string folder,int profile,int angle)
        {
            string key=$"Glass{profile}-{angle}";
            var surface=actor.Body.Find("Hips/Jacket/Head").GetComponent<MeshRenderer>();
            var materials=surface.sharedMaterials;
            if(materials.Length!=2 || materials[1].shader.name!="Showa/Spectacles")
                throw new InvalidOperationException("Missing lenses "+key);
            var props=new MaterialPropertyBlock();
            surface.GetPropertyBlock(props);
            var lens=props.GetVector("_Lenses");
            // A second bare exposure measures the background variation
            // from screen-space shading. Compare only around the rims.
            Vector2 Project(float sign)=>View.WorldToScreenPoint(surface.transform.TransformPoint(
                new Vector3(sign*lens.x,.016f,.109f-.14f*lens.x)));
            Color32[] first=null,control=null;
            for(int pass=0;pass<3;pass++)
            {
                if(pass==1)surface.sharedMaterials=new[]{materials[0]};
                for(int i=0;i<8;i++)yield return null;
                yield return new WaitForEndOfFrame();
                var image=ScreenCapture.CaptureScreenshotAsTexture();
                if(!hidden || !Trip.Hub.OnPlatform || Trip.Riding || Trip.Line.Code!="T" ||
                    image.width!=1920 || image.height!=1080 || Time.timeScale!=0 || Clock!=0 || Video.Quality!=3)
                    throw new InvalidOperationException("Changed lens view "+key);
                if(pass!=2)File.WriteAllBytes(Path.Combine(folder,key+(pass==0?"-on.png":"-off.png")),image.EncodeToPNG());
                var pixels=image.GetPixels32();
                Destroy(image);
                if(pass==0){first=pixels;continue;}
                if(pass==1){control=pixels;continue;}
                int Difference(Color32 a,Color32 b)=>
                    Math.Max(Math.Abs(a.r-b.r),Math.Max(Math.Abs(a.g-b.g),Math.Abs(a.b-b.b)));
                int changed=0,noise=0,peak=0;
                Vector2 left=Project(-1),right=Project(1);
                for(int n=0;n<first.Length;n++)
                {
                    var point=new Vector2(n%1920,n/1920);
                    if((point-left).sqrMagnitude>14400 && (point-right).sqrMagnitude>14400)continue;
                    int diff=Difference(first[n],control[n]);
                    if(diff>=8)changed++;
                    if(Difference(pixels[n],control[n])>=8)noise++;
                    peak=Math.Max(peak,diff);
                }
                if(changed<noise+80)
                {
                    Application.Quit(2);
                    throw new InvalidOperationException($"{key} glass coverage {changed} noise={noise} peak={peak}");
                }
                Debug.Log($"[WindowTest] {key} changed={changed} noise={noise} peak={peak}");
            }
            surface.sharedMaterials=materials;
        }

        // Place only the camera. Choose actual commuters from the ordinary
        // timetable, using the same instant in both revisions of the player.
        IEnumerator PlatformWalkers(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.timeScale=0;
            Hour=1; Season=2; Weather=0;
            var traffic=new OtemachiTraffic();
            foreach(string line in new[]{"M","T","C","I"})
            {
                Visit(line,"大手町");
                hidden=true;
                var deck=OtemachiPlan.Find(line,1);
                for(int sample=0;sample<2;sample++)
                {
                    int best=-1;
                    float score=999;
                    Vector3 site=default;
                    float yaw=0;
                    for(int k=0;k<traffic.Count;k++)
                    {
                        var person=traffic.Sample(k,Clock);
                        var p=deck.Local(person.Site);
                        if(person.Ground!=OtemachiTraffic.Surface.Floor || Mathf.Abs(p.y)>.01f ||
                            deck.Blocked(p.x,p.z,.12f) || Mathf.Abs(p.z)<1 || (p.z>0)!=(sample==0))continue;
                        var ahead=Quaternion.Euler(0,person.Yaw-deck.Yaw,0)*Vector3.forward;
                        float offset=p.x>0?-.74f:.74f;
                        var eye=p+ahead*(sample==0?1.74f:1.26f)+Vector3.right*offset;
                        if(deck.Blocked(eye.x,eye.z,.25f))continue;
                        var midpoint=(p+eye)*.5f;
                        if(deck.Blocked(midpoint.x,midpoint.z,.04f))continue;
                        var delta=Mathf.Abs(Mathf.Abs(p.z)-14);
                        if(delta>=score)continue;
                        score=delta;
                        site=deck.World(eye.x,eye.z);
                        yaw=Mathf.Atan2(p.x-eye.x,p.z-eye.z)*Mathf.Rad2Deg+(sample==0?-9:10);
                        best=k;
                    }
                    if(best<0)throw new InvalidOperationException("No nearby commuter at "+line+sample);
                    var settings=VideoSettings.Preset(3);
                    settings.motionReduction=2;
                    settings.crowd=1;
                    settings.angleStep=-4;
                    ApplyVideo(settings);
                    Trip.Feet=Trip.Hub.Track(site);
                    Trip.Yaw=yaw;
                    Trip.Pitch=sample==0?11:8;
                    for(int i=0;i<24;i++)yield return null;
                    yield return new WaitForEndOfFrame();
                    if(!hidden || !Trip.Hub.OnPlatform || Trip.Riding || Trip.Line.Code!=line ||
                       Screen.width!=1920 || Screen.height!=1080 || Time.timeScale!=0 || Clock!=0 ||
                       Vector3.Distance(site,Trip.Hub.Position)>.001f || Video.Quality!=3 || Video.CrowdLimit!=36)
                        throw new InvalidOperationException("Changed camera or simulation");
                    string key=line+sample;
                    var image=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder,key+".png"),image.EncodeToPNG());
                    Destroy(image);
                    Debug.Log($"[WindowTest] {key} commuter={best} eye={site:F3} yaw={yaw:F3} pitch={Trip.Pitch:F3}");
                }
            }
            Debug.Log("[WindowTest] PASS-Walkers "+Application.version);
            Application.Quit(0);
        }

        IEnumerator PlatformViews(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");

            Time.timeScale=0;
            Hour=1; Season=2; Weather=0;
            int draws=0;
            void Count(ScriptableRenderContext context,Camera camera)
            {
                if(camera==View)draws++;
            }
            RenderPipelineManager.endCameraRendering+=Count;
            try
            {
                foreach(var (line,x,z,yaw,pitch) in new[]{
                    ("M",-.68f,27.5f,14f,3f),
                    ("T",-2.84f,-27f,174f,3f),
                    ("C",.15f,-26.1f,-1f,1f),
                    ("I",-2.93f,26f,-18f,4f)})
                {
                    Visit(line,"大手町");
                    hidden=true;
                    ThirdPerson=false;
                    var deck=OtemachiPlan.Find(line,1);
                    if(deck.Blocked(x,z,.235f))throw new InvalidOperationException("Obstruction on "+line);
                    Vector3 site=deck.World(x,z);
                    Trip.Feet=Trip.Hub.Track(site);
                    Trip.Yaw=yaw;
                    Trip.Pitch=pitch;
                    float train=Trip.TrainZ;
                    Vector3 eye=default;
                    Quaternion turn=default;
                    // Keep camera and passengers fixed while changing the quality
                    // exactly as in the menu. Capture after timing to exclude PNG encoding.
                    foreach(string variant in new[]{"0","1","2","3","off","plain","lit"})
                    {
                        // Custom captures keep the render scale,
                        // AA, shadow and bloom controls at High.
                        bool preset=variant.Length==1;
                        int level=preset?variant[0]-'0':2;
                        var settings=VideoSettings.Preset(level,5);
                        if(!preset)settings.reflections=0;
                        if(variant=="plain")settings.detail=0;
                        if(variant=="lit")settings.detail=1;
                        settings.motionReduction=2;
                        ApplyVideo(settings);
                        for(int i=0;i<32;i++)yield return null;
                        var intervals=new int[preset?120:0];
                        int before=draws;
                        double previous=Time.realtimeSinceStartupAsDouble;
                        for(int i=0;i<intervals.Length;i++)
                        {
                            yield return null;
                            double now=Time.realtimeSinceStartupAsDouble;
                            intervals[i]=(int)Math.Round((now-previous)*1000000);
                            previous=now;
                        }
                        int samples=draws-before;
                        yield return new WaitForEndOfFrame();
                        if(level==0){eye=View.transform.position;turn=View.transform.rotation;}
                        if(!hidden || Trip.Riding || Trip.Hub==null || !Trip.Hub.OnPlatform ||
                            Vector3.Distance(Trip.Hub.Position,site)>.001f || Trip.TrainZ!=train ||
                            Vector3.Distance(eye,View.transform.position)>.001f || Quaternion.Angle(turn,View.transform.rotation)>.06f ||
                            Trip.Line.Code!=line || Video.CrowdLimit!=24 || !Video.Equals(settings) ||
                            !Mathf.Approximately(pipeline.renderScale,VideoSettings.Percent[settings.scale]*.01f) ||
                            Shader.GetGlobalFloat("_ShowaDetail")!=settings.detail ||
                            (Shader.GetGlobalFloat("_ReflectOn")!=0)!=(settings.reflections>0) ||
                            Screen.width!=1920 || Screen.height!=1080 || samples<intervals.Length ||
                            QualitySettings.vSyncCount!=0 || Application.targetFrameRate!=-1 || Time.timeScale!=0)
                            throw new InvalidOperationException($"Unexpected platform or settings at {line} {variant}");
                        var image=ScreenCapture.CaptureScreenshotAsTexture();
                        File.WriteAllBytes(Path.Combine(folder,line+variant+".png"),image.EncodeToPNG());
                        Destroy(image);
                        if(preset)Debug.Log($"[WindowFrames] {line} {level} {samples} {string.Join(",",intervals)}");
                        Debug.Log($"[WindowTest] {line}{variant} site={site:F3} yaw={yaw} pitch={pitch} scale={VideoSettings.Percent[settings.scale]}%");
                    }
                }
            }
            finally { RenderPipelineManager.endCameraRendering-=Count; }
            Debug.Log("[WindowTest] PASS-Platforms "+Application.version);
            Application.Quit(0);
        }
    }
}
#endif
