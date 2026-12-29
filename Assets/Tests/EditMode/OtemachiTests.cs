using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class OtemachiTests
    {
        TokyoTrip trip;
        TokyoNetwork network;
        PlatformWalk steps;
        void Start(string code,int sign)
        {
            network=new TokyoNetwork();
            var line=network.Line(code);
            trip=new(line,line.Index("大手町"),sign);
            steps=new PlatformWalk();
            steps.Observe(trip);
        }

        // Run normal walking input at a fixed stride, testing the position in
        // station space every frame, even when the active rail axis changes.
        void Walk(float x,float z)
        {
            var goal=new Vector3(x,0,z);
            var v=goal-trip.Hub.Position;
            v.y=0;
            float heading=Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg;
            trip.Yaw=heading-trip.Hub.Bearing;
            int count=Mathf.CeilToInt(v.magnitude/.17f);
            for(int i=0;i<count;i++)
            {
                var before=trip.Hub.Position;
                trip.Walk(Vector2.up,v.magnitude/count);
                if(!TokyoPresence.Valid(network,TokyoPresence.Describe(trip),0))
                    Assert.Fail($"Rejected station coordinates at {trip.Hub.Position} on {trip.Line.Name}");
                steps.Observe(trip);
                Vector3 d=trip.Hub.Position-before;
                if(d.magnitude>.205f || d.magnitude<.0001f ||
                   Mathf.Abs(Mathf.DeltaAngle(trip.Yaw+trip.Hub.Bearing,heading))>.01f)
                    Assert.Fail($"Discontinuous walk at {before} toward {goal} on {trip.Line.Name}, delta {d}");
            }
            Assert.That(trip.Hub.Position.x,Is.EqualTo(x).Within(.03f));
            Assert.That(trip.Hub.Position.z,Is.EqualTo(z).Within(.03f));
            if(trip.InPassage)
            {
                Assert.That(trip.Use(),Is.EqualTo(Action.None));
                Assert.That(trip.AtStairs,Is.False);
            }
        }

        void Platform(string code,int direction)
        {
            Assert.That(trip.Hub.OnPlatform);
            Assert.That(trip.Stop.Name,Is.EqualTo("大手町"));
            Assert.That(trip.Line.Code,Is.EqualTo(code));
            Assert.That(trip.Direction,Is.EqualTo(direction));
            Assert.That(trip.Feet.y,Is.EqualTo(0).Within(.001f));
        }

        [Test]
        public void CompleteCircuitOnFootAndBoardTheOppositeMarunouchiService()
        {
            Start("M",1);
            Assert.That(trip.Stop.SidePlatforms);
            Walk(219.34f,trip.Hub.Position.z);
            Walk(219.34f,183);
            Walk(172,183);
            Walk(172,-2.6f);
            Walk(190,-2.6f);
            Assert.That(trip.Hub.OnStairs);
            Walk(201,-2.6f);
            Walk(201,.61f);
            Walk(223,.61f);
            Platform("T",1);
            Walk(201,.61f);
            Walk(201,-5.3f);
            Walk(174,-5.3f);
            Walk(174,0);
            Walk(.61f,0);
            Walk(.61f,25);
            Platform("C",1);
            Walk(.61f,-67);
            Walk(-28.61f,-67);
            Walk(-28.61f,-87);
            Platform("I",1);
            Assert.That(steps.Count,Is.EqualTo(4));
            Walk(-28.61f,-67);
            Walk(.61f,-67);
            Walk(.61f,23);
            Walk(1.95f,23);
            Walk(1.95f,75);
            Walk(.61f,75);
            Walk(.61f,96);
            Walk(30,96);
            Walk(30,183);
            Walk(205.88f,183);
            Walk(205.88f,206);
            Platform("M",-1);
            Walk(205.88f,235);
            Walk(206.06f,235);
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            Assert.That(trip.Next.Name,Is.EqualTo("淡路町"));
            steps.Observe(trip);
            Assert.That(steps.Count,Is.Zero);
            trip.Advance(trip.Dwell+trip.Run);
            Assert.That(trip.Hub,Is.Null);
        }

        [TestCase("I")]
        [TestCase("C")]
        [TestCase("T")]
        public void BothEdgesOfAnIslandLeadToBoardableTrains(string code)
        {
            Start(code,1);
            Assert.That(trip.Stop.SidePlatforms,Is.False);
            trip.Feet.z=trip.Line.DoorNear(-3);
            for(int sign=-1;sign<=1;sign+=2)
            {
                trip.Yaw=-90*sign;
                trip.Walk(Vector2.up,2*(trip.Mid-3.98f));
                Platform(code,sign);
                trip.Skip();
                Assert.That(trip.Use(),Is.EqualTo(Action.Board));
                Assert.That(trip.Use(),Is.EqualTo(Action.Leave));
                trip.Feet.x=trip.Side*3.98f;
            }
        }

        [Test]
        public void CentralEscalatorCarriesAStandingPassengerToTheLanding()
        {
            Start("C",1);
            Walk(3.29f,trip.Hub.Position.z);
            Walk(3.29f,25);
            Walk(-1.80f,25);
            Walk(-1.80f,20.5f);
            Assert.That(trip.Hub.OnEscalator);
            trip.Advance(12);
            Assert.That(trip.Hub.Position.y,Is.InRange(2.8f,3.1f));
            trip.Advance(12);
            Assert.That(trip.Hub.OnEscalator,Is.False);
            Assert.That(trip.Hub.Level,Is.EqualTo(1));
            Walk(-1.8f,0);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void DefaultMarunouchiHeadingLeadsThroughTheSouthGate(int direction)
        {
            Start("M",direction);
            for(int i=0;i<340;i++)trip.Walk(Vector2.up,.17f);
            Assert.That(trip.Hub.Level,Is.EqualTo(1));
            Assert.That(trip.Hub.Position.z,Is.LessThan(186));
        }

        [Test]
        public void NorthBridgeConnectsTheTwoMarunouchiSides()
        {
            Start("M",1);
            Walk(219.34f,trip.Hub.Position.z);
            Walk(219.34f,290);
            Walk(205.88f,290);
            Walk(205.88f,270);
            Platform("M",-1);
        }

        [Test]
        public void SideOfStairAndOuterWallStaySolid()
        {
            Start("M",1);
            trip.Feet=new(-7,0,40);
            trip.Yaw=90;
            trip.Walk(Vector2.up,4);
            Platform("M",1);
            Assert.That(trip.Feet.x,Is.LessThan(-6.25f));
            trip.Walk(Vector2.down,4);
            Assert.That(trip.Feet.x,Is.GreaterThan(-7.92f));
            trip.Reverse();
            Platform("M",1);
        }
    }
}
