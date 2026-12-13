using System;
using System.Collections.Generic;
using Mirror;
using Mirror.FizzySteam;
using Steamworks;
using UnityEngine;

namespace Shiosai
{
    public sealed partial class Journey
    {
        const string Tag="shiosai-journey-v1",CloudFile="shiosai-passport-v1.bin";
        bool steam,localTest,leaving,attempt;
        CSteamID lobby;
        Steamworks.Callback<GameLobbyJoinRequested_t> invitation;
        CallResult<LobbyCreated_t> created;
        CallResult<LobbyMatchList_t> list;
        CallResult<LobbyEnter_t> joined;
        RideSession net;
        string status;
        float retryAt;
        int retries;
        string[] arguments;
        readonly List<CSteamID> matches=new();
        public bool Online=>online;
        public int PeerCount=>peers.Count;
        bool InLobby=>lobby.m_SteamID!=0;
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
            localTest=Array.IndexOf(arguments,"-nsj-host")>=0 || Arg("-nsj-client")!=null;
            if(localTest||Array.IndexOf(arguments,"-nsj-offline")>=0) return;
            try { steam=SteamAPI.IsSteamRunning() && SteamAPI.Init(); }
            catch(Exception e) when (e is DllNotFoundException || e is BadImageFormatException ||
                e is EntryPointNotFoundException || e is TypeInitializationException) { steam=false; }
            if(!steam)return;
            steamLanguage=SteamApps.GetCurrentGameLanguage();
            invitation=Steamworks.Callback<GameLobbyJoinRequested_t>.Create(m=>Join(m.m_steamIDLobby));
            created=CallResult<LobbyCreated_t>.Create(Created);
            list=CallResult<LobbyMatchList_t>.Create(Listed);
            joined=CallResult<LobbyEnter_t>.Create(Joined);
            if(Cloud && SteamRemoteStorage.GetFileSize(CloudFile)==8)
            {
                byte[] data=new byte[8];
                if(SteamRemoteStorage.FileRead(CloudFile,data,8)==8)
                {
                    PlayerPrefs.SetInt("Stamps",(PlayerPrefs.GetInt("Stamps")|BitConverter.ToInt32(data,0))&7);
                    PlayerPrefs.SetInt("Journeys",Math.Max(PlayerPrefs.GetInt("Journeys"),BitConverter.ToInt32(data,4)));
                }
            }
        }

        partial void SaveCloud()
        {
            if(!Cloud) return;
            var data=new byte[8];
            BitConverter.GetBytes(Rider.Stamps).CopyTo(data,0);
            BitConverter.GetBytes(Rider.Journeys).CopyTo(data,4);
            if(!SteamRemoteStorage.FileWrite(CloudFile,data,8)) Debug.LogWarning("Passport saved locally. Steam Cloud write failed.");
        }

        partial void StartNetwork()
        {
            if(!steam && !localTest) return;
            var go=Geometry.Root("Shiosai • session",transform).gameObject;
            if(localTest)
            {
                var kcp=go.AddComponent<kcp2k.KcpTransport>();
                kcp.Port=27831;
                kcp.MaximizeSocketBuffers=false;
            }
            else
            {
                var fizzy=go.AddComponent<FizzySteamworks>();
                fizzy.UseNextGenSteamNetworking=true;
                fizzy.AllowSteamRelay=true;
            }
            net=go.AddComponent<RideSession>();
            net.Game=this;
            if(localTest)
            {
                Begin();
                string address=Arg("-nsj-client");
                if(address==null)net.StartHost();
                else {net.networkAddress=address;net.StartClient();}
            }
            else if(ulong.TryParse(Arg("+connect_lobby"),out var id)) Join(new CSteamID(id));
        }

        void Host(bool friends)
        {
            if(!steam || attempt || online)return;
            StopNetwork();
            attempt=true;status="connecting";
            created.Set(SteamMatchmaking.CreateLobby(friends?ELobbyType.k_ELobbyTypePrivate:ELobbyType.k_ELobbyTypePublic,16));
        }

        void Created(LobbyCreated_t result,bool failed)
        {
            if(failed || result.m_eResult!=EResult.k_EResultOK){Fail();return;}
            lobby=new CSteamID(result.m_ulSteamIDLobby);
            SteamMatchmaking.SetLobbyData(lobby,"line",Tag);
            SteamMatchmaking.SetLobbyData(lobby,"host",SteamFriends.GetPersonaName());
            if(!Playing)Begin();
            net.StartHost();
        }

        void Browse()
        {
            if(!steam || attempt || online)return;
            matches.Clear();attempt=true;status="connecting";
            SteamMatchmaking.AddRequestLobbyListStringFilter("line",Tag,ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListFilterSlotsAvailable(1);
            SteamMatchmaking.AddRequestLobbyListResultCountFilter(4);
            list.Set(SteamMatchmaking.RequestLobbyList());
        }

        void Listed(LobbyMatchList_t result,bool failed)
        {
            attempt=false;
            if(failed){Fail();return;}
            for(int i=0;i<result.m_nLobbiesMatching;i++) matches.Add(SteamMatchmaking.GetLobbyByIndex(i));
            status=matches.Count>0?null:"empty";
        }

        void Join(CSteamID id)
        {
            if(!steam || lobby==id || attempt)return;
            StopNetwork();
            status="connecting";attempt=true;
            joined.Set(SteamMatchmaking.JoinLobby(id));
        }

        void Joined(LobbyEnter_t result,bool failed)
        {
            if(failed || result.m_EChatRoomEnterResponse!=(uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {Fail();return;}
            lobby=new CSteamID(result.m_ulSteamIDLobby);
            if(SteamMatchmaking.GetLobbyData(lobby,"line")!=Tag){StopNetwork(); Fail();return;}
            ConnectToOwner();
        }

        void ConnectToOwner()
        {
            var owner=SteamMatchmaking.GetLobbyOwner(lobby);
            if(owner==CSteamID.Nil){Fail();return;}
            attempt=true;status="connecting";
            if(owner==SteamUser.GetSteamID())
            {
                SteamMatchmaking.SetLobbyData(lobby,"host",SteamFriends.GetPersonaName());
                net.StartHost();
            }
            else
            {
                net.networkAddress=owner.m_SteamID.ToString();
                net.StartClient();
            }
        }

        void Fail(){attempt=false;status="lost";Say("lost");}

        public Introduction Identity(NetworkConnectionToClient c)
        {
            int id=c.connectionId;
            if(localTest) return new Introduction{id=id,user=(ulong)(uint)id+1,name="Passenger "+(uint)id};
            if(!steam || !InLobby)return default;
            var user=SteamUser.GetSteamID();
            if(id!=0)
            {
                if(!ulong.TryParse(c.address,out ulong raw))return default;
                user=new CSteamID(raw);
                bool member=false;
                for(int i=0;i<SteamMatchmaking.GetNumLobbyMembers(lobby);i++)
                    if(SteamMatchmaking.GetLobbyMemberByIndex(lobby,i)==user){member=true;break;}
                if(!member)return default;
            }
            string name=RideSession.Clean(id==0?SteamFriends.GetPersonaName():SteamFriends.GetFriendPersonaName(user));
            return new Introduction{id=id,user=user.m_SteamID,name=name.Length>24?name.Substring(0,24):name};
        }

        public void Connected()
        {
            if(!Playing)Begin();
            online=true;attempt=false;status=null;retries=0;retryAt=0;
            Rider.Occupied=SeatBusy;
            Show(Page.Ride);
            Debug.Log("Shiosai joined • "+(NetworkServer.active?"host":"guest"));
        }

        public void Disconnected()
        {
            online=false;
            ClearPeers();
            if(leaving)return;
            Fail();
            if(InLobby && retries<2)
            {
                retryAt=Time.unscaledTime+3+retries*3;
                retries++;
            }
        }

        partial void TickNetwork()
        {
            if(steam) SteamAPI.RunCallbacks();
            if(retryAt>0 && Time.unscaledTime>=retryAt && !online && !attempt && InLobby)
            {
                retryAt=0;
                ConnectToOwner();
            }
            if(!online || !NetworkClient.isConnected) return;
            net.Broadcast();
            SendPose();
            TickVoice();
        }

        partial void StopNetwork()
        {
            leaving=true;
            retryAt=0;retries=0;
            attempt=false;status=null;matches.Clear();
            created?.Cancel();list?.Cancel();joined?.Cancel();
            if(net)
            {
                if(NetworkServer.active)net.StopHost();
                else if(NetworkClient.active)net.StopClient();
                net.Removed.Clear();
            }
            ClearPeers();
            if(steam && InLobby)SteamMatchmaking.LeaveLobby(lobby);
            lobby=CSteamID.Nil;
            online=false;leaving=false;
        }

        partial void EndNetwork()
        {
            StopNetwork();
            if(!steam)return;
            invitation.Dispose();created.Dispose();list.Dispose();joined.Dispose();
            SteamAPI.Shutdown();steam=false;
        }

        public Schedule ScheduleNow()=>new(){time=Clock,weather=(byte)Weather,hour=(byte)Hour,season=(byte)Season};
        public void Sync(Schedule schedule)
        {
            if(NetworkServer.active || !double.IsFinite(schedule.time) || schedule.time<0 ||
               schedule.weather>3||schedule.hour>3||schedule.season>3)return;
            double error=schedule.time+Math.Min(.35,NetworkTime.rtt*.5)-Clock;
            Clock+=Math.Abs(error)>.4?error:error*.2;
            Weather=schedule.weather;Hour=schedule.hour;Season=schedule.season;
        }
    }
}
