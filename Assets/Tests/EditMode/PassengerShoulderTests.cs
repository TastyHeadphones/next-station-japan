using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class PassengerShoulderTests
    {
        // Inspect the actual indexed cloth before its CPU copy is released.
        sealed class Cloth
        {
            readonly List<Vector3> vertices;
            readonly List<int> triangles;
            readonly List<Color32> colours;

            public Cloth(string part,params object[] parameters)
            {
                var g=new Geometry();
                var args=new List<object>{g};
                args.AddRange(parameters);
                typeof(Geometry).Assembly.GetType("Shiosai.PassengerTailor",true)
                    .GetMethod(part,BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,args.ToArray());
                const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
                vertices=(List<Vector3>)typeof(Geometry).GetField("positions",flags).GetValue(g);
                triangles=(List<int>)typeof(Geometry).GetField("triangles",flags).GetValue(g);
                colours=(List<Color32>)typeof(Geometry).GetField("colours",flags).GetValue(g);
            }

            // Outermost intersection of the garment and a horizontal plane.
            // Sampling triangle edges avoids depending on a particular ring count.
            public float Reach(float y,int side,Matrix4x4 pose)
            {
                float result=float.NegativeInfinity;
                for(int i=0;i<triangles.Count;i++)
                {
                    int start=triangles[i];
                    if(colours[start].a!=9)continue;
                    int end=triangles[i%3==2?i-2:i+1];
                    Vector3 a=pose.MultiplyPoint3x4(vertices[start]),b=pose.MultiplyPoint3x4(vertices[end]);
                    if((a.y>=y)==(b.y>=y))continue;
                    float x=Mathf.Lerp(a.x,b.x,(y-a.y)/(b.y-a.y));
                    result=Mathf.Max(result,side*x);
                }
                return result;
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void SleeveHeadNestsUnderTheShoulderDuringAWalkingSwing(int style)
        {
            var jacket=new Cloth("Jacket",style,0xca9066);
            var sleeve=new Cloth("Sleeve",style);
            foreach(int side in new[]{-1,1})
            {
                float top=jacket.Reach(.46f,side,Matrix4x4.identity);
                float roll=jacket.Reach(.44f,side,Matrix4x4.identity);
                Assert.That(top,Is.InRange(.216f,.232f));
                Assert.That(roll-top,Is.InRange(.006f,.015f));
                foreach(float phase in new[]{-1f,-.5f,0,.5f,1f})
                {
                    // Full stride at the top of the breathing cycle in Commuter.
                    var pivot=new Vector3(side*.2f,.425f,.007f-.021f*phase);
                    var turn=Quaternion.Euler(2+20*phase,-4*side,9*side);
                    var pose=Matrix4x4.TRS(pivot,turn,Vector3.one);
                    // The cap may be completely below this plane. A second
                    // hump here used to extend past the jacket by over 2 cm.
                    Assert.That(sleeve.Reach(.46f,side,pose),Is.LessThanOrEqualTo(top+.002f));
                    Assert.That(sleeve.Reach(.44f,side,pose),Is.InRange(roll-.006f,roll+.017f));
                    Assert.That(sleeve.Reach(.405f,side,pose),Is.InRange(.244f,.266f));
                    Assert.That(sleeve.Reach(.405f,-side,pose),Is.GreaterThan(-.175f));
                }
            }
        }

        [Test]
        public void ElbowFoldsStayShallowAndMeetTheForearmAtTheJoint()
        {
            for(int style=0;style<6;style++)
            {
                var sleeve=new Cloth("Sleeve",style);
                var forearm=new Cloth("Arm",1,0xca9066,style,false);
                foreach(int side in new[]{-1,1})
                {
                    float previous=sleeve.Reach(-.16f,side,Matrix4x4.identity);
                    for(int mm=165;mm<=265;mm+=5)
                    {
                        float radius=sleeve.Reach(-mm*.001f,side,Matrix4x4.identity);
                        Assert.That(radius,Is.InRange(.044f,.061f));
                        Assert.That(Mathf.Abs(radius-previous),Is.LessThan(.0037f));
                        previous=radius;
                    }
                    float wrist=forearm.Reach(0,side,Matrix4x4.identity);
                    Assert.That(Mathf.Abs(wrist-previous),Is.LessThan(.006f));
                }
            }
        }
    }
}
