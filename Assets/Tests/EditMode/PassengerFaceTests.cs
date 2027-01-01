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
            public float CombHeight(int vertex) => uv[vertex].y;
            public float CombAngle(int vertex) => uv[vertex].x;
        }

        [Test]
        public void EyebrowSettlesBetweenGlancesAndTheJawDoesNotJumpWhenRecycled()
        {
            var fn=typeof(Commuter).GetMethod("Settle",BindingFlags.Static|BindingFlags.NonPublic);
            var sample=(System.Func<double,int,bool,bool,Vector2>)fn.CreateDelegate(
                typeof(System.Func<double,int,bool,bool,Vector2>));
            foreach(int seed in new[]{0,5,19,27,81,127})
            {
                var last=sample(0,seed,false,false);
                int left=0,right=0,idle=0;
                for(int i=1;i<=480;i++)
                {
                    double time=i/30.0;
                    var rest=sample(time,seed,false,false);
                    var nap=sample(time,seed,false,true);
                    var read=sample(time,seed,true,false);
                    Assert.That(rest.y,Is.InRange(0,1));
                    Assert.AreEqual(0,nap.x);
                    Assert.AreEqual(0,read.x);
                    Assert.GreaterOrEqual(nap.y,.68f);
                    Assert.LessOrEqual(read.y,.58f);
                    Assert.Less(Mathf.Abs(rest.x-last.x),.22f);
                    Assert.Less(Mathf.Abs(rest.y-last.y),.032f);
                    Assert.AreEqual(rest,sample(time,seed,false,false));
                    if(rest.x<-.2f)left++;
                    if(rest.x>.2f)right++;
                    if(rest.x==0)idle++;
                    last=rest;
                }
                Assert.Greater(left,15);
                Assert.Greater(right,15);
                Assert.Greater(idle,120);
            }
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void NasalTipTurnsGraduallyAndLeavesTheDistantProfileIntact(int style)
        {
            var build=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true).GetMethod("Build");
            var field=typeof(Geometry).GetField("positions",BindingFlags.Instance|BindingFlags.NonPublic);
            foreach(bool local in new[]{false,true})
            {
                var head=new Head();
                build.Invoke(null,new object[]{head,style,true,local,false});
                var p=(List<Vector3>)field.GetValue(head);
                int Tip(float y)=>p.FindIndex(v=>Mathf.Abs(v.x)<.00001f &&
                    Mathf.Abs(v.y-y*.001f)<.00001f && v.z>.1f);
                int tip=Tip(-15),turn=Tip(-17.5f),baseRing=Tip(-20);
                Assert.GreaterOrEqual(Mathf.Min(tip,turn,baseRing),0);
                float drop=(p[tip].z-p[turn].z)*1000;
                float next=(p[turn].z-p[baseRing].z)*1000;
                Assert.That(drop,Is.InRange(.6f,1.6f));
                Assert.That(next,Is.InRange(1.8f,3.35f));
                Assert.That(head.AtlasRow(turn),Is.EqualTo(
                    (head.AtlasRow(tip)+head.AtlasRow(baseRing))*.5f).Within(.001f));
                // On the cheaper mesh the edge runs directly between
                // two unchanged landmarks. Limit the silhouette change.
                Assert.Less((next-drop)*.5f,1.15f);
                var far=new Head();
                build.Invoke(null,new object[]{far,style,true,local,true});
                var distant=(List<Vector3>)field.GetValue(far);
                Assert.IsTrue(distant.Contains(p[tip]));
                Assert.IsTrue(distant.Contains(p[baseRing]));
                Assert.IsFalse(distant.Contains(p[turn]));
            }
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void ProfileRoundsTheNoseAndStepsBackFromLowerLipToChin(int style)
        {
            var build=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true).GetMethod("Build");
            var vertices=typeof(Geometry).GetField("positions",BindingFlags.Instance|BindingFlags.NonPublic);
            foreach(bool local in new[]{false,true})
            {
                Vector3[] near=null;
                foreach(bool far in new[]{false,true})
                {
                    var head=new Head();
                    build.Invoke(null,new object[]{head,style,true,local,far});
                    var p=(List<Vector3>)vertices.GetValue(head);
                    Vector3 Centre(int y)
                    {
                        int index=p.FindIndex(q=>Mathf.Abs(q.x)<.00001f &&
                            Mathf.Abs(q.y-y*.001f)<.0001f && q.z>.068f);
                        Assert.GreaterOrEqual(index,0,"Missing midline at "+y);
                        return p[index]*1000;
                    }
                    var points=new[]{Centre(-15),Centre(-20),Centre(-27),Centre(-49),Centre(-62),Centre(-80)};
                    if(!far)near=points;
                    else CollectionAssert.AreEqual(near,points,"Keep the profile through a detail change");
                    float tip=points[0].z,baseOfNose=points[2].z;
                    Assert.That(tip-baseOfNose,Is.InRange(11f,19f));
                    Assert.That(tip-points[1].z,Is.InRange(2.5f,5f));
                    Assert.That(points[3].z-points[4].z,Is.InRange(3f,10f));
                    Assert.Greater(points[3].z-points[5].z,1f);
                    if(far)continue;
                    Assert.Greater(tip,Centre(-9).z);
                    Assert.Greater(Centre(-52).z,points[3].z);
                }
            }
        }

        [TestCase(0,false,false)]
        [TestCase(3,false,true)]
        [TestCase(1,true,false)]
        [TestCase(5,true,true)]
        public void LensesFillBothRimsWithoutBridgingTheNose(int style,bool local,bool round)
        {
            var type=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true);
            var build=type.GetMethod("Build");
            var lens=(Vector4)type.GetMethod("Lenses").Invoke(null,new object[]{style,local});
            var head=new Head();
            var panes=(int[])build.Invoke(null,new object[]{head,style,true,local,false});
            Assert.AreEqual(2*18*3,panes.Length);
            var vertices=(List<Vector3>)typeof(Geometry).GetField("positions",
                BindingFlags.NonPublic|BindingFlags.Instance).GetValue(head);
            float thickness=round?.00155f:.0027f;
            float area=0;
            for(int i=0;i<panes.Length;i+=3)
            {
                float side=i<panes.Length/2?-1:1;
                Vector3 Rim(int k)
                {
                    var p=vertices[panes[i+k]];
                    Assert.Greater(p.x*side,0);
                    float x=Mathf.Abs(p.x*side-lens.x)/(lens.y-thickness);
                    float y=Mathf.Abs(p.y-.016f)/(lens.z-thickness);
                    Assert.AreEqual(1,Mathf.Pow(x,lens.w)+Mathf.Pow(y,lens.w),.0001f);
                    Assert.AreEqual(.109f-.14f*Mathf.Abs(p.x),p.z,.00001f);
                    return p;
                }
                Vector3 a=Rim(0),b=Rim(1),c=Rim(2);
                float projected=Vector3.Cross(b-a,c-a).z;
                Assert.Greater(projected,0,"Folded pane");
                area+=projected*.5f;
            }
            Assert.That(area,Is.InRange(.0023f,.0026f));
            Assert.IsNull(build.Invoke(null,new object[]{new Head(),style,true,local,true}));
        }

        [TestCase(0,false)] [TestCase(3,false)]
        [TestCase(1,true)] [TestCase(5,true)]
        public void SpectacleTemplesFollowHeadWidthAndHookBehindTheEar(int style,bool local)
        {
            var type=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true);
            var lens=(Vector4)type.GetMethod("Lenses").Invoke(null,new object[]{style,local});
            foreach(bool far in new[]{false,true})
            {
                var head=new Head();
                type.GetMethod("Build").Invoke(null,new object[]{head,style,true,local,far});
                var p=(List<Vector3>)typeof(Geometry).GetField("positions",
                    BindingFlags.NonPublic|BindingFlags.Instance).GetValue(head);
                foreach(int side in new[]{-1,1})
                {
                    // Each half has three 20-point rim loops, a swept arm and a half bridge.
                    int start=p.Count-168+(side>0?84:0)+60;
                    Vector3 Centre(int i)=>(p[start+4*i]+p[start+4*i+2])*.5f;
                    Vector3 rim=Centre(0),hinge=Centre(1),rest=Centre(2),tip=Centre(3);
                    Assert.That(lens.x+lens.y-side*rim.x,Is.InRange(.001f,.0025f));
                    Assert.That(.109f-.14f*Mathf.Abs(rim.x)-rim.z,Is.InRange(.0005f,.0015f));
                    Assert.Greater(side*hinge.x,side*rim.x);
                    Assert.Greater(hinge.z,rest.z);
                    Assert.AreEqual(79*lens.x/32+.0058f,side*rest.x,.0001f);
                    Assert.That(rest.y,Is.InRange(.023f,.026f));
                    Assert.That(rest.z,Is.InRange(.003f,.007f));
                    Assert.Less(tip.z,-.020f);
                    Assert.Less(tip.y,rest.y-.01f);
                    Assert.Less(side*tip.x,side*rest.x);
                }
            }
        }

        [Test]
        public void AngleOfTheJawTurnsUnderTheEarInBothMeshes()
        {
            var build=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true).GetMethod("Build");
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            for(int cut=0;cut<12;cut++)
            {
                Vector3[] near=null;
                foreach(bool far in new[]{false,true})
                {
                    var head=new Head();
                    build.Invoke(null,new object[]{head,cut%6,true,cut>=6,far});
                    var points=(List<Vector3>)typeof(Geometry).GetField("positions",flags).GetValue(head);
                    var colours=(List<Color32>)typeof(Geometry).GetField("colours",flags).GetValue(head);
                    Vector3 Edge(int height)
                    {
                        Vector3 edge=default;
                        for(int i=0;colours[i].a==43;i++)
                        {
                            var p=points[i]*1000;
                            if(Mathf.Abs(p.y-height)<.1f && p.x>edge.x)edge=p;
                        }
                        Assert.Greater(edge.x,40);
                        return edge;
                    }
                    var ramus=Edge(-49);
                    var angle=Edge(-62);
                    var chin=Edge(-80);
                    Assert.Less(Mathf.Abs(ramus.z-angle.z),6);
                    Assert.Greater(angle.x-chin.x,11);
                    Assert.Greater(chin.z-angle.z,19);
                    if(!far)near=new[]{ramus,angle,chin};
                    else CollectionAssert.AreEqual(near,new[]{ramus,angle,chin});
                }
            }
        }

        [Test]
        public void EarCartilageHasAReturnAndOrbitFollowsBothPortraitSheets()
        {
            var type=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true);
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            for(int style=0;style<6;style++)
            foreach(bool local in new[]{false,true})
            {
                var head=new Head();
                type.GetMethod("Build").Invoke(null,new object[]{head,style,true,local,false});
                var orbit=(Vector4)type.GetMethod("Orbit").Invoke(null,new object[]{style,local});
                var p=(List<Vector3>)typeof(Geometry).GetField("positions",flags).GetValue(head);
                var c=(List<Color32>)typeof(Geometry).GetField("colours",flags).GetValue(head);
                int first=c.FindIndex(q=>q.a==Geometry.Cabin);
                Assert.Greater(first,0);
                foreach(int side in new[]{-1,1})
                {
                    const int n=24;
                    int ear=first+(side>0?7*n+1:0);
                    // The bowl clears the temple. At the front the rim meets
                    // the skin without disappearing halfway down its edge.
                    float temple=79*orbit.x/32;
                    int back=side>0?0:n/2,front=n/2-back;
                    Assert.That(p[ear+7*n].x*side-temple,Is.InRange(.00044f,.00062f));
                    Assert.That(p[ear+4*n+front].x*side-temple,Is.InRange(.0014f,.0043f));
                    float groove=p[ear+2*n+back].x*side;
                    Assert.Greater(p[ear+n+back].x*side-groove,.0016f);
                    Assert.Greater(p[ear+4*n+back].x*side-groove,.0045f);
                    Assert.Greater(p[ear+4*n+3*n/4].y-p[ear+4*n+n/4].y,.053f);
                    for(int j=0;j<n;j++)
                    {
                        int rim=ear+4*n+j;
                        Assert.Greater(side*(p[rim].x-p[rim+n].x),.001f);
                        Assert.That(Vector3.Distance(p[rim],p[rim+n]),Is.InRange(.001f,.009f));
                        Assert.Greater(side*(p[rim].x-p[rim+2*n].x),.011f);
                        Assert.Less(side*(p[rim].x-p[rim-2*n].x),.012f);
                    }
                    Assert.IsTrue(p.Exists(v=>v.z>.075f && Mathf.Abs(v.x-side*orbit.x)<.0006f &&
                        Mathf.Abs(v.y-.018f)<.0003f));
                }
            }
        }

        [Test]
        public void SculptedLidsLeaveTheCorneaInPlaceAtBothDetailLevels()
        {
            var build=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true).GetMethod("Build");
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var vertices=typeof(Geometry).GetField("positions",flags);
            var colour=typeof(Geometry).GetField("colours",flags);
            for(int style=0;style<6;style++)
            foreach(bool local in new[]{false,true})
            {
                var iris=new Vector3[2];
                foreach(bool far in new[]{false,true})
                {
                    var head=new Head();
                    build.Invoke(null,new object[]{head,style,true,local,far});
                    var p=(List<Vector3>)vertices.GetValue(head);
                    var c=(List<Color32>)colour.GetValue(head);
                    foreach(int side in new[]{-1,1})
                    {
                        // Find the physical surface under the shader's
                        // blink centre, excluding glasses and hair.
                        Vector3 At(float y)
                        {
                            float best=.003f;
                            Vector3 result=default;
                            for(int i=0;i<p.Count;i++)
                            {
                                if(c[i].a!=43 || p[i].z<.075f)continue;
                                float d=Vector2.Distance(new(p[i].x,p[i].y),new(side*.032f,y));
                                if(d<best){best=d;result=p[i];}
                            }
                            Assert.That(result.z,Is.GreaterThan(.075f));
                            return result;
                        }
                        int eye=side<0?0:1;
                        var centre=At(.018f);
                        if(far)
                        {
                            Assert.Less(Vector3.Distance(iris[eye],centre),.0001f);
                            continue;
                        }
                        iris[eye]=centre;
                        Assert.Less(Mathf.Abs(centre.y-.018f),.0003f);
                        var upper=At(.021f);
                        var lower=At(.015f);
                        Assert.That(upper.z-At(.024f).z,Is.InRange(.001f,.004f));
                        var fold=At(.012f);
                        Assert.That(lower.z-fold.z,Is.InRange(.0004f,.003f));
                        // High cheeks bring the lower rim almost flush with
                        // the cornea. Measure projection from the fold and
                        // still require the globe to stand proud of the rim.
                        Assert.That(centre.z-fold.z,Is.InRange(.0007f,.0015f));
                        Assert.That(centre.z-lower.z,Is.GreaterThan(0f).And.LessThan(.001f));
                        Assert.Less(lower.y,centre.y);
                        Assert.Greater(upper.y,centre.y);
                    }
                }
            }
        }

        [Test]
        public void ForeheadRetainsTextureAboveTheBrowAndFineEndsClearTheFrames()
        {
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var build=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true).GetMethod("Build");
            var points=typeof(Geometry).GetField("positions",flags);
            var colours=typeof(Geometry).GetField("colours",flags);
            for(int style=0;style<6;style++)
            foreach(bool local in new[]{false,true})
            foreach(bool far in new[]{false,true})
            {
                var head=new Head();
                build.Invoke(null,new object[]{head,style,true,local,far});
                var p=(List<Vector3>)points.GetValue(head);
                var c=(List<Color32>)colours.GetValue(head);
                float Row(float y)
                {
                    int i=p.FindIndex(q=>Mathf.Abs(q.x)<.00001f && Mathf.Abs(q.y-y)<.0001f && q.z>.064f);
                    Assert.GreaterOrEqual(i,0);
                    return head.AtlasRow(i)-512*(style/3);
                }
                float middle=Row(.063f);
                Assert.That(middle,Is.GreaterThan(Row(.080f)+5));
                Assert.That(middle,Is.LessThan(Row(far?.018f:.047f)-5));
                if(far)continue;
                int start=c.FindLastIndex(q=>q.a==40)+1-30*10-16*8;
                for(int i=start;i<start+16*8;i+=8)
                {
                    float tip=Vector3.Distance(p[i],p[i+1]);
                    float root=Vector3.Distance(p[i+4],p[i+5]);
                    Assert.That(tip,Is.InRange(.00008f,.00024f));
                    Assert.Greater(root,tip*4);
                    Assert.That(p[i+6].y,Is.GreaterThan(p[i].y));
                    if(Mathf.Abs(p[i].x)<.051f)Assert.GreaterOrEqual(p[i].y,.040f);
                }
            }
        }

        [TestCase(1)]
        [TestCase(4)]
        [TestCase(7)]
        [TestCase(10)]
        public void BobClearsEyeAndCheekInProfile(int cut)
        {
            // Slice triangles in head space. Testing only vertices misses
            // a broad lock crossing the eye between two rings of the cut.
            var build=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true).GetMethod("Build");
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            foreach(bool far in new[]{false,true})
            {
                var head=new Head();
                build.Invoke(null,new object[]{head,cut%6,true,cut>=6,far});
                var p=(List<Vector3>)typeof(Geometry).GetField("positions",flags).GetValue(head);
                var c=(List<Color32>)typeof(Geometry).GetField("colours",flags).GetValue(head);
                var index=(List<int>)typeof(Geometry).GetField("triangles",flags).GetValue(head);
                foreach(int side in new[]{-1,1})
                foreach(float height in new[]{.018f,-.018f})
                {
                    float leading=float.NegativeInfinity;
                    for(int i=0;i<index.Count;i+=3)
                    {
                        if(c[index[i]].a!=40)continue;
                        for(int j=0;j<3;j++)
                        {
                            Vector3 a=p[index[i+j]],b=p[index[i+(j+1)%3]];
                            if((a.y<height)==(b.y<height))continue;
                            var q=Vector3.Lerp(a,b,(height-a.y)/(b.y-a.y));
                            if(q.x*side>.05f)leading=Mathf.Max(leading,q.z);
                        }
                    }
                    string id=$"cut {cut}, far={far}, side={side}, height={height}";
                    // The swept side of cut 7 finishes behind the ear.
                    Assert.That(leading,Is.InRange(-.109f,height>0?.069f:.059f),id);
                }
            }
        }

        [Test]
        public void OnlyCloseHairUsesTaperedTipsAndEveryTipMeetsItsLock()
        {
            var build=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true).GetMethod("Build");
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var vertices=typeof(Geometry).GetField("positions",flags);
            var colour=typeof(Geometry).GetField("colours",flags);
            for(int style=0;style<6;style++)
            foreach(bool local in new[]{false,true})
            foreach(bool far in new[]{false,true})
            {
                var head=new Head();
                build.Invoke(null,new object[]{head,style,true,local,far});
                var p=(List<Vector3>)vertices.GetValue(head);
                var c=(List<Color32>)colour.GetValue(head);
                int tips=0;
                var triangles=(List<int>)typeof(Geometry).GetField("triangles",flags).GetValue(head);
                var edges=new HashSet<(int,int)>();
                for(int j=0;j<triangles.Count;j+=3)
                for(int k=0;k<3;k++)
                {
                    int a=triangles[j+k],b=triangles[j+(k+1)%3];
                    edges.Add((Mathf.Min(a,b),Mathf.Max(a,b)));
                }
                for(int i=0;i<p.Count;i++)
                {
                    if(head.CombHeight(i)>=0)continue;
                    // Two independently tapered pairs per section. A
                    // triangle across the gap would restore the wedge.
                    Assert.AreEqual(40,c[i].a);
                    Assert.AreEqual(40,c[i+4].a);
                    Assert.AreEqual(0f,head.CombHeight(i+4));
                    Assert.Less(Vector3.Distance(p[i],p[i+4]),.03f);
                    if(tips%2==0)
                    {
                        Assert.Less(Vector3.Distance(p[i],p[i+1]),.2f*Vector3.Distance(p[i+4],p[i+5]));
                        Assert.Greater(Vector3.Distance(p[i],p[i+1]),.00002f);
                        Assert.IsTrue(edges.Contains((i,i+1)));
                    }
                    if(tips%4==0)
                    {
                        Assert.Greater(Vector3.Distance(p[i],p[i+3]),.0001f);
                        for(int row=0;row<4;row++)
                        {
                            int first=i+4*row;
                            for(int k=0;k<4;k++)
                            {
                                if(k<2)
                                {
                                    Assert.IsFalse(edges.Contains((first+k,first+2)));
                                    Assert.IsFalse(edges.Contains((first+k,first+3)));
                                }
                                if(row<3)Assert.IsTrue(edges.Contains((first+k,first+4+k)));
                                else Assert.IsTrue(edges.Contains((first+k,i+16)));
                            }
                        }
                    }
                    tips++;
                }
                Assert.AreEqual(far?0:104*4,tips,$"profile {style}, local={local}, far={far}");
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void RecedingHairlineClosesIntoTheForeheadAtBothDetailLevels(bool far)
        {
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var build=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true).GetMethod("Build");
            var head=new Head();
            build.Invoke(null,new object[]{head,3,true,true,far});
            var p=(List<Vector3>)typeof(Geometry).GetField("positions",flags).GetValue(head);
            var c=(List<Color32>)typeof(Geometry).GetField("colours",flags).GetValue(head);
            int start=c.FindIndex(q=>q.a==40),count=far?36:104;
            for(int j=-1;j<=1;j++)
            {
                int i=start+(j+count)%count;
                var lip=p[i+count];
                Assert.Greater(lip.z-p[i].z,.009f);
                Assert.That(p[i].y-lip.y,Is.InRange(0f,.004f));
            }
        }

        [Test]
        public void CloseCutsFollowTheirOwnCombAndCarryContactOntoTheTemples()
        {
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var build=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true).GetMethod("Build");
            var stream=typeof(Geometry).GetField("groom",flags);
            for(int cut=0;cut<12;cut++)
            {
                var distant=new Head();
                build.Invoke(null,new object[]{distant,cut%6,true,cut>=6,true});
                Assert.IsNull(stream.GetValue(distant));
                var head=new Head();
                build.Invoke(null,new object[]{head,cut%6,true,cut>=6,false});
                var data=(Vector3[])stream.GetValue(head);
                var p=(List<Vector3>)typeof(Geometry).GetField("positions",flags).GetValue(head);
                var c=(List<Color32>)typeof(Geometry).GetField("colours",flags).GetValue(head);
                int start=c.FindIndex(q=>q.a==40);
                Assert.AreEqual(p.Count,data.Length);
                int contacts=0;
                for(int i=0;i<start;i++)
                {
                    if(c[i].a!=43)continue;
                    Assert.That(data[i].x,Is.InRange(0f,1f));
                    Assert.That(data[i].y,Is.InRange(-1.001f,1.001f));
                    Assert.AreEqual(cut%6==3?1:0,data[i].z);
                    if(p[i].y>.03f && p[i].z>.02f && data[i].x>.25f)contacts++;
                }
                Assert.Greater(contacts,3,$"Missing roots on cut {cut}");
                const int width=104;
                for(int r=1;r<=11;r++)
                {
                    int seam=start+r*width+width/2;
                    Assert.AreEqual(data[seam],data[start+12*width+r]);
                    for(int j=start+r*width;j<start+(r+1)*width;j++)
                    {
                        var turn=p[r==11?j:j+width]-p[r==1?j:j-width];
                        Assert.Greater(Vector3.Dot(turn.normalized,data[j]),.999f);
                    }
                }
            }
        }

        [Test]
        public void CrownSoftensASectionAcrossTheWrapWithoutMovingTheHairline()
        {
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            const int count=24,rows=8;
            var head=new Head();
            var p=(List<Vector3>)typeof(Geometry).GetField("positions",flags).GetValue(head);
            p.Add(new Vector3(7,2,1));
            for(int row=0;row<=rows;row++)
            for(int i=0;i<count;i++)
            {
                float a=i*Mathf.PI*2/count;
                float r=i==0 && row==4?95:80;
                p.Add(new Vector3(Mathf.Sin(a)*r,12*row,Mathf.Cos(a)*r-8));
            }
            var before=p.ToArray();
            typeof(Geometry).GetMethod("RoundCrown",flags).Invoke(head,new object[]{1,count,rows});
            for(int j=0;j<p.Count;j++)
                if(j<1+count*2 || j>=1+rows*count)Assert.AreEqual(before[j],p[j]);
            int seam=1+count*4;
            Assert.That(p[seam].z,Is.InRange(65f,79f));
            Assert.AreEqual(p[seam+1].z,p[seam+count-1].z,.0001f);
            Assert.AreEqual(p[seam+1].x,-p[seam+count-1].x,.0001f);
        }

        [Test]
        public void RearCombWrapsWithoutADarkJoinAndLooseEndsMeetTheCut()
        {
            var build=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true).GetMethod("Build");
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            for(int cut=0;cut<12;cut++)
            {
                var head=new Head();
                build.Invoke(null,new object[]{head,cut%6,true,cut>=6,false});
                List<T> Mesh<T>(string field)=>(List<T>)typeof(Geometry).GetField(field,flags).GetValue(head);
                var p=Mesh<Vector3>("positions");
                var n=Mesh<Vector3>("normals");
                var c=Mesh<Color32>("colours");
                var triangles=Mesh<int>("triangles");
                const int columns=104,rows=12;
                int cap=c.FindIndex(q=>q.a==40),wrap=cap+rows*columns;
                for(int row=0;row<rows;row++)
                {
                    int seam=cap+row*columns+columns/2;
                    Assert.AreEqual(p[seam],p[wrap+row]);
                    Assert.AreEqual(n[seam],n[wrap+row]);
                    Assert.That(head.CombAngle(wrap+row)-head.CombAngle(seam),
                        Is.EqualTo(Mathf.PI*2).Within(.0001f));
                }
                for(int j=0;j<triangles.Count;j+=3)
                {
                    int a=triangles[j],b=triangles[j+1],d=triangles[j+2];
                    if(a<cap || a>=wrap+rows || b<cap || b>=wrap+rows || d<cap || d>=wrap+rows)continue;
                    Assert.Less(Mathf.Abs(head.CombAngle(a)-head.CombAngle(b)),.061f);
                    Assert.Less(Mathf.Abs(head.CombAngle(a)-head.CombAngle(d)),.061f);
                }
                int last=c.FindLastIndex(q=>q.a==40);
                for(int k=last-30*10+1;k<last;k+=10)
                {
                    Assert.Less(Vector3.Distance(p[k],p[k+1]),.00016f);
                    Assert.Greater(Vector3.Distance(p[k+4],p[k+5]),.0007f);
                    var anchor=(p[k+8]+p[k+9])*.5f;
                    float nearest=1;
                    for(int j=cap+columns*3;j<cap+columns*4-1;j++)
                    {
                        var segment=p[j+1]-p[j];
                        float t=Mathf.Clamp01(Vector3.Dot(anchor-p[j],segment)/Mathf.Max(1e-12f,segment.sqrMagnitude));
                        nearest=Mathf.Min(nearest,(p[j]+t*segment-anchor).magnitude);
                    }
                    Assert.LessOrEqual(nearest,.00201f);
                }
            }
        }

        [Test]
        public void LongLocksTurnBackIntoTheCapAndStayNearTheScalp()
        {
            var build=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true).GetMethod("Build");
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var vertices=typeof(Geometry).GetField("positions",flags);
            var colour=typeof(Geometry).GetField("colours",flags);
            for(int style=0;style<6;style++)
            foreach(bool local in new[]{false,true})
            {
                var head=new Head();
                build.Invoke(null,new object[]{head,style,true,local,false});
                var p=(List<Vector3>)vertices.GetValue(head);
                var c=(List<Color32>)colour.GetValue(head);
                const int sections=104,rows=12;
                int cap=c.FindIndex(q=>q.a==40);
                int first=cap+sections*rows+rows+2+sections*(4*4+1);
                int last=c.FindLastIndex(q=>q.a==40)-16*8-30*10;
                string id=$"profile {style}, local={local}";
                const int perLock=14;
                Assert.AreEqual(sections/2*perLock,last-first+1,id);
                int bends=0,ends=0;
                for(int lockStart=first;lockStart<=last;lockStart+=perLock)
                for(int course=0;course<6;course++)
                {
                    int i=lockStart+(course==0?0:course==5?13:course*3-1);
                    if(course>0)Assert.Greater(head.CombHeight(i),head.CombHeight(i-(course is 1 or 5?2:3)),id);
                    int row=1+Mathf.RoundToInt(head.CombHeight(i)*11);
                    float nearest=float.PositiveInfinity;
                    for(int j=0;j<sections;j++)
                    {
                        int ring=cap+sections*row;
                        var a=p[ring+j];
                        var edge=p[ring+(j+1)%sections]-a;
                        float u=Mathf.Clamp01(Vector3.Dot(p[i]-a,edge)/Mathf.Max(edge.sqrMagnitude,1e-12f));
                        nearest=Mathf.Min(nearest,(p[i]-a-edge*u).magnitude);
                    }
                    Assert.Less(nearest,.009f,id);
                    if(nearest>.0016f)bends++;
                    if(course==5)
                    {
                        Assert.Less(nearest,.0012f,id);
                        ends++;
                    }
                }
                Assert.AreEqual(sections/2,ends,id);
                Assert.Greater(bends,5,id);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EarReturnSharesTempleLightingWithoutFlatteningTheExposedRim(bool local)
        {
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var build=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead",true).GetMethod("Build");
            for(int style=0;style<6;style++)
            {
                var head=new Head();
                build.Invoke(null,new object[]{head,style,true,local,false});
                List<T> Mesh<T>(string field)=>(List<T>)typeof(Geometry).GetField(field,flags).GetValue(head);
                var n=Mesh<Vector3>("normals");
                var c=Mesh<Color32>("colours");
                int ear=c.FindIndex(q=>q.a==Geometry.Cabin);
                foreach(int side in new[]{-1,1})
                {
                    const int samples=24;
                    int rim=ear+(side==1?7*samples+1+samples/2:0)+4*samples;
                    Assert.Greater(n[rim].x*side,.32f);
                    Assert.Greater(n[rim+2*samples].x*side,.92f);
                    int rear=rim-side*samples/2;
                    Assert.Less(n[rear+2*samples].x*side,.65f);
                    Assert.Greater(Vector3.Angle(n[rim+2*samples],n[rear+2*samples]),45f);
                }
            }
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
