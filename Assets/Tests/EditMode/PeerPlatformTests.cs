using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is=UnityEngine.TestTools.Constraints.Is;

namespace Shiosai.Tests
{
    public sealed class PeerPlatformTests
    {
        TokyoNetwork network;
        [SetUp] public void Setup()=>network=new TokyoNetwork(false);

        [Test]
        public void BothBoardingPointsOnEveryTicketArePlatformsWithoutFrameAllocations()
        {
            var tickets=TransferTickets.All(network);
            var transfers=new Pose[tickets.Length];
            foreach(var t in tickets)
            {
                var start=TokyoPresence.Describe(new TokyoTrip(t.First,t.Origin,t.FirstDirection));
                Assert.That(Journey.AtTicketStart(t,start),Is.True,t.Id);
                var next=TokyoPresence.Describe(new TokyoTrip(t.Second,t.SecondHub,t.SecondDirection));
                next.ticket=(byte)t.Ordinal;
                Assert.That(TokyoPresence.OnPlatform(network,next),Is.True,t.Id);
                transfers[t.Ordinal-1]=next;
            }
            Assert.That(()=>
            {
                foreach(var p in transfers)TokyoPresence.OnPlatform(network,p);
            },Is.Not.AllocatingGCMemory());
        }

        [TestCase("M","大手町",230,0,1)] // B2 passage at the same height as the M tracks
        [TestCase("T","大手町",247.44f,-.48f,-1.2f)]
        [TestCase("M","東京",-60,-4,38)] // Transfer stair passing through the M deck elevation
        [TestCase("JO","東京",-60,-14,13)]
        [TestCase("G","赤坂見附",0,-1.8f,22)]
        [TestCase("JB","御茶ノ水",-8.26f,2,68)]
        [TestCase("JC","御茶ノ水",0,4,76)]
        [TestCase("M","新宿",-119,0,-270)]
        [TestCase("S","新宿",-88.41f,-9,-413)]
        public void ValidPassagesAndStairsAreNotPlatforms(string code,string station,float x,float y,float z)
        {
            var l=network.Line(code);
            var pose=TokyoPresence.Describe(new TokyoTrip(l,l.Index(station),1));
            pose.feet=new Vector3(x,y,z);
            Assert.That(TokyoPresence.Valid(network,pose,0));
            Assert.That(TokyoPresence.OnPlatform(network,pose),Is.False);
        }

        [Test]
        public void WrongDeckTrainAndMalformedPosesCannotOfferBoarding()
        {
            var m=network.Line("M");
            var trip=new TokyoTrip(m,m.Index("赤坂見附"),-1);
            trip.SyncTo(m.Timetable.Offset(trip.Index,-1)+5);
            var lower=TokyoPresence.Describe(trip);
            Assert.That(TokyoPresence.OnPlatform(network,lower));
            void Reject(Pose p)=>Assert.That(TokyoPresence.OnPlatform(network,p),Is.False);
            var bad=lower; bad.feet.y=0; Reject(bad);
            bad=lower; bad.stop=ushort.MaxValue; Reject(bad);
            bad=lower; bad.route=0; Reject(bad);
            bad=lower; bad.feet.x=float.NaN; Reject(bad);
            bad=lower; bad.yaw=float.PositiveInfinity; Reject(bad);
            bad=lower; bad.arrival=double.NaN; Reject(bad);
            bad=lower; bad.seat=1; Reject(bad);
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            Reject(TokyoPresence.Describe(trip));
        }
    }
}
