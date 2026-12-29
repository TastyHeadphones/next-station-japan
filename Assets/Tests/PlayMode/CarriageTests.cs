using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class CarriageTests
    {
        [UnityTest]
        public IEnumerator IndicatorsFollowTheMovingLeavesUntilTheyAreFullyClosed()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            float scale=Time.timeScale;
            try
            {
                Time.timeScale=0;
                Assert.That(game.StartTicket(2));
                var trip=game.Trip;
                foreach(float phase in new[]{5,trip.Dwell-2,trip.Dwell-.5f,trip.Dwell+1})
                {
                    trip.Advance(phase-trip.Time);
                    yield return null;
                    yield return null;
                    int cars=0;
                    foreach(var mesh in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                    {
                        if(mesh.name!="Door indicators" || !mesh.transform.parent.gameObject.activeInHierarchy)continue;
                        var lamp=mesh.transform;
                        var car=lamp.parent;
                        int side=0;
                        for(int j=0;j<4;j++)
                            if(Mathf.Abs(car.GetChild(j).localPosition.z)>.00001f)side=j<2?-1:1;
                        Assert.AreEqual(side!=0,mesh.gameObject.activeSelf);
                        if(side!=0)Assert.AreEqual(side,Mathf.Sign((lamp.localRotation*Vector3.right).x));
                        if(Mathf.Abs(car.parent.localPosition.x)>.01f)continue;
                        Assert.AreEqual(trip.DoorOpen>0?trip.Side:0,side);
                        cars++;
                    }
                    Assert.AreEqual(trip.Line.Cars,cars);
                }
            }
            finally
            {
                Time.timeScale=scale;
                game.Home();
            }
        }

        [UnityTest]
        public IEnumerator ReadTheMapFromASeatAndKeepTheTicket()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            Assert.That(game.StartTicket(1));
            var ticket=game.CurrentTicket;
            var trip=game.Trip;
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            trip.Walk(Vector2.up,1.9f);
            Assert.That(trip.Use(),Is.EqualTo(Action.Sit));
            var seat=trip.Feet;
            var video=game.Video;
            game.ThirdPerson=true;
            // The headless editor has no focused Game view. Route events to
            // the virtual keyboard for this test without editing the project.
            var settings=InputSystem.settings;
            var focus=settings.backgroundBehavior;
            var routing=settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard=null;
            try
            {
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                keyboard=InputSystem.AddDevice<Keyboard>();
                yield return null;
                yield return null;
                Assert.That(Mathf.Abs(game.View.transform.position.x),Is.LessThan(.4f));
                keyboard.MakeCurrent();InputState.Change(keyboard,new KeyboardState(Key.Z));
                yield return new WaitForSecondsRealtime(.36f);
                yield return null;
                Assert.That(game.View.fieldOfView,Is.EqualTo(21).Within(.15));
                Assert.That(game.View.transform.position.x,Is.EqualTo(seat.x).Within(.03f));
                Assert.That(game.ThirdPerson);
                keyboard.MakeCurrent();InputState.Change(keyboard,new KeyboardState());
                yield return new WaitForSecondsRealtime(.36f);
                yield return null;
                Assert.That(game.View.fieldOfView,Is.EqualTo(video.FieldOfView-2).Within(.15));
                Assert.That(Mathf.Abs(game.View.transform.position.x),Is.LessThan(.4f));
                keyboard.MakeCurrent();InputState.Change(keyboard,new KeyboardState(Key.Z));
                yield return new WaitForSecondsRealtime(.3f);
                game.Show(Page.Pause);
                yield return null;
                yield return null;
                Assert.That(game.View.fieldOfView,Is.EqualTo(video.FieldOfView-2).Within(.15));
                Assert.That(game.Video,Is.EqualTo(video));
                Assert.That(game.CurrentTicket,Is.SameAs(ticket));
                Assert.That(trip.Seated && trip.Riding);
                Assert.That(trip.Feet,Is.EqualTo(seat));
            }
            finally
            {
                if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
                settings.editorInputBehaviorInPlayMode=routing;
                settings.backgroundBehavior=focus;
                game.Home();
            }
            LogAssert.NoUnexpectedReceived();
        }
    }
}
