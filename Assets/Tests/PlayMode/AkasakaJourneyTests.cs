using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class AkasakaJourneyTests
    {
        const string Station="赤坂見附 • G + M";

        [UnityTest]
        public IEnumerator BothTicketsWalkBetweenActualTrainsAndPreserveTheEarlierJournal()
        {
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-nsj-offline")<0)
                Assert.Ignore("Uses an isolated offline profile");
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var prefix=typeof(Journey).GetField("profilePrefix",flags);
            var load=typeof(Journey).GetMethod("LoadJournal",flags);
            string profile="Akasaka."+System.Guid.NewGuid().ToString("N")+".";
            string key=profile+"TokyoJournal1";
            var previous=prefix.GetValue(game);
            try
            {
                prefix.SetValue(game,profile);
                PlayerPrefs.SetString(key,"M,@O,@Totemachi-shimbashi");
                for(int number=15;number<=16;number++)
                {
                    // Reload between journeys, so retaining the first stamp
                    // requires a round trip through the saved profile.
                    load.Invoke(game,null);
                    game.Show(Page.Tickets);
                    Assert.IsTrue(game.StartTicket(number));
                    var t=game.Trip;
                    var run=game.CurrentTicket;
                    var ticket=run.Ticket;
                    Assert.AreEqual(number==15?"国会議事堂前":"青山一丁目",t.Stop.Name);
                    Assert.AreEqual(Action.Board,t.Use());
                    yield return null;
                    Assert.AreEqual(TransferPhase.RideFirst,run.Phase);
                    Assert.IsTrue(t.Advance(t.Dwell+t.Run));
                    t.Advance(4);
                    yield return null;
                    Assert.AreEqual("赤坂見附",t.Stop.Name);
                    Assert.AreEqual(Action.Leave,t.Use());
                    yield return null;
                    Assert.AreEqual(TransferPhase.Walk,run.Phase);
                    var walk=t.Akasaka;
                    Assert.AreEqual(number==15?1:2,walk.Level);
                    var station=GameObject.Find(Station);
                    Assert.IsNotNull(station);
                    void Frame()
                    {
                        Assert.AreSame(t,game.Trip);
                        Assert.AreSame(walk,t.Akasaka);
                        Assert.AreEqual(Page.Ride,game.Page);
                        Assert.AreEqual(station,GameObject.Find(Station));
                        Assert.That(Vector3.Distance(station.transform.TransformPoint(walk.Position),t.Feet),
                            Is.LessThan(.003f));
                        Assert.That(game.View.transform.position.y-t.Feet.y,Is.InRange(.75f,2.65f));
                        Assert.That(PlayerPrefs.GetString(key),Does.Not.Contain(ticket.Id));
                    }
                    void Go(float x,float z)
                    {
                        var delta=new Vector3(x,0,z)-walk.Position;
                        delta.y=0;
                        int count=Mathf.CeilToInt(delta.magnitude/.14f);
                        t.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                        for(int i=0;i<count;i++)
                        {
                            t.Walk(Vector2.up,delta.magnitude/count);
                            if(run.Observe(t) || run.Phase==TransferPhase.Interrupted)
                                Assert.Fail($"Lost ticket {number} at {walk.Position:F3}");
                        }
                        Assert.That(walk.Position.x,Is.EqualTo(x).Within(.01f));
                        Assert.That(walk.Position.z,Is.EqualTo(z).Within(.01f));
                    }
                    game.ThirdPerson=true;
                    if(number==16)
                    {
                        // Walk the full slope and sample both sides
                        // of the change of deck.
                        Go(walk.Position.x,15);
                        Go(0,15);
                        Go(0,20.6f);
                        yield return null;
                        yield return null;
                        Frame();
                        Assert.AreEqual(2,walk.Level);
                        Assert.IsTrue(t.InPassage);
                        Assert.AreEqual(Action.None,t.Use());
                        Go(0,21);
                        yield return null;
                        yield return null;
                        Frame();
                        Assert.AreEqual(1,walk.Level);
                        Assert.IsTrue(t.InPassage);
                        Assert.AreEqual(TransferPhase.Walk,run.Phase);
                        Go(0,26.6f);
                    }
                    else
                    {
                        Go(0,walk.Position.z);
                        yield return null;
                        yield return null;
                        Frame();
                        Assert.IsFalse(t.InPassage);
                        Assert.AreEqual(TransferPhase.Walk,run.Phase);
                    }
                    Go(number==15?-2.68f:2.68f,walk.Position.z);
                    yield return null;
                    yield return null;
                    Frame();
                    Assert.IsTrue(walk.OnPlatform);
                    Assert.AreEqual(1,walk.Level);
                    Assert.AreSame(ticket.Second,t.Line);
                    Assert.AreEqual(ticket.SecondDirection,t.Direction);
                    Assert.AreEqual(TransferPhase.BoardSecond,run.Phase);
                    Assert.IsFalse(run.WrongWay);
                    game.ThirdPerson=false;
                    Go(walk.Position.x,t.Line.DoorNear(t.Feet.z));
                    t.Skip();
                    Assert.AreEqual(Action.Board,t.Use());
                    yield return null;
                    Assert.AreEqual(TransferPhase.RideSecond,run.Phase);
                    Assert.IsTrue(t.Advance(t.Dwell+t.Run));
                    t.Advance(4);
                    yield return null;
                    Assert.AreEqual(number==15?"青山一丁目":"四ツ谷",t.Stop.Name);
                    Assert.AreEqual(TransferPhase.LeaveSecond,run.Phase);
                    Assert.That(PlayerPrefs.GetString(key),Does.Not.Contain(ticket.Id));
                    Assert.AreEqual(Action.Leave,t.Use());
                    yield return null;
                    Assert.AreEqual(TransferPhase.Complete,run.Phase);
                    var saved=new TravelJournal(game.Network1980);
                    saved.Merge(PlayerPrefs.GetString(key));
                    Assert.IsTrue(saved.Walked);
                    Assert.IsTrue(saved.Has(game.Network1980.Line("M")));
                    Assert.IsTrue(saved.HasStamp(saved.Tickets[12]));
                    Assert.IsTrue(saved.HasStamp(saved.Tickets[14]));
                    Assert.AreEqual(number==16,saved.HasStamp(saved.Tickets[15]));
                    Assert.AreEqual(number-13,saved.TicketCount);
                }
                game.Home();
            }
            finally
            {
                prefix.SetValue(game,previous);
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                load.Invoke(game,null);
            }
            LogAssert.NoUnexpectedReceived();
        }
    }
}
