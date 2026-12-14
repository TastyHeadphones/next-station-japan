using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class TokyoJourneyTests
    {
        [UnityTest]
        public IEnumerator BoardAtTokyoSitTransferAndReturnToShiosai()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var j=Object.FindAnyObjectByType<Journey>();
            j.Visit("M","東京",-1);
            var t=j.Trip;
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
            for(int i=0;i<19;i++)t.Walk(Vector2.up,.1f);
            Assert.That(t.Use(),Is.EqualTo(Action.Sit));
            yield return null;
            yield return null;
            Assert.That(j.View.transform.position.y,Is.InRange(1.11f,1.25f));
            t.Skip();t.Advance(.3f);
            yield return null;
            Assert.That(t.Boarding,Is.False);
            j.Show(Page.Pause);
            float paused=t.Time;
            yield return null;
            Assert.That(t.Time,Is.EqualTo(paused));
            j.Show(Page.Ride);
            t.Skip();t.Advance(8.3f);
            yield return null;
            Assert.That(t.Stop.Name,Is.EqualTo("大手町"));
            t.Advance(3);
            Assert.That(t.Use(),Is.EqualTo(Action.Stand));
            t.Yaw=180;
            for(int i=0;i<19;i++)t.Walk(Vector2.up,.1f);
            Assert.That(t.Use(),Is.EqualTo(Action.Leave));
            j.Visit("T",t.Stop.Name,1);
            yield return null;
            Assert.That(j.Trip.Next.Name,Is.EqualTo("日本橋"));
            j.Visit("S","新宿");
            yield return null;
            Assert.That(j.Trip.Next.Name,Is.EqualTo("新宿三丁目"));
            j.Visit("JC","御茶ノ水");
            yield return null;
            Assert.That(j.Trip.Stop.Daylight);
            j.Begin();
            yield return null;
            Assert.That(j.InTokyo,Is.False);
            Assert.That(j.Interact(),Is.EqualTo(Action.Buy));
            j.Home();
            yield return null;
            Assert.That(j.Page,Is.EqualTo(Page.Title));
            LogAssert.NoUnexpectedReceived();
        }
    }
}
