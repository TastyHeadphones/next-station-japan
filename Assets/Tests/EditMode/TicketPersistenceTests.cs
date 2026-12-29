using NUnit.Framework;

namespace Shiosai.Tests
{
    public sealed class TicketPersistenceTests
    {
        [Test]
        public void ExistingAndNewSavesMergeWithoutDuplicateOrUnknownStamps()
        {
            var book=new TravelJournal(new TokyoNetwork(false));
            book.Merge("M,@O,T");
            book.Merge("@Ttokyo-hibiya,@Tnihombashi-tokyo,@Tbogus,M,@Ttokyo-hibiya,@T");
            book.Merge(new string('x',513)+",@Takasaka-ochanomizu");
            Assert.That(book.Export(),Is.EqualTo("M,T,@O,@Tnihombashi-tokyo,@Ttokyo-hibiya"));
            Assert.That(book.TicketCount,Is.EqualTo(2));
            var demo=new TravelJournal(new TokyoNetwork(true));
            demo.Merge(book.Export());
            Assert.That(demo.HasStamp(demo.Tickets[1]));
            Assert.That(demo.Walked);
            Assert.That(demo.Stamp(null),Is.False);
            var t=demo.Tickets[0];
            Assert.That(demo.Stamp(new TransferRun(t,new TokyoTrip(t.First,t.Origin,t.FirstDirection))),Is.False);
        }

        [Test]
        public void FullJournalKeepsBothWestStampsAndDemoOnlyLoadsItsOwnRoutes()
        {
            var book=new TravelJournal(new TokyoNetwork(false));
            book.Merge("@Tsanchome-nakano,@Ttokyo-hibiya,@Tnakano-akebonobashi,@Tsanchome-nakano");
            Assert.That(book.TicketCount,Is.EqualTo(3));
            Assert.That(book.Export(),Is.EqualTo("@Ttokyo-hibiya,@Tnakano-akebonobashi,@Tsanchome-nakano"));
            var demo=new TravelJournal(new TokyoNetwork(true));
            demo.Merge(book.Export());
            Assert.That(demo.Export(),Is.EqualTo("@Ttokyo-hibiya"));
            Assert.That(demo.Tickets.Length,Is.EqualTo(8));
            Assert.That(book.Tickets.Length,Is.EqualTo(12));
        }

        [TestCase(true,8)]
        [TestCase(false,12)]
        public void GroupRejectsUnknownTicketNumbers(bool demo,int highest)
        {
            var network=new TokyoNetwork(demo);
            var t=new TokyoTrip(network.Line("M"),network.Line("M").Index("東京"),-1);
            t.SyncTo(123);
            var pose=TokyoPresence.Describe(t);
            foreach(byte n in new byte[]{0,1,8,9,10,11,12,13,255})
            {
                pose.ticket=n;
                Assert.That(TokyoPresence.Valid(network,pose,123),Is.EqualTo(n<=highest),$"Ticket {n}");
            }
        }
    }
}
