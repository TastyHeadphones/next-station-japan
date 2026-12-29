using System.Collections;
using UnityEngine;

namespace Shiosai.NetworkLab
{
    // Optional extension installed solely in a disposable audio-disabled lab.
    public sealed partial class NetworkJourney
    {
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
                yield return CompanionFrame("second-"+phase,Page.Ride);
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

            // Approach the west Marunouchi flight, follow B1 around the
            // ticket tubs and descend the pedestrian side of the C stairs.
            yield return WalkTo(205.88f,hub.Position.z);
            yield return WalkTo(205.88f,183);
            yield return WalkTo(172,183);
            yield return Confirm("hall",TransferPhase.Walk,"大手町");
            yield return WalkTo(172,0);
            yield return WalkTo(.61f,0);
            yield return WalkTo(.61f,25);
            yield return WalkTo(3.52f,25);
            yield return WalkTo(3.52f,host?27:32.33f);
            Check(Trip.Direction==1 && hub.OnPlatform && Trip.DoorGap<1.38f,"two doors on track 5");
            yield return Confirm("platform",TransferPhase.BoardSecond,"大手町");
            Check(game.ConnectionTrack==5,"Chiyoda track 5");
            if(host)
            {
                yield return Until(()=>Trip.Boarding && Trip.Time<Trip.Dwell-10,"Chiyoda doors open",160);
                Mark("study.doors");
            }
            else yield return Until(()=>Marked("study.doors") && Trip.Boarding,"same opening",165);
            Check(Trip.Use()==Action.Board,"board Chiyoda train");
            Mark(role+".study.service",Trip.RunStart.ToString("F3",Invariant));
            yield return Until(()=>Trip.Moving && Trip.Travel>15,"train underway",52);
            yield return Confirm("train",TransferPhase.RideSecond,"大手町");
            yield return Until(()=>Trip.Stop.Name=="二重橋前" && Trip.Boarding,"intermediate stop",110);
            yield return Confirm("through",TransferPhase.RideSecond,"二重橋前");
            yield return Until(()=>Trip.Stop.Name=="日比谷" && ticket.Phase==TransferPhase.LeaveSecond &&
                Trip.Prompt==Action.Leave,"arrival at Hibiya",150);
            Check(Trip.Use()==Action.Leave,"alight at Hibiya");
            yield return Confirm("arrival",TransferPhase.Complete,"日比谷");
            var reloaded=new TravelJournal(network);
            reloaded.Merge(PlayerPrefs.GetString(key));
            Check(reloaded.TicketCount==1 && reloaded.HasStamp(ticket.Ticket) && !journal.Stamp(ticket),
                "persisted exactly once in isolated journal");
            Mark(role+".study.saved",role+" "+ticket.Ticket.Id+" 1");
        }
    }
}
