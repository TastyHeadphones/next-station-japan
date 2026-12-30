using NUnit.Framework;
using UnityEngine;
using static Shiosai.CompanionState;

namespace Shiosai.Tests
{
    public sealed class CompanionLinkTests
    {
        static CompanionNotice Note(CompanionState state,uint serial=5,int peer=0,ulong user=102)=>
            new() {state=state,token=serial,peer=peer,user=user};

        [TestCase(false)]
        [TestCase(true)]
        public void WithdrawalCannotRetargetHeldAcceptEvenAfterRepainting(bool samePassenger)
        {
            var link=new CompanionLink();
            var card=new CompanionInput<object>();
            var first=new object();
            var next=samePassenger?first:new object();
            Assert.IsTrue(link.Apply(Note(Received)));
            Assert.IsFalse(card.Observe(first,link,0,10,true,false));
            Assert.IsTrue(card.Observe(first,link,0,11,true,true));
            Assert.IsTrue(link.Apply(Note(None)));
            Assert.IsTrue(link.Apply(samePassenger?Note(Received,6):Note(Received,6,1,103)));
            Assert.IsFalse(card.Observe(next,link,0,12,true,true));
            Assert.IsFalse(card.Observe(next,link,0,13,true,true));
            if(card.Observe(next,link,0,14,false,false))link.Accept();
            Assert.IsFalse(link.Accepting,"Mouse-up belonged to the withdrawn invitation.");
            Assert.IsFalse(card.Observe(next,link,0,14,true,false));
            Assert.IsTrue(card.Observe(next,link,0,15,false,false));
            Assert.IsTrue(link.Accept());
            Assert.IsFalse(card.Observe(next,link,0,15,false,false),"Resume replaced Accept.");
        }

        [Test]
        public void ControllerInviteCannotBecomeAcceptAtTheSamePosition()
        {
            var link=new CompanionLink();
            var passenger=new object();
            var card=new CompanionInput<object>();
            var pad=new MenuPadCursor();
            Rect view=new(0,0,1330,820);
            Rect button=new(view.center.x-298,view.center.y-302+448,596,57);
            pad.Enter(Page.Together,view,true);
            for(int i=0;i<40 && !button.Contains(pad.Position);i++)
                pad.Tick(view,1f/60,Vector2.down,default,0,false,false);
            Assert.IsTrue(button.Contains(pad.Position));
            card.Observe(passenger,link,0,20,true,false);
            void Press()=>pad.Tick(view,1f/60,default,default,0,true,false);
            Press();
            Assert.IsTrue(link.Apply(Note(Received)));
            bool armed=card.Observe(passenger,link,0,21,false,false);
            Assert.IsFalse(armed,"Layout cannot confirm an unseen offer.");
            if(!armed)pad.ClearActions();
            Assert.IsFalse(card.Observe(passenger,link,0,21,true,false));
            Assert.IsFalse(pad.Select(button));
            Assert.IsFalse(link.Accepting);
            Press();
            Assert.IsTrue(card.Observe(passenger,link,0,22,false,false) && pad.Select(button) && link.Accept());
        }

        [Test]
        public void ReorderingAndReadmissionRequireFreshSelection()
        {
            var link=new CompanionLink();
            var row=new CompanionInput<object>();
            object first=(id:7,user:103UL),returning=(id:7,user:103UL),other=new object();
            Assert.AreEqual(first,returning);
            Assert.AreNotSame(first,returning);
            row.Observe(first,link,0,30,true,false);
            Assert.IsTrue(row.Observe(first,link,0,31,true,true));
            Assert.IsFalse(row.Observe(other,link,0,32,true,true));
            Assert.IsFalse(row.Observe(first,link,0,33,true,true));
            Assert.IsFalse(row.Observe(first,link,0,34,false,false));
            row.Observe(first,link,0,34,true,false);
            Assert.IsFalse(row.Observe(returning,link,0,35,false,false));
            Assert.IsFalse(row.Observe(first,link,1,35,false,false));
            row.Forget(first);
            Assert.IsFalse(row.Observe(first,link,0,35,false,false));
            row.Observe(returning,link,0,35,true,false);
            Assert.IsTrue(row.Observe(returning,link,0,36,false,false));
            Assert.IsFalse(row.Observe(returning,link,0,37,false,false),"Row no longer visible last frame.");
        }

        [Test]
        public void ConsentLossDisarmsThePairedCardAndUnderlyingChooser()
        {
            var link=new CompanionLink();
            var card=new CompanionInput<object>();
            var partner=new object();
            Assert.IsTrue(link.Apply(Note(Received)) && link.Accept() && link.Apply(Note(Paired)));
            card.Observe(partner,link,0,40,true,false);
            Assert.IsTrue(card.Observe(partner,link,0,41,true,true));
            card.Forget(partner);
            Assert.IsFalse(card.Observe(partner,link,0,42,false,true));
            link.Clear();
            Assert.IsFalse(card.Observe(null,link,0,42,true,true));
            Assert.IsFalse(card.Observe(null,link,0,43,false,false));
            card.Observe(null,link,0,43,true,false);
            Assert.IsTrue(card.Observe(null,link,0,44,false,false));
        }

        [Test]
        public void AReplyCannotGrantConsentForTheRecipient()
        {
            var link=new CompanionLink();
            Assert.That(link.Apply(Note(Paired)),Is.False);
            Assert.That(link.Apply(Note(Received,0)),Is.False);
            Assert.That(link.Apply(Note(Received)),Is.True);
            Assert.That(link.Apply(Note(Paired)),Is.False);
            Assert.That(link.State,Is.EqualTo(Received));
            Assert.That(link.Accept());
            Assert.That(link.Accept(),Is.False);
            Assert.That(link.Apply(Note(Paired)));
            Assert.That(link.State,Is.EqualTo(Paired));
            Assert.That(link.Accepting,Is.False);
            Assert.That(link.Apply(Note(None)));
            Assert.That(link.Peer,Is.EqualTo(-1));
            Assert.That(link.User,Is.Zero);
            Assert.That(link.Token,Is.Zero);
        }

        [Test]
        public void ARecycledSlotOrAnOldInvitationCannotConfirmOrEndANewOne()
        {
            var link=new CompanionLink();
            Assert.That(link.Invite(0,0),Is.False);
            Assert.That(link.Invite(0,102));
            Assert.That(link.Invite(2,108),Is.False);
            Assert.That(link.Apply(Note(Paired)),Is.False);
            Assert.That(link.Apply(Note(Sent,5,0,103)),Is.False);
            Assert.That(link.Apply(Note(Sent)));
            Assert.That(link.Apply(Note(Paired,4)),Is.False);
            Assert.That(link.Apply(Note(Paired,5,3)),Is.False);
            Assert.That(link.Apply(Note(Paired)));
            Assert.That(link.Apply(Note(Received,9,2,108)),Is.False);
            Assert.That(link.Apply(Note(None,5,0,103)),Is.False);
            Assert.That(link.Apply(Note(None,4)),Is.False);
            Assert.That(link.State,Is.EqualTo(Paired));
            link.Clear();
            Assert.That(link.Apply(Note(Paired)),Is.False);
        }

        [Test]
        public void CrossedInvitationsRequireADecisionEvenAfterFailureOfOutgoingOne()
        {
            var link=new CompanionLink();
            Assert.That(link.Invite(0,102));
            Assert.That(link.Apply(Note(Received)));
            Assert.That(link.Apply(Note(Unavailable,0)),Is.False);
            Assert.That(link.Apply(Note(Sent,6)),Is.False);
            Assert.That(link.Apply(Note(Paired)),Is.False);
            Assert.That(link.State,Is.EqualTo(Received));
            link.Clear();
            Assert.That(link.Invite(0,102));
            Assert.That(link.Apply(Note(Unavailable,0)));
            Assert.That(link.State,Is.EqualTo(None));
        }

        [TestCase(0,0,1,0,0,1,0)]
        [TestCase(1,0,0,0,90,1,0)]
        [TestCase(0,0,5,90,-90,5,0)]
        [TestCase(0,0,-3,0,180,3,0)]
        [TestCase(0,5.28f,0,30,0,5,1)]
        [TestCase(-4,-3,0,270,0,5,-1)]
        [TestCase(3,0,4,360,36.87f,5,0)]
        public void CameraRelativeMarker(float x,float y,float z,float yaw,float expected,int metres,int level)
        {
            var bearing=new CompanionBearing(new(x,y,z),yaw);
            Assert.That(bearing.Degrees,Is.EqualTo(expected).Within(.01));
            Assert.That(bearing.Level,Is.EqualTo(level));
            Assert.That(bearing.Metres,Is.EqualTo(metres));
        }

        [TestCase(960,540)]
        [TestCase(1280,720)]
        [TestCase(1920,1080)]
        public void ShaftPointsAtTheRiderAndBothWingsStayBehindTheTip(int width,int height)
        {
            float scale=Mathf.Min(width/1330f,height/820f);
            var centre=new Vector2(width/scale-349+25,132+52);
            for(int degrees=-180;degrees<=180;degrees++)
            {
                var local=Quaternion.AngleAxis(degrees,Vector3.up)*Vector3.forward;
                var world=Quaternion.AngleAxis(147,Vector3.up)*local;
                var bearing=new CompanionBearing(world,147);
                bearing.Arrow(centre,out var tail,out var tip,out var left,out var right);
                var axis=(tip-tail).normalized;
                Assert.That(Vector2.Dot(axis,new Vector2(local.x,-local.z)),Is.GreaterThan(.99999f));
                Assert.That((tip-tail).magnitude*scale,Is.GreaterThan(15));
                Assert.That(Vector2.Distance((tip+tail)*.5f,centre),Is.LessThan(.001f));
                Assert.That(Vector2.Dot(tip-left,axis),Is.EqualTo(9).Within(.001f));
                Assert.That(Vector2.Dot(tip-right,axis),Is.EqualTo(9).Within(.001f));
                Assert.That(Vector2.Distance(left,right)*scale,Is.GreaterThan(9));
                Assert.That(Vector2.Dot(left-right,axis),Is.EqualTo(0).Within(.001f));
            }
        }

        [Test]
        public void TrackFiveWindowShowsTheRightwardBearingAndNameBelowTheShortBoard()
        {
            // Host at the first door, looking down the aisle. P02 is still
            // outside at the adjacent door in the one-aboard capture.
            var b=new CompanionBearing(new Vector3(2.77f-.28f,0,72.33f-67.67f),0);
            b.Arrow(Vector2.zero,out var tail,out var tip,out _,out _);
            Assert.That(b.Degrees,Is.EqualTo(28.12f).Within(.1f));
            Assert.That(tip.x,Is.GreaterThan(tail.x));
            Assert.That(tip.y,Is.LessThan(tail.y));
            const float scale=720f/820;
            float panelX=1280/scale-349;
            float centre=950/scale,top=301/scale;
            Assert.That(CompanionBearing.ClearsPanel(centre,top,panelX,250),Is.True);
            Assert.That(CompanionBearing.ClearsPanel(centre,top,panelX,329),Is.False);
            Assert.That(CompanionBearing.ClearsPanel(centre,top,panelX,427),Is.False);
            Assert.That(CompanionBearing.ClearsPanel(panelX-110,top,panelX,427),Is.True);
            Assert.That(CompanionBearing.ClearsPanel(centre,292,panelX,250),Is.False);
            Assert.That(CompanionBearing.ClearsPanel(centre,293,panelX,250),Is.True);
        }

        [Test]
        public void CompanionPanelHasAllTenTranslations()
        {
            using var words=new Words("english");
            foreach(var table in words.Tables)
                foreach(string key in new[]{"companion","companionInfo","companionInvite","companionAsked","companionSent",
                    "companionOn","companionEnd","companionEmpty","companionChat","companionTogether","companionBusy",
                    "companionUp","companionDown","meetWarning","meetMove","meetChanged"})
                    Assert.That(string.IsNullOrWhiteSpace(table.GetEntry(key)?.LocalizedValue),Is.False,key);
        }
    }
}
