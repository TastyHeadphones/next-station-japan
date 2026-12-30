using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class PlatformMeetTests
    {
        TokyoNetwork network;

        [SetUp] public void Setup()=>network=new TokyoNetwork(false);

        TokyoTrip At(string code,string station,int direction)
        {
            var line=network.Line(code);
            var trip=new TokyoTrip(line,line.Index(station),direction);
            trip.SyncTo(780);
            return trip;
        }

        TokyoTrip Meet(TokyoTrip host)
        {
            var pose=TokyoPresence.Describe(host);
            var guest=At(host.Line.Code,host.Stop.Name,host.Direction);
            double before=guest.RunStart;
            Assert.That(guest.TryMeetPlatform(RideSession.JoinAnchor(pose)),Is.True);
            var result=TokyoPresence.Describe(guest);
            Assert.That(guest.Shared && !guest.Riding && !guest.Seated);
            Assert.That(guest.RunStart,Is.EqualTo(before));
            Assert.That(guest.Side,Is.EqualTo(host.Side));
            Assert.That(Vector3.Distance(guest.Feet,host.Feet),Is.InRange(.64f,1.13f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(host.Yaw,guest.Yaw)),Is.LessThan(.01f));
            Assert.That(TokyoPresence.Valid(network,result,780));
            Assert.That(TokyoPresence.Nearby(network,pose,result,780));
            Assert.That(TokyoPresence.TryProject(host,result,out var point,out _));
            Assert.That(point,Is.EqualTo(guest.Feet));
            return guest;
        }

        [TestCase("M","淡路町",1)]
        [TestCase("M","銀座",-1)]
        [TestCase("T","竹橋",-1)]
        [TestCase("JC","四ツ谷",1)]
        public void FollowAtFarPlatformEndWithoutCrossingTheStairWall(string code,string station,int direction)
        {
            var host=At(code,station,direction);
            host.Feet=new Vector3(host.Side*2.21f,0,host.Half-.74f);
            host.Yaw=540; // The first candidate would be beyond the wall.
            var guest=Meet(host);
            Assert.That(guest.Feet.z,Is.LessThanOrEqualTo(guest.Half-.73f));
            Assert.That(guest.Feet.y,Is.Zero);
            Assert.That(TokyoPresence.OnPlatform(network,TokyoPresence.Describe(guest)));
            var start=guest.Feet;
            guest.Walk(Vector2.up,.1f);
            Assert.That(guest.Feet.z,Is.EqualTo(start.z-.1f).Within(.001f));
        }

        [TestCase("M","淡路町",1,1)]
        [TestCase("M","銀座",-1,-1)]
        [TestCase("JO","船橋",1,1)]
        [TestCase("JB","秋葉原",-1,-1)]
        public void EitherFlightAndTheLandingAreDistinctFromTheDeck(string code,string station,int direction,int end)
        {
            var host=At(code,station,direction);
            float mouth=host.Layout.Flight(end);
            host.Feet=new Vector3(host.Side*host.Mid,0,end*mouth);
            host.Yaw=end==1?0:180;
            host.Walk(Vector2.up,4);
            var stairs=Meet(host);
            Assert.That(stairs.Feet.y,Is.EqualTo(1.5f).Within(.001f));
            stairs.Walk(Vector2.up,.16f);
            Assert.That(stairs.Feet.y,Is.EqualTo(1.58f).Within(.001f));

            host.Walk(Vector2.up,6);
            var landing=Meet(host);
            Assert.That(landing.AtStairs);
            Assert.That(landing.Feet.y,Is.EqualTo(4));
            Assert.That(TokyoPresence.OnPlatform(network,TokyoPresence.Describe(landing)),Is.False);
            host.Feet.y=0; // Same X/Z below the gate hall.
            var below=Meet(host);
            Assert.That(below.Feet.y,Is.Zero);
            Assert.That(TokyoPresence.Nearby(network,TokyoPresence.Describe(landing),
                TokyoPresence.Describe(below),780),Is.False);
        }

        [Test]
        public void TurnbackKeepsThePhysicalArrivalSideAfterAlighting()
        {
            var line=network.Line("M");
            var host=new TokyoTrip(line,line.Index("新大塚"),-1);
            double start=line.Timetable.Offset(host.Index,-1);
            host.SyncTo(start+4);
            Assert.That(host.Use(),Is.EqualTo(Action.Board));
            host.SyncTo(start+host.Dwell+host.Run+4);
            Assert.That(host.Use(),Is.EqualTo(Action.Leave));
            Assert.That(host.Stop.Name,Is.EqualTo("池袋"));
            Assert.That(host.Direction,Is.EqualTo(1));
            Assert.That(host.PlatformDirection,Is.EqualTo(-1));
            var guest=Meet(host);
            Assert.That(guest.PlatformDirection,Is.EqualTo(-1));
            guest.Walk(Vector2.up,.08f);
            Assert.That(guest.Feet.x,Is.LessThan(-1.94f));
        }

        [Test]
        public void RejectUnsafeAnchorsWithoutMovingTheGuest()
        {
            var guest=At("M","淡路町",1);
            var initial=TokyoPresence.Describe(guest);
            float mid=-guest.Mid,mouth=guest.Layout.South;
            void Refuse(Vector3 feet,float yaw=0)
            {
                var pose=initial;
                pose.feet=feet;pose.yaw=yaw;
                Assert.That(guest.TryMeetPlatform(pose),Is.False,feet.ToString());
                Assert.That(TokyoPresence.Describe(guest),Is.EqualTo(initial));
            }
            Refuse(new(mid,0,0)); // column
            Refuse(new(mid,0,mouth+3)); // inside the staircase
            Refuse(new(mid,2,mouth+2)); // wrong stair height
            Refuse(new(mid-1.3f,2,mouth+4)); // handrail
            Refuse(new(mid,4,mouth+12)); // ticket gate
            Refuse(new(-mid,4,mouth+10)); // wrong track on a through line
            Refuse(new(mid,4,guest.Half)); // back wall
            Refuse(new(float.NaN,0,2));
            Refuse(initial.feet,float.PositiveInfinity);
            var other=TokyoPresence.Describe(At("M","銀座",1));
            Assert.That(guest.TryMeetPlatform(other),Is.False);
            var interchange=At("M","大手町",1);
            Assert.That(interchange.TryMeetPlatform(TokyoPresence.Describe(interchange)),Is.False);
        }
    }
}
