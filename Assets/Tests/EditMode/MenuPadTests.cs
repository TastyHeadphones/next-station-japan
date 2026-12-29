using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class MenuPadTests
    {
        static readonly Rect Deck=new(0,0,1280,800);
        readonly MenuPadCursor pad=new();

        [SetUp]
        public void Reset()=>pad.Release();

        void Tick(Vector2 stick=default,Vector2 dpad=default,int scroll=0,bool click=false,bool native=false) =>
            pad.Tick(Deck,1f/60,stick,dpad,scroll,click,native);

        void MoveTo(Rect area)
        {
            // Reach the actual HUD hit boxes using only analog input.
            for(int i=0;i<180 && !area.Contains(pad.Position);i++)
            {
                // IMGUI measures from the top. A gamepad reports positive Y upward.
                var delta=area.center-pad.Position;
                Tick(stick:new Vector2(delta.x,-delta.y).normalized);
            }
            Tick();
            Assert.IsTrue(area.Contains(pad.Position));
        }

        [TestCase(0,0,1280,800)]
        [TestCase(0,40,1280,720)]
        [TestCase(247,0,1920,1080)]
        [TestCase(0,0,3840,2160)]
        public void FirstTitlePressHitsStartOnce(int x,int y,int w,int h)
        {
            Rect view=new(x,y,w,h);
            float s=Mathf.Min(w/1330f,h/820f);
            Rect start=new(x+w*.057f,y+h*.213f+219*s,338*s,61*s);
            pad.Enter(Page.Title,view,false);
            pad.Tick(view,.016f,Vector2.zero,Vector2.zero,0,true,false);
            Assert.IsTrue(pad.Active);
            Assert.IsTrue(pad.Select(start));
            Assert.IsFalse(pad.Select(start),"A second GUI pass cannot repeat the press.");
            Assert.IsFalse(pad.Select(view));
        }

        [Test]
        public void DPadTapsArePreciseAndUpMovesTowardTop()
        {
            pad.Enter(Page.Atlas,Deck,true);
            Tick(stick:new(.05f,.05f));
            Assert.AreEqual(Deck.center,pad.Position);
            Tick(dpad:Vector2.up);
            var first=pad.Position;
            Assert.That(Deck.center.y-first.y,Is.InRange(2.8f,3f));
            Tick(dpad:Vector2.up);
            Assert.AreEqual(first,pad.Position);
            Tick();
            Tick(dpad:Vector2.up);
            Assert.Less(pad.Position.y,first.y);
        }

        [Test]
        public void StickRampsStopsImmediatelyAndCannotEscape()
        {
            pad.Enter(Page.Options,Deck,true);
            Tick(stick:Vector2.right);
            float first=pad.Position.x;
            Tick(stick:Vector2.right);
            Assert.Greater(pad.Position.x-first,first-Deck.center.x);
            Vector2 last=pad.Position;
            Tick();
            Assert.AreEqual(last,pad.Position);
            for(int i=0;i<120;i++)Tick(stick:Vector2.right);
            Assert.That(pad.Position.x,Is.EqualTo(Deck.xMax-1));
            Assert.IsTrue(Deck.Contains(pad.Position));
        }

        [Test]
        public void NativeMotionTakesOverUntilStickReturnsToNeutral()
        {
            pad.Enter(Page.Together,Deck,true);
            Tick(stick:Vector2.up,click:true,native:true);
            Assert.IsFalse(pad.Active);
            Assert.IsFalse(pad.Select(Deck));
            Tick(stick:Vector2.up);
            Assert.IsFalse(pad.Active);
            Tick();
            Tick(click:true);
            Assert.IsTrue(pad.Active);
            Assert.IsFalse(pad.Select(Deck),"Reveal the pointer before making a lobby choice.");
            Tick(click:true);
            Assert.IsTrue(pad.Select(Deck));
        }

        [Test]
        public void WheelOnlyScrollsHoveredAtlasListAndDoesNotRepeatEachFrame()
        {
            pad.Enter(Page.Atlas,Deck,true);
            Tick(scroll:1);
            Assert.AreEqual(0,pad.Scroll(new Rect(0,0,20,20)));
            Assert.AreEqual(1,pad.Scroll(Deck));
            Assert.AreEqual(0,pad.Scroll(Deck));
            Tick(scroll:1);
            Assert.AreEqual(0,pad.Scroll(Deck));
            Tick(scroll:-1);
            Assert.AreEqual(-1,pad.Scroll(Deck));
            Tick(scroll:1,click:true);
            Assert.AreEqual(0,pad.Scroll(Deck));
            Assert.IsTrue(pad.Select(Deck));
            pad.Enter(Page.Journal,Deck,true);
            Tick(scroll:1);
            Assert.AreEqual(0,pad.Scroll(Deck));
        }

        [TestCase(1280,800)]
        [TestCase(1280,720)]
        [TestCase(1920,1080)]
        [TestCase(3440,1440)]
        public void OptionsCursorSelectsRideHudOnceWithoutChangingSound(int w,int h)
        {
            Rect view=new(0,0,w,h);
            float s=Mathf.Min(w/1330f,h/820f);
            Rect Row(int i)=>new(view.center.x-246*s,view.center.y+(56*i-252)*s,492*s,50*s);
            pad.Enter(Page.Options,view,true);
            Assert.IsFalse(pad.Select(Row(4)),"Opening Settings must not change the HUD.");
            pad.Tick(view,.016f,Vector2.zero,Vector2.zero,0,true,false);
            Assert.IsFalse(Row(3).Contains(pad.Position),"Season");
            Assert.IsFalse(Row(5).Contains(pad.Position),"Sound");
            Assert.IsTrue(pad.Select(Row(4)));
            Assert.IsFalse(pad.Select(Row(4)),"Ignore a second GUI pass.");
        }

        [Test]
        public void OptionsCanReachGraphicsArrowApplyAndCancelAtDeckSize()
        {
            float s=Mathf.Min(Deck.width/1330,Deck.height/820);
            var button=new Rect(Deck.center.x-246*s,Deck.center.y+196*s,492*s,54*s);
            pad.Enter(Page.Options,Deck,true);
            MoveTo(button);
            Tick(click:true);
            Assert.IsTrue(pad.Select(button));
            pad.Enter(Page.Graphics,Deck,false);
            Assert.IsTrue(pad.Active);
            Assert.IsFalse(pad.Select(Deck));
            float x=Deck.width*.038f+32*s,y=Deck.center.y-375*s;
            var increase=new Rect(x+463*s,y+197*s,49*s,49*s);
            var apply=new Rect(x+321*s,y+676*s,191*s,51*s);
            var cancel=new Rect(x,y+676*s,145*s,51*s);
            foreach(var target in new[]{increase,apply,cancel})
            {
                MoveTo(target);
                Tick(click:true);
                Assert.IsTrue(pad.Select(target));
                Assert.IsFalse(pad.Select(target));
            }
            pad.Enter(Page.Options,Deck,false);
            Assert.IsTrue(pad.Active);
            Assert.IsFalse(pad.Select(Deck));
        }

        [Test]
        public void BackWinsOverSouthOnNestedPanels()
        {
            foreach(var page in new[]{Page.Graphics,Page.Together})
            {
                pad.Enter(page,Deck,true);
                pad.Tick(Deck,.016f,Vector2.zero,Vector2.zero,0,true,false,cancel:true);
                Assert.IsFalse(pad.Select(Deck));
            }
        }

        [Test]
        public void RightShoulderOpeningSignalsDoesNotSendOrScroll()
        {
            pad.Enter(Page.Signals,Deck,true);
            Tick(scroll:1);
            Assert.IsFalse(pad.Select(Deck));
            Assert.AreEqual(0,pad.Scroll(Deck));
            float s=Deck.width/1330;
            var hello=new Rect(Deck.center.x-328*s,Deck.center.y-126*s,322*s,61*s);
            MoveTo(hello);
            Tick(click:true);
            Assert.IsTrue(pad.Select(hello));
        }

        [Test]
        public void ResizeAndPageChangeDiscardQueuedActions()
        {
            pad.Enter(Page.Graphics,Deck,true);
            var resized=new Rect(140,36,900,540);
            pad.Tick(resized,.016f,Vector2.zero,Vector2.zero,0,true,false);
            Assert.IsTrue(resized.Contains(pad.Position));
            Assert.IsFalse(pad.Select(resized));
            pad.Tick(resized,.016f,Vector2.zero,Vector2.zero,0,true,false);
            pad.Enter(Page.Options,resized,true);
            Assert.IsFalse(pad.Select(resized));
        }

        [TestCase(Page.Ride)]
        [TestCase(Page.Chat)]
        public void GameplayAndChatDoNotAcceptCursorInput(Page page)
        {
            pad.Enter(Page.Options,Deck,true);
            Tick(click:true);
            pad.Enter(page,Deck,true);
            Tick(stick:Vector2.right,scroll:1,click:true);
            Assert.IsFalse(pad.Active);
            Assert.IsFalse(pad.Select(Deck));
            Assert.AreEqual(0,pad.Scroll(Deck));
        }
    }
}
