using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class WelcomeSpotTests
    {
        TokyoNetwork network;
        WelcomeSpots allocations;
        readonly Dictionary<int,Pose> active=new();
        readonly Dictionary<int,float> seen=new();
        Pose anchor;
        double now;

        [SetUp]
        public void SetUp()
        {
            network=new TokyoNetwork(false);
            allocations=new WelcomeSpots();
            active.Clear();
            seen.Clear();
            var line=network.Line("M");
            var host=new TokyoTrip(line,line.Index("大手町"),1);
            host.SyncTo(line.Timetable.Offset(host.Index,1)+5);
            Assert.That(host.Use(),Is.EqualTo(Action.Board));
            host.Walk(Vector2.up,1.9f);
            Assert.That(host.Use(),Is.EqualTo(Action.Sit));
            anchor=RideSession.JoinAnchor(TokyoPresence.Describe(host));
            now=host.RunStart+host.Dwell+10;
        }

        byte Assign(int id,double clock=1)
        {
            byte slot=allocations.Assign(id,network,anchor,now,clock,active,seen,out var meeting);
            Assert.AreEqual(anchor,meeting);
            return slot;
        }
        Pose Enter(byte slot)
        {
            var line=TokyoPresence.Line(network,anchor);
            var trip=new TokyoTrip(line,anchor.stop,anchor.direction);
            trip.SyncTo(now);
            Assert.That(trip.Rendezvous(now,anchor.arrival));
            Assert.That(TokyoPresence.ValidStandingSpot(network,anchor,1,slot));
            Assert.That(TokyoPresence.TryMeetAboard(trip,anchor,assigned:slot));
            Assert.That(trip.DoorGap,Is.LessThan(.63f));
            Assert.That(trip.TrainZ,Is.Zero);
            var p=TokyoPresence.Describe(trip);
            Assert.That(TokyoPresence.Valid(network,p,now));
            Assert.That(p.seat,Is.EqualTo(-1));
            return p;
        }

        [TestCase(5)]
        [TestCase(53)]
        public void FifteenPendingWelcomesCanArriveInAnyOrderWithoutASeatOrAnotherSnapshot(int phase)
        {
            now=anchor.arrival+phase;
            var offers=new Stack<byte>();
            for(int i=1;i<=15;i++)offers.Push(Assign(i));
            Assert.That(active,Is.Empty);
            var positions=new List<Vector3>{anchor.feet};
            while(offers.Count>0)
            {
                var p=Enter(offers.Pop());
                foreach(var spot in positions)
                    Assert.That(Vector3.Distance(p.feet,spot),Is.GreaterThan(.58f));
                positions.Add(p.feet);
            }
            Assert.That(positions.Count,Is.EqualTo(16));
        }

        [Test]
        public void FirstLivePoseReplacesTheHoldUntilItMovesOrGoesStale()
        {
            byte preferred=Assign(1);
            var person=Enter(preferred);
            allocations.Release(1);
            active[1]=person;
            seen[1]=2;
            byte alternate=Assign(2,2.1);
            Assert.That(alternate,Is.Not.EqualTo(preferred));
            allocations.Release(2);
            active[1]=Enter(alternate);
            Assert.That(Assign(2,2.2),Is.EqualTo(preferred));
            active[1]=person;
            Assert.That(Assign(2,6),Is.EqualTo(preferred));
        }

        [Test]
        public void DisconnectReuseTimeoutAndNewRoomReleaseProvisionalPositions()
        {
            byte first=Assign(1);
            Assert.That(Assign(1),Is.EqualTo(first));
            Assert.That(Assign(2),Is.Not.EqualTo(first));
            allocations.Release(1);
            Assert.That(Assign(3),Is.EqualTo(first));
            Assert.That(Assign(4,1+SteamLobbyFlow.ConnectionSeconds),Is.EqualTo(first));
            allocations.Clear();
            Assert.That(Assign(5),Is.EqualTo(first));
        }

        [TestCase(.25)]
        [TestCase(8)]
        public void PendingPositionFollowsTheSameTrainThroughArrival(double delay)
        {
            var line=TokyoPresence.Line(network,anchor);
            var trip=new TokyoTrip(line,anchor.stop,anchor.direction);
            now=anchor.arrival+line.Timetable.Duration(anchor.stop,anchor.direction)-.1;
            Assert.That(trip.Rendezvous(now,anchor.arrival));
            trip.Feet=anchor.feet;
            byte first=Assign(1);
            now+=delay;
            trip.SyncTo(now);
            anchor=RideSession.JoinAnchor(TokyoPresence.Describe(trip));
            Assert.That(trip.Stop.Name,Is.EqualTo("東京"));
            Assert.That(Assign(2,1+delay),Is.Not.EqualTo(first));
        }

        [Test]
        public void DifferentDepartureDoesNotInheritAnEarlierWelcome()
        {
            byte first=Assign(1);
            var line=TokyoPresence.Line(network,anchor);
            anchor.arrival+=line.Timetable.Interval;
            now+=line.Timetable.Interval;
            Assert.That(Assign(2,2),Is.EqualTo(first));
        }

        [Test]
        public void MalformedOverlappingAndUnexpectedOffersCannotOverrideTheClient()
        {
            Assert.That(Assign(0),Is.Zero);
            Assert.That(TokyoPresence.ValidStandingSpot(network,anchor,1,0),Is.False);
            Assert.That(TokyoPresence.ValidStandingSpot(network,anchor,1,255),Is.False);
            byte spot=Assign(1);
            Assert.That(TokyoPresence.ValidStandingSpot(network,anchor,0,spot),Is.False);
            anchor.feet=Enter(spot).feet;
            Assert.That(TokyoPresence.ValidStandingSpot(network,anchor,2,spot),Is.False);
            anchor.riding=false;
            Assert.That(Assign(1),Is.Zero);
            Assert.That(TokyoPresence.ValidStandingSpot(network,anchor,2,spot),Is.False);
            Assert.That(TokyoPresence.ValidStandingSpot(network,anchor,2,0));
            anchor=RideSession.JoinAnchor(new Pose{riding=true,seat=3});
            Assert.That(Assign(2),Is.Zero);
            Assert.That(TokyoPresence.ValidStandingSpot(network,anchor,2,0));
        }

        [Test]
        public void ShiosaiAndOrdinaryPlatformGuestsKeepTheirOriginalMeetingPoint()
        {
            var line=network.Line("M");
            var other=new TokyoTrip(line,line.Index("淡路町"),1);
            other.SyncTo(now);
            anchor=RideSession.JoinAnchor(TokyoPresence.Describe(other));
            Assert.IsTrue(TokyoPresence.Valid(network,anchor,now));
            Assert.Zero(Assign(1));
            Assert.Zero(Assign(2));
            Assert.IsTrue(TokyoPresence.ValidStandingSpot(network,anchor,2,0));
            Assert.IsFalse(TokyoPresence.ValidStandingSpot(network,anchor,2,145));
            anchor=RideSession.JoinAnchor(new Pose{riding=true,feet=new(0,0,7),seat=3});
            Assert.Zero(Assign(1));
            Assert.AreEqual(Vector3.zero,anchor.feet);
            Assert.IsTrue(TokyoPresence.ValidStandingSpot(network,anchor,1,0));
            Assert.IsFalse(TokyoPresence.ValidStandingSpot(network,anchor,1,145));
        }

        [TestCase(0)]
        [TestCase(3)]
        public void FilledTwoDoorCarUsesTheNearestFreeVestibule(int car)
        {
            var line=network.Line("JX");
            var host=new TokyoTrip(line,0,1);
            now=line.Timetable.Offset(0,1)+5;
            Assert.That(host.Rendezvous(now,now-5));
            host.Feet=new(0,0,line.Centre(car));
            anchor=RideSession.JoinAnchor(TokyoPresence.Describe(host));
            int id=1;
            for(int door=0;door<2;door++)
            for(int x=-1;x<=1;x+=2)
            for(int z=-1;z<=1;z+=2)
            {
                var p=anchor;
                p.feet=new(x*.31f,0,line.Centre(car)+line.Door(door)+z*.31f);
                active[id]=p;
                seen[id++]=1;
            }
            var guest=Enter(Assign(id));
            Assert.That(Mathf.Abs(line.Car(guest.feet.z)-car),Is.EqualTo(1));
        }
    }
}
