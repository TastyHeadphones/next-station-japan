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
        public void FramingKeepsBothRidersInThePrintWithoutMovingThem()
        {
            var t=Board("JB",out var p,out var now);
            Assert.That(CompanionBench.Candidate(t,p,now,false,out var seat));
            t.Feet.z=seat.feet.z;
            Assert.That(t.Use(),Is.EqualTo(Action.Sit));
            Assert.That(CompanionBench.Together(t,p,now));
            foreach(float side in new[]{-1f,1f})
            foreach(float aspect in new[]{4f/3,16f/9,21f/9})
            foreach(float yaw in new[]{-90f,0f,90f,180f})
            foreach(float pitch in new[]{-70f,0f,74f})
            {
                t.Feet.x=.988f*side;
                t.Yaw=yaw;t.Pitch=pitch;
                var before=t.Feet;
                float fov=TokyoCarCamera.Portrait(t,p.feet.z,aspect,out var eye,out var q);
                Assert.That(Mathf.Abs(eye.x),Is.LessThan(.36f));
                Assert.That(eye.z,Is.InRange(t.Feet.z,p.feet.z));
                foreach(float z in new[]{t.Feet.z-.20f,p.feet.z+.20f})
                foreach(float y in new[]{.73f,1.43f})
                {
                    Vector3 v=Quaternion.Inverse(q)*(new Vector3(before.x,y,z)-eye);
                    float half=v.z*Mathf.Tan(fov*Mathf.Deg2Rad*.5f);
                    Assert.That(Mathf.Abs(v.y),Is.LessThan(half));
                    Assert.That(Mathf.Abs(v.x),Is.LessThan(half*Mathf.Min(16f/9,aspect)));
                }
                Assert.That(t.Feet,Is.EqualTo(before));
                Assert.That(t.Yaw,Is.EqualTo(yaw));
                Assert.That(t.Pitch,Is.EqualTo(pitch));
            }
        }

        [Test]
        public void TheExtraSealIsFrozenAtExposureAndLeavesThePhotoAndStationDieIntact()
        {
            var t=Board("M",out var p,out var now);
            Assert.That(Postmark.Tokyo(t,"10:01",true).Together,Is.False);
            Assert.That(CompanionBench.Candidate(t,p,now,false,out var seat));
            t.Feet.z=seat.feet.z;
            Assert.That(t.Use(),Is.EqualTo(Action.Sit));
            var ordinary=Postmark.Tokyo(t,"10:01");
            var pair=Postmark.Tokyo(t,"10:01",CompanionBench.Together(t,p,now));
            Assert.That(t.Use(),Is.EqualTo(Action.Stand));
            Assert.That(pair.Together && !ordinary.Together);
            var frame=new Color32[Postcard.WindowWidth*Postcard.WindowHeight];
            var printer=new Postcard(Resources.Load<TextAsset>("Postmark").bytes);
            var a=printer.Print(frame,ordinary);
            var b=printer.Print(frame,pair);
            int ink=0,changes=0;
            for(int i=0;i<a.Length;i++)
            {
                int x=i%Postcard.Width,y=Postcard.Height-1-i/Postcard.Width;
                if(y>=1106 && y<=1256 && x>=1539 && x<1689)
                {
                    if(b[i].g>b[i].r+35 && b[i].g>b[i].b)ink++;
                }
                if(y<1076 || x>=1700 || x<1139)
                    if(a[i].r!=b[i].r || a[i].g!=b[i].g || a[i].b!=b[i].b)changes++;
            }
            Assert.That(changes,Is.Zero);
            Assert.That(ink,Is.InRange(3500,14000));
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

        [TestCase(-1)]
        [TestCase(1)]
        public void NarrowPlaceBetweenFriendAndRegularKeepsBothClearOfTheDoor(int side)
        {
            var t=Board("M",out var friend,out var now);
            float middle=t.Line.Centre(0)+(t.Line.Door(0)+t.Line.Door(1))*.5f;
            float regular=middle+side*.43f;
            friend.feet=new Vector3(side*.988f,0,middle+side*1.56f);
            t.Feet=new Vector3(side*.2f,0,friend.feet.z-side*.40f);
            var original=t.Feet;
            Assert.That(TokyoPresence.Valid(network,friend,now));
            Assert.IsFalse(CompanionBench.Candidate(t,friend,now,false,out _),"64 cm overlaps the regular");
            Assert.IsFalse(CompanionBench.Candidate(t,friend,now,true,out _),"the other side is a doorway");
            Assert.IsFalse(CompanionBench.Candidate(t,friend,now,true,out _,2),"never narrow into a doorway");
            Assert.That(CompanionBench.Candidate(t,friend,now,false,out var seat,1));
            Assert.That(Mathf.Abs(seat.feet.z-regular),Is.EqualTo(.55f).Within(.001f));
            Assert.That(Mathf.Abs(seat.feet.z-friend.feet.z),Is.EqualTo(.58f).Within(.001f));
            Assert.That(TokyoPresence.Valid(network,seat,now));
            Assert.IsFalse(TokyoPresence.Conflict(network,seat,friend,now));
            Assert.That(t.Feet,Is.EqualTo(original));
            Assert.That(CompanionBench.WithinReach(t,seat.feet));
            t.Feet.z=seat.feet.z;
            Assert.AreEqual(Action.Sit,t.Use());
            Assert.IsTrue(CompanionBench.Together(t,friend,now));
            Assert.IsFalse(CompanionBench.Candidate(t,friend,now,false,out _,2));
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
