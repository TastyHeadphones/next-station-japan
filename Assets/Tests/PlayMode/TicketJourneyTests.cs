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
            Keyboard keyboard=null;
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
                Assert.That(game.OpenArrivalPreview(false),Is.False,"Never replace an active journey");
                var t=game.Trip;
                var run=game.CurrentTicket;
                IEnumerator FirstLeg()
                {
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
                }
                yield return FirstLeg();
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
                IEnumerator SecondLeg(bool firstStamp)
                {
                    Walk(172,183);Walk(219.34f,183);Walk(219.34f,241);Walk(216.73f,241);
                    yield return null;
                    Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardSecond));
                    Assert.That(game.FindingBySigns,Is.False);
                    Assert.That(t.Use(),Is.EqualTo(Action.Board));
                    yield return null;
                    t.Advance(t.Dwell+t.Run);
                    t.Advance(4);
                    yield return null;
                    Assert.That(t.Stop.Name,Is.EqualTo("東京"));
                    if(firstStamp)Assert.That(PlayerPrefs.HasKey(key),Is.False);
                    Assert.That(t.Use(),Is.EqualTo(Action.Leave));
                    yield return null;
                    Assert.That(run.Phase,Is.EqualTo(TransferPhase.Complete));
                    Assert.That(PlayerPrefs.GetString(key),Is.EqualTo("@Tnihombashi-tokyo"));
                }
                Walk(t.Hub.Position.x,.72f);Walk(201,.72f);Walk(201,-2.6f);Walk(172,-2.6f);
                yield return null;
                yield return SecondLeg(true);
                Assert.That(game.Page,Is.EqualTo(Page.Ride),"A stamp must never open the menu");
                Assert.That((float)typeof(Journey).GetField("receiptUntil",flags).GetValue(game),
                    Is.GreaterThan(Time.unscaledTime));
                Assert.That(game.NextRideAvailable);
                Assert.That(game.CanReplayBySigns);
                Assert.That(game.BySigns,Is.False);
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                pad=InputSystem.AddDevice<Gamepad>();
                pad.MakeCurrent();
                keyboard=InputSystem.AddDevice<Keyboard>();
                keyboard.MakeCurrent();
                Assert.That(t.Prompt,Is.EqualTo(Action.Board));
                var platform=t.Feet;
                var south=new GamepadState().WithButton(GamepadButton.South);
                InputSystem.QueueStateEvent(pad,south);
                yield return null;
                Assert.That(t.Riding,Is.False,"The alight button must not board during the receipt");
                InputSystem.QueueStateEvent(pad,new GamepadState());
                typeof(Journey).GetField("receiptUntil",flags).SetValue(game,0f);
                yield return null;
                Assert.That(game.NextRideAvailable,"Ticket access outlasts the receipt");
                InputSystem.QueueStateEvent(pad,south);
                yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState());
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Assert.That(t.Riding,Is.False,"Neither A nor E accepts an unguided ride");
                Assert.That(t.Feet,Is.EqualTo(platform));
                Assert.That(game.Page,Is.EqualTo(Page.Ride));
                var priorSelection=selection.GetValue(game);
                Assert.That(game.CanPreviewArrival,Is.EqualTo(TokyoNetwork.Demo));
                if(TokyoNetwork.Demo)
                {
                    IEnumerator Face(GamepadButton button)
                    {
                        InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(button));
                        yield return null;
                        InputSystem.QueueStateEvent(pad,new GamepadState());
                        yield return null;
                    }
                    yield return Face(GamepadButton.RightShoulder);
                    Assert.That(game.ArrivalPreview && game.Journey11Details && game.Journey11Pad);
                    yield return Face(GamepadButton.South);
                    Assert.That(game.ArrivalPreview,"A never starts a ticket from the guide");
                    yield return Face(GamepadButton.North);
                    Assert.That(game.Journey11Focus,Is.EqualTo(2),"Printed ticket 11");
                    yield return Face(GamepadButton.East);
                    Assert.That(game.ArrivalPreview,"The example backs out to the leaflet");
                    yield return Face(GamepadButton.East);
                    Assert.That(game.Page,Is.EqualTo(Page.Ride));
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.P));
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                    Assert.That(game.ArrivalPreview && !game.Journey11Pad);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                }
                else Assert.That(game.OpenArrivalPreview(true),Is.False);
                Assert.That(game.Page,Is.EqualTo(Page.Ride));
                Assert.That(game.ArrivalPreview,Is.False);
                Assert.That(game.Journey11Page,Is.Zero);
                Assert.That(selection.GetValue(game),Is.EqualTo(priorSelection));
                Assert.That(game.CurrentTicket,Is.SameAs(run));
                Assert.That(t.Feet,Is.EqualTo(platform));
                Assert.That(t.Riding,Is.False);
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.DpadUp));
                yield return null;
                yield return null;
                Assert.That(game.Page,Is.EqualTo(Page.Tickets),"D-pad Up opens the book without starting a ride");
                Assert.That(game.CanReplayBySigns,Is.False);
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
                game.Show(Page.Ride);
                InputSystem.QueueStateEvent(pad,new GamepadState{rightTrigger=1});
                yield return null;
                yield return null;
                Assert.That(t.Riding,Is.True,"RT intentionally boards the standing train");
                Assert.That(game.NextRideAvailable,Is.False);
                Assert.That(t.Use(),Is.EqualTo(Action.Leave));
                yield return null;
                Assert.That(game.NextRideAvailable,"Held trigger must not re-board on stepping back");
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));
                yield return null;
                yield return null;
                Assert.That(t.Riding,Is.True,"Space intentionally boards even with a connected controller");
                Assert.That(game.CanReplayBySigns,Is.False);
                Assert.That(game.CurrentTicket,Is.SameAs(run));
                Assert.That(selection.GetValue(game),Is.EqualTo(3));
                Assert.That(PlayerPrefs.GetString(key),Is.EqualTo("@Tnihombashi-tokyo"));
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Assert.That(t.Use(),Is.EqualTo(Action.Leave));
                yield return null;
                Assert.That(game.CanReplayBySigns,"The replay outlasts the receipt");
                var online=typeof(Journey).GetField("online",flags);
                online.SetValue(game,true);
                try{Assert.That(game.CanReplayBySigns,Is.False,"Never restart a shared journey");}
                finally{online.SetValue(game,false);}
                var click=new GamepadState().WithButton(GamepadButton.RightStick);
                InputSystem.QueueStateEvent(pad,click);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Tab));
                yield return null;
                Assert.That(game.ThirdPerson);
                Assert.That(game.CurrentTicket,Is.SameAs(run),"A camera change wins over replay");
                InputSystem.QueueStateEvent(pad,new GamepadState());
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;

                // Start with R3 after keyboard use. Complete the same journey
                // by the signs, then use L and restore help in mid-transfer.
                for(int pass=0;pass<2;pass++)
                {
                    if(pass==0)InputSystem.QueueStateEvent(pad,click);
                    else InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.L));
                    yield return null;
                    Assert.That(game.CurrentTicket,Is.Not.SameAs(run));
                    run=game.CurrentTicket;
                    t=game.Trip;
                    Assert.That(run.Ticket.Ordinal,Is.EqualTo(1),"Replay the stub, not the browsed ticket");
                    Assert.That(run.Phase,Is.EqualTo(TransferPhase.BoardFirst));
                    Assert.That(game.BySigns);
                    Assert.That(game.FindingBySigns,Is.False,"Keep boarding instructions");
                    Assert.That(game.CanReplayBySigns,Is.False);
                    InputSystem.QueueStateEvent(pad,new GamepadState());
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return FirstLeg();
                    Assert.That(game.FindingBySigns);
                    Assert.That(game.GuidingTransfer,"Keep the transfer untimed");
                    Walk(t.Hub.Position.x,.72f);Walk(201,.72f);Walk(201,-2.6f);Walk(172,-2.6f);
                    yield return null;
                    Assert.That(game.FindingBySigns);
                    Assert.That(run.BoardingTrack,Is.GreaterThan(0));
                    if(pass==1)
                    {
                        var feet=t.Hub.Position;
                        InputSystem.QueueStateEvent(pad,click);
                        yield return null;
                        Assert.That(game.BySigns || game.FindingBySigns,Is.False);
                        Assert.That(game.GuidingTransfer);
                        Assert.That(game.CurrentTicket,Is.SameAs(run));
                        Assert.That(t.Hub.Position,Is.EqualTo(feet),"Showing arrows does not relocate the rider");
                        InputSystem.QueueStateEvent(pad,new GamepadState());
                        yield return null;
                        break;
                    }
                    yield return SecondLeg(false);
                    Assert.That(game.CanReplayBySigns);
                }
                game.StartTicket(2);
                Assert.That(game.NextRideAvailable,Is.False);
                Assert.That(game.BySigns,Is.False);
                game.Visit("T","木場");
                Assert.That(game.TicketActive,Is.False);
                game.Home();
            }
            finally
            {
                if(pad!=null)InputSystem.RemoveDevice(pad);
                if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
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
