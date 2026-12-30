using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class SignalGestureTests
    {
        const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;

        [Test]
        public void ThanksEasesIntoAShortHoldAndReturnsToRestWithoutLooping()
        {
            var gesture=new SignalGesture();
            gesture.Begin(7,new Pose{seat=-1},0);
            Assert.AreEqual(0,gesture.Sample(0).thanks);
            Assert.AreEqual(.5f,gesture.Sample(.275).thanks,.001f);
            Assert.AreEqual(1,gesture.Sample(.7).thanks);
            Assert.IsFalse(gesture.Sample(.7).wave);
            Assert.AreEqual(.5f,gesture.Sample(1.225).thanks,.001f);
            Assert.AreEqual(0,gesture.Sample(1.65).thanks);
            Assert.IsFalse(gesture.Active);
            Assert.AreEqual(0,gesture.Sample(.7).thanks);
        }

        [Test]
        public void OnlyGreetingsAndThanksUseTheHandsAndNeverWhileReading()
        {
            var gesture=new SignalGesture();
            for(byte id=0;id<=QuickChat.Count;id++)
            {
                gesture.Begin(id,new Pose{seat=-1},10);
                var sample=gesture.Sample(10.7);
                Assert.AreEqual(id is 1 or 8,sample.wave);
                Assert.AreEqual(id==7?1:0,sample.thanks);
                Assert.IsFalse(gesture.Sample(12).wave);
                Assert.IsFalse(gesture.Active);
            }
            gesture.Begin(1,new Pose{reading=true},0);
            gesture.Begin(7,new Pose{wave=true},0);
            Assert.IsFalse(gesture.Active);
        }

        [Test]
        public void GestureBelongsToOneServiceAndOneBenchPlace()
        {
            var gesture=new SignalGesture();
            var seated=new Pose{route=1,riding=true,stop=3,direction=1,seat=1,arrival=500,feet=new Vector3(.988f,0,7)};
            gesture.Begin(7,seated,0);
            var p=seated;
            p.yaw=43;p.sequence++;
            Assert.IsTrue(gesture.Matches(p));
            p.feet.z+=.64f;
            Assert.IsFalse(gesture.Matches(p));
            p=seated;p.seat=-1;
            Assert.IsFalse(gesture.Matches(p));
            p=seated;p.arrival+=120;
            Assert.IsFalse(gesture.Matches(p));
            p=seated;p.reading=true;
            Assert.IsFalse(gesture.Matches(p));
            p=seated;p.riding=false;
            Assert.IsFalse(gesture.Matches(p));
        }

        [Test]
        public void ServerEchoDrivesOnlyTheVisibleConsentingActorsAndNeverBecomesAWireWave()
        {
            // Use the game's actual chat receive path with a private wardrobe
            // and an inactive Journey. No transport, saved settings or audio.
            using var words=new Words("english");
            var root=new GameObject("Signal room");
            root.SetActive(false);
            var scene=new GameObject("Visible passenger");
            var tailor=typeof(Geometry).GetField("Tailor",BindingFlags.NonPublic|BindingFlags.Static);
            var original=tailor.GetValue(null);
            try
            {
                var game=root.AddComponent<Journey>();
                var session=root.AddComponent<RideSession>();
                FieldInfo Field(string key)=>typeof(Journey).GetField(key,Private);
                void Set(string key,object value)=>typeof(Journey).GetProperty(key).SetValue(game,value);
                Field("net").SetValue(game,session);
                Field("localTest").SetValue(game,true);
                Field("online").SetValue(game,true);
                game.Playing=true;
                Set("Text",words);
                Set("InTokyo",true);
                var n=new TokyoNetwork(false);
                var m=n.Line("M");
                var trip=new TokyoTrip(m,m.Index("大手町"),1);
                trip.SyncTo(m.Timetable.Offset(trip.Index,trip.Direction)+5);
                Set("Network1980",n);
                Set("Trip",trip);
                typeof(RideSession).GetProperty("LocalId").SetValue(session,0);
                typeof(RideSession).GetProperty("LocalUser",Private).SetValue(session,24UL);
                game.Meet(new Introduction{id=0,user=24,name="P01"});
                game.Meet(new Introduction{id=2,user=54,name="P02"});
                var p=((IDictionary)Field("peers").GetValue(game))[2];
                void Peer(string key,object value)=>p.GetType().GetField(key).SetValue(p,value);
                tailor.SetValue(null,System.Activator.CreateInstance(tailor.FieldType));
                var model=new Commuter(scene.transform,0x323940,0);
                Peer("Model",model);
                Peer("Pose",TokyoPresence.Describe(trip));
                Peer("Seen",true);
                Peer("SeenAt",Time.unscaledTime);
                void Receive(int id,byte signal)=>game.ReadChat(new ChatLine{id=id,signal=signal});

                Assert.IsFalse(game.SendSignal(1));
                Assert.IsFalse(game.MySignalWave);
                Receive(0,1);
                Assert.IsTrue(game.MySignalWave);
                var wire=(Pose)typeof(Journey).GetMethod("LocalPose",Private).Invoke(game,null);
                Assert.IsFalse(wire.wave);
                Receive(2,8);
                Peer("Visible",true);
                Assert.IsFalse(game.SignalWaveFor(2),"An off-scene message must not animate later.");
                Receive(2,8);
                Assert.IsTrue(game.SignalWaveFor(2));
                Assert.IsTrue(game.SetMuted(2,true));
                Receive(2,1);
                Assert.IsTrue(game.SetMuted(2,false));
                Assert.IsFalse(game.SignalWaveFor(2));
                Receive(2,1);
                Assert.IsTrue(game.SignalWaveFor(2));
                Peer("SeenAt",Time.unscaledTime-.5f);
                Assert.IsFalse(game.SignalWaveFor(2));
                Receive(2,8);
                Peer("SeenAt",Time.unscaledTime);
                Assert.IsFalse(game.SignalWaveFor(2));

                Receive(2,7);
                var state=(SignalGesture)p.GetType().GetField("Signal").GetValue(p);
                Assert.AreEqual(1,state.Sample(Time.unscaledTimeAsDouble+.7).thanks);
                Assert.IsTrue(game.SetBlocked(2,true));
                Assert.IsTrue(game.SetBlocked(2,false));
                Assert.IsFalse(((SignalGesture)p.GetType().GetField("Signal").GetValue(p)).Active);
                Assert.AreEqual(0,game.ThankYouFor(2));
                Assert.AreEqual(Action.Board,trip.Use());
                Assert.IsFalse(game.MySignalWave,"Boarding ends a platform greeting.");
                Receive(0,8);
                Assert.IsTrue(game.MySignalWave);
                Set("Video",new VideoSettings{motionReduction=2});
                Assert.IsFalse(game.MySignalWave);
                Set("Video",new VideoSettings());
                Assert.IsFalse(game.MySignalWave);
            }
            finally
            {
                tailor.SetValue(null,original);
                var generated=new HashSet<Object>();
                foreach(var f in scene.GetComponentsInChildren<MeshFilter>(true))generated.Add(f.sharedMesh);
                foreach(var r in scene.GetComponentsInChildren<MeshRenderer>(true))generated.Add(r.sharedMaterial);
                Object.DestroyImmediate(scene);
                Object.DestroyImmediate(root);
                foreach(var item in generated)if(item)Object.DestroyImmediate(item);
            }
        }
    }
}
