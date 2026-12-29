using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class AkasakaWalkTests
    {
        const string Stop="赤坂見附";
        TokyoNetwork network;
        TokyoTrip trip;
        AkasakaWalk walk;
        TransferRun run;

        [SetUp]
        public void SetUp()=>network=new TokyoNetwork(false);

        void Start(string code,int direction)
        {
            var line=network.Line(code);
            trip=new TokyoTrip(line,line.Index(Stop),direction);
            walk=trip.Akasaka;
        }

        void Observe()
        {
            if(run!=null && (run.Observe(trip) || run.Phase==TransferPhase.Interrupted))
                Assert.Fail($"Lost ticket {run.Ticket.Ordinal} at {trip.Stop.Name} {trip.Feet:F3}");
        }

        void Arrive(string code,int direction,TransferTicket ticket=null)
        {
            var line=network.Line(code);
            trip=new TokyoTrip(line,line.Index(Stop)-direction,direction);
            run=ticket==null?null:new TransferRun(ticket,trip);
            Assert.AreEqual(Action.Board,trip.Use());
            Observe();
            Assert.IsTrue(trip.Advance(trip.Dwell+trip.Run));
            trip.Advance(4);
            Observe();
            Assert.AreEqual(Action.Leave,trip.Use());
            walk=trip.Akasaka;
            Observe();
        }

        void Step(Vector2 move,float stride)
        {
            var before=walk.Position;
            trip.Walk(move,stride);
            Observe();
            var p=TokyoPresence.Describe(trip);
            if(trip.Transfer!=walk || trip.Riding || !TokyoPresence.Akasaka(network,p) ||
                !TokyoPresence.Valid(network,p,0) || Vector3.Distance(p.feet,before)>stride*1.13f ||
                Vector3.Distance(walk.Track(p.feet),trip.Feet)>.001f || p.yaw!=trip.Yaw)
                Assert.Fail($"Invalid {trip.Line.Code} {trip.Direction} step {before:F4} to {p.feet:F4}");
        }

        void Go(float x,float z,float stride=.16f)
        {
            var delta=new Vector3(x,0,z)-walk.Position;
            delta.y=0;
            trip.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            int count=Mathf.CeilToInt(delta.magnitude/stride);
            for(int i=0;i<count;i++)Step(Vector2.up,delta.magnitude/count);
            Assert.That(walk.Position.x,Is.EqualTo(x).Within(.01f));
            Assert.That(walk.Position.z,Is.EqualTo(z).Within(.01f));
        }

        [TestCase("G",1,1,1,"虎ノ門","青山一丁目")]
        [TestCase("M",1,2,-1,"国会議事堂前","四ツ谷")]
        [TestCase("G",-1,3,1,"青山一丁目","虎ノ門")]
        [TestCase("M",-1,4,-1,"四ツ谷","国会議事堂前")]
        public void EachApproachHasTheCorrectDoorSideAndCanBoardAgain(
            string code,int direction,int number,int side,string prior,string next)
        {
            Arrive(code,direction);
            Assert.AreEqual(prior,trip.Line.Stops[trip.Index-direction].Name);
            Assert.AreEqual(next,trip.Next.Name);
            Assert.AreEqual(number,AkasakaWalk.Number(code,direction));
            Assert.AreEqual(direction>0?1:2,walk.Level);
            Assert.AreEqual(side,trip.Side);
            Assert.AreEqual(58,trip.Half);
            Assert.AreEqual(5.45f,trip.Mid,.001f);
            Assert.AreEqual(-side*2.68f,walk.Position.x,.001f);
            Assert.AreEqual(direction>0?0:-4.8f,walk.Position.y,.001f);
            Assert.IsTrue(TokyoPresence.Valid(network,TokyoPresence.Describe(trip),0));
            trip.Reverse();
            Assert.AreEqual(direction,trip.Direction);
            Assert.AreEqual(Action.Board,trip.Use());
            Assert.IsTrue(trip.Advance(trip.Dwell+trip.Run));
            Assert.IsNull(trip.Akasaka);
        }

        [TestCase("M",1,1,.017f)]
        [TestCase("G",1,-1,.14f)]
        [TestCase("M",-1,-1,.27f)]
        [TestCase("G",-1,1,.389f)]
        public void BothFlightsConnectBothEdgesWithoutReversingOrResettingTheClock(
            string code,int direction,int end,float stride)
        {
            Arrive(code,direction);
            string other=code=="M"?"G":"M";
            float x=walk.Position.x;
            float begin=direction>0?26.6f:15;
            float finish=direction>0?15:26.6f;
            Go(x,end*begin,stride);
            Go(0,end*begin,stride);
            Go(0,end*20,stride);
            Assert.That(walk.Position.y,Is.EqualTo(-2.8f).Within(.004f));
            Assert.IsTrue(trip.InPassage);
            Assert.IsFalse(trip.AtStairs);
            Assert.AreEqual(Action.None,trip.Use());
            Go(0,end*finish,stride);
            Assert.AreEqual(-direction,trip.Direction);
            Assert.AreEqual(direction>0?2:1,walk.Level);
            Assert.IsTrue(walk.OnPlatform);
            Assert.AreEqual(code,trip.Line.Code);
            Go(-x,end*finish,stride);
            Assert.AreEqual(other,trip.Line.Code);
            Assert.AreEqual(-direction,trip.PlatformDirection);
            Assert.AreEqual(Mathf.Repeat(4+12*direction+(code=="M"?2:-2),114),trip.Time,.002f);
            Assert.AreEqual("0 m",walk.GuideTo(other,-direction));
            Go(-x,trip.Line.DoorNear(walk.Position.z),stride);
            trip.Skip();
            Assert.AreEqual(Action.Board,trip.Use());
        }

        [TestCase("G",1,-1)]
        [TestCase("M",-1,1)]
        public void CameraAndWalkerStopAtTheSamePostsRailsAndStairCasing(string code,int direction,int side)
        {
            Arrive(code,direction);
            trip.Advance(39);
            float x=walk.Position.x;
            float post=side<0?1.575f:.815f;
            void Push(float dx,float dz)
            {
                trip.Yaw=0;
                trip.Walk(new Vector2(dx,dz).normalized,new Vector2(dx,dz).magnitude);
                Assert.IsTrue(TokyoPresence.Valid(network,TokyoPresence.Describe(trip),0));
            }
            float CameraX(float target)
            {
                var before=walk.Position;
                var eye=walk.Camera(walk.Track(new(target,before.y+2,before.z)));
                Assert.AreEqual(before,walk.Position);
                return (eye+AkasakaWalk.Origin(code,trip.Direction)).x*side;
            }
            Go(x,0);
            Assert.That(CameraX(0),Is.InRange(post,post+.075f));
            Push(-side*9,0);
            Assert.That(walk.Position.x*side,Is.InRange(post,post+.081f));
            Push(side*9,0);
            Assert.That(walk.Position.x*side,Is.InRange(3.42f,3.511f));
            Go(x,20);
            Assert.That(CameraX(0),Is.InRange(1.54f,1.61f));
            Push(-side*9,0);
            Assert.That(walk.Position.x*side,Is.InRange(1.54f,1.621f));
            Go(x,20);
            Push(0,60);
            Assert.That(walk.Position.z,Is.InRange(57.03f,57.121f));
            float start=direction>0?26.6f:15;
            Go(x,start);Go(0,start);Go(0,20);
            Assert.That(CameraX(side*2),Is.InRange(.87f,.941f));
            Push(side*6,0);
            Assert.That(walk.Position.x*side,Is.InRange(.85f,.941f));
            Assert.AreEqual(-2.8f,walk.Position.y,.004f);
        }

        [TestCase("M",1,2.68f,0,-3)]
        [TestCase("G",-1,-2.68f,-4.8f,3)]
        [TestCase("M",-1,.92f,-3,19.6f)]
        [TestCase("G",1,-.92f,-1,-23.6f)]
        public void MeetRespectsTheTreadBearingAndRailClearance(string code,int direction,float x,float y,float z)
        {
            Start(code,direction);
            var peer=TokyoPresence.Describe(trip);
            peer.feet=new(x,y,z);
            peer.yaw=273;
            Assert.IsTrue(TokyoPresence.Valid(network,peer,0));
            Assert.IsTrue(walk.Meet(peer));
            var local=TokyoPresence.Describe(trip);
            Assert.IsTrue(TokyoPresence.Valid(network,local,0));
            Assert.AreEqual(peer.direction,local.direction);
            Assert.AreEqual(peer.route,local.route);
            Assert.AreEqual(0,Mathf.DeltaAngle(local.yaw,peer.yaw),.001f);
            Assert.AreEqual(y,local.feet.y,.001f);
            Assert.That(Vector3.Distance(peer.feet,local.feet),Is.InRange(.6f,1.1f));
        }

        [TestCase("M",1,-2.68f,0,3)]         // Stale route on the opposite edge
        [TestCase("G",1,-2.68f,-4.8f,-3)]    // Wrong deck
        [TestCase("M",-1,2.68f,-4.8f,57.4f)] // End barrier
        [TestCase("G",1,-3.8f,0,2)]          // Track
        [TestCase("M",1,.26f,0,-5.4f)]       // Paired posts
        [TestCase("G",-1,-1.02f,-4.8f,0)]
        [TestCase("M",1,0,0,20)]             // Void above flight
        [TestCase("G",-1,.2f,-4.8f,-20)]     // Under flight
        [TestCase("G",-1,.96f,-2.8f,-20)]    // Handrail
        [TestCase("M",-1,0,-3.15f,20)]       // Below tread
        [TestCase("M",1,0,-2.8f,20)]         // Wrong half of the stair
        public void UnreachablePosesDoNotRelocateGuests(string code,int direction,float x,float y,float z)
        {
            Start(code,direction);
            var before=TokyoPresence.Describe(trip);
            var peer=before;
            peer.feet=new(x,y,z);
            Assert.IsFalse(TokyoPresence.Valid(network,peer,0));
            Assert.IsFalse(walk.Meet(peer));
            Assert.AreEqual(before,TokyoPresence.Describe(trip));
        }

        [TestCase(15,0)]
        [TestCase(16,0)]
        [TestCase(15,27)]
        [TestCase(16,27)]
        public void FollowTheTicketCompassFromTheActualAlightingDoor(int number,float yaw)
        {
            var journal=new TravelJournal(network);
            var ticket=journal.Tickets[number-1];
            Arrive(ticket.First.Code,ticket.FirstDirection,ticket);
            Assert.AreEqual(TransferPhase.Walk,run.Phase);
            trip.Yaw=yaw;
            bool stairs=false;
            for(int i=0;i<550;i++)
            {
                string guide=walk.GuideTo(ticket.Second.Code,ticket.SecondDirection);
                if(guide=="0 m")
                {
                    Assert.IsTrue(walk.OnPlatform);
                    Assert.AreSame(ticket.Second,trip.Line);
                    Assert.AreEqual(ticket.SecondDirection,trip.Direction);
                    Assert.AreEqual(number==16,stairs);
                    Assert.AreEqual(TransferPhase.BoardSecond,run.Phase);
                    Assert.IsFalse(run.WrongWay);
                    Go(-trip.Side*2.68f,walk.Position.z);
                    Go(walk.Position.x,trip.Line.DoorNear(walk.Position.z));
                    trip.Skip();
                    Assert.AreEqual(Action.Board,trip.Use());
                    Observe();
                    Assert.IsTrue(trip.Advance(trip.Dwell+trip.Run));
                    trip.Advance(4);
                    Observe();
                    Assert.AreEqual(ticket.Destination,trip.Index);
                    Assert.IsFalse(journal.Stamp(run));
                    Assert.AreEqual(Action.Leave,trip.Use());
                    Assert.IsTrue(run.Observe(trip));
                    Assert.IsTrue(journal.Stamp(run));
                    Assert.IsFalse(journal.Stamp(run));
                    return;
                }
                int k="↑↗→↘↓↙←↖".IndexOf(guide[0]);
                Assert.GreaterOrEqual(k,0);
                float angle=k*Mathf.PI/4;
                Step(new(Mathf.Sin(angle),Mathf.Cos(angle)),.13f);
                stairs|=trip.InPassage;
            }
            Assert.Fail($"Ticket {number} stalled on {trip.Line.Code} near {walk.Position:F3}");
        }

        [Test]
        public void DemoHasNoIncompleteTransferOrExtraTickets()
        {
            var demo=new TokyoNetwork(true);
            var metro=demo.Line("M");
            Assert.IsNull(new TokyoTrip(metro,metro.Index(Stop),1).Akasaka);
            Assert.IsNull(demo.Line("G"));
            Assert.AreEqual(TransferTickets.DemoTotal,new TravelJournal(demo).Tickets.Length);
        }
    }
}
