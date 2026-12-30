using System.Collections.Generic;
using System.Reflection;
using Mirror;
using NUnit.Framework;
using UnityEngine;
using Result=Shiosai.SteamArrivalQueue.Result;
using Stage=Shiosai.SteamLobbyFlow.Stage;

namespace Shiosai.Tests
{
    public sealed class SteamArrivalTests
    {
        // Mirror has passed the transport's authenticated Steam address to
        // OnServerConnect, but the host's lobby snapshot may still be old.
        sealed class Directory : IRideDirectory
        {
            public ulong Self {get;set;}=10;
            public ulong Owner {get;set;}=10;
            public readonly HashSet<ulong> Members=new(){10};
            public readonly List<bool> Readiness=new();
            public readonly HashSet<ulong> Listening=new();
            public ulong Override;
            public bool Contains(ulong user)=>Members.Contains(user);
            public ulong Identify(string address)=>Override!=0?Override:ulong.TryParse(address,out var user)?user:0;
            public string Address(ulong user)=>user.ToString();
            public bool Ready(ulong user)=>Listening.Contains(user);
            public void SetReady(bool ready)
            {
                Readiness.Add(ready);
                if(ready)Listening.Add(Self);
                else Listening.Remove(Self);
            }
            public bool Transfer(ulong user)=>false;
        }

        SteamArrivalQueue queue;
        Directory room;
        RideExclusions removed;
        HashSet<ulong> blocked;
        NetworkConnectionToClient guest;

        static NetworkConnectionToClient Socket(int id=1,string address="11")=>
            new(id,address){isAuthenticated=true};

        [SetUp]
        public void SetUp()
        {
            queue=new SteamArrivalQueue();
            room=new Directory();
            removed=new RideExclusions();
            blocked=new HashSet<ulong>();
            guest=Socket();
        }

        bool Begin(NetworkConnectionToClient client,double now=10)=>
            queue.Begin(client,room,500,removed,blocked.Contains,now);

        Result Poll(NetworkConnectionToClient client,double now=11,ulong lobby=500)=>
            queue.Poll(client,room,lobby,removed,blocked.Contains,now);

        [TestCase("removed")]
        [TestCase("recovery")]
        public void QueuedMessagesCannotChangeARetiredRideBeforeMirrorDisconnects(string reason)
        {
            // Dispatch real serialized messages through the registered client
            // handlers, without opening a socket or asking Steam for a name.
            Assert.IsFalse(NetworkClient.active || NetworkServer.active);
            if(Writer<Introduction>.write==null || Reader<Introduction>.read==null)
                typeof(Introduction).Assembly.GetType("Mirror.GeneratedNetworkCode",true)
                    .GetMethod("InitReadWriters").Invoke(null,null);
            // Edit Mode runs on the main thread. Restore Mirror's static
            // registrations even when a packet or an assertion fails.
            var handlers=(Dictionary<ushort,NetworkMessageDelegate>)typeof(NetworkClient)
                .GetField("handlers",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            var originals=new Dictionary<ushort,NetworkMessageDelegate>(handlers);
            var lookup=new Dictionary<ushort,System.Type>(NetworkMessages.Lookup);
            var root=new GameObject("Retired ride");
            root.SetActive(false);
            var game=root.AddComponent<Journey>();
            var client=root.AddComponent<RideSession>();
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            FieldInfo Field(string key)=>typeof(Journey).GetField(key,flags);
            void Set(string key,object value)=>Field(key).SetValue(game,value);
            void Deliver<T>(T message) where T:struct,NetworkMessage
            {
                var writer=new NetworkWriter();
                writer.Write(message);
                var reader=new NetworkReader(writer.ToArraySegment());
                handlers[NetworkMessageId<T>.Id](guest,reader,Channels.Reliable);
                Assert.AreEqual(0,reader.Remaining);
            }
            try
            {
                handlers.Clear();
                client.Game=game;
                Set("net",client);
                typeof(Journey).GetProperty("Silent").SetValue(game,true);
                client.OnStartClient();
                typeof(RideSession).GetProperty("Admitted").SetValue(client,true);
                Set("directory",room);
                Set("joinedOnce",true);
                Set("online",true);
                var flow=(SteamLobbyFlow)Field("room").GetValue(game);
                flow.Enter(Stage.Online,0);
                var chat=(Queue<string>)Field("lines").GetValue(game);
                var schedule=new Schedule{version=RideScope.Current.Protocol,time=20,weather=1};
                Deliver(schedule);
                Deliver(new Introduction{id=2,user=12});
                Deliver(new ChatLine{id=2,text="Earlier"});
                Assert.AreEqual(1,game.Weather);
                Assert.AreEqual(1,game.PeerCount);
                Assert.AreEqual(1,chat.Count);

                if(reason=="removed")
                {
                    Deliver(new RemovedNotice());
                    Assert.IsTrue(game.Online,"Transport teardown waits for the next update");
                    Assert.AreEqual(true,Field("pendingRemoval").GetValue(game));
                }
                else
                {
                    // BeginRecovery also runs synchronously on a failed host
                    // promotion while the local Mirror client is still alive.
                    game.Disconnected();
                    Assert.IsTrue(game.Recovering);
                }
                Assert.IsTrue(client.Admitted,"The Welcome latch still belongs to this socket");
                schedule.weather=3;
                Deliver(schedule);
                Deliver(new Introduction{id=3,user=13});
                Deliver(new ChatLine{id=3,text="Late"});
                Assert.AreEqual(1,game.Weather,"A queued schedule must not change the solo trip");
                Assert.AreEqual(reason=="removed"?1:0,game.PeerCount);
                Assert.AreEqual(reason=="removed"?1:0,chat.Count);
                client.OnClientDisconnect();
                Assert.IsFalse(client.Admitted);
                Assert.Zero(game.PeerCount);
                Assert.Zero(chat.Count);
                Assert.AreEqual(reason=="recovery"?1:0,flow.Retries);
            }
            finally
            {
                handlers.Clear();
                foreach(var entry in originals)handlers.Add(entry.Key,entry.Value);
                NetworkMessages.Lookup.Clear();
                foreach(var entry in lookup)NetworkMessages.Lookup.Add(entry.Key,entry.Value);
                Set("online",false);
                Set("directory",null);
                Object.DestroyImmediate(root);
            }
        }

        [TestCase("re-elected",true)]
        [TestCase("owner changed",false)]
        [TestCase("guest",false)]
        [TestCase("listener lost",false)]
        [TestCase("removed",false)]
        [TestCase("membership lost",false)]
        [TestCase("account changed",false)]
        [TestCase("recovering",false)]
        public void OnlyAStillListeningHostCanRestoreReadinessAfterAFastHandoff(string scenario,bool restore)
        {
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var root=new GameObject("Steam host re-election");
            root.SetActive(false);
            var game=root.AddComponent<Journey>();
            FieldInfo Field(string key)=>typeof(Journey).GetField(key,flags);
            void Set(string key,object value)=>Field(key).SetValue(game,value);
            void PollHost()=>typeof(Journey).GetMethod("RestoreListener",flags)
                .Invoke(game,new object[]{scenario!="listener lost"});
            try
            {
                typeof(Journey).GetProperty("Silent").SetValue(game,true);
                room.Members.UnionWith(new ulong[]{11,12});
                room.Listening.Add(10);
                var flow=(SteamLobbyFlow)Field("room").GetValue(game);
                flow.Enter(Stage.Online,0);
                Set("directory",room);
                Set("roomOwner",room.Owner);
                Set("lobby",new Steamworks.CSteamID(500));
                Set("steam",true);
                Set("online",true);
                Set("joinedOnce",true);
                // The outgoing host withdrew its listener in GiveHost. The
                // successor leaves before the original server sees a new owner.
                room.Owner=11;
                room.SetReady(false);
                if(scenario!="owner changed")
                {
                    room.Members.Remove(11);
                    room.Owner=10;
                }
                if(scenario=="guest")room.Self=12;
                ulong profile=room.Self;
                Set("steamAccount",new SteamAccountGate(profile,1,()=>(scenario=="account changed"?13UL:profile,1U)));
                if(scenario=="removed")game.RemovedByHost();
                if(scenario=="membership lost")room.Members.Remove(10);
                if(scenario=="recovering")flow.Recover(1);

                var arrival=new SteamLobbyFlow();
                if(restore)
                {
                    Assert.AreEqual(SteamLobbyFlow.Membership.Current,
                        flow.AssessMembership(room,10,true,blocked.Contains),"No host restart is scheduled.");
                    room.Self=12; // Guest's view of the same Steam lobby.
                    arrival.Enter(Stage.Joining,0);
                    Assert.IsTrue(arrival.AwaitFirstOwner(room,1));
                    Assert.AreEqual(SteamLobbyFlow.Readiness.Waiting,
                        arrival.FirstOwner(room,1,true,blocked.Contains,out _));
                    room.Self=10;
                }
                PollHost();
                PollHost();
                CollectionAssert.AreEqual(restore?new[]{false,true}:new[]{false},room.Readiness);
                if(!restore)return;
                Assert.AreEqual(Stage.Online,flow.State);
                room.Self=12;
                Assert.AreEqual(SteamLobbyFlow.Readiness.Ready,
                    arrival.FirstOwner(room,2,true,blocked.Contains,out var owner));
                Assert.AreEqual(10UL,owner);
                Assert.Zero(arrival.Retries);
            }
            finally
            {
                Set("steam",false);
                Set("online",false);
                Set("directory",null);
                Object.DestroyImmediate(root);
            }
        }

        [TestCase("owner changed",true)]
        [TestCase("transport lost",true)]
        [TestCase("ordinary guest",false)]
        [TestCase("member left",false)]
        [TestCase("account lost",false)]
        public void RecoveryRetiresOnlyTheFormerHostsOwnListener(string eventName,bool withdraw)
        {
            // Use the real disconnect and roster-driven shutdown paths with
            // an offline directory. The host may win the next election too.
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var root=new GameObject("Steam host succession");
            root.SetActive(false);
            var game=root.AddComponent<Journey>();
            void Set(string key,object value)=>typeof(Journey).GetField(key,flags).SetValue(game,value);
            void Call(string name)=>typeof(Journey).GetMethod(name,flags).Invoke(game,null);
            try
            {
                typeof(Journey).GetProperty("Silent").SetValue(game,true);
                room.Members.Add(11);
                room.Listening.Add(10);
                ulong profile=eventName=="ordinary guest"?11UL:10UL;
                Set("steamAccount",new SteamAccountGate(profile,1,()=>(eventName=="account lost"?12UL:profile,1U)));
                Set("directory",room);
                Set("roomOwner",room.Owner);
                Set("lobby",new Steamworks.CSteamID(500));
                Set("steam",true);
                Set("online",true);
                Set("joinedOnce",true);
                var flow=(SteamLobbyFlow)typeof(Journey).GetField("room",flags).GetValue(game);
                flow.Enter(Stage.Online,0);
                if(eventName=="owner changed")
                {
                    room.Owner=11;
                    Call("RetryConnection");
                }
                else
                {
                    if(eventName=="ordinary guest")room.Self=11;
                    if(eventName=="member left")room.Members.Remove(10);
                    game.Disconnected();
                }
                Call("StopTransport");
                Assert.AreEqual(withdraw?1:0,room.Readiness.Count);
                Assert.AreEqual(!withdraw,room.Ready(10));
                if(!withdraw)return;
                Assert.AreEqual(Stage.Recovering,flow.State);
                Assert.AreEqual(1,flow.Retries);

                // A new guest must wait for the re-elected host to publish
                // a listening socket instead of dialing the retired one.
                room.Self=11;
                room.Owner=10;
                var arrival=new SteamLobbyFlow();
                arrival.Enter(Stage.Joining,0);
                Assert.IsTrue(arrival.AwaitFirstOwner(room,1));
                Assert.AreEqual(SteamLobbyFlow.Readiness.Waiting,
                    arrival.FirstOwner(room,1,true,blocked.Contains,out _));
                room.Listening.Add(10);
                Assert.AreEqual(SteamLobbyFlow.Readiness.Ready,
                    arrival.FirstOwner(room,1.25,true,blocked.Contains,out ulong host));
                Assert.AreEqual(10UL,host);
            }
            finally
            {
                Set("steam",false);
                Set("online",false);
                Set("directory",null);
                Object.DestroyImmediate(root);
            }
        }

        [TestCase("replacement")]
        [TestCase("initial host")]
        [TestCase("removed")]
        [TestCase("membership lost")]
        [TestCase("account lost")]
        public void OnlyAnElectedMemberCanRetryAFailedSteamListener(string scenario)
        {
            // Mirror's local Welcome can succeed without a Steam listener.
            // Supply that result directly, with no native transport or lobby.
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var root=new GameObject("Listener failure");
            root.SetActive(false);
            var game=root.AddComponent<Journey>();
            FieldInfo Field(string key)=>typeof(Journey).GetField(key,flags);
            void Set(string key,object value)=>Field(key).SetValue(game,value);
            bool FailedBind()=>(bool)typeof(Journey).GetMethod("PublishHost",flags).Invoke(game,new object[]{false});
            try
            {
                typeof(Journey).GetProperty("Silent").SetValue(game,true);
                Set("directory",room);
                Set("roomOwner",room.Owner);
                Set("lobby",new Steamworks.CSteamID(500));
                Set("steam",true);
                var flow=(SteamLobbyFlow)Field("room").GetValue(game);
                if(scenario!="initial host")
                {
                    Set("joinedOnce",true);
                    flow.Enter(Stage.Online,0);
                    Assert.IsTrue(flow.Recover(1));
                }
                flow.Enter(Stage.Connecting,3);
                if(scenario=="removed")game.RemovedByHost();
                if(scenario=="membership lost")room.Members.Remove(room.Self);
                if(scenario=="account lost")Set("steamAccount",new SteamAccountGate(0,1,()=>default));

                double now=Time.unscaledTimeAsDouble;
                Assert.IsFalse(FailedBind());
                Assert.IsFalse(game.Online);
                if(scenario!="replacement")
                {
                    Assert.AreEqual(true,Field("pendingRemoval").GetValue(game));
                    Assert.IsEmpty(room.Readiness);
                    Assert.AreEqual(scenario=="initial host"?0:1,flow.Retries);
                    return;
                }
                Assert.AreEqual(false,Field("pendingRemoval").GetValue(game));
                CollectionAssert.AreEqual(new[]{false},room.Readiness);
                Assert.AreEqual(Stage.Recovering,flow.State);
                Assert.IsTrue(game.Recovering && game.SharedClock);
                Assert.AreSame(room,Field("directory").GetValue(game));
                Assert.That(flow.Deadline,Is.InRange(now+5,Time.unscaledTimeAsDouble+5));
                game.Disconnected(); // Local shutdown must not consume another retry.
                Assert.AreEqual(2,flow.Retries);
                Assert.IsTrue(flow.WaitForOwner(flow.Deadline));
                flow.Enter(Stage.Connecting,flow.Deadline);
                Assert.IsFalse(FailedBind());
                Assert.AreEqual(true,Field("pendingRemoval").GetValue(game));
                Assert.AreEqual(2,flow.Retries,"No third attempt");
                CollectionAssert.DoesNotContain(room.Readiness,true);
            }
            finally
            {
                Set("steam",false);
                Set("directory",null);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void SteamIntroductionsCarryIdentityButKeepDisplayNamesLocal()
        {
            // Boot the host with a simulated directory. ID zero never checks
            // a remote relationship. Guests use the in-memory block list so
            // this test needs neither a Steam client nor a live connection.
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var root=new GameObject("Steam introductions");
            root.SetActive(false);
            var game=root.AddComponent<Journey>();
            void Set(string field,object value)=>typeof(Journey).GetField(field,flags).SetValue(game,value);
            try
            {
                Set("directory",room);
                Set("roomOwner",room.Owner);
                var flow=(SteamLobbyFlow)typeof(Journey).GetField("room",flags).GetValue(game);
                flow.Enter(Stage.Connecting,1);
                Set("steam",true);
                var host=game.Identity(Socket(0));
                Set("steam",false);
                flow.Enter(Stage.Online,2);
                Set("online",true);
                room.Members.Add(11);
                var first=game.Identity(guest);
                var returning=game.Identity(Socket(7,"11"));

                if(Writer<Introduction>.write==null || Reader<Introduction>.read==null)
                    typeof(Introduction).Assembly.GetType("Mirror.GeneratedNetworkCode",true)
                        .GetMethod("InitReadWriters").Invoke(null,null);
                var output=new NetworkWriter();
                output.Write(host);
                output.Write(first);
                output.Write(returning);
                var local=returning;
                local.name=new RideLabels().Join(local.user);
                output.Write(local);
                var input=new NetworkReader(output.ToArraySegment());
                foreach(var expected in new[]{new Introduction{id=0,user=10},new Introduction{id=1,user=11},
                    new Introduction{id=7,user=11}})
                {
                    var received=input.Read<Introduction>();
                    Assert.AreEqual(expected.id,received.id);
                    Assert.AreEqual(expected.user,received.user);
                    Assert.IsNull(received.name);
                }
                Assert.AreEqual("P01",input.Read<Introduction>().name,"Local labels still round-trip");
                Assert.AreEqual(0,input.Remaining);
            }
            finally
            {
                Set("steam",false);
                Set("online",false);
                Set("directory",null);
                Object.DestroyImmediate(root);
            }
        }

        [TestCase("removed")]
        [TestCase("leaving")]
        [TestCase("account lost")]
        [TestCase("owner changed")]
        [TestCase("recovering")]
        public void AStaleRosterCannotAdmitGuestsAfterTheHostLosesAuthority(string eventName)
        {
            // Use the real immediate and deferred admission lookup. An
            // inactive Journey and synthetic directory need no Steam client.
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var root=new GameObject("Arrival after host loss");
            root.SetActive(false);
            var game=root.AddComponent<Journey>();
            void Set(string field,object value)=>typeof(Journey).GetField(field,flags).SetValue(game,value);
            try
            {
                Set("directory",room);
                Set("roomOwner",room.Owner);
                var flow=(SteamLobbyFlow)typeof(Journey).GetField("room",flags).GetValue(game);
                flow.Enter(Stage.Connecting,1);
                room.Members.Add(11);
                Assert.AreEqual(10UL,game.Identity(Socket(0)).user,"Host can start its own listener");
                Assert.AreEqual(0UL,game.Identity(guest).user,"An open socket alone cannot admit guests");
                flow.Enter(Stage.Online,2);
                Set("online",true);
                Assert.AreEqual(11UL,game.Identity(guest).user);
                var late=Socket(2,"12");
                Assert.IsTrue(Begin(late));
                room.Members.Add(12);
                Assert.AreEqual(Result.Verify,Poll(late));

                switch(eventName)
                {
                    case "removed":game.RemovedByHost();break;
                    case "leaving":Set("leaving",true);break;
                    case "account lost":Set("steamAccount",new SteamAccountGate(0,1,()=>default));break;
                    case "owner changed":room.Self=room.Owner=11;break;
                    case "recovering":Assert.IsTrue(flow.Recover(12));break;
                }
                Assert.AreEqual(0UL,game.Identity(late).user,"A successful poll only authorizes a fresh lookup");
                Assert.AreEqual(0UL,game.Identity(guest).user,"Immediate arrivals need the same gate");
            }
            finally
            {
                Set("online",false);
                Set("directory",null);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void LateMembershipAllowsExactlyOneNormalAdmissionAttempt()
        {
            Assert.IsTrue(Begin(guest));
            Assert.IsFalse(guest.isAuthenticated);
            Assert.IsFalse(guest.isReady);
            Assert.AreEqual(Result.Wait,Poll(guest));
            Assert.AreEqual(Result.Wait,Poll(guest,12));
            room.Members.Add(11);
            Assert.AreEqual(Result.Verify,Poll(guest,13.99));
            Assert.IsFalse(queue.Pending(guest));
            // The normal duplicate, exclusion and capacity checks still
            // have to run before the server can authenticate or send Welcome.
            Assert.IsFalse(guest.isAuthenticated);
            Assert.IsFalse(guest.isReady);
            Assert.AreEqual(Result.Refuse,Poll(guest,14));
        }

        [Test]
        public void RepeatedPollsOrDuplicateSocketsCannotExtendTheDeadline()
        {
            Assert.IsTrue(Begin(guest));
            Assert.AreEqual(Result.Wait,Poll(guest,13.5));
            Assert.IsFalse(Begin(guest,13.6));
            Assert.IsFalse(Begin(Socket(2),13.7));
            room.Members.Add(11);
            Assert.AreEqual(Result.Refuse,Poll(guest,14));
            Assert.IsFalse(queue.Pending(guest));
            Assert.IsFalse(guest.isAuthenticated);
        }

        [Test]
        public void AlreadyVisibleInvalidBlockedAndRemovedUsersNeverOccupyGraceSlots()
        {
            room.Members.Add(14);
            blocked.Add(15);
            Assert.IsTrue(removed.Merge(RideExclusions.Fingerprint(500,16)));
            Assert.IsFalse(Begin(Socket(0)));
            Assert.IsFalse(Begin(Socket(2,"invalid")));
            Assert.IsFalse(Begin(Socket(3,"10")));
            Assert.IsFalse(Begin(Socket(4,"14")));
            Assert.IsFalse(Begin(Socket(5,"15")));
            Assert.IsFalse(Begin(Socket(6,"16")));
            var admitted=Socket(7,"17");
            admitted.isReady=true;
            Assert.IsFalse(Begin(admitted));
            Assert.IsTrue(admitted.isReady);
            Assert.IsTrue(admitted.isAuthenticated);
            room.Owner=12;
            Assert.IsFalse(Begin(guest));
            room.Owner=10;
            Assert.IsTrue(Begin(guest));
        }

        [TestCase("block")]
        [TestCase("removal")]
        [TestCase("host left")]
        [TestCase("new owner")]
        [TestCase("new directory")]
        [TestCase("new lobby")]
        [TestCase("different account")]
        [TestCase("premature ready")]
        public void AuthorityAndSafetyAreCheckedAgainEvenWhenTheGuestBecomesVisible(string reason)
        {
            Assert.IsTrue(Begin(guest));
            switch(reason)
            {
                case "block":blocked.Add(11);break;
                case "removal":removed.Merge(RideExclusions.Fingerprint(500,11));break;
                case "host left":room.Members.Remove(10);break;
                case "new owner":room.Owner=12;room.Members.Add(12);break;
                case "new directory":room=new Directory();break;
                case "different account":room.Override=12;room.Members.Add(12);break;
                case "premature ready":guest.isReady=true;break;
            }
            room.Members.Add(11);
            Assert.AreEqual(Result.Refuse,Poll(guest,lobby:reason=="new lobby"?501UL:500UL));
            Assert.IsFalse(queue.Pending(guest));
            Assert.IsFalse(guest.isAuthenticated);
        }

        [Test]
        public void RecycledConnectionIdsAndLateCallbacksCannotResumeAnOldJoin()
        {
            var replacement=Socket(guest.connectionId,"12");
            Assert.IsTrue(Begin(guest));
            Assert.AreEqual(Result.Refuse,Poll(replacement));
            Assert.IsTrue(queue.Pending(guest));
            queue.Forget(guest);
            Assert.IsTrue(Begin(replacement));
            room.Members.Add(11);
            Assert.AreEqual(Result.Refuse,Poll(guest));
            Assert.AreEqual(Result.Wait,Poll(replacement));
            queue.Clear();
            room.Members.Add(12);
            Assert.AreEqual(Result.Refuse,Poll(replacement));
        }

        [Test]
        public void WaitingUsesOnlyTheTwoExtraTransportSlotsAndReleasesThemOnDeparture()
        {
            Assert.AreEqual(2,SteamArrivalQueue.Slots);
            var second=Socket(2,"12");
            var third=Socket(3,"13");
            Assert.IsTrue(Begin(guest));
            Assert.IsTrue(Begin(second));
            Assert.IsFalse(Begin(third));
            queue.Forget(second);
            Assert.IsTrue(Begin(third));
            Assert.AreEqual(Result.Refuse,Poll(guest,15));
            Assert.IsFalse(queue.Pending(guest));
            Assert.IsTrue(queue.Pending(third));
        }
    }
}
