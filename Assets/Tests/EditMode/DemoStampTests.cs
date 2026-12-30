using System;
using System.Linq;
using NUnit.Framework;

namespace Shiosai.Tests
{
    public sealed class DemoStampTests
    {
        TravelJournal full;
        Passenger rider;
        DemoStampPlan Plan(string saved,int bits=0)=>DemoStampPlan.Preview(full,rider.Stamps,i=>i==0?saved:null,bits);

        [SetUp]
        public void Setup()
        {
            full=new TravelJournal(new TokyoNetwork(false));
            full.Merge("C,JB,@Tsuidobashi-kanda");
            rider=new Passenger{Stamps=2,Journeys=4};
        }

        [Test]
        public void PreviewShowsOnlyNewMarksAndNeverChangesEitherProfile()
        {
            var plan=Plan("C,M,M,@Ttokyo-hibiya,@O,@P",7);
            Assert.AreEqual("M",plan.Lines);
            Assert.AreEqual("02",plan.Tickets);
            Assert.AreEqual("01   03",plan.Seaside);
            Assert.AreEqual(6,plan.Count);
            Assert.IsTrue(plan.Walk && plan.Paper);
            Assert.AreEqual("C,JB,M,@O,@P,@Ttokyo-hibiya,@Tsuidobashi-kanda",plan.Result);
            Assert.AreEqual("C,JB,@Tsuidobashi-kanda",full.Export());
            Assert.AreEqual(2,rider.Stamps);
        }

        [Test]
        public void AllDemoMarksAreAdditiveAndRepeatOffersAreEmpty()
        {
            var demo=new TravelJournal(new TokyoNetwork(true));
            demo.Merge("M,C,I,T,@O,@P,"+string.Join(",",demo.Tickets.Select(t=>"@T"+t.Id)));
            var original=demo.Export();
            var offer=Plan(original,7);
            Assert.AreEqual(15,offer.Count);
            string saved=null;
            Assert.IsTrue(offer.Apply(full,rider,(book,mask)=>{saved=book;Assert.AreEqual(7,mask);}));
            Assert.AreEqual(5,full.Count);
            Assert.AreEqual(9,full.TicketCount);
            Assert.AreEqual(4,rider.Journeys);
            Assert.AreEqual(7,rider.Stamps);
            Assert.AreEqual(saved,full.Export());
            Assert.AreEqual(original,demo.Export());
            Assert.IsNull(Plan(original,7));
            Assert.IsFalse(offer.Apply(full,rider,(_,_)=>Assert.Fail()));
        }

        [TestCase(-1)]
        [TestCase(8)]
        [TestCase(255)]
        public void NoRetailOrMalformedMarksFromTheDemo(int bad)
        {
            Assert.IsNull(Plan("S,JC,@Tnakano-akebonobashi,@Takihabara-yotsuya,@Tinvalid,@Unknown,m,@p",bad));
            Assert.IsNull(Plan("M,"+new string('x',511),bad));
            Assert.IsNull(DemoStampPlan.Preview(new TravelJournal(new TokyoNetwork(true)),0,i=>"M",1));
        }

        [Test]
        public void ReadThroughNewerSlotsAndStopAtFirstGap()
        {
            string[] slots={"M,@Unknown","T,@Ttokyo-hibiya",null,"I"};
            var plan=DemoStampPlan.Preview(full,2,i=>slots[i],0);
            Assert.AreEqual("M   T",plan.Lines);
            Assert.AreEqual(3,plan.Count);
            Assert.AreEqual("M,@Unknown",slots[0]);
            Assert.IsTrue(plan.Matches(Plan("T,M,@Ttokyo-hibiya")));
            Assert.IsFalse(plan.Matches(Plan("T,M,@Ttokyo-hibiya,@O")));
        }

        [Test]
        public void ChangedDestinationRequiresANewPreview()
        {
            var plan=Plan("M",1);
            full.Merge("T");
            Assert.IsFalse(plan.Matches(Plan("M",1)));
            Assert.IsFalse(plan.Apply(full,rider,(_,_)=>Assert.Fail()));
            Assert.IsFalse(full.Has(new TokyoNetwork(false).Line("M")));
            plan=Plan("I",4);
            rider.Stamps=3;
            Assert.IsFalse(plan.Apply(full,rider,(_,_)=>Assert.Fail()));
        }

        [Test]
        public void LocalFailureDoesNotPublishStampsToMemory()
        {
            var plan=Plan("T,@P",4);
            Assert.Throws<InvalidOperationException>(()=>plan.Apply(full,rider,(_,_)=>throw new InvalidOperationException()));
            Assert.AreEqual("C,JB,@Tsuidobashi-kanda",full.Export());
            Assert.AreEqual(2,rider.Stamps);
            Assert.IsTrue(plan.Matches(Plan("T,@P",4)));
        }

        [Test]
        public void EmptySelectionIsStillAValidReview()
        {
            var plan=Plan("M,@P",5);
            Assert.IsNull(plan.Selected(full,0));
            full.Merge("C,@Tsuidobashi-kanda"); // Redundant cloud response.
            Assert.IsTrue(plan.CurrentFor(full,rider.Stamps));
            Assert.AreEqual("M",plan.Selected(full,1).Source);
            Assert.AreEqual(2,rider.Stamps);
        }

        [Test]
        public void KeyboardCanReachEveryOfferedStampWithoutSelectingAnything()
        {
            full=new TravelJournal(new TokyoNetwork(false));
            rider.Stamps=0;
            var plan=Plan("M,T,C,I,@O,@P,"+string.Join(",",full.Tickets.Take(8).Select(t=>"@T"+t.Id)),7);
            int focus=-1;
            for(int i=0;i<17;i++)
            {
                focus=plan.MoveFocus(focus,1,false);
                Assert.AreEqual(i,focus);
                Assert.IsNull(plan.Selected(full,0));
            }
            Assert.AreEqual(0,plan.MoveFocus(focus,1,false));
            Assert.AreEqual(16,plan.MoveFocus(0,-1,false));
            Assert.AreEqual(16,plan.MoveFocus(-1,-1,false));
            Assert.AreEqual(7,plan.MoveFocus(3,1,true)); // Fourth service to fourth ticket.
            Assert.AreEqual(3,plan.MoveFocus(11,-1,true)); // Eighth ticket to last service.
            Assert.AreEqual(2,plan.MoveFocus(16,1,true)); // Third seaside stop wraps.
            Assert.AreEqual(16,plan.MoveFocus(3,-1,true));
            Assert.IsEmpty(full.Export());
            Assert.AreEqual(0,rider.Stamps);
        }

        [Test]
        public void SparseRowsAndSingleRemainingStampRequireExplicitSelection()
        {
            var plan=Plan("M",4);
            Assert.AreEqual(1,plan.MoveFocus(0,1,true));
            Assert.AreEqual(0,plan.MoveFocus(1,-1,true));
            Assert.IsTrue(plan.Selected(full,1).Apply(full,rider,(_,_)=>{}));
            var remaining=Plan("M",4);
            Assert.AreEqual(1,remaining.Count);
            Assert.AreEqual(0,remaining.MoveFocus(0,1,true));
            Assert.AreEqual(0,remaining.MoveFocus(0,-1,true));
            Assert.IsNull(remaining.Selected(full,0));
            Assert.AreEqual(2,rider.Stamps);
            Assert.IsTrue(remaining.Selected(full,1).Apply(full,rider,(_,_)=>{}));
            Assert.AreEqual(6,rider.Stamps);
            Assert.IsNull(Plan("M",4));
        }

        [Test]
        public void AFailedJournalSetterUndoesOnlyTheStagedSeasideStamps()
        {
            var offer=Plan("T,@O",5);
            int bits=rider.Stamps,flushes=0;
            Assert.Throws<UnityEngine.PlayerPrefsException>(()=>offer.Apply(full,rider,(book,next)=>
                DemoStampPlan.SaveChanges(()=>bits=next,()=>throw new UnityEngine.PlayerPrefsException("journal"),
                    ()=>flushes++,()=>bits=2,()=>Assert.Fail("Failed setter was retried"))));
            Assert.AreEqual(2,bits);
            Assert.AreEqual(1,flushes);
            Assert.IsTrue(offer.CurrentFor(full,rider.Stamps));
        }

        [Test]
        public void FailedFlushRestoresBothKeysAndPermitsRetry()
        {
            var offer=Plan("M,@P",5);
            int bits=rider.Stamps,flushes=0;
            string book=full.Export();
            void Flush()
            {
                if(++flushes==1)throw new UnityEngine.PlayerPrefsException("flush");
            }
            void Save(string nextBook,int nextBits)=>DemoStampPlan.SaveChanges(
                ()=>bits=nextBits,()=>book=nextBook,Flush,()=>bits=2,()=>book=offer.Destination);
            Assert.Throws<UnityEngine.PlayerPrefsException>(()=>offer.Apply(full,rider,Save));
            Assert.AreEqual(2,flushes);
            Assert.AreEqual(2,bits);
            Assert.AreEqual(offer.Destination,book);
            Assert.IsTrue(offer.Apply(full,rider,Save));
            Assert.AreEqual(7,bits);
            Assert.AreEqual(offer.Result,book);
        }

        [Test]
        public void FailedBitsRollbackStillAttemptsJournalRecovery()
        {
            string book=null;
            Assert.Throws<UnityEngine.PlayerPrefsException>(()=>DemoStampPlan.SaveChanges(
                ()=>{},()=>book="M",()=>throw new UnityEngine.PlayerPrefsException("flush"),
                ()=>throw new UnityEngine.PlayerPrefsException("rollback"),()=>book=null));
            Assert.IsNull(book);
        }

        [Test]
        public void IndividualChoicesOfferOnlyTheRemainder()
        {
            const string demo="M,C,@Ttokyo-hibiya,@O,@P";
            var all=Plan(demo,5);
            Assert.IsNull(all.Selected(full,0));
            Assert.IsNull(all.Selected(full,all.All+1));
            Assert.IsNull(all.Selected(full,-1));
            for(int i=0;i<all.Count;i++)
            {
                var item=all.Selected(full,1<<i);
                Assert.AreEqual(1,item.Count);
                Assert.AreEqual(all.Marks[i].Bit,item.AddedBits);
                Assert.AreEqual(all.Marks[i].Code??"",item.Source);
            }
            var pair=all.Selected(full,(1<<3)|(1<<5));
            Assert.IsTrue(pair.Paper);
            Assert.AreEqual(4,pair.AddedBits);
            Assert.IsTrue(pair.Apply(full,rider,(_,_)=>{}));
            Assert.AreEqual("C,JB,@P,@Tsuidobashi-kanda",full.Export());
            Assert.IsNull(all.Selected(full,all.All));
            var more=Plan(demo,5);
            Assert.AreEqual(4,more.Count);
            Assert.AreEqual(1,more.AddedBits);
            Assert.IsFalse(more.Paper);
        }

        [Test]
        public void FullPageCanSelectEachOfSeventeenMarks()
        {
            full=new TravelJournal(new TokyoNetwork(false));
            rider.Stamps=0;
            var all=Plan("M,T,C,I,@P,@O,"+string.Join(",",full.Tickets.Take(8).Select(t=>"@T"+t.Id)),7);
            Assert.AreEqual(17,all.Count);
            Assert.AreEqual(8,all.Marks.Count(m=>m.Row==1));
            for(int i=0;i<all.Count;i++)
            {
                var plan=all.Selected(full,all.All^(1<<i));
                Assert.AreEqual(16,plan.Count);
                Assert.AreEqual(0,plan.Marks.Count(m=>m.Equals(all.Marks[i])));
            }
        }

        [Test]
        public void SeasideAloneDoesNotRequireATokyoJourney()
        {
            full=new TravelJournal(new TokyoNetwork(false));
            var offer=Plan(null,3);
            Assert.AreEqual(1,offer.Count);
            Assert.IsTrue(offer.Apply(full,rider,(book,bits)=>Assert.IsEmpty(book)));
            Assert.AreEqual(3,rider.Stamps);
            Assert.IsNull(Plan(null,3));
        }
    }
}
