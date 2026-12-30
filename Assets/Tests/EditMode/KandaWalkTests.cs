using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class KandaWalkTests
    {
        const double Now=780;
        const string Station="御茶ノ水",Compass="↑↗→↘↓↙←↖";
        TokyoNetwork network;

        [SetUp]
        public void SetUp()=>network=new TokyoNetwork(false);

        [TestCase(1,1)] [TestCase(1,-1)] [TestCase(-1,1)] [TestCase(-1,-1)]
        public void BridgeArrowsPointAcrossTheTracksAndNamesMatchBothTimetables(int island,int end)
        {
            var board=KandaWalk.BridgeSign(island,end);
            Assert.AreEqual(island>0?1:3,board.first);
            Assert.AreEqual(board.first+1,board.second);
            var across=Quaternion.Euler(0,end>0?0:180,0)*(Vector3.right*board.arrow);
            Assert.That(across.x*island,Is.GreaterThan(.99f));
            foreach(string code in new[]{"JC","JB"})
            {
                var trip=Start(code,code=="JC"?island:-island);
                int number=KandaWalk.Number(code,trip.Direction);
                Assert.That(number==board.first||number==board.second);
                var stop=KandaWalk.TrackDestination(number);
                Assert.AreEqual(trip.Next.Name,stop.name);
                Assert.AreEqual(trip.Next.Roman,stop.roman);
            }
        }

        TokyoTrip Start(string code,int sign)
        {
            var line=network.Line(code);
            return new TokyoTrip(line,line.Index(Station),sign);
        }

        Pose At(string code,int sign,float x,float y,float z)
        {
            var p=TokyoPresence.Describe(Start(code,sign));
            p.feet=new(x,y,z);
            p.yaw=291.75f;
            return p;
        }

        static void Close(Vector3 actual,Vector3 expected,float epsilon=.004f)=>
            Assert.That(Vector3.Distance(actual,expected),Is.LessThan(epsilon),$"{actual} expected {expected}");

        // Take short forward steps from the active rail camera. A change of
        // axis must preserve both the world bearing and each intermediate pose.
        void Leg(TokyoTrip t,float x,float y,float z)
        {
            var walk=t.Kanda;
            var delta=new Vector3(x,0,z)-walk.Position;
            delta.y=0;
            int steps=Mathf.CeilToInt(delta.magnitude/.16f);
            float heading=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            t.Yaw=heading-walk.Bearing;
            for(int i=0;i<steps;i++)
            {
                var before=walk.Position;
                t.Walk(Vector2.up,delta.magnitude/steps);
                var p=TokyoPresence.Describe(t);
                if(t.Riding || !TokyoPresence.Valid(network,p,Now) ||
                    Mathf.Abs(Mathf.DeltaAngle(p.yaw,heading))>.02f ||
                    Vector3.Distance(before,p.feet)>.182f)
                    Assert.Fail($"Invalid step on {t.Line.Code} at {p.feet:F4} from {before:F4}, heading {p.yaw}");
            }
            Assert.That(t.Kanda,Is.SameAs(walk));
            Close(walk.Position,new(x,y,z),.012f);
        }

        [TestCase("JC",1,1,14.68f,"神田","四ツ谷")]
        [TestCase("JB",-1,2,1.84f,"秋葉原","水道橋")]
        [TestCase("JB",1,3,-1.84f,"水道橋","秋葉原")]
        [TestCase("JC",-1,4,-14.68f,"四ツ谷","神田")]
        public void EveryApproachAlightsOnTheCorrectEdgeAndCanReboard(
            string code,int sign,int number,float rail,string previous,string next)
        {
            var line=network.Line(code);
            var t=new TokyoTrip(line,line.Index(previous),sign);
            Assert.That(t.Next.Name,Is.EqualTo(Station));
            Assert.That(KandaRail.Present(t));
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
            Assert.That(t.Advance(t.Dwell+t.Run));
            t.Advance(4);
            Assert.That(t.Stop.Name,Is.EqualTo(Station));
            Assert.That(t.Next.Name,Is.EqualTo(next));
            Assert.That(t.Transfer,Is.SameAs(t.Kanda));
            Assert.That(KandaWalk.Number(code,sign),Is.EqualTo(number));
            Assert.That(t.Side,Is.EqualTo(rail>0?1:-1));
            Assert.That(t.Use(),Is.EqualTo(Action.Leave));
            float inward=number is 1 or 3?-1:1;
            Assert.That(t.Kanda.Position.x,Is.EqualTo(rail+2.77f*inward).Within(.001f));
            Assert.That(TokyoPresence.Valid(network,TokyoPresence.Describe(t),Now));
            t.Reverse();
            Assert.That(t.Direction,Is.EqualTo(sign));
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
            Assert.That(t.Advance(t.Dwell+t.Run));
            Assert.That(t.Kanda,Is.Null);
        }

        [TestCase("JC",1,1)]
        [TestCase("JB",-1,1)]
        [TestCase("JB",1,1)]
        [TestCase("JC",-1,1)]
        [TestCase("JC",1,-1)]
        [TestCase("JB",-1,-1)]
        [TestCase("JB",1,-1)]
        [TestCase("JC",-1,-1)]
        public void BothGalleriesConnectEitherIslandWithoutAVisitOrClockReset(string code,int sign,int end)
        {
            var t=Start(code,sign);
            t.SyncTo(Now);
            var walk=t.Kanda;
            float side=Mathf.Sign(walk.Position.x),lane=side*9.16f;
            Leg(t,walk.Position.x,0,end);
            Leg(t,lane,0,end);
            Leg(t,lane,0,63*end);
            Leg(t,lane,2,68*end);
            Assert.That(t.InPassage && !walk.OnPlatform && !t.AtStairs);
            Assert.That(t.Use(),Is.EqualTo(Action.None));
            Leg(t,lane,4,75*end);
            Leg(t,0,4,75*end);
            Assert.That(walk.Level,Is.EqualTo(2));
            Assert.That(t.Use(),Is.EqualTo(Action.None));
            Leg(t,-lane,4,75*end);
            Leg(t,-lane,2,68*end);
            Assert.That(t.Direction,Is.EqualTo(-sign));
            Leg(t,-lane,0,end);
            Assert.That(walk.Level,Is.EqualTo(1));
            Assert.That(t.InPassage,Is.False);
            string target=code=="JC"?"JB":"JC";
            Leg(t,-side*(target=="JB"?5.23f:11.51f),0,end);
            Assert.That(t.Line.Code,Is.EqualTo(target));
            Assert.That(t.Direction,Is.EqualTo(sign));
            Assert.That(t.PlatformDirection,Is.EqualTo(sign));
            Assert.That(t.Stop.Name,Is.EqualTo(Station));
            Assert.That(t.Shared);
            var reference=Start(target,sign);
            reference.SyncTo(Now);
            Assert.That(t.Time,Is.EqualTo(reference.Time).Within(.001f));
            Assert.That(t.TrainZ,Is.EqualTo(reference.TrainZ).Within(.005f));
            Assert.That(t.RunStart,Is.EqualTo(reference.RunStart).Within(.001));
            t.SyncTo(t.Line.Timetable.Offset(t.Index,sign)+5);
            Leg(t,walk.Position.x,0,end*3);
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void CentreAislePreservesTrackUntilTheOppositeEdgeAndKeepsOfflineTime(int side)
        {
            var t=Start("JC",side);
            t.Advance(6);
            Leg(t,t.Kanda.Position.x,0,2);
            Leg(t,side*6.51f,0,2);
            Assert.That(t.Line.Code,Is.EqualTo("JC"));
            Leg(t,side*6.3f,0,2);
            Assert.That(t.Line.Code,Is.EqualTo("JB"));
            Assert.That(t.Direction,Is.EqualTo(-side));
            Assert.That(t.Time,Is.EqualTo(Mathf.Repeat(11+side*24,114)).Within(.002f));
            t.Advance(3);
            Leg(t,side*9.98f,0,2);
            Assert.That(t.Line.Code,Is.EqualTo("JB"));
            Leg(t,side*10.18f,0,2);
            Assert.That(t.Line.Code,Is.EqualTo("JC"));
            Assert.That(t.Direction,Is.EqualTo(side));
            Assert.That(t.Time,Is.EqualTo(14).Within(.002f));
        }

        [TestCase(1,1)]
        [TestCase(-1,-1)]
        public void LargeInputsStopAtPostStairCasingHandrailAndGalleryBoundaries(int side,int end)
        {
            var t=Start("JC",side);
            t.Advance(39); // No open doors while testing the deck boundaries.
            var walk=t.Kanda;
            void Push(float dx,float dz)
            {
                t.Yaw=Mathf.Atan2(side*dx,end*dz)*Mathf.Rad2Deg-walk.Bearing;
                t.Walk(Vector2.up,new Vector2(dx,dz).magnitude);
                Assert.That(TokyoPresence.Valid(network,TokyoPresence.Describe(t),Now));
            }
            Leg(t,walk.Position.x,0,0);
            Push(-12,0);
            Assert.That(Mathf.Abs(walk.Position.x),Is.InRange(8.74f,8.86f));
            Push(9,0);
            Assert.That(Mathf.Abs(walk.Position.x),Is.InRange(12.64f,12.741f));
            Leg(t,side*11,0,68*end);
            Push(-8,0);
            Assert.That(Mathf.Abs(walk.Position.x),Is.InRange(10.009f,10.11f));
            Assert.That(walk.OnPlatform);
            Leg(t,side*11,0,68*end);
            Push(0,60);
            Assert.That(Mathf.Abs(walk.Position.z),Is.InRange(103.15f,103.251f));
            Leg(t,side*11,0,63*end);
            Leg(t,side*9,0,63*end);
            Leg(t,side*9,2,68*end);
            Push(7,0);
            Assert.That(Mathf.Abs(walk.Position.x),Is.InRange(9.34f,9.441f));
            Assert.That(walk.Position.y,Is.EqualTo(2).Within(.005f));
            Leg(t,side*9,2,68*end);
            Leg(t,side*9,4,75*end);
            Leg(t,0,4,75*end);
            Push(0,-30);
            Assert.That(Mathf.Abs(walk.Position.z),Is.InRange(72.649f,72.75f));
            Push(0,30);
            Assert.That(Mathf.Abs(walk.Position.z),Is.InRange(79.8f,79.901f));
            Push(20,0);
            Assert.That(Mathf.Abs(walk.Position.x),Is.InRange(12.5f,12.601f));
        }

        [TestCase("JC",1,9.43f,2,68)]
        [TestCase("JC",-1,-9.43f,2,-68)]
        [TestCase("JB",1,-7.09f,3,70)]
        [TestCase("JB",-1,7.09f,1,-66)]
        [TestCase("JC",-1,12.55f,4,79.82f)]
        [TestCase("JB",1,0,4,-72.7f)]
        [TestCase("JC",1,11.5f,0,103.22f)]
        [TestCase("JB",-1,5.3f,0,-1)]
        public void MeetingPreservesTheRemoteTreadAndClearsBothHandrails(string code,int sign,float x,float y,float z)
        {
            var p=At(code,sign,x,y,z);
            Assert.That(TokyoPresence.Valid(network,p,Now));
            var t=Start(code,sign);
            t.SyncTo(Now);
            Assert.That(t.Kanda.Meet(p));
            var after=TokyoPresence.Describe(t);
            Assert.That(TokyoPresence.Valid(network,after,Now));
            Assert.That(TokyoPresence.Nearby(network,after,p,Now));
            Assert.That(Vector3.Distance(after.feet,p.feet),Is.InRange(.6f,1.1f));
            Assert.That(after.feet.y,Is.EqualTo(y).Within(.001f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(after.yaw,p.yaw)),Is.LessThan(.001f));
            Assert.That(after.direction,Is.EqualTo(p.direction));
            Assert.That(after.route,Is.EqualTo(p.route));
        }

        [TestCase("JC",1,5,0,1)]           // stale rapid after switching edges
        [TestCase("JB",-1,11,0,1)]         // stale local
        [TestCase("JC",1,-11,0,1)]         // wrong island
        [TestCase("JB",1,5,0,1)]
        [TestCase("JC",-1,-8.26f,0,54)]    // post
        [TestCase("JC",1,13,0,2)]          // platform lip
        [TestCase("JB",-1,1.84f,0,2)]      // track
        [TestCase("JC",1,11,0,-103.5f)]    // end barrier
        [TestCase("JB",1,-8.5f,0,69)]      // under staircase
        [TestCase("JC",1,8,2.3f,-68)]      // floating over step
        [TestCase("JC",1,9.6f,2,68)]       // handrail
        [TestCase("JB",1,-8,4.2f,74)]      // above gallery
        [TestCase("JC",-1,0,4,72.3f)]      // gallery window
        [TestCase("JC",1,12.7f,4,75)]
        [TestCase("JB",1,0,4,-80.2f)]
        [TestCase("JC",1,0,0,75)]          // between islands
        public void RejectUnreachablePosesWithoutMovingTheGuest(string code,int sign,float x,float y,float z)
        {
            var t=Start(code,sign);
            var before=TokyoPresence.Describe(t);
            var p=At(code,sign,x,y,z);
            Assert.That(TokyoPresence.Valid(network,p,Now),Is.False);
            Assert.That(t.Kanda.Meet(p),Is.False);
            Assert.That(TokyoPresence.Describe(t),Is.EqualTo(before));
        }

        [Test]
        public void BadPoseMetadataAndWrongMeetingFrameDoNotMoveTheGuest()
        {
            var t=Start("JC",1);
            var before=TokyoPresence.Describe(t);
            void Reject(Pose pose)
            {
                Assert.That(TokyoPresence.Valid(network,pose,Now),Is.False);
                Assert.That(t.Kanda.Meet(pose),Is.False);
                Assert.That(TokyoPresence.Describe(t),Is.EqualTo(before));
            }
            var p=before;p.feet.x=float.NaN;Reject(p);
            p=before;p.yaw=float.PositiveInfinity;Reject(p);
            p=before;p.yaw=float.MaxValue;Reject(p);
            p=before;p.arrival=double.NaN;Reject(p);
            p=before;p.route=0;Reject(p);
            p=before;p.direction=0;Reject(p);
            p=before;p.seat=1;Reject(p);
            p=before;p.stop=ushort.MaxValue;Reject(p);
            p=At("JB",-1,8.5f,0,1);
            Assert.That(TokyoPresence.Valid(network,p,Now));
            Assert.That(t.Kanda.Meet(p),Is.False);
            Assert.That(TokyoPresence.Describe(t),Is.EqualTo(before));
        }

        [TestCase("JC",1)]
        [TestCase("JB",-1)]
        [TestCase("JB",1)]
        [TestCase("JC",-1)]
        public void TrackFrameMatchesTheRailsAndRiderProximity(string code,int sign)
        {
            var t=Start(code,sign);
            var walk=t.Kanda;
            Assert.That(t.Half,Is.EqualTo(104));
            Assert.That(t.Width,Is.EqualTo(9.6f).Within(.001f));
            Assert.That(Mathf.Abs(KandaWalk.Rail(code,sign))-KandaWalk.Island,
                Is.EqualTo((code=="JC"?1:-1)*(t.Width*.5f+1.62f)).Within(.001f));
            foreach(float z in new[]{-103f,-25f,0,72f,103f})
            {
                var center=KandaRail.Site(code,sign,z);
                Close(center,KandaWalk.Site(code,sign,new Vector3(0,0,z)));
                Close(walk.Local(center),new(0,0,z));
                Assert.That(KandaRail.Yaw(code,z),Is.EqualTo(walk.Bearing));
            }
            double now=t.Line.Timetable.Offset(t.Index,sign)+5;
            t.SyncTo(now);
            Assert.That(t.Use(),Is.EqualTo(Action.Board));
            var rider=TokyoPresence.Describe(t);
            Assert.That(TokyoPresence.Valid(network,rider,now));
            Assert.That(t.Use(),Is.EqualTo(Action.Leave));
            var walker=TokyoPresence.Describe(t);
            Assert.That(TokyoPresence.Valid(network,walker,now));
            Assert.That(TokyoPresence.Nearby(network,rider,walker,now));
            Assert.That(TokyoPresence.Nearby(network,walker,rider,now));
            Assert.That(TokyoPresence.Nearby(network,walker,rider,now+32),Is.False);
            walker.feet.z+=14;
            Assert.That(TokyoPresence.Nearby(network,rider,walker,now),Is.False);
        }

        [Test]
        public void BothNationalFramesShareSpaceButTheSubwayHasNoWalkableLink()
        {
            var a=At("JC",1,10.9f,0,-2);
            var b=At("JB",-1,6,0,-2);
            var c=At("JC",-1,-11,0,-2);
            Assert.That(TokyoPresence.Visible(network,a,b));
            Assert.That(TokyoPresence.Nearby(network,a,b,Now));
            Assert.That(TokyoPresence.Visible(network,a,c));
            Assert.That(TokyoPresence.Nearby(network,a,c,Now),Is.False);
            var m=Start("M",1);
            var p=TokyoPresence.Describe(m);
            Assert.That(m.Kanda,Is.Null);
            Assert.That(TokyoPresence.River(network,p),Is.False);
            Assert.That(TokyoPresence.Visible(network,a,p),Is.False);
            Assert.That(new TokyoNetwork(true).Line("JC"),Is.Null);
            Assert.That(KandaRail.Site("M",1,KandaRail.North).x,Is.EqualTo(-55));
            Assert.That(KandaRail.Site("M",1,KandaRail.South).x,Is.EqualTo(-18));
            Assert.That(KandaRail.MetroY,Is.GreaterThan(KandaRail.WaterY));
            foreach(float d in new[]{145f,168f,215f,301f})
            {
                var right=KandaRail.Site("JB",-1,d);
                var left=KandaRail.Site("JB",1,d);
                Assert.That(Vector3.Distance(right,left),Is.EqualTo(3.68f).Within(.001f));
                var tangent=KandaRail.Local(d+.5f)-KandaRail.Local(d-.5f);
                tangent.y=0;
                Close(tangent.normalized,Quaternion.Euler(0,KandaRail.Yaw("JB",d),0)*Vector3.forward);
            }
        }

        [TestCase("JC",1)]
        [TestCase("JB",1)]
        public void ShoulderCameraRespectsObstaclesAndKeepsBothGalleryHalves(string code,int sign)
        {
            var t=Start(code,sign);
            var w=t.Kanda;
            float side=Mathf.Sign(w.Position.x);
            Vector3 CameraSite(float x,float y,float z)
            {
                var prior=t.Feet;
                var eye=w.Camera(w.Local(new(x,y,z)));
                Assert.That(t.Feet,Is.EqualTo(prior));
                return KandaWalk.Site(t.Line.Code,t.Direction,eye);
            }
            Leg(t,w.Position.x,0,0);
            float dx=side*(code=="JC"?1:-1);
            Leg(t,side*8.26f+dx,0,0);
            var post=CameraSite(side*8.26f-dx,2,0);
            Assert.That((post.x-side*8.26f)*dx,Is.InRange(.48f,.59f));
            Leg(t,side*8.26f+dx,0,62);
            Leg(t,side*8.26f,0,63);
            Leg(t,side*8.26f,2,68);
            var stair=CameraSite(side*10.4f,4,68);
            Assert.That(Mathf.Abs(stair.x),Is.InRange(9.35f,9.45f));
            Leg(t,side*8.26f,4,75);
            Leg(t,0,4,75);
            Close(CameraSite(-2,6,75),new(-2,6,75));
            Close(CameraSite(2,6,75),new(2,6,75));
            Assert.That(CameraSite(0,6,71).z,Is.InRange(72.64f,72.74f));
            Assert.That(CameraSite(0,6.6f,75).y,Is.LessThan(6.1f));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void TicketGuideClearsTheColumnRowAndUsesCompassThenMetres(int sign)
        {
            var t=Start("JB",sign);
            var w=t.Kanda;
            Leg(t,w.Position.x,0,0);
            t.Yaw=0;
            string first=w.GuideTo("JC",-sign);
            Assert.That(first,Does.Match("^[↑↗→↘↓↙←↖] [1-9][0-9]* m$"));
            // The final step can leave a few microns of either sign at Z=0.
            Assert.That("↑↓".IndexOf(first[0]),Is.GreaterThanOrEqualTo(0));
            Assert.That(w.GuideTo("M",1),Is.Empty);
            Assert.That(w.GuideTo("JB",0),Is.Empty);
            for(int j=0;j<80;j++)
            {
                var label=w.GuideTo("JC",-sign);
                if(label=="0 m")break;
                int arrow=Compass.IndexOf(label[0]);
                Assert.That(arrow,Is.GreaterThanOrEqualTo(0));
                float angle=arrow*Mathf.PI/4;
                t.Walk(new Vector2(Mathf.Sin(angle),Mathf.Cos(angle)),.16f);
            }
            Assert.That(t.Line.Code,Is.EqualTo("JC"));
            Assert.That(t.Direction,Is.EqualTo(-sign));
            Assert.That(w.GuideTo("JC",-sign),Is.EqualTo("0 m"));
            Assert.That(TokyoPresence.Valid(network,TokyoPresence.Describe(t),Now));
        }
    }
}
