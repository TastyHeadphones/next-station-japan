using System;
using UnityEngine;

namespace Shiosai
{
    // One small history per peer. Keep the sender's station or train frame
    // until projection so a moving train never drags a passenger behind it.
    public sealed class PassengerMotion
    {
        const double Tick=1.0/15, Delay=1.5*Tick, Stale=.35;
        const int Capacity=6;

        struct Frame
        {
            public Vector3 feet;
            public float yaw;
            public double time;
            public bool walking;
        }

        readonly Frame[] frames=new Frame[Capacity];
        int head,count;
        Pose last;
        double received;

        // Boarding changes coordinate systems immediately. Keep the old
        // endpoint only for a short, already visible walk through an open gap.
        Pose beforeDoor;
        Vector3 offset,landing;
        DoorWalk doorWalk;
        float duration,side,dwell;
        int riverAxis;
        double began;
        TokyoBenchMotion bench;
        Pose benchOrigin;
        double benchAt,benchUntil,holdUntil;
        bool settled,confirmedBend,awaitingFirstDraw;
        const double MaxBenchPause=2;
        Vector3 previousFooting,doorFooting;
        Quaternion doorRotation;
        bool measured,onStep;

        // Measure stride on the platform or carriage floor, then rotate the
        // displacement into the viewer's CURRENT frame. Subtracting projected
        // positions makes the observer's train and camera move the rider's legs.
        // Only the rendered body consumes this. All decisions use the roster.
        public void ResetFooting()=>measured=false;
        public Vector3 FloorTravel(Pose sample,float projectedYaw,bool stepping)
        {
            if(count==0 || sample.id!=last.id || sample.sequence!=last.sequence ||
                sample.seat>=0 || bench.Active || stepping && duration<=0)
            {
                ResetFooting();
                return Vector3.zero;
            }
            var point=stepping?doorFooting:sample.feet;
            var step=measured && stepping==onStep?point-previousFooting:Vector3.zero;
            previousFooting=point;
            measured=true;
            onStep=stepping;
            if(step.sqrMagnitude<1e-12f)return Vector3.zero;
            var rotation=stepping?doorRotation:Quaternion.Euler(0,Mathf.DeltaAngle(sample.yaw,projectedYaw),0);
            return rotation*step;
        }

        public void CancelDoor()
        {
            duration=0;
            riverAxis=0;
            beforeDoor=default;
        }

        public void CancelBench()
        {
            bench=default;
            settled=confirmedBend=awaitingFirstDraw=false;
            holdUntil=0;
        }
        public void Clear(){count=0;CancelDoor();CancelBench();ResetFooting();}

        void AdvanceBench(double now)
        {
            if(!bench.Active)return;
            // A suspended frame isn't a second of visible motion. Charge
            // at most one short step, including all packets in that frame.
            // Don't accumulate an unbounded delay under repeated stalls.
            if(now>benchUntil){CancelBench();return;}
            bench.Advance((float)Math.Min(.1,now-benchAt));
            benchAt=now;
        }

        static bool Still(Pose p)=>p.riding && !p.walking && !p.reading;

        // Walking is drawn 100 ms behind the wire. An action starting at
        // the most recent packet would skip the final part of that stride.
        // Only carry a short walking segment into an already verified action.
        bool Approach(double now,out Pose from)
        {
            from=last;
            if(count<2 || now-received>=Stale)return false;
            from=Sample(last,now);
            return from.walking && (from.feet-last.feet).sqrMagnitude<=.35f*.35f;
        }

        bool ResumeBench(TokyoTrip viewer,Pose next,double now)
        {
            // A fresh packet ends the stall. Never extrapolate a stale
            // pose, resurrect a cancelled action or bridge a train change.
            if(now-received>=MaxBenchPause || !Still(next) ||
               !TokyoPresence.SameTrain(last,next))return false;
            if(last.seat!=next.seat)return settled && !bench.Active;
            if(!confirmedBend || !TokyoPresence.SameTrain(benchOrigin,next))return false;
            // For an interrupted action recheck the original endpoint too.
            // The unchanged destination is checked again below.
            var network=viewer.Line.Network;
            return TokyoPresence.Valid(network,benchOrigin,viewer.SyncSeconds) &&
                TokyoPresence.Valid(network,next,viewer.SyncSeconds) &&
                TokyoPresence.TryProject(viewer,benchOrigin,out _,out _) &&
                TokyoPresence.TryProject(viewer,next,out _,out _);
        }

        void UpdateBench(TokyoTrip viewer,Pose next,double now)
        {
            // Standing can close the pocket guide in the same packet. The
            // new pose hides the paper before the body rises. Keep the old
            // seated endpoint for that rise, never a currently open guide.
            if(viewer is not {Shared:true} || !last.riding || !next.riding ||
                next.reading || (holdUntil>0 && now>holdUntil) ||
                (now-received>=Stale && !ResumeBench(viewer,next,now)) ||
                !(TokyoPresence.SameTrain(last,next) ||
                  TokyoPresence.AcrossArrival(viewer.Line.Network,last,next,viewer.SyncSeconds)))
            {
                CancelBench();
                return;
            }
            holdUntil=0;
            if(last.seat==next.seat)
            {
                // Seated heartbeats reset the walk buffer, not the bend.
                // A correction or a first walking step takes priority.
                if((next.feet-last.feet).sqrMagnitude>.000001f || next.walking)CancelBench();
                else AdvanceBench(now);
                return;
            }
            var network=viewer.Line.Network;
            var line=TokyoPresence.Line(network,next);
            var standing=next.seat==1?last:next;
            if(line==null || line.Car(last.feet.z)!=line.Car(next.feet.z) ||
               Mathf.Abs(last.feet.z-next.feet.z)>.35f ||
               (next.seat<0 && (next.walking || Mathf.Abs(next.feet.x)>.001f)) ||
               Mathf.Abs(standing.feet.x)>.62f ||
               !TokyoPresence.Valid(network,last,viewer.SyncSeconds) ||
               !TokyoPresence.Valid(network,next,viewer.SyncSeconds) ||
               !TokyoPresence.TryProject(viewer,last,out _,out _) ||
               !TokyoPresence.TryProject(viewer,next,out _,out _))
            {
                CancelBench();
                return;
            }
            confirmedBend=settled && !bench.Active && Still(next) && TokyoPresence.SameTrain(last,next);
            benchOrigin=last;
            AdvanceBench(now);
            var start=last;
            if(next.seat==1 && !bench.Active && Approach(now,out var approach) &&
                line.Car(approach.feet.z)==line.Car(next.feet.z) &&
                Mathf.Abs(approach.feet.z-next.feet.z)<=.35f && Mathf.Abs(approach.feet.x)<=.62f &&
                TokyoPresence.Valid(network,approach,viewer.SyncSeconds) &&
                TokyoPresence.TryProject(viewer,approach,out _,out _))start=approach;
            bench.BeginPeer(start,next);
            awaitingFirstDraw=true;
            benchAt=now;
            benchUntil=now+bench.Duration+MaxBenchPause;
        }

        // Keep both seat authority and voice eligibility on the latest packet.
        // Rotate the visual offset into the projected car's current frame.
        public bool StepAtBench(TokyoTrip viewer,Pose sample,double now,ref Vector3 position,
            ref float yaw,out TokyoBenchMotion motion)
        {
            motion=default;
            if(!bench.Active)return false;
            if(viewer is not {Shared:true} || !double.IsFinite(now) || now<benchAt || now<received ||
               sample.id!=last.id || sample.sequence!=last.sequence ||
               !TokyoPresence.TryProject(viewer,last,out _,out _))
            {
                CancelBench();
                return false;
            }
            if(now-received>=Stale)
            {
                // After a suspended frame the host can render before Mirror
                // drains its queue. Hold the last visible phase for up to
                // 100 ms. Only a fresh matching packet may advance it.
                // Continuous renders during a network outage still cancel.
                // A host's first seat packet can also land in Mirror's
                // late update AFTER the previous draw. If the very next
                // frame stalls, the last visible pose is still the origin.
                // Keep it still, with the same deadline as a mid-step hold.
                if(holdUntil==0 && confirmedBend && (bench.Elapsed>0 || awaitingFirstDraw) &&
                   now-benchAt>=Stale)
                    holdUntil=System.Math.Min(now+.1,benchUntil);
                if(holdUntil==0 || now>holdUntil || now-received>=MaxBenchPause)
                {
                    CancelBench();
                    return false;
                }
            }
            else
            {
                AdvanceBench(now);
                if(!bench.Active)return false;
                bench.PeerFacing(sample.yaw);
            }
            float angle=Mathf.DeltaAngle(sample.yaw,yaw);
            position+=Quaternion.Euler(0,angle,0)*(bench.Position-sample.feet);
            yaw=bench.Facing+angle;
            awaitingFirstDraw=false;
            motion=bench;
            return true;
        }

        void BeginDoor(TokyoTrip viewer,Pose next,double now)
        {
            if(viewer==null || !viewer.Shared || last.riding==next.riding || last.seat!=-1 || next.seat!=-1 ||
                !TokyoPresence.SameTrain(last,next) || Math.Abs(last.arrival-next.arrival)>.05)return;
            var network=viewer.Line.Network;
            var rider=next.riding?next:last;
            var walker=next.riding?last:next;
            bool river=TokyoPresence.River(network,rider);
            if(!TokyoPresence.OnPlatform(network,walker) || !TokyoPresence.Valid(network,rider,viewer.SyncSeconds) ||
                !TokyoPresence.TryProject(viewer,walker,out var platform,out _) ||
                !TokyoPresence.TryProject(viewer,rider,out var train,out float heading) ||
                !river && Mathf.Abs(Mathf.DeltaAngle(heading,rider.yaw))>.01f)return;
            var line=TokyoPresence.Line(network,rider);
            var stop=line.Stops[rider.stop];
            dwell=TokyoTrip.DwellAt(stop);
            float phase=(float)(viewer.SyncSeconds-rider.arrival);
            if(TokyoTrip.DoorsAt(phase,dwell)<=.97f)return;

            // Express the walker in the stopped carriage's axes. Projection
            // handles both station bearings and a viewer on the opposite track.
            // At the river the two railways face opposite directions. Keep
            // the step in the rider's frame even if the viewer changes tracks.
            var outside=river?KandaWalk.Track(line.Code,rider.direction,walker.feet):platform-train+rider.feet;
            side=Mathf.Sign(outside.x);
            if(river && side!=KandaWalk.PlatformSide(line.Code,rider.direction))return;
            if(viewer.Line==line && viewer.Index==rider.stop && viewer.Direction==rider.direction &&
                side!=viewer.Side)return;
            float edge=outside.x*side;
            float door=line.DoorNear(rider.feet.z);
            if(Mathf.Abs(outside.y)>.01f || edge<1.93f || edge>4.23f ||
                Mathf.Abs(outside.z-door)>1.38f || Mathf.Abs(rider.feet.z-door)>1.22f ||
                rider.feet.x*side<-.66f)return;
            var end=next.riding?rider.feet:outside;
            if(Mathf.Abs(end.z-door)>.01f || Mathf.Abs(end.x*side-(next.riding?.28f:2.77f))>.01f)return;
            riverAxis=river?KandaWalk.Axis(line.Code):0;
            var gap=river?outside-rider.feet:platform-train;
            offset=next.riding?gap:-gap;
            beforeDoor=last;
            if(Approach(now,out var from) &&
                (next.riding?TokyoPresence.OnPlatform(network,from):TokyoPresence.Valid(network,from,viewer.SyncSeconds)) &&
                TokyoPresence.TryProject(viewer,from,out var projected,out _))
            {
                var start=river?(next.riding?KandaWalk.Track(line.Code,rider.direction,from.feet):from.feet):
                    end+projected-(next.riding?train:platform);
                float across=start.x*side;
                if(Mathf.Abs(start.y)<=.01f && (next.riding?
                    across is >=1.93f and <=4.23f && Mathf.Abs(start.z-door)<=1.38f:
                    across>=-.66f && Mathf.Abs(start.z-door)<=1.22f))
                {
                    offset=start-end;
                    beforeDoor=from;
                }
            }
            var via=new Vector3(side*(next.riding?1.91f:1.13f),0,door)-end;
            doorWalk=new DoorWalk(offset,via,Vector3.zero);
            duration=Mathf.Min(doorWalk.Seconds,Mathf.Max(.42f,dwell-phase-2.11f));
            landing=next.feet;
            began=now;
        }

        // Apply only to a successfully projected model. Never interpolate
        // the stored pose used for voice, pairing, tickets or seat ownership.
        public bool StepThroughDoor(TokyoTrip viewer,double now,ref Vector3 position,ref float yaw)
        {
            if(duration<=0)return false;
            double elapsed=now-began;
            if(viewer==null || !viewer.Shared || !double.IsFinite(now) || now<received || now-received>=Stale ||
                elapsed>=duration || TokyoTrip.DoorsAt((float)(viewer.SyncSeconds-last.arrival),dwell)<=.5f ||
                !TokyoPresence.TryProject(viewer,beforeDoor,out var start,out float fromYaw))
            {CancelDoor();return false;}
            var rotation=Quaternion.identity;
            if(riverAxis!=0)
            {
                KandaRail.Frame(viewer,out _,out rotation);
                if(riverAxis<0)rotation*=Quaternion.Euler(0,180,0);
            }
            if((start-position-rotation*offset).sqrMagnitude>.0004f){CancelDoor();return false;}
            float t=(float)(elapsed/duration);
            doorFooting=doorWalk.Position(t);
            doorRotation=rotation;
            position+=rotation*doorFooting;
            float facing=side*(last.riding?-90:90);
            if(riverAxis!=0)facing+=rotation.eulerAngles.y;
            yaw=t<.5f?Mathf.LerpAngle(fromYaw,facing,Mathf.SmoothStep(0,1,2*t)):
                Mathf.LerpAngle(facing,yaw,Mathf.SmoothStep(0,1,2*t-1));
            return true;
        }

        // Changing the track selected by a walk or the stop named by a
        // through service needn't change the floor under the rider's feet.
        // Keep the visual delay only where both packets are in one common
        // frame and this observer can actually see each endpoint now.
        bool SameFloor(Pose next,TokyoTrip viewer)
        {
            if(TokyoPresence.SameTrain(last,next))return true;
            if(viewer is not {Shared:true} || !last.walking && !next.walking)return false;
            var network=viewer.Line.Network;
            if(next.riding)
            {
                if(!TokyoPresence.AcrossArrival(network,last,next,viewer.SyncSeconds))return false;
            }
            else if(!TokyoPresence.Visible(network,last,next) ||
                    !TokyoPresence.Valid(network,last,viewer.SyncSeconds) ||
                    !TokyoPresence.Valid(network,next,viewer.SyncSeconds))return false;
            return TokyoPresence.TryProject(viewer,last,out _,out _) &&
                TokyoPresence.TryProject(viewer,next,out _,out _);
        }

        // Call only for accepted poses, using the receiver's unscaled clock.
        // Several other messages also advance sequence, so gaps are not time.
        public void Push(Pose pose,double now,TokyoTrip visibleIn=null)
        {
            if(!double.IsFinite(now) || !float.IsFinite(pose.feet.sqrMagnitude) ||
               !float.IsFinite(pose.yaw) || !double.IsFinite(pose.arrival))return;

            double stamp=now;
            if(count!=0 && last.id==pose.id)
            {
                if(!RideSession.Newer(pose.sequence,last.sequence) || now<received)return;
                double gap=now-received;
                if(bench.Active || last.seat!=pose.seat)UpdateBench(visibleIn,pose,now);
                // Recovery requires two consecutive stationary snapshots
                // before the action. A single sighting is not an anchor.
                settled=visibleIn is {Shared:true} && gap<Stale && Still(last) && Still(pose) &&
                    last.seat==pose.seat && TokyoPresence.SameTrain(last,pose) &&
                    (last.feet-pose.feet).sqrMagnitude<=.000001f;
                // Allow for running, stairs and a lost update. Larger changes
                // are jumps, even when both ends are in the same station.
                float reach=Mathf.Clamp(.5f+7*(float)gap,1.25f,2.25f);
                if(gap>=Stale || last.seat>=0 || pose.seat>=0 || last.riding!=pose.riding ||
                   (last.feet-pose.feet).sqrMagnitude>reach*reach || !SameFloor(pose,visibleIn))
                {
                    ResetFooting();
                    CancelDoor();
                    if(gap<Stale)BeginDoor(visibleIn,pose,now);
                    count=0;
                }
                else if(gap<2*Tick)
                {
                    // Smooth arrival jitter toward the expected cadence, but
                    // bound clock drift even at low frame rates or in bursts.
                    double expected=frames[head].time+Tick;
                    stamp=Math.Clamp(expected+.2*(now-expected),now-Tick*.5,now+Tick*.5);
                }
                // More than one update can arrive before the model is drawn
                // again. A changed landing cancels the step even in a burst.
                if(duration>0 && (Math.Abs(pose.arrival-beforeDoor.arrival)>.05 ||
                    (pose.feet-landing).sqrMagnitude>.000004f))CancelDoor();
            }
            else Clear();

            // Collapse excess packets delivered together instead of building
            // latency or introducing zero-length interpolation segments.
            if(count==0 || stamp>frames[head].time)
            {
                head=(head+1)%Capacity;
                if(count<Capacity)count++;
            }
            frames[head]=new Frame {feet=pose.feet,yaw=pose.yaw%360f,time=stamp,walking=pose.walking};
            last=pose;
            received=now;
        }

        // Return a display copy. Never write it back to the roster or use it
        // for proximity, seat ownership, reconnect anchors or other decisions.
        public Pose Sample(Pose latest,double now)
        {
            if(latest.seat>=0)latest.walking=false;
            if(count==0 || latest.id!=last.id || latest.sequence!=last.sequence ||
                !double.IsFinite(now) || now-received>=Stale)
            {
                latest.walking=latest.wave=latest.reading=false;
                return latest;
            }
            double target=now-Delay;
            var right=frames[head];
            if(target>=right.time)return latest; // No prediction through walls or doors.
            for(int i=1;i<count;i++)
            {
                var left=frames[(head-i+Capacity)%Capacity];
                if(target>=left.time)
                {
                    float t=(float)((target-left.time)/(right.time-left.time));
                    latest.feet=Vector3.Lerp(left.feet,right.feet,t);
                    latest.yaw=Mathf.LerpAngle(left.yaw,right.yaw,t);
                    // Keep the feet in phase with the delayed translation.
                    // Gesture, ticket and appearance still use the latest data.
                    latest.walking=latest.seat<0 && (left.walking || right.walking) &&
                        (right.feet-left.feet).sqrMagnitude>1e-8f;
                    return latest;
                }
                right=left;
            }
            latest.feet=right.feet;
            latest.yaw=right.yaw;
            latest.walking=latest.seat<0 && right.walking;
            return latest;
        }
    }
}
