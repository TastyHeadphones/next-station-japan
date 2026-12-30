using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class OtemachiGuideTests
    {
        const string Compass="↑↗→↘↓↙←↖";

        [TestCase("M",58f,36f,-36f)]
        [TestCase("C",105f,77f,-77f)]
        [TestCase("I",82.5f,57f,-57f)]
        [TestCase("T",105f,76f,-36f)]
        public void TrackBoardsRepeatAlongBothEdgesWithoutIntersectingStairSigns(string code,float half,
            float north,float south)
        {
            var points=new System.Collections.Generic.List<float>(OtemachiBoard.Destinations(code));
            points.Sort();
            float previous=-half;
            foreach(float z in points)
            {
                Assert.That(z,Is.InRange(-half+1,half-1));
                Assert.That(z-previous,Is.InRange(1f,28f));
                Assert.Greater(Mathf.Abs(z-(north-.88f)),1);
                Assert.Greater(Mathf.Abs(z-(south+.88f)),1);
                if(code=="C")Assert.Greater(Mathf.Abs(z+21.88f),1);
                previous=z;
            }
            Assert.That(half-previous,Is.InRange(1f,23f));
        }

        [TestCase(-72.33f)]
        [TestCase(-67.67f)]
        public void ChiyodaDoorNumberSpansAtLeastOneAndAQuarterDegreesBothWays(float door)
        {
            var boards=new System.Collections.Generic.List<float>(OtemachiBoard.Destinations("C"));
            foreach(int facing in new[]{1,-1})
                Assert.IsTrue(boards.Exists(z=>
                {
                    float forward=(z-door)*facing;
                    if(forward<=3)return false;
                    // Nominal 354 mm type on the lightbox, viewed from the platform at standing eye height.
                    const float aboveEye=2.48f+.008f-1.62f;
                    float span=Mathf.Atan2(aboveEye+.177f,forward)-Mathf.Atan2(aboveEye-.177f,forward);
                    return span*Mathf.Rad2Deg>=1.25f;
                }), $"Door {door}, facing {facing}");
        }

        [Test]
        public void UpperLineSignsHaveOneHousingAndOneArrowPerDestination()
        {
            var cases=new System.Collections.Generic.List<Bounds>();
            void CheckFace(string routes,string arrows)
            {
                Assert.That(routes.Length,Is.InRange(1,3));
                Assert.AreEqual(routes.Length,arrows.Length);
                foreach(char code in routes)Assert.That("MTCI",Does.Contain(code.ToString()));
                foreach(char arrow in arrows)Assert.That("↑→↓←",Does.Contain(arrow.ToString()));
            }
            foreach(var board in OtemachiBoard.Upper())
            {
                CheckFace(board.Routes,board.Arrows);
                if(board.BackRoutes!=null)CheckFace(board.BackRoutes,board.BackArrows);
                else Assert.IsNull(board.BackArrows);
                // Allow the full casing, raised print and camera clearance
                // of a three-line board even on the shorter housings.
                var size=Mathf.Abs(board.Yaw)==90?new Vector3(.24f,.56f,4.33f):new Vector3(4.33f,.56f,.24f);
                var housing=new Bounds(board.Origin,size);
                foreach(var other in cases)
                    Assert.IsFalse(housing.Intersects(other),$"Overlapping signs at {board.Origin} and {other.center}");
                cases.Add(housing);
            }
        }

        [TestCase(177,183,-90,"TCI","←↑↑","M","↑")]
        [TestCase(167,183,-90,"CI","↑↑","MT","↑→")]
        [TestCase(172,178,180,"T","↑","MCI","→←←")]
        [TestCase(172,126,180,"TCI","↑↑↑","M","↑")]
        [TestCase(172,64,180,"TCI","↑↑↑","M","↑")]
        [TestCase(172,8,180,"TCI","←→→","M","↑")]
        [TestCase(166,0,90,"TM","↑←","MCI","→↑↑")]
        [TestCase(178,-4,90,"T","↓","MCI","→↑↑")]
        [TestCase(44,0,90,"TM","↑↑","CI","↑↑")]
        [TestCase(91,0,90,"TM","↑↑","CI","↑↑")]
        [TestCase(138,0,90,"TM","↑↑","CI","↑↑")]
        public void BothDirectionsHaveLegibleOnwardRoutes(int x,int z,int heading,string routes,string arrows,
                                                           string returning,string reverse)
        {
            foreach(var board in OtemachiBoard.Upper())
            {
                if(board.Origin!=new Vector3(x,0,z))continue;
                float turn=Mathf.Abs(Mathf.DeltaAngle(board.Yaw,heading));
                Assert.IsTrue(turn==0||turn==180);
                bool front=turn==0;
                Assert.AreEqual(routes,front?board.Routes:board.BackRoutes);
                Assert.AreEqual(arrows,front?board.Arrows:board.BackArrows);
                Assert.AreEqual(returning,front?board.BackRoutes:board.Routes);
                Assert.AreEqual(reverse,front?board.BackArrows:board.Arrows);
                return;
            }
            Assert.Fail($"Missing B1 line board at {x}, {z}");
        }

        // Check the first sign in the line of sight. A pair of separate
        // boards can clear one another in 3D but hide each other's arrows.
        [TestCase(172,-2.6f,-90,"MCI","→↑↑")]
        [TestCase(174,0,-90,"MCI","→↑↑")]
        [TestCase(172,0,0,"M","↑")]
        [TestCase(162,0,90,"TM","↑←")]
        [TestCase(172,14,180,"TCI","←→→")]
        public void FirstSignAtDividedStairsGivesTheTurn(float x,float z,int yaw,string lines,string directions)
        {
            Vector3 eye=new(x,0,z);
            var bearing=Quaternion.Euler(0,yaw,0);
            float nearest=float.PositiveInfinity;
            string routes=null,arrows=null;
            foreach(var board in OtemachiBoard.Upper())
            {
                float angle=Mathf.Abs(Mathf.DeltaAngle(yaw,board.Yaw));
                if(angle==90)continue;
                var delta=Quaternion.Inverse(bearing)*(board.Origin-eye);
                if(delta.z<=0 || delta.z>=nearest || Mathf.Abs(delta.x)>delta.z)continue;
                nearest=delta.z;
                routes=angle==0?board.Routes:board.BackRoutes;
                arrows=angle==0?board.Arrows:board.BackArrows;
            }
            Assert.That(nearest,Is.InRange(3.5f,9f));
            Assert.AreEqual(lines,routes);
            Assert.AreEqual(directions,arrows);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PrintedRoutesEndOnTheRightDeckInBothEditions(bool demo)
        {
            var paper=Resources.Load<Texture2D>("Showa/StationPlan");
            Assert.That(paper.width,Is.EqualTo(2000));
            Assert.That(paper.height,Is.EqualTo(1100));
            var points=new System.Collections.Generic.List<Vector2>();
            foreach(var t in TransferTickets.All(new TokyoNetwork(demo)))
            {
                if(t.Ordinal>8)continue;
                var trip=new TokyoTrip(t.First,t.FirstHub,t.FirstDirection);
                var start=trip.Feet;
                var hub=trip.Hub;
                hub.TracePlan(t.Second.Code,t.SecondDirection,points);
                Assert.That(points.Count,Is.InRange(5,260),t.Id);
                Assert.That(points[0],Is.EqualTo(hub.PlanPosition));
                foreach(var p in points)
                {
                    Assert.That(p.x,Is.InRange(104f,910f),t.Id);
                    Assert.That(p.y,Is.InRange(76f,490f),t.Id);
                }
                // These bounds are read from the four coloured bars on the
                // 1000 x 550 print. The two red lines cannot be interchanged.
                var end=points[^1];
                switch(t.Second.Code)
                {
                    case "M":
                        Assert.That(end.x,Is.EqualTo(t.SecondDirection>0?618:592).Within(6));
                        Assert.That(end.y,Is.InRange(80f,176f));break;
                    case "T":
                        Assert.That(end.y,Is.EqualTo(358).Within(5));
                        Assert.That(end.x,Is.InRange(484f,895f));break;
                    case "C":
                        Assert.That(end.x,Is.EqualTo(202).Within(9));
                        Assert.That(end.y,Is.InRange(224f,391f));break;
                    case "I":
                        Assert.That(end.x,Is.EqualTo(149).Within(9));
                        Assert.That(end.y,Is.InRange(349f,488f));break;
                    default:Assert.Fail(t.Id);break;
                }
                hub.TracePlan(t.First.Code,t.FirstDirection,points);
                Assert.That(points,Is.Empty,"same platform");
                hub.TracePlan(t.Second.Code,0,points);
                Assert.That(points,Is.Empty,"bad direction");
                Assert.That(trip.Feet,Is.EqualTo(start));
            }
        }

        static int Metres(string label)
        {
            Assert.That(label,Does.EndWith(" m"));
            Assert.That(Compass.IndexOf(label[0]),Is.GreaterThanOrEqualTo(0));
            return int.Parse(label.Substring(1,label.Length-3).Trim());
        }

        [TestCase(72.33f)]
        [TestCase(67.67f)]
        public void Ticket02FollowsTheBuildingPassageAndNorthFlightToTrackFive(float door)
        {
            var ticket=TransferTickets.All(new TokyoNetwork())[1];
            var trip=new TokyoTrip(ticket.First,ticket.FirstHub,ticket.FirstDirection);
            var hub=trip.Hub;
            string Cue()=>hub.GuideTo(ticket.Second.Code,ticket.SecondDirection);
            void Walk(float x,float z)
            {
                Vector3 step=new Vector3(x,hub.Position.y,z)-hub.Position;
                trip.Yaw=Mathf.Atan2(step.x,step.z)*Mathf.Rad2Deg-hub.Bearing;
                int ticks=Mathf.CeilToInt(step.magnitude/.17f);
                for(int i=0;i<ticks;i++)trip.Walk(Vector2.up,step.magnitude/ticks);
                Assert.That(hub.Position.x,Is.EqualTo(x).Within(.04f));
                Assert.That(hub.Position.z,Is.EqualTo(z).Within(.04f));
            }

            Walk(205.88f,hub.Position.z);
            Walk(205.88f,183);
            Walk(172,183);
            Assert.AreEqual(1,hub.Level);
            Assert.AreEqual('↑',Cue()[0],"the C sign points straight ahead at the T branch");
            Assert.That(Metres(Cue()),Is.InRange(280,285));
            var path=new System.Collections.Generic.List<Vector2>();
            hub.TracePlan("C",1,path);
            Assert.That(path[1].x,Is.LessThan(path[0].x));
            Assert.That(path[1].y,Is.EqualTo(path[0].y).Within(.1f));
            Assert.That(path[^1].y,Is.EqualTo(307-.76f*75.7f).Within(.1f));
            Walk(30,183);
            Assert.AreEqual('←',Cue()[0]);
            Walk(30,96);
            Assert.AreEqual('→',Cue()[0]);
            Walk(.61f,96);
            Assert.AreEqual('←',Cue()[0]);
            Walk(.61f,75.7f);
            Assert.That(hub.OnPlatform);
            Assert.AreSame(ticket.Second,trip.Line);
            Walk(3.52f,75.7f);
            Walk(3.52f,door);
            Assert.AreEqual("0 m",Cue());
            Assert.AreEqual(5,InterchangeTrack.Number(trip.Line,trip.Index,trip.Direction));
            Assert.That(trip.DoorGap,Is.LessThan(.01f));
            Assert.AreEqual(Action.Board,trip.Prompt);
        }

        [TestCase(-90,-1,0)]
        [TestCase(180,0,1)]
        [TestCase(90,1,0)]
        public void EnlargingPlanKeepsFacingTriangleOnThePin(int heading,int dx,int dy)
        {
            var line=new TokyoNetwork().Line("M");
            var trip=new TokyoTrip(line,line.Index("大手町"),-1);
            trip.Yaw=heading-trip.Hub.Bearing;
            var centre=new Vector3(640,360,0);
            var sheet=Matrix4x4.Translate(centre)*Matrix4x4.Scale(new Vector3(1.18f,1.18f,1))*
                Matrix4x4.Translate(-centre);
            var pin=new Vector3(639,241,0); // B1 junction, away from the zoom centre.
            var rotated=trip.Hub.PlanHeading(sheet,pin);
            var marker=rotated.MultiplyPoint3x4(pin+Vector3.down*15);
            var expected=sheet.MultiplyPoint3x4(pin+new Vector3(dx,dy,0)*15);
            Assert.That(Vector3.Distance(marker,expected),Is.LessThan(.001f));
        }

        [Test]
        public void AllTicketTransfersHaveFiniteWalkingDirectionsWithoutMovingTheRider()
        {
            var network=new TokyoNetwork(false);
            foreach(var t in TransferTickets.All(network))
            {
                var trip=new TokyoTrip(t.First,t.FirstHub,t.FirstDirection);
                // A trip created at a terminal already faces the return service.
                int direction=t.First.Neighbour(t.FirstHub,t.FirstDirection)<0?-t.FirstDirection:t.FirstDirection;
                Assert.AreEqual(direction,trip.Direction,t.Id);
                Vector3 start=trip.Feet;
                string label=trip.Transfer.GuideTo(t.Second.Code,t.SecondDirection);
                if(t.Ordinal==15)Assert.That(Metres(label),Is.InRange(4,7),t.Id);
                else Assert.That(Metres(label),Is.InRange(trip.Kanda==null?10:1,900),t.Id);
                int arrow=Compass.IndexOf(label[0]);
                trip.Yaw+=90;
                string turned=trip.Transfer.GuideTo(t.Second.Code,t.SecondDirection);
                Assert.AreEqual((arrow+6)%8,Compass.IndexOf(turned[0]),t.Id);
                Assert.AreEqual(Metres(label),Metres(turned));
                Assert.AreEqual(start,trip.Feet);
                Assert.AreSame(t.First,trip.Line);
                Assert.AreEqual(direction,trip.Direction,t.Id);
            }
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void MarunouchiOppositeSideRequiresABridgeAndSouthGateShortensTheTransfer(int side)
        {
            var line=new TokyoNetwork().Line("M");
            var trip=new TokyoTrip(line,line.Index("大手町"),side);
            var guide=trip.Hub;
            Assert.AreEqual("0 m",guide.GuideTo("M",side));
            Assert.That(Metres(guide.GuideTo("M",-side)),Is.GreaterThan(45));
            int before=Metres(guide.GuideTo("T",1));
            for(int i=0;i<340;i++)
            {
                Vector2 previous=guide.PlanPosition;
                trip.Walk(Vector2.up,.17f);
                Assert.That(Vector2.Distance(previous,guide.PlanPosition),Is.LessThan(1.2f),
                    "no marker jump on either stair landing");
            }
            Assert.AreEqual(1,guide.Level);
            Assert.That(Metres(guide.GuideTo("T",1)),Is.LessThan(before-30));
        }

        [TestCase("C")]
        [TestCase("I")]
        [TestCase("T")]
        public void IslandDistinguishesTheTwoBoardingEdges(string code)
        {
            var line=new TokyoNetwork().Line(code);
            var trip=new TokyoTrip(line,line.Index("大手町"),1);
            Assert.AreEqual("0 m",trip.Hub.GuideTo(code,1));
            Assert.That(Metres(trip.Hub.GuideTo(code,-1)),Is.InRange(1,60));
            Assert.AreEqual("",trip.Hub.GuideTo("Z",1));
            Assert.AreEqual("",trip.Hub.GuideTo(code,0));
        }
    }
}
