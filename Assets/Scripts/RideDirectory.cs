using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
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
        public ulong Identify(string address)=>ulong.TryParse(address,NumberStyles.None,
            CultureInfo.InvariantCulture,out ulong user)?user:0;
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
