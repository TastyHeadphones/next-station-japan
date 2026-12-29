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
                Check(Trip.Use()==Action.Leave,"alight at "+station);
                yield return null;
            }

            IEnumerator Waiting()
            {
                var cue=host?DepartureCue.WaitHere:DepartureCue.Regroup;
                yield return Until(()=>Marked(other+".split.departure") && game.Connection==cue,
                    "meeting point while one passenger waits",154);
                Check(!game.CompanionVisible && Trip.Riding!=host && game.TicketRiders(11)==2,
                    "no cross-station marker or position shortcut");
                if(host)
                {
                    for(int i=1;i<Words.Codes.Length;i++)
                    {
                        typeof(Words).GetProperty("Current").SetValue(game.Text,i);
                        yield return CompanionView("wait-"+Words.Codes[i],Page.Ride);
                    }
                    typeof(Words).GetProperty("Current").SetValue(game.Text,0);
                }
                yield return CompanionView("waiting",Page.Ride);
                Mark(role+".split.waiting",cue.ToString());
                yield return Until(()=>Marked(other+".split.waiting"),"other side of the meeting point",26);
            }
            if(MissDeparture && !host)yield return Waiting();
            yield return ExitAt("御茶ノ水",TransferPhase.LeaveFirst);
            Trip.Yaw=-66;
            if(MissDeparture)
            {
                yield return Until(()=>game.Connection==DepartureCue.Change,"walk to other platform",6);
                Check(ticket.Phase==TransferPhase.Walk && Trip.Line.Code=="JB" && journal.TicketCount==0 &&
                    game.TicketRiders(11)==2 && Trip.Stop.Name=="御茶ノ水","independent first arrival");
                yield return CompanionView("local",Page.Ride);
                Mark(role+".finish.local","JB 御茶ノ水 Walk stamps=0");
            }
            else yield return Checkpoint("local",TransferPhase.Walk,"JB","御茶ノ水");
            var start=Trip.Kanda.Position;
            yield return RiverLeg(new Vector3(-11.9f,0,start.z),-90);
            Check(Trip.Direction==-1 && !ticket.WrongWay && Trip.DoorGap<1.38f,"eastbound track 4");
            Trip.Yaw=host?38:143;
            if(MissDeparture && host)
            {
                yield return Waiting();
                yield return Until(()=>game.CompanionVisible,"rider joins leader at the interchange",200);
                yield return Until(()=>game.Connection!=DepartureCue.WaitHere,"both on track 4",34);
            }
            yield return Checkpoint("crossing",TransferPhase.BoardSecond,"JC","御茶ノ水");
            if(host)
            {
                yield return Until(()=>Trip.Boarding && Trip.Time<Trip.Dwell-10,"rapid opening",148);
                Mark("rapid.open");
            }
            else yield return Until(()=>Marked("rapid.open") && Trip.Boarding,"rapid platform",150);
            Check(Trip.Use()==Action.Board,"rapid boarding");
            Trip.Yaw=host?180:0;
            yield return Until(()=>{
                var peer=((IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game))[id];
                return ((Pose)peer.GetType().GetField("Pose").GetValue(peer)).riding;
            },"both on rapid");
            yield return Checkpoint("rapid",TransferPhase.RideSecond,"JC","御茶ノ水");
            yield return ExitAt("神田",TransferPhase.LeaveSecond);
            Trip.Yaw=host?175:5;
            yield return Checkpoint("stamp",TransferPhase.Complete,"JC","神田");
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
