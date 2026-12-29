using NUnit.Framework;
using static Shiosai.DepartureCue;

namespace Shiosai.Tests
{
    public sealed class SocialHudTests
    {
        [TestCase(1330f,820f)]
        [TestCase(1330f,997.5f)]
        [TestCase(1457.78f,820f)]
        [TestCase(1920f,820f)]
        public void CompactStripClearsActionsChatAndTheStationView(float width,float height)
        {
            var strip=SocialHud.Controls(width,height);
            Assert.That(strip.xMin,Is.EqualTo(26));
            Assert.That(strip.xMax,Is.LessThanOrEqualTo(538));
            Assert.That(strip.width,Is.GreaterThanOrEqualTo(402));
            Assert.That(strip.xMax+12,Is.LessThanOrEqualTo(width*.5f-225));
            Assert.That(strip.yMin,Is.EqualTo(height-72));
            Assert.That(strip.yMax,Is.EqualTo(height-26));
        }

        [TestCase(1330f,true)]
        [TestCase(1330f,false)]
        [TestCase(1920f,true)]
        [TestCase(1920f,false)]
        public void RecordingClearsTheStationBannerAndClock(float width,bool tokyo)
        {
            var badge=SocialHud.Recording(width,tokyo);
            Assert.That(badge.xMin,Is.GreaterThan(width*.5f+245));
            Assert.That(badge.xMax,Is.LessThan(width-(tokyo?237:276)));
            Assert.That(badge.width,Is.GreaterThanOrEqualTo(124));
        }

        [TestCase(Board)]
        [TestCase(JoinTrain)]
        [TestCase(WaitDoors)]
        [TestCase(Together)]
        [TestCase(OnboardWait)]
        public void StatusDoesNotRepeatTheDoorActionInEitherLayout(DepartureCue cue)
        {
            Assert.That(CompanionDeparture.DetailCue(cue,PlatformCue.Board,true),Is.EqualTo(None));
            Assert.That(CompanionDeparture.DetailCue(cue,PlatformCue.None,false),Is.EqualTo(None));
            Assert.That(CompanionDeparture.ShowCountdown(cue,false,false),Is.False);
        }

        [TestCase(ApproachDoor,PlatformCue.Approach,None)]
        [TestCase(ApproachDoor,PlatformCue.None,ApproachDoor)]
        [TestCase(GetOff,PlatformCue.None,None)]
        [TestCase(WaitHere,PlatformCue.Hold,WaitHere)]
        [TestCase(NextService,PlatformCue.Departing,NextService)]
        [TestCase(Regroup,PlatformCue.None,Regroup)]
        [TestCase(Change,PlatformCue.None,Change)]
        [TestCase(FinishApart,PlatformCue.None,FinishApart)]
        public void OnlyCollapseTheActionAlreadyPrintedOnTheTicket(DepartureCue cue,PlatformCue door,DepartureCue compact)
        {
            Assert.That(CompanionDeparture.DetailCue(cue,door,true),Is.EqualTo(compact));
            Assert.That(CompanionDeparture.DetailCue(cue,door,false),Is.EqualTo(cue));
        }

        [TestCase(ApproachDoor)]
        [TestCase(NextService)]
        public void KeepADifferentTrainCountdownEvenWithTheStationClock(DepartureCue cue)
        {
            Assert.That(CompanionDeparture.ShowCountdown(cue,false,false),Is.True);
            Assert.That(CompanionDeparture.ShowCountdown(cue,true,false),Is.False);
            Assert.That(CompanionDeparture.ShowCountdown(cue,true,true),Is.EqualTo(cue==NextService));
        }
    }
}
