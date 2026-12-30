using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class CommuterGaitTests
    {
        readonly MaterialPropertyBlock shoe=new();
        readonly MaterialPropertyBlock expression=new();
        Commuter person;
        Transform hips,shadow;

        [UnitySetUp]
        public IEnumerator Create()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            person=new Commuter(null,0x463f39,0);
            hips=person.Body.Find("Hips");
            shadow=person.Body.Find("Contact");
        }

        [TearDown]
        public void Destroy()
        {
            if(person?.Body)Object.Destroy(person.Body.gameObject);
        }

        // Follow an actual point on the sole through the two rig joints and
        // the ankle rotation dispatched to the shoe portion of the shin mesh.
        Vector3 Sole(int leg,float z=.069f)
        {
            var shin=hips.GetChild(leg+1).Find("Shin");
            shin.GetComponent<MeshRenderer>().GetPropertyBlock(shoe);
            var v=shoe.GetVector("_Ankle");
            var rotation=new Quaternion(v.x,v.y,v.z,v.w);
            return shin.TransformPoint(new Vector3(0,-.364f,0)+rotation*new Vector3(0,-.09f,z));
        }

        Vector4 Gaze(Commuter rider)
        {
            rider.Body.Find("Hips/Jacket/Head").GetComponent<MeshRenderer>().GetPropertyBlock(expression);
            return expression.GetVector("_Gaze");
        }

        float Opening(Commuter rider,int side=1)
        {
            var hand=rider.Body.Find("Hips/Jacket").GetChild(1+side).GetChild(0);
            hand.GetComponent<MeshRenderer>().GetPropertyBlock(expression);
            return expression.GetFloat("_OpenHand");
        }

        [UnityTest]
        public IEnumerator TwoObserversSeeTheSameFootfallFromDifferentMovingFrames()
        {
            var other=new Commuter(null,0x463f39,0);
            var fixedFloor=new PassengerMotion();
            var movingFloor=new PassengerMotion();
            try
            {
                var peer=new Pose {id=47,seat=-1,riding=true,walking=true};
                for(int frame=0;frame<50;frame++)
                {
                    // A walking passenger, then the same person stationary
                    // on a moving floor. Reverse the observer's railway axis.
                    peer.sequence++;
                    peer.walking=frame<34;
                    if(peer.walking)peer.feet.z+=1.25f*Time.deltaTime;
                    float bearing=frame<17?90:180;
                    var orientation=Quaternion.Euler(0,bearing,0);
                    var centre=new Vector3(1.5f,0,2+.17f*frame);
                    double now=Time.unscaledTimeAsDouble;
                    fixedFloor.Push(peer,now);
                    movingFloor.Push(peer,now);
                    var copy=fixedFloor.Sample(peer,now);
                    var parallel=movingFloor.Sample(peer,now);
                    person.PosePeer(null,copy,copy.feet,0,fixedFloor.FloorTravel(copy,0,false));
                    other.PosePeer(null,parallel,centre+orientation*parallel.feet,bearing,
                        movingFloor.FloorTravel(parallel,bearing,false));
                    for(int leg=1;leg<=2;leg++)
                    {
                        var a=hips.GetChild(leg).Find("Shin");
                        var b=other.Body.Find("Hips").GetChild(leg).Find("Shin");
                        Assert.Less(Vector3.Distance(centre+orientation*a.position,b.position),.001f,$"frame {frame}");
                        Assert.Less(Quaternion.Angle(orientation*a.rotation,b.rotation),.1f,$"frame {frame}");
                    }
                    yield return null;
                }
            }
            finally {Object.Destroy(other.Body.gameObject);}
        }

        [UnityTest]
        public IEnumerator GreetingUsesTheSameHeadAndResetsAfterStandingAndSeatedWaves()
        {
            var head=hips.Find("Jacket/Head");
            var filter=head.GetComponent<MeshFilter>();
            var surface=head.GetComponent<MeshRenderer>();
            for(int style=0;style<6;style++)
            {
                person.Dress(0x463f39,style);
                var mesh=filter.sharedMesh;
                var material=surface.sharedMaterial;
                foreach(bool seated in new[]{false,true})
                {
                    string context=$"style {style}, seated={seated}";
                    // PoseAt samples the full gesture without relying on
                    // frame time or the normal input blend.
                    person.PoseAt(Vector3.zero,90,seated,false,1.2,style,0);
                    Assert.That(Gaze(person).w,Is.Zero,context);
                    float rest=Opening(person);
                    if(seated)Assert.That(rest,Is.InRange(.2f,.4f),context);
                    else Assert.That(rest,Is.Zero,context);
                    person.PoseAt(Vector3.zero,90,seated,false,1.6,style,0,true);
                    Assert.That(Gaze(person).w,Is.InRange(.65f,1f),context);
                    Assert.That(Opening(person),Is.InRange(.88f,1f),context);
                    Assert.That(filter.sharedMesh,Is.SameAs(mesh),context);
                    Assert.That(surface.sharedMaterial,Is.SameAs(material),context);
                    person.PoseAt(Vector3.zero,90,seated,false,2.2,style,0);
                    Assert.That(Gaze(person).w,Is.Zero,context);
                    Assert.That(Opening(person),Is.EqualTo(rest).Within(.11f),context);
                    Assert.That(filter.sharedMesh,Is.SameAs(mesh),context);
                    Assert.That(surface.sharedMaterial,Is.SameAs(material),context);
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReadingSleepingAndStudioPosesSuppressTheGreeting()
        {
            var studio=new Commuter(null,0x463f39,0,true);
            try
            {
                void Wave(Commuter rider)=>rider.PoseAt(Vector3.zero,0,true,false,3.1,7,0,true);
                Wave(person);
                Wave(studio);
                Assert.That(Gaze(person).w,Is.InRange(.65f,1f));
                Assert.That(Gaze(studio).w,Is.Zero);
                Assert.That(Opening(studio),Is.Zero);

                // Switch activities while the gesture is still requested.
                // Neither a previous wave nor a map should leave a stale face.
                person.ReadMap(new TokyoNetwork(false).Line("M"));
                Wave(person);
                Assert.That(Gaze(person).w,Is.Zero);
                Assert.That(Opening(person),Is.Zero);
                person.ReadMap(null);
                Wave(person);
                Assert.That(Gaze(person).w,Is.InRange(.65f,1f));
                var manner=typeof(Commuter).GetMethod("SeatManner",BindingFlags.NonPublic|BindingFlags.Instance);
                manner.Invoke(person,new object[]{0});
                Wave(person);
                var sleeping=Gaze(person);
                Assert.That(sleeping.z,Is.EqualTo(1f));
                Assert.That(sleeping.w,Is.Zero);
                Assert.That(Opening(person),Is.Zero);
            }
            finally {Object.Destroy(studio.Body.gameObject);}
            yield return null;
        }

        [Test]
        public void LooseHandsAlternateOnFootAndOpenOnTheOutsideOfATurn()
        {
            float Difference()=>Opening(person)-Opening(person,0);
            person.PoseAt(Vector3.zero,0,false,true,.09,0,1.2f);
            float advance=Difference();
            person.PoseAt(Vector3.zero,0,false,true,.54,0,1.2f);
            Assert.Less(advance*Difference(),-.003f);
            var turn=typeof(Commuter).GetMethod("PoseTurn",BindingFlags.NonPublic|BindingFlags.Instance);
            foreach(int sign in new[]{-1,1})
            {
                turn.Invoke(person,new object[]{Vector3.zero,0f,8.2,2,sign*.5f,0f});
                Assert.Less(sign*Difference(),-.12f);
            }
            person.PoseAt(Vector3.zero,0,false,false,9,0,0);
            Assert.That(Opening(person)+Opening(person,0),Is.Zero);
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void PalmsOpenInSequenceOverTheKneesAndRelaxAtBothEnds(int side)
        {
            var line=new TokyoNetwork(false).Line("M");
            var t=new TokyoTrip(line,0,1);
            t.SyncTo(line.Timetable.Offset(0,1)+5);
            Assert.AreEqual(Action.Board,t.Use());
            t.Yaw=0;
            float middle=line.Centre(0)+(line.Door(0)+line.Door(1))*.5f;
            for(int i=0;i<12;i++)
            {
                t.Feet=new Vector3(.24f*side,0,middle+i*.1f);
                if(t.Prompt==Action.Sit)break;
            }
            var apply=typeof(Commuter).GetMethod("PoseBench",BindingFlags.NonPublic|BindingFlags.Instance);
            var move=new TokyoBenchMotion();
            foreach(bool sitting in new[]{true,false})
            {
                var from=t.Feet;
                var yaw=t.Yaw;
                Assert.AreEqual(sitting?Action.Sit:Action.Stand,t.Use());
                move.Begin(t,from,yaw,true,from+Vector3.up*1.4f,Quaternion.identity);
                float peak=0,lead=0;
                var last=Vector2.zero;
                for(int i=0;i<=160;i++)
                {
                    apply.Invoke(person,new object[]{move.Position,move.Facing,move,false});
                    var current=new Vector2(Opening(person,0),Opening(person));
                    if(i>0)Assert.Less((current-last).magnitude,.075f,"No sudden finger release");
                    if(move.Fold>.9999f)Assert.That(current.x,Is.InRange(.2f,.4f));
                    if(move.Fold==0 && move.Step==1)Assert.Less(current.magnitude,.005f);
                    if(move.Fold>.1f && move.Fold<.6f)
                    {
                        peak=Mathf.Max(peak,Mathf.Min(current.x,current.y));
                        lead=Mathf.Max(lead,Mathf.Abs(current.x-current.y));
                    }
                    last=current;
                    move.Advance(move.Duration/160);
                }
                Assert.Greater(peak,.4f);
                Assert.Greater(lead,.05f);
            }
        }

        [UnityTest]
        public IEnumerator FeetTakeTurnsCarryingWeightAndArmsCounterSwing()
        {
            void Walk(double t,int seed=0)=>person.PoseAt(new(0,0,(float)t*1.2f),0,false,true,t,seed,1.2f);
            for(int i=0;i<2;i++)
            {
                double start=.14+i*.45;
                Walk(start);
                Vector3 support=Sole(1-i);
                Assert.That(support.y,Is.EqualTo(0).Within(.001f));
                Assert.That(Sole(i).y,Is.GreaterThan(.025f));
                Walk(start+.09);
                Assert.That(Vector3.Distance(Sole(1-i),support),Is.LessThan(.001f));
            }
            Walk(0);
            var grip=person.RightGrip;
            Walk(.45);
            Assert.That(person.RightGrip.z-person.Body.position.z,Is.GreaterThan(grip.z+.16f));
            Walk(0,1);
            Assert.That(Vector3.Distance(person.RightGrip,grip),Is.GreaterThan(.05f));
            Walk(0);
            Assert.That(Vector3.Distance(person.RightGrip,grip),Is.LessThan(.0001f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ForearmTrailsTheShoulderAcrossBothPassingSteps()
        {
            var sleeve=hips.Find("Jacket").GetChild(2);
            // Measure the right hand in the upper arm's frame, so a
            // rotation of the whole torso cannot impersonate elbow motion.
            Vector3 Sample(double seconds)
            {
                person.PoseAt(Vector3.forward*(float)(seconds*1.2),0,false,true,seconds,0,1.2f);
                return sleeve.InverseTransformPoint(person.RightGrip);
            }
            var forward=Sample(.255);
            Assert.Greater(hips.localPosition.x,.02f);
            var back=Sample(.71);
            Assert.Less(hips.localPosition.x,-.02f);
            Assert.That(back.z-forward.z,Is.InRange(.045f,.093f));
            Assert.Less(Vector3.Distance(Sample(.255),forward),.0001f,"Deterministic after reusing the actor");
            yield return null;
        }

        [UnityTest]
        public IEnumerator AcknowledgementKeepsShoesPlantedAndSeatedHandsOnTheThighs()
        {
            var thank=typeof(Commuter).GetMethod("Thank",BindingFlags.NonPublic|BindingFlags.Instance);
            var jacket=hips.Find("Jacket");
            var head=jacket.Find("Head");
            var left=jacket.GetChild(1).Find("LeftHand");
            foreach(bool seated in new[]{true,false})
            for(int profile=0;profile<6;profile++)
            {
                person.Dress(0x463f39,profile);
                void Apply(float strength)
                {
                    thank.Invoke(person,new object[]{strength});
                    person.PoseAt(Vector3.zero,0,seated,false,4.75,profile,0);
                }
                Apply(0);
                var shoeA=Sole(0);
                var shoeB=Sole(1);
                var seat=hips.position;
                var first=head.position;
                var right=person.RightGrip;
                var palm=left.TransformPoint(Vector3.down*.34f);
                float eyes=Gaze(person).y;
                for(int i=1;i<=10;i++)
                {
                    Apply(i*.1f);
                    Assert.Less(Vector3.Distance(hips.position,seat),.0001f);
                    Assert.Less(Vector3.Distance(shoeA,Sole(0)),.0001f);
                    Assert.Less(Vector3.Distance(shoeB,Sole(1)),.0001f);
                    if(!seated)continue;
                    Assert.Less(Vector3.Distance(right,person.RightGrip),.001f);
                    Assert.Less(Vector3.Distance(palm,left.TransformPoint(Vector3.down*.34f)),.001f);
                }
                Assert.That(head.position.z-first.z,Is.InRange(seated?.07f:.148f,seated?.11f:.19f));
                Assert.Less(Gaze(person).y,eyes-.44f);
                Apply(0);
                Assert.Less(Vector3.Distance(first,head.position),.0001f);
                Assert.AreEqual(eyes,Gaze(person).y);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator AcknowledgementRespectsTheStrideAndDoesNotDisplaceAPage()
        {
            var thank=typeof(Commuter).GetMethod("Thank",BindingFlags.NonPublic|BindingFlags.Instance);
            var head=hips.Find("Jacket/Head");
            void Sample(float strength,bool reading)
            {
                thank.Invoke(person,new object[]{strength});
                person.PoseAt(Vector3.zero,0,reading,!reading,3,13,reading?0:1.12f);
            }
            Sample(0,false);
            var basePose=head.rotation;
            var hand=person.RightGrip;
            Sample(1,false);
            Assert.Greater(Quaternion.Angle(basePose,head.rotation),7);
            Assert.Less(Vector3.Distance(hand,person.RightGrip),.0001f);
            person.ReadMap(new TokyoNetwork(false).Line("T"));
            Sample(0,true);
            var page=person.GuideCentre;
            var gaze=Gaze(person);
            Sample(1,true);
            Assert.Less(Vector3.Distance(page,person.GuideCentre),.0001f);
            Assert.AreEqual(gaze,Gaze(person));
            yield return null;
        }

        [UnityTest]
        public IEnumerator VestibuleGlanceLeadsTheChinAndClearsInBothDirections()
        {
            var turn=typeof(Commuter).GetMethod("PoseTurn",BindingFlags.NonPublic|BindingFlags.Instance);
            var head=hips.Find("Jacket/Head");
            Vector2 At(float pivot)
            {
                turn.Invoke(person,new object[]{Vector3.zero,0f,8.2,2,pivot,0f});
                return new(Gaze(person).y,Mathf.DeltaAngle(0,head.localEulerAngles.x));
            }
            var start=At(0);
            foreach(int sign in new[]{1,-1})
            {
                var early=At(sign*.17f);
                var late=At(sign*.72f);
                Assert.Less(early.x,start.x-.4f);
                Assert.Greater(At(sign*.36f).y,early.y+2);
                Assert.AreEqual(start.x,late.x,.001f);
                Assert.Greater(late.y,start.y+1);
                Assert.Less(Vector2.Distance(At(sign),start),.001f);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator FirstVestibuleStepFindsTheAisleAndLastReturnsToRest()
        {
            var turn=typeof(Commuter).GetMethod("PoseTurn",BindingFlags.NonPublic|BindingFlags.Instance);
            var head=hips.Find("Jacket/Head");
            foreach(int seed in new[]{2,7,18,23})
            foreach(int sign in new[]{-1,1})
            {
                void At(float t)
                {
                    float yaw=sign*180*Mathf.SmoothStep(0,1,t);
                    float look=sign*36*Mathf.Sin(Mathf.Abs(yaw)*Mathf.Deg2Rad);
                    turn.Invoke(person,new object[]{Vector3.zero,yaw,8.2,seed,sign*t,look});
                }
                At(.13f);
                var early=Gaze(person);
                Assert.Greater(sign*early.x,.53f);
                var facing=head.forward;
                At(.45f);
                Assert.Greater(Vector3.Angle(facing,head.forward),40);
                At(1);
                var finished=head.forward;
                var eyes=Gaze(person);
                person.PoseAt(Vector3.zero,180,false,false,8.2,seed,0);
                Assert.Less(Vector3.Distance(finished,head.forward),.0001f);
                Assert.Less(Vector4.Distance(eyes,Gaze(person)),.0001f);
                Assert.AreEqual(early.z,eyes.z,"Eye movement preserves the independent blink");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator VestibuleTurnLeavesTheFreeHandBehindThenReleasesIt()
        {
            var turn=typeof(Commuter).GetMethod("PoseTurn",BindingFlags.NonPublic|BindingFlags.Instance);
            Vector3 At(float pivot)
            {
                float yaw=180*Mathf.Sign(pivot)*Mathf.SmoothStep(0,1,Mathf.Abs(pivot));
                turn.Invoke(person,new object[]{Vector3.zero,yaw,8.2,2,pivot,0f});
                return person.Body.InverseTransformPoint(person.RightGrip);
            }
            var start=At(0);
            // At mid-turn the feet have completed two short steps. The
            // right shoulder moves back in a right turn, ahead in a left turn.
            Assert.That(At(.5f).z-At(-.5f).z,Is.InRange(.045f,.12f));
            Assert.Less(Vector3.Distance(start,At(1)),.0001f);
            Assert.Less(Vector3.Distance(start,At(-1)),.0001f);
            yield return null;
        }

        Quaternion HandRotation(Transform hand)
        {
            hand.GetComponent<MeshRenderer>().GetPropertyBlock(expression);
            var v=expression.GetVector("_Flexion");
            return hand.rotation*new Quaternion(v.x,v.y,v.z,v.w);
        }

        [UnityTest]
        public IEnumerator KnucklesTrackThePlantedThighAndReleaseForAGreetingOrWalk()
        {
            var jacket=hips.Find("Jacket");
            for(int profile=0;profile<6;profile++)
            {
                person.Dress(0x463f39,profile);
                float peak=0;
                for(int tick=0;tick<36;tick++)
                {
                    bool wave=tick==22,walk=tick>=23 && tick<35;
                    person.PoseAt(Vector3.zero,27,tick<23,walk,1.4+tick*.32,profile+tick,walk?1.2f:0,wave);
                    for(int i=0;i<2;i++)
                    {
                        var hand=jacket.GetChild(1+i).GetChild(0);
                        var leg=hips.GetChild(1+i);
                        var rot=HandRotation(hand);
                        leg.GetComponent<MeshRenderer>().GetPropertyBlock(expression);
                        var mark=expression.GetVector("_PalmShade");
                        if(tick>=23 || wave && i==1)
                        {
                            Assert.AreEqual(0,mark.w);
                            float flex=Quaternion.Angle(hand.rotation,rot);
                            if(walk)peak=Mathf.Max(peak,flex);
                            else Assert.Less(flex,.1f);
                            continue;
                        }
                        var knuckle=leg.InverseTransformPoint(hand.TransformPoint(.34f*Vector3.down));
                        Assert.That(mark.w,Is.InRange(.61f,1f));
                        Assert.That(mark.x,Is.EqualTo(knuckle.x).Within(.0003f));
                        Assert.That(mark.y,Is.EqualTo(knuckle.y).Within(.0003f));
                        var depth=Mathf.Lerp(.099f,.083f,(-knuckle.y-.211f)/.137f)*1.064f;
                        Assert.That(knuckle.z-depth,Is.InRange(.010f,.016f));
                        Assert.Greater(Vector3.Dot(leg.forward,rot*Vector3.right*(2*i-1)),.92f);
                    }
                }
                // The free hand passes through neutral during a stride.
                Assert.That(peak,Is.InRange(2f,13f));
            }
            yield return null;
        }

        [Test]
        public void ShouldersUnloadOneKneeBeforeThePalmMoves()
        {
            var jacket=hips.Find("Jacket");
            var left=jacket.GetChild(1);
            var right=jacket.GetChild(2);
            // Keep the head turned to a fixed side so the independent
            // forward drift of a neutral passenger does not move the palm.
            typeof(Commuter).GetMethod("SeatManner",BindingFlags.NonPublic|BindingFlags.Instance)
                .Invoke(person,new object[]{2});
            float Difference()=>right.localPosition.y-left.localPosition.y;
            // The right hand has not yet moved, but the right shoulder
            // is already rising. On the return only the left hand moves.
            void Sit(double at)=>person.PoseAt(Vector3.zero,0,true,false,at,0,0);
            Sit(0);
            var start=person.RightGrip;
            var planted=Sole(1);
            Assert.Less(Mathf.Abs(Difference()),.0001f);
            Sit(1.53);
            Assert.Greater(Difference(),.008f);
            Assert.Less(Vector3.Distance(start,person.RightGrip),.001f);
            Sit(2.55);
            Assert.Greater(Difference(),.012f);
            Assert.Greater(Vector3.Distance(start,person.RightGrip),.016f);
            Sit(8.2);
            Assert.Less(Difference(),-.012f);
            Assert.Less(Vector3.Distance(Sole(1),planted),.0002f);
            Sit(0);
            Assert.Less(Vector3.Distance(start,person.RightGrip),.0001f);
        }

        [Test]
        public void LooseCuffTurnsInwardOnTheForwardReachAndRelaxesAtRest()
        {
            var right=hips.Find("Jacket").GetChild(2).GetChild(0);
            float Wrist(double t)
            {
                person.PoseAt(Vector3.forward*(float)(1.2*t),0,false,true,t,0,1.2f);
                return Mathf.DeltaAngle(0,right.localEulerAngles.y);
            }
            float back=Wrist(0),front=Wrist(.49);
            Assert.Greater(front-back,4f);
            Assert.Less(front-back,21f);
            person.PoseAt(Vector3.zero,0,false,false,.49,0,0);
            Assert.Less(Quaternion.Angle(right.rotation,HandRotation(right)),.1f);
            Assert.That(Wrist(.49),Is.EqualTo(front).Within(.001f));
        }

        [UnityTest]
        public IEnumerator SeatedOnlookerAdjustsOnePalmAtATimeAndKeepsBothShoesStill()
        {
            var manner=typeof(Commuter).GetMethod("SeatManner",BindingFlags.NonPublic|BindingFlags.Instance);
            var wrist=hips.Find("Jacket").GetChild(1).Find("LeftHand");
            Vector3 Left()=>wrist.TransformPoint(new Vector3(0,-.34f,0));
            foreach(int look in new[]{1,2})
            {
                manner.Invoke(person,new object[]{look});
                person.PoseAt(Vector3.zero,0,true,false,0,0,0);
                var left=Left();
                var right=person.RightGrip;
                var a=Sole(0);
                var b=Sole(1);
                float rangeL=0,rangeR=0;
                for(int i=1;i<=240;i++)
                {
                    person.PoseAt(Vector3.zero,0,true,false,i/20d,0,0);
                    float l=Vector3.Distance(left,Left()),r=Vector3.Distance(right,person.RightGrip);
                    Assert.Less(Mathf.Min(l,r),.001f,"The resting hand stays supported.");
                    rangeL=Mathf.Max(rangeL,l);
                    rangeR=Mathf.Max(rangeR,r);
                    Assert.Less(Vector3.Distance(Sole(0),a),.0002f);
                    Assert.Less(Vector3.Distance(Sole(1),b),.0002f);
                    Assert.That(hips.position.y,Is.EqualTo(.535f).Within(.001f));
                }
                Assert.That(rangeL,Is.InRange(.024f,.032f));
                Assert.That(rangeR,Is.InRange(.024f,.032f));
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator SwingShoeClearsTheNosingAndLevelsBeforeTakingWeight()
        {
            const float tread=.32f;
            foreach(float rise in new[]{.165f,-.165f,.16f,-.16f})
            for(int style=0;style<6;style++)
            {
                person.Dress(0x463f39,style);
                for(int k=1;k<=2;k++)
                {
                    int free=(k^style)&1;
                    for(int tick=1;tick<32;tick++)
                    {
                        float t=tick/32f,d=(k+t)*tread;
                        person.PoseOnSteps(new(0,d/tread*rise,d),0,1.5,style,d,tread,rise);
                        float heel=Sole(free,-.077f).y,toe=Sole(free,.215f).y;
                        if(tick==16)
                            Assert.That((toe-heel)*Mathf.Sign(rise),Is.InRange(.04f,.067f));
                        if(tick==1 || tick==31)Assert.Less(Mathf.Abs(toe-heel),.001f);
                        // Walk the actual sole across the riser. A positive
                        // height at the ankle alone would miss a buried toe.
                        for(int j=0;j<=4;j++)
                        {
                            float z=-.077f+j*.073f;
                            var shoe=Sole(free,z);
                            float top=(Mathf.FloorToInt(shoe.z/tread)+(rise>0?1:0))*rise;
                            Assert.GreaterOrEqual(shoe.y,top-.001f);
                            Assert.AreEqual((k+(rise>0?1:0))*rise,Sole(1-free,z).y,.001f);
                        }
                    }
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ShoeAndContactShadowLandOnBothFlightsAtEveryHeight()
        {
            foreach(float rise in new[]{.165f,-.165f,.16f,-.16f})
            for(int style=0;style<6;style++)
            {
                person.Dress(0x463f39,style);
                for(int k=1;k<5;k++)
                {
                    float top=rise*(rise>0?k+1:k);
                    Vector3 first=default;
                    for(int i=0;i<3;i++)
                    {
                        float d=(k+.1f+.4f*i)*.32f;
                        person.PoseOnSteps(new(d,d/.32f*rise,0),90,1.5,style,d,.32f,rise);
                        var support=Sole(1-((k^style)&1));
                        Assert.That(support.y,Is.EqualTo(top).Within(.001f));
                        Assert.That(support.x,Is.EqualTo((k+.5f)*.32f).Within(.001f));
                        Assert.That(shadow.position.y-top,Is.InRange(.009f,.013f));
                        Assert.That(shadow.position.x,Is.EqualTo(support.x).Within(.001f));
                        if(i==0)first=support;
                        else Assert.That(Vector3.Distance(support,first),Is.LessThan(.001f));
                    }
                }
            }
            person.PoseAt(Vector3.zero,0,true,false,5,7,0);
            Assert.That(hips.position.y,Is.EqualTo(.535f).Within(.001f));
            Assert.That(shadow.localScale,Is.EqualTo(Vector3.one));
            yield return null;
        }

        [UnityTest]
        public IEnumerator SeatedPassengersReachThePlatformAndTheHigherCarFloorInEveryOutfit()
        {
            var setSaloon=typeof(Commuter).GetMethod("InSaloon",BindingFlags.NonPublic|BindingFlags.Instance);
            foreach(bool aboard in new[]{false,true,false})
            {
                setSaloon.Invoke(person,new object[]{aboard});
                float floor=aboard?.0135f:0;
                for(int profile=0;profile<6;profile++)
                {
                    person.Dress(0x565279,profile);
                    person.PoseAt(Vector3.zero,0,false,true,.17,profile,4.87f);
                    person.PoseAt(Vector3.zero,0,true,false,1.42,profile,0);
                    Assert.That(hips.position.y,Is.EqualTo(.535f).Within(.001f));
                    Assert.That(shadow.position.y-floor,Is.InRange(.009f,.013f));
                    for(int leg=0;leg<2;leg++)
                    foreach(float z in new[]{-.077f,.215f})
                        Assert.That(Sole(leg,z).y,Is.EqualTo(floor).Within(.001f),$"style {profile}, shoe {leg}");
                    Assert.That(person.RightGrip.y,Is.InRange(.54f,.67f));
                    Assert.That(person.RightGrip.z,Is.InRange(.21f,.42f));
                    if(!aboard)continue;
                    person.PoseAt(Vector3.zero,0,false,false,1.91,profile,0);
                    for(int leg=0;leg<2;leg++)
                        Assert.That(Sole(leg).y,Is.EqualTo(floor).Within(.001f));
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator SeatedGreetingClearsBothFacesAndTheAdjacentPassengersSleeve()
        {
            var neighbour=new Commuter(null,0xb58427,5);
            try
            {
                var saloon=typeof(Commuter).GetMethod("InSaloon",BindingFlags.NonPublic|BindingFlags.Instance);
                foreach(var rider in new[]{person,neighbour})saloon.Invoke(rider,new object[]{true});
                var jacket=hips.Find("Jacket");
                var head=jacket.Find("Head");
                var shoulder=jacket.GetChild(2);
                var elbow=shoulder.Find("RightHand");
                var beside=neighbour.Body.Find("Hips/Jacket");
                var otherHead=beside.Find("Head");
                var sleeve=beside.GetChild(1);
                var farElbow=sleeve.Find("LeftHand");
                var random=new System.Random(734);
                // The hand mesh pivots at the elbow. Follow the centre of the
                // longest fingertip ring from PassengerTailor.Arm.
                var finger=new Vector3(-.02315f,-.399f,.015f);
                var eyes=new Vector3(0,.018f,.088f);
                float Clearance(Vector3 point,Vector3 a,Vector3 b)
                {
                    var axis=b-a;
                    float t=Mathf.Clamp01(Vector3.Dot(point-a,axis)/axis.sqrMagnitude);
                    return Vector3.Distance(point,a+axis*t);
                }
                for(int style=0;style<6;style++)
                for(int sample=0;sample<4;sample++)
                {
                    int seed=random.Next(1,5000),otherSeed=random.Next(1,5000);
                    double start=random.NextDouble()*90;
                    float yaw=sample%2==0?90:-90;
                    var rotation=Quaternion.Euler(0,yaw,0);
                    var right=rotation*Vector3.right;
                    var origin=new Vector3(-Mathf.Sign(yaw)*.988f,0,(float)random.NextDouble()*6-3);
                    var seat=origin+right*.64f;
                    person.Dress(0x9f413b,style);
                    neighbour.Dress(0xb58427,random.Next(6));
                    person.PoseAt(origin,yaw,true,false,start,seed,0);
                    var pelvis=hips.position;
                    float low=float.PositiveInfinity,high=float.NegativeInfinity;
                    for(int i=0;i<=24;i++)
                    {
                        double at=start+i/30.0;
                        person.PoseAt(origin,yaw,true,false,at,seed,0,true);
                        neighbour.PoseAt(seat,yaw,true,false,at,otherSeed,0,sample>=2);
                        string context=$"style {style}, seed {seed}, frame {i}";
                        var tip=elbow.TransformPoint(finger);
                        var grip=person.RightGrip;
                        var face=head.TransformPoint(eyes);
                        float x=Vector3.Dot(grip-origin,right);
                        low=Mathf.Min(low,x);high=Mathf.Max(high,x);
                        Assert.That(Vector3.Distance(hips.position,pelvis),Is.LessThan(.001f),context);
                        Assert.That(Vector3.Dot(elbow.position-origin,right),Is.InRange(.10f,.31f),context);
                        Assert.That(x,Is.InRange(.105f,.32f),context);
                        Assert.That(Vector3.Dot(elbow.position-shoulder.position,person.Body.forward),
                            Is.GreaterThan(.10f),context);
                        Assert.That(Clearance(elbow.position,sleeve.position,farElbow.position),Is.GreaterThan(.14f),context);
                        Assert.That(Clearance(face,elbow.position,tip),Is.GreaterThan(.12f),context);
                        Assert.That(Clearance(otherHead.TransformPoint(eyes),elbow.position,tip),
                            Is.GreaterThan(.16f),context);
                        Assert.That(tip.y,Is.GreaterThan(face.y),context);
                        Assert.That(Vector3.Dot((grip-elbow.position).normalized,Vector3.up),Is.GreaterThan(.8f),context);
                    }
                    Assert.That(high-low,Is.GreaterThan(.03f),"The raised hand must move sideways.");
                    person.PoseAt(origin,yaw,true,false,start+1,seed,0);
                    Assert.That(person.RightGrip.y,Is.InRange(.54f,.67f));
                }
            }
            finally {Object.Destroy(neighbour.Body.gameObject);}
            yield return null;
        }

        [UnityTest]
        public IEnumerator SprintHasFlightAndContactWithoutSkatingOrSinking()
        {
            const float speed=4.87f;
            for(int profile=0;profile<6;profile++)
            {
                person.Dress(0x344853,profile);
                int air=0,planted=0;
                Vector3? last=null;
                for(int j=0;j<=120;j++)
                {
                    double seconds=j/120.0;
                    person.PoseAt(new(0,0,(float)seconds*speed),0,false,true,seconds,profile,speed);
                    float a=Mathf.Min(Sole(0,-.077f).y,Sole(0,.215f).y);
                    float b=Mathf.Min(Sole(1,-.077f).y,Sole(1,.215f).y);
                    Assert.That(Mathf.Min(a,b),Is.GreaterThan(-.001f));
                    if(a>.01f && b>.01f)air++;
                    if(b<.001f && Mathf.Abs(Sole(1,-.077f).y-Sole(1,.215f).y)<.001f)
                    {
                        var at=Sole(1);
                        if(last.HasValue)
                        {
                            Assert.That(Vector3.Distance(at,last.Value),Is.LessThan(.0015f));
                            planted++;
                        }
                        last=at;
                    }
                    else last=null;
                }
                Assert.That(air,Is.GreaterThan(10));
                Assert.That(planted,Is.GreaterThan(4));
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator FoldedPaperStaysInBothHandsAndSharesItsMeshAcrossCars()
        {
            var game=Object.FindAnyObjectByType<Journey>();
            game.Visit("M","大手町");
            game.Show(Page.Options);
            Assert.That(game.Trip.Use(),Is.EqualTo(Action.Board));
            game.Trip.Advance(game.Trip.Dwell-game.Trip.Time+18);
            yield return null;
            yield return null;
            Mesh shared=null;
            int readers=0;
            foreach(var filter in Object.FindObjectsByType<MeshFilter>())
            {
                if(filter.name!="夕刊")continue;
                readers++;
                if(shared)Assert.That(filter.sharedMesh,Is.SameAs(shared));
                shared=filter.sharedMesh;
                var material=filter.GetComponent<MeshRenderer>().sharedMaterial;
                var ink=material.GetTexture("_Paper");
                Assert.That(ink.width,Is.EqualTo(1536));
                Assert.That(ink.height,Is.EqualTo(1024));
                Assert.That(filter.gameObject.layer,Is.EqualTo(28));
                var sheet=filter.transform;
                Assert.That(sheet.parent.name,Is.EqualTo("Jacket"));
                for(int i=0;i<2;i++)
                {
                    var hand=sheet.parent.GetChild(1+i).GetChild(0);
                    var grasp=hand.TransformPoint(new Vector3(0,-.34f,0));
                    var print=sheet.InverseTransformPoint(grasp);
                    Assert.That(print.x,Is.EqualTo((i*2-1)*.211f).Within(.003f));
                    Assert.That(print.y,Is.EqualTo(-.092f).Within(.003f));
                    Assert.That(print.z,Is.EqualTo(-.018f).Within(.003f));
                    Assert.That(hand.GetComponent<MeshFilter>().sharedMesh.name,
                        Does.StartWith(i==0?"PaperLeft":"PaperRight"));
                    var pinch=Quaternion.Inverse(sheet.rotation)*HandRotation(hand);
                    Assert.Less(Quaternion.Angle(pinch,Quaternion.Euler(-90,0,0)),.1f);
                }
            }
            Assert.That(readers,Is.GreaterThanOrEqualTo(2));
        }
    }
}
