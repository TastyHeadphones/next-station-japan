using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class OtemachiFixturesTests
    {
        [UnityTest]
        public IEnumerator FloorLightingStaysWithTheInterchangeWhenTheWorldTurns()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            game.Visit("M","大手町");
            game.Show(Page.Options);
            var high=VideoSettings.Preset(2);
            game.ApplyVideo(high);
            yield return null;
            var station=GameObject.Find("大手町 • 昭和55年");
            Assert.IsNotNull(station);
            var block=new MaterialPropertyBlock();
            var fields=new Dictionary<MeshRenderer,Texture>();
            int platforms=0,halls=0,stairs=0,pixels=0;
            RenderTexture reflection=null;
            foreach(var renderer in station.GetComponentsInChildren<MeshRenderer>())
            {
                string room=renderer.name;
                if(room=="ホーム")platforms++;
                else if(room=="改札口 • 地下道")halls++;
                else if(room=="御影石")stairs++;
                else continue;
                renderer.GetPropertyBlock(block);
                var texture=block.GetTexture("_TubeMap") as Texture2D;
                Assert.IsNotNull(texture,room);
                Assert.That(texture.isReadable,Is.False);
                Assert.That(texture.format,Is.EqualTo(TextureFormat.RGBA32));
                Assert.That(texture.wrapMode,Is.EqualTo(TextureWrapMode.Clamp));
                Assert.That(block.GetVector("_TubeRect").z,Is.GreaterThan(0));
                if(room!="御影石")Assert.IsNotNull(block.GetTexture("_ContactMap"),room);
                pixels+=texture.width*texture.height;
                fields.Add(renderer,texture);
                var material=renderer.sharedMaterial;
                Assert.That(material.HasProperty("_Reflected"));
                var rt=material.GetTexture("_Reflected") as RenderTexture;
                Assert.IsNotNull(rt);
                if(reflection==null)reflection=rt;
                Assert.AreSame(reflection,rt);
            }
            Assert.That(platforms,Is.EqualTo(5));
            Assert.That(halls,Is.EqualTo(2));
            Assert.That(stairs,Is.EqualTo(12));
            Assert.That(pixels,Is.LessThan(950000));
            foreach(var code in new[]{"T","C","I","M"})
            {
                game.Visit(code,"大手町");
                game.Show(Page.Options);
                game.ApplyVideo(VideoSettings.Preset(code=="C"?0:3));
                yield return null;
                foreach(var pair in fields)
                {
                    pair.Key.GetPropertyBlock(block);
                    Assert.AreSame(pair.Value,block.GetTexture("_TubeMap"));
                }
                if(code=="C")Assert.That(Shader.GetGlobalFloat("_ReflectOn"),Is.Zero);
            }
            game.Home();
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
    }
}
