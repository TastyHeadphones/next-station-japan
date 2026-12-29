using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class GroupRideTests
    {
        TokyoNetwork network;
        [SetUp] public void Setup()=>network=new TokyoNetwork();

        TokyoTrip Depart(string code,string from,int direction=1)
        {
            var l=network.Line(code);
            var t=new TokyoTrip(l,l.Index(from),direction);
            t.SyncTo(l.Timetable.Offset(t.Index,t.Direction)+5);
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
            return t;
        }

        [Test]
        public void EveryScheduledLegAgreesWithPassengersAndNextPlatform()
        {
            foreach(var l in network.Lines)
            for(int i=0;i<l.Count;i++)
            foreach(int d in new[]{1,-1})
            {
                int next=l.Neighbour(i,d);
                if(next<0)continue;
                string leg=l.Code+" "+l.Stops[i].Name+" "+d;
                var t=new TokyoTrip(l,i,d);
                var clock=l.Timetable;
                var stamp=clock.Offset(i,d)-11*clock.Interval;
                t.SyncTo(stamp+5);
                Assert.That(TokyoPresence.Valid(network,TokyoPresence.Describe(t),stamp+5),Is.True,leg);
                Assert.That(t.Use(),Is.EqualTo(Action.Board),leg);
                Assert.That(t.RunStart,Is.EqualTo(stamp).Within(.001),leg);
                Assert.That(clock.Duration(i,d),Is.EqualTo(t.Dwell+t.Run).Within(.001),leg);
                var at=stamp+clock.Duration(i,d)+4;
                t.SyncTo(at);
                Assert.That(t.Index,Is.EqualTo(next),leg);
                Assert.That(t.Time,Is.EqualTo(4).Within(.001),leg);
                Assert.That(t.Boarding,Is.True,leg);
                Assert.That(clock.Phase(next,t.Direction,at),Is.EqualTo(4).Within(.001),leg);
                Assert.That(TokyoPresence.Valid(network,TokyoPresence.Describe(t),at),Is.True,leg);
            }
        }

        [Test]
        public void LateJoinAfterFollowingServiceDepartsKeepsOriginalRun()
        {
            foreach(var l in network.Lines)
            for(int i=0;i<l.Count-1;i++)
            {
                var t=new TokyoTrip(l,i,1);
                double stamp=l.Timetable.Offset(i,1);
                if(t.Dwell+t.Run<l.Timetable.Interval+19)continue;
                double now=stamp+l.Timetable.Interval+6;
                t.SyncTo(stamp+5);
                t.Use();
                t.SyncTo(now);
                var later=new TokyoTrip(l,i,1);
                later.SyncTo(now);
                Assert.That(later.Use(),Is.EqualTo(Action.Board));
                var guest=new TokyoTrip(l,i,1);
                Assert.That(guest.Rendezvous(now,stamp+1),Is.False);
                Assert.That(guest.Rendezvous(now,stamp),Is.True);
                Assert.That(guest.Seated,Is.False);
                Assert.That(guest.Travel,Is.EqualTo(t.Travel).Within(.01f));
                Assert.That(TokyoPresence.Visible(network,TokyoPresence.Describe(t),TokyoPresence.Describe(later)),Is.False);
                Assert.That(TokyoPresence.Visible(network,TokyoPresence.Describe(t),TokyoPresence.Describe(guest)),Is.True);
                float time=t.Time;
                t.Skip();
                Assert.That(t.Time,Is.EqualTo(time));
                t.LeaveGroup(); t.Skip();
                Assert.That(t.Time,Is.GreaterThan(time));
                return;
            }
            Assert.Fail("No leg longer than a service interval");
        }

        [Test]
        public void LongRideKeepsClockThroughTurnbacksAndLoop()
        {
            foreach(string code in new[]{"M","JY","T","Cb"})
            {
                var l=network.Line(code);
                var t=Depart(code,l.Stops[0].Name);
                for(int i=0;i<2*l.Count+2;i++)
                {
                    double now=t.RunStart+t.Dwell+t.Run+4;
                    t.SyncTo(now);
                    Assert.That(t.Journeys,Is.EqualTo(i+1),code);
                    Assert.That(TokyoPresence.Valid(network,TokyoPresence.Describe(t),now),Is.True,code);
                }
            }
        }

        [Test]
        public void SeatsAreExclusiveOnlyInTheSameCarAndService()
        {
            var t=Depart("M","東京",-1);
            for(int i=0;i<19;i++)t.Walk(Vector2.up,.1f);
            Assert.That(t.Use(),Is.EqualTo(Action.Sit));
            var p=TokyoPresence.Describe(t);
            double now=t.RunStart+6;
            Assert.That(TokyoPresence.Valid(network,p,now),Is.True);
            var q=p;q.feet.z+=.4f;
            Assert.That(TokyoPresence.Conflict(p,q),Is.True);
            q.feet.z+=.3f;
            Assert.That(TokyoPresence.Conflict(p,q),Is.False);
            q=p;q.feet.x*=-1;
            Assert.That(TokyoPresence.Conflict(p,q),Is.False);
            q=p;q.arrival+=t.Line.Timetable.Interval;
            Assert.That(TokyoPresence.Conflict(p,q),Is.False);
            Assert.That(TokyoPresence.Valid(network,q,now),Is.False);
            q=p;q.feet.z=t.Line.DoorNear(q.feet.z);
            Assert.That(TokyoPresence.Valid(network,q,now),Is.False);
        }

        [Test]
        public void FourLinesShareStationSpaceAndLocalVoiceOnly()
        {
            Pose other=default;
            foreach(string code in new[]{"M","T","C","I"})
            {
                var l=network.Line(code);
                var t=new TokyoTrip(l,l.Index("大手町"),1);
                t.SyncTo(776);
                var p=TokyoPresence.Describe(t);
                Assert.That(TokyoPresence.Valid(network,p,776),Is.True);
                if(other.route>0)
                {
                    Assert.That(TokyoPresence.Visible(network,p,other),Is.True);
                    Assert.That(TokyoPresence.Nearby(network,p,other,776),Is.False);
                    other.feet=p.feet+Vector3.right;
                    Assert.That(TokyoPresence.Nearby(network,p,other,776),Is.True);
                }
                other=p;
            }
            other.feet.y+=78;
            Assert.That(TokyoPresence.Valid(network,other,776),Is.False);
        }

        [Test]
        public void SanitizeAndRejectReplaysIncludingCounterWrap()
        {
            Assert.That(RideSession.Newer(99,99),Is.False);
            Assert.That(RideSession.Newer(0,uint.MaxValue),Is.True);
            Assert.That(RideSession.Newer(uint.MaxValue,0),Is.False);
            Assert.That(RideSession.Clean(" <新宿>\n\u202E東\u2028京 "),Is.EqualTo("新宿東京"));
            var t=Depart("C","大手町");
            var p=TokyoPresence.Describe(t);
            double now=t.RunStart+6;
            p.stop=ushort.MaxValue;
            Assert.That(TokyoPresence.Valid(network,p,now),Is.False);
            p=TokyoPresence.Describe(t);
            p.feet.x=float.NaN;
            Assert.That(TokyoPresence.Valid(network,p,now),Is.False);
            p=TokyoPresence.Describe(t);
            p.arrival=double.PositiveInfinity;
            Assert.That(TokyoPresence.Valid(network,p,now),Is.False);
        }

        [Test]
        public void DemoHasOnlyFourInterchangeLinesAndWalkRequiresOneVisit()
        {
            var demo=new TokyoNetwork(true);
            var walk=new PlatformWalk();
            Assert.That(demo.Lines.Count,Is.EqualTo(4));
            Assert.That(demo.Transfers["大手町"].Count,Is.EqualTo(4));
            foreach(string code in PlatformWalk.Lines)
            {
                var l=demo.Line(code);
                var trip=new TokyoTrip(l,l.Index("大手町"),1);
                walk.Observe(trip);
                Assert.That(walk.Count,Is.EqualTo(1));
                foreach(var stop in l.Stops)
                    foreach(var other in demo.Transfers[stop.Name])
                        Assert.That(demo.Lines.Contains(other),Is.True);
            }
            var journal=new TravelJournal(demo);
            Assert.That(journal.CompleteWalk(),Is.True);
            Assert.That(journal.CompleteWalk(),Is.False);
            var read=new TravelJournal(demo);
            read.Merge(journal.Export());
            Assert.That(read.Walked,Is.True);
            Assert.That(read.Count,Is.Zero);
        }

        [Test]
        public void JournalCreditsOnlyCompletedRidesAndMergesByCode()
        {
            var journal=new TravelJournal(network);
            var t=Depart("M","大手町");
            Assert.That(t.Use(),Is.EqualTo(Action.Leave));
            Assert.That(journal.Collect(t),Is.False);
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
            t.SyncTo(t.RunStart+t.Dwell+t.Run+4);
            Assert.That(journal.Collect(t),Is.False);
            Assert.That(t.Use(),Is.EqualTo(Action.Leave));
            Assert.That(journal.Collect(t),Is.True);
            Assert.That(journal.Collect(t),Is.False);
            journal.Merge("M,T,T,not-a-route");
            journal.Merge(new string('M',513)+",C");
            Assert.That(journal.Export(),Is.EqualTo("M,T"));
            var copy=new TravelJournal(network);
            copy.Merge(journal.Export());
            Assert.That(copy.Count,Is.EqualTo(2));
        }
    }
}
