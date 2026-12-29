using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class StationCrowdTests
    {
        static int Walkers(Transform group)
        {
            int count=0;
            foreach(Transform child in group)
                if(child.name=="Passenger" && child.gameObject.activeInHierarchy)count++;
            return count;
        }

        [UnityTest]
        public IEnumerator LiveCrowdPreviewPreservesTheTrainAndReusesPedestrians()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            game.Visit("M","大手町");
            game.Show(Page.Options);
            var trip=game.Trip;
            float time=trip.Time;
            var options=VideoSettings.Preset(2);
            options.crowd=1;
            game.ApplyVideo(options);
            yield return null;
            var group=GameObject.Find("乗換客").transform;
            int busy=Walkers(group);
            int allocated=group.childCount;
            Assert.That(busy,Is.InRange(8,36));
            foreach(int setting in new[]{-2,-1,0,1,-2,1})
            {
                options.crowd=setting;
                game.ApplyVideo(options);
                yield return null;
                int count=Walkers(group);
                Assert.That(count,Is.InRange(setting==-2?0:1,options.CrowdLimit));
                if(setting==1)Assert.That(count,Is.EqualTo(busy));
                if(setting==-1)Assert.That(count,Is.LessThan(busy));
                Assert.That(group.childCount,Is.EqualTo(allocated));
                Assert.That(game.Trip,Is.SameAs(trip));
                Assert.That(trip.Time,Is.EqualTo(time));
                Assert.That(trip.Prompt,Is.EqualTo(Action.Board));
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator StandingCommutersStayOnTheTrainAsTheStationLeavesView()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            game.Visit("M","大手町");
            game.Show(Page.Options);
            var options=VideoSettings.Preset(2);
            options.crowd=1;
            game.ApplyVideo(options);
            var t=game.Trip;
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
            t.Feet=Vector3.zero;
            t.Advance(29-t.Time);
            yield return null;
            var group=GameObject.Find("乗換客").transform;
            var riders=new System.Collections.Generic.Dictionary<Transform,Vector3>();
            foreach(Transform body in group)
                if(body.gameObject.activeInHierarchy && Mathf.Abs(body.position.x)<1.4f && Mathf.Abs(body.position.y)<.1f)
                    riders.Add(body,body.position);
            Assert.That(riders.Count,Is.EqualTo(4));
            t.Advance(t.Dwell-t.Time+38);
            Assert.That(t.Travel,Is.GreaterThan(395));
            yield return null;
            foreach(var rider in riders)
            {
                Assert.That(rider.Key.gameObject.activeInHierarchy);
                Assert.That((rider.Key.position-rider.Value).magnitude,Is.LessThan(.001f));
            }
            LogAssert.NoUnexpectedReceived();
        }
    }
}
