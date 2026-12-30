using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class TokyoBenchMotionTests
    {
        TokyoNetwork network;
        [OneTimeSetUp] public void Setup()=>network=new TokyoNetwork(false);

        TokyoTrip Board(int side)
        {
            var line=network.Line("M");
            var t=new TokyoTrip(line,0,1);
            t.SyncTo(line.Timetable.Offset(0,1)+5);
            Assert.AreEqual(Action.Board,t.Use());
            t.Yaw=0;
            float middle=line.Centre(0)+(line.Door(0)+line.Door(1))*.5f;
            for(int i=0;i<12;i++)
            {
                t.Feet=new Vector3(.24f*side,0,middle+i*.1f);
                if(t.Prompt==Action.Sit)return t;
            }
            Assert.Fail("No free bench");
            return null;
        }

        static void Change(ref TokyoBenchMotion motion,TokyoTrip t,bool shoulder,Vector3 eye,Quaternion view)
        {
            bool seated=t.Seated;
            var from=t.Feet;
            float yaw=t.Yaw;
            Assert.AreEqual(seated?Action.Stand:Action.Sit,t.Use());
            motion.Begin(t,from,yaw,shoulder,eye,view);
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void LookingDownHalfwayThroughARiseKeepsTheSameOrbit(int side)
        {
            var t=Board(side);
            Assert.AreEqual(Action.Sit,t.Use());
            var seated=t.Feet+1.198f*Vector3.up;
            var old=TokyoCarCamera.Resolve(t,seated,seated);
            var motion=new TokyoBenchMotion();
            Change(ref motion,t,true,old,Quaternion.LookRotation(seated-old-Vector3.up*.265f));
            motion.Advance(motion.Duration*.5f);
            var target=t.Feet+1.609f*Vector3.up;
            var previous=Vector3.zero;
            var previousView=Quaternion.identity;
            for(int pitch=28;pitch<=74;pitch++)
            {
                t.Pitch=pitch;
                var pose=TokyoCarCamera.ShoulderAim(t,0);
                var eye=TokyoCarCamera.Resolve(t,target,target+pose*new Vector3(.16f,.427f,-1.097f));
                Assert.Greater(Vector3.Distance(eye,target),.55f);
                var view=Quaternion.LookRotation(target-eye-Vector3.up*.265f);
                motion.Frame(ref eye,ref view,target);
                if(pitch>28)
                {
                    Assert.Less(Vector3.Distance(previous,eye),.05f);
                    Assert.Less(Quaternion.Angle(previousView,view),3);
                }
                Assert.AreEqual((float)pitch,t.Pitch);
                previous=eye;
                previousView=view;
            }
        }

        [TestCase(1,false)] [TestCase(-1,false)]
        [TestCase(1,true)] [TestCase(-1,true)]
        public void LocalEyeAndHipsMoveBetweenCommittedEndpoints(int side,bool shoulder)
        {
            var t=Board(side);
            var motion=new TokyoBenchMotion();
            var service=t.RunStart;
            var eye=t.Feet+Vector3.up*1.609f;
            if(shoulder)eye=TokyoCarCamera.Resolve(t,eye,eye+new Vector3(.16f,.427f,-1.097f));
            var view=Quaternion.identity;
            foreach(bool sitting in new[]{true,false})
            {
                var start=t.Feet;
                Change(ref motion,t,shoulder,eye,view);
                var finish=t.Feet;
                Assert.True(motion.Matches(t,shoulder));
                Assert.That(Vector3.Distance(start,motion.Position),Is.LessThan(.0001f));
                var destination=finish+Vector3.up*(sitting?1.198f:1.609f);
                var finalEye=shoulder?TokyoCarCamera.Resolve(t,destination,destination+
                    Quaternion.Euler(0,t.Yaw,0)*new Vector3(.16f,.427f,-1.097f)):destination;
                var previous=eye;
                bool leaned=false;
                for(int i=0;i<=101;i++)
                {
                    eye=finalEye;
                    view=Quaternion.Euler(t.Pitch,t.Yaw,0);
                    motion.Frame(ref eye,ref view,destination);
                    Assert.Less(Vector3.Distance(previous,eye),.1f);
                    Assert.That(Mathf.Abs(eye.x),Is.LessThanOrEqualTo(1.172f));
                    Assert.That(eye.y,Is.InRange(1.05f,2.19f));
                    if(shoulder && Mathf.Abs(eye.x)>=.52f)Assert.LessOrEqual(eye.y,1.511f);
                    if(motion.Lean>.94f)
                    {
                        leaned=true;
                        Assert.That(side*motion.Position.x,Is.InRange(.70f,.85f));
                        Assert.That(side*(motion.Position.x-motion.Target.x),Is.GreaterThan(.15f));
                    }
                    Assert.AreEqual(sitting,t.Seated);
                    Assert.AreEqual(finish,t.Feet);
                    Assert.AreEqual(service,t.RunStart);
                    previous=eye;
                    motion.Advance(motion.Duration/100);
                }
                Assert.True(leaned);
                Assert.False(motion.Active);
                Assert.That(Vector3.Distance(eye,finalEye),Is.LessThan(.0001f));
                Assert.That(Vector3.Distance(motion.Position,finish),Is.LessThan(.0001f));
            }
        }

        [TestCase(.19f)] [TestCase(.71f)]
        public void PressAgainReversesFromCurrentPoseWithoutDelayingStand(float fraction)
        {
            var t=Board(1);
            var motion=new TokyoBenchMotion();
            var eye=t.Feet+Vector3.up*1.609f;
            Change(ref motion,t,false,eye,Quaternion.identity);
            motion.Advance(fraction*motion.Duration);
            float fold=motion.Fold;
            var previous=motion.Position;
            eye=motion.Target;
            Change(ref motion,t,false,eye,Quaternion.identity);
            Assert.False(t.Seated);
            Assert.AreEqual(0,t.Feet.x);
            Assert.That(motion.Fold,Is.EqualTo(fold).Within(.0001f));
            Assert.Less(Vector3.Distance(previous,motion.Position),.0001f);
            Assert.Less(Vector3.Distance(eye,motion.Target),.0001f);
            motion.Advance(5);
            Assert.False(motion.Active);
            Assert.Less(Vector3.Distance(t.Feet,motion.Position),.0001f);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void CushionTakesWeightOnContactAndRisingLeadsWithTheChest(int side)
        {
            var t=Board(side);
            var motion=new TokyoBenchMotion();
            Change(ref motion,t,true,Vector3.zero,Quaternion.identity);
            Assert.AreEqual(Vector2.zero,motion.Load);
            motion.Advance(.70f*motion.Duration);
            var down=motion.Load;
            Assert.Less(down.x,0);
            Assert.AreEqual(0,down.y);
            motion.Advance(.24f*motion.Duration);
            var touch=motion.Load;
            Assert.That(touch.y,Is.InRange(.0089f,.0091f));
            var interrupted=motion;
            Change(ref interrupted,t,true,Vector3.zero,Quaternion.identity);
            Assert.Less(Vector2.Distance(touch,interrupted.Load),.0001f);
            interrupted.Advance(.13f);
            Assert.AreEqual(0,interrupted.Load.y);
            // Restart from a clean aisle location. Standing can leave
            // the player outside the original seat's interaction region.
            t=Board(side);
            Assert.AreEqual(Action.Sit,t.Use());
            motion.Advance(motion.Duration);
            Assert.AreEqual(Vector2.zero,motion.Load);
            Change(ref motion,t,true,Vector3.zero,Quaternion.identity);
            motion.Advance(.30f*motion.Duration);
            Assert.Greater(motion.Load.x-down.x,3);
            Assert.AreEqual(0,motion.Load.y);
            motion.Advance(motion.Duration);
            Assert.AreEqual(Vector2.zero,motion.Load);
        }

        [Test]
        public void ViewCutTripReplacementHostCorrectionOrMovementDiscardsBlend()
        {
            var t=Board(-1);
            var motion=new TokyoBenchMotion();
            Change(ref motion,t,false,t.Feet+Vector3.up*1.609f,Quaternion.identity);
            Assert.True(motion.Matches(t,false));
            Assert.False(motion.Matches(t,true));
            Assert.False(motion.Matches(Board(-1),false));
            Assert.False(motion.Matches(null,false));
            t.Seated=false;
            Assert.False(motion.Matches(t,false));
            t.Seated=true;
            Change(ref motion,t,false,motion.Target,Quaternion.identity);
            Assert.True(motion.Matches(t,false));
            t.Walk(Vector2.up,.11f);
            Assert.False(motion.Matches(t,false));
        }
    }
}
