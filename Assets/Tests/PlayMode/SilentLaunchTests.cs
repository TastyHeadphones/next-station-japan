using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class SilentLaunchTests
    {
        [Test]
        public void NoAudioIsAnExactCaseInsensitiveLaunchFlag()
        {
            Assert.That(Journey.RequestsSilence(new[]{"-noaudio","-nsj-offline"}));
            Assert.That(Journey.RequestsSilence(new[]{"-batchmode","-NoAuDiO"}));
            Assert.That(Journey.RequestsSilence(new[]{"-NOAUDIO"}));
            Assert.That(Journey.RequestsSilence(new[]{"-nsj-offline","-noaudio.log","--noaudio"}),Is.False);
            Assert.That(Journey.RequestsSilence(System.Array.Empty<string>()),Is.False);
        }

        [UnityTest]
        public IEnumerator SilentSessionSkipsSourcesAndVoiceAcrossBothJourneys()
        {
            // Only exercise the effect path when the runner itself requested silence.
            var args=System.Environment.GetCommandLineArgs();
            if(!System.Array.Exists(args,arg=>System.StringComparer.OrdinalIgnoreCase.Equals(arg,"-noaudio")))
                yield break;

            bool saved=PlayerPrefs.HasKey("Sound");
            float level=PlayerPrefs.GetFloat("Sound",.64f);
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            const BindingFlags access=BindingFlags.NonPublic|BindingFlags.Instance;
            object Read(string name)=>typeof(Journey).GetField(name,access).GetValue(game);
            void CheckSilent()
            {
                Assert.That(game.Silent);
                Assert.That(game.VolumeLevel,Is.Zero);
                Assert.That(Read("sound"),Is.Null);
                Assert.That(game.GetComponentsInChildren<AudioSource>(true),Is.Empty);
                Assert.That(Read("voiceEnabled"),Is.False);
                Assert.That(Read("recording"),Is.False);
                Assert.That(Read("drain"),Is.False);
                Assert.That(PlayerPrefs.HasKey("Sound"),Is.EqualTo(saved));
                Assert.That(PlayerPrefs.GetFloat("Sound",.64f),Is.EqualTo(level));
            }

            CheckSilent();
            game.Begin();
            Assert.That(game.Interact(),Is.EqualTo(Action.Buy));
            yield return null;
            CheckSilent();
            game.Visit("M","大手町");
            Assert.That(game.Trip.Use(),Is.EqualTo(Action.Board));
            yield return null;
            CheckSilent();
            game.Home();
            yield return null;
            CheckSilent();
            LogAssert.NoUnexpectedReceived();
        }
    }
}
