using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    public sealed class Commuter
    {
        public readonly Transform Body;
        readonly Transform hips,torso,head;
        readonly Transform[] arms=new Transform[2],legs=new Transform[2],calves=new Transform[2];
        readonly int style;
        readonly float scale;
        float stride;

        public Commuter(Transform parent,int colour,int style,Material period=null)
        {
            this.style=style;
            Body=Root("Passenger",parent);
            hips=Root("Hips",Body);
            scale=.961f+.019f*(style%5);
            Body.localScale=Vector3.one*scale;
            int skin=style%3==1?0xc88765:0xedba94;
            int hair=style%3==0?0x52382f:0x262329;
            int trousers=style%2==0?0x2d3545:0x43454a;
            Geometry g=period?new ShowaMesh(period):new Geometry();
            g.Rod(new(0,0,0),new(0,.49f,0),.175f,colour,Fabric,10,.213f);
            g.Oval(0,.473f,0,.235f,.089f,.158f,colour,Fabric);
            g.Rod(new(0,.46f,0),new(0,.621f,0),.076f,skin,Cabin);
            g.Rod(new(0,.463f,0),new(0,.553f,0),.173f,White,Fabric,10,.102f);
            g.Box(0,.24f,.193f,.016f,.428f,.019f,Ink);
            if(period)
            {
                int tie=style%3==0?0x733127:0x303b51;
                g.Box(0,.391f,.205f,.09f,.198f,.024f,0xe8e0cd,Fabric);
                g.Box(0,.362f,.225f,.042f,.242f,.016f,tie,Fabric);
                g.Box(0,.479f,.219f,.048f,.043f,.043f,tie,Fabric,roll:45);
                for(int k=-1;k<=1;k+=2)
                    g.Box(k*.061f,.357f,.217f,.057f,.298f,.027f,colour,Fabric,roll:-k*17);
                for(int k=0;k<3;k++)g.Oval(0,.056f+k*.078f,.188f,.012f,.012f,.011f,0x191913);
                if(style%3==1)
                    g.Rod(new(0,-.106f,0),new(0,.21f,0),.222f,colour,Fabric,16,.182f);
            }
            else if(style%2==0)
            {
                g.Box(0,.248f,-.208f,.314f,.454f,.173f,0x41414a,Fabric);
                g.Box(0,.194f,-.31f,.26f,.211f,.051f,0x755444,Fabric);
                for(int j=-1;j<=1;j+=2) g.Box(j*.142f,.375f,.135f,.045f,.32f,.042f,0x3a3941,roll:j*4);
            }
            torso=g.Bake("Jacket",hips);
            g.Oval(0,0,.019f,.132f,.159f,.134f,skin,Cabin,12);
            g.Oval(0,.083f,-.011f,.149f,.124f,.155f,hair,0,12);
            g.Oval(-.057f,.091f,.088f,.097f,.074f,.065f,hair);
            g.Oval(0,.009f,-.076f,.144f,.146f,.103f,hair);
            if(style%2==1)g.Oval(0,-.104f,-.103f,.159f,.196f,.102f,hair);
            for(int j=-1;j<=1;j+=2)
            {
                g.Oval(j*.054f,.009f,.141f,.012f,.016f,.009f,Ink);
                g.Box(j*.054f,.039f,.141f,.04f,.007f,.011f,hair);
                g.Oval(j*.124f,-.012f,.015f,.022f,.04f,.025f,skin,Cabin);
            }
            g.Oval(0,-.021f,.15f,.015f,.021f,.016f,skin,Cabin);
            g.Box(0,-.073f,.137f,.051f,.006f,.01f,0x975646);
            if(period&&style%3==0)
            {
                for(int k=-1;k<=1;k+=2)
                    ((ShowaMesh)g).Hoop(new(k*.054f,.009f,.151f),.036f,.004f,0x322418,Metal);
                g.Box(0,.01f,.152f,.041f,.008f,.011f,Ink);
            }
            head=g.Bake("Head",torso,new(0,.678f,0));
            if(period)head.localScale=new Vector3(.805f,.884f,.862f);
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                g.Oval(0,0,0,.087f,.082f,.091f,colour,Fabric);
                g.Rod(Vector3.zero,new(s*.037f,-.485f,.046f),.086f,colour,Fabric,9,.057f);
                g.Oval(s*.037f,-.53f,.058f,.054f,.085f,.047f,skin,Cabin);
                if(period&&i==1&&style%2==0)
                {
                    g.Box(.04f,-.593f,.044f,.031f,.125f,.134f,0x32251e,Fabric);
                    g.Box(.04f,-.743f,.044f,.128f,.263f,.389f,0x38271e,Fabric);
                    g.Box(.04f,-.67f,.044f,.139f,.013f,.413f,0x885b36,Metal);
                }
                arms[i]=g.Bake("Sleeve",torso,new(s*.197f,.433f,0));
                g.Rod(Vector3.zero,new(0,-.415f,0),.096f,trousers,Fabric,9,.079f);
                legs[i]=g.Bake("Thigh",hips,new(s*.089f,0,0));
                g.Oval(0,0,0,.081f,.079f,.084f,trousers,Fabric);
                g.Rod(Vector3.zero,new(0,-.377f,0),.079f,trousers,Fabric,9,.059f);
                g.Oval(0,-.401f,.037f,.074f,.062f,.137f,Ink);
                g.Box(0,-.45f,.041f,.133f,.019f,.223f,Chrome);
                calves[i]=g.Bake("Shin",legs[i],new(0,-.415f,0));
            }
        }

        public void Pose(Vector3 position,float yaw,bool seated,bool walking,bool wave=false)
        {
            Body.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            stride = Mathf.MoveTowards(stride,walking && !seated?1:0,Time.deltaTime*8);
            float phase=style+Time.time*8.9f;
            float swing=Mathf.Sin(phase)*stride;
            hips.localPosition=Vector3.up*(seated ? .542f/scale:.874f+Mathf.Abs(swing)*.04f);
            torso.localRotation=Quaternion.Euler(seated?7:3,0,-swing*2);
            head.localRotation=Quaternion.Euler(seated?10:1,Mathf.Sin(phase*.073f)*9,0);
            for(int i=0;i<2;i++)
            {
                float s=i*2-1;
                arms[i].localRotation=wave&&i==1?Quaternion.Euler(-12,0,147+Mathf.Sin(Time.time*14)*19)
                    :Quaternion.Euler(seated?-48:3+swing*s*21,0,s*(seated?-4:4));
                float bend=seated?88:Mathf.Max(0,s*Mathf.Cos(phase)*32)*stride;
                legs[i].localRotation=Quaternion.Euler(seated?-86:-swing*s*25-bend*.47f,0,0);
                calves[i].localRotation=Quaternion.Euler(bend,0,0);
            }
        }
    }

    public sealed partial class Journey
    {
        readonly Commuter[] locals=new Commuter[14];
        static readonly int[] Regulars={1,8,18,21};
        int jacket=-1;
        Commuter myself;
        Soundscape sound;

        partial void InitLife()
        {
            for(int i=0;i<locals.Length;i++) locals[i]=new Commuter(original,Palette[(i+3)%6],i);
            sound=new Soundscape(transform,Car);
        }

        partial void UpdateLife()
        {
            var state=Playing?Train:new Line.State(2,5);
            if(jacket!=Coat)
            {
                if(myself!=null) Destroy(myself.Body.gameObject);
                jacket=Coat;
                myself=new Commuter(original,Palette[Coat],0);
            }
            bool visible=Playing && ThirdPerson && (rig.transform.position-Position-Rider.Eye).sqrMagnitude>.25f;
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
            sound.Tick(state,sky.Weather,moving,step,Rider.Riding,Playing,VolumeLevel);
        }

        partial void PlayEffect(Action action) => sound.Effect(action);
    }
}
