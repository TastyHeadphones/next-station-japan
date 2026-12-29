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
            game.Visit("M","大手町");
            var trip=game.Trip;
            game.Show(Page.Options);
            game.Show(Page.Graphics);
            float time=trip.Time;
            for(int level=0;level<4;level++)
            {
                var s=VideoSettings.Preset(level,level==0?0:1);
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
            game.Show(Page.Options);
            yield return null;
            Assert.That(game.Video,Is.EqualTo(before));
            Assert.That(game.Trip.Hub.OnPlatform);
            game.Home();
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
    }
}
