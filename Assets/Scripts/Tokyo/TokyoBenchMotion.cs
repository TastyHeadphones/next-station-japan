using UnityEngine;

namespace Shiosai
{
    // Car-local metres only. The seat claim, movement and network pose
    // always use TokyoTrip directly, including during a reversal.
    public struct TokyoBenchMotion
    {
        TokyoTrip owner;
        Vector3 seat,aisle,correction,oldEye,oldTarget;
        float standingYaw,turnCorrection,initial,orbit,lastTurn,plantTurn;
        Vector2 loadCorrection;
        Quaternion oldLook;
        bool sitting,shoulder,orbitKnown;
        public float Duration {get;private set;}
        public float Elapsed {get;private set;}
        public bool Active=>Elapsed<Duration;
        float Time01=>Duration>0?Mathf.Clamp01(Elapsed/Duration):1;
        float Phase=>Mathf.Lerp(initial,sitting?1:0,Time01);
        float Approach=>Mathf.Clamp01(Phase/.43f);
        float Ready=>Mathf.SmoothStep(0,1,Approach);
        float Release=>Mathf.SmoothStep(1,0,Time01);
        float Side=>Mathf.Sign(seat.x);
        Vector3 Mark=>new(.566f*Side,0,seat.z);
        float AisleYaw=>sitting||owner==null?standingYaw:owner.Yaw;
        internal float Turn
        {
            get
            {
                float direct=Mathf.DeltaAngle(AisleYaw,-90*Side);
                // At lift-off choose the short turn. Once a shoe comes off
                // the floor, panning past the opposite bearing must not
                // switch the whole body to the other side of the arc.
                return sitting || Step>=1?direct:lastTurn+Mathf.DeltaAngle(lastTurn,direct);
            }
        }
        internal float Beats {get;private set;}
        internal float Lead {get;private set;}
        public float Fold=>Mathf.SmoothStep(0,1,(Phase-.43f)/.53f);
        public float Lean=>4*Fold*(1-Fold);
        // On the way down the silk catches up as the cushion takes
        // the weight. Rising, it falls forwards as the legs straighten.
        internal float SilkLoad=>Lean*(.77f+(sitting?1:-1)*.43f*(2*Fold-1));
        // Chest pitch in degrees and cushion compression in metres. A rider
        // getting up loads the feet before lifting the hips. On the way down
        // the shoulders follow contact, then the cushion returns a little.
        public Vector2 Load
        {
            get
            {
                float contact=sitting?Mathf.SmoothStep(0,1,(Phase-.80f)/.14f)*
                    Mathf.SmoothStep(1,0,(Phase-.94f)/.06f):0;
                float brace=sitting?-2.1f*Lean*Fold:6.8f*Lean*Fold;
                // Bring the shoulders over the knees before the pelvis
                // leaves the cushion, easing into the main forward bend.
                if(!sitting)brace+=6.4f*Mathf.SmoothStep(0,1,(1-Phase)/.104f)*
                    Mathf.SmoothStep(0,1,(Phase-.67f)/.22f);
                float blend=Mathf.SmoothStep(1,0,Elapsed/.12f)*Release;
                if(!sitting)blend*=Mathf.SmoothStep(0,1,(Phase-.43f)/Mathf.Max(.0001f,initial-.43f));
                return new Vector2(brace+1.9f*contact,.009f*contact)+loadCorrection*blend;
            }
        }
        public float Step=>Approach;
        public float Facing=>AisleYaw+Turn*Ready+turnCorrection*Release;
        public Vector3 Position
        {
            get
            {
                // Finish the turn on the aisle side of the cushion. Leave
                // the ankles here while the pelvis moves back and down.
                return Vector3.Lerp(Vector3.Lerp(aisle,Mark,Ready),seat,Fold)+correction*Release;
            }
        }
        public Vector3 Target=>Position+new Vector3(-Side*(.18f*Lean+.008f*Load.x),
            Mathf.Lerp(1.609f,1.198f,Fold)-.047f*Lean,0);

        public void Begin(TokyoTrip trip,Vector3 before,float yaw,bool thirdPerson,Vector3 eye,Quaternion view)
            =>Begin(trip,trip.Seated,before,trip.Feet,yaw,thirdPerson,eye,view);

        // A remote rider has no local trip or camera. Both endpoints are
        // received in carriage metres, even on the bend at Kanda.
        internal void BeginPeer(Pose before,Pose after)
            =>Begin(null,after.seat==1,before.feet,after.feet,after.seat==1?before.yaw:after.yaw,
                false,default,Quaternion.identity);

        internal void PeerFacing(float yaw)
        {
            if(sitting)return;
            standingYaw=yaw;
            lastTurn=Turn;
            if(Step>=1)plantTurn=lastTurn;
        }

        void Begin(TokyoTrip trip,bool sit,Vector3 before,Vector3 after,float yaw,bool thirdPerson,
            Vector3 eye,Quaternion view)
        {
            var nextSeat=sit?after:before;
            bool reverse=Active && owner==trip && sitting!=sit && shoulder==thirdPerson &&
                (nextSeat-seat).sqrMagnitude<.000001f;
            float start=reverse?Phase:sit?0:1;
            var prior=reverse?Position:before;
            var load=reverse?Load:Vector2.zero;
            float priorYaw=reverse?Facing:sit?yaw:-90*Mathf.Sign(before.x);
            var target=reverse?Target:before+Vector3.up*(sit?1.609f:1.198f);
            this=default;
            owner=trip;
            sitting=sit;
            seat=nextSeat;
            aisle=sitting?before:after;
            standingYaw=yaw;
            lastTurn=plantTurn=Mathf.DeltaAngle(yaw,-90*Side);
            // Backing out into the aisle or turning all the way around
            // needs another pair of short steps. Keep the order stable
            // throughout the movement, even while looking around.
            var travel=Mark-aisle;
            float across=(Quaternion.Euler(0,-yaw,0)*travel).x;
            Beats=travel.sqrMagnitude>.49f*.49f || Mathf.Abs(Turn)>108?4:2;
            Lead=Mathf.Sign(Mathf.Abs(across)>.08f?across:Turn);
            initial=start;
            Duration=Mathf.Max(.26f,(sitting?1.22f:1.1f)*(sitting?1-start:start));
            shoulder=thirdPerson;
            oldEye=eye;
            oldLook=view;
            oldTarget=target;
            correction=prior-Position;
            loadCorrection=load-Load;
            turnCorrection=Mathf.DeltaAngle(Facing,priorYaw);
        }

        // A landing is fixed in carriage space from touchdown to toe-off.
        // Use the same curve in reverse to rise from the bench. The caller
        // supplies the projected root, so the car can move or round a bend.
        internal Vector3 Landing(float at,float side,float rest,float scale,out float angle)
        {
            float t=Mathf.SmoothStep(0,1,at);
            // Intermediate stance marks retain the heading chosen when the
            // rider stood up. Only the last step aims at the live aisle view.
            float turn=Turn;
            angle=turn*(t-Ready)+(at>0 && at<1?(turn-plantTurn)*(1-t):0);
            var offset=Quaternion.Euler(0,-Facing,0)*((Mark-aisle)*((t-Ready)/scale));
            return offset+Quaternion.Euler(0,angle,0)*new Vector3(.09f*side,0,rest*side);
        }

        public bool Matches(TokyoTrip trip,bool thirdPerson)=>Active && owner==trip &&
            trip.Riding && trip.Seated==sitting && shoulder==thirdPerson &&
            (trip.Feet-(sitting?seat:aisle)).sqrMagnitude<.000001f;

        public void Advance(float dt)
        {
            if(!sitting)
            {
                lastTurn=Turn;
                if(Step>=1)plantTurn=lastTurn;
            }
            Elapsed=Mathf.Min(Duration,Elapsed+Mathf.Max(dt,0));
        }

        public void Frame(ref Vector3 eye,ref Quaternion view,Vector3 destination)
        {
            float w=Mathf.SmoothStep(0,1,Time01);
            var start=oldEye-oldTarget;
            var end=eye-destination;
            // Orbit around the passenger, never through the face. Retract
            // the arm when either view is backed up against a window.
            if(shoulder && start.sqrMagnitude>.16f && end.sqrMagnitude>.16f)
            {
                float a=Mathf.Atan2(start.x,start.z)*Mathf.Rad2Deg;
                float b=Mathf.Atan2(end.x,end.z)*Mathf.Rad2Deg;
                // Unwrap the orbit continuously while the rider pans past
                // the opposite bearing, rather than changing sides at 180°.
                orbit=orbitKnown?orbit+Mathf.DeltaAngle(orbit,b):a+Mathf.DeltaAngle(a,b);
                orbitKnown=true;
                float turn=Mathf.Lerp(a,orbit,w)*Mathf.Deg2Rad;
                float r=Mathf.Lerp(new Vector2(start.x,start.z).magnitude,new Vector2(end.x,end.z).magnitude,w);
                eye=Target+new Vector3(r*Mathf.Sin(turn),Mathf.Lerp(start.y,end.y,w),r*Mathf.Cos(turn));
                eye.x=Mathf.Clamp(eye.x,-1.171f,1.171f);
                eye.y=Mathf.Clamp(eye.y,1.05f,TokyoCarCamera.OverheadClearance(eye.x));
                var aim=Target-eye-Vector3.up*.265f;
                if(aim.sqrMagnitude>.0001f)view=Quaternion.LookRotation(aim);
            }
            else
            {
                eye=Target+Vector3.Lerp(start,end,w);
                view=Quaternion.Slerp(oldLook,view,w);
            }
        }
    }

    public sealed partial class Commuter
    {
        void ApproachBench(Vector3 position,float yaw,TokyoBenchMotion motion,double now)
        {
            float t=motion.Step;
            float beats=motion.Beats;
            float lead=motion.Lead;
            float rest=.117f*Fraction(seed*.73205)-.0585f;
            float swing=Mathf.Sin(Mathf.PI*t);
            float moving=swing*swing;
            float weight=-lead*Mathf.Sin(Mathf.PI*t*beats);
            float idle=.032f*Mathf.Sin(Offset(seed)*Tau+(float)(now*.76%Tau))+.32f*rest;
            float sway=idle*(1-moving)+.032f*weight;
            Foot Target(float side,out float shift,out float toe)
            {
                float first=side==lead?0:1;
                float step=first+(beats==4 && t*beats>=first+1?2:0);
                // Centre each planted interval over the hips. At either
                // endpoint keep the original, slightly staggered stance.
                float from=step<=1?0:(step-.5f)/beats;
                float to=step>=beats-2?1:(step+1.5f)/beats;
                float u=Mathf.Clamp01((t*beats-step-.025f)/.95f);
                var a=motion.Landing(from,side,rest,scale,out float start);
                var b=motion.Landing(to,side,rest,scale,out float end);
                float f=u*u*u*(10+u*(6*u-15));
                float lift=Mathf.Sin(Mathf.PI*u);
                lift*=lift;
                var local=Vector3.Lerp(a,b,f);
                toe=Mathf.Lerp(start,end,f)+side*8;
                shift=side*.09f-local.x-side*.021f*lift;
                if(u<=0 || u>=1)return new(local.z,Floor+Sole);
                // Back towards the bench toes up, then lower the forefoot
                // before the heel. The same path runs in reverse on rising.
                // Pivot about the sole midpoint so the ankle follows the
                // roll without adding travel or lift to the whole shoe.
                float reach=Mathf.Clamp01((b-a).sqrMagnitude*7);
                float pitch=-(.104f+.056f*reach)*lift*Mathf.Sin(Tau*u);
                float c=Mathf.Cos(pitch),s=Mathf.Sin(pitch);
                float roll=.069f*(1-c)+Sole*s;
                float heading=toe*Mathf.Deg2Rad;
                shift-=roll*Mathf.Sin(heading);
                return new(local.z+roll*Mathf.Cos(heading),Floor+Sole*c+.069f*s+.049f*lift,pitch);
            }
            var l=Target(-1,out var lx,out var ly);
            var r=Target(1,out var rx,out var ry);
            Body.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            if(contact)
            {
                ShadowOffset((l.z-r.z)*.5f,Mathf.Clamp((rx-lx)*.5f,-.05f,.05f));
                contact.localScale=Vector3.one;
                contact.localPosition=new(-.5f*(lx+rx),Floor+.012f,.069f+(l.z+r.z)*.5f);
            }
            float hip=.86f-.021f*moving-.01f*weight*weight;
            float lookAhead=Mathf.Clamp(.25f*motion.Turn,-29,29)*moving;
            Animate(false,now,seed,sway,Floor+hip,l,r,.52f*moving,.37f*weight,waving,false,0,
                lookAhead,default,0,new Vector4(lx,rx,ly,ry));
        }

        // Carry the seated pose's contact point and finger direction with
        // the thigh. A shoulder can pitch forward before the legs move at
        // all, so blending the seated joint angles alone sinks the fingers
        // through the knee on rising. Work entirely in the hip frame.
        Quaternion BracePalm(int i,Quaternion seatedChest,Quaternion seatedLeg,
            Vector3 shoulder,float approach)
        {
            var arm=arms[i];
            var wrist=wrists[i];
            var thigh=legs[i];
            var hand=arm.localRotation*wrist.localRotation;
            var palm=shoulder+arm.localRotation*wrist.localPosition+hand*(.34f*Vector3.down);
            var relative=Quaternion.Inverse(seatedLeg)*(seatedChest*palm-thigh.localPosition);
            // Pass outside and above the crease on the way in. Reverse
            // the same arc after pushing off, one hand before the other.
            relative+=new Vector3((2*i-1)*.057f,0,.092f)*(1-approach);
            var inverse=Quaternion.Inverse(torso.localRotation);
            var target=inverse*(thigh.localPosition+thigh.localRotation*relative);
            // Keep the forearm's original twist, including a shifting
            // wrist. Solve the elbow again from the new shoulder position.
            var twist=Quaternion.Inverse(Quaternion.FromToRotation(Vector3.down,hand*Vector3.down))*hand;
            Reach(i,target-arm.localPosition,0);
            wrist.localRotation*=twist;
            var fingers=inverse*thigh.localRotation*Quaternion.Inverse(seatedLeg)*seatedChest*hand*flexion[i];
            return Quaternion.Inverse(arm.localRotation*wrist.localRotation)*fingers;
        }

        // Reuse both live endpoints, including individual build, breath,
        // seated posture and greeting. Solve the knees after moving the hips
        // so neither foot dives under the floor during the transfer of weight.
        internal void PoseBench(Vector3 position,float yaw,TokyoBenchMotion motion,bool wave)
        {
            if(!initialized)Pose(position,yaw,false,false,wave);
            else waving=Mathf.MoveTowards(waving,wave?1:0,Time.deltaTime*4.4f);
            stride=0;
            float fold=motion.Fold;
            double now=Time.timeAsDouble;
            if(fold<=0)
            {
                ApproachBench(position,yaw,motion,now);
                return;
            }
            Ground(position,yaw,false,now,seed,0,0,0,waving,0,0);
            var chest=torso.localRotation;
            var gaze=head.localRotation;
            var left=arms[0].localRotation;
            var right=arms[1].localRotation;
            float lCurl=opening[0],rCurl=opening[1];
            var movingSilk=jacket.GetVector(Drape);
            var lHand=wrists[0].localRotation;
            var rHand=wrists[1].localRotation;
            var lShoulder=arms[0].localPosition;
            var rShoulder=arms[1].localPosition;
            float sway=hips.localPosition.x*(1-fold);
            float up=hips.localPosition.y;
            Ground(position,yaw,true,now,seed,0,0,0,waving,0,0);
            var sittingSilk=jacket.GetVector(Drape);
            var seatedChest=torso.localRotation;
            float lean=motion.Lean;
            var load=motion.Load;
            float seat=.535f/scale;
            var ankles=SeatedAnkles(seed,seat-Floor-Sole-Shin);
            float rest=.117f*Fraction(seed*.73205)-.0585f;
            // Each heel adjusts once near the top of the bend. From then
            // on the ankle-to-hip offset cancels the pelvis travel exactly.
            float travel=.422f/scale;
            float shift=fold*travel;
            bool first=ankles.x<ankles.y;
            // Commit to the knee above the tucked heel. As the other
            // hand arrives, square the shoulders before reaching the
            // cushion. This path also unweights each hand on rising.
            float handSide=first?-1:1;
            float press=lean*Mathf.SmoothStep(1,0,(fold-.46f)/.43f)*(1-waving);
            float roll=handSide*press*(2.15f+.96f*Offset(seed+17));
            float twist=handSide*lean*(4.3f-6.7f*fold)*(1-waving);
            torso.localRotation=Quaternion.Slerp(chest,torso.localRotation,fold)*
                Quaternion.Euler(20*lean+load.x+1.85f*press,twist,-roll);
            head.localRotation=Quaternion.Slerp(gaze,head.localRotation,fold)*
                Quaternion.Euler(-13*lean-.69f*load.x-press,-.72f*twist,.63f*roll);
            float leftSet=Mathf.SmoothStep(0,1,(fold-(first?0:.39f))/.38f);
            float rightSet=Mathf.SmoothStep(0,1,(fold-(first?.39f:0))/.38f);
            Foot SetHeel(float before,float after,float u)
            {
                float distance=after-travel-before;
                float lift=4*u*(1-u)*Mathf.Min(.026f,.009f+.14f*Mathf.Abs(distance));
                return new(before+distance*u+shift,Sole+Floor+lift);
            }
            var l=SetHeel(-rest,ankles.x,leftSet);
            var r=SetHeel( rest,ankles.y,rightSet);
            sway+=.021f*4*(leftSet*(1-leftSet)-rightSet*(1-rightSet));
            // Look at the cushion before committing weight. Brace first
            // with the hand over the foot that has already been placed.
            float glance=4*fold*(1-fold)*(1-fold);
            // Let the chin turn after the eyes. Both motions vanish at
            // either endpoint, even on a reversal with the feet planted.
            float check=lean*(1-.54f*waving);
            head.localRotation*=Quaternion.Euler(2.6f*check,(first?-6:6)*check,0);
            float side=Mathf.Lerp(.28f*(first?-1:1),0,fold)*lean;
            float glanceBack=.28f*Look(now,seed)-.52f*Follow(now,seed);
            Eyes(now,seed,false,false,side+(1-lean)*glanceBack,.05f+.94f*glance,
                waving,.42f*lean*(first?-1:1),.86f*lean);
            float height=Mathf.Min(Mathf.Lerp(up,seat,fold)-load.y/scale,Mathf.Min(l.Limit(sway),r.Limit(sway)));
            hips.localPosition=new(sway,height,0);
            for(int i=0;i<2;i++)
            {
                float lead=(i==0)==first?0:.064f;
                float reach=Mathf.SmoothStep(0,1,(fold-lead)*1.35f);
                var seatedLeg=legs[i].localRotation;
                float toe=Mathf.Lerp(8,3+8*Offset(seed+i+2),i==0?leftSet:rightSet);
                Plant(i,i==0?l:r,height,sway,i==0?-toe:toe);
                var shoulder=arms[i].localPosition;
                arms[i].localPosition=Vector3.Lerp(i==0?lShoulder:rShoulder,shoulder,fold);
                bool bearing=(i==0)==first;
                float reachOut=4*reach*(1-reach)*(i==0?1:1-waving);
                arms[i].localPosition+=new Vector3((2*i-1)*.006f*reachOut,
                    .008f*reachOut+(bearing?-.006f:.003f)*press,.018f*reachOut);
                var arm=Quaternion.Slerp(i==0?left:right,arms[i].localRotation,reach);
                var wrist=Quaternion.Slerp(i==0?lHand:rHand,wrists[i].localRotation,reach);
                var shade=pressure[i];
                float approach=Mathf.SmoothStep(0,1,(fold-lead-.18f)/.47f);
                float support=i==0?1:Mathf.SmoothStep(1,0,waving*3);
                float braceArm=shade.w>0?approach*support:0;
                // Extend the wrist on the way to the knee. Leave the
                // palm free to follow the planted leg once it arrives.
                var bend=Quaternion.Euler(-8*reachOut,(i*2-1)*12*reachOut,0);
                arm*=Quaternion.Euler(-4*reachOut,0,(2*i-1)*(bearing?3:5)*reachOut);
                wrist*=Quaternion.Euler(-6*reachOut,0,0);
                if(braceArm>0)
                {
                    var planted=BracePalm(i,seatedChest,seatedLeg,shoulder,approach);
                    arm=Quaternion.Slerp(arm,arms[i].localRotation,braceArm);
                    wrist=Quaternion.Slerp(wrist,wrists[i].localRotation,braceArm);
                    bend=Quaternion.Slerp(bend,planted,braceArm);
                }
                arms[i].localRotation=arm;
                wrists[i].localRotation=wrist;
                // Ground above leaves the fingers in the seated pose.
                // Carry the standing curl into the reach, spread the
                // palm before loading the knee and relax after contact.
                // This also runs backwards if the passenger stands up.
                float curl=Mathf.Lerp(i==0?lCurl:rCurl,opening[i],reach);
                float brace=4*reach*(1-reach)*lean;
                if(!distant && !newspaper && mapLine==null && !(i==1 && (Carrying || grip)))
                    curl+=(bearing?.44f:.32f)*brace*(i==0?1:1-waving);
                ReleaseFingers(i,curl,bend);
                shade.w*=Mathf.SmoothStep(0,1,(fold-lead-.65f)/.11f);
                ShadeLap(i,shade);
            }
            if(contact)
            {
                ShadowOffset((l.z-r.z)*.5f);
                contact.localPosition=new(0,Floor+.012f,.069f+(l.z+r.z)*.5f);
            }
            jacket.SetVector(Hem,new Vector4(.106f*fold,0,fold,.68f*lean*(first?-1:1)));
            var silk=Vector4.Lerp(movingSilk,sittingSilk,fold);
            float trailing=motion.SilkLoad;
            DrapeSilk(silk.x+(first?-.36f:.36f)*trailing,silk.y+trailing,
                silk.z+(first?1:-1)*lean*(1-2*fold));
            FitSleeves();
        }
    }
}
