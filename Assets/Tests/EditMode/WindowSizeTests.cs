using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class WindowSizeTests
    {
        [TestCase(1280,800,1280,760,96)]
        [TestCase(5120,1440,5020,1380,120)]
        [TestCase(3840,2160,3800,2030,192)]
        [TestCase(900,1600,880,1510,110)]
        [TestCase(640,480,620,450,0)]
        public void OptionsFitTheUsableDesktopAndIncludeItsAspect(int w,int h,int aw,int ah,int dpi)
        {
            var sizes=WindowSizes.Choices(new(w,h),new(37,23,aw,ah),dpi,default);
            Assert.That(sizes,Is.Not.Empty);
            CollectionAssert.AllItemsAreUnique(sizes);
            bool native=false;
            int previous=0;
            foreach(var size in sizes)
            {
                Assert.That(size.x,Is.InRange(1,aw-1));
                Assert.That(size.y,Is.InRange(1,ah-1));
                Assert.That(size.x*size.y,Is.GreaterThanOrEqualTo(previous));
                previous=size.x*size.y;
                if(Mathf.Abs(size.x/(float)size.y-w/(float)h)<.01f)native=true;
                if(dpi==192)Assert.That(size.y,Is.LessThanOrEqualTo(ah-104));
            }
            Assert.That(native);
            Assert.That(WindowSizes.Selected(sizes,default),Is.InRange(0,sizes.Length-1));
        }

        [TestCase(1366,768)]
        [TestCase(1817,993)]
        [TestCase(2251,1209)]
        public void ExistingWindowSurvivesQualityChangesEvenWhenLargerThanWorkArea(int w,int h)
        {
            var size=new Vector2Int(w,h);
            var choices=WindowSizes.Choices(new(1920,1080),new(0,0,1920,1040),96,size);
            CollectionAssert.AllItemsAreUnique(choices);
            Assert.That(choices[WindowSizes.Selected(choices,size)],Is.EqualTo(size));
        }

        [Test]
        public void MissingWorkAreaFallsBackToDisplayAndKeepsAFamiliarDefault()
        {
            var choices=WindowSizes.Choices(new(1920,1080),default,0,default);
            CollectionAssert.Contains(choices,new Vector2Int(1280,720));
            Assert.That(choices[WindowSizes.Selected(choices,default)],Is.EqualTo(new Vector2Int(1600,900)));
        }

        static readonly DisplayChoice Original=new(new(1393,785),FullScreenMode.Windowed);
        static readonly DisplayChoice Borderless=new(new(1920,1080),FullScreenMode.FullScreenWindow);
        static readonly DisplayChoice Smaller=new(new(1280,720),FullScreenMode.Windowed);
        readonly List<DisplayChoice> requests=new();
        DisplayChoice actual;
        DisplayTrial trial;

        [SetUp]
        public void Prepare()
        {
            actual=Original;
            requests.Clear();
            trial=new DisplayTrial(()=>actual,requests.Add);
        }

        [Test]
        public void OnlyAnObservedStableWindowCanBeKept()
        {
            trial.Begin(Smaller,10);
            Assert.That(trial.Keep(10.2),Is.False);
            actual=Smaller;
            Assert.That(trial.Keep(10.3),Is.False);
            Assert.That(trial.Keep(10.6));
            trial.Cancel(11);
            trial.Tick(30);
            Assert.That(trial.Pending,Is.False);
            CollectionAssert.AreEqual(new[]{Smaller},requests);
        }

        [Test]
        public void DeadlineBeatsALateConfirmationEvenAfterAFrameStall()
        {
            trial.Begin(Borderless,100);
            actual=Borderless;
            trial.Tick(100.2);
            trial.Tick(114.99);
            Assert.That(trial.Ready);
            Assert.That(trial.Keep(115),Is.False);
            Assert.That(trial.Pending,Is.False);
            Assert.That(trial.Failed,Is.False);
            CollectionAssert.AreEqual(new[]{Borderless,Original},requests);
        }

        [Test]
        public void EarlyCancellationSupersedesQueuedChangeAndRetriesLostRestore()
        {
            actual=Borderless;
            trial.Begin(Smaller,5);
            trial.Cancel(5);
            trial.Cancel(5);
            Assert.That(trial.Restoring);
            actual=Smaller;
            trial.Tick(5.6);
            actual=Borderless;
            trial.Tick(6.2);
            Assert.That(trial.Restoring,Is.False);
            CollectionAssert.AreEqual(new[]{Smaller,Borderless,Borderless},requests);
        }

        [Test]
        public void WrongModeAtRequestedSizeIsRejected()
        {
            trial.Begin(Borderless,1);
            actual=new DisplayChoice(Borderless.Size,FullScreenMode.Windowed);
            trial.Tick(1.1);
            trial.Tick(4);
            Assert.That(trial.Failed);
            Assert.That(trial.Keep(4),Is.False);
            CollectionAssert.AreEqual(new[]{Borderless,Original},requests);
        }

        [Test]
        public void ExternalResizeBetweenUpdateAndClickCannotBeCommitted()
        {
            trial.Begin(Smaller,1);
            actual=Smaller;
            trial.Tick(1.1);
            trial.Tick(1.5);
            Assert.That(trial.Ready);
            actual=new DisplayChoice(new(1280,700),FullScreenMode.Windowed);
            Assert.That(trial.Keep(1.6),Is.False);
            Assert.That(trial.Failed);
            CollectionAssert.AreEqual(new[]{Smaller,Original},requests);
        }

        [Test]
        public void RejectedRequestAndTransientRestoreFailureAreRecoverable()
        {
            trial=new DisplayTrial(()=>actual,s=>{
                requests.Add(s);
                if(requests.Count<=2)throw new System.InvalidOperationException();
            });
            trial.Begin(Smaller,0);
            Assert.That(trial.Failed);
            Assert.That(trial.Pending,Is.False);
            actual=Smaller;
            trial.Tick(1);
            actual=Original;
            trial.Tick(2);
            CollectionAssert.AreEqual(new[]{Smaller,Original,Original},requests);
            Assert.That(trial.Restoring,Is.False);
        }

        [Test]
        public void PermanentRestoreFailureStopsRatherThanFightingTheDesktop()
        {
            trial.Begin(Borderless,0);
            actual=Borderless;
            trial.Cancel(.25);
            for(int i=1;i<=10;i++)trial.Tick(i);
            Assert.That(trial.Restoring,Is.False);
            Assert.That(trial.Failed);
            Assert.That(requests.Count,Is.EqualTo(5));
            Assert.That(trial.Keep(11),Is.False);
        }
    }
}
