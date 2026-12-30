using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class SaloonReflectionTests
    {
        static void BoardAt(Journey game,string code,string station,int direction,float metres)
        {
            game.Visit(code,station,direction);
            game.Show(Page.Options);
            var t=game.Trip;
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
            t.Feet=new(.569f,0,-5.85f);
            t.Yaw=91;
            t.Pitch=3;
            float a=0,b=t.Run;
            for(int i=0;i<20;i++)
            {
                float mid=(a+b)*.5f;
                if(t.Path(mid)<metres)a=mid;else b=mid;
            }
            t.Advance(t.Dwell-t.Time+a);
        }

        static void CheckImage(RenderTexture target)
        {
            var previous=RenderTexture.active;
            var patch=new Texture2D(200,200,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=target;
                patch.ReadPixels(new Rect(target.width/2-100,target.height/2-100,200,200),0,0);
                int low=255,high=0;
                foreach(var pixel in patch.GetPixels32())
                {
                    low=Mathf.Min(low,pixel.g);
                    high=Mathf.Max(high,pixel.g);
                }
                Assert.That(high-low,Is.GreaterThan(10),"The cabin image is blank");
            }
            finally
            {
                RenderTexture.active=previous;
                Object.Destroy(patch);
            }
        }

        [UnityTest]
        public IEnumerator SideWindowsShareOneCameraAndReleaseTheirImageWhenDisabled()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)Assert.Ignore("Requires a graphics device");
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            bool winding=GL.invertCulling;
            BoardAt(game,"M","大手町",1,245);
            Camera mirror=null;
            foreach(int quality in new[]{1,2,3})
            {
                game.ApplyVideo(VideoSettings.Preset(quality));
                for(int frame=0;frame<5;frame++)yield return null;
                Assert.That(Shader.GetGlobalFloat("_SaloonSide"),Is.GreaterThan(.9f),
                    $"Preset {quality}, looking {game.View.transform.forward} from {game.View.transform.position}");
                var lens=GameObject.Find("Carriage glass").GetComponent<Camera>();
                if(mirror)Assert.That(lens,Is.SameAs(mirror));
                mirror=lens;
                Assert.That(lens.enabled,Is.False);
                Assert.That(lens.cullingMask,Is.EqualTo(1<<28));
                Assert.That(lens.GetComponent<AudioListener>(),Is.Null);
                var image=Shader.GetGlobalTexture("_SaloonImage") as RenderTexture;
                Assert.That(image,Is.SameAs(lens.targetTexture));
                int width=quality switch {1=>480,2=>832,_=>1152};
                Assert.That(image.width,Is.EqualTo(width));
                Assert.That(image.height,Is.EqualTo(width*9/16));
                Assert.That(image.IsCreated() && image.useMipMap,Is.True);
                CheckImage(image);
            }
            var body=(Commuter)typeof(Journey).GetField("visitor",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(game);
            Assert.That(body.Body.gameObject.activeSelf,Is.False);
            var texture=mirror.targetTexture;
            game.Trip.Yaw=-90;
            for(int frame=0;frame<4;frame++)yield return null;
            Assert.That(Shader.GetGlobalFloat("_SaloonSide"),Is.LessThan(-.9f));
            Assert.That(mirror.targetTexture,Is.SameAs(texture));
            Assert.That(body.Body.gameObject.activeSelf,Is.False);
            game.Trip.Yaw=0;
            for(int frame=0;frame<4;frame++)yield return null;
            Assert.That(Shader.GetGlobalFloat("_SaloonSide"),Is.Zero);
            game.Trip.Yaw=90;
            game.ApplyVideo(VideoSettings.Preset(0));
            yield return null;
            yield return null;
            Assert.That(Shader.GetGlobalFloat("_SaloonSide"),Is.Zero);
            Assert.That(mirror.targetTexture,Is.Null);
            Assert.That(Shader.GetGlobalTexture("_SaloonImage"),Is.SameAs(Texture2D.blackTexture));
            Assert.That(GL.invertCulling,Is.EqualTo(winding));
        }

        [UnityTest]
        public IEnumerator PlatformImageFollowsTheNearGlassAndReleasesOnBoarding()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)Assert.Ignore("Requires a graphics device");
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            foreach(string code in new[]{"M","T","C","I"})
            {
                game.Visit(code,"大手町");
                game.Show(Page.Options);
                var trip=game.Trip;
                int side=trip.Side;
                trip.Yaw=-90*side;
                game.ApplyVideo(VideoSettings.Preset(2));
                for(int n=0;n<5;n++)yield return null;
                Assert.That(Shader.GetGlobalFloat("_PlatformAmount"),Is.GreaterThan(.9f),code);
                var plane=Shader.GetGlobalVector("_PlatformPane");
                Assert.AreEqual(side,plane.x,.001f);
                Assert.AreEqual(-1.4425f,plane.w,.001f);
                Assert.That(Shader.GetGlobalFloat("_SaloonSide"),Is.Zero);
                var camera=GameObject.Find("Carriage glass").GetComponent<Camera>();
                Assert.That(camera.cullingMask & (1<<28),Is.Zero);
                Assert.IsNull(camera.GetComponent<AudioListener>());
                CheckImage(camera.targetTexture);
                trip.Yaw=90*side;
                for(int n=0;n<4;n++)yield return null;
                Assert.That(Shader.GetGlobalFloat("_PlatformAmount"),Is.Zero);
                game.ApplyVideo(VideoSettings.Preset(1));
                trip.Yaw=-90*side;
                for(int n=0;n<4;n++)yield return null;
                Assert.That(Shader.GetGlobalFloat("_PlatformAmount"),Is.Zero);
                game.ApplyVideo(VideoSettings.Preset(3));
                for(int n=0;n<4;n++)yield return null;
                Assert.That(Shader.GetGlobalFloat("_PlatformAmount"),Is.GreaterThan(.9f));
                Assert.That(trip.Use(),Is.EqualTo(Action.Board));
                for(int n=0;n<4;n++)yield return null;
                Assert.That(Shader.GetGlobalFloat("_PlatformAmount"),Is.Zero);
                Assert.AreEqual(1<<28,camera.cullingMask);
            }
        }

        [UnityTest]
        public IEnumerator OtemachiPassageClearsTheRunningTunnelAndAlightingClearsTheMirror()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            BoardAt(game,"M","大手町",1,12);
            yield return null;
            yield return null;
            Assert.That(GameObject.Find("大手町 • 昭和55年"),Is.Not.Null);
            BoardAt(game,"M","大手町",1,245);
            yield return null;
            yield return null;
            Assert.That(GameObject.Find("大手町 • 昭和55年"),Is.Null);
            game.Visit("T","大手町");
            yield return null;
            yield return null;
            Assert.That(GameObject.Find("大手町 • 昭和55年"),Is.Not.Null);
            Assert.That(Shader.GetGlobalFloat("_SaloonSide"),Is.Zero);
        }

        [UnityTest]
        public IEnumerator PassengerLightingFollowsTheCarEvenWithoutReflections()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            var video=VideoSettings.Preset(3);
            video.reflections=0;
            game.ApplyVideo(video);
            foreach(string code in new[]{"M","I","JB"})
            {
                BoardAt(game,code,code=="JB"?"御茶ノ水":"大手町",1,186);
                var t=game.Trip;
                var line=t.Line;
                foreach(int i in new[]{0,line.Cars/2,line.Cars-1})
                {
                    t.Feet=new(.44f,0,line.Centre(i)+1);
                    yield return null;
                    yield return null;
                    var train=GameObject.Find("東京 • 昭和55年/"+line.Name+"/"+line.Operator+" • "+line.Name);
                    var coach=train.transform.Find("Car "+(i+1));
                    var tubes=Shader.GetGlobalVector("_RiderTubes");
                    Assert.That(tubes.x*8,Is.EqualTo(line.CarLength).Within(.001f));
                    Assert.That(tubes.y,Is.EqualTo(-line.CarLength*(i+.5f)).Within(.001f));
                    Assert.That(tubes.z,Is.EqualTo(line.CarLength*(line.Cars-i-.5f)).Within(.001f));
                    if(code!="JB")Assert.That(tubes.w,Is.Zero);
                    var space=Shader.GetGlobalMatrix("_RiderSpace");
                    foreach(int side in new[]{-1,1})
                    {
                        var lamp=new Vector3(.766f*side,2.291f,tubes.x*2.5f);
                        var local=space.MultiplyPoint3x4(coach.TransformPoint(lamp));
                        Assert.That(Vector3.Distance(local,lamp),Is.LessThan(.001f),code+" car "+i);
                    }
                }
            }
            game.Begin();
            yield return null;
            Assert.That(Shader.GetGlobalVector("_RiderTubes"),Is.EqualTo(Vector4.zero));
        }

        [UnityTest]
        public IEnumerator PrecipitationUsesTheOccupiedCarInBothDirectionsAndOnCurves()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            foreach(string code in new[]{"JB","JC","JY"})
            {
                game.Weather=code=="JC"?2:1;
                game.Season=code=="JC"?2:1;
                BoardAt(game,code,code=="JY"?"新宿":"御茶ノ水",code=="JC"?-1:1,186);
                var t=game.Trip;
                for(int i=0;i<t.Line.Cars;i++)
                {
                    t.Feet=new(.47f,0,t.Line.Centre(i)+1);
                    yield return null;
                    yield return null;
                    var train=GameObject.Find("東京 • 昭和55年/"+t.Line.Name+"/"+t.Line.Operator+" • "+t.Line.Name);
                    var coach=train.transform.Find("Car "+(i+1));
                    var eye=game.View.transform.position;
                    var masked=Shader.GetGlobalMatrix("_RainCar").MultiplyPoint3x4(eye);
                    Assert.That(Vector3.Distance(masked,coach.InverseTransformPoint(eye)),Is.LessThan(.01f),code+" car "+i);
                    var mask=Shader.GetGlobalVector("_RainConsist");
                    Assert.That(mask.x,Is.EqualTo(t.Line.Centre(i)).Within(.01f));
                    Assert.That(mask.y,Is.EqualTo(t.Line.Cars*t.Line.CarLength*.5f).Within(.01f));
                    var drift=GameObject.Find("Precipitation").GetComponent<ParticleSystem>().velocityOverLifetime;
                    Assert.That(drift.enabled,Is.True);
                    Assert.That(drift.z.constant,Is.EqualTo(-t.Speed*t.Direction).Within(.01f));
                }
            }
        }
    }
}
