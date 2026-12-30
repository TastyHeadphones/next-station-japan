using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class PassengerMotionTests
    {
        const double Tick=1.0/15;
        static Pose Walk(uint sequence,float x,float yaw=0)=>new Pose {
            id=9,route=2,stop=3,direction=1,arrival=300,seat=-1,walking=true,
            sequence=sequence,feet=new Vector3(x,0,1),yaw=yaw
        };

        static Pose Packet(TokyoTrip trip,uint sequence)
        {
            var pose=TokyoPresence.Describe(trip);
            pose.id=11;
            pose.sequence=sequence;
            return pose;
        }

        [TestCase("M","大手町",1)] [TestCase("T","大手町",-1)]
        [TestCase("JB","御茶ノ水",1)] [TestCase("JC","御茶ノ水",-1)]
        public void WalkingIntoAnOpenDoorKeepsTheBufferedFootingAndTurn(string code,string station,int sign)
        {
            var net=new TokyoNetwork(false);
            var line=net.Line(code);
            var trip=new TokyoTrip(line,line.Index(station),sign);
            var viewer=new TokyoTrip(line,trip.Index,sign);
            double clock=line.Timetable.Arrival(trip.Index,sign,4500)+5;
            trip.SyncTo(clock);
            viewer.SyncTo(clock);
            float z=line.DoorNear(trip.Feet.z);
            foreach(bool boarding in new[]{true,false})
            {
                var buffer=new PassengerMotion();
                trip.Feet=new((boarding?3.04f:0)*trip.Side,0,z);
                var a=Packet(trip,1);
                trip.Feet.x+=(boarding?-.26f:.26f)*trip.Side;
                trip.Yaw+=24;
                var b=Packet(trip,2);
                a.walking=b.walking=true;
                Assert.True(TokyoPresence.Valid(net,a,clock));
                Assert.True(TokyoPresence.Valid(net,b,clock));
                buffer.Push(a,0,viewer);
                buffer.Push(b,Tick,viewer);
                var walking=buffer.Sample(b,2*Tick);
                Assert.AreEqual(.13f,Vector3.Distance(b.feet,walking.feet),.0001f);
                Assert.True(TokyoPresence.TryProject(viewer,walking,out var from,out var facing));
                Assert.AreEqual(boarding?Action.Board:Action.Leave,trip.Use());
                var end=Packet(trip,3);
                buffer.Push(end,2*Tick,viewer);
                var copy=buffer.Sample(end,2*Tick);
                Assert.AreEqual(end.feet,copy.feet);
                Assert.AreEqual(boarding,copy.riding);
                Assert.True(TokyoPresence.TryProject(viewer,copy,out var body,out var yaw));
                Assert.True(buffer.StepThroughDoor(viewer,2*Tick,ref body,ref yaw));
                Assert.Less(Vector3.Distance(from,body),.001f);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(facing,yaw)),.001f);
            }
        }

        [TestCase("T",1)] [TestCase("M",-1)]
        [TestCase("C",-1)] [TestCase("I",1)]
        public void OffCentreStepsMatchTheLocalCrossingInBothDirections(string code,int direction)
        {
            var net=new TokyoNetwork(false);
            var line=net.Line(code);
            int stop=line.Index("大手町");
            var trip=new TokyoTrip(line,stop,direction);
            var observer=new TokyoTrip(line,stop,direction);
            double clock=line.Timetable.Arrival(stop,direction,4500)+5;
            trip.SyncTo(clock);
            observer.SyncTo(clock);
            float door=line.DoorNear(trip.Feet.z);
            foreach(bool boarding in new[]{true,false})
            {
                var buffer=new PassengerMotion();
                var from=new Vector3((boarding?2.18f:.43f)*trip.Side,0,door-1.11f);
                trip.Feet=from;
                var before=Packet(trip,1);
                Assert.True(TokyoPresence.Valid(net,before,clock));
                buffer.Push(before,0);
                Assert.AreEqual(boarding?Action.Board:Action.Leave,trip.Use());
                var local=new TokyoDoorStep(trip,from,0,0,false,from,Quaternion.identity);
                var end=Packet(trip,2);
                for(int i=0;i<180;i++)
                {
                    double now=Tick+i/60d;
                    if(i%4==0)
                    {
                        end.sequence++;
                        buffer.Push(end,now,observer);
                    }
                    var pose=buffer.Sample(end,now);
                    Assert.AreEqual(end.feet,pose.feet);
                    Assert.True(TokyoPresence.TryProject(observer,pose,out var projected,out float yaw));
                    bool active=buffer.StepThroughDoor(observer,now,ref projected,ref yaw);
                    if(i==0)Assert.True(active);
                    Assert.Less((local.Position(i/(60*local.Duration))-projected).magnitude,.0003f,"frame "+i);
                    if(i==179)Assert.False(active);
                }
            }
        }

        static TokyoTrip Aisle(string code,int side)
        {
            var line=new TokyoNetwork(false).Line(code);
            var trip=new TokyoTrip(line,line.Index("大手町"),1);
            trip.SyncTo(line.Timetable.Arrival(trip.Index,trip.Direction,4500)+5);
            Assert.AreEqual(Action.Board,trip.Use());
            float centre=line.Centre(line.Car(trip.Feet.z));
            trip.Yaw=side*67;
            for(int i=0;i<=65;i++)
            {
                trip.Feet=new(.21f*side,0,centre+(i%2==0?i:-i)*.1f);
                if(trip.Prompt==Action.Sit)return trip;
            }
            Assert.Fail("No free seat on "+code);
            return null;
        }

        [TestCase(1,.26f,true)] [TestCase(-1,.26f,true)] [TestCase(1,.8f,false)]
        public void LoweringStartsAtTheDrawnStrideButNeverCarriesALargeCorrection(int side,float step,bool smooth)
        {
            var trip=Aisle("M",side);
            var buffer=new PassengerMotion();
            var b=Packet(trip,2);
            var a=b;
            a.sequence=1;
            a.feet.x-=side*step;
            a.yaw-=24;
            a.walking=b.walking=true;
            buffer.Push(a,0,trip);
            buffer.Push(b,Tick,trip);
            var walking=buffer.Sample(b,2*Tick);
            Assert.AreEqual(step*.5f,Vector3.Distance(b.feet,walking.feet),.0001f);
            var start=smooth?walking:b;
            Assert.AreEqual(Action.Sit,trip.Use());
            var seat=Packet(trip,3);
            buffer.Push(seat,2*Tick,trip);
            var copy=buffer.Sample(seat,2*Tick);
            Assert.AreEqual(seat.feet,copy.feet);
            Assert.AreEqual(1,copy.seat);
            var body=copy.feet;
            float yaw=copy.yaw;
            Assert.True(buffer.StepAtBench(trip,copy,2*Tick,ref body,ref yaw,out _));
            Assert.Less(Vector3.Distance(start.feet,body),.0001f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(start.yaw,yaw)),.001f);
        }

        [TestCase("M",1)] [TestCase("T",-1)] [TestCase("C",1)] [TestCase("I",-1)]
        public void WatchBothSeatActionsWithoutMovingTheClaim(string line,int side)
        {
            var trip=Aisle(line,side);
            var buffer=new PassengerMotion();
            uint seq=1;
            buffer.Push(Packet(trip,seq),0,trip);
            double now=0;
            foreach(bool sit in new[]{true,false})
            {
                var before=trip.Feet;
                Assert.AreEqual(sit?Action.Sit:Action.Stand,trip.Use());
                var peer=Packet(trip,++seq);
                var previous=before;
                bool partial=false;
                for(int frame=0;frame<=90;frame++)
                {
                    now+=1d/60;
                    if(frame%4==0 && frame!=32)
                    {
                        peer.sequence=++seq;
                        buffer.Push(peer,now,trip);
                    }
                    var copy=buffer.Sample(peer,now);
                    Assert.AreEqual(trip.Feet,copy.feet);
                    Assert.AreEqual(sit?1:-1,copy.seat);
                    // A projected coach may curve while the sender sits.
                    float angle=33+frame*.1f;
                    var rotation=Quaternion.Euler(0,angle,0);
                    var origin=new Vector3(0,0,frame*.07f);
                    var body=origin+rotation*copy.feet;
                    float yaw=angle+copy.yaw;
                    bool active=buffer.StepAtBench(trip,copy,now,ref body,ref yaw,out var bend);
                    var local=Quaternion.Inverse(rotation)*(body-origin);
                    Assert.Less(Vector3.Distance(previous,local),.052f);
                    if(frame==0)Assert.IsTrue(active);
                    if(active && bend.Lean>.8f)partial=true;
                    if(frame==90)Assert.IsFalse(active);
                    previous=local;
                }
                Assert.IsTrue(partial);
                Assert.Less(Vector3.Distance(previous,trip.Feet),.0001f);
            }
        }

        [TestCase(true,0d)] [TestCase(false,0d)]
        [TestCase(true,.06)] [TestCase(false,.06)]
        public void LateHostPacketThenStallBeforeFirstDrawPreservesTheBend(bool sit,double drainDelay)
        {
            var trip=Aisle("M",1);
            if(!sit)Assert.AreEqual(Action.Sit,trip.Use());
            var history=new PassengerMotion();
            var before=Packet(trip,1);
            history.Push(before,0,trip);
            before.sequence++;
            history.Push(before,Tick,trip);
            double late=2*Tick;
            // The host rendered before the local Mirror connection
            // delivered the new seat claim at the end of the frame.
            var body=before.feet;
            float yaw=before.yaw;
            Assert.False(history.StepAtBench(trip,before,late,ref body,ref yaw,out _));
            Assert.AreEqual(sit?Action.Sit:Action.Stand,trip.Use());
            var peer=Packet(trip,3);
            peer.wave=true;
            history.Push(peer,late,trip);
            double resumed=late+1.341;
            var pose=history.Sample(peer,resumed);
            Assert.False(pose.wave);
            Assert.AreEqual(sit?1:-1,pose.seat);
            Assert.AreEqual(peer.feet,pose.feet);
            body=pose.feet;
            yaw=pose.yaw;
            Assert.True(history.StepAtBench(trip,pose,resumed,ref body,ref yaw,out var held));
            Assert.AreEqual(0,held.Elapsed);
            Assert.Less(Vector3.Distance(before.feet,body),.0001f);

            peer.wave=false;
            bool partial=false;
            for(int i=0;i<=80;i++)
            {
                double time=resumed+drainDelay+i/60d;
                if(i%4==0)
                {
                    peer.sequence++;
                    history.Push(peer,time,trip);
                }
                pose=history.Sample(peer,time);
                body=pose.feet;
                yaw=pose.yaw;
                bool active=history.StepAtBench(trip,pose,time,ref body,ref yaw,out var step);
                if(i==0)
                {
                    Assert.True(active);
                    Assert.AreEqual(.1f,step.Elapsed,.0001f);
                }
                if(active && step.Fold is >.35f and <.75f)partial=true;
                if(i==80)
                {
                    Assert.False(active);
                    Assert.AreEqual(peer.feet,body);
                }
            }
            Assert.True(partial);
        }

        [TestCase("expired")] [TestCase("timeout")] [TestCase("superseded")]
        [TestCase("unconfirmed")] [TestCase("walk")] [TestCase("hidden")]
        public void WaitingForTheFirstBenchDrawCannotExtendOrReviveAStaleAction(string reason)
        {
            var trip=Aisle("M",-1);
            var history=new PassengerMotion();
            Assert.AreEqual(Action.Sit,trip.Use());
            history.Push(Packet(trip,1),0,trip);
            if(reason!="unconfirmed")history.Push(Packet(trip,2),Tick,trip);
            Assert.AreEqual(Action.Stand,trip.Use());
            var peer=Packet(trip,3);
            history.Push(peer,2*Tick,trip);
            bool Draw(double now)
            {
                var sample=history.Sample(peer,now);
                var body=sample.feet;
                float yaw=sample.yaw;
                return history.StepAtBench(trip,sample,now,ref body,ref yaw,out _);
            }
            double first=2*Tick+(reason=="expired"?2.01:1.341);
            Assert.AreEqual(reason is not ("expired" or "unconfirmed"),Draw(first));
            if(reason=="hidden")history.CancelBench();
            if(reason=="superseded")peer.feet.z+=.08f;
            if(reason=="walk")peer.walking=true;
            if(reason=="timeout")
            {
                // A duplicate is not confirmation and cannot renew the hold.
                history.Push(peer,first+.06,trip);
                Assert.True(Draw(first+.08));
            }
            double arrival=first+(reason=="timeout"?.101:.06);
            peer.sequence++;
            history.Push(peer,arrival,trip);
            Assert.False(Draw(arrival));
            peer.sequence++;
            history.Push(peer,arrival+Tick,trip);
            Assert.False(Draw(arrival+Tick));
        }

        [TestCase("drain")] [TestCase("timeout")] [TestCase("hidden")]
        [TestCase("moved")] [TestCase("network only")] [TestCase("too long")]
        public void HostCanRenderBeforeItsQueueDrainsAfterALongFrame(string reason)
        {
            var trip=Aisle("M",1);
            var buffer=new PassengerMotion();
            var before=Packet(trip,1);
            buffer.Push(before,0,trip);
            before.sequence++;
            buffer.Push(before,Tick,trip);
            Assert.AreEqual(Action.Sit,trip.Use());
            var peer=Packet(trip,3);
            double start=Tick*2;
            buffer.Push(peer,start,trip);
            float Draw(double t)
            {
                var body=peer.feet;
                var sample=buffer.Sample(peer,t);
                float yaw=peer.yaw;
                return buffer.StepAtBench(trip,sample,t,ref body,ref yaw,out var motion)?motion.Elapsed:-1;
            }
            Assert.AreEqual(0,Draw(start));
            Assert.AreEqual(.05f,Draw(start+.05),.0001f);
            if(reason=="network only")
            {
                for(int j=1;j<7;j++)Assert.Greater(Draw(start+.05*j),0);
                Assert.Less(Draw(start+.36),0);
                return;
            }
            if(reason=="too long")
            {
                Assert.Less(Draw(start+2.1),0);
                return;
            }
            double resumed=start+1.464;
            Assert.AreEqual(.05f,Draw(resumed),.0001f);
            Assert.AreEqual(.05f,Draw(resumed+.04),.0001f);
            if(reason=="hidden")buffer.CancelBench();
            if(reason=="moved")peer.feet.z+=.64f;
            if(reason=="timeout")Assert.Less(Draw(resumed+.11),0);
            double arrival=resumed+(reason=="timeout"?.12:.06);
            peer.sequence++;
            buffer.Push(peer,arrival,trip);
            if(reason=="drain")
            {
                Assert.AreEqual(.15f,Draw(arrival),.0001f);
                Assert.AreEqual(.20f,Draw(arrival+.05),.0001f);
            }
            else Assert.Less(Draw(arrival),0);
        }

        [TestCase(true,.692,0)] [TestCase(false,1.661,0)]
        [TestCase(true,1.464,18)] [TestCase(false,.692,6)]
        public void StationarySeatChangeSurvivesAStalledObserverAndBacklog(bool sit,double gap,int stallFrame)
        {
            var trip=Aisle("M",1);
            if(!sit)Assert.AreEqual(Action.Sit,trip.Use());
            var buffer=new PassengerMotion();
            var before=Packet(trip,1);
            buffer.Push(before,0,trip);
            before.sequence++;
            buffer.Push(before,Tick,trip);
            Assert.AreEqual(sit?Action.Sit:Action.Stand,trip.Use());
            var peer=Packet(trip,3);
            double now=Tick;
            bool bent=false;
            float previous=0;
            for(int frame=0;frame<=90;frame++)
            {
                now+=frame==stallFrame?gap:1d/60;
                // A backlog can drain entirely in one receiver frame.
                int packets=frame==stallFrame?12:frame%4==0?1:0;
                for(int i=0;i<packets;i++)
                {
                    peer.sequence++;
                    buffer.Push(peer,now,trip);
                }
                var pose=buffer.Sample(peer,now);
                Assert.AreEqual(sit?1:-1,pose.seat);
                Assert.AreEqual(peer.feet,pose.feet);
                var body=pose.feet;
                float yaw=pose.yaw;
                bool active=buffer.StepAtBench(trip,pose,now,ref body,ref yaw,out var motion);
                if(frame==0)Assert.Less(Vector3.Distance(before.feet,body),.0001f);
                if(frame==stallFrame)
                {
                    Assert.True(active);
                    Assert.That(motion.Elapsed-previous,Is.InRange(0f,.10001f));
                }
                if(active && motion.Fold is >.35f and <.75f)bent=true;
                previous=motion.Elapsed;
                if(frame==90)
                {
                    Assert.False(active);
                    Assert.AreEqual(peer.feet,body);
                }
            }
            Assert.True(bent);
        }

        [TestCase("one packet")] [TestCase("walking")] [TestCase("drifting")]
        [TestCase("hidden")] [TestCase("expired")] [TestCase("different service")]
        [TestCase("another car")] [TestCase("reading")] [TestCase("off target")]
        [TestCase("cancelled")] [TestCase("correction")] [TestCase("no fresh packet")]
        public void DelayedSeatsNeverAnimateAnUnconfirmedOrSupersededAction(string reason)
        {
            var trip=Aisle("M",1);
            var buffer=new PassengerMotion();
            var before=Packet(trip,1);
            if(reason=="walking")before.walking=true;
            buffer.Push(before,0,trip);
            before.sequence++;
            if(reason=="drifting")before.feet.z+=.04f;
            if(reason!="one packet")buffer.Push(before,Tick,trip);
            if(reason=="cancelled")buffer.CancelBench();
            Assert.AreEqual(Action.Sit,trip.Use());
            var peer=Packet(trip,3);
            double now=Tick+(reason=="expired"?4:.692);
            switch(reason)
            {
                case "different service":peer.arrival+=120;break;
                case "another car":peer.feet.z+=trip.Line.CarLength;break;
                case "off target":peer.feet.z+=.5f;break;
                case "reading":peer.reading=true;break;
            }
            buffer.Push(peer,now,reason=="hidden"?null:trip);
            var body=peer.feet;
            float yaw=peer.yaw;
            if(reason is "correction" or "no fresh packet")
            {
                Assert.True(buffer.StepAtBench(trip,peer,now,ref body,ref yaw,out _));
                now+=.692;
                body=peer.feet;
                if(reason=="correction")
                {
                    peer.feet.z+=.64f;
                    peer.sequence++;
                    buffer.Push(peer,now,trip);
                    body=peer.feet;
                }
            }
            Assert.False(buffer.StepAtBench(trip,peer,now,ref body,ref yaw,out _));
            Assert.AreEqual(peer.feet,body);
            peer.sequence++;
            buffer.Push(peer,now+Tick,trip);
            Assert.False(buffer.StepAtBench(trip,peer,now+Tick,ref body,ref yaw,out _));
        }

        [TestCase("reverse")] [TestCase("lost")] [TestCase("hidden")]
        [TestCase("disabled")] [TestCase("walking")] [TestCase("out-of-order")]
        [TestCase("map")] [TestCase("another seat")] [TestCase("new peer")]
        public void OnlyContinuousVisibleSeatingKeepsTheVisualBlend(string reason)
        {
            var trip=Aisle("M",1);
            var buffer=new PassengerMotion();
            var initial=Packet(trip,1);
            buffer.Push(initial,0,trip);
            Assert.AreEqual(Action.Sit,trip.Use());
            var peer=Packet(trip,2);
            for(int i=1;i<=9;i++)
            {
                peer.sequence++;
                buffer.Push(peer,i*.1,trip);
            }
            var position=peer.feet;
            float yaw=peer.yaw;
            Assert.True(buffer.StepAtBench(trip,peer,.9,ref position,ref yaw,out var first));
            Assert.That(first.Fold,Is.InRange(.1f,.9f));
            double now=.91;
            switch(reason)
            {
                case "reverse":case "walking":
                    trip.Use();
                    peer=Packet(trip,20);
                    peer.walking=reason=="walking";
                    break;
                case "lost":now=1.4;break;
                case "hidden":buffer.CancelBench();break;
                case "disabled":
                    Assert.False(buffer.StepAtBench(null,peer,now,ref position,ref yaw,out _));
                    break;
                case "out-of-order":buffer.Push(initial,now,trip);break;
                case "map":peer.reading=true;break;
                case "another seat":peer.feet.z+=.65f;break;
                case "new peer":peer.id++;break;
            }
            peer.sequence++;
            buffer.Push(peer,now,trip);
            var rendered=peer.feet;
            float heading=peer.yaw;
            bool enabled=buffer.StepAtBench(trip,peer,now,ref rendered,ref heading,out var result);
            Assert.AreEqual(reason is "reverse" or "out-of-order",enabled);
            if(enabled)Assert.Less(Vector3.Distance(position,rendered),.025f);
            else Assert.AreEqual(peer.feet,rendered);
        }

        [TestCase("M","東京",-1,false)]
        [TestCase("M","大手町",-1,false)]
        [TestCase("M","大手町",1,true)]
        [TestCase("T","大手町",-1,true)]
        [TestCase("I","大手町",1,false)]
        [TestCase("C","大手町",1,false)]
        [TestCase("C","日比谷",1,false)]
        [TestCase("M","赤坂見附",-1,false)]
        [TestCase("S","新宿",1,false)]
        [TestCase("JB","御茶ノ水",1,false)]
        [TestCase("JC","御茶ノ水",-1,false)]
        public void ProjectedBodyCrossesTheJambWhileTheMessageChangesSidesImmediately(
            string code,string station,int sign,bool opposite)
        {
            var line=new TokyoNetwork(false).Line(code);
            var passenger=new TokyoTrip(line,line.Index(station),sign);
            var observer=new TokyoTrip(line,passenger.Index,opposite?-passenger.Direction:passenger.Direction);
            double clock=line.Timetable.Arrival(passenger.Index,passenger.Direction,4500)+5;
            passenger.SyncTo(clock);
            observer.SyncTo(clock);
            foreach(bool boarding in new[]{true,false})
            {
                var buffer=new PassengerMotion();
                var start=Packet(passenger,1);
                buffer.Push(start,0);
                Assert.AreEqual(boarding?Action.Board:Action.Leave,passenger.Use());
                var end=Packet(passenger,2);
                buffer.Push(end,Tick,observer);
                Assert.IsTrue(TokyoPresence.TryProject(observer,start,out var previous,out _));
                Assert.IsTrue(TokyoPresence.TryProject(observer,end,out var target,out _));
                var inside=boarding?target:previous;
                bool passed=false,finished=false;
                for(int i=0;i<=144;i++)
                {
                    double now=Tick+i/60d;
                    if(i>0 && i%4==0)
                    {
                        end.sequence++;
                        buffer.Push(end,now,observer);
                    }
                    var pose=buffer.Sample(end,now);
                    Assert.AreEqual(end.feet,pose.feet);
                    Assert.AreEqual(boarding,pose.riding);
                    Assert.IsTrue(TokyoPresence.TryProject(observer,pose,out var body,out float yaw));
                    bool step=buffer.StepThroughDoor(observer,now,ref body,ref yaw);
                    if(i==0)Assert.IsTrue(step,"Both endpoints should be observable.");
                    Assert.IsTrue(float.IsFinite(yaw));
                    Assert.Less(Vector3.Distance(body,previous),.045f,"frame "+i);
                    float across=(body.x-inside.x)*passenger.Side+.28f;
                    if(across>1.14f && across<1.9f)
                    {
                        Assert.AreEqual(inside.z,body.z,.0002f);
                        passed=true;
                    }
                    previous=body;
                    if(!step){finished=true;break;}
                }
                Assert.IsTrue(passed && finished);
                Assert.AreEqual(target,previous);
            }
        }

        [TestCase("not visible")]
        [TestCase("different peer")]
        [TestCase("different service")]
        [TestCase("different stop")]
        [TestCase("closed doors")]
        [TestCase("missed updates")]
        [TestCase("wrong door")]
        [TestCase("meet passenger")]
        [TestCase("seated")]
        [TestCase("far platform")]
        public void AChangeOfFrameAloneCannotStartACrossing(string reason)
        {
            var line=new TokyoNetwork(false).Line("C");
            var trip=new TokyoTrip(line,line.Index("日比谷"),1);
            double arrival=line.Timetable.Arrival(trip.Index,trip.Direction,3000);
            trip.SyncTo(arrival+5);
            var before=Packet(trip,1);
            Assert.AreEqual(Action.Board,trip.Use());
            var after=Packet(trip,2);
            double now=Tick;
            switch(reason)
            {
                case "different peer":after.id++;break;
                case "different service":before.arrival-=line.Timetable.Interval;break;
                case "different stop":before.stop++;break;
                case "closed doors":trip.SyncTo(arrival+trip.Dwell-1);break;
                case "missed updates":now=.35;break;
                case "wrong door":after.feet.z+=line.CarLength;break;
                case "meet passenger":after.feet.x=-.41f;break;
                case "seated":after.seat=1;break;
                case "far platform":before.feet.x=trip.Side*6;break;
            }
            var buffer=new PassengerMotion();
            buffer.Push(before,0);
            buffer.Push(after,now,reason=="not visible"?null:trip);
            var feet=after.feet;
            float yaw=after.yaw;
            Assert.IsFalse(buffer.StepThroughDoor(trip,now,ref feet,ref yaw));
            Assert.AreEqual(after.feet,feet);
            Assert.AreEqual(after.yaw,yaw);
        }

        [TestCase("stale")]
        [TestCase("block")]
        [TestCase("hidden")]
        [TestCase("motion off")]
        [TestCase("closed")]
        [TestCase("moved")]
        public void ACancelledStepCannotResumeAfterASignalOrVisibilityGap(string reason)
        {
            var line=new TokyoNetwork(false).Line("C");
            var trip=new TokyoTrip(line,line.Index("日比谷"),1);
            double arrival=line.Timetable.Arrival(trip.Index,trip.Direction,3000);
            trip.SyncTo(arrival+5);
            var buffer=new PassengerMotion();
            buffer.Push(Packet(trip,1),0);
            Assert.AreEqual(Action.Board,trip.Use());
            var end=Packet(trip,2);
            buffer.Push(end,.1,trip);
            var feet=end.feet;
            float yaw=end.yaw;
            Assert.IsTrue(buffer.StepThroughDoor(trip,.1,ref feet,ref yaw));
            switch(reason)
            {
                case "block":buffer.Clear();break;
                case "hidden":buffer.CancelDoor();break;
                case "closed":trip.SyncTo(arrival+trip.Dwell-1);break;
                case "moved":end.feet.z+=.05f;end.sequence++;buffer.Push(end,.2,trip);break;
            }
            feet=end.feet;
            Assert.IsFalse(buffer.StepThroughDoor(reason=="motion off"?null:trip,reason=="stale"?.5:.2,
                ref feet,ref yaw));
            Assert.AreEqual(end.feet,feet);
            trip.SyncTo(arrival+5.5);
            end.sequence++;
            buffer.Push(end,.55,trip);
            Assert.IsFalse(buffer.StepThroughDoor(trip,.55,ref feet,ref yaw));
        }

        // At 15 Hz, a .2 m step should advance .1 m either side of a
        // packet boundary. Resetting the buffer at a route change used to
        // jump straight to the third point and swallow the next footfall.
        static void CheckMovingFrame(TokyoNetwork network,TokyoTrip observer,Pose a,Pose b,Pose c,double clock)
        {
            Assert.True(TokyoPresence.SameTrain(a,b));
            Assert.False(TokyoPresence.SameTrain(b,c));
            a.walking=b.walking=c.walking=true;
            var history=new PassengerMotion();
            foreach(var packet in new[]{a,b,c})
            {
                Assert.True(TokyoPresence.Valid(network,packet,clock),packet.feet.ToString());
                Assert.True(TokyoPresence.TryProject(observer,packet,out _,out _));
                history.Push(packet,(packet.sequence-1)*Tick,observer);
            }
            var early=history.Sample(c,2*Tick);
            var late=history.Sample(c,3*Tick);
            Assert.AreEqual(c.route,early.route);
            Assert.AreEqual(c.direction,early.direction);
            Assert.AreEqual(c.stop,early.stop);
            Assert.AreEqual(c.arrival,early.arrival);
            Assert.True(early.walking && late.walking);
            Assert.Less((early.feet-(a.feet+b.feet)*.5f).magnitude,.0001f);
            Assert.Less((late.feet-(b.feet+c.feet)*.5f).magnitude,.0001f);
            Assert.True(TokyoPresence.TryProject(observer,early,out var start,out var yaw));
            Assert.AreEqual(Vector3.zero,history.FloorTravel(early,yaw,false));
            Assert.True(TokyoPresence.TryProject(observer,late,out var end,out yaw));
            var stride=history.FloorTravel(late,yaw,false);
            Assert.That(stride.magnitude,Is.InRange(.19f,.23f));
            Assert.Less((stride-(end-start)).magnitude,.0002f);
        }

        [TestCase("I","大手町",1)]
        [TestCase("M","新宿",1)]
        [TestCase("M","東京",1)]
        [TestCase("M","赤坂見附",-1)]
        [TestCase("JB","御茶ノ水",-1)]
        public void FriendsKeepWalkingAcrossTheTrackChange(string code,string station,int sign)
        {
            const double clock=780;
            var network=new TokyoNetwork(false);
            var line=network.Line(code);
            var walker=new TokyoTrip(line,line.Index(station),sign);
            var observer=new TokyoTrip(line,walker.Index,sign);
            walker.SyncTo(clock);
            observer.SyncTo(clock);
            var anchor=Packet(walker,0);
            anchor.yaw=180;
            switch(station)
            {
                case "大手町":
                    walker.Feet=new(walker.Side*walker.Mid+1.6f,0,3);
                    walker.Yaw=90;
                    break;
                case "新宿":
                    anchor.feet=new(-119,0,-270);
                    Assert.True(ShinjukuWalk.TryMeet(walker,anchor));
                    walker.Walk(Vector2.up,1.68f);
                    break;
                case "東京":
                    anchor.feet=new(-60,-6.5f,33);
                    Assert.True(walker.Central.Meet(anchor));
                    walker.Walk(Vector2.up,2.67f);
                    break;
                case "赤坂見附":
                    walker.Feet=walker.Akasaka.Track(new(-1.30f,-AkasakaWalk.Rise,3));
                    walker.Yaw=-90;
                    break;
                case "御茶ノ水":
                    walker.Feet=walker.Kanda.Local(new(9.8f,0,3));
                    walker.Yaw=90;
                    break;
            }
            var a=Packet(walker,1);
            walker.Walk(Vector2.up,.2f);
            var b=Packet(walker,2);
            walker.Walk(Vector2.up,.2f);
            CheckMovingFrame(network,observer,a,b,Packet(walker,3),clock);
        }

        [TestCase("M","淡路町",1)]
        [TestCase("S","新宿三丁目",-1)]
        public void WalkingDownTheAisleContinuesAcrossAnArrival(string code,string from,int sign)
        {
            var network=new TokyoNetwork(false);
            var line=network.Line(code);
            var rider=new TokyoTrip(line,line.Index(from),sign);
            rider.SyncTo(line.Timetable.Offset(rider.Index,sign)+5);
            Assert.AreEqual(Action.Board,rider.Use());
            double at=rider.RunStart+line.Timetable.Duration(rider.Index,sign);
            rider.Yaw=0;
            rider.SyncTo(at-.10);
            var a=Packet(rider,1);
            rider.Walk(Vector2.up,.2f);
            rider.SyncTo(at-.04);
            var b=Packet(rider,2);
            rider.Walk(Vector2.up,.2f);
            rider.SyncTo(at+.03);
            CheckMovingFrame(network,rider,a,b,Packet(rider,3),at+.03);
        }

        [TestCase("other stop")] [TestCase("other train")] [TestCase("unseen")]
        [TestCase("stale")] [TestCase("invalid")] [TestCase("jump")]
        public void SimilarCoordinatesAloneNeverCarryOverFootsteps(string reason)
        {
            var line=new TokyoNetwork(false).Line("M");
            var trip=new TokyoTrip(line,line.Index("淡路町"),1);
            double start=line.Timetable.Offset(trip.Index,1);
            trip.SyncTo(start+5);
            if(reason=="other train")Assert.AreEqual(Action.Board,trip.Use());
            var a=Packet(trip,1);
            var b=Packet(trip,2);
            a.walking=b.walking=true;
            b.arrival+=line.Timetable.Interval;
            b.feet.z+=.2f;
            if(reason=="other stop")b.stop=(ushort)line.Index("新大塚");
            if(reason=="invalid")a.feet.y=-.1f;
            if(reason=="jump")b.feet.z+=2;
            var history=new PassengerMotion();
            history.Push(a,0,trip);
            history.FloorTravel(a,a.yaw,false);
            double time=reason=="stale"?.5:Tick;
            history.Push(b,time,reason=="unseen"?null:trip);
            var current=history.Sample(b,time);
            Assert.AreEqual(b.feet,current.feet);
            Assert.AreEqual(Vector3.zero,history.FloorTravel(current,current.yaw,false));
        }

        [Test]
        public void StationMotionKeepsLatestLogicalStateAndUsesShortestTurn()
        {
            var buffer=new PassengerMotion();
            var a=Walk(1,0,350);
            var b=Walk(2,.2f,10);
            var latest=Walk(7,.4f,30);
            latest.coat=4;latest.style=2;latest.ticket=3;latest.wave=true;
            b.feet+=new Vector3(0,.1f,.2f);
            buffer.Push(a,0);
            buffer.Push(b,Tick);
            buffer.Push(latest,2*Tick);
            var visual=buffer.Sample(latest,2*Tick);
            Assert.That((visual.feet-new Vector3(.1f,.05f,1.1f)).magnitude,Is.LessThan(.0001f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(0,visual.yaw)),Is.LessThan(.0001f));
            Assert.That(visual.sequence,Is.EqualTo(7));
            Assert.That(visual.coat,Is.EqualTo(4));
            Assert.That(visual.style,Is.EqualTo(2));
            Assert.That(visual.ticket,Is.EqualTo(3));
            Assert.That(visual.wave,Is.True);
            Assert.That(latest.feet.x,Is.EqualTo(.4f));
            Assert.That(latest.yaw,Is.EqualTo(30));
        }

        [Test]
        public void FinalFootfallUsesTheBufferedWalkAndNotTheNewestStandingPacket()
        {
            var motion=new PassengerMotion();
            var a=Walk(1,0);
            var b=Walk(2,.1f);
            var rest=Walk(3,.2f);
            rest.walking=false;
            motion.Push(a,0);
            motion.Push(b,Tick);
            motion.Push(rest,2*Tick);
            var approaching=motion.Sample(rest,2*Tick);
            Assert.IsTrue(approaching.walking);
            Assert.AreEqual(Vector3.zero,motion.FloorTravel(approaching,0,false));
            var finishing=motion.Sample(rest,3*Tick);
            Assert.IsTrue(finishing.walking);
            Assert.That(motion.FloorTravel(finishing,90,false).z,Is.EqualTo(-.1f).Within(.00001f));
            Assert.IsFalse(motion.Sample(rest,4*Tick).walking);
            Assert.IsFalse(rest.walking);
            Assert.AreEqual(.2f,rest.feet.x);
        }

        [TestCase("stale")]
        [TestCase("hidden")]
        [TestCase("seat")]
        [TestCase("jump")]
        [TestCase("new rider")]
        [TestCase("different train")]
        public void DiscontinuousFramesNeverAddPhantomSteps(string reason)
        {
            var buffer=new PassengerMotion();
            var a=Walk(1,0);
            var b=Walk(2,.3f);
            buffer.Push(a,0);
            buffer.FloorTravel(a,0,false);
            double t=Tick;
            switch(reason)
            {
                case "stale":t=.4;break;
                case "hidden":buffer.ResetFooting();break;
                case "seat":b.seat=1;break;
                case "jump":b.feet.x=6;break;
                case "new rider":b.id++;break;
                case "different train":b.arrival+=90;break;
            }
            buffer.Push(b,t);
            Assert.AreEqual(Vector3.zero,buffer.FloorTravel(buffer.Sample(b,t+.12),90,false));
        }

        [Test]
        public void TrainLocalSampleDoesNotLagTheMovingTrain()
        {
            var buffer=new PassengerMotion();
            // Shiosai passengers use route zero. A carriage moves in the
            // projection step only. Their local Z must stay fixed meanwhile.
            for(uint i=0;i<80;i++)
            {
                var rider=Walk(i,(i%2)*.1f);
                rider.route=0;rider.riding=true;
                buffer.Push(rider,i*Tick);
                var visual=buffer.Sample(rider,i*Tick);
                Assert.That(visual.feet.z,Is.EqualTo(1));
                if(i>1)Assert.That(visual.feet.x,Is.EqualTo(.05f).Within(.0001));
            }
        }

        [Test]
        public void RegularWalkSurvivesAlternatingTwentyMillisecondJitterAndSequenceGaps()
        {
            var buffer=new PassengerMotion();
            var latest=Walk(1,0);
            const double epoch=1000000;
            buffer.Push(latest,epoch);
            uint next=1;
            float previous=0;
            for(int frame=1;frame<=360;frame++)
            {
                double t=frame/60.0;
                double receive=next*Tick+(next%2==1?.02:-.02);
                if(t>=receive)
                {
                    latest=Walk(1+next*3,next*.2f);
                    buffer.Push(latest,epoch+receive);
                    next++;
                }
                float x=buffer.Sample(latest,epoch+t).feet.x;
                if(frame>=14)
                {
                    Assert.That(x-previous,Is.InRange(.04f,.06f),"frame "+frame);
                    Assert.That(x,Is.EqualTo((t-.1)*3).Within(.015),"frame "+frame);
                }
                previous=x;
            }
        }

        [TestCase("board")]
        [TestCase("alight")]
        [TestCase("route")]
        [TestCase("direction")]
        [TestCase("stop")]
        [TestCase("service")]
        [TestCase("seat")]
        [TestCase("stand")]
        [TestCase("otherSeat")]
        [TestCase("teleport")]
        [TestCase("peer")]
        public void DiscontinuitiesTakeEffectImmediately(string change)
        {
            var buffer=new PassengerMotion();
            var a=Walk(1,0,85);
            var b=Walk(2,.2f,-40);
            a.riding=b.riding=true;
            switch(change)
            {
                case "board":a.riding=false;break;
                case "alight":b.riding=false;break;
                case "route":b.route++;break;
                case "direction":b.direction=-1;break;
                case "stop":b.stop++;break;
                case "service":b.arrival+=120;break;
                case "seat":b.seat=1;break;
                case "stand":a.seat=1;break;
                case "otherSeat":a.seat=b.seat=1;break; // Tokyo identifies seats by coordinates.
                case "teleport":a.riding=b.riding=false;b.feet.x=8;break;
                case "peer":b.id++;b.sequence=0;break;
            }
            buffer.Push(a,0);
            buffer.Push(b,Tick);
            var show=buffer.Sample(b,Tick);
            Assert.That(show.feet,Is.EqualTo(b.feet));
            Assert.That(show.yaw,Is.EqualTo(b.yaw));
            if(b.seat>=0)Assert.That(show.walking,Is.False);
        }

        [Test]
        public void PacketLossHoldsLastFeetThenStopsAnimationUntilFreshData()
        {
            var buffer=new PassengerMotion();
            var latest=Walk(2,.2f,32);
            latest.wave=true;
            buffer.Push(Walk(1,0),0);
            buffer.Push(latest,Tick);
            Assert.That(buffer.Sample(latest,.19).feet,Is.EqualTo(latest.feet));
            var stale=buffer.Sample(latest,.9);
            Assert.That(stale.feet,Is.EqualTo(latest.feet));
            Assert.That(stale.walking||stale.wave,Is.False);
            Assert.That(latest.walking&&latest.wave,Is.True);
            var resumed=Walk(4,.4f,90);
            buffer.Push(resumed,1);
            Assert.That(buffer.Sample(resumed,1).feet,Is.EqualTo(resumed.feet));
            Assert.That(buffer.Sample(resumed,1).walking,Is.True);
        }

        [Test]
        public void RejectsOutOfOrderAndMalformedPacketsAcrossSequenceRollover()
        {
            var buffer=new PassengerMotion();
            var latest=Walk(0,.2f,10);
            buffer.Push(Walk(uint.MaxValue,0,30),0);
            buffer.Push(latest,Tick);
            buffer.Push(Walk(0,.9f),Tick+.001);
            buffer.Push(Walk(uint.MaxValue,.6f),Tick+.002);
            buffer.Push(Walk(1,float.NaN),Tick+.003);
            buffer.Push(Walk(2,.7f,float.PositiveInfinity),Tick+.004);
            buffer.Push(Walk(3,.3f),double.NaN);
            buffer.Push(Walk(4,.5f),0);
            var sample=buffer.Sample(latest,2*Tick);
            Assert.That(sample.feet.x,Is.EqualTo(.1f).Within(.0001f));
            Assert.That(sample.yaw,Is.EqualTo(20).Within(.0001f));
            buffer.Clear();
            Assert.That(buffer.Sample(latest,Tick).feet,Is.EqualTo(latest.feet));
            var restart=Walk(0,-.5f);
            buffer.Push(restart,Tick);
            Assert.That(buffer.Sample(restart,Tick).feet,Is.EqualTo(restart.feet));
        }

        [Test]
        public void SameFrameBurstCannotBuildUpAQueueOfFutureMovement()
        {
            var buffer=new PassengerMotion();
            var latest=Walk(0,0);
            for(uint i=0;i<24;i++)
            {
                latest=Walk(i,i*.02f);
                buffer.Push(latest,10);
            }
            float previous=-1;
            for(int frame=0;frame<=12;frame++)
            {
                float x=buffer.Sample(latest,10+frame/60.0).feet.x;
                Assert.That(x,Is.InRange(previous,latest.feet.x));
                previous=x;
            }
            Assert.That(previous,Is.EqualTo(latest.feet.x));
        }
    }
}
