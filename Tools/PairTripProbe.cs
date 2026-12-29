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

            yield return ExitAt("御茶ノ水",TransferPhase.LeaveFirst);
            Trip.Yaw=-66;
            yield return Checkpoint("local",TransferPhase.Walk,"JB","御茶ノ水");
            var start=Trip.Kanda.Position;
            yield return RiverLeg(new Vector3(-11.9f,0,start.z),-90);
            Check(Trip.Direction==-1 && !ticket.WrongWay && Trip.DoorGap<1.38f,"eastbound track 4");
            Trip.Yaw=host?38:143;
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
