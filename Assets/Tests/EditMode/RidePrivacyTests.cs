using System.Collections.Generic;
using NUnit.Framework;

namespace Shiosai.Tests
{
    public sealed class RidePrivacyTests
    {
        RidePrivacyPolicy policy;

        [SetUp]
        public void Setup()
        {
            policy=new RidePrivacyPolicy();
            policy.Join(0,100);
            policy.Join(1,101);
        }

        void Filter(int from,int to,bool mute=false,bool block=false,ulong? user=null) =>
            Assert.That(policy.Update(from,0,new PeerFilter {
                peer=to,user=user??(ulong)(100+to),muted=mute,blocked=block
            }),Is.True);
        void Voice(int id,bool enabled=true) =>
            Assert.That(policy.Update(id,0,new VoiceConsent{enabled=enabled}),Is.True);
        void Expect(int from,int to,bool text,bool voice)
        {
            Assert.That(policy.Allows(from,to,false),Is.EqualTo(text),$"text {from} to {to}");
            Assert.That(policy.Allows(from,to,true),Is.EqualTo(voice),$"voice {from} to {to}");
        }
        void Pair()
        {
            Filter(0,1);Filter(1,0);
            Voice(0);Voice(1);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FailedBlockSaveStillClosesCommunicationAndLocationBeforeStorage(bool flushFails)
        {
            Pair();
            var users=new List<ulong>{910};
            void Apply()=>Filter(0,1,block:true);
            void Stage(string value)
            {
                Assert.That(value,Is.EqualTo("910,101"));
                Expect(1,0,false,false);
                Expect(0,1,false,false);
                Assert.IsFalse(policy.AllowsPose(0,1));
                Assert.IsFalse(policy.AllowsPose(1,0));
                if(!flushFails)throw new UnityEngine.PlayerPrefsException("setter");
            }
            Assert.IsFalse(RidePrivacyChange.Block(users,101,true,Apply,Stage,
                ()=>throw new UnityEngine.PlayerPrefsException("flush")));
            CollectionAssert.AreEqual(new ulong[]{910,101},users);
            // A later successful write must include the session-only block.
            string saved=null;
            Assert.IsTrue(RidePrivacyChange.Block(users,102,true,()=>{},s=>saved=s,()=>{}));
            Assert.AreEqual("910,101,102",saved);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FailedUnblockRestoresTheListAndWaitsForAnExplicitRetry(bool flushFails)
        {
            Pair();
            Filter(0,1,block:true);
            var users=new List<ulong>{910,101,777};
            string staged=null;
            void Stage(string value)
            {
                staged=value;
                Expect(1,0,false,false);
                CollectionAssert.AreEqual(new ulong[]{910,101,777},users);
                if(!flushFails && value=="910,777")throw new UnityEngine.PlayerPrefsException("setter");
            }
            void Flush()
            {
                if(staged=="910,777")throw new UnityEngine.PlayerPrefsException("flush");
            }
            Assert.IsFalse(RidePrivacyChange.Block(users,101,false,
                ()=>Assert.Fail("Failed permission grant reached the network"),Stage,Flush));
            Assert.AreEqual("910,101,777",staged);
            Assert.IsFalse(policy.AllowsPose(1,0));
            bool flushed=false;
            Assert.IsTrue(RidePrivacyChange.Block(users,101,false,()=>{
                Assert.IsTrue(flushed);
                Filter(0,1);
            },value=>staged=value,()=>flushed=true));
            Assert.AreEqual("910,777",staged);
            CollectionAssert.AreEqual(new ulong[]{910,777},users);
            Expect(1,0,true,true);
        }

        [Test]
        public void ChatOffIsImmediateAndAStorageOutageCannotReenableIt()
        {
            Pair();
            void Consent(bool enabled)=>Assert.IsTrue(policy.Update(0,0,new TextConsent{enabled=enabled}));
            void Fail(bool disabled)
            {
                Expect(1,0,false,true);
                Expect(0,1,false,true);
                throw new UnityEngine.PlayerPrefsException("unavailable");
            }
            Assert.IsFalse(RidePrivacyChange.Save(true,()=>Consent(false),Fail,()=>{}));
            Assert.IsFalse(RidePrivacyChange.Save(false,()=>Consent(true),Fail,()=>{}));
            Expect(1,0,false,true);
            Assert.IsTrue(RidePrivacyChange.Save(false,()=>Consent(true),off=>Assert.IsFalse(off),()=>{}));
            Expect(1,0,true,true);
        }

        [Test]
        public void PrivacyWarningLastsSixSecondsAndDoesNotConsumePendingInvitations()
        {
            var preview=new SteamInvitePreview();
            Assert.IsTrue(preview.Begin(101,910,10));
            preview.PrivacySaveFailed(11);
            Assert.AreEqual("privacySaveFailed",preview.Notice(16.99));
            Assert.IsNull(preview.Notice(17));
            Assert.AreEqual(101UL,preview.Target);
            Assert.AreEqual(910UL,preview.Sender);
        }

        [Test]
        public void VoicePacketsEveryTwentyMillisecondsSurviveThirtyHertzHostBatches()
        {
            Pair();
            int packets=0;
            for(int frame=1;frame<=300;frame++)
            {
                double arrival=frame/30d;
                // All messages drained during this frame have the same
                // receipt time, even if recorded on different client ticks.
                while((packets+1)*30<=frame*50)
                {
                    Assert.IsTrue(policy.TryVoiceFrame(1,arrival),$"Frame {frame}, packet {packets}");
                    packets++;
                }
            }
            Assert.AreEqual(500,packets);
        }

        [Test]
        public void ReliableChatAndSignalCanArriveTogetherAfterADelay()
        {
            ChatLine text=new(){text="platform"},signal=new(){signal=2};
            Assert.IsTrue(policy.TryChatLine(1,5) && QuickChat.Normalize(ref text));
            Assert.IsTrue(policy.TryChatLine(1,5) && QuickChat.Normalize(ref signal));
            Assert.IsFalse(policy.TryChatLine(1,5));
            Assert.IsTrue(policy.TryChatLine(0,5),"One rider cannot spend another's allowance.");
            Assert.IsTrue(policy.TryChatLine(1,5.8),"Next ordinary send at the client's 800 ms cadence.");
            Assert.IsFalse(policy.TryChatLine(1,5.8));
        }

        [Test]
        public void FloodIsBoundedPerChannelAndIdleTimeCannotBankAnUnlimitedBurst()
        {
            Pair();
            int voice=0,chat=0;
            for(int ms=0;ms<=1300;ms++)
            {
                double now=ms*.001;
                for(int i=0;i<5;i++)
                {
                    if(policy.TryVoiceFrame(1,now))voice++;
                    if(policy.TryChatLine(1,now))chat++;
                }
            }
            Assert.AreEqual(3+1300/19,voice);
            Assert.AreEqual(2+1300/650,chat);
            for(int i=0;i<5;i++)
            {
                Assert.AreEqual(i<3,policy.TryVoiceFrame(1,900));
                Assert.AreEqual(i<2,policy.TryChatLine(1,900));
            }
        }

        [Test]
        public void ClockRollbackInvalidTimesAndConsentTogglesCannotRefillOrPoisonABudget()
        {
            Pair();
            for(int i=0;i<3;i++)Assert.IsTrue(policy.TryVoiceFrame(1,10));
            for(int i=0;i<2;i++)Assert.IsTrue(policy.TryChatLine(1,10));
            Voice(1,false);Voice(1);
            policy.Update(1,10,new TextConsent{enabled=false});
            policy.Update(1,10,new TextConsent{enabled=true});
            foreach(double t in new[]{9,double.NaN,double.PositiveInfinity,double.NegativeInfinity,10,10.018})
            {
                Assert.IsFalse(policy.TryVoiceFrame(1,t));
                Assert.IsFalse(policy.TryChatLine(1,t));
            }
            Assert.IsTrue(policy.TryVoiceFrame(1,10.019));
            Assert.IsFalse(policy.TryChatLine(1,10.649));
            Assert.IsTrue(policy.TryChatLine(1,10.65));
        }

        [Test]
        public void EachPacketStillChecksCurrentPermissionsAndRejoinStartsWithoutVoice()
        {
            Pair();
            var stamps=new System.Collections.Generic.Dictionary<int,float>{{0,10},{1,10}};
            bool Speak()=>policy.TryVoiceFrame(1,10) && policy.AllowsVoice(1,0,stamps,10);
            bool Chat()=>policy.TryChatLine(1,10) && policy.Allows(1,0,false);
            Assert.IsTrue(Speak());
            Assert.IsTrue(Chat());
            Filter(0,1,mute:true);
            Assert.IsFalse(Speak());
            Assert.IsFalse(Chat());
            Filter(0,1);
            Assert.IsTrue(Speak());
            Assert.IsFalse(Speak());
            policy.Leave(1);
            Assert.IsFalse(policy.TryVoiceFrame(1,10));
            Assert.IsFalse(policy.TryChatLine(1,10));
            policy.Join(1,103);
            Assert.IsFalse(policy.TryVoiceFrame(1,10));
            Assert.IsFalse(policy.Allows(1,0,false));
            Filter(1,0);Filter(0,1,user:103);Voice(1);
            Assert.IsTrue(Speak());
            Assert.IsTrue(Chat());
            policy.Clear();
            Assert.IsFalse(policy.TryVoiceFrame(1,10));
            Assert.IsFalse(policy.TryChatLine(1,10));
        }

        [Test]
        public void WaitsForBothIntroductionsAndOptInBeforeVoice()
        {
            Expect(0,0,true,false);
            Expect(1,0,false,false);
            Filter(0,1);
            Expect(1,0,false,false);
            Expect(0,1,false,false);
            Filter(1,0);
            Expect(1,0,true,false);
            Voice(1);
            Expect(0,1,true,false);
            Expect(1,0,true,false);
            Voice(0);
            Expect(1,0,true,true);
            Expect(0,0,true,false);
            Voice(1,false);
            Expect(0,1,true,false);
            Expect(1,0,true,false);
        }

        [Test]
        public void MuteIsDirectionalAndBlockIsMutualOnlyForThatPair()
        {
            Pair();
            policy.Join(2,102);Voice(2);
            Filter(1,2);Filter(2,1);
            Filter(0,1,mute:true);
            Expect(0,1,true,true);
            Expect(1,0,false,false);
            Filter(1,0,block:true);
            Expect(0,1,false,false);
            Expect(1,0,false,false);
            Expect(1,2,true,true);
            Expect(2,1,true,true);
            Filter(1,0);
            Expect(0,1,true,true);
            Expect(1,0,false,false);
            Filter(0,1);
            Expect(1,0,true,true);
        }

        [Test]
        public void TextAndVoiceAreIndependentEvenWithRapidToggles()
        {
            Pair();
            policy.Update(1,0,new TextConsent{enabled=false});
            Expect(1,1,false,false);
            Expect(1,0,false,true);
            Expect(0,1,false,true);
            policy.Update(1,0,new TextConsent{enabled=true});
            Voice(1,false);Voice(1);Voice(1,false);
            Expect(0,1,true,false);
        }

        [Test]
        public void ReusedConnectionRequiresFreshConsentAndMatchingIdentity()
        {
            Pair();
            policy.Leave(1);
            Expect(1,0,false,false);
            Assert.That(policy.Update(1,0,new VoiceConsent{enabled=true}),Is.False);
            policy.Join(1,234);
            Filter(1,0);
            Filter(0,1); // Old passenger's delayed allow.
            Expect(0,1,false,false);
            Filter(0,1,user:234);
            Expect(0,1,true,false);
            Voice(1);
            Expect(0,1,true,true);
            policy.Clear();
            Expect(0,1,false,false);
            Expect(0,0,false,false);
        }

        [Test]
        public void FullRosterFitsButFloodClosesRoutingUntilRejoin()
        {
            Pair();
            for(int i=2;i<SteamLobbyPolicy.Capacity;i++)
            {
                policy.Join(i,(ulong)(100+i));
                Filter(0,i);
            }
            for(int i=1;i<=90;i++)
                Assert.That(policy.Update(0,i,new VoiceConsent{enabled=true}),Is.True);
            bool accepted=true;
            for(int i=0;i<100 && accepted;i++)
                accepted=policy.Update(0,90,new VoiceConsent{enabled=true});
            Assert.That(accepted,Is.False);
            Expect(0,1,false,false);
            Expect(1,0,false,false);
            Expect(1,1,true,false);
        }
    }
}
