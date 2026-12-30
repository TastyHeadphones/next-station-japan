using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class PassengerTailorTests
    {
        [UnityTest]
        public IEnumerator LocalFacesAndGripsFollowTheHoopWithoutChangingPlayerAvatars()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var root=new GameObject("Strap test");
            try
            {
                var person=new Commuter(root.transform,0x382F31,0);
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                var outfit=typeof(Commuter).GetMethod("Outfit",flags);
                var pose=typeof(Commuter).GetMethod("HoldStrap",flags);
                var head=person.Body.Find("Hips/Jacket/Head").GetComponent<MeshFilter>();
                var hand=System.Array.Find(person.Body.GetComponentsInChildren<MeshFilter>(),m=>m.name=="RightHand");
                var original=head.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.AreEqual("Commuters",original.GetTexture("_Faces").name);
                for(int style=0;style<6;style++)
                {
                    outfit.Invoke(person,new object[]{0x382F31,style,true,true});
                    Assert.AreEqual("Straphangers",head.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_Faces").name);
                    Assert.AreEqual("LocalHead • "+style,head.sharedMesh.name);
                    Assert.AreEqual("Grip • "+style,hand.sharedMesh.name);
                    foreach(int side in new[]{-1,1})
                    for(int step=0;step<18;step++)
                    {
                        // Reconstruct the shader transform independently, at
                        // rest, under traction and during braking.
                        float pitch=step%3==0?0:step%3==1?.109f:-.109f;
                        float roll=step%2==0?.022f:-.022f;
                        float y=-.351f*Mathf.Cos(pitch);
                        var ring=new Vector3(.65f*side-y*Mathf.Sin(roll),2+y*Mathf.Cos(roll),5-.351f*Mathf.Sin(pitch));
                        var feet=new Vector3(.45f*side,0,5-.133f*side);
                        pose.Invoke(person,new object[]{feet,side,ring,new Vector3(Mathf.Cos(roll),Mathf.Sin(roll),0),
                            step*.777,11+style});
                        Assert.Less(Vector3.Distance(person.RightGrip,ring),.001f,$"style {style}, side {side}, step {step}");
                        Assert.Greater(Vector3.Dot(hand.transform.forward*side,new Vector3(Mathf.Cos(roll),Mathf.Sin(roll),0)),.9999f);
                        Assert.AreEqual(feet,person.Body.position);
                    }
                    person.Dress(0x382F31,style);
                    Assert.AreSame(original,head.GetComponent<MeshRenderer>().sharedMaterial);
                    Assert.AreEqual("Head • "+style,head.sharedMesh.name);
                    Assert.AreEqual("RightHand • "+style,hand.sharedMesh.name);
                }
            }
            finally{Object.Destroy(root);}
        }

        [UnityTest]
        public IEnumerator AllOutfitsShareTheirPatternsAndKeepFootAndGripPivots()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var root=new GameObject("Tailor test");
            try
            {
                var a=new Commuter(root.transform,0x383f52,0,true);
                var b=new Commuter(root.transform,0x836234,0,true);
                var parts=new HashSet<string>{"Jacket","Sleeve","LeftHand","RightHand","Leg","Shin"};
                var first=new Dictionary<string,Mesh>();
                for(int style=0;style<6;style++)
                {
                    a.Dress(0x383f52,style);
                    b.Dress(0x836234,style);
                    first.Clear();
                    foreach(var person in new[]{a,b})
                    {
                        int vertices=0,count=0;
                        foreach(var part in person.Body.GetComponentsInChildren<MeshFilter>(true))
                        {
                            if(!parts.Contains(part.name))continue;
                            count++;
                            var mesh=part.sharedMesh;
                            Assert.That(mesh.name,Is.EqualTo(part.name+" • "+style));
                            if(first.TryGetValue(part.name,out var pattern))Assert.That(mesh,Is.SameAs(pattern));
                            else first.Add(part.name,mesh);
                            Assert.That(mesh.subMeshCount,Is.EqualTo(1));
                            vertices+=mesh.vertexCount;
                            if(part.name=="Shin")
                            {
                                Assert.That(mesh.bounds.min.y,Is.EqualTo(-.454f).Within(.001f));
                                Assert.That(mesh.bounds.max.z,Is.EqualTo(.215f).Within(.002f));
                            }
                            if(part.name=="RightHand")
                            {
                                Assert.That(mesh.bounds.Contains(part.transform.InverseTransformPoint(person.RightGrip)));
                                Assert.That(mesh.bounds.min.y,Is.InRange(-.41f,-.38f));
                            }
                        }
                        Assert.That(count,Is.EqualTo(9));
                        Assert.That(first.Count,Is.EqualTo(parts.Count));
                        Assert.That(vertices,Is.LessThan(10000),"Drawn clothing vertices, both sides included");
                    }
                }
                LogAssert.NoUnexpectedReceived();
            }
            finally{Object.Destroy(root);}
        }
    }
}
