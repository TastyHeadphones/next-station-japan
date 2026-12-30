using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class OtemachiExchangeTests
    {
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
