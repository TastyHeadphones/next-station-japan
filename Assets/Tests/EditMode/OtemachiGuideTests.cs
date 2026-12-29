using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class OtemachiGuideTests
    {
        const string Compass="↑↗→↘↓↙←↖";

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
            for(int i=0;i<340;i++)trip.Walk(Vector2.up,.17f);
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
