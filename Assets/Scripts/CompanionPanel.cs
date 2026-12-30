using Mirror;
using UnityEngine;

namespace Shiosai
{
    public sealed partial class Journey
    {
        readonly CompanionLink companion=new();
        bool companionsOpen,companionShortcut;
        int companionPage;
        double companionUntil,companionErrorUntil;
        Peer companionChoice,confirmMeet;
        Pose? meetingTarget;
        public CompanionState CompanionStatus=>companion.State;
        public int CompanionId=>companion.Peer;
        Peer Partner=>peers.TryGetValue(companion.Peer,out var p) && companion.Matches(p.Info.id,p.Info.user)?p:null;
        bool CompanionAllowed(Peer p)=>p!=null && online && textEnabled && !p.Blocked && !p.Muted;
        bool CompanionFresh(Peer p)=>p.Seen && CompanionLink.Fresh(p.SeenAt,Time.unscaledTime,
            companion.State==CompanionState.Paired && p==Partner);
        public bool CompanionSignalLost
        {
            get
            {
                if(companion.State!=CompanionState.Paired)return false;
                var p=Partner;
                return CompanionAllowed(p) && !CompanionFresh(p);
            }
        }
        public bool CompanionVisible
        {
            get
            {
                if(companion.State!=CompanionState.Paired)return false;
                var p=Partner;
                return CompanionAllowed(p) && CompanionFresh(p) && p.Visible && p.Model!=null &&
                    p.Model.Body && p.Model.Body.gameObject.activeInHierarchy;
            }
        }

        public bool OpenCompanions()
        {
            if(!online || HasInvitation || Recovering)return false;
            bool shortcut=Page==Page.Ride;
            Show(Page.Together);
            ClearCompanionInput();
            companionsOpen=true;
            companionShortcut=shortcut;
            hidden=false;
            companionPage=0;
            companionErrorUntil=0;
            return true;
        }

        void CloseCompanions()
        {
            companionsOpen=false;
            companionChoice=null;
            if(companionShortcut)Show(Page.Ride);
        }

        void ResetCompanion()
        {
            arrival=default;
            companion.Clear();
            pairPreview=null;
            companionChoice=confirmMeet=null;
            ClearCompanionInput();
            companionErrorUntil=companionUntil=0;
            companionsOpen=false;
        }

        void RevokeCompanion(Peer p)
        {
            if(arrival.rider==p)arrival=default;
            if(companionChoice==p)companionChoice=null;
            if(confirmMeet==p)confirmMeet=null;
            companionCard.Forget(p);
            for(int i=0;i<companionRows.Length;i++)companionRows[i].Forget(p);
            if(companion.Matches(p.Info.id,p.Info.user))companion.Clear();
        }

        static void CompanionSend(CompanionAction action,int id,ulong user,uint token)
        {
            NetworkClient.Send(new CompanionRequest { action=action,peer=id,user=user,token=token });
        }

        public bool RequestCompanion(int id)
        {
            if(!peers.TryGetValue(id,out var p) || !CompanionAllowed(p) || !NetworkClient.isConnected ||
                !companion.Invite(id,p.Info.user))return false;
            companionChoice=null;
            companionErrorUntil=0;
            companionUntil=Time.unscaledTimeAsDouble+30;
            CompanionSend(CompanionAction.Invite,id,p.Info.user,0);
            return true;
        }

        public bool AcceptCompanion()
        {
            if(!CompanionAllowed(Partner) || !NetworkClient.isConnected || !companion.Accept())return false;
            CompanionSend(CompanionAction.Accept,companion.Peer,companion.User,companion.Token);
            return true;
        }

        public bool EndCompanion()
        {
            if(companion.State==CompanionState.None)return false;
            if(online && NetworkClient.isConnected && companion.Token!=0)
                CompanionSend(CompanionAction.End,companion.Peer,companion.User,companion.Token);
            companion.Clear();
            return true;
        }

        public void ReceiveCompanion(CompanionNotice n)
        {
            if(!online || !peers.TryGetValue(n.peer,out var p) || p.Info.user!=n.user)return;
            if(!CompanionAllowed(p) || !companion.Apply(n))
            {
                // An invitation may be cancelled locally while its acknowledgement
                // is in flight. Release that offer without touching any newer one.
                if(n.token!=0 && NetworkClient.isConnected &&
                    (n.state==CompanionState.Sent || n.state==CompanionState.Received) &&
                    (!companion.Matches(n.peer,n.user) || companion.Token!=n.token))
                    CompanionSend(CompanionAction.End,n.peer,n.user,n.token);
                return;
            }
            companionChoice=null;
            companionErrorUntil=n.state==CompanionState.Unavailable?Time.unscaledTimeAsDouble+5:0;
            if(n.state==CompanionState.Received)companionUntil=Time.unscaledTimeAsDouble+30;
        }

        void TickCompanion()
        {
            CheckPairPreview();
            if(companion.State==CompanionState.None)return;
            if(!CompanionAllowed(Partner)){companion.Clear();return;}
            if(companion.State!=CompanionState.Paired && Time.unscaledTimeAsDouble>=companionUntil+2)
                EndCompanion();
        }

        void CoatMark(Peer p,float x,float y,float size)
        {
            Box(x,y,size,size,Linen,1,size/2);
            Box(x+3,y+3,size-6,size-6,p.Seen?Palette[p.Pose.coat]:Dim,1,size/2-3);
        }

        string CompanionLocation(Peer p)
        {
            if(!CompanionFresh(p))return "…";
            var pose=p.Pose;
            if(InTokyo)
            {
                var line=TokyoPresence.Line(Network1980,pose);
                if(line==null || pose.stop>=line.Count)return "…";
                string label=Call(line.Stops[pose.stop]);
                if(pose.riding)
                {
                    int next=line.Neighbour(pose.stop,pose.direction);
                    if(next>=0)label+=" → "+Call(line.Stops[next]);
                }
                return Route(line)+"   /   "+label;
            }
            if(pose.riding)return NameAt(Train.Trip.From)+" → "+NameAt(Train.Trip.To);
            int best=0;
            for(int i=1;i<Line.Stops.Length;i++)
                if(Mathf.Abs(pose.feet.z-Line.Stops[i])<Mathf.Abs(pose.feet.z-Line.Stops[best]))best=i;
            return NameAt(best);
        }

        // Choosing a name in the original roster moves the local passenger.
        // A ticket holder must explicitly agree to abandon their walk first.
        void ChooseMeeting(Peer p)
        {
            if(!TicketActive && !CarryingFare && MeetPeer(p.Info.id))return;
            confirmMeet=p;
            meetingTarget=TicketActive || CarryingFare?p.Pose:null;
        }

        // Once this destination expires, only a fresh roster choice can
        // enable the move, even if the rider returns to the original stop.
        bool CheckMeeting(Peer p)
        {
            if(p==null || p!=confirmMeet)return false;
            if(meetingTarget is Pose original && peers.TryGetValue(p.Info.id,out var live) &&
               live==p && online && InTokyo && !p.Blocked && CompanionFresh(p) &&
               TokyoPresence.SameDestination(original,p.Pose))return true;
            meetingTarget=null;
            return false;
        }

        bool ConfirmMeeting()
        {
            if(!CheckMeeting(confirmMeet))return false;
            if(MeetPeer(confirmMeet.Info.id))return true;
            meetingTarget=null;
            return false;
        }

        void MeetingWarning(float x,float y)
        {
            var p=confirmMeet;
            if(!peers.TryGetValue(p.Info.id,out var live) || live!=p || p.Blocked)
            {confirmMeet=null;return;}
            Center(p.Info.name,x,y+8,492,55,27,Mint);
            Center(CompanionLocation(p),x,y+63,492,38,18,Linen);
            if(!CheckMeeting(p))
            {
                Explanation(L("meetChanged"),x+8,y+108,476,126,Brass);
                string keep=L("pairReturn");
                if(TicketActive)
                {
                    var t=CurrentTicket.Ticket;
                    // This ticket belongs to the local rider. Never show a
                    // changed destination as a replacement they accepted.
                    Box(x,y+252,492,124,Linen,1,7);
                    Box(x,y+252,246,7,t.First.Colour);
                    Box(x+246,y+252,246,7,t.Second.Colour);
                    Center(L("tickets")+"   /   "+Serial(t.Ordinal),x+12,y+266,468,39,18,Navy);
                    Center(Call(t.First.Stops[t.Origin])+"    →    "+Call(t.Second.Stops[t.Destination]),
                        x+12,y+305,468,55,24,Navy);
                    keep=L("pairKeep")+"   "+Serial(t.Ordinal);
                }
                // The shared lobby footer already provides Back to the roster.
                if(Button(keep,x,y+408,492,58,true))Show(Page.Ride);
                return;
            }
            Explanation(L("meetWarning"),x+8,y+111,476,107,Brass);
            if(CompanionAllowed(p) && Button(L("companion"),x,y+248,492,58,true))
            {
                if(OpenCompanions() && companion.State==CompanionState.None)companionChoice=p;
                return;
            }
            if(Button(L("meetMove"),x,y+328,492,58))
            {
                ConfirmMeeting();
                return;
            }
            if(Button(L("cancel"),x,y+408,492,58,false,""))confirmMeet=null;
        }

        // Remember the exact person and invitation the player saw before their
        // click. A departure, a new request or a page turn can reorder the list.
        readonly CompanionInput<Peer>[] companionRows=new CompanionInput<Peer>[5];
        CompanionInput<Peer> companionCard;

        void ClearCompanionInput()
        {
            companionCard=default;
            System.Array.Clear(companionRows,0,companionRows.Length);
        }

        void CompanionPanel()
        {
            const float w=656,h=604;
            float x=(width-w)/2,y=(height-h)/2;
            Box(0,0,width,height,0x071319,.54f);
            Box(x,y,w,h,0x182529,.99f,9);
            Box(x,y,w,6,Mint);
            x+=30;
            Write(L("companion"),x,y+23,422,48,32,Paper,true);
            if(pairPreview!=null){companionCard=default;PairTicketPanel(x,y);return;}
            var selected=companionChoice??Partner;
            var e=Event.current;
            bool repaint=e.type==EventType.Repaint,held=GUIUtility.hotControl!=0;
            // A partner's changing location or ticket must never prevent
            // ending the pairing. Ticket previews have their own identity.
            bool armed=companionCard.Observe(selected,companion,0,Time.frameCount,repaint,held);
            if(!armed)
            {
                // Invite, Accept and Resume share a rectangle. A pending
                // press on any of them must not reach its replacement.
                menuPad.ClearActions();
                GUIUtility.hotControl=0;
                if(e.type is EventType.MouseDown or EventType.MouseUp)e.Use();
            }
            if(companion.State==CompanionState.None && companionChoice==null)
            {
                int entries=0;
                foreach(var p in peers.Values)if(CompanionAllowed(p))entries++;
                int pages=Mathf.Max(1,(entries+4)/5);
                if(companionPage>=pages)companionPage=0;
                if(pages>1 && Button((companionPage+1)+" / "+pages,x+453,y+23,143,44))
                    companionPage=(companionPage+1)%pages;
                else if(pages==1)Right(entries+"   /   "+(SteamLobbyPolicy.Capacity-1),x+440,y+24,156,42,18,Mint);
                Explanation(L("companionInfo"),x,y+74,596,68,Fog);
                if(entries==0)Center(L(textEnabled?"companionEmpty":"companionChat"),x,y+248,596,84,20,Brass);
                int index=0;
                foreach(var p in peers.Values)
                {
                    if(!CompanionAllowed(p))continue;
                    int slot=index++-companionPage*5;
                    if(slot<0 || slot>=5)continue;
                    float t=y+154+slot*68;
                    Rect r=R(x,t,596,60);
                    bool hover=r.Contains(MenuPointer);
                    Box(x,t,596,60,hover?0x405657:0x293a3f,1,6);
                    CoatMark(p,x+16,t+13,34);
                    Write(p.Info.name,x+67,t+4,374,29,19,Linen,true);
                    Write(CompanionLocation(p),x+67,t+31,374,23,15,Mint);
                    Right(L("companionInvite")+"  ›",x+448,t,128,60,17,Brass);
                    bool same=companionRows[slot].Observe(p,companion,companionPage,Time.frameCount,repaint,held);
                    if(MenuButton(r,GUIContent.none,GUIStyle.none) && armed && same)
                        companionChoice=p;
                }
                if(Time.unscaledTimeAsDouble<companionErrorUntil)
                    Center(L("companionBusy"),x,y+490,596,33,17,Brass);
                if(Button(L("back"),x,y+524,596,53,false,"‹"))CloseCompanions();
                return;
            }
            if(!CompanionAllowed(selected))return;
            var state=companion.State;
            bool paired=state==CompanionState.Paired;
            bool received=state==CompanionState.Received;
            bool offer=companionChoice!=null;
            Box(x,y+96,596,169,Linen,1,6);
            Box(x,y+96,596,8,selected.Seen?Palette[selected.Pose.coat]:Dim);
            string label=paired?L("companionOn"):L(offer?"companionInvite":received?"companionAsked":"companionSent");
            if(paired && InTokyo && CompanionTicket>0)label=L("tickets")+"    /    "+Serial(CompanionTicket);
            Write(label,
                x+24,y+119,545,32,18,Rust,true);
            Write(selected.Info.name,x+23,y+154,550,55,32,Charcoal,true);
            Write(CompanionSignalLost?L("pairSignal"):CompanionLocation(selected),x+24,y+211,550,34,19,Charcoal);
            if(paired && InTokyo){PairedOptions(selected,x,y,armed);return;}
            if(!paired && !offer)
                Box(x,y+275,596*Mathf.Clamp01((float)(companionUntil-Time.unscaledTimeAsDouble)/30),4,Mint);
            Explanation(L(paired?"companionTogether":"companionInfo"),x+10,y+303,576,82,Fog);
            if(offer)
            {
                if(Button(L("companionInvite"),x,y+448,596,57,true) && armed &&
                    peers.TryGetValue(selected.Info.id,out var live) && live==selected)RequestCompanion(selected.Info.id);
                if(Button(L("cancel"),x,y+518,596,57))companionChoice=null;
            }
            else if(received && !companion.Accepting)
            {
                if(Button(L("accept"),x,y+448,596,57,true) && armed)AcceptCompanion();
                if(Button(L("decline"),x,y+518,290,57) && armed)EndCompanion();
                if(Button(L("back"),x+306,y+518,290,57))CloseCompanions();
            }
            else
            {
                if(Button(L("resume"),x,y+448,596,57,true))Show(Page.Ride);
                if(Button(L(paired?"companionEnd":"cancel"),x,y+518,290,57) && armed)EndCompanion();
                if(Button(L("back"),x+306,y+518,290,57))CloseCompanions();
            }
        }
    }
}
