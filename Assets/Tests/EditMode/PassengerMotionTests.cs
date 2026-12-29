using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class PassengerMotionTests
    {
        const double Tick=1.0/15;
        static Pose Walk(uint sequence,float x,float yaw=0)=>new Pose {
            id=9,route=2,stop=3,direction=1,arrival=300,seat=-1,walking=true,
            sequence=sequence,feet=new Vector3(x,0,1),yaw=yaw
        };

        [Test]
        public void StationMotionKeepsLatestLogicalStateAndUsesShortestTurn()
        {
            var buffer=new PassengerMotion();
            var a=Walk(1,0,350);
            var b=Walk(2,.2f,10);
            var latest=Walk(7,.4f,30);
            latest.coat=4;latest.style=2;latest.ticket=3;latest.wave=true;
            b.feet+=new Vector3(0,.1f,.2f);
            buffer.Push(a,0);
            buffer.Push(b,Tick);
            buffer.Push(latest,2*Tick);
            var visual=buffer.Sample(latest,2*Tick);
            Assert.That((visual.feet-new Vector3(.1f,.05f,1.1f)).magnitude,Is.LessThan(.0001f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(0,visual.yaw)),Is.LessThan(.0001f));
            Assert.That(visual.sequence,Is.EqualTo(7));
            Assert.That(visual.coat,Is.EqualTo(4));
            Assert.That(visual.style,Is.EqualTo(2));
            Assert.That(visual.ticket,Is.EqualTo(3));
            Assert.That(visual.wave,Is.True);
            Assert.That(latest.feet.x,Is.EqualTo(.4f));
            Assert.That(latest.yaw,Is.EqualTo(30));
        }

        [Test]
        public void TrainLocalSampleDoesNotLagTheMovingTrain()
        {
            var buffer=new PassengerMotion();
            // Shiosai passengers use route zero. A carriage moves in the
            // projection step only. Their local Z must stay fixed meanwhile.
            for(uint i=0;i<80;i++)
            {
                var rider=Walk(i,(i%2)*.1f);
                rider.route=0;rider.riding=true;
                buffer.Push(rider,i*Tick);
                var visual=buffer.Sample(rider,i*Tick);
                Assert.That(visual.feet.z,Is.EqualTo(1));
                if(i>1)Assert.That(visual.feet.x,Is.EqualTo(.05f).Within(.0001));
            }
        }

        [Test]
        public void RegularWalkSurvivesAlternatingTwentyMillisecondJitterAndSequenceGaps()
        {
            var buffer=new PassengerMotion();
            var latest=Walk(1,0);
            const double epoch=1000000;
            buffer.Push(latest,epoch);
            uint next=1;
            float previous=0;
            for(int frame=1;frame<=360;frame++)
            {
                double t=frame/60.0;
                double receive=next*Tick+(next%2==1?.02:-.02);
                if(t>=receive)
                {
                    latest=Walk(1+next*3,next*.2f);
                    buffer.Push(latest,epoch+receive);
                    next++;
                }
                float x=buffer.Sample(latest,epoch+t).feet.x;
                if(frame>=14)
                {
                    Assert.That(x-previous,Is.InRange(.04f,.06f),"frame "+frame);
                    Assert.That(x,Is.EqualTo((t-.1)*3).Within(.015),"frame "+frame);
                }
                previous=x;
            }
        }

        [TestCase("board")]
        [TestCase("alight")]
        [TestCase("route")]
        [TestCase("direction")]
        [TestCase("stop")]
        [TestCase("service")]
        [TestCase("seat")]
        [TestCase("stand")]
        [TestCase("otherSeat")]
        [TestCase("teleport")]
        [TestCase("peer")]
        public void DiscontinuitiesTakeEffectImmediately(string change)
        {
            var buffer=new PassengerMotion();
            var a=Walk(1,0,85);
            var b=Walk(2,.2f,-40);
            a.riding=b.riding=true;
            switch(change)
            {
                case "board":a.riding=false;break;
                case "alight":b.riding=false;break;
                case "route":b.route++;break;
                case "direction":b.direction=-1;break;
                case "stop":b.stop++;break;
                case "service":b.arrival+=120;break;
                case "seat":b.seat=1;break;
                case "stand":a.seat=1;break;
                case "otherSeat":a.seat=b.seat=1;break; // Tokyo identifies seats by coordinates.
                case "teleport":a.riding=b.riding=false;b.feet.x=8;break;
                case "peer":b.id++;b.sequence=0;break;
            }
            buffer.Push(a,0);
            buffer.Push(b,Tick);
            var show=buffer.Sample(b,Tick);
            Assert.That(show.feet,Is.EqualTo(b.feet));
            Assert.That(show.yaw,Is.EqualTo(b.yaw));
            if(b.seat>=0)Assert.That(show.walking,Is.False);
        }

        [Test]
        public void PacketLossHoldsLastFeetThenStopsAnimationUntilFreshData()
        {
            var buffer=new PassengerMotion();
            var latest=Walk(2,.2f,32);
            latest.wave=true;
            buffer.Push(Walk(1,0),0);
            buffer.Push(latest,Tick);
            Assert.That(buffer.Sample(latest,.19).feet,Is.EqualTo(latest.feet));
            var stale=buffer.Sample(latest,.9);
            Assert.That(stale.feet,Is.EqualTo(latest.feet));
            Assert.That(stale.walking||stale.wave,Is.False);
            Assert.That(latest.walking&&latest.wave,Is.True);
            var resumed=Walk(4,.4f,90);
            buffer.Push(resumed,1);
            Assert.That(buffer.Sample(resumed,1).feet,Is.EqualTo(resumed.feet));
            Assert.That(buffer.Sample(resumed,1).walking,Is.True);
        }

        [Test]
        public void RejectsOutOfOrderAndMalformedPacketsAcrossSequenceRollover()
        {
            var buffer=new PassengerMotion();
            var latest=Walk(0,.2f,10);
            buffer.Push(Walk(uint.MaxValue,0,30),0);
            buffer.Push(latest,Tick);
            buffer.Push(Walk(0,.9f),Tick+.001);
            buffer.Push(Walk(uint.MaxValue,.6f),Tick+.002);
            buffer.Push(Walk(1,float.NaN),Tick+.003);
            buffer.Push(Walk(2,.7f,float.PositiveInfinity),Tick+.004);
            buffer.Push(Walk(3,.3f),double.NaN);
            buffer.Push(Walk(4,.5f),0);
            var sample=buffer.Sample(latest,2*Tick);
            Assert.That(sample.feet.x,Is.EqualTo(.1f).Within(.0001f));
            Assert.That(sample.yaw,Is.EqualTo(20).Within(.0001f));
            buffer.Clear();
            Assert.That(buffer.Sample(latest,Tick).feet,Is.EqualTo(latest.feet));
            var restart=Walk(0,-.5f);
            buffer.Push(restart,Tick);
            Assert.That(buffer.Sample(restart,Tick).feet,Is.EqualTo(restart.feet));
        }

        [Test]
        public void SameFrameBurstCannotBuildUpAQueueOfFutureMovement()
        {
            var buffer=new PassengerMotion();
            var latest=Walk(0,0);
            for(uint i=0;i<24;i++)
            {
                latest=Walk(i,i*.02f);
                buffer.Push(latest,10);
            }
            float previous=-1;
            for(int frame=0;frame<=12;frame++)
            {
                float x=buffer.Sample(latest,10+frame/60.0).feet.x;
                Assert.That(x,Is.InRange(previous,latest.feet.x));
                previous=x;
            }
            Assert.That(previous,Is.EqualTo(latest.feet.x));
        }
    }
}
