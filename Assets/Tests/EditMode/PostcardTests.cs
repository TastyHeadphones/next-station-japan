using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class PostcardTests
    {
        string root;
        PostcardRoll roll;
        static readonly DateTime First=new(2026,10,10,12,20,31,DateTimeKind.Utc);
        [SetUp] public void Start()
        {
            root=Path.Combine(Path.GetTempPath(),"旅 album "+Guid.NewGuid().ToString("N"));
            roll=new PostcardRoll(root,Guid.NewGuid().ToString("N"));
        }
        [TearDown] public void End()
        {
            if(Directory.Exists(root))Directory.Delete(root,true);
        }
        static Postcard Printer()=>new(Resources.Load<TextAsset>("Postmark").bytes);

        [Test]
        public void EveryLineStationAndRomanisationCanBePrinted()
        {
            var printer=Printer();
            var network=new TokyoNetwork(false);
            var clock="23:58";
            foreach(var l in network.Lines)
            for(int i=0;i<l.Count;i++)
            {
                var s=l.Stops[i];
                var mark=Postmark.Tokyo(new TokyoTrip(l,i,1),clock);
                Assert.That(mark.Place,Is.EqualTo(s.Name));
                Assert.That(mark.Roman,Is.EqualTo(s.Roman));
                Assert.That(mark.Time,Is.EqualTo(clock));
                Assert.That(printer.Supports(mark.Place+mark.Roman+mark.Route+mark.Service+clock+" → "),Is.True,l.Code+" "+s.Name);
                Assert.That(mark.Die,Is.InRange(0,15));
            }
        }

        [Test]
        public void PlatformDuringDepartureDiffersFromMovingCar()
        {
            var line=new TokyoNetwork(false).Line("M");
            var t=new TokyoTrip(line,line.Index("大手町"),1);
            var platform=new TokyoTrip(line,t.Index,t.Direction);
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
            var dwell=Postmark.Tokyo(t,"10:30");
            t.Advance(t.Dwell-t.Time+1);
            platform.Advance(platform.Dwell-platform.Time+1);
            Assert.That(dwell.Place,Is.EqualTo("大手町"));
            Assert.That(Postmark.Tokyo(platform,"10:31").Place,Is.EqualTo("大手町"));
            var ride=Postmark.Tokyo(t,"10:31");
            Assert.That(ride.Place,Is.EqualTo(t.Stop.Name+" → "+t.Next.Name));
            Assert.That(ride.Roman,Is.EqualTo(t.Stop.Roman+" → "+t.Next.Roman));
            t.Advance(t.Remaining+1);
            Assert.That(ride.Place,Does.StartWith("大手町 → "));
            Assert.That(Postmark.Tokyo(t,"10:33").Place,Is.EqualTo(t.Stop.Name));
        }

        [Test]
        public void CoastUsesActualTrainLegIncludingRapidAndExpress()
        {
            var printer=Printer();
            for(int i=0;i<Line.Legs.Length;i++)
            {
                var leg=Line.Legs[i];
                var train=new Line.State(i,leg.Dwell+1);
                var moving=Postmark.Shiosai(1,true,train,"23:09");
                Assert.That(moving.Place,Is.EqualTo(Line.Kanji[leg.From]+" → "+Line.Kanji[leg.To]));
                Assert.That(moving.Die,Is.Negative);
                Assert.That(printer.Supports(moving.Place+moving.Roman+moving.Route+moving.Service),Is.True);
                Assert.That(Postmark.Shiosai(1,false,train,"23:09").Place,Is.EqualTo(Line.Kanji[1]));
                Assert.That(Postmark.Shiosai(1,true,new Line.State(i,5),"23:09").Place,Is.EqualTo(Line.Kanji[leg.From]));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PngKeepsFramingOrientationAndOpaqueInk(bool flip)
        {
            var source=new Color32[Postcard.WindowWidth*Postcard.WindowHeight];
            source[0]=new Color32(23,51,109,0);
            source[^1]=new Color32(10,86,12,255);
            var label=Postmark.Shiosai(1,false,Line.At(5),"08:30");
            string name=roll.Save(Printer().Develop(source,label,flip),First);
            var decoded=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                Assert.That(decoded.LoadImage(roll.Read(name)),Is.True);
                Assert.That(decoded.width,Is.EqualTo(1920));
                Assert.That(decoded.height,Is.EqualTo(1280));
                int top=1280-33,bottom=1280-32-1044;
                Assert.That((Color32)decoded.GetPixel(32,flip?top:bottom),Is.EqualTo(new Color32(23,51,109,255)));
                Assert.That((Color32)decoded.GetPixel(1887,flip?bottom:top),Is.EqualTo(source[^1]));
                Assert.That((Color32)decoded.GetPixel(40,100),Is.EqualTo(new Color32(21,121,120,255)));
                Assert.That(decoded.GetPixel(8,8).r,Is.GreaterThan(.8f));
            }
            finally{UnityEngine.Object.DestroyImmediate(decoded);}
        }

        [Test]
        public void NoOverwriteAndNoCrossProfileIndexEvenWithIdenticalTimes()
        {
            var other=new PostcardRoll(root,Guid.NewGuid().ToString("N"));
            Assert.That(roll.Index(),Is.Empty);
            byte[] bytes={1,2,3,4};
            string first=roll.Save(bytes,First);
            string second=roll.Save(bytes,First);
            string latest=roll.Save(bytes,First.AddDays(1));
            File.WriteAllBytes(Path.Combine(roll.Folder,first+".part"),bytes);
            File.WriteAllBytes(Path.Combine(roll.Folder,"NSJ_unrelated.png"),bytes);
            Assert.That(other.Index(),Is.Empty);
            Assert.That(second,Is.Not.EqualTo(first));
            Assert.That(roll.Index(),Is.EquivalentTo(new[]{first,second,latest}));
            Assert.That(roll.Index()[0],Is.EqualTo(latest));
            Assert.Throws<InvalidDataException>(()=>roll.Read(latest));
            Assert.Throws<InvalidDataException>(()=>roll.Read("../"+latest));
            Assert.Throws<ArgumentException>(()=>new PostcardRoll(root,"../outside"));
        }

        [Test]
        public void IgnoreOversizeOrInvalidFileBeforeDecoding()
        {
            string name=roll.Save(new byte[96],First);
            Assert.Throws<InvalidDataException>(()=>roll.Read(name));
            using(var file=File.OpenWrite(Path.Combine(roll.Folder,name)))file.SetLength(13*1024*1024);
            Assert.Throws<InvalidDataException>(()=>roll.Read(name));
        }

        [Test]
        public void WriteFailureLeavesExistingFilesIntact()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(roll.Folder));
            File.WriteAllText(roll.Folder,"reserved");
            Assert.Throws<IOException>(()=>roll.Save(new byte[]{1},First));
            Assert.That(File.ReadAllText(roll.Folder),Is.EqualTo("reserved"));
        }
    }
}
