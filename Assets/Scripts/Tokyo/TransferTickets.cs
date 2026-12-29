using System;
using UnityEngine;

namespace Shiosai
{
    // The printed endpoints use each line's own station indices. Railway
    // distance excludes the walk, which can vary with the passenger's route.
    public sealed class TransferTicket
    {
        public readonly string Id;
        public readonly int Ordinal;
        public readonly TokyoLine First,Second;
        public readonly int Origin,FirstHub,SecondHub,Destination;
        public readonly int FirstDirection,SecondDirection,FirstStops,SecondStops,Metres;
        public int Stops=>FirstStops+SecondStops;

        internal TransferTicket(TokyoNetwork network,int ordinal,string id,
            string first,string origin,string second,string destination,string hub="大手町")
        {
            Ordinal=ordinal;
            Id=id;
            First=network.Line(first);
            Second=network.Line(second);
            Origin=First.Index(origin);
            FirstHub=First.Index(hub);
            SecondHub=Second.Index(hub);
            Destination=Second.Index(destination);
            if(First==Second || Origin<0 || FirstHub<0 || SecondHub<0 || Destination<0 ||
                Origin==FirstHub || Destination==SecondHub)
                throw new ArgumentException("Invalid transfer itinerary "+id);
            FirstDirection=Math.Sign(FirstHub-Origin);
            SecondDirection=Math.Sign(Destination-SecondHub);
            FirstStops=Math.Abs(FirstHub-Origin);
            SecondStops=Math.Abs(Destination-SecondHub);
            Metres=Distance(First,Origin,FirstHub)+Distance(Second,SecondHub,Destination);
        }

        static int Distance(TokyoLine line,int from,int to)
        {
            int metres=0;
            for(int i=Math.Min(from,to)+1;i<=Math.Max(from,to);i++)
                metres+=line.Stops[i].PreviousMetres;
            return metres;
        }
    }

    public static class TransferTickets
    {
        public const int DemoTotal=8,Total=16;
        // Keep save keys stable even if the display order or romanization changes.
        public static TransferTicket[] All(TokyoNetwork network)
        {
            var tickets=new System.Collections.Generic.List<TransferTicket>{
            new(network,1,"nihombashi-tokyo","T","日本橋","M","東京"),
            new(network,2,"tokyo-hibiya","M","東京","C","日比谷"),
            new(network,3,"shin-ochanomizu-jimbocho","C","新御茶ノ水","I","神保町"),
            new(network,4,"jimbocho-takebashi","I","神保町","T","竹橋"),
            new(network,5,"iidabashi-nezu","T","飯田橋","C","根津"),
            new(network,6,"akasaka-ochanomizu","C","赤坂","M","御茶ノ水"),
            new(network,7,"korakuen-mita","M","後楽園","I","三田"),
            new(network,8,"shibakoen-kiba","I","芝公園","T","木場")
            };
            if(network.Line("S")!=null)
            {
                tickets.Add(new(network,9,"nakano-akebonobashi","M","中野坂上","S","曙橋","新宿"));
                tickets.Add(new(network,10,"sanchome-nakano","S","新宿三丁目","M","中野坂上","新宿"));
                tickets.Add(new(network,11,"suidobashi-kanda","JB","水道橋","JC","神田","御茶ノ水"));
                tickets.Add(new(network,12,"akihabara-yotsuya","JB","秋葉原","JC","四ツ谷","御茶ノ水"));
                tickets.Add(new(network,13,"otemachi-shimbashi","M","大手町","JO","新橋","東京"));
                tickets.Add(new(network,14,"shin-nihombashi-ginza","JO","新日本橋","M","銀座","東京"));
                tickets.Add(new(network,15,"kokkai-aoyama","M","国会議事堂前","G","青山一丁目",AkasakaWalk.Station));
                tickets.Add(new(network,16,"aoyama-yotsuya","G","青山一丁目","M","四ツ谷",AkasakaWalk.Station));
            }
            return tickets.ToArray();
        }
    }

    public enum TransferPhase
    {
        BoardFirst,RideFirst,LeaveFirst,Walk,BoardSecond,RideSecond,LeaveSecond,Complete,Interrupted
    }

    // Passive observer. Nothing here moves a passenger, adjusts the timetable,
    // changes the stamp count or prevents travel outside the ticketed route.
    public sealed class TransferRun
    {
        public TransferTicket Ticket {get;}
        public TransferPhase Phase {get;private set;}
        public TokyoLine NextLine {get;private set;}
        public int NextIndex {get;private set;}
        public int NextDirection {get;private set;}
        public int RemainingStops {get;private set;}
        public bool WrongWay {get;private set;}
        // After an early exit the new boarding stop can be different
        // from the transfer printed on the ticket.
        public int BoardingTrack=>WrongWay?0:Phase switch
        {
            TransferPhase.Walk=>InterchangeTrack.Number(Ticket.Second,Ticket.SecondHub,Ticket.SecondDirection),
            TransferPhase.BoardFirst or TransferPhase.BoardSecond when !trip.InPassage=>
                InterchangeTrack.Number(NextLine,trip.Index,NextDirection),
            _=>0
        };
        public PlatformCue PlatformInstruction(DepartureCue companion)
        {
            if(Phase is not (TransferPhase.BoardFirst or TransferPhase.BoardSecond) ||
               WrongWay || trip.Riding || trip.InPassage || trip.Line!=NextLine ||
               trip.Direction!=NextDirection)return PlatformCue.None;
            return companion==DepartureCue.WaitHere?PlatformCue.Hold:trip.AtPlatform;
        }
        // Only a scheduled stop between the two printed endpoints warrants
        // a stay-aboard prompt. Detours and missed stops keep their own cues.
        public bool ThroughStop=>!WrongWay && trip is {Riding:true,Moving:false} &&
            (Phase==TransferPhase.RideFirst && RemainingStops>0 && RemainingStops<Ticket.FirstStops ||
             Phase==TransferPhase.RideSecond && RemainingStops>0 && RemainingStops<Ticket.SecondStops);
        // A train's terminus and the two stops printed on the ticket can
        // all differ. Only the final, correct exit can award the stamp.
        public string RideInstruction=>Phase switch
        {
            TransferPhase.LeaveSecond when !detour && NextIndex==Ticket.Destination=>"ticketFinish",
            TransferPhase.LeaveFirst or TransferPhase.LeaveSecond=>"leave",
            _ when WrongWay=>"ticketWrong",
            _ when ThroughStop=>"stayAboard",
            TransferPhase.RideFirst=>"ticketChangeAt",
            TransferPhase.RideSecond=>"ticketDestination",
            _=>null
        };
        public bool MayStepBack(DepartureCue cue)=>cue==DepartureCue.OnboardWait &&
            !WrongWay && !ThroughStop && trip.Prompt==Action.Leave &&
            (Phase==TransferPhase.RideFirst && trip.Index==Ticket.Origin ||
             Phase==TransferPhase.RideSecond && trip.Index==Ticket.SecondHub);
        public bool NeedsTransferWalk=>Phase==TransferPhase.Walk ||
            Phase==TransferPhase.BoardSecond && WrongWay && trip.Line==Ticket.Second &&
            trip.Index==Ticket.SecondHub && NextIndex==Ticket.Destination;

        readonly TokyoTrip trip;
        TokyoLine lastLine;
        int lastIndex,lastDirection,lastJourneys;
        bool aboard,second,detour,passage;
        ITransferWalk walk;
        Vector3 site;

        public TransferRun(TransferTicket ticket,TokyoTrip trip)
        {
            Ticket=ticket??throw new ArgumentNullException(nameof(ticket));
            this.trip=trip;
            Target(ticket.First,ticket.FirstHub);
            NextDirection=ticket.FirstDirection;
            RemainingStops=ticket.FirstStops;
            if(trip==null || trip.Line!=ticket.First || trip.Index!=ticket.Origin || trip.Riding)
            {
                Phase=TransferPhase.Interrupted;
                return;
            }
            Remember();
            Guide();
        }

        void Target(TokyoLine line,int stop)
        {
            NextLine=line;
            NextIndex=stop;
        }

        void Remember()
        {
            aboard=trip.Riding;
            lastLine=trip.Line;
            lastIndex=trip.Index;
            lastDirection=trip.Direction;
            lastJourneys=trip.Journeys;
        }

        bool Interrupt()
        {
            Phase=TransferPhase.Interrupted;
            WrongWay=false;
            return false;
        }

        // Call after input and timetable updates, including while an online
        // menu is open. Only the actual last alighting reports completion.
        public bool Observe(TokyoTrip current)
        {
            if(Phase is TransferPhase.Complete or TransferPhase.Interrupted)return false;
            if(!ReferenceEquals(current,trip))return Interrupt();
            if(aboard)
            {
                if(!SameService())return Interrupt();
                if(!trip.Riding)
                {
                    if(!trip.Boarding || trip.Seated)return Interrupt();
                    if(second && !detour && trip.Line==Ticket.Second && trip.Index==Ticket.SecondHub)
                        BeginWalk();
                    if(trip.Index==NextIndex)
                    {
                        if(detour)
                        {
                            detour=false;
                            if(second)BeginWalk();
                            else Target(Ticket.First,Ticket.FirstHub);
                        }
                        else if(!second)
                        {
                            second=true;
                            BeginWalk();
                        }
                        else
                        {
                            Phase=TransferPhase.Complete;
                            RemainingStops=0;
                            WrongWay=false;
                            return true;
                        }
                    }
                }
            }
            else if(trip.Riding)
            {
                if(trip.Line!=lastLine || trip.Index!=lastIndex || trip.Direction!=lastDirection ||
                    !trip.Boarding || trip.Journeys!=0 && trip.Journeys!=lastJourneys)return Interrupt();
                if(walk!=null)
                {
                    if(trip.Transfer!=walk || !walk.OnPlatform)return Interrupt();
                    if(trip.Line!=Ticket.Second || trip.Direction!=Ticket.SecondDirection || !passage)
                    {
                        // The wrong train still runs. Return to this interchange
                        // before attempting the second leg again.
                        detour=true;
                        Target(trip.Line,trip.Index);
                    }
                    walk=null;
                }
                else if(!second && trip.Index==Ticket.Origin && trip.Direction!=Ticket.FirstDirection)
                {
                    detour=true;
                    Target(Ticket.First,Ticket.Origin);
                }
            }
            else if(walk!=null)
            {
                if(trip.Transfer!=walk)return Interrupt();
                Vector3 next=walk.Position;
                // Walking is capped at .39 m per input tick. Allow extra room
                // for steps and the escalator, but reject a relocated avatar.
                float move=(next-site).sqrMagnitude;
                if(!float.IsFinite(move) || move>1f || (trip.Line!=lastLine && !trip.InPassage && walk is not (KandaWalk or AkasakaWalk)))
                    return Interrupt();
                site=next;
                if(trip.InPassage || walk is (KandaWalk or AkasakaWalk) && trip.Line!=lastLine)passage=true;
            }
            else if(trip.Line!=lastLine || trip.Index!=lastIndex)return Interrupt();

            Remember();
            Guide();
            return false;
        }

        void BeginWalk()
        {
            walk=trip.Transfer;
            site=walk.Position;
            Target(Ticket.Second,Ticket.Destination);
        }

        // A shared-clock update can legitimately cross several stops. Verify
        // the actual rail path, including a reversal at either terminus. The
        // journal may clear Journeys on exit, never while still riding.
        bool SameService()
        {
            if(trip.Line!=lastLine)return false;
            int count=trip.Journeys-lastJourneys;
            if(!trip.Riding && trip.Journeys==0)count=0;
            if(count<0 || count>=128 || (!trip.Riding && count!=0))return false;
            int index=lastIndex,direction=lastDirection;
            for(int i=0;i<count;i++)
            {
                index=lastLine.Neighbour(index,direction);
                if(index<0)return false;
                if(lastLine.Neighbour(index,direction)<0)direction=-direction;
            }
            return index==trip.Index && direction==trip.Direction;
        }

        void Guide()
        {
            if(walk!=null)
            {
                bool platform=passage && walk.OnPlatform && trip.Line==Ticket.Second;
                Phase=platform?TransferPhase.BoardSecond:TransferPhase.Walk;
                NextDirection=Ticket.SecondDirection;
                RemainingStops=Ticket.SecondStops;
                WrongWay=platform && trip.Direction!=NextDirection;
                return;
            }
            int delta=NextIndex-trip.Index;
            NextDirection=delta==0?trip.Direction:Math.Sign(delta);
            RemainingStops=Math.Abs(delta);
            WrongWay=detour && delta==0 || delta!=0 && trip.Direction!=NextDirection;
            if(!trip.Riding)Phase=second?TransferPhase.BoardSecond:TransferPhase.BoardFirst;
            else if(delta==0 && !trip.Moving)Phase=second?TransferPhase.LeaveSecond:TransferPhase.LeaveFirst;
            else Phase=second?TransferPhase.RideSecond:TransferPhase.RideFirst;
        }
    }
}
