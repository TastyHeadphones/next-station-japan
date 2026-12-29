using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class CompanionDoorTests
    {
        static TokyoTrip Start(TransferTicket ticket,double now)
        {
            var trip=new TokyoTrip(ticket.First,ticket.Origin,ticket.FirstDirection);
            trip.SyncTo(now);
            return trip;
        }

        static Pose GuideAt(TransferTicket ticket,TokyoTrip guide,float towardDoor)
        {
            float toward=Mathf.Sign(guide.Line.DoorNear(guide.Feet.z)-guide.Feet.z);
            guide.Yaw=0;
            for(int i=0;i<10;i++)
                guide.Walk(Vector2.up*Mathf.Sign(towardDoor)*toward,Mathf.Abs(towardDoor)/10);
            var p=TokyoPresence.Describe(guide);
            p.ticket=(byte)ticket.Ordinal;
            Assert.That(Journey.AtTicketStart(ticket,p),Is.True,ticket.Id);
            return p;
        }

        [TestCase(.30f)]
        [TestCase(.89f)]
        [TestCase(0f)]
        [TestCase(-.30f)]
        [TestCase(-.89f)]
        public void GuideMovementPreservesTheStartingDoorOnEveryTicket(float movement)
        {
            var network=new TokyoNetwork(false);
            var tickets=TransferTickets.All(network);
            Assert.That(tickets.Length,Is.EqualTo(16));
            foreach(var t in tickets)
            {
                double now=t.First.Timetable.Offset(t.Origin,t.FirstDirection)+5;
                var guide=Start(t,now);
                var p=GuideAt(t,guide,movement);
                var joiner=Start(t,now);
                var run=new TransferRun(t,joiner);
                float door=t.First.DoorNear(joiner.Feet.z),yaw=joiner.Yaw;
                var spawn=joiner.Feet;
                Assert.That(TokyoPresence.Valid(network,p,now),Is.True,t.Id);
                Assert.That(Vector3.Distance(guide.Feet,spawn),Is.EqualTo(Mathf.Abs(movement)).Within(.002f),t.Id);

                Journey.MakeBoardingRoom(joiner,p);
                var local=TokyoPresence.Describe(joiner);
                Assert.That(TokyoPresence.Valid(network,local,now),Is.True,t.Id);
                Assert.That(Journey.AtTicketStart(t,local),Is.True,t.Id);
                Assert.That(Vector3.Distance(local.feet,p.feet),Is.InRange(1.06f,1.18f),t.Id);
                Assert.That(Vector3.Distance(joiner.Feet,spawn),Is.LessThan(2.02f),t.Id);
                Assert.That(joiner.Yaw,Is.EqualTo(yaw),t.Id);
                Assert.That(Mathf.Abs(joiner.Feet.z-door),Is.LessThan(1.38f),t.Id);
                Assert.That(joiner.Prompt,Is.EqualTo(Action.Board),t.Id);
                run.Observe(joiner);
                Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardFirst),t.Id);
                Assert.That(joiner.Use(),Is.EqualTo(Action.Board),t.Id);
                run.Observe(joiner);
                Assert.That(run.Phase,Is.EqualTo(TransferPhase.RideFirst),t.Id);
                Assert.That(guide.Riding,Is.False,t.Id);
                if(movement<-.30f)continue; // The guide itself stepped out of boarding range.
                Assert.That(guide.Use(),Is.EqualTo(Action.Board),t.Id);
                Assert.That(TokyoPresence.SameTrain(TokyoPresence.Describe(joiner),
                    TokyoPresence.Describe(guide)),Is.True,t.Id);
            }
        }

        [Test]
        public void DistantOrIneligibleGuideCannotSteerTheStartingPosition()
        {
            var t=TransferTickets.All(new TokyoNetwork(false))[10];
            double now=t.First.Timetable.Offset(t.Origin,t.FirstDirection)+5;
            var joiner=Start(t,now);
            var spawn=joiner.Feet;
            void Unchanged(Pose p)
            {
                Journey.MakeBoardingRoom(joiner,p);
                Assert.That(joiner.Feet,Is.EqualTo(spawn));
            }
            Unchanged(GuideAt(t,Start(t,now),.96f));
            var nearby=GuideAt(t,Start(t,now),.3f);
            var other=nearby;other.direction=-1;
            Unchanged(other);
            other=nearby;other.riding=true;
            Unchanged(other);
            other=nearby;other.feet.z=float.NaN;
            Unchanged(other);
        }
    }
}
