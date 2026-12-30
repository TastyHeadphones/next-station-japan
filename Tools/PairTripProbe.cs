// Installed only in the disposable companiontrial test assembly by check_companion_window.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace Shiosai.NetworkLab
{
    public sealed partial class NetworkJourney
    {
        // A private, empty journal for each process. Do not reset a player's
        // preferences or merge the host and guest's stamps on the same Mac.
        void FreshJournal()
        {
            Check(NativeCompanion && game.Silent && companionViews && !NetworkVoice(),"isolated journal");
            typeof(Journey).GetField("journal",PrivateField).SetValue(game,new TravelJournal(game.Network1980));
            typeof(Journey).GetField("journalKey",PrivateField).SetValue(game,"TestTicket11."+role);
        }

        bool MissDeparture=>System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-nsj-missed")>=0;

        IEnumerator TrackFour(string phase)
        {
            yield return Until(()=>game.ConnectionTrack==4,"track 4 at "+phase,3);
            int track=game.ConnectionTrack;
            Check(game.CurrentTicket.Ticket.Ordinal==11 && track==4,"ticket 11 track at "+phase);
            Mark(role+".track."+phase,track.ToString(Invariant));
        }

        IEnumerator SeparateLocals()
        {
            bool host=role=="host";
            string other=host?"guest":"host";
            double first=Trip.RunStart;
            if(host)
            {
                Check(Trip.Use()==Action.Board,"leader boards first local");
                Trip.Yaw=Trip.Side*90;
            }
            IEnumerator Read(string phase,DepartureCue expected)
            {
                yield return Until(()=>game.Connection==expected && Trip.Riding==host,phase+" guidance",7);
                yield return CompanionView(phase,Page.Ride);
                Check(game.Connection==expected && game.TicketRiders(11)==2 && game.CompanionStatus==CompanionState.Paired,
                    "separate local cues "+phase);
                if(phase=="missed")yield return TrackFour(phase);
                Mark(role+".split."+phase,expected.ToString());
                yield return Until(()=>Marked(other+".split."+phase),phase+" on both players",10);
            }
            yield return Read("open",host?DepartureCue.OnboardWait:DepartureCue.JoinTrain);
            yield return Until(()=>Trip.Moving && Trip.Time>Trip.Dwell+3,"doors close with the other still outside",40);
            yield return Read("missed",host?DepartureCue.Regroup:DepartureCue.NextService);
            if(!host)
            {
                yield return Until(()=>Trip.Boarding && Trip.Prompt==Action.Board,"following local",160);
                Check(Trip.Use()==Action.Board,"guest boards the following local");
                Trip.Yaw=3;
            }
            double following=first+(host?0:Trip.Line.Timetable.Interval);
            Check(System.Math.Abs(Trip.RunStart-following)<.05,"consecutive local services");
            Mark(role+".split.departure",Trip.RunStart.ToString("F3",Invariant));
            Mark(role+".split.interval",Trip.Line.Timetable.Interval.ToString("F3",Invariant));
            yield return TrackFour("aboard");
            yield return CompanionView("aboard",Page.Ride);
            Mark(role+".pair.aboard","ticket="+game.CurrentTicket.Ticket.Ordinal+
                " partner="+game.CompanionTicket+" page="+game.Page);
        }

        IEnumerator FinishPairTrip(int id)
        {
            bool host=role=="host";
            string other=host?"guest":"host";
            var ticket=game.CurrentTicket;
            var journal=(TravelJournal)typeof(Journey).GetField("journal",PrivateField).GetValue(game);
            Check(ticket.Ticket.Ordinal==11 && journal.TicketCount==0,"empty trial at departure");

            IEnumerator Checkpoint(string phase,TransferPhase expected,string route,string station)
            {
                yield return Until(()=>game.CompanionVisible && game.CurrentTicket==ticket && ticket.Phase==expected &&
                    game.CompanionTicket==(expected==TransferPhase.Complete?0:11),"pair phase "+phase,12);
                Check(game.Online && game.Silent && !NetworkVoice() && game.CompanionId==id && Trip.Shared &&
                    Trip.Line.Code==route && Trip.Stop.Name==station && Trip.Riding==(phase=="rapid") &&
                    game.TicketRiders(11)==(expected==TransferPhase.Complete?0:2),"travel together "+phase);
                int stamps=expected==TransferPhase.Complete?1:0;
                Check(journal.TicketCount==stamps && journal.HasStamp(ticket.Ticket)==(stamps==1),
                    "individual stamp at "+phase);
                if(Trip.Riding)
                {
                    var peer=((IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game))[id];
                    var pose=(Pose)peer.GetType().GetField("Pose").GetValue(peer);
                    Check(pose.riding && TokyoPresence.SameTrain(TokyoPresence.Describe(Trip),pose),"same rapid");
                }
                if(MissDeparture && phase=="rapid")
                {
                    Check(game.Connection==DepartureCue.Together,"reunited on the same train");
                    Mark(role+".split.rapid",Trip.RunStart.ToString("F3",Invariant));
                }
                if(MissDeparture && phase=="crossing")
                {
                    yield return Until(()=>game.Connection is DepartureCue.WaitDoors or DepartureCue.Board,
                        "reunited on platform",6);
                    yield return TrackFour(phase);
                    int remaining=game.CompanionArrival;
                    Check(remaining==-1,"arrival cleared after reunion");
                    Mark(role+".split.arrival",remaining.ToString(Invariant));
                    Mark(role+".split.rejoined",game.Connection.ToString());
                }
                yield return CompanionView(phase,Page.Ride);
                string key=".finish."+phase;
                Mark(role+key,$"{route} {station} {expected} stamps={stamps}");
                yield return Until(()=>Marked(other+key),"other passenger "+phase,20);
            }

            // Walk to different doors. No clock changes, seeks, teleports,
            // manual ticket observations or synthetic arrival notifications.
            IEnumerator ExitAt(string station,TransferPhase phase)
            {
                float door=Trip.Line.DoorNear(host?3:-3);
                Trip.Yaw=0;
                while(Mathf.Abs(Trip.Feet.z-door)>.01f)
                {
                    float dz=door-Trip.Feet.z;
                    Trip.Walk(Vector2.up*Mathf.Sign(dz),Mathf.Min(.12f,Mathf.Abs(dz)));
                    yield return new WaitForSecondsRealtime(.044f);
                }
                Trip.Yaw=Trip.Side*90;
                yield return Until(()=>Trip.Stop.Name==station && game.CurrentTicket.Phase==phase &&
                    Trip.Prompt==Action.Leave,"doors at "+station,200);
                if(phase==TransferPhase.LeaveSecond)
                {
                    // Alight in sequence so both sides have to interpret
                    // the final change from an active ticket to the platform.
                    Mark(role+".final.doors","aboard");
                    yield return Until(()=>Marked(other+".final.doors"),"both at the last stop",7);
                    if(!host)
                    {
                        yield return Until(()=>game.CompanionStatusKey=="pairOutside" &&
                            game.Connection==DepartureCue.GetOff,"companion just stepped off",6);
                        Check(Trip.Riding && !game.ArrivalPortrait && !game.Caption().Together,
                            "no early arrival photograph");
                        Mark("guest.final.inside","GetOff");
                        yield return Until(()=>Marked("host.final.outside"),"companion waiting",6);
                    }
                }
                Check(Trip.Use()==Action.Leave,"alight at "+station);
                if(phase==TransferPhase.LeaveSecond && host)
                {
                    yield return Until(()=>game.CompanionStatusKey=="pairRiding","waiting on platform",5);
                    Mark("host.final.outside","pairRiding");
                }
                yield return null;
            }

            int ArrivalSample(string phase)
            {
                var peer=((IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game))[id];
                var pose=(Pose)peer.GetType().GetField("Pose").GetValue(peer);
                var route=ticket.Ticket;
                Check(pose.riding && pose.stop==route.Origin && pose.direction==route.FirstDirection &&
                    TokyoPresence.Line(game.Network1980,pose)==route.First && route.FirstStops==1,
                    "late passenger aboard the local");
                double duration=route.First.Timetable.Duration(route.Origin,route.FirstDirection);
                double now=game.RailTime;
                int seconds=game.CompanionArrival;
                Check(seconds>0 && System.Math.Abs(pose.arrival+duration-now-seconds)<=1.05,
                    "remaining time to Ochanomizu "+phase);
                Mark(role+".eta."+phase,string.Format(Invariant,"{0} {1:F3} {2:F3} {3:F3}",
                    seconds,pose.arrival,duration,now));
                return seconds;
            }

            IEnumerator Waiting()
            {
                var cue=host?DepartureCue.WaitHere:DepartureCue.Regroup;
                yield return Until(()=>Marked(other+".split.departure") && game.Connection==cue,
                    "meeting point while one passenger waits",154);
                Check(!game.CompanionVisible && Trip.Riding!=host && game.TicketRiders(11)==2,
                    "no cross-station marker or position shortcut");
                // Let the real guest boarding pose reach the host before either
                // player starts cycling the localized waiting views.
                int initial=0;
                if(host)
                {
                    yield return Until(()=>game.CompanionArrival>0,"following local ETA",12);
                    initial=ArrivalSample("first");
                    Check(initial>30,"initial ETA to the hub");
                }
                else yield return Until(()=>Marked("host.eta.first"),"leader sees guest aboard",35);
                yield return TrackFour("waiting");
                yield return Until(()=>Marked(other+".track.waiting"),"both ready for waiting views",24);
                if(host)Check(game.LetTrainPass,"earlier rapid cannot meet this local");
                else Check(Trip.Prompt==Action.Leave && game.SuppressDoorPrompt,
                    "no premature exit hint at the origin");
                int original=game.Text.Current;
                Check(Words.Codes[original]==(host?"en":"ja"),"waiting language");
                var language=typeof(Words).GetProperty("Current");
                try
                {
                    // Both defaults first, then all other languages. The train
                    // and the independent clocks keep running throughout.
                    for(int n=0;n<Words.Codes.Length;n++)
                    {
                        int index=host?n:n==0?original:n==original?0:n;
                        language.SetValue(game.Text,index);
                        yield return CompanionView(n==0?"waiting":"wait-"+Words.Codes[index],Page.Ride);
                        Check(game.Text.Current==index && game.Connection==cue && game.ConnectionTrack==4 &&
                            !game.CompanionVisible && Trip.Riding!=host && game.TicketRiders(11)==2,
                            "waiting for reunion "+Words.Codes[index]);
                        string step=".waitview."+n.ToString(Invariant);
                        Mark(role+step,Words.Codes[index]);
                        yield return Until(()=>Marked(other+step),"waiting views "+step,18);
                    }
                }
                finally {language.SetValue(game.Text,original);}
                Mark(role+".split.language",Words.Codes[game.Text.Current]);
                if(host)
                {
                    yield return Until(()=>game.CompanionArrival<initial && game.CompanionArrival>0,"ETA ticks",5);
                    Check(ArrivalSample("last")<initial,"countdown during localized views");
                }
                Mark(role+".split.waiting",cue.ToString());
                yield return Until(()=>Marked(other+".split.waiting"),"other side of the meeting point",50);
            }
            if(MissDeparture && !host)yield return Waiting();
            yield return ExitAt("御茶ノ水",TransferPhase.LeaveFirst);
            Trip.Yaw=-66;
            if(MissDeparture)
            {
                yield return Until(()=>game.Connection==DepartureCue.Change,"walk to other platform",6);
                Check(ticket.Phase==TransferPhase.Walk && Trip.Line.Code=="JB" && journal.TicketCount==0 &&
                    game.TicketRiders(11)==2 && Trip.Stop.Name=="御茶ノ水","independent first arrival");
                yield return TrackFour("local");
                yield return CompanionView("local",Page.Ride);
                Mark(role+".finish.local","JB 御茶ノ水 Walk stamps=0");
            }
            else yield return Checkpoint("local",TransferPhase.Walk,"JB","御茶ノ水");
            var start=Trip.Kanda.Position;
            yield return RiverLeg(new Vector3(-11.9f,0,start.z),-90);
            Check(Trip.Direction==-1 && !ticket.WrongWay && Trip.DoorGap<1.38f,"eastbound track 4");
            Trip.Yaw=host?38:143;
            double skipped=0;
            if(MissDeparture && host)
            {
                yield return Waiting();
                // The guest's local cannot reach the island before these
                // doors close. Stay at the same usable doorway for both runs.
                yield return Until(()=>Trip.Boarding && Trip.Prompt==Action.Board,"earlier rapid opens",135);
                skipped=Trip.RunStart;
                bool Passing()=>Trip.Boarding && Trip.Prompt==Action.Board && !Trip.Riding &&
                    game.Connection==DepartureCue.WaitHere && game.ConnectionTrack==4 &&
                    game.LetTrainPass && game.SuppressDoorPrompt && !game.CompanionVisible &&
                    game.CompanionArrival>Trip.Dwell-Trip.Time && Trip.RunStart==skipped;
                yield return Until(Passing,"do not board without companion",5);
                yield return CompanionView("pass",Page.Ride);
                Check(Passing(),"premature Board prompt during wait");
                Mark("host.split.skipped",skipped.ToString("F3",Invariant));
                Mark("host.split.rapidInterval",Trip.Line.Timetable.Interval.ToString("F3",Invariant));
                Mark("host.split.pass","WaitHere track=4 board=hidden pass=1");
                yield return Until(()=>Trip.Moving && !game.LetTrainPass,"earlier rapid leaves",40);
                Check(!Trip.Riding && !Trip.Boarding && Trip.RunStart==skipped && game.CompanionArrival>0 &&
                    game.Connection==DepartureCue.WaitHere && !game.CompanionVisible && game.ConnectionTrack==4 &&
                    ticket.Phase==TransferPhase.BoardSecond && journal.TicketCount==0,"still waiting before reunion");
                Mark("host.split.clear","WaitHere track=4 moving=1 pass=0");
                yield return Until(()=>game.CompanionVisible,"rider joins leader at the interchange",200);
                yield return Until(()=>game.Connection!=DepartureCue.WaitHere,"both on track 4",34);
            }
            yield return Checkpoint("crossing",TransferPhase.BoardSecond,"JC","御茶ノ水");
            if(host)
            {
                yield return Until(()=>Trip.Boarding && Trip.Time<Trip.Dwell-10,"rapid opening",148);
                if(MissDeparture)
                {
                    // Face along the platform toward the other passenger and
                    // open doors. Release the guest only after the capture.
                    Trip.Yaw=24;
                    bool Ready()=>game.CompanionVisible && game.Connection==DepartureCue.Board &&
                        game.ConnectionTrack==4 && !game.LetTrainPass && !game.SuppressDoorPrompt &&
                        Trip.Boarding && Trip.Prompt==Action.Board && !Trip.Riding &&
                        System.Math.Abs(Trip.RunStart-skipped-Trip.Line.Timetable.Interval)<.01;
                    yield return Until(Ready,"board together on the following rapid",5);
                    yield return CompanionView("ready",Page.Ride);
                    Check(Ready(),"board prompt restored after reunion");
                    Mark("host.split.readyService",Trip.RunStart.ToString("F3",Invariant));
                    Mark("host.split.ready","Board track=4 board=shown pass=0");
                }
                Mark("rapid.open");
            }
            else yield return Until(()=>Marked("rapid.open") && Trip.Boarding,"rapid platform",150);
            if(MissDeparture)
            {
                yield return TrackFour("boarding");
                yield return Until(()=>Marked(other+".track.boarding") && game.ConnectionTrack==4,
                    "both ready on track 4",5);
            }
            Check(Trip.Use()==Action.Board,"rapid boarding");
            Trip.Yaw=host?180:0;
            yield return Until(()=>{
                var peer=((IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game))[id];
                return ((Pose)peer.GetType().GetField("Pose").GetValue(peer)).riding;
            },"both on rapid");
            yield return Checkpoint("rapid",TransferPhase.RideSecond,"JC","御茶ノ水");
            yield return ExitAt("神田",TransferPhase.LeaveSecond);
            Trip.Yaw=host?175:5;
            yield return Until(()=>game.ArrivalPortrait && game.CompanionStatusKey=="pairPhoto",
                "both off at Kanda, companion in view",9);
            yield return Checkpoint("stamp",TransferPhase.Complete,"JC","神田");
            // Both clients just encoded their full-size screen. Check the
            // live viewfinder again after those synchronous readbacks. Never
            // reuse the eligibility observed before the checkpoint.
            bool ReadyToPrint()=>game.ArrivalPortrait && game.CompanionStatusKey=="pairPhoto" &&
                game.Caption().Together && !game.Printing;
            if(!ReadyToPrint())
                Debug.Log("Arrival viewfinder • "+role+" "+game.CompanionStatusKey+
                    " visible="+game.CompanionVisible+" stale="+game.CompanionSignalLost+
                    " yaw="+Trip.Yaw+" printing="+game.Printing);
            yield return Until(ReadyToPrint,"live arrival viewfinder after readback",4);
            yield return PairPrint(true);
            Mark(role+".final.print","JC 神田 2 seals");
            yield return Until(()=>Marked(other+".final.print"),"both arrival prints",14);
            if(host)
            {
                var language=typeof(Words).GetProperty("Current");
                var original=language.GetValue(game.Text);
                try
                {
                    for(int i=1;i<Words.Codes.Length;i++)
                    {
                        language.SetValue(game.Text,i);
                        yield return CompanionView("arrival-"+Words.Codes[i],Page.Ride);
                        Check(game.ArrivalPortrait,"framing holds while changing language");
                    }
                }
                finally{language.SetValue(game.Text,original);}
                Mark("host.final.languages","10");
            }
            yield return Until(()=>Marked("host.final.languages"),"arrival translations",22);
            Trip.Yaw+=180;
            yield return Until(()=>!game.ArrivalPortrait && game.CompanionStatusKey=="pairReady" &&
                !game.Caption().Together,"no companion seal after turning away",4);
            Mark(role+".final.away","ordinary");
            yield return Until(()=>Marked(other+".final.away"),"both finish",6);
            Check(!journal.Stamp(ticket) && journal.TicketCount==1,"no duplicate stamp");
            string key="TestTicket11."+role;
            var reloaded=new TravelJournal(game.Network1980);
            reloaded.Merge(PlayerPrefs.GetString(key));
            Check(reloaded.TicketCount==1 && reloaded.HasStamp(ticket.Ticket),"saved stamp");
            Mark(role+".journal","11 x 1");
        }
    }
}
#endif
