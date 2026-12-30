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
        public IEnumerator StrapRidersShiftWeightAndLookAroundWithoutSlidingTheirShoes()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var root=new GameObject("Standing stance test");
            try
            {
                var person=new Commuter(root.transform,0x382f31,0);
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                var pose=typeof(Commuter).GetMethod("HoldStrap",flags);
                var outfit=typeof(Commuter).GetMethod("Outfit",flags);
                typeof(Commuter).GetMethod("InSaloon",flags).Invoke(person,new object[]{true});
                var hips=person.Body.Find("Hips");
                var chest=hips.Find("Jacket");
                var head=chest.Find("Head");
                var free=System.Array.Find(person.Body.GetComponentsInChildren<MeshFilter>(),m=>m.name=="LeftHand").transform;
                var properties=new MaterialPropertyBlock();
                Vector3 Sole(int leg,float z)
                {
                    var shin=hips.GetChild(leg+1).Find("Shin");
                    shin.GetComponent<MeshRenderer>().GetPropertyBlock(properties);
                    var q=properties.GetVector("_Ankle");
                    return shin.TransformPoint(new Vector3(0,-.364f,0)+
                        new Quaternion(q.x,q.y,q.z,q.w)*new Vector3(0,-.09f,z));
                }
                var turns=new HashSet<int>();
                float high=-1,low=1;
                foreach(int side in new[]{-1,1})
                for(int key=0;key<10;key++)
                {
                    outfit.Invoke(person,new object[]{0x382f31,key%6,true,true});
                    Vector3 feet=new(.45f*side,0,-.133f*side);
                    var planted=new Vector3[4];
                    float min=1,max=-1;
                    Quaternion initial=default;
                    float glance=0;
                    for(int step=0;step<25;step++)
                    {
                        float tilt=.109f*Mathf.Sin(step*.51f);
                        Vector3 ring=new(.65f*side,2-.351f*Mathf.Cos(tilt),-.351f*Mathf.Sin(tilt));
                        pose.Invoke(person,new object[]{feet,side,ring,Vector3.right,step*.71,key});
                        Assert.Less(Vector3.Distance(person.RightGrip,ring),.001f);
                        for(int i=0;i<4;i++)
                        {
                            // Measure heel and toe after the shader's ankle correction.
                            var pt=Sole(i/2,i%2==0?-.05f:.17f);
                            if(step==0)planted[i]=pt;
                            Assert.That(pt.y,Is.EqualTo(.0135f).Within(.001f));
                            Assert.Less(Vector3.Distance(pt,planted[i]),.001f);
                        }
                        if(step==0)
                        {
                            initial=head.localRotation;
                            float angle=Vector3.SignedAngle(side*Vector3.forward,person.Body.forward,Vector3.up);
                            Assert.That(Mathf.Abs(angle),Is.InRange(15f,55f));
                            turns.Add(Mathf.RoundToInt(angle));
                            float lead=person.Body.InverseTransformPoint(planted[0]).z-
                                person.Body.InverseTransformPoint(planted[2]).z;
                            Assert.Greater(Mathf.Abs(lead),.10f);
                        }
                        min=Mathf.Min(min,hips.localPosition.x);
                        max=Mathf.Max(max,hips.localPosition.x);
                        glance=Mathf.Max(glance,Quaternion.Angle(initial,head.localRotation));
                        float palm=chest.InverseTransformPoint(free.TransformPoint(Vector3.down*.34f)).y;
                        high=Mathf.Max(high,palm);
                        low=Mathf.Min(low,palm);
                    }
                    Assert.Greater(max-min,.018f,"Weight transfer");
                    Assert.Greater(min*max,0,"Pelvis stays biased towards one supporting leg");
                    Assert.Greater(glance,5f,"Gaze changes while feet stay planted");
                }
                Assert.GreaterOrEqual(turns.Count,4);
                Assert.Greater(high-low,.15f,"Free hand positions");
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
