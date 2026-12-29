using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class CompanionBenchTests
    {
        TokyoNetwork network;
        [OneTimeSetUp] public void Setup()=>network=new TokyoNetwork(false);

        TokyoTrip Board(string code,out Pose friend,out double now)
        {
            var line=network.Line(code);
            now=line.Timetable.Offset(0,1)+5;
            var trip=new TokyoTrip(line,0,1);
            trip.SyncTo(now);
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            float z=line.Centre(0)+(line.Door(0)+line.Door(1))*.5f;
            trip.Feet=new Vector3(-.2f,0,z+.25f);
            trip.Yaw=0;
            friend=TokyoPresence.Describe(trip);
            friend.seat=1;
            friend.feet=new Vector3(-.988f,0,z+1.04f);
            Assert.That(TokyoPresence.Valid(network,friend,now),code);
            return trip;
        }

        [Test]
        public void EveryTokyoServiceAllowsAnAdjacentSeatWithoutChangingTheRun()
        {
            foreach(var line in network.Lines)
            {
                var t=Board(line.Code,out var other,out var now);
                var original=t.Feet;
                var stamp=t.RunStart;
                Assert.That(CompanionBench.Candidate(t,other,now,false,out var seat),line.Code);
                Assert.That(t.Feet,Is.EqualTo(original));
                Assert.That(TokyoPresence.Valid(network,seat,now));
                Assert.That(TokyoPresence.Conflict(network,seat,other,now),Is.False);
                Assert.That(CompanionBench.WithinReach(t,seat.feet));
                t.Feet.z=seat.feet.z;
                Assert.That(t.Use(),Is.EqualTo(Action.Sit));
                Assert.That(CompanionBench.Together(t,other,now));
                Assert.That(CompanionBench.Candidate(t,other,now,true,out _),Is.False);
                Assert.That(t.RunStart,Is.EqualTo(stamp));
                Assert.That(t.Use(),Is.EqualTo(Action.Stand));
                Assert.That(CompanionBench.Together(t,other,now),Is.False);
            }
        }

        [Test]
        public void InvalidAndUnrelatedRidersCannotPlaceACue()
        {
            var t=Board("M",out var other,out var now);
            void Reject(Pose p)=>Assert.That(CompanionBench.Candidate(t,p,now,false,out _),Is.False);
            var rider=other;rider.riding=false;Reject(rider);
            rider=other;rider.seat=-1;Reject(rider);
            rider=other;rider.feet.z=float.NaN;Reject(rider);
            rider=other;rider.arrival+=t.Line.Timetable.Interval;Reject(rider);
            rider=other;rider.route=0;Reject(rider);
            rider=other;rider.feet.z+=t.Line.CarLength;Reject(rider);
            t.Use(); // Sit, then stand and walk away from the seat.
            t.Use();
            t.Feet=new Vector3(.2f*t.Side,0,t.Line.DoorNear(t.Feet.z));
            Assert.That(t.Use(),Is.EqualTo(Action.Leave));
            Reject(other);
        }

        [Test]
        public void NeighbourFacingOppositeBenchKeepsTheirOwnSeat()
        {
            var t=Board("M",out var other,out var now);
            Assert.That(CompanionBench.Candidate(t,other,now,false,out var seat));
            // Choose the opposite bench away from the regular on that side.
            t.Feet=new Vector3(.25f,0,other.feet.z+.03f);
            Assert.That(t.Prompt,Is.EqualTo(Action.Sit));
            Assert.That(CompanionBench.WithinReach(t,seat.feet),Is.False);
            Assert.That(t.Use(),Is.EqualTo(Action.Sit));
            Assert.That(CompanionBench.Together(t,other,now),Is.False);
        }

        [Test]
        public void SuggestedPlaceNeverTakesOverTheDoorOrDistantSeat()
        {
            var t=Board("JX",out var other,out var now);
            Assert.That(CompanionBench.Candidate(t,other,now,false,out var seat));
            t.Feet.z=seat.feet.z+1.5f;
            Assert.That(t.Prompt,Is.EqualTo(Action.Sit));
            Assert.That(CompanionBench.WithinReach(t,seat.feet),Is.False);
            t.Feet.z=t.Line.DoorNear(t.Feet.z);
            Assert.That(t.Prompt,Is.EqualTo(Action.Leave));
            Assert.That(CompanionBench.WithinReach(t,seat.feet),Is.False);
        }

        [Test]
        public void ARegularInTheNearSpotLeavesOnlyTheFarOption()
        {
            var t=Board("JX",out var other,out var now);
            other.feet.z-=.83f;
            t.Feet.z=other.feet.z-1;
            Assert.That(TokyoPresence.Valid(network,other,now));
            Assert.That(CompanionBench.Candidate(t,other,now,false,out _),Is.False);
            Assert.That(CompanionBench.Candidate(t,other,now,true,out var alternate));
            Assert.That(alternate.feet.z,Is.GreaterThan(other.feet.z));
        }

        [Test]
        public void SeatBesideTheSlidingDoorIsExcluded()
        {
            var t=Board("JB",out var other,out var now);
            Assert.That(CompanionBench.Candidate(t,other,now,false,out _));
            Assert.That(CompanionBench.Candidate(t,other,now,true,out _),Is.False);
        }

        [Test]
        public void OnlyAValidAdjacentPositionAcrossTheSameArrivalSurvives()
        {
            var t=Board("M",out var other,out _);
            double arrival=t.RunStart+t.Line.Timetable.Duration(t.Index,t.Direction);
            t.SyncTo(arrival+.08);
            Assert.That(TokyoPresence.SameTrain(TokyoPresence.Describe(t),other),Is.False);
            Assert.That(CompanionBench.Candidate(t,other,arrival+.08,false,out var seat));
            Assert.That(CompanionBench.Candidate(t,other,arrival+3.1,false,out _),Is.False);
            t.Feet.z=seat.feet.z;
            Assert.That(t.Use(),Is.EqualTo(Action.Sit));
            Assert.That(CompanionBench.Together(t,other,arrival+.08));
        }
    }
}
