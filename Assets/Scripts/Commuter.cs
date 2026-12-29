using UnityEngine;
using UnityEngine.Rendering;
using static Shiosai.Geometry;
using Part=Shiosai.PassengerTailor.Part;

namespace Shiosai
{
    public sealed class Commuter
    {
        public readonly Transform Body;
        internal bool Carrying;
        public Vector3 RightGrip=>wrists[1].TransformPoint(new Vector3(0,-.34f,0));
        readonly Transform hips,torso,head,contact;
        readonly Transform[] arms=new Transform[2],wrists=new Transform[2],legs=new Transform[2],calves=new Transform[2];
        readonly MeshFilter[] meshes=new MeshFilter[10];
        readonly MeshRenderer[] cloth=new MeshRenderer[10];
        readonly Part[] parts=new Part[10];
        readonly bool portrait;
        readonly int identity;
        readonly MeshRenderer[] shoes=new MeshRenderer[2];
        readonly MaterialPropertyBlock leather=new();
        static readonly int Ankle=Shader.PropertyToID("_Ankle");
        const float Thigh=.412f,Shin=.364f,Sole=.09f,Tau=2*Mathf.PI;
        int count,style=-1,colour=-1;
        float scale,stride,waving,progress;
        bool initialized,anklesActive;
        int seed;

        public Commuter(Transform parent,int colour,int style,bool portrait=false)
        {
            this.portrait=portrait;
            identity=style;
            leather.SetFloat("_Studio",portrait?1:0);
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
                calves[i]=Joint(Part.Shin,legs[i],new(0,-Thigh,0));
                shoes[i]=cloth[count-1];
            }
            Dress(colour,style%PassengerTailor.Styles);
        }

        bool saloon;
        internal void InSaloon(bool riding)
        {
            if(saloon==riding || portrait)return;
            saloon=riding;
            int layer=riding?SaloonReflection.Layer:0;
            for(int i=0;i<count;i++)cloth[i].gameObject.layer=layer;
            if(guide)guide.gameObject.layer=layer;
        }

        Transform guide;
        TokyoLine mapLine;
        bool eyesOnly;
        public Vector3 GuideCentre=>guide.position;
        public void ReadMap(TokyoLine line,bool firstPerson=false)
        {
            if(firstPerson!=eyesOnly)
            {
                eyesOnly=firstPerson;
                for(int i=0;i<count;i++)
                    cloth[i].enabled=!eyesOnly || parts[i] is Part.LeftHand or Part.RightHand or Part.Sleeve;
            }
            if(mapLine==line)return;
            mapLine=line;
            if(line==null)
            {
                if(guide)guide.gameObject.SetActive(false);
                return;
            }
            if(!guide)
            {
                guide=Root("Pocket guide",Body);
                if(saloon)guide.gameObject.layer=SaloonReflection.Layer;
                guide.gameObject.AddComponent<MeshFilter>().sharedMesh=Tailor.Guide;
                guide.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Tailor.Cloth;
            }
            guide.gameObject.SetActive(true);
            var paper=Tailor.Dye;
            paper.SetVector("_Rows",PocketGuide.Cards(line));
            paper.SetFloat("_Studio",0);
            guide.GetComponent<MeshRenderer>().SetPropertyBlock(paper);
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
                cloth[i].SetPropertyBlock(props);
            }
            style=profile;colour=jacket;
            anklesActive=false;
            scale=style switch {1=>.953f,2=>1.036f,3=>.984f,4=>.967f,5=>1.021f,_=>1};
            Body.localScale=Vector3.one*scale;
            // Leave room for the toe to pivot outside the rest-pose mesh.
            foreach(var shoe in shoes)shoe.localBounds=new Bounds(new(0,-.25f,0),new(.32f,.78f,.56f));
        }

        public void Pose(Vector3 position,float yaw,bool seated,bool walking,bool wave=false)
        {
            float dt=Time.deltaTime;
            if(!initialized)
            {
                initialized=true;
                // Distinguish two peers with identical clothes, even after a change of outfit.
                seed=identity+Mathf.RoundToInt(position.x*71+position.z*97);
                progress=Offset(seed);
            }
            float length=Length(seed,1.31f);
            stride=seated?0:Mathf.MoveTowards(stride,walking?1:0,dt*7);
            waving=Mathf.MoveTowards(waving,wave?1:0,dt*4.4f);
            if(stride>0)
            {
                var travel=position-Body.position;
                travel.y=0;
                float metres=travel.magnitude;
                // Ignore scene rebases and train motion. The studio walks in place.
                if(portrait || metres>dt*3.8f)metres=dt*1.31f;
                else if(Vector3.Dot(travel,Body.forward)<0)metres=-metres;
                progress=Mathf.Repeat(progress+metres/(length*scale),1);
            }
            Ground(position,yaw,seated,Time.timeAsDouble,seed,progress,length,stride,waving);
        }

        static float Fraction(double x)=>(float)(x-System.Math.Floor(x));
        static float Offset(int seed)=>Fraction(seed*.61803398875);
        static float Length(int seed,float speed)=>Mathf.Clamp((.61f+.46f*speed)*
            (.94f+.12f*Fraction(seed*.414213562)),.54f,1.32f);

        // Sample a constant-speed walking segment directly. No frame history or
        // local game clock is needed when a pooled passenger enters the view.
        public void PoseAt(Vector3 position,float yaw,bool seated,bool walking,double seconds,int seed,float speed,bool wave=false)
        {
            float length=Length(seed,Mathf.Abs(speed)/scale);
            float cycle=Fraction(Offset(seed)+seconds*speed/(length*scale));
            Ground(position,yaw,seated,seconds,seed,cycle,length,
                walking && !seated?Mathf.Clamp01(Mathf.Abs(speed)*3):0,wave?1:0);
        }

        // Targets are ankle positions relative to the passenger's floor point.
        readonly struct Foot
        {
            public readonly float z,y,pitch;
            public Foot(float z,float y,float pitch=0){this.z=z;this.y=y;this.pitch=pitch;}
            public float Limit(float x)
            {
                const float reach=Thigh+Shin-.001f;
                return y+Mathf.Sqrt(Mathf.Max(0,reach*reach-z*z-x*x));
            }
        }

        static Foot Step(float cycle,float length,float amount,float rest)
        {
            if(amount==0)return new(rest,Sole);
            // A planted foot moves backwards in local space at exactly the
            // body's forward velocity. Double support lasts 6% at each exchange.
            float u=Mathf.Clamp01((cycle-.56f)/.44f);
            float advance=u*u*(3-2*u);
            float z=Mathf.Lerp(rest,length*(.255f-cycle+advance),amount);
            float clearance=Mathf.Sin(Mathf.PI*u);
            // Roll from heel to toe about the sole's actual contact point.
            float pitch=amount*(.42f*Mathf.SmoothStep(0,1,(cycle-.42f)/.2f)
                -.58f*Mathf.SmoothStep(0,1,(cycle-.62f)/.29f)
                -.16f*(1-Mathf.SmoothStep(0,1,cycle/.09f)));
            float pivot=pitch>0?.215f:-.077f;
            float c=Mathf.Cos(pitch),s=Mathf.Sin(pitch);
            return new(z+pivot*(1-c)+Sole*s,Sole*c+pivot*s+.067f*amount*clearance*clearance,pitch);
        }

        void Ground(Vector3 position,float yaw,bool seated,double seconds,int seed,float cycle,float length,float amount,float wave)
        {
            Body.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            float clock=Offset(seed)*Tau;
            float shift=Mathf.Sin(clock+(float)(seconds*.76%Tau));
            float rest=portrait?0:(.052f*Fraction(seed*.73205)-.026f);
            float rock=Mathf.Sin(Tau*(cycle-.04f));
            float sway=Mathf.Lerp(portrait?0:.023f*shift+.38f*rest,.023f*rock,amount);
            float swing=Mathf.Cos(Tau*cycle)*amount;
            Foot left=Step(Mathf.Repeat(cycle+.5f,1),length,amount,-rest);
            Foot right=Step(cycle,length,amount,rest);
            float height=seated?.535f/scale:Mathf.Lerp(.86f,.844f+.012f*(2*rock*rock-1),amount);
            if(contact)
            {
                contact.localScale=Vector3.one;
                contact.localPosition=new(0,.012f,seated?.427f:.049f+(left.z+right.z)*.5f);
            }
            Animate(seated,seconds,seed,seated?0:sway,height,left,right,amount,swing,wave,false);
        }

        // Position.y follows the continuous walking ramp. Each stone tread
        // instead has a flat top, one riser above the starting edge going up,
        // or level with the starting edge going down.
        public void PoseOnSteps(Vector3 position,float yaw,double seconds,int seed,float distance,float tread,float rise)
        {
            Body.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            float index=distance/tread;
            float t=Mathf.Repeat(index,1);
            bool right=((Mathf.FloorToInt(index)^seed)&1)==0;
            float s=right?1:-1;
            float z=(.5f-t)*tread/scale;
            float y=((rise>0?1:0)-t)*rise/scale;
            var planted=new Foot(z-.069f,y+Sole);
            // Clear the riser before advancing uphill. Downhill, put the
            // heel beyond the step edge before lowering the foot.
            float travel=Mathf.SmoothStep(-1,1,(t-(rise>0?.28f:.04f))/.68f);
            float climb=Mathf.SmoothStep(-1,1,(t-(rise>0?.03f:.43f))/.54f);
            float lift=Mathf.Sin(Mathf.PI*t);
            var free=new Foot(z-.069f+travel*tread/scale,y+Sole+climb*rise/scale+.052f*lift*lift);
            if(contact)
            {
                contact.localScale=new(.69f,1,tread*.87f/scale);
                contact.localPosition=new(.09f*s,y+.011f,z);
            }
            float sway=s*.036f*lift;
            Animate(false,seconds,seed,sway,.839f+.011f*lift,right?free:planted,right?planted:free,
                1,s*.64f*Mathf.Cos(Mathf.PI*t),0,true);
        }

        void Animate(bool seated,double seconds,int seed,float sway,float height,Foot left,Foot right,
                     float amount,float swing,float wave,bool stairs)
        {
            float phase=Tau*Offset(seed);
            float breath=Mathf.Sin(phase+(float)(seconds*1.85%Tau));
            float look=Mathf.Sin(phase+(float)(seconds*(.55+.21*Offset(seed))%Tau));
            float rest=seated||portrait?0:1-amount;
            if(!seated)height=Mathf.Min(height,Mathf.Min(left.Limit(sway),right.Limit(sway)));
            hips.localPosition=new(sway,height,0);
            float turn=swing*6+rest*look*3;
            torso.localRotation=Quaternion.Euler((seated?8:stairs?7:1.75f+amount*2)+breath*.38f,turn,sway*48);
            head.localRotation=Quaternion.Euler((seated?8:stairs?6:-1)+1.1f*breath+rest*(seed%3==1?5:0),
                look*(portrait?2:seated?9:11-amount*6)-turn*.86f,.68f*breath-sway*28);
            if(mapLine!=null)
                head.localRotation=Quaternion.Euler(18+breath,look*5,-1.3f);
            for(int i=0;i<2;i++)
            {
                float s=i*2-1;
                float raise=i==1?wave:0;
                // The forearm pivots at the elbow, so a seated hand can rest
                // over the lap and a greeting does not lift a rigid sleeve.
                float elbow=Mathf.Lerp(seated?-71:-11-6*amount+5*swing*s-rest*(i==(seed&1)?8:0),-8,raise);
                arms[i].localRotation=Quaternion.Euler(Mathf.Lerp(seated?-12:3+swing*s*17+rest*s*look*3,-17,raise),
                    0,s*Mathf.Lerp(seated?3:5+rest*breath,103,raise));
                wrists[i].localRotation=Quaternion.Euler(elbow,(seated?-s*19:0)*(1-raise),
                    Mathf.Lerp(seated?-s*14:-s*4,53+Mathf.Sin((float)(seconds*12%Tau))*16,raise));
                if(mapLine!=null)
                {
                    arms[i].localRotation=Quaternion.Euler(-23+breath,0,9*s);
                    wrists[i].localRotation=Quaternion.Euler(-91-breath*2,s,-3*s);
                }
                if(Carrying && i==1 && !seated && wave==0)
                {
                    // The weighted arm stays outside the passing thigh and
                    // swings less than the free arm. Keep the handle upright.
                    arms[i].localRotation=Quaternion.Euler(1+swing*7,0,9);
                    wrists[i].localRotation=Quaternion.Euler(-9+swing*2,0,-6);
                }
                if(seated)
                {
                    legs[i].localRotation=Quaternion.Euler(-86,0,0);
                    calves[i].localRotation=Quaternion.Euler(88,0,0);
                    if(anklesActive)Shoe(i,Quaternion.identity);
                }
                else Plant(i,i==0?left:right,height,sway,s*(stairs?0:8-amount*5));
            }
            if(mapLine!=null)
            {
                var leftGrip=wrists[0].TransformPoint(new Vector3(0,-.34f,0));
                guide.rotation=torso.rotation*Quaternion.Euler(17+breath,0,0);
                guide.position=(leftGrip+RightGrip)*.5f+(guide.up*.054f-guide.forward*.019f)*scale;
            }
            anklesActive=!seated;
        }

        // Two rigid trouser sections meet at the knee. The shoe pivots inside
        // the existing lower-leg mesh so every passenger shares the same mesh.
        void Plant(int i,Foot foot,float hip,float sway,float toeOut)
        {
            float dy=hip-foot.y;
            float drop=Mathf.Sqrt(dy*dy+sway*sway);
            float d2=drop*drop+foot.z*foot.z;
            float bend=Mathf.Acos(Mathf.Clamp((d2-Thigh*Thigh-Shin*Shin)/(2*Thigh*Shin),-1,1));
            float pitch=-Mathf.Atan2(foot.z,drop)-Mathf.Atan2(Shin*Mathf.Sin(bend),Thigh+Shin*Mathf.Cos(bend));
            var upper=Quaternion.AngleAxis(Mathf.Atan2(-sway,dy)*Mathf.Rad2Deg,Vector3.forward)*
                Quaternion.Euler(pitch*Mathf.Rad2Deg,0,0);
            var lower=Quaternion.Euler(bend*Mathf.Rad2Deg,0,0);
            legs[i].localRotation=upper;
            calves[i].localRotation=lower;
            var flat=Quaternion.Euler(foot.pitch*Mathf.Rad2Deg,toeOut,0);
            Shoe(i,Quaternion.Inverse(upper*lower)*flat);
        }

        void Shoe(int i,Quaternion q)
        {
            leather.SetVector(Ankle,new Vector4(q.x,q.y,q.z,q.w));
            shoes[i].SetPropertyBlock(leather);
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
                bool near=i%3<Video.CrowdLimit/12 && Mathf.Abs(rig.transform.position.z-stop)<145;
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
            bool passing=Video.CrowdLimit>0;
            if(walker.Body.gameObject.activeSelf!=passing)walker.Body.gameObject.SetActive(passing);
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
