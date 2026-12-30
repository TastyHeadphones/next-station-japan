using System.Collections;
using UnityEngine;

namespace Shiosai.NetworkLab
{
    public sealed partial class NetworkJourney
    {
        // Run the ordinary client while the second place is still free. Only
        // after a compatible guest has joined do we try a third sample user.
        IEnumerator SampleRefusal()
        {
            bool full=role=="overflow";
            session=FindAnyObjectByType<RideSession>();
            Check(session && SampleTrip.Pair==full && SampleTrip.Active==full && !SampleTrip.Solo,
                "refusal client scope");
            var status=typeof(Journey).GetField("status",PrivateField);
            yield return Until(()=>{
                Check(game.Silent && !NetworkVoice() && !game.Online && !session.Admitted &&
                    session.LocalId==-1 && game.PeerCount==0,"rejected client obtained session state");
                string reason=(string)status.GetValue(game);
                return game.Page==Page.Together && (full?reason=="roomFull":reason is "lost" or "incompatible");
            },"sample refusal "+role,24);
            Mark(role+".passed",full?"roomFull":"disconnected");
        }

        IEnumerator SamplePair()
        {
            bool host=role=="host";
            string other=host?"guest":"host";
            var network=game.Network1980;
            var journal=(TravelJournal)typeof(Journey).GetField("journal",PrivateField).GetValue(game);
            Check(SampleTrip.Active && SampleTrip.Pair && !SampleTrip.Solo && SampleTrip.Capacity==2 &&
                !RideScope.Current.CanJoin(null) && !RideScope.Current.CanJoin(false) &&
                RideScope.Current.CanJoin(true) && SteamLobbyPolicy.Capacity==2 && network.Lines.Count==4 &&
                network.Line("M")!=null && network.Line("T")!=null && network.Line("C")!=null &&
                network.Line("I")!=null && journal.Tickets.Length==8 && !game.StartTicket(9),
                "limited private pair profile");
            Mark(role+".sample.scope","M T C I tickets=8 capacity=2 TokyoOnly");
            yield return Until(()=>game.PeerCount==1 && Marked(other+".ready"),"sample pair",60);
            int id=int.Parse(Value(other+".ready"),Invariant);
            if(host)
            {
                Check(game.TicketActive && game.CurrentTicket.Ticket.Ordinal==2,"host starts on ticket 02");
                yield return Until(()=>game.CompanionStatus==CompanionState.Received,"guest invitation");
                Check(game.AcceptCompanion(),"host opts into companion guidance");
            }
            else
            {
                yield return Until(()=>game.HostTicket==2,"host advertises ticket 02");
                Check(!game.TicketActive && game.TicketRiders(2)==1,"guest still has a choice");
                if(Application.isBatchMode)
                {
                    // Use the regular Host’s ticket button path before either
                    // person opts into additional companion guidance.
                    game.Show(Page.Tickets);
                    typeof(Journey).GetField("chosenTicket",PrivateField).SetValue(game,game.HostTicket-1);
                    typeof(Journey).GetMethod("UseTicket",PrivateField).Invoke(game,null);
                    Check(game.TicketActive && game.CurrentTicket.Ticket.Ordinal==2 &&
                        game.CompanionStatus==CompanionState.None,"independent guest ticket");
                }
                Check(game.RequestCompanion(id),"independent guest requests guidance");
                yield return Until(()=>game.CompanionStatus==CompanionState.Paired && game.CompanionTicket==2,
                    "host accepts");
                if(!Application.isBatchMode)
                    Check(game.OpenCompanions() && game.ViewCompanionTicket(2) && !game.TicketActive &&
                        game.CanStartTogether && game.StartTogether(),"explicit guest opt-in");
                Mark("guest.sample.opted","02");
            }
            var ticket=game.CurrentTicket;
            var peers=(IDictionary)typeof(Journey).GetField("peers",PrivateField).GetValue(game);
            Pose Partner()
            {
                var peer=peers[id];
                return (Pose)peer.GetType().GetField("Pose").GetValue(peer);
            }
            IEnumerator Observe(string phase,TransferPhase expected,string station)
            {
                bool aboard=expected==TransferPhase.RideFirst;
                bool Together()
                {
                    if(!game.CompanionVisible || game.CompanionId!=id || game.CompanionTicket!=2 ||
                       game.TicketRiders(2)!=2 || ticket.Phase!=expected)return false;
                    var peer=Partner();
                    if(peer.id!=id || peer.riding!=aboard || peer.stop!=Trip.Index || peer.direction!=-1 ||
                       Trip.Line!=TokyoPresence.Line(network,peer) ||
                       !TokyoPresence.Valid(network,peer,game.RailTime))return false;
                    if(aboard)return TokyoPresence.SameTrain(TokyoPresence.Describe(Trip),peer) &&
                        game.Connection==DepartureCue.Together;
                    if(Vector3.Distance(game.World(peer),Trip.Feet)<.85f)return false;
                    if(expected==TransferPhase.BoardFirst)return Journey.AtTicketStart(ticket.Ticket,peer);
                    return Trip.Hub!=null && Trip.Hub.OnPlatform && TokyoPresence.OnPlatform(network,peer) &&
                        game.Connection==DepartureCue.Change && game.ConnectionTrack==5;
                }
                yield return Until(Together,"sample partner at "+phase,12);
                Check(game.Silent && !NetworkVoice() && session.Admitted && game.Online && game.PeerCount==1 &&
                    Trip.Shared && Trip.Riding==aboard && Trip.Line.Code=="M" && Trip.Stop.Name==station &&
                    Trip.Direction==-1 && game.CurrentTicket==ticket && ticket.Ticket.Ordinal==2 && !ticket.WrongWay,
                    "same ticket on the sampled route");
                Mark(role+".sample."+phase,$"peer={id} M {station} {expected} ticket=2");
                yield return Await(other+".sample."+phase);
            }
            yield return Observe("platform",TransferPhase.BoardFirst,"東京");
            yield return Until(()=>Marked("overflow.passed"),"full pair rejects extra passenger",40);
            if(host)
            {
                yield return Until(()=>Trip.Boarding && Trip.Time<Trip.Dwell-10,"Tokyo opening",150);
                Mark("sample.doors");
            }
            else yield return Until(()=>Marked("sample.doors") && Trip.Boarding,"shared Tokyo opening",155);
            Check(game.UseTokyoAction()==Action.Board,"board actual Marunouchi train");
            yield return Until(()=>!game.CrossingDoor,"clear first doorway",6);
            Mark(role+".sample.service",Trip.RunStart.ToString("F3",Invariant));
            // Move to separate doors without seeking or moving the train clock.
            Trip.Yaw=0;
            float door=Trip.Line.DoorNear(host?3:-3);
            while(Mathf.Abs(Trip.Feet.z-door)>.01f)
            {
                float dz=door-Trip.Feet.z;
                Trip.Walk(Vector2.up*Mathf.Sign(dz),Mathf.Min(.17f,Mathf.Abs(dz)));
                yield return new WaitForSecondsRealtime(.045f);
            }
            yield return Until(()=>Trip.Moving && Trip.Travel>15,"train underway",70);
            yield return Observe("moving",TransferPhase.RideFirst,"東京");
            yield return Until(()=>Trip.Stop.Name=="大手町" && ticket.Phase==TransferPhase.LeaveFirst &&
                Trip.Prompt==Action.Leave,"arrival at Otemachi",116);
            Check(game.UseTokyoAction()==Action.Leave,"alight together");
            yield return Until(()=>!game.CrossingDoor,"step onto Marunouchi platform",6);
            yield return Observe("change",TransferPhase.Walk,"大手町");
            // A nested coroutine can return control a frame after the check.
            // Sample and record the live cue together, before yielding again.
            double deadline=Time.realtimeSinceStartupAsDouble+12;
            int onward;
            while(true)
            {
                Check(game.CompanionStatus==CompanionState.Paired && !Trip.Riding &&
                    Trip.Stop.Name=="大手町" && ticket.Phase==TransferPhase.Walk,"alighted pair");
                onward=game.ConnectionTrack;
                if(!game.CompanionSignalLost && game.Connection==DepartureCue.Change && onward>0)break;
                Check(Time.realtimeSinceStartupAsDouble<deadline,"fresh onward track after both passengers alight");
                yield return null;
            }
            Check(onward==5,"incorrect Chiyoda track "+onward);
            Mark(role+".sample.next",ticket.NextLine.Code+" "+onward.ToString(Invariant)+" "+
                ticket.NextLine.Stops[ticket.NextIndex].Name);
        }
    }
}
