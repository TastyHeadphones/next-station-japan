using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class OtemachiPassageTests
    {
        // Inspect the actual quads in site coordinates before the hall is
        // uploaded. Include face centres so a spanning shutter cannot pass
        // the clearance test simply because its ends sit against the walls.
        [TestCase(1)]
        [TestCase(2)]
        public void FittingsLeaveTheTransferAndCameraPathsOpen(int level)
        {
            var game=typeof(OtemachiWalk).Assembly;
            var mesh=new Geometry();
            game.GetType("Shiosai.OtemachiStructure",true)
                .GetMethod("PassageFittings",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{mesh,level});
            var points=(List<Vector3>)typeof(Geometry)
                .GetField("positions",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(mesh);
            var halls=((List<Rect>[])game.GetType("Shiosai.OtemachiPlan",true)
                .GetField("Halls").GetValue(null))[level];

            bool Inside(float x,float z)
            {
                var sample=new Vector2(x,z);
                foreach(var r in halls)if(r.Contains(sample))return true;
                return false;
            }
            bool crossed=false,wall=false;
            void Check(Vector3 p)
            {
                if(level==2 && Mathf.Abs(p.x-254)<7.9f)
                    Assert.Fail($"Fitting inside the lowered Tōzai crossing at {p}");
                // The camera traces the hall with a 13 cm wall margin.
                bool inPath=Inside(p.x-.13f,p.z)&&Inside(p.x+.13f,p.z)&&
                            Inside(p.x,p.z-.13f)&&Inside(p.x,p.z+.13f);
                if(inPath)
                {
                    if(p.y<2.75f)Assert.Fail($"Blocked passage below the shutter at {p}");
                    crossed=true;
                }
                else if(p.y<2.15f)
                {
                    if(!Inside(p.x-.14f,p.z)&&!Inside(p.x+.14f,p.z)&&
                       !Inside(p.x,p.z-.14f)&&!Inside(p.x,p.z+.14f))
                        Assert.Fail($"Detached wall fitting at {p}");
                    wall=true;
                }
            }
            Vector3 sum=Vector3.zero;
            for(int i=0;i<points.Count;i++)
            {
                Check(points[i]);
                sum+=points[i];
                if(i%4!=3)continue;
                Check(sum*.25f);
                sum=Vector3.zero;
            }
            Assert.IsTrue(wall);
            Assert.AreEqual(level==1,crossed);
        }
    }
}
