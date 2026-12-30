using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class TicketJourneyTests
    {
        [UnityTest]
        public IEnumerator RideWalkRideWithJournalAndPause()
        {
            // This case checks the real save on disk. Use an isolated profile,
            // never touching the editor user's saves or any Steam account.
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-nsj-offline")<0)
                Assert.Ignore("Requires -nsj-offline");
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
            var prefix=typeof(Journey).GetField("profilePrefix",flags);
            var load=typeof(Journey).GetMethod("LoadJournal",flags);
            var selection=typeof(Journey).GetField("chosenTicket",flags);
            string temp="TicketTests."+System.Guid.NewGuid().ToString("N")+".";
            string key=temp+"TokyoJournal1";
            var previous=prefix.GetValue(game);
            var settings=InputSystem.settings;
            var focus=settings.backgroundBehavior;
            var input=settings.editorInputBehaviorInPlayMode;
            Gamepad pad=null;
            try
            {
                prefix.SetValue(game,temp);
                load.Invoke(game,null);
                game.Show(Page.Tickets);
                yield return null;
                Assert.That(game.StartTicket(0),Is.False);
                int last=TokyoNetwork.Demo?TransferTickets.DemoTotal:TransferTickets.Total;
                Assert.That(game.StartTicket(last+1),Is.False);
                Assert.That(game.StartTicket(last));
                Assert.That(game.CurrentTicket.Ticket.Ordinal,Is.EqualTo(last));
                game.Show(Page.Tickets);
                yield return null;
                Assert.That(selection.GetValue(game),Is.EqualTo(last-1),"Keep an active ticket selected");
                Assert.That(game.StartTicket(last+1),Is.False);
                Assert.That(game.CurrentTicket.Ticket.Ordinal,Is.EqualTo(last));
                Assert.That(game.StartTicket(1));
                var t=game.Trip;
                var run=game.CurrentTicket;
                Assert.That(t.Stop.Name,Is.EqualTo("日本橋"));
                Assert.That(t.Use(),Is.EqualTo(Action.Board));
                yield return null;
                Assert.That(run.Phase,Is.EqualTo(TransferPhase.RideFirst));
                t.Yaw=0;
                t.Walk(Vector2.up,t.Line.DoorNear(3)-t.Feet.z);
                t.Advance(t.Dwell+t.Run);
                t.Advance(4);
                yield return null;
                Assert.That(t.Use(),Is.EqualTo(Action.Leave));
                yield return null;
                Assert.That(run.Phase,Is.EqualTo(TransferPhase.Walk));
                game.Show(Page.Tickets);
                float at=t.Time;
                yield return null;
                Assert.That(t.Time,Is.EqualTo(at));
                game.Show(Page.Ride);
                // Walk the actual Tōzai stair, B2 link, bank passage and
                // Marunouchi south bridge. Sample steps between rendered frames.
                void Walk(float x,float z)
                {
                    var d=new Vector3(x,0,z)-t.Hub.Position;
                    d.y=0;
                    int n=Mathf.CeilToInt(d.magnitude/.19f);
                    t.Yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg-t.Hub.Bearing;
                    for(int i=0;i<n;i++)
                    {
                        t.Walk(Vector2.up,d.magnitude/n);
                        run.Observe(t);
                    }
                    Assert.That(game.TicketActive);
                }
                Walk(t.Hub.Position.x,.72f);Walk(201,.72f);Walk(201,-2.6f);Walk(172,-2.6f);
                yield return null;
                Walk(172,183);Walk(219.34f,183);Walk(219.34f,241);Walk(216.73f,241);
                yield return null;
                Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardSecond));
                Assert.That(t.Use(),Is.EqualTo(Action.Board));
                yield return null;
                t.Advance(t.Dwell+t.Run);
                t.Advance(4);
                yield return null;
                Assert.That(t.Stop.Name,Is.EqualTo("東京"));
                Assert.That(PlayerPrefs.HasKey(key),Is.False);
                Assert.That(t.Use(),Is.EqualTo(Action.Leave));
                yield return null;
                Assert.That(run.Phase,Is.EqualTo(TransferPhase.Complete));
                Assert.That(PlayerPrefs.GetString(key),Is.EqualTo("@Tnihombashi-tokyo"));
                Assert.That(game.Page,Is.EqualTo(Page.Ride),"A stamp must never open the menu");
                Assert.That((float)typeof(Journey).GetField("receiptUntil",flags).GetValue(game),
                    Is.GreaterThan(Time.unscaledTime));
                Assert.That(game.NextRideAvailable);
                typeof(Journey).GetField("receiptUntil",flags).SetValue(game,0f);
                yield return null;
                Assert.That(game.NextRideAvailable,"Ticket access outlasts the receipt");
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                pad=InputSystem.AddDevice<Gamepad>();
                pad.MakeCurrent();
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.DpadUp));
                yield return null;
                yield return null;
                Assert.That(game.Page,Is.EqualTo(Page.Tickets),"D-pad Up opens the book without starting a ride");
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return null;
                Assert.That(selection.GetValue(game),Is.EqualTo(1),"Ticket 02 starts here at Tokyo");
                Assert.That(game.CurrentTicket,Is.SameAs(run));
                Assert.That(game.TicketActive,Is.False);
                Assert.That(game.Trip,Is.SameAs(t));
                Assert.That(t.Stop.Name,Is.EqualTo("東京"));
                // A manual selection or an explicit host ticket overrides the
                // suggestion. Backing out and reopening must not change it.
                selection.SetValue(game,3);
                game.Show(Page.Ride);
                game.Show(Page.Pause);
                game.Show(Page.Tickets);
                yield return null;
                Assert.That(selection.GetValue(game),Is.EqualTo(3));
                Assert.That(game.CurrentTicket,Is.SameAs(run));
                Assert.That(PlayerPrefs.GetString(key),Is.EqualTo("@Tnihombashi-tokyo"));
                game.StartTicket(2);
                Assert.That(game.NextRideAvailable,Is.False);
                game.Visit("T","木場");
                Assert.That(game.TicketActive,Is.False);
                game.Home();
            }
            finally
            {
                if(pad!=null)InputSystem.RemoveDevice(pad);
                settings.editorInputBehaviorInPlayMode=input;
                settings.backgroundBehavior=focus;
                prefix.SetValue(game,previous);
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                load.Invoke(game,null);
            }
            LogAssert.NoUnexpectedReceived();
        }
    }
}
