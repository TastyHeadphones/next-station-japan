using NUnit.Framework;
using UnityEngine;
using static Shiosai.CompanionState;

namespace Shiosai.Tests
{
    public sealed class CompanionLinkTests
    {
        static CompanionNotice Note(CompanionState state,uint serial=5,int peer=0,ulong user=102)=>
            new() {state=state,token=serial,peer=peer,user=user};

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

        [Test]
        public void CompanionPanelHasAllTenTranslations()
        {
            using var words=new Words("english");
            foreach(var table in words.Tables)
                foreach(string key in new[]{"companion","companionInfo","companionInvite","companionAsked","companionSent",
                    "companionOn","companionEnd","companionEmpty","companionChat","companionTogether","companionBusy",
                    "companionUp","companionDown","meetWarning","meetMove"})
                    Assert.That(string.IsNullOrWhiteSpace(table.GetEntry(key)?.LocalizedValue),Is.False,key);
        }
    }
}
