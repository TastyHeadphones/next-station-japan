using System.Text;
using NUnit.Framework;
using Steamworks;
using Stage=Shiosai.SteamLobbyFlow.Stage;

namespace Shiosai.Tests
{
    public sealed class SteamLobbyTests
    {
        [TestCase(0,22)]
        [TestCase(71,22)]
        [TestCase(70,23)]
        [TestCase(70,0)]
        public void ChangedSteamProfileCannotDispatchInvitesOrResumeTheOldSession(int user,int app)
        {
            var live=((ulong)user,(uint)app);
            var gate=new SteamAccountGate(70,22,()=>live);
            Assert.IsFalse(gate.Dispatch(()=>Assert.Fail("Stale callback dispatched")));
            live=(70UL,22U);
            Assert.IsFalse(gate.Check());
            Assert.IsTrue(gate.Lost);
        }

        [Test]
        public void IdentityChangeDuringCallbacksPreventsVoiceAndProgressTick()
        {
            ulong user=70;
            var gate=new SteamAccountGate(user,22,()=>(user,22U));
            int ticks=0;
            if(gate.Dispatch(()=>user=71))ticks++;
            Assert.AreEqual(71UL,user);
            Assert.IsTrue(gate.Lost);
            Assert.AreEqual(0,ticks);
        }

        [Test]
        public void SameSteamIdentitySurvivesConnectivityCallbacks()
        {
            var gate=new SteamAccountGate(70,22,()=>(70UL,22U));
            bool connected=true;
            Assert.IsTrue(gate.Dispatch(()=>connected=false));
            Assert.IsFalse(connected);
            Assert.IsTrue(gate.Dispatch(()=>connected=true));
            Assert.IsTrue(connected);
            Assert.IsFalse(gate.Lost);
        }

        [Test]
        public void MissingSteamClientInterfaceFailsClosedWithoutRequerying()
        {
            int reads=0;
            var gate=new SteamAccountGate(70,22,()=>{reads++;throw new System.InvalidOperationException();});
            Assert.IsFalse(gate.Check());
            Assert.IsFalse(gate.Check());
            Assert.AreEqual(1,reads);
        }

        [TestCase(EPersonaChange.k_EPersonaChangeNameFirstSet)]
        [TestCase(EPersonaChange.k_EPersonaChangeName | EPersonaChange.k_EPersonaChangeAvatar)]
        public void DelayedSteamNamesRefreshTheAdmittedPassengerThroughTheNameFilter(EPersonaChange flags)
        {
            var rider=new Introduction{id=7,user=12,name=SteamLobbyPolicy.PassengerName("[unknown]")};
            Assert.AreEqual("Passenger",rider.name);
            var change=new PersonaStateChange_t {m_ulSteamID=12,m_nChangeFlags=flags};
            string Read(CSteamID id)
            {
                Assert.AreEqual(12UL,id.m_SteamID);
                return "<紅>\n\u202e葉";
            }
            string Filter(string value,ulong user,bool isName)
            {
                Assert.AreEqual("紅葉",value);
                Assert.AreEqual(12UL,user);
                Assert.IsTrue(isName);
                return "<Aki>\n"+new string('a',40);
            }
            Assert.IsTrue(SteamLobbyPolicy.RefreshPersona(ref rider,change,Read,Filter));
            Assert.AreEqual("Aki"+new string('a',21),rider.name);
            Assert.AreEqual(7,rider.id);
            Assert.AreEqual(12UL,rider.user);
        }

        [Test]
        public void ReusedConnectionAndUnrelatedSteamEventsCannotRenameARider()
        {
            var rider=new Introduction{id=7,user=19,name="Ren"};
            var change=new PersonaStateChange_t {m_ulSteamID=12,m_nChangeFlags=EPersonaChange.k_EPersonaChangeName};
            string Read(CSteamID id)=>throw new AssertionException("Unexpected account lookup");
            string Filter(string value,ulong user,bool isName)=>throw new AssertionException("Unexpected filter call");
            Assert.IsFalse(SteamLobbyPolicy.RefreshPersona(ref rider,change,Read,Filter));
            change.m_ulSteamID=19;
            change.m_nChangeFlags=EPersonaChange.k_EPersonaChangeGamePlayed;
            Assert.IsFalse(SteamLobbyPolicy.RefreshPersona(ref rider,change,Read,Filter));
            change.m_nChangeFlags=EPersonaChange.k_EPersonaChangeNameFirstSet;
            foreach(var missing in new[]{"","[unknown]","  "})
                Assert.IsFalse(SteamLobbyPolicy.RefreshPersona(ref rider,change,_=>missing,Filter));
            Assert.AreEqual("Ren",rider.name);
        }

        [TestCase(SampleTrip.Mode.Standard,true,true,true)]
        [TestCase(SampleTrip.Mode.Alone,false,false,false)]
        [TestCase(SampleTrip.Mode.Together,false,false,true)]
        public void LaunchModeGatesPublicDestinationsRetriesAndAcceptedInvitations(
            SampleTrip.Mode mode,bool listing,bool shiosai,bool tokyo)
        {
            var scope=new RideScope(mode);
            Assert.AreEqual(listing,scope.CanJoin(null));
            Assert.AreEqual(shiosai,scope.CanJoin(false));
            Assert.AreEqual(tokyo,scope.CanJoin(true));
            Assert.AreEqual(tokyo,scope.MatchesLocal(true,scope.Protocol));
            Assert.AreEqual(shiosai,scope.MatchesLocal(false,scope.Protocol));
            Assert.IsFalse(scope.MatchesLocal(true,0));
        }

        [Test]
        public void PairCannotJoinAnOrdinaryPlaytestOrExchangeLocalWelcomes()
        {
            const string version="playtest-0.6.3";
            var pair=new RideScope(SampleTrip.Mode.Together);
            var standard=new RideScope(SampleTrip.Mode.Standard);
            var tag=SteamLobbyPolicy.Tag;
            var tokyo=SteamLobbyPolicy.Mode(true);
            Assert.AreEqual(RailClock.Protocol,standard.Protocol);
            Assert.AreEqual(SteamLobbyPolicy.Build(version,RailClock.Protocol),standard.Build(version));
            Assert.AreNotEqual(pair.Build(version),standard.Build(version));
            Assert.IsNull(SteamLobbyPolicy.InviteMode(tag,pair.Build(version),standard.Build(version),tokyo));
            Assert.IsNull(SteamLobbyPolicy.InviteMode(tag,standard.Build(version),pair.Build(version),tokyo));
            Assert.IsFalse(pair.MatchesLocal(true,standard.Protocol));
            Assert.IsFalse(standard.MatchesLocal(true,pair.Protocol));
            Assert.IsTrue(pair.MatchesLocal(true,pair.Protocol));
        }

        [TestCase(SampleTrip.Mode.Standard,18)]
        [TestCase(SampleTrip.Mode.Together,32786)]
        public void OldClientsCannotAcceptAWalkingSlotThroughSteamOrLocalHello(SampleTrip.Mode mode,int old)
        {
            const string version="playtest-test";
            var scope=new RideScope(mode);
            var legacy=SteamLobbyPolicy.Build(scope.Standard?version:"otemachi-pair-"+version,(ushort)old);
            string tokyo=SteamLobbyPolicy.Mode(true);
            Assert.IsTrue(scope.MatchesLocal(true,scope.Protocol));
            Assert.IsFalse(scope.MatchesLocal(true,(ushort)old));
            Assert.IsNull(SteamLobbyPolicy.InviteMode(SteamLobbyPolicy.Tag,legacy,scope.Build(version),tokyo));
            Assert.IsNull(SteamLobbyPolicy.InviteMode(SteamLobbyPolicy.Tag,scope.Build(version),legacy,tokyo));
        }

        [Test]
        public void SamplesKeepIndependentJournalsButUseTheAccountsSafetySettings()
        {
            var solo=new RideScope(SampleTrip.Mode.Alone);
            var pair=new RideScope(SampleTrip.Mode.Together);
            var standard=new RideScope(SampleTrip.Mode.Standard);
            foreach(var key in new[]{"Stamps","Journeys","TokyoJournal1","TokyoJournal1.1","PostcardFolder"})
            {
                Assert.AreEqual(key,standard.ProfileKey(key));
                Assert.AreNotEqual(key,pair.ProfileKey(key));
                Assert.AreNotEqual(key,solo.ProfileKey(key));
                Assert.AreNotEqual(pair.ProfileKey(key),solo.ProfileKey(key));
            }
            foreach(var key in new[]{"TextChat","Blocks1"})
            {
                Assert.AreEqual(key,solo.ProfileKey(key));
                Assert.AreEqual(key,pair.ProfileKey(key));
            }
        }

        [Test]
        public void SteamUrlLaunchOnlyOffersASingleLobby()
        {
            Assert.That(SteamLobbyPolicy.LaunchLobby(" +connect_lobby  109775241234567890 "),
                Is.EqualTo(109775241234567890UL));
            foreach(string rejected in new[]{null,"","+connect_lobby","+connect_lobby -2",
                "+connect_lobby +2","+connect_lobby 0","+connect_lobby 18446744073709551616",
                "+connect_lobby 4 -nsj-host","-nsj-client 127.0.0.1","+connect_lobby 4 +connect_lobby 5",
                "+connect_lobby 4"+new string(' ',256)})
                Assert.That(SteamLobbyPolicy.LaunchLobby(rejected),Is.Zero,rejected);
        }

        [Test]
        public void InvitationCanSupersedeSearchWithoutInterruptingAdmissionOrRecovery()
        {
            var room=new SteamLobbyFlow();
            Assert.That(room.CanOfferInvitation);
            int query=room.Enter(Stage.Browsing,0);
            Assert.That(room.CanOfferInvitation);
            room.Enter(Stage.Idle,1);
            Assert.That(room.Current(Stage.Browsing,query),Is.False);
            foreach(var stage in new[]{Stage.Creating,Stage.CheckingListing,Stage.Joining,Stage.Connecting,Stage.Recovering})
            {
                room.Enter(stage,2);
                Assert.That(room.CanOfferInvitation,Is.False);
            }
            room.Enter(Stage.Online,3);
            Assert.That(room.CanOfferInvitation);
        }

        [TestCase("incompatible")]
        [TestCase("timeout")]
        [TestCase("rideClosed")]
        [TestCase("unavailable")]
        public void ColdLaunchFailureShowsOnlyATemporaryLocalReason(string reason)
        {
            var preview=new SteamInvitePreview();
            Assert.That(preview.Begin(41,0,1));
            double now=reason=="timeout"?11:2;
            if(reason=="unavailable")preview.Clear(); // RequestLobbyData declined immediately.
            else
            {
                if(reason!="timeout")preview.Observe(41,41,reason=="incompatible");
                Assert.That(preview.Resolve(now,_=>null,out var world,out var problem));
                Assert.That(world,Is.Null);
                Assert.AreEqual(reason,problem);
            }
            preview.Report(reason,now,false);
            Assert.IsFalse(preview.Pending);
            Assert.That(preview.Target,Is.Zero);
            Assert.That(preview.Sender,Is.Zero);
            Assert.AreEqual(reason,preview.Notice(now));
            Assert.AreEqual(reason,preview.Notice(now+5.99));
            Assert.IsNull(preview.Notice(now+6));
        }

        [Test]
        public void OverlayHintExpiresAfterSixSecondsAndNeverDelaysARetry()
        {
            var preview=new SteamInvitePreview();
            Assert.IsFalse(preview.CheckOverlay(false,1));
            Assert.AreEqual("overlayOff",preview.Notice(6.99));
            Assert.IsNull(preview.Notice(7));
            Assert.IsFalse(preview.CheckOverlay(false,8));
            Assert.AreEqual("overlayOff",preview.Notice(8));
            Assert.IsTrue(preview.CheckOverlay(true,8.01));
            Assert.IsNull(preview.Notice(8.01));
            preview.Report("incompatible",9,false);
            Assert.IsTrue(preview.CheckOverlay(true,9.1));
            Assert.AreEqual("incompatible",preview.Notice(9.1));
            Assert.IsTrue(preview.Begin(42,17,10));
            Assert.IsFalse(preview.CheckOverlay(false,10.1));
            Assert.AreEqual("overlayOff",preview.Notice(10.1));
            Assert.IsTrue(preview.Pending);
            Assert.AreEqual(42UL,preview.Target);
        }

        [Test]
        public void IgnoredAndUntrustedFailuresAreSilentAndCannotInterruptANewOffer()
        {
            var preview=new SteamInvitePreview();
            preview.Report("timeout",1,true);
            preview.Report("Steam lobby 41",1,false);
            Assert.IsNull(preview.Notice(1));
            preview.Report("unavailable",2,false);
            Assert.That(preview.Begin(42,17,3));
            Assert.IsNull(preview.Notice(3));
            preview.Report("rideClosed",3,false);
            preview.Observe(42,42,true);
            Assert.That(preview.Resolve(4,_=>true,out var world,out var problem));
            Assert.AreEqual(true,world);
            Assert.IsNull(problem);
            Assert.IsNull(preview.Notice(4));
            preview.Report("timeout",5,false);
            preview.Clear();
            Assert.IsNull(preview.Notice(5));
        }

        [Test]
        public void SwitchingGroupsAwaitsTheAcceptedLobbyAndIgnoresMemberCallbacks()
        {
            var check=new SteamInviteCheck();
            check.Observe(27,27,true);
            check.Begin(27,10);
            check.Observe(19,19,true);
            check.Observe(27,4,true);
            Assert.That(check.Resolve(11,out _),Is.False);
            Assert.That(check.Pending);
            check.Observe(27,27,true);
            Assert.That(check.Resolve(12,out var problem));
            Assert.That(problem,Is.Null);
            Assert.That(check.Pending,Is.False);
            Assert.That(check.Resolve(13,out _),Is.False);
        }

        [Test]
        public void CancelHostChangeOrExpiredSwitchCanNeverActOnALateResponse()
        {
            var check=new SteamInviteCheck();
            check.Begin(11,0);
            check.Clear();
            check.Observe(11,11,true);
            Assert.That(check.Resolve(1,out _),Is.False);
            check.Begin(12,2);
            check.Observe(11,11,true);
            Assert.That(check.Resolve(11.99,out _),Is.False);
            check.Observe(12,12,true);
            Assert.That(check.Resolve(12,out var problem));
            Assert.That(problem,Is.EqualTo("timeout"));
            Assert.That(check.Pending,Is.False);
            check.Begin(13,15);
            check.Observe(13,13,false);
            Assert.That(check.Resolve(16,out problem));
            Assert.That(problem,Is.EqualTo("rideClosed"));
        }

        [TestCase(true,16,1,null)]
        [TestCase(true,16,15,null)]
        [TestCase(true,16,16,"roomFull")]
        [TestCase(true,16,0,"unavailable")]
        [TestCase(true,0,0,"unavailable")]
        [TestCase(true,16,-1,"unavailable")]
        [TestCase(true,16,17,"incompatible")]
        [TestCase(true,32,1,"incompatible")]
        [TestCase(false,16,1,"incompatible")]
        public void UnavailableDestinationPreservesCurrentRide(bool matching,int limit,int count,string reason)
        {
            Assert.That(SteamInviteCheck.CheckDestination(matching,limit,count),Is.EqualTo(reason));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SoloInvitationsRejectKnownCapacityConflictsBeforeRevealingMembership(bool tokyo)
        {
            int limit=SteamLobbyPolicy.Capacity;
            string Problem(int slots,int members)=>SteamInviteCheck.InvitationProblem(tokyo,false,(tokyo,slots,members));
            Assert.AreEqual("incompatible",Problem(limit/2,1));
            Assert.AreEqual("incompatible",Problem(limit+1,0));
            Assert.AreEqual("incompatible",Problem(limit,limit+1));
            Assert.AreEqual("incompatible",Problem(0,limit+1));
            Assert.IsNull(Problem(0,0),"Pre-join data may be missing.");
            Assert.IsNull(Problem(limit,0));
            Assert.IsNull(Problem(limit,limit),"Allow Steam to return a retryable refusal.");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void InvitationRefreshChecksTheSameWorldAndProtectsAnExistingGroup(bool tokyo)
        {
            int limit=SteamLobbyPolicy.Capacity;
            foreach(bool online in new[]{false,true})
            {
                Assert.AreEqual("incompatible",SteamInviteCheck.InvitationProblem(tokyo,online,(!tokyo,limit,1)));
                Assert.AreEqual("incompatible",SteamInviteCheck.InvitationProblem(tokyo,online,(null,limit,1)));
                Assert.IsNull(SteamInviteCheck.InvitationProblem(tokyo,online,(tokyo,limit,1)));
            }
            Assert.AreEqual("unavailable",SteamInviteCheck.InvitationProblem(tokyo,true,(tokyo,limit,0)));
            Assert.AreEqual("roomFull",SteamInviteCheck.InvitationProblem(tokyo,true,(tokyo,limit,limit)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SoloInvitationWithNoRosterNeverWaitsForAnOnlineSwitch(bool tokyo)
        {
            var check=new SteamInviteCheck();
            check.Begin(41,0);
            check.Observe(41,41,true);
            Assert.IsTrue(check.ResolveInvitation(.1,tokyo,false,_=>(tokyo,0,0),
                _=>throw new System.Exception("Solo admission must not be delayed"),out var problem));
            Assert.IsNull(problem);
            Assert.IsFalse(check.Pending);
            Assert.IsFalse(SteamLobbyPolicy.Compatible(SteamLobbyPolicy.Tag,"a","a",SteamLobbyPolicy.Mode(tokyo),
                SteamLobbyPolicy.Capacity,0,out _),"A successful Steam entry still requires a real roster.");
        }

        [TestCase(true,16,1,null)]
        [TestCase(true,16,16,"roomFull")]
        [TestCase(true,15,1,"incompatible")]
        [TestCase(false,16,1,"incompatible")]
        public void GroupSwitchNeedsAnotherSteamConfirmationAfterAMissingCount(bool world,int limit,int count,string expected)
        {
            var check=new SteamInviteCheck();
            int reads=0,requests=0;
            (bool?,int,int) Inspect(ulong target)
            {
                Assert.AreEqual(41UL,target);
                if(++reads==1)return (true,16,SteamPublicCount.Read(false,0,"1"));
                return (world,limit,count);
            }
            bool Request(ulong target){Assert.AreEqual(41UL,target);requests++;return true;}
            bool Done(double now)=>check.ResolveInvitation(now,true,true,Inspect,Request,out _);
            check.Begin(41,1);
            check.Observe(41,41,true);
            Assert.IsFalse(Done(2));
            Assert.IsTrue(check.Pending);
            check.Observe(41,41,true); // Duplicate before the second request.
            Assert.IsFalse(Done(2.49));
            Assert.Zero(requests);
            Assert.IsFalse(Done(2.5));
            Assert.AreEqual(1,requests);
            check.Observe(42,42,true);
            check.Observe(41,99,true);
            Assert.IsFalse(Done(2.6));
            Assert.AreEqual(1,reads);
            check.Observe(41,41,true);
            Assert.IsTrue(check.ResolveInvitation(3,true,true,Inspect,Request,out var problem));
            Assert.AreEqual(expected,problem);
            Assert.AreEqual(2,reads);
            Assert.IsFalse(check.Pending);
            Assert.IsFalse(Done(4));
        }

        [Test]
        public void PermanentlyUnknownMembershipNeverSpendsMoreThanTwoAdditionalRequests()
        {
            var check=new SteamInviteCheck();
            int requests=0;
            bool Request(ulong target){requests++;return true;}
            bool Done(double now)=>check.ResolveInvitation(now,false,true,_=>(false,0,0),Request,out _);
            check.Begin(41,0);
            check.Observe(41,41,true);
            Assert.IsFalse(Done(1));
            Assert.IsFalse(Done(1.5));
            check.Observe(41,41,true);
            Assert.IsFalse(Done(2));
            Assert.IsFalse(Done(2.99));
            Assert.AreEqual(1,requests);
            Assert.IsFalse(Done(3));
            check.Observe(41,41,true);
            Assert.IsTrue(check.ResolveInvitation(4,false,true,_=>(false,16,0),Request,out var problem));
            Assert.AreEqual("unavailable",problem);
            Assert.AreEqual(2,requests);
            Assert.IsFalse(check.Pending);
            Assert.IsFalse(Done(5));
        }

        [TestCase("cancel",null)]
        [TestCase("refused","unavailable")]
        [TestCase("closed","rideClosed")]
        [TestCase("late","timeout")]
        public void InvitationRecheckHonoursCancellationLobbyLossAndOriginalDeadline(string action,string expected)
        {
            var check=new SteamInviteCheck();
            int requests=0;
            bool Request(ulong target){requests++;return action!="refused";}
            check.Begin(41,0);
            check.Observe(41,41,true);
            Assert.IsFalse(check.ResolveInvitation(9,true,true,_=>(true,16,0),Request,out _));
            if(action=="cancel")check.Clear();
            if(action=="closed")
            {
                check.Observe(41,0,false);
                check.Observe(41,41,true);
            }
            bool done=check.ResolveInvitation(9.5,true,true,_=>throw new System.Exception("Stale listing"),Request,out var problem);
            if(action=="late")
            {
                Assert.IsFalse(done);
                check.Observe(41,41,true);
                done=check.ResolveInvitation(10,true,true,_=>throw new System.Exception("Expired listing"),Request,out problem);
            }
            Assert.AreEqual(action!="cancel",done);
            Assert.AreEqual(expected,problem);
            Assert.AreEqual((action is "refused" or "late")?1:0,requests);
            Assert.IsFalse(check.Pending);
            check.Observe(41,41,true);
            Assert.IsFalse(check.ResolveInvitation(11,true,true,_=>(true,16,1),Request,out _));
            Assert.IsFalse(check.Pending);
        }

        [TestCase(15,1)]
        [TestCase(16,9.5)]
        public void WrongLimitOrNoTimeLeftNeverSchedulesAnotherCountRequest(int limit,double now)
        {
            var check=new SteamInviteCheck();
            check.Begin(41,0);
            check.Observe(41,41,true);
            Assert.IsTrue(check.ResolveInvitation(now,true,true,_=>(true,limit,0),
                _=>throw new System.Exception("Unexpected count request"),out var problem));
            Assert.AreEqual("unavailable",problem);
            Assert.IsFalse(check.Pending);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void NonMemberCanFindAndRecheckAPublicRideWithoutTheSteamRoster(bool tokyo)
        {
            int capacity=SteamLobbyPolicy.Capacity;
            var owner=new SteamPublicCount();
            owner.Begin(false,false,null);
            string hint=null;
            bool Write(string text){hint=text;return true;}
            Assert.IsTrue(owner.Update(1,Write));
            Assert.AreEqual("1",hint);
            (bool? world,int limit,int count) Listing(ulong id)=>
                (tokyo,capacity,SteamPublicCount.Read(true,0,hint));
            Assert.IsNull(SteamInviteCheck.ListingProblem(tokyo,Listing(41)));
            // A search result does not hold the last place. A subsequent
            // refresh can report full and then a vacancy on retry.
            var check=new SteamInviteCheck();
            check.Begin(41,0);
            Assert.IsTrue(owner.Update(capacity,Write));
            Assert.IsFalse(check.ResolveListing(1,tokyo,Listing,out _));
            check.Observe(41,41,true);
            Assert.IsTrue(check.ResolveListing(2,tokyo,Listing,out var problem));
            Assert.AreEqual("roomFull",problem);
            check.Begin(41,3);
            Assert.IsTrue(owner.Update(capacity-1,Write));
            check.Observe(41,41,true);
            Assert.IsTrue(check.ResolveListing(4,tokyo,Listing,out problem));
            Assert.IsNull(problem);
            Assert.AreEqual("incompatible",SteamInviteCheck.ListingProblem(!tokyo,Listing(41)));
            Assert.AreEqual("incompatible",SteamInviteCheck.ListingProblem(tokyo,(tokyo,0,Listing(41).count)));
        }

        [Test]
        public void AdvertisedOccupancyNeverOverridesSteamOrPermitsAnInvitationSwitch()
        {
            int capacity=SteamLobbyPolicy.Capacity;
            int Read(int direct)=>SteamPublicCount.Read(true,direct,"1");
            Assert.AreEqual("roomFull",SteamInviteCheck.ListingProblem(true,(true,capacity,Read(capacity))));
            Assert.AreEqual("incompatible",SteamInviteCheck.ListingProblem(true,(true,capacity,Read(capacity+1))));
            Assert.AreEqual("unavailable",SteamInviteCheck.ListingProblem(true,(true,capacity,Read(-1))));
            int unknown=SteamPublicCount.Read(false,0,"1");
            Assert.Zero(unknown);
            Assert.AreEqual("unavailable",SteamInviteCheck.InvitationProblem(true,true,(true,capacity,unknown)));
            Assert.IsFalse(SteamLobbyPolicy.Compatible(SteamLobbyPolicy.Tag,"test","test","tokyo-1980",
                capacity,0,out _),"Admission still needs actual members.");
        }

        [Test]
        public void InvalidOrMissingPublicCountCannotCreateAVacancy()
        {
            foreach(var text in new[]{null,"","0","01"," 1","-1","1\0","１","17","999","1/16"})
            {
                int count=SteamPublicCount.Read(true,0,text);
                Assert.Zero(count,text);
                Assert.AreEqual("unavailable",SteamInviteCheck.ListingProblem(true,(true,16,count)));
            }
        }

        [Test]
        public void PublicTallyRetriesMissedWritesAndSurvivesOnlyAPublicHandoff()
        {
            var owner=new SteamPublicCount();
            var sent=new System.Collections.Generic.List<string>();
            bool Publish(string text){sent.Add(text);return sent.Count!=1;}
            owner.Begin(false,false,null);
            Assert.IsTrue(owner.Active);
            Assert.IsFalse(owner.Update(0,Publish));
            Assert.IsFalse(owner.Update(17,Publish));
            Assert.IsFalse(owner.Update(1,Publish));
            Assert.IsTrue(owner.Update(1,Publish));
            Assert.IsTrue(owner.Update(1,Publish));
            Assert.IsTrue(owner.Update(2,Publish));
            owner.Begin(true,true,"2"); // successor last hosted a private ride
            Assert.IsTrue(owner.Active);
            Assert.IsTrue(owner.Update(2,Publish));
            owner.Begin(true,false,null);
            Assert.IsFalse(owner.Active);
            owner.Update(1,Publish);
            owner.Begin(false,true,"2");
            Assert.IsFalse(owner.Active);
            owner.Update(1,Publish);
            CollectionAssert.AreEqual(new[]{"1","1","2","2"},sent);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PublicSelectionWaitsForTheChosenRoomAndReadsMetadataOnlyOnce(bool tokyo)
        {
            var check=new SteamInviteCheck();
            int reads=0;
            (bool?,int,int) Read(ulong id)
            {
                reads++;
                Assert.AreEqual(41UL,id);
                return (tokyo,16,15);
            }
            check.Begin(41,1);
            check.Observe(42,42,true);
            check.Observe(41,77,true);
            Assert.IsFalse(check.ResolveListing(2,tokyo,Read,out _));
            Assert.IsTrue(check.Pending);
            Assert.AreEqual(0,reads);
            check.Observe(41,41,true);
            Assert.IsTrue(check.ResolveListing(3,tokyo,Read,out var reason));
            Assert.IsNull(reason);
            Assert.IsFalse(check.ResolveListing(4,tokyo,Read,out _));
            Assert.AreEqual(1,reads);
        }

        [TestCase("other","build","tokyo-1980",16,1,"incompatible")]
        [TestCase("next-station-japan","old","tokyo-1980",16,1,"incompatible")]
        [TestCase("next-station-japan","build","shiosai",16,1,"incompatible")]
        [TestCase("next-station-japan","build",null,16,1,"incompatible")]
        [TestCase("next-station-japan","build","tokyo-1980",2,1,"incompatible")]
        [TestCase("next-station-japan","build","tokyo-1980",16,0,"unavailable")]
        [TestCase("next-station-japan","build","tokyo-1980",16,16,"roomFull")]
        public void PublicLookupRejectsAChangedListingBeforeAdmission(
            string tag,string version,string mode,int limit,int count,string failure)
        {
            var check=new SteamInviteCheck();
            Assert.IsNull(SteamInviteCheck.ListingProblem(true,(true,16,1)));
            check.Begin(41,1);
            check.Observe(41,41,true);
            bool? world=SteamLobbyPolicy.InviteMode(tag,version,"build",mode);
            Assert.IsTrue(check.ResolveListing(2,true,_=>(world,limit,count),out var reason));
            Assert.AreEqual(failure,reason);
            Assert.IsFalse(check.Pending);
        }

        [Test]
        public void BlockingTheInviterAfterRefusalStopsARetryEvenWhenTheyAreNotTheHost()
        {
            var retry=new RideRetry();
            retry.Offer(41,true,false,10,73);
            Assert.IsTrue(retry.TryRestoreInvitation(11,user=>user==88,out ulong inviter));
            Assert.AreEqual(73UL,inviter);
            // A second full response must retain the original sender.
            retry.Offer(41,true,false,12,inviter);
            Assert.IsFalse(retry.TryRestoreInvitation(13,user=>user==73,out var refused));
            Assert.AreEqual(0UL,refused);
            Assert.AreEqual(0UL,retry.Target);
            Assert.IsFalse(retry.Available(13));
            Assert.IsFalse(retry.TryRestoreInvitation(14,_=>false,out _),"Unblocking cannot revive an old offer.");
        }

        [Test]
        public void CancelledExpiredAndReplacedOffersCannotSupplyAnOldSender()
        {
            var retry=new RideRetry();
            bool Unexpected(ulong user)=>throw new AssertionException("Unexpected sender lookup");
            retry.Offer(41,true,false,1,73);
            Assert.IsFalse(retry.TryRestoreInvitation(91,Unexpected,out _));
            retry.Offer(41,true,false,92,73);
            retry.Clear();
            Assert.IsFalse(retry.TryRestoreInvitation(93,Unexpected,out _));
            retry.Offer(41,true,false,94,73);
            retry.Offer(42,true,false,95); // Launch invitation without an identified friend.
            Assert.IsTrue(retry.TryRestoreInvitation(96,Unexpected,out var sender));
            Assert.AreEqual(0UL,sender);
            retry.Offer(43,false,false,97);
            Assert.IsFalse(retry.TryRestoreInvitation(98,Unexpected,out _));
            Assert.IsTrue(retry.Available(98));
            retry.Offer(0,false,true,99);
            Assert.IsFalse(retry.TryRestoreInvitation(100,Unexpected,out _));
            Assert.IsTrue(retry.Available(100));
        }

        [Test]
        public void AFullPublicRoomRetryNeedsASeparateSuccessfulRefresh()
        {
            var check=new SteamInviteCheck();
            var retry=new RideRetry();
            check.Begin(41,0);
            check.Observe(41,41,true);
            Assert.IsTrue(check.ResolveListing(1,false,_=>(false,16,16),out var reason));
            Assert.AreEqual("roomFull",reason);
            retry.Offer(41,false,false,1);
            Assert.IsTrue(retry.Available(3));
            Assert.IsFalse(retry.Invited);
            check.Begin(retry.Target,3);
            Assert.IsFalse(check.ResolveListing(4,false,_=>(false,16,15),out _));
            check.Observe(41,41,true);
            Assert.IsTrue(check.ResolveListing(5,false,_=>(false,16,15),out reason));
            Assert.IsNull(reason);
        }

        [Test]
        public void CancelledClosedAndExpiredPublicLookupsNeverUseCachedCompatibility()
        {
            var check=new SteamInviteCheck();
            (bool?,int,int) Cached(ulong id)=>throw new AssertionException("Read stale room data");
            check.Begin(41,0);
            check.Clear();
            check.Observe(41,41,true);
            Assert.IsFalse(check.ResolveListing(1,true,Cached,out _));
            check.Begin(42,2);
            check.Observe(41,41,true);
            Assert.IsFalse(check.ResolveListing(3,true,Cached,out _));
            check.Observe(42,0,false);
            Assert.IsTrue(check.ResolveListing(4,true,Cached,out var reason));
            Assert.AreEqual("rideClosed",reason);
            check.Begin(42,5);
            check.Observe(42,42,true);
            Assert.IsTrue(check.ResolveListing(15,true,Cached,out reason));
            Assert.AreEqual("timeout",reason);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void InviteAndBrowseRequireSameGameBuildModeAndCapacity(bool tokyo)
        {
            string game=SteamLobbyPolicy.Tag;
            string mode=SteamLobbyPolicy.Mode(tokyo);
            string build=SteamLobbyPolicy.Build("0.4.0",RailClock.Protocol);
            bool Compatible(string tag,string version,string route,int limit=16,int count=1)=>
                SteamLobbyPolicy.Compatible(tag,version,build,route,limit,count,out bool result) && result==tokyo;
            Assert.That(Compatible(game,build,mode));
            Assert.That(Compatible(game,build,mode,count:16));
            Assert.That(Compatible(game,build,mode,count:17),Is.False);
            Assert.That(Compatible(game,build,mode,count:0),Is.False);
            Assert.That(Compatible(game,build,mode,limit:0),Is.False);
            Assert.That(Compatible(game,build,mode,limit:32),Is.False);
            Assert.That(Compatible("another-480-game",build,mode),Is.False);
            Assert.That(Compatible(game,SteamLobbyPolicy.Build("0.3.0",RailClock.Protocol),mode),Is.False);
            Assert.That(Compatible(game,SteamLobbyPolicy.Build("0.4.0",0),mode),Is.False);
            Assert.That(Compatible(game,build,"other"),Is.False);
            Assert.That(Compatible(game,build,null),Is.False);
        }

        [Test]
        public void ProductionIdentityRequiresExactDecimalFileAndRunningApp()
        {
            const uint app=1234567;
            bool Accept(string value,uint active=app)=>
                SteamLobbyPolicy.ReleaseAppMatches(value==null?null:Encoding.UTF8.GetBytes(value),active);
            Assert.That(Accept("1234567"));
            foreach(string value in new[]{null,"","0","480","1234568","1234567\n","+1234567","01234567",
                "1234567 ","1234567\0","\uFEFF1234567","４８０","42949672960"})
                Assert.That(Accept(value),Is.False,value);
            Assert.That(Accept("480",480),Is.False);
            Assert.That(Accept("0",0),Is.False);
            Assert.That(Accept("1234567",1234568),Is.False);
        }

        [TestCase(Stage.Creating)]
        [TestCase(Stage.CheckingListing)]
        [TestCase(Stage.Joining)]
        [TestCase(Stage.Browsing)]
        public void CancelAndRetryNeverAdoptAnEarlierCompletion(Stage stage)
        {
            var flow=new SteamLobbyFlow();
            int abandoned=flow.Enter(stage,0);
            Assert.That(flow.Pending);
            Assert.That(flow.Current(stage,abandoned));
            Assert.That(flow.Due(14),Is.False);
            Assert.That(flow.Due(29));
            flow.Enter(Stage.Idle,30);
            Assert.That(flow.Pending,Is.False);
            Assert.That(flow.Due(120),Is.False);
            int fresh=flow.Enter(stage,31);
            Assert.That(flow.Current(stage,abandoned),Is.False);
            Assert.That(flow.Current(stage,fresh));
            Assert.That(flow.Current(Stage.Idle,fresh),Is.False);
        }

        [TestCase(Stage.Creating,16)]
        [TestCase(Stage.Joining,16)]
        [TestCase(Stage.Browsing,22)]
        public void QueuedSteamResultMustBeatTheDeadlineEvenBeforeTheNextTimeoutTick(Stage stage,int budget)
        {
            var flow=new SteamLobbyFlow();
            int call=flow.Enter(stage,4);
            double deadline=4+budget;
            Assert.IsTrue(flow.CanComplete(stage,call,deadline-.001));
            Assert.IsTrue(flow.Current(stage,call),"The callback runs before timeout cleanup.");
            Assert.IsFalse(flow.CanComplete(stage,call,deadline));
            Assert.IsFalse(flow.CanComplete(stage,call,deadline+60));
            Assert.IsTrue(flow.Due(deadline),"Keep the normal timeout notification pending.");
            flow.Enter(Stage.Idle,deadline);
            int retry=flow.Enter(stage,deadline+1);
            Assert.IsFalse(flow.CanComplete(stage,call,deadline+2));
            Assert.IsTrue(flow.CanComplete(stage,retry,deadline+2));
        }

        [Test]
        public void ExpiredJoinStillReleasesItsMembershipOnceWithoutStartingAnotherDial()
        {
            var flow=new SteamLobbyFlow();
            int call=flow.Enter(Stage.Joining,0);
            // Steam reports a successful entry after resume, while the
            // pending lobby ID still matches. Joined defers the leave.
            Assert.IsFalse(flow.CanComplete(Stage.Joining,call,24));
            Assert.IsFalse(flow.ShouldLeaveLateJoin(42,0,42));
            Assert.IsTrue(flow.Due(24));
            flow.Enter(Stage.Idle,24);
            Assert.AreEqual(42UL,flow.ReleaseLateJoin(0));
            Assert.AreEqual(0UL,flow.ReleaseLateJoin(0));
        }

        [Test]
        public void OwnerMigrationHasTwoDelayedAttemptsAndResetsOnlyAfterWelcome()
        {
            var flow=new SteamLobbyFlow();
            flow.Enter(Stage.Online,0);
            Assert.That(flow.Recover(10));
            Assert.That(flow.Due(11.99),Is.False);
            Assert.That(flow.Due(12));
            Assert.That(flow.Recover(12));
            Assert.That(flow.Retries,Is.EqualTo(1));
            flow.Enter(Stage.Connecting,12);
            Assert.That(flow.Recover(13));
            Assert.That(flow.Due(17.99),Is.False);
            Assert.That(flow.Due(18));
            flow.Enter(Stage.Connecting,18);
            Assert.That(flow.Due(46));
            Assert.That(flow.Recover(46),Is.False);
            flow.Enter(Stage.Online,47);
            Assert.That(flow.Retries,Is.Zero);
            Assert.That(flow.Recover(49));
            flow.Enter(Stage.Idle,50);
            Assert.That(flow.Recover(51),Is.False);
        }

        [Test]
        public void RejectCorruptTimetableAndEnvironmentValues()
        {
            Assert.That(SteamLobbyPolicy.ValidClock(20,-19,0,3,2));
            foreach(double invalid in new[]{double.NaN,double.PositiveInfinity,double.NegativeInfinity,double.MaxValue})
            {
                Assert.That(SteamLobbyPolicy.ValidClock(invalid,0,0,0,0),Is.False);
                Assert.That(SteamLobbyPolicy.ValidClock(0,invalid,0,0,0),Is.False);
            }
            Assert.That(SteamLobbyPolicy.ValidClock(-1,0,0,0,0),Is.False);
            Assert.That(SteamLobbyPolicy.ValidClock(0,0,4,0,0),Is.False);
            Assert.That(SteamLobbyPolicy.ValidClock(0,0,0,4,0),Is.False);
            Assert.That(SteamLobbyPolicy.ValidClock(0,0,0,0,4),Is.False);
        }

        [Test]
        public void TransportLogsKeepDiagnosticsButRemoveAccountNumbers()
        {
            Assert.That(SteamLobbyPolicy.Redact("client 76561198000000001 timed out at 12s"),
                Is.EqualTo("client [Steam] timed out at 12s"));
            Assert.That(SteamLobbyPolicy.Redact("16/16"),Is.EqualTo("16/16"));
        }
    }
}
