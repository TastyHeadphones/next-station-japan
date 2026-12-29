using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class KandaCrowdTests
    {
        TokyoNetwork network;
        [SetUp] public void Setup()=>network=new TokyoNetwork(false);

        [TestCase("JB",1)]
        [TestCase("JB",-1)]
        [TestCase("JC",1)]
        [TestCase("JC",-1)]
        public void StationPeopleStayOnBothIslandsAcrossTrackChanges(string code,int direction)
        {
            var line=network.Line(code);
            var trip=new TokyoTrip(line,line.Index("御茶ノ水"),direction);
            KandaRail.Frame(trip,out var origin,out var rotation);
            for(int island=-1;island<=1;island+=2)
            for(int slot=0;slot<9;slot++)
            {
                var site=KandaWalk.PassengerSite(island,slot,8,out float yaw,out bool walking);
                var local=origin+rotation*site;
                Assert.Less(Vector3.Distance(site,KandaWalk.Site(code,direction,local)),.001f);
                float offset=site.x-island*KandaWalk.Island;
                Assert.That(Mathf.Abs(offset),Is.InRange(1f,3.7f));
                Assert.Less(Mathf.Abs(site.z),KandaWalk.Stairs-2);
                if(walking)continue;
                Assert.Greater(Mathf.Abs(site.z-line.DoorNear(site.z)),1.8f);
                Assert.Greater((Quaternion.Euler(0,yaw,0)*Vector3.forward).x*offset,2);
                if(island==trip.Side && slot==(code=="JC"?0:1))
                    Assert.That(Vector3.Distance(local,trip.Feet),Is.InRange(12f,22f));
            }
        }

        [Test]
        public void CurvedApproachTracksTheRidingCameraPivot()
        {
            var line=network.Line("JB");
            var trip=new TokyoTrip(line,line.Index("秋葉原"),-1);
            Assert.AreEqual(Action.Board,trip.Use());
            trip.Advance(trip.Dwell+trip.Run-trip.Time-24);
            Assert.Less(trip.ToZ,-147f);
            KandaRail.Frame(trip,out var origin,out var rotation);
            float d=trip.Feet.z-trip.ToZ;
            var pivot=origin+rotation*KandaRail.Site("JB",-1,d);
            Assert.Less(Vector3.Distance(pivot,Vector3.forward*trip.Feet.z),.001f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(rotation.eulerAngles.y,-KandaRail.Yaw("JB",d))),.001f);
        }

        [Test]
        public void WalkerLanesStayClearOfPolesStairsAndEachOtherAcrossMidnight()
        {
            for(int slot=2;slot<=5;slot+=3)
            {
                var start=KandaWalk.PassengerSite(1,slot,0,out _,out _);
                Assert.AreEqual(start,KandaWalk.PassengerSite(1,slot,24,out _,out _));
                for(int s=0;s<216;s++)
                {
                    var p=KandaWalk.PassengerSite(1,slot,s/360f,out _,out bool walking);
                    Assert.IsTrue(walking);
                    Assert.Less(Mathf.Abs(p.z),KandaWalk.Stairs-2);
                    Assert.That((p.x-KandaWalk.Island)*(slot==2?1:-1),Is.InRange(1f,1.8f));
                }
            }
        }
    }
}
