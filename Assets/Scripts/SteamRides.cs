using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Mirror;
using Mirror.FizzySteam;
using Steamworks;
using UnityEngine;
using Stage=Shiosai.SteamLobbyFlow.Stage;

namespace Shiosai
{
    public sealed partial class Journey
    {
        const string CloudFile="shiosai-passport-v1.bin";
        readonly SteamLobbyFlow room=new();
        readonly List<CSteamID> matches=new();
        readonly List<IDisposable> steamCallbacks=new();
        readonly List<NetworkConnectionToClient> revoked=new();
        IDisposable activeSearch;
        bool steam,localTest,leaving,TokyoLobby,privateRide,joinedOnce;
        bool pendingRemoval,invitedJoin;
        CSteamID lobby,roomOwner,joining,invited,inviter;
        RideSession net;
        SteamLobbyLog steamLog;
        string status;
        double invitationUntil,checkOwnerAt;
        string[] arguments;
        bool attempt=>room.Pending;
        public bool Online=>online;
        public bool RecoveringSession=>joinedOnce;
        string profilePrefix="";
        string Profile(string key)=>profilePrefix+key;
        public int PeerCount=>peers.Count;
        bool InLobby=>lobby!=CSteamID.Nil;
        bool HasInvitation=>invited!=CSteamID.Nil;
        string BuildTag=>SteamLobbyPolicy.Build(Application.version,RailClock.Protocol);
        bool Cloud=>steam && SteamUtils.GetAppID().m_AppId!=480 && SteamRemoteStorage.IsCloudEnabledForAccount()
                                && SteamRemoteStorage.IsCloudEnabledForApp();

        string Arg(string flag)
        {
            int index=Array.IndexOf(arguments,flag);
            return index<0 || index+1>=arguments.Length?null:arguments[index+1];
        }

        partial void InitNetwork()
        {
            arguments=Environment.GetCommandLineArgs();
#if NSJ_OTEMACHI_DEMO
            profilePrefix="OtemachiDemo";
            localTest=false;
            return;
#else
#if NSJ_STEAM_RELEASE
            localTest=false;
#else
            localTest=Array.IndexOf(arguments,"-nsj-host")>=0 || Arg("-nsj-client")!=null;
#endif
            if(localTest||Array.IndexOf(arguments,"-nsj-offline")>=0)return;
            try
            {
                steam=SteamAPI.IsSteamRunning() && SteamAPI.Init();
                if(!steam)return;
#if NSJ_STEAM_RELEASE
                string path=Path.Combine(Application.streamingAssetsPath,"nsj-steam.txt");
                if(!SteamLobbyPolicy.ReleaseAppMatches(File.ReadAllBytes(path),SteamUtils.GetAppID().m_AppId))
                {
                    SteamAPI.Shutdown();
                    steam=false;
                    Debug.LogWarning("Steam application mismatch. Continuing offline.");
                    return;
                }
#endif
            }
            catch(Exception e) when (e is DllNotFoundException || e is BadImageFormatException ||
                e is EntryPointNotFoundException || e is TypeInitializationException ||
                e is IOException || e is UnauthorizedAccessException)
            {
                if(steam)SteamAPI.Shutdown();
                steam=false;
                Debug.LogWarning("Steam unavailable. Continuing offline.");
                return;
            }
            profilePrefix="Steam."+SteamUser.GetSteamID().m_SteamID.ToString(CultureInfo.InvariantCulture)+".";
            LoadSafety();
            steamCallbacks.Add(Steamworks.Callback<GameOverlayActivated_t>.Create(
                m=>overlayActive=m.m_bActive!=0));
            steamLog=new SteamLobbyLog();
            steamLanguage=SteamApps.GetCurrentGameLanguage();
            steamCallbacks.Add(Steamworks.Callback<GameLobbyJoinRequested_t>.Create(
                m=>OfferInvitation(m.m_steamIDLobby,m.m_steamIDFriend)));
            steamCallbacks.Add(Steamworks.Callback<LobbyKicked_t>.Create(
                m=>{if(InLobby && m.m_ulSteamIDLobby==lobby.m_SteamID)pendingRemoval=true;}));
            steamCallbacks.Add(Steamworks.Callback<LobbyChatUpdate_t>.Create(LobbyChanged));
            if(Cloud && SteamRemoteStorage.GetFileSize(CloudFile)==8)
            {
                byte[] data=new byte[8];
                if(SteamRemoteStorage.FileRead(CloudFile,data,8)==8)
                {
                    PlayerPrefs.SetInt(Profile("Stamps"),(PlayerPrefs.GetInt(Profile("Stamps"))|BitConverter.ToInt32(data,0))&7);
                    PlayerPrefs.SetInt(Profile("Journeys"),Math.Max(PlayerPrefs.GetInt(Profile("Journeys")),BitConverter.ToInt32(data,4)));
                }
            }
#endif
        }

        partial void SaveCloud()
        {
            if(!Cloud) return;
            var data=new byte[8];
            BitConverter.GetBytes(Rider.Stamps).CopyTo(data,0);
            BitConverter.GetBytes(Rider.Journeys).CopyTo(data,4);
            if(!SteamRemoteStorage.FileWrite(CloudFile,data,8)) Debug.LogWarning("Passport saved locally. Steam Cloud write failed.");
        }

        partial void PrepareTokyoRide(bool hosting);

        void PrepareRide(bool hosting)
        {
            if(TokyoLobby)PrepareTokyoRide(hosting);
            else if(InTokyo || !Playing)Begin();
        }

        partial void StartNetwork()
        {
            if(!steam && !localTest)return;
            var go=Geometry.Root("Next Station • session",transform).gameObject;
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
            if(localTest)
            {
                var kcp=go.AddComponent<kcp2k.KcpTransport>();
                kcp.Port=27831;
                kcp.MaximizeSocketBuffers=false;
            }
            else
#endif
            {
                var fizzy=go.AddComponent<FizzySteamworks>();
                fizzy.UseNextGenSteamNetworking=true;
                fizzy.AllowSteamRelay=true;
            }
            net=go.AddComponent<RideSession>();
            net.Game=this;
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
            if(localTest)
            {
                TokyoLobby=Array.IndexOf(arguments,"-nsj-tokyo")>=0;
                string address=Arg("-nsj-client");
                PrepareRide(address==null);
                room.Enter(Stage.Connecting,Time.unscaledTimeAsDouble);
                if(address==null)net.StartHost();
                else {net.networkAddress=address;net.StartClient();}
                return;
            }
#endif
            if(ulong.TryParse(Arg("+connect_lobby"),NumberStyles.None,CultureInfo.InvariantCulture,out ulong id))
                OfferInvitation(new CSteamID(id),CSteamID.Nil);
        }

        string RideModeLabel(bool tokyo)=>tokyo?"Tokyo 1980":L("route");
        string LobbyDescription(CSteamID id)
        {
            bool tokyo=SteamMatchmaking.GetLobbyData(id,"mode")==SteamLobbyPolicy.Mode(true);
            int count=SteamMatchmaking.GetNumLobbyMembers(id);
            // Give rooms a short identifier without publishing personas or account IDs.
            string code=(id.m_SteamID&0xffff).ToString("X4",CultureInfo.InvariantCulture);
            return RideModeLabel(tokyo)+"    "+code+"    "+count+"/"+SteamLobbyPolicy.Capacity;
        }

        string InvitationDescription
        {
            get
            {
                if(!HasInvitation)return "";
                string who=inviter==CSteamID.Nil?"Steam":
                    PassengerName(Filter(SteamFriends.GetFriendPersonaName(inviter),inviter.m_SteamID,true));
                return SteamMatchmaking.GetLobbyData(invited,"line")==SteamLobbyPolicy.Tag?
                    who+"    "+LobbyDescription(invited):who;
            }
        }

        static string PassengerName(string raw)
        {
            string name=RideSession.Clean(raw??"");
            if(string.IsNullOrWhiteSpace(name))return "Passenger";
            return name.Length>24?name.Substring(0,24):name;
        }

        bool SteamIgnored(ulong raw)
        {
            if(!steam || raw==0)return false;
            var relation=SteamFriends.GetFriendRelationship(new CSteamID(raw));
            return relation is EFriendRelationship.k_EFriendRelationshipBlocked or
                EFriendRelationship.k_EFriendRelationshipIgnored or EFriendRelationship.k_EFriendRelationshipIgnoredFriend;
        }

        bool IsIgnored(ulong raw)=>steam && raw!=0 && (SteamIgnored(raw) || blockedUsers.Contains(raw));

        void OfferInvitation(CSteamID target,CSteamID friend)
        {
            if(!steam || attempt || HasInvitation || !target.IsValid() || !target.IsLobby() || target==lobby || IsIgnored(friend.m_SteamID))return;
            invited=target;
            inviter=friend;
            invitationUntil=Time.unscaledTimeAsDouble+90;
            SteamMatchmaking.RequestLobbyData(target);
            Show(Page.Together);
        }

        void AnswerInvite(bool accept)
        {
            CSteamID target=invited;
            bool allowed=HasInvitation && Time.unscaledTimeAsDouble<invitationUntil && !IsIgnored(inviter.m_SteamID);
            invited=inviter=CSteamID.Nil;
            if(!accept || !allowed)return;
            string tag=SteamMatchmaking.GetLobbyData(target,"line");
            if(!string.IsNullOrEmpty(tag) && (tag!=SteamLobbyPolicy.Tag || SteamMatchmaking.GetLobbyData(target,"build")!=BuildTag))
            {
                status="incompatible";
                Say(status);
                return;
            }
            Join(target,true);
        }

        bool CanStart()
        {
            if(!steam || attempt || HasInvitation)return false;
            if(SteamUser.BLoggedOn())return true;
            status="unavailable";
            Say(status);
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
                complete(data,failed,room.Current(stage,generation));
            });
            steamCallbacks.Add(result);
            if(stage==Stage.Browsing)activeSearch=result;
            result.Set(handle);
        }

        void Host(bool friends)
        {
            if(online || !CanStart())return;
            StopNetwork();
            privateRide=friends;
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
            if(!SteamMatchmaking.SetLobbyJoinable(lobby,false)){Fail("unavailable");return;}
            ConnectToOwner();
        }

        bool PublishLobby()
        {
            bool ok=SteamMatchmaking.SetLobbyData(lobby,"line",SteamLobbyPolicy.Tag)
                && SteamMatchmaking.SetLobbyData(lobby,"build",BuildTag)
                && SteamMatchmaking.SetLobbyData(lobby,"mode",SteamLobbyPolicy.Mode(TokyoLobby));
            if(ok && !joinedOnce && !privateRide)
                ok=SteamMatchmaking.SetLobbyType(lobby,ELobbyType.k_ELobbyTypePublic);
            return ok && SteamMatchmaking.SetLobbyJoinable(lobby,true);
        }

        bool Compatible(CSteamID id,out bool tokyo)=>SteamLobbyPolicy.Compatible(
            SteamMatchmaking.GetLobbyData(id,"line"),SteamMatchmaking.GetLobbyData(id,"build"),BuildTag,
            SteamMatchmaking.GetLobbyData(id,"mode"),SteamMatchmaking.GetLobbyMemberLimit(id),
            SteamMatchmaking.GetNumLobbyMembers(id),out tokyo);

        void Browse()
        {
            if(online || !CanStart())return;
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
                if(id.IsValid() && id.IsLobby() && SteamMatchmaking.GetLobbyData(id,"mode")==SteamLobbyPolicy.Mode(TokyoLobby))
                    matches.Add(id);
            }
            status=matches.Count>0?null:"empty";
        }

        void Join(CSteamID id,bool fromInvite=false)
        {
            if(!CanStart() || !id.IsValid() || !id.IsLobby() || lobby==id || (!fromInvite && !matches.Contains(id)))return;
            StopNetwork();
            joining=id;
            invitedJoin=fromInvite;
            Request<LobbyEnter_t>(Stage.Joining,SteamMatchmaking.JoinLobby(id),Joined);
        }

        void Joined(LobbyEnter_t result,bool failed,bool current)
        {
            CSteamID id=new(result.m_ulSteamIDLobby);
            bool ok=!failed && result.m_EChatRoomEnterResponse==(uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess;
            if(!current || !ok || id!=joining)
            {
                if(ok && id!=lobby && id!=joining)SteamMatchmaking.LeaveLobby(id);
                if(current)Fail("unavailable");
                return;
            }
            lobby=id;
            joining=CSteamID.Nil;
            if(!Compatible(id,out bool tokyo) || (!invitedJoin && tokyo!=TokyoLobby))
            {Fail("incompatible");return;}
            TokyoLobby=tokyo;
            ConnectToOwner();
        }

        void ConnectToOwner()
        {
            if(!steam || !InLobby || online || room.State==Stage.Connecting)return;
            roomOwner=SteamMatchmaking.GetLobbyOwner(lobby);
            if(!roomOwner.IsValid() || !roomOwner.BIndividualAccount() || IsIgnored(roomOwner.m_SteamID))
            {Fail("unavailable");return;}
            bool hosting=roomOwner==SteamUser.GetSteamID();
            if(hosting && !joinedOnce && room.State!=Stage.Creating){Fail("unavailable");return;}
            if(joinedOnce && (!Compatible(lobby,out bool tokyo) || tokyo!=TokyoLobby))
            {Fail("incompatible");return;}
            bool showProgress=Page==Page.Together;
            // A guest elected owner needs to anchor the solo train's current
            // position before issuing the first timetable to reconnecting guests.
            PrepareRide(hosting);
            if(showProgress && Page!=Page.Together)Show(Page.Together);
            room.Enter(Stage.Connecting,Time.unscaledTimeAsDouble);
            status="connecting";
            if(hosting)net.StartHost();
            else
            {
                net.networkAddress=roomOwner.m_SteamID.ToString(CultureInfo.InvariantCulture);
                net.StartClient();
            }
        }

        void Fail(string reason)
        {
            bool solo=joinedOnce;
            StopNetwork();
            if(Page is Page.Chat or Page.Signals)Show(Page.Ride);
            status=solo?"soloAfterLoss":reason;
            Say(status,6);
        }

        bool Member(CSteamID user)
        {
            int count=SteamMatchmaking.GetNumLobbyMembers(lobby);
            if(count<1 || count>SteamLobbyPolicy.Capacity)return false;
            for(int i=0;i<count;i++)
                if(SteamMatchmaking.GetLobbyMemberByIndex(lobby,i)==user)return true;
            return false;
        }

        public Introduction Identity(NetworkConnectionToClient c)
        {
            int id=c.connectionId;
            if(localTest)return new Introduction{id=id,user=(ulong)(uint)id+1,name="Passenger "+(uint)id};
            if(!steam || !InLobby || SteamMatchmaking.GetLobbyOwner(lobby)!=SteamUser.GetSteamID())return default;
            var user=SteamUser.GetSteamID();
            if(id!=0)
            {
                if(!ulong.TryParse(c.address,NumberStyles.None,CultureInfo.InvariantCulture,out ulong raw))return default;
                user=new CSteamID(raw);
                if(!user.IsValid() || !user.BIndividualAccount() || user==SteamUser.GetSteamID() ||
                    IsIgnored(raw) || !Member(user))return default;
            }
            string name=PassengerName(id==0?SteamFriends.GetPersonaName():SteamFriends.GetFriendPersonaName(user));
            return new Introduction{id=id,user=user.m_SteamID,name=name};
        }

        public void Connected()
        {
            if(leaving || room.State!=Stage.Connecting)return;
            if(steam && NetworkServer.active && (!net.transport.ServerActive() || !PublishLobby())){pendingRemoval=true;return;}
            if(joinedOnce && InTokyo && Trip.Riding && !Trip.Shared)
            {
                var c=Trip.Line.Timetable;
                Trip.AnchorRun(c.Arrival(Trip.Index,Trip.Direction,RailTime-Trip.Time+c.Interval*.5));
            }
            online=joinedOnce=true;
            room.Enter(Stage.Online,Time.unscaledTimeAsDouble);
            status=null;
            if(notice=="connecting")noticeUntil=0;
            checkOwnerAt=0;
            Rider.Occupied=SeatBusy;
            SendConsent();
            Show(Page.Ride);
            Debug.Log("Shiosai joined • "+(NetworkServer.active?"host":"guest"));
        }

        public void RemovedByHost()=>pendingRemoval=true;

        public void Disconnected()
        {
            if(leaving || (room.State!=Stage.Online && room.State!=Stage.Connecting))return;
            online=false;
            ClearPeers();
            if(Page is Page.Chat or Page.Signals)Show(Page.Ride);
            if(pendingRemoval)return;
            if(InLobby && room.Recover(Time.unscaledTimeAsDouble))
            {
                status="connecting";
                Say(status);
            }
            else pendingRemoval=true;
        }

        void LobbyChanged(LobbyChatUpdate_t update)
        {
            if(!InLobby || update.m_ulSteamIDLobby!=lobby.m_SteamID)return;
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
            var owner=SteamMatchmaking.GetLobbyOwner(lobby);
            if(!owner.IsValid() || !Member(SteamUser.GetSteamID()) || IsIgnored(owner.m_SteamID))
            {Fail("lost");return;}
            if(owner!=roomOwner)
            {
                StopTransport();
                Disconnected();
                return;
            }
            foreach(var peer in peers.Values)
            {
                if(peer.Blocked || !SteamIgnored(peer.Info.user))continue;
                peer.Blocked=true;
                SendFilter(peer);
                peer.Voice?.Dispose();
                peer.Voice=null;
                lines.Clear();
            }
            if(!NetworkServer.active)return;
            revoked.Clear();
            foreach(var client in NetworkServer.connections.Values)
            {
                if(client.connectionId==0)continue;
                if(!ulong.TryParse(client.address,NumberStyles.None,CultureInfo.InvariantCulture,out ulong user)
                    || !Member(new CSteamID(user)) || IsIgnored(user))
                    revoked.Add(client);
            }
            foreach(var client in revoked)client.Disconnect();
        }

        partial void TickNetwork()
        {
            if(steam)
            {
                SteamAPI.RunCallbacks();
                if(!online && drain)TickVoice();
            }
            double now=Time.unscaledTimeAsDouble;
            if(pendingRemoval){Fail("lost");return;}
            if(HasInvitation && now>=invitationUntil)AnswerInvite(false);
            if(online && InLobby && now>=checkOwnerAt)CheckMembership(now);
            if(room.Due(now))
            {
                if(room.State==Stage.Recovering)ConnectToOwner();
                else Fail("timeout");
            }
            if(!online || !NetworkClient.isConnected)return;
            net.Broadcast();
            SendPose();
            TickVoice();
        }

        void CancelConnection()
        {
            if(HasInvitation)AnswerInvite(false);
            if(attempt)StopNetwork();
            matches.Clear();
            status=null;
        }

        void StopTransport()
        {
            leaving=true;
            if(net)
            {
                if(NetworkServer.active)net.StopHost();
                else if(NetworkClient.active)net.StopClient();
            }
            online=false;
            ClearPeers();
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
            room.Enter(Stage.Idle,Time.unscaledTimeAsDouble);
            status=null;
            joinedOnce=pendingRemoval=false;
            matches.Clear();
            invited=inviter=joining=CSteamID.Nil;
            if(steam && InLobby && SteamMatchmaking.GetLobbyOwner(lobby)==SteamUser.GetSteamID())
                SteamMatchmaking.SetLobbyJoinable(lobby,false);
            if(hasTransport)StopTransport();
            else if(!steam)voiceEnabled=false;
            if(net)net.Removed.Clear();
            if(steam && InLobby)SteamMatchmaking.LeaveLobby(lobby);
            lobby=roomOwner=CSteamID.Nil;
        }

        partial void EndNetwork()
        {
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
            railEpoch=railEpoch,version=RailClock.Protocol
        };

        public void Sync(Schedule schedule)
        {
            if(NetworkServer.active || schedule.version!=RailClock.Protocol ||
               !SteamLobbyPolicy.ValidClock(schedule.time,schedule.railEpoch,schedule.weather,schedule.hour,schedule.season))return;
            double latency=double.IsFinite(NetworkTime.rtt)?Math.Clamp(NetworkTime.rtt*.5,0,.35):0;
            double error=schedule.time+latency-Clock;
            Clock+=!online || Math.Abs(error)>.4?error:error*.2;
            Weather=schedule.weather;Hour=schedule.hour;Season=schedule.season;
            railEpoch=schedule.railEpoch;
        }
    }
}
