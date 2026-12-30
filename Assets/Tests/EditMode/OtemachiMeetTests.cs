using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class OtemachiMeetTests
    {
        TokyoNetwork network;

        [SetUp]
        public void BuildNetwork() => network=new TokyoNetwork();

        TokyoTrip Start(string code,int sign=1)
        {
            var line=network.Line(code);
            var trip=new TokyoTrip(line,line.Index("大手町"),sign);
            trip.SyncTo(780);
            return trip;
        }

        Pose At(string code,Vector3 point,float yaw=0,int direction=1)
        {
            var pose=TokyoPresence.Describe(Start(code,direction));
            pose.feet=point;
            pose.yaw=yaw;
            return pose;
        }

        TokyoTrip Meet(Pose anchor,string fromLine)
        {
            var target=Start(fromLine);
            Assert.That(OtemachiWalk.ValidWalker(network,anchor),Is.True,$"Anchor {anchor.feet}");
            Assert.That(OtemachiWalk.TryMeet(target,anchor),Is.True);
            target.SyncTo(780);
            var result=TokyoPresence.Describe(target);
            Assert.That(result.route,Is.EqualTo(anchor.route));
            Assert.That(result.direction,Is.EqualTo(anchor.direction));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(anchor.yaw,result.yaw)),Is.LessThan(.01f));
            Assert.That(Vector3.Distance(anchor.feet,result.feet),Is.InRange(.66f,1.16f));
            Assert.That(OtemachiWalk.ValidWalker(network,result),Is.True);
            Assert.That(TokyoPresence.Valid(network,result,780),Is.True);
            Assert.That(TokyoPresence.Nearby(network,anchor,result,780),Is.True);
            return target;
        }

        static readonly Dictionary<int,Pose> Empty=new();
        static readonly Dictionary<int,float> Unseen=new();

        static Welcome RoundTrip(Welcome offer)
        {
            if(Mirror.Writer<Welcome>.write==null || Mirror.Reader<Welcome>.read==null)
                typeof(Welcome).Assembly.GetType("Mirror.GeneratedNetworkCode",true)
                    .GetMethod("InitReadWriters").Invoke(null,null);
            var writer=new Mirror.NetworkWriter();
            writer.Write(offer);
            var reader=new Mirror.NetworkReader(writer.ToArraySegment());
            var delivered=reader.Read<Welcome>();
            Assert.Zero(reader.Remaining);
            return delivered;
        }

        [TestCase("C",1,4f,1)]
        [TestCase("C",-1,9f,1)]
        [TestCase("T",1,.15f,2)]
        [TestCase("I",-1,11.05f,1)]
        public void FullStairUsesItsOwnLandingWithoutStackingOrMovingTheHost(
            string code,int direction,float distance,int floor)
        {
            // The Chiyoda belt always moves up. The shared bank stairs
            // use the landing on the same half of the flight.
            bool belt=code=="C";
            float rise=floor==2?distance*2.64f/5.12f:5.28f-(11.2f-distance)*2.64f/5.12f;
            var host=At(code,belt?new(-1.8f,distance*5.28f/11.2f,21-distance):
                new(196.2f-distance,rise,floor==2?-2.6f:-5.4f),belt?180:90,direction);
            var anchor=RideSession.JoinAnchor(host);
            Assert.IsTrue(OtemachiWalk.ValidWalker(network,anchor));
            var slots=new WelcomeSpots();
            var offers=new Stack<Welcome>();
            for(int id=1;id<=15;id++)
            {
                byte assigned=slots.Assign(id,network,anchor,780,1,Empty,Unseen,out var meeting);
                Assert.That(assigned,Is.InRange((byte)145,(byte)240),$"Guest {id} had no reservation");
                offers.Push(RoundTrip(new Welcome{id=id,anchor=meeting,standingSpot=assigned,
                    sync=new Schedule{version=RideScope.Current.Protocol,time=780}}));
            }
            var live=new List<Pose>();
            int overflow=0;
            while(offers.Count>0)
            {
                var offer=offers.Pop();
                Assert.IsTrue(TokyoPresence.Valid(network,offer.anchor,offer.sync.time));
                Assert.IsTrue(TokyoPresence.ValidStandingSpot(network,offer.anchor,offer.id,offer.standingSpot));
                var guest=Start(code,direction);
                Assert.IsTrue(OtemachiWalk.TryMeet(guest,offer.anchor,assigned:offer.standingSpot));
                var actual=TokyoPresence.Describe(guest);
                Assert.IsTrue(TokyoPresence.Valid(network,actual,780));
                Assert.AreEqual(anchor.route,actual.route);
                Assert.AreEqual(anchor.direction,actual.direction);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(anchor.yaw,actual.yaw)),.01f);
                Assert.Greater(Vector2.Distance(new(actual.feet.x,actual.feet.z),new(host.feet.x,host.feet.z)),.599f);
                foreach(var other in live)
                {
                    var d=other.feet-actual.feet;
                    if(Mathf.Abs(d.y)<1.9f)Assert.Greater(d.x*d.x+d.z*d.z,.599f*.599f);
                }
                if(offer.anchor.feet==anchor.feet)
                {
                    Assert.IsTrue(guest.Hub.OnStairs);
                    Assert.AreEqual(belt,guest.Hub.OnEscalator);
                }
                else
                {
                    overflow++;
                    Assert.IsFalse(guest.Hub.OnStairs);
                    Assert.AreEqual(floor,guest.Hub.Level);
                    Assert.IsTrue(guest.InPassage);
                    if(belt)
                    {
                        Assert.That(actual.feet.z,Is.InRange(7.849f,9.151f));
                        if(actual.feet.x<-.74f)Assert.LessOrEqual(actual.feet.z,8.501f);
                    }
                    else if(floor==2)Assert.Greater(actual.feet.x,196.84f);
                    else Assert.Less(actual.feet.x,184.36f);
                }
                live.Add(actual);
            }
            Assert.That(overflow,Is.InRange(1,14),"The flight must be saturated");
            Assert.AreEqual(RideSession.JoinAnchor(host),anchor);
            slots.Release(1);
            Assert.AreNotEqual(0,slots.Assign(1,network,anchor,780,2,Empty,Unseen,out var released));
            Assert.AreEqual(anchor,released,"A free spot on the flight takes priority");
        }

        [TestCase(.2f,15)]
        [TestCase(.2f,60)]
        [TestCase(5.8f,285)]
        [TestCase(5.8f,345)]
        public void FinalGuestCanUseTheSideOfTheLandingWhenTheBeltAndStraightExitAreFull(
            float distance,float yaw)
        {
            // These bearings exhaust five spots on the belt and nine at
            // the first landing reference. A zero offer would put the last
            // guest on top of the first one before any poses arrive.
            var host=At("C",new(-1.8f,distance*5.28f/11.2f,21-distance),yaw);
            var anchor=RideSession.JoinAnchor(host);
            var slots=new WelcomeSpots();
            var live=new Dictionary<int,Pose>();
            var seen=new Dictionary<int,float>();
            int ridingBelt=0;
            for(int id=1;id<=14;id++)
            {
                byte spot=slots.Assign(id,network,anchor,780,1,Empty,Unseen,out var reference);
                Assert.AreNotEqual(0,spot);
                Assert.That(reference.feet.x,Is.EqualTo(anchor.feet.x).Within(.001f));
                var guest=Start("C");
                Assert.IsTrue(OtemachiWalk.TryMeet(guest,reference,assigned:spot));
                if(guest.Hub.OnEscalator)ridingBelt++;
                live[id]=TokyoPresence.Describe(guest);
                seen[id]=1;
            }
            Assert.AreEqual(5,ridingBelt);
            byte last=slots.Assign(15,network,anchor,780,1,Empty,Unseen,out var side);
            Assert.That(last,Is.InRange((byte)145,(byte)240));
            var offer=RoundTrip(new Welcome{id=15,anchor=side,standingSpot=last});
            Assert.IsFalse(WelcomeSpots.NeedsRoster(network,offer));
            Assert.IsTrue(TokyoPresence.Valid(network,offer.anchor,780));
            Assert.IsTrue(TokyoPresence.ValidStandingSpot(network,offer.anchor,15,offer.standingSpot));
            Assert.AreEqual(anchor.yaw,offer.anchor.yaw);
            Assert.Greater(Mathf.Abs(offer.anchor.feet.x-anchor.feet.x),1);
            Assert.That(offer.anchor.feet.z,Is.EqualTo(9).Within(.001f));
            var final=Start("C");
            Assert.IsTrue(OtemachiWalk.TryMeet(final,offer.anchor,assigned:offer.standingSpot));
            var site=final.Hub.Position;
            Assert.IsTrue(TokyoPresence.Valid(network,TokyoPresence.Describe(final),780));
            Assert.IsFalse(final.Hub.OnStairs);
            Assert.AreEqual(1,final.Hub.Level);
            Assert.That(site.z,Is.InRange(7.849f,9.151f),"Before the gates and off the tread");
            if(site.x<-.74f)Assert.LessOrEqual(site.z,8.501f);
            foreach(var person in live.Values)
            {
                var delta=site-person.feet;
                if(Mathf.Abs(delta.y)<1.9f)Assert.Greater(delta.x*delta.x+delta.z*delta.z,.599f*.599f);
            }

            // A roster meeting uses the same geometry when the first 14
            // places are now real riders. A vacancy still takes priority.
            slots.Clear();
            Assert.AreEqual(last,slots.Assign(15,network,anchor,780,2,live,seen,out var occupied));
            Assert.AreEqual(offer.anchor,occupied);
            var manual=Start("I");
            Assert.IsTrue(OtemachiWalk.TryMeet(manual,host,new List<Pose>(live.Values)));
            Assert.Less(Vector3.Distance(manual.Hub.Position,site),.001f);
            seen[1]=0;
            Assert.AreNotEqual(0,slots.Assign(15,network,anchor,780,4,live,seen,out var reopened));
            Assert.AreEqual(anchor,reopened);
            Assert.AreEqual(anchor,RideSession.JoinAnchor(host));
        }

        [Test]
        public void OccupiedStairAndLandingDoNotTurnAnEmptyWelcomeIntoAnUnreservedMove()
        {
            // Distances are along the Chiyoda belt from its lower entrance.
            // Beyond 11.2 m these are stationary people in the B1 ticket hall.
            Pose OnPath(float across,float distance)=>At("C",new(-across,
                Mathf.Min(1,distance/11.2f)*5.28f,21-distance),15);
            var anchor=RideSession.JoinAnchor(OnPath(1.8f,.2f));
            var people=new[]{
                OnPath(-.67f,12.35f),OnPath(.43f,12.48f),OnPath(-1.74f,12.81f),
                OnPath(1.86f,12.81f),OnPath(3.25f,12.51f),OnPath(-2.90f,12.21f),
                OnPath(1.8f,1.36f),OnPath(1.38f,2.82f),OnPath(-3.68f,12.81f),
                OnPath(1.38f,3.44f),OnPath(-.70f,13.01f),OnPath(3.30f,13.13f)
            };
            var live=new Dictionary<int,Pose>();
            var seen=new Dictionary<int,float>();
            for(int i=0;i<people.Length;i++)
            {
                Assert.IsTrue(TokyoPresence.Valid(network,people[i],780),$"Walker {i+1}");
                for(int j=0;j<i;j++)
                    Assert.Greater(Vector3.Distance(people[i].feet,people[j].feet),.6f);
                live[i+1]=people[i];
                seen[i+1]=1;
            }
            var slots=new WelcomeSpots();
            var spot=slots.Assign(15,network,anchor,780,2,live,seen,out var meeting);
            Assert.Zero(spot);
            Assert.AreEqual(anchor,meeting);
            var offer=RoundTrip(new Welcome{id=15,anchor=meeting,standingSpot=spot});
            Assert.IsTrue(TokyoPresence.ValidStandingSpot(network,meeting,15,spot));
            Assert.IsTrue(WelcomeSpots.NeedsRoster(network,offer));
            var manual=Start("M");
            var prior=TokyoPresence.Describe(manual);
            Assert.IsFalse(OtemachiWalk.TryMeet(manual,anchor,people));
            Assert.AreEqual(prior,TokyoPresence.Describe(manual));

            // The roster is empty on the first frame. A naive automatic
            // meeting would put the guest inside the walker on the belt.
            var unsafeGuest=Start("M");
            Assert.IsTrue(OtemachiWalk.TryMeet(unsafeGuest,anchor));
            Assert.Less(Vector3.Distance(unsafeGuest.Hub.Position,live[7].feet),.2f);
            seen[7]=0;
            offer.standingSpot=slots.Assign(15,network,anchor,780,4,live,seen,out offer.anchor);
            Assert.AreNotEqual(0,offer.standingSpot);
            Assert.IsFalse(WelcomeSpots.NeedsRoster(network,offer));
            Assert.IsTrue(OtemachiWalk.TryMeet(manual,offer.anchor,assigned:offer.standingSpot));
        }

        [Test]
        public void ZeroIsStillNormalForHostShiosaiAndOtherTokyoStations()
        {
            var offer=new Welcome{anchor=RideSession.JoinAnchor(TokyoPresence.Describe(Start("M")))};
            Assert.IsFalse(WelcomeSpots.NeedsRoster(network,offer));
            offer.id=1;
            Assert.IsTrue(WelcomeSpots.NeedsRoster(network,offer));
            offer.anchor.riding=true;
            Assert.IsFalse(WelcomeSpots.NeedsRoster(network,offer));
            var line=network.Line("M");
            var tokyo=new TokyoTrip(line,line.Index("東京"),1);
            tokyo.SyncTo(780);
            offer.anchor=RideSession.JoinAnchor(TokyoPresence.Describe(tokyo));
            Assert.IsFalse(WelcomeSpots.NeedsRoster(network,offer));
            offer.anchor=RideSession.JoinAnchor(default);
            Assert.IsFalse(WelcomeSpots.NeedsRoster(network,offer));
        }

        [Test]
        public void ManualMeetCanUseTheLandingButCannotReinterpretAnInvalidReservation()
        {
            var host=At("C",new(-1.8f,4*5.28f/11.2f,17),180);
            var people=new List<Pose>();
            for(int i=0;i<15;i++)
            {
                var guest=Start("M");
                var before=TokyoPresence.Describe(guest);
                Assert.IsFalse(OtemachiWalk.TryMeet(guest,host,people,255));
                Assert.AreEqual(before,TokyoPresence.Describe(guest));
                Assert.IsTrue(OtemachiWalk.TryMeet(guest,host,people));
                var pose=TokyoPresence.Describe(guest);
                Assert.IsTrue(TokyoPresence.Valid(network,pose,780));
                if(!guest.Hub.OnEscalator)
                {
                    Assert.Greater(people.Count,0);
                    Assert.IsFalse(guest.Hub.OnStairs);
                    Assert.AreEqual(1,guest.Hub.Level);
                    return;
                }
                people.Add(pose);
            }
            Assert.Fail("Expected to use the landing before the group filled");
        }

        [TestCase("M",1)]
        [TestCase("M",-1)]
        [TestCase("T",1)]
        [TestCase("T",-1)]
        [TestCase("C",1)]
        [TestCase("C",-1)]
        [TestCase("I",1)]
        [TestCase("I",-1)]
        [TestCase("B1",1)]
        public void FifteenGuestsCanJoinOneStationaryWalkerInAnyOrder(string code,int direction)
        {
            var anchor=RideSession.JoinAnchor(code=="B1"?At("M",new(172,5.28f,106)):
                TokyoPresence.Describe(Start(code,direction)));
            var slots=new WelcomeSpots();
            var assigned=new Stack<byte>();
            for(int id=1;id<=15;id++)
            {
                byte spot=slots.Assign(id,network,anchor,780,1,Empty,Unseen,out var meeting);
                Assert.AreEqual(anchor,meeting);
                Assert.That(spot,Is.InRange((byte)145,(byte)240),$"Guest {id}");
                Assert.That(TokyoPresence.ValidStandingSpot(network,anchor,id,spot));
                assigned.Push(spot);
            }
            var people=new List<Vector3>{anchor.feet};
            while(assigned.Count>0)
            {
                var guest=Start(TokyoPresence.Line(network,anchor).Code,direction);
                Assert.IsTrue(OtemachiWalk.TryMeet(guest,anchor,assigned:assigned.Pop()));
                var actual=TokyoPresence.Describe(guest);
                Assert.IsTrue(TokyoPresence.Valid(network,actual,780));
                Assert.AreEqual(code!="B1",guest.Hub.OnPlatform);
                Assert.AreEqual(direction,guest.Direction);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(anchor.yaw,actual.yaw)),.01f);
                if(guest.Hub.OnPlatform)Assert.GreaterOrEqual(guest.Edge,.399f);
                foreach(var person in people)Assert.Greater((person-actual.feet).magnitude,.599f);
                people.Add(actual.feet);
            }
            Assert.AreEqual(16,people.Count);
        }

        [Test]
        public void WalkersFromOtherLinesShareTheUnderpassButNotTheTrainOrTheFloorBelow()
        {
            var anchor=At("I",new(254,-.96f,-1.2f));
            var slots=new WelcomeSpots();
            var live=new Dictionary<int,Pose>();
            var seen=new Dictionary<int,float>{{1,2}};
            byte Offer(double now)=>slots.Assign(2,network,anchor,780,now,live,seen,out _);
            byte first=Offer(1);
            Assert.AreNotEqual(0,first);
            var guest=Start("T");
            Assert.IsTrue(OtemachiWalk.TryMeet(guest,anchor,assigned:first));
            var other=At("T",guest.Hub.Position);
            Assert.IsTrue(TokyoPresence.Valid(network,other,780));
            live[1]=other;
            Assert.AreNotEqual(first,Offer(2));
            var manual=Start("C");
            Assert.IsTrue(OtemachiWalk.TryMeet(manual,anchor,new[]{other}));
            Assert.Greater((manual.Hub.Position-other.feet).magnitude,.599f);
            Assert.AreEqual(2,manual.Hub.Level);
            Assert.AreEqual(first,Offer(6),"The last pose expired");
            other.feet.y=-5.28f;
            Assert.IsTrue(TokyoPresence.Valid(network,other,780));
            live[1]=other;
            Assert.AreEqual(first,Offer(2));
            other.feet.y=anchor.feet.y;
            other.riding=true;
            live[1]=other;
            Assert.AreEqual(first,Offer(2));
        }

        [Test]
        public void StairOffersStayOnOneHalfFlightAndInvalidOffsetsCannotRepositionAGuest()
        {
            var anchor=At("M",new(219.34f,1.32f,199.44f));
            var slots=new WelcomeSpots();
            byte Offer(int id,double now)=>slots.Assign(id,network,anchor,780,now,Empty,Unseen,out _);
            byte first=Offer(1,1),second=Offer(2,1);
            Assert.AreNotEqual(0,first);
            Assert.AreNotEqual(0,second);
            Assert.AreNotEqual(first,second);
            slots.Release(1);
            Assert.AreEqual(first,Offer(3,1));
            Assert.AreEqual(first,Offer(4,1+SteamLobbyFlow.ConnectionSeconds));
            Assert.IsFalse(TokyoPresence.ValidStandingSpot(network,anchor,0,first));
            var guest=Start("I");
            var initial=TokyoPresence.Describe(guest);
            // Code 225 follows the stair for 3.66 m, across its middle landing.
            foreach(byte invalid in new byte[]{1,144,225,241,255})
            {
                Assert.IsFalse(TokyoPresence.ValidStandingSpot(network,anchor,2,invalid));
                Assert.IsFalse(OtemachiWalk.TryMeet(guest,anchor,assigned:invalid));
                Assert.AreEqual(initial,TokyoPresence.Describe(guest));
            }
            Assert.IsTrue(OtemachiWalk.TryMeet(guest,anchor,assigned:second));
            Assert.IsTrue(guest.Hub.OnStairs);
            Assert.AreEqual(2,guest.Hub.Level);
        }

        [Test]
        public void EveryOfferedOffsetRespectsThePlatformEdgeAndEscalatorDivider()
        {
            // One step directly behind this rider would put the guest in
            // the gap at an open Marunouchi door.
            var platform=At("M",new(216.10f,0,235),90);
            var belt=At("C",new(-1.8f,4*5.28f/11.2f,17),180);
            Assert.IsFalse(TokyoPresence.ValidStandingSpot(network,platform,1,145));
            foreach(var anchor in new[]{platform,belt})
            {
                var guest=Start("I");
                int count=0;
                for(int i=145;i<=240;i++)
                {
                    bool valid=TokyoPresence.ValidStandingSpot(network,anchor,1,(byte)i);
                    var before=TokyoPresence.Describe(guest);
                    Assert.AreEqual(valid,OtemachiWalk.TryMeet(guest,anchor,assigned:(byte)i));
                    if(!valid)
                    {
                        Assert.AreEqual(before,TokyoPresence.Describe(guest));
                        continue;
                    }
                    count++;
                    Assert.IsTrue(TokyoPresence.Valid(network,TokyoPresence.Describe(guest),780));
                    if(anchor.route==platform.route)
                    {
                        Assert.IsTrue(guest.Hub.OnPlatform);
                        Assert.GreaterOrEqual(guest.Edge,.399f);
                    }
                    else Assert.IsTrue(guest.Hub.OnEscalator);
                }
                Assert.That(count,Is.InRange(2,95));
            }
        }

        [TestCase("M",1,"M")]
        [TestCase("M",-1,"I")]
        [TestCase("I",1,"C")]
        [TestCase("I",-1,"M")]
        [TestCase("T",1,"I")]
        [TestCase("T",-1,"T")]
        [TestCase("C",1,"T")]
        [TestCase("C",-1,"M")]
        public void MeetOnActivePlatformAndKeepCompassBearing(string code,int sign,string fromLine)
        {
            var anchor=TokyoPresence.Describe(Start(code,sign));
            anchor.yaw=721.65f;
            var guest=Meet(anchor,fromLine);
            Assert.That(guest.Hub.OnPlatform);
            Assert.That(guest.Hub.Level,Is.EqualTo(code=="T"?3:2));
            Assert.That(guest.Feet.y,Is.EqualTo(0).Within(.001f));
            if(code=="M")Assert.That((guest.Hub.Position.x-212)*sign,Is.GreaterThan(3));
        }

        [TestCase(1,219.34f)]
        [TestCase(-1,205.88f)]
        public void DescendTheCorrectMarunouchiStair(int sign,float x)
        {
            var guest=Meet(At("M",new Vector3(x,1.32f,199.44f),0,sign),"T");
            Assert.That(guest.Hub.OnStairs);
            guest.Walk(Vector2.up,5);
            Assert.That(guest.Hub.OnPlatform);
            Assert.That(guest.Direction,Is.EqualTo(sign));
            Assert.That(guest.Hub.Position.z,Is.GreaterThan(202));
        }

        [TestCase("C","I",72,5.28f,0,1)]
        [TestCase("M","M",172,5.28f,106,1)]
        [TestCase("I","T",254,-.96f,-1.2f,2)]
        [TestCase("T","C",247.44f,-.48f,-1.2f,2)]
        public void RestoreHallInsteadOfNearestPlatform(string code,string fromLine,
            float x,float y,float z,int level)
        {
            var guest=Meet(At(code,new Vector3(x,y,z)),fromLine);
            Assert.That(guest.InPassage);
            Assert.That(guest.Hub.Level,Is.EqualTo(level));
            Assert.That(guest.Hub.Position.y,Is.EqualTo(y).Within(.003f));
            Assert.That(guest.Use(),Is.EqualTo(Action.None));
            Assert.That(guest.Hub.OnStairs,Is.EqualTo(x==247.44f));
        }

        [TestCase(-2.6f)]
        [TestCase(-5.3f)]
        public void SharedBankStairPreservesLaneAndOpensIntoUpperHall(float z)
        {
            var guest=Meet(At("T",new Vector3(190.6f,2.64f,z),-90),"M");
            Assert.That(guest.Hub.OnStairs);
            Assert.That(Mathf.Sign(guest.Hub.Position.z+4),Is.EqualTo(Mathf.Sign(z+4)));
            guest.Walk(Vector2.up,8);
            Assert.That(guest.Hub.OnStairs,Is.False);
            Assert.That(guest.InPassage);
            Assert.That(guest.Hub.Level,Is.EqualTo(1));
            Assert.That(guest.Hub.Position.y,Is.EqualTo(5.28f).Within(.001f));
        }

        [Test]
        public void KeepTheMovingBeltSeparateFromItsStationaryStair()
        {
            var belt=Meet(At("C",new Vector3(-1.8f,4*5.28f/11.2f,17),180),"M");
            var stairs=Meet(At("C",new Vector3(.8f,4*2.64f/5.12f,17),180),"C");
            Assert.That(belt.Hub.OnEscalator);
            Assert.That(stairs.Hub.OnEscalator,Is.False);
            float start=belt.Hub.Position.z;
            var fixedAt=stairs.Hub.Position;
            belt.SyncTo(782,2);
            stairs.SyncTo(782,2);
            Assert.That(belt.Hub.Position.z,Is.EqualTo(start-.96f).Within(.002f));
            Assert.That(stairs.Hub.Position,Is.EqualTo(fixedAt));
        }

        void Reject(Pose pose)
        {
            var guest=Start("I");
            var before=TokyoPresence.Describe(guest);
            Assert.That(OtemachiWalk.ValidWalker(network,pose),Is.False,$"Accepted {pose.feet}");
            Assert.That(OtemachiWalk.TryMeet(guest,pose),Is.False);
            Assert.That(TokyoPresence.Describe(guest),Is.EqualTo(before));
            Assert.That(guest.Hub.OnPlatform);
        }

        [Test]
        public void RejectWallsGatesColumnsRailingsWrongDeckAndMissingFloor()
        {
            Reject(At("M",new Vector3(212,5.28f,201))); // ticket office
            Reject(At("M",new Vector3(217.24f,0,238))); // platform column
            Reject(At("M",new Vector3(205.88f,0,238))); // opposite side
            Reject(At("M",new Vector3(219.34f,0,199))); // beneath stairs
            Reject(At("T",new Vector3(206.07f,0,0))); // gate
            Reject(At("T",new Vector3(254,0,1))); // above underpass
            Reject(At("T",new Vector3(247.44f,-.48f,0))); // centre rail
            Reject(At("T",new Vector3(247.44f,-.48f,3.8f))); // side rail
            Reject(At("T",new Vector3(190.6f,2.64f,-4))); // divided stair
            Reject(At("C",new Vector3(-1.04f,4*2.64f/5.12f,17))); // escalator divider
            Reject(At("C",new Vector3(.8f,5.28f,17))); // open stairwell
            Reject(At("I",new Vector3(172,5.28f,500))); // outside station
        }

        [Test]
        public void RejectInvalidPoseWithoutMovingOrRotatingTheGuest()
        {
            var valid=TokyoPresence.Describe(Start("M"));
            var p=valid;p.yaw=float.NaN;Reject(p);
            p=valid;p.yaw=float.MaxValue;Reject(p);
            p=valid;p.feet.z=float.PositiveInfinity;Reject(p);
            p=valid;p.route=0;Reject(p);
            p=valid;p.direction=0;Reject(p);
            p=valid;p.stop=ushort.MaxValue;Reject(p);
            p=valid;p.riding=true;Reject(p);
            p=valid;p.seat=1;Reject(p);
        }
    }
}
