using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class CompanionPanelTests
    {
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;

        [UnityTest]
        public IEnumerator ShortcutAndBackKeepASeatedPassengerAndTicket()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            Assert.That(game.StartTicket(2));
            var ticket=game.CurrentTicket;
            var trip=game.Trip;
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            trip.Walk(Vector2.up,1.9f);
            Assert.That(trip.Use(),Is.EqualTo(Action.Sit));
            var seat=trip.Feet;
            Assert.That(game.OpenCompanions(),Is.False);
            var settings=InputSystem.settings;
            var focus=settings.backgroundBehavior;
            var routing=settings.editorInputBehaviorInPlayMode;
            var online=typeof(Journey).GetField("online",Private);
            Keyboard keyboard=null;
            try
            {
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                keyboard=InputSystem.AddDevice<Keyboard>();
                online.SetValue(game,true);
                typeof(Journey).GetMethod("PrepareTokyoRide",Private).Invoke(game,new object[]{true});
                IEnumerator Press(Key key)
                {
                    keyboard.MakeCurrent();
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                }
                yield return Press(Key.P);
                Assert.That(game.Page,Is.EqualTo(Page.Together));
                Assert.That((bool)typeof(Journey).GetField("companionsOpen",Private).GetValue(game));
                Assert.That(game.RequestCompanion(0),Is.False);
                Assert.That(game.AcceptCompanion(),Is.False);
                yield return Press(Key.Escape);
                Assert.That(game.Page,Is.EqualTo(Page.Ride));
                Assert.That(game.CurrentTicket,Is.SameAs(ticket));
                Assert.That(game.Trip,Is.SameAs(trip));
                Assert.That(trip.Seated && trip.Riding);
                Assert.That(trip.Feet,Is.EqualTo(seat));
            }
            finally
            {
                if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
                settings.editorInputBehaviorInPlayMode=routing;
                settings.backgroundBehavior=focus;
                online.SetValue(game,false);
                game.Home();
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator SelectingNameWithTicketRequiresConfirmationAndDepartureClosesIt()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            Assert.That(game.StartTicket(1));
            var ticket=game.CurrentTicket;
            var trip=game.Trip;
            var spot=trip.Feet;
            var type=typeof(Journey);
            var online=type.GetField("online",Private);
            var peers=(IDictionary)type.GetField("peers",Private).GetValue(game);
            var dialog=type.GetField("confirmMeet",Private);
            void Choose()=>type.GetMethod("ChooseMeeting",Private).Invoke(game,new[]{peers[17]});
            void Back()=>type.GetMethod("Back",Private).Invoke(game,null);
            try
            {
                online.SetValue(game,true);
                // The offline scene does not create a Mirror manager. Supply
                // a roster entry directly and leave the transport disconnected.
                var peer=System.Activator.CreateInstance(type.GetNestedType("Peer",BindingFlags.NonPublic),true);
                peer.GetType().GetField("Info").SetValue(peer,new Introduction{id=17,user=202,name="Mika"});
                peers.Add(17,peer);
                game.Show(Page.Together);
                Choose();
                Assert.That(dialog.GetValue(game),Is.SameAs(peers[17]).And.Not.Null);
                Back();
                Assert.That(dialog.GetValue(game),Is.Null);
                Assert.That(game.Page,Is.EqualTo(Page.Together));
                Choose();
                game.Forget(17);
                Assert.That(dialog.GetValue(game),Is.Null);
                Assert.That(game.Trip,Is.SameAs(trip));
                Assert.That(trip.Feet,Is.EqualTo(spot));
                Assert.That(game.CurrentTicket,Is.SameAs(ticket));
            }
            finally
            {
                online.SetValue(game,false);
                game.Forget(17);
                game.Home();
            }
        }
    }
}
