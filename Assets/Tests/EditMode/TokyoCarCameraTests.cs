using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class TokyoCarCameraTests
    {
        TokyoNetwork network;
        [SetUp] public void SetUp()=>network=new TokyoNetwork(false);

        [TestCase(-1)]
        [TestCase(1)]
        public void StandingAfterReadingKeepsTheLensBelowTheRings(int side)
        {
            var line=network.Line("C");
            var t=new TokyoTrip(line,0,1){Riding=true};
            var head=new Vector3(0,1.609f,line.Centre(1));
            var last=head+new Vector3(0,.27f,-.9f);
            for(int step=0;step<=110;step++)
            {
                float x=step*.01f;
                var eye=TokyoCarCamera.Resolve(t,head,head+new Vector3(side*x,.5f,-.9f));
                Assert.Less(Vector3.Distance(eye,last),.025f);
                if(x>=.52f)Assert.LessOrEqual(eye.y,1.511f);
                last=eye;
            }
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void BothBenchesKeepAnAisleViewThroughAFullTurn(int side)
        {
            var line=network.Line("M");
            var t=new TokyoTrip(line,line.Index("大手町"),1);
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
            t.Feet.x=.28f*side;
            for(int i=0;i<19;i++)t.Walk(Vector2.up,.1f);
            Assert.That(t.Use(),Is.EqualTo(Action.Sit));
            var head=t.Feet+Vector3.up*1.198f;
            var feet=t.Feet;
            float bearing=t.Yaw;
            var natural=TokyoCarCamera.Resolve(t,head,head);
            Assert.That(side*natural.x,Is.LessThan(-.2f));
            Assert.That(Mathf.Abs(natural.z-feet.z),Is.GreaterThan(.4f));
            foreach(float pitch in new[]{-70f,1f,74f})
            for(int turn=-180;turn<=180;turn+=15)
            {
                t.Yaw=bearing+turn;
                t.Pitch=pitch;
                var eye=TokyoCarCamera.Resolve(t,head,head);
                Assert.That(Mathf.Abs(eye.x),Is.LessThan(.3f));
                Assert.That(Mathf.Abs(eye.x-head.x),Is.GreaterThan(.65f));
                Assert.That(eye.y,Is.InRange(1.05f,1.9f));
                Assert.That(t.Yaw,Is.EqualTo(bearing+turn));
                Assert.That(t.Pitch,Is.EqualTo(pitch));
                Assert.That(t.Feet,Is.EqualTo(feet));
            }
        }

        [TestCase("G")]
        [TestCase("Mb")]
        [TestCase("JB")]
        public void ClearSightThroughAGangwayButNeitherJambNorLintel(string code)
        {
            var line=network.Line(code);
            var t=new TokyoTrip(line,0,1){Riding=true};
            float seam=line.Centre(0)+line.CarLength*.5f;
            foreach(int sign in new[]{-1,1})
            {
                t.Feet=new Vector3(0,0,seam-sign*.65f);
                var head=t.Feet+Vector3.up*1.609f;
                var clear=head+new Vector3(.12f,.16f,sign*1.07f);
                Assert.That(TokyoCarCamera.Resolve(t,head,clear),Is.EqualTo(clear));
                var high=head+new Vector3(0,.58f,sign*1.07f);
                Assert.That(TokyoCarCamera.Resolve(t,head,high).y,Is.LessThan(2.02f));
                foreach(int side in new[]{-1,1})
                {
                    var across=head+new Vector3(side*.5f,.15f,sign*1.04f);
                    var clipped=TokyoCarCamera.Resolve(t,head,across);
                    Assert.That(Mathf.Abs(clipped.x),Is.LessThan(.39f));
                    Assert.That(Vector3.Distance(head,clipped),Is.GreaterThan(.55f));
                    // The proposed endpoint fits but the arm enters through the wall.
                    var start=new Vector3(side*.59f,1.609f,seam-sign*.95f);
                    var eye=new Vector3(side*.25f,1.75f,seam+sign*.2f);
                    var safe=TokyoCarCamera.Resolve(t,start,eye);
                    Assert.That(sign*(safe.z-seam),Is.LessThan(-.24f));
                }
            }
        }

        [Test]
        public void ShortHorizontalArmFallsBackWithoutChangingLookDirection()
        {
            var t=new TokyoTrip(network.Line("T"),0,1){Riding=true,Yaw=67,Pitch=22};
            var head=Vector3.up*1.609f;
            var obstructed=head+new Vector3(.98f,.54f,.05f);
            Assert.That(TokyoCarCamera.Resolve(t,head,obstructed),Is.EqualTo(head));
            Assert.That(t.Yaw,Is.EqualTo(67));
            Assert.That(t.Pitch,Is.EqualTo(22));
        }
    }
}
