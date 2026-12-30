using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    // Inspect the procedural buffers before the shared prototype is uploaded.
    public sealed class SaloonFittingTests
    {
        static Geometry Fitting(string method,params object[] arguments)
        {
            var type=typeof(TokyoNetwork).Assembly.GetType("Shiosai.ShowaMesh",true);
            var shape=(Geometry)Activator.CreateInstance(type,new object[]{null,null});
            type.GetMethod(method).Invoke(shape,arguments);
            return shape;
        }

        static List<T> Buffer<T>(Geometry mesh,string name)=>(List<T>)typeof(Geometry)
            .GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(mesh);

        [TestCase("M",1)]
        [TestCase("I",-1)]
        [TestCase("T",1)]
        [TestCase("C",-1)]
        public void StrapAndClaspSwingTogetherAroundTheRealRack(string fleet,int side)
        {
            const float z=-2.477f;
            var shape=Fitting("Handhold",.65f*side,z,true,fleet);
            var vertices=Buffer<Vector3>(shape,"positions");
            var uv=Buffer<Vector2>(shape,"uv");
            Assert.That(vertices.Count,Is.InRange(641,900));
            Assert.AreEqual(vertices.Count,uv.Count);
            var bounds=new Bounds(vertices[0],Vector3.zero);
            for(int j=0;j<vertices.Count;j++)
            {
                Assert.AreEqual(new Vector2(z,-2),uv[j]);
                bounds.Encapsulate(vertices[j]);
            }
            Assert.AreEqual(.65f*side,bounds.center.x,.0001f);
            Assert.AreEqual(z,bounds.center.z,.0001f);
            Assert.AreEqual(1.649f,bounds.min.y+.009f,.0001f,"Centre of the tube in the hand");
            // Only the Chiyoda grip has a level lower bar across the
            // width of a closed hand. The round grips touch at one point.
            var bottom=new Bounds(new Vector3(bounds.center.x,bounds.min.y,z),Vector3.zero);
            foreach(var p in vertices)
                if(p.y<bounds.min.y+.00001f)bottom.Encapsulate(p);
            Assert.AreEqual(fleet=="C"?.10854f:0,bottom.size.x,.0001f);
            Assert.That(bounds.max.y,Is.InRange(2.023f,2.031f));
            var other=Fitting("Handhold",.65f*side,z,false,fleet);
            Assert.AreEqual(vertices,Buffer<Vector3>(other,"positions"));
            Assert.IsFalse(Buffer<Vector2>(other,"uv").Exists(t=>t.y< -1));
        }

        [TestCase("M",1)]
        [TestCase("T",-1)]
        [TestCase("C",1)]
        [TestCase("I",-1)]
        public void TubesAlignWithTheTwoLightRowsAndAreSeparatedBySockets(string code,int side)
        {
            float pitch=(new TokyoNetwork(false).Line(code).CarLength-.27f)/8;
            var centre=new Vector3(.766f*side,2.291f,-2.5f*pitch);
            var shape=Fitting("Fluorescent",centre.x,centre.z,pitch);
            var points=Buffer<Vector3>(shape,"positions");
            var colours=Buffer<Color32>(shape,"colours");
            var tube=new Bounds(centre,Vector3.zero);
            var outer=new Bounds(centre,Vector3.zero);
            Assert.That(points.Count,Is.LessThanOrEqualTo(360));
            for(int j=0;j<points.Count;j++)
            {
                outer.Encapsulate(points[j]);
                if(colours[j].a==Geometry.Lamp)tube.Encapsulate(points[j]);
            }
            Assert.AreEqual(centre.x,tube.center.x,.0001f);
            Assert.AreEqual(centre.y,tube.center.y,.0001f);
            Assert.AreEqual(centre.z,tube.center.z,.0001f);
            Assert.AreEqual(pitch-.17f,tube.size.z,.0001f);
            Assert.That(tube.size.y,Is.InRange(.054f,.059f));
            Assert.That(outer.size.z,Is.InRange(tube.size.z+.07f,pitch-.01f));
            Assert.That(outer.min.y,Is.GreaterThan(2.25f));
        }
    }
}
