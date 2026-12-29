using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class JourneyTests
    {
        [UnityTest]
        public IEnumerator TimetableWeatherAndOfflinePause()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            game.Begin();
            game.Show(Page.Pause);
            double pausedAt=game.Clock;
            yield return null;
            Assert.That(game.Clock,Is.EqualTo(pausedAt));
            game.WaitFor(1);
            Assert.That(game.Clock,Is.EqualTo(pausedAt),"Waiting requires a validated ticket");
            game.Rider.Inside=game.Rider.Ticket=true;
            game.WaitFor(2);
            Assert.That(game.Page,Is.EqualTo(Page.Ride));
            Assert.That(game.Train.Trip.Kind,Is.EqualTo(Service.Express));
            Assert.That(game.Train.CanBoard);
            for(int mode=0;mode<4;mode++)
            {
                game.Weather=game.Season=game.Hour=mode;
                yield return null;
                Assert.That(game.View.enabled);
                Assert.That(Shader.GetGlobalFloat("_Day"),Is.InRange(0f,1f));
            }
            game.Home();
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator RideTheWholeLineAndReturnThroughAGate()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            Assert.That(game.Page,Is.EqualTo(Page.Title));
            game.Begin();
            var p=game.Rider;
            Assert.That(game.Interact(),Is.EqualTo(Action.Buy));
            Assert.That(p.Credits,Is.EqualTo(2000-Passenger.Fare));
            for(int i=0;i<46;i++) p.Walk(Vector2.up,.1f,game.Train);
            Assert.That(game.Interact(),Is.EqualTo(Action.Enter));
            for(int i=0;i<49;i++) p.Walk(Vector2.up,.1f,game.Train);
            Assert.That(game.Interact(),Is.EqualTo(Action.Board));
            for(int i=0;i<27;i++)p.Walk(Vector2.up,.1f,game.Train);
            Assert.That(game.Interact(),Is.EqualTo(Action.Sit));
            yield return null;
            yield return null; // Cinemachine commits the camera during LateUpdate.
            Assert.That(game.View.transform.position.y,Is.InRange(1.1f,1.25f));
            game.ThirdPerson=true;
            int visits=p.Journeys;
            double t=0;
            for(int i=0;i<2;i++)
            {
                var leg=Line.Legs[i];
                game.Sync(new Schedule{version=RailClock.Protocol,time=t+leg.Dwell+leg.Run*.5f});
                yield return null;
                Assert.That(game.Train.Speed,Is.GreaterThan(0));
                Assert.That(game.Train.CanBoard,Is.False);
                Assert.That(game.Car.position.z,Is.EqualTo(game.Train.Z).Within(.02f));
                Assert.That(Mathf.Abs(game.Position.z-game.Car.position.z),Is.LessThan(9));
                t+=leg.Duration;
                game.Sync(new Schedule{version=RailClock.Protocol,time=t+4});
                yield return null;
                Assert.That(game.Train.Station,Is.EqualTo(i+1));
                Assert.That(game.Train.CanBoard);
            }
            Assert.That(game.Interact(),Is.EqualTo(Action.Stand));
            p.Yaw=180;
            for(int i=0;i<26;i++)p.Walk(Vector2.up,.1f,game.Train);
            Assert.That(p.Use(game.Train),Is.EqualTo(Action.Leave));
            Assert.That(p.Journeys,Is.EqualTo(visits+1));
            Assert.That(p.Station,Is.EqualTo(2));
            for(int i=0;i<55;i++)p.Walk(Vector2.up,.1f,game.Train);
            Assert.That(p.Use(game.Train),Is.EqualTo(Action.Exit));
            Assert.That(p.Inside,Is.False);
            Assert.That(p.Ticket);
            game.Home();
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
    }
}
