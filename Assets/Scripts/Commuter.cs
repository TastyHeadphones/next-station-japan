using UnityEngine;
using UnityEngine.Rendering;
using static Shiosai.Geometry;
using Part=Shiosai.PassengerTailor.Part;

namespace Shiosai
{
    public sealed class Commuter
    {
        public readonly Transform Body;
        readonly Transform hips,torso,head,contact;
        readonly Transform[] arms=new Transform[2],wrists=new Transform[2],legs=new Transform[2],calves=new Transform[2];
        readonly MeshFilter[] meshes=new MeshFilter[10];
        readonly MeshRenderer[] cloth=new MeshRenderer[10];
        readonly Part[] parts=new Part[10];
        readonly bool portrait;
        readonly float phase;
        int count,style=-1,colour=-1;
        float scale,stride,waving;

        public Commuter(Transform parent,int colour,int style,bool portrait=false)
        {
            this.portrait=portrait;
            phase=style*2.375f;
            Body=Root("Passenger",parent);
            hips=Root("Hips",Body);
            if(!portrait)contact=Tailor.Contact(Body);
            Transform Joint(Part part,Transform anchor,Vector3 offset)
            {
                var t=Root(part.ToString(),anchor,offset);
                if(portrait)t.gameObject.layer=PassengerStudio.Layer;
                meshes[count]=t.gameObject.AddComponent<MeshFilter>();
                var renderer=t.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=Tailor.Cloth;
                renderer.lightProbeUsage=LightProbeUsage.Off;
                if(portrait)renderer.shadowCastingMode=ShadowCastingMode.Off;
                cloth[count]=renderer;
                parts[count++]=part;
                return t;
            }
            torso=Joint(Part.Jacket,hips,Vector3.zero);
            head=Joint(Part.Head,torso,new(0,.647f,.037f));
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                arms[i]=Joint(Part.Sleeve,torso,new(s*.2f,.438f,0));
                wrists[i]=Joint(i==0?Part.LeftHand:Part.RightHand,arms[i],new(0,-.265f,0));
                legs[i]=Joint(Part.Leg,hips,new(s*.09f,0,0));
                calves[i]=Joint(Part.Shin,legs[i],new(0,-.412f,0));
            }
            Dress(colour,style%PassengerTailor.Styles);
        }

        public void Dress(int jacket,int profile)
        {
            if(profile==style && jacket==colour)return;
            var props=Tailor.Dye;
            props.SetColor("_Jacket",Paint(jacket));
            props.SetFloat("_Studio",portrait?1:0);
            for(int i=0;i<count;i++)
            {
                if(profile!=style)meshes[i].sharedMesh=Tailor.Get(profile,parts[i]);
                if(jacket!=colour)cloth[i].SetPropertyBlock(props);
            }
            style=profile;colour=jacket;
            scale=style switch {1=>.953f,2=>1.036f,3=>.984f,4=>.967f,5=>1.021f,_=>1};
            Body.localScale=Vector3.one*scale;
        }

        public void Pose(Vector3 position,float yaw,bool seated,bool walking,bool wave=false)
        {
            Body.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            float dt=Time.deltaTime,now=Time.time;
            stride=Mathf.MoveTowards(stride,walking && !seated?1:0,dt*6);
            waving=Mathf.MoveTowards(waving,wave?1:0,dt*4.4f);
            if(contact)contact.localPosition=new(0,.012f,seated?.427f:.049f);
            float cycle=phase+now*6.75f;
            float swing=Mathf.Sin(cycle)*stride;
            float breath=Mathf.Sin(phase+1.85f*now);
            hips.localPosition=new(.014f*swing,seated?.535f/scale:.866f-.039f*swing*swing,0);
            torso.localRotation=Quaternion.Euler((seated?8:1.75f)+breath*.38f,swing*7,-swing*2);
            head.localRotation=Quaternion.Euler((seated?8:-1)+1.1f*breath,
                Mathf.Sin(phase+now*.68f)*(portrait?2:9)-swing*6,.68f*breath);
            for(int i=0;i<2;i++)
            {
                float s=i*2-1;
                float raise=i==1?waving:0;
                // The forearm pivots at the elbow, so a seated hand can rest
                // over the lap and a greeting does not lift a rigid sleeve.
                float elbow=Mathf.Lerp(seated?-71:-11-6*stride,-8,raise);
                arms[i].localRotation=Quaternion.Euler(Mathf.Lerp(seated?-12:3+swing*s*23,-17,raise),
                    0,s*Mathf.Lerp(seated?3:6,103,raise));
                wrists[i].localRotation=Quaternion.Euler(elbow,(seated?-s*19:0)*(1-raise),
                    Mathf.Lerp(seated?-s*14:-s*4,53+Mathf.Sin(now*12)*16,raise));
                float bend=seated?88:Mathf.Pow(Mathf.Max(0,s*Mathf.Cos(cycle)),2)*42*stride;
                legs[i].localRotation=Quaternion.Euler(seated?-86:-swing*s*24-bend*.49f,0,0);
                calves[i].localRotation=Quaternion.Euler(bend,0,0);
            }
        }
    }

    public sealed partial class Journey
    {
        readonly Commuter[] locals=new Commuter[14];
        static readonly int[] Regulars={1,8,18,21};
        Commuter myself;
        Soundscape sound;

        partial void InitLife()
        {
            for(int i=0;i<locals.Length;i++) locals[i]=new Commuter(original,Palette[(i+3)%6],i);
            if(!Silent)sound=new Soundscape(transform,Car);
        }

        partial void UpdateLife()
        {
            var state=Playing?Train:new Line.State(2,5);
            myself??=new Commuter(original,Palette[Coat],Style);
            myself.Dress(Palette[Coat],Style);
            bool visible=Playing && Shoulder && (rig.transform.position-Position-Rider.Eye).sqrMagnitude>.25f;
            myself.Body.gameObject.SetActive(visible);
            if(visible) myself.Pose(Position,Rider.Seat>=0?(Rider.Feet.x<0?90:-90):Rider.Yaw,Rider.Seat>=0,moving,waveUntil>Time.time);
            for(int i=0;i<Regulars.Length;i++)
            {
                var p=Line.Seat(Regulars[i]);
                locals[i].Pose(p+Vector3.forward*state.Z,p.x>0?-90:90,true,false);
            }
            for(int i=0;i<9;i++)
            {
                var npc=locals[i+4];
                float stop=Line.Stops[i/3];
                bool near=Mathf.Abs(rig.transform.position.z-stop)<145;
                npc.Body.gameObject.SetActive(near);
                if(!near) continue;
                float phase=(float)Clock*(.042f+i*.0007f)+i*.274f;
                if(!Playing) phase=i*.274f+Time.time*.032f+.138f;
                if(i%3==0) npc.Pose(new(-4.6f,0,stop+Mathf.PingPong(phase,1)*(Playing?31:23)-(Playing?15:7)),phase%2<1?0:180,false,true);
                if(i%3==1) npc.Pose(new(-7.236f,0,stop+12.62f),90,true,false);
                if(i%3==2) npc.Pose(new(-3.3f,0,stop-4.94f),63,false,false);
            }
            // One changing passenger transfers between the platform and far vestibule.
            var walker=locals[13];
            float u=state.Time;
            float phaseOut=Mathf.Clamp01((u-2.6f)/3.47f);
            float phaseIn=Mathf.Clamp01((u-state.Trip.Dwell+9)/3.5f);
            float blend=phaseOut-phaseIn;
            walker.Pose(new(.62f-blend*4.37f,0,state.Z+6.4f),u<state.Trip.Dwell*.5f?-90:90,false,blend>0&&blend<1);
            sound?.Tick(state,sky.Weather,moving,step,Rider.Riding,Playing,VolumeLevel);
        }

        partial void PlayEffect(Action action) => sound?.Effect(action);
    }
}
