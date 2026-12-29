using System.Collections.Generic;
using Mirror;
using NUnit.Framework;
using Result=Shiosai.SteamArrivalQueue.Result;

namespace Shiosai.Tests
{
    public sealed class SteamArrivalTests
    {
        // Mirror has passed the transport's authenticated Steam address to
        // OnServerConnect, but the host's lobby snapshot may still be old.
        sealed class Directory : IRideDirectory
        {
            public ulong Self {get;set;}=10;
            public ulong Owner {get;set;}=10;
            public readonly HashSet<ulong> Members=new(){10};
            public ulong Override;
            public bool Contains(ulong user)=>Members.Contains(user);
            public ulong Identify(string address)=>Override!=0?Override:ulong.TryParse(address,out var user)?user:0;
            public string Address(ulong user)=>user.ToString();
            public bool Ready(ulong user)=>true;
            public void SetReady(bool ready) { }
            public bool Transfer(ulong user)=>false;
        }

        SteamArrivalQueue queue;
        Directory room;
        RideExclusions removed;
        HashSet<ulong> blocked;
        NetworkConnectionToClient guest;

        static NetworkConnectionToClient Socket(int id=1,string address="11")=>
            new(id,address){isAuthenticated=true};

        [SetUp]
        public void SetUp()
        {
            queue=new SteamArrivalQueue();
            room=new Directory();
            removed=new RideExclusions();
            blocked=new HashSet<ulong>();
            guest=Socket();
        }

        bool Begin(NetworkConnectionToClient client,double now=10)=>
            queue.Begin(client,room,500,removed,blocked.Contains,now);

        Result Poll(NetworkConnectionToClient client,double now=11,ulong lobby=500)=>
            queue.Poll(client,room,lobby,removed,blocked.Contains,now);

        [Test]
        public void LateMembershipAllowsExactlyOneNormalAdmissionAttempt()
        {
            Assert.IsTrue(Begin(guest));
            Assert.IsFalse(guest.isAuthenticated);
            Assert.IsFalse(guest.isReady);
            Assert.AreEqual(Result.Wait,Poll(guest));
            Assert.AreEqual(Result.Wait,Poll(guest,12));
            room.Members.Add(11);
            Assert.AreEqual(Result.Verify,Poll(guest,13.99));
            Assert.IsFalse(queue.Pending(guest));
            // The normal duplicate, exclusion and capacity checks still
            // have to run before the server can authenticate or send Welcome.
            Assert.IsFalse(guest.isAuthenticated);
            Assert.IsFalse(guest.isReady);
            Assert.AreEqual(Result.Refuse,Poll(guest,14));
        }

        [Test]
        public void RepeatedPollsOrDuplicateSocketsCannotExtendTheDeadline()
        {
            Assert.IsTrue(Begin(guest));
            Assert.AreEqual(Result.Wait,Poll(guest,13.5));
            Assert.IsFalse(Begin(guest,13.6));
            Assert.IsFalse(Begin(Socket(2),13.7));
            room.Members.Add(11);
            Assert.AreEqual(Result.Refuse,Poll(guest,14));
            Assert.IsFalse(queue.Pending(guest));
            Assert.IsFalse(guest.isAuthenticated);
        }

        [Test]
        public void AlreadyVisibleInvalidBlockedAndRemovedUsersNeverOccupyGraceSlots()
        {
            room.Members.Add(14);
            blocked.Add(15);
            Assert.IsTrue(removed.Merge(RideExclusions.Fingerprint(500,16)));
            Assert.IsFalse(Begin(Socket(0)));
            Assert.IsFalse(Begin(Socket(2,"invalid")));
            Assert.IsFalse(Begin(Socket(3,"10")));
            Assert.IsFalse(Begin(Socket(4,"14")));
            Assert.IsFalse(Begin(Socket(5,"15")));
            Assert.IsFalse(Begin(Socket(6,"16")));
            var admitted=Socket(7,"17");
            admitted.isReady=true;
            Assert.IsFalse(Begin(admitted));
            Assert.IsTrue(admitted.isReady);
            Assert.IsTrue(admitted.isAuthenticated);
            room.Owner=12;
            Assert.IsFalse(Begin(guest));
            room.Owner=10;
            Assert.IsTrue(Begin(guest));
        }

        [TestCase("block")]
        [TestCase("removal")]
        [TestCase("host left")]
        [TestCase("new owner")]
        [TestCase("new directory")]
        [TestCase("new lobby")]
        [TestCase("different account")]
        [TestCase("premature ready")]
        public void AuthorityAndSafetyAreCheckedAgainEvenWhenTheGuestBecomesVisible(string reason)
        {
            Assert.IsTrue(Begin(guest));
            switch(reason)
            {
                case "block":blocked.Add(11);break;
                case "removal":removed.Merge(RideExclusions.Fingerprint(500,11));break;
                case "host left":room.Members.Remove(10);break;
                case "new owner":room.Owner=12;room.Members.Add(12);break;
                case "new directory":room=new Directory();break;
                case "different account":room.Override=12;room.Members.Add(12);break;
                case "premature ready":guest.isReady=true;break;
            }
            room.Members.Add(11);
            Assert.AreEqual(Result.Refuse,Poll(guest,lobby:reason=="new lobby"?501UL:500UL));
            Assert.IsFalse(queue.Pending(guest));
            Assert.IsFalse(guest.isAuthenticated);
        }

        [Test]
        public void RecycledConnectionIdsAndLateCallbacksCannotResumeAnOldJoin()
        {
            var replacement=Socket(guest.connectionId,"12");
            Assert.IsTrue(Begin(guest));
            Assert.AreEqual(Result.Refuse,Poll(replacement));
            Assert.IsTrue(queue.Pending(guest));
            queue.Forget(guest);
            Assert.IsTrue(Begin(replacement));
            room.Members.Add(11);
            Assert.AreEqual(Result.Refuse,Poll(guest));
            Assert.AreEqual(Result.Wait,Poll(replacement));
            queue.Clear();
            room.Members.Add(12);
            Assert.AreEqual(Result.Refuse,Poll(replacement));
        }

        [Test]
        public void WaitingUsesOnlyTheTwoExtraTransportSlotsAndReleasesThemOnDeparture()
        {
            Assert.AreEqual(2,SteamArrivalQueue.Slots);
            var second=Socket(2,"12");
            var third=Socket(3,"13");
            Assert.IsTrue(Begin(guest));
            Assert.IsTrue(Begin(second));
            Assert.IsFalse(Begin(third));
            queue.Forget(second);
            Assert.IsTrue(Begin(third));
            Assert.AreEqual(Result.Refuse,Poll(guest,15));
            Assert.IsFalse(queue.Pending(guest));
            Assert.IsTrue(queue.Pending(third));
        }
    }
}
