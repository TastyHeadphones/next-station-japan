using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using Mirror;
using Steamworks;

namespace Shiosai
{
    // Membership is owned by the lobby provider. A transport connection alone
    // never elects a host or establishes the identity of a Steam passenger.
    public interface IRideDirectory
    {
        ulong Self {get;}
        ulong Owner {get;}
        bool Contains(ulong user);
        ulong Identify(string address);
        string Address(ulong user);
        bool Ready(ulong user);
        void SetReady(bool ready);
        bool Transfer(ulong user);
    }

    // A Steam socket can connect before the host sees the corresponding
    // LobbyChatUpdate. Wait only on the original socket, never a numeric
    // connection ID which might be assigned again after a host change.
    public sealed class SteamArrivalQueue
    {
        public enum Result { Refuse, Wait, Verify }
        public const int Slots=2;
        const double Grace=4;
        readonly Dictionary<NetworkConnectionToClient,(IRideDirectory directory,ulong room,ulong owner,ulong user,double until)>
            waiting=new();

        public bool Pending(NetworkConnectionToClient client)=>waiting.ContainsKey(client);
        public void Forget(NetworkConnectionToClient client)=>waiting.Remove(client);
        public void Clear()=>waiting.Clear();

        static bool Eligible(IRideDirectory directory,ulong owner,ulong user,ulong room,
            RideExclusions excluded,Func<ulong,bool> ignored)=>
            room!=0 && owner!=0 && owner==directory.Owner && owner==directory.Self && directory.Contains(owner) &&
            user!=0 && user!=owner && !excluded.Full && !excluded.Contains(room,user) && !ignored(user);

        public bool Begin(NetworkConnectionToClient client,IRideDirectory directory,ulong room,
            RideExclusions excluded,Func<ulong,bool> ignored,double now)
        {
            if(directory==null || client.connectionId==0 || !client.isAuthenticated || client.isReady || !double.IsFinite(now) ||
                waiting.Count>=Slots || Pending(client))return false;
            ulong user=directory.Identify(client.address),owner=directory.Self;
            if(!Eligible(directory,owner,user,room,excluded,ignored) || directory.Contains(user))return false;
            foreach(var prior in waiting.Values)if(prior.user==user)return false;
            // Mirror authenticates immediately without an authenticator. Hold
            // all game messages and Ready until the usual admission succeeds.
            client.isAuthenticated=false;
            waiting.Add(client,(directory,room,owner,user,now+Grace));
            return true;
        }

        public Result Poll(NetworkConnectionToClient client,IRideDirectory directory,ulong room,
            RideExclusions excluded,Func<ulong,bool> ignored,double now)
        {
            if(!waiting.TryGetValue(client,out var guest))return Result.Refuse;
            bool valid=now<guest.until && double.IsFinite(now) && directory==guest.directory && room==guest.room &&
                !client.isAuthenticated && !client.isReady &&
                directory.Identify(client.address)==guest.user &&
                Eligible(directory,guest.owner,guest.user,room,excluded,ignored);
            if(valid && !directory.Contains(guest.user))return Result.Wait;
            waiting.Remove(client);
            // A match only authorizes another normal admission attempt.
            // Capacity, duplicate identities and moderation are checked again.
            return valid?Result.Verify:Result.Refuse;
        }
    }

    // A reliable introduction and Steam's own membership cache can arrive in
    // either order. Repeat just the ID bindings, never names or filter state.
    // At capacity each recipient gets at most fifteen records per four seconds.
    public sealed class RideRosterRefresh
    {
        const double Interval=4;
        readonly List<Introduction> confirmed=new(SteamLobbyPolicy.Capacity);
        double due;

        public void Tick(IRideDirectory directory,ICollection<Introduction> admitted,double now,
            Action<int,Introduction> send)
        {
            if(now<due || admitted.Count<2 || admitted.Count>SteamLobbyPolicy.Capacity)return;
            ulong owner=directory.Owner;
            if(owner==0 || owner!=directory.Self)return;
            due=now+Interval;
            confirmed.Clear();
            bool host=false;
            foreach(var member in admitted)
            {
                if(member.user==0 || (member.id==0)!=(member.user==owner) || !directory.Contains(member.user))continue;
                if(member.id==0)host=true;
                confirmed.Add(new Introduction{id=member.id,user=member.user});
            }
            if(host)
                foreach(var recipient in confirmed)
                    foreach(var peer in confirmed)
                        if(recipient.id!=peer.id)send(recipient.id,peer);
        }
    }

    // An introduction can precede Steam's membership callback. Hold only
    // the anonymous connection and account pair until both agree.
    public sealed class RideIntroductions
    {
        readonly Dictionary<int,(ulong user,double until)> waiting=new();
        public void Forget(int id)=>waiting.Remove(id);
        public void Clear()=>waiting.Clear();

        public bool Confirm(IRideDirectory directory,Introduction peer,double now)
        {
            if(peer.user==0 || peer.user==directory.Self || (peer.id==0)!=(peer.user==directory.Owner))
                return false;
            if(directory.Contains(peer.user))
            {
                waiting.Remove(peer.id);
                return true;
            }
            // Refresh only the same account mapping. A pending identity still
            // expires if the host stops confirming it or sends a Goodbye.
            if(waiting.TryGetValue(peer.id,out var prior)?prior.user==peer.user:
                waiting.Count<SteamLobbyPolicy.Capacity-1)
                waiting[peer.id]=(peer.user,now+4);
            return false;
        }

        public bool Take(IRideDirectory directory,double now,out Introduction peer)
        {
            peer=default;
            foreach(var pair in waiting)
            {
                if(now<pair.Value.until && !directory.Contains(pair.Value.user))continue;
                waiting.Remove(pair.Key);
                if(now<pair.Value.until)peer=new Introduction{id=pair.Key,user=pair.Value.user};
                return true;
            }
            return false;
        }
    }

    sealed class SteamRideDirectory : IRideDirectory
    {
        readonly CSteamID lobby;
        const string Listening="nsj-listening";
        public SteamRideDirectory(CSteamID id) => lobby=id;
        public ulong Self=>SteamUser.GetSteamID().m_SteamID;
        public ulong Owner=>SteamMatchmaking.GetLobbyOwner(lobby).m_SteamID;
        public bool Contains(ulong user)
        {
            var id=new CSteamID(user);
            if(!id.IsValid() || !id.BIndividualAccount())return false;
            int count=SteamMatchmaking.GetNumLobbyMembers(lobby);
            if(count<1 || count>SteamLobbyPolicy.Capacity)return false;
            for(int i=0;i<count;i++)
                if(SteamMatchmaking.GetLobbyMemberByIndex(lobby,i)==id)return true;
            return false;
        }
        public ulong Identify(string address)
        {
            if(!ulong.TryParse(address,NumberStyles.None,CultureInfo.InvariantCulture,out ulong user))return 0;
            var id=new CSteamID(user);
            return id.IsValid() && id.BIndividualAccount()?user:0;
        }
        public string Address(ulong user)=>user.ToString(CultureInfo.InvariantCulture);
        public bool Ready(ulong user)=>SteamMatchmaking.GetLobbyMemberData(lobby,new CSteamID(user),Listening)=="1";
        public void SetReady(bool ready)=>SteamMatchmaking.SetLobbyMemberData(lobby,Listening,ready?"1":"0");
        public bool Transfer(ulong user)=>SteamMatchmaking.SetLobbyOwner(lobby,new CSteamID(user));
    }

    // Keep exclusions with the group through a change in authority. The
    // reliable welcome passes only lobby-scoped fingerprints to newcomers.
    // Never store removed account numbers in public lobby metadata.
    public sealed class RideExclusions
    {
        const int Width=32,Capacity=128;
        readonly HashSet<string> entries=new(StringComparer.Ordinal);
        public void Clear()=>entries.Clear();
        public bool Full=>entries.Count>=Capacity;
        public string Snapshot()=>string.Concat(entries);

        public static string Fingerprint(ulong room,ulong user)
        {
            byte[] data=new byte[16];
            for(int i=0;i<8;i++)
            {
                data[i]=(byte)(room>>(8*i));
                data[i+8]=(byte)(user>>(8*i));
            }
            using var hash=SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(data),0,16).Replace("-","");
        }

        public bool Contains(ulong room,ulong user)=>entries.Count>0 && entries.Contains(Fingerprint(room,user));

        public bool Merge(string snapshot)
        {
            if(snapshot==null || snapshot.Length%Width!=0 || snapshot.Length>Width*Capacity)return false;
            if(snapshot.Length==0)return true;
            foreach(char c in snapshot)if(!(c>='0' && c<='9' || c>='A' && c<='F'))return false;
            var updated=new HashSet<string>(entries,StringComparer.Ordinal);
            for(int i=0;i<snapshot.Length;i+=Width)updated.Add(snapshot.Substring(i,Width));
            if(updated.Count>Capacity)return false;
            entries.UnionWith(updated);
            return true;
        }
    }
}
