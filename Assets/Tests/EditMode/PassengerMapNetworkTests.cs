using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class PassengerMapNetworkTests
    {
        TokyoNetwork network;
        TokyoTrip trip;
        Pose reader;
        double now;

        [SetUp]
        public void Setup()
        {
            network=new TokyoNetwork();
            var line=network.Line("M");
            trip=new TokyoTrip(line,line.Index("東京"),-1);
            now=line.Timetable.Offset(trip.Index,trip.Direction)+5;
            trip.SyncTo(now);
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            for(int i=0;i<19;i++)trip.Walk(Vector2.up,.1f);
            Assert.That(trip.Use(),Is.EqualTo(Action.Sit));
            reader=TokyoPresence.Describe(trip);
            reader.id=9;
            reader.sequence=40;
            reader.reading=true;
            Assert.That(TokyoPresence.Valid(network,reader,now));
        }

        [Test]
        public void MirrorRoundTripKeepsMapStateSeparateFromWaveAndAppearance()
        {
            // The runtime assembly's generated initializer normally runs on
            // entering Play Mode. Edit Mode can run without a scene launch.
            if(Mirror.Writer<Pose>.write==null || Mirror.Reader<Pose>.read==null)
                typeof(Pose).Assembly.GetType("Mirror.GeneratedNetworkCode",true)
                    .GetMethod("InitReadWriters").Invoke(null,null);
            reader.style=2;
            reader.coat=5;
            var wave=reader;
            wave.sequence++;
            wave.reading=false;
            wave.wave=true;
            var output=new Mirror.NetworkWriter();
            output.Write(reader);
            output.Write(wave);
            var input=new Mirror.NetworkReader(output.ToArraySegment());
            Assert.That(input.Read<Pose>(),Is.EqualTo(reader));
            Assert.That(input.Read<Pose>(),Is.EqualTo(wave));
            Assert.That(input.Remaining,Is.Zero);
        }

        [Test]
        public void ReadingCannotChangeSeatOwnershipProjectionOrProximity()
        {
            var closed=reader;
            closed.reading=false;
            Assert.That(RideSession.SameClaim(closed,reader));
            Assert.That(TokyoPresence.Conflict(closed,reader));
            Assert.That(TokyoPresence.Nearby(network,reader,closed,now));
            Assert.That(TokyoPresence.TryProject(trip,reader,out var shown,out var yaw));
            Assert.That(TokyoPresence.TryProject(trip,closed,out var normal,out var bearing));
            Assert.That(shown,Is.EqualTo(normal));
            Assert.That(yaw,Is.EqualTo(bearing));
            Assert.That(TokyoPresence.Line(network,reader),Is.SameAs(trip.Line));
        }

        [TestCase("standing")]
        [TestCase("platform")]
        [TestCase("walking")]
        [TestCase("waving")]
        [TestCase("shiosai")]
        [TestCase("numberedSeat")]
        public void RejectImpossibleReadingClaims(string state)
        {
            var bad=reader;
            switch(state)
            {
                case "standing":bad.seat=-1;break;
                case "platform":bad.riding=false;break;
                case "walking":bad.walking=true;break;
                case "waving":bad.wave=true;break;
                case "shiosai":bad.route=0;break;
                case "numberedSeat":bad.seat=2;break;
            }
            Assert.That(RideSession.ValidReading(bad),Is.False);
            Assert.That(TokyoPresence.Valid(network,bad,now),Is.False);
        }

        [Test]
        public void ReadingCannotBypassTheDoorAndServiceChecks()
        {
            var door=reader;
            door.feet.z=trip.Line.DoorNear(door.feet.z);
            Assert.That(TokyoPresence.Valid(network,door,now),Is.False);
            var wrongRun=reader;
            wrongRun.arrival+=trip.Line.Timetable.Interval;
            Assert.That(TokyoPresence.Valid(network,wrongRun,now),Is.False);
        }

        [Test]
        public void StaleOrClearedMotionFoldsTheMapUntilAFreshReport()
        {
            var history=new PassengerMotion();
            history.Push(reader,0);
            Assert.That(history.Sample(reader,.349).reading);
            var stale=history.Sample(reader,.35);
            Assert.That(stale.reading,Is.False);
            Assert.That(stale.seat,Is.EqualTo(reader.seat));
            Assert.That(reader.reading);
            reader.sequence++;
            history.Push(reader,.5);
            Assert.That(history.Sample(reader,.5).reading);
            history.Clear();
            Assert.That(history.Sample(reader,.51).reading,Is.False);
        }

        [Test]
        public void WaveAndStandingApplyImmediatelyEvenWithLateReadingPackets()
        {
            var history=new PassengerMotion();
            history.Push(reader,0);
            var wave=reader;
            wave.reading=false;
            wave.wave=true;
            wave.sequence++;
            Assert.That(TokyoPresence.Valid(network,wave,now));
            history.Push(wave,.05);
            Assert.That(history.Sample(wave,.05).reading,Is.False);
            Assert.That(history.Sample(wave,.05).wave);
            reader.sequence=wave.sequence+1;
            history.Push(reader,.1);
            Assert.That(history.Sample(reader,.1).reading);
            Assert.That(trip.Use(),Is.EqualTo(Action.Stand));
            var standing=TokyoPresence.Describe(trip);
            standing.id=reader.id;
            standing.sequence=reader.sequence+1;
            Assert.That(TokyoPresence.Valid(network,standing,now));
            history.Push(standing,.12);
            history.Push(reader,.13);
            var display=history.Sample(standing,.13);
            Assert.That(display.reading || display.wave,Is.False);
            Assert.That(display.seat,Is.EqualTo(-1));
            Assert.That(display.feet,Is.EqualTo(trip.Feet));
        }
    }
}
