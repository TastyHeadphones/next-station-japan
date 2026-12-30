using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class PassengerLensTests
    {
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
