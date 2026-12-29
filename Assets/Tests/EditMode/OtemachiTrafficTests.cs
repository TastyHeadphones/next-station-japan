using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class OtemachiTrafficTests
    {
        readonly OtemachiTraffic flow=new();

        [Test]
        public void PlatformCircuitsFollowFiscal1980ActivityAndKeepThePassageSchedule()
        {
            // FY1980 table 79, combined activity in thousands. The first six
            // loops run M, I, T in each direction, then C north and south.
            int[] totals={25224,24919,45578,25224,24919,45578,32859,32859};
            Assert.That(flow.Routes,Is.EqualTo(totals.Length+2));
            int assigned=0;
            for(int route=0;route<flow.Routes;route++)
            {
                double seconds=flow.Duration(route);
                int walkers=0;
                // Identify each circuit by its return time. Check a second
                // point too, so a shared crossing cannot look like a loop.
                for(int i=0;i<flow.Count;i++)
                    if((flow.Sample(i,0).Site-flow.Sample(i,seconds).Site).sqrMagnitude<.000001f &&
                       (flow.Sample(i,17).Site-flow.Sample(i,seconds+17).Site).sqrMagnitude<.000001f)
                        walkers++;
                assigned+=walkers;
                int original=Mathf.CeilToInt((float)seconds/10.6f);
                Assert.That(walkers,Is.InRange(1,original),$"Circuit {route}");
                if(route>=totals.Length || totals[route]==45578)
                    Assert.That(walkers,Is.EqualTo(original),$"Tōzai or common passage {route}");
                else
                    Assert.That(walkers,Is.EqualTo(seconds/10.6*totals[route]/45578).Within(.5),
                        $"Nearest whole walker on circuit {route}");
            }
            Assert.That(assigned,Is.EqualTo(flow.Count));
        }

        [Test]
        public void PathsUseTheSameClearancesAsVisitingPlayers()
        {
            var network=new TokyoNetwork(false);
            var poses=new Pose[5];
            int i=0;
            foreach(string code in new[]{"M","M","C","I","T"})
            {
                var line=network.Line(code);
                poses[i]=TokyoPresence.Describe(new TokyoTrip(line,line.Index("大手町"),i==1?-1:1));
                i++;
            }
            int flights=0,belts=0,underpass=0;
            string failures="";
            bool[] visited=new bool[5];
            for(int route=0;route<flow.Routes;route++)
            {
                int bad=0;string first="";
                for(double time=0;time<flow.Duration(route);time+=.033)
                {
                    var step=flow.Trace(route,time);
                    bool ok=false;
                    for(i=0;i<poses.Length;i++)
                    {
                        poses[i].feet=step.Site;
                        if(!OtemachiWalk.ValidWalker(network,poses[i]))continue;
                        if(step.Ground==OtemachiTraffic.Surface.Steps && (step.Site.y>.05f || step.Site.y< -1.2f))visited[i]=true;
                        ok=true;
                        break;
                    }
                    if(!ok && bad++==0)first=$"{time:F2}s at {step.Site:F3}";
                    if(step.Ground==OtemachiTraffic.Surface.Belt)belts++;
                    if(step.Ground==OtemachiTraffic.Surface.Steps)flights++;
                    if(step.Site.x>245 && step.Site.x<264 && step.Site.y<-.8f && step.Site.y>-1)underpass++;
                }
                if(bad>0)failures+=$"Route {route} strays from walkable space at {first} ({bad} samples) | ";
            }
            Assert.That(failures,Is.Empty);
            Assert.That(flights,Is.GreaterThan(1000));
            Assert.That(belts,Is.GreaterThan(200));
            Assert.That(underpass,Is.GreaterThan(100));
            Assert.That(visited,Is.All.True);
        }

        [Test]
        public void NoWarpAtTheLoopOrAcrossTheHalfLanding()
        {
            for(int route=0;route<flow.Routes;route++)
            {
                var d=flow.Duration(route);
                var prior=flow.Trace(route,-.05).Site;
                for(double time=0;time<d+.12;time+=.05)
                {
                    var now=flow.Trace(route,time);
                    if((now.Site-prior).magnitude>.071f)Assert.Fail($"Jump on circuit {route} near {time}");
                    prior=now.Site;
                    if(now.Ground==OtemachiTraffic.Surface.Belt)
                        Assert.That(now.Speed,Is.EqualTo(.48f));
                    if(now.Ground==OtemachiTraffic.Surface.Steps)
                        Assert.That(Mathf.Abs(now.Riser),Is.InRange(.159f,.166f));
                }
                Assert.That((flow.Trace(route,0).Site-flow.Trace(route,d).Site).magnitude,Is.LessThan(.001f));
            }
        }

        [Test]
        public void LateArrivalAtSameClockGetsTheSamePedestrians()
        {
            var guest=new OtemachiTraffic();
            Assert.That(guest.Count,Is.EqualTo(flow.Count));
            for(int i=0;i<flow.Count;i++)
            {
                var host=flow.Sample(i,86401.25);
                flow.Sample(i,0);
                var remote=guest.Sample(i,86401.25);
                Assert.That(host.Site,Is.EqualTo(remote.Site));
                Assert.That(host.Yaw,Is.EqualTo(remote.Yaw));
            }
        }
    }
}
