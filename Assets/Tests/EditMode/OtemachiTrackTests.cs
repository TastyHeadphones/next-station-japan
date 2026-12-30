using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class OtemachiTrackTests
    {
        TokyoNetwork network;
        [SetUp] public void SetUp()=>network=new TokyoNetwork(false);

        // Independent station coordinates, in metres east, up and north.
        // Marunouchi's two platforms have separate origins on the same level.
        static Vector3 Station(string line,int direction,Vector3 p)=>line switch {
            "M"=>new(212+1.96f*direction-p.x,p.y,238-p.z),
            "C"=>new(6.29f*direction-p.x,p.y,-p.z),
            "T"=>new(256+p.z,p.y-5.28f,6.82f*direction-p.x),
            "I"=>new(-28-6.12f*direction+p.x,p.y,-142+p.z),
            _=>throw new System.ArgumentOutOfRangeException(nameof(line))
        };

        static float Origin(TokyoTrip trip)=>trip.Hub!=null?trip.FromZ:trip.ToZ;

        [TestCase("M")]
        [TestCase("C")]
        [TestCase("T")]
        [TestCase("I")]
        public void DistinguishBothTrainsAndTheEmptyTrackInEitherDirection(string code)
        {
            var line=network.Line(code);
            int station=line.Index("大手町");
            foreach(int dir in new[]{1,-1})
            foreach(bool online in new[]{false,true})
            {
                var t=new TokyoTrip(line,station,dir);
                double start=line.Timetable.Offset(station,dir);
                float cycle=online?(float)line.Timetable.Interval:t.Dwell+83;
                void Check(float phase,PlatformCue cue)
                {
                    if(online)t.SyncTo(start+phase);
                    else t.Advance(phase-t.Time);
                    Assert.That(t.AtPlatform,Is.EqualTo(cue),$"{code} {dir} shared={online} at {phase}");
                    Assert.That(t.Remaining,Is.EqualTo(cycle-phase).Within(.001));
                    Assert.That(t.Prompt,Is.EqualTo(Action.None));
                    float overlap=t.Half+line.Cars*line.CarLength*.5f;
                    if(cue==PlatformCue.Wait)Assert.Greater(Mathf.Abs(t.TrainZ),overlap);
                    else Assert.LessOrEqual(Mathf.Abs(t.TrainZ),overlap);
                }
                Check(t.Dwell,PlatformCue.Departing);
                Check(t.Dwell+9,PlatformCue.Departing);
                Check((cycle+t.Dwell)*.5f,PlatformCue.Wait);
                Check(cycle-9,PlatformCue.Arriving);
                Check(cycle-.01f,PlatformCue.Arriving);
            }
        }

        [TestCase(1,-1)]
        [TestCase(-1,-1)]
        [TestCase(1,1)]
        [TestCase(-1,1)]
        public void MitaEndDoorsClearTheStairsAndWalkersStopAtTheNewEnd(int direction,int end)
        {
            var line=network.Line("I");
            var trip=new TokyoTrip(line,line.Index("大手町"),direction);
            Assert.AreEqual(9f,trip.Width);
            Assert.AreEqual(82.5f,trip.Half);
            Assert.AreEqual(6.12f,trip.Mid,.001f);
            Assert.AreEqual(22.5f,trip.Half-line.Cars*line.CarLength*.5f,.001f);
            float z=line.DoorNear(end*trip.Half);
            Assert.AreEqual(57f*end,z,.001f);
            trip.Feet=new Vector3(2.77f*direction,0,z);
            var exit=trip.Hub.Position;
            Assert.AreEqual(-28-3.35f*direction,exit.x,.001f);
            Assert.AreEqual(-142+z,exit.z,.001f);
            Assert.AreEqual(Action.Board,trip.Use());
            Assert.AreEqual(Action.Leave,trip.Use());
            Assert.That(Vector3.Distance(exit,trip.Hub.Position),Is.LessThan(.002f));
            trip.Yaw=0;
            trip.Walk(Vector2.up*end,35);
            Assert.IsTrue(trip.Hub.OnPlatform);
            Assert.That(end*trip.Feet.z,Is.InRange(81.70f,81.85f));
            trip.Walk(Vector2.down*end,Mathf.Abs(trip.Feet.z-z));
            Assert.AreEqual(Action.Board,trip.Use());
        }

        static TokyoTrip Approach(TokyoLine line,int dir,double arrival,double now)
        {
            int previous=line.Neighbour(line.Index("大手町"),-dir);
            var trip=new TokyoTrip(line,previous,dir);
            Assert.That(trip.Rendezvous(now,arrival-line.Timetable.Duration(previous,dir)));
            trip.Feet.x=.23f*dir;
            trip.Yaw=37;
            return trip;
        }

        static void Agrees(TokyoTrip viewer,TokyoTrip remote)
        {
            var pose=TokyoPresence.Describe(remote);
            Assert.That(TokyoPresence.TryProject(viewer,pose,out var point,out float yaw));
            var actual=Station(viewer.Line.Code,viewer.Direction,point-Vector3.forward*Origin(viewer));
            var expected=remote.Riding
                ?Station(remote.Line.Code,remote.Direction,remote.Feet-Vector3.forward*Origin(remote))
                :remote.Hub.Position;
            Assert.That(Vector3.Distance(actual,expected),Is.LessThan(.002f),$"{actual} vs {expected}");
            Assert.That(Mathf.DeltaAngle(yaw,remote.Yaw),Is.EqualTo(0).Within(.001f));
        }

        [TestCase("M",1)]
        [TestCase("M",-1)]
        [TestCase("C",1)]
        [TestCase("C",-1)]
        [TestCase("T",1)]
        [TestCase("T",-1)]
        [TestCase("I",1)]
        [TestCase("I",-1)]
        public void SameAndOppositeEdgesFollowOnePhysicalRun(string code,int dir)
        {
            var line=network.Line(code);
            int station=line.Index("大手町");
            double arrival=line.Timetable.Offset(station,dir)-9*line.Timetable.Interval;
            var rider=Approach(line,dir,arrival,arrival-13);
            var local=new TokyoTrip(line,station,dir);
            var opposite=new TokyoTrip(line,station,-dir);
            foreach(double elapsed in new[]{-12.5,-.25,.2,8,42.5,49,55})
            {
                double now=arrival+elapsed;
                rider.SyncTo(now);
                local.SyncTo(now);
                opposite.SyncTo(now);
                Assert.That(rider.OtemachiInView);
                Assert.That(local.TrainZ,Is.EqualTo(-Origin(rider)).Within(.002f));
                Agrees(local,rider);
                Agrees(opposite,rider);
                Agrees(rider,opposite);
                Agrees(rider,local);
                var a=TokyoPresence.Describe(rider);
                var b=TokyoPresence.Describe(opposite);
                Assert.That(TokyoPresence.Nearby(network,a,b,now),Is.False);
                Assert.That(TokyoPresence.Nearby(network,b,a,now),Is.False);
            }
            rider.SyncTo(arrival+72);
            opposite.SyncTo(arrival+72);
            local.SyncTo(arrival+72);
            Assert.That(rider.OtemachiInView,Is.False);
            Assert.That(TokyoPresence.TryProject(opposite,TokyoPresence.Describe(rider),out _,out _),Is.False);
            Assert.That(TokyoPresence.TryProject(local,TokyoPresence.Describe(rider),out _,out _),Is.False);
            Assert.That(TokyoPresence.TryProject(rider,TokyoPresence.Describe(opposite),out _,out _),Is.False);
        }

        [Test]
        public void TwoMovingTozaiTrainsRemainRelativeToTheSamePlatform()
        {
            var line=network.Line("T");
            int station=line.Index("大手町");
            double forward=line.Timetable.Offset(station,1);
            double reverse=line.Timetable.Arrival(station,-1,forward+30);
            var a=Approach(line,1,forward,forward-7);
            var b=Approach(line,-1,reverse,forward-7);
            foreach(double elapsed in new[]{-6.0,2,15,46,52})
            {
                double now=forward+elapsed;
                a.SyncTo(now);
                b.SyncTo(now);
                Agrees(a,b);
                Agrees(b,a);
                Assert.That(TokyoPresence.Nearby(network,TokyoPresence.Describe(a),
                    TokyoPresence.Describe(b),now),Is.False);
            }
        }

        [Test]
        public void EarlierMitaRunCannotAppearInItsReplacementOrOnAnotherLine()
        {
            var line=network.Line("I");
            int station=line.Index("大手町");
            double first=line.Timetable.Offset(station,1);
            double now=first+line.Timetable.Interval+6;
            var old=new TokyoTrip(line,station,1);
            Assert.That(old.Rendezvous(now,first));
            var pose=TokyoPresence.Describe(old);
            Assert.That(TokyoPresence.Valid(network,pose,now));
            foreach(int sign in new[]{-1,1})
            {
                var viewer=new TokyoTrip(line,station,sign);
                viewer.SyncTo(now);
                Assert.That(TokyoPresence.TryProject(viewer,pose,out _,out _),Is.False);
            }
            var replacement=new TokyoTrip(line,station,1);
            replacement.SyncTo(now);
            Assert.That(replacement.Use(),Is.EqualTo(Action.Board));
            Assert.That(TokyoPresence.TryProject(replacement,pose,out _,out _),Is.False);
            var metro=network.Line("M");
            var other=new TokyoTrip(metro,metro.Index("大手町"),1);
            other.SyncTo(now);
            Assert.That(TokyoPresence.TryProject(other,TokyoPresence.Describe(replacement),out _,out _),Is.False);
        }
    }
}
