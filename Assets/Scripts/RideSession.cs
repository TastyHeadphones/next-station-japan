using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace Shiosai
{
    // Compact messages keep the train deterministic. Only the host publishes the
    // timetable, assigns peer IDs and resolves conflicting seat requests.
    public struct Welcome : NetworkMessage { public int id; }
    public struct Schedule : NetworkMessage { public double time; public byte weather,season,hour; }
    public struct Pose : NetworkMessage
    {
        public int id,seat;
        public Vector3 feet;
        public float yaw;
        public bool riding,wave,walking;
        public byte coat;
    }
    public struct Introduction : NetworkMessage { public int id; public string name; public ulong user; }
    public struct Goodbye : NetworkMessage { public int id; }
    public struct SeatTaken : NetworkMessage { public int seat; }
    public struct ChatLine : NetworkMessage { public int id; public string text; }
    public struct VoiceFrame : NetworkMessage { public int id; public byte[] bytes; }

    public sealed class RideSession : NetworkManager
    {
        public Journey Game;
        public int LocalId {get; private set;} = -1;
        readonly Dictionary<int, Pose> positions=new();
        readonly Dictionary<int, Introduction> members=new();
        readonly Dictionary<int, float> chatAfter=new();
        readonly Dictionary<int, float> moveAfter=new();
        readonly Dictionary<int, float> voiceAfter=new();
        public readonly HashSet<ulong> Removed=new();
        float nextClock;

        public override void Awake()
        {
            autoCreatePlayer=false;
            maxConnections=16;
            dontDestroyOnLoad=false;
            transport=GetComponent<Transport>();
            sendRate=30;
            base.Awake();
        }

        public override void OnStartServer()
        {
            positions.Clear(); members.Clear(); moveAfter.Clear(); voiceAfter.Clear(); chatAfter.Clear();
            NetworkServer.RegisterHandler<Pose>(ReceivePose);
            NetworkServer.RegisterHandler<ChatLine>(ReceiveChat);
            NetworkServer.RegisterHandler<VoiceFrame>(ReceiveVoice);
        }

        public override void OnStartClient()
        {
            NetworkClient.RegisterHandler<Welcome>(m=>{LocalId=m.id;Game.Connected();});
            NetworkClient.RegisterHandler<Schedule>(Game.Sync);
            NetworkClient.RegisterHandler<Introduction>(Game.Meet);
            NetworkClient.RegisterHandler<Goodbye>(m=>Game.Forget(m.id));
            NetworkClient.RegisterHandler<ChatLine>(Game.ReadChat);
            NetworkClient.RegisterHandler<VoiceFrame>(Game.Hear);
            NetworkClient.RegisterHandler<Pose>(Game.See);
            NetworkClient.RegisterHandler<SeatTaken>(m=>{if(Game.Rider.Seat==m.seat)Game.Rider.Unseat();});
        }

        public override void OnServerConnect(NetworkConnectionToClient connection)
        {
            int id=connection.connectionId;
            var info=Game.Identity(connection);
            if(info.user==0 || Removed.Contains(info.user)) {connection.Disconnect(); return;}
            connection.Send(new Welcome{id=id});
            connection.Send(Game.ScheduleNow());
            foreach(var other in members.Values) connection.Send(other);
            members[id]=info;
            NetworkServer.SendToAll(info);
        }

        public override void OnServerDisconnect(NetworkConnectionToClient connection)
        {
            int id=connection.connectionId;
            members.Remove(id);positions.Remove(id);chatAfter.Remove(id);voiceAfter.Remove(id);moveAfter.Remove(id);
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
                Removed.Add(user.user);
                connection.Disconnect();
            }
        }

        public void Broadcast()
        {
            if(!NetworkServer.active || Time.unscaledTime<nextClock) return;
            nextClock=Time.unscaledTime+.45f;
            NetworkServer.SendToAll(Game.ScheduleNow());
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
                || p.coat>=6 || p.seat < -1 || p.seat>=24 || Mathf.Abs(p.feet.y)>.05f) return;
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
                if(conflict) {c.Send(new SeatTaken{seat=p.seat});return;}
                p.feet=Line.Seat(p.seat);
            }
            positions[p.id]=p;
            NetworkServer.SendToAll(p,Channels.Unreliable);
        }

        void ReceiveChat(NetworkConnectionToClient c,ChatLine m)
        {
            if(!Accept(c.connectionId,chatAfter,.65f)||string.IsNullOrWhiteSpace(m.text)||m.text.Length>160) return;
            m.id=c.connectionId;
            m.text=Clean(m.text);
            NetworkServer.SendToAll(m);
        }

        public static string Clean(string line)
        {
            var clean=new System.Text.StringBuilder();
            foreach(char ch in line)
                if(!char.IsControl(ch) && !char.IsSurrogate(ch) && ch!='<' && ch!='>') clean.Append(ch);
            return clean.ToString().Trim();
        }

        void ReceiveVoice(NetworkConnectionToClient c,VoiceFrame m)
        {
            m.id=c.connectionId;
            if(!Accept(m.id,voiceAfter,.009f)||m.bytes==null||m.bytes.Length==0||m.bytes.Length>4096
                || !positions.TryGetValue(m.id,out var sender)) return;
            Vector3 origin=Game.World(sender);
            foreach(var other in positions.Values)
                if(other.id!=m.id && (Game.World(other)-origin).sqrMagnitude<144 &&
                   NetworkServer.connections.TryGetValue(other.id,out var listener))
                    listener.Send(m,Channels.Unreliable);
        }
    }
}
