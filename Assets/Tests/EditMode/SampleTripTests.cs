using NUnit.Framework;

namespace Shiosai.Tests
{
    public sealed class SampleTripTests
    {
        const string Solo="-nsj-otemachi-solo", Pair="-nsj-otemachi-pair";
        [TestCase(Solo,SampleTrip.Mode.Alone)]
        [TestCase(Pair,SampleTrip.Mode.Together)]
        [TestCase(" "+Pair,SampleTrip.Mode.Standard)]
        [TestCase(Pair+"=1",SampleTrip.Mode.Standard)]
        [TestCase("+connect_lobby 3 "+Pair,SampleTrip.Mode.Standard)]
        [TestCase("-nsj-host",SampleTrip.Mode.Standard)]
        public void OnlyExplicitProcessArgumentsSelectTheSample(string option,SampleTrip.Mode mode)
        {
            Assert.AreEqual(mode,SampleTrip.Read(new[]{"player",option,"-noaudio"}));
            Assert.IsFalse(SampleTrip.Active);
            Assert.AreEqual(16,SampleTrip.Capacity);
        }

        [TestCase(Solo,Pair)]
        [TestCase(Pair,Solo)]
        public void AmbiguousAssignmentDoesNotConnect(string one,string two)
        {
            Assert.AreEqual(SampleTrip.Mode.Alone,SampleTrip.Read(new[]{one,"+connect_lobby","3",two}));
        }

        [Test]
        public void BothGroupsHaveTheSamePrintedConnection()
        {
            var network=new TokyoNetwork(true);
            var tickets=TransferTickets.All(network);
            Assert.AreEqual(4,network.Lines.Count);
            Assert.AreEqual(8,tickets.Length);
            var trip=tickets[SampleTrip.Ticket-1];
            Assert.AreEqual("東京",trip.First.Stops[trip.Origin].Name);
            Assert.AreEqual("大手町",trip.First.Stops[trip.FirstHub].Name);
            Assert.AreEqual("大手町",trip.Second.Stops[trip.SecondHub].Name);
            Assert.AreEqual("日比谷",trip.Second.Stops[trip.Destination].Name);
            Assert.AreEqual("M",trip.First.Code);
            Assert.AreEqual("C",trip.Second.Code);
        }
    }
}
