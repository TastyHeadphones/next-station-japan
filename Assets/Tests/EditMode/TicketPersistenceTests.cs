using NUnit.Framework;

namespace Shiosai.Tests
{
    public sealed class TicketPersistenceTests
    {
        [TestCase(true,TransferTickets.DemoTotal)]
        [TestCase(false,TransferTickets.Total)]
        public void FollowingTicketStaysInTheBookAndWrapsAfterTheLastStamp(bool demo,int count)
        {
            var book=new TravelJournal(new TokyoNetwork(demo));
            Assert.That(Journey.FollowingTicket(book,0,false),Is.Zero);
            Assert.That(Journey.FollowingTicket(book,count+1,true),Is.Zero);
            for(int i=1;i<=count;i++)
            {
                Assert.That(Journey.FollowingTicket(book,i,false),Is.EqualTo(i%count+1));
                book.Merge("@T"+book.Tickets[i-1].Id);
            }
            string saved=book.Export();
            for(int i=1;i<=count;i++)
                Assert.That(Journey.FollowingTicket(book,i,false),Is.EqualTo(i%count+1));
            Assert.That(book.Export(),Is.EqualTo(saved));
        }

        [Test]
        public void StampsPickAnUnfinishedSoloTripButNeverSplitAFriendsSuggestion()
        {
            var book=new TravelJournal(new TokyoNetwork(true));
            var other=new TravelJournal(new TokyoNetwork(true));
            book.Merge("@Tnihombashi-tokyo,@Ttokyo-hibiya,@Tshin-ochanomizu-jimbocho");
            other.Merge("@Ttokyo-hibiya");
            Assert.That(Journey.FollowingTicket(book,2,false),Is.EqualTo(4));
            Assert.That(Journey.FollowingTicket(book,8,false),Is.EqualTo(4));
            Assert.That(Journey.FollowingTicket(other,2,false),Is.EqualTo(3));
            foreach(var rider in new[]{book,other})
                Assert.That(Journey.FollowingTicket(rider,2,true),Is.EqualTo(3));
            Assert.That(book.TicketCount,Is.EqualTo(3));
            Assert.That(other.TicketCount,Is.EqualTo(1));
        }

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
            Assert.That(book.Tickets.Length,Is.EqualTo(16));
        }

        [Test]
        public void TokyoStampsExtendTheOldJournalWithoutRenumberingOrOverwritingIt()
        {
            const string old="M,@O,@Tnihombashi-tokyo,@Ttokyo-hibiya,@Tshin-ochanomizu-jimbocho,"+
                "@Tjimbocho-takebashi,@Tiidabashi-nezu,@Takasaka-ochanomizu,@Tkorakuen-mita,"+
                "@Tshibakoen-kiba,@Tnakano-akebonobashi,@Tsanchome-nakano,@Tsuidobashi-kanda,@Takihabara-yotsuya";
            const string expanded=old+",@Totemachi-shimbashi,@Tshin-nihombashi-ginza";
            var book=new TravelJournal(new TokyoNetwork(false));
            Assert.That(book.LoadLocal(i=>i==0?old:null),Is.Zero);
            Assert.That(book.Export(),Is.EqualTo(old));
            Assert.That(book.TicketCount,Is.EqualTo(12));
            book.Merge("@Tshin-nihombashi-ginza,@Totemachi-shimbashi,@Tshin-nihombashi-ginza");
            Assert.That(book.Export(),Is.EqualTo(expanded));
            Assert.That(book.TicketCount,Is.EqualTo(14));

            var demo=new TravelJournal(new TokyoNetwork(true));
            Assert.That(demo.LoadLocal(i=>i==0?expanded:null),Is.EqualTo(1));
            Assert.That(demo.TicketCount,Is.EqualTo(8));
            Assert.That(demo.Export(),Is.EqualTo(old.Substring(0,old.IndexOf(",@Tnakano",System.StringComparison.Ordinal))));
            var restored=new TravelJournal(new TokyoNetwork(false));
            Assert.That(restored.LoadLocal(i=>i==0?expanded:i==1?demo.Export():null),Is.Zero);
            Assert.That(restored.Export(),Is.EqualTo(expanded));
        }

        [TestCase(true,8)]
        [TestCase(false,16)]
        public void GroupRejectsUnknownTicketNumbers(bool demo,int highest)
        {
            var network=new TokyoNetwork(demo);
            var t=new TokyoTrip(network.Line("M"),network.Line("M").Index("東京"),-1);
            t.SyncTo(123);
            var pose=TokyoPresence.Describe(t);
            for(int n=0;n<=byte.MaxValue;n++)
            {
                pose.ticket=(byte)n;
                Assert.That(TokyoPresence.Valid(network,pose,123),Is.EqualTo(n<=highest),$"Ticket {n}");
            }
        }
    }
}
