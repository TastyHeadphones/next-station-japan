using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class TokyoPassengerTests
    {
        TokyoNetwork network;

        [SetUp] public void Setup()=>network=new TokyoNetwork(false);

        [Test]
        public void AReusedPassengerSlotBelongsToItsCoachAndLine()
        {
            var wardrobe=typeof(TokyoNetwork).Assembly.GetType("Shiosai.TokyoPassengers",true)
                .GetMethod("Wardrobe",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
            int Look(TokyoLine line,int car,int rider)=>(int)wardrobe.Invoke(null,new object[]{line,car,rider});
            var profiles=new System.Collections.Generic.HashSet<int>();
            foreach(string code in new[]{"M","T","C","I"})
            {
                var line=network.Line(code);
                int first=Look(line,1,0);
                Assert.IsTrue(profiles.Add(first),code);
                // Same slot in the four-car pool. Walk back and find the
                // original rider unchanged even after the slot was reused.
                Assert.AreNotEqual(first,Look(line,5,0),code);
                Assert.AreNotEqual(first,Look(line,1,1),code);
                Assert.AreEqual(first,Look(line,1,0),code);
            }
        }

        static TokyoTrip Board(TokyoLine line)
        {
            var trip=new TokyoTrip(line,0,1);
            trip.SyncTo(5);
            Assert.That(trip.Use(),Is.EqualTo(Action.Board),line.Code);
            trip.Yaw=0;
            return trip;
        }

        [Test]
        public void EveryCarHasRidersAndEveryBenchHasSpaceWithMatchingNetworkRules()
        {
            foreach(var line in network.Lines)
            {
                var trip=Board(line);
                for(int car=0;car<line.Cars;car++)
                for(int side=-1;side<=1;side+=2)
                {
                    string where=$"{line.Code} car {car} side {side}";
                    int taken=0;
                    for(int bay=0;bay<line.Doors-1;bay++)
                    {
                        float start=line.Centre(car)+line.Door(bay);
                        float end=line.Centre(car)+line.Door(bay+1);
                        int free=0;
                        // Sample the usable bench every 10 cm, beyond both door prompts.
                        for(int step=13;start+step*.1f<end-1.22f;step++)
                        {
                            trip.Feet=new Vector3(side*.3f,0,start+step*.1f);
                            bool available=trip.Prompt==Action.Sit;
                            if(available)free++;else taken++;
                            var claim=TokyoPresence.Describe(trip);
                            claim.feet.x=side*.988f;
                            claim.seat=1;
                            Assert.That(TokyoPresence.Valid(network,claim,5),Is.EqualTo(available),where);
                        }
                        Assert.That(free,Is.GreaterThanOrEqualTo(5),where);
                    }
                    bool central=Mathf.Abs(car*2+1-line.Cars)<=1;
                    Assert.That(taken,Is.GreaterThanOrEqualTo(central?12:5),where);
                }
            }
        }

        [Test]
        public void EveryCentralDoorRetainsASeatOnBothSidesAfterTheBoardingWalk()
        {
            foreach(var line in network.Lines)
            {
                var trip=Board(line);
                for(int car=(line.Cars-1)/2;car<=line.Cars/2;car++)
                for(int door=0;door<line.Doors;door++)
                for(int side=-1;side<=1;side+=2)
                {
                    string where=$"{line.Code} car {car} door {door} side {side}";
                    trip.Feet=new Vector3(.28f*side,0,line.Centre(car)+line.Door(door));
                    trip.Yaw=line.Door(door)<=0?0:180;
                    Assert.That(trip.Prompt,Is.EqualTo(Action.Leave),where);
                    for(int i=0;i<19;i++)trip.Walk(Vector2.up,.1f);
                    Assert.That(trip.Use(),Is.EqualTo(Action.Sit),where);
                    Assert.That(TokyoPresence.Valid(network,TokyoPresence.Describe(trip),5),where);
                    Assert.That(trip.Use(),Is.EqualTo(Action.Stand),where);
                }
            }
        }
    }
}
