using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class AboardMeetTests
    {
        TokyoNetwork network;
        [SetUp] public void Setup()=>network=new TokyoNetwork(false);

        static TokyoTrip Board(TokyoLine line,int stop=0,int sign=1)
        {
            var trip=new TokyoTrip(line,stop,sign);
            double arrival=line.Timetable.Offset(stop,sign);
            Assert.That(trip.Rendezvous(arrival+5,arrival));
            return trip;
        }

        void CheckView(TokyoTrip trip,Pose host,float height,float minimum=.79f)
        {
            var guest=TokyoPresence.Describe(trip);
            Assert.That(guest.riding && guest.seat==-1);
            Assert.That(TokyoPresence.Valid(network,guest,trip.RunStart+5));
            Assert.That(TokyoPresence.SameTrain(host,guest));
            Assert.That(trip.Line.Car(guest.feet.z),Is.EqualTo(trip.Line.Car(host.feet.z)));
            Assert.That(trip.DoorGap,Is.LessThan(.63f));
            Assert.That(Vector3.Distance(guest.feet,host.feet),Is.GreaterThan(minimum));
            var direction=Quaternion.Euler(trip.Pitch,trip.Yaw,0)*Vector3.forward;
            var eyeToFace=host.feet-guest.feet+Vector3.up*(height-1.609f);
            Assert.That(Vector3.Angle(direction,eyeToFace),Is.LessThan(1));
            Assert.That(trip.Prompt,Is.EqualTo(Action.Leave));
        }

        [TestCase("M")]
        [TestCase("T")]
        [TestCase("C")]
        [TestCase("I")]
        [TestCase("JB")]
        [TestCase("JX")]
        public void AtEveryDoorStandClearOfTheHostAndKeepTheExitReachable(string code)
        {
            var line=network.Line(code);
            var trip=Board(line);
            var host=TokyoPresence.Describe(trip);
            for(int car=0;car<line.Cars;car++)
            for(int door=0;door<line.Doors;door++)
            {
                host.feet=new(0,0,line.Centre(car)+line.Door(door));
                Assert.That(TokyoPresence.TryMeetAboard(trip,host));
                CheckView(trip,host,1.519f);
            }
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void AWelcomeWithoutSeatOrChatDataStillFramesTheSeatedHost(int sign)
        {
            var line=network.Line("M");
            var trip=Board(line,line.Index("大手町"),sign);
            var rider=TokyoPresence.Describe(trip);
            rider.seat=1;
            rider.feet=new(-sign*.988f,0,-sign*4.9f);
            Assert.That(TokyoPresence.Valid(network,rider,trip.RunStart+5));
            var anchor=RideSession.JoinAnchor(rider);
            Assert.That(anchor.seat,Is.EqualTo(-1));
            Assert.That(TokyoPresence.TryMeetAboard(trip,anchor));
            CheckView(trip,rider,1.149f);
            Assert.That(trip.Pitch,Is.GreaterThan(5));
        }

        [TestCase("C")]
        [TestCase("JX")]
        public void SuccessiveRosterMeetingsDoNotStackVisitorsOrReserveSeats(string code)
        {
            var trip=Board(network.Line(code));
            var host=TokyoPresence.Describe(trip);
            var known=new List<Pose>{host};
            for(int i=1;i<16;i++)
            {
                Assert.That(TokyoPresence.TryMeetAboard(trip,host,known));
                CheckView(trip,host,1.519f,code=="JX" && i>13?.58f:.79f);
                foreach(var rider in known)
                    Assert.That(Vector3.Distance(trip.Feet,rider.feet),Is.GreaterThan(.58f));
                known.Add(TokyoPresence.Describe(trip));
            }
        }

        [TestCase(true,true)]
        [TestCase(true,false)]
        [TestCase(false,true)]
        [TestCase(false,false)]
        public void PlatformSyncBeforeWelcomeOrRosterMeetingKeepsBothRidersInCarSpace(bool welcome,bool moving)
        {
            var line=network.Line("M");
            var host=new TokyoTrip(line,line.Index("大手町"),1);
            host.SyncTo(line.Timetable.Offset(host.Index,1)+5);
            Assert.That(host.Use(),Is.EqualTo(Action.Board));
            host.Walk(Vector2.up,1.9f);
            Assert.That(host.Use(),Is.EqualTo(Action.Sit));
            double now=host.RunStart+(moving?host.Dwell+10:5);
            host.SyncTo(now);
            var rider=TokyoPresence.Describe(host);
            var anchor=welcome?RideSession.JoinAnchor(rider):rider;

            // Match Journey.MeetPassenger's exact order. Starting directly
            // with Rendezvous misses the old platform-relative displacement.
            var guest=new TokyoTrip(line,anchor.stop,anchor.direction);
            guest.SyncTo(now);
            Assert.That(guest.Moving,Is.EqualTo(moving));
            if(moving)Assert.That(guest.TrainZ,Is.GreaterThan(1));
            else Assert.That(guest.TrainZ,Is.Zero);
            Assert.That(guest.Rendezvous(now,anchor.arrival));
            Assert.That(TokyoPresence.TryMeetAboard(guest,anchor,welcome?null:new[]{rider}));
            for(int frame=0;frame<3;frame++)
            {
                Assert.That(guest.TrainZ,Is.Zero);
                Assert.That(guest.Travel,Is.EqualTo(host.Travel).Within(.001f));
                Assert.That(guest.Moving,Is.EqualTo(moving));
                Assert.That(guest.Prompt,Is.EqualTo(moving?Action.None:Action.Leave));
                Assert.That(TokyoPresence.TryProject(guest,rider,out var point,out _));
                Assert.That(Vector3.Distance(point,host.Feet),Is.LessThan(.001f));
                Assert.That(TokyoPresence.TryProject(host,TokyoPresence.Describe(guest),out point,out _));
                Assert.That(Vector3.Distance(point,guest.Feet),Is.LessThan(.001f));
                now+=.15;
                host.SyncTo(now);
                guest.SyncTo(now);
            }
        }

        [Test]
        public void PlatformAndDifferentDeparturesCannotDisplaceAJourney()
        {
            var line=network.Line("M");
            var trip=Board(line);
            var host=TokyoPresence.Describe(trip);
            Assert.That(TokyoPresence.TryMeetAboard(trip,host));
            var position=trip.Feet;
            var other=TokyoPresence.Describe(trip);
            other.arrival+=line.Timetable.Interval;
            var walker=other;
            walker.riding=false;
            walker.arrival=host.arrival;
            Assert.That(TokyoPresence.TryMeetAboard(trip,host,new[]{other,walker}));
            Assert.That(trip.Feet,Is.EqualTo(position));
            var before=TokyoPresence.Describe(trip);
            Assert.That(TokyoPresence.TryMeetAboard(trip,other),Is.False);
            Assert.That(TokyoPresence.TryMeetAboard(trip,walker),Is.False);
            host.feet.z=float.NaN;
            Assert.That(TokyoPresence.TryMeetAboard(trip,host),Is.False);
            Assert.That(TokyoPresence.Describe(trip),Is.EqualTo(before));
        }
    }
}
