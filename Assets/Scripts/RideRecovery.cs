using System.Collections.Generic;
using Mirror;
using UnityEngine;
using Stage=Shiosai.SteamLobbyFlow.Stage;

namespace Shiosai
{
    public sealed partial class Journey
    {
        IRideDirectory directory;
        ulong roomOwner;
        readonly HashSet<ulong> mutedInGroup=new();
        internal readonly RideExclusions Excluded=new();
        internal ulong RoomId=>lobby.m_SteamID;
        public bool Recovering=>joinedOnce && !online && room.Pending;
        public bool SharedClock=>online || Recovering;
        public bool Hosting=>online && NetworkServer.active;
        public bool IsMuted(int id)=>peers.TryGetValue(id,out var p) && p.Muted;
        bool DeniedOwner(ulong user)=>IsIgnored(user) || Excluded.Contains(RoomId,user);
        bool CanLead(ulong user)=>user!=0 && directory.Contains(user) && !DeniedOwner(user);

        // A replacement host may still be disconnecting from its old server.
        // Allow time to publish readiness, without consuming a transport retry.
        void ConnectToOwner()
        {
            if(directory==null || online || room.State==Stage.Connecting)return;
            if(!RideScope.Current.CanJoin(TokyoLobby)){Fail("incompatible");return;}
            double now=Time.unscaledTimeAsDouble;
            if(room.RecoveryExpired(now)){Fail("timeout");return;}
            bool first=room.State==Stage.WaitingOwner;
            bool idle=net.mode==NetworkManagerMode.Offline && !NetworkClient.active && !NetworkServer.active;
            ulong owner;
            if(first)
            {
                var state=room.FirstOwner(directory,now,idle,DeniedOwner,out owner);
                if(state==SteamLobbyFlow.Readiness.Waiting)return;
                if(state!=SteamLobbyFlow.Readiness.Ready)
                {Fail(state==SteamLobbyFlow.Readiness.Timeout?"timeout":"unavailable");return;}
            }
            else owner=directory.Owner;
            ulong self=directory.Self;
            bool hosting=self==owner;
            if(!directory.Contains(self) || self==0 || Excluded.Contains(RoomId,self))
            {Fail("lost");return;}
            if(Recovering && (owner==0 || !directory.Contains(owner) || !hosting && !directory.Ready(owner) || !idle ||
                !hosting && room.AwaitReplacement(roomOwner,owner,now)))
            {
                if(!room.WaitForOwner(now))Fail("timeout");
                return;
            }
            if(!CanLead(owner) || hosting && !joinedOnce && room.State!=Stage.Creating)
            {Fail("unavailable");return;}
            if((first || joinedOnce) && InLobby && (!Compatible(lobby,out bool tokyo) || tokyo!=TokyoLobby))
            {Fail("incompatible");return;}
            // Recheck before opening any socket, including after host migration.
            if(!RequireSteamRelay()){Fail("unavailable");return;}
            roomOwner=owner;
            bool showProgress=Page==Page.Together;
            // A guest's current solo ride survives an unsuccessful connection.
            // Switch worlds only once the server has admitted this passenger.
            if(!joinedOnce && hosting)PrepareRide(true);
            if(showProgress && Page!=Page.Together)Show(Page.Together);
            room.Enter(Stage.Connecting,now);
            checkOwnerAt=0;
            status="connecting";
            if(hosting)net.StartHost();
            else
            {
                net.networkAddress=directory.Address(owner);
                net.StartClient();
            }
        }

        internal bool AcceptWelcome(Welcome message)
        {
            if(!RideScope.Current.CanJoin(TokyoLobby) || leaving || pendingRemoval || fullNotice ||
                !room.CanAdmit(Time.unscaledTimeAsDouble) || (message.anchor.route!=0)!=TokyoLobby)return false;
            // Mirror can deliver Welcome before this frame's TickNetwork.
            // The inviter can be a different passenger from the owner. Veto the
            // admission before changing trips or importing any host state,
            // and prevent the disconnect from dialing a successor.
            if(RejectBlockedAdmission()){pendingRemoval=true;return false;}
            if(message.user==0 || message.host==0 || (message.id==0)!=(message.host==message.user) ||
                (message.id==0)!=NetworkServer.active)return false;
            if(TokyoLobby && !TokyoPresence.Valid(Network1980,message.anchor,
                message.sync.time+message.sync.railEpoch))return false;
            if(!TokyoPresence.ValidStandingSpot(Network1980,message.anchor,message.id,message.standingSpot))return false;
            if(directory!=null && (roomOwner!=directory.Owner || !CanLead(roomOwner) ||
                !directory.Contains(directory.Self) || message.host!=roomOwner || message.user!=directory.Self))
                return false;
            if(!Excluded.Merge(message.exclusions) || Excluded.Contains(RoomId,message.user) ||
                Excluded.Contains(RoomId,message.host))
            {pendingRemoval=true;return false;}
            if(!joinedOnce && !NetworkServer.active)PrepareRide(false);
            return true;
        }

        void PassRoom()
        {
            if(directory==null || !Hosting || directory.Owner!=directory.Self)return;
            directory.SetReady(false);
            // Do not choose a connection that never finished the handshake.
            foreach(var p in peers.Values)
            {
                if(!p.Seen || p.Blocked || Time.unscaledTime-p.SeenAt>4 || !CanLead(p.Info.user))continue;
                if(directory.Transfer(p.Info.user))break;
            }
        }

        void BeginRecovery()
        {
            double now=Time.unscaledTimeAsDouble;
            // A rejected late Welcome can synchronously disconnect. Leave the
            // first dial due for TickNetwork rather than starting an election.
            if(!joinedOnce && room.State==Stage.Connecting && room.Due(now))return;
            // If the first socket closed during a handoff, wait for Steam to
            // identify the successor. Do not clear or synchronize a solo trip.
            if(!joinedOnce && steam && InLobby && !pendingRemoval && !fullNotice &&
                room.AwaitFirstOwner(directory,now))return;
            online=false;
            DismissInvitation();
            ClearPeers();
            if(Page is Page.Chat or Page.Signals)Show(Page.Ride);
            if(pendingRemoval || directory==null || !joinedOnce || !room.Recover(now))
            {
                pendingRemoval=true;
                return;
            }
            status="reconnecting";
        }

        void RetryConnection()
        {
            StopTransport();
            BeginRecovery();
        }

        void RecoveryHud()
        {
            if(!Recovering || Page!=Page.Ride)return;
            float x=(width-480)*.5f;
            Box(x,24,480,54,Navy,.97f,8);
            Center(L("reconnecting")+"    "+room.Retries+" / 2",x+15,24,450,54,18,Mint);
        }

        public void LeaveGroup()
        {
            StopNetwork();
            if(Playing)Show(Page.Ride);
        }
    }
}
