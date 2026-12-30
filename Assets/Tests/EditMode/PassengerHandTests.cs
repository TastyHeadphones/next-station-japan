using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class PassengerHandTests
    {
        // Inspect the generated sections before FinishMesh discards CPU data.
        static List<Vector3> Hand(int side,int style,bool reading,bool paper=false)
        {
            var g=new Geometry();
            var tailor=typeof(Geometry).Assembly.GetType("Shiosai.PassengerTailor");
            var method=tailor.GetMethod(paper?"PaperArm":reading?"ReadingArm":"Arm",BindingFlags.Static|BindingFlags.NonPublic);
            object[] args=reading?new object[]{g,side,0xdba17c,style}:new object[]{g,side,0xdba17c,style,false};
            method.Invoke(null,args);
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var vertices=(List<Vector3>)typeof(Geometry).GetField("positions",flags).GetValue(g);
            var colours=(List<Color32>)typeof(Geometry).GetField("colours",flags).GetValue(g);
            var normals=(List<Vector3>)typeof(Geometry).GetField("normals",flags).GetValue(g);
            var skin=new List<Vector3>();
            for(int i=0;i<colours.Count;i++)
                if(colours[i].a==Geometry.Cabin)
                {
                    Assert.That(normals[i].sqrMagnitude,Is.InRange(.999f,1.001f));
                    skin.Add(vertices[i]*1000);
                }
            return skin;
        }

        [TestCase(-1,false)]
        [TestCase(1,false)]
        [TestCase(-1,true)]
        [TestCase(1,true)]
        public void PalmAndThumbShareASingleClosedSurface(int side,bool reading)
        {
            var g=new Geometry();
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var tailor=typeof(Geometry).Assembly.GetType("Shiosai.PassengerTailor");
            tailor.GetMethod("Palm",BindingFlags.NonPublic|BindingFlags.Static)
                .Invoke(null,new object[]{g,side,0xdba17c,reading});
            var points=(List<Vector3>)typeof(Geometry).GetField("positions",flags).GetValue(g);
            var triangles=(List<int>)typeof(Geometry).GetField("triangles",flags).GetValue(g);
            var edges=new HashSet<(int,int)>();
            float volume=0;
            for(int i=0;i<triangles.Count;i+=3)
            {
                int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                Assert.IsTrue(edges.Add((a,b)) && edges.Add((b,c)) && edges.Add((c,a)));
                Vector3 normal=Vector3.Cross(points[b]-points[a],points[c]-points[a]);
                Assert.Greater(normal.magnitude,1e-7f,"Nondegenerate skin");
                volume+=Vector3.Dot(normal,points[a]-points[0])/6;
            }
            foreach(var edge in edges)Assert.IsTrue(edges.Contains((edge.Item2,edge.Item1)));
            // A disconnected thumb would add a second closed shell.
            Assert.AreEqual(2,points.Count-edges.Count/2+triangles.Count/3);
            Assert.That(volume,Is.InRange(.00016f,.00036f),"Outward winding on either hand");
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void ThumbAndFingersPinchOppositeFacesOfTheFoldedGuide(int side)
        {
            var points=Hand(side,0,true);
            Assert.AreEqual(Hand(side,0,false).Count,points.Count,"No extra mesh detail when reading");
            foreach(float breath in new[]{-1f,0,1f})
            {
                // Transform the actual skin into the paper frame. Include
                // both arm segments and the offset from the two grip pivots.
                var upper=Quaternion.Euler(-23+breath,0,side*9);
                var lower=upper*Quaternion.Euler(-91,side,-side*3);
                var wrist=new Vector3(side*192,0,0)+upper*new Vector3(0,-265,0);
                var grip=wrist+lower*new Vector3(0,-340,0);
                var page=Quaternion.Euler(-17-breath,0,0);
                float thumb=-100,forefinger=100;
                for(int i=0;i<points.Count;i++)
                {
                    var vertex=points[i];
                    var p=page*(wrist+lower*vertex-new Vector3(0,grip.y,grip.z))+new Vector3(0,-54,19);
                    float x=p.x*side;
                    if(x<150 || x>192 || p.y>3 || p.y< -49)continue;
                    float t=x/205;
                    float depth=32*(1-t)-7*Mathf.Sin(2*Mathf.PI*t)+3*Mathf.Abs(p.y)/116;
                    float gap=p.z-depth;
                    if(i<points.Count-4*(11*10+2))thumb=Mathf.Max(thumb,gap);
                    else forefinger=Mathf.Min(forefinger,gap);
                }
                Assert.That(thumb,Is.InRange(-4f,-.25f),"Thumb pad near the printed front");
                Assert.That(forefinger,Is.InRange(.25f,4f),"Fingers supporting the reverse");
            }
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void NewspaperPadsFollowTheFoldOnBothFaces(int side)
        {
            var points=Hand(side,0,true,true);
            const int finger=12*10+2;
            int first=points.Count-4*finger;
            float thumb=-100;
            float[] tips={100,100,100,100};
            for(int i=0;i<points.Count;i++)
            {
                var p=points[i];
                float x=211*side+p.x,y=p.z-92;
                if(Mathf.Abs(x)>189 || p.y> -318)continue;
                float a=x/190,b=y/248,t=Mathf.Abs(a);
                float depth=(1-t)*(35-5*t)+(5+8*b)*b*b-4*Mathf.Abs(b)+2.7f*Mathf.Sin(a*9+b*3);
                float gap=-358-p.y-depth;
                if(i<first)thumb=Mathf.Max(thumb,gap);
                else
                {
                    int digit=(i-first)/finger;
                    tips[digit]=Mathf.Min(tips[digit],gap);
                }
            }
            Assert.That(thumb,Is.InRange(-4f,.3f),"Opposed thumb");
            for(int i=0;i<4;i++)
                Assert.That(tips[i],Is.InRange(-1f,3f),"Finger "+i);
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void FreeFingersHaveDifferentReachAndCurlFromIndexToLittleFinger(int side)
        {
            for(int style=0;style<6;style++)
            {
                var points=Hand(side,style,false);
                // A fingertip ends at the centre of its final section.
                // Inspect the four closed ends, skipping the preceding thumb.
                const int finger=11*10+2;
                Vector3 Tip(int i)=>points[points.Count-1-(3-i)*finger];
                Assert.That(Tip(1).y,Is.LessThan(Tip(0).y-4));
                Assert.That(Tip(1).y,Is.LessThan(Tip(2).y-4));
                Assert.That(Tip(2).y,Is.LessThan(Tip(3).y-10));
                for(int i=1;i<4;i++)
                {
                    Assert.That(Tip(i).x*side,Is.LessThan(Tip(i-1).x*side-3));
                    Assert.That(Tip(i).z,Is.LessThan(Tip(i-1).z-15));
                }
            }
        }
    }
}
