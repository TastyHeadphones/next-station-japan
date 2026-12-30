using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class GroupActionTests
    {
        [Test]
        public void PendingRosterPressCannotUnblockThePassengerWhoMovesUp()
        {
            var row=new RideRosterRow<object>();
            var leaving=new object();
            var next=new object();
            var unblocked=(false,false,false,false);
            var blocked=(false,true,false,false);
            Assert.IsFalse(row.Observe(leaving,unblocked,null,10,true,false,out _));
            Assert.IsTrue(row.Observe(leaving,unblocked,null,11,false,false,out _));
            row.Forget(leaving);
            // A controller selection may be dispatched during Layout, or
            // during Repaint if the new row appeared between GUI passes.
            Assert.IsFalse(row.Observe(next,blocked,null,11,false,false,out _));
            Assert.IsFalse(row.Observe(next,blocked,null,11,true,false,out _));
            Assert.IsTrue(row.Observe(next,blocked,null,12,false,false,out _));
        }

        [Test]
        public void HeldClickRemainsCancelledThroughRepaintsAndReusedIds()
        {
            var row=new RideRosterRow<object>();
            // Even a rejoin with both the same account and socket ID creates
            // another admission. Reference identity distinguishes the two.
            object original=(id:5,user:60UL),returning=(id:5,user:60UL);
            Assert.AreEqual(original,returning);
            Assert.AreNotSame(original,returning);
            row.Observe(original,default,null,20,true,false,out _);
            Assert.IsTrue(row.Observe(original,default,null,21,true,true,out _));
            Assert.IsFalse(row.Observe(returning,default,null,22,true,true,out _));
            Assert.IsFalse(row.Observe(returning,default,null,23,true,true,out _));
            Assert.IsFalse(row.Observe(original,default,null,24,true,true,out _));
            Assert.IsFalse(row.Observe(original,default,null,25,false,true,out _));
            row.Observe(returning,default,null,25,true,false,out _);
            Assert.IsTrue(row.Observe(returning,default,null,26,true,true,out _));
            Assert.IsTrue(row.Observe(returning,default,null,27,false,true,out _));
        }

        [Test]
        public void ChangedPermissionsOrHiddenRowsRequireANewVisibleChoice()
        {
            var row=new RideRosterRow<object>();
            var person=new object();
            row.Observe(person,default,null,40,true,false,out _);
            row.Forget(new object());
            Assert.IsTrue(row.Observe(person,default,null,41,false,false,out _));
            foreach(var change in new[]{(true,false,false,false),(false,true,false,false),
                         (false,false,true,false),(false,false,false,true)})
                Assert.IsFalse(row.Observe(person,change,null,41,false,false,out _));
            Assert.IsFalse(row.Observe(person,default,null,43,false,false,out _));
        }

        [Test]
        public void SecondTrainOnSameTrackCannotInheritAMeetingPress()
        {
            var row=new RideRosterRow<object>();
            var rider=new object();
            var pose=new Pose{route=2,stop=7,direction=1,riding=true,arrival=90};
            row.Observe(rider,default,pose,1,true,false,out _);
            pose.feet.z+=2;
            pose.sequence++;
            row.Observe(rider,default,pose,2,true,true,out bool meet);
            Assert.IsTrue(meet);
            pose.arrival+=120;
            row.Observe(rider,default,pose,3,true,true,out meet);
            Assert.IsFalse(meet);
            pose.arrival-=120;
            row.Observe(rider,default,pose,4,false,false,out meet);
            Assert.IsFalse(meet);
            pose.riding=false;
            row.Observe(rider,default,pose,4,true,false,out _);
            pose.arrival+=120;
            row.Observe(rider,default,pose,5,false,false,out meet);
            Assert.IsTrue(meet,"a new departure does not change a waiting passenger's platform");
        }

        [Test]
        public void MeetingUsesTheDisplayedStationAndBoardingStateButAllowsWalking()
        {
            var row=new RideRosterRow<object>();
            var person=new object();
            var location=new Pose{route=2,stop=7,direction=1};
            row.Observe(person,default,location,70,true,false,out bool meet);
            Assert.IsFalse(meet);
            location.feet.z+=.6f;
            location.sequence++;
            Assert.IsTrue(row.Observe(person,default,location,71,true,true,out meet));
            Assert.IsTrue(meet);
            var aboard=location;
            aboard.riding=true;
            Assert.IsTrue(row.Observe(person,default,aboard,72,true,true,out meet));
            Assert.IsFalse(meet);
            row.Observe(person,default,location,73,false,true,out meet);
            Assert.IsFalse(meet);
            row.Observe(person,default,location,73,true,false,out _);
            var next=location;
            next.stop++;
            row.Observe(person,default,next,74,false,false,out meet);
            Assert.IsFalse(meet);
            row.Observe(person,default,null,74,false,false,out meet);
            Assert.IsFalse(meet);
            row.Observe(person,default,location,74,false,false,out meet);
            Assert.IsTrue(meet);
        }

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
