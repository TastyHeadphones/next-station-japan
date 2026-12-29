using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class PocketGuideTests
    {
        [Test]
        public void TicketMapUsesOnlyAvailableServicesAndTheCurrentCardIsFirst()
        {
            foreach(bool demo in new[]{false,true})
            {
                var network=new TokyoNetwork(demo);
                var valid=new HashSet<int>();
                foreach(var line in network.Lines)valid.Add(line.Diagram);
                foreach(var line in network.Lines)
                {
                    var rows=PocketGuide.Cards(line);
                    Assert.AreEqual(line.Diagram,rows.x);
                    var used=new HashSet<int>();
                    for(int i=0;i<4;i++)
                    {
                        int slot=(int)rows[i];
                        Assert.IsTrue(used.Add(slot) && valid.Contains(slot),line.Code+" "+rows);
                    }
                }
                Assert.AreEqual(new Vector4(0,3,4,8),PocketGuide.Cards(network.Line("M")));
            }
        }

        [UnityTest]
        public IEnumerator KeyboardAndDpadPreserveTheSeatCameraTicketAndSharedMesh()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            Assert.IsTrue(game.StartTicket(1));
            var ticket=game.CurrentTicket;
            var trip=game.Trip;
            Assert.AreEqual(Action.Board,trip.Use());
            trip.Walk(Vector2.up,1.9f);
            Assert.AreEqual(Action.Sit,trip.Use());
            var seat=trip.Feet;
            float yaw=trip.Yaw;
            game.ThirdPerson=true;
            var prefs=game.Video;
            var sys=InputSystem.settings;
            var focus=sys.backgroundBehavior;
            var routing=sys.editorInputBehaviorInPlayMode;
            Keyboard keyboard=null;
            Gamepad pad=null;
            try
            {
                sys.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                sys.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                keyboard=InputSystem.AddDevice<Keyboard>();
                pad=InputSystem.AddDevice<Gamepad>();
                yield return null;
                yield return null;
                keyboard.MakeCurrent();
                InputState.Change(keyboard,new KeyboardState(Key.B));
                yield return null;
                yield return null;
                Assert.IsTrue(game.ReadingMap && trip.Seated && game.ThirdPerson);
                var person=(Commuter)typeof(Journey).GetField("visitor",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(game);
                var guide=person.Body.Find("Pocket guide");
                var mesh=guide.GetComponent<MeshFilter>().sharedMesh;
                var head=person.Body.Find("Hips/Jacket/Head").GetComponent<MeshRenderer>();
                Assert.IsTrue(guide.gameObject.activeInHierarchy && !head.enabled);
                var texture=head.sharedMaterial.GetTexture("_Faces");
                Assert.AreEqual(1536,texture.width);
                Assert.AreEqual(1024,texture.height);
                Assert.That(head.sharedMaterial.GetTexture("_Cards"),Is.Not.Null);
                var props=new MaterialPropertyBlock();
                guide.GetComponent<MeshRenderer>().GetPropertyBlock(props);
                Assert.AreEqual(new Vector4(3,0,4,8),props.GetVector("_Rows"));
                var camera=game.View;
                var centre=camera.WorldToViewportPoint(person.GuideCentre);
                Assert.That(centre.x,Is.InRange(.45f,.55f));
                Assert.That(centre.y,Is.InRange(.45f,.55f));
                Assert.That(centre.z,Is.InRange(.35f,.85f));
                InputState.Change(keyboard,new KeyboardState());
                yield return null;
                yield return null;
                Assert.IsFalse(game.ReadingMap || guide.gameObject.activeSelf);
                Assert.IsTrue(head.enabled);
                Assert.That(camera.fieldOfView,Is.EqualTo(prefs.FieldOfView-2).Within(.15f));
                pad.MakeCurrent();
                InputState.Change(pad,new GamepadState().WithButton(GamepadButton.DpadUp));
                yield return null;
                yield return null;
                Assert.IsTrue(game.ReadingMap && guide.gameObject.activeSelf);
                Assert.AreSame(mesh,guide.GetComponent<MeshFilter>().sharedMesh);
                Assert.AreSame(ticket,game.CurrentTicket);
                Assert.AreEqual(seat,trip.Feet);
                Assert.AreEqual(yaw,trip.Yaw);
                Assert.AreEqual(prefs,game.Video);
                game.Show(Page.Pause);
                yield return null;
                Assert.IsFalse(game.ReadingMap || guide.gameObject.activeSelf);
                game.Show(Page.Ride);
                yield return null;
                Assert.IsTrue(game.ReadingMap);
                Assert.AreEqual(Action.Stand,trip.Use());
                yield return null;
                Assert.IsFalse(game.ReadingMap || guide.gameObject.activeSelf);
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
                if(pad!=null)InputSystem.RemoveDevice(pad);
                sys.editorInputBehaviorInPlayMode=routing;
                sys.backgroundBehavior=focus;
                game.Home();
            }
        }
    }
}
