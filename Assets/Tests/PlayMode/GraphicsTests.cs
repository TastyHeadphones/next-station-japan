using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class GraphicsTests
    {
        [UnityTest]
        public IEnumerator QualityPreviewKeepsThePassengerAndCancelRestoresSettings()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            var before=game.Video;
            bool savedHud=PlayerPrefs.GetInt("CompactHud",1)!=0;
            Assert.That(game.CompactHud,Is.EqualTo(savedHud));
            game.Visit("M","大手町");
            var trip=game.Trip;
            game.Show(Page.Options);
            game.CompactHud=!savedHud;
            game.Show(Page.Graphics);
            float time=trip.Time;
            for(int level=0;level<4;level++)
            {
                var s=VideoSettings.Preset(level,level==0?0:1);
                s.film=level;
                s.grain=level%3;
                game.ApplyVideo(s);
                yield return null;
                Assert.That(game.Video,Is.EqualTo(s));
                Assert.That(game.Trip,Is.SameAs(trip));
                Assert.That(trip.Time,Is.EqualTo(time));
                Assert.That(Shader.GetGlobalFloat("_ShowaDetail"),Is.EqualTo(level));
                Assert.That(Application.targetFrameRate,Is.EqualTo(level==0?30:60));
                Assert.That(game.View.enabled);
                Assert.That(RenderSettings.sun.shadows==LightShadows.None,Is.EqualTo(level==0));
            }
            var custom=VideoSettings.Preset(2);
            custom.angleStep=3;
            custom.motionReduction=2;
            custom.exposureStep=3;
            game.ApplyVideo(custom);
            yield return null;
            yield return null;
            Assert.That(game.View.fieldOfView,Is.EqualTo(78).Within(.1f));
            Assert.That(game.Trip,Is.SameAs(trip));
            game.Show(Page.Options);
            yield return null;
            yield return null;
            Assert.That(game.View.fieldOfView,Is.EqualTo(before.FieldOfView).Within(.1f));
            Assert.That(game.Video,Is.EqualTo(before));
            Assert.That(game.CompactHud,Is.EqualTo(!savedHud),"Cancelling a graphics preview must leave Ride HUD alone.");
            Assert.That(PlayerPrefs.GetInt("CompactHud",1)!=0,Is.EqualTo(savedHud));
            game.CompactHud=savedHud;
            Assert.That(game.Trip.Hub.OnPlatform);
            game.Home();
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
    }
}
