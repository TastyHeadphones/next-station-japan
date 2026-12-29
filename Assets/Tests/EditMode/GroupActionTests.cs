using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class GroupActionTests
    {
        [Test]
        public void AllSignalsHaveUniqueTranslationsAndNoWireText()
        {
            using var words=new Words("english");
            foreach(var table in words.Tables)
            {
                var labels=new System.Collections.Generic.HashSet<string>();
                for(byte id=1;id<=QuickChat.Count;id++)
                {
                    var line=new ChatLine{signal=id};
                    Assert.That(QuickChat.Normalize(ref line));
                    string value=table.GetEntry(QuickChat.Key(id)).LocalizedValue;
                    Assert.That(value,Is.Not.Empty);
                    Assert.That(labels.Add(value));
                    line.text="unexpected";
                    Assert.That(QuickChat.Normalize(ref line),Is.False);
                }
            }
        }

        [Test]
        public void UnknownSignalsAndInvalidFreeTextAreDiscarded()
        {
            var m=new ChatLine{signal=255};
            Assert.That(QuickChat.Normalize(ref m),Is.False);
            foreach(var text in new[]{null,""," ","\u202e<>",new string('x',161)})
            {
                m=new ChatLine{text=text};
                Assert.That(QuickChat.Normalize(ref m),Is.False);
            }
            m.text="<東京>\n ";
            Assert.That(QuickChat.Normalize(ref m));
            Assert.That(m.text,Is.EqualTo("東京"));
        }

        [Test]
        public void DenialTargetsTheSameSeatInTheSameService()
        {
            var m=new Pose{seat=1,route=2,riding=true,feet=new Vector3(.988f,0,4),arrival=500};
            Assert.That(RideSession.SameClaim(m,m));
            Pose other=m;other.feet.x*=-1;
            Assert.That(RideSession.SameClaim(other,m),Is.False);
            other=m;other.feet.z+=1;
            Assert.That(RideSession.SameClaim(other,m),Is.False);
            other=m;other.arrival+=120;
            Assert.That(RideSession.SameClaim(other,m),Is.False);
            other=m;other.route=0;
            Assert.That(RideSession.SameClaim(other,m),Is.False);
            Assert.That(RideSession.SameClaim(other,other));
            var next=other;next.seat=3;
            Assert.That(RideSession.SameClaim(next,other),Is.False);
        }
    }
}
