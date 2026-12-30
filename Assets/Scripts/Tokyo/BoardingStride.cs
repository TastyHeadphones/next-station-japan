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
            float height=Mathf.Lerp(.86f,high,transferWeight);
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
            Animate(false,seconds,seed,sway,height,l,r,amount,swing,0,false,0,state.Look,
                pelvis,0,new Vector4(lx,rx,ly,ry));
        }

        Foot BoardShoe(OtemachiTraffic.Exchange route,OtemachiTraffic.Walker state,
            int side,float rest,Quaternion inverse,float vinyl,out float shift,out float toe)
        {
            int first=route.FirstFoot==side?1:2;
            int next=first+2*Mathf.FloorToInt((state.BoardStep-first+2)*.5f);
            float u=Mathf.Clamp01((state.BoardStep-next+1-.055f)/.89f);
            var start=route.Landing(next-2,side,scale,rest,out float from);
            var end=route.Landing(next,side,scale,rest,out float to);
            float weight=Mathf.SmoothStep(0,1,u);
            var delta=inverse*(Vector3.Lerp(start-state.Site,end-state.Site,weight)/scale);
            toe=Mathf.DeltaAngle(state.Yaw,Mathf.LerpAngle(from,to,weight));
            // Roll off the toe and clear the sill before the heel drops.
            // The short queue and closing steps need less flexion.
            float arc=Mathf.Sin(Mathf.PI*u);
            float reach=Mathf.Clamp01((end-start).magnitude);
            float pitch=arc*(.38f-.56f*u)*reach;
            float lever=pitch>0?.215f:-.077f;
            float c=Mathf.Cos(pitch),s=Mathf.Sin(pitch);
            float roll=lever*(1-c)+Sole*s;
            float heading=toe*Mathf.Deg2Rad;
            float level=Mathf.Lerp(route.Vinyl(start),route.Vinyl(end),weight);
            float lift=arc*arc*(.025f+.037f*reach+(next is 6 or 7?.034f:0));
            shift=side*.09f-delta.x-roll*Mathf.Sin(heading);
            return new(delta.z+roll*Mathf.Cos(heading),
                Sole*c+lever*s+lift+(level-vinyl)*CarFloor/scale,pitch);
        }
    }
}
