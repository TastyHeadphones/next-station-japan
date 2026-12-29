using NUnit.Framework;
using Steamworks;

namespace Shiosai.Tests
{
    public sealed class RideAdmissionTests
    {
        sealed class Directory : IRideDirectory
        {
            public ulong Owner=>1;
            public ulong Self=>2;
            public bool Joined;
            public bool Contains(ulong user)=>user==1 || user==2 || user==3 && Joined;
            public ulong Identify(string address)=>0;
            public string Address(ulong user)=>"";
            public bool Ready(ulong user)=>false;
            public void SetReady(bool value) { }
            public bool Transfer(ulong user)=>false;
        }

        [Test]
        public void IntroductionsWaitForMembershipAndRejectFalseHostOrSelf()
        {
            var directory=new Directory();
            var roster=new RideIntroductions();
            var guest=new Introduction{id=13,user=3,name="unverified"};
            Assert.That(roster.Confirm(directory,new Introduction{id=0,user=3},0),Is.False);
            Assert.That(roster.Confirm(directory,new Introduction{id=12,user=1},0),Is.False);
            Assert.That(roster.Confirm(directory,new Introduction{id=12,user=2},0),Is.False);
            Assert.That(roster.Confirm(directory,new Introduction{id=0,user=1},0));
            Assert.That(roster.Confirm(directory,guest,0),Is.False);
            Assert.That(roster.Take(directory,1,out _),Is.False);
            directory.Joined=true;
            Assert.That(roster.Take(directory,2,out var peer));
            Assert.That(peer.user,Is.EqualTo(3));
            Assert.That(peer.name,Is.Null);
            Assert.That(roster.Confirm(directory,peer,2));
            Assert.That(roster.Take(directory,3,out _),Is.False);
            directory.Joined=false;
            Assert.That(roster.Confirm(directory,guest,4),Is.False);
            roster.Forget(13);
            Assert.That(roster.Take(directory,12,out _),Is.False);
            Assert.That(roster.Confirm(directory,guest,13),Is.False);
            directory.Joined=true;
            Assert.That(roster.Take(directory,17,out peer));
            Assert.That(peer.user,Is.Zero);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LateSameRoomSuccessHasExactlyOneMembershipToRelease(bool retrySucceeded)
        {
            var flow=new SteamLobbyFlow();
            Assert.That(flow.ShouldLeaveLateJoin(50,0,60));
            Assert.That(flow.ShouldLeaveLateJoin(60,0,60),Is.False);
            Assert.That(flow.ShouldLeaveLateJoin(60,0,60),Is.False);
            ulong active=retrySucceeded?60UL:0UL;
            Assert.That(flow.ReleaseLateJoin(active),Is.EqualTo(retrySucceeded?0UL:60UL));
            Assert.That(flow.ReleaseLateJoin(active),Is.Zero);
            Assert.That(flow.ShouldLeaveLateJoin(70,70,0),Is.False);
            Assert.That(flow.ReleaseLateJoin(0),Is.Zero);
        }

        [TestCase("tokyo-1980",true)]
        [TestCase("shiosai",false)]
        [TestCase("",null)]
        [TestCase("wrong",null)]
        public void FullInvitationUsesOnlyKnownDestinationFromMatchingProduct(string mode,bool? expected)
        {
            const string build="playtest-0.4.7-12";
            Assert.That(SteamLobbyPolicy.InviteMode(SteamLobbyPolicy.Tag,build,build,mode),Is.EqualTo(expected));
            Assert.That(SteamLobbyPolicy.InviteMode("other",build,build,mode),Is.Null);
            Assert.That(SteamLobbyPolicy.InviteMode(SteamLobbyPolicy.Tag,"0.4.7-12",build,mode),Is.Null);
            Assert.That(SteamLobbyPolicy.InviteMode(SteamLobbyPolicy.Tag,"","",mode),Is.Null);
        }

        [TestCase(EChatRoomEnterResponse.k_EChatRoomEnterResponseFull,"roomFull")]
        [TestCase(EChatRoomEnterResponse.k_EChatRoomEnterResponseDoesntExist,"rideClosed")]
        [TestCase(EChatRoomEnterResponse.k_EChatRoomEnterResponseMemberBlockedYou,"unavailable")]
        [TestCase(EChatRoomEnterResponse.k_EChatRoomEnterResponseYouBlockedMember,"unavailable")]
        [TestCase(EChatRoomEnterResponse.k_EChatRoomEnterResponseBanned,"unavailable")]
        [TestCase(EChatRoomEnterResponse.k_EChatRoomEnterResponseError,"unavailable")]
        public void OnlyAnExplicitSteamRefusalCanOfferTheSameRoom(EChatRoomEnterResponse response,string expected)
        {
            Assert.That(SteamLobbyPolicy.JoinFailure((uint)response,false),Is.EqualTo(expected));
            Assert.That(SteamLobbyPolicy.JoinFailure((uint)response,true),Is.EqualTo("unavailable"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RetryExpiresAndDoesNotOutliveCancellation(bool fromInvite)
        {
            var retry=new RideRetry();
            Assert.That(retry.Available(0),Is.False);
            retry.Offer(123,fromInvite,false,22);
            Assert.That(retry.Available(22));
            Assert.That(retry.Target,Is.EqualTo(123));
            Assert.That(retry.Invited,Is.EqualTo(fromInvite));
            Assert.That(retry.Local,Is.False);
            Assert.That(retry.Available(111.9));
            Assert.That(retry.Available(112),Is.False);
            retry.Offer(456,false,false,114);
            retry.Clear();
            Assert.That(retry.Available(114),Is.False);
            Assert.That(retry.Target,Is.Zero);
            Assert.That(retry.Invited,Is.False);
        }

        [TestCase(-1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void InvalidClockClearsEarlierTarget(double time)
        {
            var retry=new RideRetry();
            retry.Offer(54,true,false,0);
            retry.Offer(99,true,false,time);
            Assert.That(retry.Available(0),Is.False);
            Assert.That(retry.Target,Is.Zero);
        }

        [Test]
        public void LocalOffersCannotUseSteamDestinations()
        {
            var retry=new RideRetry();
            retry.Offer(43,false,true,8);
            Assert.That(retry.Available(8),Is.False);
            retry.Offer(0,true,false,8);
            Assert.That(retry.Available(8),Is.False);
            retry.Offer(0,true,true,8);
            Assert.That(retry.Available(8));
            Assert.That(retry.Local);
            Assert.That(retry.Invited,Is.False);
        }
    }
}
