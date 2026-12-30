using NUnit.Framework;
using UnityEngine;
using static Shiosai.DepartureCue;

namespace Shiosai.Tests
{
    public sealed class DepartureCueTests
    {
        [TestCase(Action.Board,TransferPhase.Walk,Change,true)]
        [TestCase(Action.Board,TransferPhase.Walk,None,true)]
        [TestCase(Action.Board,TransferPhase.BoardSecond,None,false)]
        [TestCase(Action.Board,TransferPhase.BoardSecond,WaitHere,true)]
        [TestCase(Action.Board,TransferPhase.BoardSecond,Board,false)]
        [TestCase(Action.Board,TransferPhase.BoardSecond,JoinTrain,false)]
        [TestCase(Action.Board,TransferPhase.BoardFirst,None,false)]
        [TestCase(Action.Leave,TransferPhase.RideFirst,Regroup,true)]
        [TestCase(Action.Leave,TransferPhase.RideFirst,OnboardWait,true)]
        [TestCase(Action.Leave,TransferPhase.RideSecond,Together,true)]
        [TestCase(Action.Leave,TransferPhase.LeaveFirst,GetOff,false)]
        [TestCase(Action.Leave,TransferPhase.LeaveSecond,Together,false)]
        [TestCase(Action.Leave,TransferPhase.RideFirst,None,false)]
        [TestCase(Action.Sit,TransferPhase.RideSecond,Together,false)]
        public void OnlyHideContradictoryDoorHints(Action act,TransferPhase phase,DepartureCue cue,bool hidden)
        {
            Assert.That(Journey.ConflictingDoorHint(act,phase,cue),Is.EqualTo(hidden));
        }

        static Pose View(TransferTicket t,TokyoTrip trip)
        {
            var p=TokyoPresence.Describe(trip);
            p.ticket=(byte)t.Ordinal;
            return p;
        }

        [Test]
        public void ArrivalPrintRequiresBothLandmarksInsideThePrintedCrop()
        {
            var head=new Vector3(.5f,.8f,3);
            var chest=new Vector3(.5f,.4f,3);
            const float wide=16f/9;
            Assert.IsTrue(CompanionDeparture.Framed(head,chest,wide));
            Assert.IsFalse(CompanionDeparture.Framed(head,chest,1),"The square view loses its upper edge.");
            Assert.IsTrue(CompanionDeparture.Framed(head,chest+Vector3.right*.34f,wide));
            Assert.IsFalse(CompanionDeparture.Framed(head,chest+Vector3.right*.34f,32f/9));
            Assert.IsFalse(CompanionDeparture.Framed(head-Vector3.right*.41f,chest,wide));
            Assert.IsFalse(CompanionDeparture.Framed(head,chest-Vector3.up*.32f,wide));
            foreach(float z in new[]{-1f,.75f,12.01f,float.NaN})
            {
                var outside=new Vector3(.5f,.5f,z);
                Assert.IsFalse(CompanionDeparture.Framed(outside,chest,wide));
                Assert.IsFalse(CompanionDeparture.Framed(head,outside,wide));
            }
            foreach(float aspect in new[]{0f,-1f,float.NaN,float.PositiveInfinity})
                Assert.IsFalse(CompanionDeparture.Framed(head,chest,aspect));
        }

        [TestCase(2)] // Hibiya
        [TestCase(7)] // Mita, where the train reverses
        public void OnlyTheTicketedServiceAndItsDestinationExitCanConfirmArrival(int ordinal)
        {
            var t=TransferTickets.All(new TokyoNetwork(false))[ordinal-1];
            var line=t.Second;
            int sign=t.SecondDirection,previous=t.Destination-sign;
            var train=new TokyoTrip(line,previous,sign);
            var clock=line.Timetable;
            double start=clock.Offset(previous,sign)+5*clock.Interval;
            train.SyncTo(start+5);
            Assert.AreEqual(Action.Board,train.Use());
            double at=start+clock.Duration(previous,sign);
            train.SyncTo(at-.2);
            var incoming=View(t,train);
            double now=at+2.5; // Open doors, previous onboard packet still credible.
            train.SyncTo(now);
            Assert.AreEqual(t.Destination,train.Index);
            var aboard=View(t,train);
            Assert.AreEqual(Action.Leave,train.Use());
            var exit=TokyoPresence.Describe(train);
            Assert.IsTrue(CompanionDeparture.SawExit(t,aboard,incoming,exit,now));
            Assert.IsTrue(CompanionDeparture.SawExit(t,exit,aboard,exit,now));
            Assert.IsFalse(CompanionDeparture.SawExit(t,exit,incoming,exit,at+4));
            Assert.IsFalse(CompanionDeparture.SawExit(t,exit,aboard,exit,exit.arrival+train.Dwell));
            var wrong=aboard;
            wrong.ticket=1;
            Assert.IsFalse(CompanionDeparture.SawExit(t,exit,wrong,exit,now));
            wrong=exit;
            wrong.ticket=(byte)ordinal;
            Assert.IsFalse(CompanionDeparture.SawExit(t,exit,aboard,wrong,now));
            wrong=exit;
            wrong.feet.y=4;
            Assert.IsFalse(CompanionDeparture.SawExit(t,exit,aboard,wrong,now));
            wrong=exit;
            wrong.direction*=-1;
            Assert.IsFalse(CompanionDeparture.SawExit(t,wrong,aboard,wrong,now));
            wrong=exit;
            wrong.arrival-=clock.Interval;
            Assert.IsFalse(CompanionDeparture.SawExit(t,wrong,aboard,exit,now),
                "A passenger travelling one service behind cannot claim this exit.");
        }

        static void Exercise(TransferTicket t,bool missed)
        {
            var a=new TokyoTrip(t.First,t.Origin,t.FirstDirection);
            var b=new TokyoTrip(t.First,t.Origin,t.FirstDirection);
            var first=new TransferRun(t,a);
            var late=new TransferRun(t,b);
            var clock=t.First.Timetable;
            double start=clock.Offset(a.Index,a.Direction)+5*clock.Interval;
            void Sync(double now)
            {
                a.SyncTo(now);
                b.SyncTo(now);
                first.Observe(a);
                late.Observe(b);
            }
            void Expect(DepartureCue one,DepartureCue two,string host,string guest)
            {
                Assert.That(CompanionDeparture.Read(a,first,View(t,b),out var left),Is.EqualTo(one),t.Id+" leader");
                Assert.That(CompanionDeparture.Read(b,late,View(t,a),out var right),Is.EqualTo(two),t.Id+" follower");
                Assert.That(left,Is.EqualTo(host),t.Id+" leader");
                Assert.That(right,Is.EqualTo(guest),t.Id+" follower");
            }
            Sync(start+4);
            Expect(Board,Board,"pairReady","pairReady");
            Assert.That(a.Use(),Is.EqualTo(Action.Board),t.Id);
            first.Observe(a);
            Expect(OnboardWait,JoinTrain,"pairOutside","pairOnTrain");
            if(missed)
            {
                Sync(start+a.Dwell+3);
                Expect(Regroup,NextService,"pairOutside","pairAhead");
                Assert.That(b.Riding,Is.False);
                Assert.That(late.Phase,Is.EqualTo(TransferPhase.BoardFirst));
                return;
            }
            Assert.That(b.Use(),Is.EqualTo(Action.Board));
            late.Observe(b);
            Expect(Together,Together,"pairAboard","pairAboard");
            for(int i=0;i<t.FirstStops;i++)
            {
                start+=clock.Duration(a.Index,a.Direction);
                Sync(start-.5);
                var before=View(t,b);
                Sync(start+.5);
                var expected=i+1==t.FirstStops?GetOff:Together;
                Assert.That(CompanionDeparture.Read(a,first,before,out var label),Is.EqualTo(expected),t.Id+" across arrival");
                Assert.That(label,Is.EqualTo("pairAboard"));
                Expect(expected,expected,"pairAboard","pairAboard");
            }
            if(t.Ordinal!=2)return;
            Sync(start+4);
            Assert.That(a.Use(),Is.EqualTo(Action.Leave));
            first.Observe(a);
            Expect(Change,GetOff,"pairRiding","pairWalking");
            Assert.That(b.Use(),Is.EqualTo(Action.Leave));
            late.Observe(b);
            Expect(Change,Change,"pairWalking","pairWalking");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BoardingAndMissingEveryFirstConnection(bool missed)
        {
            foreach(var t in TransferTickets.All(new TokyoNetwork(false)))Exercise(t,missed);
        }

        [Test]
        public void ABoardPromptForTheFollowingTrainCannotClaimTheCompanionIsHere()
        {
            var t=TransferTickets.All(new TokyoNetwork(false))[4]; // Iidabashi to Ōtemachi
            var leader=new TokyoTrip(t.First,t.Origin,t.FirstDirection);
            var follower=new TokyoTrip(t.First,t.Origin,t.FirstDirection);
            var run=new TransferRun(t,follower);
            var clock=t.First.Timetable;
            var now=clock.Offset(t.Origin,t.FirstDirection)+4;
            leader.SyncTo(now);
            Assert.That(leader.Use(),Is.EqualTo(Action.Board));
            leader.SyncTo(now+clock.Interval);
            follower.SyncTo(now+clock.Interval);
            run.Observe(follower);
            var peer=View(t,leader);
            Assert.That(CompanionDeparture.Read(follower,run,peer,out var before),Is.EqualTo(Board));
            Assert.That(before,Is.EqualTo("pairAhead"));
            Assert.That(follower.Use(),Is.EqualTo(Action.Board));
            run.Observe(follower);
            Assert.That(CompanionDeparture.Read(follower,run,peer,out var after),Is.EqualTo(Regroup));
            Assert.That(after,Is.EqualTo("pairSeparate"));
        }

        [Test]
        public void NoDirectionsWithoutMatchingTicketAndCredibleReading()
        {
            var t=TransferTickets.All(new TokyoNetwork(false))[10];
            var a=new TokyoTrip(t.First,t.Origin,t.FirstDirection);
            var run=new TransferRun(t,a);
            Assert.That(CompanionDeparture.Read(a,run,View(t,a)),Is.EqualTo(None));
            a.SyncTo(t.First.Timetable.Offset(t.Origin,t.FirstDirection)+5);
            var p=View(t,a);
            Assert.That(CompanionDeparture.Read(a,run,p),Is.EqualTo(Board));
            p.ticket=2;
            Assert.That(CompanionDeparture.Read(a,run,p,out var mismatch),Is.EqualTo(None));
            Assert.That(mismatch,Is.Null);
            p=View(t,a);
            p.feet.x=float.NaN;
            Assert.That(CompanionDeparture.Read(a,run,p,out var invalid),Is.EqualTo(None));
            Assert.That(invalid,Is.Null);
            p=View(t,a);
            a.Yaw=0;
            float away=Mathf.Sign(a.Feet.z-a.Line.DoorNear(a.Feet.z));
            for(int i=0;i<10;i++)a.Walk(Vector2.up*away,.1f);
            Assert.That(CompanionDeparture.Read(a,run,p,out var status),Is.EqualTo(ApproachDoor));
            Assert.That(status,Is.EqualTo("pairReady"));
        }
    }
}
