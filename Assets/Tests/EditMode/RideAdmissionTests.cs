using NUnit.Framework;
using Steamworks;
using System.Collections.Generic;

namespace Shiosai.Tests
{
    public sealed class RideAdmissionTests
    {
        sealed class Directory : IRideDirectory
        {
            public ulong Owner {get;set;}=1;
            public ulong Self {get;set;}=2;
            public bool Joined;
            public int Extra;
            public bool Contains(ulong user)=>user==1 || user==2 || user==3 && Joined ||
                user>=4 && user<=(ulong)(3+Extra);
            public ulong Identify(string address)=>0;
            public string Address(ulong user)=>"";
            public bool Ready(ulong user)=>false;
            public void SetReady(bool value) { }
            public bool Transfer(ulong user)=>false;
        }

        static List<Introduction> Members()=>new() {
            new Introduction{id=0,user=1,name="host"},
            new Introduction{id=7,user=2,name="guest"},
            new Introduction{id=13,user=3,name="private"}
        };

        [Test]
        public void LateSteamMembershipRecoversEvenAfterTheOriginalIntroductionExpires()
        {
            var host=new Directory{Self=1,Joined=true};
            var guest=new Directory();
            var roster=new RideIntroductions();
            var refresh=new RideRosterRefresh();
            var members=Members();
            Assert.That(roster.Confirm(guest,members[2],0),Is.False);
            guest.Joined=true;
            // The next poll runs after the deadline. No cached identity
            // survives, so recovery requires a fresh statement from the host.
            Assert.That(roster.Take(guest,4,out var expired));
            Assert.That(expired.user,Is.Zero);
            var recovered=new List<Introduction>();
            refresh.Tick(host,members,5,(id,peer)=>{
                if(id==7 && peer.id==13 && roster.Confirm(guest,peer,5))recovered.Add(peer);
            });
            Assert.That(recovered.Count,Is.EqualTo(1));
            Assert.That(recovered[0].user,Is.EqualTo(3));
            Assert.That(recovered[0].name,Is.Null);
        }

        [Test]
        public void OnlyFreshlyConfirmedIdentitiesSurviveALocalRosterGap()
        {
            var host=new Directory{Self=1,Joined=true};
            var guest=new Directory{Joined=true};
            var roster=new RideIntroductions();
            var refresh=new RideRosterRefresh();
            var members=Members();
            var privacy=new RidePrivacyPolicy();
            privacy.Join(7,2);
            privacy.Join(13,3);
            privacy.Update(13,0,new PeerFilter{peer=7,user=2});
            Assert.That(roster.Confirm(guest,members[2],0));
            privacy.Update(7,0,new PeerFilter{peer=13,user=3,muted=true});
            Assert.That(privacy.Allows(7,13,false));
            guest.Joined=false;
            privacy.Update(7,1,new PeerFilter{peer=13,user=3,blocked=true});
            roster.Forget(13);
            void Receive(int id,Introduction peer)
            {
                if(id==7 && peer.id==13)
                    Assert.That(roster.Confirm(guest,peer,5),Is.False);
            }
            refresh.Tick(host,members,5,Receive);
            Assert.That(roster.Take(guest,6,out _),Is.False);
            Assert.That(privacy.Allows(7,13,false),Is.False);
            Assert.That(privacy.Allows(13,7,false),Is.False);
            guest.Joined=true;
            Assert.That(roster.Take(guest,7,out var late));
            Assert.That(roster.Confirm(guest,late,7));
            privacy.Update(7,7,new PeerFilter{peer=late.id,user=late.user,muted=true});
            Assert.That(privacy.Allows(7,13,false));
            Assert.That(privacy.Allows(13,7,false),Is.False);
        }

        [Test]
        public void GoodbyeOrHostChangeCannotResurrectAnUnconfirmedAccount()
        {
            var host=new Directory{Self=1,Joined=true};
            var guest=new Directory();
            var roster=new RideIntroductions();
            var refresh=new RideRosterRefresh();
            var members=Members();
            int offers=0;
            void Receive(int id,Introduction peer)
            {
                if(id!=7 || peer.id!=13)return;
                offers++;
                Assert.That(roster.Confirm(guest,peer,1),Is.False);
            }
            refresh.Tick(host,members,1,Receive);
            roster.Forget(13);
            guest.Joined=true;
            Assert.That(roster.Take(guest,2,out _),Is.False);
            host.Joined=false;
            refresh.Tick(host,members,5,Receive);
            host.Joined=true;
            host.Owner=2;
            refresh.Tick(host,members,9,Receive);
            Assert.That(offers,Is.EqualTo(1));
            Assert.That(roster.Take(guest,10,out _),Is.False);
        }

        [Test]
        public void RosterBroadcastIsBoundedAnonymousAndExcludesSelfAndDepartures()
        {
            var host=new Directory{Self=1,Joined=true,Extra=13};
            var members=Members();
            for(int i=4;i<=16;i++)members.Add(new Introduction{id=i+100,user=(ulong)i,name="private"});
            var refresh=new RideRosterRefresh();
            var delivered=new HashSet<(int recipient,int sender)>();
            void Receive(int id,Introduction peer)
            {
                Assert.That(id,Is.Not.EqualTo(peer.id));
                Assert.That(peer.name,Is.Null);
                Assert.That(peer.user,Is.Not.Zero);
                Assert.That(delivered.Add((id,peer.id)),Is.True);
            }
            refresh.Tick(host,members,0,Receive);
            refresh.Tick(host,members,3.999,Receive);
            Assert.That(delivered.Count,Is.EqualTo(16*15));
            delivered.Clear();
            host.Joined=false;
            refresh.Tick(host,members,4,Receive);
            Assert.That(delivered.Count,Is.EqualTo(15*14));
            foreach(var delivery in delivered)
            {
                Assert.That(delivery.recipient,Is.Not.EqualTo(13));
                Assert.That(delivery.sender,Is.Not.EqualTo(13));
            }
            delivered.Clear();
            members.RemoveAt(0);
            refresh.Tick(host,members,8,Receive);
            Assert.That(delivered,Is.Empty);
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
