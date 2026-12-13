using System;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using Steamworks;

namespace Shiosai
{
    public sealed partial class Journey
    {
        sealed class Peer
        {
            public Introduction Info;
            public Commuter Model;
            public Pose Pose;
            public bool Seen,Muted,Blocked;
            public Voice Voice;
            public Vector3 Display;
        }
        readonly Dictionary<int,Peer> peers=new();
        readonly Queue<string> lines=new();
        readonly byte[] microphone=new byte[8192];
        string draft="";
        bool recording,drain,focusChat;
        float nextPose,lastChat;
        int rosterPage;

        public Vector3 World(Pose p)=>p.feet+(p.riding?Vector3.forward*Train.Z:Vector3.zero);
        bool SeatBusy(int seat)
        {
            foreach(var peer in peers.Values)
                if(peer.Seen && peer.Pose.seat==seat) return true;
            return false;
        }

        public void Meet(Introduction m)
        {
            if(net.LocalId==m.id || peers.ContainsKey(m.id))return;
            peers[m.id]=new Peer {Info=m,Blocked=steam && PlayerPrefs.GetInt("Blocked"+m.user)==1};
            Debug.Log("Shiosai peer joined • count "+peers.Count);
        }

        public void Forget(int id)
        {
            if(!peers.TryGetValue(id,out Peer p))return;
            if(p.Model!=null && p.Model.Body) Destroy(p.Model.Body.gameObject);
            p.Voice?.Dispose();
            peers.Remove(id);
        }

        void ClearPeers()
        {
            if(recording && steam)SteamUser.StopVoiceRecording();
            recording=false;drain=false;
            foreach(int id in new List<int>(peers.Keys))Forget(id);
            lines.Clear();
            rosterPage=0;
        }

        void SendPose()
        {
            if(Time.unscaledTime>=nextPose)
            {
                nextPose=Time.unscaledTime+.066f;
                NetworkClient.Send(new Pose {
                    feet=Rider.Riding?Rider.Feet:Position, yaw=Rider.Yaw, seat=Rider.Seat, riding=Rider.Riding,
                    walking=moving,coat=(byte)Coat,wave=waveUntil>Time.time
                },Channels.Unreliable);
            }
            foreach(var p in peers.Values)
            {
                if(!p.Seen||p.Model==null)continue;
                p.Model.Body.gameObject.SetActive(!p.Blocked);
                if(p.Blocked)continue;
                var pose=p.Pose;
                p.Display=Vector3.Lerp(p.Display,pose.feet,1-Mathf.Exp(-Time.deltaTime*17));
                var position=p.Display+(pose.riding?Vector3.forward*Train.Z:Vector3.zero);
                float yaw=pose.seat<0?pose.yaw:pose.feet.x<0?90:-90;
                p.Model.Pose(position,yaw,pose.seat>=0,pose.walking,pose.wave);
                if(p.Voice!=null) p.Voice.Move(position,p.Muted);
            }
        }

        public void See(Pose pose)
        {
            if(!peers.TryGetValue(pose.id,out var p)||pose.coat>=Palette.Length)return;
            if(!p.Seen||pose.coat!=p.Pose.coat)
            {
                if(p.Model!=null)Destroy(p.Model.Body.gameObject);
                p.Model=new Commuter(transform,Palette[pose.coat],(int)(p.Info.user%9));
                Debug.Log("Shiosai avatar synchronized");
            }
            if(!p.Seen || pose.riding!=p.Pose.riding || (pose.feet-p.Display).sqrMagnitude>16) p.Display=pose.feet;
            p.Pose=pose; p.Seen=true;
        }

        public void ReadChat(ChatLine m)
        {
            string name;
            if(m.id==net.LocalId)name=steam?RideSession.Clean(SteamFriends.GetPersonaName()):"Passenger "+(uint)m.id;
            else if(peers.TryGetValue(m.id,out var p)&&!p.Blocked&&!p.Muted) name=p.Info.name;
            else return;
            if(lines.Count>=5)lines.Dequeue();
            lines.Enqueue(name+"   "+RideSession.Clean(m.text));
            lastChat=Time.unscaledTime+8;
        }

        void TickVoice()
        {
            if(!steam)return;
            bool held=Down(UnityEngine.InputSystem.Key.V) && Page==Page.Ride && Application.isFocused;
            if(held!=recording)
            {
                if(held) SteamUser.StartVoiceRecording();
                else SteamUser.StopVoiceRecording();
                recording=held;drain=true;
            }
            if(!drain)return;
            var result=SteamUser.GetAvailableVoice(out uint available);
            if(result==EVoiceResult.k_EVoiceResultNotRecording && !recording)drain=false;
            if(result!=EVoiceResult.k_EVoiceResultOK || available==0)return;
            if(SteamUser.GetVoice(true,microphone,(uint)microphone.Length,out uint count)!=EVoiceResult.k_EVoiceResultOK || count>4096)return;
            byte[] packet=new byte[count];
            Buffer.BlockCopy(microphone,0,packet,0,(int)count);
            NetworkClient.Send(new VoiceFrame{bytes=packet},Channels.Unreliable);
        }

        public void Hear(VoiceFrame frame)
        {
            if(!steam || !peers.TryGetValue(frame.id,out Peer p) || p.Muted||p.Blocked||!p.Seen ||
                frame.bytes==null||frame.bytes.Length>4096||(World(p.Pose)-Position).sqrMagnitude>=144)return;
            p.Voice??=new Voice(transform);
            p.Voice.Play(frame.bytes);
        }

        partial void LobbyHud(float x,float y)
        {
            if(!online)
            {
                if(!steam) { Center(L("offline"),x,y+101,492,120,20,Fog);return; }
                if(attempt){ Center(L("connecting"),x,y+105,492,70,22);return; }
                if(InLobby && Button(L("retry"),x,y+408,492,54))ConnectToOwner();
                if(Button(L("public"),x,y,492,54,true)) Host(false);
                if(Button(L("private"),x,y+64,492,54)) Host(true);
                if(Button(L("browse"),x,y+128,492,54)) Browse();
                if(status!=null) Center(L(status),x,y+206,492,53,18);
                for(int i=0;i<matches.Count;i++)
                {
                    var id=matches[i];
                    string label=RideSession.Clean(SteamMatchmaking.GetLobbyData(id,"host"))+"   "+SteamMatchmaking.GetNumLobbyMembers(id)+"/16";
                    if(Button(label,x,y+202+i*49,492,44)){Join(id);break;}
                }
                return;
            }
            if(InLobby && Button(L("invite"),x,y,492,52,true))SteamFriends.ActivateGameOverlayInviteDialog(lobby);
            Write((peers.Count+1)+" / 16",x,y+69,233,43,19,Mint,true);
            int pages=Mathf.Max(1,(peers.Count+5)/6);
            if(rosterPage>=pages)rosterPage=0;
            if(pages>1 && Button((rosterPage+1)+" / "+pages,x+332,y+68,160,41))rosterPage=(rosterPage+1)%pages;
            int index=0,kick=-1;
            foreach(var pair in peers)
            {
                int row=index++-rosterPage*6;
                if(row<0 || row>=6)continue;
                float top=y+120+row*61;
                Peer p=pair.Value;
                Write(p.Info.name,x,top,140,45,17);
                if(Button(L(p.Muted?"unmute":"mute"),x+144,top,114,45,false,""))p.Muted=!p.Muted;
                if(Button(L(p.Blocked?"unblock":"block"),x+262,top,116,45,false,""))
                {
                    p.Blocked=!p.Blocked;
                    if(steam)PlayerPrefs.SetInt("Blocked"+p.Info.user,p.Blocked?1:0);
                    if(p.Blocked){p.Voice?.Dispose();p.Voice=null;lines.Clear();}
                }
                if(NetworkServer.active && Button(L("kick"),x+382,top,110,45,false,""))kick=pair.Key;
            }
            if(kick!=-1) net.Remove(kick);
        }

        partial void NetworkHud()
        {
            if(!online)return;
            foreach(var p in peers.Values)
            {
                if(p.Blocked || !p.Seen || p.Model==null)continue;
                var pos=p.Model.Body.position;
                if((Position-pos).sqrMagnitude>81)continue;
                var screen=View.WorldToViewportPoint(pos+Vector3.up*(p.Pose.seat>=0?1.56f:1.94f));
                if(screen.z<.14f)continue;
                float x=screen.x*width-88, y=(1-screen.y)*height;
                Box(x,y,176,30,Navy,.82f,10);
                Center(p.Info.name,x+9,y,158,30,15);
            }
            string controls=(peers.Count+1)+"/16    T  "+L("chat")+"     G  "+L("wave")+(steam?"     V  "+L("talk"):"");
            Box(29,201,418,43,Navy,.92f,12);
            Center(controls,40,201,396,43,16,recording?Geometry.Coral:Mint);
            bool editing=Page==Page.Chat;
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
                if(!string.IsNullOrWhiteSpace(draft))NetworkClient.Send(new ChatLine{text=draft});
                draft=""; e.Use(); Show(Page.Ride); return;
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
        public void Move(Vector3 position,bool mute){source.transform.position=position+Vector3.up*1.45f;source.mute=mute;}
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
            if(!source)return;
            source.Stop();
            UnityEngine.Object.Destroy(source.clip);
            UnityEngine.Object.Destroy(source.gameObject);
        }
    }
}
