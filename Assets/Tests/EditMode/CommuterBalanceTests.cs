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
