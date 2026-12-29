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
