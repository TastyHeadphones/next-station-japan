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
        public IEnumerator JournalPausesSoloAndMalformedSchedulesLeaveAValidClock()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            game.Visit("M","大手町");
            game.Show(Page.Journal);
            float at=game.Trip.Time;
            double old=game.Clock;
            yield return null;
            Assert.That(game.Trip.Time,Is.EqualTo(at));
            game.Sync(new Schedule {time=22});
            game.Sync(new Schedule {time=double.NaN,version=RailClock.Protocol});
            Assert.That(game.Clock,Is.EqualTo(old));
            game.Show(Page.Ride);
            yield return null;
            Assert.That(game.Trip.Time,Is.GreaterThan(at));
            game.Home();
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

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
            // Use the south bridge, bank passage and divided stair without
            // changing the selected journey or leaving the passenger camera.
            void Walk(float x,float z)
            {
                Vector3 delta=new Vector3(x,0,z)-t.Hub.Position;
                delta.y=0;
                t.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg-t.Hub.Bearing;
                t.Walk(Vector2.up,delta.magnitude);
                Assert.That(t.Hub.Position.x,Is.EqualTo(x).Within(.02f));
                Assert.That(t.Hub.Position.z,Is.EqualTo(z).Within(.02f));
                Assert.That(j.Page,Is.EqualTo(Page.Ride));
            }
            Walk(205.88f,t.Hub.Position.z);
            Walk(205.88f,183);
            yield return null;
            Walk(172,183);
            Walk(172,-2.6f);
            yield return null;
            Walk(201,-2.6f);
            Walk(201,.61f);
            yield return null;
            Walk(223,.61f);
            Assert.That(t.Hub.OnPlatform);
            Assert.That(j.Trip,Is.SameAs(t));
            Assert.That(t.Line.Code,Is.EqualTo("T"));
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
