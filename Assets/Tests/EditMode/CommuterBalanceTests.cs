using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    // Sample the rig at specified distances, independent of the Editor's
    // frame clock. Use a private set of generated clothes, never a live scene.
    public sealed class CommuterBalanceTests
    {
        static readonly FieldInfo wardrobe=typeof(Geometry).GetField("Tailor",BindingFlags.NonPublic|BindingFlags.Static);
        static readonly MethodInfo along=typeof(Commuter).GetMethod("PoseAlong",BindingFlags.NonPublic|BindingFlags.Instance);
        object original;
        GameObject root;
        Commuter person;
        Transform hips;
        readonly MaterialPropertyBlock shoe=new();

        [SetUp]
        public void Create()
        {
            original=wardrobe.GetValue(null);
            wardrobe.SetValue(null,System.Activator.CreateInstance(wardrobe.FieldType));
            root=new GameObject("Passenger stance");
            root.SetActive(false);
            person=new Commuter(root.transform,0x475466,0);
            hips=person.Body.Find("Hips");
        }

        [TearDown]
        public void Remove()
        {
            wardrobe.SetValue(null,original);
            if(!root)return;
            var generated=new HashSet<Object>();
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))generated.Add(f.sharedMesh);
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))generated.Add(r.sharedMaterial);
            Object.DestroyImmediate(root);
            foreach(var item in generated)if(item)Object.DestroyImmediate(item);
        }

        void Walk(float metres,double time,float blend=1,float facing=0)
            =>along.Invoke(person,new object[]{Vector3.forward*metres,0f,time,0,metres,1.2f,blend,facing});

        Vector3 Sole(int leg,float z=.069f)
        {
            var shin=hips.GetChild(leg+1).Find("Shin");
            shin.GetComponent<MeshRenderer>().GetPropertyBlock(shoe);
            var q=shoe.GetVector("_Ankle");
            var foot=new Quaternion(q.x,q.y,q.z,q.w);
            return shin.TransformPoint(new Vector3(0,-.364f,0)+foot*new Vector3(0,-.09f,z));
        }

        [TestCase(-1)] [TestCase(1)]
        public void FeetRepositionOneAtATimeAsThePassengerSitsOrStands(int side)
        {
            var line=new TokyoNetwork(false).Line("M");
            var trip=new TokyoTrip(line,0,1);
            trip.SyncTo(line.Timetable.Offset(0,1)+5);
            Assert.AreEqual(Action.Board,trip.Use());
            trip.Yaw=0;
            float centre=line.Centre(0)+(line.Door(0)+line.Door(1))*.5f;
            for(int i=0;i<12;i++)
            {
                trip.Feet=new Vector3(.24f*side,0,centre+i*.1f);
                if(trip.Prompt==Action.Sit)break;
            }
            var bench=typeof(Commuter).GetMethod("PoseBench",BindingFlags.NonPublic|BindingFlags.Instance);
            var inside=typeof(Commuter).GetMethod("InSaloon",BindingFlags.NonPublic|BindingFlags.Instance);
            inside.Invoke(person,new object[]{true});
            var mark=trip.Feet;
            for(int profile=0;profile<6;profile++)
            {
                person.Dress(0x485577,profile);
                trip.Feet=mark; trip.Yaw=0;
                foreach(bool sit in new[]{true,false})
                {
                    var start=trip.Feet;
                    float yaw=trip.Yaw;
                    Assert.AreEqual(sit?Action.Sit:Action.Stand,trip.Use());
                    var motion=new TokyoBenchMotion();
                    motion.Begin(trip,start,yaw,true,default,Quaternion.identity);
                    int lifted=0;
                    var prior=new Vector3[2];
                    for(int j=0;j<140;j++)
                    {
                        motion.Advance(motion.Duration/140);
                        if(motion.Fold<=0)continue;
                        bench.Invoke(person,new object[]{motion.Position,motion.Facing,motion,false});
                        int grounded=0;
                        for(int i=0;i<2;i++)
                        {
                            var ankle=Sole(i);
                            if(ankle.y>.0138f){lifted|=1<<i;prior[i]=default;continue;}
                            grounded++;
                            Assert.That(ankle.y,Is.EqualTo(.0135f).Within(.00031f));
                            if(prior[i]!=default)Assert.Less(Vector3.Distance(ankle,prior[i]),.0018f);
                            prior[i]=ankle;
                        }
                        Assert.Greater(grounded,0);
                    }
                    Assert.AreEqual(3,lifted);
                }
            }
        }

        [TestCase("M")] [TestCase("T")] [TestCase("C")] [TestCase("I")]
        public void PlantedShoeHoldsTheCurveAndStepsOverTheGap(string code)
        {
            var line=new TokyoNetwork(true).Line(code);
            var board=typeof(Commuter).GetMethod("PoseBoarding",BindingFlags.Instance|BindingFlags.NonPublic);
            var plane=typeof(OtemachiTraffic.Exchange).GetMethod("Vinyl",BindingFlags.Instance|BindingFlags.NonPublic);
            foreach(int direction in new[]{1,-1})
            for(int lane=0;lane<4;lane++)
            {
                var route=new OtemachiTraffic.Exchange(line,direction,lane);
                int profile=(lane+(direction<0?2:0))%6;
                person.Dress(0x475466,profile);
                int seed=33+profile;
                var anchor=route.At(126+route.InsideAt+2,126,0);
                var into=Quaternion.Euler(0,anchor.Yaw+180,0)*Vector3.forward;
                var last=new Vector3[2];
                var fixedAt=new Vector3[2];
                int contacts=0;
                float clearance=0;
                // Measure the final shoe vertices after ankle rotation in
                // rendered metres, independently of the placement routine.
                for(int frame=0;;frame++)
                {
                    double t=126+route.BoardAt-.59+frame/90.0;
                    var state=route.At(t,126,0);
                    if(state.Pivot!=0 || state.CadenceSpeed==0)break;
                    float y=.0135f*(float)plane.Invoke(route,new object[]{state.Site});
                    var origin=state.Site-anchor.Site+Vector3.up*y;
                    board.Invoke(person,new object[]{origin,state.Yaw,t,seed,route,state});
                    int supports=0;
                    for(int i=0;i<2;i++)
                    {
                        var heel=Sole(i,-.077f);
                        var toe=Sole(i,.215f);
                        var centre=Sole(i,0);
                        if(frame>0 && Vector3.Distance(last[i],centre)>.049f)
                            Assert.Fail($"Shoe jumped on {code} lane {lane} frame {frame} leg {i}");
                        last[i]=centre;
                        float distance=-Vector3.Dot(centre,into);
                        if(distance is >.73f and <.96f)
                        {
                            clearance=Mathf.Max(clearance,centre.y);
                            if(centre.y<.025f)Assert.Fail($"Shoe in gap at {distance}, height {centre.y}");
                        }
                        float floor=distance<.73f?.0135f:0;
                        if(Mathf.Min(toe.y,heel.y)<-.0005f)Assert.Fail("Sole below platform");
                        if(Mathf.Max(Mathf.Abs(heel.y-floor),Mathf.Abs(toe.y-floor))>.00025f)
                        {
                            fixedAt[i]=default;
                            continue;
                        }
                        supports++;
                        if(fixedAt[i]==default){contacts++;fixedAt[i]=centre;}
                        if(Vector3.Distance(fixedAt[i],centre)>.00055f)
                            Assert.Fail($"Planted leg {i} skated on {code} lane {lane} frame {frame}");
                    }
                    if(supports==0)Assert.Fail($"Lost both contacts on {code} lane {lane} frame {frame}");
                }
                Assert.That(contacts,Is.EqualTo(10));
                Assert.That(clearance,Is.GreaterThan(.06f));
            }
        }

        [Test]
        public void SlowingAtADoorDoesNotRephaseThePlantedShoe()
        {
            Walk(.14f,1800);
            var planted=Sole(1);
            Assert.That(planted.y,Is.EqualTo(0).Within(.0001f));
            Assert.That(planted.x,Is.InRange(.068f,.08f));
            var contact=person.Body.Find("Contact");
            Assert.That(contact.localScale,Is.EqualTo(Vector3.one));
            contact.GetComponent<MeshRenderer>().GetPropertyBlock(shoe);
            float centre=.09f-shoe.GetFloat("_ShoeInset");
            Assert.That(centre*person.Body.localScale.x,Is.EqualTo(Sole(1,0).x).Within(.0002f));
            foreach(var sample in new[]{(.2f,1800.05),(.23f,1800.16),(.24f,1800.4),(.24f,64320.0)})
            {
                Walk(sample.Item1,sample.Item2,1,34);
                Assert.That(Vector3.Distance(Sole(1),planted),Is.LessThan(.0002f));
                Assert.That(Sole(0).y,Is.GreaterThan(.025f));
                Assert.That(hips.localPosition.x,Is.GreaterThan(.015f));
                Assert.That(hips.GetChild(2).localPosition.y,Is.GreaterThan(.004f));
            }
            var paused=Sole(0);
            Walk(.24f,0);
            Assert.That(Vector3.Distance(paused,Sole(0)),Is.LessThan(.0001f));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void TurningInTheVestibuleAlternatesSupportWithoutSkating(int direction)
        {
            var turn=typeof(Commuter).GetMethod("PoseTurn",BindingFlags.NonPublic|BindingFlags.Instance);
            for(int step=0;step<4;step++)
            {
                int support=direction>0?step%2:1-step%2;
                Vector3 anchor=default;
                for(int tick=0;tick<=12;tick++)
                {
                    float phase=(step+tick/12f)*.25f;
                    float yaw=direction*180*Mathf.SmoothStep(0,1,phase);
                    turn.Invoke(person,new object[]{Vector3.zero,yaw,phase*1.48,0,phase*direction,0f});
                    if(tick==0)anchor=Sole(support);
                    Assert.That(Sole(support).y,Is.EqualTo(0).Within(.0002f));
                    Assert.That(Vector3.Distance(Sole(support),anchor),Is.LessThan(.0003f));
                    if(tick==6)Assert.That(Sole(1-support).y,Is.GreaterThan(.035f));
                }
            }
        }

        [Test]
        public void HipsAndShouldersLeadOnOppositeSidesThenReverse()
        {
            var shoulder=hips.Find("Jacket").GetChild(2);
            Walk(0,0);
            var low=hips.localPosition.y;
            Assert.That(hips.GetChild(2).localPosition.z,Is.GreaterThan(.01f));
            Assert.That(shoulder.position.z-hips.position.z,Is.LessThan(0));
            Walk(.31f,.25);
            Assert.That(hips.localPosition.y,Is.GreaterThan(low+.018f));
            Walk(.55f,.46);
            Assert.That(hips.GetChild(2).localPosition.z,Is.LessThan(-.01f));
            Assert.That(shoulder.position.z-hips.position.z,Is.GreaterThan(.04f));
            Walk(.86f,.72);
            Assert.That(hips.localPosition.x,Is.LessThan(-.022f));
            Assert.That(Sole(0).y,Is.EqualTo(0).Within(.0001f));
        }

        [Test]
        public void DistanceSamplingMatchesConstantSpeedAndReturnsToStanding()
        {
            for(int i=0;i<=60;i++)
            {
                float metres=i*.02f;
                double t=metres/1.2;
                person.PoseAt(Vector3.forward*metres,0,false,true,t,0,1.2f);
                var left=Sole(0);
                var right=Sole(1);
                Walk(metres,t);
                Assert.That(Vector3.Distance(Sole(0),left),Is.LessThan(.0001f));
                Assert.That(Vector3.Distance(Sole(1),right),Is.LessThan(.0001f));
            }
            Walk(.31f,4);
            Walk(.31f,4.2,0);
            var parked=Sole(0);
            Assert.That(parked.y,Is.EqualTo(0).Within(.0001f));
            Assert.That(hips.GetChild(1).localPosition,Is.EqualTo(new Vector3(-.09f,0,0)));
            Assert.That(person.Body.Find("Contact").localScale,Is.EqualTo(Vector3.one));
            person.PoseAt(Vector3.forward*.31f,0,false,false,4.2,0,0);
            Assert.That(Vector3.Distance(parked,Sole(0)),Is.LessThan(.0001f));
        }

        [Test]
        public void BenchOccupantsVaryTheirStanceWithoutSlidingWithEachGlance()
        {
            var manner=typeof(Commuter).GetMethod("SeatManner",BindingFlags.NonPublic|BindingFlags.Instance);
            float nearest=1,farthest=0;
            for(int seed=0;seed<12;seed++)
            {
                manner.Invoke(person,new object[]{seed});
                person.PoseAt(Vector3.zero,0,true,false,0,seed,0);
                var left=Sole(0);
                var right=Sole(1);
                float centre=(left.z+right.z)*.5f;
                nearest=Mathf.Min(nearest,centre);
                farthest=Mathf.Max(farthest,centre);
                var head=hips.Find("Jacket/Head");
                var initial=head.forward;
                float movement=0;
                for(int i=1;i<=16;i++)
                {
                    person.PoseAt(Vector3.zero,0,true,false,i,seed,0);
                    movement=Mathf.Max(movement,Vector3.Angle(initial,head.forward));
                    Assert.That(hips.position.y,Is.EqualTo(.535f).Within(.0001f));
                    Assert.That(Vector3.Distance(left,Sole(0)),Is.LessThan(.0001f));
                    Assert.That(Vector3.Distance(right,Sole(1)),Is.LessThan(.0001f));
                    Assert.That(Sole(0,-.077f).y,Is.EqualTo(0).Within(.0001f));
                    Assert.That(Sole(1,.215f).y,Is.EqualTo(0).Within(.0001f));
                }
                Assert.That(movement,Is.GreaterThan(3));
            }
            Assert.That(farthest-nearest,Is.GreaterThan(.07f));
        }
    }
}
