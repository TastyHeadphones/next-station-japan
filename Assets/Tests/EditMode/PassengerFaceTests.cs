using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class PassengerFaceTests
    {
        sealed class Head : Geometry
        {
            public Head() => uv=new();
            public float AtlasRow(int vertex) => (1-uv[vertex].y)*1024;
        }

        [Test]
        public void LowerLipKeepsTheScaleAboveTheMouthOnBothAtlasesAndBothMeshes()
        {
            // The 512 px portraits have little chin below the lower lip.
            // Sampling that entire strip linearly stretches the lip down
            // the jaw, particularly on the local face with the red scarf.
            var build=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true).GetMethod("Build");
            var vertices=typeof(Geometry).GetField("positions",BindingFlags.NonPublic|BindingFlags.Instance);
            for(int style=0;style<6;style++)
            foreach(bool local in new[]{false,true})
            {
                Vector3 landmarks=default;
                foreach(bool far in new[]{false,true})
                {
                    var head=new Head();
                    build.Invoke(null,new object[]{head,style,true,local,far});
                    var positions=(List<Vector3>)vertices.GetValue(head);
                    float V(int y)
                    {
                        int index=positions.FindIndex(p=>Mathf.Abs(p.x)<.00001f &&
                            Mathf.Abs(p.y-y*.001f)<.00001f && p.z>.08f);
                        Assert.That(index,Is.GreaterThanOrEqualTo(0),$"Missing centre at {y} mm");
                        return head.AtlasRow(index)-512*(style/3);
                    }
                    float above=V(-33),mouth=V(-49),crease=V(-62);
                    string id=$"profile {style}, local={local}, far={far}";
                    Assert.That(mouth,Is.InRange(365f,420f),id);
                    Assert.That(crease,Is.LessThan(475f),id);
                    float scale=(crease-mouth)/13;
                    Assert.That(scale,Is.InRange(3f,4.5f),id);
                    Assert.That(scale/((mouth-above)/16),Is.InRange(.8f,1.25f),id);
                    var current=new Vector3(above,mouth,crease);
                    if(far)Assert.That(Vector3.Distance(landmarks,current),Is.LessThan(.01f),id);
                    else landmarks=current;
                }
            }
        }
    }
}
