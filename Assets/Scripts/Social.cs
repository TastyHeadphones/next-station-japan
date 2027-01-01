using System;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using Steamworks;

namespace Shiosai
{
    public static class SocialHud
    {
        // Leave a gutter beside the 450-wide action prompt at narrow aspects.
        public static Rect Controls(float width,float height)=>
            new(26,height-72,Mathf.Min(512,width*.5f-225-12-26),46);

        // Station banners sometimes replace the ticket while the mic is held.
        public static Rect Recording(float width,bool tokyo)
        {
            float right=width-(tokyo?237:276)-10;
            float left=Mathf.Max(width*.5f+255,right-206);
            return new Rect(left,26,right-left,41);
        }
    }

    public sealed partial class Journey
    {
        sealed class Peer
        {
            public Introduction Info;
            public Commuter Model;
            public Pose Pose;
            public readonly PassengerMotion Motion=new();
            public bool Seen,Muted,Blocked,Visible;
            public float SeenAt;
            public Voice Voice;
            public Vector3 Display;
            public void StopVoice(){Voice?.Dispose();Voice=null;}
            public SignalGesture Signal;
            public void ClearSignal()
            {
                if(!Signal.Active)return;
                if(Signal.Wave)Model?.ResetWave();
                Model?.Thank(0);
                Signal.Clear();
            }
        }
        readonly Dictionary<int,Peer> peers=new();
        internal readonly RideLabels localLabels=new();
        string localLabel;
        readonly RideIntroductions introductions=new();
        readonly List<int> departedPeers=new();
        readonly Queue<string> lines=new();
        // Keep only the sender of each displayed line, including after a
        // Goodbye. A Steam relationship event can arrive after departure.
        readonly Queue<ulong> lineSenders=new();

        void ClearChatHistory()
        {
            lines.Clear();
            lineSenders.Clear();
        }

        void RememberChat(ulong sender,string line)
        {
            if(lines.Count>=5)
            {
                lines.Dequeue();
                lineSenders.Dequeue();
            }
            lines.Enqueue(line);
            lineSenders.Enqueue(sender);
        }

        readonly RideVoiceCapture voiceCapture=new(new SteamVoiceInput());
        string draft="";
        bool recording,drain,focusChat;
        float nextPose,lastChat;
        int rosterPage;

        bool voiceEnabled,filterReady;
        uint poseSequence;
        readonly SeatAttempt seatAttempt=new();
        Vector3 MyFeet=>InTokyo?Trip.Feet:Position;
        public Vector3 World(Pose p)=>Project(p,out var position,out _)?position:Vector3.positiveInfinity;
        internal bool WithinEarshot(Pose a,Pose b) => InTokyo?TokyoPresence.Nearby(Network1980,a,b,RailTime):
            (World(a)-World(b)).sqrMagnitude<144;

        Pose LocationPose()=>InTokyo?TokyoPresence.Describe(Trip):new Pose {
            feet=Rider.Riding?Rider.Feet:Position, yaw=Rider.Yaw, seat=Rider.Seat, riding=Rider.Riding
        };

        internal Pose LocalPose()
        {
            Pose pose=LocationPose();
            pose.walking=moving;pose.coat=(byte)Coat;pose.style=(byte)Style;pose.wave=waveUntil>Time.time;
            pose.reading=InTokyo && pose.riding && pose.seat==1 && !pose.wave && ReadingMap;
            if(pose.reading)pose.walking=false;
            if(InTokyo && TicketActive)pose.ticket=(byte)CurrentTicket.Ticket.Ordinal;
            pose.sequence=++poseSequence;
            return pose;
        }

        string Filter(string text,ulong user,bool name=false)
        {
            string safe=RideSession.Clean(text);
            if(!steam || safe.Length==0)return safe;
            if(!filterReady)filterReady=SteamUtils.InitFilterText();
            if(!filterReady)return safe;
            SteamUtils.FilterText((ETextFilteringContext)(name?3:2),new CSteamID(user),safe,out var output,2048);
            return RideSession.Clean(output);
        }

        bool SeatBusy(int seat)
        {
            foreach(var peer in peers.Values)
                if(peer.Seen && Time.unscaledTime-peer.SeenAt<4 && peer.Pose.seat==seat) return true;
            return false;
        }

        public void Meet(Introduction m)
        {
            if(net.LocalId==m.id)
            {
                if(localTest && m.user==net.LocalUser)localLabel=localLabels.Join(m.user,m.name);
                return;
            }
            if(peers.ContainsKey(m.id) || m.user==0 || m.user==net.LocalUser ||
                peers.Count>=SteamLobbyPolicy.Capacity-1)return;
            foreach(var other in peers.Values)if(other.Info.user==m.user)return;
            if(steam)
            {
                if(directory==null || directory.Owner!=roomOwner || !directory.Contains(directory.Self) ||
                    !introductions.Confirm(directory,m,Time.unscaledTimeAsDouble))return;
                m.name=PassengerName(SteamFriends.GetFriendPersonaName(new CSteamID(m.user)));
            }
            else m.name=localLabels.Join(m.user,m.name);
            m.name=Filter(m.name,m.user,true);
            if(m.name.Length>24)m.name=m.name.Substring(0,24);
            peers[m.id]=new Peer {Info=m,Muted=mutedInGroup.Contains(m.user),Blocked=steam && IsIgnored(m.user)};
            SendFilter(peers[m.id]);
            Debug.Log("Shiosai peer joined • count "+peers.Count);
        }

        public void Forget(int id)
        {
            introductions.Forget(id);
            if(!peers.TryGetValue(id,out Peer p))return;
            for(int i=0;i<rosterRows.Length;i++)rosterRows[i].Forget(p);
            if(p.Model!=null && p.Model.Body) Destroy(p.Model.Body.gameObject);
            p.StopVoice();
            RevokeCompanion(p);
            if(localTest)localLabels.Leave(p.Info.user);
            peers.Remove(id);
        }

        void SuspendPeer(int id)
        {
            // A local gap in Steam membership may precede a real departure.
            // Close both directions immediately without saving a user block.
            // A fresh, verified Meet restores only the passenger's own filters.
            if(peers.TryGetValue(id,out var peer))
            {
                peer.Blocked=true;
                SendFilter(peer);
            }
            Forget(id);
        }

        void ClearPeers()
        {
            ClearSignals();
            seatAttempt.Release();
            ResetCompanion();
            introductions.Clear();
            CloseManagement();
            InterruptVoice();
            draft="";focusChat=true;nextChat=lastChat=0;
            voiceEnabled=false;
            if(Rider!=null)Rider.Occupied=_=>false;
            foreach(int id in new List<int>(peers.Keys))Forget(id);
            localLabels.Suspend();
            localLabel=null;
            ClearChatHistory();
            rosterPage=0;
        }

#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
        int lastVisible=-1;
        readonly List<int> shownIds=new(SteamLobbyPolicy.Capacity);
        readonly List<int> lastIds=new(SteamLobbyPolicy.Capacity);
        double nextRoster;
        internal bool LocalTest=>localTest;
#endif
        void SendPose()
        {
            // Advance even when our own actor is outside third-person view.
            OwnGesture();
            // A stand and retry can both happen between two network ticks.
            if(InTokyo ? !Trip.Seated : Rider.Seat<0)seatAttempt.Release();
            if(Time.unscaledTime>=nextPose)
            {
                nextPose=Time.unscaledTime+.066f;
                var outgoing=LocalPose();
                seatAttempt.Sent(outgoing);
                NetworkClient.Send(outgoing,Channels.Unreliable);
            }
            foreach(var p in peers.Values)
            {
                if(!p.Seen||p.Model==null)continue;
                var pose=p.Motion.Sample(p.Pose,Time.unscaledTimeAsDouble);
                Vector3 position=default;
                float yaw=0;
                bool show=!p.Blocked && Time.unscaledTime-p.SeenAt<4 && Project(pose,out position,out yaw);
                p.Model.ReadMap(show && pose.reading?TokyoPresence.Line(Network1980,pose):null);
                p.Model.Body.gameObject.SetActive(show);
                if(!show)
                {
                    p.ClearSignal();
                    p.Motion.CancelDoor();
                    p.Motion.CancelBench();
                    p.Motion.ResetFooting();
                    p.StopVoice();
                    // Retain arrival times while off camera so stale gestures
                    // expire even if this peer returns during a packet gap.
                    if(p.Blocked || Time.unscaledTime-p.SeenAt>=4)p.Motion.Clear();
                    p.Visible=false;
                    continue;
                }
                bool stepping=p.Motion.StepThroughDoor(InTokyo && Video.Motion>0?Trip:null,Time.unscaledTimeAsDouble,
                    ref position,ref yaw);
                if(stepping)pose.walking=true;
                bool atBench=p.Motion.StepAtBench(InTokyo && Video.Motion>0?Trip:null,pose,
                    Time.unscaledTimeAsDouble,ref position,ref yaw,out var seatMove);
                p.Display=position;
                p.Visible=true;
                p.Model.InSaloon(InTokyo && pose.riding);
                if(stepping || atBench)p.ClearSignal();
                var gesture=GestureFor(p);
                p.Model.Thank(gesture.thanks*Video.Motion);
                pose.wave|=gesture.wave;
                if(atBench)
                {
                    p.Motion.ResetFooting();
                    p.Model.PoseBench(position,yaw,seatMove,pose.wave);
                }
                else
                {
                    if(pose.seat>=0)yaw=(pose.feet.x<0?90:-90)+Mathf.DeltaAngle(pose.yaw,yaw);
                    var travel=p.Motion.FloorTravel(pose,yaw,stepping);
                    p.Model.PosePeer(InTokyo?Network1980:null,pose,p.Display,yaw,travel);
                }
                // Do not play queued speech after either rider walks away,
                // changes trains or stops sending usable position updates.
                if(p.Voice!=null)
                {
                    if(!voiceEnabled || !VoiceInRange(p,Time.unscaledTime))p.StopVoice();
                    else p.Voice.Move(p.Display);
                }
            }
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
            if(localTest)
            {
                shownIds.Clear();
                foreach(var p in peers.Values)
                    if(p.Visible && p.Model.Body.gameObject.activeInHierarchy)shownIds.Add(p.Info.id);
                string world=InTokyo?"Tokyo":"Shiosai";
                if(shownIds.Count!=lastVisible)
                    Debug.Log($"Shiosai visible • {world} {shownIds.Count}");
                lastVisible=shownIds.Count;
                if(Application.isBatchMode)
                {
                    shownIds.Sort();
                    bool changed=shownIds.Count!=lastIds.Count;
                    for(int i=0;!changed && i<shownIds.Count;i++)changed=shownIds[i]!=lastIds[i];
                    if(changed || Time.unscaledTimeAsDouble>=nextRoster)
                    {
                        nextRoster=Time.unscaledTimeAsDouble+1;
                        lastIds.Clear();
                        lastIds.AddRange(shownIds);
                        string visible=lastVisible==0?"-":string.Join(",",shownIds);
                        Debug.Log($"Shiosai roster • {world} self={net.LocalId} peers={visible}");
                    }
                }
            }
#endif
        }

        public void See(Pose pose)
        {
            if(!peers.TryGetValue(pose.id,out var p) || p.Blocked || pose.coat>=Palette.Length || pose.style>=PassengerTailor.Styles ||
                !float.IsFinite(pose.feet.sqrMagnitude) || !float.IsFinite(pose.yaw) ||
                p.Seen && !RideSession.Newer(pose.sequence,p.Pose.sequence))return;
            if(InTokyo && !TokyoPresence.Valid(Network1980,pose,RailTime))return;
            if(!InTokyo && (pose.reading || pose.ticket!=0 || pose.route!=0 || pose.feet.sqrMagnitude>2400000))return;
            if(!p.Seen)
            {
                p.Model=new Commuter(transform,Palette[pose.coat],pose.style);
                Debug.Log("Shiosai avatar synchronized");
            }
            else p.Model.Dress(Palette[pose.coat],pose.style);
            p.Motion.Push(pose,Time.unscaledTimeAsDouble,p.Visible && InTokyo && Video.Motion>0?Trip:null);
            if(!p.Seen || pose.riding!=p.Pose.riding)p.Visible=false;
            if(pairPreview?.Rider==p && !CompanionFresh(p))pairPreview.Expired=true;
            // Inspect every accepted packet, including multiple stop changes
            // arriving between the press and the next UI repaint.
            if(confirmMeet==p && meetingTarget is Pose target &&
                (!CompanionFresh(p) || !TokyoPresence.SameDestination(target,pose)))meetingTarget=null;
            // A fresh packet can arrive after a long frame before SendPose
            // has had its chance to close the previous playback stream.
            if(p.Voice!=null && !RidePrivacyPolicy.FreshVoicePosition(p.SeenAt,Time.unscaledTime))p.StopVoice();
            // A burst can hide a stale interval, a seat change or a boarding
            // and exit between renders. Never revive the earlier gesture.
            if(p.Signal.Active && (!CanSignalFor(p) || !p.Signal.Matches(pose)))p.ClearSignal();
            SeeArrival(p,pose);
            p.SeenAt=Time.unscaledTime;
            p.Pose=pose; p.Seen=true;
            if(pairPreview?.Rider==p)CheckPairPreview();
        }

        public void ReadChat(ChatLine m)
        {
            if(!textEnabled || !QuickChat.Normalize(ref m))return;
            string name;
            if(m.id==net.LocalId)name=steam?RideSession.Clean(SteamFriends.GetPersonaName()):localLabel;
            else if(peers.TryGetValue(m.id,out var p)&&!p.Blocked&&!p.Muted) name=p.Info.name;
            else return;
            if(name==null)return;
            string message=m.signal==0?Filter(m.text,m.id==net.LocalId?0:peers[m.id].Info.user):L(QuickChat.Key(m.signal));
            if(message.Length==0)return;
            RememberChat(m.id==net.LocalId?0:peers[m.id].Info.user,name+"   "+message);
            lastChat=Time.unscaledTime+8;
            AnimateSignal(m);
        }

        void InterruptVoice()
        {
            if(SampleTrip.GroupRides && steam && !Silent)voiceCapture.Interrupt(ref recording,ref drain);
        }

        void OnApplicationFocus(bool focused)
        {
            if(!focused)InterruptVoice();
        }

        void OnApplicationPause(bool paused)
        {
            if(paused)InterruptVoice();
        }

        void TickVoice()
        {
            if(Silent || !steam)return;
            bool allowed=online && NetworkClient.isConnected && voiceEnabled && !overlayActive &&
                Application.isFocused && Page==Page.Ride;
            var packet=voiceCapture.Tick(allowed,Down(UnityEngine.InputSystem.Key.V),
                Press(UnityEngine.InputSystem.Key.V),ref recording,ref drain);
            if(packet!=null)NetworkClient.Send(new VoiceFrame{bytes=packet},Channels.Unreliable);
        }

        bool VoiceInRange(Peer p,float now)=>p.Seen && p.Visible && !p.Muted && !p.Blocked &&
            RidePrivacyPolicy.FreshVoicePosition(p.SeenAt,now) && WithinEarshot(LocationPose(),p.Pose);

        public void Hear(VoiceFrame frame)
        {
            if(Silent || !steam || !online || !voiceEnabled || !peers.TryGetValue(frame.id,out Peer p) ||
                frame.bytes==null || frame.bytes.Length is 0 or >4096)return;
            if(!VoiceInRange(p,Time.unscaledTime)){p.StopVoice();return;}
            p.Voice??=new Voice(transform);
            p.Voice.Move(p.Display);
            p.Voice.Play(frame.bytes);
        }

        internal void MeetOnArrival(Welcome message)
        {
            if(WelcomeSpots.NeedsRoster(Network1980,message))
            {
                // Keep the prepared journey until the guest chooses a fresh,
                // visible passenger. Never retry automatically on a later pose.
                Show(Page.Together);
                status="meetChanged";
                return;
            }
            // Initial Steam sample admission opens the invitation and
            // ticket panel. Meeting the host normally opens the ride.
            bool together=SampleTrip.Pair && Page==Page.Together;
            MeetPassenger(message.anchor,message.standingSpot);
            if(together && Page!=Page.Together)Show(Page.Together);
        }

        partial void LobbyHud(float x,float y)
        {
            var e=Event.current;
            bool cardArmed=inviteInput.Observe(invited.m_SteamID,inviter.m_SteamID,offeredWorld,online,inviteCheck.Pending,
                Time.frameCount,e.type==EventType.Repaint,GUIUtility.hotControl!=0);
            if(!cardArmed)
            {
                // Discard an action intended for the previous screen in both
                // directions, including a release over a different button.
                menuPad.ClearActions();
                GUIUtility.hotControl=0;
                if(e.type is EventType.MouseDown or EventType.MouseUp || e.isKey)e.Use();
            }
            if(HasInvitation)
            {
                Center(InvitationDescription,x,y+16,492,58,19);
                if(online)Explanation(L("switchGroup"),x+10,y+72,472,46,Brass);
                if(Button(L("accept"),x,y+130,492,58,true) && cardArmed)AnswerInvite(true);
                if(Button(L("decline"),x,y+204,492,58) && cardArmed)AnswerInvite(false);
                return;
            }
            if(Recovering)
            {
                Center(L("reconnecting")+"    "+room.Retries+" / 2",x,y+80,492,70,22,Mint);
                if(Button(L("staySolo"),x,y+210,492,58,true))LeaveGroup();
                return;
            }
            if(confirmMeet!=null){MeetingWarning(x,y);return;}
            if(managed!=null){GroupManagement(x,y);return;}
            if(safetyOpen){SafetyPanel(x,y);return;}
            if(!online)
            {
                if(attempt){Center(L("connecting"),x,y+105,492,70,22);return;}
                if(status=="roomFull")
                {
                    // Seat tally, no passenger identifiers or promise of a queue.
                    int count=SteamLobbyPolicy.Capacity;
                    Box(x,y+13,492,99,Navy,1,12);
                    bool unknown=retryRide.Invited && !invitedWorld.HasValue;
                    Write(unknown?"Steam":RideModeLabel(TokyoLobby),x+20,y+19,344,41,19,Mint,true);
                    Right(count+" / "+count,x+366,y+19,104,41,20,Brass,true);
                    for(int i=0;i<count;i++)
                    {
                        float left=x+24+i*27.4f+(i/4)*6;
                        Box(left,y+69,14,14,Brass,1,4);
                        Box(left-2,y+83,18,4,Brass,.73f,2);
                    }
                    Center(L(status),x,y+132,492,50,29);
                    Explanation(L("roomHint"),x+12,y+185,468,65,Fog);
                    if(Button(L("tryAgain"),x,y+274,492,56,true))RetryFullRide();
                    bool canBrowse=steam && !unknown && !SampleTrip.Active;
                    if(canBrowse && Button(L("browse"),x,y+339,492,53))Browse();
                    if(Button(L("staySolo"),x,y+(canBrowse?401:339),492,53))ResumeSolo();
                    return;
                }
                if(!steam)
                {
                    Center(RideModeLabel(TokyoLobby),x,y+48,492,54,28,Mint);
                    Center(L("offline"),x,y+114,492,76,18,Fog);
                    if(Button(L("resume"),x,y+230,492,57,true))ResumeSolo();
                    return;
                }
                if(SampleTrip.Pair)
                {
                    // Hosting from a pause preserves the current trip.
                    if(!Playing)SampleCard(x,y+6);
                    else Center(RideModeLabel(true),x,y+49,492,56,26,Mint);
                    Explanation(L("sampleInvite"),x+13,y+191,466,93,Paper);
                    if(Button(L("private"),x,y+296,492,57,true))Host(true);
                    if(status!=null)Center(L(status),x,y+365,492,70,18);
                }
                else
                {
                    if(Button(RideModeLabel(TokyoLobby),x,y,492,46,false,"↔"))
                    {
                        CancelConnection();
                        TokyoLobby=!TokyoLobby;
                    }
                    if(Button(L("private"),x,y+57,492,50,true))Host(true);
                    if(Button(L("public"),x,y+116,242,48))Host(false);
                    if(Button(L("browse"),x+250,y+116,242,48))Browse();
                    if(status!=null)Center(L(status),x,y+177,492,44,18);
                    for(int i=0;i<matches.Count;i++)
                    {
                        var id=matches[i];
                        if(Button(LobbyDescription(id),x,y+177+i*50,492,45)){Join(id);break;}
                    }
                }
            }
            else if(status=="meetChanged")
            {
                Explanation(L("meetChanged"),x+8,y+35,476,126,Brass);
                Explanation(L("meet"),x+8,y+171,476,75,Paper);
                if(Button(L("social"),x,y+274,492,56,true))status=null;
                if(Button(L("pairReturn"),x,y+339,492,53)){status=null;Show(Page.Ride);}
            }
            else
            {
                int offer=HostTicket;
                bool invite=InLobby && (!SampleTrip.Pair || Hosting && PeerCount==0);
                if(invite && Button(L("invite"),x,y,offer>0?232:492,48,true) &&
                    invitePreview.CheckOverlay(SteamUtils.IsOverlayEnabled(),Time.unscaledTimeAsDouble))
                    SteamFriends.ActivateGameOverlayInviteDialog(lobby);
                if(offer>0 && Button(L("hostTicket")+"   "+offer.ToString("00"),x+(invite?240:0),y,invite?252:492,48,SampleTrip.Pair))
                {
                    Show(Page.Tickets);
                    chosenTicket=offer-1;
                }
                if(SampleTrip.Pair && offer>0 && !TicketActive)
                    Explanation(L("sampleGuest"),x+16,y+203,460,96,Paper);
                else if(SampleTrip.Pair && Hosting && CurrentTicket?.Phase==TransferPhase.BoardFirst && PeerCount>0
                    && TicketRiders(CurrentTicket.Ticket.Ordinal)<2)
                    Center(L("pairWait"),x+16,y+203,460,58,19,Brass);
                string self=localLabel==null?"":"    "+localLabel;
                Write(RideModeLabel(InTokyo)+"    "+(peers.Count+1)+" / "+SteamLobbyPolicy.Capacity+self+
                    (Hosting?"    "+L("hostRole"):""),x,y+55,349,38,18,Mint,true);
                int size=rosterRows.Length;
                int pages=Mathf.Max(1,(peers.Count+size-1)/size);
                if(rosterPage>=pages)rosterPage=0;
                if(pages>1 && Button((rosterPage+1)+" / "+pages,x+361,y+52,131,43))rosterPage=(rosterPage+1)%pages;
                int index=0;
                foreach(var pair in peers)
                {
                    int row=index++-rosterPage*size;
                    if(row<0 || row>=size)continue;
                    float top=y+102+row*61;
                    Peer p=pair.Value;
                    bool ignored=steam && SteamIgnored(p.Info.user);
                    if(ignored&&!p.Blocked)ApplyFilter(p,p.Muted,true);
                    Write(p.Info.name,x,top,140,24,16,pair.Key==0?Mint:Paper);
                    var line=TokyoPresence.Line(Network1980,p.Pose);
                    bool meet=InTokyo && !p.Blocked && CompanionFresh(p) && line!=null;
                    bool manage=Hosting && pair.Key!=0;
                    bool armed=rosterRows[row].Observe(p,(p.Muted,p.Blocked,ignored,manage),meet?p.Pose:null,
                        Time.frameCount,Event.current.type==EventType.Repaint,GUIUtility.hotControl!=0,out bool samePlace);
                    if(meet)
                    {
                        string place=Route(line)+"  "+Call(line.Stops[p.Pose.stop]);
                        Write(place,x,top+23,140,21,14,Mint);
                        if(MenuButton(R(x,top,140,46),GUIContent.none,GUIStyle.none) && samePlace)ChooseMeeting(p);
                    }
                    if(Button(L(p.Muted?"unmute":"mute"),x+144,top,114,45,false,"") && armed)SetMuted(pair.Key,!p.Muted);
                    if(!ignored && Button(L(p.Blocked?"unblock":"block"),x+262,top,116,45,false,"") && armed)SetBlocked(pair.Key,!p.Blocked);
                    if(pair.Key==0)Center(L("hostRole"),x+382,top,110,45,15,Mint);
                    else if(manage && Button(L("manage"),x+382,top,110,45,false,"") && armed)managed=p;
                }
                if(InTokyo)Write(L("meet"),x,y+400,270,42,14,Fog);
                if(Button("P    "+L("companion"),x+278,y+399,214,42,companion.State!=CompanionState.None,""))
                    OpenCompanions();
            }
            if(steam && Button(L("safety"),x,y+449,online?237:492,51,false))
            {
                safetyOpen=true;
                blockPage=0;
            }
            if(online && Button(L("disconnect"),x+245,y+449,247,51))
            {
                LeaveGroup();
            }
        }

        void CompactSocialControls(string room,bool talk)
        {
            var r=SocialHud.Controls(width,height);
            Box(r.x,r.y,r.width,r.height,Charcoal,.9f,5);
            float left=r.x+64;
            Box(left,r.y+8,1,30,Fog,.45f);
            if(localLabel!=null)Center(localLabel,r.x+3,r.y+1,58,22,16,Mint);
            Center(room,r.x+3,r.y+(localLabel==null?0:22),58,localLabel==null?46:22,15,Linen);
            float right=r.xMax;
            if(!HasInvitation && !Recovering)
            {
                float w=r.width*.34f;
                right-=w;
                Box(right,r.y+8,1,30,Fog,.45f);
                Center("P  /  R3",right+6,r.y+1,w-12,22,15,Mint);
                Center(L("companion"),right+6,r.y+22,w-12,22,15,Linen);
            }
            float span=right-left-14;
            if(textEnabled)Center("T  "+L("chat")+"     Q  "+L("quick"),left+7,r.y+1,span,22,15,Mint);
            string gesture="G  "+L("wave")+(talk?"     V  "+L("talk"):"");
            Center(gesture,left+7,r.y+(textEnabled?22:0),span,textEnabled?22:46,15,recording?Geometry.Coral:Linen);
        }

        // World-space nameplates draw after the ticket and station banner.
        bool NameOverTicket(float center,float top)=>InTokyo && Page==Page.Ride && top<227 &&
            Mathf.Abs(center-width*.5f)<345 && (TicketActive || receiptUntil>Time.unscaledTime);

        partial void NetworkHud()
        {
            if(!online)return;
            if(recording)
            {
                var r=SocialHud.Recording(width,InTokyo);
                Box(r.x,r.y,r.width,r.height,Rust,.96f,5);
                Center("●   "+L("voice"),r.x+8,r.y,r.width-16,r.height,16,Linen);
            }
            if(hidden && Page!=Page.Chat)return;
            foreach(var p in peers.Values)
            {
                if(p.Blocked || !p.Visible || p.Model==null || p.Model.CameraInside ||
                    Page==Page.Ride && companion.State==CompanionState.Paired && p==Partner)continue;
                var pos=p.Model.Body.position;
                if((MyFeet-pos).sqrMagnitude>81)continue;
                var screen=View.WorldToViewportPoint(pos+Vector3.up*(p.Pose.seat>=0?1.56f:1.94f));
                if(screen.z<.14f)continue;
                float x=screen.x*width-88, y=(1-screen.y)*height;
                if(y<123 || y>height-136 || NameOverTicket(x+88,y))continue;
                Box(x,y,176,30,Navy,.82f,10);
                Center(p.Info.name,x+9,y,158,30,15);
            }
            CompanionHud();
            bool editing=Page==Page.Chat;
            bool talk=!Silent && steam && voiceEnabled;
            string room=(peers.Count+1)+"/"+SteamLobbyPolicy.Capacity;
            if(CompactHud && InTokyo)
            {
                if(Page==Page.Ride)CompactSocialControls(room,talk);
            }
            else
            {
                string controls=room+(localLabel==null?"":"    "+localLabel)+
                    (textEnabled?"    T  "+L("chat")+"    Q  "+L("quick"):"")+"     G  "+L("wave")+(talk?"     V  "+L("talk"):"");
                Box(29,201,418,43,Navy,.92f,12);
                if(Page==Page.Ride && companion.State==CompanionState.None)
                {
                    Box(29,250,223,37,Navy,.88f,9);
                    Center("P  /  R3    "+L("companion"),38,250,205,37,15,Linen);
                }
                Center(controls,40,201,396,43,16,recording?Geometry.Coral:Mint);
            }
            if(lastChat>Time.unscaledTime || editing)
            {
                float top=height-186-lines.Count*34;
                foreach(string line in lines)
                {
                    Box(29,top,564,33,Navy,.92f,7);
                    Write(line,42,top,538,32,16);
                    top+=34;
                }
            }
            if(!editing){focusChat=true;return;}
            var input=new GUIStyle(GUI.skin.textField) {font=body,fontSize=Mathf.RoundToInt(scale*20),alignment=TextAnchor.MiddleLeft};
            var e=Event.current;
            if(e.type==EventType.KeyDown && (e.keyCode==KeyCode.Return || e.keyCode==KeyCode.KeypadEnter))
            {
                e.Use();
                if(string.IsNullOrWhiteSpace(draft) || SendText(draft)){draft="";Show(Page.Ride);}
                return;
            }
            GUI.SetNextControlName("Chat");
            draft=GUI.TextField(R(29,height-144,564,50),draft,160,input);
            if(focusChat){GUI.FocusControl("Chat");focusChat=false;}
        }
    }

    // The Unity mixer reads from a bounded queue on its own thread.
    sealed class Voice : IDisposable
    {
        readonly Queue<float> samples=new();
        readonly byte[] pcm=new byte[48000];
        readonly AudioSource source;
        public Voice(Transform parent)
        {
            source=Geometry.Root("Nearby voice",parent).gameObject.AddComponent<AudioSource>();
            source.spatialBlend=1;
            source.dopplerLevel=0;
            source.minDistance=1.5f;
            source.maxDistance=12;
            source.rolloffMode=AudioRolloffMode.Linear;
            source.clip=AudioClip.Create("Voice",24000,1,24000,true,Read);
            source.loop=true;
            source.Play();
        }
        public void Move(Vector3 position)=>source.transform.position=position+Vector3.up*1.45f;
        public void Play(byte[] packet)
        {
            if(SteamUser.DecompressVoice(packet,(uint)packet.Length,pcm,(uint)pcm.Length,out uint bytes,24000)
                !=EVoiceResult.k_EVoiceResultOK)return;
            lock(samples)
            {
                if(samples.Count>8000)samples.Clear();
                for(int i=0;i+1<bytes;i+=2) samples.Enqueue(BitConverter.ToInt16(pcm,i)/32768f);
            }
        }
        void Read(float[] buffer)
        {
            lock(samples)
                for(int i=0;i<buffer.Length;i++) buffer[i]=samples.Count>0?samples.Dequeue():0;
        }
        public void Dispose()
        {
            lock(samples)samples.Clear();
            if(!source)return;
            source.Stop();
            UnityEngine.Object.Destroy(source.clip);
            UnityEngine.Object.Destroy(source.gameObject);
        }
    }
}
