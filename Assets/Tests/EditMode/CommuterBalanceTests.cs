using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    // Sample the rig at specified distances, independent of the Editor's
    // frame clock. Use a private set of generated clothes, never a live scene.
    public sealed class CommuterBalanceTests
    {
        static readonly FieldInfo wardrobe=typeof(Geometry).GetField("Tailor",BindingFlags.NonPublic|BindingFlags.Static);
        static readonly MethodInfo along=typeof(Commuter).GetMethod("PoseAlong",BindingFlags.NonPublic|BindingFlags.Instance);
        object original;
        GameObject root;
        Commuter person;
        Transform hips;
        readonly MaterialPropertyBlock shoe=new();

        [SetUp]
        public void Create()
        {
            original=wardrobe.GetValue(null);
            wardrobe.SetValue(null,System.Activator.CreateInstance(wardrobe.FieldType));
            root=new GameObject("Passenger stance");
            root.SetActive(false);
            person=new Commuter(root.transform,0x475466,0);
            hips=person.Body.Find("Hips");
        }

        [TearDown]
        public void Remove()
        {
            wardrobe.SetValue(null,original);
            if(!root)return;
            var generated=new HashSet<Object>();
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))generated.Add(f.sharedMesh);
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))generated.Add(r.sharedMaterial);
            Object.DestroyImmediate(root);
            foreach(var item in generated)if(item)Object.DestroyImmediate(item);
        }

        void Walk(float metres,double time,float blend=1,float facing=0)
            =>along.Invoke(person,new object[]{Vector3.forward*metres,0f,time,0,metres,1.2f,blend,facing});

        [TestCase(1)] [TestCase(4)] [TestCase(0)]
        public void SilkFollowsTheStrideAndSettlesAfterAPlatformTurn(int profile)
        {
            person.Dress(0x485577,profile);
            var jacket=hips.Find("Jacket").GetComponent<MeshRenderer>();
            Vector4 Read()
            {
                jacket.GetPropertyBlock(shoe);
                var v=shoe.GetVector("_Drape");
                Assert.That(v.x,Is.InRange(-1,1));
                Assert.That(v.y,Is.InRange(0,1));
                Assert.That(v.z,Is.InRange(-1,1));
                return v;
            }
            float min=1,max=-1;
            Vector4 sample=default;
            for(int i=0;i<=120;i++)
            {
                Walk(i*.02f,i/60d);
                var pose=Read();
                if(i==17)sample=pose;
                min=Mathf.Min(min,pose.x);
                max=Mathf.Max(max,pose.x);
            }
            Assert.Less(min,-.2f);
            Assert.Greater(max,.2f);
            var turn=typeof(Commuter).GetMethod("PoseTurn",BindingFlags.NonPublic|BindingFlags.Instance);
            Vector4 Turn(float t)
            {
                turn.Invoke(person,new object[]{Vector3.zero,0f,5d,0,t,0f});
                return Read();
            }
            var left=Turn(-.5f);
            var right=Turn(.5f);
            Assert.That(left.x-right.x,Is.GreaterThan(.7f));
            Assert.That(right.z-left.z,Is.GreaterThan(.7f));
            Assert.Less(Turn(1).y,right.y-.18f);
            Walk(17*.02f,17/60d);
            Assert.AreEqual(sample,Read(),"Previous turn cannot feed back into a repeated sample");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SleeveLightingUsesTheFinalUpperArmOnBothSides(bool seated)
        {
            var cloth=new MaterialPropertyBlock();
            var jacket=hips.Find("Jacket");
            for(int k=0;k<=12;k++)
            {
                if(seated)person.PoseAt(Vector3.zero,35,true,false,.1*k,3,0);
                else Walk(k*.12f,.1*k);
                int arms=0;
                foreach(Transform arm in jacket)
                {
                    if(arm.name!="Sleeve")continue;
                    arms++;
                    arm.GetComponent<MeshRenderer>().GetPropertyBlock(cloth);
                    var root=cloth.GetVector("_ArmRoot");
                    var q=cloth.GetVector("_ArmBasis");
                    var rotation=new Quaternion(q.x,q.y,q.z,q.w);
                    Assert.That(Quaternion.Angle(rotation,arm.localRotation),Is.LessThan(.1f));
                    var cap=new Vector3(.035f,-.021f,.038f);
                    var sample=(Vector3)root+rotation*cap;
                    Assert.Less(Vector3.Distance(sample,jacket.InverseTransformPoint(arm.TransformPoint(cap))),.0001f);
                    var pull=PullForSide(arm.localPosition.x);
                    Assert.AreEqual(1-pull.w,root.w,.0001f);
                }
                Assert.AreEqual(2,arms);
            }
            Vector4 PullForSide(float x)
            {
                jacket.GetComponent<MeshRenderer>().GetPropertyBlock(cloth);
                return cloth.GetVector(x<0?"_YokeL":"_YokeR");
            }
        }

        Vector3 Sole(int leg,float z=.069f)
        {
            var shin=hips.GetChild(leg+1).Find("Shin");
            shin.GetComponent<MeshRenderer>().GetPropertyBlock(shoe);
            var q=shoe.GetVector("_Ankle");
            var foot=new Quaternion(q.x,q.y,q.z,q.w);
            return shin.TransformPoint(new Vector3(0,-.364f,0)+foot*new Vector3(0,-.09f,z));
        }

        [TestCase(-1)] [TestCase(1)]
        public void TurnAtTheBenchKeepsOneWholeShoeOnTheCarFloor(int side)
        {
            var line=new TokyoNetwork(false).Line("C");
            var trip=new TokyoTrip(line,0,1);
            trip.SyncTo(line.Timetable.Offset(0,1)+5);
            Assert.AreEqual(Action.Board,trip.Use());
            var pose=typeof(Commuter).GetMethod("PoseBench",BindingFlags.NonPublic|BindingFlags.Instance);
            typeof(Commuter).GetMethod("InSaloon",BindingFlags.NonPublic|BindingFlags.Instance)
                .Invoke(person,new object[]{true});
            var car=Quaternion.Euler(0,36,0);
            foreach(int heading in new[]{0,18,90,-90,180})
            {
                trip.Yaw=heading*side;
                float centre=line.Centre(0)+(line.Door(0)+line.Door(1))*.5f;
                for(int i=0;i<18;i++)
                {
                    trip.Feet=new Vector3((heading==-90?.39f:.24f)*side,0,centre+i*.1f);
                    if(trip.Prompt==Action.Sit)break;
                }
                foreach(bool sit in new[]{true,false})
                {
                    var origin=trip.Feet;
                    float facing=trip.Yaw;
                    Assert.AreEqual(sit?Action.Sit:Action.Stand,trip.Use());
                    var move=new TokyoBenchMotion();
                    move.Begin(trip,origin,facing,true,default,Quaternion.identity);
                    int lifted=0,changes=0,toeHigh=0,heelHigh=0;
                    int steps=!sit || heading==90?4:2;
                    var planted=new bool[2];
                    var last=new Vector3[2];
                    var fixedAt=new Vector3[2];
                    for(int j=0;j<=240;j++)
                    {
                        if(move.Fold==0)
                        {
                            pose.Invoke(person,new object[]{car*move.Position,move.Facing+36,move,false});
                            // Check both ends of the actual shoe after the
                            // ankle shader transform. Keep its centre on the
                            // original 49 mm arc in both directions.
                            float beat=Mathf.Repeat(move.Step*steps,1);
                            float arc=Mathf.Sin(Mathf.PI*Mathf.Clamp01((beat-.025f)/.95f));
                            float highest=0;
                            int support=0;
                            for(int leg=0;leg<2;leg++)
                            {
                                var heel=Sole(leg,-.077f);
                                var toe=Sole(leg,.215f);
                                highest=Mathf.Max(highest,(toe.y+heel.y)*.5f);
                                float difference=toe.y-heel.y;
                                if(Mathf.Abs(difference)>.032f)Assert.Fail("Excessive ankle roll during the turn");
                                if(difference>.015f)
                                {
                                    if(beat>=.5f)Assert.Fail("Toe raised too late on the backward step");
                                    toeHigh|=1<<leg;
                                }
                                if(difference<-.015f)
                                {
                                    if(beat<=.5f)Assert.Fail("Heel raised too early on the backward step");
                                    heelHigh|=1<<leg;
                                }
                                if(last[leg]!=default && Vector3.Distance(last[leg],toe)>.047f)
                                    Assert.Fail($"Jump in approach at {heading}, {j}, {leg}");
                                last[leg]=toe;
                                if(Mathf.Min(heel.y,toe.y)<.0133f)Assert.Fail("Shoe below the vinyl");
                                if(Mathf.Max(heel.y,toe.y)>.0137f)
                                {
                                    if(toe.y>.04f)lifted|=1<<leg;
                                    if(planted[leg])changes++;
                                    planted[leg]=false;
                                    continue;
                                }
                                support++;
                                if(!planted[leg])fixedAt[leg]=toe;
                                planted[leg]=true;
                                if(Vector3.Distance(fixedAt[leg],toe)>.0007f)
                                    Assert.Fail($"Slide at {heading}, {j}, {leg}, {sit}, {Vector3.Distance(fixedAt[leg],toe)}");
                            }
                            if(Mathf.Abs(highest-(.0135f+.049f*arc*arc*person.Body.localScale.x))>.00025f)
                                Assert.Fail($"Sole centre left the swing arc at {heading}, {j}, {sit}");
                            Assert.GreaterOrEqual(support,1);
                        }
                        move.Advance(move.Duration/240);
                    }
                    Assert.AreEqual(3,lifted);
                    Assert.AreEqual(3,toeHigh);
                    Assert.AreEqual(3,heelHigh);
                    Assert.AreEqual(steps,changes);
                }
            }
        }

        [TestCase(-1)] [TestCase(1)]
        public void FeetRepositionOneAtATimeAsThePassengerSitsOrStands(int side)
        {
            var line=new TokyoNetwork(false).Line("M");
            var trip=new TokyoTrip(line,0,1);
            trip.SyncTo(line.Timetable.Offset(0,1)+5);
            Assert.AreEqual(Action.Board,trip.Use());
            trip.Yaw=0;
            float centre=line.Centre(0)+(line.Door(0)+line.Door(1))*.5f;
            for(int i=0;i<12;i++)
            {
                trip.Feet=new Vector3(.24f*side,0,centre+i*.1f);
                if(trip.Prompt==Action.Sit)break;
            }
            var bench=typeof(Commuter).GetMethod("PoseBench",BindingFlags.NonPublic|BindingFlags.Instance);
            var inside=typeof(Commuter).GetMethod("InSaloon",BindingFlags.NonPublic|BindingFlags.Instance);
            inside.Invoke(person,new object[]{true});
            var mark=trip.Feet;
            for(int profile=0;profile<6;profile++)
            {
                person.Dress(0x485577,profile);
                trip.Feet=mark; trip.Yaw=0;
                foreach(bool sit in new[]{true,false})
                {
                    var start=trip.Feet;
                    float yaw=trip.Yaw;
                    Assert.AreEqual(sit?Action.Sit:Action.Stand,trip.Use());
                    var motion=new TokyoBenchMotion();
                    motion.Begin(trip,start,yaw,true,default,Quaternion.identity);
                    int lifted=0;
                    var prior=new Vector3[2];
                    for(int j=0;j<140;j++)
                    {
                        motion.Advance(motion.Duration/140);
                        if(motion.Fold<=0)continue;
                        bench.Invoke(person,new object[]{motion.Position,motion.Facing,motion,false});
                        int grounded=0;
                        for(int i=0;i<2;i++)
                        {
                            var ankle=Sole(i);
                            if(ankle.y>.0138f){lifted|=1<<i;prior[i]=default;continue;}
                            grounded++;
                            Assert.That(ankle.y,Is.EqualTo(.0135f).Within(.00031f));
                            if(prior[i]!=default)Assert.Less(Vector3.Distance(ankle,prior[i]),.0018f);
                            prior[i]=ankle;
                        }
                        Assert.Greater(grounded,0);
                    }
                    Assert.AreEqual(3,lifted);
                }
            }
        }

        [TestCase(-1,false)] [TestCase(1,false)]
        [TestCase(-1,true)] [TestCase(1,true)]
        public void PalmsFollowTheMovingKneesThroughSeatContactAndPushOff(int side,bool wave)
        {
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var apply=typeof(Commuter).GetMethod("PoseBench",flags);
            var line=new TokyoNetwork(false).Line("C");
            var trip=new TokyoTrip(line,line.Index("大手町"),1);
            Assert.AreEqual(Action.Board,trip.Use());
            trip.Yaw=18*side;
            float centre=line.Centre(0)+(line.Door(0)+line.Door(1))*.5f;
            for(int i=0;i<18;i++)
            {
                trip.Feet=new Vector3(side*.24f,0,centre+i*.1f);
                if(trip.Prompt==Action.Sit)break;
            }
            var aisle=trip.Feet;
            var car=Quaternion.Euler(0,37,0);
            typeof(Commuter).GetMethod("InSaloon",flags).Invoke(person,new object[]{true});
            person.Pose(aisle,trip.Yaw,false,false);
            // Set an established wave independently of Editor frame time.
            typeof(Commuter).GetField("waving",flags).SetValue(person,wave?1f:0f);
            var coat=hips.Find("Jacket");
            var block=new MaterialPropertyBlock();
            for(int profile=0;profile<6;profile++)
            {
                person.Dress(0x475466,profile);
                typeof(Commuter).GetField("seed",flags).SetValue(person,profile+17);
                trip.Feet=aisle;
                trip.Yaw=18*side;
                foreach(bool sit in new[]{true,false})
                {
                    var from=trip.Feet;
                    float yaw=trip.Yaw;
                    Assert.AreEqual(sit?Action.Sit:Action.Stand,trip.Use());
                    var motion=new TokyoBenchMotion();
                    motion.Begin(trip,from,yaw,true,default,Quaternion.identity);
                    bool staggered=false,loaded=false;
                    for(int frame=0;frame<=160;frame++,motion.Advance(motion.Duration/160))
                    {
                        if(motion.Fold<.52f)continue;
                        apply.Invoke(person,new object[]{car*motion.Position,motion.Facing+37,motion,wave});
                        int contacts=0;
                        for(int i=0;i<2;i++)
                        {
                            var leg=hips.GetChild(1+i);
                            var hand=coat.GetChild(1+i).GetChild(0);
                            leg.GetComponent<MeshRenderer>().GetPropertyBlock(block);
                            var mark=block.GetVector("_PalmShade");
                            if(wave && i==1 || motion.Fold<=.62f)Assert.AreEqual(0,mark.w);
                            else if(motion.Fold>=.84f)Assert.Greater(mark.w,.6f);
                            if(mark.w<=0)continue;
                            contacts++;
                            // Check the actual knuckle and shader-turned
                            // palm in the moving leg's frame, not the seat.
                            var knuckle=leg.InverseTransformPoint(hand.TransformPoint(.34f*Vector3.down));
                            Assert.AreEqual(mark.x,knuckle.x,.0004f);
                            Assert.AreEqual(mark.y,knuckle.y,.0004f);
                            float cloth=Mathf.Lerp(.099f,.083f,(-knuckle.y-.211f)/.137f)*1.064f;
                            Assert.That(knuckle.z-cloth,Is.InRange(.010f,.016f));
                            hand.GetComponent<MeshRenderer>().GetPropertyBlock(block);
                            var bend=block.GetVector("_Flexion");
                            var palm=hand.rotation*new Quaternion(bend.x,bend.y,bend.z,bend.w);
                            Assert.Greater(Vector3.Dot(leg.forward,palm*Vector3.right*(2*i-1)),.92f);
                        }
                        if(contacts==1)staggered=true;
                        if(contacts==(wave?1:2) && (sit?motion.Load.y>.007f:motion.Load.x>5))loaded=true;
                    }
                    Assert.IsTrue(loaded);
                    if(!wave)Assert.IsTrue(staggered);
                }
            }
        }

        [TestCase("M")] [TestCase("T")] [TestCase("C")] [TestCase("I")]
        public void PlantedShoeHoldsTheCurveAndStepsOverTheGap(string code)
        {
            var line=new TokyoNetwork(true).Line(code);
            var board=typeof(Commuter).GetMethod("PoseBoarding",BindingFlags.Instance|BindingFlags.NonPublic);
            var plane=typeof(OtemachiTraffic.Exchange).GetMethod("Vinyl",BindingFlags.Instance|BindingFlags.NonPublic);
            foreach(int direction in new[]{1,-1})
            for(int lane=0;lane<4;lane++)
            {
                var route=new OtemachiTraffic.Exchange(line,direction,lane);
                int profile=(lane+(direction<0?2:0))%6;
                person.Dress(0x475466,profile);
                int seed=33+profile;
                var anchor=route.At(126+route.InsideAt+2,126,0);
                var into=Quaternion.Euler(0,anchor.Yaw+180,0)*Vector3.forward;
                var last=new Vector3[2];
                var fixedAt=new Vector3[2];
                int contacts=0;
                float clearance=0;
                // Measure the final shoe vertices after ankle rotation in
                // rendered metres, independently of the placement routine.
                for(int frame=0;;frame++)
                {
                    double t=126+route.BoardAt-.59+frame/90.0;
                    var state=route.At(t,126,0);
                    if(state.Pivot!=0 || state.CadenceSpeed==0)break;
                    float y=.0135f*(float)plane.Invoke(route,new object[]{state.Site});
                    var origin=state.Site-anchor.Site+Vector3.up*y;
                    board.Invoke(person,new object[]{origin,state.Yaw,t,seed,route,state});
                    int supports=0;
                    for(int i=0;i<2;i++)
                    {
                        var heel=Sole(i,-.077f);
                        var toe=Sole(i,.215f);
                        var centre=Sole(i,0);
                        if(frame>0 && Vector3.Distance(last[i],centre)>.049f)
                            Assert.Fail($"Shoe jumped {Vector3.Distance(last[i],centre)} m on {code} lane {lane} frame {frame} leg {i} step {state.BoardStep}");
                        last[i]=centre;
                        float distance=-Vector3.Dot(centre,into);
                        if(distance is >.73f and <.96f)
                        {
                            clearance=Mathf.Max(clearance,centre.y);
                            if(centre.y<.025f)Assert.Fail($"Shoe in gap at {distance}, height {centre.y}");
                        }
                        float floor=distance<.73f?.0135f:0;
                        if(Mathf.Min(toe.y,heel.y)<-.0005f)Assert.Fail("Sole below platform");
                        if(Mathf.Max(Mathf.Abs(heel.y-floor),Mathf.Abs(toe.y-floor))>.00025f)
                        {
                            fixedAt[i]=default;
                            continue;
                        }
                        supports++;
                        if(fixedAt[i]==default){contacts++;fixedAt[i]=centre;}
                        if(Vector3.Distance(fixedAt[i],centre)>.00055f)
                            Assert.Fail($"Planted leg {i} skated on {code} lane {lane} frame {frame}");
                    }
                    if(supports==0)Assert.Fail($"Lost both contacts on {code} lane {lane} frame {frame}");
                }
                Assert.That(contacts,Is.EqualTo(10));
                Assert.That(clearance,Is.GreaterThan(.06f));
            }
        }

        [TestCase("M")] [TestCase("T")] [TestCase("C")] [TestCase("I")]
        public void AlightersPlantInsideThenOnThePlatformWithoutSteppingInTheGap(string code)
        {
            var line=new TokyoNetwork(true).Line(code);
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var exit=typeof(Commuter).GetMethod("PoseAlighting",flags);
            var plane=typeof(OtemachiTraffic.Exchange).GetMethod("Vinyl",flags);
            var chest=hips.Find("Jacket");
            var head=chest.Find("Head");
            foreach(int direction in new[]{1,-1})
            for(int lane=0;lane<4;lane++)
            {
                var route=new OtemachiTraffic.Exchange(line,direction,lane);
                int seed=44+lane+(direction>0?0:4);
                person.Dress(0x475466,seed%6);
                var origin=route.At(route.AlightAt,126,0);
                var outward=Quaternion.Euler(0,origin.Yaw,0)*Vector3.forward;
                float down=0,lean=0,loaded=0;
                var last=new Vector3[2];
                var crossed=new bool[2];
                int car=-1,platform=-1;
                // Measure the rendered heel and toe through takeoff, both
                // crossings and the handover to the ordinary stride.
                for(int frame=0;frame<200;frame++)
                {
                    double t=route.AlightAt+frame/120d;
                    var state=route.At(t,126,0);
                    float y=.0135f*(float)plane.Invoke(route,new object[]{state.Site});
                    var point=state.Site-origin.Site+Vector3.up*y;
                    exit.Invoke(person,new object[]{point,state.Yaw,t,seed,route,state});
                    bool support=false;
                    for(int leg=0;leg<2;leg++)
                    {
                        var heel=Sole(leg,-.077f);
                        var toe=Sole(leg,.215f);
                        var sole=Sole(leg,0);
                        if(frame>0 && Vector3.Distance(last[leg],sole)>.055f)
                            Assert.Fail($"Jump on {code} lane {lane} leg {leg} at {state.Along:F3}");
                        last[leg]=sole;
                        float d=Vector3.Dot(sole,outward);
                        if(d is >.73f and <.96f)
                        {
                            crossed[leg]=true;
                            Assert.Greater(sole.y,.023f);
                        }
                        float back=Vector3.Dot(heel,outward),front=Vector3.Dot(toe,outward);
                        if(back is >.73f and <.96f)Assert.Greater(heel.y,.003f);
                        if(front is >.73f and <.96f)Assert.Greater(toe.y,.003f);
                        float ground=front<.73f?.0135f:0;
                        float clearance=Mathf.Min(heel.y,toe.y)-ground;
                        if(clearance<-.0003f)Assert.Fail("Sole below floor");
                        if(clearance>.0003f)continue;
                        if(front>=.73f && back<=.96f)Assert.Fail("Shoe landed in the gap");
                        support=true;
                        if(front<.73f && d>.36f)car=leg;
                        if(back>.96f && platform<0)platform=leg;
                    }
                    if(!support)Assert.Fail($"Lost both feet on {code} lane {lane} at {state.Along:F3}");
                    if(state.Along is >.36f and <.42f)down=-head.forward.y;
                    if(state.Along is >.84f and <.87f){lean=-chest.forward.y;loaded=hips.localPosition.y;}
                    if(state.Along>=1.245f)break;
                }
                Assert.IsTrue(crossed[0] && crossed[1]);
                Assert.GreaterOrEqual(car,0);
                Assert.AreEqual(1-car,platform);
                Assert.Greater(down,-head.forward.y+.05f);
                Assert.Greater(lean,-chest.forward.y+.026f);
                Assert.Less(loaded,hips.localPosition.y-.009f);
            }
        }

        [Test]
        public void RollingAShoeOutwardPivotsAtTheHeelThenAtTheToe()
        {
            for(int style=0;style<6;style++)
            {
                person.Dress(0x475466,style);
                Vector3? heelPoint=null,toePoint=null;
                int heelStrikes=0,pushes=0;
                for(int i=0;i<=360;i++)
                {
                    person.PoseAt(Vector3.forward*(1.2f*i/240),0,false,true,i/240d,style,1.2f);
                    var heel=Sole(1,-.077f);
                    var toe=Sole(1,.215f);
                    if(heel.y<.00002f)
                    {
                        heelPoint??=heel;
                        if(toe.y>.004f)heelStrikes++;
                        Assert.Less(Vector3.Distance(heel,heelPoint.Value),.00045f);
                    }
                    else heelPoint=null;
                    if(toe.y<.00002f)
                    {
                        toePoint??=toe;
                        if(heel.y>.004f)pushes++;
                        Assert.Less(Vector3.Distance(toe,toePoint.Value),.00045f);
                    }
                    else toePoint=null;
                }
                Assert.Greater(heelStrikes,6);
                Assert.Greater(pushes,6);
            }
        }

        [TestCase("M")] [TestCase("T")] [TestCase("I")] [TestCase("C")]
        public void RiderChecksTheSillAndLooksUpAfterCrossing(string code)
        {
            var line=new TokyoNetwork(true).Line(code);
            var board=typeof(Commuter).GetMethod("PoseBoarding",BindingFlags.Instance|BindingFlags.NonPublic);
            var head=hips.Find("Jacket/Head");
            var chest=hips.Find("Jacket");
            foreach(int direction in new[]{1,-1})
            {
                var route=new OtemachiTraffic.Exchange(line,direction,1);
                float gaze=0,lean=0,after=0,relaxed=0,shuffle=0,cross=0;
                for(int i=0;i<500;i++)
                {
                    double t=126+route.BoardAt+i/90d;
                    var state=route.At(t,126,0);
                    board.Invoke(person,new object[]{Vector3.zero,state.Yaw,t,33,route,state});
                    float swing=Mathf.Abs((chest.GetChild(1).localRotation*Vector3.down).z);
                    if(state.BoardStep is >2 and <2.8f)shuffle=Mathf.Max(shuffle,swing);
                    if(state.BoardStep is >5 and <6.6f)cross=Mathf.Max(cross,swing);
                    if(state.BoardStep is >4.8f and <5.1f)gaze=-head.forward.y;
                    if(state.BoardStep is >6.12f and <6.24f)lean=-chest.forward.y;
                    if(state.BoardStep<7.1f)continue;
                    after=-head.forward.y;
                    relaxed=-chest.forward.y;
                    break;
                }
                Assert.That(gaze,Is.GreaterThan(after+.063f));
                Assert.That(lean,Is.GreaterThan(relaxed+.029f));
                Assert.Less(shuffle,.26f);
                Assert.Greater(cross,shuffle+.084f);
            }
        }

        [Test]
        public void SlowingAtADoorDoesNotRephaseThePlantedShoe()
        {
            Walk(.14f,1800);
            var planted=Sole(1);
            Assert.That(planted.y,Is.EqualTo(0).Within(.0001f));
            Assert.That(planted.x,Is.InRange(.068f,.08f));
            var contact=person.Body.Find("Contact");
            Assert.That(contact.localScale,Is.EqualTo(Vector3.one));
            contact.GetComponent<MeshRenderer>().GetPropertyBlock(shoe);
            float centre=.09f-shoe.GetFloat("_ShoeInset");
            Assert.That(centre*person.Body.localScale.x,Is.EqualTo(Sole(1,0).x).Within(.0002f));
            foreach(var sample in new[]{(.2f,1800.05),(.23f,1800.16),(.24f,1800.4),(.24f,64320.0)})
            {
                Walk(sample.Item1,sample.Item2,1,34);
                Assert.That(Vector3.Distance(Sole(1),planted),Is.LessThan(.0002f));
                Assert.That(Sole(0).y,Is.GreaterThan(.025f));
                Assert.That(hips.localPosition.x,Is.GreaterThan(.015f));
                Assert.That(hips.GetChild(2).localPosition.y,Is.GreaterThan(.004f));
            }
            var paused=Sole(0);
            Walk(.24f,0);
            Assert.That(Vector3.Distance(paused,Sole(0)),Is.LessThan(.0001f));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void TurningInTheVestibuleAlternatesSupportWithoutSkating(int direction)
        {
            var turn=typeof(Commuter).GetMethod("PoseTurn",BindingFlags.NonPublic|BindingFlags.Instance);
            for(int step=0;step<4;step++)
            {
                int support=direction>0?step%2:1-step%2;
                Vector3 anchor=default;
                for(int tick=0;tick<=12;tick++)
                {
                    float phase=(step+tick/12f)*.25f;
                    float yaw=direction*180*Mathf.SmoothStep(0,1,phase);
                    turn.Invoke(person,new object[]{Vector3.zero,yaw,phase*1.48,0,phase*direction,0f});
                    if(tick==0)anchor=Sole(support);
                    Assert.That(Sole(support).y,Is.EqualTo(0).Within(.0002f));
                    Assert.That(Vector3.Distance(Sole(support),anchor),Is.LessThan(.0003f));
                    if(tick==6)Assert.That(Sole(1-support).y,Is.GreaterThan(.035f));
                }
            }
        }

        [Test]
        public void HipsAndShouldersLeadOnOppositeSidesThenReverse()
        {
            var shoulder=hips.Find("Jacket").GetChild(2);
            Walk(0,0);
            var low=hips.localPosition.y;
            Assert.That(hips.GetChild(2).localPosition.z,Is.GreaterThan(.01f));
            Assert.That(shoulder.position.z-hips.position.z,Is.LessThan(0));
            Walk(.31f,.25);
            Assert.That(hips.localPosition.y,Is.GreaterThan(low+.018f));
            Walk(.55f,.46);
            Assert.That(hips.GetChild(2).localPosition.z,Is.LessThan(-.01f));
            Assert.That(shoulder.position.z-hips.position.z,Is.GreaterThan(.04f));
            Walk(.86f,.72);
            Assert.That(hips.localPosition.x,Is.LessThan(-.022f));
            Assert.That(Sole(0).y,Is.EqualTo(0).Within(.0001f));
        }

        [Test]
        public void AShortStrideHasLessArmTravelWithoutChangingTheLandingPhase()
        {
            float Sweep(float speed)
            {
                // Outfit and seed zero. Sample each entire gait cycle rather
                // than comparing the hands at unequal points in the stride.
                float low=float.MaxValue,high=float.MinValue;
                for(int i=0;i<=100;i++)
                {
                    double seconds=i*.01*(.61+.46*speed)*.94/speed;
                    person.PoseAt(Vector3.zero,0,false,true,seconds,0,speed);
                    float z=person.RightGrip.z;
                    low=Mathf.Min(low,z);
                    high=Mathf.Max(high,z);
                    if(i==20 || i==70)
                        Assert.That(Sole(i==20?1:0).y,Is.EqualTo(0).Within(.0001f));
                }
                return high-low;
            }
            float slow=Sweep(.47f),easy=Sweep(1.12f),brisk=Sweep(1.52f);
            Assert.That(slow,Is.GreaterThan(.16f));
            Assert.That(easy,Is.GreaterThan(slow+.065f));
            Assert.That(brisk,Is.GreaterThan(easy+.065f));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void PassingHandSwingsWideThenCrossesInFrontOfTheCoat(int hand)
        {
            var coat=hips.Find("Jacket");
            var forearm=coat.GetChild(hand+1).GetChild(0);
            float Width(float metres)
            {
                Walk(metres,metres/1.2);
                return Mathf.Abs(coat.InverseTransformPoint(forearm.TransformPoint(.34f*Vector3.down)).x);
            }
            float extension=Width(hand==0?.032f:.578f);
            float passing=Width(hand==0?.307f:.851f);
            Assert.That(passing,Is.GreaterThan(extension+.029f));
            Assert.That(passing,Is.LessThan(.37f));
            Assert.That(Width(hand==0?.032f:.578f),Is.EqualTo(extension).Within(.0001f));
        }

        [Test]
        public void DistanceSamplingMatchesConstantSpeedAndReturnsToStanding()
        {
            for(int i=0;i<=60;i++)
            {
                float metres=i*.02f;
                double t=metres/1.2;
                person.PoseAt(Vector3.forward*metres,0,false,true,t,0,1.2f);
                var left=Sole(0);
                var right=Sole(1);
                Walk(metres,t);
                Assert.That(Vector3.Distance(Sole(0),left),Is.LessThan(.0001f));
                Assert.That(Vector3.Distance(Sole(1),right),Is.LessThan(.0001f));
            }
            Walk(.31f,4);
            Walk(.31f,4.2,0);
            var parked=Sole(0);
            Assert.That(parked.y,Is.EqualTo(0).Within(.0001f));
            Assert.That(hips.GetChild(1).localPosition,Is.EqualTo(new Vector3(-.09f,0,0)));
            Assert.That(person.Body.Find("Contact").localScale,Is.EqualTo(Vector3.one));
            person.PoseAt(Vector3.forward*.31f,0,false,false,4.2,0,0);
            Assert.That(Vector3.Distance(parked,Sole(0)),Is.LessThan(.0001f));
        }

        [TestCase(16,.32f,.16f)]
        [TestCase(26,8f/26,4f/26)]
        public void DescendingRidersCheckTheTreadsThenLiftTheirEyesAtTheLanding(int steps,float tread,float rise)
        {
            var chest=hips.Find("Jacket");
            var head=chest.Find("Head");
            (float chin,float trunk) At(float index,int direction)
            {
                person.PoseOnSteps(Vector3.zero,0,1.5,3,index*tread,tread,direction*rise,steps*tread);
                return (-head.forward.y,-chest.forward.y);
            }
            var up=At(4,1);
            var down=At(4,-1);
            Assert.Greater(up.trunk-down.trunk,.061f);
            Assert.Greater(down.chin-up.chin,.085f);
            var last=At(steps-.25f,-1);
            Assert.Greater(down.chin-last.chin,.06f);
            var endUp=At(steps,1);
            var endDown=At(steps,-1);
            Assert.AreEqual(endUp.chin,endDown.chin,.001f);
            Assert.AreEqual(endUp.trunk,endDown.trunk,.001f);
        }

        [TestCase(-1)] [TestCase(1)]
        public void BenchRidersBraceInTheCarFrameAndSettleAtRest(int side)
        {
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var ride=typeof(Commuter).GetMethod("RideBench",flags);
            var manner=typeof(Commuter).GetMethod("SeatManner",flags);
            var head=hips.Find("Jacket/Head");
            var car=Quaternion.Euler(0,27,0);
            var seat=car*new Vector3(side,0,0);
            void At(Vector2 angles)=>ride.Invoke(person,new object[]{seat,27f-90*side,7.5,16,(float)side,angles});
            for(int index=0;index<3;index++)
            {
                manner.Invoke(person,new object[]{index});
                At(default);
                var rest=head.position;
                var gaze=head.rotation;
                var anchor=hips.position;
                var hand=person.RightGrip;
                var left=Sole(0);
                var right=Sole(1);
                // Freeze idle motion to isolate the effect of acceleration.
                // Opposite benches must lean the same way around a curve.
                foreach(int sign in new[]{1,-1})
                {
                    At(sign*new Vector2(.108f,.017f));
                    var delta=Quaternion.Inverse(car)*(head.position-rest);
                    Assert.That(-sign*delta.z,Is.InRange(.012f,.060f));
                    Assert.Greater(sign*delta.x,.001f);
                    float tilt=Quaternion.Angle(gaze,head.rotation);
                    Assert.That(tilt,index==0?Is.InRange(3.6f,4.2f):Is.InRange(.7f,1.3f));
                    Assert.Less(Vector3.Distance(hips.position,anchor),.0001f);
                    Assert.Less(Vector3.Distance(Sole(0),left),.0001f);
                    Assert.Less(Vector3.Distance(Sole(1),right),.0001f);
                    Assert.Less(Vector3.Distance(person.RightGrip,hand),.001f);
                }
                At(default);
                Assert.Less(Vector3.Distance(head.position,rest),.0001f);
                Assert.Less(Quaternion.Angle(head.rotation,gaze),.05f);
            }
        }

        [Test]
        public void BenchOccupantsVaryTheirStanceWithoutSlidingWithEachGlance()
        {
            var manner=typeof(Commuter).GetMethod("SeatManner",BindingFlags.NonPublic|BindingFlags.Instance);
            float nearest=1,farthest=0;
            for(int seed=0;seed<12;seed++)
            {
                manner.Invoke(person,new object[]{seed});
                person.PoseAt(Vector3.zero,0,true,false,0,seed,0);
                var left=Sole(0);
                var right=Sole(1);
                float centre=(left.z+right.z)*.5f;
                nearest=Mathf.Min(nearest,centre);
                farthest=Mathf.Max(farthest,centre);
                var head=hips.Find("Jacket/Head");
                var initial=head.forward;
                float movement=0;
                for(int i=1;i<=16;i++)
                {
                    person.PoseAt(Vector3.zero,0,true,false,i,seed,0);
                    movement=Mathf.Max(movement,Vector3.Angle(initial,head.forward));
                    Assert.That(hips.position.y,Is.EqualTo(.535f).Within(.0001f));
                    Assert.That(Vector3.Distance(left,Sole(0)),Is.LessThan(.0001f));
                    Assert.That(Vector3.Distance(right,Sole(1)),Is.LessThan(.0001f));
                    Assert.That(Sole(0,-.077f).y,Is.EqualTo(0).Within(.0001f));
                    Assert.That(Sole(1,.215f).y,Is.EqualTo(0).Within(.0001f));
                }
                Assert.That(movement,Is.GreaterThan(3));
            }
            Assert.That(farthest-nearest,Is.GreaterThan(.07f));
        }
    }
}
