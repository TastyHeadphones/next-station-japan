using System.Text;
using NUnit.Framework;
using Stage=Shiosai.SteamLobbyFlow.Stage;

namespace Shiosai.Tests
{
    public sealed class SteamLobbyTests
    {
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
