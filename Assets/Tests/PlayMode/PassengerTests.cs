using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class PassengerTests
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static FieldInfo Field(string key)=>typeof(Journey).GetField(key,Private);
        static object Call(Journey j,string key)=>typeof(Journey).GetMethod(key,Private).Invoke(j,null);

        [UnityTest]
        public IEnumerator ApplyOrCancelWithoutLosingTheJourney()
        {
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-nsj-offline")<0)
                Assert.Ignore("Requires -nsj-offline");
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var j=Object.FindAnyObjectByType<Journey>();
            var prefix=Field("profilePrefix");
            object original=prefix.GetValue(j);
            string temp="PassengerTests."+System.Guid.NewGuid().ToString("N")+".";
            try
            {
                prefix.SetValue(j,temp);
                j.Coat=j.Style=4;
                Call(j,"LoadPassenger");
                Assert.That(j.Style,Is.Zero);
                Assert.That(j.Coat,Is.Zero);
                PlayerPrefs.SetInt(temp+"Coat",99);
                PlayerPrefs.SetInt(temp+"PassengerStyle",-1);
                Call(j,"LoadPassenger");
                Assert.That(j.Style,Is.Zero);
                Assert.That(j.Coat,Is.EqualTo(5));
                Assert.That(j.StartTicket(1));
                var trip=j.Trip;
                var ticket=j.CurrentTicket;
                j.ThirdPerson=true;
                j.Show(Page.Options);
                float before=trip.Time;
                yield return null;
                j.Show(Page.Passenger);
                Field("draftStyle").SetValue(j,2);
                Field("draftCoat").SetValue(j,1);
                yield return null;
                Assert.That(j.Style,Is.Zero);
                Assert.That(j.Coat,Is.EqualTo(5));
                Call(j,"Back");
                yield return null;
                Assert.That(j.Page,Is.EqualTo(Page.Options));
                Assert.That(GameObject.Find("Passenger studio"),Is.Null);
                Assert.That(PlayerPrefs.GetInt(temp+"Coat"),Is.EqualTo(99));
                Assert.That(PlayerPrefs.GetInt(temp+"PassengerStyle"),Is.EqualTo(-1));
                j.Show(Page.Passenger);
                yield return null;
                Assert.That(Field("draftStyle").GetValue(j),Is.EqualTo(0));
                Assert.That(Field("draftCoat").GetValue(j),Is.EqualTo(5));
                Field("draftStyle").SetValue(j,3);
                Field("draftCoat").SetValue(j,2);
                Call(j,"ApplyPortrait");
                yield return null;
                j.Coat=j.Style=0;
                Call(j,"LoadPassenger");
                Assert.That(j.Style,Is.EqualTo(3));
                Assert.That(j.Coat,Is.EqualTo(2));
                Assert.That(j.Trip,Is.SameAs(trip));
                Assert.That(trip.Time,Is.EqualTo(before));
                Assert.That(j.CurrentTicket,Is.SameAs(ticket));
                var figure=(Commuter)Field("visitor").GetValue(j);
                var head=figure.Body.Find("Hips/Jacket/Head").GetComponent<MeshFilter>();
                Assert.That(head.sharedMesh.name,Is.EqualTo("Head • 3"));
                Assert.That(j.ThirdPerson);
                j.Show(Page.Ride);
                Assert.That(trip.Use(),Is.EqualTo(Action.Board));
                trip.Seated=true;
                foreach(int side in new[]{-1,1})
                {
                    trip.Feet.x=side*.988f;
                    trip.Yaw=37;
                    yield return null;
                    Assert.That(figure.Body.forward.x,Is.EqualTo(-side).Within(.001f));
                    Assert.That(trip.Yaw,Is.EqualTo(37));
                }
                j.Home();
                yield return null;
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                prefix.SetValue(j,original);
                PlayerPrefs.DeleteKey(temp+"Coat");
                PlayerPrefs.DeleteKey(temp+"PassengerStyle");
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator PillarKeepsHeadHeightAndRestoresThirdPerson()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var j=Object.FindAnyObjectByType<Journey>();
            j.Visit("M","大手町");
            j.ThirdPerson=true;
            var t=j.Trip;
            t.Yaw=0;
            t.Walk(Vector2.up,-1);
            t.Walk(Vector2.right,1.67f);
            t.Yaw=5;
            t.Pitch=1;
            j.Show(Page.Options);
            yield return null;
            yield return null;
            var figure=(Commuter)Field("visitor").GetValue(j);
            Assert.That(j.ThirdPerson);
            Assert.That(figure.Body.gameObject.activeSelf,Is.False);
            Assert.That(j.View.transform.position.y-t.Feet.y,Is.InRange(1.58f,1.64f));
            Assert.That(j.View.transform.forward.z,Is.GreaterThan(.95f));
            t.Yaw=0;
            t.Walk(Vector2.left,.28f);
            t.Walk(Vector2.up,2.9f);
            t.Yaw=16;
            yield return null;
            yield return null;
            Assert.That(figure.Body.gameObject.activeSelf);
            Assert.That(j.View.transform.position.y-t.Feet.y,Is.GreaterThan(1.7f));
            Assert.That(j.ThirdPerson);
            j.Home();
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AFullGroupSharesMeshesAndReusesTheSameJoints()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var j=Object.FindAnyObjectByType<Journey>();
            var root=new GameObject("Group test").transform;
            var people=new Commuter[16];
            try
            {
                for(int i=0;i<people.Length;i++)
                    people[i]=new Commuter(root,0x446666,i);
                var head=people[0].Body.Find("Hips/Jacket/Head").GetComponent<MeshFilter>();
                var initial=head.sharedMesh;
                var distinct=new System.Collections.Generic.HashSet<Mesh>();
                for(int s=0;s<6;s++)
                {
                    for(int i=0;i<people.Length;i++)
                    {
                        people[i].Dress(i%2==0?0x446666:0x884466,s);
                        people[i].Pose(new(i,0,0),i*10,i%2==0,i%2!=0,i%3==0);
                        Assert.That(people[i].Body.Find("Hips/Jacket/Head").GetComponent<MeshFilter>().sharedMesh,
                            Is.SameAs(head.sharedMesh));
                    }
                    distinct.Add(head.sharedMesh);
                    Assert.That(head.sharedMesh.vertexCount,Is.InRange(100,6000));
                    Assert.That(head.sharedMesh.bounds.size.y,Is.InRange(.21f,.42f));
                    yield return null;
                }
                Assert.That(distinct.Count,Is.EqualTo(6));
                people[0].Dress(0x448888,0);
                Assert.That(head.sharedMesh,Is.SameAs(initial));
                Assert.That(root.GetComponentsInChildren<MeshRenderer>().Length,Is.EqualTo(16*11));
                LogAssert.NoUnexpectedReceived();
            }
            finally{Object.Destroy(root.gameObject);}
        }
    }
}
