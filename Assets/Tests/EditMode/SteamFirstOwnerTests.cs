using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Steamworks;
using UnityEngine;
using Stage=Shiosai.SteamLobbyFlow.Stage;
using State=Shiosai.SteamLobbyFlow.Readiness;
using Membership=Shiosai.SteamLobbyFlow.Membership;

namespace Shiosai.Tests
{
    public sealed class SteamFirstOwnerTests
    {
        sealed class Directory : IRideDirectory
        {
            public ulong Owner {get;set;}=10;
            public ulong Self {get;set;}=11;
            public readonly HashSet<ulong> Members=new(){10,11};
            public readonly HashSet<ulong> Listening=new();
            public readonly List<ulong> Queries=new();
            public bool Contains(ulong user)=>Members.Contains(user);
            public bool Ready(ulong user)
            {
                Assert.AreEqual(Owner,user);
                Assert.AreNotEqual(Self,user);
                Assert.IsTrue(Members.Contains(user));
                Queries.Add(user);
                return Listening.Contains(user);
            }
            public ulong Identify(string address)=>0;
            public string Address(ulong user)=>throw new System.NotSupportedException();
            public void SetReady(bool ready)=>Assert.Fail("A new guest cannot publish readiness.");
            public bool Transfer(ulong user)=>throw new System.NotSupportedException();
        }

        SteamLobbyFlow flow;
        Directory lobby;
        HashSet<ulong> denied;

        [SetUp]
        public void SetUp()
        {
            flow=new SteamLobbyFlow();
            lobby=new Directory();
            denied=new HashSet<ulong>();
            flow.Enter(Stage.Joining,0);
            Assert.IsTrue(flow.AwaitFirstOwner(lobby,1));
        }

        void Poll(double time,State result,ulong target=0,bool idle=true)
        {
            Assert.AreEqual(result,flow.FirstOwner(lobby,time,idle,denied.Contains,out ulong owner));
            Assert.AreEqual(target,owner);
            Assert.AreEqual(0,flow.Retries,"A first join must not spend a recovery retry.");
        }

        void FirstDial()
        {
            lobby.Listening.Add(10);
            Poll(1,State.Ready,10);
            flow.Enter(Stage.Connecting,1);
            Assert.AreEqual(29,flow.Deadline);
        }

        void Reconnect()
        {
            FirstDial();
            flow.Enter(Stage.Online,2);
            Assert.IsTrue(flow.Recover(3));
            Assert.IsTrue(flow.Due(5));
            flow.Enter(Stage.Connecting,5);
            Assert.AreEqual(1,flow.Retries);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ChangedSteamFilterEvictsOldChatAndResolvesOnlyCurrentUnblockedNames(bool dictionary)
        {
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var root=new GameObject("Local text preferences");
            root.SetActive(false);
            var game=root.AddComponent<Journey>();
            FieldInfo Field(string name)=>typeof(Journey).GetField(name,flags);
            void Set(string name,object value)=>Field(name).SetValue(game,value);
            void Call(string name,params object[] args)=>typeof(Journey).GetMethod(name,flags).Invoke(game,args);
            try
            {
                typeof(Journey).GetProperty("Silent").SetValue(game,true);
                Set("lobby",new CSteamID(41));
                Set("directory",lobby);
                Set("roomOwner",lobby.Owner);
                Set("online",true);
                Set("steam",true);
                Set("checkOwnerAt",42d);
                var roster=(System.Collections.IDictionary)Field("peers").GetValue(game);
                object Add(int id,ulong user)
                {
                    var p=System.Activator.CreateInstance(typeof(Journey).GetNestedType("Peer",BindingFlags.NonPublic),true);
                    p.GetType().GetField("Info").SetValue(p,new Introduction{id=id,user=user,name="Old exemption"});
                    roster.Add(id,p);
                    lobby.Members.Add(user);
                    return p;
                }
                string Name(object p)=>((Introduction)p.GetType().GetField("Info").GetValue(p)).name;
                var host=Add(0,10);
                var blocked=Add(2,12);
                var vanished=Add(3,13);
                var missing=Add(4,14);
                var chat=(Queue<string>)Field("lines").GetValue(game);
                Call("RememberChat",13UL,"Old exemption   old text");
                Set("draft","Unsent");
                Set("lastChat",100f);
                var change=new PersonaStateChange_t {m_ulSteamID=99,
                    m_nChangeFlags=EPersonaChange.k_EPersonaChangeRelationshipChanged};
                Call("PersonaChanged",change);
                Assert.IsFalse((bool)Field("refreshSteamText").GetValue(game),"Unrelated account");
                change.m_ulSteamID=10;
                for(int i=0;i<2;i++)
                    if(dictionary)Call("SteamTextChanged");
                    else Call("PersonaChanged",change);
                Assert.AreEqual(0d,Field("checkOwnerAt").GetValue(game));
                // The same callback batch removed one member and blocked another.
                lobby.Members.Remove(13);
                blocked.GetType().GetField("Blocked").SetValue(blocked,true);
                var lookups=new List<ulong>();
                System.Func<CSteamID,string> lookup=id=>{
                    lookups.Add(id.m_SteamID);
                    return id.m_SteamID==14?"[unknown]":"<Current>\n";
                };
                System.Func<string,ulong,bool,string> filter=(text,user,name)=>{
                    Assert.AreEqual("Current",text);
                    Assert.IsTrue(name);
                    return "<Filtered> "+user;
                };
                Call("RefreshSteamText",lookup,filter);
                Assert.That(lookups,Is.EquivalentTo(new ulong[]{10,14}));
                Assert.AreEqual("Filtered 10",Name(host));
                foreach(var p in new[]{blocked,vanished,missing})Assert.AreEqual("Passenger",Name(p));
                Assert.IsEmpty(chat);
                Assert.AreEqual(0f,Field("lastChat").GetValue(game));
                Assert.AreEqual("Unsent",Field("draft").GetValue(game));
                Call("RememberChat",10UL,"New message");
                Call("RefreshSteamText",lookup,filter);
                Assert.AreEqual(2,lookups.Count,"Coalesce a batch, never poll names per frame");
                Assert.AreEqual(1,chat.Count);
                Call("ApplyFilter",blocked,false,false);
                Call("RefreshSteamText",lookup,filter);
                Assert.AreEqual("Filtered 12",Name(blocked));
                Assert.AreEqual("New message",chat.Peek());

                Call("RememberChat",12UL,"Former friend   exempt text");
                game.Forget(2);
                lobby.Members.Remove(12);
                change.m_ulSteamID=12;
                Call("PersonaChanged",change);
                Call("RefreshSteamText",lookup,filter);
                Assert.IsEmpty(chat,"A departed friend can lose their exemption");
                Call("RememberChat",12UL,"Older line");
                for(int i=0;i<5;i++)Call("RememberChat",10UL,"Current line");
                Call("PersonaChanged",change);
                Assert.IsFalse((bool)Field("refreshSteamText").GetValue(game),
                    "A sender no longer in either the roster or the history is irrelevant");
            }
            finally
            {
                Set("steam",false);
                Set("online",false);
                Set("directory",null);
                Object.DestroyImmediate(root);
            }
        }

        [TestCase("block",true)]
        [TestCase("block save failed",true)]
        [TestCase("host before introduction",true)]
        [TestCase("peer relationship",true)]
        [TestCase("outsider",false)]
        [TestCase("status only",false)]
        [TestCase("mute",false)]
        public void BlockedHostIsRecheckedBeforeTheNextGuestPose(string scenario,bool urgent)
        {
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var root=new GameObject("Host privacy change");
            root.SetActive(false);
            var game=root.AddComponent<Journey>();
            FieldInfo Field(string name)=>typeof(Journey).GetField(name,flags);
            void Set(string name,object value)=>Field(name).SetValue(game,value);
            void Call(string name,params object[] args)=>typeof(Journey).GetMethod(name,flags).Invoke(game,args);
            try
            {
                typeof(Journey).GetProperty("Silent").SetValue(game,true);
                flow=(SteamLobbyFlow)Field("room").GetValue(game);
                flow.Enter(Stage.Online,0);
                Set("lobby",new CSteamID(41));
                Set("directory",lobby);
                Set("roomOwner",lobby.Owner);
                Set("online",true);
                Set("joinedOnce",true);
                Set("steam",true);
                double due=Time.unscaledTimeAsDouble+1;
                Set("checkOwnerAt",due); // The normal roster check just ran.
                var blocks=(List<ulong>)Field("blockedUsers").GetValue(game);
                bool beforeIntro=scenario=="host before introduction";
                ulong user=scenario=="peer relationship"?12UL:lobby.Owner;
                object peer=null;
                if(!beforeIntro)
                {
                    lobby.Members.Add(user);
                    int id=user==lobby.Owner?0:3;
                    peer=System.Activator.CreateInstance(typeof(Journey).GetNestedType("Peer",BindingFlags.NonPublic),true);
                    peer.GetType().GetField("Info").SetValue(peer,new Introduction{id=id,user=user});
                    ((System.Collections.IDictionary)Field("peers").GetValue(game)).Add(id,peer);
                }
                if(scenario is "block" or "block save failed")
                {
                    bool saved=RidePrivacyChange.Block(blocks,user,true,()=>Call("ApplyFilter",peer,false,true),
                        _=>Assert.AreEqual(0d,Field("checkOwnerAt").GetValue(game),"Revocation precedes storage."),
                        ()=>{if(scenario=="block save failed")throw new PlayerPrefsException("test");});
                    Assert.AreEqual(scenario=="block",saved);
                }
                else if(scenario=="mute")Assert.IsTrue(game.SetMuted(0,true));
                else
                {
                    Call("PersonaChanged",new PersonaStateChange_t {
                        m_ulSteamID=scenario=="outsider"?99UL:user,
                        m_nChangeFlags=scenario=="status only"?EPersonaChange.k_EPersonaChangeStatus:
                            EPersonaChange.k_EPersonaChangeRelationshipChanged
                    });
                    if(beforeIntro)blocks.Add(user); // Simulate the relationship lookup below.
                }
                Assert.AreEqual(urgent?0d:due,Field("checkOwnerAt").GetValue(game));
                Assert.IsTrue(game.Online,"Never tear down the transport inside a callback.");
                // Use the fake directory and local block list only. This runs
                // the real poll and exit without dispatching Steam or sockets.
                Set("steam",false);
                Call("TickNetwork");
                bool leave=blocks.Contains(lobby.Owner);
                Assert.AreEqual(!leave,game.Online);
                Assert.AreEqual(leave?Stage.Idle:Stage.Online,flow.State);
                if(leave)Assert.AreEqual("soloAfterLoss",Field("status").GetValue(game));
            }
            finally
            {
                Set("steam",false);
                Set("online",false);
                Set("directory",null);
                Object.DestroyImmediate(root);
            }
        }

        [TestCase("inviting guest",false)]
        [TestCase("late sender",false)]
        [TestCase("former owner",false)]
        [TestCase("allowed guest",true)]
        [TestCase("anonymous link",true)]
        [TestCase("public",true)]
        [TestCase("recovery",true)]
        public void WelcomeRechecksTheInvitingPassengerBeforeReplacingASoloTicket(string scenario,bool admit)
        {
            // Use the actual admission method before the next TickNetwork.
            // An inactive Journey avoids initializing Steam, saves or audio.
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            FieldInfo Field(string name)=>typeof(Journey).GetField(name,flags);
            var root=new GameObject("Pending invitation");
            root.SetActive(false);
            var game=root.AddComponent<Journey>();
            void Set(string name,object value)=>typeof(Journey).GetProperty(name).SetValue(game,value);
            try
            {
                Set("Silent",true);
                var n=new TokyoNetwork(false);
                var ticket=TransferTickets.All(n)[1];
                var solo=new TokyoTrip(ticket.First,ticket.Origin,ticket.FirstDirection);
                var run=new TransferRun(ticket,solo);
                Assert.AreEqual(Action.Board,solo.Use());
                run.Observe(solo);
                Set("InTokyo",true);
                Set("Network1980",n);
                Set("Trip",solo);
                Set("CurrentTicket",run);
                Set("Clock",27d);
                game.Playing=true;
                var feet=solo.Feet;

                flow=(SteamLobbyFlow)Field("room").GetValue(game);
                double now=Time.unscaledTimeAsDouble;
                flow.Enter(Stage.Joining,now);
                Assert.IsTrue(flow.AwaitFirstOwner(lobby,now));
                lobby.Members.Add(12);
                lobby.Members.Add(13);
                if(scenario=="former owner")
                {
                    lobby.Owner=12;
                    lobby.Listening.Add(12);
                    Assert.AreEqual(State.Ready,flow.FirstOwner(lobby,now,true,denied.Contains,out _));
                    flow.Enter(Stage.Connecting,now);
                    Assert.IsTrue(flow.AwaitFirstOwner(lobby,now));
                    lobby.Members.Remove(12);
                    lobby.Owner=10;
                }
                lobby.Listening.Add(10);
                Assert.AreEqual(State.Ready,flow.FirstOwner(lobby,now,true,denied.Contains,out var owner));
                flow.Enter(Stage.Connecting,now);
                Field("lobby").SetValue(game,new CSteamID(41));
                Field("directory").SetValue(game,lobby);
                Field("roomOwner").SetValue(game,owner);
                Field("joinedOnce").SetValue(game,scenario=="recovery");
                ulong? sender=scenario switch {
                    "anonymous link" or "late sender"=>0UL,
                    "public" or "recovery"=>null,
                    "allowed guest"=>13UL,
                    _=>12UL
                };
                if(scenario=="late sender")
                {
                    Assert.IsTrue(SteamInvitePreview.SuppliesSender(41,sender,41,12));
                    sender=12;
                }
                Field("invitedBy").SetValue(game,sender);
                // The Steam host is permitted. A different member supplied the
                // invitation, and may no longer even be present at admission.
                ((List<ulong>)Field("blockedUsers").GetValue(game)).Add(12);
                bool tokyo=scenario!="inviting guest"; // also try replacing Tokyo with Shiosai
                Field("TokyoLobby").SetValue(game,tokyo);
                var anchor=tokyo?TokyoPresence.Describe(new TokyoTrip(n.Line("T"),0,1)):new Pose{seat=-1};
                var welcome=new Welcome{id=8,user=lobby.Self,host=owner,anchor=anchor,
                    sync=new Schedule{time=5,version=RideScope.Current.Protocol},
                    exclusions=RideExclusions.Fingerprint(41,99)};
                bool Accept()=>(bool)typeof(Journey).GetMethod("AcceptWelcome",flags).Invoke(game,new object[]{welcome});
                Assert.AreEqual(admit,Accept());
                var preview=(SteamInvitePreview)Field("invitePreview").GetValue(game);
                Assert.AreEqual(admit,preview.Begin(41,0,Time.unscaledTimeAsDouble+1),
                    "Only a blocked admission suppresses a senderless echo");
                preview.Clear();
                var exclusions=(RideExclusions)Field("Excluded").GetValue(game);
                Assert.AreEqual(admit,exclusions.Contains(41,99));
                if(admit)return;
                Assert.IsTrue((bool)Field("pendingRemoval").GetValue(game));
                // A synchronous disconnect must not begin another owner
                // election. This exercises the Steam branch with a fake lobby.
                Field("steam").SetValue(game,true);
                try {game.Disconnected();}
                finally {Field("steam").SetValue(game,false);}
                Assert.AreEqual(Stage.Connecting,flow.State);
                Assert.IsFalse(game.Recovering);
                Assert.IsFalse(game.Online);
                Assert.IsTrue(game.InTokyo);
                Assert.AreSame(run,game.CurrentTicket);
                Assert.AreEqual(TransferPhase.RideFirst,run.Phase);
                Assert.AreSame(solo,game.Trip);
                Assert.AreEqual(feet,solo.Feet);
                Assert.AreEqual(27d,game.Clock);
            }
            finally {Object.DestroyImmediate(root);}
        }

        [Test]
        public void EntryAfterTheJoinDeadlineCannotBeginAnotherOwnerWindow()
        {
            flow.Enter(Stage.Idle,2);
            flow.Enter(Stage.Joining,3);
            lobby.Listening.Add(lobby.Owner);
            Assert.IsFalse(flow.AwaitFirstOwner(lobby,19));
            Assert.AreEqual(Stage.Joining,flow.State);
            Assert.IsTrue(flow.Due(19));
            Poll(19,State.Unavailable);
            Assert.IsEmpty(lobby.Queries);
        }

        [Test]
        public void LateWelcomeAndItsDisconnectCannotRestartAnExpiredFirstDial()
        {
            FirstDial();
            Assert.IsTrue(flow.CanAdmit(28.999));
            Assert.IsFalse(flow.CanAdmit(29));
            Assert.IsFalse(flow.CanAdmit(59));
            Assert.IsFalse(flow.AwaitFirstOwner(lobby,59));
            Assert.AreEqual(Stage.Connecting,flow.State);
            Assert.IsTrue(flow.Due(59));
            Assert.AreEqual(0,flow.Retries);
        }

        [Test]
        public void ReadyOwnerCannotReopenAnExpiredRecoveryWindow()
        {
            FirstDial();
            flow.Enter(Stage.Online,2);
            Assert.IsFalse(flow.CanAdmit(2));
            Assert.IsTrue(flow.Recover(3));
            Assert.IsFalse(flow.RecoveryExpired(16.999));
            Assert.IsTrue(flow.WaitForOwner(16.999));
            Assert.IsTrue(flow.Due(17));
            Assert.IsTrue(flow.RecoveryExpired(17));
            Assert.IsTrue(flow.RecoveryExpired(90));
            Assert.IsFalse(flow.WaitForOwner(90));
            flow.Enter(Stage.Idle,90);
            Assert.IsFalse(flow.RecoveryExpired(90));
        }

        [Test]
        public void RosterDepartureBeforeElectionDuringReconnectUsesTheRemainingRetry()
        {
            Reconnect();
            lobby.Members.Remove(10); // Steam still names 10 as owner.
            Assert.AreEqual(Membership.Retry,flow.AssessMembership(lobby,10,true,denied.Contains));
            Assert.IsTrue(flow.Recover(6));
            Assert.AreEqual(2,flow.Retries);
            Assert.IsFalse(flow.Due(10.99));
            Assert.IsTrue(flow.WaitForOwner(11));
            lobby.Owner=12;
            lobby.Members.Add(12);
            lobby.Listening.Add(12);
            Assert.IsTrue(flow.Due(11.25));
            flow.Enter(Stage.Connecting,11.25);
            Assert.AreEqual(Membership.Current,flow.AssessMembership(lobby,12,true,denied.Contains));
            lobby.Members.Remove(12);
            Assert.AreEqual(Membership.Retry,flow.AssessMembership(lobby,12,true,denied.Contains));
            Assert.IsFalse(flow.Recover(12),"A second departure must not add a third retry.");
        }

        [TestCase("removed")]
        [TestCase("blocked")]
        [TestCase("blocked successor")]
        public void AStaleRosterCannotOverrideLossOfMembershipOrConsent(string reason)
        {
            Reconnect();
            lobby.Members.Remove(10);
            if(reason=="removed")lobby.Members.Remove(lobby.Self);
            else
            {
                if(reason=="blocked successor")lobby.Owner=12;
                denied.Add(lobby.Owner);
            }
            Assert.AreEqual(Membership.Lost,flow.AssessMembership(lobby,10,true,denied.Contains));
        }

        [Test]
        public void FirstDialAndOnlineElectionKeepTheirExistingRetryRules()
        {
            FirstDial();
            lobby.Members.Remove(10);
            Assert.AreEqual(Membership.Lost,flow.AssessMembership(lobby,10,false,denied.Contains));
            Assert.AreEqual(Membership.Retry,flow.AssessMembership(lobby,10,true,denied.Contains));
            Assert.IsTrue(flow.AwaitFirstOwner(lobby,2));
            lobby.Owner=12;
            lobby.Members.Add(12);
            lobby.Listening.Add(12);
            Poll(2,State.Ready,12);
            flow.Enter(Stage.Connecting,2);
            flow.Enter(Stage.Online,3);
            lobby.Owner=0;
            Assert.AreEqual(Membership.Retry,flow.AssessMembership(lobby,12,true,denied.Contains));
            lobby.Owner=lobby.Self;
            Assert.AreEqual(Membership.Retry,flow.AssessMembership(lobby,12,true,denied.Contains));
            Assert.AreEqual(Membership.Current,flow.AssessMembership(lobby,lobby.Self,true,denied.Contains));
        }

        [Test]
        public void EntryBeforeElectionOrListeningWaitsForTheConfirmedLiveOwner()
        {
            Assert.AreEqual(Stage.WaitingOwner,flow.State);
            Assert.IsTrue(flow.Pending);
            Assert.IsFalse(flow.CanOfferInvitation);
            lobby.Owner=0;
            Poll(1,State.Waiting);
            lobby.Owner=12;
            Poll(1.25,State.Waiting);
            lobby.Members.Add(12);
            Poll(1.5,State.Waiting);
            Assert.AreEqual(1,lobby.Queries.Count);
            lobby.Listening.Add(12);
            Poll(1.6,State.Waiting); // no busy polling
            Poll(1.75,State.Waiting,idle:false);
            Assert.AreEqual(1,lobby.Queries.Count);
            Poll(2,State.Ready,12);
        }

        [Test]
        public void ReadyFromTheFormerOwnerCannotOpenTheNewOwnersSocket()
        {
            Poll(1,State.Waiting);
            lobby.Owner=12;
            lobby.Members.Add(12);
            lobby.Listening.Add(10);
            Poll(1.25,State.Waiting);
            lobby.Listening.Add(12);
            Poll(1.5,State.Ready,12);
        }

        [Test]
        public void DisconnectBeforeTheElectionWaitsForOneDifferentHostAndPreservesRecovery()
        {
            FirstDial();
            Assert.IsTrue(flow.AwaitFirstOwner(lobby,3));
            Poll(3,State.Waiting); // old host still named and marked ready
            Assert.AreEqual(1,lobby.Queries.Count);
            lobby.Members.Remove(10);
            Poll(3.25,State.Waiting);
            lobby.Owner=0;
            Poll(5.5,State.Waiting);
            lobby.Owner=12;
            lobby.Members.Add(12);
            Poll(6,State.Waiting);
            lobby.Listening.Add(12);
            Poll(6.25,State.Ready,12);
            flow.Enter(Stage.Connecting,6.25);
            lobby.Owner=13;
            Assert.IsFalse(flow.AwaitFirstOwner(lobby,7),"No chain of automatic redials.");
            flow.Enter(Stage.Online,8);
            Assert.IsTrue(flow.Recover(9));
            Assert.AreEqual(1,flow.Retries);
            Assert.AreEqual(11,flow.Deadline);
            Assert.IsTrue(flow.WaitForOwner(11));
        }

        [Test]
        public void RefusalFromTheSameOwnerNeverDialsAgain()
        {
            FirstDial();
            Assert.IsTrue(flow.AwaitFirstOwner(lobby,3));
            Poll(3,State.Waiting);
            Poll(4.75,State.Waiting);
            Poll(5,State.Unavailable);
            Assert.AreEqual(1,lobby.Queries.Count);
        }

        [Test]
        public void AStalledElectionHasOneDeadlineEvenIfOwnersKeepChanging()
        {
            for(int i=0;i<48;i++)
            {
                lobby.Owner=(ulong)(50+i);
                lobby.Members.Add(lobby.Owner);
                Poll(1+i*.25,State.Waiting);
                Assert.IsFalse(flow.AwaitFirstOwner(lobby,1+i*.25));
            }
            lobby.Listening.Add(lobby.Owner);
            Poll(13,State.Timeout);
        }

        [TestCase("blocked")]
        [TestCase("elected self")]
        [TestCase("lost membership")]
        [TestCase("invalid self")]
        public void NoNewSocketAfterConsentOrMembershipIsLost(string reason)
        {
            Poll(1,State.Waiting);
            switch(reason)
            {
                case "blocked":denied.Add(lobby.Owner);break;
                case "elected self":lobby.Owner=lobby.Self;break;
                case "lost membership":lobby.Members.Remove(lobby.Self);break;
                case "invalid self":lobby.Self=0;break;
            }
            lobby.Listening.Add(lobby.Owner);
            Poll(1.25,State.Unavailable);
            Assert.AreEqual(1,lobby.Queries.Count);
        }

        [Test]
        public void CancellationAndAReplacementLobbyDiscardTheOldOwnerAndDeadline()
        {
            FirstDial();
            var replacement=new Directory();
            Assert.IsFalse(flow.AwaitFirstOwner(replacement,2));
            Assert.IsTrue(flow.AwaitFirstOwner(lobby,2));
            int generation=flow.Generation;
            flow.Enter(Stage.Idle,2.1);
            Assert.IsFalse(flow.Pending);
            Assert.IsFalse(flow.Current(Stage.WaitingOwner,generation));
            Poll(3,State.Unavailable);
            flow.Enter(Stage.Joining,20);
            Assert.IsTrue(flow.AwaitFirstOwner(replacement,21));
            Poll(21,State.Unavailable);
            lobby=replacement;
            lobby.Listening.Add(10);
            Poll(21,State.Ready,10);
        }

        [TestCase(Stage.Creating)]
        [TestCase(Stage.Browsing)]
        [TestCase(Stage.Idle)]
        [TestCase(Stage.Online)]
        [TestCase(Stage.Recovering)]
        public void OnlyTheFirstGuestDialCanAwaitASuccessor(Stage stage)
        {
            FirstDial();
            flow.Enter(stage,2);
            Assert.IsFalse(flow.AwaitFirstOwner(lobby,3));
            flow.Enter(Stage.Connecting,4);
            Assert.IsFalse(flow.AwaitFirstOwner(lobby,5));
        }
    }
}
