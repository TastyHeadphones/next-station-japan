using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class KandaPresenceTests
    {
        TokyoNetwork network;
        [SetUp] public void Setup()=>network=new TokyoNetwork(false);

        TokyoTrip Visit(string code,int sign,double clock)
        {
            var line=network.Line(code);
            var t=new TokyoTrip(line,line.Index("御茶ノ水"),sign);
            t.SyncTo(clock);
            return t;
        }

        static Vector3 Site(TokyoTrip viewer,Vector3 world)
        {
            KandaRail.Frame(viewer,out var origin,out var frame);
            return Quaternion.Inverse(frame)*(world-origin);
        }

        static Vector3 Project(TokyoTrip viewer,Pose p)
        {
            Assert.IsTrue(TokyoPresence.TryProject(viewer,p,out var world,out _));
            return Site(viewer,world);
        }

        [TestCase("JC",1)]
        [TestCase("JC",-1)]
        [TestCase("JB",1)]
        [TestCase("JB",-1)]
        public void BothDoorCrossingsStayOnTheSameIslandWhenTheObserverChangesLines(string code,int sign)
        {
            var line=network.Line(code);
            double clock=line.Timetable.Offset(line.Index("御茶ノ水"),sign)+5;
            var rider=Visit(code,sign,clock);
            var other=Visit(code=="JC"?"JB":"JC",-sign,clock);
            var along=Visit(code,sign,clock);
            var observer=TokyoPresence.Describe(other);
            foreach(bool board in new[]{true,false})
            {
                var motion=new PassengerMotion();
                var before=TokyoPresence.Describe(rider);
                motion.Push(before,0);
                Assert.AreEqual(board?Action.Board:Action.Leave,rider.Use());
                var after=TokyoPresence.Describe(rider);
                after.sequence++;
                motion.Push(after,.07,other);
                var aboard=board?after:before;
                Assert.IsFalse(TokyoPresence.Visible(network,observer,aboard));
                Assert.IsFalse(TokyoPresence.Nearby(network,observer,aboard,clock));
                Assert.IsFalse(TokyoPresence.Nearby(network,aboard,observer,clock));
                var previous=Project(other,before);
                bool passed=false,finished=false;
                for(int i=0;i<160;i++)
                {
                    double now=.07+i/60d;
                    // At the rebasing seam the two rail axes differ by 180°.
                    var viewer=i is >=23 and <44?along:other;
                    if(i>0 && i%4==0)
                    {
                        after.sequence++;
                        motion.Push(after,now,viewer);
                    }
                    var sample=motion.Sample(after,now);
                    Assert.AreEqual(after.feet,sample.feet);
                    Assert.AreEqual(board,sample.riding);
                    Assert.IsTrue(TokyoPresence.TryProject(viewer,sample,out var world,out var yaw));
                    bool stepping=motion.StepThroughDoor(viewer,now,ref world,ref yaw);
                    if(i==0)Assert.IsTrue(stepping);
                    var site=Site(viewer,world);
                    var travel=motion.FloorTravel(sample,yaw,stepping);
                    if(stepping)
                    {
                        // A switch of railway axes cannot add half an island
                        // to the stride or reverse the walking direction.
                        KandaRail.Frame(viewer,out _,out var axes);
                        Assert.Less((Quaternion.Inverse(axes)*travel-(site-previous)).magnitude,
                            .0002f,"Stride at frame "+i);
                    }
                    else Assert.AreEqual(Vector3.zero,travel);
                    Assert.Less(Vector3.Distance(site,previous),.045f,"Frame "+i);
                    var local=KandaWalk.Track(code,sign,site);
                    if(local.x*rider.Side is >1.14f and <1.90f)
                    {
                        Assert.AreEqual(aboard.feet.z,local.z,.001f);
                        passed=true;
                    }
                    previous=site;
                    if(!stepping){finished=true;break;}
                }
                Assert.IsTrue(passed && finished);
                Assert.Less(Vector3.Distance(previous,Project(other,after)),.001f);
            }
        }

        [TestCase("JC",1)]
        [TestCase("JC",-1)]
        [TestCase("JB",1)]
        [TestCase("JB",-1)]
        public void FriendUsesTheExactApproachingAndDepartingServiceOnTheOtherTrack(string code,int sign)
        {
            var line=network.Line(code);
            int station=line.Index("御茶ノ水"),from=line.Neighbour(station,-sign);
            double start=line.Timetable.Offset(from,sign)+line.Timetable.Interval*5;
            var rider=new TokyoTrip(line,from,sign);
            rider.SyncTo(start+5);
            Assert.AreEqual(Action.Board,rider.Use());
            double arrival=start+line.Timetable.Duration(from,sign);
            var viewer=Visit(code=="JC"?"JB":"JC",-sign,arrival-5);
            rider.SyncTo(arrival-5);
            var approach=TokyoPresence.Describe(rider);
            void At(Pose p,float z)
            {
                var expected=KandaWalk.Site(code,sign,p.feet+Vector3.forward*z);
                Assert.Less(Vector3.Distance(expected,Project(viewer,p)),.001f);
            }
            At(approach,-sign*rider.Path(5));
            viewer.SyncTo(arrival+.1);
            At(approach,0); // The last packet still identifies the previous stop.
            rider.SyncTo(arrival+.1);
            var inCar=TokyoPresence.Describe(rider);
            At(inCar,0);
            viewer.SyncTo(arrival+36);
            At(inCar,sign*rider.Path(5));
            viewer.SyncTo(arrival+74);
            Assert.IsFalse(TokyoPresence.TryProject(viewer,inCar,out _,out _),"The background train has been culled.");
            viewer.SyncTo(arrival+line.Timetable.Interval+5);
            Assert.IsFalse(TokyoPresence.TryProject(viewer,inCar,out _,out _),"A later departure is a different train.");
        }

        [TestCase("JC",1)]
        [TestCase("JC",-1)]
        [TestCase("JB",1)]
        [TestCase("JB",-1)]
        public void MovingTrainAgreesWithBothPlatformEdgesAndTheRider(string code,int sign)
        {
            var line=network.Line(code);
            int stop=line.Index("御茶ノ水"),from=line.Neighbour(stop,-sign);
            double start=line.Timetable.Offset(from,sign)+line.Timetable.Interval*5;
            double arrival=start+line.Timetable.Duration(from,sign);
            var rider=new TokyoTrip(line,from,sign);
            rider.SyncTo(start+5);
            Assert.AreEqual(Action.Board,rider.Use());
            var edge=Visit(code,sign,arrival);
            var across=Visit(code=="JC"?"JB":"JC",-sign,arrival);
            foreach(double seconds in new[]{-34d,-15,-5,-.1,.1,10,31,31.1,36,46,65})
            {
                double now=arrival+seconds;
                rider.SyncTo(now);
                edge.SyncTo(now);
                across.SyncTo(now);
                Assert.IsTrue(rider.Riding);
                Assert.That(edge.TrainZ,Is.EqualTo(-KandaRail.StationZ(rider)).Within(.005f),seconds.ToString());
                var p=TokyoPresence.Describe(rider);
                var expected=Project(rider,p);
                Assert.Less(Vector3.Distance(expected,Project(edge,p)),.005f,"same edge "+seconds);
                Assert.Less(Vector3.Distance(expected,Project(across,p)),.005f,"across island "+seconds);
            }
        }

        [Test]
        public void PlatformStaysFixedAsTheLocalTrainClimbsAndTurnsAway()
        {
            var line=network.Line("JB");
            int station=line.Index("御茶ノ水");
            double at=line.Timetable.Offset(station,1);
            var rider=Visit("JB",1,at+5);
            var walker=TokyoPresence.Describe(Visit("JC",-1,at+5));
            Assert.AreEqual(Action.Board,rider.Use());
            rider.SyncTo(at+rider.Dwell+28);
            Assert.That(rider.Travel,Is.InRange(147f,490f));
            Assert.IsTrue(TokyoPresence.TryProject(rider,walker,out var body,out float yaw));
            Assert.Less(Vector3.Distance(walker.feet,Site(rider,body)),.001f);
            Assert.Less(body.y,-1);
            KandaRail.Frame(rider,out _,out var rotation);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(walker.yaw+rotation.eulerAngles.y,yaw)),.001f);
            rider.SyncTo(at+line.Timetable.Duration(station,1)-4);
            Assert.Greater(rider.Travel,585);
            Assert.IsFalse(TokyoPresence.TryProject(rider,walker,out _,out _));
        }
    }
}
