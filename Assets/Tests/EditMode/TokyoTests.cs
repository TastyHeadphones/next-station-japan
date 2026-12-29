using NUnit.Framework;
using UnityEngine;
using System.Linq;

namespace Shiosai.Tests
{
    public sealed class TokyoTests
    {
        TokyoNetwork network;
        [SetUp] public void Load()=>network=new TokyoNetwork(false);

        [Test]
        public void SnapshotIncludesPeriodTerminiAndSpellings()
        {
            Assert.That(network.Lines.Count,Is.EqualTo(29));
            Assert.That(network.Lines.Sum(l=>l.Count),Is.EqualTo(531));
            Assert.That(network.Lines.Count(l=>l.National),Is.EqualTo(17));
            Assert.That(network.Transfers.Count,Is.EqualTo(396));
            var m=network.Line("M");
            Assert.That(m.Count,Is.EqualTo(24));
            Assert.That(m.Stops[m.Index("東京")-1].Name,Is.EqualTo("大手町"));
            Assert.That(m.Stops[m.Index("新宿")+1].Name,Is.EqualTo("中野坂上"));
            Assert.That(network.Line("Z").Stops.Select(s=>s.Name),Is.EqualTo(new[]{"渋谷","表参道","青山一丁目","永田町"}));
            Assert.That(network.Line("S").Stops[^1].Name,Is.EqualTo("東大島"));
            Assert.That(network.Line("Y").Stops[^1].Name,Is.EqualTo("新富町"));
            Assert.That(network.Line("A").Index("日本橋"),Is.EqualTo(-1));
            Assert.That(network.Line("A").Index("江戸橋"),Is.Positive);
            Assert.That(network.Line("JI").Index("西秋留"),Is.Positive);
            foreach(var station in new[]{"高輪ゲートウェイ","西新宿","南行徳","さいたま新都心","東鷲宮","北上尾"})
                Assert.That(network.Transfers.ContainsKey(station),Is.False,station);
        }

        [Test]
        public void TransfersAndNamesResolveInBothDirections()
        {
            Assert.That(network.Transfers["大手町"].Select(l=>l.Code),Is.EquivalentTo(new[]{"I","T","C","M"}));
            Assert.That(network.Transfers["新宿"].Select(l=>l.Code),Is.EquivalentTo(new[]{"M","S","JC","JB","JY"}));
            Assert.That(network.Transfers["東京"].Select(l=>l.Code),Is.EquivalentTo(new[]{"M","JC","JY","JO","JK","JT"}));
            Assert.That(network.Line("S").Stops[network.Line("S").Connection("市ケ谷")].Name,Is.EqualTo("市ヶ谷"));
            foreach(var link in network.Transfers)
            {
                Assert.That(link.Value.Count,Is.InRange(1,7),link.Key);
                foreach(var line in link.Value)
                {
                    int station=line.Connection(link.Key);
                    Assert.That(station,Is.InRange(0,line.Count-1),line.Code+" "+link.Key);
                    Assert.That(network.Transfers[line.Stops[station].Name],Is.SameAs(link.Value));
                }
            }
            foreach(var fontName in new[]{"Shiosai550","Shiosai800"})
            {
                var font=Resources.Load<Font>(fontName);
                foreach(char c in (Resources.Load<TextAsset>("Tokyo1980").text+
                    Resources.Load<TextAsset>("Passenger").text).Distinct())
                    if(!char.IsWhiteSpace(c))Assert.That(font.HasCharacter(c),Is.True,fontName+" "+c);
            }
        }

        [Test]
        public void EveryStopHasAnOpenDoorAndReachableNeighbourInEitherDirection()
        {
            foreach(var l in network.Lines)
            for(int i=0;i<l.Count;i++)
            for(int d=-1;d<=1;d+=2)
            {
                var t=new TokyoTrip(l,i,d);
                string name=l.Code+" "+t.Stop.Name;
                Assert.That(t.Distance,Is.GreaterThan(l.PlatformLength),name);
                Assert.That(t.Use(),Is.EqualTo(Action.Board),name);
                int expected=t.Target;
                int arrivalSide=t.Direction*(t.Next.SidePlatforms?-1:1);
                if(l.Code=="JB" && t.Next.Name=="御茶ノ水")arrivalSide=-t.Direction;
                if(l.Code=="S" && t.Next.Name=="新宿")arrivalSide=1;
                if(t.Next.Name=="赤坂見附" && network.Line("G")!=null)arrivalSide=l.Code=="G"?1:-1;
                Assert.That(t.Path(t.Run*.5f),Is.EqualTo(t.Distance*.5f).Within(.01f),name);
                t.Advance(t.Dwell-t.Time-.8f);
                Assert.That(t.DoorOpen,Is.Zero,name);
                t.Advance(.8f+t.Run*.51f);
                Assert.That(t.Speed,Is.InRange(.1f,t.Peak+.001f),name);
                Assert.That(t.Prompt,Is.Not.EqualTo(Action.Leave),name);
                t.Skip();
                Assert.That(t.Advance(8.2f),Is.True,name);
                Assert.That(t.Index,Is.EqualTo(expected),name);
                Assert.That(t.Side,Is.EqualTo(arrivalSide),name);
                Assert.That(t.Speed,Is.Zero,name);
                t.Advance(2.9f);
                Assert.That(t.Use(),Is.EqualTo(Action.Leave),name);
            }
        }

        [Test]
        public void BothEndsOfEachSubwayHubCanBeClimbedAndDescended()
        {
            foreach(var station in new[]{"新宿","大手町","東京"})
            foreach(var l in network.Transfers[station].Where(l=>!l.National))
            for(int s=-1;s<=1;s+=2)
            {
                var t=new TokyoTrip(l,l.Index(station),-1);
                t.Feet=new(t.Mid*t.Side,0,s*(t.Layout.Flight(s)-.78f));
                t.Yaw=s>0?0:180;
                int steps=t.Hub!=null?130:108;
                for(int k=0;k<steps;k++)t.Walk(Vector2.up,.1f);
                if(t.West!=null && s>0)
                {
                    Assert.That(t.InPassage && !t.West.OnStairs,Is.True,l.Name);
                    Assert.That(t.West.Level,Is.EqualTo(l.Code=="M"?1:4));
                    Assert.That(t.AtStairs,Is.False,"The west route continues on foot");
                }
                else if(t.Central!=null && s>0)
                {
                    Assert.IsTrue(t.InPassage);
                    Assert.IsFalse(t.AtStairs);
                    Assert.AreEqual(1,t.Central.Level);
                }
                else if(t.Hub==null)Assert.That(t.AtStairs,Is.True,station+l.Name);
                else
                {
                    Assert.That(t.InPassage && !t.Hub.OnStairs,Is.True,l.Name);
                    Assert.That(t.Hub.Level,Is.EqualTo(l.Code=="T"?2:1));
                    Assert.That(t.AtStairs,Is.False,"Ōtemachi must never open the atlas on E");
                }
                for(int k=0;k<steps;k++)t.Walk(Vector2.down,.1f);
                Assert.That(t.Feet.y,Is.Zero,station+l.Name);
            }
        }

        [Test]
        public void LoopClosesAndAMissedTrainIsReplaced()
        {
            var ring=network.Line("JY");
            Assert.That(ring.Count,Is.EqualTo(29));
            var t=new TokyoTrip(ring,0,-1);
            Assert.That(t.Next.Name,Is.EqualTo("有楽町"));
            float km=t.Distance;
            t.Advance(t.Dwell+4);
            Assert.That(t.Boarding,Is.False);
            t.Advance(83);t.Advance(3);
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
            t.Advance(t.Dwell+t.Run);
            Assert.That(t.Stop.Name,Is.EqualTo("有楽町"));
            t.Advance(3);t.Use();t.Reverse();
            Assert.That(t.Next.Name,Is.EqualTo("東京"));
            Assert.That(t.Distance,Is.EqualTo(km));
        }
    }
}
