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

        static readonly System.Type passengers=typeof(TokyoNetwork).Assembly.GetType("Shiosai.TokyoPassengers",true);
        const System.Reflection.BindingFlags Static=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
        static readonly System.Reflection.MethodInfo seat=passengers.GetMethod("Seat",Static);
        static readonly System.Reflection.MethodInfo count=passengers.GetMethod("Count",Static);
        static Vector3 Place(TokyoLine line,int car,int rider)=>
            (Vector3)seat.Invoke(null,new object[]{line,car,rider});

        [TestCase("M")]
        [TestCase("T")]
        [TestCase("C")]
        [TestCase("I")]
        public void RailPlansKeepRealHooksAndDistinctFacesThroughCrowdChanges(string code)
        {
            var line=network.Line(code);
            var plan=passengers.GetMethod("RailPlan",Static);
            var stance=passengers.GetMethod("RailFeet",Static);
            var look=passengers.GetMethod("RailLook",Static);
            var suit=passengers.GetMethod("Wardrobe",Static);
            int busy=0,extra=0;
            for(int car=0;car<line.Cars;car++)
            {
                var seats=(int)count.Invoke(null,new object[]{line,car});
                var people=new System.Collections.Generic.HashSet<int>();
                for(int i=0;i<seats;i++)
                    Assert.IsTrue(people.Add((int)suit.Invoke(null,new object[]{line,car,i})%12));
                var slots=new Vector3[12];
                int Plan(int level,int index)=>(int)plan.Invoke(null,new object[]{line,car,level,slots,index});
                Vector3 Feet(int i)=>(Vector3)stance.Invoke(null,new object[]{slots[i],i});
                Assert.AreEqual(0,Plan(0,0));
                int n=Plan(36,0);
                if(car==0 || car==line.Cars-1)Assert.AreEqual(0,n);
                else Assert.That(n,Is.InRange(1,4),code+" car "+car);
                if(n>1)busy++;
                extra+=Mathf.Max(0,n-1);
                for(int level=12;level<=24;level+=12)
                {
                    int offset=level/3;
                    int quieter=Plan(level,offset);
                    Assert.That(quieter,Is.LessThanOrEqualTo(Mathf.Min(level/12,n)));
                    for(int i=0;i<quieter;i++)Assert.AreEqual(slots[i],slots[i+offset]);
                }
                for(int i=0;i<n;i++)
                {
                    Assert.IsTrue(people.Add((int)look.Invoke(null,new object[]{line,car,i})));
                    var p=slots[i];var feet=Feet(i);
                    bool hook=false;
                    Assert.AreEqual(.65f,Mathf.Abs(p.x));
                    Assert.AreEqual(2,p.y);
                    for(int d=0;d<line.Doors-1;d++)
                    {
                        float a=line.Centre(car)+line.Door(d);
                        float b=line.Centre(car)+line.Door(d+1);
                        if(p.z<=a || p.z>=b)continue;
                        Assert.Greater(Mathf.Min(feet.z-a,b-feet.z),1.48f);
                        float span=b-a-1.4f;
                        int rings=Mathf.RoundToInt(span/.476f);
                        for(int k=0;k<rings;k++)
                        {
                            float at=(a+b)*.5f+(span-.15f)*((k+.5f)/rings-.5f);
                            if(Mathf.Abs(p.z-at)<.0001f)hook=true;
                        }
                    }
                    Assert.IsTrue(hook,$"{code} {car} hook {i} at {p}");
                    for(int j=0;j<i;j++)Assert.Greater((feet-Feet(j)).magnitude,1f);
                    for(int j=0;j<seats;j++)
                    {
                        var seat=Place(line,car,j);
                        if(seat.x*p.x>0)Assert.GreaterOrEqual(Mathf.Abs(seat.z-feet.z),1.0999f);
                    }
                }
            }
            TestContext.WriteLine($"{code} {busy} busier cars with {extra} additional riders");
            Assert.That(busy,Is.GreaterThanOrEqualTo((line.Cars-2)/2));
        }

        [TestCase("M")]
        [TestCase("T")]
        [TestCase("C")]
        [TestCase("I")]
        public void CentralStrapKeepsSeatedRidersVisibleWithoutChangingTheirPlaces(string code)
        {
            var line=network.Line(code);
            var strap=passengers.GetMethod("Strap",Static);
            var stance=passengers.GetMethod("Stance",Static);
            int car=line.Cars/2-1;
            int riders=(int)count.Invoke(null,new object[]{line,car});
            var seated=new Vector3[riders];
            for(int i=0;i<riders;i++)seated[i]=Place(line,car,i);
            Vector3 hook=default;
            foreach(int limit in new[]{12,24,36})
            {
                object[] args={line,car,limit,null};
                Assert.IsTrue((bool)strap.Invoke(null,args));
                var current=(Vector3)args[3];
                if(limit!=12)Assert.AreEqual(hook,current);
                hook=current;
            }
            var feet=(Vector3)stance.Invoke(null,new object[]{hook});
            int Bay(float z)
            {
                for(int i=1;i<line.Doors;i++)
                    if(z<line.Centre(car)+line.Door(i))return i-1;
                return -1;
            }
            Assert.That(Bay(feet.z),Is.InRange(0,line.Doors-2));
            for(int i=0;i<riders;i++)
            {
                Assert.AreEqual(seated[i],Place(line,car,i));
                if(feet.x*seated[i].x<0)continue;
                Assert.GreaterOrEqual(Mathf.Abs(feet.z-seated[i].z),1.1f);
                Assert.AreNotEqual(Bay(feet.z),Bay(seated[i].z),code+" reader obscured by strap rider");
            }
        }

        [TestCase("M")]
        [TestCase("T")]
        [TestCase("C")]
        [TestCase("I")]
        public void BothDoorwaysHaveAClearViewOfReadersInTheStandingRidersBay(string code)
        {
            var line=network.Line(code);
            var strap=passengers.GetMethod("Strap",Static);
            var stance=passengers.GetMethod("Stance",Static);
            for(int car=1;car<line.Cars-1;car++)
            {
                object[] args={line,car,36,null};
                Assert.IsTrue((bool)strap.Invoke(null,args));
                var feet=(Vector3)stance.Invoke(null,new object[]{args[3]});
                int riders=(int)count.Invoke(null,new object[]{line,car});
                for(int i=0;i<riders;i++)
                {
                    Vector3 seat=Place(line,car,i);
                    if(seat.x*feet.x<0)continue;
                    Assert.GreaterOrEqual(Mathf.Abs(feet.z-seat.z),1.1f);
                    for(int j=1;j<line.Doors;j++)
                    {
                        float a=line.Centre(car)+line.Door(j-1),b=line.Centre(car)+line.Door(j);
                        if(feet.z<a || feet.z>b || seat.z<a || seat.z>b)continue;
                        // Project the seated head onto the standing passenger's
                        // cross-section from both door centres.
                        foreach(float door in new[]{a,b})
                        {
                            float t=(feet.z-door)/(seat.z-door);
                            if(t>1)continue;
                            Assert.GreaterOrEqual(Mathf.Abs(seat.x*t-feet.x),.38f,$"{code}, car {car}, seat {i}");
                        }
                    }
                }
            }
        }

        [TestCase("M")]
        [TestCase("T")]
        [TestCase("C")]
        [TestCase("I")]
        public void StandingPassengersUseExistingHoopsClearOfSeatsAndDoors(string code)
        {
            var line=network.Line(code);
            var strap=passengers.GetMethod("Strap",Static);
            var stance=passengers.GetMethod("Stance",Static);
            var near=passengers.GetMethod("NearRider",Static);
            int previous=-1;
            foreach(int limit in new[]{0,12,24,36})
            {
                int present=0;
                for(int car=0;car<line.Cars;car++)
                {
                    object[] args={line,car,limit,null};
                    if(!(bool)strap.Invoke(null,args))continue;
                    present++;
                    Assert.That(car,Is.InRange(1,line.Cars-2));
                    var pivot=(Vector3)args[3];
                    Assert.AreEqual(.65f,Mathf.Abs(pivot.x));
                    Assert.AreEqual(2,pivot.y);
                    bool found=false;
                    for(int i=1;i<line.Doors;i++)
                    {
                        float mid=line.Centre(car)+(line.Door(i-1)+line.Door(i))*.5f;
                        float span=line.Door(i)-line.Door(i-1)-1.4f;
                        int hooks=Mathf.RoundToInt(span/.476f);
                        for(int k=0;k<hooks;k++)
                            if(Mathf.Abs(pivot.z-(mid+(k-(hooks-1)*.5f)*(span-.15f)/hooks))<.0001f)found=true;
                    }
                    Assert.IsTrue(found,$"{code} {car} missed the handrail");
                    var feet=(Vector3)stance.Invoke(null,new object[]{pivot});
                    Assert.Greater(Mathf.Abs(line.DoorNear(feet.z)-feet.z),1.48f);
                    Assert.IsTrue((bool)near.Invoke(null,new object[]{feet,feet}));
                    Assert.IsFalse((bool)near.Invoke(null,new object[]{feet,new Vector3(0,0,feet.z)}));
                    Assert.IsTrue((bool)near.Invoke(null,new object[]{feet,new Vector3(.986f*Mathf.Sign(feet.x),0,feet.z)}));
                    Assert.IsFalse((bool)near.Invoke(null,new object[]{feet,feet+Vector3.forward*1.9f}));
                    int riders=(int)count.Invoke(null,new object[]{line,car});
                    for(int i=0;i<riders;i++)
                    {
                        var seated=Place(line,car,i);
                        Assert.IsFalse((bool)near.Invoke(null,new object[]{feet,seated}),$"{code} {car} {i}");
                        if(seated.x*feet.x>0)Assert.GreaterOrEqual(Mathf.Abs(seated.z-feet.z),.86f);
                    }
                }
                Assert.GreaterOrEqual(present,previous);
                if(limit==0)Assert.Zero(present);
                if(limit==36)Assert.AreEqual(line.Cars-2,present);
                previous=present;
            }
        }

        [Test]
        public void FourInterchangeFleetsKeepTheirPhysicalSeatsAndClearances()
        {
            foreach(string code in new[]{"M","T","C","I"})
            {
                var line=network.Line(code);
                var trip=Board(line);
                int total=0;
                var layouts=new System.Collections.Generic.HashSet<string>();
                for(int car=0;car<line.Cars;car++)
                {
                    int riders=(int)count.Invoke(null,new object[]{line,car});
                    Assert.AreEqual(car==0 || car==line.Cars-1?2:Mathf.Abs(car*2+1-line.Cars)==1?4:3,riders);
                    total+=riders;
                    var seats=new int[riders];
                    for(int i=0;i<riders;i++)
                    {
                        string where=$"{code} coach {car} passenger {i}";
                        Vector3 place=Place(line,car,i);
                        seats[i]=Mathf.RoundToInt(100*(place.z-line.Centre(car)))+(place.x>0?2000:0);
                        Assert.AreEqual(car,line.Car(place.z),where);
                        Assert.AreEqual(.986f,Mathf.Abs(place.x),where);
                        Assert.AreEqual(0,place.y,where);
                        Assert.GreaterOrEqual(Mathf.Abs(line.DoorNear(place.z)-place.z),1.29f,where);
                        for(int j=0;j<i;j++)
                            Assert.GreaterOrEqual(Vector3.Distance(place,Place(line,car,j)),.78f,where);
                        trip.Feet=new Vector3(Mathf.Sign(place.x)*.3f,0,place.z);
                        Assert.AreNotEqual(Action.Sit,trip.Prompt,where);
                        var claim=TokyoPresence.Describe(trip);
                        claim.feet.x=Mathf.Sign(place.x)*.988f;
                        claim.seat=1;
                        Assert.IsFalse(TokyoPresence.Valid(network,claim,5),where);
                        Assert.AreEqual(place,Place(line,car,i),where);
                    }
                    // Compare occupied spots independent of rider order,
                    // rounding local distances to the nearest centimetre.
                    System.Array.Sort(seats);
                    Assert.IsTrue(layouts.Add(string.Join(",",seats)),$"{code} coach {car} repeats a layout");
                }
                Assert.AreEqual(line.Cars*3,total,code);
            }
        }

        [TestCase("M",1,2)]
        [TestCase("T",1,1)]
        [TestCase("C",2,0)]
        [TestCase("I",0,1)]
        public void FirstBayHasADistinctSilhouetteAndAnUnobstructedBenchView(string code,int left,int right)
        {
            var line=network.Line(code);
            var trip=new TokyoTrip(line,line.Index("大手町"),1);
            Assert.AreEqual(Action.Board,trip.Use());
            int car=line.Car(trip.Feet.z);
            float first=line.Centre(car)+line.Door(0);
            float second=line.Centre(car)+line.Door(1);
            int a=0,b=0;
            for(int i=0;i<4;i++)
            {
                var place=Place(line,car,i);
                if(place.z<=first || place.z>=second)continue;
                if(place.x<0)a++;
                else b++;
                // The close view starts 1.55 m from the door, angled back
                // toward the threshold on the platform side.
                if(place.x*trip.Side>0)Assert.Greater(place.z-first,2.8f,code);
            }
            Assert.AreEqual(left,a,code);
            Assert.AreEqual(right,b,code);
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
