using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class CompanionTicketTests
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        Journey game;
        CompanionLink pair;
        object rider;
        uint sequence;
        TransferTicket[] routes;
        FieldInfo Field(string name)=>typeof(Journey).GetField(name,Private);

        void Pair(uint token)
        {
            pair.Clear();
            Assert.That(pair.Invite(17,202));
            Assert.That(pair.Apply(new CompanionNotice{peer=17,user=202,token=token,state=CompanionState.Sent}));
            Assert.That(pair.Apply(new CompanionNotice{peer=17,user=202,token=token,state=CompanionState.Paired}));
        }

        void Setup()
        {
            game=Object.FindAnyObjectByType<Journey>();
            routes=TransferTickets.All(game.Network1980);
            Assert.That(game.StartTicket(2));
            Field("online").SetValue(game,true);
            Field("textEnabled").SetValue(game,true);
            var peers=(IDictionary)Field("peers").GetValue(game);
            rider=System.Activator.CreateInstance(typeof(Journey).GetNestedType("Peer",BindingFlags.NonPublic),true);
            rider.GetType().GetField("Info").SetValue(rider,new Introduction{id=17,user=202,name="Ren"});
            peers.Add(17,rider);
            pair=(CompanionLink)Field("companion").GetValue(game);
            Pair(9);
        }

        void Finish()
        {
            Field("online").SetValue(game,false);
            game.Forget(17);
            game.Home();
        }

        Pose Publish(int ordinal,bool aboard=false)
        {
            var t=routes[ordinal-1];
            var origin=new TokyoTrip(t.First,t.Origin,t.FirstDirection);
            origin.SyncTo(game.RailTime);
            var pose=TokyoPresence.Describe(origin);
            pose.id=17;
            pose.ticket=(byte)ordinal;
            pose.sequence=++sequence;
            if(aboard)
            {
                pose.riding=true;
                pose.feet=Vector3.zero;
            }
            game.See(pose);
            Assert.That(game.CompanionTicket,Is.EqualTo(ordinal));
            return pose;
        }

        [UnityTest]
        public IEnumerator MeetingCannotSilentlyFollowAnotherTripOrResumeAfterASignalGap()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            Setup();
            try
            {
                var ticket=game.CurrentTicket;
                var here=game.Trip;
                var feet=here.Feet;
                game.Show(Page.Together);
                void Choose()=>typeof(Journey).GetMethod("ChooseMeeting",Private).Invoke(game,new[]{rider});
                bool Confirm()=>(bool)typeof(Journey).GetMethod("ConfirmMeeting",Private).Invoke(game,null);
                Publish(13);
                Choose();
                // Two packets can arrive during one frame, before a repaint.
                Publish(11);
                Publish(13);
                Assert.IsFalse(Confirm());
                Choose();
                rider.GetType().GetField("SeenAt").SetValue(rider,Time.unscaledTime-2);
                Publish(13);
                Assert.IsFalse(Confirm());
                Assert.AreSame(ticket,game.CurrentTicket);
                Assert.AreSame(here,game.Trip);
                Assert.AreEqual(feet,here.Feet);
                Assert.AreEqual(Page.Together,game.Page);
                Choose();
                Publish(13);
                Assert.IsTrue(Confirm());
                Assert.IsNull(game.CurrentTicket);
                Assert.AreEqual(Page.Ride,game.Page);
                Assert.AreEqual("大手町",game.Trip.Stop.Name);
                Assert.IsFalse(Confirm(),"no double submission");
            }
            finally {Finish();}
        }

        [UnityTest]
        public IEnumerator VisibleTrainOutsideJoinWindowDoesNotDropTicketOrLeaveRiderOnPlatform()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            Setup();
            try
            {
                var ticket=game.CurrentTicket;
                var here=game.Trip;
                var target=routes[10];
                double arrival=target.First.Timetable.Offset(target.Origin,target.FirstDirection);
                Field("railEpoch").SetValue(game,arrival-2-game.Clock);
                var pose=TokyoPresence.Describe(new TokyoTrip(target.First,target.Origin,target.FirstDirection));
                pose.arrival=arrival;pose.id=17;pose.ticket=11;pose.riding=true;pose.feet=Vector3.zero;
                pose.sequence=++sequence;
                Assert.IsTrue(TokyoPresence.Valid(game.Network1980,pose,game.RailTime));
                game.See(pose);
                Assert.AreEqual(11,game.CompanionTicket);
                Assert.IsFalse(game.MeetPeer(17));
                Assert.AreSame(ticket,game.CurrentTicket);
                Assert.AreSame(here,game.Trip);
                Field("railEpoch").SetValue(game,arrival+2-game.Clock);
                Assert.IsTrue(game.MeetPeer(17));
                Assert.IsTrue(game.Trip.Riding);
                Assert.AreEqual(arrival,game.Trip.RunStart,.01);
                Assert.IsNull(game.CurrentTicket);
            }
            finally {Finish();}
        }

        [UnityTest]
        public IEnumerator RapidUnblockCannotRecoverOldLocationTicketOrPair()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            Setup();
            try
            {
                var old=Publish(2);
                var model=(Commuter)rider.GetType().GetField("Model").GetValue(rider);
                Assert.That(game.TicketRiders(2),Is.EqualTo(2));
                Assert.That(game.SetBlocked(17,true));
                var inflight=old;
                inflight.sequence=++sequence;
                game.See(inflight);
                Assert.That(game.SetBlocked(17,false));
                Assert.That(game.CompanionStatus,Is.EqualTo(CompanionState.None));
                Assert.That(game.CompanionVisible,Is.False);
                Assert.That(game.MeetPeer(17),Is.False);
                Assert.That(game.TicketRiders(2),Is.EqualTo(1));
                game.See(old);
                Assert.That(game.TicketRiders(2),Is.EqualTo(1));
                Assert.That(model.Body.gameObject.activeSelf,Is.False);
                old.sequence=++sequence;
                game.See(old);
                Assert.That(game.TicketRiders(2),Is.EqualTo(2));
                Assert.That(game.CompanionTicket,Is.Zero);
                Assert.That(game.CompanionStatus,Is.EqualTo(CompanionState.None));
                Assert.That(rider.GetType().GetField("Model").GetValue(rider),Is.SameAs(model));
            }
            finally {Finish();}
        }

        [UnityTest]
        public IEnumerator AllSixteenStartsUseTheRightPlatformAndLeaveSpaceAtTheDoor()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            Setup();
            try
            {
                Assert.That(routes.Length,Is.EqualTo(16));
                foreach(var t in routes)
                {
                    var original=game.CurrentTicket;
                    var pose=Publish(t.Ordinal);
                    Assert.That(game.OpenCompanions());
                    Assert.That(game.ViewCompanionTicket(t.Ordinal));
                    Assert.That(game.CurrentTicket,Is.SameAs(original));
                    Assert.That(game.StartTogether(),Is.True,t.Id);
                    Assert.That(game.StartTogether(),Is.False);
                    Assert.That(game.CurrentTicket.Phase,Is.EqualTo(TransferPhase.BoardFirst));
                    Assert.That(game.CurrentTicket.Ticket.Ordinal,Is.EqualTo(t.Ordinal));
                    Assert.That(game.TicketRiders(t.Ordinal),Is.EqualTo(2));
                    Assert.That(game.ConnectionTrack,Is.EqualTo(
                        InterchangeTrack.Number(t.Second,t.SecondHub,t.SecondDirection)),t.Id);
                    var me=TokyoPresence.Describe(game.Trip);
                    Assert.That(Journey.AtTicketStart(t,me),Is.True,t.Id);
                    Assert.That(TokyoPresence.Valid(game.Network1980,me,game.RailTime),Is.True,t.Id);
                    Assert.That(Vector3.Distance(me.feet,pose.feet),Is.InRange(.87f,1.2f),t.Id);
                    Assert.That(game.Trip.DoorGap,Is.LessThan(1.38f),t.Id);
                    Assert.That(game.OpenCompanions());
                    Assert.That(game.ViewCompanionTicket(t.Ordinal),Is.False);
                }
            }
            finally { Finish(); }
        }

        [UnityTest]
        public IEnumerator ChangedOfferConsentAndExpiredPoseCannotMoveThePassenger()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            Setup();
            try
            {
                var ticket=game.CurrentTicket;
                var trip=game.Trip;
                var place=trip.Feet;
                void Preview()
                {
                    Publish(11);
                    Assert.That(game.OpenCompanions());
                    Assert.That(game.ViewCompanionTicket(13),Is.False);
                    Assert.That(game.ViewCompanionTicket(11));
                    Assert.That(game.CanStartTogether);
                }
                void Unchanged()
                {
                    Assert.That(game.StartTogether(),Is.False);
                    Assert.That(game.Trip,Is.SameAs(trip));
                    Assert.That(game.CurrentTicket,Is.SameAs(ticket));
                    Assert.That(trip.Feet,Is.EqualTo(place));
                }
                Preview();
                Publish(13);
                Publish(11);
                Unchanged();
                Preview();
                Pair(11);
                Unchanged();
                Preview();
                rider.GetType().GetField("SeenAt").SetValue(rider,Time.unscaledTime-4.1f);
                Unchanged();
                Publish(11);
                Unchanged();
                Preview();
                rider.GetType().GetField("SeenAt").SetValue(rider,Time.unscaledTime-4.1f);
                Publish(11);
                Unchanged();
                Preview();
                Field("textEnabled").SetValue(game,false);
                Unchanged();
                Field("textEnabled").SetValue(game,true);
                Preview();
                typeof(Journey).GetMethod("Back",Private).Invoke(game,null);
                Unchanged();
                Preview();
                game.Forget(17);
                Unchanged();
            }
            finally { Finish(); }
        }

        [UnityTest]
        public IEnumerator GuidanceNeedsFreshConsentAndTheSameJourney()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            Setup();
            try
            {
                var t=routes[10];
                Field("railEpoch").SetValue(game,t.First.Timetable.Offset(t.Origin,t.FirstDirection)+5-game.Clock);
                Publish(11);
                Assert.That(game.OpenCompanions() && game.ViewCompanionTicket(11) && game.StartTogether());
                void Visible(bool expected)
                {
                    Assert.That(game.Connection,Is.EqualTo(expected?DepartureCue.Board:DepartureCue.None));
                    Assert.That(game.ConnectionTrack,Is.EqualTo(expected?4:0));
                    Assert.That(game.CompanionArrival,Is.EqualTo(-1));
                    Assert.That(game.CompanionStatusKey,Is.EqualTo(expected?"pairReady":null));
                }
                Visible(true);
                bool compact=game.CompactHud;
                game.CompactHud=!compact;
                Visible(true);
                Publish(11,true);
                Assert.That(game.CompanionStatusKey,Is.EqualTo("pairOnTrain"));
                game.CompactHud=compact;
                Assert.That(game.CompanionStatusKey,Is.EqualTo("pairOnTrain"));
                Publish(11);
                Field("hidden").SetValue(game,true);
                Assert.That(game.CompanionStatusKey,Is.Null);
                Field("hidden").SetValue(game,false);
                Visible(true);
                rider.GetType().GetField("SeenAt").SetValue(rider,Time.unscaledTime-1.6f);
                Visible(false);
                Publish(11);
                Visible(true);
                foreach(string name in new[]{"Blocked","Muted"})
                {
                    var flag=rider.GetType().GetField(name);
                    flag.SetValue(rider,true);
                    Visible(false);
                    flag.SetValue(rider,false);
                    Visible(true);
                }
                Publish(2);
                Visible(false);
                Publish(11);
                Visible(true);
                Field("textEnabled").SetValue(game,false);
                Visible(false);
                Field("textEnabled").SetValue(game,true);
                Visible(true);
                pair.Clear();
                Visible(false);
                game.Forget(17);
                Visible(false);
            }
            finally { Finish(); }
        }

        [UnityTest]
        public IEnumerator LetTrainPassRequiresFreshConsentOnTrackFour()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            Setup();
            try
            {
                var t=routes[10];
                var clock=t.First.Timetable;
                double follower=clock.Offset(t.Origin,t.FirstDirection);
                double leader=follower-clock.Interval;
                Field("railEpoch").SetValue(game,leader+5-game.Clock);
                Assert.IsTrue(game.StartTicket(11));
                var trip=game.Trip;
                var run=game.CurrentTicket;
                Assert.AreEqual(Action.Board,trip.Use());
                run.Observe(trip);
                trip.SyncTo(leader+clock.Duration(t.Origin,t.FirstDirection)+4);
                run.Observe(trip);
                Assert.AreEqual(Action.Leave,trip.Use());
                run.Observe(trip);
                trip.Yaw=-90;
                for(int i=0;i<36;i++)
                {
                    trip.Walk(Vector2.up,.2f);
                    run.Observe(trip);
                }
                Assert.AreEqual(TransferPhase.BoardSecond,run.Phase);
                Field("railEpoch").SetValue(game,follower+4-game.Clock);
                trip.SyncTo(game.RailTime);
                run.Observe(trip);
                Publish(11);
                Assert.AreEqual(DepartureCue.WaitHere,game.Connection);
                Assert.IsFalse(game.LetTrainPass,"no confirmed local yet");
                Publish(11,true);
                Assert.IsTrue(game.LetTrainPass);
                rider.GetType().GetField("SeenAt").SetValue(rider,Time.unscaledTime-1.6f);
                Assert.IsFalse(game.LetTrainPass);
                Publish(11,true);
                Assert.IsTrue(game.LetTrainPass);
                foreach(string name in new[]{"Blocked","Muted"})
                {
                    var flag=rider.GetType().GetField(name);
                    flag.SetValue(rider,true);
                    Assert.IsFalse(game.LetTrainPass,name);
                    flag.SetValue(rider,false);
                }
                Field("textEnabled").SetValue(game,false);
                Assert.IsFalse(game.LetTrainPass);
                Field("textEnabled").SetValue(game,true);
                Assert.IsTrue(game.LetTrainPass);
                pair.Clear();
                Assert.IsFalse(game.LetTrainPass);
            }
            finally { Finish(); }
        }

        [UnityTest]
        public IEnumerator BoardingDuringThePreviewClosesTheShortcutEvenIfTheyStepBackOff()
        {
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            Setup();
            try
            {
                var ticket=game.CurrentTicket;
                var t=routes[10];
                Field("railEpoch").SetValue(game,t.First.Timetable.Offset(t.Origin,t.FirstDirection)+5-game.Clock);
                Publish(11);
                Assert.That(game.OpenCompanions() && game.ViewCompanionTicket(11) && game.CanStartTogether);
                Publish(11,true);
                Assert.That(game.CanStartTogether,Is.False);
                Publish(11);
                Assert.That(game.StartTogether(),Is.False);
                Assert.That(game.CurrentTicket,Is.SameAs(ticket));
                Assert.That(game.OpenCompanions() && game.ViewCompanionTicket(11) && game.StartTogether());
            }
            finally { Finish(); }
        }
    }
}
