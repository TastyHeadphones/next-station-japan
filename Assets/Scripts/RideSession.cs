using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace Shiosai
{
    // Compact messages keep the train deterministic. Only the host publishes the
    // timetable, assigns peer IDs and resolves conflicting seat requests.
    public struct Welcome : NetworkMessage
    {
        public int id; public ulong user,host; public string exclusions; public Schedule sync; public Pose anchor;
        public byte standingSpot;
    }
    public struct FullNotice : NetworkMessage { }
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
        public bool riding,wave,walking,reading;
        public byte coat,style;
    }
    public struct Introduction : NetworkMessage { public int id; public string name; public ulong user; }
    public struct Goodbye : NetworkMessage { public int id; }
    public struct SeatTaken : NetworkMessage { public Pose rejected; }
    public struct ChatLine : NetworkMessage { public int id; public byte signal; public string text; }
    public struct VoiceFrame : NetworkMessage { public int id; public byte[] bytes; }
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
    // Local KCP has no Steam lobby metadata. Check both launch profiles
    // before sending Welcome, the host's anchor or any introductions.
    public struct LocalRideHello : NetworkMessage { public ushort version; public bool tokyo; }
#endif

    // SeatTaken is reliable, but the poses it answers are not. Track the
    // sequence range sent during one uninterrupted attempt to sit down.
    public sealed class SeatAttempt
    {
        uint first,last;
        bool active;

        public void Release()=>active=false;

        public void Sent(Pose pose)
        {
            if(!pose.riding || pose.seat<0){Release();return;}
            if(!active)first=pose.sequence;
            last=pose.sequence;
            active=true;
        }

        public bool Denied(TokyoNetwork network,double now,Pose current,Pose rejected)
        {
            // Unsigned distances keep both endpoints inclusive across wrap.
            if(!active || unchecked(rejected.sequence-first)>unchecked(last-first))return false;
            return RideSession.SameClaim(current,rejected,network,now);
        }
    }

    // Only the host keeps this short admission history. It never enters
    // the pose stream, seat arbitration, privacy filters or voice radius.
    public sealed class WelcomeSpots
    {
        readonly Dictionary<int,(Pose pose,double until)> pending=new();
        readonly List<Pose> occupied=new(16);

        // A zero spot is normal elsewhere. For a guest on foot at Ōtemachi
        // it means the host could not reserve a valid place. The roster
        // arrives after Welcome, so a local search now would see empty stairs.
        public static bool NeedsRoster(TokyoNetwork network,Welcome message)=>
            message.id!=0 && message.standingSpot==0 && !message.anchor.riding &&
            TokyoPresence.Hub(network,message.anchor);

        public void Clear(){pending.Clear();occupied.Clear();}
        public void Release(int id){if(pending.Count!=0)pending.Remove(id);}

        public byte Assign(int id,TokyoNetwork network,Pose anchor,double railTime,double now,
            IReadOnlyDictionary<int,Pose> positions,IReadOnlyDictionary<int,float> seen,out Pose meeting)
        {
            meeting=anchor;
            Release(id);
            if(id==0 || network==null || !double.IsFinite(now) ||
                !anchor.riding && !TokyoPresence.Hub(network,anchor) ||
                !TokyoPresence.Valid(network,anchor,railTime))return 0;
            occupied.Clear();
            foreach(var item in pending.Values)
            {
                if(now>=item.until || item.pose.riding!=anchor.riding)continue;
                var held=item.pose;
                // The dial can outlast the old leg's three-second display
                // grace, but not a whole additional segment. Check continuity
                // at the station boundary without extending pose visibility.
                if(held.riding && held.arrival<anchor.arrival &&
                    TokyoPresence.AcrossArrival(network,held,anchor,anchor.arrival))
                {
                    held.stop=anchor.stop;
                    held.direction=anchor.direction;
                    held.arrival=anchor.arrival;
                }
                occupied.Add(held);
            }
            foreach(var pair in positions)
                if(pair.Key!=0 && pair.Key!=id && pair.Value.riding==anchor.riding &&
                    seen.TryGetValue(pair.Key,out float at) && at<=now && now-at<4)
                    occupied.Add(pair.Value);
            Vector3 point;
            byte result=anchor.riding?TokyoPresence.ChooseSpot(network,anchor,railTime,occupied,out point):
                OtemachiWalk.WalkingSpot(network,anchor,occupied,0,out point);
            if(!anchor.riding && result==0)
                result=OtemachiWalk.LandingSpot(network,anchor,occupied,out meeting,out point);
            occupied.Clear();
            if(result!=0)
            {
                var held=meeting;
                held.feet=point;
                pending[id]=(held,now+SteamLobbyFlow.ConnectionSeconds);
            }
            return result;
        }
    }

    public sealed class RideSession : NetworkManager
    {
        public Journey Game;
        public int LocalId {get; private set;} = -1;
        internal ulong LocalUser {get;private set;}
        readonly RideLabels hostLabels=new();
        readonly WelcomeSpots arrivalsAboard=new();
        readonly Dictionary<int, Pose> positions=new();
        readonly Dictionary<int, Introduction> members=new();
        readonly RidePrivacyPolicy privacy=new();
        internal readonly SteamArrivalQueue Arrivals=new();
        CompanionPairs companions;
        RideRosterRefresh roster;
        readonly Dictionary<int, float> moveAfter=new();
        ulong host;
        readonly Dictionary<int,float> lastSeen=new();
        // A position can expire without ending the connection. Keep its
        // sequence so a delayed packet cannot bring back the old occupant.
        readonly Dictionary<int,uint> lastSequence=new();
        readonly Dictionary<int,float> blockedUntil=new();
        float nextClock;

        public override void Awake()
        {
            autoCreatePlayer=false;
            // Bounded space to deliver a reliable refusal after the last seat
            // is taken. Neither the game nor the Steam lobby admits an extra player.
            maxConnections=SteamLobbyPolicy.Capacity+SteamArrivalQueue.Slots;
            dontDestroyOnLoad=false;
            transport=GetComponent<Transport>();
            sendRate=30;
            base.Awake();
        }

        public override void OnStartServer()
        {
            positions.Clear(); members.Clear(); lastSeen.Clear(); blockedUntil.Clear(); moveAfter.Clear();
            lastSequence.Clear();
            arrivalsAboard.Clear();
            Arrivals.Clear();
            privacy.Clear();
            companions=new CompanionPairs(privacy,SendCompanion);
            roster=new RideRosterRefresh();
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
            if(Game.LocalTest)
            {
                hostLabels.Reset(Game.localLabels);
                NetworkServer.RegisterHandler<LocalRideHello>(LocalHello,false);
            }
#endif
            NetworkServer.RegisterHandler<VoiceConsent>((c,m)=> {
                if(!members.ContainsKey(c.connectionId))return;
                PrivacyChanged(c,privacy.Update(c.connectionId,Time.unscaledTimeAsDouble,m));
            });
            NetworkServer.RegisterHandler<TextConsent>((c,m)=> {
                if(!members.ContainsKey(c.connectionId))return;
                PrivacyChanged(c,privacy.Update(c.connectionId,Time.unscaledTimeAsDouble,m));
            });
            NetworkServer.RegisterHandler<PeerFilter>((c,m)=> {
                if(!members.ContainsKey(c.connectionId))return;
                PrivacyChanged(c,privacy.Update(c.connectionId,Time.unscaledTimeAsDouble,m));
            });
            NetworkServer.RegisterHandler<CompanionRequest>((c,m)=> {
                if(!members.ContainsKey(c.connectionId) ||
                    !NetworkServer.connections.TryGetValue(c.connectionId,out var current) || current!=c)return;
                if(!companions.Request(c.connectionId,m,Time.unscaledTimeAsDouble))c.Disconnect();
            });
            NetworkServer.RegisterHandler<Pose>(ReceivePose);
            NetworkServer.RegisterHandler<ChatLine>(ReceiveChat);
            NetworkServer.RegisterHandler<VoiceFrame>(ReceiveVoice);
        }

        public override void OnStopServer()
        {
            // Companionship is scoped to one host. A replacement host requires
            // new consent even when the same two passengers reconnect.
            companions=null;
            roster=null;
            hostLabels.Reset();
            lastSequence.Clear();
            arrivalsAboard.Clear();
            Arrivals.Clear();
            privacy.Clear();
            base.OnStopServer();
        }

        void PrivacyChanged(NetworkConnectionToClient c,bool accepted)
        {
            companions.Tick(Time.unscaledTimeAsDouble,c.connectionId);
            if(!accepted)c.Disconnect();
        }

        void SendCompanion(int id,ulong user,CompanionNotice notice)
        {
            if(NetworkServer.active && members.TryGetValue(id,out var member) && member.user==user &&
                NetworkServer.connections.TryGetValue(id,out var recipient))recipient.Send(notice);
        }

        public bool Admitted {get;private set;}
        public override void OnClientConnect()
        {
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
            if(Game.LocalTest && !NetworkServer.active)
                NetworkClient.Send(new LocalRideHello {
                    version=RideScope.Current.Protocol,tokyo=Game.LocalTokyo
                });
#endif
            // Ready follows an accepted Welcome.
        }

        public override void OnServerReady(NetworkConnectionToClient connection)
        {
            if(members.ContainsKey(connection.connectionId))base.OnServerReady(connection);
        }

        bool Received(string kind)
        {
            // Keep the Welcome latch set until disconnect so another Welcome
            // cannot reopen a retired admission in the same receive batch.
            if(Admitted)return Game!=null && Game.AcceptingRideMessages;
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
            if(Game.LocalTest)Debug.Log("Shiosai prejoin • "+kind);
#endif
            return false;
        }

        public override void OnStartClient()
        {
            Admitted=false;
            LocalId=-1;
            LocalUser=0;
            NetworkClient.RegisterHandler<FullNotice>(_=>
            {
                if(!Admitted && !NetworkServer.active)Game.RoomAtCapacity();
            });
            NetworkClient.RegisterHandler<Welcome>(m=>
            {
                if(Admitted || m.sync.version!=RideScope.Current.Protocol || !ValidReading(m.anchor) ||
                    !SteamLobbyPolicy.ValidClock(m.sync.time,m.sync.railEpoch,m.sync.weather,m.sync.hour,m.sync.season) ||
                    !Game.AcceptWelcome(m))
                {
                    NetworkClient.Disconnect();
                    return;
                }
                LocalId=m.id;
                LocalUser=m.user;
                Admitted=true;
                base.OnClientConnect();
                Game.Sync(m.sync);
                bool recovering=Game.RecoveringSession;
                Game.Connected();
                if(!recovering && !NetworkServer.active && Game.InTokyo)Game.MeetOnArrival(m);
            });
            NetworkClient.RegisterHandler<ExclusionNotice>(m=>
            {
                if(!Received(nameof(ExclusionNotice)))return;
                if(m.token?.Length!=32 || !Game.Excluded.Merge(m.token))NetworkClient.Disconnect();
            });
            NetworkClient.RegisterHandler<RemovedNotice>(m=>{if(Received(nameof(RemovedNotice)))Game.RemovedByHost();});
            NetworkClient.RegisterHandler<Schedule>(m=>{if(Received(nameof(Schedule)))Game.Sync(m);});
            NetworkClient.RegisterHandler<Introduction>(m=>{if(Received(nameof(Introduction)))Game.Meet(m);});
            NetworkClient.RegisterHandler<Goodbye>(m=>{if(Received(nameof(Goodbye)))Game.Forget(m.id);});
            NetworkClient.RegisterHandler<CompanionNotice>(m=>{if(Received(nameof(CompanionNotice)))Game.ReceiveCompanion(m);});
            NetworkClient.RegisterHandler<ChatLine>(m=>{if(Received(nameof(ChatLine)))Game.ReadChat(m);});
            NetworkClient.RegisterHandler<VoiceFrame>(m=>{if(Received(nameof(VoiceFrame)))Game.Hear(m);});
            NetworkClient.RegisterHandler<Pose>(m=>{if(Received(nameof(Pose)))Game.See(m);});
            NetworkClient.RegisterHandler<SeatTaken>(m=>{if(Received(nameof(SeatTaken)))Game.RejectSeat(m.rejected);});
        }

        public override void OnServerConnect(NetworkConnectionToClient connection)
        {
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
            if(Game.LocalTest && connection.connectionId!=0)
            {
                connection.isAuthenticated=false;
                StartCoroutine(AwaitLocalHello(connection));
                return;
            }
#endif
            var info=Game.Identity(connection);
            if(info.user==0 && Game.WaitForMembership(connection))return;
            Admit(connection,info);
        }

#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
        System.Collections.IEnumerator AwaitLocalHello(NetworkConnectionToClient c)
        {
            yield return new WaitForSecondsRealtime(8);
            if(NetworkServer.active && !c.isAuthenticated &&
                NetworkServer.connections.TryGetValue(c.connectionId,out var current) && current==c)c.Disconnect();
        }

        void LocalHello(NetworkConnectionToClient c,LocalRideHello hello)
        {
            if(!Game.LocalTest || c.connectionId==0 || c.isAuthenticated || c.isReady ||
                !NetworkServer.connections.TryGetValue(c.connectionId,out var current) || current!=c)return;
            if(hello.tokyo!=Game.InTokyo || !RideScope.Current.MatchesLocal(hello.tokyo,hello.version))
            {
                Debug.Log("Shiosai denied • incompatible sample");
                c.Disconnect();
                return;
            }
            c.isAuthenticated=true;
            Admit(c,Game.Identity(c));
        }
#endif

        internal void RetryAdmission(NetworkConnectionToClient connection)
        {
            if(!NetworkServer.active || !NetworkServer.connections.TryGetValue(connection.connectionId,out var current) ||
                current!=connection || connection.isAuthenticated || connection.isReady)return;
            Admit(connection,Game.Identity(connection));
        }

        void Admit(NetworkConnectionToClient connection,Introduction info)
        {
            int id=connection.connectionId;
            if(!RideScope.Current.CanJoin(Game.InTokyo) || info.user==0 || Game.Excluded.Contains(Game.RoomId,info.user) ||
                id!=0 && Game.Excluded.Full) {connection.Disconnect(); return;}
            foreach(var member in members.Values)
                if(member.user==info.user){connection.Disconnect();return;}
            if(members.Count>=SteamLobbyPolicy.Capacity)
            {
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
                if(Game.LocalTest)Debug.Log("Shiosai denied • full id="+id);
#endif
                connection.Send(new FullNotice());
                StartCoroutine(DisconnectAfterNotice(connection));
                return;
            }
            byte spot=arrivalsAboard.Assign(id,Game.Network1980,JoinAnchor(Game.LocalPose()),Game.RailTime,
                Time.unscaledTime,positions,lastSeen,out var anchor);
            if(id!=0 && anchor.riding && spot==0){connection.Disconnect();return;}
#if !NSJ_STEAM_RELEASE && !NSJ_OTEMACHI_DEMO
            // The reliable Introduction goes to every passenger, including
            // the new client itself. Allocate only after admission checks.
            if(Game.LocalTest)info.name=hostLabels.Join(info.user);
#endif
            connection.isAuthenticated=true;
            if(id==0)host=info.user;
            connection.Send(new Welcome{id=id,user=info.user,host=host,exclusions=Game.Excluded.Snapshot(),
                sync=Game.ScheduleNow(),anchor=anchor,standingSpot=spot});
            foreach(var other in members.Values) connection.Send(other);
            members[id]=info;
            privacy.Join(id,info.user);
            SendMembers(info);
        }

        // Steam admission checks host/guest blocks before rendezvous. Share
        // only the host's navigation data, never a passenger snapshot. The
        // Shiosai guest starts independently and needs no position at all.
        public static Pose JoinAnchor(Pose host)=>host.route==0?new Pose{seat=-1}:new Pose {
            route=host.route,stop=host.stop,direction=host.direction,arrival=host.arrival,
            riding=host.riding,feet=host.feet,yaw=host.yaw,seat=-1
        };

        // Reliable introductions and moderation events also reach a passenger
        // whose Welcome is in flight. Never send them to a refused connection.
        void SendMembers<T>(T message) where T:struct,NetworkMessage
        {
            foreach(int id in members.Keys)
                if(NetworkServer.connections.TryGetValue(id,out var c))c.Send(message);
        }

        internal void RefreshSteamRoster(IRideDirectory directory,double now)
        {
            if(NetworkServer.active)roster?.Tick(directory,members.Values,now,SendIdentity);
        }

        static void SendIdentity(int id,Introduction peer)
        {
            // A revoked connection can remain in Mirror while it closes.
            if(NetworkServer.connections.TryGetValue(id,out var target) && target.isReady &&
                NetworkServer.connections.TryGetValue(peer.id,out var source) && source.isReady)
                target.Send(peer);
        }

        void Depart(int id)
        {
            if(!members.TryGetValue(id,out var departing))return;
            members.Remove(id);
            hostLabels.Leave(departing.user);
            privacy.Leave(id);
            // The returning passenger may request a fresh pairing. The
            // other passenger still observes the post-pair cooldown.
            companions?.Tick(Time.unscaledTimeAsDouble,id);
            arrivalsAboard.Release(id);
            positions.Remove(id);
            lastSeen.Remove(id);
            lastSequence.Remove(id);
            blockedUntil.Remove(id);
            moveAfter.Remove(id);
            if(NetworkServer.active)SendMembers(new Goodbye{id=id});
        }

        public override void OnServerDisconnect(NetworkConnectionToClient connection)
        {
            Arrivals.Forget(connection);
            Depart(connection.connectionId);
            base.OnServerDisconnect(connection);
        }

        public override void OnClientDisconnect()
        {
            LocalId=-1;
            LocalUser=0;
            Admitted=false;
            if(Game!=null)Game.Disconnected();
        }

        public void Remove(int id)
        {
            if(NetworkServer.active && id!=0 && members.TryGetValue(id,out var user)
                && NetworkServer.connections.TryGetValue(id,out var connection))
            {
                string token=RideExclusions.Fingerprint(Game.RoomId,user.user);
                connection.isReady=false;
                Depart(id);
                if(Game.Excluded.Merge(token))SendMembers(new ExclusionNotice{token=token});
                connection.Send(new RemovedNotice());
                StartCoroutine(DisconnectAfterNotice(connection));
            }
        }

        System.Collections.IEnumerator DisconnectAfterNotice(NetworkConnectionToClient c)
        {
            // A cooperative guest disconnects on receipt. Allow time for a
            // retransmission before forcibly closing the unadmitted socket.
            yield return new WaitForSecondsRealtime(3f);
            if(NetworkServer.active && NetworkServer.connections.TryGetValue(c.connectionId,out var current)
                && c==current)c.Disconnect();
        }

        public void Broadcast()
        {
            if(!NetworkServer.active || Time.unscaledTime<nextClock) return;
            nextClock=Time.unscaledTime+.45f;
            companions.Tick(Time.unscaledTimeAsDouble);
            NetworkServer.SendToAll(Game.ScheduleNow(),sendToReadyOnly:true);
            ExpirePositions(Time.unscaledTime);
        }

        void ExpirePositions(float now)
        {
            foreach(var pair in lastSeen)
                if(!CompanionLink.Fresh(pair.Value,now,false))positions.Remove(pair.Key);
        }

        bool SeatOccupied(Pose claim,float now)
        {
            // Mirror can deliver a claim before this frame's clock broadcast,
            // including the first frame after a stall. Use the same four-second
            // cutoff as the prompt even when the old pose is still in memory.
            foreach(var other in positions.Values)
                if(other.id!=claim.id && other.seat==claim.seat &&
                    lastSeen.TryGetValue(other.id,out float at) && CompanionLink.Fresh(at,now,false) &&
                    SameClaim(claim,other,Game.Network1980,Game.RailTime))return true;
            return false;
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
            if(lastSequence.TryGetValue(p.id,out uint previous) && !Newer(p.sequence,previous))return;
            if(Game.InTokyo)
            {
                if(!TokyoPresence.Valid(Game.Network1980,p,Game.RailTime))return;
                if(p.seat>=0 && SeatOccupied(p,Time.unscaledTime)){Reject(c,p);return;}
                Publish(p);
                return;
            }
            if(p.reading || p.ticket!=0 || p.route!=0 || p.seat < -1 || p.seat>=24 || Mathf.Abs(p.feet.y)>.05f)return;
            if(p.riding)
            {
                if(Mathf.Abs(p.feet.x)>1.2f||Mathf.Abs(p.feet.z)>8.5f)return;
            }
            else if(p.seat>=0 || p.feet.x < -29 || p.feet.x > -1.8f ||
                Mathf.Min(Mathf.Abs(p.feet.z),Mathf.Min(Mathf.Abs(p.feet.z-Line.Stops[1]),Mathf.Abs(p.feet.z-Line.Stops[2])))>24.2f) return;
            if(p.seat>=0)
            {
                if(Line.Reserved(p.seat) || SeatOccupied(p,Time.unscaledTime)){Reject(c,p);return;}
                p.feet=Line.Seat(p.seat);
            }
            Publish(p);
        }

        public static bool Newer(uint value,uint old)=>unchecked((int)(value-old))>0;

        // Tokyo seat claims use 1 and validated carriage coordinates. Shiosai
        // uses numbered seats (also including 1) and has no fold-out map.
        public static bool ValidReading(Pose p)=>!p.reading ||
            p.route!=0 && p.riding && p.seat==1 && !p.walking && !p.wave;

        public static bool SameClaim(Pose current,Pose rejected)=>SameClaim(current,rejected,null,0);

        internal static bool SameClaim(Pose current,Pose rejected,TokyoNetwork network,double now)
        {
            if(!current.riding || !rejected.riding || current.route!=rejected.route ||
                current.seat<0 || current.seat!=rejected.seat)return false;
            return current.route==0 || TokyoPresence.Conflict(network,current,rejected,now);
        }

        void Reject(NetworkConnectionToClient c,Pose p)
        {
            // A resolved denial must not become an accepted claim if a
            // duplicate arrives after the rightful occupant has stood up.
            lastSequence[p.id]=p.sequence;
            if(Accept(p.id,blockedUntil,.5f))c.Send(new SeatTaken{rejected=p});
        }

        void Publish(Pose p)
        {
            arrivalsAboard.Release(p.id);
            lastSeen[p.id]=Time.unscaledTime;
            lastSequence[p.id]=p.sequence;
            // Keep server seat arbitration authoritative even when passengers
            // cannot see each other. Never fan out coordinates to the room.
            positions[p.id]=p;
            foreach(int id in members.Keys)
                if(privacy.AllowsPose(p.id,id) && NetworkServer.connections.TryGetValue(id,out var observer) &&
                    observer.isReady)observer.Send(p,Channels.Unreliable);
        }

        void ReceiveChat(NetworkConnectionToClient c,ChatLine m)
        {
            if(!privacy.TryChatLine(c.connectionId,Time.unscaledTimeAsDouble) || !QuickChat.Normalize(ref m))return;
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
            if(!c.isReady || !privacy.TryVoiceFrame(m.id,Time.unscaledTimeAsDouble) ||
                m.bytes==null||m.bytes.Length==0||m.bytes.Length>4096
                || !positions.TryGetValue(m.id,out var sender)) return;

            float now=Time.unscaledTime;
            foreach(var other in positions.Values)
                if(privacy.AllowsVoice(m.id,other.id,lastSeen,now) && Game.WithinEarshot(sender,other) &&
                   NetworkServer.connections.TryGetValue(other.id,out var listener) && listener.isReady)
                    listener.Send(m,Channels.Unreliable);
        }
    }
}
