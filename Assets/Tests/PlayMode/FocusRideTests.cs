using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class FocusRideTests
    {
        [UnityTest]
        public IEnumerator FocusRingIsTemporaryAndNeverBlursThePocketGuide()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            Assert.That(game.StartTicket(1));
            var t=game.Trip;
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
            t.Walk(Vector2.up,1.9f);
            Assert.That(t.Use(),Is.EqualTo(Action.Sit));
            var seat=t.Feet;
            var ticket=game.CurrentTicket;
            var settings=InputSystem.settings;
            var focus=settings.backgroundBehavior;
            var input=settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard=null;
            Gamepad pad=null;
            var before=game.Video;
            try
            {
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                keyboard=InputSystem.AddDevice<Keyboard>();
                pad=InputSystem.AddDevice<Gamepad>();
                keyboard.MakeCurrent();pad.MakeCurrent();
                var setup=VideoSettings.Preset(2);
                setup.focus=8;setup.aperture=1;
                game.ApplyVideo(setup);
                yield return null;
                Assert.That(game.LensDistance,Is.EqualTo(2));
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Z,Key.RightBracket));
                yield return null;
                yield return null;
                Assert.That(game.LensDistance,Is.EqualTo(2.5f));
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.B));
                yield return null;
                yield return null;
                Assert.That(game.ReadingMap);
                Assert.That(game.LensDistance,Is.Zero);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                var zoom=new GamepadState{leftTrigger=1};
                InputSystem.QueueStateEvent(pad,zoom.WithButton(GamepadButton.DpadLeft));
                yield return null;
                yield return null;
                Assert.That(game.LensDistance,Is.EqualTo(1.8f));
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return new WaitForSecondsRealtime(.35f);
                Assert.That(game.LensDistance,Is.EqualTo(2));
                Assert.That(game.Video,Is.EqualTo(setup));
                Assert.That(game.CurrentTicket,Is.SameAs(ticket));
                Assert.That(t.Feet,Is.EqualTo(seat));
                game.Show(Page.Options);
                game.Show(Page.Graphics);
                game.ApplyVideo(VideoSettings.Preset(0));
                yield return null;
                Assert.That(game.LensDistance,Is.Zero);
                game.Show(Page.Options);
                yield return null;
                Assert.That(game.Video,Is.EqualTo(before));
                Assert.That(game.LensDistance,Is.EqualTo(before.FocusMetres));
            }
            finally
            {
                if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
                if(pad!=null)InputSystem.RemoveDevice(pad);
                settings.editorInputBehaviorInPlayMode=input;
                settings.backgroundBehavior=focus;
                game.ApplyVideo(before);
                game.Home();
            }
        }

        [UnityTest]
        public IEnumerator NoSkyBetweenTheMarunouchiTrackBedsOnDeparture()
        {
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Requires a rendered frame.");
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            var original=game.Video;
            game.Weather=0;game.Hour=1;
            game.Visit("M","大手町");
            game.Show(Page.Options);
            game.ApplyVideo(VideoSettings.Preset(2));
            var t=game.Trip;
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
            t.Advance(t.Dwell-t.Time+15);
            t.Feet=new Vector3(.04f,0,-5.68f);t.Yaw=36;t.Pitch=-10;
            var camera=game.View;
            var target=camera.targetTexture;
            var active=RenderTexture.active;
            var image=RenderTexture.GetTemporary(640,360,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var sample=new Texture2D(140,146,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=image;
                yield return null;
                yield return null;
                camera.Render();
                RenderTexture.active=image;
                sample.ReadPixels(new Rect(410,6,140,146),0,0);
                int sky=0;
                foreach(var p in sample.GetPixels32())
                    if(p.b>150 && p.b>p.r+16 && p.g>p.r+10)sky++;
                Assert.That(sky,Is.LessThan(250),"Daylight through the off-side track opening");
                var rack=GameObject.Find("網棚");
                Assert.That(rack,Is.Not.Null);
                var prints=rack.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_CarriagePrint");
                Assert.That(prints,Is.Not.Null);
                Assert.AreEqual(1536,prints.width);
                Assert.AreEqual(2048,prints.height);
#if UNITY_EDITOR
                var different=new System.Collections.Generic.HashSet<int>();
                var train=rack.transform.parent.parent;
                foreach(Transform car in train)
                {
                    var storage=car.Find("網棚");
                    if(!storage)continue;
                    int first=-1;
                    // The runtime discards CPU copies after upload. Inspect
                    // the Editor snapshot without retaining them on players.
                    var mesh=storage.GetComponent<MeshFilter>().sharedMesh;
                    using var data=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);
                    using var colours=new Unity.Collections.NativeArray<Color32>(mesh.vertexCount,Unity.Collections.Allocator.Temp);
                    data[0].GetColors(colours);
                    foreach(var vertex in colours)
                    {
                        int ink=vertex.a;
                        if(ink==42 || ink>=50 && ink<=53){first=ink;break;}
                    }
                    Assert.AreNotEqual(-1,first,car.name);
                    different.Add(first);
                }
                Assert.AreEqual(5,different.Count,"All five campaigns rotate between the six coaches");
#endif
            }
            finally
            {
                camera.targetTexture=target;RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(image);
                Object.Destroy(sample);
                game.ApplyVideo(original);
                game.Home();
            }
        }
    }
}
