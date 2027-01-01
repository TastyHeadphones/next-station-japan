using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Mirror;
using Steamworks;
using UnityEngine;
using UnityEngine.InputSystem;
using Stage=Shiosai.SteamLobbyFlow.Stage;

namespace Shiosai
{
    public sealed partial class Journey
    {
        sealed class SteamCache : IProgressStore
        {
            public ulong User=>SteamUser.GetSteamID().m_SteamID;
            public uint App=>SteamUtils.GetAppID().m_AppId;
            public bool Available=>SteamUser.BLoggedOn() && SteamRemoteStorage.IsCloudEnabledForAccount()
                && SteamRemoteStorage.IsCloudEnabledForApp();
            public bool Exists(string name)=>SteamRemoteStorage.FileExists(name);
            public int Size(string name)=>SteamRemoteStorage.GetFileSize(name);
            public int Read(string name,byte[] data)=>SteamRemoteStorage.FileRead(name,data,data.Length);
            public bool Write(string name,byte[] data)=>SteamRemoteStorage.FileWrite(name,data,data.Length);
        }
        CloudProgress progress;
        SteamAccountGate steamAccount;
        System.Action runSteamCallbacks;
        bool SteamAccountLost=>steamAccount?.Lost==true;
        int accountLostFrame;
        public ProgressSyncState PassportSync=>progress?.Passport??ProgressSyncState.Unavailable;
        public ProgressSyncState JournalSync=>progress?.Journal??ProgressSyncState.Unavailable;
        readonly SteamLobbyFlow room=new();
        readonly SteamInvitePreview invitePreview=new();
        readonly SteamInviteInput inviteInput=new();
        readonly SteamInviteCheck inviteCheck=new();
        readonly SteamInviteCheck listingCheck=new();
        readonly SteamPublicCount publicCount=new();
        readonly List<CSteamID> matches=new();
        readonly List<IDisposable> steamCallbacks=new();
        readonly List<NetworkConnectionToClient> revoked=new();
        readonly List<NetworkConnectionToClient> arrivals=new(SteamArrivalQueue.Slots);
        IDisposable activeSearch;
        bool steam,localTest,leaving,TokyoLobby,privateRide,joinedOnce;
        bool pendingRemoval,fullNotice,invitationClosed;
        ulong? invitedBy; // null for public/local admission, zero for senderless Steam launches
        bool? offeredWorld,invitedWorld;
        readonly RideRetry retryRide=new();
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
        internal bool LocalTokyo=>TokyoLobby;
        string retryFile;
        double retryCheck;
#endif
        CSteamID lobby,joining,invited,inviter;
        RideSession net;
        SteamLobbyLog steamLog;
        string status;
        double invitationUntil,checkOwnerAt;
        bool attempt=>room.Pending;
        public bool Online=>online;
        // Removal and local host publication failure retire the ride before
        // Mirror finishes delivering the current batch and closes the socket.
        internal bool AcceptingRideMessages=>online && room.State==Stage.Online &&
            !pendingRemoval && !leaving && !SteamAccountLost;
        public bool RecoveringSession=>joinedOnce;
        string profilePrefix="";
        string Profile(string key)=>profilePrefix+RideScope.Current.ProfileKey(key);
        public int PeerCount=>peers.Count;
        bool InLobby=>lobby!=CSteamID.Nil;
        bool HasInvitation=>invited!=CSteamID.Nil;
#if NSJ_STEAM_PLAYTEST
        string BuildTag=>RideScope.Current.Build("playtest-"+Application.version);
#else
        string BuildTag=>RideScope.Current.Build(Application.version);
#endif

        string Arg(string flag)
        {
            int index=Array.IndexOf(arguments,flag);
            return index<0 || index+1>=arguments.Length?null:arguments[index+1];
        }

        partial void InitNetwork()
        {
#if NSJ_STEAM_PLAYTEST
#if !NSJ_STEAM_RELEASE || NSJ_OTEMACHI_DEMO || NSJ_NETWORK_LAB
#error Steam Playtest requires the isolated multiplayer release target.
#endif
            // Never read the base game's offline journal on a failed test launch.
            profilePrefix="SteamPlaytest.Guest.";
#endif
#if NSJ_OTEMACHI_DEMO
            // Separate the edition marker from the save prefix. Retail can now
            // read demo stamps on request, but only the demo writes this profile.
            Debug.Log("[NSJ] nsj-demo-journal-v1");
            profilePrefix="OtemachiDemo";
            localTest=false;
            return;
#else
#if NSJ_STEAM_RELEASE
            localTest=false;
#else
            localTest=SampleTrip.GroupRides && (Array.IndexOf(arguments,"-nsj-host")>=0 || Arg("-nsj-client")!=null);
#endif
            if(localTest||Array.IndexOf(arguments,"-nsj-offline")>=0)return;
            ulong owner;
            uint app;
            try
            {
                steam=SteamAPI.IsSteamRunning() && SteamAPI.Init();
                if(!steam)return;
                app=SteamUtils.GetAppID().m_AppId;
#if NSJ_STEAM_RELEASE
                string path=Path.Combine(Application.streamingAssetsPath,"nsj-steam.txt");
                bool valid=SteamLobbyPolicy.ReleaseAppMatches(File.ReadAllBytes(path),app);
#if NSJ_STEAM_PLAYTEST
                valid=valid && SteamApps.BIsSubscribed();
#endif
                if(!valid)
                {
                    SteamAPI.Shutdown();
                    steam=false;
                    Debug.LogWarning("Steam application mismatch. Network features disabled.");
                    return;
                }
#endif
                // Check native account and locale bindings before choosing a
                // save slot, starting Cloud or publishing any Steam callbacks.
                owner=SteamUser.GetSteamID().m_SteamID;
                if(owner==0)
                {
                    SteamAPI.Shutdown();
                    steam=false;
                    return;
                }
                steamLanguage=SteamApps.GetCurrentGameLanguage();
            }
            catch(Exception e) when (e is DllNotFoundException || e is BadImageFormatException ||
                e is EntryPointNotFoundException || e is TypeInitializationException ||
                e is IOException || e is UnauthorizedAccessException)
            {
                if(steam)SteamAPI.Shutdown();
                steam=false;
                Debug.LogWarning("Steam unavailable. Network features disabled.");
                return;
            }
            steamAccount=new SteamAccountGate(owner,app,()=>
                (SteamUser.GetSteamID().m_SteamID,SteamUtils.GetAppID().m_AppId));
            runSteamCallbacks=SteamAPI.RunCallbacks;
#if NSJ_STEAM_PLAYTEST
            string prefix="SteamPlaytest."+app.ToString(CultureInfo.InvariantCulture)+".";
#else
            string prefix=app is 0 or 480?"SteamTest."+app.ToString(CultureInfo.InvariantCulture)+".":"Steam.";
#endif
            profilePrefix=prefix+owner.ToString(CultureInfo.InvariantCulture)+".";
            if(!SampleTrip.Active && app!=0 && app!=480)
                progress=new CloudProgress(new SteamCache(),owner,app,SaveMergedProgress,Debug.LogWarning);
            if(SampleTrip.GroupRides)LoadSafety();
            steamCallbacks.Add(Steamworks.Callback<GameOverlayActivated_t>.Create(m=>{
                overlayActive=m.m_bActive!=0;
                if(overlayActive)InterruptVoice();
            }));
            // Solo still needs the account profile, save sync and overlay pause.
            // It never installs matchmaking callbacks or a network transport.
            if(!SampleTrip.GroupRides)return;
            steamLog=new SteamLobbyLog();
            steamCallbacks.Add(Steamworks.Callback<PersonaStateChange_t>.Create(PersonaChanged));
            steamCallbacks.Add(Steamworks.Callback<FilterTextDictionaryChanged_t>.Create(_=>SteamTextChanged()));
            steamCallbacks.Add(Steamworks.Callback<GameLobbyJoinRequested_t>.Create(
                m=>OfferInvitation(m.m_steamIDLobby,m.m_steamIDFriend)));
            steamCallbacks.Add(Steamworks.Callback<NewUrlLaunchParameters_t>.Create(_=>OfferSteamLaunch()));
            steamCallbacks.Add(Steamworks.Callback<LobbyKicked_t>.Create(
                m=>{if(InLobby && m.m_ulSteamIDLobby==lobby.m_SteamID)pendingRemoval=true;}));
            steamCallbacks.Add(Steamworks.Callback<LobbyChatUpdate_t>.Create(LobbyChanged));
            steamCallbacks.Add(Steamworks.Callback<SteamNetConnectionStatusChangedCallback_t>.Create(ObserveSteamRoute));
            steamCallbacks.Add(Steamworks.Callback<LobbyDataUpdate_t>.Create(LobbyDataChanged));
#endif
        }

        void LobbyDataChanged(LobbyDataUpdate_t update)
        {
            ulong id=update.m_ulSteamIDLobby,member=update.m_ulSteamIDMember;
            bool success=update.m_bSuccess!=0;
            if(InLobby && id==RoomId)checkOwnerAt=0;
            // Between preview and Accept neither metadata request is active.
            // A failed lobby update still invalidates the displayed offer.
            if(HasInvitation && id==invited.m_SteamID && !inviteCheck.Pending &&
                !success && (member==id || member==0))invitationClosed=true;
            invitePreview.Observe(id,member,success);
            inviteCheck.Observe(id,member,success);
            listingCheck.Observe(id,member,success);
        }

        // Persist merged values without re-entering Save() or StoreJournal().
        void SaveMergedProgress(string file)
        {
            if(file==CloudProgress.PassportFile)StagePassport(prefs.SetInt);
            else PlayerPrefs.SetString(journalKey,journal.Export());
            PlayerPrefs.Save();
        }

        partial void SaveCloud()
        {
            progress?.RequestPassport();
            progress?.Tick(Rider,journal,Time.unscaledTimeAsDouble);
        }

        partial void PrepareTokyoRide(bool hosting);

        void PrepareRide(bool hosting)
        {
            if(TokyoLobby)PrepareTokyoRide(hosting);
            else if(InTokyo || !Playing)Begin();
        }

        partial void StartNetwork()
        {
            if(steam && !steamAccount.Check()){LockSteamAccount();return;}
            if(!SampleTrip.GroupRides || !steam && !localTest)return;
            var go=Geometry.Root("Next Station • session",transform).gameObject;
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
            if(localTest)
            {
                var kcp=go.AddComponent<kcp2k.KcpTransport>();
                kcp.Port=27831;
#if NSJ_NETWORK_LAB
                // Isolate simultaneous loopback rehearsals on the same machine.
                if(ushort.TryParse(Arg("-nsj-lab-port"),NumberStyles.None,CultureInfo.InvariantCulture,out ushort port)
                   && port>=1024)kcp.Port=port;
                Debug.Log("Shiosai lab port "+kcp.Port.ToString(CultureInfo.InvariantCulture));
#endif
                kcp.MaximizeSocketBuffers=false;
            }
            else
#endif
            {
                var fizzy=go.AddComponent<SteamRideTransport>();
                fizzy.Account=steamAccount;
                fizzy.UseNextGenSteamNetworking=true;
                fizzy.AllowSteamRelay=true;
            }
            net=go.AddComponent<RideSession>();
            net.Game=this;
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
            if(localTest)
            {
                TokyoLobby=SampleTrip.Pair || Array.IndexOf(arguments,"-nsj-tokyo")>=0;
                string address=Arg("-nsj-client");
                if(address==null)
                {
                    PrepareRide(true);
                    room.Enter(Stage.Connecting,Time.unscaledTimeAsDouble);
                    net.StartHost();
                }
                else
                {
                    if(Application.isBatchMode && address=="127.0.0.1")retryFile=Arg("-nsj-retry-file");
                    JoinLocal(address);
                }
                return;
            }
#endif
            if(Array.IndexOf(arguments,"+connect_lobby")<0)OfferSteamLaunch();
            else
            {
                ulong id=SteamLobbyPolicy.ProcessLobby(arguments);
                if(id!=0)OfferInvitation(new CSteamID(id),CSteamID.Nil);
            }
        }

        void OfferSteamLaunch()
        {
            if(!SampleTrip.GroupRides || !steam)return;
            int bytes=SteamApps.GetLaunchCommandLine(out string command,1024);
            if(bytes<=0 || bytes>=1023)return;
            ulong id=SteamLobbyPolicy.LaunchLobby(command);
            if(id!=0)OfferInvitation(new CSteamID(id),CSteamID.Nil);
        }

#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
        void JoinLocal(string address)
        {
            Show(Page.Together);
            TokyoLobby=SampleTrip.Pair || Array.IndexOf(arguments,"-nsj-tokyo")>=0;
            room.Enter(Stage.Connecting,Time.unscaledTimeAsDouble);
            net.networkAddress=address;
            net.StartClient();
        }
#endif

        string RideModeLabel(bool tokyo)=>tokyo?"Tokyo 1980":L("route");
        string LobbyDescription(CSteamID id,bool? offered=null)
        {
            // Keep the route label tied to the passenger's selection.
            bool tokyo=offered??TokyoLobby;
            int count=PreviewCount(id,!offered.HasValue);
            string used=count>0?count.ToString(CultureInfo.InvariantCulture):"?";
            // Give rooms a short identifier without publishing personas or account IDs.
            string code=(id.m_SteamID&0xffff).ToString("X4",CultureInfo.InvariantCulture);
            return RideModeLabel(tokyo)+"    "+code+"    "+used+"/"+SteamLobbyPolicy.Capacity;
        }

        bool? InvitationWorld(CSteamID id)=>SteamLobbyPolicy.InviteMode(
            SteamMatchmaking.GetLobbyData(id,"line"),SteamMatchmaking.GetLobbyData(id,"build"),
            BuildTag,SteamMatchmaking.GetLobbyData(id,"mode"));

        string InvitationDescription
        {
            get
            {
                if(!HasInvitation)return "";
                if(inviteCheck.Pending)return L("connecting");
                string who=inviter==CSteamID.Nil?"Steam":
                    PassengerName(Filter(SteamFriends.GetFriendPersonaName(inviter),inviter.m_SteamID,true));
                return SteamInvitePreview.Matches(offeredWorld,InvitationWorld(invited))?
                    who+"    "+LobbyDescription(invited,offeredWorld):L("incompatible");
            }
        }

        static string PassengerName(string raw)=>SteamLobbyPolicy.PassengerName(raw);

        // A name cached while the sender was exempt as a friend can outlive
        // that exemption. Coalesce Steam's dictionary and relationship events
        // and resolve names only after this batch's membership and block check.
        bool refreshSteamText,discardSteamChat;
        void SteamTextChanged()
        {
            if(!online || !InLobby || pendingRemoval || directory==null)return;
            refreshSteamText=discardSteamChat=true;
            checkOwnerAt=0;
        }

        void RefreshSteamText(Func<CSteamID,string> lookup,Func<string,ulong,bool,string> filter)
        {
            if(!refreshSteamText)return;
            refreshSteamText=false;
            // The five rendered lines include names. Discard them rather than
            // retaining unfiltered chat to replay through a new dictionary.
            if(discardSteamChat)
            {
                ClearChatHistory();
                lastChat=0;
                discardSteamChat=false;
            }
            if(!online || !InLobby || pendingRemoval || directory==null)return;
            foreach(var peer in peers.Values)
            {
                peer.Info.name=PassengerName(null);
                if(!peer.Blocked && directory.Contains(peer.Info.user))
                    SteamLobbyPolicy.ResolveName(ref peer.Info,lookup,filter);
            }
        }

        void PersonaChanged(PersonaStateChange_t change)
        {
            if(!online || !InLobby || pendingRemoval || directory==null)return;
            // Steam can report a block before the host's Introduction.
            // Resolve it after the callback batch and before sending poses.
            bool relationship=(change.m_nChangeFlags & EPersonaChange.k_EPersonaChangeRelationshipChanged)!=0;
            if(relationship && change.m_ulSteamID==roomOwner)checkOwnerAt=0;
            if(relationship && change.m_ulSteamID!=0 && lineSenders.Contains(change.m_ulSteamID))
                SteamTextChanged();
            foreach(var peer in peers.Values)
            {
                if(peer.Info.user!=change.m_ulSteamID)continue;
                if(relationship && !discardSteamChat)SteamTextChanged();
                if(!refreshSteamText && !peer.Blocked && directory.Contains(peer.Info.user))
                    SteamLobbyPolicy.RefreshPersona(ref peer.Info,change,SteamFriends.GetFriendPersonaName,Filter);
                return;
            }
        }

        bool SteamIgnored(ulong raw)
        {
            if(!steam || raw==0)return false;
            var relation=SteamFriends.GetFriendRelationship(new CSteamID(raw));
            return relation is EFriendRelationship.k_EFriendRelationshipBlocked or
                EFriendRelationship.k_EFriendRelationshipIgnored or EFriendRelationship.k_EFriendRelationshipIgnoredFriend;
        }

        // The in-game list belongs to the active Steam profile. A saved
        // block is sufficient without a native relationship read.
        bool IsIgnored(ulong raw)=>raw!=0 && (blockedUsers.Contains(raw) || SteamIgnored(raw));

        // Steam can echo an overlay invitation as a senderless launch even
        // after Accept. Record the room before cancellation clears its sender.
        bool RejectBlockedOffer(ulong target,ulong sender,double now)
        {
            if(!IsIgnored(sender))return false;
            invitePreview.Ignore(target,sender,now);
            return true;
        }

        bool RejectBlockedAdmission()=>invitedBy.HasValue &&
            RejectBlockedOffer(InLobby?RoomId:joining.m_SteamID,invitedBy.Value,Time.unscaledTimeAsDouble);

        void OfferInvitation(CSteamID target,CSteamID friend)
        {
            if(!SampleTrip.GroupRides || !steam || !target.IsValid() || !target.IsLobby())return;
            if(!BeginInvitationPreview(target,friend,Time.unscaledTimeAsDouble))return;
            if(SteamMatchmaking.RequestLobbyData(target))return;
            invitePreview.Clear();
            ShowInviteProblem("unavailable",friend.m_SteamID);
        }

        bool BeginInvitationPreview(CSteamID target,CSteamID friend,double now)
        {
            ulong id=target.m_SteamID,sender=friend.m_SteamID;
            if(sender!=0)
            {
                // Steam may name the inviter only after a launch offer is on
                // screen or accepted. Bind it before rejecting duplicate offers.
                // No new confirmation, membership or retry window is created.
                if(SteamInvitePreview.SuppliesSender(invited.m_SteamID,inviter.m_SteamID,id,sender))inviter=friend;
                if(SteamInvitePreview.SuppliesSender(InLobby?RoomId:joining.m_SteamID,invitedBy,id,sender))invitedBy=sender;
                retryRide.Identify(id,sender);
                if(RejectBlockedOffer(id,sender,now))return false;
            }
            if(!room.CanOfferInvitation || target==lobby || pendingRemoval)return false;
            // Steam can deliver the next invitation in the same callback batch
            // as a closure or block, before TickNetwork can retire the old one.
            RetireInvitation(now);
            if(HasInvitation && inviteCheck.Failed(now))DismissInvitation();
            if(HasInvitation)return false;
            if(invitePreview.Pending)RejectBlockedOffer(invitePreview.Target,invitePreview.Sender,now);
            return invitePreview.Begin(id,sender,now,status=="roomFull"?retryRide:null);
        }

        void RetireInvitation(double now)
        {
            if(!HasInvitation)return;
            if(RejectBlockedOffer(invited.m_SteamID,inviter.m_SteamID,now))DismissInvitation();
            else if(!inviteCheck.Pending && (invitationClosed || now>=invitationUntil))
            {
                bool closed=invitationClosed;
                DismissInvitation();
                if(closed)invitePreview.Report("rideClosed",now,false);
            }
        }

        void ShowInviteProblem(string reason,ulong sender)
        {
            if(!SampleTrip.GroupRides)return;
            bool ignored=IsIgnored(sender);
            // A launch URL has no sender. Never interrupt gameplay for it.
            if(Page is Page.Title or Page.Together)invitePreview.Report(reason,Time.unscaledTimeAsDouble,ignored);
            else if(sender!=0 && !ignored)Say(reason);
        }

        void CheckPreview(double now)
        {
            CSteamID target=new(invitePreview.Target),friend=new(invitePreview.Sender);
            if(!steam || !room.CanOfferInvitation || HasInvitation || target==lobby || pendingRemoval)
            {invitePreview.Clear();return;}
            if(RejectBlockedOffer(target.m_SteamID,friend.m_SteamID,now))return;
            if(!invitePreview.Resolve(now,id=>InvitationWorld(new CSteamID(id)),out var world,out var problem))return;
            if(problem!=null || !SteamUser.BLoggedOn())
            {
                ShowInviteProblem(problem??"unavailable",friend.m_SteamID);
                return;
            }
            PresentInvitation(target,friend,world.Value,now);
        }

        void PresentInvitation(CSteamID target,CSteamID friend,bool world,double now)
        {
            // Only a confirmed destination can supersede a cancellable search.
            if(room.State==Stage.Browsing)CancelConnection();
            if(Page!=Page.Together || online)Show(Page.Together);
            // Keep the solo passenger's route and search results, but close
            // Safety. Otherwise Back dismisses that hidden panel instead of
            // cancelling the visible offer or its pending membership check.
            else safetyOpen=false;
            invited=target;
            inviter=friend;
            offeredWorld=world;
            invitationUntil=now+90;
        }

        void DismissInvitation()
        {
            inviteInput.Dismiss();
            invitationClosed=false;
            invited=inviter=CSteamID.Nil;
            offeredWorld=null;
            invitePreview.Clear();
            inviteCheck.Clear();
        }

        void AnswerInvite(bool accept)
        {
            CSteamID target=invited;
            double now=Time.unscaledTimeAsDouble;
            if(!SampleTrip.GroupRides || !HasInvitation || RejectBlockedOffer(target.m_SteamID,inviter.m_SteamID,now) ||
                !accept || invitationClosed || now>=invitationUntil)
            {DismissInvitation();return;}
            if(inviteCheck.Pending)return;
            // A lobby can change while the offer is on screen. Refresh before
            // exposing even a solo passenger's identity through JoinLobby.
            inviteCheck.Begin(target.m_SteamID,now);
            invitationUntil=now+12;
            if(!SteamMatchmaking.RequestLobbyData(target))KeepCurrentRide("unavailable");
        }

        void KeepCurrentRide(string reason)
        {
            DismissInvitation();
            if(!online && Page==Page.Together)
            {
                // The lobby draws status in the same space as the search
                // results. A rejected retry must also replace the full-room card.
                matches.Clear();
                retryRide.Clear();
                invitedWorld=null;
                status=reason;
                return;
            }
            if(online && Page==Page.Together)Show(Page.Ride);
            Say(reason,6);
        }

        (bool? world,int limit,int count) InvitedListing(ulong target)=>Listing(new CSteamID(target),false);
        static bool RefreshInvitation(ulong target)=>SteamMatchmaking.RequestLobbyData(new CSteamID(target));

        void CheckInvitation(double now)
        {
            if(!inviteCheck.Pending)return;
            if(Page!=Page.Together){DismissInvitation();return;}
            if((online ? room.State!=Stage.Online || !InLobby : room.State!=Stage.Idle || InLobby) ||
                invited.m_SteamID!=inviteCheck.Target ||
                pendingRemoval || !SteamUser.BLoggedOn() || RejectBlockedOffer(invited.m_SteamID,inviter.m_SteamID,now))
            {KeepCurrentRide("unavailable");return;}
            if(!inviteCheck.ResolveInvitation(now,offeredWorld,online,InvitedListing,RefreshInvitation,out var problem))return;
            if(online && (directory==null || directory.Owner!=roomOwner || !directory.Contains(directory.Self) ||
                !CanLead(roomOwner)))
            {
                DismissInvitation();
                checkOwnerAt=0;
                return;
            }
            CSteamID target=invited;
            if(problem!=null){KeepCurrentRide(problem);return;}
            bool? accepted=offeredWorld;
            ulong sender=inviter.m_SteamID;
            DismissInvitation();
            Join(target,accepted,sender);
        }

        void ObserveSteamRoute(SteamNetConnectionStatusChangedCallback_t update)
        {
            var info=update.m_info;
            if(!InLobby || directory==null || !(NetworkServer.active || NetworkClient.active) ||
                info.m_eState!=ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected ||
                (info.m_hListenSocket!=HSteamListenSocket.Invalid)!=NetworkServer.active)return;
            ulong user=info.m_identityRemote.GetSteamID().m_SteamID;
            if(user==0 || user==directory.Self || !directory.Contains(user) ||
                !NetworkServer.active && user!=roomOwner)return;
            Debug.Log("Steam group route at connection • "+
                SteamRelayPolicy.Route(info.m_nFlags,info.m_idPOPRelay.m_SteamNetworkingPOPID));
        }

        bool RequireSteamRelay()
        {
            if(!steam)return true; // Local KCP test sessions have no Steam sockets.
            if(SteamRelayPolicy.Configure(SteamNetworkingUtils.SetConfigValue,SteamNetworkingUtils.GetConfigValue))
                return true;
            Debug.LogWarning("Steam group ride unavailable. Could not disable and verify Steam ICE.");
            return false;
        }

        bool CanStart()
        {
            if(!SampleTrip.GroupRides || !steam || attempt || HasInvitation || !steamAccount.Check())return false;
            if(SteamUser.BLoggedOn() && RequireSteamRelay())return true;
            status="unavailable";
            if(online)KeepCurrentRide(status);
            else Say(status);
            return false;
        }

        // Canceling a CallResult only unregisters the listener. Keep the listener
        // until Steam replies so a late join/create cannot strand a room.
        void Request<T>(Stage stage,SteamAPICall_t handle,System.Action<T,bool,bool> complete) where T:struct
        {
            if(handle==SteamAPICall_t.Invalid){Fail("unavailable");return;}
            int generation=room.Enter(stage,Time.unscaledTimeAsDouble);
            status="connecting";
            CallResult<T> result=null;
            result=CallResult<T>.Create((data,failed)=>
            {
                if(ReferenceEquals(activeSearch,result))activeSearch=null;
                steamCallbacks.Remove(result);
                result.Dispose();
                if(!steamAccount.Check())return;
                // Still dispatch expired results as stale. A successful
                // JoinLobby or CreateLobby may need to release membership.
                complete(data,failed,room.CanComplete(stage,generation,Time.unscaledTimeAsDouble));
            });
            steamCallbacks.Add(result);
            if(stage==Stage.Browsing)activeSearch=result;
            result.Set(handle);
        }

        void Host(bool friends)
        {
            if(online || !CanStart())return;
            StopNetwork();
            if(SampleTrip.Pair)TokyoLobby=true;
            privateRide=friends || SampleTrip.Pair;
            // Make a room discoverable only after Mirror has accepted the host.
            Request<LobbyCreated_t>(Stage.Creating,
                SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePrivate,SteamLobbyPolicy.Capacity),Created);
        }

        void Created(LobbyCreated_t result,bool failed,bool current)
        {
            CSteamID id=new(result.m_ulSteamIDLobby);
            bool ok=!failed && result.m_eResult==EResult.k_EResultOK && id.IsValid() && id.IsLobby();
            if(!current){if(ok && id!=lobby)SteamMatchmaking.LeaveLobby(id);return;}
            if(!ok){Fail("unavailable");return;}
            lobby=id;
            directory=new SteamRideDirectory(id);
            if(!SteamMatchmaking.SetLobbyJoinable(lobby,false)){Fail("unavailable");return;}
            ConnectToOwner();
        }

        bool PublishLobby()
        {
            if(!RideScope.Current.CanJoin(TokyoLobby))return false;
            // Retain invitation-only access even when a guest takes over.
            if(SampleTrip.Pair && (!SteamMatchmaking.SetLobbyType(lobby,ELobbyType.k_ELobbyTypePrivate) ||
                SteamMatchmaking.GetLobbyMemberLimit(lobby)!=SteamLobbyPolicy.Capacity))return false;
            bool ok=SteamMatchmaking.SetLobbyData(lobby,"line",SteamLobbyPolicy.Tag)
                && SteamMatchmaking.SetLobbyData(lobby,"build",BuildTag)
                && SteamMatchmaking.SetLobbyData(lobby,"mode",SteamLobbyPolicy.Mode(TokyoLobby));
            publicCount.Begin(joinedOnce,privateRide,joinedOnce?
                SteamMatchmaking.GetLobbyData(lobby,SteamPublicCount.Key):null);
            // Try before opening search. A missed tally can be retried
            // without closing the room or interrupting a host handoff.
            if(ok && publicCount.Active)RefreshPublicCount();
            if(ok && !joinedOnce && !privateRide && !SampleTrip.Active)
                ok=SteamMatchmaking.SetLobbyType(lobby,ELobbyType.k_ELobbyTypePublic);
            return ok && SteamMatchmaking.SetLobbyJoinable(lobby,true);
        }

        void RefreshPublicCount()=>publicCount.Update(SteamMatchmaking.GetNumLobbyMembers(lobby),
            value=>SteamMatchmaking.SetLobbyData(lobby,SteamPublicCount.Key,value));

        bool Compatible(CSteamID id,out bool tokyo)=>SteamLobbyPolicy.Compatible(
            SteamMatchmaking.GetLobbyData(id,"line"),SteamMatchmaking.GetLobbyData(id,"build"),BuildTag,
            SteamMatchmaking.GetLobbyData(id,"mode"),SteamMatchmaking.GetLobbyMemberLimit(id),
            SteamMatchmaking.GetNumLobbyMembers(id),out tokyo);

        void Browse()
        {
            if(SampleTrip.Active || online || !CanStart())return;
            StopNetwork();
            void Match(string key,string value)=>SteamMatchmaking.AddRequestLobbyListStringFilter(key,value,
                ELobbyComparison.k_ELobbyComparisonEqual);
            Match("line",SteamLobbyPolicy.Tag);
            Match("build",BuildTag);
            Match("mode",SteamLobbyPolicy.Mode(TokyoLobby));
            SteamMatchmaking.AddRequestLobbyListFilterSlotsAvailable(1);
            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
            SteamMatchmaking.AddRequestLobbyListResultCountFilter(12);
            Request<LobbyMatchList_t>(Stage.Browsing,SteamMatchmaking.RequestLobbyList(),Listed);
        }

        void Listed(LobbyMatchList_t result,bool failed,bool current)
        {
            if(!current)return;
            if(failed){Fail("unavailable");return;}
            room.Enter(Stage.Idle,Time.unscaledTimeAsDouble);
            for(int i=0;i<result.m_nLobbiesMatching && matches.Count<4;i++)
            {
                CSteamID id=SteamMatchmaking.GetLobbyByIndex(i);
                if(id.IsValid() && id.IsLobby() && SteamInviteCheck.ListingProblem(TokyoLobby,PublicListing(id.m_SteamID))==null)
                    matches.Add(id);
            }
            status=matches.Count>0?null:"empty";
        }

        void Join(CSteamID id,bool? accepted=null,ulong sender=0)
        {
            if(!CanStart() || !id.IsValid() || !id.IsLobby() || lobby==id || (!accepted.HasValue && !matches.Contains(id)))return;
            if(accepted.HasValue)BeginJoin(id,accepted,sender);
            else RefreshListing(id);
        }

        int PreviewCount(CSteamID id,bool publicSearch)
        {
            int count=SteamMatchmaking.GetNumLobbyMembers(id);
            // An existing group must not be abandoned on the strength of
            // a host-supplied number. Invitations always use Steam's count.
            string hint=publicSearch && count==0?SteamMatchmaking.GetLobbyData(id,SteamPublicCount.Key):null;
            return SteamPublicCount.Read(publicSearch,count,hint);
        }

        (bool? world,int limit,int count) Listing(CSteamID id,bool publicSearch)=>
            (InvitationWorld(id),SteamMatchmaking.GetLobbyMemberLimit(id),PreviewCount(id,publicSearch));

        (bool? world,int limit,int count) PublicListing(ulong target)=>Listing(new CSteamID(target),true);

        void RefreshListing(CSteamID target)
        {
            if(SampleTrip.Active || online || InLobby || Page!=Page.Together)return;
            StopNetwork();
            double now=Time.unscaledTimeAsDouble;
            room.Enter(Stage.CheckingListing,now);
            status="connecting";
            // joining stays empty until a real JoinLobby request. A late
            // membership from a cancelled earlier attempt must still be left.
            listingCheck.Begin(target.m_SteamID,now);
            if(!SteamMatchmaking.RequestLobbyData(target))Fail("unavailable");
        }

        void CheckListing(double now)
        {
            if(room.State!=Stage.CheckingListing){listingCheck.Clear();return;}
            if(Page!=Page.Together || !SteamUser.BLoggedOn()){Fail("unavailable");return;}
            var target=new CSteamID(listingCheck.Target);
            if(!listingCheck.ResolveListing(now,TokyoLobby,PublicListing,out var problem))return;
            if(problem!=null)
            {
                // Keep the ordinary retry card without entering a full lobby.
                if(problem=="roomFull")joining=target;
                Fail(problem);
                return;
            }
            BeginJoin(target,null);
        }

        void BeginJoin(CSteamID id,bool? accepted,ulong sender=0)
        {
            // Only an explicitly accepted Tokyo invitation can enter a pair
            // lobby, including when retrying after a full-room notice.
            if(!RideScope.Current.CanJoin(accepted))return;
            StopNetwork();
            joining=id;
            invitedBy=accepted.HasValue?sender:null;
            invitedWorld=accepted;
            Request<LobbyEnter_t>(Stage.Joining,SteamMatchmaking.JoinLobby(id),Joined);
        }

        void Joined(LobbyEnter_t result,bool failed,bool current)
        {
            CSteamID id=new(result.m_ulSteamIDLobby);
            bool ok=!failed && result.m_EChatRoomEnterResponse==(uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess;
            if(!current || !ok || id!=joining)
            {
                if(ok && room.ShouldLeaveLateJoin(id.m_SteamID,RoomId,joining.m_SteamID))
                    SteamMatchmaking.LeaveLobby(id);
                if(current)Fail(RejectBlockedAdmission()?"unavailable":SteamLobbyPolicy.JoinFailure(result.m_EChatRoomEnterResponse,
                    failed || id!=CSteamID.Nil && id!=joining));
                return;
            }
            lobby=id;
            directory=new SteamRideDirectory(id);
            joining=CSteamID.Nil;
            if(RejectBlockedAdmission()){Fail("unavailable");return;}
            if(!Compatible(id,out bool tokyo) || tokyo!=(invitedWorld??TokyoLobby))
            {Fail("incompatible");return;}
            TokyoLobby=tokyo;
            // LobbyEnter confirms membership, not a listening game server.
            // TickNetwork resolves this after all Steam callbacks in the batch.
            if(!room.AwaitFirstOwner(directory,Time.unscaledTimeAsDouble))Fail("unavailable");
        }

        // Queue the refusal so StopClient runs outside Mirror's receive callback.
        internal void RoomAtCapacity()
        {
            if(!leaving && !pendingRemoval && room.CanAdmit(Time.unscaledTimeAsDouble))fullNotice=true;
        }

        void Fail(string reason)
        {
            bool solo=joinedOnce;
            bool full=!solo && reason=="roomFull";
            ulong target=InLobby?RoomId:joining.m_SteamID;
            ulong? sender=invitedBy;
            // An invite can target a different world from the current solo trip.
            // Use the accepted lobby when possible, or its verified invite data.
            bool? world=full && sender.HasValue && !InLobby?invitedWorld:TokyoLobby;
            StopNetwork();
            if(Page is Page.Chat or Page.Signals)Show(Page.Ride);
            if(full)
            {
                if(Page!=Page.Together)Show(Page.Together);
                if(world.HasValue)TokyoLobby=world.Value;
                invitedWorld=world;
                retryRide.Offer(target,sender.HasValue,localTest,Time.unscaledTimeAsDouble,sender??0);
            }
            status=solo?"soloAfterLoss":reason;
            if(!full)Say(status,6);
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
            if(full && localTest)Debug.Log($"Shiosai refused • {status} {Text.Current} {L(status)}");
#endif
        }

        void RetryFullRide()
        {
            if(!SampleTrip.GroupRides || Page!=Page.Together || online || attempt || HasInvitation || status!="roomFull"
                || !retryRide.Available(Time.unscaledTimeAsDouble))return;
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
            if(retryRide.Local && localTest)
            {
                string address=Arg("-nsj-client");
                if(address==null)return;
                Debug.Log("Shiosai retry • guest");
                retryRide.Clear();
                JoinLocal(address);
                return;
            }
#endif
            var target=new CSteamID(retryRide.Target);
            if(!CanStart() || !target.IsValid() || !target.IsLobby())return;
            if(!retryRide.Invited){RefreshListing(target);return;}
            double now=Time.unscaledTimeAsDouble;
            if(!retryRide.TryRestoreInvitation(now,user=>RejectBlockedOffer(target.m_SteamID,user,now),out ulong sender))
            {KeepCurrentRide("unavailable");return;}
            inviter=new CSteamID(sender);
            invited=target;
            offeredWorld=invitedWorld;
            invitationUntil=Time.unscaledTimeAsDouble+12;
            AnswerInvite(true);
        }

        void ResumeSolo()
        {
            CancelConnection();
            if(Playing)Show(Page.Ride);
            else if(SampleTrip.Active)StartTicket(SampleTrip.Ticket);
            else if(TokyoLobby)Visit(selected.Code,selected.Stops[start].Name,sign);
            else Begin();
        }

        // Steam may deliver a socket after a removal in the same callback
        // batch, while the cached roster still lists both passengers. Only
        // the host's own connection may bootstrap the room before Welcome.
        bool CanAdmitToDirectory(bool self)=>
            !pendingRemoval && !leaving && !SteamAccountLost &&
            (self ? room.State==Stage.Connecting : online && room.State==Stage.Online) &&
            directory!=null && roomOwner!=0 && directory.Self==roomOwner;

        internal bool WaitForMembership(NetworkConnectionToClient client)=>
            steam && NetworkServer.active && CanAdmitToDirectory(false) &&
            net.Arrivals.Begin(client,directory,RoomId,Excluded,IsIgnored,Time.unscaledTimeAsDouble);

        public Introduction Identity(NetworkConnectionToClient c)
        {
            int id=c.connectionId;
            if(localTest && directory==null)
                return new Introduction{id=id,user=(ulong)(uint)id+1};
            if(!CanAdmitToDirectory(id==0) || directory.Owner!=roomOwner || !directory.Contains(roomOwner))return default;
            ulong user=id==0?directory.Self:directory.Identify(c.address);
            if(user==0 || id!=0 && (user==directory.Self || !directory.Contains(user) || IsIgnored(user)))return default;
            // Admit sends this record to the entire room, including later
            // arrivals. Meet resolves the display name with the recipient's
            // own Steam relationship and filter. Only local KCP adds labels.
            return new Introduction{id=id,user=user};
        }

        bool PublishHost(bool listening)
        {
            if(!listening)
            {
                // Mirror can complete local Welcome after Steam failed to
                // open its listener. An elected passenger still has the
                // normal recovery budget. TickNetwork stops the local host
                // outside this callback before the next election check.
                if(steam && joinedOnce && InLobby && CanAdmitToDirectory(true) && directory.Contains(roomOwner))
                {
                    directory.SetReady(false);
                    BeginRecovery();
                }
                else pendingRemoval=true;
                return false;
            }
            if(steam && !PublishLobby()){pendingRemoval=true;return false;}
            directory?.SetReady(true);
            return true;
        }

        public void Connected()
        {
            if(leaving || pendingRemoval || room.State!=Stage.Connecting)return;
            if(NetworkServer.active && !PublishHost(net.transport.ServerActive()))return;
            bool recovered=joinedOnce;
            invitedBy=null;
            online=joinedOnce=true;
            room.Enter(Stage.Online,Time.unscaledTimeAsDouble);
            status=null;
            if(notice=="connecting")noticeUntil=0;
            checkOwnerAt=0;
            Rider.Occupied=SeatBusy;
            SendConsent();
            if(!recovered || Page==Page.Together)Show(!recovered && steam && SampleTrip.Pair?Page.Together:Page.Ride);
            if(recovered)Say(NetworkServer.active?"nowHosting":"rejoined");
            Debug.Log("Shiosai joined • "+(NetworkServer.active?"host":"guest"));
        }

        public void RemovedByHost()=>pendingRemoval=true;

        void RestoreListener(bool listening)
        {
            // GiveHost withdraws our advertisement. If the successor leaves
            // and Steam re-elects us before the next poll, the original host
            // socket never restarts, so no new Welcome will publish it.
            if(!listening || !steam || !InLobby || steamAccount?.Check()!=true ||
                !CanAdmitToDirectory(false) || directory.Owner!=roomOwner ||
                !directory.Contains(roomOwner) || directory.Ready(roomOwner))return;
            directory.SetReady(true);
        }

        void WithdrawListener()
        {
            // Readiness belongs to the Steam member, not to the election.
            // The lobby may already have a different owner. Clear our own
            // old advertisement before another election can pick us again.
            if(steam && InLobby && steamAccount?.Check()==true &&
                CanAdmitToDirectory(false) && directory.Contains(roomOwner))
                directory.SetReady(false);
        }

        public void Disconnected()
        {
            if(leaving || fullNotice || (room.State!=Stage.Online && room.State!=Stage.Connecting))return;
            WithdrawListener();
            BeginRecovery();
        }

        void LobbyChanged(LobbyChatUpdate_t update)
        {
            if(!InLobby || update.m_ulSteamIDLobby!=lobby.m_SteamID)return;
            if((update.m_rgfChatMemberStateChange & (uint)EChatMemberStateChange.k_EChatMemberStateChangeEntered)!=0)
                checkOwnerAt=0;
            const EChatMemberStateChange gone=EChatMemberStateChange.k_EChatMemberStateChangeLeft |
                EChatMemberStateChange.k_EChatMemberStateChangeDisconnected |
                EChatMemberStateChange.k_EChatMemberStateChangeKicked |
                EChatMemberStateChange.k_EChatMemberStateChangeBanned;
            if((update.m_rgfChatMemberStateChange & (uint)gone)==0)return;
            if(update.m_ulSteamIDUserChanged==SteamUser.GetSteamID().m_SteamID)pendingRemoval=true;
            checkOwnerAt=0;
        }

        void CheckMembership(double now)
        {
            checkOwnerAt=now+1;
            switch(room.AssessMembership(directory,roomOwner,steam,DeniedOwner))
            {
                case SteamLobbyFlow.Membership.Lost:Fail("lost");return;
                case SteamLobbyFlow.Membership.Retry:RetryConnection();return;
            }
            if(!online)return;
            if(steam)
            {
                departedPeers.Clear();
                foreach(var peer in peers.Values)
                    if(!directory.Contains(peer.Info.user))departedPeers.Add(peer.Info.id);
                foreach(int id in departedPeers)SuspendPeer(id);
                for(int i=0;i<SteamLobbyPolicy.Capacity && introductions.Take(directory,now,out var pending);i++)
                    if(pending.user!=0)Meet(pending);
            }
            foreach(var peer in peers.Values)
                if(!peer.Blocked && SteamIgnored(peer.Info.user))ApplyFilter(peer,peer.Muted,true);
            if(!NetworkServer.active)return;
            if(steam)RestoreListener(net.transport.ServerActive());
            revoked.Clear();
            arrivals.Clear();
            foreach(var client in NetworkServer.connections.Values)
            {
                if(client.connectionId==0)continue;
                if(steam && net.Arrivals.Pending(client))
                {
                    var result=net.Arrivals.Poll(client,directory,RoomId,Excluded,IsIgnored,now);
                    if(result==SteamArrivalQueue.Result.Verify)arrivals.Add(client);
                    else if(result==SteamArrivalQueue.Result.Refuse)revoked.Add(client);
                    continue;
                }
                var user=directory.Identify(client.address);
                if(user==0 || !directory.Contains(user) || IsIgnored(user))revoked.Add(client);
            }
            foreach(var client in revoked)client.Disconnect();
            // Disconnects and admission can change Mirror's live collection.
            foreach(var client in arrivals)net.RetryAdmission(client);
            arrivals.Clear();
            if(steam)
            {
                net.RefreshSteamRoster(directory,now);
                // Missed writes are retried on the next membership poll.
                if(Hosting && publicCount.Active)RefreshPublicCount();
            }
        }

        // Do not attach the in-memory journey to a different account or let
        // it browse the previous user's journal while waiting to restart.
        bool SteamAccountExit()
        {
            if(steam && !steamAccount.Check())LockSteamAccount();
            if(!SteamAccountLost)return false;
            var pad=Gamepad.current;
            if(Time.frameCount!=accountLostFrame && (Press(Key.Escape) || Press(Key.Enter) ||
                pad?.buttonEast.wasPressedThisFrame==true || pad?.buttonSouth.wasPressedThisFrame==true))
                Application.Quit();
            return true;
        }

        void LockSteamAccount()
        {
            accountLostFrame=Time.frameCount;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            overlayActive=true;
            if(!Silent)foreach(var source in GetComponentsInChildren<AudioSource>(true))source.Stop();
            Debug.LogWarning("Steam profile unavailable or changed. Restart required.");
            EndNetwork();
        }

        bool SteamAccountNotice()
        {
            if(steam && !steamAccount.Check())LockSteamAccount();
            if(!SteamAccountLost)return false;
            float x=width*.5f-280,y=height*.5f-152;
            Box(0,0,width,height,Charcoal);
            Box(x,y,560,304,Navy,1,10);
            Center("Steam",x+34,y+24,492,47,27,Brass);
            Explanation(L("steamAccountChanged"),x+34,y+76,492,104,Paper);
            Rect quit=R(x+64,y+209,432,58);
            Box(x+64,y+209,432,58,quit.Contains(Event.current.mousePosition)?Paper:Mint,1,9);
            Center(L("quit"),x+64,y+209,432,58,21,Navy);
            if(GUI.Button(quit,GUIContent.none,GUIStyle.none) && Time.frameCount!=accountLostFrame)
                Application.Quit();
            return true;
        }

        partial void TickNetwork()
        {
            if(steam && !steamAccount.Dispatch(runSteamCallbacks)){LockSteamAccount();return;}
            double now=Time.unscaledTimeAsDouble;
            progress?.Tick(Rider,journal,now);
            if(!SampleTrip.GroupRides)return;
            // A changed relationship or late overlay sender can invalidate an
            // offer without another click. Never affect an admitted group.
            if(RejectBlockedAdmission()){Fail("unavailable");return;}
            if(fullNotice){Fail("roomFull");return;}
            if(pendingRemoval){Fail("lost");return;}
            if((status=="roomFull" || retryRide.Target!=0) && (!retryRide.Available(now) ||
                RejectBlockedOffer(retryRide.Target,retryRide.Sender,now)))
            {
                retryRide.Clear();
                if(status=="roomFull")status="unavailable";
            }
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
            if(localTest && retryFile!=null && retryRide.Local && !HasInvitation && now>=retryCheck)
            {
                retryCheck=now+.25;
                if(File.Exists(retryFile))
                {
                    retryFile=null;
                    RetryFullRide();
                }
            }
#endif
            if(directory!=null && (online || room.State==Stage.Connecting) && now>=checkOwnerAt)CheckMembership(now);
            if(steam && refreshSteamText)RefreshSteamText(SteamFriends.GetFriendPersonaName,Filter);
            if(listingCheck.Pending)CheckListing(now);
            RetireInvitation(now);
            if(invitePreview.Pending)CheckPreview(now);
            if(inviteCheck.Pending)CheckInvitation(now);
            if(room.State==Stage.Recovering && NetworkServer.active)StopTransport();
            if(room.Due(now))
            {
                if(room.State is Stage.Recovering or Stage.WaitingOwner)ConnectToOwner();
                else if(room.State==Stage.Connecting && joinedOnce)RetryConnection();
                else Fail("timeout");
            }
            if(!online || !NetworkClient.isConnected)
            {
                if(recording || drain)TickVoice();
                return;
            }
            net.Broadcast();
            SendPose();
            TickVoice();
        }

        void CancelConnection()
        {
            retryRide.Clear();
            invitePreview.Clear();
            if(HasInvitation)AnswerInvite(false);
            if(attempt)StopNetwork();
            matches.Clear();
            status=null;
        }

        void StopTransport()
        {
            // A roster change can initiate recovery without a disconnect
            // callback. StopHost callbacks below are suppressed by leaving.
            WithdrawListener();
            leaving=true;
            if(net)
            {
                if(NetworkServer.active)net.StopHost();
                else if(NetworkClient.active)net.StopClient();
            }
            online=false;
            leaving=false;
        }

        partial void StopNetwork()
        {
            // Steam supersedes an outstanding list query when the next begins.
            // A search cannot create a membership, so it needs no late callback.
            if(activeSearch!=null)
            {
                steamCallbacks.Remove(activeSearch);
                activeSearch.Dispose();
                activeSearch=null;
            }
            bool hasTransport=room.State is Stage.Online or Stage.Connecting or Stage.Recovering;
            if(Hosting && directory!=null && directory.Owner==directory.Self)
            {
                if(steam && InLobby)SteamMatchmaking.SetLobbyJoinable(lobby,false);
                if(!pendingRemoval)PassRoom();
            }
            room.Enter(Stage.Idle,Time.unscaledTimeAsDouble);
            refreshSteamText=discardSteamChat=false;
            status=null;
            joinedOnce=pendingRemoval=fullNotice=false;
            invitedBy=null;
            invitedWorld=null;
            retryRide.Clear();
            matches.Clear();
            listingCheck.Clear();
            DismissInvitation();
            joining=CSteamID.Nil;
            if(hasTransport)
            {
                StopTransport();
                ClearPeers();
                if(Trip?.Shared==true)Trip.LeaveGroup();
            }
            voiceEnabled=false;
            Excluded.Clear();
            mutedInGroup.Clear();
            localLabels.Reset();
            localLabel=null;
            directory=null;
            ulong extra=room.ReleaseLateJoin(RoomId);
            if(steam && !SteamAccountLost && extra!=0)SteamMatchmaking.LeaveLobby(new CSteamID(extra));
            if(steam && !SteamAccountLost && InLobby)SteamMatchmaking.LeaveLobby(lobby);
            lobby=CSteamID.Nil;roomOwner=0;
        }

        partial void EndNetwork()
        {
            if(steam && steamAccount?.Check()!=true)
            {
                // No host transfer, lobby writes or final cloud sync under
                // the replacement account. Close just the existing sockets.
                directory=null;
                if(net && net.transport)net.transport.CancelInvoke();
                try {InterruptVoice();}
                catch(InvalidOperationException){ /* Steam client already gone. */ }
                recording=drain=false;
            }
            else progress?.Tick(Rider,journal,Time.unscaledTimeAsDouble,true);
            progress=null;
            StopNetwork();
            if(!steam)return;
            foreach(var callback in steamCallbacks)callback.Dispose();
            steamCallbacks.Clear();
            SteamAPI.Shutdown();
            steamLog?.Dispose();
            steam=false;
        }

        public Schedule ScheduleNow()=>new(){
            time=Clock,weather=(byte)Weather,hour=(byte)Hour,season=(byte)Season,
            railEpoch=railEpoch,version=RideScope.Current.Protocol
        };

        public void Sync(Schedule schedule)
        {
            if(NetworkServer.active || schedule.version!=RideScope.Current.Protocol ||
               !SteamLobbyPolicy.ValidClock(schedule.time,schedule.railEpoch,schedule.weather,schedule.hour,schedule.season))return;
            double latency=double.IsFinite(NetworkTime.rtt)?Math.Clamp(NetworkTime.rtt*.5,0,.35):0;
            double error=schedule.time+latency-Clock;
            Clock+=!online || Math.Abs(error)>.4?error:error*.2;
            Weather=schedule.weather;Hour=schedule.hour;Season=schedule.season;
            railEpoch=schedule.railEpoch;
        }
    }
}
