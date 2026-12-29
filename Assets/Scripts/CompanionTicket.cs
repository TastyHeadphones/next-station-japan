using UnityEngine;

namespace Shiosai
{
    public sealed partial class Journey
    {
        // A companion offers the number already in their pose. Never accept a
        // coordinate, a stamp or a command to move from the other passenger.
        sealed class PairPreview
        {
            public Peer Rider;
            public uint Token;
            public TransferTicket Ticket;
            public TransferRun Previous;
            public TokyoTrip Trip;
            public bool Expired,Left;
        }
        PairPreview pairPreview;
        int shownTicket;
        bool shownStart;
        int shownReplacement;
        bool ticketsFromPair;

        public int CompanionTicket
        {
            get
            {
                var p=Partner;
                return InTokyo && companion.State==CompanionState.Paired && CompanionAllowed(p) &&
                    Offering(p)?p.Pose.ticket:0;
            }
        }

        // Walkers at Tokyo Station and Otemachi report station space. Check
        // the actual platform level as well as the selected line and direction.
        public static bool AtTicketStart(TransferTicket t,Pose p)
        {
            if(t==null || p.riding || p.stop!=t.Origin || p.direction!=t.FirstDirection ||
                TokyoPresence.Line(t.First.Network,p)!=t.First)return false;
            var station=t.First.Stops[t.Origin];
            if(station.Name=="大手町")return OtemachiWalk.AtPlatform(t.First.Network,p);
            if(CentralWalk.Available(t.First,station))
                return Mathf.Abs(CentralWalk.RiderFrame(t.First,p.direction,p.feet).y)<.001f;
            return Mathf.Abs(p.feet.y)<.001f;
        }

        public bool ViewCompanionTicket(int ordinal)
        {
            if(Page!=Page.Together || !companionsOpen || pairPreview!=null || ordinal<1 ||
                ordinal!=CompanionTicket || TicketActive && CurrentTicket.Ticket.Ordinal==ordinal)return false;
            var t=journal.Tickets[ordinal-1];
            pairPreview=new PairPreview { Rider=Partner,Token=companion.Token,Ticket=t,
                Previous=CurrentTicket,Trip=Trip,Left=!AtTicketStart(t,Partner.Pose) };
            shownReplacement=0;
            shownStart=false;
            return true;
        }

        void CheckPairPreview()
        {
            var v=pairPreview;
            if(v==null || v.Expired)return;
            // Once invalidated a preview cannot revive after a route change,
            // a new consent token, a departure or a gap in position updates.
            if(v.Rider!=Partner || v.Token!=companion.Token || v.Ticket.Ordinal!=CompanionTicket ||
                v.Previous!=CurrentTicket || v.Trip!=Trip || Page!=Page.Together || !companionsOpen)
                v.Expired=true;
            else if(!AtTicketStart(v.Ticket,v.Rider.Pose))v.Left=true;
        }

        public bool CanStartTogether
        {
            get
            {
                CheckPairPreview();
                return pairPreview is {Expired:false,Left:false};
            }
        }

        public bool StartTogether()
        {
            if(!CanStartTogether)return false;
            var v=pairPreview;
            if(!StartTicket(v.Ticket.Ordinal))return false;
            MakeBoardingRoom(Trip,v.Rider.Pose);
            return true;
        }

        public static void MakeBoardingRoom(TokyoTrip start,Pose guide)
        {
            if(start.Riding || guide.riding || guide.stop!=start.Index || guide.direction!=start.Direction ||
                TokyoPresence.Line(start.Line.Network,guide)!=start.Line ||
                !TokyoPresence.TryProject(start,guide,out var other,out _))return;
            var delta=other-start.Feet;
            if(!(delta.sqrMagnitude<.9f*.9f))return;

            // Ticket starts are .91 m from the door. If the guide moved a
            // little toward it, stepping away would put us out of reach.
            // Always walk toward that same opening, leaving about 1.12 m
            // between people. Even 18 steps end just 1.11 m beyond the door.
            const float stride=.112f;
            float toward=Mathf.Sign(start.Line.DoorNear(start.Feet.z)-start.Feet.z);
            int steps=Mathf.Clamp(10+Mathf.RoundToInt(delta.z*toward/stride),2,18);
            float yaw=start.Yaw;
            start.Yaw=0;
            for(int i=0;i<steps;i++)start.Walk(Vector2.up*toward,stride);
            start.Yaw=yaw;
        }

        // Keep a useful prompt after the panel closes. A shared number by
        // itself is insufficient evidence that two people boarded together.
        string PairCue(Peer p)
        {
            if(!InTokyo || !CompanionFresh(p))return null;
            int n=CompanionTicket;
            var own=TicketActive?CurrentTicket.Ticket:null;
            if(n!=0 && n!=own?.Ordinal)return L("pairView")+"   "+Serial(n);
            if(own==null)return null;
            var local=TokyoPresence.Describe(Trip);
            if(n!=0 && p.Pose.riding && Trip.Riding && TokyoPresence.SameTrain(local,p.Pose))
                return Serial(n)+"   /   "+L("pairAboard");
            if(!AtTicketStart(own,local))return null;
            if(n==0)return Serial(own.Ordinal)+"   /   "+L("pairWait");
            if(!AtTicketStart(own,p.Pose) && !(p.Pose.riding && TokyoPresence.SameTrain(local,p.Pose)))return null;
            bool pad=UnityEngine.InputSystem.Gamepad.current!=null;
            if(Trip.Prompt==Action.Board)return (pad?"A":"E")+"    "+L("pairBoard");
            return Trip.Boarding?L("pairBoard"):(pad?"LB":"G")+"   "+L("wave")+"     /     "+L("wait");
        }

        void PairedOptions(Peer p,float x,float y,bool armed)
        {
            int n=CompanionTicket;
            bool current=n>0 && TicketActive && CurrentTicket.Ticket.Ordinal==n;
            var t=n>0?journal.Tickets[n-1]:null;
            if(t==null)Explanation(L("pairHint"),x+10,y+277,576,78,Fog);
            else
            {
                Box(x,y+285,6,53,t.First.Colour);
                Write(Serial(n)+"    "+Call(t.First.Stops[t.Origin])+"   →   "+Call(t.First.Stops[t.FirstHub])+
                    "   →   "+Call(t.Second.Stops[t.Destination]),x+19,y+279,575,36,21,Linen,true);
                Write(current?L("pairSame"):Route(t.First)+"   /   "+Route(t.Second),x+19,y+313,575,30,17,Brass,true);
            }
            if(!current && Button(n>0?L("pairView")+"   "+Serial(n):L("tickets"),x,y+367,596,57,true) &&
                armed && shownTicket==n)
            {
                if(n>0)ViewCompanionTicket(n);
                else {Show(Page.Tickets);ticketsFromPair=true;}
                return;
            }
            if(current)Center(PairCue(p)??CompanionLocation(p),x,y+362,596,60,19,Mint);
            if(Button(L("pairReturn"),x,y+437,596,57,current))Show(Page.Ride);
            if(Button(L("companionEnd"),x,y+518,290,57) && armed)EndCompanion();
            if(Button(L("back"),x+306,y+518,290,57))CloseCompanions();
            if(Event.current.type==EventType.Repaint)shownTicket=n;
        }

        void PairTicketPanel(float x,float y)
        {
            var v=pairPreview;
            bool ready=CanStartTogether;
            if(v.Expired)
            {
                // A changed ticket may be inspected, never substituted into
                // an existing confirmation. A new partner must start over.
                int n=v.Rider==Partner && v.Token==companion.Token?CompanionTicket:0;
                bool revised=n>0 && n!=v.Ticket.Ordinal && (!TicketActive || CurrentTicket.Ticket.Ordinal!=n);
                Center("No.  "+Serial(v.Ticket.Ordinal),x,y+125,596,60,34,Linen);
                Explanation(L("pairChanged"),x+20,y+190,556,85,Brass);
                if(revised)
                {
                    Center(v.Rider.Info.name+"   /   "+CompanionLocation(v.Rider),x+4,y+325,588,46,20,Mint);
                    if(Button(L("pairView")+"   "+Serial(n),x,y+383,596,55,true) && n==shownReplacement)
                    {
                        pairPreview=null;
                        ViewCompanionTicket(n);
                        return;
                    }
                }
                if(Event.current.type==EventType.Repaint)shownReplacement=revised?n:0;
            }
            else
            {
                var t=v.Ticket;
                var start=t.First.Stops[t.Origin];
                Box(x,y+92,596,227,Linen,1,5);
                Box(x,y+92,298,7,t.First.Colour);
                Box(x+298,y+92,298,7,t.Second.Colour);
                Write("乗 継 乗 車 券     /     55 – 10",x+23,y+107,246,34,16,Rust,true);
                Right("No.  "+Serial(t.Ordinal),x+329,y+107,244,34,19,Rust);
                Box(x+89,y+166,209,6,t.First.Colour);
                Box(x+298,y+166,209,6,t.Second.Colour);
                void Stop(TokyoStop s,int i)
                {
                    float a=x+89+209*i;
                    Box(a-11,y+158,22,22,Charcoal,1,11);
                    Box(a-7,y+162,14,14,Linen,1,7);
                    Center(s.Name,a-87,y+190,174,36,24,Charcoal);
                    Center(s.Roman,a-87,y+226,174,27,16,Charcoal,false);
                }
                Stop(start,0);
                Stop(t.First.Stops[t.FirstHub],1);
                Stop(t.Second.Stops[t.Destination],2);
                Box(x+22,y+267,552,1,0xc3b497);
                Center(Route(t.First)+"    →    "+Route(t.Second),x+18,y+272,560,39,17,Charcoal);
                Center(v.Rider.Info.name+"   /   "+CompanionLocation(v.Rider),x+4,y+324,588,38,19,Mint);
                Explanation(L(ready?"pairMove":"pairAway"),x+10,y+364,576,61,Fog);
                if(ready && TicketActive)Center(Serial(CurrentTicket.Ticket.Ordinal)+"   →   "+Serial(t.Ordinal)+"     "+L("ticketReplace"),x,y+423,596,37,18,Brass);
                if(ready && CarryingFare)Center(L("ticketReplace"),x,y+423,596,37,18,Brass);
                if(ready && Button(L(TicketActive || CarryingFare?"pairChange":"pairStart")+"   ·   "+Call(start),
                    x,y+466,596,54,true) && shownStart && StartTogether())return;
            }
            string cancel=v.Expired?L("back"):TicketActive?L("pairKeep")+"   "+Serial(CurrentTicket.Ticket.Ordinal):L("cancel");
            if(Button(cancel,x,y+530,596,51,false,"‹"))pairPreview=null;
            if(Event.current.type==EventType.Repaint)shownStart=ready;
        }
    }
}
