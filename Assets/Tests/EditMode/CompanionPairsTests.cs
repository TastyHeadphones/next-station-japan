using System.Collections.Generic;
using NUnit.Framework;

namespace Shiosai.Tests
{
    public sealed class CompanionPairsTests
    {
        RidePrivacyPolicy privacy;
        CompanionPairs server;
        readonly List<(int id,ulong user,CompanionNotice notice)> notices=new();

        [SetUp]
        public void Setup()
        {
            notices.Clear();
            privacy=new RidePrivacyPolicy();
            server=new CompanionPairs(privacy,(id,user,n)=>notices.Add((id,user,n)));
            for(int i=0;i<4;i++)Join(i);
            for(int i=0;i<4;i++)
                for(int j=0;j<4;j++)
                    if(i!=j)Filter(i,j);
        }

        static ulong User(int id)=>(ulong)(id+101);
        void Join(int id)
        {
            privacy.Join(id,User(id));
            Text(id,true);
        }

        void Text(int id,bool enabled,double now=0)
        {
            Assert.That(privacy.Update(id,now,new TextConsent{enabled=enabled}),Is.True);
            server.Tick(now,id);
        }

        void Filter(int id,int peer,bool mute=false,bool block=false,double now=0,ulong? identity=null)
        {
            Assert.That(privacy.Update(id,now,new PeerFilter {
                peer=peer,user=identity??User(peer),muted=mute,blocked=block
            }),Is.True);
            server.Tick(now,id);
        }

        void Send(int id,int peer,CompanionAction action,uint token,double now,ulong? user=null)
        {
            Assert.That(server.Request(id,new CompanionRequest {
                peer=peer,user=user??User(peer),action=action,token=token
            },now),Is.True);
        }

        void Check(int index,int id,int peer,CompanionState state,uint token,ulong? user=null,ulong? recipient=null)
        {
            var sent=notices[index];
            Assert.That(sent.id,Is.EqualTo(id));
            Assert.That(sent.user,Is.EqualTo(recipient??User(id)));
            Assert.That(sent.notice.peer,Is.EqualTo(peer));
            Assert.That(sent.notice.user,Is.EqualTo(user??User(peer)));
            Assert.That(sent.notice.token,Is.EqualTo(token));
            Assert.That(sent.notice.state,Is.EqualTo(state));
        }

        void Both(int from,int to,CompanionState state,uint token)
        {
            Assert.That(notices.Count,Is.EqualTo(2));
            Check(0,from,to,state,token);
            Check(1,to,from,state==CompanionState.Sent?CompanionState.Received:state,token);
            notices.Clear();
        }

        uint Invite(int from=0,int to=1,double now=0)
        {
            Send(from,to,CompanionAction.Invite,0,now);
            Assert.That(notices.Count,Is.EqualTo(2));
            uint token=notices[0].notice.token;
            Assert.That(token,Is.Not.Zero);
            Both(from,to,CompanionState.Sent,token);
            return token;
        }

        void Unavailable(int from,int to,double now,ulong? user=null,uint token=0)
        {
            Send(from,to,CompanionAction.Invite,token,now,user);
            Assert.That(notices.Count,Is.EqualTo(1));
            Check(0,from,to,CompanionState.Unavailable,0,user);
            notices.Clear();
        }

        void Accept(int from,int to,uint token,double now)
        {
            Send(to,from,CompanionAction.Accept,token,now);
            Both(from,to,CompanionState.Paired,token);
        }

        [Test]
        public void OnlyNamedRecipientCanAcceptAndOnlyPartnersCanEnd()
        {
            uint token=Invite();
            Send(0,1,CompanionAction.Accept,token,1);
            Send(2,0,CompanionAction.Accept,token,1);
            Send(1,0,CompanionAction.Accept,token,1,User(2));
            Send(1,2,CompanionAction.Accept,token,1);
            Send(1,0,CompanionAction.Accept,0,1);
            Send(1,0,(CompanionAction)99,token,1);
            Assert.That(notices,Is.Empty);
            Accept(0,1,token,2);
            server.Tick(300);
            Send(1,0,CompanionAction.Accept,token,301);
            Send(2,1,CompanionAction.End,token,301);
            Send(1,0,CompanionAction.End,token,301,User(2));
            Send(0,1,CompanionAction.End,0,301);
            Assert.That(notices,Is.Empty);
            Send(1,0,CompanionAction.End,token,302);
            Both(0,1,CompanionState.None,token);
        }

        [Test]
        public void CrossedRequestsNeverAutoAcceptOrNotifyOtherPairs()
        {
            uint a=Invite();
            Unavailable(1,0,0);
            Unavailable(2,0,0);
            Unavailable(0,2,2);
            uint b=Invite(2,3,2);
            Assert.That(a,Is.Not.EqualTo(b));
            Send(1,0,CompanionAction.Accept,b,3);
            Assert.That(notices,Is.Empty);
            Accept(0,1,a,3);
            Unavailable(1,3,4);
            Text(0,false,5);
            Both(0,1,CompanionState.None,a);
            Accept(2,3,b,6);
        }

        [Test]
        public void RequiresBothExplicitTextUpdatesAndMatchingFiltersAfterReconnect()
        {
            privacy.Leave(1);
            privacy.Join(1,User(1));
            Unavailable(0,1,0);
            Filter(0,1,now:1);
            Filter(1,0,now:1);
            Unavailable(0,1,2);
            Text(1,true,3);
            privacy.Leave(0);
            Join(0);
            Filter(0,1,now:4);
            Filter(1,0,now:4,identity:774);
            Unavailable(0,1,4);
            Filter(1,0,now:5);
            Invite(now:6);
        }

        [Test]
        public void NoSelfForgedOrStaleTargetsAndOneGenericFailure()
        {
            Unavailable(0,0,0);
            Unavailable(0,1,2,User(3));
            Unavailable(0,1,4,token:9);
            Unavailable(0,7,6);
            Unavailable(0,1,8,0);
            Filter(1,0,block:true,now:9);
            Unavailable(0,1,10);
            Assert.That(server.Request(9,default,11),Is.False);
            Assert.That(notices,Is.Empty);
        }

        [TestCase(0,false,false)]
        [TestCase(1,false,true)]
        [TestCase(0,true,true)]
        [TestCase(1,true,false)]
        public void MuteOrBlockImmediatelyRevokesEitherState(int actor,bool mute,bool paired)
        {
            uint token=Invite();
            if(paired)Accept(0,1,token,1);
            Filter(actor,1-actor,mute,!mute,2);
            Both(0,1,CompanionState.None,token);
            Send(1,0,CompanionAction.Accept,token,3);
            Assert.That(notices,Is.Empty);
            Unavailable(actor,1-actor,4);
            Unavailable(1-actor,actor,4);
            Filter(actor,1-actor,now:5);
            Assert.That(notices,Is.Empty);
        }

        [Test]
        public void RechecksTextAtAcceptanceAndIgnoresUnrelatedFiltersAndVoice()
        {
            uint token=Invite();
            Filter(1,2,mute:true,now:1);
            Filter(0,1,block:true,now:1,identity:User(3));
            privacy.Update(1,1,new VoiceConsent{enabled=false});
            server.Tick(1,1);
            Assert.That(notices,Is.Empty);
            privacy.Update(1,2,new TextConsent{enabled=false});
            Send(1,0,CompanionAction.Accept,token,2);
            Both(0,1,CompanionState.None,token);
            Unavailable(1,0,3);
        }

        [Test]
        public void LateAcceptExpiresWithoutWaitingForATickAndCannotReviveAnOldOffer()
        {
            uint first=Invite();
            server.Tick(29.999);
            Assert.That(notices,Is.Empty);
            Send(1,0,CompanionAction.Accept,first,30);
            Both(0,1,CompanionState.None,first);
            Unavailable(0,1,57);
            uint second=Invite(now:60);
            Assert.That(second,Is.Not.EqualTo(first));
            Send(1,0,CompanionAction.Accept,first,61);
            Send(0,1,CompanionAction.End,first,61);
            Assert.That(notices,Is.Empty);
            server.Tick(90);
            Both(0,1,CompanionState.None,second);
        }

        [Test]
        public void DeclineSurvivesRejoinButAnAcceptedReverseInvitationRestoresChoice()
        {
            uint a=Invite();
            Send(1,0,CompanionAction.End,a,1);
            Both(0,1,CompanionState.None,a);
            privacy.Leave(0);
            Join(0);
            Filter(0,1,now:2);
            Filter(1,0,now:2);
            Unavailable(0,1,3);
            uint b=Invite(1,0,4);
            Accept(1,0,b,5);
            Filter(0,1,mute:true,now:6);
            Both(1,0,CompanionState.None,b);
            Filter(0,1,now:7);
            Unavailable(1,0,7);
            Invite(0,1,8);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void RejoiningPassengerCanMakeANewRequestAfterBothFiltersArrive(int returning)
        {
            var old=Invite();
            Accept(0,1,old,1);
            int stayed=1-returning;
            privacy.Leave(returning);
            server.Tick(5,returning);
            Both(0,1,CompanionState.None,old);
            // A new connection for the same account still needs explicit
            // two-way admission. The survivor cannot repeatedly prompt it.
            const int replacement=7;
            privacy.Join(replacement,User(returning));
            Text(replacement,true,6);
            Filter(replacement,stayed,now:6);
            void Refused(double time)
            {
                Send(replacement,stayed,CompanionAction.Invite,0,time);
                Assert.That(notices.Count,Is.EqualTo(1));
                Check(0,replacement,stayed,CompanionState.Unavailable,0,recipient:User(returning));
                notices.Clear();
            }
            Refused(6);
            Filter(stayed,replacement,block:true,now:7,identity:User(returning));
            Refused(8);
            Filter(stayed,replacement,now:9,identity:User(returning));
            Unavailable(stayed,replacement,9,User(returning));
            Send(replacement,stayed,CompanionAction.Invite,0,10);
            Assert.That(notices.Count,Is.EqualTo(2));
            var offer=notices[1].notice;
            Assert.That(offer.state,Is.EqualTo(CompanionState.Received));
            Assert.That(offer.token,Is.Not.EqualTo(old));
            Assert.That(offer.peer,Is.EqualTo(replacement));
            Assert.That(offer.user,Is.EqualTo(User(returning)));
            notices.Clear();
            Send(stayed,replacement,CompanionAction.Accept,old,11,User(returning));
            Assert.That(notices,Is.Empty);
            Send(stayed,replacement,CompanionAction.Accept,offer.token,12,User(returning));
            Assert.That(notices.Count,Is.EqualTo(2));
            Assert.That(notices.TrueForAll(n=>n.notice.state==CompanionState.Paired));
        }

        [Test]
        public void DisconnectDoesNotResetAPendingInvitationCooldown()
        {
            uint token=Invite();
            privacy.Leave(0);
            server.Tick(1,0);
            Both(0,1,CompanionState.None,token);
            Join(0);
            Filter(0,1,now:2);
            Filter(1,0,now:2);
            Unavailable(0,1,3);
            Invite(now:31);
        }

        [Test]
        public void WithdrawalCannotBeUsedToSpamOnePassengerOrTheWholeRoster()
        {
            uint token=Invite();
            Send(0,1,CompanionAction.End,token,.1);
            Both(0,1,CompanionState.None,token);
            Unavailable(0,2,.2);
            Unavailable(0,1,2);
            Invite(0,2,4);
        }

        [Test]
        public void DisconnectRevokesBothHandlesAndNewAuthorityRequiresANewDecision()
        {
            uint a=Invite();
            Accept(0,1,a,1);
            privacy.Leave(1);
            server.Tick(2);
            Both(0,1,CompanionState.None,a);
            Join(1);
            Filter(0,1,now:3);
            Filter(1,0,now:3);
            server=new CompanionPairs(privacy,(id,user,n)=>notices.Add((id,user,n)));
            uint b=Invite(now:4);
            Assert.That(b,Is.Not.EqualTo(a));
            Send(1,0,CompanionAction.Accept,a,5);
            Assert.That(notices,Is.Empty);
            Accept(0,1,b,6);
        }

        [Test]
        public void FloodClosesRoutingAndEndsTheCurrentPair()
        {
            uint token=Invite();
            Accept(0,1,token,1);
            bool admitted=true;
            for(int i=0;i<100 && admitted;i++)
                admitted=server.Request(1,new CompanionRequest{action=CompanionAction.End},2);
            Assert.That(admitted,Is.False);
            Assert.That(privacy.Allows(1,0,false),Is.False);
            Both(0,1,CompanionState.None,token);
        }
    }
}
