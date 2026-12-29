using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Rendering;

namespace Shiosai.Tests
{
    public sealed class WestJourneyTests
    {
        [UnityTest]
        public IEnumerator FollowThePublicPassageToTheOtherIsland()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            game.Visit("M","新宿",1);
            yield return null;
            var t=game.Trip;
            var west=t.West;
            Assert.That(west,Is.Not.Null);
            void Walk(float x,float z)
            {
                var d=new Vector3(x,0,z)-west.Position;
                d.y=0;
                float bearing=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
                int n=Mathf.CeilToInt(d.magnitude/.14f);
                for(int i=0;i<n;i++)
                {
                    t.Yaw=bearing-west.Bearing;
                    t.Walk(Vector2.up,d.magnitude/n);
                }
                Assert.That(west.Position.x,Is.EqualTo(x).Within(.033f));
                Assert.That(west.Position.z,Is.EqualTo(z).Within(.033f));
                Assert.That(t.West,Is.SameAs(west));
                Assert.That(game.Page,Is.EqualTo(Page.Ride));
            }
            Walk(-34.05f,west.Position.z);
            Walk(-34.05f,.59f);
            Walk(-47, .59f);
            Assert.That(t.AtStairs,Is.False);
            Assert.That(west.Level,Is.EqualTo(1));
            Assert.That(t.Prompt,Is.EqualTo(Action.None));
            yield return null;
            Walk(-60,.59f);Walk(-79,0);Walk(-119,0);Walk(-119,-179);
            yield return null;
            Assert.That(west.Hall);
            Assert.That(t.Line.Code,Is.EqualTo("M"));
            game.ThirdPerson=true;
            yield return null;
            Walk(-119,-270.9f);
            yield return null;
            yield return null;
            // The test coroutine resumes before LateUpdate. Sample actual
            // rendering to detect a one-frame jump between the two rail axes.
            // Walking in a coroutine can change the trip after Journey.Update
            // but before the renderer. Measure against the rendered floor.
            var hall=GameObject.Find("新宿 • 西口地下通路").transform;
            float baseline=hall.InverseTransformPoint(game.View.transform.position).y,drift=0;
            float initial=hall.position.y,turn=0;
            var forward=hall.InverseTransformDirection(game.View.transform.forward);
            void Measure(Camera camera)
            {
                var height=hall.InverseTransformPoint(camera.transform.position).y;
                drift=Mathf.Max(drift,Mathf.Abs(height-baseline));
                turn=Mathf.Max(turn,Vector3.Angle(forward,hall.InverseTransformDirection(camera.transform.forward)));
            }
            void Sample(ScriptableRenderContext _,Camera camera)
            {
                if(camera==game.View)Measure(camera);
            }
            // Keep one heading across the actual change of frame. Re-aiming
            // at a waypoint here would also measure steering error.
            float yaw=t.Yaw+west.Bearing;
            t.Walk(Vector2.up,.3f);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(yaw,t.Yaw+west.Bearing)),Is.LessThan(.1f));
            Assert.That(t.Line.Code,Is.EqualTo("S"));
            RenderPipelineManager.beginCameraRendering+=Sample;
            try
            {
                yield return null;
                yield return null;
            }
            finally{RenderPipelineManager.beginCameraRendering-=Sample;}
            // Batch tests can run without a Game View. Check the settled
            // camera in every environment and every rendered frame above.
            Assert.That(hall.position.y-initial,Is.EqualTo(18).Within(.01f));
            Measure(game.View);
            Assert.That(drift,Is.LessThan(.02f));
            Assert.That(turn,Is.LessThan(.1f));
            Assert.That(game.View.transform.position.y-t.Feet.y,Is.InRange(1,2.6f));
            game.ThirdPerson=false;
            Walk(-119,-378);Walk(-88.41f,-378);Walk(-88.41f,-393);
            yield return null;
            Walk(-88.41f,-419);
            Assert.That(west.Level,Is.EqualTo(3));
            Assert.That(west.OnStairs);
            yield return null;
            Walk(-88.41f,-443.59f);Walk(-150.5f,-443.59f);Walk(-150.5f,-438.7f);
            Assert.That(west.Level,Is.EqualTo(5));
            Assert.That(west.OnPlatform);
            Assert.That(t.Stop.Name,Is.EqualTo("新宿"));
            t.Skip();
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
            yield return null;
            Assert.That(t.Riding);
            Assert.That(game.Trip,Is.SameAs(t));
            Assert.That(t.Next.Name,Is.EqualTo("新宿三丁目"));
            game.Home();
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
    }
}
