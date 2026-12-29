using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class OtemachiGuideTests
    {
        const string Compass="↑↗→↘↓↙←↖";

        [TestCase(true)]
        [TestCase(false)]
        public void PrintedRoutesEndOnTheRightDeckInBothEditions(bool demo)
        {
            var paper=Resources.Load<Texture2D>("Showa/StationPlan");
            Assert.That(paper.width,Is.EqualTo(2000));
            Assert.That(paper.height,Is.EqualTo(1100));
            var points=new System.Collections.Generic.List<Vector2>();
            foreach(var t in TransferTickets.All(new TokyoNetwork(demo)))
            {
                if(t.Ordinal>8)continue;
                var trip=new TokyoTrip(t.First,t.FirstHub,t.FirstDirection);
                var start=trip.Feet;
                var hub=trip.Hub;
                hub.TracePlan(t.Second.Code,t.SecondDirection,points);
                Assert.That(points.Count,Is.InRange(5,260),t.Id);
                Assert.That(points[0],Is.EqualTo(hub.PlanPosition));
                foreach(var p in points)
                {
                    Assert.That(p.x,Is.InRange(104f,910f),t.Id);
                    Assert.That(p.y,Is.InRange(76f,490f),t.Id);
                }
                // These bounds are read from the four coloured bars on the
                // 1000 x 550 print. The two red lines cannot be interchanged.
                var end=points[^1];
                switch(t.Second.Code)
                {
                    case "M":
                        Assert.That(end.x,Is.EqualTo(t.SecondDirection>0?618:592).Within(6));
                        Assert.That(end.y,Is.InRange(80f,176f));break;
                    case "T":
                        Assert.That(end.y,Is.EqualTo(358).Within(5));
                        Assert.That(end.x,Is.InRange(484f,895f));break;
                    case "C":
                        Assert.That(end.x,Is.EqualTo(202).Within(9));
                        Assert.That(end.y,Is.InRange(224f,391f));break;
                    case "I":
                        Assert.That(end.x,Is.EqualTo(149).Within(9));
                        Assert.That(end.y,Is.InRange(349f,488f));break;
                    default:Assert.Fail(t.Id);break;
                }
                hub.TracePlan(t.First.Code,t.FirstDirection,points);
                Assert.That(points,Is.Empty,"same platform");
                hub.TracePlan(t.Second.Code,0,points);
                Assert.That(points,Is.Empty,"bad direction");
                Assert.That(trip.Feet,Is.EqualTo(start));
            }
        }

        static int Metres(string label)
        {
            Assert.That(label,Does.EndWith(" m"));
            Assert.That(Compass.IndexOf(label[0]),Is.GreaterThanOrEqualTo(0));
            return int.Parse(label.Substring(1,label.Length-3).Trim());
        }

        [Test]
        public void AllTicketTransfersHaveFiniteWalkingDirectionsWithoutMovingTheRider()
        {
            var network=new TokyoNetwork(false);
            foreach(var t in TransferTickets.All(network))
            {
                var trip=new TokyoTrip(t.First,t.FirstHub,t.FirstDirection);
                // A trip created at a terminal already faces the return service.
                int direction=t.First.Neighbour(t.FirstHub,t.FirstDirection)<0?-t.FirstDirection:t.FirstDirection;
                Assert.AreEqual(direction,trip.Direction,t.Id);
                Vector3 start=trip.Feet;
                string label=trip.Transfer.GuideTo(t.Second.Code,t.SecondDirection);
                if(t.Ordinal==15)Assert.That(Metres(label),Is.InRange(4,7),t.Id);
                else Assert.That(Metres(label),Is.InRange(trip.Kanda==null?10:1,900),t.Id);
                int arrow=Compass.IndexOf(label[0]);
                trip.Yaw+=90;
                string turned=trip.Transfer.GuideTo(t.Second.Code,t.SecondDirection);
                Assert.AreEqual((arrow+6)%8,Compass.IndexOf(turned[0]),t.Id);
                Assert.AreEqual(Metres(label),Metres(turned));
                Assert.AreEqual(start,trip.Feet);
                Assert.AreSame(t.First,trip.Line);
                Assert.AreEqual(direction,trip.Direction,t.Id);
            }
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void MarunouchiOppositeSideRequiresABridgeAndSouthGateShortensTheTransfer(int side)
        {
            var line=new TokyoNetwork().Line("M");
            var trip=new TokyoTrip(line,line.Index("大手町"),side);
            var guide=trip.Hub;
            Assert.AreEqual("0 m",guide.GuideTo("M",side));
            Assert.That(Metres(guide.GuideTo("M",-side)),Is.GreaterThan(45));
            int before=Metres(guide.GuideTo("T",1));
            for(int i=0;i<340;i++)
            {
                Vector2 previous=guide.PlanPosition;
                trip.Walk(Vector2.up,.17f);
                Assert.That(Vector2.Distance(previous,guide.PlanPosition),Is.LessThan(1.2f),
                    "no marker jump on either stair landing");
            }
            Assert.AreEqual(1,guide.Level);
            Assert.That(Metres(guide.GuideTo("T",1)),Is.LessThan(before-30));
        }

        [TestCase("C")]
        [TestCase("I")]
        [TestCase("T")]
        public void IslandDistinguishesTheTwoBoardingEdges(string code)
        {
            var line=new TokyoNetwork().Line(code);
            var trip=new TokyoTrip(line,line.Index("大手町"),1);
            Assert.AreEqual("0 m",trip.Hub.GuideTo(code,1));
            Assert.That(Metres(trip.Hub.GuideTo(code,-1)),Is.InRange(1,60));
            Assert.AreEqual("",trip.Hub.GuideTo("Z",1));
            Assert.AreEqual("",trip.Hub.GuideTo(code,0));
        }
    }
}
