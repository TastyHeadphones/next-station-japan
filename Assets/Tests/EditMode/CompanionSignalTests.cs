using System.Collections;
using System.Collections.Generic;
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

        // Match See's pre-publication ordering without a remote renderer:
        // the last onboard packet must still be fresh at the exit packet.
        void ReceiveArrival(Pose next)
        {
            typeof(Journey).GetMethod("SeeArrival",Private).Invoke(game,new[]{host,(object)next});
            Peer("Pose",next);
            Peer("Seen",true);
            Age(0);
        }

        Pose ArriveAtKanda()
        {
            Use(Action.Board);
            trip.SyncTo(start+route.First.Timetable.Duration(route.Origin,route.FirstDirection)+4);
            game.CurrentTicket.Observe(trip);
            Use(Action.Leave);
            trip.Yaw=-90;
            for(int i=0;i<36;i++)
            {
                trip.Walk(Vector2.up,.2f);
                game.CurrentTicket.Observe(trip);
            }
            Assert.AreEqual(TransferPhase.BoardSecond,game.CurrentTicket.Phase);
            var clock=route.Second.Timetable;
            double departure=clock.Offset(trip.Index,trip.Direction)+clock.Interval*5;
            trip.SyncTo(departure+5);
            game.CurrentTicket.Observe(trip);
            Use(Action.Board);
            double now=departure+clock.Duration(route.SecondHub,route.SecondDirection)+4;
            Set("Clock",now);
            trip.SyncTo(now);
            game.CurrentTicket.Observe(trip);
            Assert.AreEqual(TransferPhase.LeaveSecond,game.CurrentTicket.Phase);
            Assert.AreEqual("神田",trip.Stop.Name);
            var aboard=TokyoPresence.Describe(trip);
            aboard.ticket=(byte)route.Ordinal;
            ReceiveArrival(aboard);
            var other=new TokyoTrip(route.Second,route.Destination,trip.Direction);
            other.SyncTo(now);
            Assert.AreEqual(Action.Board,other.Use());
            Assert.AreEqual(Action.Leave,other.Use());
            return TokyoPresence.Describe(other);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ArrivalRequiresBothExitsAndCannotResumeFromAStalePlatformPacket(bool friendFirst)
        {
            var exit=ArriveAtKanda();
            if(friendFirst)
            {
                ReceiveArrival(exit);
                Assert.AreEqual(DepartureCue.GetOff,game.Connection);
                Assert.AreEqual("pairOutside",game.CompanionStatusKey);
                Use(Action.Leave);
            }
            else
            {
                Use(Action.Leave);
                Assert.AreEqual("pairRiding",game.CompanionStatusKey);
                ReceiveArrival(exit);
            }
            Assert.AreEqual(TransferPhase.Complete,game.CurrentTicket.Phase);
            Assert.AreEqual("pairReady",game.CompanionStatusKey);
            Assert.IsFalse(game.ArrivalPortrait,"The hidden model cannot be in a photo.");
            ReceiveArrival(exit);
            Assert.AreEqual("pairReady",game.CompanionStatusKey);
            Age(1.6f);
            Assert.IsTrue(game.CompanionSignalLost);
            Assert.IsNull(game.CompanionStatusKey);
            ReceiveArrival(exit);
            Assert.IsFalse(game.CompanionSignalLost);
            Assert.IsNull(game.CompanionStatusKey,"A platform update cannot replay the earlier exit.");
        }

        [Test]
        public void ReboardingAfterTheStampCannotReuseTheArrival()
        {
            var exit=ArriveAtKanda();
            Use(Action.Leave);
            ReceiveArrival(exit);
            Assert.AreEqual("pairReady",game.CompanionStatusKey);
            var observe=typeof(Journey).GetMethod("ObserveTicket",Private);
            foreach(var action in new[]{Action.Board,Action.Leave})
            {
                Assert.AreEqual(action,trip.Use());
                observe.Invoke(game,null);
                Assert.IsNull(game.CompanionStatusKey);
                Assert.AreEqual(DepartureCue.None,game.Connection);
                Assert.AreEqual(TransferPhase.Complete,game.CurrentTicket.Phase);
            }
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
        public void TrackFiveDisplaysSoloChoiceUntilTheOtherDoorReportsAgain()
        {
            route=journal.Tickets[1];
            trip=Origin(route);
            Set("Trip",trip);
            Set("CurrentTicket",new TransferRun(route,trip));
            Use(Action.Board);
            trip.SyncTo(trip.RunStart+route.First.Timetable.Duration(route.Origin,route.FirstDirection)+5);
            game.CurrentTicket.Observe(trip);
            Use(Action.Leave);
            Assert.AreEqual(TransferPhase.Walk,game.CurrentTicket.Phase);
            var hub=trip.Hub;
            void Walk(float x,float z)
            {
                Vector3 step=new Vector3(x,hub.Position.y,z)-hub.Position;
                trip.Yaw=Mathf.Atan2(step.x,step.z)*Mathf.Rad2Deg-hub.Bearing;
                int ticks=Mathf.CeilToInt(step.magnitude/.17f);
                for(int i=0;i<ticks;i++)
                {
                    trip.Walk(Vector2.up,step.magnitude/ticks);
                    game.CurrentTicket.Observe(trip);
                }
            }
            Walk(205.88f,hub.Position.z);
            Walk(205.88f,183);
            Walk(172,183);
            Walk(30,183);
            Walk(30,96);
            Walk(.61f,96);
            Walk(.61f,75.7f);
            Walk(3.52f,75.7f);
            Walk(3.52f,67.67f);
            Assert.AreEqual(TransferPhase.BoardSecond,game.CurrentTicket.Phase);
            Assert.AreEqual(5,game.CurrentTicket.BoardingTrack);

            // The local doors open before we receive the host's next pose.
            double arrival=trip.RunStart+trip.Line.Timetable.Interval;
            trip.SyncTo(arrival-10);
            var peer=TokyoPresence.Describe(trip);
            peer.feet.z=72.33f;
            peer.ticket=2;
            Assert.IsTrue(TokyoPresence.OnPlatform(game.Network1980,peer));
            Peer("Pose",peer);
            Peer("Seen",true);
            Age(0);
            Assert.AreEqual(PlatformCue.Arriving,game.TicketPlatform);
            trip.SyncTo(arrival+3);
            Age(13);
            Assert.IsFalse(TokyoPresence.SameTrain(TokyoPresence.Describe(trip),peer));
            Assert.AreEqual(Action.Board,trip.Prompt);
            Assert.IsTrue(game.CompanionSignalLost);
            Assert.IsNull(game.CompanionStatusKey);
            Assert.IsTrue(game.CanBoardSeparately);
            Assert.IsTrue(game.SuppressDoorPrompt);
            Assert.AreEqual(PlatformCue.Hold,game.TicketPlatform);

            peer.arrival=arrival;
            Peer("Pose",peer);
            Age(0);
            Assert.IsTrue(TokyoPresence.SameTrain(TokyoPresence.Describe(trip),peer));
            Assert.IsFalse(game.CompanionSignalLost);
            Assert.AreEqual("pairReady",game.CompanionStatusKey);
            Assert.AreEqual(5,game.ConnectionTrack);
            Assert.AreEqual(DepartureCue.Board,game.Connection);
            Assert.AreEqual(PlatformCue.Board,game.TicketPlatform);
            Assert.IsFalse(game.CanBoardSeparately);
            Assert.IsFalse(game.SuppressDoorPrompt);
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

        Pose OccupiedBench()
        {
            Use(Action.Board);
            Set("Clock",start+5);
            trip.Yaw=0;
            trip.Feet=new Vector3(.25f,0,trip.Line.Centre(0));
            Assert.AreEqual(Action.Sit,trip.Prompt);
            var seat=TokyoPresence.Describe(trip);
            seat.feet.x=.988f;
            seat.seat=1;
            Assert.IsTrue(TokyoPresence.Valid(game.Network1980,seat,game.RailTime));
            Peer("Pose",seat);
            Peer("Seen",true);
            Peer("Visible",true);
            Age(0);
            return seat;
        }

        [TestCase("stand")]
        [TestCase("leave")]
        [TestCase("disconnect")]
        public void VisibleOccupiedSeatNeverStartsASitAndBecomesUsableWhenVacated(string reason)
        {
            var seat=OccupiedBench();
            pair.Clear();
            var feet=trip.Feet;
            var ticket=game.CurrentTicket;
            Assert.AreEqual(Action.None,game.TokyoPrompt(out var alignment));
            Assert.IsNull(alignment);
            Assert.AreEqual(Action.None,game.UseTokyoAction());
            Assert.AreEqual("seatBusy",Field("notice").GetValue(game));
            Assert.AreEqual(feet,trip.Feet);
            Assert.IsFalse(trip.Seated);
            Assert.AreSame(ticket,game.CurrentTicket);
            if(reason=="disconnect")game.Forget(0);
            else
            {
                seat.seat=-1;
                seat.feet.x=0;
                if(reason=="leave")
                {
                    var walker=Origin(route);
                    seat=TokyoPresence.Describe(walker);
                }
                Peer("Pose",seat);
            }
            Assert.AreEqual(Action.Sit,game.TokyoPrompt(out alignment));
            Assert.IsNull(alignment);
            Assert.AreEqual(Action.Sit,game.UseTokyoAction());
            Assert.IsTrue(trip.Seated);
            Assert.AreEqual(feet.z,trip.Feet.z);
            Assert.AreEqual(Action.Stand,game.TokyoPrompt(out _));
            Assert.AreEqual(Action.Stand,game.UseTokyoAction());
        }

        [TestCase("hidden")]
        [TestCase("blocked")]
        [TestCase("stale")]
        [TestCase("other side")]
        [TestCase("next service")]
        [TestCase("other direction")]
        [TestCase("room closed")]
        public void UnavailableOrUnrelatedSeatClaimsNeverLeakIntoLocalPrompts(string reason)
        {
            var seat=OccupiedBench();
            pair.Clear();
            switch(reason)
            {
                case "hidden":Peer("Visible",false);break;
                case "blocked":Peer("Blocked",true);break;
                case "stale":Age(4);break;
                case "other side":seat.feet.x=-seat.feet.x;break;
                case "next service":seat.arrival+=trip.Line.Timetable.Interval;break;
                case "other direction":seat.direction=(sbyte)-seat.direction;break;
                case "room closed":trip.LeaveGroup();break;
            }
            Peer("Pose",seat);
            Assert.AreEqual(Action.Sit,game.TokyoPrompt(out var alignment));
            Assert.IsNull(alignment);
            Assert.AreEqual(Action.Sit,game.UseTokyoAction());
        }

        [Test]
        public void BusySeatRechecksAtInputAndRebasesAtArrival()
        {
            var seat=OccupiedBench();
            Peer("Visible",false);
            Assert.AreEqual(Action.Sit,game.TokyoPrompt(out _));
            Peer("Visible",true);
            seat.reading=true;
            Peer("Pose",seat);
            Assert.AreEqual(Action.None,game.UseTokyoAction());
            double arrival=trip.RunStart+trip.Line.Timetable.Duration(trip.Index,trip.Direction);
            trip.SyncTo(arrival+.08);
            Set("Clock",arrival+.08);
            Assert.IsFalse(TokyoPresence.SameTrain(TokyoPresence.Describe(trip),seat));
            Assert.AreEqual(Action.None,game.TokyoPrompt(out _));
            Assert.AreEqual(Action.None,game.UseTokyoAction());
            Age(1.6f);
            Assert.IsTrue(game.CompanionSignalLost);
            Assert.AreEqual(Action.None,game.TokyoPrompt(out _),"body is still visible");
            Age(4);
            Assert.AreEqual(Action.Sit,game.TokyoPrompt(out _));
        }

        [Test]
        public void SitBesideRechecksEachVisibleClaimAndNeverShiftsASeatedPlayer()
        {
            Use(Action.Board);
            Set("Clock",start+5);
            // Ticket 11, JB car 0. The middle bench is clear of regulars.
            float middle=trip.Line.Centre(0);
            trip.Yaw=0;
            trip.Feet=new Vector3(.25f,0,middle+.40f);
            var friend=TokyoPresence.Describe(trip);
            friend.seat=1;
            friend.feet=new Vector3(.988f,0,middle);
            Assert.That(TokyoPresence.Valid(game.Network1980,friend,game.RailTime));
            var peers=(IDictionary)Field("peers").GetValue(game);
            void Seat(int id,float offset)
            {
                var p=friend;
                p.id=id;
                p.feet.z+=offset;
                Assert.That(TokyoPresence.Valid(game.Network1980,p,game.RailTime));
                var peer=System.Activator.CreateInstance(host.GetType(),true);
                void Put(string key,object value)=>peer.GetType().GetField(key).SetValue(peer,value);
                Put("Info",new Introduction{id=id,user=(ulong)(202+id)});
                Put("Pose",p);
                Put("Seen",true);
                Put("SeenAt",Time.unscaledTime);
                Put("Visible",true);
                peers[id]=peer;
            }
            void Expect(float offset)
            {
                Assert.That(game.NearbySeat(out var seat));
                Assert.That(seat.x,Is.EqualTo(friend.feet.x));
                Assert.That(seat.z-middle,Is.EqualTo(offset).Within(.001f));
            }
            var tailor=typeof(Geometry).GetField("Tailor",BindingFlags.NonPublic|BindingFlags.Static);
            var original=tailor.GetValue(null);
            var scene=new GameObject("Visible companion");
            try
            {
                tailor.SetValue(null,System.Activator.CreateInstance(tailor.FieldType));
                Peer("Model",new Commuter(scene.transform,0x324350,0));
                Peer("Pose",friend);
                Peer("Seen",true);
                Peer("Visible",true);
                Age(0);
                Expect(.64f);
                Seat(1,1.10f);
                Expect(-.64f); // Still prefer a full space on the other side.
                Seat(2,-.80f);
                Expect(.55f);
                Seat(1,1.06f);
                Assert.IsFalse(game.NearbySeat(out _),"neither gap can seat another passenger");
                var before=trip.Feet;
                Assert.AreEqual(Action.None,game.TokyoPrompt(out _));
                Assert.AreEqual(Action.None,game.UseTokyoAction());
                Assert.AreEqual(before,trip.Feet);
                Seat(1,1.10f);
                Expect(.55f);
                Assert.AreEqual(Action.Sit,game.TokyoPrompt(out var adjacent));
                Assert.That(adjacent.Value.z-middle,Is.EqualTo(.55f).Within(.001f));
                Age(1.5f);
                Assert.IsFalse(game.NearbySeat(out _));
                Age(0);
                Peer("Blocked",true);
                Assert.IsFalse(game.CanSitBeside);
                Peer("Blocked",false);
                Assert.IsTrue(game.CanSitBeside);
                Assert.AreEqual(Action.Sit,game.UseTokyoAction());
                Assert.That(trip.Feet.z-middle,Is.EqualTo(.55f).Within(.001f));
                var settled=trip.Feet;
                peers.Remove(1);
                peers.Remove(2);
                Assert.IsTrue(game.SittingTogether);
                Assert.IsFalse(game.NearbySeat(out _));
                Assert.IsFalse(game.CanSitBeside);
                Assert.AreEqual(settled,trip.Feet);
                Assert.AreEqual(friend.feet,((Pose)host.GetType().GetField("Pose").GetValue(host)).feet);
            }
            finally
            {
                tailor.SetValue(null,original);
                var generated=new HashSet<Object>();
                foreach(var f in scene.GetComponentsInChildren<MeshFilter>(true))generated.Add(f.sharedMesh);
                foreach(var r in scene.GetComponentsInChildren<MeshRenderer>(true))generated.Add(r.sharedMaterial);
                Object.DestroyImmediate(scene);
                foreach(var item in generated)if(item)Object.DestroyImmediate(item);
            }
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
