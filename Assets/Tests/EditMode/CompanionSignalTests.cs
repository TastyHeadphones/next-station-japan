using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class CompanionSignalTests
    {
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        GameObject root;
        Journey game;
        object host;
        CompanionLink pair;
        TravelJournal journal;
        TokyoTrip trip;
        TransferTicket route;
        double start;

        FieldInfo Field(string name)=>typeof(Journey).GetField(name,Private);
        void Set(string name,object value)=>typeof(Journey).GetProperty(name).SetValue(game,value);
        void Peer(string name,object value)=>host.GetType().GetField(name).SetValue(host,value);
        void Age(float seconds)=>Peer("SeenAt",Time.unscaledTime-seconds);
        string HoldMessage=>(string)typeof(Journey).GetProperty("HoldMessage",Private).GetValue(game);

        [SetUp]
        public void SetUp()
        {
            // Exercise the real Journey queries without initializing the
            // scene, network, saved preferences or audio devices.
            root=new GameObject("Companion signal");
            root.SetActive(false);
            game=root.AddComponent<Journey>();
            var network=new TokyoNetwork(false);
            journal=new TravelJournal(network);
            Field("journal").SetValue(game,journal);
            Field("online").SetValue(game,true);
            Field("textEnabled").SetValue(game,true);
            Set("Network1980",network);
            Set("InTokyo",true);
            Set("Page",Page.Ride);
            route=journal.Tickets[10];
            trip=Origin(route);
            start=trip.RunStart;
            Set("Trip",trip);
            Set("CurrentTicket",new TransferRun(route,trip));
            host=System.Activator.CreateInstance(typeof(Journey).GetNestedType("Peer",BindingFlags.NonPublic),true);
            Peer("Info",new Introduction{id=0,user=202,name="P01"});
            ((IDictionary)Field("peers").GetValue(game)).Add(0,host);
            pair=(CompanionLink)Field("companion").GetValue(game);
            Assert.IsTrue(pair.Invite(0,202));
            Assert.IsTrue(pair.Apply(new CompanionNotice{peer=0,user=202,token=9,state=CompanionState.Sent}));
            Assert.IsTrue(pair.Apply(new CompanionNotice{peer=0,user=202,token=9,state=CompanionState.Paired}));
        }

        [TearDown]
        public void TearDown()=>Object.DestroyImmediate(root);

        static TokyoTrip Origin(TransferTicket t)
        {
            var train=new TokyoTrip(t.First,t.Origin,t.FirstDirection);
            train.SyncTo(t.First.Timetable.Offset(t.Origin,t.FirstDirection)+5);
            return train;
        }

        void Publish(int ordinal)
        {
            var pose=TokyoPresence.Describe(Origin(journal.Tickets[ordinal-1]));
            pose.ticket=(byte)ordinal;
            Peer("Pose",pose);
            Peer("Seen",true);
            Age(0);
        }

        void Use(Action action)
        {
            Assert.AreEqual(action,trip.Use());
            game.CurrentTicket.Observe(trip);
        }

        [Test]
        public void ExpireAtTheExactCutoffOnBothClocks()
        {
            // Guard against widened intermediate results on Mono.
            // Pin now here, then exercise the real queries on either side.
            foreach(float now in new[]{.17f,1.4f,30.3f,123456.4f})
            {
                Assert.IsTrue(CompanionLink.Fresh(now-1.49f,now,true));
                Assert.IsFalse(CompanionLink.Fresh(now-1.5f,now,true));
                Assert.IsTrue(CompanionLink.Fresh(now-1.5f,now,false));
                Assert.IsFalse(CompanionLink.Fresh(now-4f,now,false));
            }
        }

        [Test]
        public void OneCutoffForSharedTicketDoorAndBearingUntilAFreshUpdate()
        {
            Publish(11);
            Age(1.49f);
            Assert.IsFalse(game.CompanionSignalLost);
            Assert.AreEqual(DepartureCue.Board,game.Connection);
            Assert.AreEqual(PlatformCue.Board,game.TicketPlatform);
            Assert.AreEqual(11,game.CompanionTicket);
            Assert.AreEqual(2,game.TicketRiders(11));
            foreach(float age in new[]{1.5f,1.6f,6f})
            {
                Age(age);
                Assert.IsTrue(game.CompanionSignalLost);
                Assert.IsFalse(game.CompanionVisible);
                Assert.IsNull(game.CompanionStatusKey);
                Assert.AreEqual(0,game.ConnectionTrack);
                Assert.AreEqual(DepartureCue.None,game.Connection);
                Assert.AreEqual(0,game.CompanionTicket);
                Assert.AreEqual(0,game.HostTicket);
                Assert.AreEqual(1,game.TicketRiders(11));
                Assert.AreEqual(PlatformCue.Hold,game.TicketPlatform);
                Assert.AreEqual("pairSignal",HoldMessage);
                Assert.IsTrue(game.CanBoardSeparately);
                Assert.IsTrue(game.SuppressDoorPrompt);
            }
            Publish(11);
            Assert.IsFalse(game.CompanionSignalLost);
            Assert.AreEqual(11,game.HostTicket);
            Assert.AreEqual(DepartureCue.Board,game.Connection);
            Assert.IsFalse(game.SuppressDoorPrompt);
            Assert.IsFalse(game.CanBoardSeparately);
        }

        [Test]
        public void LostSignalCannotTrapThePassengerOrSuppressAScheduledExit()
        {
            Publish(11);
            Age(2);
            Use(Action.Board);
            Assert.IsFalse(game.CanBoardSeparately);
            Assert.IsTrue(game.SuppressDoorPrompt);
            Use(Action.Leave);
            Assert.IsTrue(game.SuppressDoorPrompt);
            Use(Action.Board);
            trip.SyncTo(start+route.First.Timetable.Duration(route.Origin,route.FirstDirection)+4);
            game.CurrentTicket.Observe(trip);
            Assert.AreEqual(TransferPhase.LeaveFirst,game.CurrentTicket.Phase);
            Assert.IsFalse(game.SuppressDoorPrompt);
            Assert.IsFalse(game.CanBoardSeparately);
            Use(Action.Leave);
            // The rapid uses a reversed local frame. KandaWalk preserves our
            // physical heading at the track change by rotating Yaw itself.
            trip.Yaw=-90;
            for(int i=0;i<36;i++)
            {
                trip.Walk(Vector2.up,.2f);
                game.CurrentTicket.Observe(trip);
            }
            Assert.AreEqual(TransferPhase.BoardSecond,game.CurrentTicket.Phase);
            Assert.AreEqual(-11.81f,trip.Kanda.Position.x,.01f);
            var clock=trip.Line.Timetable;
            trip.SyncTo(clock.Offset(trip.Index,trip.Direction)+clock.Interval*5+5);
            game.CurrentTicket.Observe(trip);
            Assert.AreEqual(Action.Board,trip.Prompt);
            Publish(11);
            Assert.AreEqual(DepartureCue.WaitHere,game.Connection);
            Assert.AreEqual("pairHold",HoldMessage);
            Assert.IsFalse(game.CanBoardSeparately);
            Age(1.5f);
            Assert.AreEqual(PlatformCue.Hold,game.TicketPlatform);
            Assert.AreEqual("pairSignal",HoldMessage);
            Assert.IsTrue(game.CanBoardSeparately);
            Assert.IsTrue(game.SuppressDoorPrompt);
            Assert.IsFalse(game.LetTrainPass);
            Assert.AreEqual(-1,game.CompanionArrival);
            Publish(11);
            Assert.AreEqual(DepartureCue.WaitHere,game.Connection);
            Assert.AreEqual("pairHold",HoldMessage);
            Assert.IsFalse(game.CanBoardSeparately);
        }

        [Test]
        public void NoLastMatchingTicketMeansNoBoardingHold()
        {
            Assert.IsTrue(game.CompanionSignalLost);
            Assert.IsFalse(game.SuppressDoorPrompt);
            Assert.IsFalse(game.CanBoardSeparately);
            Publish(2);
            Age(2);
            Assert.IsTrue(game.CompanionSignalLost);
            Assert.IsFalse(game.SuppressDoorPrompt);
            Assert.IsFalse(game.CanBoardSeparately);
            Assert.AreEqual(PlatformCue.Board,game.TicketPlatform);
            Publish(11);
            Peer("SeenAt",float.NegativeInfinity);
            Assert.IsFalse(game.SuppressDoorPrompt,"a blocked and invalidated location cannot hold a new pairing");
        }

        [TestCase("Blocked")]
        [TestCase("Muted")]
        [TestCase("online")]
        [TestCase("textEnabled")]
        [TestCase("unpaired")]
        [TestCase("left")]
        public void RevocationEndsTheWarningAndRestoresSoloPrompts(string reason)
        {
            Publish(11);
            Age(2);
            Assert.IsTrue(game.CompanionSignalLost);
            switch(reason)
            {
                case "online": case "textEnabled": Field(reason).SetValue(game,false); break;
                case "unpaired": pair.Clear(); break;
                case "left": game.Forget(0); break;
                default: Peer(reason,true); break;
            }
            Assert.IsFalse(game.CompanionSignalLost);
            Assert.AreEqual(0,game.CompanionTicket);
            Assert.AreEqual(DepartureCue.None,game.Connection);
            Assert.IsFalse(game.SuppressDoorPrompt);
            Assert.IsFalse(game.CanBoardSeparately);
            Assert.AreEqual(PlatformCue.Board,game.TicketPlatform);
        }

        [Test]
        public void RestoredSignalRequiresANewPreviewEvenForTheSameTicket()
        {
            Set("Page",Page.Together);
            Field("companionsOpen").SetValue(game,true);
            Publish(2);
            Assert.IsTrue(game.ViewCompanionTicket(2));
            Assert.IsTrue(game.CanStartTogether);
            Age(1.5f);
            Assert.IsFalse(game.CanStartTogether);
            Publish(2);
            Assert.AreEqual(2,game.CompanionTicket);
            Assert.IsFalse(game.CanStartTogether);
            Assert.AreSame(trip,game.Trip);
            Assert.AreSame(route,game.CurrentTicket.Ticket);
            Field("pairPreview").SetValue(game,null);
            Assert.IsTrue(game.ViewCompanionTicket(2));
            Assert.IsTrue(game.CanStartTogether);
        }
    }
}
