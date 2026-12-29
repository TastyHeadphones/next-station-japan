using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Stage=Shiosai.SteamLobbyFlow.Stage;

namespace Shiosai.Tests
{
    public sealed class RoomNoticeTests
    {
        [UnityTest]
        public IEnumerator ChangedSteamProfileFreezesAnActiveTripUntilRestart()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            Assert.That(game.StartTicket(2));
            var link=typeof(Journey).GetField("steamAccount",BindingFlags.Instance|BindingFlags.NonPublic);
            Assert.IsNull(link.GetValue(game),"Use an isolated offline player");
            ulong owner=42;
            var identity=new SteamAccountGate(owner,777,()=>(owner,777u));
            link.SetValue(game,identity);
            try
            {
                yield return null;
                var ticket=game.CurrentTicket;
                var trip=game.Trip;
                float instant=trip.Time;
                owner++;
                Assert.IsFalse(identity.Check());
                yield return null;
                owner--;
                yield return null;
                Assert.IsTrue(identity.Lost);
                Assert.AreSame(ticket,game.CurrentTicket);
                Assert.AreSame(trip,game.Trip);
                Assert.AreEqual(instant,trip.Time);
                LogAssert.NoUnexpectedReceived();
            }
            finally {link.SetValue(game,null);game.Home();}
        }

        [UnityTest]
        public IEnumerator InvalidInvitationRetryReplacesTheFullRoomCardWithoutEndingSoloTravel()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            Assert.That(game.StartTicket(16));
            game.Show(Page.Together);
            var ticket=game.CurrentTicket;
            const BindingFlags access=BindingFlags.Instance|BindingFlags.NonPublic;
            var type=typeof(Journey);
            FieldInfo Field(string name)=>type.GetField(name,access);
            var retry=(RideRetry)Field("retryRide").GetValue(game);
            var results=(IList)Field("matches").GetValue(game);
            try
            {
                foreach(string reason in new[]{"unavailable","incompatible","timeout"})
                {
                    Field("status").SetValue(game,"roomFull");
                    Field("invitedWorld").SetValue(game,true);
                    retry.Offer(23,true,false,Time.unscaledTimeAsDouble);
                    results.Add(Field("lobby").GetValue(game));
                    type.GetMethod("KeepCurrentRide",access).Invoke(game,new object[]{reason});
                    yield return null;
                    Assert.That(game.Page,Is.EqualTo(Page.Together));
                    Assert.That(Field("status").GetValue(game),Is.EqualTo(reason));
                    Assert.That(retry.Target,Is.Zero);
                    Assert.That(results,Is.Empty);
                    Assert.That(Field("invitedWorld").GetValue(game),Is.Null);
                    Assert.That(game.CurrentTicket,Is.SameAs(ticket));
                    Assert.That(game.Online || game.SharedClock,Is.False);
                }
            }
            finally {game.Home();}
        }

        [UnityTest]
        public IEnumerator FullRidePreservesSoloTicketAndIgnoresLateRefusal()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            Assert.That(game.StartTicket(11));
            game.Show(Page.Together);
            var ticket=game.CurrentTicket;
            var trip=game.Trip;
            var feet=trip.Feet;
            float time=trip.Time;
            const BindingFlags access=BindingFlags.Instance|BindingFlags.NonPublic;
            var type=typeof(Journey);
            var state=(SteamLobbyFlow)type.GetField("room",access).GetValue(game);
            var retry=(RideRetry)type.GetField("retryRide",access).GetValue(game);
            void Invoke(string key)=>type.GetMethod(key,access).Invoke(game,null);
            string Status()=>type.GetField("status",access).GetValue(game) as string;
            var local=type.GetField("localTest",access);
            Assert.That(local.GetValue(game),Is.False);
            local.SetValue(game,true);
            try
            {
                state.Enter(Stage.Connecting,Time.unscaledTimeAsDouble);
                var invalid=new Welcome{id=21,user=17,host=1,exclusions="",
                    anchor=new Shiosai.Pose{route=255,seat=-1,direction=1}};
                Assert.That((bool)type.GetMethod("AcceptWelcome",access).Invoke(game,new object[]{invalid}),Is.False);
                Assert.That(game.Trip,Is.SameAs(trip));
                Assert.That(game.CurrentTicket,Is.SameAs(ticket));
                LogAssert.Expect(LogType.Log,"Shiosai refused • roomFull "+game.Text.Current+" "+game.Text["roomFull"]);
                Invoke("RoomAtCapacity");
                game.Disconnected(); // Transport can disconnect in the very same frame.
                yield return null;
                yield return null;
                Assert.That(Status(),Is.EqualTo("roomFull"));
                Assert.That(retry.Available(Time.unscaledTimeAsDouble));
                Assert.That(game.Page,Is.EqualTo(Page.Together));
                Assert.That(game.Online || game.SharedClock,Is.False);
                Assert.That(game.CurrentTicket,Is.SameAs(ticket));
                Assert.That(game.Trip,Is.SameAs(trip));
                Assert.That(trip.Time,Is.EqualTo(time));
                Assert.That(trip.Feet,Is.EqualTo(feet));
                Invoke("ResumeSolo");
                Assert.That(game.Page,Is.EqualTo(Page.Ride));
                Invoke("RoomAtCapacity");
                yield return null;
                Assert.That(Status(),Is.Null);
                Assert.That(game.TicketActive);
                Assert.That(retry.Available(Time.unscaledTimeAsDouble),Is.False);
                Assert.That(game.Trip,Is.SameAs(trip));
                Assert.That(game.Trip.Time,Is.GreaterThan(time));
            }
            finally {local.SetValue(game,false);game.Home();}
            LogAssert.NoUnexpectedReceived();
        }
    }
}
