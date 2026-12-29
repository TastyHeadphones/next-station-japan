using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Shiosai.Tests
{
    public sealed class StationStampTests
    {
        // Artwork uses paper coordinates, while texture data starts at the bottom.
        static bool Ink(byte[] plate,int x,int y)
        {
            const int n=StationDie.Side;
            return plate[(n/2-1-2*y)*n+n/2+2*x]!=0;
        }

        [Test]
        public void EveryTicketHasDistinctArtworkInsideItsSharedRim()
        {
            var designs=new HashSet<string>();
            for(int i=0;i<TransferTickets.Total;i++)
            {
                var plate=StationDie.Impression(i);
                Assert.That(plate.Length,Is.EqualTo(StationDie.Side*StationDie.Side));
                Assert.That(Ink(plate,0,88),Is.True);
                Assert.That(Ink(plate,120,120),Is.False);
                // Sample inside the engraved ring. Ignore pressure variations
                // so that a duplicate die with different ink still fails.
                var mask=new char[64*64];
                int k=0,amount=0;
                for(int y=-64;y<64;y+=2)
                for(int x=-64;x<64;x+=2)
                {
                    bool ink=x*x+y*y<84*84 && Ink(plate,x,y);
                    mask[k++]=ink?'#':' ';
                    if(ink)amount++;
                }
                Assert.That(amount,Is.InRange(500,3600),$"Stamp {i+1}");
                Assert.That(designs.Add(new string(mask)),Is.True,$"Duplicate stamp {i+1}");
            }
        }

        [Test]
        public void TokyoTransferPlatesAreStableAndDoNotShareInk()
        {
            var engine=StationDie.Impression(12);
            var clock=StationDie.Impression(13);
            Assert.That(Ink(engine,31,-27),Is.False,"Cab window");
            Assert.That(Ink(engine,-48,-28),Is.True,"Chimney");
            foreach(int x in new[]{-32,-3,26})Assert.That(Ink(engine,x,26),Is.True,"Driver");
            Assert.That(Ink(clock,0,-44),Is.True,"Clock hands");
            Assert.That(Ink(clock,0,-38),Is.False,"Dial");
            Assert.That(Ink(clock,16,-44),Is.True,"Tower");
            Assert.That(Ink(clock,0,70),Is.False,"Crossing");
            Assert.That(StationDie.Impression(12),Is.EqualTo(engine));
            Assert.That(StationDie.Impression(13),Is.EqualTo(clock));
        }

        [Test]
        public void UnknownPlatesDoNotSubstituteAnExistingStamp()
        {
            Assert.Throws<ArgumentOutOfRangeException>(()=>StationDie.Impression(-1));
            Assert.Throws<ArgumentOutOfRangeException>(()=>StationDie.Impression(TransferTickets.Total));
        }
    }
}
