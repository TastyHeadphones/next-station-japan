using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Shiosai
{
    // Original, mono 24 kHz sources. Loops are generated once, then spatialized
    // by Unity. Pitch follows wheel speed, independent of the rendering rate.
    public sealed class Soundscape
    {
        const int Rate=24000;
        readonly AudioSource air,rain,rails,motor,pa,shoes;
        readonly AudioClip ding,gate,door,brake,announcement,foot;
        int lastIndex=-1, footIndex=-1;
        float lastTime;
        public Soundscape(Transform parent,Transform car)
        {
            AudioSource Source(Transform t,bool spatial,float height=1)
            {
                var obj=Geometry.Root("Audio",t,Vector3.up*height);
                var src=obj.gameObject.AddComponent<AudioSource>();
                src.spatialBlend=spatial?1:0;
                src.minDistance=5;
                src.maxDistance=54;
                src.dopplerLevel=.21f;
                src.rolloffMode=AudioRolloffMode.Linear;
                src.playOnAwake=false;
                return src;
            }
            var random=new System.Random(13);
            float Noise() => (float)(random.NextDouble()*2-1);
            float low=0, high=0;
            air=Source(parent,false);
            Loop(air,Clip("Sea air",6,t=>{
                low=Lerp(low,Noise(),.013f);
                float bird = t%3;
                return low*2+Sin(2*PI*(1840*bird+220*Sin(4*bird)))*.09f*Exp(-14*bird);
            }));
            rain=Source(parent,false);
            Loop(rain,Clip("Rain on tin",4,t=>{
                high=Lerp(high,Noise(),.36f);
                return high*.47f+Noise()*.056f;
            }));
            motor=Source(parent,true,-.17f);
            Loop(motor,Clip("Inverter",2,t=>.23f*Sin(t*2*PI*74)+.082f*Sin(t*2*PI*151)+.038f*Sin(t*2*PI*302)));
            rails=Source(parent,true,-.44f);
            Loop(rails,Clip("Wheelsets",4,t=>{
                low=Lerp(low,Noise(),.12f);
                float joint=Exp(-34*(t%.72f))+Exp(-34*((t+.14f)%.72f));
                return low*(.66f+joint)+joint*Sin(2*PI*88*t)*.29f;
            }));
            pa=Source(parent,true,2.12f);
            shoes=Source(parent,false);
            ding=Melody("Receipt",.12f,660,990);
            gate=Melody("Gate",.085f,1046,1397);
            door=Melody("Stand clear",.33f,880,554,660);
            announcement=Melody("Sea glass",.26f,440,659,740,988,831,659);
            brake=Clip("Air brake",1.65f,t=>Noise()*.28f*Exp(-2*t)*Min(1,t*19));
            foot=Clip("Footfall",.19f,t=>(Sin(PI*142*t)+Noise())*.39f*Exp(-24*t));
        }

        static void Loop(AudioSource source,AudioClip clip)
        {
            source.clip=clip;
            source.loop=true;
            source.volume=0;
            source.Play();
        }

        static AudioClip Clip(string name,float duration,Func<float,float> sample)
        {
            float[] a=new float[(int)(Rate*duration)];
            for(int i=0;i<a.Length;i++)
                a[i]=Clamp(sample((float)i/Rate),-1,1)*Min(1f,Min(i,a.Length-i)*.003f);
            var clip=AudioClip.Create(name,a.Length,1,Rate,false);
            clip.SetData(a,0);
            return clip;
        }

        static AudioClip Melody(string name,float spacing,params float[] hz)
        {
            return Clip(name,hz.Length*spacing+1,t=>{
                float signal=0;
                for(int j=0;j<hz.Length;j++)
                {
                    float dt=t-j*spacing;
                    if(dt<0) break;
                    float phase=2*PI*hz[j]*dt;
                    signal+=(Sin(phase)+.19f*Sin(phase*2.002f))*.36f*Exp(-5*dt)*Min(dt*90,1);
                }
                return signal;
            });
        }

        public void Attach(Transform car)
        {
            motor.transform.position=car.position-Vector3.up*.17f;
            rails.transform.position=motor.transform.position;
            pa.transform.position=car.position+Vector3.up*2.12f;
        }

        TokyoTrip lastTrip;
        public void City(TokyoTrip trip,bool tunnel,int weather,bool moving,float step,bool active)
        {
            float speed=trip.Speed/23;
            air.volume=tunnel?.012f:.11f;
            rain.volume=weather==1?.15f:0;
            var p=Vector3.forward*(trip.TrainZ+trip.Line.Centre(trip.Line.Car(trip.Feet.z)));
            motor.transform.position=rails.transform.position=p-Vector3.up*.27f;
            pa.transform.position=p+Vector3.up*2.19f;
            motor.volume=active?.074f+speed*.32f:0;
            rails.volume=active?speed*(tunnel?.8f:.56f):0;
            motor.pitch=.28f+1.59f*speed;
            rails.pitch=.16f+1.11f*speed;
            if(!active)return;
            int beat=FloorToInt(step/PI);
            if(moving && beat!=footIndex)shoes.PlayOneShot(foot,.44f);
            footIndex=beat;
            if(lastTrip!=trip||lastTime>trip.Time)lastTime=0;
            if(lastTime<trip.Dwell-4 && trip.Time>=trip.Dwell-4)pa.PlayOneShot(door);
            if(lastTime<trip.Dwell && trip.Moving && trip.Riding)pa.PlayOneShot(announcement,.55f);
            lastTime=trip.Time;lastTrip=trip;
        }

        public void Effect(Action action) =>
            shoes.PlayOneShot(action==Action.Enter||action==Action.Exit?gate:action==Action.Buy||action==Action.Stamp?ding:foot,.63f);

        public void Tick(Line.State s,int weather,bool moving,float step,bool inside,bool playing,float level)
        {
            AudioListener.volume=level;
            motor.transform.position=rails.transform.position=Vector3.forward*s.Z-Vector3.up*.17f;
            pa.transform.position=Vector3.forward*s.Z+Vector3.up*2.12f;
            float speed=s.Speed/22;
            air.volume=inside ? .138f:.32f;
            rain.volume=weather==1?(inside ? .258f:.6f):0;
            motor.pitch=.53f+speed*1.72f;
            motor.volume=.091f+speed*.29f;
            rails.pitch=.22f+speed;
            rails.volume=speed*.84f;
            if(!playing) return;
            int beat=FloorToInt(step/PI);
            if(moving && beat!=footIndex) shoes.PlayOneShot(foot,.46f);
            footIndex=beat;
            if(lastIndex!=s.Index)
            {
                lastTime=0;
                lastIndex=s.Index;
            }
            if(s.Time>=.55f && lastTime<.55f) pa.PlayOneShot(brake,.66f);
            if(s.Time>=s.Trip.Dwell-5.25f && lastTime<s.Trip.Dwell-5.25f) pa.PlayOneShot(door);
            if(s.Time>=s.Trip.Dwell && lastTime<s.Trip.Dwell) pa.PlayOneShot(announcement,.62f);
            if(s.Time>=s.Trip.Duration-8 && lastTime<s.Trip.Duration-8) pa.PlayOneShot(ding);
            lastTime=s.Time;
        }
    }
}
