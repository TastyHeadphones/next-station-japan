using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Shiosai.Tests
{
    public sealed class CentralJourneyTests
    {
        [UnityTest]
        public IEnumerator BothTokyoJourneysSaveOnlyAfterLeavingTheSecondTrain()
        {
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-nsj-offline")<0)
                Assert.Ignore("Uses an isolated offline profile");
            yield return SceneManager.LoadSceneAsync("Shiosai");
            yield return null;
            var game=Object.FindAnyObjectByType<Journey>();
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var prefix=typeof(Journey).GetField("profilePrefix",flags);
            var load=typeof(Journey).GetMethod("LoadJournal",flags);
            string profile="Central."+System.Guid.NewGuid().ToString("N")+".";
            string key=profile+"TokyoJournal1";
            var previous=prefix.GetValue(game);
            try
            {
                prefix.SetValue(game,profile);
                load.Invoke(game,null);
                for(int number=13;number<=14;number++)
                {
                    game.Show(Page.Tickets);
                    Assert.IsTrue(game.StartTicket(number));
                    var t=game.Trip;
                    var run=game.CurrentTicket;
                    Assert.AreEqual(Action.Board,t.Use());
                    yield return null;
                    t.Advance(t.Dwell+t.Run);t.Advance(4);
                    yield return null;
                    Assert.AreEqual(Action.Leave,t.Use());
                    yield return null;
                    Assert.AreEqual(TransferPhase.Walk,run.Phase);
                    var hall=GameObject.Find("東京 • 地下中央口").transform;
                    var w=t.Central;
                    t.Yaw=0;
                    int count=0;
                    bool sawShift=false;
                    game.ThirdPerson=true;
                    while(run.Phase==TransferPhase.Walk && count++<1700)
                    {
                        string guide=w.GuideTo(run.Ticket.Second.Code,1);
                        int d="↑↗→↘↓↙←↖".IndexOf(guide[0]);
                        Assert.GreaterOrEqual(d,0);
                        var before=t.Line;
                        float a=d*45*Mathf.Deg2Rad;
                        t.Walk(new(Mathf.Sin(a),Mathf.Cos(a)),.13f);
                        Assert.IsFalse(run.Observe(t));
                        if(before!=t.Line)
                        {
                            sawShift=true;
                            yield return null;
                            yield return null;
                            Assert.AreEqual(hall,GameObject.Find("東京 • 地下中央口").transform);
                            Assert.That(Vector3.Distance(hall.TransformPoint(w.Position),t.Feet),Is.LessThan(.002f));
                            Assert.That(game.View.transform.position.y-t.Feet.y,Is.InRange(1,2.65f));
                        }
                        else if(count%130==0)yield return null;
                    }
                    Assert.IsTrue(sawShift);
                    Assert.AreEqual(TransferPhase.BoardSecond,run.Phase);
                    Assert.AreEqual(Page.Ride,game.Page);
                    game.ThirdPerson=false;
                    float x=number==13?-72.8f:-3.82f;
                    float z=number==13?-1.5f:26;
                    void Go(float px,float pz)
                    {
                        var delta=new Vector3(px,0,pz)-w.Position;delta.y=0;
                        int n=Mathf.CeilToInt(delta.magnitude/.16f);
                        t.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                        for(int i=0;i<n;i++){t.Walk(Vector2.up,delta.magnitude/n);run.Observe(t);}
                    }
                    Go(w.Position.x,z);Go(x,z);Go(x,z+t.Line.DoorNear(t.Feet.z)-t.Feet.z);
                    t.Skip();
                    Assert.AreEqual(Action.Board,t.Use(),t.Feet.ToString());
                    yield return null;
                    t.Advance(t.Dwell+t.Run);t.Advance(4);
                    yield return null;
                    string id=run.Ticket.Id;
                    Assert.That(PlayerPrefs.GetString(key),Does.Not.Contain(id));
                    Assert.AreEqual(Action.Leave,t.Use());
                    yield return null;
                    Assert.AreEqual(TransferPhase.Complete,run.Phase);
                    Assert.That(PlayerPrefs.GetString(key),Does.Contain(id));
                }
                var journal=new TravelJournal(game.Network1980);
                journal.Merge(PlayerPrefs.GetString(key));
                Assert.AreEqual(2,journal.TicketCount);
                game.Show(Page.Tickets);
                yield return null;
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
