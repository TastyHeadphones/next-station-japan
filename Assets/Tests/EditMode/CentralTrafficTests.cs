using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public class CentralTrafficTests
    {
        [Test]
        public void TwoWayTrafficPassesTheGatesAndStaysClearOfWallsAndOtherPeople()
        {
            var network=new TokyoNetwork(false);
            var m=network.Line("M");
            var jo=network.Line("JO");
            var last=new Vector3[CentralTraffic.Capacity];
            bool up=false,down=false,lower=false;
            int gaps=0;
            for(int frame=0;frame<=7200;frame++)
            {
                double time=frame/30d;
                for(int i=0;i<last.Length;i++)
                {
                    var w=CentralTraffic.Sample(i,time);
                    var p=w.Feet;
                    if(frame>0 && Vector3.Distance(last[i],p)>.06f)
                        Assert.Fail($"Discontinuity in route {i} at {time:F4}. {last[i]:F4} to {p:F4}");
                    for(int j=0;j<i;j++)
                        if(Vector3.SqrMagnitude(last[j]-p)<.67f*.67f)
                            Assert.Fail($"Routes {i} and {j} overlap at {time:F4}. {p:F4} and {last[j]:F4}");
                    last[i]=p;
                    if(w.OnBelt)
                    {
                        up|=w.Yaw==0;
                        down|=w.Yaw==180;
                        p.y=(p.z-46)*.5f; // player uses a smooth ramp
                    }
                    lower|=p.z<12;
                    if(Mathf.Abs(p.x+44)<.4f)gaps|=1<<Mathf.RoundToInt((p.z-52)/1.18f+1.5f);
                    var line=p.z>=32?m:jo;
                    var pose=new Pose{feet=p,yaw=w.Yaw,seat=-1,stop=(ushort)line.Index("東京"),
                        direction=(sbyte)(p.x>-60?-1:1)};
                    if(!CentralWalk.ValidWalker(line,pose))
                        Assert.Fail($"Outside station footprint on route {i} at {time:F4}. {p:F4}");
                }
            }
            Assert.IsTrue(up && down && lower);
            Assert.AreEqual(15,gaps);
        }

        [Test]
        public void SolesStayCentredOnMovingTreadsEvenAfterManyCycles()
        {
            int checks=0;
            foreach(double start in new[]{0,839999.4})
            for(int k=0;k<800;k++)
            {
                double seconds=start+k*.31;
                var w=CentralTraffic.Sample(0,seconds);
                if(!w.OnBelt || w.Feet.z is <18.45f or >45.55f)continue;
                float hand=w.Yaw==0?1:-1;
                float offset=Mathf.Repeat((float)(seconds%5)*.48f*hand,.4f);
                int n=Mathf.RoundToInt((w.Feet.z-18-offset)/.4f-.5f);
                Assert.That(w.Feet.z,Is.EqualTo(18+(n+.5f)*.4f+offset).Within(.0001f));
                Assert.That(w.Feet.y,Is.EqualTo(-14+(n+1)*.2f+offset*.5f).Within(.0001f));
                checks++;
            }
            Assert.Greater(checks,700);
        }
    }
}
