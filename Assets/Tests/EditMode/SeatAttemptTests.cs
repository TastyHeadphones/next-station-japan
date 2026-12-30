using System.Collections.Generic;
using System.Reflection;
using Mirror;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class SeatAttemptTests
    {
        static Pose Numbered(uint sequence,int seat=3)=>new Pose {
            id=7,sequence=sequence,riding=true,seat=seat,feet=Line.Seat(seat)
        };

        [TestCase(false,false)]
        [TestCase(false,true)]
        [TestCase(true,false)]
        [TestCase(true,true)]
        public void HostResolvesAnExpiredSeatBeforeOrAfterTheClockSweep(bool tokyo,bool swept)
        {
            // Drive the real host receive path. Keep both sockets off the
            // transport and suppress only the outbound SeatTaken message.
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var root=new GameObject("Seat arbitration");
            root.SetActive(false);
            try
            {
                var game=root.AddComponent<Journey>();
                var host=root.AddComponent<RideSession>();
                host.Game=game;
                void Set(string key,object value)=>typeof(Journey).GetProperty(key).SetValue(game,value);
                Set("Silent",true);
                var claim=Numbered(0);
                if(tokyo)
                {
                    var network=new TokyoNetwork(false);
                    var line=network.Line("M");
                    var trip=new TokyoTrip(line,0,1);
                    double railTime=line.Timetable.Offset(0,1)+5;
                    trip.SyncTo(railTime);
                    Assert.AreEqual(Action.Board,trip.Use());
                    trip.Feet=new Vector3(-.45f,0,line.Centre(0)+(line.Door(0)+line.Door(1))*.5f+1.04f);
                    trip.Yaw=0;
                    Assert.AreEqual(Action.Sit,trip.Use());
                    claim=TokyoPresence.Describe(trip);
                    Assert.IsTrue(TokyoPresence.Valid(network,claim,railTime));
                    Set("InTokyo",true);
                    Set("Network1980",network);
                    Set("Clock",railTime);
                }

                Dictionary<int,T> Map<T>(string name)=>
                    (Dictionary<int,T>)typeof(RideSession).GetField(name,flags).GetValue(host);
                void Call(string name,params object[] args)=>typeof(RideSession).GetMethod(name,flags).Invoke(host,args);
                var positions=Map<Pose>("positions");
                var seen=Map<float>("lastSeen");
                void Send(int id,uint sequence)
                {
                    // Each call represents another transport tick, without
                    // waiting for real time or installing a Mirror server.
                    Map<Introduction>("members")[id]=new Introduction{id=id,user=(ulong)id+10};
                    Map<float>("moveAfter").Remove(id);
                    Map<float>("blockedUntil")[id]=float.MaxValue;
                    var pose=claim;
                    pose.sequence=sequence;
                    Call("ReceivePose",new NetworkConnectionToClient(id){isReady=true,isAuthenticated=true},pose);
                }

                Send(1,uint.MaxValue);
                Assert.IsTrue(positions.ContainsKey(1));
                seen[1]=Time.unscaledTime-3.875f;
                Send(2,10);
                Assert.IsFalse(positions.ContainsKey(2),"A valid seat still belongs to the first rider.");
                seen[1]=Time.unscaledTime-4;
                if(swept)Call("ExpirePositions",Time.unscaledTime);
                Assert.AreEqual(!swept,positions.ContainsKey(1));
                Send(2,10);
                Assert.IsFalse(positions.ContainsKey(2),"Repeating a rejected claim cannot reserve a vacancy.");
                Send(2,11);
                Assert.IsTrue(positions.ContainsKey(2),"At four seconds the next real claim wins.");
                Assert.AreEqual(11u,positions[2].sequence);
                Call("ExpirePositions",Time.unscaledTime);
                Assert.IsFalse(positions.ContainsKey(1));
                Send(1,0);
                Assert.IsFalse(positions.ContainsKey(1),"The returning player cannot displace the new occupant.");
                seen[2]=Time.unscaledTime-4.7f;
                Call("ExpirePositions",Time.unscaledTime);
                Send(2,11);
                Send(2,9);
                Assert.IsFalse(positions.ContainsKey(2),"Expired coordinates cannot return in a late duplicate.");
                Send(1,1);
                Assert.AreEqual(1u,positions[1].sequence);
                Call("Depart",1);
                Send(1,0);
                Assert.AreEqual(0u,positions[1].sequence,"Reusing a connection ID starts a fresh sequence.");
            }
            finally {Object.DestroyImmediate(root);}
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OldDenialCannotEjectTheNextOccupantOfTheSameSeat(bool standWasSent)
        {
            var attempt=new SeatAttempt();
            var denied=Numbered(41);
            attempt.Sent(denied);
            if(standWasSent)attempt.Sent(new Pose{sequence=42,riding=true,seat=-1});
            else attempt.Release(); // Stand and retry within the same 66 ms interval.

            // The other passenger left. This time the server admits our claim.
            var retry=Numbered(45);
            Assert.That(RideSession.SameClaim(retry,denied),Is.True);
            Assert.That(attempt.Denied(null,0,retry,denied),Is.False);
            attempt.Sent(retry);
            Assert.That(attempt.Denied(null,0,retry,denied),Is.False);
            Assert.That(attempt.Denied(null,0,retry,retry),Is.True);
        }

        [Test]
        public void DelayedDenialStillAppliesWithinOneAttemptAcrossSequenceWrap()
        {
            var attempt=new SeatAttempt();
            var initial=Numbered(uint.MaxValue-1);
            var latest=Numbered(1);
            attempt.Sent(initial);
            attempt.Sent(Numbered(0));
            attempt.Sent(latest);
            Assert.That(attempt.Denied(null,0,latest,initial));
            Assert.That(attempt.Denied(null,0,latest,Numbered(0)));
            Assert.That(attempt.Denied(null,0,latest,latest));
            Assert.That(attempt.Denied(null,0,latest,Numbered(uint.MaxValue-2)),Is.False);
            Assert.That(attempt.Denied(null,0,latest,Numbered(2)),Is.False);
            Assert.That(attempt.Denied(null,0,Numbered(1,4),initial),Is.False);
            attempt.Release(); // Disconnect and reconnect without moving.
            attempt.Sent(Numbered(2));
            Assert.That(attempt.Denied(null,0,Numbered(2),latest),Is.False);
        }

        [Test]
        public void TurnbackKeepsAnUninterruptedClaimButStandingEndsIt()
        {
            var network=new TokyoNetwork(false);
            var line=network.Line("M");
            var trip=new TokyoTrip(line,1,-1);
            trip.SyncTo(line.Timetable.Offset(1,-1)+5);
            Assert.That(trip.Use(),Is.EqualTo(Action.Board));
            trip.Feet=new Vector3(-.45f,0,line.Centre(0)+(line.Door(0)+line.Door(1))*.5f+1.04f);
            trip.Yaw=0;
            Assert.That(trip.Use(),Is.EqualTo(Action.Sit));
            double at=trip.RunStart+line.Timetable.Duration(1,-1);
            trip.SyncTo(at-.1);
            var before=TokyoPresence.Describe(trip);
            before.sequence=22;
            var attempt=new SeatAttempt();
            attempt.Sent(before);

            trip.SyncTo(at+.1);
            var after=TokyoPresence.Describe(trip);
            after.sequence=23;
            Assert.That(after.direction,Is.EqualTo(1));
            Assert.That(attempt.Denied(network,at+.1,after,before));
            attempt.Sent(after);
            Assert.That(attempt.Denied(network,at+.1,after,before));
            Assert.That(trip.Use(),Is.EqualTo(Action.Stand));
            attempt.Release();
            trip.Yaw=-90;
            Assert.That(trip.Use(),Is.EqualTo(Action.Sit));
            var retry=TokyoPresence.Describe(trip);
            retry.sequence=24;
            attempt.Sent(retry);
            Assert.That(TokyoPresence.Conflict(network,retry,before,at+.1));
            Assert.That(attempt.Denied(network,at+.1,retry,before),Is.False);
            Assert.That(attempt.Denied(network,at+.1,retry,after),Is.False);
            Assert.That(attempt.Denied(network,at+.1,retry,retry));
        }
    }
}
