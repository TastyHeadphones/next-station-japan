using NUnit.Framework;
using Stage=Shiosai.SteamLobbyFlow.Stage;

namespace Shiosai.Tests
{
    public sealed class RideRecoveryTests
    {
        [Test]
        public void LastRetryWaitsOnlyForTheStaleOwnerAndKeepsTheOriginalDeadline()
        {
            var flow=new SteamLobbyFlow();
            flow.Enter(Stage.Online,0);
            Assert.That(flow.Recover(1));
            Assert.That(flow.AwaitReplacement(12,12,3),Is.False);
            flow.Enter(Stage.Connecting,3);
            Assert.That(flow.Recover(4));
            Assert.That(flow.AwaitReplacement(12,12,9));
            Assert.That(flow.WaitForOwner(9));
            Assert.That(flow.AwaitReplacement(12,13,9.25),Is.False);
            Assert.That(flow.AwaitReplacement(12,12,13.99));
            Assert.That(flow.AwaitReplacement(12,12,14),Is.False);
            Assert.That(flow.RecoveryExpired(21));
        }

        [Test]
        public void DelayedOwnerHasABoundedWindowWithinEachRetry()
        {
            var flow=new SteamLobbyFlow();
            flow.Enter(Stage.Online,0);
            Assert.That(flow.Recover(10));
            Assert.That(flow.WaitForOwner(11),Is.False);
            Assert.That(flow.WaitForOwner(12));
            Assert.That(flow.Due(12.1),Is.False);
            Assert.That(flow.WaitForOwner(23.93));
            Assert.That(flow.WaitForOwner(24),Is.False);
            flow.Enter(Stage.Connecting,24);
            Assert.That(flow.Recover(26));
            Assert.That(flow.Retries,Is.EqualTo(2));
            Assert.That(flow.WaitForOwner(31));
            flow.Enter(Stage.Idle,32);
            Assert.That(flow.WaitForOwner(88),Is.False);
        }

        [Test]
        public void ExclusionsSurviveMigrationButNeverCrossRooms()
        {
            var first=new RideExclusions();
            var successor=new RideExclusions();
            string token=RideExclusions.Fingerprint(10,42);
            Assert.That(first.Merge(token));
            Assert.That(successor.Merge(first.Snapshot()));
            Assert.That(successor.Merge(token));
            Assert.That(successor.Merge(""));
            Assert.That(successor.Snapshot(),Is.EqualTo(token));
            Assert.That(successor.Contains(10,42));
            Assert.That(successor.Contains(10,43),Is.False);
            Assert.That(successor.Contains(11,42),Is.False);
            successor.Clear();
            Assert.That(successor.Contains(10,42),Is.False);
        }

        [Test]
        public void InvalidRecoverySnapshotCannotPartiallyReplaceLocalRules()
        {
            var list=new RideExclusions();
            string old=RideExclusions.Fingerprint(80,1),next=RideExclusions.Fingerprint(80,2);
            Assert.That(list.Merge(old));
            foreach(var invalid in new[]{null,"short",next+new string('X',32),new string('0',32*129)})
            {
                Assert.That(list.Merge(invalid),Is.False);
                Assert.That(list.Snapshot(),Is.EqualTo(old));
            }
        }
    }
}
