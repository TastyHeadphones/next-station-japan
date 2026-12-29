using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class RiverJourneyTests
    {
        // Sample the same window on all three approaches in the running scene.
        // Holding Options open freezes only the solo clock between samples.
        [UnityTest]
        public IEnumerator DaylightIsBoundedAndTheLocalPassengerFollowsTheirOwnCar()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            foreach(string code in new[]{"M","JB","JC"})
            {
                game.Visit(code,"御茶ノ水",code=="JC"?-1:1);
                game.Show(Page.Options);
                var t=game.Trip;
                Assert.That(t.Use(),Is.EqualTo(Action.Board));
                t.Feet=new(.49f,0,-4.91f);
                t.Yaw=90;
                float elapsed=0;
                foreach(float d in new[]{99f,128f,164f,220f,310f})
                {
                    float a=0,b=t.Run;
                    for(int k=0;k<21;k++)
                    {
                        float mid=(a+b)*.5f;
                        if(t.Path(mid)<d)a=mid;else b=mid;
                    }
                    if(elapsed==0)t.Advance(t.Dwell-t.Time);
                    t.Advance(a-elapsed);
                    elapsed=a;
                    yield return null;
                    yield return null;
                    Assert.That(t.Travel,Is.EqualTo(d).Within(.01f));
                    Assert.That(Shader.GetGlobalVector("_Showa").z,
                        Is.EqualTo(code=="M" && d!=128?1f:0f),code+" @ "+d);
                    Assert.That(GameObject.Find("御茶ノ水 • 神田川"),Is.Not.Null);
                    if(code!="JB")continue;
                    string name=t.Line.Operator+" • "+t.Line.Name;
                    var train=GameObject.Find("東京 • 昭和55年/"+t.Line.Name+"/"+name);
                    Assert.That(train,Is.Not.Null);
                    var coach=train.transform.Find("Car "+(1+t.Line.Car(t.Feet.z)));
                    var eye=coach.InverseTransformPoint(game.View.transform.position);
                    Assert.That(eye.x,Is.EqualTo(t.Feet.x).Within(.04f));
                    Assert.That(eye.y,Is.EqualTo(1.609f).Within(.04f));
                    Assert.That(eye.z,Is.EqualTo(t.Feet.z-t.Line.Centre(t.Line.Car(t.Feet.z))).Within(.04f));
                }
            }
            game.Visit("T","大手町");
            yield return null;
            Assert.That(GameObject.Find("御茶ノ水 • 神田川"),Is.Null);
            Assert.That(Shader.GetGlobalFloat("_KandaTunnel"),Is.Zero);
            game.Home();
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
    }
}
