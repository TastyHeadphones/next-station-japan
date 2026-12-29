using System;
using UnityEngine;
using static Shiosai.DepartureCue;

namespace Shiosai
{
    public enum DepartureCue
    {
        None, Together, ApproachDoor, Board, JoinTrain, WaitDoors, OnboardWait,
        NextService, Change, WaitHere, Regroup, GetOff, FinishApart
    }

    // A local reading of two passengers' existing poses. No commands to move,
    // extra position messages, saved pair state or changes to train times.
    public static class CompanionDeparture
    {
        // Presentation only. Keep the actual connection intact for prompts,
        // consent and holds, even when the ticket already gives this action.
        public static DepartureCue CompactCue(DepartureCue cue,PlatformCue ticketDoor,bool ticketVisible)=>cue switch
        {
            _ when !ticketVisible=>cue,
            // Board can also mean catching up with someone a train ahead.
            Board when ticketDoor==PlatformCue.Board=>None,
            ApproachDoor when ticketDoor==PlatformCue.Approach=>None,
            GetOff=>None,
            _=>cue
        };

        public static bool ShowCountdown(DepartureCue cue,bool stationClock,bool nextService)=>
            (cue is WaitDoors or NextService or Board or JoinTrain or ApproachDoor or OnboardWait) &&
            (!stationClock || cue==NextService && nextService);

        enum Where { Unknown, Start, FirstTrain, Changing, Onward, SecondTrain }
        static Where Locate(TransferTicket route,Pose p,double now)
        {
            var n=route.First.Network;
            var line=TokyoPresence.Line(n,p);
            if(line==null || p.stop>=line.Count)return Where.Unknown;
            if(!p.riding)
            {
                if(line==route.First && p.stop==route.Origin)
                    return Journey.AtTicketStart(route,p)?Where.Start:Where.Unknown;
                if(line==route.Second && p.stop==route.SecondHub &&
                    p.direction==route.SecondDirection && TokyoPresence.OnPlatform(n,p))return Where.Onward;
                return line.Stops[p.stop].Name==route.First.Stops[route.FirstHub].Name?
                    Where.Changing:Where.Unknown;
            }
            bool OnLeg(TokyoLine leg,int start,int end,int direction)
            {
                if(line!=leg || (p.stop-start)*direction<0 || (end-p.stop)*direction<0)return false;
                if(p.stop==end)
                {
                    if(now-p.arrival>=TokyoTrip.DwellAt(line.Stops[end]))return false;
                    if(line.Neighbour(end,direction)<0)direction=-direction;
                }
                return p.direction==direction;
            }
            if(OnLeg(route.First,route.Origin,route.FirstHub,route.FirstDirection))return Where.FirstTrain;
            if(OnLeg(route.Second,route.SecondHub,route.Destination,route.SecondDirection))return Where.SecondTrain;
            return Where.Unknown;
        }

        // Two consecutive position updates can straddle a station. Compare the
        // actual train's arrival at the start of this leg, even at a turnback.
        static double OriginTime(TransferTicket route,bool second,Pose p)
        {
            var line=second?route.Second:route.First;
            int from=second?route.SecondHub:route.Origin;
            int sign=second?route.SecondDirection:route.FirstDirection;
            double value=p.arrival;
            for(int i=from;i!=p.stop;i+=sign)value-=line.Timetable.Duration(i,sign);
            return value;
        }

        static DepartureCue AtDoors(TokyoTrip t,bool otherAboard,bool catchingUp)
        {
            var door=t.AtPlatform;
            if(door==PlatformCue.Approach)return ApproachDoor;
            if(door!=PlatformCue.Board)return catchingUp?NextService:WaitDoors;
            return otherAboard?JoinTrain:Board;
        }

        // This is the other train's arrival at the change, not the time
        // needed to alight or walk. Keep the timestamp of the actual run
        // even when a later train is already boarding at the origin.
        static double? ArrivalAt(TokyoTrip trip,TransferRun run,Pose peer)
        {
            if(Read(trip,run,peer)!=WaitHere)return null;
            var route=run.Ticket;
            if(Locate(route,peer,trip.SyncSeconds)!=Where.FirstTrain || peer.stop==route.FirstHub)
                return null;
            double arrival=peer.arrival;
            int sign=route.FirstDirection;
            for(int i=peer.stop;i!=route.FirstHub;i+=sign)
                arrival+=route.First.Timetable.Duration(i,sign);
            return arrival>trip.SyncSeconds?arrival:null;
        }

        public static int ArrivalSeconds(TokyoTrip trip,TransferRun run,Pose peer)
        {
            var arrival=ArrivalAt(trip,run,peer);
            return arrival.HasValue?(int)Math.Ceiling(arrival.Value-trip.SyncSeconds):-1;
        }

        public static bool LetTrainPass(TokyoTrip trip,TransferRun run,Pose peer)
        {
            var arrival=ArrivalAt(trip,run,peer);
            if(!arrival.HasValue)return false;
            // On the platform RunStart names the last arrival. Once it leaves,
            // the next train will still spend a full dwell at this stop.
            double departure=trip.RunStart+trip.Dwell;
            if(trip.Moving)departure+=trip.Line.Timetable.Interval;
            // Never infer walking time. Compare the two scheduled instants
            // directly and leave near ties to the ordinary wait cue.
            return arrival.Value>departure+.5;
        }

        public static DepartureCue Read(TokyoTrip trip,TransferRun run,Pose peer)
        {
            if(trip==null || !trip.Shared || run==null || run.WrongWay ||
                run.Phase is TransferPhase.Complete or TransferPhase.Interrupted ||
                peer.ticket!=run.Ticket.Ordinal || !TokyoPresence.Valid(trip.Line.Network,peer,trip.SyncSeconds))
                return None;
            var route=run.Ticket;
            var me=TokyoPresence.Describe(trip);
            var here=Locate(route,me,trip.SyncSeconds);
            var there=Locate(route,peer,trip.SyncSeconds);
            if(here==Where.Unknown || there==Where.Unknown)return None;
            if(here==Where.Start || here==Where.Onward)
            {
                bool first=here==Where.Start;
                if(!first && there is Where.Start or Where.FirstTrain or Where.Changing)return WaitHere;
                if(here==there)return AtDoors(trip,false,false);
                bool aboard=there==(first?Where.FirstTrain:Where.SecondTrain);
                if(aboard && trip.Boarding && TokyoPresence.SameTrain(me,peer))return AtDoors(trip,true,false);
                return AtDoors(trip,false,true);
            }
            if(here==Where.Changing)
            {
                if(there!=Where.SecondTrain)return Change;
                // Crossing the island while the companion boards is normal.
                // Only switch the meeting point when that train has closed.
                float elapsed=(float)(trip.SyncSeconds-peer.arrival);
                bool open=peer.stop==route.SecondHub && TokyoTrip.DoorsAt(elapsed,
                    TokyoTrip.DwellAt(route.Second.Stops[route.SecondHub]))>.97f;
                return open?Change:FinishApart;
            }
            if(run.Phase is TransferPhase.LeaveFirst or TransferPhase.LeaveSecond)return GetOff;
            bool second=here==Where.SecondTrain;
            if(second && there==Where.Changing && trip.Index==route.SecondHub && trip.Boarding)
                return OnboardWait;
            if(here==there && Math.Abs(OriginTime(route,second,me)-OriginTime(route,second,peer))<.2)
                return Together;
            if(trip.Boarding && there==(second?Where.Onward:Where.Start) && TokyoPresence.SameTrain(me,peer))
                return OnboardWait;
            return second || there==Where.SecondTrain?FinishApart:Regroup;
        }
    }

    public sealed partial class Journey
    {
        // The boarding cue, platform and countdown share one consent
        // boundary. Nothing persists after a ticket or pairing ends.
        bool ConnectionPeer(out Pose pose)
        {
            var p=Partner;
            pose=default;
            if(!InTokyo || !TicketActive || companion.State!=CompanionState.Paired ||
               !CompanionAllowed(p) || !CompanionFresh(p) || Time.unscaledTime-p.SeenAt>=1.5f)
                return false;
            pose=p.Pose;
            return true;
        }

        public DepartureCue Connection=>ConnectionPeer(out var pose)?
            CompanionDeparture.Read(Trip,CurrentTicket,pose):None;
        public int CompanionArrival=>ConnectionPeer(out var pose)?
            CompanionDeparture.ArrivalSeconds(Trip,CurrentTicket,pose):-1;
        public bool LetTrainPass=>ConnectionPeer(out var pose) &&
            CompanionDeparture.LetTrainPass(Trip,CurrentTicket,pose);

        static int OnwardTrack(TransferTicket t)=>
            InterchangeTrack.Number(t.Second,t.SecondHub,t.SecondDirection);

        public int ConnectionTrack=>Connection is None or FinishApart ||
            CurrentTicket.Phase is TransferPhase.RideSecond or TransferPhase.LeaveSecond?
            0:OnwardTrack(CurrentTicket.Ticket);

        string TrackText(int track)=>string.Format(L("changeTrack"),track);

        // The arrow always points toward the train's signed destination.
        // Name the passenger's stop separately, even for a one-stop ride.
        // The countdown here belongs only to the arriving companion.
        void MeetingBoard(TransferTicket t,float x,float y)
        {
            var line=t.Second;
            int track=OnwardTrack(t);
            int arrival=CompanionArrival;
            string station=Call(line.Stops[t.SecondHub]);
            string direction=Towards(line,t.SecondHub,t.SecondDirection);
            float h=arrival<0?135:173;
            Box(x,y,321,h,Charcoal,.95f,5);
            Box(x,y+8,4,h-16,line.Colour);
            Write(L("pairMeet"),x+14,y+3,294,29,16,Mint,true);
            y+=29;
            float left=x+14;
            if(track>0)
            {
                Box(left,y+10,52,56,Linen,1,3);
                Box(left,y+10,52,6,line.Colour);
                Center(track.ToString(),left,y+15,52,50,31,Charcoal,true);
                left+=64;
            }
            float w=x+309-left;
            Write(station,left,y+5,w,34,19,Linen,true);
            Write(Route(line)+"   →   "+direction,left,y+37,w,30,16,Brass);
            Write(L("ticketRide")+"   "+Call(line.Stops[t.Destination]),left,y+66,w,30,16,Linen,true);
            if(arrival<0)return;
            Box(x+14,y+103,293,1,0x63706b);
            Write(L("trainDue"),x+14,y+106,224,33,16,Mint);
            Right(Seconds(arrival),x+242,y+106,65,33,18,Mint,true);
        }

        void DepartureBoard(DepartureCue cue,float x,float y)
        {
            var run=CurrentTicket;
            var t=run.Ticket;
            bool meeting=cue is Regroup or Change or WaitHere;
            if(meeting)
            {
                MeetingBoard(t,x,y);
                return;
            }
            bool finish=cue==FinishApart || run.Phase is TransferPhase.RideSecond or TransferPhase.LeaveSecond ||
                cue==NextService && run.Phase==TransferPhase.BoardSecond;
            bool second=run.Phase is TransferPhase.Walk or TransferPhase.BoardSecond || finish;
            var line=second?t.Second:t.First;
            // Keep the standalone directions if the ticket is temporarily
            // displaced by a notice, microphone, receipt or paper map.
            bool ticket=CompactHud && !ReadingMap && !recording && noticeUntil<=Time.unscaledTime &&
                receiptUntil<=Time.unscaledTime;
            cue=CompanionDeparture.CompactCue(cue,ticket?run.PlatformInstruction(cue):PlatformCue.None,ticket);
            if(cue==None)return;
            bool next=cue==NextService && !Trip.Moving && Trip.Time>Trip.Dwell*.5f;
            bool timetable=CompanionDeparture.ShowCountdown(cue,CompactHud && ShowTrainClock,next);
            string station=Call(t.Second.Stops[finish?t.Destination:t.SecondHub]);
            string key=cue switch
            {
                Together=>"pairAboard", JoinTrain=>"pairJoin", ApproachDoor=>"pairDoor", Board=>"board",
                WaitDoors=>"pairReady", OnboardWait=>"pairOutside", NextService=>"pairNext",
                GetOff=>"leave",_=>"pairMeet"
            };
            string act=L(key);
            if(cue is Board or JoinTrain)act=(UnityEngine.InputSystem.Gamepad.current==null?"E":"A")+"    "+act;
            int ink=cue is Together or Board or JoinTrain or WaitDoors?Mint:Brass;
            if(ticket && !timetable && cue is Together or JoinTrain or WaitDoors or OnboardWait)
            {
                Box(x,y,321,37,Charcoal,.95f,5);
                Center(act,x+10,y,301,37,17,ink);
                return;
            }
            string detail=cue switch
            {
                Together=>Route(line)+"    /    "+L("ticketRide")+"   "+station,
                NextService=>Route(line)+"    /    "+L("ticketRide")+"   "+station,
                FinishApart or GetOff=>station,
                _=>Route(line)+"   →   "+Towards(line,Trip.Index,Trip.Direction)
            };
            Box(x,y,321,75,Charcoal,.95f,5);
            Box(x,y+8,4,59,line.Colour);
            Write(act,x+14,y+4,timetable?222:294,34,18,ink,true);
            Write(detail,x+14,y+37,294,29,16,Linen);
            if(cue==NextService && !second)
            {
                // The train to catch and the later meeting point use
                // different tracks. Label the change explicitly.
                int track=OnwardTrack(t);
                if(track>0)
                {
                    Box(x,y+79,321,41,Charcoal,.95f,4);
                    Box(x,y+85,4,29,t.Second.Colour);
                    Write(L("switch")+"    "+TrackText(track),x+14,y+82,180,35,16,Brass,true);
                    Right(Call(t.Second.Stops[t.SecondHub]),x+200,y+82,108,35,16,Linen);
                }
            }
            if(!timetable)return;
            // After the doors shut, count down to the next service even
            // during the final seconds before this one starts moving.
            float remaining=next?(float)line.Timetable.Interval-Trip.Time:Trip.Remaining;
            string time=Seconds(remaining);
            Box(x+242,y+9,68,27,0x27383a,1,3);
            Center(time,x+244,y+8,64,29,15,Linen);
            float fraction=Trip.Moving || next?remaining/Mathf.Max(1,(float)line.Timetable.Interval-Trip.Dwell):
                Trip.Remaining/Trip.Dwell;
            Box(x+10,y+72,301*Mathf.Clamp01(fraction),3,line.Colour);
        }
    }
}
