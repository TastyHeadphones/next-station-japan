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
