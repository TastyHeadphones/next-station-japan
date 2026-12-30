using NUnit.Framework;

namespace Shiosai.Tests
{
    public sealed class SteamInvitePreviewTests
    {
        const string Flag="+connect_lobby";

        [Test]
        public void ColdLaunchAcceptsGameOptionsButOnlyOneDestination()
        {
            Assert.That(SteamLobbyPolicy.ProcessLobby(new[]{"game","-noaudio",Flag,"12","-windowed"}),Is.EqualTo(12UL));
            foreach(var args in new[]{new[]{"game",Flag},new[]{Flag,"-1"},new[]{Flag,"12",Flag,"13"},
                new[]{Flag,"12",Flag},new[]{Flag,"12 -nsj-host"},new[]{Flag,"18446744073709551616"}})
                Assert.That(SteamLobbyPolicy.ProcessLobby(args),Is.Zero);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PreviewAwaitsSpecificLobbyThenRequiresTheSameWorldOnAcceptance(bool tokyo)
        {
            var preview=new SteamInvitePreview();
            int reads=0;
            bool? Lookup(ulong id)
            {
                reads++;
                Assert.That(id,Is.EqualTo(17UL));
                return SteamLobbyPolicy.InviteMode(SteamLobbyPolicy.Tag,"build","build",SteamLobbyPolicy.Mode(tokyo));
            }
            Assert.That(preview.Begin(17,0,3));
            preview.Observe(4,4,true);
            preview.Observe(17,123,true);
            Assert.That(preview.Resolve(4,Lookup,out _,out _),Is.False);
            Assert.That(reads,Is.Zero);
            preview.Observe(17,17,true);
            Assert.That(preview.Resolve(5,Lookup,out var world,out var problem));
            Assert.That(problem,Is.Null);
            Assert.That(world,Is.EqualTo(tokyo));
            Assert.That(SteamInvitePreview.Matches(world,tokyo));
            Assert.That(SteamInvitePreview.Matches(world,!tokyo),Is.False);
            Assert.That(SteamInvitePreview.Matches(world,null),Is.False);
            Assert.That(SteamInvitePreview.Matches(null,null),Is.False);
            Assert.That(preview.Resolve(6,Lookup,out _,out _),Is.False);
            Assert.That(reads,Is.EqualTo(1));
        }

        [TestCase("","build","tokyo-1980")]
        [TestCase("other","build","shiosai")]
        [TestCase(SteamLobbyPolicy.Tag,"playtest-build","shiosai")]
        [TestCase(SteamLobbyPolicy.Tag,"build","other")]
        public void SuccessfulCallbackWithoutCompatibleMetadataCannotOfferARide(string game,string build,string mode)
        {
            var preview=new SteamInvitePreview();
            Assert.That(preview.Begin(11,0,0));
            preview.Observe(11,11,true);
            Assert.That(preview.Resolve(1,_=>SteamLobbyPolicy.InviteMode(game,build,"build",mode),
                out var world,out var problem));
            Assert.That(world,Is.Null);
            Assert.That(problem,Is.EqualTo("incompatible"));
        }

        [Test]
        public void FailureCancellationAndTimeoutNeverUseCachedData()
        {
            var preview=new SteamInvitePreview();
            bool? Lookup(ulong id){Assert.Fail("Unexpected cache read");return true;}
            Assert.That(preview.Begin(11,0,0));
            preview.Observe(11,0,false);
            Assert.That(preview.Resolve(.1,Lookup,out var world,out var problem));
            Assert.That(world,Is.Null);
            Assert.That(problem,Is.EqualTo("rideClosed"));
            Assert.That(preview.Begin(12,0,.2),Is.False);
            Assert.That(preview.Begin(12,0,2));
            preview.Clear();
            preview.Observe(12,12,true);
            Assert.That(preview.Resolve(3,Lookup,out _,out _),Is.False);
            Assert.That(preview.Begin(13,72,4));
            preview.Observe(13,13,true);
            Assert.That(preview.Resolve(14,Lookup,out world,out problem));
            Assert.That(world,Is.Null);
            Assert.That(problem,Is.EqualTo("timeout"));
            Assert.That(preview.Pending,Is.False);
            Assert.That(preview.Sender,Is.Zero);
        }

        [Test]
        public void BlockedOverlayCancelsTheMatchingAnonymousPreviewEvenAfterSteamReplied()
        {
            var preview=new SteamInvitePreview();
            Assert.IsTrue(preview.Begin(41,0,1));
            preview.Observe(41,41,true);
            preview.Ignore(41,73,4);
            Assert.IsFalse(preview.Pending);
            preview.Observe(41,41,true);
            Assert.IsFalse(preview.Resolve(4.1,_=>throw new AssertionException("Read a cancelled offer"),
                out _,out _));
            Assert.IsNull(preview.Notice(4.1));
            Assert.IsFalse(preview.Begin(41,0,4.2));
            Assert.IsTrue(preview.Begin(41,74,4.3),"Another known inviter can still offer that room.");
            preview.Ignore(41,73,4.4);
            Assert.AreEqual(74UL,preview.Sender);
            Assert.AreEqual(41UL,preview.Target);
        }

        [Test]
        public void BlockBeforeLaunchSuppressesOnlyTheImmediateEchoOfThatLobby()
        {
            var preview=new SteamInvitePreview();
            preview.Ignore(41,73,1);
            Assert.IsFalse(preview.Begin(41,0,1));
            Assert.IsFalse(preview.Begin(41,0,2.99));
            Assert.IsTrue(preview.Begin(41,0,3),"A senderless link cannot identify a friend forever.");
            preview.Clear();
            preview.Ignore(41,73,5);
            Assert.IsTrue(preview.Begin(42,0,5));
            preview.Ignore(41,73,5.1);
            Assert.AreEqual(42UL,preview.Target);
            preview.Observe(42,42,true);
            Assert.IsTrue(preview.Resolve(6,_=>false,out var world,out var problem));
            Assert.AreEqual(false,world);
            Assert.IsNull(problem);
        }

        [Test]
        public void ANewBlockInvalidatesAnIdentifiedPreviewBeforeTheNextClick()
        {
            var preview=new SteamInvitePreview();
            Assert.IsTrue(preview.Begin(41,73,0));
            preview.Ignore(41,73,1);
            preview.Observe(41,41,true);
            Assert.IsFalse(preview.Resolve(2,_=>true,out _,out _));
            Assert.Zero(preview.Target);
            Assert.Zero(preview.Sender);
            Assert.IsNull(preview.Notice(2));
        }

        [Test]
        public void OnlyAnonymousInvitationsForTheSameRoomCanGainALateOverlaySender()
        {
            var preview=new SteamInvitePreview();
            Assert.IsTrue(preview.Begin(41,0,0));
            ulong card=preview.Target,sender=preview.Sender;
            preview.Observe(41,41,true);
            Assert.IsTrue(preview.Resolve(1,_=>true,out var world,out var problem));
            Assert.AreEqual(true,world);
            Assert.IsNull(problem);
            Assert.IsFalse(SteamInvitePreview.SuppliesSender(card,sender,42,73));
            Assert.IsFalse(SteamInvitePreview.SuppliesSender(card,sender,41,0));
            Assert.IsTrue(SteamInvitePreview.SuppliesSender(card,sender,41,73));
            Assert.IsFalse(SteamInvitePreview.SuppliesSender(card,73,41,74),"First identified sender stays bound.");
            Assert.IsFalse(SteamInvitePreview.SuppliesSender(card,null,41,73),"Public admissions have no inviter.");
            Assert.IsFalse(SteamInvitePreview.SuppliesSender(0,0,0,73));
        }

        [Test]
        public void RefusalRetainsALateSenderWithoutExtendingTheRetry()
        {
            var retry=new RideRetry();
            retry.Offer(41,true,false,10);
            retry.Identify(42,73);
            retry.Identify(41,0);
            Assert.IsTrue(retry.TryRestoreInvitation(11,_=>true,out ulong sender));
            Assert.Zero(sender);
            retry.Identify(41,73);
            retry.Identify(41,74);
            Assert.IsTrue(retry.TryRestoreInvitation(99,_=>false,out sender));
            Assert.AreEqual(73UL,sender);
            Assert.IsFalse(retry.Available(100));
            retry.Offer(41,true,false,101);
            retry.Identify(41,73);
            Assert.IsFalse(retry.TryRestoreInvitation(102,user=>user==73,out _));
            Assert.IsFalse(retry.Available(102),"The offer cannot come back on unblock.");
            retry.Offer(41,false,false,103);
            retry.Identify(41,73);
            Assert.IsFalse(retry.Invited);
            Assert.IsTrue(retry.Available(104));
        }

        [Test]
        public void OverlayHasPriorityWithoutOverlappingReadsOrLosingSender()
        {
            var preview=new SteamInvitePreview();
            Assert.That(preview.Begin(11,0,0));
            Assert.That(preview.Begin(12,0,.1),Is.False);
            Assert.That(preview.Begin(13,75,.2));
            preview.Observe(11,11,true);
            Assert.That(preview.Resolve(.3,_=>true,out _,out _),Is.False);
            Assert.That(preview.Target,Is.EqualTo(13UL));
            Assert.That(preview.Sender,Is.EqualTo(75UL));
            Assert.That(preview.Begin(14,0,3),Is.False);
            preview.Clear();
            Assert.That(preview.Begin(15,0,4));
            Assert.That(preview.Begin(15,81,4.1),Is.False);
            Assert.That(preview.Target,Is.EqualTo(15UL));
            Assert.That(preview.Sender,Is.EqualTo(81UL));
        }
    }
}
