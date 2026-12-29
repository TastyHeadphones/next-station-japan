using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class TransferTicketTests
    {
        TokyoNetwork network;
        TransferTicket ticket;
        TravelJournal journal;
        TokyoTrip trip;
        TransferRun run;
        int westRebases;

        void Start(int ordinal)
        {
            network=new TokyoNetwork(ordinal<=TransferTickets.DemoTotal);
            journal=new TravelJournal(network);
            ticket=journal.Tickets[ordinal-1];
            westRebases=0;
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
            var walk=trip.Transfer;
            var delta=new Vector3(x,0,z)-walk.Position;
            delta.y=0;
            float heading=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            int steps=Mathf.CeilToInt(delta.magnitude/.17f);
            trip.Yaw=heading-walk.Bearing;
            for(int i=0;i<steps;i++)
            {
                var line=trip.Line;
                trip.Walk(Vector2.up,delta.magnitude/steps);
                Observe();
                if(trip.West==null)continue;
                var pose=TokyoPresence.Describe(trip);
                pose.ticket=(byte)ticket.Ordinal;
                if(!TokyoPresence.Valid(network,pose,0))
                    Assert.Fail($"Invalid {trip.Line.Code} pedestrian at {pose.feet:F3}, track {trip.Feet:F3}");
                if(trip.Line==line)continue;
                westRebases++;
                Assert.That(trip.West,Is.SameAs(walk));
                Assert.That(trip.West.Hall);
                Assert.That(trip.Stop.Name,Is.EqualTo("新宿"));
                Assert.That(pose.feet.z,Is.InRange(-271.2f,-268.8f));
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(pose.yaw,heading)),Is.LessThan(.001f));
                Assert.That(run.Phase,Is.EqualTo(TransferPhase.Walk));
            }
            Assert.That(walk.Position.x,Is.EqualTo(x).Within(.04f),trip.Line.Code);
            Assert.That(walk.Position.z,Is.EqualTo(z).Within(.04f),trip.Line.Code);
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
        public void ReturnToThePlatformToWaitAtEitherOpenDoorThenFinish()
        {
            Start(2);
            void Rejoin(TransferPhase phase,string key)
            {
                Board();
                Assert.AreEqual(key,run.RideInstruction);
                Assert.IsTrue(run.MayStepBack(DepartureCue.OnboardWait));
                Assert.IsFalse(run.MayStepBack(DepartureCue.Together));
                Leave();
                Assert.AreEqual(phase,run.Phase);
                Assert.IsFalse(run.MayStepBack(DepartureCue.OnboardWait));
            }
            Rejoin(TransferPhase.BoardFirst,"ticketChangeAt");
            ToHub();
            ToSecond(1);
            Rejoin(TransferPhase.BoardSecond,"ticketDestination");
            Board();
            Arrive(1);
            Assert.AreEqual("stayAboard",run.RideInstruction);
            Assert.IsFalse(run.MayStepBack(DepartureCue.OnboardWait));
            Arrive(1);
            Assert.AreEqual("ticketFinish",run.RideInstruction);
            Assert.IsFalse(run.MayStepBack(DepartureCue.OnboardWait));
            Finish();
        }

        [Test]
        public void RidePastNijubashimaeButLeaveAtHibiya()
        {
            Start(2);
            ToHub();
            ToSecond(1);
            Board();
            Assert.That(run.ThroughStop,Is.False,"boarding at Ōtemachi");
            Arrive(1);
            Assert.That(trip.Stop.Name,Is.EqualTo("二重橋前"));
            Assert.That(run.ThroughStop);
            Assert.That(trip.Prompt,Is.EqualTo(Action.Leave),"exit remains usable");
            Assert.That(run.RemainingStops,Is.EqualTo(1));
            trip.Advance(trip.Remaining+.1f);
            Observe();
            Assert.That(run.ThroughStop,Is.False,"moving");
            Assert.That(trip.Advance(trip.Remaining+.01f));
            trip.Advance(4); // Station entry resets Time. Wait for open doors.
            Observe();
            Assert.That(run.ThroughStop,Is.False);
            Assert.That(trip.Stop.Name,Is.EqualTo("日比谷"));
            Finish();
        }

        [Test]
        public void StableIdsAndDirectionsOnDemoAndFullNetworks()
        {
            var all=TransferTickets.All(new TokyoNetwork(false));
            var demo=TransferTickets.All(new TokyoNetwork(true));
            Assert.That(all.Length,Is.EqualTo(TransferTickets.Total));
            Assert.That(demo.Length,Is.EqualTo(TransferTickets.DemoTotal));
            Assert.That(all.Length,Is.EqualTo(16));
            Assert.That(demo.Length,Is.EqualTo(8));
            var ids=new HashSet<string>();
            var inbound=new HashSet<string>();
            var outbound=new HashSet<string>();
            for(int i=0;i<all.Length;i++)
            {
                var t=all[i];
                Assert.That(ids.Add(t.Id));
                Assert.That(t.Ordinal,Is.EqualTo(i+1));
                Assert.That(t.FirstStops,Is.Positive);
                Assert.That(t.SecondStops,Is.Positive);
                Assert.That(t.Stops,Is.EqualTo(t.FirstStops+t.SecondStops));
                string hub=i<demo.Length?"大手町":i<10?"新宿":i<12?"御茶ノ水":i<14?"東京":"赤坂見附";
                Assert.That(t.First.Stops[t.FirstHub].Name,Is.EqualTo(hub));
                Assert.That(t.Second.Stops[t.SecondHub].Name,Is.EqualTo(hub));
                if(i>=demo.Length)continue;
                Assert.That(t.Id,Is.EqualTo(demo[i].Id));
                Assert.That(t.Metres,Is.EqualTo(demo[i].Metres));
                inbound.Add(t.First.Code+t.FirstDirection);
                outbound.Add(t.Second.Code+t.SecondDirection);
            }
            Assert.That(inbound.Count,Is.EqualTo(8));
            Assert.That(outbound.Count,Is.EqualTo(8));
            Assert.That(all[0].Metres,Is.EqualTo(777+563));
            Assert.That(all[1].Metres,Is.EqualTo(563+543+785));
            Assert.That(all[8].Metres,Is.EqualTo(1770+768+1495));
            Assert.That(all[9].Metres,Is.EqualTo(768+1770));
        }

        [TestCase(13,"otemachi-shimbashi","M","大手町","JO","新橋",563+1861)]
        [TestCase(14,"shin-nihombashi-ginza","JO","新日本橋","M","銀座",1235+1069)]
        public void TokyoTicketsBeginOneStopAwayAndRequireBothLegs(int number,string id,string first,
            string origin,string second,string destination,int metres)
        {
            Start(number);
            Assert.That(ticket.Id,Is.EqualTo(id));
            Assert.That(trip.Line.Code,Is.EqualTo(first));
            Assert.That(trip.Stop.Name,Is.EqualTo(origin));
            Assert.That(ticket.Second.Code,Is.EqualTo(second));
            Assert.That(ticket.Second.Stops[ticket.Destination].Name,Is.EqualTo(destination));
            Assert.That(ticket.FirstDirection,Is.EqualTo(1));
            Assert.That(ticket.SecondDirection,Is.EqualTo(1));
            Assert.That(ticket.Stops,Is.EqualTo(2));
            Assert.That(ticket.Metres,Is.EqualTo(metres));
            Assert.That(run.NextLine.Stops[run.NextIndex].Name,Is.EqualTo("東京"));
            Assert.That(run.NextDirection,Is.EqualTo(1));
            Assert.That(run.RemainingStops,Is.EqualTo(1));
            Assert.That(journal.Stamp(run),Is.False);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        [TestCase(11)]
        [TestCase(12)]
        public void CountdownBelongsOnlyToTheArrivingTrain(int ordinal)
        {
            Start(ordinal);
            ToHub();
            if(ordinal<=8)ToSecond(ticket.SecondDirection);
            else Walk((ordinal==11?-1:1)*11.9f,trip.Kanda.Position.z);
            var first=ticket.First;
            var late=new TokyoTrip(first,ticket.Origin,ticket.FirstDirection);
            var clock=first.Timetable;
            int sign=ticket.FirstDirection;
            double origin=clock.Offset(ticket.Origin,sign)+12*clock.Interval;
            double end=origin;
            for(int i=ticket.Origin;i!=ticket.FirstHub;i+=sign)
                end+=clock.Duration(i,sign);
            Pose Packet()
            {
                var p=TokyoPresence.Describe(late);
                p.ticket=(byte)ordinal;
                return p;
            }
            void At(double now)
            {
                trip.SyncTo(now);
                late.SyncTo(now);
                Observe();
            }
            int Estimate(Pose p)=>CompanionDeparture.ArrivalSeconds(trip,run,p);
            At(origin+4);
            Assert.That(Estimate(Packet()),Is.EqualTo(-1),"still on the first platform");
            Assert.That(late.Use(),Is.EqualTo(Action.Board));
            Assert.That(Estimate(Packet()),Is.EqualTo((int)System.Math.Ceiling(end-origin-4)));
            var wrong=Packet();
            wrong.ticket=0;
            Assert.That(Estimate(wrong),Is.EqualTo(-1));
            var invalid=Packet();
            invalid.arrival+=1;
            Assert.That(Estimate(invalid),Is.EqualTo(-1));
            double stop=origin;
            for(int i=ticket.Origin;i!=ticket.FirstHub;i+=sign)
            {
                stop+=clock.Duration(i,sign);
                At(stop-.31);
                var old=Packet();
                Assert.That(Estimate(old),Is.EqualTo((int)System.Math.Ceiling(end-stop+.31)));
                At(stop+.31);
                int expected=i+sign==ticket.FirstHub?-1:(int)System.Math.Ceiling(end-stop-.31);
                Assert.That(Estimate(Packet()),Is.EqualTo(expected));
                Assert.That(Estimate(old),Is.EqualTo(expected),"across a delayed position update");
            }
            Assert.That(Estimate(Packet()),Is.EqualTo(-1),"no estimate for walking time");
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardSecond));
        }

        // Pick two real services with the requested separation. The local
        // and rapid headways differ slightly, so their relative phase drifts.
        (Pose peer,double local,double rapid) TrackFour(double minGap,double maxGap)
        {
            Start(11);
            ToHub();
            Walk(-11.9f,trip.Kanda.Position.z);
            var clock=ticket.First.Timetable;
            int index=ticket.Origin,sign=ticket.FirstDirection;
            double first=clock.Arrival(index,sign,0);
            for(int i=1;i<=2048;i++)
            {
                double origin=first+i*clock.Interval;
                double local=origin+clock.Duration(index,sign);
                double rapid=trip.Line.Timetable.Arrival(trip.Index,trip.Direction,local-trip.Dwell-minGap);
                double gap=local-(rapid+trip.Dwell);
                if(gap<minGap || gap>maxGap)continue;
                var late=new TokyoTrip(ticket.First,index,sign);
                late.SyncTo(origin+3);
                Assert.AreEqual(Action.Board,late.Use());
                var peer=TokyoPresence.Describe(late);
                peer.ticket=11;
                return (peer,local,rapid);
            }
            throw new AssertionException("No matching pair of scheduled ticket 11 services");
        }

        [Test]
        public void LetOnlyTheEarlyRapidGoUntilItsScheduledDeparture()
        {
            var (peer,local,rapid)=TrackFour(26.6,27.4);
            void At(double now,bool skip)
            {
                trip.SyncTo(now);
                Observe();
                Assert.AreEqual(DepartureCue.WaitHere,CompanionDeparture.Read(trip,run,peer));
                Assert.AreEqual(skip,CompanionDeparture.LetTrainPass(trip,run,peer));
            }
            At(local-107.5,true);
            Assert.AreEqual(108,CompanionDeparture.ArrivalSeconds(trip,run,peer));
            Assert.IsTrue(trip.Moving);
            Assert.AreEqual(81,Mathf.CeilToInt(trip.Remaining+trip.Dwell));
            var wrong=peer;
            wrong.ticket=12;
            Assert.IsFalse(CompanionDeparture.LetTrainPass(trip,run,wrong));
            var invalid=peer;
            invalid.arrival+=1;
            Assert.IsFalse(CompanionDeparture.LetTrainPass(trip,run,invalid));
            At(rapid+5,true);
            Assert.AreEqual(Action.Board,trip.Prompt);
            At(rapid+trip.Dwell-.1,true);
            At(rapid+trip.Dwell+.1,false);
            Assert.Greater(CompanionDeparture.ArrivalSeconds(trip,run,peer),0);
            At(local+.1,false);
        }

        [TestCase(-15,-9,false)]   // Local arrives during the rapid's dwell.
        [TestCase(.1,.45,false)]   // A near tie, even if display clocks differ.
        [TestCase(.6,.95,true)]
        public void RoundingCannotChangeTheAdvice(double min,double max,bool skip)
        {
            var (peer,_,rapid)=TrackFour(min,max);
            for(int i=0;i<24;i++)
            {
                trip.SyncTo(rapid-1.15+i*.1);
                Assert.AreEqual(DepartureCue.WaitHere,CompanionDeparture.Read(trip,run,peer));
                Assert.AreEqual(skip,CompanionDeparture.LetTrainPass(trip,run,peer));
            }
            trip.SyncTo(rapid+5);
            Assert.IsTrue(trip.Boarding);
            Assert.AreEqual(skip,CompanionDeparture.LetTrainPass(trip,run,peer));
        }

        [Test]
        public void ACompanionArrivingAtTheExactDepartureKeepsTheNormalWaitCue()
        {
            var (peer,local,rapid)=TrackFour(-.035,.035);
            // Within the same service's accepted timestamp tolerance.
            peer.arrival+=rapid+trip.Dwell-local;
            trip.SyncTo(rapid+6);
            Assert.AreEqual(DepartureCue.WaitHere,CompanionDeparture.Read(trip,run,peer));
            Assert.IsFalse(CompanionDeparture.LetTrainPass(trip,run,peer));
        }

        [Test]
        public void MeetingPointChangesOnlyWhenTheRapidDoorsClose()
        {
            Start(11);
            ToHub();
            var crossing=TokyoPresence.Describe(trip);
            crossing.ticket=11;
            Walk(-11.9f,trip.Kanda.Position.z);
            var clock=trip.Line.Timetable;
            double at=clock.Offset(trip.Index,trip.Direction)+5*clock.Interval;
            trip.SyncTo(at+5);
            Observe();
            DepartureCue Read()=>CompanionDeparture.Read(trip,run,crossing);
            Assert.That(Read(),Is.EqualTo(DepartureCue.WaitHere));
            Board();
            Assert.That(Read(),Is.EqualTo(DepartureCue.OnboardWait));
            trip.SyncTo(at+trip.Dwell-1);
            Observe();
            Assert.That(Read(),Is.EqualTo(DepartureCue.FinishApart));
        }

        [Test]
        public void WalkToAnOpenRapidInsteadOfMeetingAtTheDestination()
        {
            Start(11);
            ToHub();
            var rapid=new TokyoTrip(ticket.Second,ticket.SecondHub,ticket.SecondDirection);
            var clock=rapid.Line.Timetable;
            double at=clock.Offset(rapid.Index,rapid.Direction)+5*clock.Interval;
            rapid.SyncTo(at+5);
            Assert.That(rapid.Use(),Is.EqualTo(Action.Board));
            var peer=TokyoPresence.Describe(rapid);
            peer.ticket=11;
            void Expect(double now,DepartureCue cue)
            {
                trip.SyncTo(now);
                Observe();
                Assert.That(CompanionDeparture.Read(trip,run,peer),Is.EqualTo(cue));
            }
            Expect(at+5,DepartureCue.Change);
            Expect(at+rapid.Dwell-1,DepartureCue.FinishApart);
            Expect(at+rapid.Dwell+1,DepartureCue.FinishApart);
        }

        [TestCase(11,-1,"神田")]
        [TestCase(12,1,"四ツ谷")]
        public void BothOchanomizuCrossPlatformChangesEarnTheirStamp(int number,int island,string to)
        {
            Start(number);
            ToHub();
            var walk=trip.Kanda;
            Assert.That(walk,Is.Not.Null);
            Walk(island*11.9f,walk.Position.z);
            Assert.That(trip.Transfer,Is.SameAs(walk));
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardSecond));
            Assert.That(run.WrongWay,Is.False);
            Assert.That(journal.Stamp(run),Is.False);
            Board();
            Arrive(ticket.SecondStops);
            Assert.That(trip.Stop.Name,Is.EqualTo(to));
            Finish();
            Assert.That(journal.Stamp(run));
            Assert.That(journal.Stamp(run),Is.False);
        }

        [TestCase(9,"中野坂上","曙橋")]
        [TestCase(10,"新宿三丁目","中野坂上")]
        public void WalkWestBetweenTwoRidesAndEarnOneStamp(int ordinal,string from,string to)
        {
            Start(ordinal);
            Assert.That(trip.Stop.Name,Is.EqualTo(from));
            Assert.That(ticket.FirstDirection,Is.EqualTo(-1));
            Assert.That(ticket.SecondDirection,Is.EqualTo(1));
            ToHub();
            bool fromMetro=ordinal==9;
            Assert.That(trip.West.Level,Is.EqualTo(fromMetro?2:5));
            // The S terminus uses track 5 for the return trip.
            Assert.That(trip.Side,Is.EqualTo(fromMetro?-1:1));
            if(fromMetro)
            {
                Walk(-34.05f,trip.West.Position.z);
                Walk(-34.05f,.59f);
                Walk(-60,.59f);
            }
            else
            {
                Walk(-150.5f,trip.West.Position.z);
                Walk(-150.5f,-443.59f);
                Walk(-108,-443.59f);
            }
            Assert.That(trip.West.Hall);
            Assert.That(trip.AtStairs,Is.False);
            Assert.That(trip.Use(),Is.EqualTo(Action.None));
            Assert.That(journal.Stamp(run),Is.False);
            // Cross the B1 public arcade and the flight between B1 and B4.
            // Walk the same route in the other direction on the return ticket.
            Vector2[] route={
                new(-79,0),new(-119,0),new(-119,-150),new(-119,-260),new(-119,-378),
                new(-88.41f,-378),new(-88.41f,-392),new(-88.41f,-413),
                new(-88.41f,-434),new(-88.41f,-443.59f)
            };
            if(!fromMetro)System.Array.Reverse(route);
            foreach(var point in route)
            {
                Walk(point.x,point.y);
                Assert.That(run.Phase,Is.EqualTo(TransferPhase.Walk));
                Assert.That(trip.InPassage);
                Assert.That(trip.West.GuideTo(ticket.Second.Code,1),Does.EndWith(" m").And.Not.EqualTo("0 m"));
                if(point.y==-413)
                {
                    Assert.That(trip.West.OnStairs && !trip.West.OnEscalator);
                    Assert.That(trip.West.Position.y,Is.EqualTo(-9).Within(.03f));
                }
            }
            Assert.That(westRebases,Is.EqualTo(1));
            Assert.That(trip.Line,Is.SameAs(ticket.Second));
            Assert.That(trip.West.Level,Is.EqualTo(fromMetro?4:1));
            if(fromMetro)
            {
                Walk(-150.5f,-443.59f);
                Walk(-150.5f,-438.7f);
            }
            else
            {
                Walk(-60,.59f);
                Walk(-34.05f,.59f);
                Walk(-34.05f,-3.6f);
            }
            Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardSecond));
            Assert.That(run.WrongWay,Is.False);
            Assert.That(trip.West.GuideTo(ticket.Second.Code,1),Is.EqualTo("0 m"));
            Board();Leave();
            Assert.That(journal.Stamp(run),Is.False);
            Board();Arrive(ticket.SecondStops);
            Assert.That(trip.Stop.Name,Is.EqualTo(to));
            Assert.That(journal.Stamp(run),Is.False);
            Finish();
            Assert.That(journal.Stamp(run));
            Assert.That(journal.Stamp(run),Is.False);
            Assert.That(journal.Export(),Is.EqualTo("@T"+ticket.Id));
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

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(5)]
        public void WrongEdgeKeepsThePathToTheCorrectTrain(int ordinal)
        {
            Start(ordinal);ToHub();
            Assert.That(run.NeedsTransferWalk);
            ToSecond(-ticket.SecondDirection);
            Assert.That(run.NeedsTransferWalk);
            var trail=new List<Vector2>();
            trip.Hub.TracePlan(run.NextLine.Code,run.NextDirection,trail);
            Assert.That(trail.Count,Is.GreaterThan(1));
            if(ordinal==1)
                Assert.That(trail[^1].x,Is.EqualTo(618).Within(6),"track 1 via the bridge");
            else
            {
                // Pass the column at z=27 before crossing the island.
                Walk(-ticket.SecondDirection*3.52f,25);
                Walk(ticket.SecondDirection*3.52f,25);
                Assert.That(run.WrongWay,Is.False);
                Assert.That(run.NeedsTransferWalk,Is.False);
            }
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
        public void EveryTicketUsesTheLocalDoorsAndSuppressesBoardingDuringClosure()
        {
            foreach(var t in TransferTickets.All(new TokyoNetwork(false)))
            {
                Start(t.Ordinal);
                var clock=trip.Line.Timetable;
                double arrival=clock.Offset(trip.Index,trip.Direction)+clock.Interval*8;
                void Expect(float phase,PlatformCue expected)
                {
                    trip.SyncTo(arrival+phase);
                    Observe();
                    Assert.That(run.BoardingTrack,Is.EqualTo(InterchangeTrack.Number(trip.Line,trip.Index,trip.Direction)),t.Id);
                    Assert.That(run.PlatformInstruction(DepartureCue.None),Is.EqualTo(expected),t.Id);
                    Assert.That(run.PlatformInstruction(DepartureCue.WaitHere),Is.EqualTo(PlatformCue.Hold),t.Id);
                    if(expected==PlatformCue.Board)Assert.AreEqual(Action.Board,trip.Prompt,t.Id);
                }
                Expect(-.2f,PlatformCue.Arriving);
                Expect(.2f,PlatformCue.Opening);
                Expect(1.6f,PlatformCue.Opening);
                Expect(5,PlatformCue.Board);
                Expect(trip.Dwell-4,PlatformCue.Closing);
                Expect(trip.Dwell-.1f,PlatformCue.Closing);
                Expect(trip.Dwell,PlatformCue.Departing);
                Expect(trip.Dwell+2,PlatformCue.Departing);
            }
        }

        [Test]
        public void TrackFiveDoesNotOfferTheOtherOrDepartingTrain()
        {
            Start(2);
            ToHub();
            Assert.AreEqual(5,run.BoardingTrack);
            Assert.AreEqual(PlatformCue.None,run.PlatformInstruction(DepartureCue.None));
            ToSecond(1);
            var clock=trip.Line.Timetable;
            double arrival=clock.Offset(trip.Index,1)+clock.Interval*9;
            trip.SyncTo(arrival-66);Observe();
            Assert.AreEqual(5,run.BoardingTrack);
            Assert.IsTrue(trip.Moving);
            Assert.Less(Mathf.Abs(trip.TrainZ),trip.Line.Cars*trip.Line.CarLength*.5f);
            Assert.AreEqual(PlatformCue.Departing,run.PlatformInstruction(DepartureCue.WaitDoors));
            Assert.AreEqual(Action.None,trip.Prompt);
            trip.SyncTo(arrival+4);Observe();
            Assert.AreEqual(PlatformCue.Board,run.PlatformInstruction(DepartureCue.None));
            Assert.AreEqual(PlatformCue.Hold,run.PlatformInstruction(DepartureCue.WaitHere));
            Walk(3.52f,30);
            Assert.AreEqual(PlatformCue.Approach,run.PlatformInstruction(DepartureCue.None));
            Walk(3.52f,27);
            Assert.AreEqual(PlatformCue.Board,run.PlatformInstruction(DepartureCue.JoinTrain));
            Board();
            Assert.AreEqual(PlatformCue.None,run.PlatformInstruction(DepartureCue.None));
            Assert.AreEqual(0,run.BoardingTrack);
        }

        [Test]
        public void EarlyExitRecomputesTheTrackAtTheNewStation()
        {
            Start(2);ToHub();ToSecond(1);Board();Arrive(1);Leave();
            Assert.AreEqual("二重橋前",trip.Stop.Name);
            Assert.AreEqual(InterchangeTrack.Number(trip.Line,trip.Index,trip.Direction),run.BoardingTrack);
            Assert.AreNotEqual(5,run.BoardingTrack);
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
