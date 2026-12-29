using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class RidePosePrivacyTests
    {
        RidePrivacyPolicy policy;

        [SetUp]
        public void SetUp()
        {
            policy=new RidePrivacyPolicy();
            for(int i=0;i<3;i++)policy.Join(i,(ulong)(100+i));
        }

        void Filter(int from,int to,bool block=false,bool mute=false,ulong? user=null)
        {
            Assert.IsTrue(policy.Update(from,0,new PeerFilter {
                peer=to,user=user??(ulong)(100+to),blocked=block,muted=mute
            }));
        }

        void Pair(int a,int b,bool visible)
        {
            Assert.AreEqual(visible,policy.AllowsPose(a,b),$"{a} to {b}");
            Assert.AreEqual(visible,policy.AllowsPose(b,a),$"{b} to {a}");
        }

        [Test]
        public void NeitherSideSeesPosesUntilBothSavedFiltersArrive()
        {
            Pair(0,1,false);
            Filter(0,1);
            Pair(0,1,false);
            Filter(1,0,block:true);
            Pair(0,1,false);
            Filter(1,0);
            Pair(0,1,true);
            Assert.IsFalse(policy.AllowsPose(0,0));
            Pair(0,99,false);
        }

        [TestCase(0,1,2)]
        [TestCase(1,0,2)]
        [TestCase(1,2,0)]
        public void BlockingStopsBothLocationStreamsButLeavesThirdPassengerAlone(int from,int to,int other)
        {
            for(int i=0;i<3;i++)
                for(int j=0;j<3;j++)if(i!=j)Filter(i,j);
            Pair(from,to,true);
            Filter(from,to,block:true);
            Pair(from,to,false);
            Pair(from,other,true);
            Pair(to,other,true);
            // A passenger cannot clear a block set by the other person.
            Filter(to,from);
            Pair(from,to,false);
            Filter(to,from,block:true);
            Filter(from,to);
            Pair(from,to,false);
            Filter(to,from);
            Pair(from,to,true);
        }

        [Test]
        public void MutingAndDisablingChatOrVoiceDoNotHidePassengers()
        {
            Filter(0,1,mute:true);
            Filter(1,0);
            Assert.IsFalse(policy.Allows(1,0,false));
            Pair(0,1,true);
            Assert.IsTrue(policy.Update(0,1,new TextConsent{enabled=false}));
            Assert.IsTrue(policy.Update(1,1,new VoiceConsent{enabled=false}));
            Pair(0,1,true);
            Assert.IsFalse(policy.Allows(0,1,false));
            Assert.IsFalse(policy.Allows(0,1,true));
        }

        [Test]
        public void ReusedConnectionAndHostMigrationNeedNewIdentityBoundFilters()
        {
            Filter(0,1);Filter(1,0);
            Pair(0,1,true);
            policy.Leave(1);
            Pair(0,1,false);
            policy.Join(1,551);
            Filter(1,0);
            Filter(0,1); // Delayed clear for the previous passenger.
            Pair(0,1,false);
            Filter(0,1,user:551);
            Pair(0,1,true);
            policy.Clear();
            policy.Join(0,551);policy.Join(1,100);
            Pair(0,1,false);
        }

        [Test]
        public void FloodRevocationClosesPoseRoutingBeforeTransportDisconnect()
        {
            Filter(0,1);Filter(1,0);
            Pair(0,1,true);
            bool accepted=true;
            for(int i=0;i<100 && accepted;i++)
                accepted=policy.Update(1,0,new VoiceConsent());
            Assert.IsFalse(accepted);
            Pair(0,1,false);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TokyoWelcomeCarriesNavigationWithoutHostTicketSeatOrGestures(bool riding)
        {
            var host=new Pose {
                route=2,stop=9,direction=-1,arrival=152,feet=new Vector3(.988f,0,2),yaw=27,
                riding=riding,seat=riding?1:-1,reading=riding,walking=!riding,wave=!riding,
                ticket=8,coat=3,style=4,sequence=52
            };
            var expected=new Pose {
                route=2,stop=9,direction=-1,arrival=152,feet=host.feet,yaw=27,riding=riding,seat=-1
            };
            Assert.AreEqual(expected,RideSession.JoinAnchor(host));
            Assert.AreEqual(8,host.ticket);
        }

        [Test]
        public void IndependentShiosaiStartSharesNoPositionInWelcome()
        {
            var host=new Pose{feet=new Vector3(1,0,4),yaw=25,seat=7,riding=true,coat=2,sequence=21};
            Assert.AreEqual(new Pose{seat=-1},RideSession.JoinAnchor(host));
        }
    }
}
