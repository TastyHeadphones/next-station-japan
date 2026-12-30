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
                if(slot is 3 or 4 or 7 or 8)
                {
                    Assert.IsTrue(walking);
                    Assert.Greater(site.z*island,56);
                    continue;
                }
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

        [TestCase(-1)]
        [TestCase(1)]
        public void FootbridgeWalkersFollowBothFlightsWithoutCutsOrCollisions(int end)
        {
            int[] slots={3,4,7,8};
            var last=new Vector3[slots.Length];
            bool ascending=false,descending=false,east=false,west=false;
            for(int frame=0;frame<=1080;frame++)
            {
                // Cross midnight during a complete circuit on the live 10x clock.
                float hour=Mathf.Repeat(23.85f+frame/3600f,24);
                for(int i=0;i<slots.Length;i++)
                {
                    var p=KandaWalk.PassengerSite(end,slots[i],hour,out float yaw,out bool walking);
                    float z=p.z*end,offset=Mathf.Abs(Mathf.Abs(p.x)-KandaWalk.Island);
                    Assert.IsTrue(walking);
                    Assert.That(z,Is.InRange(56.24f,77.66f));
                    Assert.AreEqual(Mathf.Clamp((z-64)*.5f,0,4),p.y,.001f);
                    if(z<=72.65f)Assert.Less(offset,.8f,"handrail");
                    if(z<64 && Mathf.Abs(z-60)<.54f)Assert.Greater(offset,.6f,"column");
                    for(int j=0;j<i;j++)Assert.Greater(Vector3.Distance(p,last[j]),1f,"opposing flows");
                    if(frame>0)
                    {
                        var delta=p-last[i];
                        Assert.That(delta.magnitude,Is.InRange(.067f,.14f));
                        if(delta.y>.02f)ascending=true;
                        if(delta.y<-.02f)descending=true;
                        if(p.y==4 && p.x*last[i].x<=0){east|=delta.x>0;west|=delta.x<0;}
                        delta.y=0;
                        Assert.Greater(Vector3.Dot(delta.normalized,
                            Quaternion.Euler(0,yaw,0)*Vector3.forward),.99f,"walk facing");
                    }
                    last[i]=p;
                }
            }
            Assert.IsTrue(ascending && descending && east && west);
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
