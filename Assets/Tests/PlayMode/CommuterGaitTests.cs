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
                    Assert.That(print.x,Is.EqualTo((i*2-1)*.188f).Within(.003f));
                    Assert.That(print.y,Is.EqualTo(-.092f).Within(.003f));
                    Assert.That(print.z,Is.EqualTo(-.006f).Within(.003f));
                }
            }
            Assert.That(readers,Is.GreaterThanOrEqualTo(2));
        }
    }
}
