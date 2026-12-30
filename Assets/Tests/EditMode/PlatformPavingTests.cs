using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Shiosai.Tests
{
    public sealed class PlatformPavingTests
    {
        // Vertex alpha is the finish number consumed by Showa/Materials.
        const int Terrazzo=10,Cement=12,Grip=28,Paving=39;
        const BindingFlags Instance=BindingFlags.NonPublic|BindingFlags.Instance;
        GameObject root;

        [SetUp]
        public void SetUp()
        {
            root=new GameObject("Platform surface inspection");
            root.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            // The runtime owner uses delayed destruction. Release the meshes
            // immediately in Edit Mode, before destroying the inactive scene.
            foreach(var chunk in root.GetComponentsInChildren<GeneratedMesh>(true))
            {
                var filter=chunk.GetComponent<MeshFilter>();
                var mesh=filter.sharedMesh;
                filter.sharedMesh=null;
                if(mesh)Object.DestroyImmediate(mesh);
            }
            Object.DestroyImmediate(root);
        }

        static Type Model(string name)=>typeof(TokyoNetwork).Assembly.GetType("Shiosai."+name,true);

        [Test]
        public void ChangingAtOtemachiChangesTheFloorButPreservesDoorAlignment()
        {
            var network=new TokyoNetwork(false);
            var type=Model("ShowaMesh");
            var vinyls=new HashSet<Color32>();
            foreach(string code in new[]{"C","I","T","M"})
            {
                var floor=(Geometry)Activator.CreateInstance(type,new object[]{null,null});
                var line=network.Line(code);
                type.GetMethod("CoachFloor").Invoke(floor,new object[]{line,line.CarLength-.27f});
                var colours=(List<Color32>)typeof(Geometry).GetField("colours",Instance).GetValue(floor);
                var uv=(List<Vector2>)typeof(Geometry).GetField("uv",Instance).GetValue(floor);
                Assert.That(uv,Is.Not.Empty);
                Assert.That(colours.Count,Is.EqualTo(uv.Count));
                Assert.IsTrue(vinyls.Add(colours[0]),code);
                for(int i=0;i<uv.Count;i++)
                {
                    Assert.AreEqual(19,colours[i].a);
                    for(int j=0;j<line.Doors;j++)
                        Assert.AreEqual(line.Door(j),-uv[i].x+j*uv[i].y,.00001f,code);
                }
            }
        }

        [TestCase("JX",2)]
        [TestCase("M",3)]
        [TestCase("T",4)]
        public void ExteriorFinishUsesTheDoorsOfItsOwnCar(string code,int doors)
        {
            var line=new TokyoNetwork(false).Line(code);
            Assert.AreEqual(doors,line.Doors);
            var type=Model("ShowaMesh");
            var panel=(Geometry)Activator.CreateInstance(type,new object[]{null,null});
            var uv=(List<Vector2>)typeof(Geometry).GetField("uv",Instance).GetValue(panel);
            var colours=(List<Color32>)typeof(Geometry).GetField("colours",Instance).GetValue(panel);
            foreach(int finish in new[]{45,46,47})
            {
                int first=uv.Count;
                type.GetMethod("CoachPanel").Invoke(panel,new object[]{
                    line,1.45f,.44f,0f,.09f,.95f,2f,finish==46?0xbcbfbb:0x802028,finish==47});
                Assert.Greater(uv.Count,first);
                for(int i=first;i<uv.Count;i++)
                {
                    Assert.AreEqual(finish,colours[i].a);
                    for(int j=0;j<doors;j++)
                        Assert.AreEqual(line.Door(j),-uv[i].x+j*uv[i].y,.00001f);
                }
            }
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void WindowLipFacesOutwardAndLeavesTheApertureClear(int side)
        {
            var type=Model("ShowaMesh");
            var trim=(Geometry)Activator.CreateInstance(type,new object[]{null,null});
            type.GetMethod("WindowSeal").Invoke(trim,new object[]{side,-3f,1.2f});
            var points=(List<Vector3>)typeof(Geometry).GetField("positions",Instance).GetValue(trim);
            var normals=(List<Vector3>)typeof(Geometry).GetField("normals",Instance).GetValue(trim);
            Assert.Greater(points.Count,0);
            for(int i=0;i<points.Count;i++)
            {
                var p=points[i];
                Assert.That(p.x*side,Is.InRange(1.48f,1.52f));
                Assert.That(normals[i].x*side,Is.GreaterThan(.1f),"Inverted or degenerate face");
                Assert.Less(Mathf.Abs(p.z+3),.56f);
                Assert.IsTrue(Mathf.Abs(p.z+3)>.44f || Mathf.Abs(p.y-1.427f)>.41f);
            }
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void MetalReturnsStayInsideTheWindowBay(int side)
        {
            var type=Model("ShowaMesh");
            var trim=(Geometry)Activator.CreateInstance(type,new object[]{null,null});
            type.GetMethod("Sill").Invoke(trim,new object[]{side,-4f,2.2f});
            var points=(List<Vector3>)typeof(Geometry).GetField("positions",Instance).GetValue(trim);
            Assert.IsTrue(points.Exists(p=>p.y>.895f && side*p.x>1.5f));
            Assert.IsTrue(points.Exists(p=>p.y<.06f));
            foreach(var p in points)
            {
                Assert.That(p.x*side,Is.InRange(1.47f,1.51f));
                Assert.That(p.y,Is.InRange(.04f,.91f));
                Assert.Less(Mathf.Abs(p.z+4),1.055f,"Metal overlaps the door surround");
            }
        }

        sealed class Surfaces
        {
            readonly List<(Bounds bounds,int finish)> tops=new();

            public Surfaces(Geometry g)
            {
                List<T> Read<T>(string field)=>(List<T>)typeof(Geometry).GetField(field,Instance).GetValue(g);
                var positions=Read<Vector3>("positions");
                var normals=Read<Vector3>("normals");
                var colours=Read<Color32>("colours");
                Assert.AreEqual(positions.Count,colours.Count);
                Assert.AreEqual(positions.Count,normals.Count);
                // Geometry.Face emits four vertices per quad, including both
                // the concrete support and any separate top layer.
                for(int i=0;i<positions.Count;i+=4)
                {
                    if(normals[i].y<.99999f)continue;
                    var bounds=new Bounds(positions[i],Vector3.zero);
                    for(int j=1;j<4;j++)bounds.Encapsulate(positions[i+j]);
                    if(bounds.size.y<.0001f)tops.Add((bounds,colours[i].a));
                }
            }

            public void Check(float x,float y,float z,int finish)
            {
                int count=0,actual=-1;
                foreach(var face in tops)
                {
                    var b=face.bounds;
                    if(Mathf.Abs(b.center.y-y)>.0015f || x<=b.min.x || x>=b.max.x ||
                        z<=b.min.z || z>=b.max.z)continue;
                    count++;
                    actual=face.finish;
                }
                string point=$"at x={x:F3}, y={y:F3}, z={z:F3}";
                Assert.AreEqual(1,count,"Missing or overlapping horizontal surfaces "+point);
                Assert.AreEqual(finish,actual,"Wrong shader finish "+point);
            }
        }

        [TestCase(-1,3.15f,58)]
        [TestCase(1,3.15f,58)]
        [TestCase(-1,4.67f,105)]
        [TestCase(1,4.5f,82.5f)]
        [TestCase(-1,4.5f,82.5f)]
        [TestCase(-1,5.2f,105)]
        public void PlatformEdgeHasOneFlushTopWithTheStripeInland(int side,float halfWidth,float halfLength)
        {
            var type=Model("ShowaMesh");
            var edge=(Geometry)Activator.CreateInstance(type,new object[]{null,null});
            type.GetMethod("PlatformEdge").Invoke(edge,new object[]{side,halfWidth,halfLength});
            var surfaces=new Surfaces(edge);
            var points=(List<Vector3>)typeof(Geometry).GetField("positions",Instance).GetValue(edge);
            var uv=(List<Vector2>)typeof(Geometry).GetField("uv",Instance).GetValue(edge);
            for(int i=0;i<4;i++)
                Assert.AreEqual(halfWidth-side*points[i].x,uv[i].x,.00001f,"Distance from track face");
            foreach(var v in points)
            {
                Assert.LessOrEqual(side*v.x,halfWidth+.00001f);
                Assert.LessOrEqual(v.y,.0091f);
            }
            foreach(float inward in new[]{.002f,.051f,.19f,.43f,.491f})
            foreach(float z in new[]{-halfLength+.004f,.3f,halfLength-.004f})
                surfaces.Check(side*(halfWidth-inward),.009f,z,44);
            Assert.Less(points.Count,80,"A long edge must not allocate a box at every joint");
        }

        [TestCase("JB","水道橋",Paving)]
        [TestCase("JC","神田",Paving)]
        [TestCase("JY","新宿",Paving)]
        [TestCase("M","四ツ谷",Paving)]
        [TestCase("M","御茶ノ水",Terrazzo)]
        [TestCase("G","神田",Terrazzo)]
        [TestCase("M","新宿",Terrazzo)]
        [TestCase("S","新宿",Terrazzo)]
        public void DeckNeighboursFlightsAndLandingsFollowTheStationSetting(string code,string station,int finish)
        {
            var line=new TokyoNetwork(false).Line(code);
            int index=line.Index(station);
            var stop=line.Stops[index];
            var layout=TokyoLayout.At(line,stop);
            float mid=1.62f+layout.Width*.5f;
            var type=Model("TokyoPlatform");
            var platform=Activator.CreateInstance(type,root.transform,null,line,index,1,false);
            // The constructor bakes and clears its builder with UploadMeshData(true).
            // Re-emit just the walking surfaces using the same initialized instance.
            void Draw(string method,params object[] args)=>type.GetMethod(method,Instance).Invoke(platform,args);
            Draw("Deck");
            if(stop.Daylight)Draw("Awning");
            Draw("Staircase",-1);
            Draw("Staircase",1);
            var surfaces=new Surfaces((Geometry)type.GetField("g",Instance).GetValue(platform));
            surfaces.Check(mid,0,1,finish);
            if(stop.SidePlatforms)surfaces.Check(-5.55f-layout.Width*.5f,-.01f,1,finish);
            if(code=="JY")surfaces.Check(-8.59f,-.0095f,1,Paving);
            foreach(int side in new[]{-1,1})
            {
                float edge=mid+side*(layout.Width*.5f-.2f);
                surfaces.Check(edge,.012f,1,Cement);
                surfaces.Check(edge-side*.272f,.02f,1,Grip);
                float start=layout.Flight(side);
                for(int j=0;j<24;j++)
                    surfaces.Check(mid,(j+1)/6f-.001f,side*(start+(j+.5f)/3),finish);
                surfaces.Check(mid,4,side*(start+10),finish);
            }
        }

        [Test]
        public void OchanomizuBothIslandsAndOverbridgesHaveOneTreadSurfaceAboveEachSupport()
        {
            var g=(Geometry)Activator.CreateInstance(Model("ShowaMesh"),new object[]{null,null});
            var station=Model("KandaStation");
            void Draw(string method,params object[] args)=>
                station.GetMethod(method,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,args);
            int[] signs={-1,1};
            foreach(int side in signs)
            {
                float x=side*KandaWalk.Island;
                Draw("Deck",g,x);
                foreach(int end in signs)Draw("Stair",g,root.transform,x,end);
                Draw("Passage",g,root.transform,side);
            }
            var surfaces=new Surfaces(g);
            foreach(int side in signs)
            {
                float x=side*KandaWalk.Island;
                surfaces.Check(x,0,1,Paving);
                surfaces.Check(0,4,side*76,Paving);
                foreach(int end in signs)
                for(int j=0;j<26;j++)
                {
                    float z=end*Mathf.Lerp(KandaWalk.Stairs,KandaWalk.Landing,(j+.5f)/26);
                    float top=(j+1)*4f/26;
                    surfaces.Check(x,top,z,Paving);
                    surfaces.Check(x,top-.024f,z,Cement);
                }
            }
        }
    }
}
