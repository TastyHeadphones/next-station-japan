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
        [Test]
        public void HairFollowsTheSamePartAtDistanceAndLeavesRoomForGlasses()
        {
            // Inspect the actual head before Geometry releases the CPU copy.
            const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var build=typeof(Geometry).Assembly.GetType("Shiosai.PassengerHead").GetMethod("Build");
            var positions=typeof(Geometry).GetField("positions",flags);
            var colours=typeof(Geometry).GetField("colours",flags);
            var hairlines=new HashSet<Vector3Int>();
            for(int style=0;style<6;style++)
            foreach(bool local in new[]{false,true})
            {
                Vector3[] Hair(bool far)
                {
                    var mesh=new Geometry();
                    build.Invoke(null,new object[]{mesh,style,true,local,far});
                    var points=(List<Vector3>)positions.GetValue(mesh);
                    var surface=(List<Color32>)colours.GetValue(mesh);
                    var hair=new List<Vector3>();
                    float crown=0,clearance=1;
                    for(int i=0;i<points.Count;i++)
                    {
                        if(surface[i].a!=40)continue;
                        var p=points[i];
                        hair.Add(p);
                        crown=Mathf.Max(crown,p.y);
                        if(Mathf.Abs(p.x)<.048f && p.z>.075f)clearance=Mathf.Min(clearance,p.y);
                    }
                    Assert.That(crown,Is.InRange(.130f,.168f));
                    Assert.That(clearance,Is.InRange(.036f,.102f),$"Brow {style}, local={local}, far={far}");
                    return hair.ToArray();
                }
                var near=Hair(false);
                var distant=Hair(true);
                // First outer ring, at the forehead and the two temples.
                for(int i=0;i<4;i++)
                    Assert.Less(Vector3.Distance(near[104+i*26],distant[36+i*9]),.005f);
                hairlines.Add(Vector3Int.RoundToInt(1000*near[104]));
            }
            Assert.AreEqual(12,hairlines.Count);
        }

        [UnityTest]
        public IEnumerator TurningAndSittingCarryTheCurrentHeadPoseIntoTheNeck()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var root=new GameObject("Neck test");
            try
            {
                var rider=new Commuter(root.transform,0x463f39,0);
                var torso=rider.Body.Find("Hips/Jacket");
                var head=torso.Find("Head");
                var skin=torso.GetComponent<MeshRenderer>();
                var block=new MaterialPropertyBlock();
                Assert.True(skin.sharedMaterial.HasProperty("_Neck"));
                float travel=0;
                var previous=Quaternion.identity;
                for(int i=0;i<96;i++)
                {
                    if(i%16==0)rider.Dress(0x463f39,i/16);
                    bool seated=i%16>=8;
                    rider.PoseAt(Vector3.zero,110,seated,!seated,3.25+i*.0625,23,seated?0:1.32f);
                    skin.GetPropertyBlock(block);
                    Vector4 q=block.GetVector("_Neck");
                    var actual=new Quaternion(q.x,q.y,q.z,q.w);
                    Assert.AreEqual(1,q.sqrMagnitude,.0001f);
                    Assert.Less(Quaternion.Angle(actual,head.localRotation),.06f);
                    travel+=Quaternion.Angle(actual,previous);
                    previous=actual;
                }
                Assert.Greater(travel,40);
            }
            finally { Object.Destroy(root); }
        }

        [UnityTest]
        public IEnumerator BriefcaseFollowsTheGripThroughStepsStopsAndPooling()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var root=new GameObject("Luggage");
            try
            {
                var rider=new Commuter(root.transform,0x382F31,0);
                var item=new GameObject("Handle").transform;
                item.SetParent(rider.Body,false);
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                var carrying=typeof(Commuter).GetProperty("Carrying",flags);
                var align=typeof(Commuter).GetMethod("CarryCase",flags);
                var walk=typeof(Commuter).GetMethod("PoseAlong",flags);
                var turn=typeof(Commuter).GetMethod("PoseTurn",flags);
                var hand=System.Array.Find(rider.Body.GetComponentsInChildren<MeshFilter>(),m=>m.name=="RightHand");
                var left=System.Array.Find(rider.Body.GetComponentsInChildren<MeshFilter>(),m=>m.name=="LeftHand");
                var start=new Vector3(4,0,-33);
                void Check()
                {
                    align.Invoke(rider,new object[]{item});
                    Assert.Less(Vector3.Distance(rider.RightGrip,item.position),.0001f);
                    Assert.Greater(Vector3.Dot(item.right,hand.transform.forward),.9999f);
                    Assert.Greater(Vector3.Dot(item.up,Vector3.up),.99f);
                    // The handle pitches with the wrist, within six degrees.
                    Assert.Less(Mathf.Abs(item.right.y),.105f);
                    foreach(float end in new[]{-.052f,.052f})
                        Assert.Less(Vector3.Distance(item.TransformPoint(end,0,0),
                            hand.transform.TransformPoint(0,-.34f,end)),.0001f);
                    // Neither bottom corner touches the platform or crosses
                    // the centreline through the passenger's legs.
                    foreach(int side in new[]{-1,1})
                    {
                        var corner=item.TransformPoint(side*.21f,-.374f,0);
                        Assert.Greater(corner.y,.06f);
                        Assert.Greater(rider.Body.InverseTransformPoint(corner).x,.16f);
                    }
                }
                for(int style=0;style<6;style++)
                {
                    rider.Dress(0x382F31,style);
                    var bare=hand.sharedMesh;
                    var empty=left.sharedMesh;
                    carrying.SetValue(rider,true);
                    var fitted=hand.sharedMesh;
                    Assert.AreEqual("Handle • "+style,fitted.name);
                    Assert.AreSame(empty,left.sharedMesh);
                    float min=0,max=0;
                    for(int i=0;i<=60;i++)
                    {
                        float t=i/30f;
                        walk.Invoke(rider,new object[]{start,53f,(double)t,style,t,1.24f,1f,0f});
                        Check();
                        float tilt=Vector3.Dot(item.up,rider.Body.forward);
                        min=Mathf.Min(min,tilt);max=Mathf.Max(max,tilt);
                        if(i%5==0)
                        {
                            var q=item.localRotation;
                            walk.Invoke(rider,new object[]{start,53f,(double)t+51,style,t,1.24f,1f,0f});
                            Check();
                            Assert.Greater(Mathf.Abs(Quaternion.Dot(item.localRotation,q)),.99999f);
                        }
                    }
                    Assert.Less(min,-.035f);
                    Assert.Greater(max,.035f);
                    for(int i=-10;i<=10;i++)
                    {
                        turn.Invoke(rider,new object[]{start,i*9f,5.7,style,i*.1f,0f});
                        Check();
                        rider.PoseOnSteps(start,12,3.7,style,(i+10)*.08f,.33f,.16f);
                        Check();
                    }
                    walk.Invoke(rider,new object[]{start,0f,13.0,style,.8f,1.24f,0f,0f});
                    Check();
                    Assert.Less(Vector3.Distance(item.up,Vector3.up),.0001f);
                    carrying.SetValue(rider,false);
                    Assert.AreSame(bare,hand.sharedMesh);
                    carrying.SetValue(rider,true);
                    Assert.AreSame(fitted,hand.sharedMesh);
                    carrying.SetValue(rider,false);
                }
                LogAssert.NoUnexpectedReceived();
            }
            finally {Object.Destroy(root);}
        }

        [UnityTest]
        public IEnumerator DistantResidentsShareLighterHeadsAndKeepTheirFacesAndGlasses()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var root=new GameObject("Background head test");
            try
            {
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                var outfit=typeof(Commuter).GetMethod("Outfit",flags);
                var detail=typeof(Commuter).GetMethod("Detail",flags);
                var resident=new Commuter(root.transform,0x232824,0);
                var other=new Commuter(root.transform,0x414247,1);
                MeshFilter Head(Commuter person)=>person.Body.Find("Hips/Jacket/Head").GetComponent<MeshFilter>();
                var head=Head(resident);
                var renderer=head.GetComponent<MeshRenderer>();
                void Distance(Commuter person,float metres)=>detail.Invoke(person,new object[]{metres*metres});
                var optics=new MaterialPropertyBlock();
                Vector4 Lens(MeshRenderer surface)
                {
                    surface.GetPropertyBlock(optics);
                    return optics.GetVector("_Lenses");
                }
                Distance(other,9);
                for(int style=0;style<6;style++)
                foreach(bool local in new[]{false,true})
                {
                    string name=(local?"LocalHead":"Head")+" • "+style;
                    int frames=(local?style is 1 or 5:style is 0 or 3)?168:0;
                    outfit.Invoke(resident,new object[]{0x232824,style,local,false});
                    var dims=Lens(renderer);
                    var orbit=optics.GetVector("_Orbit");
                    Assert.That(orbit.x,Is.InRange(.029f,.035f));
                    Assert.That(orbit.z,Is.InRange(.004f,.005f));
                    Assert.That(orbit.w,Is.InRange(.005f,.006f));
                    if(frames==0)Assert.AreEqual(Vector4.zero,dims);
                    else
                    {
                        bool round=local?style==5:style==3;
                        Assert.AreEqual(orbit.x,dims.x,.00001f);
                        Assert.AreEqual(round?.023f:.026f,dims.y,.00001f);
                        Assert.AreEqual(round?.020f:.017f,dims.z,.00001f);
                        Assert.AreEqual(round?2f:2f/.57f,dims.w,.00001f);
                    }
                    var near=head.sharedMesh;
                    Assert.AreEqual(name,near.name);
                    int slots=frames==0?1:2;
                    Assert.AreEqual(slots,near.subMeshCount);
                    Assert.AreEqual(slots,renderer.sharedMaterials.Length);
                    if(frames!=0)
                    {
                        var lens=renderer.sharedMaterials[1];
                        Assert.AreEqual("Showa/Spectacles",lens.shader.name);
                        Assert.IsTrue(lens.shader.isSupported);
                        Assert.GreaterOrEqual(lens.renderQueue,3000);
                        Assert.AreEqual(108,near.GetIndexCount(1));
                    }
                    const int outerLocks=52*(2+4*3);
                    const int earDetail=2*(7*24-5*16);
                    const int noseSection=36;
                    Assert.AreEqual(4754+noseSection+earDetail+outerLocks+16*8+frames,near.vertexCount);
                    Assert.Less(near.vertexCount,6000);
                    var fabric=renderer.sharedMaterial;
                    Assert.AreEqual(local?"Straphangers":"Commuters",fabric.GetTexture("_Faces").name);
                    Distance(resident,8);
                    Assert.AreSame(near,head.sharedMesh);
                    Distance(resident,8.01f);
                    var far=head.sharedMesh;
                    Assert.AreEqual("Far"+name,far.name);
                    Assert.AreEqual(834+frames,far.vertexCount);
                    Assert.AreEqual(1,far.subMeshCount);
                    Assert.AreEqual(1,renderer.sharedMaterials.Length);
                    Assert.Less(far.GetIndexCount(0)*3,near.GetIndexCount(0));
                    Assert.IsTrue(far.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0));
                    Assert.IsTrue(far.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal));
                    Assert.AreSame(fabric,renderer.sharedMaterial);
                    Assert.Less((far.bounds.min-near.bounds.min).magnitude,.024f);
                    Assert.Less((far.bounds.max-near.bounds.max).magnitude,.024f);
                    // Another slot is recycled while still far away. Changing
                    // profile and texture must retain the shared cheaper mesh.
                    outfit.Invoke(other,new object[]{0x414247,style,local,false});
                    Assert.AreSame(far,Head(other).sharedMesh);
                    Assert.AreEqual(dims,Lens(Head(other).GetComponent<MeshRenderer>()));
                    Distance(resident,6.5f);
                    Assert.AreSame(far,head.sharedMesh);
                    Distance(resident,6.49f);
                    Assert.AreSame(near,head.sharedMesh);
                    Assert.AreEqual(slots,renderer.sharedMaterials.Length);
                    Assert.AreEqual(dims,Lens(renderer));
                    Assert.AreSame(far,Head(other).sharedMesh);
                }
            }
            finally{Object.Destroy(root);}
        }

        [UnityTest]
        public IEnumerator MovingAnAvatarFarAwayKeepsTheFullPlayerAndPortraitMeshes()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var root=new GameObject("Player head test");
            try
            {
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                var peer=new Commuter(root.transform,0x232824,3);
                var studio=new Commuter(root.transform,0x232824,3,true);
                var head=peer.Body.Find("Hips/Jacket/Head").GetComponent<MeshFilter>();
                var near=head.sharedMesh;
                peer.Pose(new Vector3(31,0,-44),90,false,true);
                typeof(Commuter).GetMethod("Detail",flags).Invoke(studio,new object[]{400f});
                Assert.AreEqual("Head • 3",near.name);
                Assert.AreSame(near,head.sharedMesh);
                Assert.AreSame(near,studio.Body.Find("Hips/Jacket/Head").GetComponent<MeshFilter>().sharedMesh);
            }
            finally{Object.Destroy(root);}
        }

        // The jacket sleeve ends 241 mm along the live forearm. Test
        // the actual mesh extent and uploaded swing against a point
        // attached to the wrist, including after late pose overrides.
        static void CheckCuffs(Commuter rider,MaterialPropertyBlock block)
        {
            var coat=rider.Body.Find("Hips/Jacket");
            for(int i=0;i<2;i++)
            {
                var sleeve=coat.GetChild(1+i);
                var wrist=sleeve.GetChild(0);
                var renderer=sleeve.GetComponent<MeshRenderer>();
                renderer.GetPropertyBlock(block);
                var q=block.GetVector("_Elbow");
                Assert.AreEqual(1,q.magnitude,.0001f);
                var turn=new Quaternion(q.x,q.y,q.z,q.w);
                var extent=sleeve.GetComponent<MeshFilter>().sharedMesh.bounds.min.y;
                Assert.AreEqual(-.506f,extent,.0001f);
                var cuff=wrist.localPosition+turn*(Vector3.up*(extent-wrist.localPosition.y));
                Assert.IsTrue(renderer.localBounds.Contains(cuff));
                Assert.Less(Vector3.Distance(sleeve.TransformPoint(cuff),
                    wrist.TransformPoint(.241f*Vector3.down)),.00025f);
            }
        }

        [UnityTest]
        public IEnumerator CoatFollowsTheElbowsAcrossActivityAndOutfitChanges()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var person=new Commuter(null,0x433d37,0);
            var block=new MaterialPropertyBlock();
            try
            {
                var line=new TokyoNetwork(false).Line("C");
                var paper=typeof(Commuter).GetMethod("ReadPaper",System.Reflection.BindingFlags.Instance|
                    System.Reflection.BindingFlags.NonPublic);
                for(int style=0;style<6;style++)
                {
                    person.Dress(0x433d37,style);
                    for(int step=0;step<12;step++)
                    {
                        bool walking=step<4;
                        person.PoseAt(Vector3.zero,0,step>=6,walking,step*.17,style,walking?1.3f:0,step%3==1);
                        CheckCuffs(person,block);
                    }
                    person.ReadMap(line);
                    person.PoseAt(Vector3.zero,0,false,false,4.4,style,0);
                    CheckCuffs(person,block);
                    person.ReadMap(null);
                    paper.Invoke(person,new object[]{true});
                    person.PoseAt(Vector3.zero,0,true,false,6.2,style,0);
                    CheckCuffs(person,block);
                    paper.Invoke(person,new object[]{false});
                }
            }
            finally{Object.Destroy(person.Body.gameObject);}
        }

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
                var block=new MaterialPropertyBlock();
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
                        CheckCuffs(person,block);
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
        public IEnumerator EitherHandCanHoldTheSameLoopWithoutMovingTheFeet()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var person=new Commuter(null,0x463f39,0);
            try
            {
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                var outfit=typeof(Commuter).GetMethod("StrapOutfit",flags);
                var pose=typeof(Commuter).GetMethod("HoldStrap",flags);
                var block=new MaterialPropertyBlock();
                for(int style=0;style<6;style++)
                foreach(bool left in new[]{true,false})
                {
                    outfit.Invoke(person,new object[]{0x463f39,style,true,left});
                    var sleeve=person.Body.Find("Hips/Jacket").GetChild(left?1:2);
                    var hand=sleeve.GetChild(0);
                    Assert.AreEqual((left?"LeftGrip":"Grip")+" • "+style,hand.GetComponent<MeshFilter>().sharedMesh.name);
                    foreach(int side in new[]{-1,1})
                    for(int step=0;step<30;step++)
                    {
                        float pitch=step%3==0?0:step%3==1?.109f:-.109f;
                        float roll=step%2==0?.022f:-.022f;
                        float y=-.351f*Mathf.Cos(pitch);
                        var ring=new Vector3(.65f*side-y*Mathf.Sin(roll),2+y*Mathf.Cos(roll),5-.351f*Mathf.Sin(pitch));
                        var feet=new Vector3(.45f*side,0,5+(left?.133f:-.133f)*side);
                        var along=new Vector3(Mathf.Cos(roll),Mathf.Sin(roll),0);
                        pose.Invoke(person,new object[]{feet,side,ring,along,step*.777,step%5+5*style});
                        Assert.Less(Vector3.Distance(hand.TransformPoint(new Vector3(0,-.34f,0)),ring),.001f,
                            $"left {left} style {style} rail {side} sample {step}");
                        Assert.Greater(Vector3.Dot(hand.forward*side,along),.9999f);
                        CheckCuffs(person,block);
                        Assert.AreEqual(feet,person.Body.position);
                    }
                }
            }
            finally{Object.Destroy(person.Body.gameObject);}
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
