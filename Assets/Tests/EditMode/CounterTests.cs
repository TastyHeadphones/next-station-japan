using NUnit.Framework;
using UnityEngine;
using static Shiosai.CounterJourney.Step;

namespace Shiosai.Tests
{
    public sealed class CounterTests
    {
        TokyoNetwork network;
        TokyoTrip trip;
        CounterJourney fare;

        void Begin(bool demo=false)
        {
            network=new TokyoNetwork(demo);
            var line=network.Line("M");
            trip=new TokyoTrip(line,line.Index("大手町"),1);
            fare=new CounterJourney(trip);
        }
        void Walk(float x,float z)
        {
            Vector3 step=new Vector3(x,0,z)-trip.Hub.Position;
            step.y=0;
            int n=Mathf.CeilToInt(step.magnitude/.17f);
            trip.Yaw=Mathf.Atan2(step.x,step.z)*Mathf.Rad2Deg-trip.Hub.Bearing;
            for(int i=0;i<n;i++)
            {
                trip.Walk(Vector2.up,step.magnitude/n);
                fare.Observe();
            }
            Assert.That(new Vector2(x-trip.Hub.Position.x,z-trip.Hub.Position.z).magnitude,Is.LessThan(.025f));
        }
        void Office(bool demo=false)
        {
            Begin(demo);
            Assert.That(fare.Collect(),Is.False);
            Walk(219.34f,trip.Hub.Position.z);Walk(219.34f,185);Walk(212,185);
            Walk(212,194);
            Assert.That(fare.Collect(),Is.False);
            Walk(212,196.3f);
            trip.Yaw+=180;
            Assert.That(fare.Collect(),Is.False);
            trip.Yaw-=180;
            Assert.That(fare.Collect());
            Assert.That(fare.Collect(),Is.False);
        }

        [Test]
        public void FollowArrowsFromFirstPlatformToWindowAndBack()
        {
            Begin();
            void Follow(bool returning)
            {
                for(int i=0;i<900;i++)
                {
                    string label=returning && fare.Phase==Clipped?trip.Hub.GuideTo("M",1):trip.Hub.GuideWindow(returning);
                    if(returning?fare.Phase==Clipped && fare.AtPlatform:fare.AtWindow)return;
                    int arrow="↑↗→↘↓↙←↖".IndexOf(label[0]);
                    Assert.That(arrow,Is.GreaterThanOrEqualTo(0));
                    trip.Yaw+=arrow*45;
                    trip.Walk(Vector2.up,.13f);
                    fare.Observe();
                }
                Assert.Fail($"Guide stalled at {trip.Hub.Position:F3} {trip.Yaw%360} during {fare.Phase}");
            }
            Follow(false);
            Assert.That(fare.Collect());
            Follow(true);
        }

        [TestCase(true,219.34f)]
        [TestCase(false,218.12f)]
        public void IssueClipAlightReload(bool demo,float lane)
        {
            Office(demo);
            var book=new TravelJournal(network);
            Walk(212,185);Walk(lane,185);Walk(lane,187.7f);
            Assert.That(fare.Phase,Is.EqualTo(Issued));
            Walk(lane,188.42f);
            Assert.That(fare.Phase,Is.EqualTo(Clipped));
            Assert.That(book.Keep(fare),Is.False);
            Walk(lane,241);Walk(216.73f,241);
            Assert.That(fare.AtPlatform);
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            Assert.That(fare.Observe(),Is.EqualTo(Aboard));
            Assert.That(trip.Use(),Is.EqualTo(Action.Leave));
            Assert.That(fare.Observe(),Is.EqualTo(Clipped));
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            Assert.That(fare.Observe(),Is.EqualTo(Aboard));
            trip.Advance(trip.Dwell+trip.Run);trip.Advance(4);
            Assert.That(fare.Observe(),Is.EqualTo(Tokyo));
            Assert.That(book.Keep(fare),Is.False);
            Assert.That(trip.Use(),Is.EqualTo(Action.Leave));
            Assert.That(fare.Observe(),Is.EqualTo(Stamped));
            Assert.That(book.Keep(fare));
            Assert.That(book.Keep(fare),Is.False);
            Assert.That(book.Collect(trip));
            Assert.That(book.Export(),Is.EqualTo("M,@P"));
            var again=new TravelJournal(network);
            Assert.That(again.LoadLocal(n=>n==0?"M,@future":n==1?book.Export():null),Is.EqualTo(1));
            Assert.That(again.Kept);
            Assert.That(again.TicketCount,Is.Zero);
            Assert.That(again.Has(network.Line("M")));
        }

        [Test]
        public void WrongGateAndWrongTrain()
        {
            Office();
            Walk(212,185);Walk(205.875f,185);Walk(205.875f,241);
            Assert.That(fare.Phase,Is.EqualTo(Issued));
            Assert.That(fare.AtPlatform,Is.False);
            Walk(207.27f,241);
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            Assert.That(fare.Observe(),Is.EqualTo(Ended));
        }

        [Test]
        public void NoStampForPassingTokyo()
        {
            Office();
            Walk(212,185);Walk(219.34f,185);Walk(219.34f,241);Walk(216.73f,241);
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            fare.Observe();
            trip.Advance(trip.Dwell+trip.Run);
            Assert.That(fare.Observe(),Is.EqualTo(Tokyo));
            trip.Advance(trip.Dwell+2);
            Assert.That(fare.Observe(),Is.EqualTo(Ended));
        }

        [Test]
        public void BoardingAfterGoingAroundBarrierDoesNotValidatePaper()
        {
            Office();
            Walk(212,185);Walk(223.3f,185);
            Walk(223.3f,189.8f);Walk(219.34f,189.8f);Walk(219.34f,241);Walk(216.73f,241);
            Assert.That(fare.Observe(),Is.EqualTo(Issued));
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            Assert.That(fare.Observe(),Is.EqualTo(Ended));
        }
    }
}
