using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class PassengerLensTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void NecklineDropsTowardsTheThroatAndClearsTheJaw(int style)
        {
            // Inspect the tailor's CPU geometry before FinishMesh releases it.
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var cloth=new Geometry();
            var tailor=typeof(Geometry).Assembly.GetType("Shiosai.PassengerTailor",true);
            tailor.GetMethod("Jacket",BindingFlags.NonPublic|BindingFlags.Static)
                .Invoke(null,new object[]{cloth,style,0xaa7755});
            var vertices=(List<Vector3>)typeof(Geometry).GetField("positions",flags).GetValue(cloth);
            var dyes=(List<Color32>)typeof(Geometry).GetField("colours",flags).GetValue(cloth);
            float back=0,front=0,shoulder=0;
            int silk=0,cotton=0;
            for(int i=0;i<vertices.Count;i++)
            {
                var p=vertices[i];
                int finish=dyes[i].a;
                if(finish==9 && Mathf.Abs(p.x)>.18f)shoulder=Mathf.Max(shoulder,p.y);
                if(finish==46)cotton++;
                if(finish==47)silk++;
                if(finish!=46 && finish!=47)continue;
                if(Mathf.Abs(p.x)>.016f)continue;
                if(p.z<-.04f)back=Mathf.Max(back,p.y);
                if(p.z>.04f)front=Mathf.Max(front,p.y);
            }
            Assert.That(cotton,Is.Positive);
            Assert.That(silk,Is.Positive);
            Assert.That(shoulder,Is.InRange(.475f,.49f));
            Assert.That(back,Is.InRange(.535f,.556f));
            Assert.That(front,Is.InRange(.49f,.525f));
            Assert.That(back-front,Is.GreaterThan(.02f));
        }

        delegate Vector4 Sample(double time,int seed,bool reading,bool nap,float side,float down);
        static readonly Sample Focus=(Sample)System.Delegate.CreateDelegate(typeof(Sample),
            typeof(Commuter).GetMethod("Focus",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic));

        [TestCase(-93)]
        [TestCase(0)]
        [TestCase(119)]
        public void FixationsAreRepeatableAndBlinkIndependentlyOfClothing(int seed)
        {
            int shut=0,asynchronous=0;
            for(int frame=0;frame<900;frame++)
            {
                double t=frame/60.0;
                var eye=Focus(t,seed,false,false,.74f,.67f);
                if(eye.z>.95f)shut++;
                if(eye.z>.9f && Focus(t,seed+6,false,false,0,0).z==0)asynchronous++;
                Assert.That(eye.z,Is.InRange(0f,1f));
                Assert.That(eye.x,Is.InRange(-1f,1f));
                Assert.That(eye.y,Is.InRange(-1f,1f));
                Assert.That(Focus(t,seed,false,false,.74f,.67f),Is.EqualTo(eye));
            }
            Assert.That(shut,Is.InRange(3,24));
            Assert.That(asynchronous,Is.Positive);
        }

        [TestCase(0)]
        [TestCase(83)]
        [TestCase(-421)]
        public void HeadFollowsOnlyAfterEyesFixAndStopsBeforeTheNextGlance(int seed)
        {
            var follow=(System.Func<double,int,float>)System.Delegate.CreateDelegate(
                typeof(System.Func<double,int,float>),typeof(Commuter).GetMethod("Follow",
                BindingFlags.Static|BindingFlags.NonPublic));
            double start=99061.32;
            int holds=0,turns=0;
            float previous=follow(start,seed);
            float aim=Focus(start,seed,false,false,0,0).x;
            for(int i=1;i<=1200;i++)
            {
                double t=start+i/120d;
                float x=Focus(t,seed,false,false,0,0).x;
                float head=follow(t,seed);
                Assert.That(Mathf.Abs(head-previous),Is.LessThan(.035f));
                if(x!=aim)Assert.AreEqual(previous,head,"Neck turned during the eye movement");
                else if(previous!=head)
                {
                    Assert.LessOrEqual(Mathf.Abs(x-head),Mathf.Abs(x-previous));
                    turns++;
                }
                else if(head==x)holds++;
                previous=head;
                aim=x;
            }
            Assert.That(holds,Is.GreaterThan(540));
            Assert.That(turns,Is.GreaterThan(150));
        }

        [Test]
        public void BlinksVaryBetweenSlotsWithoutSplittingAtTheClockBoundary()
        {
            int start=-1,previous=-1,count=0,min=1000,max=0;
            for(int i=0;i<60*60;i++)
            {
                var eye=Focus(95341+i/60d,91,false,false,0,0);
                if(eye.z>0 && start<0)start=i;
                if(eye.z!=0 || start<0)continue;
                if(start>0)Assert.That(i-start,Is.InRange(10,16));
                if(previous>=0)
                {
                    min=Mathf.Min(min,start-previous);
                    max=Mathf.Max(max,start-previous);
                }
                previous=start;
                start=-1;
                count++;
            }
            Assert.That(count,Is.InRange(10,21));
            Assert.Greater(max-min,50);
        }

        [Test]
        public void ReadersScanThePageAndSleepersKeepTheirEyesClosed()
        {
            float left=1,right=-1;
            for(int frame=0;frame<=120;frame++)
            {
                double t=98765+frame/60.0;
                var eye=Focus(t,215,true,false,0,0);
                left=Mathf.Min(left,eye.x);
                right=Mathf.Max(right,eye.x);
                Assert.That(eye.y,Is.LessThan(-.5f));
                Assert.That(Focus(t,215,false,true,1,0),Is.EqualTo(new Vector4(0,0,1,0)));
            }
            Assert.That(left,Is.LessThan(-.8f));
            Assert.That(right,Is.GreaterThan(.8f));
        }

        [Test]
        public void OlderSavesStaySharpAndPresetsKeepBothOpticalControls()
        {
            var previous=VideoSettings.Decode("{\"frameRate\":1,\"detail\":2,\"scale\":3,\"angleStep\":1}");
            Assert.That(previous.FocusMetres,Is.Zero);
            Assert.That(previous.FieldOfView,Is.EqualTo(70));
            for(int i=0;i<VideoSettings.Distances.Length;i++)
            {
                if(i>0)Assert.That(VideoSettings.Distances[i],Is.GreaterThan(VideoSettings.Distances[i-1]));
                for(int j=0;j<VideoSettings.FStops.Length;j++)
                {
                    previous.focus=i;
                    previous.aperture=j;
                    var preset=previous.WithQuality((i+j)%4);
                    Assert.That(preset.Quality,Is.EqualTo((i+j)%4));
                    Assert.That(preset.FocusMetres,Is.EqualTo(previous.FocusMetres));
                    Assert.That(preset.FStop,Is.EqualTo(previous.FStop));
                    Assert.That(VideoSettings.Decode(JsonUtility.ToJson(preset)),Is.EqualTo(preset));
                }
            }
        }

        [TestCase(-1,0)]
        [TestCase(16,1)]
        [TestCase(1,-1)]
        [TestCase(3,6)]
        public void InvalidOpticsResetBeforeIndexing(int distance,int stop)
        {
            var s=VideoSettings.Preset(1);
            s.focus=distance;s.aperture=stop;
            Assert.That(s.Valid,Is.False);
            Assert.That(VideoSettings.Decode(JsonUtility.ToJson(s)),Is.EqualTo(VideoSettings.Preset(2)));
        }

        [Test]
        public void BothControlsAreTranslatedInEveryMenu()
        {
            using var words=new Words("english");
            foreach(var table in words.Tables)
            {
                var choices=new HashSet<string>();
                foreach(var key in new[]{"focusDistance","aperture","exposure","cameraMotion","off"})
                {
                    string label=table.GetEntry(key)?.LocalizedValue;
                    Assert.That(string.IsNullOrWhiteSpace(label),Is.False,key);
                    Assert.That(choices.Add(label),Is.True,key);
                }
            }
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void BucklesFollowSignedTrainAccelerationOnEveryService(int direction)
        {
            var network=new TokyoNetwork(false);
            foreach(var line in network.Lines)
            {
                int origin=direction>0?0:line.Count-1;
                var t=new TokyoTrip(line,origin,direction);
                Assert.That(t.StrapAngles,Is.EqualTo(Vector2.zero));
                t.Riding=true;
                var ramp=t.Peak/.68f;
                t.Advance(t.Dwell-t.Time+ramp*.5f);
                float pitch=t.StrapAngles.x;
                Assert.That(direction*pitch,Is.InRange(.107f,.11f),line.Code);
                Assert.That(Mathf.Abs(t.StrapAngles.y),Is.LessThan(.023f));
                var late=new TokyoTrip(line,origin,direction){Riding=true};
                late.Advance(t.Time-late.Time);
                Assert.That(late.StrapAngles,Is.EqualTo(t.StrapAngles),line.Code);
                t.Advance(t.Run-ramp);
                Assert.That(t.StrapAngles.x,Is.EqualTo(-pitch).Within(.0001f),line.Code);
                t.Advance(ramp*.5f+.05f);
                Assert.That(t.StrapAngles,Is.EqualTo(Vector2.zero),line.Code);
            }
        }
    }
}
