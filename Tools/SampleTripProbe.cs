using System.Collections;
using UnityEngine;

namespace Shiosai.NetworkLab
{
    // Optional extension installed solely in a disposable audio-disabled lab.
    public sealed partial class NetworkJourney
    {
        // The hidden macOS player can inherit a different backing size
        // after a display switch. Request a real redraw at the test size.
        // Capture still requires a new IMGUI repaint and a native backbuffer.
        IEnumerator RestoreSampleWindow(string phase)
        {
            Debug.Log($"Restoring sample window {phase} from {Screen.width}x{Screen.height}");
            Screen.SetResolution(1280,720,FullScreenMode.Windowed);
            double deadline=Time.realtimeSinceStartupAsDouble+5;
            for(int stable=0;stable<3;)
            {
                yield return new WaitForEndOfFrame();
                Check(Time.realtimeSinceStartupAsDouble<deadline,
                    $"Window {phase} expected 1280x720, got {Screen.width}x{Screen.height}");
                stable=Screen.width==1280 && Screen.height==720 && !Screen.fullScreen?stable+1:0;
            }
        }

        IEnumerator WholeStudy(int id,TransferRun ticket,TravelJournal journal,System.Func<Pose> partner)
        {
            bool host=role=="host";
            string other=host?"guest":"host";
            var network=game.Network1980;
            string key="Ticket02.Study."+role+"."+System.Guid.NewGuid().ToString("N");
            // Retain the exact journal/ticket object the game opened at startup.
            Check(journal.TicketCount==0 && !PlayerPrefs.HasKey(key),"use an empty disposable journal");
            typeof(Journey).GetField("journalKey",PrivateField).SetValue(game,key);
            var hub=Trip.Hub;
            var hidden=typeof(Journey).GetField("hidden",PrivateField);
            var peers=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
            bool HudVisible()=>game.Page==Page.Ride && !game.ReadingMap && !(bool)hidden.GetValue(game) &&
                game.CompanionVisible && game.CompanionId==id && game.CompanionTicket==2;

            IEnumerator HallViews()
            {
                var language=typeof(Words).GetProperty("Current");
                int original=game.Text.Current;
                Check(Words.Codes[original]==(host?"en":"ja"),"original passenger language");
                try
                {
                    for(int n=0;n<(host?Words.Codes.Length:1);n++)
                    {
                        int index=host?n:original;
                        string code=Words.Codes[index];
                        language.SetValue(game.Text,index);
                        yield return null;
                        // Check the state that produced the captured frame. A
                        // nested coroutine can resume one Update later, after
                        // a delayed readback has aged the companion pose.
                        float age=PeerAge();
                        double start=Time.realtimeSinceStartupAsDouble;
                        var capture=CompanionFrame(n==0?"second-hall":"second-hall-"+code,Page.Ride);
                        while(capture.MoveNext())yield return capture.Current;
                        double elapsed=Time.realtimeSinceStartupAsDouble-start;
                        Check(HudVisible() && game.GuidingTransfer && !game.ShowTrainClock && game.Text.Current==index && game.Connection==DepartureCue.Change &&
                            game.ConnectionTrack==5 && Trip.InPassage && Trip.Hub.Level==1 &&
                            ticket.Phase==TransferPhase.Walk && journal.TicketCount==0,
                            $"meeting board {code} readback={elapsed:F3}s priorAge={age:F3} "+
                            $"level={hub.Level} passage={Trip.InPassage} guiding={game.GuidingTransfer} "+DoorState("hall"));
                        Mark(role+".study.hall."+code,game.Text["pairMeet"]);
                    }
                }
                finally {language.SetValue(game.Text,original);}
                Mark(role+".study.language",Words.Codes[game.Text.Current]);
                yield return Until(()=>Marked(other+".study.language"),"both travellers ready for the plan",40);

                // Only the disposable lab has this input. The plan still uses
                // the rider's own scene, location, ticket and drawing code.
                var viewing=typeof(Journey).GetProperty("ViewingPlan",PrivateField);
                bool Open()=>(bool)viewing.GetValue(game);
                var before=hub.Position;
                Check(!game.ProbePlan && !Open(),"plan closed on arrival");
                try
                {
                    game.ProbePlan=true;
                    yield return null;
                    Check(Open(),"hold the live station plan");
                    // Verify the map at the end of the actual draw frame.
                    // Encoding a screenshot can take long enough to age an
                    // unrelated later sample on a busy machine.
                    yield return new WaitForEndOfFrame();
                    int frame=Time.frameCount;
                    float age=PeerAge();
                    Check(Open() && game.Text.Current==original && Trip.Hub==hub && hub.Level==1 &&
                        game.CurrentTicket==ticket && ticket.Phase==TransferPhase.Walk &&
                        game.Connection==DepartureCue.Change && game.ConnectionTrack==5 &&
                        game.CompanionVisible && age>=0 && age<1.5f,
                        $"localized transfer plan frame={frame} age={age:F3} open={Open()} "+
                        $"level={hub.Level} visible={game.CompanionVisible} "+DoorState("plan"));
                    CaptureCompanionFrame("second-hall-plan",Page.Ride);
                    Check(frame==Time.frameCount,"plan captured in checked frame");
                    Debug.Log($"Station plan {role} frame={frame} age={age:F3} track=5");
                }
                finally {game.ProbePlan=false;}
                yield return null;
                Check(!Open() && HudVisible() && Trip.Hub==hub && Vector3.Distance(before,hub.Position)<.001f &&
                    game.Connection==DepartureCue.Change && journal.TicketCount==0,
                    "release plan in place "+DoorState("release"));
                Mark(role+".study.plan",Words.Codes[game.Text.Current]+" B1 C 5 released");
            }

            // Read the formatter CityHud uses for the top-right departure timer.
            // The player's own clock and actual service anchor independently
            // tell us how long that stop should last.
            var formatter=typeof(Journey).GetMethod("Seconds",
                System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
            double dwellStart=0;
            IEnumerator ClockView(string phase,string image=null)
            {
                if(image!=null)
                {
                    // Resume immediately after the end-of-frame screenshot,
                    // before another Update can tick the passenger clock.
                    var capture=CompanionFrame(image,Page.Ride);
                    while(capture.MoveNext())yield return capture.Current;
                }
                bool departed=phase=="departed";
                string code=Words.Codes[game.Text.Current];
                string text=(string)formatter.Invoke(null,new object[]{Trip.Remaining});
                double now=game.RailTime;
                Check(HudVisible() && game.ShowTrainClock && code==(host?"en":"ja") && ticket.Phase==TransferPhase.RideSecond &&
                    game.CurrentTicket==ticket && Trip.Stop.Name=="二重橋前" && Trip.Next.Name=="日比谷" &&
                    Trip.Line.Code=="C" && Trip.Direction==1 && Trip.Shared && Trip.Riding &&
                    Trip.RunStart==dwellStart && Trip.Dwell==31 && Trip.Moving==departed &&
                    (image==null || Trip.Boarding) && game.Connection==DepartureCue.Together &&
                    journal.TicketCount==0 && !journal.HasStamp(ticket.Ticket) &&
                    System.Math.Abs(now-dwellStart-Trip.Time)<.02,"same Nijubashimae service "+phase);
                Mark(role+".study.clock."+phase,string.Format(Invariant,
                    "{0} {1} {2:F5} {3:F5} {4:F5} {5:F5} {6:F5} {7}",code,text,dwellStart,now,
                    Trip.Dwell,Trip.Remaining,Trip.Run,game.Text[departed?"arr":"dep"]));
            }

            float PeerAge()
            {
                var peer=peers[id];
                return peer==null?float.PositiveInfinity:
                    Time.unscaledTime-(float)peer.GetType().GetField("SeenAt").GetValue(peer);
            }
            string DoorState(string phase)
            {
                var p=peers[id]!=null?partner():default;
                return $"track 5 {phase} {role} frame={Time.frameCount} lang={Words.Codes[game.Text.Current]} "+
                    $"online={game.Online} shared={Trip.Shared} page={game.Page} hud={HudVisible()} clock={game.ShowTrainClock} "+
                    $"pair={game.CompanionStatus} visible={game.CompanionVisible} lost={game.CompanionSignalLost} "+
                    $"age={PeerAge():F3} status={game.CompanionStatusKey??"-"} peerTicket={p.ticket} peerAboard={p.riding} "+
                    $"run={Trip.RunStart:F3} peerRun={p.arrival:F3} stop={Trip.Line.Code}/{Trip.Stop.Name}/{Trip.Direction} "+
                    $"platform={hub.OnPlatform} riding={Trip.Riding} remaining={Trip.Remaining:F3} moving={Trip.Moving} "+
                    $"boarding={Trip.Boarding} gap={Trip.DoorGap:F2} prompt={Trip.Prompt} hidden={game.SuppressDoorPrompt} "+
                    $"cue={Trip.AtPlatform}/{game.TicketPlatform}/{game.Connection} track={game.ConnectionTrack}/{ticket.BoardingTrack} "+
                    $"ticket={ticket.Phase} wrongWay={ticket.WrongWay} stamps={journal.TicketCount}";
            }

            void CheckDoor(string phase,PlatformCue expected)
            {
                bool open=expected==PlatformCue.Board;
                string code=Words.Codes[game.Text.Current];
                Check(HudVisible() && game.ShowTrainClock && game.CompanionStatusKey=="pairReady" &&
                    code==(host?"en":"ja") && game.TicketPlatform==expected &&
                    Trip.Hub==hub && Trip.Shared && hub.OnPlatform && !Trip.Riding && Trip.Direction==1 &&
                    Trip.Line.Code=="C" && Trip.Stop.Name=="大手町" && game.ConnectionTrack==5 && ticket.BoardingTrack==5 &&
                    Trip.Moving!=open && Trip.Boarding==open && (Trip.Prompt==Action.Board)==open &&
                    !game.SuppressDoorPrompt && ticket.Phase==TransferPhase.BoardSecond &&
                    !ticket.WrongWay && journal.TicketCount==0,DoorState(phase));
                if(open)
                {
                    var peer=partner();
                    float age=PeerAge();
                    Check(peer.id==id && peer.ticket==2 && TokyoPresence.OnPlatform(network,peer) &&
                        TokyoPresence.SameTrain(TokyoPresence.Describe(Trip),peer) && age>=0 && age<1.5f &&
                        game.Connection==DepartureCue.Board && Trip.Remaining>=10,DoorState("open partner"));
                    Mark(role+".study.ready",string.Format(Invariant,"{0:F3} {1:F3} {2:F8}",Trip.RunStart,peer.arrival,age));
                }
                Mark(role+".study."+phase,string.Format(Invariant,"{0} {1} {2} {3} {4:F3}",
                    code,game.ConnectionTrack,game.TicketPlatform,Trip.Prompt==Action.Board?1:0,Trip.Remaining));
            }

            IEnumerator Opening(double arrival)
            {
                // A shared file only confirms the host's doors. On a busy
                // machine the next pose may still describe the previous run.
                // Wait for that packet, never for a particular HUD result.
                float end=Time.realtimeSinceStartup+(host?160:165);
                bool reported=false;
                while(true)
                {
                    if(!game.Online || game.CompanionStatus!=CompanionState.Paired || game.CompanionId!=id ||
                        Time.realtimeSinceStartup>=end || Trip.RunStart>arrival+.01 ||
                        Trip.RunStart>=arrival-.01 && Trip.Time>=Trip.Dwell-10)
                        Check(false,DoorState("missed opening"));
                    if(Trip.Boarding && System.Math.Abs(Trip.RunStart-arrival)<.01)
                    {
                        float age=PeerAge();
                        if(age>=1.5f)
                        {
                            Check(game.CompanionSignalLost && game.TicketPlatform==PlatformCue.Hold &&
                                game.SuppressDoorPrompt && game.CanBoardSeparately && game.CompanionStatusKey==null,
                                DoorState("unexpected stale prompt"));
                        }
                        else if(age>=0 && TokyoPresence.SameTrain(TokyoPresence.Describe(Trip),partner()) &&
                            (host || Marked("study.doors")))break;
                        if(!reported)
                        {
                            Debug.Log("Journey lab waiting • "+DoorState("opening"));
                            reported=true;
                        }
                    }
                    yield return null;
                }
                if(host)Mark("study.doors");
                Trip.Yaw=-90;
                Trip.Pitch=6;
                // As in ClockView, check the very frame that IMGUI drew. A
                // later Update could receive another pose or expire this one.
                var capture=CompanionFrame("second-open",Page.Ride);
                while(capture.MoveNext())yield return capture.Current;
                CheckDoor("open",PlatformCue.Board);
            }

            IEnumerator Confirm(string phase,TransferPhase expected,string stop)
            {
                bool done=expected==TransferPhase.Complete;
                bool riding=expected==TransferPhase.RideSecond;
                bool Together()
                {
                    if(!game.CompanionVisible || game.CompanionId!=id || ticket.Phase!=expected ||
                        game.CompanionTicket!=(done?0:2) || game.TicketRiders(2)!=(done?0:2))return false;
                    var p=partner();
                    if(p.id!=id || p.stop!=Trip.Index || p.direction!=Trip.Direction || p.riding!=riding ||
                        TokyoPresence.Line(network,p)!=Trip.Line || !TokyoPresence.Valid(network,p,game.RailTime))
                        return false;
                    if(riding)return TokyoPresence.SameTrain(TokyoPresence.Describe(Trip),p) &&
                        game.Connection==DepartureCue.Together;
                    if(expected==TransferPhase.Walk)return Trip.InPassage && Trip.Hub.Level==1 &&
                        !TokyoPresence.OnPlatform(network,p) && Vector3.Distance(Trip.Hub.Position,p.feet)<1;
                    return TokyoPresence.OnPlatform(network,p) && Vector3.Distance(game.World(p),Trip.Feet)>1;
                }
                yield return Until(Together,"both travellers at "+phase,65);
                Check(game.CurrentTicket==ticket && !ticket.WrongWay && game.PeerCount==1 && game.Online &&
                    game.Silent && !NetworkVoice() && Trip.Shared && Trip.Riding==riding &&
                    Trip.Line.Code==(expected==TransferPhase.Walk?"M":"C") && Trip.Stop.Name==stop &&
                    journal.TicketCount==(done?1:0) && journal.HasStamp(ticket.Ticket)==done,
                    "incorrect individual progress "+phase);
                if(phase=="hall")yield return HallViews();
                else if(phase=="platform")
                {
                    // Both cameras follow the tail of the same train, then
                    // turn to face the head of its successor on this edge.
                    if(host)
                    {
                        yield return Until(()=>Trip.AtPlatform==PlatformCue.Departing && Trip.Remaining>74,
                            "departing service",145);
                        Mark("study.clear");
                    }
                    else yield return Until(()=>Marked("study.clear") && Trip.AtPlatform==PlatformCue.Departing,
                        "same departing service",150);
                    Trip.Yaw=0;
                    yield return CompanionFrame("second-platform",Page.Ride);
                }
                else if(phase=="through")
                {
                    yield return Until(()=>Trip.Time>=5.25f,"first departure timer");
                    yield return ClockView("early","second-through");
                }
                else yield return CompanionFrame("second-"+phase,Page.Ride);
                Mark(role+".study."+phase,$"{Trip.Line.Code} {stop} {ticket.Phase} stamps={journal.TicketCount}");
                yield return Until(()=>Marked(other+".study."+phase),"other passenger at "+phase,65);
            }

            IEnumerator WalkTo(float x,float z)
            {
                Vector3 d=new Vector3(x,hub.Position.y,z)-hub.Position;
                Trip.Yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg-hub.Bearing;
                int n=Mathf.CeilToInt(d.magnitude/.17f);
                var pace=new WaitForSecondsRealtime(.035f);
                for(int i=0;i<n;i++)
                {
                    Check(game.Online && Trip.Shared && !Trip.Riding && Trip.Hub==hub &&
                        ticket.Phase is TransferPhase.Walk or TransferPhase.BoardSecond,"continuous walk");
                    Trip.Walk(Vector2.up,d.magnitude/n);
                    yield return pace;
                }
                var actual=hub.Position;
                Check(Mathf.Abs(actual.x-x)<.04f && Mathf.Abs(actual.z-z)<.04f,
                    $"blocked at {actual} on the way to {x}, {z}");
            }

            Check(game.CompactHud && game.GuidingTransfer && !game.ShowTrainClock &&
                !Trip.InPassage && hub.OnPlatform,"no deadline for the transfer after alighting");
            // Follow the printed route through the building passage and
            // take the north Chiyoda stairs, rather than the south detour.
            yield return WalkTo(205.88f,hub.Position.z);
            yield return WalkTo(205.88f,183);
            yield return WalkTo(172,183);
            yield return Confirm("hall",TransferPhase.Walk,"大手町");
            Check(hub.GuideTo("C",1).StartsWith("↑"),"continue west through B1");
            yield return WalkTo(30,183);
            yield return WalkTo(30,96);
            yield return WalkTo(.61f,96);
            yield return WalkTo(.61f,75.7f);
            yield return WalkTo(3.52f,75.7f);
            yield return WalkTo(3.52f,host?72.33f:67.67f);
            Check(Trip.Direction==1 && hub.OnPlatform && Trip.DoorGap<1.38f,"two doors on track 5");
            yield return Confirm("platform",TransferPhase.BoardSecond,"大手町");
            CheckDoor("leaving",PlatformCue.Departing);
            yield return Until(()=>Trip.AtPlatform==PlatformCue.Wait && Trip.Remaining<46,"empty track 5",70);
            yield return CompanionFrame("second-empty",Page.Ride);
            CheckDoor("wait",PlatformCue.Wait);
            yield return Until(()=>Marked(other+".study.wait"),"both passengers waiting");
            Trip.Yaw=-167;
            yield return Until(()=>Trip.AtPlatform==PlatformCue.Arriving && Trip.Remaining<24,"approaching train",45);
            yield return CompanionFrame("second-incoming",Page.Ride);
            CheckDoor("incoming",PlatformCue.Arriving);
            double expectedArrival=Trip.RunStart+Trip.Line.Timetable.Interval;
            yield return Until(()=>Marked(other+".study.incoming"),"both passengers see the next train");
            yield return Opening(expectedArrival);
            yield return Until(()=>Marked(other+".study.open"),"both saw the open doors");
            // Let one passenger board first and keep the other in the
            // doorway until both independent screens show the split.
            if(host)
            {
                Check(game.UseTokyoAction()==Action.Board,"host boards first");
                Check(game.CrossingDoor,"enter Chiyoda doorway");
                yield return Until(()=>!game.CrossingDoor,"clear Chiyoda doorway",6);
            }
            string status=host?"pairOutside":"pairOnTrain";
            yield return Until(()=>game.CompanionStatusKey==status && Trip.Riding==host &&
                partner().riding!=host && Trip.Boarding,"one passenger inside",12);
            yield return CompanionFrame("second-one",Page.Ride);
            Check(HudVisible() && game.CompanionStatusKey==status && Trip.Boarding &&
                ticket.MayStepBack(game.Connection)==host &&
                Trip.Riding==host && partner().riding!=host && journal.TicketCount==0,"one on board");
            Mark(role+".study.one",status);
            yield return Until(()=>Marked(other+".study.one"),"both see one passenger aboard",10);
            if(!host)
            {
                Check(game.UseTokyoAction()==Action.Board,"guest follows");
                Check(game.CrossingDoor,"enter Chiyoda doorway");
                yield return Until(()=>!game.CrossingDoor,"clear Chiyoda doorway",6);
            }
            yield return Until(()=>game.CompanionStatusKey=="pairAboard" &&
                game.Connection==DepartureCue.Together && Trip.Riding && partner().riding &&
                Trip.Boarding,"both passengers inside",12);
            yield return CompanionFrame("second-both",Page.Ride);
            Check(HudVisible() && game.CompanionStatusKey=="pairAboard" && Trip.Boarding &&
                !ticket.MayStepBack(game.Connection) &&
                Trip.Riding && partner().riding && journal.TicketCount==0,"together before doors close");
            Mark(role+".study.both",game.CompanionStatusKey);
            Mark(role+".study.service",Trip.RunStart.ToString("F3",Invariant));
            yield return Until(()=>Trip.Moving && Trip.Travel>15,"train underway",70);
            yield return Confirm("train",TransferPhase.RideSecond,"大手町");
            yield return Until(()=>Trip.Stop.Name=="二重橋前" && Trip.Boarding,"intermediate stop",110);
            dwellStart=Trip.RunStart;
            Check(System.Math.Abs(dwellStart-double.Parse(Value(role+".study.service"),Invariant)-
                Trip.Line.Timetable.Duration(ticket.Ticket.SecondHub,1))<.01,"same train arrives at intermediate stop");
            yield return Confirm("through",TransferPhase.RideSecond,"二重橋前");
            yield return Until(()=>Trip.Time>=10.25f,"second departure timer");
            yield return ClockView("later","second-through-later");
            yield return Until(()=>Trip.Time>=30.2f || Trip.Moving,"last second of dwell",32);
            yield return ClockView("last");
            yield return Until(()=>Trip.Moving,"departure at end of dwell",4);
            yield return ClockView("departed");
            yield return Until(()=>Trip.Stop.Name=="日比谷" && ticket.Phase==TransferPhase.LeaveSecond &&
                Trip.Prompt==Action.Leave,"arrival at Hibiya",150);
            Check(game.UseTokyoAction()==Action.Leave,"alight at Hibiya");
            Check(game.CrossingDoor,"leave through Hibiya doorway");
            yield return Until(()=>!game.CrossingDoor,"clear doorway at Hibiya",6);
            yield return Confirm("arrival",TransferPhase.Complete,"日比谷");
            var reloaded=new TravelJournal(network);
            reloaded.Merge(PlayerPrefs.GetString(key));
            Check(reloaded.TicketCount==1 && reloaded.HasStamp(ticket.Ticket) && !journal.Stamp(ticket),
                "persisted exactly once in isolated journal");
            Mark(role+".study.saved",role+" "+ticket.Ticket.Id+" 1");
        }
    }
}
