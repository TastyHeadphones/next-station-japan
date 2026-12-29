using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class OtemachiLightingTests
    {
        [Test]
        public void FixturesCastDirectionalLightInTheirOwnRoom()
        {
            var field=new OtemachiLighting(194,-12,30,24,4);
            const float x=212.125f,z=.125f;
            field.Add(x,z,2.4f,true,3.1f);
            var source=field.Sample(x,z);
            Assert.That(source.r,Is.GreaterThan(60));
            Assert.That(source.a,Is.EqualTo(255));
            var west=field.Sample(x-2,z);
            var north=field.Sample(x,z+2);
            Assert.That(west.a,Is.GreaterThan(north.a));
            Assert.That(west.r,Is.GreaterThan(north.r));
            Assert.That(west.g*2,Is.GreaterThan(west.r));
            Assert.That(north.b*2,Is.LessThan(north.r));
            Assert.That(field.Sample(x+8,z),Is.EqualTo(default(Color32)));
            Assert.That(field.Sample(x,-19),Is.EqualTo(default(Color32)));
            var b=field.Bounds;
            Assert.That((x-b.x)*b.z,Is.EqualTo(18.125f/30).Within(.0001f));
        }

        [Test]
        public void LocalAxisSwapsWithTheFixtureAndDoesNotChangeTheEnergy()
        {
            var a=new OtemachiLighting(-10,-10,20,20,3);
            var b=new OtemachiLighting(-10,-10,20,20,3);
            a.Add(1,0,2.51f,false,3.3f);
            b.Add(0,1,2.51f,true,3.3f);
            for(float x=-8.5f;x<8;x+=1)
            for(float z=-8.5f;z<8;z+=1)
            {
                var p=a.Sample(x,z);
                var q=b.Sample(z,x);
                Assert.That(p,Is.EqualTo(new Color32(q.r,q.b,q.g,q.a)));
            }
        }

        [Test]
        public void ContributionsOverlapAndSaturateWithoutByteWrap()
        {
            var field=new OtemachiLighting(-1,-1,2,2,4);
            field.Add(.125f,.125f,2,true,2.6f);
            var one=field.Sample(0,0);
            field.Add(.125f,.125f,2,true,2.6f);
            Assert.That(field.Sample(0,0).r,Is.EqualTo(2*one.r));
            for(int k=0;k<20;k++)field.Add(.125f,.125f,2,true,2.6f);
            var full=field.Sample(0,0);
            Assert.That(full.r,Is.EqualTo(255));
            Assert.That(full.g,Is.InRange(126,131));
            Assert.That(full.b,Is.InRange(126,131));
        }
    }
}
