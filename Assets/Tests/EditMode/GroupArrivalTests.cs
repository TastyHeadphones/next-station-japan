using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class GroupArrivalTests
    {
        TokyoNetwork network;
        [SetUp] public void Setup()=>network=new TokyoNetwork(false);

        static TokyoTrip Board(TokyoLine line,int stop,int direction)
        {
            var trip=new TokyoTrip(line,stop,direction);
            trip.SyncTo(line.Timetable.Offset(stop,direction)+5);
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            return trip;
        }

        static void Sit(TokyoTrip trip)
        {
            // An unoccupied bay in the first carriage on all fleet layouts.
            var line=trip.Line;
            trip.Feet=new Vector3(-.45f,0,line.Centre(0)+(line.Door(0)+line.Door(1))*.5f+1.04f);
            trip.Yaw=0;
            Assert.That(trip.Use(),Is.EqualTo(Action.Sit),line.Code);
        }

        static void CheckView(TokyoTrip viewer,Pose peer)
        {
            // Control render with zero latency, using the viewer's timestamp.
            // This also checks the curved JB carriage transform at the river.
            var aligned=TokyoPresence.Describe(viewer);
            aligned.feet=peer.feet;
            aligned.yaw=peer.yaw;
            aligned.seat=peer.seat;
            Assert.That(TokyoPresence.TryProject(viewer,aligned,out var expected,out var angle));
            Assert.That(TokyoPresence.TryProject(viewer,peer,out var shown,out var yaw));
            Assert.That(Vector3.Distance(expected,shown),Is.LessThan(.001f));
            Assert.That(yaw,Is.EqualTo(angle).Within(.001f));
        }

        [TestCase("M","新大塚",1)]
        [TestCase("M","淡路町",1)]
        [TestCase("M","国会議事堂前",1)]
        [TestCase("M","南阿佐ケ谷",1)]
        [TestCase("S","新宿三丁目",-1)]
        [TestCase("JY","東京",-1)]
        [TestCase("JY","有楽町",1)]
        [TestCase("JB","水道橋",1)]
        public void SeatmatesRemainInTheirCarriageAcrossAnArrival(string code,string from,int direction)
        {
            var line=network.Line(code);
            var early=Board(line,line.Index(from),direction);
            var late=Board(line,line.Index(from),direction);
            Sit(late);
            double at=early.RunStart+early.Dwell+early.Run;
            early.SyncTo(at+.09);
            late.SyncTo(at-.09);
            var a=TokyoPresence.Describe(early);
            var b=TokyoPresence.Describe(late);
            b.reading=true;
            Assert.That(a.stop,Is.Not.EqualTo(b.stop));
            Assert.That(TokyoPresence.Valid(network,a,at));
            Assert.That(TokyoPresence.Valid(network,b,at));
            CheckView(early,b);
            CheckView(late,a);
            // Visual continuity must not grant a new voice path.
            a.feet=Vector3.forward*b.feet.z;
            Assert.That(TokyoPresence.Nearby(network,a,b,at),Is.False);
        }

        [Test]
        public void EarlierSeatClaimSurvivesEveryScheduledArrivalIncludingTurnbacks()
        {
            foreach(var line in network.Lines)
            for(int i=0;i<line.Count;i++)
            foreach(int sign in new[]{1,-1})
            {
                if(line.Neighbour(i,sign)<0)continue;
                string leg=line.Code+" "+line.Stops[i].Name+" "+sign;
                var trip=Board(line,i,sign);
                Sit(trip);
                double at=trip.RunStart+line.Timetable.Duration(i,sign);
                trip.SyncTo(at-.1);
                var owner=TokyoPresence.Describe(trip);
                owner.id=1;
                trip.SyncTo(at+.1);
                var claimant=TokyoPresence.Describe(trip);
                claimant.id=2;
                Assert.That(TokyoPresence.Conflict(network,claimant,owner,at+.1),Is.True,leg);
                Assert.That(TokyoPresence.Conflict(network,owner,claimant,at-.1),Is.True,leg);
                claimant.feet.x*=-1;
                Assert.That(TokyoPresence.Conflict(network,claimant,owner,at),Is.False,leg);
            }
        }

        [Test]
        public void EveryTurnbackMatchesTheWaitingPlatformAndTheArrivingCarInBothViews()
        {
            foreach(var line in network.Lines)
            foreach(int sign in new[]{-1,1})
            {
                if(line.Circular)continue;
                int end=sign==1?0:line.Count-1;
                var platform=new TokyoTrip(line,end,sign);
                var rider=Board(line,end+sign,-sign);
                Sit(rider);
                string stop=line.Code+" "+platform.Stop.Name;
                int edge=rider.ApproachDirection;
                double at=rider.RunStart+line.Timetable.Duration(rider.Index,-sign);
                Pose approaching=default;
                foreach(float phase in new[]{-5f,-.1f,.1f,5f,platform.Dwell+5})
                {
                    string where=stop+" at "+phase;
                    var now=at+phase;
                    rider.SyncTo(now);
                    platform.SyncTo(now);
                    Assert.AreEqual(edge,platform.PlatformDirection,where);
                    if(phase>=0)Assert.AreEqual(rider.Side,platform.Side,where);
                    float origin=phase<0?rider.ToZ:rider.FromZ;
                    Assert.That(platform.TrainZ,Is.EqualTo(-origin).Within(.005f),where);
                    if(phase==-5)Assert.AreEqual(PlatformCue.Arriving,platform.AtPlatform,where);
                    if(phase>platform.Dwell)Assert.AreEqual(PlatformCue.Departing,platform.AtPlatform,where);
                    var seated=TokyoPresence.Describe(rider);
                    var waiting=TokyoPresence.Describe(platform);
                    Assert.IsTrue(TokyoPresence.TryProject(platform,seated,out var friend,out _),where);
                    Assert.Less((friend+Vector3.forward*origin-rider.Feet).magnitude,.005f,where);
                    Assert.IsTrue(TokyoPresence.TryProject(rider,waiting,out var walker,out _),where);
                    Assert.Less((walker-Vector3.forward*origin-platform.Feet).magnitude,.005f,where);
                    if(phase<0)
                    {
                        approaching=seated;
                        Assert.IsFalse(TokyoPresence.Nearby(network,seated,waiting,now),where);
                    }
                    else Assert.AreEqual(phase<3,
                        TokyoPresence.TryProject(platform,approaching,out _,out _),where+" prior packet");
                }
            }
        }

        [TestCase("M","新大塚",-1)]
        [TestCase("M","南阿佐ケ谷",1)]
        [TestCase("I","芝公園",-1)]
        [TestCase("S","新宿三丁目",-1)]
        [TestCase("G","表参道",1)]
        public void WelcomeRosterAndTwoWalkersUseOneExitBesideASeatedFriend(
            string code,string previous,int sign)
        {
            var line=network.Line(code);
            int from=line.Index(previous);
            Assert.GreaterOrEqual(from,0);
            var rider=Board(line,from,sign);
            Sit(rider);
            var bench=rider.Feet;
            double now=rider.RunStart+line.Timetable.Duration(from,sign)+5;
            rider.SyncTo(now);
            Assert.AreEqual(-sign,rider.Direction);
            Assert.AreEqual(code=="S"?1:sign,rider.PlatformDirection);
            var seated=TokyoPresence.Describe(rider);
            var waiting=new TokyoTrip(line,rider.Index,-sign);
            waiting.SyncTo(now);
            Assert.AreEqual(rider.Side,waiting.Side);
            foreach(bool automatic in new[]{true,false})
            {
                var anchor=automatic?RideSession.JoinAnchor(seated):seated;
                byte slot=0;
                if(automatic)
                {
                    var holds=new WelcomeSpots();
                    slot=holds.Assign(1,network,anchor,now,1,
                        new System.Collections.Generic.Dictionary<int,Pose>(),
                        new System.Collections.Generic.Dictionary<int,float>(),out var meeting);
                    Assert.AreEqual(anchor,meeting);
                    Assert.AreNotEqual(0,slot);
                }
                var join=new TokyoTrip(line,anchor.stop,anchor.direction);
                join.SyncTo(now);
                Assert.IsTrue(join.Rendezvous(now,anchor.arrival));
                Assert.IsTrue(TokyoPresence.TryMeetAboard(join,anchor,assigned:slot));
                Assert.AreEqual(rider.Side,join.Side);
                Assert.AreEqual(Action.Leave,join.Use());
                var outside=TokyoPresence.Describe(join);
                Assert.Greater(join.Feet.x*rider.Side,2.6f);
                foreach(var viewer in new[]{waiting,rider})
                {
                    Assert.IsTrue(TokyoPresence.TryProject(viewer,outside,out var place,out _));
                    Assert.Less((place-join.Feet).magnitude,.001f);
                }
                Assert.AreEqual(Action.Board,join.Use());
                Assert.AreEqual(bench,rider.Feet);
                Assert.IsTrue(rider.Seated);
            }
        }

        [Test]
        public void TerminalDoesNotBorrowTheFollowingServiceOrShowRidersBeyondThePlatform()
        {
            var line=network.Line("M");
            var inbound=Board(line,1,-1);
            var waiting=new TokyoTrip(line,0,1);
            double arrival=inbound.RunStart+line.Timetable.Duration(1,-1);
            foreach(float phase in new[]{-30f,-5f,waiting.Dwell+5,waiting.Dwell+30})
            {
                double now=arrival+phase;
                inbound.SyncTo(now);
                waiting.SyncTo(now);
                var rider=TokyoPresence.Describe(inbound);
                var platform=TokyoPresence.Describe(waiting);
                bool overlaps=phase==-5 || phase==waiting.Dwell+5;
                Assert.AreEqual(overlaps,TokyoPresence.TryProject(waiting,rider,out _,out _));
                Assert.AreEqual(overlaps,TokyoPresence.TryProject(inbound,platform,out _,out _));
                Assert.IsFalse(TokyoPresence.Nearby(network,platform,rider,now));
                if(phase!=-5)continue;
                rider.arrival+=line.Timetable.Interval;
                Assert.IsTrue(TokyoPresence.Valid(network,rider,now),"Both trains are on the inbound leg");
                Assert.IsFalse(TokyoPresence.TryProject(waiting,rider,out _,out _));
            }
        }

        [Test]
        public void StartingASharedTripMirrorsOnlyTheTerminalDeckOnceAndNeverASeat()
        {
            var line=network.Line("M");
            var solo=new TokyoTrip(line,0,1);
            var aboard=new TokyoTrip(line,0,1);
            Assert.AreEqual(1,solo.PlatformDirection);
            var before=solo.Feet;
            var yaw=solo.Yaw;
            Assert.AreEqual(Action.Board,aboard.Use());
            Sit(aboard);
            var seat=aboard.Feet;
            var facing=aboard.Yaw;
            for(int i=0;i<3;i++)
            {
                solo.SyncTo(5+i);
                aboard.SyncTo(5+i);
                Assert.AreEqual(-1,solo.PlatformDirection);
                Assert.AreEqual(solo.Side,aboard.Side);
                Assert.AreEqual(new Vector3(-before.x,before.y,before.z),solo.Feet);
                Assert.AreEqual(-yaw,solo.Yaw);
                Assert.AreEqual(seat,aboard.Feet);
                Assert.AreEqual(facing,aboard.Yaw);
                Assert.IsTrue(aboard.Seated);
                solo.LeaveGroup();
                aboard.LeaveGroup();
            }
            var through=new TokyoTrip(line,1,1);
            before=through.Feet;
            through.SyncTo(200);
            Assert.AreEqual(1,through.PlatformDirection);
            Assert.AreEqual(before,through.Feet);
        }

        [Test]
        public void EveryThroughPlatformAgreesWithASeatedPassengerApproachingAndDeparting()
        {
            foreach(var line in network.Lines)
            for(int i=0;i<line.Count;i++)
            foreach(int sign in new[]{1,-1})
            {
                int prior=line.Neighbour(i,-sign);
                if(prior<0 || line.Neighbour(i,sign)<0)continue;
                var edge=new TokyoTrip(line,i,sign);
                var rider=Board(line,prior,sign);
                Sit(rider);
                double at=rider.RunStart+line.Timetable.Duration(prior,sign);
                string leg=line.Code+" "+line.Stops[i].Name+" "+sign;
                foreach(float phase in new[]{-5f,.1f,edge.Dwell+5})
                {
                    rider.SyncTo(at+phase);
                    edge.SyncTo(at+phase);
                    var seated=TokyoPresence.Describe(rider);
                    seated.wave=true;
                    float origin=phase<0?rider.ToZ:rider.FromZ;
                    string where=leg+" at "+phase;
                    Assert.That(edge.TrainZ,Is.EqualTo(-origin).Within(.004f),where);
                    Assert.IsTrue(TokyoPresence.TryProject(edge,seated,out var friend,out _),where);
                    Assert.Less((friend+Vector3.forward*origin-rider.Feet).magnitude,.004f,where);
                    Assert.IsTrue(TokyoPresence.TryProject(rider,TokyoPresence.Describe(edge),out var waiting,out _),where);
                    Assert.Less((waiting-Vector3.forward*origin-edge.Feet).magnitude,.004f,where);
                }
            }
        }

        [TestCase("M","東京",-1)]
        [TestCase("M","新宿",1)]
        [TestCase("G","銀座",1)]
        [TestCase("JY","有楽町",-1)]
        public void BothViewsLoseContactWhenTheLastCarClearsTheThroughPlatform(string code,string stop,int sign)
        {
            var line=network.Line(code);
            var rider=Board(line,line.Index(stop),sign);
            var platform=new TokyoTrip(line,rider.Index,sign);
            double start=rider.RunStart;
            foreach(float seconds in new[]{8f,30f})
            {
                double now=start+rider.Dwell+seconds;
                rider.SyncTo(now);
                platform.SyncTo(now);
                var aboard=TokyoPresence.Describe(rider);
                var waiting=TokyoPresence.Describe(platform);
                Assert.IsTrue(TokyoPresence.SameTrain(aboard,waiting));
                Assert.AreEqual(seconds==8,Mathf.Abs(rider.FromZ)<=platform.Half+line.Cars*line.CarLength*.5f);
                Assert.AreEqual(seconds==8,TokyoPresence.TryProject(platform,aboard,out _,out _));
                Assert.AreEqual(seconds==8,TokyoPresence.TryProject(rider,waiting,out _,out _));
                Assert.IsFalse(TokyoPresence.Nearby(network,waiting,aboard,now));
            }
        }

        [Test]
        public void FollowingTrainAtThePreviousStopHasItsOwnSeats()
        {
            // This section takes longer than a headway. Both runs are valid
            // at once, and the next train still reports the previous stop.
            var line=network.Line("M");
            var trip=Board(line,0,1);
            Sit(trip);
            var following=TokyoPresence.Describe(trip);
            following.arrival+=line.Timetable.Interval;
            double now=trip.RunStart+trip.Dwell+trip.Run+.1;
            trip.SyncTo(now);
            var current=TokyoPresence.Describe(trip);
            Assert.That(TokyoPresence.Valid(network,current,now));
            Assert.That(TokyoPresence.Valid(network,following,now));
            Assert.That(TokyoPresence.Conflict(network,current,following,now),Is.False);
            Assert.That(TokyoPresence.TryProject(trip,following,out _,out _),Is.False);
        }

        [Test]
        public void StaleOrInvalidLegCannotBridgeTheStationBoundary()
        {
            var trip=Board(network.Line("M"),1,1);
            Sit(trip);
            double at=trip.RunStart+trip.Dwell+trip.Run;
            trip.SyncTo(at-.1);
            var prior=TokyoPresence.Describe(trip);
            trip.SyncTo(at+.1);
            var current=TokyoPresence.Describe(trip);
            void Reject(Pose p,double now)
            {
                Assert.That(TokyoPresence.Conflict(network,current,p,now),Is.False);
                Assert.That(TokyoPresence.TryProject(trip,p,out _,out _),Is.False);
            }
            var other=prior;other.stop=ushort.MaxValue;
            Reject(other,at+.1);
            other=prior;other.arrival+=.11;
            Reject(other,at+.1);
            other=prior;other.direction=-1;
            Reject(other,at+.1);
            other=prior;other.route++;
            Reject(other,at+.1);
            other=prior;other.riding=false;other.seat=-1;
            Reject(other,at+.1);
            trip.SyncTo(at+3.1);
            Reject(prior,at+3.1);
        }
    }
}
