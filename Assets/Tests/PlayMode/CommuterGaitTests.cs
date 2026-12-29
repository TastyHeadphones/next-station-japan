using System.Collections;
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
    }
}
