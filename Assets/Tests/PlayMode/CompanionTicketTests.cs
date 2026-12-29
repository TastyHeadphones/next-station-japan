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
                }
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
