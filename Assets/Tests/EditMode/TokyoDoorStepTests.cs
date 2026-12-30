using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class TokyoDoorStepTests
    {
        TokyoNetwork network;
        [SetUp] public void SetUp()=>network=new TokyoNetwork(false);

        TokyoTrip Start(string code,int direction)
        {
            var line=network.Line(code);
            return new TokyoTrip(line,line.Index("大手町"),direction);
        }

        static TokyoDoorStep Cross(TokyoTrip t,bool shoulder=false)
        {
            Vector3 start=t.Feet;
            float yaw=t.Yaw,pitch=t.Pitch;
            var expected=t.Riding?Action.Leave:Action.Board;
            Assert.AreEqual(expected,t.Use());
            return new TokyoDoorStep(t,start,yaw,pitch,shoulder,
                start+new Vector3(t.Side*1.2f,1.98f,0),Quaternion.Euler(17,yaw,0));
        }

        [TestCase("M",1)] [TestCase("M",-1)]
        [TestCase("T",1)] [TestCase("T",-1)]
        [TestCase("C",1)] [TestCase("C",-1)]
        [TestCase("I",1)] [TestCase("I",-1)]
        public void BothWaysThroughTheActualOpening(string code,int direction)
        {
            foreach(float offset in new[]{-1f,0,1})
            foreach(float edge in new[]{1.94f,4.21f})
            {
                var t=Start(code,direction);
                float door=t.Line.DoorNear(t.Feet.z);
                foreach(bool boarding in new[]{true,false})
                {
                    t.Feet=new Vector3((boarding?edge:-.65f)*t.Side,0,door+offset*(boarding?1.37f:1.21f));
                    Vector3 before=t.Feet;
                    var step=Cross(t);
                    Vector3 end=t.Feet;
                    Assert.AreEqual(boarding,t.Riding);
                    Assert.That((step.Position(0)-before).sqrMagnitude,Is.LessThan(.000001f));
                    int opening=0;
                    for(int i=1;i<=120;i++)
                    {
                        var point=step.Position(i/120f);
                        if(point.x*t.Side>=1.14f && point.x*t.Side<1.9f)
                        {
                            Assert.AreEqual(door,point.z,.0002f);
                            opening++;
                        }
                        Assert.LessOrEqual((point-before).magnitude,step.Duration*2.63f/120+.0001f);
                        before=point;
                    }
                    Assert.Positive(opening);
                    Assert.That((step.Position(1)-end).sqrMagnitude,Is.LessThan(.000001f));
                    Assert.AreEqual(end,t.Feet);
                    step.Advance(t,step.Duration);
                    Assert.False(step.Active);
                }
            }
        }

        [Test]
        public void OffCentreApproachesRoundTheCornerWithoutSnappingOrSkippingAStep()
        {
            foreach(string code in new[]{"C","M","T","I"})
            foreach(int direction in new[]{-1,1})
            foreach(int along in new[]{-1,1})
            {
                var trip=Start(code,direction);
                float door=trip.Line.DoorNear(trip.Feet.z);
                foreach(bool boarding in new[]{true,false})
                {
                    trip.Feet=new Vector3((boarding?1.94f:.59f)*trip.Side,0,door+along*1.19f);
                    var step=Cross(trip);
                    var prior=step.Position(0);
                    var velocity=Vector3.zero;
                    float dt=step.Duration/300;
                    for(int i=1;i<=300;i++)
                    {
                        var p=step.Position(i/300f);
                        var v=(p-prior)/dt;
                        Assert.That(v.magnitude,Is.LessThan(2.64f));
                        Assert.That((v-velocity).magnitude/dt,Is.LessThan(17f),"abrupt change at "+i);
                        Assert.LessOrEqual((p.z-prior.z)*along,.00001f);
                        velocity=v;
                        prior=p;
                    }
                }
            }
        }

        [Test]
        public void SharedServiceAndMovementAreIndependent()
        {
            var t=Start("T",-1);
            t.SyncTo(t.Line.Timetable.Arrival(t.Index,t.Direction,4000)+5);
            var service=t.RunStart;
            var step=Cross(t);
            Assert.True(t.Riding);
            Assert.AreEqual(service,t.RunStart,.001);
            t.SyncTo(service+5.1,.1f);
            step.Advance(t,.1f);
            Assert.True(step.Walking);
            var eye=Vector3.zero;
            var view=Quaternion.identity;
            step.Frame(1,ref eye,ref view,out _,out float a);
            t.Yaw+=23;
            step.Frame(1,ref eye,ref view,out _,out float b);
            Assert.AreEqual(23,b-a,.001);
            Assert.AreEqual(service,t.RunStart,.001);
            Assert.False(step.Matches(Start("T",-1)));
            Assert.False(step.Matches(null));
            t.Feet.z+=1;
            step.Advance(t,.01f);
            Assert.False(step.Active);
        }

        [Test]
        public void LateStepClearsTheDoorBeforeClosure()
        {
            var t=Start("C",1);
            t.Advance(t.Remaining-2.66f);
            var step=Cross(t,true);
            Assert.Less(step.Duration,.6f);
            t.Advance(step.Duration);
            Assert.Greater(t.DoorOpen,.5f);
            Assert.False(t.Moving);
            Assert.True(t.Riding);
        }

        [Test]
        public void ShoulderArmRetractsBeforePassingTheJambAndReturnsAfterwards()
        {
            var t=Start("I",-1);
            var old=t.Feet;
            var step=Cross(t,true);
            Vector3 prior=old+new Vector3(t.Side*1.2f,1.98f,0);
            var last=t.Feet+new Vector3(0,2.02f,1.097f);
            float dt=step.Duration/180;
            for(int i=0;i<180;i++)
            {
                var eye=last;
                var view=Quaternion.identity;
                step.Frame(1,ref eye,ref view,out var feet,out _);
                Assert.Less((eye-prior).magnitude,.105f);
                if(step.Walking)
                {
                    Assert.AreEqual(feet.x,eye.x,.0001);
                    Assert.AreEqual(feet.z,eye.z,.0001);
                    Assert.AreEqual(1.609f,eye.y,.017f);
                }
                prior=eye;
                step.Advance(t,dt);
            }
            Assert.Less((last-prior).magnitude,.01f);
        }
    }
}
