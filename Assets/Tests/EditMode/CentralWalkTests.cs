using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public class CentralWalkTests
    {
        TokyoNetwork network;
        TokyoTrip t;
        CentralWalk w;
        TransferRun run;
        float stride;

        void Start(string code,int dir,float step=.14f)
        {
            network=new TokyoNetwork(false);
            var l=network.Line(code);
            t=new TokyoTrip(l,l.Index("東京"),dir);
            w=t.Central;
            stride=step;
            run=null;
        }

        void Check()
        {
            if(t.Central!=w)Assert.Fail("Lost continuous walk");
            var pose=TokyoPresence.Describe(t);
            pose.ticket=(byte)(run?.Ticket.Ordinal??0);
            if(!TokyoPresence.Valid(network,pose,0))
                Assert.Fail($"Invalid {t.Line.Code} {t.Direction} at {pose.feet:F4} track {t.Feet:F4} hall {w.Hall}");
            if(run!=null && (run.Observe(t)||run.Phase==TransferPhase.Interrupted))
                Assert.Fail("Lost ticket at "+w.Position);
        }

        void Go(float x,float z)
        {
            var target=new Vector3(x,0,z);
            var d=target-w.Position;d.y=0;
            int count=Mathf.CeilToInt(d.magnitude/stride);
            for(int i=0;i<count;i++)
            {
                d=target-w.Position;d.y=0;
                t.Yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
                var before=w.Position;
                t.Walk(Vector2.up,d.magnitude/(count-i));
                if((w.Position-before).magnitude>stride*1.13f)Assert.Fail("Jump at "+before+" to "+w.Position);
                Check();
            }
            Assert.That(w.Position.x,Is.EqualTo(x).Within(.02f),w.Position.ToString());
            Assert.That(w.Position.z,Is.EqualTo(z).Within(.02f),w.Position.ToString());
        }

        void MetroUp()
        {
            Go(w.Position.x,26);Go(.59f,26);Go(.59f,52.59f);
            Assert.AreEqual(1,w.Level);
            Assert.IsFalse(t.AtStairs);
            Go(-60,52.59f);
        }

        void RapidUp()
        {
            float x=-60-t.Direction*9;
            Go(w.Position.x,-1.5f);Go(x,-1.5f);Go(x,13);
            Assert.AreEqual(4,w.Level);
            Go(-60,13);
        }

        void Shaft(bool down)
        {
            Go(-60,32);
            Assert.IsTrue(w.OnStairs);
            Assert.AreEqual(-7,w.Position.y,.02f);
            var p=TokyoPresence.Describe(t);
            var guest=new TokyoTrip(t.Line,t.Index,t.Direction);
            Assert.IsTrue(guest.Central.Meet(p));
            Assert.That(Vector3.Distance(guest.Central.Position,w.Position),Is.InRange(.6f,1.2f));
            Assert.IsTrue(TokyoPresence.Nearby(network,p,TokyoPresence.Describe(guest),0));
            Go(-60,down?13:52.59f);
            Assert.AreEqual(down?"JO":"M",t.Line.Code);
        }

        void RapidDown(int dir)
        {
            float x=-60-9*dir;
            Go(x,13);Go(x,-1.5f);
            Assert.AreEqual(5,w.Level);
            Assert.AreEqual(dir,t.Direction);
            Go(x-3.8f*dir,-1.5f);
            Go(x-3.8f*dir,-2);
        }

        void MetroDown(int dir)
        {
            Go(.59f,52.59f);Go(.59f,26);
            Assert.AreEqual(2,w.Level);
            Go(-dir*3.83f,26);Go(-dir*3.83f,t.Line.DoorNear(26));
            Assert.AreEqual(dir,t.Direction);
        }

        [TestCase(1,1,.017f)]
        [TestCase(-1,1,.139f)]
        [TestCase(1,-1,.27f)]
        [TestCase(-1,-1,.389f)]
        public void BothIslandsAndBothMetroEdgesReturnWithoutAMenu(int m,int jo,float metres)
        {
            Start("M",m,metres);
            MetroUp();Shaft(true);RapidDown(jo);
            Assert.IsTrue(w.OnPlatform);
            Assert.AreEqual("0 m",w.GuideTo("JO",jo));
            Assert.AreEqual(Action.Board,t.Prompt);
            RapidUp();Shaft(false);MetroDown(m);
            Assert.AreEqual("0 m",w.GuideTo("M",m));
            if(m<0)
            {
                Assert.False(t.Boarding,"Opposing platform runs half a headway behind");
                Assert.AreEqual(Action.None,t.Prompt);
                t.Advance(t.Remaining+.01f);t.Advance(3);
            }
            Assert.AreEqual(Action.Board,t.Prompt);
        }

        [TestCase(13)]
        [TestCase(14)]
        public void RideWalkRideAndCollectOnlyAtDestination(int number)
        {
            network=new TokyoNetwork(false);
            var j=new TravelJournal(network);
            var ticket=j.Tickets[number-1];
            t=new TokyoTrip(ticket.First,ticket.Origin,ticket.FirstDirection);
            run=new TransferRun(ticket,t);
            stride=.17f;
            void Ride()
            {
                t.Skip();
                Assert.AreEqual(Action.Board,t.Use());
                Assert.False(run.Observe(t));
                Assert.True(t.Advance(t.Dwell+t.Run));
                Assert.False(run.Observe(t));
                t.Advance(4);
                Assert.AreEqual(Action.Leave,t.Use());
            }
            Ride();
            Assert.False(run.Observe(t));
            w=t.Central;
            Assert.AreEqual(TransferPhase.Walk,run.Phase);
            if(number==13){MetroUp();Shaft(true);RapidDown(1);}
            else{RapidUp();Shaft(false);MetroDown(1);}
            Assert.AreEqual(TransferPhase.BoardSecond,run.Phase);
            Assert.False(run.WrongWay);
            Ride();
            Assert.AreEqual(ticket.Destination,t.Index);
            Assert.True(run.Observe(t));
            Assert.AreEqual(TransferPhase.Complete,run.Phase);
            Assert.False(run.Observe(t));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void StandingOnTheBeltCarriesThePassengerAcrossBothFrames(bool down)
        {
            Start(down?"M":"JO",1);
            if(down)MetroUp();else RapidUp();
            float x=-60+(down?-2.54f:2.54f);
            Go(x,w.Position.z);Go(x,down?45.95f:18.05f);
            Assert.IsTrue(w.OnEscalator);
            double time=0;
            for(int i=0;i<600;i++)
            {
                if(down)t.SyncTo(time+=.1,.1f);else t.Advance(.1f);
                Check();
                Assert.That(w.Position.x,Is.EqualTo(x).Within(.015f));
            }
            Assert.IsFalse(w.OnEscalator);
            Assert.AreEqual(down?4:1,w.Level);
            Assert.That(w.Position.z,Is.EqualTo(down?18:46).Within(.052f));
        }

        [Test]
        public void IgnoreForgedFloatingAndObstructedDestinations()
        {
            Start("M",1);MetroUp();
            var p=TokyoPresence.Describe(t);
            foreach(var q in new Vector3[]{new(-44,0,52),new(-51,0,48.27f),new(-60,-5,32),
                new(-61.65f,-7,32),new(-55,-7,32),new(-60,-14,12),new(-2,0,74)})
            {
                p.feet=q;
                Assert.IsFalse(TokyoPresence.Valid(network,p,0),q.ToString());
                Assert.IsFalse(w.Meet(p));
            }
            var demo=new TokyoNetwork(true).Line("M");
            Assert.IsNull(new TokyoTrip(demo,demo.Index("東京"),1).Central);
        }

        [TestCase(13,0f)]
        [TestCase(14,0f)]
        [TestCase(13,27f)]
        [TestCase(14,27f)]
        public void FollowTheTicketCompassWithoutWaypoints(int number,float yaw)
        {
            Start(number==13?"M":"JO",1);
            string line=number==13?"JO":"M";
            t.Yaw=yaw;
            var last=w.Position;
            int stuck=0;
            for(int i=0;i<2200;i++)
            {
                string guide=w.GuideTo(line,1);
                if(guide=="0 m")
                {
                    Assert.IsTrue(w.OnPlatform);
                    Assert.AreEqual(line,t.Line.Code);
                    return;
                }
                int bearing="↑↗→↘↓↙←↖".IndexOf(guide[0]);
                Assert.GreaterOrEqual(bearing,0);
                float a=bearing*45*Mathf.Deg2Rad;
                t.Walk(new(Mathf.Sin(a),Mathf.Cos(a)),.13f);
                Check();
                if(Vector3.Distance(last,w.Position)<.35f)
                {
                    if(++stuck>20)Assert.Fail($"Compass {guide} stuck near {w.Position:F3} last {last:F3}");
                }
                else{last=w.Position;stuck=0;}
            }
            Assert.Fail("No arrival at "+w.Position);
        }
    }
}
