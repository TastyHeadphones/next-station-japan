using UnityEngine;
using UnityEngine.Rendering;
using static Shiosai.Geometry;
using Part=Shiosai.PassengerTailor.Part;

namespace Shiosai
{
    public sealed partial class Commuter
    {
        public readonly Transform Body;
        bool carrying;
        internal bool Carrying
        {
            get=>carrying;
            set
            {
                if(carrying==value)return;
                carrying=value;
                // A pool slot can change bags without changing its suit.
                // Refit just the hand, including on the return to empty.
                var handPart=HandPart(Part.RightHand,grip);
                hands[1].GetComponent<MeshFilter>().sharedMesh=Tailor.Get(style,handPart);
                ReleaseFingers(1,0);
            }
        }

        // The handle is aligned with the tunnel through the fingertips.
        // Preserve gravity around that axis. The case lags the hand when
        // the passenger plants a foot or turns in the vestibule.
        internal void CarryCase(Transform item)
        {
            var axis=wrists[1].forward;
            var vertical=Vector3.ProjectOnPlane(Vector3.up,axis).normalized;
            var orientation=Quaternion.LookRotation(Vector3.Cross(axis,vertical),vertical);
            item.SetPositionAndRotation(RightGrip,orientation);
        }
        public Vector3 RightGrip=>wrists[1].TransformPoint(new Vector3(0,-.34f,0));
        readonly Transform hips,torso,head,contact;
        readonly Transform[] arms=new Transform[2],wrists=new Transform[2],legs=new Transform[2],calves=new Transform[2];
        readonly MeshFilter[] meshes=new MeshFilter[10];
        readonly MeshRenderer[] cloth=new MeshRenderer[10];
        readonly Part[] parts=new Part[10];
        readonly bool portrait;
        readonly int identity;
        readonly MeshRenderer[] shoes=new MeshRenderer[2];
        readonly MeshRenderer contactSurface;
        static readonly int ShoeLead=Shader.PropertyToID("_ShoeLead");
        static readonly int ShoeInset=Shader.PropertyToID("_ShoeInset");
        float contactLead,contactInset;
        readonly MaterialPropertyBlock leather=new(),jacket=new(),face=new();
        static readonly int Gaze=Shader.PropertyToID("_Gaze");
        static readonly int OpenHand=Shader.PropertyToID("_OpenHand");
        static readonly int Flexion=Shader.PropertyToID("_Flexion");
        static readonly int PalmShade=Shader.PropertyToID("_PalmShade");
        readonly Quaternion[] flexion={Quaternion.identity,Quaternion.identity};
        readonly Vector4[] pressure=new Vector4[2];
        readonly MeshRenderer[] thighs=new MeshRenderer[2];
        readonly MaterialPropertyBlock lap=new();
        readonly MaterialPropertyBlock hand=new();
        readonly MeshRenderer[] hands=new MeshRenderer[2],sleeves=new MeshRenderer[2];
        readonly MaterialPropertyBlock sleeve=new();
        static readonly int Elbow=Shader.PropertyToID("_Elbow");
        static readonly int ArmBasis=Shader.PropertyToID("_ArmBasis");
        static readonly int ArmRoot=Shader.PropertyToID("_ArmRoot");
        static readonly int YokeL=Shader.PropertyToID("_YokeL");
        static readonly int YokeR=Shader.PropertyToID("_YokeR");
        readonly float[] opening=new float[2];
        static readonly int Neck=Shader.PropertyToID("_Neck");
        static readonly int Locks=Shader.PropertyToID("_Locks");
        static readonly int Drape=Shader.PropertyToID("_Drape");
        static readonly int Hem=Shader.PropertyToID("_Hem");
        static readonly int Ankle=Shader.PropertyToID("_Ankle");
        const float Thigh=.412f,Shin=.364f,Sole=.09f,Tau=2*Mathf.PI,HipLift=.0085f;
        int count,style=-1,colour=-1;
        float scale,stride,waving,progress,pace=1.31f,heading;
        internal const float CarFloor=.0135f; // top of the vinyl in ShowaTrain
        float Floor=>saloon?CarFloor/scale:0;
        bool initialized;
        int seed;
        float thanks;

        // Sample the currently accepted message on each visual frame. No
        // timer in the actor, so a reused model can't finish an old bow.
        internal void Thank(float amount)=>thanks=float.IsFinite(amount)?Mathf.Clamp01(amount):0;
        internal void ResetWave()=>waving=0;

        public Commuter(Transform parent,int colour,int style,bool portrait=false)
        {
            this.portrait=portrait;
            identity=style;
            leather.SetFloat("_Studio",portrait?1:0);
            Body=Root("Passenger",parent);
            hips=Root("Hips",Body);
            if(!portrait)
            {
                contact=Tailor.Contact(Body);
                contactSurface=contact.GetComponent<MeshRenderer>();
            }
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
                arms[i]=Joint(Part.Sleeve,torso,new(s*.193f,.421f,.007f));
                sleeves[i]=cloth[count-1];
                wrists[i]=Joint(i==0?Part.LeftHand:Part.RightHand,arms[i],new(0,-.265f,0));
                hands[i]=cloth[count-1];
                legs[i]=Joint(Part.Leg,hips,new(s*.09f,0,0));
                thighs[i]=cloth[count-1];
                calves[i]=Joint(Part.Shin,legs[i],new(0,-Thigh,0));
                shoes[i]=cloth[count-1];
            }
            Dress(colour,style%PassengerTailor.Styles);
        }

        bool saloon;
        enum Attitude { Neutral, Nodding, WatchLeft, WatchRight }
        Attitude manner;
        // Only the seated local crowd uses these idle poses. In particular a
        // remote passenger's head and hands must still follow the player.
        internal void SeatManner(int index)=>manner=(Attitude)(1+index%3);

        void ShadowOffset(float lead,float inset=0)
        {
            if(Mathf.Abs(contactLead-lead)<.0001f && Mathf.Abs(contactInset-inset)<.0001f)return;
            contactLead=lead;
            contactInset=inset;
            var shadow=Tailor.ContactProperties;
            shadow.SetFloat(ShoeLead,lead);
            shadow.SetFloat(ShoeInset,inset);
            contactSurface.SetPropertyBlock(shadow);
        }
        public bool CameraInside {get;private set;}

        // Two people can occupy the same step or walk through each other.
        // Cull only the visual model. Voice, markers and network projection
        // must survive, as must the map and the passenger's animation state.
        public void ClearLens(Vector3 eye)
        {
            Vector3 top=head.position;
            Vector3 spine=hips.position-top;
            float t=Mathf.Clamp01(Vector3.Dot(eye-top,spine)/Mathf.Max(.001f,spine.sqrMagnitude));
            float radius=Mathf.Lerp(.23f,.32f,Mathf.Clamp01(3*t))+(CameraInside?.05f:0);
            bool inside=(eye-top-spine*t).sqrMagnitude<radius*radius;
            if(inside==CameraInside)return;
            CameraInside=inside;
            for(int i=0;i<count;i++)cloth[i].forceRenderingOff=inside;
            if(guide)guide.GetComponent<MeshRenderer>().forceRenderingOff=inside;
            if(paper)paper.GetComponent<MeshRenderer>().forceRenderingOff=inside;
        }

        internal void InSaloon(bool riding)
        {
            if(saloon==riding || portrait)return;
            saloon=riding;
            int layer=riding?SaloonReflection.Layer:0;
            for(int i=0;i<count;i++)cloth[i].gameObject.layer=layer;
            if(guide)guide.gameObject.layer=layer;
            if(paper)paper.gameObject.layer=layer;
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
            for(int i=0;i<count;i++)
                if(parts[i] is Part.LeftHand or Part.RightHand)
                    meshes[i].sharedMesh=Tailor.Get(style,HandPart(parts[i],grip));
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
                var renderer=guide.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=Tailor.Cloth;
                renderer.forceRenderingOff=CameraInside;
            }
            guide.gameObject.SetActive(true);
            var paper=Tailor.Dye;
            paper.SetVector("_Rows",PocketGuide.Cards(line));
            paper.SetFloat("_Studio",0);
            guide.GetComponent<MeshRenderer>().SetPropertyBlock(paper);
        }

        bool localFace,grip,distant;
        bool leftStrap;
        int RaisedHand=>leftStrap?0:1;

        internal void StrapOutfit(int jacket,int profile,bool alternate,bool left)
        {
            if(leftStrap!=left)
            {
                leftStrap=left;
                // Force both the gripping and the released hand to refit,
                // even if the next passenger wears the same suit.
                style=-1;
            }
            Outfit(jacket,profile,alternate,true);
        }

        Part HandPart(Part hand,bool holding)=>mapLine!=null
            ?(hand==Part.LeftHand?Part.MapLeft:Part.MapRight)
            :newspaper?(hand==Part.LeftHand?Part.PaperLeft:Part.PaperRight)
            :!holding?(Carrying && hand==Part.RightHand?Part.Handle:hand):leftStrap
                ?(hand==Part.LeftHand?Part.LeftGrip:hand)
                :(hand==Part.RightHand?Part.Grip:hand);

        Part HeadPart(bool alternate)=>distant
            ?(alternate?Part.FarLocalHead:Part.FarHead)
            :(alternate?Part.LocalHead:Part.Head);

        void FitHead(int profile,bool alternate)
        {
            var mesh=Tailor.Get(profile,HeadPart(alternate));
            meshes[1].sharedMesh=mesh;
            cloth[1].sharedMaterials=Tailor.HeadMaterials(alternate,mesh.subMeshCount>1);
        }

        // Only scenery crowds opt in. A rider lingering near the threshold
        // should not see the hair silhouette change with every walking step.
        internal void Detail(float distanceSqr)
        {
            if(portrait || (distant?distanceSqr>=6.5f*6.5f:distanceSqr<=8*8))return;
            distant=!distant;
            FitHead(style,localFace);
            if(distant)
            {
                face.SetVector(Gaze,Vector4.zero);
                face.SetVector(Locks,Vector4.zero);
                cloth[1].SetPropertyBlock(face);
            }
        }
        public void Dress(int jacket,int profile)=>Outfit(jacket,profile,false,false);

        internal void Outfit(int jacket,int profile,bool alternate,bool holding=false)
        {
            if(profile==style && jacket==colour && localFace==alternate && grip==holding)return;
            var props=Tailor.Dye;
            props.SetColor("_Jacket",Paint(jacket));
            props.SetFloat("_Studio",portrait?1:0);
            props.SetFloat("_Pattern",profile);
            props.SetFloat("_SkinRed",Mathf.GammaToLinearSpace(Paint(PassengerHead.Skin(profile)).r/255f));
            for(int i=0;i<count;i++)
            {
                var part=parts[i];
                if(part is Part.LeftHand or Part.RightHand)part=HandPart(part,holding);
                if(part==Part.Head)
                {
                    if(profile!=style || localFace!=alternate)FitHead(profile,alternate);
                }
                else if(profile!=style || part!=parts[i] || (part==Part.RightHand || part==Part.LeftHand) && grip)
                    meshes[i].sharedMesh=Tailor.Get(profile,part);
                cloth[i].SetPropertyBlock(props);
            }
            cloth[0].GetPropertyBlock(this.jacket);
            cloth[1].GetPropertyBlock(face);
            face.SetVector("_Orbit",PassengerHead.Orbit(profile,alternate));
            face.SetVector("_Lenses",PassengerHead.Lenses(profile,alternate));
            cloth[1].SetPropertyBlock(face);
            hands[0].GetPropertyBlock(hand);
            thighs[0].GetPropertyBlock(lap);
            pressure[0]=pressure[1]=Vector4.zero;
            flexion[0]=flexion[1]=Quaternion.identity;
            sleeves[0].GetPropertyBlock(sleeve);
            opening[0]=opening[1]=0;
            style=profile;colour=jacket;localFace=alternate;grip=holding;
            scale=style switch {1=>.953f,2=>1.036f,3=>.984f,4=>.967f,5=>1.021f,_=>1};
            Body.localScale=Vector3.one*scale;
            // The new cuff sweeps around the elbow, 265 mm below the
            // shoulder. Include the radius of the cloth in the bounds.
            foreach(var arm in sleeves)arm.localBounds=new Bounds(new(0,-.245f,0),new(.54f,.60f,.54f));
            // Leave room for the toe to pivot outside the rest-pose mesh.
            foreach(var shoe in shoes)shoe.localBounds=new Bounds(new(0,-.25f,0),new(.32f,.78f,.56f));
        }

        public void Pose(Vector3 position,float yaw,bool seated,bool walking,bool wave=false)=>
            PoseOnFloor(position,yaw,seated,walking,wave,position-Body.position);

        void PoseOnFloor(Vector3 position,float yaw,bool seated,bool walking,bool wave,Vector3 travel)
        {
            float dt=Time.deltaTime;
            if(!initialized)
            {
                initialized=true;
                // Distinguish two peers with identical clothes, even after a change of outfit.
                seed=identity+Mathf.RoundToInt(position.x*71+position.z*97);
                progress=Offset(seed);
            }
            stride=seated?0:Mathf.MoveTowards(stride,walking?1:0,dt*7);
            waving=Mathf.MoveTowards(waving,wave?1:0,dt*4.4f);
            float metres=0;
            if(stride>0 && dt>0)
            {
                travel.y=0;
                metres=travel.magnitude;
                // A sprint reaches 4.87 m/s. Ignore jumps between scenes and
                // cars, but keep the true pace through a normal running step.
                if(portrait || metres>dt*7)
                {
                    metres=dt*1.31f;
                    pace=1.31f;
                    heading=0;
                }
                else if(metres>.00001f)
                {
                    float angle=Mathf.DeltaAngle(yaw,Mathf.Atan2(travel.x,travel.z)*Mathf.Rad2Deg);
                    // Step backwards instead of turning the head through 180°.
                    if(Mathf.Abs(angle)>108)
                    {
                        angle=Mathf.DeltaAngle(180,angle);
                        metres=-metres;
                    }
                    heading=Mathf.MoveTowardsAngle(heading,angle,dt*580);
                    pace=Mathf.MoveTowards(pace,Mathf.Abs(metres)/dt,dt*17);
                }
            }
            else heading=0;
            float length=Length(seed,pace/scale);
            progress=Mathf.Repeat(progress+metres/(length*scale),1);
            float blend=Mathf.SmoothStep(0,1,stride);
            float offset=heading*blend;
            Ground(position,yaw+offset,seated,Time.timeAsDouble,seed,progress,length,blend,waving,Running(pace),-offset);
        }

        static float Running(float speed)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.55f,4.4f,speed));
        static float Fraction(double x)=>(float)(x-System.Math.Floor(x));
        static float Offset(int seed)=>Fraction(seed*.61803398875);

        static float Look(double seconds,int seed)=>Mathf.Sin(Tau*Offset(seed)+(float)(seconds*(.55+.21*Offset(seed))%Tau));
        static float Target(double index,int seed)=>1.16f*Fraction(index*.381966+seed*.117)-.58f;
        static double FixationSpan(int seed)=>1.23+.68*Offset(seed);

        // The eyes reach a target first. Wait for the fixation, follow
        // through the neck and hold until the next change of attention.
        // Absolute time keeps this in phase across the crowd LOD boundary.
        internal static float Follow(double seconds,int seed)
        {
            double phase=seconds+6.7*Offset(seed+3);
            double span=FixationSpan(seed);
            double index=System.Math.Floor(phase/span);
            float t=(float)(phase-span*index);
            float delay=.095f+.061f*Offset(seed+8);
            float duration=.31f+.17f*Offset(seed+2);
            return Mathf.SmoothStep(Target(index-1,seed),Target(index,seed),(t-delay)/duration);
        }

        // Absolute time keeps fixations and blinks continuous when the station
        // recycles a crowd slot or a reflection renders a second view.
        internal static Vector4 Focus(double seconds,int seed,bool reading,bool nap,float side,float down)
        {
            if(nap)return new(0,0,1,0);
            double phase=seconds+6.7*Offset(seed+3);
            double period=3.12+1.97*Offset(seed+7);
            // Each time slot has room on either side of the blink. Vary
            // onset and recovery independently without storing per-frame
            // state or discontinuities at the slot boundary.
            double slot=System.Math.Floor(phase/period);
            float t=(float)(phase-slot*period)-.32f-1.39f*Fraction(slot*.754877666+seed*.287);
            float reopen=.098f+.069f*Fraction(slot*.56984029+seed*.361);
            float blink=Mathf.SmoothStep(0,1,t/.063f)*(1-Mathf.SmoothStep(0,1,(t-.089f)/reopen));
            // Hold each fixation, then shift in 85 ms. On paper, scan
            // four positions along a line before returning to its start.
            double span=reading?.36:FixationSpan(seed);
            double index=System.Math.Floor(phase/span);
            float mix=Mathf.SmoothStep(0,1,(float)(phase-span*index)/.085f);
            float Aim(double i)=>reading?1.8f-4.8f*Fraction(i*.25):Target(i,seed);
            float x=Mathf.Lerp(Aim(index-1),Aim(index),mix);
            if(reading)return new(x*.51f,-.76f,blink,0);
            float dy=Mathf.Lerp(Fraction((index-1)*.719),Fraction(index*.719),mix);
            return new(Mathf.Clamp(x+side,-1,1),Mathf.Clamp(.44f*dy-.3f-down,-1,1),blink,0);
        }

        // The eyes lead each new fixation. The brow catches up and
        // relaxes well before the next one. Evaluate from the same clock
        // as Focus so looping crowd slots never inherit someone else's pose.
        internal static Vector2 Settle(double seconds,int seed,bool reading,bool nap)
        {
            double phase=seconds+6.7*Offset(seed+3);
            double span=FixationSpan(seed);
            double index=System.Math.Floor(phase/span);
            float elapsed=(float)(phase-index*span);
            float lift=Mathf.SmoothStep(0,1,(elapsed-.064f)/.19f)
                      *Mathf.SmoothStep(1,0,(elapsed-.32f)/.49f);
            float travel=Target(index,seed)-Target(index-1,seed);
            float brow=reading || nap?0:travel*lift;
            // Slow pressure and release at the mouth while breathing.
            float cycle=Fraction(phase/(3.74+.94*Offset(seed+27)));
            float jaw=.5f-.5f*Mathf.Cos(2*Mathf.PI*cycle);
            return new(brow,(nap?.68f:0)+(nap?.32f:reading?.58f:1)*jaw);
        }

        void Eyes(double seconds,int seed,bool reading,bool nap,float side,float down,float greeting=0,float lag=0,float drop=0,
                  float aisle=0)
        {
            if(portrait || distant || eyesOnly)return;
            var aim=Focus(seconds,seed,reading,nap,side,down);
            if(aisle!=0 && !reading && !nap)
                aim.x=Mathf.Lerp(aim.x,Mathf.Sign(aisle)*.76f,Mathf.Abs(aisle));
            // The passenger looks up from the aisle as the hand lifts.
            // Keep small fixations and the original, independent blink.
            aim.x*=1-.54f*greeting;
            aim.y=Mathf.Lerp(aim.y,.06f,greeting*.68f);
            aim.w=greeting;
            // The short cuts settle tightly. Longer ends react to the
            // delayed shoulder swing and to the dip of the head.
            float give=style is 1 or 4?1:style is 2 or 3?.36f:.66f;
            var rest=Settle(seconds,seed,reading,nap)*(1-greeting);
            face.SetVector(Locks,new Vector4(Mathf.Clamp(lag,-1,1)*give,
                Mathf.Clamp(drop,-1,1)*give,rest.x,rest.y));
            face.SetVector(Gaze,aim);
            cloth[1].SetPropertyBlock(face);
        }
        static float Length(int seed,float speed)=>Mathf.Clamp((.61f+.46f*speed)*
            (.94f+.12f*Fraction(seed*.414213562)),.54f,2.88f);

        // Sample a constant-speed walking segment directly. No frame history or
        // local game clock is needed when a pooled passenger enters the view.
        public void PoseAt(Vector3 position,float yaw,bool seated,bool walking,double seconds,int seed,float speed,bool wave=false)
        {
            float length=Length(seed,Mathf.Abs(speed)/scale);
            float cycle=Fraction(Offset(seed)+seconds*speed/(length*scale));
            Ground(position,yaw,seated,seconds,seed,cycle,length,
                walking && !seated?Mathf.Clamp01(Mathf.Abs(speed)*3):0,wave?1:0,Running(Mathf.Abs(speed)),0);
        }

        // A passenger easing through a door may be slowing down, turning,
        // or waiting. Advance the feet only by the distance actually walked.
        // Keep nominalSpeed fixed for the route so a change of speed cannot
        // rephase the stride. The clock still drives the face and breathing.
        internal void PoseAlong(Vector3 position,float yaw,double seconds,int seed,float travelledMetres,
                                float nominalSpeed,float movingAmount,float facing=0)
        {
            float speed=Mathf.Abs(nominalSpeed);
            float length=Length(seed,speed/scale);
            float cycle=Fraction(Offset(seed)+travelledMetres/(length*scale));
            Ground(position,yaw,false,seconds,seed,cycle,length,Mathf.Clamp01(movingAmount),0,Running(speed),facing);
        }

        // Four short steps in the vestibule. Alternate the supporting shoe,
        // keeping it fixed in world space while the hips turn above it.
        internal void PoseTurn(Vector3 position,float yaw,double seconds,int seed,float pivot,float facing)=>
            Ground(position,yaw,false,seconds,seed,0,0,0,0,0,facing,pivot);

        static Foot TurnFoot(Foot foot,float side,float pivot,out float shift,out float toe)
        {
            float sign=Mathf.Sign(pivot),phase=Mathf.Abs(pivot);
            float first=side==sign?0:1;
            float a=Mathf.SmoothStep(0,1,4*phase-first);
            float b=Mathf.SmoothStep(0,1,4*phase-first-2);
            float angle=Mathf.Lerp(Mathf.Lerp(0,60*(1+first),a),180,b);
            toe=sign*(angle-180*Mathf.SmoothStep(0,1,phase));
            float c=Mathf.Cos(toe*Mathf.Deg2Rad),s=Mathf.Sin(toe*Mathf.Deg2Rad);
            float stride=Mathf.Sin(Mathf.PI*(a+b));
            shift=side*.09f*(1-c)-foot.z*s;
            return new(foot.z*c-side*.09f*s,foot.y+.047f*stride*stride);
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

        static Foot Step(float cycle,float length,float amount,float rest,float run,out Vector2 landing)
        {
            landing=default;
            if(amount==0)return new(rest,Sole);
            // During contact the shoe travels back at body speed. The first
            // 6% overlaps the other foot when walking. At running pace there
            // is instead a short airborne phase between footfalls.
            float stance=Mathf.Min(.56f,.738f/length);
            float u=Mathf.Clamp01((cycle-stance)/(1-stance));
            float advance=u*u*(3-2*u);
            float z=Mathf.Lerp(rest,length*(stance*.5f-.025f-cycle+advance),amount);
            // The heel comes up early. Leave more of the swing to bring
            // the shin forward and slow the sole before the next contact.
            float clearance=Mathf.Sin(Mathf.PI*(u+.34f*u*(1-u)));
            // Roll about the heel or toe. Let the heel trace a higher arc
            // behind the knee at speed, then unfold for the next contact.
            float pitch=amount*((.42f+.52f*run)*Mathf.SmoothStep(0,1,(cycle-.75f*stance)/(.25f*stance+.06f))
                -(.58f+.52f*run)*Mathf.SmoothStep(0,1,(u-.14f)/.66f)
                -.16f*(1-Mathf.SmoothStep(0,1,cycle/.09f)));
            float pivot=pitch>0?.215f:-.077f;
            float c=Mathf.Cos(pitch),s=Mathf.Sin(pitch);
            float lift=amount*clearance*clearance*(.067f+run*(.17f-.14f*u));
            // The heel and toe contacts are offset from the ankle along
            // the shoe, not along the direction the passenger is facing.
            // Track the small sideways component of the roll as well.
            float air=amount*clearance*clearance*(1-run);
            float toe=8-amount*5+air*(6.5f-9*u);
            float roll=pivot*(1-c)+Sole*s;
            float yaw=toe*Mathf.Deg2Rad;
            // Swing around the planted ankle, drawing the knee back in
            // before the next landing. No sideways drift during stance.
            landing=new(roll*Mathf.Sin(yaw)+.021f*air,toe);
            return new(z+roll*Mathf.Cos(yaw),Sole*c+pivot*s+lift,pitch);
        }

        // X is the inward shift of each shoe, Y/Z are the rise and lead
        // of the right hip joint. The left hip moves the other way. Solve
        // back to the floor in Plant instead of turning an already planted foot.
        static Vector3 WeightTransfer(int seed,float cycle,float amount,float run,
                                      out float sway,out float height,out float swing)
        {
            float build=Offset(seed+11);
            float support=Mathf.Sin(Tau*(cycle-.038f));
            float reach=Mathf.Cos(Tau*cycle);
            float transfer=support*amount;
            sway=transfer*(.028f+.009f*build-.017f*run);
            // Yield just after heel strike, extending over the supporting
            // leg at midstance. A faster walk has less time on both feet.
            float spring=.012f+.005f*Offset(seed+19);
            height=.841f+spring*(2*support*support-1);
            // A small delay through the shoulder lets the pelvis lead.
            swing=Mathf.Cos(Tau*(cycle-.019f-.022f*build))*amount;
            return new((.013f+.006f*build)*amount,HipLift*transfer,
                       (.016f+.007f*run)*amount*reach);
        }

        // Seated people do not move their feet with each breath or glance.
        // Some pull both heels back, others rest one shoe farther forward.
        static Vector2 SeatedAnkles(int seed,float drop)
        {
            float knee=Mathf.Sqrt(Thigh*Thigh-drop*drop);
            float reach=knee+Mathf.Lerp(-.062f,.041f,Offset(seed+4));
            float lead=(Offset(seed+13)-.5f)*.169f;
            return new(reach+lead,reach-lead);
        }

        // A transverse force in the train frame becomes fore/aft motion
        // for a passenger sitting sideways. Sign comes from the original
        // bench, before projecting a carriage onto a bend in the track.
        internal void RideBench(Vector3 seat,float yaw,double clock,int rider,float side,Vector2 angles)
        {
            var load=new Vector2(-angles.y,angles.x)*(side*Mathf.Rad2Deg);
            Ground(seat,yaw,true,clock,rider,0,0,0,0,0,0,seatLoad:load);
        }

        void Ground(Vector3 position,float yaw,bool seated,double seconds,int seed,float cycle,float length,
                    float amount,float wave,float run,float facing,float pivot=0,Vector2 seatLoad=default)
        {
            Body.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            float clock=Offset(seed)*Tau;
            float shift=Mathf.Sin(clock+(float)(seconds*.76%Tau));
            float rest=portrait?0:(.117f*Fraction(seed*.73205)-.0585f);
            // Plant one shoe slightly ahead. Let the pelvis settle over
            // the supporting leg without dragging either shoe along.
            if(grip)rest=(seed%2==0?1:-1)*(.054f+.043f*Offset(seed+5));
            float sway=portrait?0:.032f*shift+.32f*rest;
            if(grip)sway=-Mathf.Sign(rest)*(.038f+.012f*Offset(seed))+.013f*shift;
            float swing=0,height=.86f;
            Vector3 pelvis=default;
            if(amount>0)
            {
                pelvis=WeightTransfer(seed,cycle,amount,run,out float transfer,out float high,out swing);
                sway=sway*(1-amount)+transfer;
                height=Mathf.Lerp(height,high,amount);
            }
            Foot left=Step(Mathf.Repeat(cycle+.5f,1),length,amount,-rest,run,out var ls);
            Foot right=Step(cycle,length,amount,rest,run,out var rs);
            if(pivot!=0)
            {
                float beat=Mathf.Sin(4*Mathf.PI*pivot);
                sway-=beat*.036f;
                height-=beat*beat*.017f;
                swing=.23f*beat;
            }
            run*=amount;
            if(seated)
            {
                // Hip height is fixed by the seat, not by the model's height.
                // The feet can stagger without disturbing the bench contact.
                height=.535f/scale;
                float drop=height-Floor-Sole-Shin;
                var ankles=SeatedAnkles(seed,drop);
                left=new(ankles.x,Sole);
                right=new(ankles.y,Sole);
                sway=0;
            }
            else if(run>0)
            {
                float phase=Mathf.Repeat(cycle*2,1);
                float bounce=Mathf.Cos(Tau*(phase-.80f));
                height=Mathf.Lerp(height,.833f+.051f*bounce,run);
            }
            left=new(left.z,left.y+Floor,left.pitch);
            right=new(right.z,right.y+Floor,right.pitch);
            height+=seated?0:Floor;
            if(contact)
            {
                // Match the two shoe centres before converting the targets
                // into the moving frame of each hip. Blend out on stopping.
                ShadowOffset((left.z-right.z)*.5f*(seated || grip?1:amount),pelvis.x);
                contact.localScale=Vector3.one;
                contact.localPosition=new(0,Floor+.012f,.069f+(left.z+right.z)*.5f);
            }
            Vector4? feet=amount>0 && !seated && pivot==0
                ?new Vector4(ls.x-pelvis.x,pelvis.x-rs.x,-ls.y,rs.y):null;
            // A short shuffle in the queue needs much less counter-rotation
            // than an open stride. Use the same nominal distance as the feet,
            // so slowing to a stop doesn't change the phase of the arms.
            float reach=feet.HasValue?Mathf.SmoothStep(0,1,(length-.69f)/.76f):1;
            Animate(seated,seconds,seed,sway,height,left,right,amount,swing,wave,false,run,facing,pelvis,pivot,feet,
                seatLoad:seatLoad,walkReach:reach);
        }

        // Position.y follows the continuous walking ramp. Each stone tread
        // instead has a flat top, one riser above the starting edge going up,
        // or level with the starting edge going down.
        public void PoseOnSteps(Vector3 position,float yaw,double seconds,int seed,float distance,float tread,float rise,
                                float span=float.PositiveInfinity)=>
            StairPose(position,yaw,seconds,seed,distance,tread,rise,0,0,span);

        internal void StairPose(Vector3 position,float yaw,double seconds,int seed,float distance,float tread,float rise,
                                float wave,float facingOffset,float span)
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
            // Lift the toe to clear the uphill edge. On descent the heel
            // trails higher and the toe feels for the next tread. Keep the
            // lower end on the original swing arc, easing flat at contact.
            float arc=lift*lift;
            float pitch=arc*(rise>0?-.16f:.21f);
            float pivot=rise>0?-.077f:.215f;
            float sin=Mathf.Sin(pitch),cos=Mathf.Cos(pitch);
            var free=new Foot(z-.069f+travel*tread/scale+pivot*(1-cos)+Sole*sin,
                              y+Sole*cos+pivot*sin+climb*rise/scale+.052f*arc,pitch);
            if(contact)
            {
                ShadowOffset(0);
                contact.localScale=new(.69f,1,tread*.87f/scale);
                contact.localPosition=new(.09f*s,y+.011f,z);
            }
            float sway=s*.036f*lift;
            // Read the next few treads on descent, then look up to find
            // the landing. The eyes lead the change of head orientation.
            // Use distance so a paused or late-joining rider holds the pose.
            float remaining=(span-distance)/tread;
            float gaze=Mathf.SmoothStep(0,1,index/.85f)*Mathf.SmoothStep(0,1,(remaining-.7f)/2.2f);
            float brace=Mathf.SmoothStep(0,1,index/1.55f)*Mathf.SmoothStep(0,1,remaining/2.3f);
            Animate(false,seconds,seed,sway,.839f+.011f*lift,right?free:planted,right?planted:free,
                1,s*.64f*Mathf.Cos(Mathf.PI*t),wave,true,0,facingOffset,
                stairLoad:brace*Mathf.Sign(rise),stepGaze:gaze);
        }

        void Animate(bool seated,double seconds,int seed,float sway,float height,Foot left,Foot right,
                     float amount,float swing,float wave,bool stairs,float run,float facing,Vector3 pelvis=default,float pivot=0,Vector4? landings=null,
                     float sillLook=0,float sillLoad=0,float sillChin=0,Vector2 seatLoad=default,
                     float stairLoad=0,float stepGaze=0,float walkReach=1)
        {
            float phase=Tau*Offset(seed);
            float breath=Mathf.Sin(phase+(float)(seconds*1.85%Tau));
            float look=Look(seconds,seed);
            float rest=seated?0:1-amount;
            float shiftL=0,shiftR=0,yawL=0,yawR=0;
            if(pivot!=0)
            {
                left=TurnFoot(left,-1,pivot,out shiftL,out yawL);
                right=TurnFoot(right,1,pivot,out shiftR,out yawR);
            }
            if(landings is Vector4 stance)
            {
                shiftL=stance.x+pelvis.x;
                shiftR=stance.y-pelvis.x;
                yawL=stance.z; yawR=stance.w;
            }
            if(!seated)
            {
                left=new(left.z+pelvis.z,left.y+pelvis.y,left.pitch);
                right=new(right.z-pelvis.z,right.y-pelvis.y,right.pitch);
                float limit=Mathf.Min(left.Limit(sway-pelvis.x+shiftL),right.Limit(sway+pelvis.x+shiftR));
                // Round the knee's change of direction as the leg approaches
                // full extension. Stay below the geometric reach on both feet.
                float ease=stairs?0:amount*Mathf.Max(0,.016f-Mathf.Abs(height-limit));
                height=Mathf.Min(height,limit)-ease*ease/.064f;
            }
            hips.localPosition=new(sway,height,0);
            float glance=Mathf.Sin(phase*3+(float)(seconds*.33%Tau));
            float lookAcross=Mathf.Clamp(facing,-98,98);
            float settle=Fraction(seed*.8137+.31);
            // Keep the path in view on approach. Yield to the deliberate
            // look down at the platform edge and to reading or posing.
            // Find the aisle on the first of four short steps, before the
            // shoulders come around. Ease the ordinary fixation back in on
            // the last step so the neck does not jump on return to idle.
            float step=Mathf.Abs(pivot);
            float aisle=0,attend=1;
            if(step>0)
            {
                aisle=Mathf.Sign(pivot)*.88f*Mathf.SmoothStep(0,1,step/.108f)*
                      Mathf.SmoothStep(1,0,(step-.19f)/.38f);
                attend=1-Mathf.SmoothStep(0,1,step/.35f)*Mathf.SmoothStep(1,0,(step-.72f)/.28f);
            }
            float tracking=portrait || newspaper || mapLine!=null || (manner!=Attitude.Neutral && seated)
                ?0:Follow(seconds,seed)*(1-sillLook)*attend;
            float compact=(1-walkReach)*(1-run);
            float turn=swing*(1-.46f*compact)*(6+3*settle+4*run)+rest*look*(portrait?1:4)+lookAcross*.34f;
            float lean=seated?Mathf.Lerp(4,13,settle):stairs?7:1.75f+amount*(1+3*settle)+run*9;
            float tilt=seated?glance*1.8f:sway*58+rest*glance*1.9f;
            bool idle=seated && !newspaper && mapLine==null && manner!=Attitude.Neutral;
            bool nap=idle && manner==Attitude.Nodding;
            float sideLook=idle && !nap?(manner==Attitude.WatchLeft?-1:1):0;
            // Let the commuter settle into a nap, or glance down the aisle
            // for a few seconds before looking back across the carriage.
            // The gaze moves first. A shoulder follows more slowly, then
            // relaxes against the seat. Keep readers bound to their pages.
            float interest=idle?Mathf.Sin(phase*3+(float)(seconds*(.29+.12*settle)%Tau)):0;
            // Shift the rib cage over the knee that will take the weight.
            // The opposite hand slides while unloaded, then returns. A
            // passenger holding something keeps both shoulders available.
            float shiftHand=0,prop=0;
            if(seated && !nap && !portrait && !newspaper && mapLine==null)
            {
                float handBeat=phase+(float)(seconds*(.51+.13*settle)%Tau);
                shiftHand=Mathf.Sin(handBeat);
                float lead=Mathf.Sin(handBeat+.17f);
                prop=Mathf.Sign(lead)*Mathf.SmoothStep(0,1,(Mathf.Abs(lead)-.64f)/.35f)*(1-wave);
            }
            float attention=Mathf.SmoothStep(0,1,(interest+.55f)*1.28f);
            float follow=idle?Mathf.SmoothStep(0,1,(interest+.27f)*1.07f):0;
            // Drive this from the same eased arm lift on steps, on the
            // bench and in the aisle. No new timers to carry between roles.
            float greeting=wave>0 && !portrait && !nap && !newspaper && mapLine==null ?
                Mathf.SmoothStep(0,1,wave)*(.82f+.14f*Offset(seed+5)+.035f*breath):0;
            // Check the floor early in the vestibule turn. The eyes lift
            // to the aisle before the chin and the final foot have caught up.
            float checkFloor=Mathf.SmoothStep(0,1,step*6)*Mathf.SmoothStep(1,0,(step-.23f)*2.1f);
            checkFloor+=sillLook;
            float nod=Mathf.SmoothStep(0,1,step*3)*Mathf.SmoothStep(1,0,(step-.35f)*1.6f);
            // Acknowledgement starts in the eyes. Let the upper body catch
            // up, then come upright before looking ahead. Walking riders
            // just nod, keeping the stride and supporting foot unchanged.
            float bow=portrait || stairs || idle || newspaper || mapLine!=null || Carrying || grip
                ?0:thanks*(1-wave)*(1-run);
            float bend=bow*(.55f+.45f*bow)*(1-amount);
            float glanceDown=.68f*bow*(2-bow);
            float drag=.65f*swing-.32f*pelvis.y/HipLift-.021f*lookAcross;
            float drop=.58f*bow+.34f*nod+.24f*sillLoad+.45f*amount*(1-2*swing*swing);
            if(seated)drop+=.084f*breath+.08f*glance;
            Eyes(seconds,seed,newspaper || mapLine!=null,nap,
                idle?sideLook*attention*.68f:(look*.28f+lookAcross*.006f-tracking*.52f)*(1-bow),
                stairs?.19f+stepGaze*(stairLoad<0?.63f:.26f):.05f+.54f*checkFloor+glanceDown,greeting,drag,drop,aisle);
            if(nap)
            {
                lean=12+5*follow+.9f*glance;
                tilt=2.3f+2.1f*settle+.8f*breath;
                settle=.8f;
            }
            else if(idle)
            {
                lean=2+4*settle+4*follow;
                turn=sideLook*(3+6*follow);
                tilt=-sideLook*(.6f+2.2f*follow)+.74f*glance;
            }
            lean+=(seated?8:15)*bend;
            turn*=1-.86f*bend;
            tilt*=1-.8f*bend;
            // Let the upper body follow the planted foot. The unsupported
            // shoulder drops, but the gaze stays level through the step.
            // At the threshold the torso banks into the turn before the
            // shoes realign. Both offsets disappear at the end of a turn.
            float stepRoll=amount*(1-run)*pelvis.y/HipLift;
            float bank=pivot*4*(1-step);
            tilt+=1.7f*bank-1.12f*stepRoll;
            lean+=.83f*Mathf.Abs(bank)+.51f*stepRoll*stepRoll;
            // The pelvis leads, then the opposite shoulder comes forward.
            // Follow the planted shoe through the short double support.
            float passing=pelvis.y/HipLift*(1-run)*walkReach;
            float stride=landings.HasValue && !grip && !portrait && !newspaper && mapLine==null
                ?amount*(1-run)*(1-wave):0;
            float give=2*passing*swing*stride;
            float supportSide=stride*sillChin*pelvis.z/.016f;
            turn+=1.75f*passing*stride+2.2f*prop;
            tilt+=.85f*give+2.55f*prop-2.1f*supportSide;
            lean+=.92f*give+2.35f*Mathf.Abs(prop);
            if(Carrying && !seated)
            {
                // Keep the load over the supporting foot. Lift the empty
                // shoulder slightly as the loaded one takes the weight.
                tilt-=1.25f+.45f*settle;
                turn-=swing*1.15f;
            }
            // The head follows a glance at the gap. Absorb the landing
            // through the knees and chest without dipping the gaze twice.
            // The head compensates for the rise and fall of each stride.
            // As the leading shoe lands inside the car, this compensation
            // yields to the deliberate nod over the sill.
            float steady=amount*(1-run)*(1-sillLook)*(1-sillLoad);
            float dip=steady*(.66f+.31f*settle)*(1-2*swing*swing);
            lean+=3.4f*sillLoad;
            // On the way up, bring the chest over the leading foot. On
            // the way down, hold the trunk back and lower the chin instead.
            float chin=0;
            if(stairs)
            {
                lean+=stairLoad*(2.1f+.84f*settle);
                chin=stairLoad<0?-stairLoad*(7.4f+2*settle):-stairLoad*3.6f;
            }
            torso.localRotation=Quaternion.Euler(lean+breath*.48f,turn,tilt);
            // The head steadies the gaze while the shoulders counter-rotate.
            head.localRotation=Quaternion.Euler((seated?7-6*glance:stairs?6+chin:-1-run*8)+
                1.1f*breath+rest*(!portrait && seed%3==1?5:0)+5.3f*nod+7.4f*sillChin-2.6f*sillLoad-dip,
                look*(portrait?2:seated?10:9-amount*5)+tracking*(seated?12:10-amount*4)-turn*.86f+lookAcross*.94f,
                1.2f*breath-tilt*.62f+.27f*stepRoll-.56f*bank);
            if(mapLine!=null)
                head.localRotation=Quaternion.Euler(18+breath,look*5,-1.3f);
            else if(seated && newspaper)
                head.localRotation=Quaternion.Euler(15+breath+2*glance,look*3-turn*.6f,-tilt*.62f);
            else if(nap)
                head.localRotation=Quaternion.Euler(23+5*attention+1.6f*breath,6+breath,6+2*follow);
            else if(idle)
                head.localRotation=Quaternion.Euler(9-7*attention+breath,
                    sideLook*(11+16*attention)+look*5,-tilt);
            if(bow>0)
            {
                var lowered=Quaternion.Euler((seated?13:6)+7*amount+breath,
                    lookAcross*.94f-turn*.86f,breath-tilt*.62f);
                head.localRotation=Quaternion.Slerp(head.localRotation,lowered,bow);
            }
            if(greeting>0 && !stairs)
            {
                // Raise the chin toward the direction of the wave. Keep
                // the torso counter-rotation and avoid steering the camera.
                var lifted=Quaternion.Euler((seated?2:-1)+breath-run*7,
                    3*look-turn*.86f+lookAcross*.94f,breath-tilt*.62f);
                head.localRotation=Quaternion.Slerp(head.localRotation,lifted,greeting*.78f);
            }
            if(seated && seatLoad.sqrMagnitude>0)
            {
                // Brace at the hips, allowing a sleeper to yield farther.
                // Solve the hands after the lean so they stay on the knees.
                // A reader's head follows the page, an alert rider keeps
                // their eyes closer to the horizon.
                float compliance=nap?.67f:.37f+.15f*settle;
                var brace=Quaternion.Euler(seatLoad.x*compliance,0,seatLoad.y*compliance);
                var gaze=torso.localRotation*head.localRotation;
                torso.localRotation=brace*torso.localRotation;
                float followLoad=nap?.94f:newspaper || mapLine!=null?.82f:.36f;
                head.localRotation=Quaternion.Inverse(torso.localRotation)*
                    Quaternion.Slerp(Quaternion.identity,brace,followLoad)*gaze;
            }
            var joint=new Vector3(.09f,pelvis.y,pelvis.z);
            // The hip rises roughly a quarter cycle after heel strike.
            // Reuse that phase to let the forearm trail the shoulder.
            // A tight running swing has much less passive motion.
            float followThrough=pelvis.y/HipLift*(1-run);
            // Normalized angular speed of the vestibule turn. The shoulders
            // lead the hands into the turn and relax as both feet settle.
            float turning=4*pivot*(1-Mathf.Abs(pivot));
            for(int i=0;i<2;i++)
            {
                float s=i*2-1;
                float raise=i==1?wave:0;
                // Round the shoulder forward on the reach and ease it back
                // on the return. Each shoulder also lifts with a greeting.
                // The shoulder still counters the pelvis on a short
                // stride, even when the hand hardly leaves the coat.
                float shoulder=s*swing*(1-.16f*compact);
                float phaseArm=s*swing*(1-.57f*compact);
                float relax=rest*(.5f+.5f*s*glance);
                float lift=.026f*raise+.004f*breath-.007f*relax-.0035f*phaseArm;
                lift+=s*(.007f*prop-.0045f*stride*passing);
                if(i==1 && Carrying && !seated)lift-=.008f+.002f*phaseArm;
                arms[i].localPosition=new(s*(.192f+.008f*amount),.421f+lift,
                    .007f-.021f*shoulder+.017f*relax+.019f*raise);
                float upper=2-5.8f*sillLoad+phaseArm*(17+5*settle+13*run)+9*relax+run*19+s*(1.8f*followThrough-4*turning);
                float elbow=-17-6*amount+8*phaseArm-24*relax-54*run-4*s*pelvis.y/HipLift;
                elbow+=s*(9+2*settle)*followThrough-4*Mathf.Abs(turning);
                float roll=s*(3*phaseArm+4*turning);
                // Clear the jacket while the hand passes the hip. As it
                // comes forward, the forearm crosses in toward the centre.
                // The hand on a case or strap has its own fixed target.
                float arc=0,cross=0;
                if(landings.HasValue && !grip && !newspaper && mapLine==null && !(i==1 && Carrying))
                {
                    float free=amount*(1-run)*(1-raise);
                    float pass=free*(1-swing*swing);
                    float front=Mathf.Max(0,-phaseArm)*free;
                    arc=(1.6f+.8f*settle)*pass-1.35f*front;
                    cross=front*(3.7f+3.2f*settle);
                    // The sleeve is straighter on a slow walk. Soften the
                    // return before the elbow bends into the next reach.
                    elbow+=free*(5.2f*compact-2.8f*phaseArm*phaseArm);
                    // At the back of the arc the elbow straightens. On
                    // recovery it folds and the hand passes nearer the
                    // jacket. The arm beside a case has its own solve.
                    float back=Mathf.Max(0,phaseArm);
                    float weight=s*stride*passing;
                    float tuck=front*front*(3.8f+3.6f*Offset(seed+7*i));
                    elbow+=4.2f*back*back*free-tuck;
                    upper+=2.7f*weight-1.25f*give;
                    roll+=s*(2.28f*tuck-2.6f*back*free);
                    // Spread the balancing arm over the gap before
                    // touchdown. Keep both elbows clear of the jamb.
                    arc+=free*sillChin*(3.3f-1.8f*phaseArm)+1.9f*weight*weight;
                    cross+=1.35f*tuck;
                }
                arms[i].localRotation=Quaternion.Euler(upper,-s*(4+run*6+cross),s*(9+relax*4+arc));
                wrists[i].localRotation=Quaternion.Euler(elbow,roll,-s*(7+relax*5));
                legs[i].localPosition=joint*s;
                float toeOut=stairs || landings.HasValue?0:seated?3+8*Offset(seed+i+2):8-amount*5;
                Plant(i,i==0?left:right,height,sway+s*pelvis.x+(i==0?shiftL:shiftR),s*toeOut+(i==0?yawL:yawR));
                var bendHand=Quaternion.identity;
                float slide=seated?Mathf.SmoothStep(0,1,(s*shiftHand-.78f)*6):0;
                if(seated && mapLine==null && !newspaper)
                    bendHand=RestArm(i,settle,nap?.15f*breath:sideLook==0?.32f*glance:sideLook,slide,raise);
                else if(pressure[i].w>0)ShadeLap(i,Vector4.zero);

                // As the forearm swings through, the loose fingers lag a
                // fraction of a step. During a turn the outside hand opens
                // for balance. On the bench unload the fingertips during
                // a slide, then let them drape back over the thigh.
                float open=0;
                if(!portrait && !nap && !newspaper && mapLine==null && !(i==1 && Carrying || i==RaisedHand && grip))
                {
                    // Relax the two hands independently instead of
                    // resting four identical straight fingers on each leg.
                    float restCurl=.036f*Mathf.Sin(phase+s*1.94f)*(1-4*slide*(1-slide));
                    if(!distant)
                        open=seated?.24f+.054f*settle+restCurl+.39f*slide*(1-slide):
                            (.16f*amount-.093f*phaseArm+.032f*s*followThrough)*(1-run)+
                            Mathf.Abs(turning)*(.22f-.095f*s*Mathf.Sign(pivot));
                    if(i==1 && greeting>0)
                        open=Mathf.Lerp(open,.94f+.05f*Mathf.Sin((float)(seconds*10.5%Tau)-.65f),
                            Mathf.SmoothStep(0,1,(wave-.18f)/.67f));
                }
                // The fingers uncurl a little later than the arm swings
                // forward. On a pivot, spread the balancing hand before
                // the trailing foot crosses, then let the fingers close.
                if(!seated && !distant && !portrait && !newspaper && mapLine==null &&
                    !(i==1 && Carrying || i==RaisedHand && grip))
                {
                    float free=(1-raise)*(1-run);
                    float outside=.5f-.5f*s*Mathf.Sign(pivot);
                    float brace=outside*Mathf.Abs(turning)*Mathf.SmoothStep(1,0,step);
                    float delayed=amount*(s*followThrough-.28f*phaseArm);
                    open+=free*(.066f*delayed+.32f*brace);
                    // Let the hand trail a swinging cuff. As the outside
                    // foot brakes in the doorway, turn the palm out and
                    // release it once the second shoe catches up.
                    float recoil=free*(.45f*phaseArm-.72f*delayed);
                    // As a foot takes the load the wrist gives before
                    // the elbow. On the sill the leading palm opens to
                    // balance the next foot, then closes inside the car.
                    float catchLoad=free*sillLoad*(.62f-.38f*phaseArm);
                    float hover=free*sillChin*(1-sillLoad);
                    float easeGrip=.5f+.5f*Mathf.Sin(phase+s*1.7f);
                    open+=.29f*catchLoad+.092f*amount*free*easeGrip*(1-phaseArm*phaseArm)+.17f*hover;
                    recoil-=.86f*catchLoad;
                    float edge=free*turning*(1-2*step);
                    arms[i].localRotation*=Quaternion.Euler(-s*4.8f*edge-2.9f*catchLoad,
                        -3.4f*edge,s*(2.2f*catchLoad+.65f*Mathf.Abs(edge)));
                    float catchStep=outside*Mathf.Abs(turning)*step*free;
                    float trailing=stride*s*(.7f*passing-.3f*swing);
                    bendHand=Quaternion.Euler(4.8f*recoil-6*brace*free+4.1f*hover-3*trailing,
                        s*(2.7f*recoil+8*catchStep+4.5f*trailing),
                        s*(2*recoil-5*brace*free+4.3f*hover+3*trailing));
                    wrists[i].localRotation*=Quaternion.Euler(free*(1.05f*delayed-4*brace),
                        s*free*(1.2f*delayed+7*brace),-s*free*2*brace);
                }
                if(!newspaper)ReleaseFingers(i,open,bendHand);
                if(!seated && bend>0)
                {
                    // The shoulder follows the coat, the hand hangs near
                    // the trouser seam. Counter the forward pitch gently.
                    arms[i].localRotation=Quaternion.Slerp(arms[i].localRotation,
                        Quaternion.Euler(2,-s*4,s*8),bend);
                    wrists[i].localRotation=Quaternion.Slerp(wrists[i].localRotation,
                        Quaternion.Euler(-12,0,-s*7),bend);
                }
                if(raise>0 && seated)
                    SeatedWave(i,seconds,raise);
                else if(raise>0)
                {
                    float beat=Mathf.Sin((float)(seconds*10.5%Tau));
                    arms[i].localRotation=Quaternion.Slerp(arms[i].localRotation,
                        Quaternion.Euler(-25,-8,68+5*beat),raise);
                    wrists[i].localRotation=Quaternion.Slerp(wrists[i].localRotation,
                        Quaternion.Euler(-7,2,109+beat*15)*Quaternion.AngleAxis(84,Vector3.up),raise);
                }
                if(mapLine!=null)
                {
                    arms[i].localRotation=Quaternion.Euler(-23+breath,0,9*s);
                    // The page and upper arm rise together. A second wrist
                    // flex here would drag the fingertips through the fold.
                    wrists[i].localRotation=Quaternion.Euler(-91,s,-3*s);
                }
                if(Carrying && i==1 && !seated && wave==0)
                {
                    // Reconstruct the swing from gait phase, including the
                    // deceleration at a door. No separate wall-clock bob or
                    // cached velocity when a pooled walker comes back.
                    float lag=.76f*swing+.34f*followThrough;
                    float reach=stairs?.54f:1;
                    float away=2.5f*Mathf.Abs(turning)+.6f*amount;
                    arms[i].localRotation=Quaternion.Euler(2+7*lag*reach,-2*turning,10+away);
                    wrists[i].localRotation=Quaternion.Euler(-8+1.8f*followThrough,0,-6);
                    // Align the handle with the walk and keep the wrist
                    // within a few degrees of level even on a flight.
                    float pendulum=reach*(-3.1f*swing-2.7f*followThrough)+2.1f*turning;
                    var axis=Body.rotation*(Quaternion.Euler(-pendulum,2*lag-5*turning,0)*Vector3.forward);
                    wrists[i].rotation=Quaternion.FromToRotation(wrists[i].forward,axis)*wrists[i].rotation;
                }

            }
            // The thigh lifts the front hem. Keep the back hanging behind
            // the legs and taper the deformation to zero above the pockets.
            // The thigh can pass its highest point before the opposite arm
            // completes the swing. Take the lift from the solved legs.
            float drape=seated?.106f:0,hitch=0;
            if(!seated && (amount>0 || pivot!=0))
            {
                float Lift(int i)
                {
                    float forward=(legs[i].localRotation*Vector3.down).z;
                    return .012f*amount+Mathf.Max(0,.112f*forward+legs[i].localPosition.z);
                }
                float l=Lift(0),r=Lift(1);
                drape=(l+r)*.5f;
                hitch=(r-l)*.5f;
            }
            jacket.SetVector(Hem,new Vector4(drape,hitch,seated?1:0,drag));
            // The silk over the shirt swings after the shoulder, then
            // follows the torso into a bow or across a train doorway.
            // Sample the stride in place. No spring state carries over
            // when a pool slot changes passenger or replays a remote step.
            float swaySilk=.46f*swing-.61f*followThrough-.53f*turning;
            float liftSilk=amount*(.17f+.16f*followThrough)+.49f*sillLoad+
                .46f*Mathf.Abs(turning)+.72f*bend+Mathf.Max(0,lean-4)*.018f;
            DrapeSilk(swaySilk+.035f*tilt,liftSilk,.45f*followThrough+.52f*turning);
            if(newspaper)HoldPaper(breath,glance,look);
            FitSleeves();
            if(mapLine!=null)
            {
                var leftGrip=wrists[0].TransformPoint(new Vector3(0,-.34f,0));
                guide.rotation=torso.rotation*Quaternion.Euler(17+breath,0,0);
                guide.position=(leftGrip+RightGrip)*.5f+(guide.up*.054f-guide.forward*.019f)*scale;
            }
        }

        internal void HoldStrap(Vector3 feet,int side,Vector3 ring,Vector3 tangent,double seconds,int key)
        {
            // Turn the feet once, then counter-turn the shoulders as the
            // passenger looks across the aisle or reads the overhead strip.
            int raised=RaisedHand,free=1-raised;
            int hand=raised*2-1;
            // The left-handed passenger stands on the other side of the
            // ring along the length of the car. Mirror joint angles only.
            int facing=side*hand;
            int pose=key%5;
            float turn=pose switch {0=>-19,1=>22,2=>-47,3=>29,_=>-34};
            PoseAt(feet,(facing>0?0:180)+hand*turn,false,false,seconds,key,0);
            float phase=Offset(key)*Tau;
            float settle=Mathf.Sin((float)(seconds*.62%Tau)+phase);
            float glance=Mathf.SmoothStep(0,1,.5f+.68f*Mathf.Sin((float)(seconds*.41%Tau)+2*phase));
            float pitch=pose switch {0=>13,1=>-9,2=>5,3=>9,_=>-3};
            float gaze=pose switch {0=>-26,1=>32,2=>-30,3=>23,_=>-19};
            float lean=pose is 0 or 3?5:2;
            torso.localRotation=Quaternion.Euler(lean+settle+facing*(ring.z-feet.z-.133f*facing)*22,
                hand*(-.32f*turn+3*settle),hips.localPosition.x*45+hand*(tangent.y*62-2));
            head.localRotation=Quaternion.Euler(pitch+glance*6-lean,hand*gaze*(.6f+.6f*glance),-3*hand*settle);
            Eyes(seconds,key,false,false,hand*gaze*.014f,pitch*.015f);

            // The free hand hangs low, rests at the pocket or bends
            // in front of the jacket. Keep the elbow clear of the ribs.
            Vector3 palm=pose switch
            {
                1 or 4=>new(-.172f,-.068f,.126f),
                2=>new(-.104f,.036f,.182f),
                _=>new(-.238f,-.154f,.052f)
            };
            palm.z+=.011f*settle;
            palm.x*=hand;
            Reach(free,palm-arms[free].localPosition,hand*(pose==2?-56:-12));

            // Constrain the forearm perpendicular to the hoop tangent,
            // then intersect the two fixed bone lengths in that plane.
            var shoulder=arms[raised];
            var diff=torso.InverseTransformPoint(ring)-shoulder.localPosition;
            var across=torso.InverseTransformDirection(tangent)*side;
            var plane=Vector3.ProjectOnPlane(diff,across);
            const float upper=.265f,fore=.34f;
            float along=(diff.sqrMagnitude+fore*fore-upper*upper)/(2*plane.magnitude);
            var outward=Vector3.Cross(across,plane.normalized)*hand;
            var lower=plane.normalized*along-outward*Mathf.Sqrt(Mathf.Max(0,fore*fore-along*along));
            var arm=Quaternion.FromToRotation(Vector3.down,diff-lower);
            shoulder.localRotation=arm;
            wrists[raised].localRotation=Quaternion.Inverse(arm)*Quaternion.LookRotation(across,-lower);
            FitSleeves();
        }

        void DrapeSilk(float swing,float lift,float twist)
        {
            jacket.SetVector(Drape,new Vector4(Mathf.Clamp(swing,-1,1),Mathf.Clamp01(lift),
                Mathf.Clamp(twist,-1,1),0));
        }

        void ReleaseFingers(int side,float fraction,Quaternion? rotation=null)
        {
            float value=Mathf.Clamp01(fraction);
            var turn=rotation??Quaternion.identity;
            if(opening[side]==value && flexion[side].Equals(turn))return;
            flexion[side]=turn;
            hand.SetVector(Flexion,new Vector4(turn.x,turn.y,turn.z,turn.w));
            hand.SetFloat(OpenHand,opening[side]=value);
            hands[side].SetPropertyBlock(hand);
        }

        // Run after both hands reach their final targets. Keep the cloth
        // bound to the forearm direction but let the hand rotate inside
        // the cuff, even for a map or the overhead grip. Unity copies the
        // property block on assignment so both sleeves share one buffer.
        void FitSleeves()
        {
            for(int i=0;i<2;i++)
            {
                Vector3 lower=wrists[i].localRotation*Vector3.down;
                Quaternion swing=Quaternion.FromToRotation(Vector3.down,lower);
                sleeve.SetVector(Elbow,new Vector4(swing.x,swing.y,swing.z,swing.w));
                float side=i*2-1;
                var root=arms[i].localPosition;
                var basis=arms[i].localRotation;
                var shoulder=root-new Vector3(.193f*side,.421f,.007f);
                var upper=basis*Vector3.down;
                float lift=Mathf.Clamp01((upper.y+1)*.78f);
                // The sleeve cap and the coat meet at a different angle
                // every step. Shade the two in the same space until the
                // arm reaches overhead and clears the shoulder pad.
                sleeve.SetVector(ArmBasis,new Vector4(basis.x,basis.y,basis.z,basis.w));
                sleeve.SetVector(ArmRoot,new Vector4(root.x,root.y,root.z,1-lift));
                sleeves[i].SetPropertyBlock(sleeve);
                // Ease out the top of the armhole as the arm lifts. Keep
                // the centre front, lapels and back of the neck anchored.
                jacket.SetVector(i==0?YokeL:YokeR,new Vector4(shoulder.x+.012f*upper.x,
                    .76f*shoulder.y+.014f*lift,.64f*shoulder.z+.022f*upper.z,lift));
            }
            // Carry the head turn into the exposed neck on the torso.
            var q=head.localRotation;
            jacket.SetVector(Neck,new Vector4(q.x,q.y,q.z,q.w));
            cloth[0].SetPropertyBlock(jacket);
        }

        // From a bench the elbow travels forward over the knee. An
        // outstretched standing wave would sweep through the next seat.
        // Work in the hip frame so leaning forward doesn't lower the hand.
        void SeatedWave(int i,double seconds,float blend)
        {
            float phase=(float)(seconds*8.7%Tau);
            float beat=Mathf.Sin(phase);
            var upper=Quaternion.FromToRotation(Vector3.down,new Vector3(.028f,-.066f,.255f));
            var palm=Quaternion.Euler(5+2*Mathf.Cos(phase),0,180+7*beat)*
                Quaternion.AngleAxis(90+6*beat,Vector3.up);
            arms[i].localRotation=Quaternion.Slerp(arms[i].localRotation,
                Quaternion.Inverse(torso.localRotation)*upper,blend);
            wrists[i].localRotation=Quaternion.Slerp(wrists[i].localRotation,
                Quaternion.Inverse(upper)*palm,blend);
        }

        void ShadeLap(int side,Vector4 contact)
        {
            if(pressure[side].Equals(contact))return;
            lap.SetVector(PalmShade,pressure[side]=contact);
            thighs[side].SetPropertyBlock(lap);
        }

        // Solve in the planted leg's frame. A tucked heel changes the slope
        // of that thigh even when both hips are at the same height.
        Quaternion RestArm(int i,float settle,float glance,float adjust,float raise)
        {
            float side=2*i-1;
            float slide=side*glance>.5f || Mathf.Abs(glance)<.5f && settle>.5f?-.026f:.026f;
            float distance=.268f+.079f*settle+.032f*side*glance+slide*adjust;
            float across=side*(.005f+.011f*glance-.004f*adjust);
            // Follow the taper of the pressed ridge from mid-thigh to knee.
            float weight=1-4*adjust*(1-adjust);
            float depth=Mathf.Lerp(.099f,.083f,(distance-.211f)/.137f);
            float top=depth*1.064f+.0105f+.005f*(1-weight);
            var leg=legs[i].localRotation;
            var palm=legs[i].localPosition+leg*new Vector3(across,-distance,top);
            var inverse=Quaternion.Inverse(torso.localRotation);
            Reach(i,inverse*palm-arms[i].localPosition,side*(73-6*adjust));

            // Let the fingers run down the crease. Lift the thumb side a
            // little and unload the wrist before the hand leaves the knee.
            float inward=10+10*settle+6*side*glance-5*adjust;
            var rest=leg*Quaternion.AngleAxis(-side*inward,Vector3.forward)*
                Quaternion.AngleAxis(-side*(94-7*adjust),Vector3.up);
            var hand=arms[i].localRotation*wrists[i].localRotation;
            float load=1-Mathf.SmoothStep(0,1,raise*3);
            ShadeLap(i,new Vector4(across,-distance,side*inward*Mathf.Deg2Rad,load*(.62f+.38f*weight)));
            return Quaternion.Slerp(Quaternion.identity,Quaternion.Inverse(hand)*inverse*rest,load);
        }

        void Reach(int i,Vector3 toPalm,float roll)
        {
            float side=2*i-1;
            float length=toPalm.magnitude;
            var axis=toPalm/length;
            const float upper=.265f,fore=.34f;
            float reach=(length*length+upper*upper-fore*fore)/(2*length);
            var outward=Vector3.ProjectOnPlane(new Vector3(side*.26f,-1,-.35f),axis).normalized;
            var elbow=axis*reach+outward*Mathf.Sqrt(Mathf.Max(0,upper*upper-reach*reach));
            var arm=Quaternion.FromToRotation(Vector3.down,elbow);
            var hand=Quaternion.FromToRotation(Vector3.down,toPalm-elbow);
            arms[i].localRotation=arm;
            wrists[i].localRotation=Quaternion.Inverse(arm)*hand*Quaternion.AngleAxis(roll,Vector3.down);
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
            if(visible)
            {
                myself.Thank(MyThankYou);
                myself.Pose(Position,Rider.Seat>=0?(Rider.Feet.x<0?90:-90):Rider.Yaw,
                    Rider.Seat>=0,moving,waveUntil>Time.time || MySignalWave);
            }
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
