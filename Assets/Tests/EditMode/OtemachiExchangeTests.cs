using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class OtemachiExchangeTests
    {
        [TestCase("M")] [TestCase("T")] [TestCase("C")] [TestCase("I")]
        public void AlightersEaseOutOfTheVestibuleAndIntoTheQueueWithoutRestartingTheirStride(string code)
        {
            var line=new TokyoNetwork(true).Line(code);
            const int hz=120;
            foreach(int direction in new[]{-1,1})
            for(int lane=0;lane<4;lane++)
            {
                var route=new OtemachiTraffic.Exchange(line,direction,lane);
                double interval=line.Timetable.Interval;
                float pace=lane<2?1.27f:1.42f;
                string where=$"{code} direction {direction} lane {lane}";
                Assert.Greater(route.AlightAt,2.3,where);
                var waiting=route.At(route.AlightAt-.01,interval,0);
                var first=route.At(route.AlightAt,interval,0);
                Assert.AreEqual(0,first.Speed,where);
                Assert.AreEqual(waiting.Site,first.Site,where);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(first.Yaw,waiting.Yaw)),.001f,where);
                // The new weight shift cannot delay the actual sill crossing
                // or move an alighter into the nearer waiting group.
                double original=2.75+lane*.74+(direction==1?0:.42);
                var overGap=route.At(original+.87/pace,interval,0);
                Assert.AreEqual(.87f,Vector3.Distance(overGap.Site,waiting.Site),.0001f,where);
                Assert.AreEqual(pace,overGap.Speed,where);
                foreach(bool stop in new[]{false,true})
                {
                    // Include the first right-angle turn after the door and
                    // the last short return leg on a Marunouchi platform.
                    double start=stop?route.QueueAt-1:route.AlightAt;
                    var prior=route.At(start,interval,0);
                    int frames=(stop?1:3)*hz;
                    for(int frame=1;frame<=frames;frame++)
                    {
                        double now=frame==frames && stop?route.QueueAt:start+(double)frame/hz;
                        var p=route.At(now,interval,0);
                        if(Mathf.Abs(p.Speed-prior.Speed)>.044f)
                            Assert.Fail($"Instant change of gait at {now:F4} in {where}");
                        if(!stop || frame<frames)
                        {
                            float advance=(p.Speed+prior.Speed)*.5f/hz;
                            if(!p.Alighting || p.CadenceSpeed!=pace || Mathf.Abs(p.Along-prior.Along-advance)>.00005f)
                                Assert.Fail($"Footfall discontinuity at {now:F4} in {where}");
                        }
                        else
                        {
                            Assert.IsFalse(p.Alighting,where);
                            Assert.AreEqual(0,p.Speed,where);
                            Assert.Less(Vector3.Distance(p.Site,prior.Site),.0001f,where);
                            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(p.Yaw,prior.Yaw)),.001f,where);
                        }
                        prior=p;
                    }
                }
                var board=route.At(interval+route.BoardAt+.5,interval,0);
                Assert.IsFalse(board.Alighting,where);
                Assert.Greater(board.BoardStep,0,where);
            }
        }

        [TestCase("M",1)] [TestCase("M",-1)]
        [TestCase("T",1)] [TestCase("T",-1)]
        [TestCase("C",1)] [TestCase("C",-1)]
        [TestCase("I",1)] [TestCase("I",-1)]
        public void AlightersClearEveryWaitingGroupDuringTheCall(string code,int direction)
        {
            var line=new TokyoNetwork(true).Line(code);
            var trip=new TokyoTrip(line,line.Index("大手町"),direction);
            var routes=new OtemachiTraffic.Exchange[4];
            for(int k=0;k<routes.Length;k++)routes[k]=new(line,direction,k);
            // Sample both generations, exactly as SampleDoors does before
            // visibility, distance or the crowd setting can drop a walker.
            const int hz=120;
            var current=new Vector3[8];
            foreach(double interval in new[]{126d,line.Timetable.Interval})
            {
                float closest=float.MaxValue,peak=0;
                int first=0,second=0,at=0;
                for(int frame=0;frame<=trip.Dwell*hz;frame++)
                {
                    double t=(double)frame/hz;
                    for(int i=0;i<current.Length;i++)
                    {
                        var route=routes[i/2];
                        var walker=route.At(t+(i%2)*interval,interval,0);
                        if(frame>0)peak=Mathf.Max(peak,Vector3.Distance(current[i],walker.Site)*hz);
                        current[i]=walker.Site;
                        for(int j=0;j<i;j++)
                        {
                            float d=(walker.Site-current[j]).sqrMagnitude;
                            if(d>=closest)continue;
                            closest=d;first=j;second=i;at=frame;
                        }
                    }
                }
                // At 1.42 m/s per walker the relative travel over half a
                // sample is under 12 mm. Leave clearance at every sample.
                float gap=Mathf.Sqrt(closest);
                string details=$"{code} {direction} interval={interval:F3} slots={first},{second} "+
                    $"time={(double)at/hz:F3} min={gap:F4}m peak={peak:F4}m/s";
                TestContext.WriteLine(details);
                Assert.That(gap,Is.GreaterThanOrEqualTo(.73f),details);
                Assert.That(peak,Is.InRange(1.41f,1.43f),details);
            }
        }

        [Test]
        public void ChiyodaAlighterPassesTheNearQueueOnTheStationSide()
        {
            var line=new TokyoNetwork(true).Line("C");
            var near=new OtemachiTraffic.Exchange(line,1,0);
            var far=new OtemachiTraffic.Exchange(line,1,2);
            const double time=11.233,interval=126;
            var waiting=near.At(interval+time,interval,0);
            var leaving=far.At(time,interval,0);
            Assert.That(Vector3.Distance(waiting.Site,leaving.Site),Is.GreaterThan(1.2f));
            // The C island centre is at site X=0. A passing passenger
            // must stay behind the queue rather than at the platform edge.
            Assert.That(waiting.Site.x-leaving.Site.x,Is.EqualTo(.75f).Within(.001f));
            Assert.AreEqual(0,waiting.Speed);
            Assert.AreEqual(1.42f,leaving.Speed);
            far.At(91,interval,0);
            Assert.AreEqual(leaving.Site,far.At(time,interval,0).Site);
        }

        [TestCase("M")] [TestCase("T")] [TestCase("C")] [TestCase("I")]
        public void BoardersAccelerateFromRestAndClearTheDoorBeforeTurning(string code)
        {
            var line=new TokyoNetwork(true).Line(code);
            const double interval=126;
            foreach(int direction in new[]{-1,1})
            for(int lane=0;lane<4;lane++)
            {
                var route=new OtemachiTraffic.Exchange(line,direction,lane);
                var last=route.At(interval+route.BoardAt-.8,interval,0);
                float distance=0,peak=0;
                for(double t=route.BoardAt-.8;t<route.InsideAt+1.6;t+=1.0/60)
                {
                    var p=route.At(interval+t,interval,0);
                    var ds=Vector3.Distance(last.Site,p.Site);
                    distance+=ds;
                    peak=Mathf.Max(peak,p.Speed);
                    if(Mathf.Abs(Mathf.DeltaAngle(last.Yaw,p.Yaw))>4.1f || Mathf.Abs(p.Speed-last.Speed)>.08f)
                        Assert.Fail($"Discontinuity in lane {lane} at {t:F3}");
                    if(p.CadenceSpeed>0 && Mathf.Abs(distance-p.Along)>.001f)
                        Assert.Fail($"Stride drift at {t:F3}");
                    if(t>route.InsideAt+.02 && (ds>.0001f || p.Speed!=0))
                        Assert.Fail("Turn drifted outside its stance");
                    last=p;
                }
                Assert.That(peak,Is.InRange(1.1f,1.3f));
                Assert.That(distance,Is.InRange(2.6f,3.1f));
                Assert.That(last.Pivot,Is.Zero);
            }
        }

        [TestCase("M",1)] [TestCase("M",-1)]
        [TestCase("T",1)] [TestCase("T",-1)]
        [TestCase("C",1)] [TestCase("C",-1)]
        [TestCase("I",1)] [TestCase("I",-1)]
        public void DoorToGateAndBack(string code,int direction)
        {
            var network=new TokyoNetwork(true);
            var line=network.Line(code);
            var trip=new TokyoTrip(line,line.Index("大手町"),direction);
            var pose=TokyoPresence.Describe(trip);
            float side=trip.Side;
            var right=Quaternion.Euler(0,trip.Hub.Bearing,0)*Vector3.right;
            var forward=Quaternion.Euler(0,trip.Hub.Bearing,0)*Vector3.forward;
            var origin=trip.Hub.Position-right*trip.Feet.x-forward*trip.Feet.z;
            double period=line.Timetable.Interval;
            for(int lane=0;lane<4;lane++)
            {
                var passenger=new OtemachiTraffic.Exchange(line,direction,lane);
                Assert.That(passenger.QueueAt,Is.LessThan(period));
                Assert.That(passenger.InsideAt,Is.LessThan(trip.Dwell-3));
                int crossings=0;
                bool inside=true,gate=false;
                var previous=passenger.At(-.01,period,0).Site;
                for(double t=0;t<period+trip.Dwell;t+=.035)
                {
                    var p=passenger.At(t,period,0);
                    if((p.Site-previous).magnitude>.055f)Assert.Fail($"Teleport in lane {lane} at {t:F2}s");
                    previous=p.Site;
                    var delta=p.Site-origin;
                    float width=Vector3.Dot(right,delta)*side;
                    if(delta.y>5.26f)gate=true;
                    if(delta.y<.01f && width<1.9f)
                    {
                        if(Mathf.Abs(Vector3.Dot(forward,delta)-passenger.Door)>.01f)
                            Assert.Fail($"Missed door on lane {lane} at {t:F2}s");
                        if(width>1.10f && (t%period<2.3 || t%period>trip.Dwell-3))
                            Assert.Fail($"Entered a closed car on lane {lane} at {t:F2}s");
                        if(!inside)crossings++;
                        inside=true;
                    }
                    else
                    {
                        if(inside)crossings++;
                        inside=false;
                        pose.feet=p.Site;
                        if(!OtemachiWalk.ValidWalker(network,pose))
                            Assert.Fail($"Lane {lane} at {t:F2}s hits an obstacle at {p.Site:F3}");
                    }
                }
                Assert.That(crossings,Is.EqualTo(2));
                Assert.That(gate,Is.True);
                Assert.That(inside,Is.True);
                Assert.That((passenger.At(-7,period,5).Site-previous-forward*5).magnitude,Is.LessThan(.001f));
            }
        }
    }
}
