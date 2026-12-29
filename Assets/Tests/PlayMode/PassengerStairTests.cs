using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class PassengerStairTests
    {
        Commuter local,remote;
        TokyoNetwork network;
        TokyoTrip trip;
        readonly MaterialPropertyBlock block=new();

        [UnitySetUp]
        public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            network=new TokyoNetwork(false);
            var m=network.Line("M");
            trip=new TokyoTrip(m,m.Index("大手町"),1);
            local=new Commuter(null,0x463f39,0);
            remote=new Commuter(null,0x463f39,0);
        }

        [TearDown]
        public void Cleanup()
        {
            if(local?.Body)Object.Destroy(local.Body.gameObject);
            if(remote?.Body)Object.Destroy(remote.Body.gameObject);
        }

        [Test]
        public void CarriagePosturesKeepTheFeetPlantedAndTheMapReadable()
        {
            var set=typeof(Commuter).GetMethod("SeatManner",
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var head=local.Body.Find("Hips/Jacket/Head");
            var contact=local.Body.Find("Contact").GetComponent<MeshRenderer>();
            float Facing(int posture)
            {
                set.Invoke(local,new object[]{posture});
                local.Pose(Vector3.zero,0,true,false);
                contact.GetPropertyBlock(block);
                float lead=block.GetFloat("_ShoeLead");
                var hips=local.Body.Find("Hips");
                var l=hips.GetChild(1).Find("Shin");
                var r=hips.GetChild(2).Find("Shin");
                Vector3 Ankle(Transform shin)=>local.Body.InverseTransformPoint(shin.TransformPoint(0,-.364f,0));
                Assert.That(Ankle(l).z-Ankle(r).z,Is.EqualTo(2*lead).Within(.001f));
                Assert.That(Ankle(l).y,Is.EqualTo(.09f).Within(.001f));
                Assert.That(Ankle(r).y,Is.EqualTo(.09f).Within(.001f));
                return head.forward.x;
            }
            Facing(0);
            Assert.Less(head.forward.y,-.48f);
            Assert.Less(Facing(1),-.12f);
            Assert.Greater(Facing(2),.12f);
            local.ReadMap(network.Line("C"));
            Facing(1);
            var grip=local.RightGrip;
            Facing(2);
            Assert.Less(Vector3.Distance(grip,local.RightGrip),.001f);
            local.ReadMap(null);
            local.Pose(Vector3.zero,0,false,false);
            contact.GetPropertyBlock(block);
            Assert.AreEqual(0,block.GetFloat("_ShoeLead"));
        }

        [Test]
        public void CrossingTheCameraPreservesThePassengerAndTheGuide()
        {
            var head=remote.Body.Find("Hips/Jacket/Head");
            Vector3 eye=head.position;
            var surface=head.GetComponent<MeshRenderer>();
            remote.ClearLens(eye);
            Assert.That(surface.forceRenderingOff,Is.True);
            remote.ReadMap(network.Line("M"));
            var map=remote.Body.Find("Pocket guide").GetComponent<MeshRenderer>();
            Assert.That(map.forceRenderingOff,Is.True);
            Assert.That(remote.Body.gameObject.activeSelf,Is.True);
            remote.ClearLens(eye+Vector3.right*.25f);
            Assert.That(remote.CameraInside,Is.True,"Small changes must not flicker.");
            remote.ClearLens(eye+Vector3.right*.65f);
            Assert.That(surface.forceRenderingOff || map.forceRenderingOff,Is.False);
            Assert.That(map.gameObject.activeSelf && map.enabled && surface.enabled,Is.True);
            remote.ClearLens(eye+Vector3.right*.25f);
            Assert.That(remote.CameraInside,Is.False);
        }

        // Follow the sole through the ankle transform applied in the shader.
        // Check the centred stance and both ends against the same stone tread.
        void Support(Commuter who,Vector3 axis,float centre,float top)
        {
            var contact=who.Body.Find("Contact");
            Assert.That(contact.position.y-top,Is.InRange(.009f,.013f));
            Assert.That(Vector3.Dot(axis,contact.position),Is.EqualTo(centre).Within(.001f));
            int leg=contact.localPosition.x>0?1:0;
            var shin=who.Body.Find("Hips").GetChild(leg+1).Find("Shin");
            shin.GetComponent<MeshRenderer>().GetPropertyBlock(block);
            var v=block.GetVector("_Ankle");
            var ankle=new Quaternion(v.x,v.y,v.z,v.w);
            foreach(float z in new[]{-.077f,.069f,.215f})
            {
                var sole=shin.TransformPoint(new Vector3(0,-.364f,0)+ankle*new Vector3(0,-.09f,z));
                Assert.That(sole.y,Is.EqualTo(top).Within(.001f));
                Assert.That(Mathf.Abs(Vector3.Dot(axis,sole)-centre),Is.LessThan(.16f));
            }
        }

        [UnityTest]
        public IEnumerator StationBoardsFaceBothApproachesAndNameTheTrackUnderneath()
        {
            var game=Object.FindAnyObjectByType<Journey>();
            game.Visit("C","大手町",1);
            game.Show(Page.Options);
            yield return null;
            var station=GameObject.Find("大手町 • 昭和55年");
            Assert.IsNotNull(station);
            int housings=0,platforms=0,wallNumbers=0;
            foreach(Transform deck in station.transform)
            foreach(string code in new[]{"M","T","C","I"})
            {
                var line=game.Network1980.Line(code);
                if(deck.name!=line.Name)continue;
                platforms++;
                int count=0;
                foreach(Transform lightbox in deck)
                {
                    if(lightbox.name=="大手町")
                    {
                        // Each wall sits on the other side of its rail.
                        // On the paired platforms the wall is behind the rider.
                        var hand=lightbox.localPosition.x>0?1:-1;
                        int way=InterchangeTrack.Number(line,line.Index("大手町"),-hand);
                        Assert.IsNotNull(lightbox.Find(way.ToString()),"Number beside station name on "+code);
                        wallNumbers++;
                        continue;
                    }
                    if(lightbox.name!="番線")continue;
                    int sign=lightbox.localPosition.x>0?1:-1;
                    int direction=code=="M"?sign:-sign;
                    int track=InterchangeTrack.Number(line,line.Index("大手町"),direction);
                    string destination=line.Stops[direction>0?line.Count-1:0].Roman;
                    int faces=0;
                    foreach(Transform face in lightbox)
                    {
                        if(face.name!="行先")continue;
                        Assert.IsNotNull(face.Find(track.ToString()));
                        Assert.IsNotNull(face.Find(destination));
                        Assert.IsNotNull(face.Find(line.Direction(0,direction)+"方面"));
                        Assert.That(Vector3.Dot(face.forward,lightbox.forward),Is.EqualTo(faces==0?1:-1).Within(.001f));
                        faces++;
                    }
                    Assert.AreEqual(2,faces);
                    count++;
                }
                Assert.AreEqual(code=="M"?5:16,count,code);
                housings+=count;
            }
            Assert.AreEqual(5,platforms);
            Assert.AreEqual(58,housings);
            Assert.AreEqual(96,wallNumbers);
        }

        [UnityTest]
        public IEnumerator ShoulderCameraDipsUnderTheTransferBoardOnBothPlatforms()
        {
            var game=Object.FindAnyObjectByType<Journey>();
            foreach(int sign in new[]{1,-1})
            {
                game.Visit("M","大手町",sign);
                game.ThirdPerson=true;
                game.Show(Page.Options);
                var t=game.Trip;
                t.Yaw=0;
                t.Walk(Vector2.up,37.03f-t.Feet.z);
                Assert.That(t.Hub.OnStairs,Is.True);
                foreach(float pitch in new[]{3f,12f,21f})
                {
                    t.Pitch=pitch;
                    for(int k=0;k<5;k++)yield return null;
                    Vector3 eye=game.View.transform.position;
                    Assert.That(eye.z,Is.InRange(34.6f,35.5f),"Keep enough boom length to see the walker");
                    Assert.That(eye.y,Is.InRange(1.73f,1.98f),"Clear the lower sign edge at 2.20 m");
                }
                t.Walk(Vector2.up,4.49f);
                for(int k=0;k<5;k++)yield return null;
                Assert.That(game.View.transform.position.y,Is.GreaterThan(4f),"Resume shoulder height at the landing");
            }
        }

        [UnityTest]
        public IEnumerator LocalAndPeerShareStoneThroughTurnsReverseAndViewerRebase()
        {
            var t=network.Line("T");
            var viewer=new TokyoTrip(t,t.Index("大手町"),1);
            trip.Yaw=0;
            trip.Walk(Vector2.up,37.03f-trip.Feet.z);
            Assert.IsTrue(trip.Hub.OnStairs);
            // Lower flight, fourth stone. Local +Z maps to the observer's
            // +X. Its platform is one floor below the walker's.
            foreach(float yaw in new[]{0,90,179,-179,0})
            {
                trip.Yaw=yaw;
                local.PoseTraveller(trip,trip.Feet,yaw,false,false);
                var pose=TokyoPresence.Describe(trip);
                Assert.True(TokyoPresence.TryProject(viewer,pose,out var display,out float projected));
                remote.PosePeer(network,pose,display,projected);
                Support(local,Vector3.forward,37.12f,.66f);
                Support(remote,Vector3.right,display.x+37.12f-trip.Feet.z,5.28f+.66f);
                Assert.Greater(local.Body.forward.z,.999f);
                Assert.Greater(remote.Body.forward.x,.999f);
            }
            trip.Walk(Vector2.down,.035f);
            local.PoseTraveller(trip,trip.Feet,0,true,true);
            Assert.Less(local.Body.forward.z,-.999f);
            Support(local,Vector3.forward,37.12f,.66f);
            trip.Walk(Vector2.up,41.6f-trip.Feet.z);
            local.PoseTraveller(trip,trip.Feet,0,true,false);
            Assert.That(local.Body.Find("Contact").localScale,Is.EqualTo(Vector3.one));
            trip.Walk(Vector2.up,42.21f-trip.Feet.z);
            local.PoseTraveller(trip,trip.Feet,0,true,false);
            Support(local,Vector3.forward,42.24f,2.805f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BothUnderpassMouthsUseRealNosingsAndExcludeOtherLevelsAndBelt()
        {
            var pose=TokyoPresence.Describe(trip);
            void Sample(Vector3 site,float bearing)
            {
                pose.feet=site;
                pose.yaw=bearing;
                remote.PosePeer(network,pose,site,bearing);
            }
            void Flat()=>Assert.That(remote.Body.Find("Contact").localScale,Is.EqualTo(Vector3.one));
            foreach(int side in new[]{-1,1})
            {
                float x=254+side*5.6f;
                // The underpass landing extends 16 cm beyond the ramp foot.
                Sample(new(x+side*.1f,-.91f,1),90*side);
                Flat();
                Assert.That(remote.Body.position.y,Is.EqualTo(-.96f).Within(.001f));
                for(int k=0;k<6;k++)
                {
                    float d=.21f+k*.32f;
                    Sample(new(x+side*d,-.96f+d*.5f,1),90*side);
                    Support(remote,Vector3.right,x+side*(k+1)*.32f,(k-5)*.16f);
                }
                Sample(new(x+side*.21f,-5.28f,1),90);
                Flat();
            }
            Sample(new(195.2f,.515625f,-3),-90);
            Support(remote,Vector3.right,196.2f-1.12f,.66f);
            Sample(new(-1.8f,5.28f/11.2f,20),180);
            Flat();
            Sample(new(.8f,.515625f,20),180);
            Support(remote,Vector3.forward,21-1.12f,.66f);
            pose.riding=true;
            remote.PosePeer(network,pose,pose.feet,pose.yaw);
            Flat();
            yield return null;
        }
    }
}
