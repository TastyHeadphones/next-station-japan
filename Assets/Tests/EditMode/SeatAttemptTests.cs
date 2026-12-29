using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class SeatAttemptTests
    {
        static Pose Numbered(uint sequence,int seat=3)=>new Pose {
            id=7,sequence=sequence,riding=true,seat=seat,feet=Line.Seat(seat)
        };

        [TestCase(true)]
        [TestCase(false)]
        public void OldDenialCannotEjectTheNextOccupantOfTheSameSeat(bool standWasSent)
        {
            var attempt=new SeatAttempt();
            var denied=Numbered(41);
            attempt.Sent(denied);
            if(standWasSent)attempt.Sent(new Pose{sequence=42,riding=true,seat=-1});
            else attempt.Release(); // Stand and retry within the same 66 ms interval.

            // The other passenger left. This time the server admits our claim.
            var retry=Numbered(45);
            Assert.That(RideSession.SameClaim(retry,denied),Is.True);
            Assert.That(attempt.Denied(null,0,retry,denied),Is.False);
            attempt.Sent(retry);
            Assert.That(attempt.Denied(null,0,retry,denied),Is.False);
            Assert.That(attempt.Denied(null,0,retry,retry),Is.True);
        }

        [Test]
        public void DelayedDenialStillAppliesWithinOneAttemptAcrossSequenceWrap()
        {
            var attempt=new SeatAttempt();
            var initial=Numbered(uint.MaxValue-1);
            var latest=Numbered(1);
            attempt.Sent(initial);
            attempt.Sent(Numbered(0));
            attempt.Sent(latest);
            Assert.That(attempt.Denied(null,0,latest,initial));
            Assert.That(attempt.Denied(null,0,latest,Numbered(0)));
            Assert.That(attempt.Denied(null,0,latest,latest));
            Assert.That(attempt.Denied(null,0,latest,Numbered(uint.MaxValue-2)),Is.False);
            Assert.That(attempt.Denied(null,0,latest,Numbered(2)),Is.False);
            Assert.That(attempt.Denied(null,0,Numbered(1,4),initial),Is.False);
            attempt.Release(); // Disconnect and reconnect without moving.
            attempt.Sent(Numbered(2));
            Assert.That(attempt.Denied(null,0,Numbered(2),latest),Is.False);
        }

        [Test]
        public void TurnbackKeepsAnUninterruptedClaimButStandingEndsIt()
        {
            var network=new TokyoNetwork(false);
            var line=network.Line("M");
            var trip=new TokyoTrip(line,1,-1);
            trip.SyncTo(line.Timetable.Offset(1,-1)+5);
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            trip.Feet=new Vector3(-.45f,0,line.Centre(0)+(line.Door(0)+line.Door(1))*.5f+1.04f);
            trip.Yaw=0;
            Assert.That(trip.Use(),Is.EqualTo(Action.Sit));
            double at=trip.RunStart+line.Timetable.Duration(1,-1);
            trip.SyncTo(at-.1);
            var before=TokyoPresence.Describe(trip);
            before.sequence=22;
            var attempt=new SeatAttempt();
            attempt.Sent(before);

            trip.SyncTo(at+.1);
            var after=TokyoPresence.Describe(trip);
            after.sequence=23;
            Assert.That(after.direction,Is.EqualTo(1));
            Assert.That(attempt.Denied(network,at+.1,after,before));
            attempt.Sent(after);
            Assert.That(attempt.Denied(network,at+.1,after,before));
            Assert.That(trip.Use(),Is.EqualTo(Action.Stand));
            attempt.Release();
            trip.Yaw=-90;
            Assert.That(trip.Use(),Is.EqualTo(Action.Sit));
            var retry=TokyoPresence.Describe(trip);
            retry.sequence=24;
            attempt.Sent(retry);
            Assert.That(TokyoPresence.Conflict(network,retry,before,at+.1));
            Assert.That(attempt.Denied(network,at+.1,retry,before),Is.False);
            Assert.That(attempt.Denied(network,at+.1,retry,after),Is.False);
            Assert.That(attempt.Denied(network,at+.1,retry,retry));
        }
    }
}
