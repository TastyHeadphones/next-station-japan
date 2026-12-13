using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class LineTests
    {
        [Test]
        public void FullCycleHasContinuousPositionAndDoorInterlock()
        {
            double t=0;
            for(int i=0;i<Line.Legs.Length;i++)
            {
                var leg=Line.Legs[i];
                Assert.That(Line.At(t+3).Station,Is.EqualTo(leg.From));
                Assert.That(Line.At(t+3).CanBoard);
                Assert.That(Line.At(t+leg.Dwell-.1).Door,Is.Zero);
                Assert.That(Line.At(t+leg.Duration+.001).Z,Is.EqualTo(Line.Stops[leg.To]).Within(.01));
                Assert.That(leg.Distance(leg.Run),Is.EqualTo(Mathf.Abs(Line.Stops[leg.To]-Line.Stops[leg.From])).Within(.001));
                t+=leg.Duration;
            }
            var previous=Line.At(0);
            for(double time=.1;time<Line.Period;time+=.1)
            {
                var s=Line.At(time);
                if(s.Speed>0 && (s.CanBoard||s.Door>0))Assert.Fail("Door at "+time);
                if(Mathf.Abs(s.Z-previous.Z)>2.901f || Mathf.Abs(s.Speed-previous.Speed)>.115f)Assert.Fail("Discontinuity at "+time);
                previous=s;
            }
            Assert.That(Line.At(3+Line.Period).Z,Is.EqualTo(0));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void MissedTrainAlwaysHasAnOpenableSuccessor(int station)
        {
            for(int tick=0;tick<Line.Period*2;tick+=3)
            {
                float wait=Line.NextTrain(tick,station,out int leg);
                Assert.That(wait,Is.InRange(0,Line.Period));
                Assert.That(Line.Legs[leg].From,Is.EqualTo(station));
                if(wait>0) Assert.That(Line.At(tick+wait+3).CanBoard);
            }
        }

        [Test]
        public void DeparturesAreOrderedAndIncludeEveryService()
        {
            double prior=-1;
            for(int row=0;row<5;row++)
            {
                double arrival=Journey.CallAt(4,0,row,out int index);
                Assert.That(arrival,Is.GreaterThan(prior));
                Assert.That(Line.At(arrival+3).CanBoard);
                Assert.That(Line.At(arrival+3).Station,Is.Zero);
                Assert.That(Line.Legs[index].Kind,Is.EqualTo((Service)(row%3)));
                prior=arrival;
            }
            double late=Journey.CallAt(Line.Period*1234+41,0,0,out int lateIndex);
            Assert.That(Line.Legs[lateIndex].Kind,Is.EqualTo(Service.Rapid));
            Assert.That(Line.At(late+3).CanBoard);
        }

        [Test]
        public void OnlyOneStampPerStation()
        {
            var p=new Passenger{Inside=true,Ticket=true,Feet=Passenger.Stand+Vector3.right};
            for(int i=0;i<3;i++)
            {
                p.Station=i;
                Assert.That(p.Use(Line.At(6)),Is.EqualTo(Action.Stamp));
                Assert.That(p.Prompt(Line.At(6)),Is.EqualTo(Action.None));
            }
            Assert.That(p.Stamps,Is.EqualTo(7));
        }

        [Test]
        public void ExpressBypassesMiddleStop()
        {
            var express=Line.Legs[7];
            var pass=new Line.State(7,express.Dwell+express.Run*.5f);
            Assert.That(pass.Z,Is.EqualTo(710).Within(.1f));
            Assert.That(pass.Speed,Is.GreaterThan(Line.Legs[0].Peak));
            Assert.That(pass.Station,Is.EqualTo(-1));
        }

        [Test]
        public void FareAndBoundaryCannotBeSkipped()
        {
            Passenger p=new();
            var train=Line.At(4);
            p.Yaw=90;
            for(int i=0;i<100;i++)p.Walk(Vector2.up,.1f,train);
            Assert.That(p.Feet.x,Is.LessThan(Passenger.Gate));
            Assert.That(p.Use(train),Is.EqualTo(Action.None));
            p.Inside=true; p.Ticket=true; p.Feet=new(-2,0,0);
            var closed=Line.At(41);
            p.Walk(Vector2.up,.3f,closed);
            Assert.That(p.Riding,Is.False);
            Assert.That(p.Feet.x,Is.LessThan(-1.9f));
            p.Walk(Vector2.up,.3f,train);
            Assert.That(p.Riding);
        }

        [Test]
        public void ReservedSeatsAndOtherPlayersAreExcluded()
        {
            Passenger p=new(){Riding=true,Feet=new(0,0,-3.2f),Occupied=id=>true};
            var train=Line.At(55);
            Assert.That(p.Prompt(train),Is.EqualTo(Action.None));
            p.Occupied=id=>false;
            Assert.That(p.Use(train),Is.EqualTo(Action.Sit));
            Assert.That(Line.Reserved(p.Seat),Is.False);
            Assert.That(p.Use(train),Is.EqualTo(Action.Stand));
        }

        [Test]
        public void LocalizedAnnouncementsAndGlyphsAreComplete()
        {
            using var text=new Words("english");
            var font=Resources.Load<Font>("Shiosai550");
            Assert.That(text.Tables.Length,Is.EqualTo(10));
            foreach(var table in text.Tables)
            {
                Assert.That(table.Count,Is.EqualTo(text.Tables[0].Count));
                foreach(string key in new[]{"arrival","depart"})
                    Assert.That(table.GetEntry(key).LocalizedValue,Does.Contain("{0}"));
                foreach(var entry in table.Values)
                foreach(char c in entry.LocalizedValue)
                    if(!font.HasCharacter(c))Assert.Fail(table.LocaleIdentifier+" missing "+c);
            }
        }

        [Test]
        public void LanguagePriorityAndChatSanitization()
        {
            Assert.That(Words.Detect("schinese","ru"),Is.EqualTo(1));
            Assert.That(Words.Detect("","ko"),Is.EqualTo(9));
            Assert.That(Words.Detect("unknown","fi"),Is.Zero);
            Assert.That(RideSession.Clean(" <hi>\n世界 "),Is.EqualTo("hi世界"));
        }
    }
}
