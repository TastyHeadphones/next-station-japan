using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class RideVoiceRangeTests
    {
        readonly RidePrivacyPolicy privacy=new();
        readonly Dictionary<int,float> lastSeen=new();

        [SetUp]
        public void Setup()
        {
            privacy.Clear();
            lastSeen.Clear();
            for(int i=0;i<3;i++)
            {
                privacy.Join(i,(ulong)(100+i));
                Assert.IsTrue(privacy.Update(i,0,new VoiceConsent{enabled=true}));
                for(int j=0;j<i;j++){Filter(i,j);Filter(j,i);}
            }
        }

        void Filter(int from,int to,bool mute=false,bool block=false)=>
            Assert.IsTrue(privacy.Update(from,0,new PeerFilter{
                peer=to,user=(ulong)(100+to),muted=mute,blocked=block
            }));

        bool Route(int from,int to,float now=10)=>privacy.AllowsVoice(from,to,lastSeen,now);

        [Test]
        public void MissingOrStalledPositionClosesBothDirectionsWithoutSilencingOtherRiders()
        {
            lastSeen[0]=lastSeen[2]=10;
            Assert.IsFalse(Route(0,1));
            Assert.IsFalse(Route(1,0));
            lastSeen[1]=8.51f;
            Assert.IsTrue(Route(0,1));
            Assert.IsTrue(Route(1,0));
            Assert.IsTrue(CompanionLink.Fresh(lastSeen[1],10.25f,false),"The body can still be on screen.");
            Assert.IsFalse(Route(0,1,10.25f));
            Assert.IsFalse(Route(1,0,10.25f));
            Assert.IsTrue(Route(0,2,10.25f));
            Assert.IsTrue(privacy.AllowsPose(0,1));
            Assert.IsTrue(privacy.Allows(1,0,false),"A voice cutoff does not disable text.");
            // Consent messages cannot revive a stale position.
            Assert.IsTrue(privacy.Update(1,10.25,new VoiceConsent{enabled=true}));
            Assert.IsFalse(Route(1,0,10.25f));
            lastSeen[1]=10.26f;
            Assert.IsTrue(Route(0,1,10.26f));
            Assert.IsTrue(Route(1,0,10.26f));
        }

        [Test]
        public void TheExactCutoffUsesUnscaledReceiptTimeAndFailsClosedOnInvalidTimestamps()
        {
            foreach(float now in new[]{1.5f,30.3f,123456.4f})
            {
                lastSeen[0]=now;
                lastSeen[1]=now-1.49f;
                Assert.IsTrue(Route(1,0,now));
                foreach(float invalid in new[]{now-1.5f,now+.1f,-.01f,float.NaN,float.PositiveInfinity,float.NegativeInfinity})
                {
                    lastSeen[1]=invalid;
                    Assert.IsFalse(Route(1,0,now));
                    Assert.IsFalse(Route(0,1,now));
                }
            }
        }

        [Test]
        public void FreshPositionsNeverUndoFiltersOrConsentAfterRejoin()
        {
            lastSeen[0]=lastSeen[1]=10;
            Filter(0,1,mute:true);
            Assert.IsFalse(Route(1,0));
            Assert.IsTrue(Route(0,1));
            Filter(0,1,block:true);
            Assert.IsFalse(Route(1,0));
            Assert.IsFalse(Route(0,1));
            Filter(0,1);
            Assert.IsTrue(Route(1,0));
            privacy.Leave(1);
            privacy.Join(1,101);
            Filter(0,1);Filter(1,0);
            Assert.IsFalse(Route(1,0));
            Assert.IsFalse(Route(0,1));
            Assert.IsTrue(privacy.Update(1,10,new VoiceConsent{enabled=true}));
            Assert.IsTrue(Route(1,0));
            Assert.IsFalse(Route(1,1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ReceiverRejectsStaleSpeechAndOutOfRangeQueuesEvenWithAVisibleModel(bool tokyo)
        {
            // Exercise the predicate shared by incoming frames and queued
            // playback without starting a scene, a voice source or Steam.
            var root=new GameObject("Voice range");
            root.SetActive(false);
            try
            {
                const BindingFlags hidden=BindingFlags.NonPublic|BindingFlags.Instance;
                var game=root.AddComponent<Journey>();
                void Set(string key,object value)=>typeof(Journey).GetProperty(key).SetValue(game,value);
                var peer=System.Activator.CreateInstance(typeof(Journey).GetNestedType("Peer",BindingFlags.NonPublic),true);
                void Peer(string key,object value)=>peer.GetType().GetField(key).SetValue(peer,value);
                var check=typeof(Journey).GetMethod("VoiceInRange",hidden);
                bool InRange(float now)=>(bool)check.Invoke(game,new object[]{peer,now});
                Pose other;
                if(tokyo)
                {
                    var network=new TokyoNetwork(false);
                    var line=network.Line("M");
                    var trip=new TokyoTrip(line,0,1);
                    double now=line.Timetable.Offset(0,1)+5;
                    trip.SyncTo(now);
                    Assert.AreEqual(Action.Board,trip.Use());
                    trip.Feet=Vector3.back*6;
                    Set("InTokyo",true);
                    Set("Network1980",network);
                    Set("Trip",trip);
                    Set("Clock",now);
                    other=TokyoPresence.Describe(trip);
                }
                else
                {
                    Set("Rider",new Passenger{Riding=true,Feet=Vector3.back*6});
                    other=new Pose{riding=true,seat=-1,feet=game.Rider.Feet};
                }
                Peer("Seen",true);
                Peer("Visible",true);
                Peer("Pose",other);
                Peer("SeenAt",12f);
                Assert.IsTrue(InRange(13.49f));
                Assert.IsFalse(InRange(13.5f));
                Peer("SeenAt",13.5f);
                Assert.IsTrue(InRange(13.5f));
                // The avatar's interpolated display point stays at the origin.
                // Only the latest network position can authorize playback.
                other.feet=Vector3.forward*6;
                Peer("Pose",other);
                Assert.IsFalse(InRange(13.51f));
                other.feet=Vector3.back*3;
                Peer("Pose",other);
                Assert.IsTrue(InRange(13.52f));
                foreach(string flag in new[]{"Muted","Blocked","Visible","Seen"})
                {
                    bool required=flag=="Visible" || flag=="Seen";
                    Peer(flag,!required);
                    Assert.IsFalse(InRange(13.53f),flag);
                    Peer(flag,required);
                }
                if(tokyo)
                {
                    other.arrival+=game.Trip.Line.Timetable.Interval;
                    Peer("Pose",other);
                    Assert.IsFalse(InRange(13.54f),"Identical coordinates on a separate run.");
                }
                Assert.AreEqual(0u,typeof(Journey).GetField("poseSequence",hidden).GetValue(game),
                    "Sampling a playing stream must not advance outgoing pose sequence numbers.");
            }
            finally {Object.DestroyImmediate(root);}
        }
    }
}
