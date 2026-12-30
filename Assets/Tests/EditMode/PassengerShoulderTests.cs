using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class PassengerShoulderTests
    {
        sealed class Facing : Geometry
        {
            public Facing()=>uv=new();
            public Vector2 Grain(int index)=>uv[index];
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void CoatFacingsMeasureFromTheOuterEdgeOnBothSides(int style)
        {
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var g=new Facing();
            typeof(Geometry).Assembly.GetType("Shiosai.PassengerTailor",true)
                .GetMethod("Jacket",BindingFlags.NonPublic|BindingFlags.Static)
                .Invoke(null,new object[]{g,style,0xca9066});
            var vertices=(List<Vector3>)typeof(Geometry).GetField("positions",flags).GetValue(g);
            var colours=(List<Color32>)typeof(Geometry).GetField("colours",flags).GetValue(g);
            var triangles=(List<int>)typeof(Geometry).GetField("triangles",flags).GetValue(g);
            int left=0,right=0;
            for(int j=0;j<triangles.Count;j+=3)
            {
                int a=triangles[j];
                if(g.Grain(a).y!=-2)continue;
                for(int side=0;side<3;side++)
                {
                    int v=triangles[j+side];
                    Assert.AreEqual(9,colours[v].a);
                    Assert.AreEqual(-2,g.Grain(v).y);
                    Assert.That(g.Grain(v).x,Is.InRange(0f,120f));
                    if(g.Grain(v).x<=0)continue;
                    if(vertices[v].x<0)left++;
                    if(vertices[v].x>0)right++;
                    int w=triangles[j+(side+1)%3];
                    if(Mathf.Abs(vertices[v].y-vertices[w].y)>.00001f)continue;
                    float edge=1000*Mathf.Abs(vertices[v].x)+g.Grain(v).x;
                    Assert.AreEqual(edge,1000*Mathf.Abs(vertices[w].x)+g.Grain(w).x,.001f);
                }
            }
            Assert.Greater(left,300);
            Assert.Greater(right,300);
        }

        [TestCase(1)] [TestCase(4)]
        public void ScarfBordersStayOnBothSidesOfTheTurnedHem(int style)
        {
            var coat=new Cloth("Jacket",style,0xca9066);
            int outer=0,inner=0;
            var edge=new Dictionary<Vector3,Vector2>();
            int joined=0;
            for(int i=0;i<coat.Count;i++)
            {
                var uv=coat.Pattern.Grain(i);
                if(uv.y<200)continue;
                bool front=uv.y>=400;
                if(front)outer++;else inner++;
                float h=uv.y-(front?400:200);
                Assert.That(h,Is.InRange(0,155));
                Assert.That(uv.x,Is.InRange(0,.5f));
                // Each turned edge is made with its own normals. The
                // colour and shadow passes must move both copies together.
                if(uv.x>0)continue;
                var v=coat.Point(i);
                if(edge.TryGetValue(v,out var other))
                {
                    Assert.AreEqual(other,uv);
                    joined++;
                }
                else edge.Add(v,uv);
            }
            Assert.AreEqual(6*(11+4),outer);
            Assert.AreEqual(4*(10+4),inner);
            Assert.AreEqual((6+4)*2,joined);
        }

        // Inspect the actual indexed cloth before its CPU copy is released.
        sealed class Cloth
        {
            readonly List<Vector3> vertices;
            readonly List<int> triangles;
            readonly List<Color32> colours;
            public int Count=>vertices.Count;
            public Vector3 Point(int i)=>vertices[i];
            public Facing Pattern{get;}=new();

            public Cloth(string part,params object[] parameters)
            {
                var g=Pattern;
                var args=new List<object>{g};
                args.AddRange(parameters);
                typeof(Geometry).Assembly.GetType("Shiosai.PassengerTailor",true)
                    .GetMethod(part,BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,args.ToArray());
                const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
                vertices=(List<Vector3>)typeof(Geometry).GetField("positions",flags).GetValue(g);
                triangles=(List<int>)typeof(Geometry).GetField("triangles",flags).GetValue(g);
                colours=(List<Color32>)typeof(Geometry).GetField("colours",flags).GetValue(g);
            }

            // Read the outermost layer of the actual pattern at a fixed
            // point on the chest. All distances returned here are in mm.
            public float Front(int finish,float x,float y)
            {
                var sample=new Vector2(x,y);
                float front=float.NegativeInfinity;
                static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
                for(int j=0;j<triangles.Count;j+=3)
                {
                    if(colours[triangles[j]].a!=finish)continue;
                    Vector3 a=vertices[triangles[j]]*1000,b=vertices[triangles[j+1]]*1000,c=vertices[triangles[j+2]]*1000;
                    Vector2 u=b-a,v=c-a,delta=sample-(Vector2)a;
                    float area=Cross(u,v);
                    if(Mathf.Abs(area)<.0001f)continue;
                    float s=Cross(delta,v)/area,t=Cross(u,delta)/area;
                    if(s<-.0001f||t<-.0001f||s+t>1.0001f)continue;
                    front=Mathf.Max(front,a.z+(b.z-a.z)*s+(c.z-a.z)*t);
                }
                return front;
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

        [TestCase(0)] [TestCase(2)] [TestCase(3)] [TestCase(5)]
        public void StitchingFollowsTheCurvedStandWithoutASeamAtTheNape(int style)
        {
            var jacket=new Cloth("Jacket",style,0xca9066);
            int rim=0;
            float low=float.PositiveInfinity,high=float.NegativeInfinity;
            for(int i=0;i<jacket.Count;i++)
            {
                var uv=jacket.Pattern.Grain(i);
                if(uv.y!=1 || jacket.Point(i).y<.50f)continue;
                float height=jacket.Point(i).y;
                low=Mathf.Min(low,height);
                high=Mathf.Max(high,height);
                rim++;
                // The next two courses straddle the stitch line.
                var fold=jacket.Pattern.Grain(i+24);
                var lower=jacket.Pattern.Grain(i+48);
                Assert.Less(fold.y,5.3f);
                Assert.Greater(lower.y,5.3f);
                Assert.AreEqual(uv.x,lower.x,.001f);
                Assert.Less(Mathf.Abs(uv.x-jacket.Pattern.Grain(i+(rim==24?-23:1)).x),16f);
            }
            Assert.AreEqual(24,rim);
            Assert.That(high-low,Is.InRange(.035f,.042f));
        }

        [TestCase(0)] [TestCase(2)] [TestCase(3)] [TestCase(5)]
        public void PressedCollarFollowsTheStandAndBothPointsSlipUnderWool(int style)
        {
            var coat=new Cloth("Jacket",style,0xca9066);
            foreach(int side in new[]{-1,1})
            {
                var tip=Vector3.up;
                float roll=0;
                int rows=0;
                for(int i=0;i<coat.Count;i++)
                {
                    var p=coat.Point(i);
                    var grain=coat.Pattern.Grain(i);
                    if(p.x*side<=0 || grain.y!=-3)continue;
                    Assert.That(grain.x,Is.InRange(0f,55f));
                    if(grain.x>.001f)continue;
                    rows++;
                    roll=Mathf.Max(roll,p.y);
                    if(p.y<tip.y)tip=p;
                }
                Assert.That(rows,Is.GreaterThanOrEqualTo(8));
                Assert.That(roll,Is.InRange(.524f,.54f));
                Assert.That(tip.y,Is.InRange(.412f,.453f));
                // The hidden point mustn't float out through the jacket
                // or sink through the entire thickness of the chest.
                tip*=1000;
                Assert.That(coat.Front(9,tip.x,tip.y)-tip.z,Is.InRange(1f,18f));
                Assert.Greater(coat.Front(46,side*34,467)-coat.Front(9,side*34,467),3f);
            }
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(5)]
        public void TieDimpleIsModelledInTheSilkAndClearsTheShirt(int style)
        {
            var jacket=new Cloth("Jacket",style,0xca9066);
            float dimple=jacket.Front(47,0,464);
            Assert.That(dimple-jacket.Front(46,0,464),Is.InRange(2f,10f));
            foreach(int side in new[]{-1,1})
                Assert.That(jacket.Front(47,side*6,464)-dimple,Is.InRange(.7f,4f));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void TailoredLayersFitTheBodyBudgetWithEitherHandPose(int style)
        {
            const int skin=0xca9066,cloth=0x384351;
            int jacket=new Cloth("Jacket",style,skin).Count;
            var sleeve=new Cloth("Sleeve",style);
            int limb=sleeve.Count+new Cloth("Shin",cloth,style).Count+
                new Cloth("Trousers",cloth,style).Count;
            int left=new Cloth("Arm",-1,skin,style,false).Count;
            foreach(bool gripping in new[]{false,true})
            {
                var right=new Cloth("Arm",1,skin,style,gripping);
                Assert.That(jacket+limb*2+left+right.Count,Is.LessThan(10000));
                Assert.That(sleeve.Front(9,0,-265-52)-sleeve.Front(9,0,-265-67),Is.InRange(4f,10f),
                    "A shallow fold of wool over the inside of the elbow");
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
                foreach(int side in new[]{-1,1})
                {
                    float previous=sleeve.Reach(-.16f,side,Matrix4x4.identity);
                    // Sample continuously across the former joint and down to the cuff.
                    for(int mm=165;mm<=500;mm+=5)
                    {
                        float radius=sleeve.Reach(-mm*.001f,side,Matrix4x4.identity);
                        Assert.That(radius,Is.InRange(.044f,.061f));
                        Assert.That(Mathf.Abs(radius-previous),Is.LessThan(.0037f));
                        previous=radius;
                    }
                }
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void ObliqueSilhouetteRollsIntoTheSleeveDuringStrideAndMapReading(int style)
        {
            var coat=new Cloth("Jacket",style,0xca9066);
            var sleeve=new Cloth("Sleeve",style);
            foreach(int side in new[]{-1,1})
            {
                // A front view alone misses the projecting shelf behind
                // the arm. Measure the combined outline above the armpit
                // from a passing walker and a standing rider looking down.
                float Recess(float yaw,float pitch,Vector3 pivot,Quaternion arm,int top,int bottom)
                {
                    var view=Matrix4x4.Rotate(Quaternion.AngleAxis(pitch,Vector3.right)*
                        Quaternion.AngleAxis(-side*yaw,Vector3.up));
                    var lifted=view*Matrix4x4.TRS(pivot,arm,Vector3.one);
                    float peak=0,depth=0;
                    for(int mm=top;mm>=bottom;mm-=2)
                    {
                        float y=mm*.001f;
                        float reach=Mathf.Max(coat.Reach(y,side,view),sleeve.Reach(y,side,lifted));
                        Assert.That(reach,Is.InRange(.13f,.27f));
                        peak=Mathf.Max(peak,reach);
                        depth=Mathf.Max(depth,peak-reach);
                    }
                    return depth;
                }
                var stride=Recess(30,11,new(side*.2f,.425f,.028f),
                    Quaternion.Euler(-18,-4*side,9*side),423,390);
                var seated=Recess(50,22,new(side*.192f,.414f,.007f),
                    Quaternion.Euler(-23,0,9*side),370,321);
                Assert.That(stride,Is.LessThan(.0045f),"Outward step beneath the shoulder pad");
                Assert.That(seated,Is.LessThan(.008f),"Map reader seen from above");
            }
        }
    }
}
