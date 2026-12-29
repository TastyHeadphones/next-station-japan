using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class OtemachiUnderpassTests
    {
        TokyoTrip trip;
        TokyoNetwork network;
        Vector3 Site=>trip.Hub.Position;

        void Walk(float x,float z)
        {
            Vector3 goal=new(x,Site.y,z);
            Vector3 distance=goal-Site;
            int count=Mathf.CeilToInt(distance.magnitude/.16f);
            trip.Yaw=Mathf.Atan2(distance.x,distance.z)*Mathf.Rad2Deg-trip.Hub.Bearing;
            for(int i=0;i<count;i++)
            {
                Vector3 before=Site;
                trip.Walk(Vector2.up,distance.magnitude/count);
                // The full platform flight climbs 2.64 m per 5.12 m run,
                // slightly steeper than the underpass's one-in-two grade.
                if(Mathf.Abs(Site.y-before.y)>.086f)
                    Assert.Fail($"Unexpected vertical jump at {before} → {Site}");
                if(!TokyoPresence.Valid(network,TokyoPresence.Describe(trip),0))
                    Assert.Fail($"Multiplayer rejected a walking passenger at {Site}");
            }
            Assert.That(Site.x,Is.EqualTo(x).Within(.02f));
            Assert.That(Site.z,Is.EqualTo(z).Within(.02f));
        }

        [SetUp]
        public void ArriveFromWestTicketGate()
        {
            network=new TokyoNetwork();
            var line=network.Line("T");
            trip=new TokyoTrip(line,line.Index("大手町"),1);
            // Start on the Tōzai island just east of its west stair.
            trip.Feet=new Vector3(trip.Mid-.61f,0,-33);
            Walk(201,.61f);
            Walk(201,3.2f);
            Walk(243,3.2f);
            Assert.That(trip.Hub.Level,Is.EqualTo(2));
        }

        [TestCase(1.2f)]
        [TestCase(-1.2f)]
        public void WalkBothWaysWithoutChangingConcourseOrLine(float lane)
        {
            Walk(243,lane);
            Walk(247.44f,lane);
            Assert.That(Site.y,Is.EqualTo(-.48f).Within(.01f));
            Assert.That(trip.Hub.OnStairs);
            Walk(254,lane);
            Assert.That(Site.y,Is.EqualTo(-.96f).Within(.01f));
            Assert.That(trip.Hub.OnStairs,Is.False);
            Assert.That(trip.Hub.Level,Is.EqualTo(2));
            Assert.That(trip.Prompt,Is.EqualTo(Action.None));
            var floating=TokyoPresence.Describe(trip);
            floating.feet.y=0;
            Assert.That(TokyoPresence.Valid(network,floating,0),Is.False);
            Walk(260.56f,lane);
            Assert.That(Site.y,Is.EqualTo(-.48f).Within(.01f));
            Assert.That(trip.Hub.OnStairs);
            Walk(265,lane);
            Assert.That(Site.y,Is.EqualTo(0).Within(.01f));
            Walk(254,lane);
            Walk(254,-lane);
            Walk(243,-lane);
            Assert.That(Site.y,Is.EqualTo(0).Within(.01f));
            Assert.That(trip.Hub.Level,Is.EqualTo(2));
            Assert.That(trip.Line.Code,Is.EqualTo("T"));
        }

        [Test]
        public void RailsBlockLongitudinalAndSidewaysShortcuts()
        {
            Walk(243,0);
            trip.Yaw=0;
            trip.Walk(Vector2.up,8);
            Assert.That(Site.x,Is.InRange(245.7f,246f));
            Assert.That(Site.y,Is.EqualTo(0).Within(.01f));
            Walk(Site.x,1.2f);
            Walk(247.44f,1.2f);
            trip.Yaw=90;
            trip.Walk(Vector2.up,2);
            Assert.That(Site.z,Is.InRange(.28f,.43f));
            trip.Walk(Vector2.down,6);
            Assert.That(Site.z,Is.InRange(3.49f,3.64f));
            Assert.That(Site.y,Is.EqualTo(-.48f).Within(.01f));
        }
    }
}
