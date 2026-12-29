using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class ShinjukuWalkTests
    {
        TokyoNetwork network;

        [SetUp]
        public void SetUp()=>network=new TokyoNetwork(false);

        TokyoTrip Start(string code,int sign=1)
        {
            var line=network.Line(code);
            var trip=new TokyoTrip(line,line.Index("新宿"),sign);
            trip.SyncTo(780);
            return trip;
        }

        Pose At(string code,float x,float y,float z,float yaw=180)
        {
            var anchor=TokyoPresence.Describe(Start(code));
            anchor.feet=new Vector3(x,y,z);
            anchor.yaw=yaw;
            return anchor;
        }

        TokyoTrip Meet(Pose anchor)
        {
            var guest=Start(TokyoPresence.Line(network,anchor).Code,anchor.direction);
            Assert.That(TokyoPresence.Valid(network,anchor,780),$"Anchor {anchor.feet}");
            Assert.That(ShinjukuWalk.TryMeet(guest,anchor));
            var after=TokyoPresence.Describe(guest);
            Assert.That(TokyoPresence.Valid(network,after,780));
            Assert.That(TokyoPresence.Nearby(network,after,anchor,780));
            Assert.That(after.route,Is.EqualTo(anchor.route));
            Assert.That(after.direction,Is.EqualTo(anchor.direction));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(anchor.yaw,after.yaw)),Is.LessThan(.01f));
            Assert.That(Vector3.Distance(after.feet,anchor.feet),Is.InRange(.6f,1.15f));
            return guest;
        }

        [TestCase("M",1,2)]
        [TestCase("M",-1,2)]
        [TestCase("S",1,5)]
        public void MeetOnTheSameDeckAndKeepTheActiveTrack(string code,int sign,int floor)
        {
            var guest=Meet(TokyoPresence.Describe(Start(code,sign)));
            Assert.That(guest.West.OnPlatform);
            Assert.That(guest.West.Level,Is.EqualTo(floor));
            Assert.That(guest.West.GuideTo(code,sign),Is.EqualTo("0 m"));
            Assert.That(guest.West.GuideTo("T",1),Is.Empty);
            Assert.That(guest.West.GuideTo(code,0),Is.Empty);
        }

        [Test]
        public void ShinjukuTurnbackUsesSameDoorAndVoiceDistanceForBothClients()
        {
            var line=network.Line("S");
            var rider=new TokyoTrip(line,line.Index("新宿三丁目"),-1);
            double start=line.Timetable.Offset(rider.Index,-1);
            rider.SyncTo(start+4);
            Assert.That(rider.Use(),Is.EqualTo(Action.Board));
            double now=start+rider.Dwell+rider.Run+4;
            Assert.That(rider.ApproachDirection,Is.EqualTo(1));
            rider.SyncTo(now);
            var waiting=Start("S");
            waiting.SyncTo(now);
            Assert.That(rider.Index,Is.EqualTo(waiting.Index));
            Assert.That(rider.Side,Is.EqualTo(waiting.Side));
            var aboard=TokyoPresence.Describe(rider);
            Assert.That(TokyoPresence.Valid(network,aboard,now));
            Assert.That(rider.Use(),Is.EqualTo(Action.Leave));
            // Move seven metres down the platform. Using the wrong edge
            // puts this passenger outside the twelve metre voice radius.
            rider.Feet.z+=7;
            var alighted=TokyoPresence.Describe(rider);
            Assert.That(TokyoPresence.Valid(network,alighted,now));
            Assert.That(TokyoPresence.Nearby(network,aboard,alighted,now));
            rider.Feet.z+=6;
            Assert.That(TokyoPresence.Nearby(network,aboard,TokyoPresence.Describe(rider),now),Is.False);
        }

        [Test]
        public void SharedHallKeepsRidersCloseAcrossTheChangeOfAxes()
        {
            var m=At("M",-119,0,-270);
            var s=At("S",-119,0,-270);
            var guest=Meet(m);
            Assert.That(TokyoPresence.Valid(network,s,780));
            Assert.That(TokyoPresence.Visible(network,m,s));
            Assert.That(TokyoPresence.Nearby(network,m,s,780));
            Assert.That(guest.West.Hall);
            guest.Walk(Vector2.up,4);
            var after=TokyoPresence.Describe(guest);
            Assert.That(guest.Line.Code,Is.EqualTo("S"));
            Assert.That(after.feet.z,Is.EqualTo(-273).Within(.01f));
            Assert.That(TokyoPresence.Valid(network,after,780));
            Assert.That(TokyoPresence.Nearby(network,after,m,780));
            guest.Walk(Vector2.down,5);
            Assert.That(guest.Line.Code,Is.EqualTo("M"));
            Assert.That(guest.West.Position.z,Is.EqualTo(-268).Within(.01f));
            s.feet.z=-300;
            Assert.That(TokyoPresence.Nearby(network,m,s,780),Is.False);
        }

        [Test]
        public void UphillBeltAndFixedFlightStaySeparated()
        {
            var belt=Meet(At("S",-91.27f,-9,-413));
            var stairs=Meet(At("S",-88.41f,-9,-413));
            Assert.That(belt.West.OnEscalator);
            Assert.That(stairs.West.OnStairs && !stairs.West.OnEscalator);
            var start=belt.West.Position;
            var fixedAt=stairs.West.Position;
            belt.SyncTo(780.1,.1f);
            stairs.SyncTo(780.1,.1f);
            Assert.That(stairs.West.Position,Is.EqualTo(fixedAt));
            Assert.That(belt.West.Position.z,Is.EqualTo(start.z+.049f).Within(.002f));
            Assert.That(belt.West.Position.y,Is.GreaterThan(start.y));
            belt.Advance(.1f);
            Assert.That(belt.West.Position.z,Is.EqualTo(start.z+.098f).Within(.002f));
            belt.Walk(Vector2.left,5);
            Assert.That(belt.West.OnEscalator);
            Assert.That(belt.West.Position.x,Is.InRange(-90.5f,-90.3f));
            Assert.That(TokyoPresence.Valid(network,TokyoPresence.Describe(belt),780.2));
        }

        [Test]
        public void CannotForceThroughTheWestWallOrTicketBoxWithALargeInput()
        {
            var hall=Meet(At("M",-119,0,-156));
            hall.Walk(Vector2.right,12);
            Assert.That(hall.West.Position.x,Is.InRange(-123.75f,-123.60f));
            var gate=Meet(At("S",-89,0,-386));
            gate.Walk(Vector2.up,12);
            Assert.That(gate.West.Position.z,Is.InRange(-389.16f,-389.02f));
            Assert.That(gate.West.Level,Is.EqualTo(1));
            Assert.That(gate.Use(),Is.EqualTo(Action.None));
        }

        [TestCase("M",-2.9f,false)]
        [TestCase("M", 2.9f,false)]
        [TestCase("S",-2.9f,false)]
        [TestCase("S", 2.9f,false)]
        [TestCase("M",-4f,true)]
        [TestCase("M", 4f,true)]
        [TestCase("S",-4f,true)]
        [TestCase("S", 4f,true)]
        public void FollowArcadeArrowsPastEitherRowOfPiers(string code,float offset,bool alongside)
        {
            bool north=code=="S";
            string target=north?"M":"S";
            float forward=north?1:-1,pier=north?-336:-24;
            float z=pier-(alongside?0:.7f)*forward;
            // Meet puts the guest one metre behind a passenger looking back.
            TokyoTrip Begin(float x)
            {
                var guest=Meet(At(code,x,0,z-forward,north?180:0));
                guest.Yaw=(north?0:180)-guest.West.Bearing;
                Assert.That(guest.West.Position.z,Is.EqualTo(z).Within(.002f));
                return guest;
            }
            var trip=Begin(-119+offset);
            string first=trip.West.GuideTo(target,1);
            string centre=Begin(-119).West.GuideTo(target,1);
            Assert.That(centre[0],Is.EqualTo('↑'));
            // These points have the same rounded route distance. The shorter
            // steering target must only change the bearing.
            Assert.That(first.Substring(1),Is.EqualTo(centre.Substring(1)));
            if(alongside)Assert.That(first[0],Is.EqualTo('↑'));
            else Assert.That(first[0],Is.EqualTo(offset*forward<0?'↗':'↖'));
            const string arrows="↑↗→↘↓↙←↖";
            for(int i=0;i<55;i++)
            {
                int arrow=arrows.IndexOf(trip.West.GuideTo(target,1)[0]);
                Assert.That(arrow,Is.GreaterThanOrEqualTo(0));
                float angle=arrow*Mathf.PI/4;
                trip.Walk(new Vector2(Mathf.Sin(angle),Mathf.Cos(angle)),.16f);
            }
            Assert.That((trip.West.Position.z-pier)*forward,Is.GreaterThan(3));
            Assert.That(Mathf.Abs(trip.West.Position.x+119),Is.LessThan(1.51f));
            Assert.That(TokyoPresence.Valid(network,TokyoPresence.Describe(trip),780));
        }

        [TestCase("M",-127,0,-100)] // outside arcade
        [TestCase("M",-121.9f,0,-24)] // bronze pier
        [TestCase("M",-48,0,0)] // main-line side ticket box
        [TestCase("M",-119,0,-320)] // stale route across the rebase
        [TestCase("S",-119,0,-220)]
        [TestCase("S",-89,0,-390)] // centre ticket box
        [TestCase("S",-89.94f,-9,-413)] // divider
        [TestCase("S",-91.27f,0,-413)] // floating over the belt
        [TestCase("S",-150,-18,-443)] // wrong level
        public void RefuseUnreachableMeetingWithoutMovingTheGuest(string code,float x,float y,float z)
        {
            var anchor=At(code,x,y,z);
            var guest=Start(code);
            var before=TokyoPresence.Describe(guest);
            Assert.That(TokyoPresence.Valid(network,anchor,780),Is.False);
            Assert.That(ShinjukuWalk.TryMeet(guest,anchor),Is.False);
            Assert.That(TokyoPresence.Describe(guest),Is.EqualTo(before));
        }

        [Test]
        public void NoPublicWalkToAnAbsentLineInTheDemo()
        {
            var demo=new TokyoNetwork(true);
            var line=demo.Line("M");
            var trip=new TokyoTrip(line,line.Index("新宿"),1);
            Assert.That(demo.Line("S"),Is.Null);
            Assert.That(trip.Transfer,Is.Null);
            Assert.That(TokyoPresence.West(demo,TokyoPresence.Describe(trip)),Is.False);
        }
    }
}
