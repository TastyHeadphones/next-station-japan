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
