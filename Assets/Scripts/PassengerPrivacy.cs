using System.Collections.Generic;
using System.Globalization;
using Mirror;
using Steamworks;
using UnityEngine;

namespace Shiosai
{
    // Apply restrictions to this session before touching disk. A change in
    // the other direction may take effect only after a successful save.
    public static class RidePrivacyChange
    {
        public static bool Save(bool restrict,System.Action apply,System.Action<bool> stage,System.Action flush)
        {
            if(restrict)apply();
            try
            {
                stage(restrict);
                flush();
            }
            catch(PlayerPrefsException)
            {
                // PlayerPrefs can flush a staged change on the next unrelated
                // save. Restore a failed permission grant before returning.
                if(!restrict)
                {
                    try {stage(true);flush();}
                    catch(PlayerPrefsException){ /* Keep the live restriction. */ }
                }
                return false;
            }
            if(!restrict)apply();
            return true;
        }

        public static bool Block(List<ulong> users,ulong user,bool block,System.Action apply,
            System.Action<string> stage,System.Action flush)
        {
            // Keep the live list intact until an unblock has been saved.
            void Change()
            {
                if(!block)users.Remove(user);
                else if(!users.Contains(user))users.Add(user);
                apply();
            }
            void Write(bool restricted)
            {
                if(restricted){stage(string.Join(",",users));return;}
                var next=new List<ulong>(users);
                next.Remove(user);
                stage(string.Join(",",next));
            }
            return Save(block,Change,Write,flush);
        }
    }

    public sealed partial class Journey
    {
        readonly List<ulong> blockedUsers=new();
        bool safetyOpen,overlayActive,textEnabled=true;
        int blockPage;

        void LoadSafety()
        {
            textEnabled=prefs.GetInt(Profile("TextChat"),1)!=0;
            blockedUsers.Clear();
            foreach(string s in prefs.GetString(Profile("Blocks1")).Split(','))
                if(ulong.TryParse(s,NumberStyles.None,CultureInfo.InvariantCulture,out ulong user)
                    && user!=0 && !blockedUsers.Contains(user))blockedUsers.Add(user);
        }

        bool RememberBlock(ulong user,bool block,System.Action apply)
        {
            bool saved=RidePrivacyChange.Block(blockedUsers,user,block,apply,
                value=>prefs.SetString(Profile("Blocks1"),value),prefs.Save);
            if(!saved)invitePreview.PrivacySaveFailed(Time.unscaledTimeAsDouble);
            return saved;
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
            // The host receives positions for seat arbitration even when
            // forwarding is blocked. Recheck membership before the next
            // outgoing pose, outside the roster iteration and save callback.
            if(steam && block && !p.Blocked)checkOwnerAt=0;
            // A dictionary refresh can have replaced this blocked name with
            // a placeholder. Resolve it again without erasing newer chat.
            if(steam && !block && p.Blocked){refreshSteamText=true;checkOwnerAt=0;}
            p.Muted=mute;
            p.Blocked=block;
            SendFilter(p);
            if(!mute && !block)return;
            p.ClearSignal();
            RevokeCompanion(p);
            p.Voice?.Dispose();
            p.Voice=null;
            ClearChatHistory();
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
            // A failed disk write still leaves a new block in this session.
            if(steam)return RememberBlock(p.Info.user,block,()=>ApplyFilter(p,p.Muted,block)) || block;
            ApplyFilter(p,p.Muted,block);
            return true;
        }

        void ToggleText()
        {
            bool disable=textEnabled;
            void Apply()
            {
                textEnabled=!disable;
                if(disable){ClearSignals();ResetCompanion();}
                ClearChatHistory();draft="";
                SendConsent();
            }
            if(!RidePrivacyChange.Save(disable,Apply,off=>prefs.SetInt(Profile("TextChat"),off?0:1),prefs.Save))
                invitePreview.PrivacySaveFailed(Time.unscaledTimeAsDouble);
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
            if(Button(L("chat")+"    "+L(textEnabled?"on":"off"),x,y+63,492,53,false,""))ToggleText();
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
                RememberBlock(user,false,()=>{
                    foreach(var p in peers.Values)
                        if(p.Info.user==user)ApplyFilter(p,p.Muted,SteamIgnored(user));
                });
                break;
            }
        }
    }
}
