using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace Shiosai
{
    // Compact messages keep the train deterministic. Only the host publishes the
    // timetable, assigns peer IDs and resolves conflicting seat requests.
    public struct Welcome : NetworkMessage { public int id; public ulong user,host; public string exclusions; public Schedule sync; public Pose anchor; }
    public struct RemovedNotice : NetworkMessage { }
    public struct ExclusionNotice : NetworkMessage { public string token; }
    public struct Schedule : NetworkMessage { public double time,railEpoch; public ushort version; public byte weather,season,hour; }
    public struct Pose : NetworkMessage
    {
        public int id,seat;
        public byte route,ticket;
        public ushort stop;
        public sbyte direction;
        public double arrival;
        public uint sequence;
        public Vector3 feet;
        public float yaw;
        public bool riding,wave,walking;
        public byte coat,style;
    }
    public struct Introduction : NetworkMessage { public int id; public string name; public ulong user; }
    public struct Goodbye : NetworkMessage { public int id; }
    public struct SeatTaken : NetworkMessage { public Pose rejected; }
    public struct ChatLine : NetworkMessage { public int id; public byte signal; public string text; }
    public struct VoiceFrame : NetworkMessage { public int id; public byte[] bytes; }

    public sealed class RideSession : NetworkManager
    {
        public Journey Game;
        public int LocalId {get; private set;} = -1;
        readonly Dictionary<int, Pose> positions=new();
        readonly Dictionary<int, Introduction> members=new();
        readonly RidePrivacyPolicy privacy=new();
        readonly Dictionary<int, float> chatAfter=new();
        readonly Dictionary<int, float> moveAfter=new();
        readonly Dictionary<int, float> voiceAfter=new();
        ulong host;
        readonly Dictionary<int,float> lastSeen=new();
        readonly Dictionary<int,float> blockedUntil=new();
        float nextClock;

        public override void Awake()
        {
            autoCreatePlayer=false;
            maxConnections=SteamLobbyPolicy.Capacity;
            dontDestroyOnLoad=false;
            transport=GetComponent<Transport>();
            sendRate=30;
            base.Awake();
        }

        public override void OnStartServer()
        {
            positions.Clear(); members.Clear(); lastSeen.Clear(); blockedUntil.Clear(); moveAfter.Clear(); voiceAfter.Clear(); chatAfter.Clear();
            privacy.Clear();
            NetworkServer.RegisterHandler<VoiceConsent>((c,m)=> {
                if(!privacy.Update(c.connectionId,Time.unscaledTimeAsDouble,m)) c.Disconnect();
            });
            NetworkServer.RegisterHandler<TextConsent>((c,m)=> {
                if(!privacy.Update(c.connectionId,Time.unscaledTimeAsDouble,m)) c.Disconnect();
            });
            NetworkServer.RegisterHandler<PeerFilter>((c,m)=> {
                if(!privacy.Update(c.connectionId,Time.unscaledTimeAsDouble,m)) c.Disconnect();
            });
            NetworkServer.RegisterHandler<Pose>(ReceivePose);
            NetworkServer.RegisterHandler<ChatLine>(ReceiveChat);
            NetworkServer.RegisterHandler<VoiceFrame>(ReceiveVoice);
        }

        public override void OnStartClient()
        {
            NetworkClient.RegisterHandler<Welcome>(m=>
            {
                if(!Game.AcceptWelcome(m) || m.sync.version!=RailClock.Protocol || (m.anchor.route!=0)!=Game.InTokyo ||
                    !SteamLobbyPolicy.ValidClock(m.sync.time,m.sync.railEpoch,m.sync.weather,m.sync.hour,m.sync.season))
                {
                    NetworkClient.Disconnect();
                    return;
                }
                LocalId=m.id;
                Game.Sync(m.sync);
                bool recovering=Game.RecoveringSession;
                Game.Connected();
                if(!recovering && !NetworkServer.active && Game.InTokyo)Game.MeetPassenger(m.anchor);
            });
            NetworkClient.RegisterHandler<ExclusionNotice>(m=>
            {
                if(m.token?.Length!=32 || !Game.Excluded.Merge(m.token))NetworkClient.Disconnect();
            });
            NetworkClient.RegisterHandler<RemovedNotice>(_=>Game.RemovedByHost());
            NetworkClient.RegisterHandler<Schedule>(Game.Sync);
            NetworkClient.RegisterHandler<Introduction>(Game.Meet);
            NetworkClient.RegisterHandler<Goodbye>(m=>Game.Forget(m.id));
            NetworkClient.RegisterHandler<ChatLine>(Game.ReadChat);
            NetworkClient.RegisterHandler<VoiceFrame>(Game.Hear);
            NetworkClient.RegisterHandler<Pose>(Game.See);
            NetworkClient.RegisterHandler<SeatTaken>(m=>Game.RejectSeat(m.rejected));
        }

        public override void OnServerConnect(NetworkConnectionToClient connection)
        {
            int id=connection.connectionId;
            var info=Game.Identity(connection);
            if(info.user==0 || Game.Excluded.Contains(Game.RoomId,info.user) || id!=0 && Game.Excluded.Full) {connection.Disconnect(); return;}
            foreach(var member in members.Values)
                if(member.user==info.user){connection.Disconnect();return;}
            if(id==0)host=info.user;
            connection.Send(new Welcome{id=id,user=info.user,host=host,exclusions=Game.Excluded.Snapshot(),
                sync=Game.ScheduleNow(),anchor=Game.LocalPose()});
            foreach(var other in members.Values) connection.Send(other);
            members[id]=info;
            privacy.Join(id,info.user);
            NetworkServer.SendToAll(info);
        }

        public override void OnServerDisconnect(NetworkConnectionToClient connection)
        {
            int id=connection.connectionId;
            privacy.Leave(id);
            members.Remove(id);positions.Remove(id);lastSeen.Remove(id);blockedUntil.Remove(id);chatAfter.Remove(id);voiceAfter.Remove(id);moveAfter.Remove(id);
            if(NetworkServer.active) NetworkServer.SendToAll(new Goodbye{id=id});
            base.OnServerDisconnect(connection);
        }

        public override void OnClientDisconnect()
        {
            LocalId=-1;
            if(Game!=null)Game.Disconnected();
        }

        public void Remove(int id)
        {
            if(NetworkServer.active && id!=0 && members.TryGetValue(id,out var user)
                && NetworkServer.connections.TryGetValue(id,out var connection))
            {
                string token=RideExclusions.Fingerprint(Game.RoomId,user.user);
                if(Game.Excluded.Merge(token))NetworkServer.SendToAll(new ExclusionNotice{token=token});
                privacy.Leave(id);
                members.Remove(id);
                positions.Remove(id);
                connection.Send(new RemovedNotice());
                StartCoroutine(DisconnectRemoved(connection));
            }
        }

        System.Collections.IEnumerator DisconnectRemoved(NetworkConnectionToClient c)
        {
            yield return new WaitForSecondsRealtime(.25f);
            if(NetworkServer.active && NetworkServer.connections.TryGetValue(c.connectionId,out var current)
                && c==current)c.Disconnect();
        }

        public void Broadcast()
        {
            if(!NetworkServer.active || Time.unscaledTime<nextClock) return;
            nextClock=Time.unscaledTime+.45f;
            NetworkServer.SendToAll(Game.ScheduleNow());
            foreach(var pair in lastSeen)
                if(Time.unscaledTime-pair.Value>4)positions.Remove(pair.Key);
        }

        bool Accept(int id, Dictionary<int,float> deadlines,float spacing)
        {
            if(!members.ContainsKey(id))return false;
            if(deadlines.TryGetValue(id,out float t) && Time.unscaledTime<t) return false;
            deadlines[id]=Time.unscaledTime+spacing;
            return true;
        }

        void ReceivePose(NetworkConnectionToClient c, Pose p)
        {
            p.id=c.connectionId;
            if(!Accept(p.id,moveAfter,.032f) || !float.IsFinite(p.yaw) || !float.IsFinite(p.feet.sqrMagnitude)
                || p.coat>=6 || p.style>=PassengerTailor.Styles) return;
            if(positions.TryGetValue(p.id,out var previous) && !Newer(p.sequence,previous.sequence))return;
            if(Game.InTokyo)
            {
                if(!TokyoPresence.Valid(Game.Network1980,p,Game.RailTime))return;
                if(p.seat>=0)
                {
                    foreach(var other in positions.Values)
                        if(other.id!=p.id && TokyoPresence.Conflict(p,other))
                        {Reject(c,p);return;}
                }
                Publish(p);
                return;
            }
            if(p.ticket!=0 || p.route!=0 || p.seat < -1 || p.seat>=24 || Mathf.Abs(p.feet.y)>.05f)return;
            if(p.riding)
            {
                if(Mathf.Abs(p.feet.x)>1.2f||Mathf.Abs(p.feet.z)>8.5f)return;
            }
            else if(p.seat>=0 || p.feet.x < -29 || p.feet.x > -1.8f ||
                Mathf.Min(Mathf.Abs(p.feet.z),Mathf.Min(Mathf.Abs(p.feet.z-Line.Stops[1]),Mathf.Abs(p.feet.z-Line.Stops[2])))>24.2f) return;
            if(p.seat>=0)
            {
                bool conflict=Line.Reserved(p.seat);
                foreach(var other in positions.Values)
                    if(other.id!=p.id && other.seat==p.seat) conflict=true;
                if(conflict){Reject(c,p);return;}
                p.feet=Line.Seat(p.seat);
            }
            Publish(p);
        }

        public static bool Newer(uint value,uint old)=>unchecked((int)(value-old))>0;

        public static bool SameClaim(Pose current,Pose rejected)
        {
            if(!current.riding || !rejected.riding || current.route!=rejected.route ||
                current.seat<0 || current.seat!=rejected.seat)return false;
            return current.route==0 || TokyoPresence.Conflict(current,rejected);
        }

        void Reject(NetworkConnectionToClient c,Pose p)
        {
            if(Accept(p.id,blockedUntil,.5f))c.Send(new SeatTaken{rejected=p});
        }

        void Publish(Pose p)
        {
            lastSeen[p.id]=Time.unscaledTime;
            positions[p.id]=p;
            NetworkServer.SendToAll(p,Channels.Unreliable);
        }

        void ReceiveChat(NetworkConnectionToClient c,ChatLine m)
        {
            if(!Accept(c.connectionId,chatAfter,.65f) || !QuickChat.Normalize(ref m))return;
            m.id=c.connectionId;
            foreach(var id in members.Keys)
                if(privacy.Allows(m.id,id,false) && NetworkServer.connections.TryGetValue(id,out var recipient))
                    recipient.Send(m);
        }

        public static string Clean(string line)
        {
            var clean=new System.Text.StringBuilder();
            if(string.IsNullOrEmpty(line))return "";
            foreach(char ch in line)
            {
                var category=char.GetUnicodeCategory(ch);
                if(!char.IsControl(ch) && !char.IsSurrogate(ch) && ch!='<' && ch!='>' &&
                   category!=System.Globalization.UnicodeCategory.Format &&
                   category!=System.Globalization.UnicodeCategory.LineSeparator &&
                   category!=System.Globalization.UnicodeCategory.ParagraphSeparator)
                    clean.Append(ch);
                if(clean.Length>=160)break;
            }
            return clean.ToString().Trim();
        }

        void ReceiveVoice(NetworkConnectionToClient c,VoiceFrame m)
        {
            m.id=c.connectionId;
            if(!Accept(m.id,voiceAfter,.019f)||m.bytes==null||m.bytes.Length==0||m.bytes.Length>4096
                || !positions.TryGetValue(m.id,out var sender)) return;

            foreach(var other in positions.Values)
                if(privacy.Allows(m.id,other.id,true) && Game.WithinEarshot(sender,other) &&
                   NetworkServer.connections.TryGetValue(other.id,out var listener))
                    listener.Send(m,Channels.Unreliable);
        }
    }
}
