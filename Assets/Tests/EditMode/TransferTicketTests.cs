using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class TransferTicketTests
    {
        TokyoNetwork network;
        TransferTicket ticket;
        TokyoTrip trip;
        TransferRun run;

        void Start(int ordinal)
        {
            network=new TokyoNetwork(true);
            ticket=TransferTickets.All(network)[ordinal-1];
            trip=new TokyoTrip(ticket.First,ticket.Origin,ticket.FirstDirection);
            run=new TransferRun(ticket,trip);
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardFirst));
        }

        void Observe()
        {
            if(run.Observe(trip) || run.Phase==TransferPhase.Interrupted)
                Assert.Fail($"Unexpected {run.Phase} at {trip.Line.Code} {trip.Stop.Name}, {trip.Feet}");
        }

        void Board()
        {
            if(!trip.Boarding)trip.Skip();
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            Observe();
        }

        void Arrive(int stops)
        {
            for(int i=0;i<stops;i++)
            {
                Assert.That(trip.Advance(trip.Dwell+trip.Run),Is.True);
                Observe();
                trip.Advance(4);
                Observe();
            }
        }

        void Leave()
        {
            Assert.That(trip.Use(),Is.EqualTo(Action.Leave));
            Observe();
            trip.Journeys=0;
            Observe();
        }

        void ToHub()
        {
            Board();
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.RideFirst));
            // Choose a door clear of benches before arrival.
            trip.Yaw=0;
            trip.Walk(Vector2.up,trip.Line.DoorNear(3)-trip.Feet.z);
            Observe();
            Arrive(ticket.FirstStops);
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.LeaveFirst));
            Leave();
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.Walk));
            Assert.That(run.NextLine,Is.SameAs(ticket.Second));
        }

        // Real collision-constrained input, sampled every 17 cm. The observer
        // never receives test shortcuts or an artificial "transfer" event.
        void Walk(float x,float z)
        {
            var delta=new Vector3(x,0,z)-trip.Hub.Position;
            delta.y=0;
            float heading=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            int steps=Mathf.CeilToInt(delta.magnitude/.17f);
            trip.Yaw=heading-trip.Hub.Bearing;
            for(int i=0;i<steps;i++)
            {
                trip.Walk(Vector2.up,delta.magnitude/steps);
                Observe();
            }
            Assert.That(trip.Hub.Position.x,Is.EqualTo(x).Within(.04f),trip.Line.Code);
            Assert.That(trip.Hub.Position.z,Is.EqualTo(z).Within(.04f),trip.Line.Code);
        }

        // Approach the common B1 passage from each deck, then follow the
        // destination branch. The two Marunouchi directions use separate stairs.
        void ToHall()
        {
            var p=trip.Hub.Position;
            switch(trip.Line.Code)
            {
                case "M":
                    float lane=trip.Direction==1?219.34f:205.88f;
                    Walk(lane,p.z);Walk(lane,183);Walk(172,183);Walk(172,0);
                    break;
                case "T":
                    // The bench plus passenger radius occupies .615 m on either
                    // side of the centreline. Stay inside the first gate lane.
                    Walk(p.x,.72f);Walk(201,.72f);Walk(201,-2.6f);Walk(172,-2.6f);Walk(172,0);
                    break;
                case "C":
                    Walk(p.x,25);Walk(.61f,25);Walk(.61f,0);
                    break;
                case "I":
                    Walk(-28.72f,p.z);Walk(-28.72f,-67);Walk(.61f,-67);Walk(.61f,0);
                    break;
            }
            Assert.That(trip.InPassage);
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.Walk));
        }

        void ToSecond(int sign)
        {
            ToHall();
            if(ticket.Second.Code is "T" or "M")Walk(172,0);
            else Walk(.61f,0);
            switch(ticket.Second.Code)
            {
                case "M":
                    float lane=sign==1?219.34f:205.88f;
                    float door=sign==1?241:235;
                    Walk(172,183);Walk(lane,183);Walk(lane,door);Walk(sign==1?216.73f:207.27f,door);
                    break;
                case "T":
                    // Cross the island between the stair mouth and the first column.
                    Walk(172,-2.6f);Walk(201,-2.6f);Walk(201,.72f);Walk(222.7f,.72f);Walk(222.7f,sign*3.9f);
                    break;
                case "C":
                    Walk(.61f,25);Walk(sign*3.52f,25);Walk(sign*3.52f,27);
                    break;
                case "I":
                    Walk(.61f,-67);Walk(-28.61f,-67);Walk(-28.61f,-89);Walk(-28-sign*3.5f,-89);
                    break;
            }
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardSecond));
            Assert.That(trip.Direction,Is.EqualTo(sign));
            Assert.That(run.WrongWay,Is.EqualTo(sign!=ticket.SecondDirection));
        }

        void Finish()
        {
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.LeaveSecond));
            Assert.That(trip.Index,Is.EqualTo(ticket.Destination));
            Assert.That(trip.Use(),Is.EqualTo(Action.Leave));
            trip.Journeys=0; // Also support observation after the normal journal update.
            Assert.That(run.Observe(trip));
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.Complete));
            Assert.That(run.Observe(trip),Is.False);
        }

        [Test]
        public void StableIdsAndDirectionsOnDemoAndFullNetworks()
        {
            var all=TransferTickets.All(new TokyoNetwork(false));
            var demo=TransferTickets.All(new TokyoNetwork(true));
            Assert.That(all.Length,Is.EqualTo(TransferTickets.Total));
            var ids=new HashSet<string>();
            var inbound=new HashSet<string>();
            var outbound=new HashSet<string>();
            for(int i=0;i<all.Length;i++)
            {
                var t=all[i];
                Assert.That(ids.Add(t.Id));
                Assert.That(t.Id,Is.EqualTo(demo[i].Id));
                Assert.That(t.Ordinal,Is.EqualTo(i+1));
                Assert.That(t.FirstStops,Is.Positive);
                Assert.That(t.SecondStops,Is.Positive);
                Assert.That(t.Stops,Is.EqualTo(t.FirstStops+t.SecondStops));
                Assert.That(t.First.Stops[t.FirstHub].Name,Is.EqualTo("大手町"));
                Assert.That(t.Second.Stops[t.SecondHub].Name,Is.EqualTo("大手町"));
                Assert.That(t.Metres,Is.EqualTo(demo[i].Metres));
                inbound.Add(t.First.Code+t.FirstDirection);
                outbound.Add(t.Second.Code+t.SecondDirection);
            }
            Assert.That(inbound.Count,Is.EqualTo(8));
            Assert.That(outbound.Count,Is.EqualTo(8));
            Assert.That(all[0].Metres,Is.EqualTo(777+563));
            Assert.That(all[1].Metres,Is.EqualTo(563+543+785));
        }

        [TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)]
        [TestCase(5)][TestCase(6)][TestCase(7)][TestCase(8)]
        public void CompleteOnlyAfterBothRidesAndAContinuousWalk(int number)
        {
            Start(number);
            ToHub();
            ToSecond(ticket.SecondDirection);
            Board();Leave(); // No advance, including after a valid walk.
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardSecond));
            Board();
            Assert.That(run.RemainingStops,Is.EqualTo(ticket.SecondStops));
            Arrive(ticket.SecondStops);
            Finish();
        }

        [Test]
        public void EarlyExitAndReboardingPreserveTheFirstLeg()
        {
            Start(5);
            Board();Leave();
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardFirst));
            Board();Arrive(1);Leave();
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardFirst));
            Assert.That(run.RemainingStops,Is.EqualTo(ticket.FirstStops-1));
            Board();Arrive(ticket.FirstStops-1);Leave();
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.Walk));
        }

        [Test]
        public void ReplacedTripWarpAndRecreatedHubDoNotCount()
        {
            Start(1);
            var replacement=new TokyoTrip(ticket.First,ticket.Origin,ticket.FirstDirection);
            Assert.That(run.Observe(replacement),Is.False);
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.Interrupted));
            Start(1);ToHub();
            trip.Feet+=Vector3.forward*10;
            Assert.That(run.Observe(trip),Is.False);
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.Interrupted));
            Start(1);ToHub();
            trip.Arrive();
            Assert.That(run.Observe(trip),Is.False);
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.Interrupted));
        }

        [Test]
        public void WrongFirstDirectionRequiresReturningToTheOrigin()
        {
            Start(1);
            trip.Reverse();Observe();
            Assert.That(run.WrongWay);
            Board();Arrive(1);Leave();
            Assert.That(run.NextIndex,Is.EqualTo(ticket.Origin));
            trip.Reverse();Observe();Board();Arrive(1);Leave();
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardFirst));
            Assert.That(run.NextIndex,Is.EqualTo(ticket.FirstHub));
            ToHub();
        }

        [Test]
        public void ReboardingFirstLineAtHubCannotReplaceTheWalk()
        {
            Start(2);ToHub();
            Board();Leave();
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.Walk));
            Assert.That(run.NextLine,Is.SameAs(ticket.Second));
            Assert.That(run.NextIndex,Is.EqualTo(ticket.Destination));
        }

        [Test]
        public void WrongTrainRequiresReturningToTheInterchange()
        {
            Start(2);ToHub();ToSecond(-ticket.SecondDirection);
            Board();
            Assert.That(run.WrongWay);
            Assert.That(run.NextIndex,Is.EqualTo(ticket.SecondHub));
            Arrive(1);Leave();
            trip.Reverse();Observe();Board();Arrive(1);Leave();
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardSecond));
            Board();Arrive(ticket.SecondStops);Finish();
        }

        [Test]
        public void MissedStopCanBeReachedFromTheOtherDirection()
        {
            Start(1);ToHub();ToSecond(ticket.SecondDirection);
            Board();Arrive(ticket.SecondStops+1);
            Assert.That(run.WrongWay);
            Assert.That(run.RemainingStops,Is.EqualTo(1));
            Leave();trip.Reverse();Observe();
            Assert.That(run.WrongWay,Is.False);
            Board();Arrive(1);Finish();
        }

        [Test]
        public void SharedClockCanCrossSeveralStopsButWaitingDoesNotCount()
        {
            Start(8);
            var clock=trip.Line.Timetable;
            double at=clock.Offset(trip.Index,trip.Direction)+5*clock.Interval;
            trip.SyncTo(at+4);Observe();
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardFirst));
            Board();
            for(int i=0;i<ticket.FirstStops;i++)
                at+=clock.Duration(ticket.Origin+i*ticket.FirstDirection,ticket.FirstDirection);
            trip.SyncTo(at+4);Observe();
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.LeaveFirst));
            Leave();
            ToSecond(ticket.SecondDirection);
            clock=trip.Line.Timetable;
            at=clock.Arrival(trip.Index,trip.Direction,at+4)+clock.Interval;
            trip.SyncTo(at+4);Observe();Board();
            for(int i=0;i<ticket.SecondStops;i++)
                at+=clock.Duration(ticket.SecondHub+i*ticket.SecondDirection,ticket.SecondDirection);
            trip.SyncTo(at+4);Observe();Finish();
        }
    }
}
