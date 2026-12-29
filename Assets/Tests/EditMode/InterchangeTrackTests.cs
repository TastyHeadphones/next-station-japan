using NUnit.Framework;

namespace Shiosai.Tests
{
    public sealed class InterchangeTrackTests
    {
        TokyoNetwork network;

        [SetUp]
        public void SetUp()=>network=new TokyoNetwork(false);

        [Test]
        public void EveryOnwardLegMatchesItsDepartureBoard()
        {
            int[] tracks={1,5,2,4,6,2,1,3,5,1,4,1,1,1,1,2};
            var tickets=TransferTickets.All(network);
            Assert.AreEqual(tracks.Length,tickets.Length);
            foreach(var ticket in tickets)
            {
                Assert.GreaterOrEqual(ticket.Second.Neighbour(ticket.SecondHub,ticket.SecondDirection),0,ticket.Id);
                Assert.AreEqual(tracks[ticket.Ordinal-1],
                    InterchangeTrack.Number(ticket.Second,ticket.SecondHub,ticket.SecondDirection),ticket.Id);
            }
        }

        [TestCase("大手町","M",1,2)]
        [TestCase("大手町","T",3,4)]
        [TestCase("大手町","C",5,6)]
        [TestCase("大手町","I",2,1)]
        [TestCase("新宿","M",1,2)]
        [TestCase("新宿","S",5,4)]
        [TestCase("御茶ノ水","JC",1,4)]
        [TestCase("御茶ノ水","JB",3,2)]
        [TestCase("東京","JO",1,4)]
        [TestCase("東京","M",1,2)]
        [TestCase("赤坂見附","G",1,3)]
        [TestCase("赤坂見附","M",2,4)]
        public void BothDirectionsMatchSigns(string station,string code,int forward,int reverse)
        {
            var line=network.Line(code);
            int stop=line.Index(station);
            Assert.AreEqual(forward,InterchangeTrack.Number(line,stop,1));
            Assert.AreEqual(reverse,InterchangeTrack.Number(line,stop,-1));
        }

        [Test]
        public void UnsignedPlatformsDoNotBorrowNumbersFromOtherLines()
        {
            var metro=network.Line("M");
            var loop=network.Line("JY");
            var demo=new TokyoNetwork(true).Line("M");
            Assert.Zero(InterchangeTrack.Number(metro,metro.Index("御茶ノ水"),1));
            Assert.Zero(InterchangeTrack.Number(loop,loop.Index("東京"),-1));
            Assert.Zero(InterchangeTrack.Number(demo,demo.Index("赤坂見附"),1));
            Assert.AreEqual(2,InterchangeTrack.Number(demo,demo.Index("大手町"),-1));
        }

        [Test]
        public void InvalidStopsAndDirectionsAreNeverNumbered()
        {
            var line=network.Line("T");
            int stop=line.Index("大手町");
            Assert.Zero(InterchangeTrack.Number(null,stop,-1));
            Assert.Zero(InterchangeTrack.Number(line,-1,1));
            Assert.Zero(InterchangeTrack.Number(line,line.Count,-1));
            Assert.Zero(InterchangeTrack.Number(line,stop,0));
            Assert.Zero(InterchangeTrack.Number(line,stop,-2));
            Assert.Zero(InterchangeTrack.Number(line,stop,2));
        }
    }
}
