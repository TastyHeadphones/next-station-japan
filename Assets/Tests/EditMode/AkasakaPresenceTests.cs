using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class AkasakaPresenceTests
    {
        TokyoNetwork routes;

        [SetUp]
        public void Setup()=>routes=new TokyoNetwork(false);
        TokyoTrip Visit(string code,int sign,double time)
        {
            var l=routes.Line(code);
            var t=new TokyoTrip(l,l.Index(AkasakaWalk.Station),sign);
            t.SyncTo(time);
            return t;
        }

        [TestCase("M","G",1)]
        [TestCase("M","G",-1)]
        [TestCase("G","M",1)]
        [TestCase("G","M",-1)]
        public void WalkerSeesOppositeLineTrainInItsOwnFrameOnlyDuringTheRightService(string from,string to,int sign)
        {
            var l=routes.Line(to);
            double start=l.Timetable.Offset(l.Index(AkasakaWalk.Station),sign);
            var viewer=Visit(from,sign,start+5);
            var rider=Visit(to,sign,start+5);
            Assert.AreEqual(Action.Board,rider.Use());
            var p=TokyoPresence.Describe(rider);
            Assert.IsTrue(TokyoPresence.Valid(routes,p,start+5));
            Assert.IsTrue(TokyoPresence.TryProject(viewer,p,out var point,out float yaw));
            Assert.That(point.x,Is.EqualTo(from=="G"?10.62f:-10.62f).Within(.001));
            Assert.AreEqual(0,point.y);
            Assert.AreEqual(p.feet.z,point.z);
            Assert.AreEqual(p.yaw,yaw);
            var walker=TokyoPresence.Describe(viewer);
            Assert.IsTrue(TokyoPresence.TryProject(rider,walker,out var seen,out _));
            Assert.Less((seen+point-rider.Feet-viewer.Feet).sqrMagnitude,.00001f);

            // The occupied train must depart together with its passenger.
            viewer.SyncTo(start+36);
            rider.SyncTo(start+36);
            Assert.IsTrue(TokyoPresence.TryProject(viewer,TokyoPresence.Describe(rider),out point,out _));
            Assert.That(point.z-p.feet.z,Is.EqualTo(11.875f*sign).Within(.001f));
            Assert.IsFalse(TokyoPresence.Nearby(routes,walker,p,start+36));
            viewer.SyncTo(start+l.Timetable.Interval+5);
            Assert.IsFalse(TokyoPresence.TryProject(viewer,p,out _,out _));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void PlatformSlabSeparatesVoiceButNotStationCoordinates(int sign)
        {
            var a=Visit("G",sign,380);
            var b=Visit("M",-sign,380);
            var local=TokyoPresence.Describe(a);
            var peer=TokyoPresence.Describe(b);
            Assert.That(TokyoPresence.TryProject(a,peer,out var p,out _));
            Assert.AreEqual(-4.8f*sign,p.y,.001f);
            Assert.IsFalse(TokyoPresence.Nearby(routes,local,peer,380));
            Assert.IsFalse(TokyoPresence.Nearby(routes,peer,local,380));
            local.feet=new(-.47f,-2.4f+sign*.3f,20.8f+sign*.6f);
            peer.feet=new(.47f,-2.4f-sign*.3f,20.8f-sign*.6f);
            Assert.IsTrue(TokyoPresence.Valid(routes,local,380));
            Assert.IsTrue(TokyoPresence.Valid(routes,peer,380));
            Assert.IsTrue(TokyoPresence.Nearby(routes,local,peer,380));
        }

        [Test]
        public void ExistingJournalReadsEarlierStampsWithoutGrantingNewOnes()
        {
            var journal=new TravelJournal(routes);
            foreach(var l in routes.Lines)journal.Merge(l.Code);
            journal.CompleteWalk();
            foreach(var ticket in journal.Tickets)
                if(ticket.Ordinal<=14)journal.Merge("@T"+ticket.Id);
            var prior=journal.Export();
            Assert.AreEqual(357,prior.Length);
            Assert.IsFalse(journal.HasStamp(journal.Tickets[14]));
            Assert.IsFalse(journal.HasStamp(journal.Tickets[15]));
            journal.Merge("@Taoyama-yotsuya,@Tkokkai-aoyama");
            Assert.AreEqual(prior+",@Tkokkai-aoyama,@Taoyama-yotsuya",journal.Export());
            var next=new TravelJournal(routes);
            next.Merge(journal.Export());
            Assert.AreEqual(16,next.TicketCount);
            Assert.AreEqual(29,next.Count);
            Assert.IsTrue(next.Walked);
        }
    }
}
