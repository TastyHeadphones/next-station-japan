using System.Collections.Generic;
using System.Globalization;
using Mirror;
using Steamworks;
using UnityEngine;

namespace Shiosai
{
    public sealed partial class Journey
    {
        readonly List<ulong> blockedUsers=new();
        bool safetyOpen,overlayActive,textEnabled=true;
        int blockPage;

        void LoadSafety()
        {
            textEnabled=PlayerPrefs.GetInt(Profile("TextChat"),1)!=0;
            blockedUsers.Clear();
            foreach(string s in PlayerPrefs.GetString(Profile("Blocks1")).Split(','))
                if(ulong.TryParse(s,NumberStyles.None,CultureInfo.InvariantCulture,out ulong user)
                    && user!=0 && !blockedUsers.Contains(user))blockedUsers.Add(user);
        }

        void RememberBlock(ulong user,bool block)
        {
            if(block)
            {
                if(!blockedUsers.Contains(user))blockedUsers.Add(user);
            }
            else blockedUsers.Remove(user);
            PlayerPrefs.SetString(Profile("Blocks1"),string.Join(",",blockedUsers));
            PlayerPrefs.Save();
        }

        void SendConsent()
        {
            if(!online || !NetworkClient.isConnected)return;
            NetworkClient.Send(new VoiceConsent{enabled=!Silent && voiceEnabled});
            NetworkClient.Send(new TextConsent{enabled=textEnabled});
        }

        void SendFilter(Peer p)
        {
            if(!online || !NetworkClient.isConnected)return;
            NetworkClient.Send(new PeerFilter{peer=p.Info.id,user=p.Info.user,muted=p.Muted,blocked=p.Blocked});
        }

        void ApplyFilter(Peer p,bool mute,bool block)
        {
            p.Muted=mute;
            p.Blocked=block;
            SendFilter(p);
            if(!mute && !block)return;
            p.ClearSignal();
            RevokeCompanion(p);
            p.Voice?.Dispose();
            p.Voice=null;
            lines.Clear();
            if(!block)return;
            // Reopening visibility requires a new snapshot. Keep the last
            // sequence so a duplicate cannot revive the old location.
            p.SeenAt=float.NegativeInfinity;
            p.Visible=false;
            p.Motion.Clear();
            if(p.Model!=null)p.Model.Body.gameObject.SetActive(false);
        }

        public bool SetMuted(int id,bool mute)
        {
            if(!online || !peers.TryGetValue(id,out var p))return false;
            if(mute)mutedInGroup.Add(p.Info.user);
            else mutedInGroup.Remove(p.Info.user);
            ApplyFilter(p,mute,p.Blocked);
            return true;
        }

        public bool SetBlocked(int id,bool block)
        {
            if(!online || !peers.TryGetValue(id,out var p) || steam && SteamIgnored(p.Info.user))return false;
            if(steam)RememberBlock(p.Info.user,block);
            ApplyFilter(p,p.Muted,block);
            return true;
        }

        public bool MeetPeer(int id)
        {
            if(!online || !InTokyo || !peers.TryGetValue(id,out var p) || p.Blocked ||
                !CompanionFresh(p) || !TokyoPresence.Valid(Network1980,p.Pose,RailTime))return false;
            return MeetPassenger(p.Pose);
        }

        void SafetyPanel(float x,float y)
        {
            if(Silent)SilentRow("voice",x,y);
            else if(Button(L("voice")+"    "+L(voiceEnabled?"on":"off"),x,y,492,53,false,""))
            {
                voiceEnabled=!voiceEnabled;
                if(!voiceEnabled)
                {
                    InterruptVoice();
                    foreach(var p in peers.Values){p.Voice?.Dispose();p.Voice=null;}
                }
                SendConsent();
            }
            if(Button(L("chat")+"    "+L(textEnabled?"on":"off"),x,y+63,492,53,false,""))
            {
                textEnabled=!textEnabled;
                if(!textEnabled){ClearSignals();ResetCompanion();}
                lines.Clear();draft="";
                PlayerPrefs.SetInt(Profile("TextChat"),textEnabled?1:0);
                PlayerPrefs.Save();
                SendConsent();
            }
            Write(L("relayInfo"),x,y+126,492,36,16,Fog);
            if(!Silent)Write("V    "+L("talk")+"   /   12 m",x,y+160,492,36,17,Mint);
            Write(L("blocks")+"     "+blockedUsers.Count,x,y+217,344,40,21,Paper,true);
            int pages=Mathf.Max(1,(blockedUsers.Count+3)/4);
            blockPage=Mathf.Min(blockPage,pages-1);
            if(pages>1 && Button((blockPage+1)+" / "+pages,x+357,y+213,135,46))blockPage=(blockPage+1)%pages;
            for(int i=0;i<4 && i+blockPage*4<blockedUsers.Count;i++)
            {
                ulong user=blockedUsers[i+blockPage*4];
                var id=new CSteamID(user);
                SteamFriends.RequestUserInformation(id,true);
                string name=PassengerName(Filter(SteamFriends.GetFriendPersonaName(id),user,true));
                float top=y+276+i*58;
                Write(name+"   ·   "+(user&65535).ToString("X4"),x,top,302,49,18);
                if(!Button(L("unblock"),x+311,top,181,49,false,""))continue;
                RememberBlock(user,false);
                foreach(var p in peers.Values)
                    if(p.Info.user==user){p.Blocked=SteamIgnored(user);SendFilter(p);}
                break;
            }
        }
    }
}
