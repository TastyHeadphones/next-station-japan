using UnityEngine;

namespace Shiosai
{
    public sealed partial class Commuter
    {
        // The body follows a continuous path. Feet alternate between fixed
        // points in the station instead of rotating with the hips on curves.
        // Sample analytically so a newly visible passenger joins mid-stride.
        internal void PoseBoarding(Vector3 position,float yaw,double seconds,int seed,
            OtemachiTraffic.Exchange route,OtemachiTraffic.Walker state)
        {
            Body.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            float step=state.BoardStep;
            float amount=Mathf.Clamp01(state.Speed/state.CadenceSpeed);
            float cycle=Mathf.Repeat(.5f*(step+(route.FirstFoot>0?1:0)),1);
            float rest=.117f*Fraction(seed*.73205)-.0585f;
            float transferWeight=Mathf.Max(amount,.65f*Mathf.Sin(Mathf.PI*Mathf.Min(step,1)));
            var pelvis=WeightTransfer(seed,cycle,transferWeight,0,out var transfer,out var high,out var swing);
            float balance=.032f*Mathf.Sin(Offset(seed)*Tau+(float)(seconds*.76%Tau))+.32f*rest;
            float sway=balance*(1-transferWeight)+transfer;
            // Look down while still on the platform. Raise the eyes into
            // the car as the leading heel takes the load on landing six.
            float glance=Mathf.SmoothStep(0,1,(step-3.25f)/1.48f)*Mathf.SmoothStep(1,0,(step-5.14f)/1.19f);
            // The chin follows a third of a footfall later. As the eyes
            // clear the sill the neck is still finishing the downstroke.
            float chin=Mathf.SmoothStep(0,1,(step-3.59f)/1.48f)*Mathf.SmoothStep(1,0,(step-5.48f)/1.19f);
            float load=Mathf.SmoothStep(0,1,(step-5.82f)/.35f)*Mathf.SmoothStep(1,0,(step-6.17f)/.65f);
            float height=Mathf.Lerp(.86f,high,transferWeight)-.019f*load;
            var inverse=Quaternion.Euler(0,-state.Yaw,0);
            float vinyl=route.Vinyl(state.Site);
            var l=BoardShoe(route,state,-1,rest,inverse,vinyl,out float lx,out float ly);
            var r=BoardShoe(route,state, 1,rest,inverse,vinyl,out float rx,out float ry);
            if(contact)
            {
                ShadowOffset((l.z-r.z)*.5f,Mathf.Clamp((rx-lx)*.5f,-.05f,.05f));
                contact.localScale=Vector3.one;
                contact.localPosition=new(-.5f*(lx+rx),.012f,.069f+(l.z+r.z)*.5f);
            }
            // Keep the elbows close while shuffling around the queue and
            // closing the stance. Open the stride for the gap itself.
            float reach=Mathf.SmoothStep(0,1,(step-2.9f)/2.3f)*Mathf.SmoothStep(1,0,(step-6.5f)/1.5f);
            Animate(false,seconds,seed,sway,height,l,r,amount,swing,0,false,0,state.Look,
                pelvis,0,new Vector4(lx,rx,ly,ry),glance,load,chin,walkReach:reach);
        }

        // Leaving the train, set one shoe down just inside the car. The
        // opposite heel lands on the platform when the hips have travelled
        // .78 m. Keep that phase into the ordinary platform walk, so the
        // heel doesn't slide when the passenger turns away from the door.
        const float ExitStrike=.78f;
        internal void PoseAlighting(Vector3 position,float yaw,double seconds,int seed,
            OtemachiTraffic.Exchange route,OtemachiTraffic.Walker state)
        {
            float d=state.Along;
            float amount=Mathf.Clamp01(state.Speed/state.CadenceSpeed);
            float length=Length(seed,state.CadenceSpeed/scale);
            float metres=length*scale;
            int first=route.FirstFoot;
            float cycle=Fraction((d-ExitStrike)/metres+(first>0?.5f:0));
            // The shortest exit lane begins its turn at 1.26 metres.
            if(d>=1.24f)
            {
                Ground(position,yaw,false,seconds,seed,cycle,length,amount,0,0,state.Look);
                return;
            }
            Body.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            float inside=ExitStrike-.5f*metres;
            float start=Mathf.Sqrt(Mathf.Clamp01(d/inside));
            if(d<inside)cycle=Fraction((first>0?.5f:0)+start*.5f);
            var pelvis=WeightTransfer(seed,cycle,1,0,out float transfer,out float high,out float swing);
            float rest=.117f*Fraction(seed*.73205)-.0585f;
            float balance=.032f*Mathf.Sin(Offset(seed)*Tau+(float)(seconds*.76%Tau))+.32f*rest;
            float sway=Mathf.Lerp(balance,transfer,amount);
            float vinyl=route.Vinyl(state.Site);
            var left=ExitShoe(-1,first,d,inside,start,length,rest,pelvis.x,vinyl,seed,out var l);
            var right=ExitShoe(1,first,d,inside,start,length,rest,pelvis.x,vinyl,seed,out var r);
            if(contact)
            {
                ShadowOffset((left.z-right.z)*.5f,(r.x-l.x)*.5f);
                contact.localScale=Vector3.one;
                contact.localPosition=new(-.5f*(l.x+r.x),.012f,.069f+(left.z+right.z)*.5f);
            }
            // Check the gap before committing to the long step. The knee
            // and chest take the load while the eyes find the platform.
            float gaze=Mathf.SmoothStep(0,1,start)*Mathf.SmoothStep(1,0,(d-.37f)/.43f);
            float chin=Mathf.SmoothStep(0,1,(d+.02f)/.34f)*Mathf.SmoothStep(1,0,(d-.5f)/.44f)*start;
            float load=Mathf.SmoothStep(0,1,(d-.71f)/.15f)*Mathf.SmoothStep(1,0,(d-.86f)/.34f);
            float reach=Mathf.SmoothStep(0,1,(length-.69f)/.76f)*Mathf.SmoothStep(0,1,(d-.09f)/.39f);
            Animate(false,seconds,seed,sway,Mathf.Lerp(.86f,high,amount)-.022f*load,
                left,right,amount,swing*amount,0,false,0,state.Look,pelvis*amount,0,
                new Vector4(l.x,r.x,l.y,r.y),gaze,load,chin,walkReach:reach);
        }

        Foot ExitShoe(int side,int first,float d,float inside,float start,float length,float rest,
            float inset,float vinyl,int seed,out Vector2 landing)
        {
            bool car=side==first;
            float strike=car?inside:ExitStrike;
            float phase=(d-strike)/(length*scale);
            if(phase>=0)
            {
                var foot=Step(phase,length,1,0,0,out var roll);
                landing=new Vector2(side*(inset-roll.x),side*roll.y);
                // The rear toe stays on the higher vinyl until push-off.
                float swing=car?Mathf.InverseLerp(.56f,.86f,phase):1;
                float lift=car?.032f*Mathf.Sin(Mathf.PI*swing):0;
                return new(foot.z,foot.y+lift+(1-swing-vinyl)*CarFloor/scale,foot.pitch);
            }
            // Swing from the actual resting stance, matching the heel
            // pivot of Step at contact. The supporting shoe cannot move.
            float u=car?start:Mathf.InverseLerp(inside+.036f,ExitStrike,d);
            float blend=Mathf.SmoothStep(0,1,u);
            float arc=Mathf.Sin(Mathf.PI*u);
            float pitch=.27f*arc*(1-u)-.16f*Mathf.SmoothStep(0,1,(u-.51f)/.49f);
            float pivot=pitch>0?.215f:-.077f;
            float c=Mathf.Cos(pitch),s=Mathf.Sin(pitch);
            float rollZ=pivot*(1-c)+Sole*s;
            float angle=Mathf.Lerp(3+8*Offset(seed+(side<0?2:3)),3,blend);
            float heading=angle*Mathf.Deg2Rad;
            float reach=length*(Mathf.Min(.56f,.738f/length)*.5f-.025f);
            float z=Mathf.Lerp(rest*side,strike/scale+reach,blend)-d/scale;
            float elevation=(1-vinyl-(car?0:blend))*CarFloor/scale;
            float liftZ=(car?.049f:.078f+.049f*u)*arc*arc;
            landing=new Vector2(side*(inset*blend-rollZ*Mathf.Sin(heading)-.017f*arc*arc),side*angle);
            return new(z+rollZ*Mathf.Cos(heading),Sole*c+pivot*s+elevation+liftZ,pitch);
        }

        Foot BoardShoe(OtemachiTraffic.Exchange route,OtemachiTraffic.Walker state,
            int side,float rest,Quaternion inverse,float vinyl,out float shift,out float toe)
        {
            int first=route.FirstFoot==side?1:2;
            int next=first+2*Mathf.FloorToInt((state.BoardStep-first+2)*.5f);
            float u=Mathf.Clamp01((state.BoardStep-next+1-.055f)/.89f);
            var start=route.Landing(next-2,side,scale,rest,out float from);
            var end=route.Landing(next,side,scale,rest,out float to);
            float crossing=next is 6 or 7?1:0;
            // Start the longer reach earlier and flatten peak velocity
            // over the gap. Both endpoints still have zero velocity.
            float rollIn=u*(1-u);
            float weight=Mathf.SmoothStep(0,1,u)+(.48f+.24f*crossing)*rollIn*rollIn*(1-2*u);
            var delta=inverse*(Vector3.Lerp(start-state.Site,end-state.Site,weight)/scale);
            toe=Mathf.DeltaAngle(state.Yaw,Mathf.LerpAngle(from,to,weight));
            // Roll off the toe and clear the sill before the heel drops.
            // The short queue and closing steps need less flexion.
            float arc=Mathf.Sin(Mathf.PI*u);
            float reach=Mathf.Clamp01((end-start).magnitude);
            float pitch=arc*(.38f-.56f*u)*reach+.16f*crossing*arc*arc*(1-2*u);
            // Keep the loose shoe clear of the cuff on the supporting
            // leg, especially on the longer reach over the sill.
            float circle=side*arc*arc*reach*(.013f+.012f*crossing);
            toe+=circle*148;
            float lever=pitch>0?.215f:-.077f;
            float c=Mathf.Cos(pitch),s=Mathf.Sin(pitch);
            float roll=lever*(1-c)+Sole*s;
            float heading=toe*Mathf.Deg2Rad;
            float level=Mathf.Lerp(route.Vinyl(start),route.Vinyl(end),weight);
            float lift=arc*arc*(.025f+.037f*reach+.034f*crossing);
            shift=side*.09f-delta.x-roll*Mathf.Sin(heading)-circle*Mathf.Cos(heading);
            return new(delta.z+roll*Mathf.Cos(heading)-circle*Mathf.Sin(heading),
                Sole*c+lever*s+lift+(level-vinyl)*CarFloor/scale,pitch);
        }
    }
}
