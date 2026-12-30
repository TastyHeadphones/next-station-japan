using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    // Mesh ownership lives with the scene. A full room, the crowd, and the
    // passenger editor share six sets of body parts and one cloth material.
    internal sealed class PassengerTailor
    {
        public const int Styles=6;
        public enum Part { Jacket, Head, Sleeve, LeftHand, RightHand, Leg, Shin, Grip, LocalHead, FarHead, FarLocalHead, MapLeft, MapRight, LeftGrip, PaperLeft, PaperRight, Handle }
        const int Wool=9, Poplin=46, Silk=47, Buttons=0x342820;
        readonly Mesh[,] patterns=new Mesh[Styles,(int)Part.Handle+1];
        public readonly Material Cloth;
        Material locals;
        Material lenses;
        readonly Material[][] headMaterials=new Material[4][];

        // Both lenses use one extra draw on near heads with glasses. Keep
        // even the one-material arrays so recycled actors lose the glass
        // slot when changing face or switching to the distant mesh.
        public Material[] HeadMaterials(bool alternate,bool glass)
        {
            int index=(alternate?2:0)+(glass?1:0);
            if(headMaterials[index]==null)
            {
                var cloth=alternate?LocalCloth:Cloth;
                if(glass && !lenses)lenses=new Material(Resources.Load<Shader>("Showa/Spectacles"));
                headMaterials[index]=glass?new[]{cloth,lenses}:new[]{cloth};
            }
            return headMaterials[index];
        }
        // Keep the optional face sheet off player avatars, including the
        // portrait studio. One second material serves all six local meshes.
        public Material LocalCloth
        {
            get
            {
                if(!locals)
                {
                    locals=new Material(Cloth);
                    locals.SetTexture("_Faces",Resources.Load<Texture2D>("Showa/Straphangers"));
                }
                return locals;
            }
        }
        readonly Mesh shade;
        Mesh guide,paper;
        public Mesh Paper=>paper??=EveningPaper.Fold();
        public Mesh Guide=>guide??=PocketGuide.Fold();
        readonly Material shadow;
        public readonly MaterialPropertyBlock Dye=new();
        public readonly MaterialPropertyBlock ContactProperties=new();

        public PassengerTailor()
        {
            shadow=new Material(Resources.Load<Shader>("Showa/Footfall"));
            var g=new Geometry();
            g.Face(new(-.49f,0,-.53f),new(-.49f,0,.53f),new(.49f,0,.53f),new(.49f,0,-.53f),White);
            shade=g.FinishMesh("Contact");
            Cloth=new Material(Resources.Load<Shader>("Showa/Passenger"));
            Cloth.SetTexture("_Weave",Resources.Load<Texture2D>("Showa/denim_fabric_Diffuse"));
            Cloth.SetTexture("_Cards",Resources.Load<Texture2D>("Showa/CarriageMaps"));
            Cloth.SetTexture("_Paper",Resources.Load<Texture2D>("Showa/EveningPaper"));
            Cloth.SetTexture("_Faces",Resources.Load<Texture2D>("Showa/Commuters"));
        }

        public Transform Contact(Transform parent)
        {
            var foot=Root("Contact",parent);
            foot.gameObject.AddComponent<MeshFilter>().sharedMesh=shade;
            var r=foot.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=shadow;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
            return foot;
        }

        public void Dispose()
        {
            foreach(var mesh in patterns)if(mesh)Object.Destroy(mesh);
            if(locals)Object.Destroy(locals);
            if(lenses)Object.Destroy(lenses);
            if(Cloth)Object.Destroy(Cloth);
            if(shadow)Object.Destroy(shadow);
            if(shade)Object.Destroy(shade);
            if(guide)Object.Destroy(guide);
            if(paper)Object.Destroy(paper);
        }

        public Mesh Get(int style,Part part)
        {
            if(patterns[style,(int)part])return patterns[style,(int)part];
            var g=new ShowaMesh(Cloth);
            int[] glass=null;
            int skin=PassengerHead.Skin(style);
            int trousers=style switch {1=>0x665045,2=>0x454543,3=>0x4a4748,4=>0x343338,_=>0x303643};
            switch(part)
            {
                case Part.Head:glass=PassengerHead.Build(g,style,true);break;
                case Part.LocalHead:glass=PassengerHead.Build(g,style,true,true);break;
                case Part.FarHead:PassengerHead.Build(g,style,true,far:true);break;
                case Part.FarLocalHead:PassengerHead.Build(g,style,true,true,far:true);break;
                case Part.Jacket:Jacket(g,style,skin);break;
                case Part.Sleeve:Sleeve(g,style);break;
                case Part.LeftHand:case Part.RightHand:
                    Arm(g,part==Part.LeftHand?-1:1,skin,style);
                    break;
                case Part.Leg:Trousers(g,trousers,style);break;
                case Part.Shin:Shin(g,trousers,style);break;
                case Part.Handle:
                    Cuff(g,1,style);
                    Grip(g,HandTone(skin),true);
                    break;
                case Part.Grip:case Part.LeftGrip:
                    Arm(g,1,skin,style,true);
                    if(part==Part.LeftGrip)g.MirrorPalm();
                    break;
                case Part.PaperLeft:case Part.PaperRight:
                    PaperArm(g,part==Part.PaperLeft?-1:1,skin,style);
                    break;
                case Part.MapLeft:case Part.MapRight:
                    ReadingArm(g,part==Part.MapLeft?-1:1,skin,style);
                    break;
            }
            return patterns[style,(int)part]=g.FinishMesh(part+" • "+style,glass);
        }

        // Indexed surfaces in millimetres, using the same smooth normals as
        // the face. Each piece is cut once, not rebuilt when the dye changes.
        readonly struct Section
        {
            public readonly float h,w,d,z,x,slant;
            public Section(float y,float width,float depth,float centre=0,float across=0,float tilt=0)
            {h=y;w=width;d=depth;z=centre;x=across;slant=tilt;}
        }

        static int Shade(int c,float f)=>Mathf.Clamp(Mathf.RoundToInt((c>>16)*f),0,255)<<16 |
            Mathf.Clamp(Mathf.RoundToInt(((c>>8)&255)*f),0,255)<<8 | Mathf.Clamp(Mathf.RoundToInt((c&255)*f),0,255);

        static void Join(Geometry g,int a,int b,int c,int d)
        {
            g.PassengerTriangle(a,b,c);g.PassengerTriangle(a,c,d);
        }

        // Cross section of a fold under tension. The little ridge of slack
        // cloth sits to one side of the hollow, tapering at both ends.
        static float Pucker(float d,float width)
        {
            float u=d/width;
            float ridge=Mathf.Max(0,1-Mathf.Abs(u-.88f)*.76f);
            float dip=Mathf.Max(0,1-Mathf.Abs(u));
            return ridge*ridge*.79f-dip*dip;
        }

        // Displacement in mm. The lapels, pocket flaps and buttons are cut
        // from the same surface so they follow the pull at the fastening.
        static float Drape(float across,float y)
        {
            float u=Mathf.Abs(across);
            float bias=y+across*13;
            float tension=Mathf.SmoothStep(0,1,(u-.08f)*3)*Mathf.SmoothStep(1,0,(u-.74f)*4);
            float upper=Pucker(bias-147-136*u,34);
            float lower=Pucker(bias-150+49*u,20);
            float underarm=Pucker(y-246-97*u+across*7,30);
            return tension*(5.9f*upper+4.6f*lower+4.3f*underarm*u);
        }

        // Draw the front and back panels inward at the armhole. The
        // sleeve supplies the roundness over the ball of the shoulder.
        static float Armhole(float across,float y)
        {
            float edge=Mathf.SmoothStep(0,1,(Mathf.Abs(across)-.69f)/.26f);
            float crown=Mathf.SmoothStep(0,1,(y-351)/76)*Mathf.SmoothStep(1,0,(y-453)/39);
            return 1-.17f*edge*crown;
        }

        enum Form { Plain, Neck, Crease, Last, Palm, Coat, Collar, Scarf, Sleeve, TieKnot, ScarfKnot }
        static void Cut(Geometry g,int col,int finish,int n,Form form,params Section[] rings)
        {
            int first=g.PassengerStart;
            for(int i=0;i<rings.Length;i++)
            {
                var r=rings[i];
                for(int j=0;j<n;j++)
                {
                    float a=j*2*Mathf.PI/n,x=Mathf.Sin(a),z=Mathf.Cos(a);
                    float y=r.h+r.slant*(x*.8f-z*.6f);
                    float dye=1;
                    if(form==Form.Coat)
                    {
                        // Cut the front of the neck lower than the nape so
                        // the tie lies against the skin, clear of the jacket.
                        if(z>0)y-=z*z*34*Mathf.InverseLerp(474,526,y);
                        // Two back darts draw the cloth in at the waist. Roll
                        // the lower front edge up around the opening.
                        float waist=Mathf.Clamp01(1-Mathf.Abs(y-148)/192);
                        float fold=Mathf.SmoothStep(0,1,(Mathf.Abs(x)-.36f)*6)*
                            Mathf.SmoothStep(1,0,(Mathf.Abs(x)-.53f)*6);
                        if(z<0)
                        {
                            z+=.052f*waist*fold;
                            dye*=1-.19f*waist*fold;
                            // A sloping fold below each shoulder blade opens
                            // out at the armhole. Leave the vent and spine flat.
                            float u=Mathf.Abs(x);
                            float slack=Mathf.SmoothStep(0,1,(u-.08f)*2.9f)*(1-u*u);
                            float drag=slack*(Pucker(y-203-u*155+11*x,43)*6.8f+
                                Pucker(y-120-u*54-14*x,29)*6.2f);
                            z-=drag/r.d;
                            dye*=1+.024f*drag;
                        }
                        else
                        {
                            float tension=Drape(x,y);
                            z+=tension/r.d;
                            dye*=1+.023f*tension;
                        }
                        float hem=Mathf.Clamp01((81-y)/156);
                        y+=hem*(9*x*x+Mathf.Max(z,0)*34*Mathf.Pow(1-Mathf.Abs(x),6));
                        z*=Armhole(x,y);
                        dye*=1-.16f*Mathf.Pow(Mathf.Abs(x),6)*Mathf.Clamp01(1-Mathf.Abs(y-315)/105);
                    }
                    if(form==Form.Collar || form==Form.Scarf)
                    {
                        float forward=Mathf.Max(0,z);
                        y-=forward*forward*(form==Form.Collar?31:30);
                        // Turn the stand up under the ear, tapering to
                        // the existing opening around the knot. The outer
                        // fold rolls out over the jacket at the shoulder.
                        float rise=(1-forward*forward)*Mathf.InverseLerp(512,543,r.h);
                        y+=rise*(form==Form.Collar?8:6);
                        if(form==Form.Collar)
                        {
                            x*=1+.029f*rise*(i==1?1:.34f);
                            dye*=1+.055f*rise*(i==1?1:-.6f);
                        }
                        if(form==Form.Scarf)
                        {
                            y+=x*(5+9*forward);
                            // Gather the silk towards the knot. The folds
                            // are shallow at the nape and fuller in front.
                            float pleat=Mathf.Sin(4*a+.87f*i);
                            float pull=pleat*(.025f+.046f*forward);
                            z+=pull*z;
                            x+=pull*x;
                            dye*=.95f+.17f*pleat;
                        }
                        // Undercut the folded lower edge. Leave a thin
                        // highlight along the fold, not a rounded torus.
                        dye*=i==0?.76f:i==1?1.04f:i==rings.Length-1?.63f:1;
                    }
                    if(form is Form.TieKnot or Form.ScarfKnot)
                    {
                        // The outer wrap passes on a bias over the tucked
                        // end. Its edge catches light above the small hollow.
                        bool tie=form==Form.TieKnot;
                        float weight=Mathf.Max(0,z)*(i==0 || i==rings.Length-1?.22f:1);
                        float tuck=Pucker(i-2.3f+x*(tie?.7f:1.3f),.72f)*weight;
                        z+=tuck*(tie?.11f:.19f);
                        dye+=tuck*.28f;
                        if(tie)
                        {
                            // Flatten the face of the knot between the two
                            // rolled edges. Taper towards the tie blade.
                            z+=z*x*x*.33f;
                            dye*=i==1?1.12f:i==4?.91f:i==5?.63f:1;
                        }
                        else dye*=.96f+.13f*Mathf.Cos(a*4+i*1.04f);
                    }
                    if(form==Form.Sleeve && r.h>=-265)
                    {
                        // Bias folds towards the inside of the elbow and
                        // break the cylindrical highlight down the upper arm.
                        float gather=Mathf.Clamp01(1-Mathf.Abs(y+205)/86);
                        float inner=Mathf.SmoothStep(.24f,1,(z+1)*.5f);
                        float fold=gather*inner*Mathf.Sin(.077f*y+2*x+3*z);
                        y+=fold*2.8f;
                        z+=.049f*fold;
                        x*=1+.014f*Mathf.Cos(4*a+y*.016f)*Mathf.Clamp01(-y/92);
                        dye*=1+.049f*fold;
                        float pull=Pucker(y+153+39*x-19*z,25)*Mathf.Clamp01((-y-70)/55);
                        z+=.055f*pull*z;
                        dye*=1+.092f*pull;
                        // A shallow diagonal tuck below the sleeve head.
                        // Leave its top and the elbow joint undisturbed.
                        float tuck=Pucker(y+81+21*z+8*x,23)*Mathf.SmoothStep(0,1,(-y-38)/28);
                        z*=1+.045f*tuck;
                        dye*=1+.078f*tuck;
                    }
                    else if(form==Form.Sleeve)
                    {
                        // Fabric compresses against the bent elbow and falls
                        // diagonally towards the cuff. Preserve the button line.
                        float fore=y+265;
                        float gather=Pucker(fore+60-29*x+12*z,20);
                        float fall=Pucker(fore+119+26*x-21*z,35);
                        float relief=(gather+.72f*fall)*Mathf.Clamp01((-fore-18)/36);
                        z*=1+.064f*relief;
                        dye*=1+.12f*relief;
                        if(i>=rings.Length-2)dye*=.75f;
                    }
                    if(form==Form.Crease)
                    {
                        // A pressed ridge down the front and back of each leg.
                        if(j==0 || j==n/2){z*=1.064f;dye=1.075f;}
                        else if(Mathf.Abs(x)<.4f){z*=.955f;dye=.94f;}
                        // Keep the pressed front sharp while the knee gathers
                        // at the back and the trouser hem breaks over the shoe.
                        bool thigh=rings[0].h>60;
                        float wrinkle=thigh
                            ?Pucker(y+116-19*z+25*x,27)+Pucker(y+367+21*x,23)*(.5f-.5f*z)
                            :Pucker(y+39+21*x,21)*(.5f-.5f*z)+Pucker(y+321-19*x+12*z,19);
                        z*=1+.049f*wrinkle;
                        x*=1+.027f*wrinkle;
                        dye*=1+.119f*wrinkle;
                    }
                    if(form==Form.Neck)
                    {
                        float lift=Mathf.InverseLerp(514,608,y);
                        float band=z-.87f+.89f*lift;
                        float tendon=Mathf.Exp(-band*band*23)*Mathf.Abs(x);
                        float throat=Mathf.Max(0,z)*Mathf.Exp(-x*x*12);
                        float swallow=Mathf.Exp(-Mathf.Pow((y-557)*.064f,2));
                        x*=1+.056f*tendon;
                        z+=.045f*tendon+.061f*swallow*throat;
                        dye*=1+.046f*tendon-.09f*lift;
                    }
                    if(form==Form.Last)
                    {
                        // The sole is broader at the ball than the heel.
                        x*=.89f+.11f*z+.15f*z*z;
                        if(z>.6f)x*=1.12f;
                        z*=1.17f-.17f*z*z;
                    }
                    if(form==Form.Palm)
                    {
                        x*=1+.36f*z*z;
                        dye=.88f+.1f*x*x;
                    }
                    if(r.slant!=0)dye*=1+.023f*Mathf.Sin(a*3+i);
                    int vertex=g.PassengerPoint(new(r.x+x*r.w,y,r.z+z*r.d),Shade(col,dye),finish);
                    // Keep a line of topstitching a constant distance
                    // from the curved fold, including the dip at the tie.
                    if(form==Form.Collar)
                        g.PassengerUV(vertex,new(Mathf.Min(a,2*Mathf.PI-a)*59,1+rings[0].h-r.h));
                }
                if(i==0)continue;
                int row=first+i*n;
                for(int j=0;j<n;j++)
                {
                    int a=row+j,b=row+(j+1)%n;
                    Join(g,a,b,b-n,a-n);
                }
            }
            int last=first+(rings.Length-1)*n;
            int Cap(Section r)
            {
                // The collar surrounds an exposed neck. Sink the centre
                // into it so the cap cannot bridge the V at the throat.
                float dip=form is Form.Collar or Form.Scarf?36:form==Form.Coat && r.h>500?35:0;
                return g.PassengerPoint(new(r.x,r.h-dip,r.z),col,finish);
            }
            int top=Cap(rings[0]),bottom=Cap(rings[rings.Length-1]);
            for(int j=0;j<n;j++)
            {
                int k=(j+1)%n;
                g.PassengerTriangle(top,first+j,first+k);
                g.PassengerTriangle(bottom,last+k,last+j);
            }
            g.PassengerFinish(first);
        }

        // Rounded, low-profile buttons with a turned rim and recessed centre.
        static void Button(Geometry g,Vector3 at,int s,float r,int col)
        {
            Vector3 right=s==0?Vector3.right:Vector3.back*s;
            Vector3 normal=s==0?Vector3.forward:Vector3.right*s;
            int start=g.PassengerStart;
            const int n=10;
            for(int i=0;i<4;i++)
            for(int j=0;j<n;j++)
            {
                float a=j*2*Mathf.PI/n;
                float z=i==0?-2:i==1?2:i==2?3:1.6f;
                float d=i==0?.91f:i==1?1:i==2?.78f:.49f;
                var p=at+normal*z+(right*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a))*(r*d);
                g.PassengerPoint(p,Shade(col,i==2?1.4f:i==3?.64f:1),0);
            }
            for(int i=1;i<4;i++)
            for(int j=0;j<n;j++)
            {
                int x=start+i*n+j,y=start+i*n+(j+1)%n;
                Join(g,x-n,y-n,y,x);
            }
            int centre=g.PassengerPoint(at+normal*1.9f,0x867668,0);
            for(int j=0;j<n;j++)g.PassengerTriangle(centre,start+3*n+j,start+3*n+(j+1)%n);
            g.PassengerFinish(start);
        }

        static int Shirt(int style)=>style switch
        {
            0=>0xe3e9ed,1=>0xf0ddc1,2=>0xe9e4d7,3=>0xe8ebeb,4=>0xeee2d4,_=>0xc8d7e2
        };

        static void Sleeve(Geometry g,int style)
        {
            // One tube from the set-in sleeve head to the turned-back
            // cuff. The elbow at -265 mm is shared by both halves. Keep
            // the last four rings nearly circular as the wrist rolls.
            int f=style is 1 or 4?-4:style==2?3:0;
            Cut(g,White,Wool,20,Form.Sleeve,
                new(31,10,15),new(27,23,33),new(20,32+f,47),new(10,40+f,59),
                new(-5,47+f,69),new(-29,53+f,72),new(-63,54+f,67),
                new(-112,52+f,64,-2,0,-5),new(-132,52+f,63,-2,0,-7),new(-151,52+f,62,-3,0,-10),
                new(-172,55+f,64,-3,0,-9),new(-183,52+f,61,-4,0,-6),
                new(-204,51+f,60,-4,0,4),new(-214,54+f,63,-2,0,7),
                new(-222,54+f,62,-1,0,6),new(-232,51+f,57,0,0,5),
                new(-244,53+f,59),new(-255,53+f,57),new(-265,52+f,56),
                new(-277,52+f,57),new(-290,53+f,60,1,0,4),
                new(-301,52+f,59,1,0,6),new(-315,54+f,62,1,0,4),new(-334,53+f,60,0,0,-4),
                new(-356,52,58,0,0,-6),new(-377,53,59),new(-404,50,56,0,0,6),
                new(-439,48,52),new(-464,48,50,0,0,3),
                new(-489,50,51),new(-500,50,51),new(-504,48,49),new(-506,38,39));
        }

        static void Trousers(Geometry g,int dye,int style)
        {
            int f=style==2?4:style is 1 or 4?-5:0;
            Cut(g,dye,Fabric,20,Form.Crease,
                new(70,19,24),new(36,69,87),new(-23,79,94),new(-82,83+f,102,1,0,12),
                new(-112,85+f,101,0,0,8),new(-136,81+f,98,2,0,4),
                new(-211,81+f,99),new(-303,74+f,88),new(-348,72+f,83,0,0,-9),
                new(-363,74+f,85,0,0,-9),new(-375,71+f,81,0,0,-6),
                new(-389,75+f,86),new(-417,68+f,79,3),new(-445,45,57,4),new(-457,13,14));
        }

        static void Shin(Geometry g,int dye,int style)
        {
            int f=style==5?-6:style==3?5:0;
            Cut(g,dye,Fabric,20,Form.Crease,
                new(52,39,47),new(14,72,81),new(-17,72,79),new(-37,68,76,-3,0,6),
                new(-61,70,77,-5),new(-155,73,81,-11),new(-266,66+f,71,-5),
                new(-297,65+f,69,0,0,9),new(-318,72+f,76,6,0,16),
                new(-326,70+f,72,6,0,14),new(-334,63+f,66,1,0,9),
                new(-351,71+f,78,3,0,-2),new(-363,72+f,79,4),new(-368,70+f,77,4),
                new(-369,58+f,65,4));
            int hide=style switch {1=>0x58352b,2=>0x332d2a,3=>0x422623,4=>0x332826,_=>0x232329};
            // The ankle shader rotates finish 0 rigidly about y=-364 mm.
            // Match the heel and toe pivots in Commuter.Step.
            Cut(g,hide,0,24,Form.Last,
                new(-329,45,59),new(-356,51,74,6),new(-368,54,87,16),
                new(-378,56,100,29),new(-389,57,124,51),
                new(-398,58,137,64),new(-412,60,143,69),
                new(-427,61,144,69),new(-435,62,144,69));
            Cut(g,Shade(hide,1.28f),0,24,Form.Last,
                new(-431,61,144,69),new(-433,64,146,69),new(-437,64,146,69));
            Cut(g,0x191718,0,24,Form.Last,
                new(-436,63,146,69),new(-440,64,146,69),new(-451,63,146,69),
                new(-454,62,146,69),new(-454,54,134,69));
            // Punched cap seam, laced Oxford or a stitched saddle on loafers.
            bool loafer=style is 1 or 4;
            for(int i=-5;i<=5;i++)
            {
                float x=i*8;
                float h=-386-13*x*x/1600;
                g.Box(x*.001f,h*.001f,.154f,.0084f,.002f,.003f,Shade(hide,.56f),roll:-x*.82f);
            }
            if(loafer)
            {
                g.Box(0,-.374f,.112f,.074f,.008f,.026f,Shade(hide,1.18f),pitch:21);
                g.Box(0,-.369f,.114f,.028f,.003f,.006f,0x937557,pitch:21);
            }
            else for(int i=0;i<4;i++)
            {
                // Crossed laces arch over the instep and tuck into the shoe.
                // Share each section along the cord instead of capping rods.
                for(int s=-1;s<=1;s+=2)
                {
                    int start=g.PassengerStart;
                    for(int k=-2;k<=2;k++)
                    {
                        float u=k*.5f;
                        float z=94+14*i+6*s*u;
                        float y=-361.5f-(z-94)*.383f-6*u*u+s*1.65f;
                        for(int j=0;j<5;j++)
                        {
                            float a=j*2*Mathf.PI/5;
                            int p=g.PassengerPoint(new(26*u,y+1.85f*Mathf.Cos(a),z+1.85f*Mathf.Sin(a)),
                                Shade(hide,1.66f),0);
                            if(k==-2)continue;
                            if(j>0)Join(g,p-6,p-5,p,p-1);
                            if(j==4)Join(g,p-5,p-9,p-4,p);
                        }
                    }
                    g.PassengerFinish(start);
                }
            }
        }

        // A point on either edge of a folded pattern, measured across the
        // front of the coat. The lift is the thickness above the base cloth.
        readonly struct Pleat
        {
            public readonly float h,l,r,lift,lean;
            public Pleat(float y,float left,float right,float z,float slope=0)
            {h=y;l=left;r=right;lift=z;lean=slope;}
        }

        static void Jacket(Geometry g,int style,int skin)
        {
            bool scarf=style is 1 or 4;
            int waist=scarf?156:style==2?183:171;
            int pad=scarf?-4:style is 0 or 2?4:0;
            // Slope continuously from the nape. Turn under above the
            // shoulder pivot so the fixed pad cannot overhang the upper arm.
            Section[] coat={
                new(526,66,76),new(513,104,94),new(498,147+pad,103),new(481,187+pad,110),
                new(467,214+pad,113,1),new(456,224.5f+pad,114,3),new(440,227.5f+pad,115,4),
                new(423,220+pad,122,4),new(400,201+pad,126,6),new(378,198+pad,133,7),
                new(349,196,139,9),new(313,189,139,9),new(291,186,137,9),new(269,182,134,8),
                new(239,waist+8,129,6),new(210,waist+4,124,4),new(186,waist+1,121,2),new(165,waist,120,1),
                new(143,waist+3,123,0,0,6),new(131,waist+6,126,1,0,8),
                new(117,waist+2,123,2,0,5),new(96,waist+7,130,1),
                new(37,191,144),new(-33,199,153),new(-65,201,155),
                new(-76,201,156),new(-79,194,151),new(-80,35,31)
            };
            Cut(g,White,Wool,32,Form.Coat,coat);
            // Narrow where the neck leaves the skull, then flare over
            // the collar. The throat sits forward of the two neck muscles.
            float throat=style switch {1=>-5,4=>-4,2=>2,3=>-2,_=>0};
            Cut(g,skin,Cabin,18,Form.Neck,new(629,57+throat,62,20),new(602,57+throat,60,17),
                new(582,52+throat,55,11),new(562,51+throat,53,8),
                new(539,54+throat,56,5),new(508,59,60),new(474,67,69));

            int shirt=Shirt(style);
            int accent=style switch
            {
                0=>0x263b58,1=>0x9c452c,2=>0x7b5c33,3=>0x652836,4=>0x19545b,_=>0x334566
            };
            if(!scarf)
                Cut(g,shirt,Poplin,24,Form.Collar,new(545,55,59,4),new(543,58,64,4),
                    new(535,62,68,6),new(526,65,82,7),new(515,73,91,7));

            float Front(float x,float y)
            {
                int j=1;
                while(j<coat.Length-1 && coat[j].h>y)j++;
                var a=coat[j-1];var b=coat[j];
                float t=Mathf.InverseLerp(a.h,b.h,y);
                float r=x/Mathf.Lerp(a.w,b.w,t);
                float depth=Mathf.Lerp(a.d,b.d,t)*Mathf.Sqrt(Mathf.Max(.13f,1-r*r))+Drape(r,y);
                return Mathf.Lerp(a.z,b.z,t)+depth*Armhole(r,y);
            }

            // Loft each panel around the chest, rolling the edge under and
            // shading the stitching. Every row shares normals with the next.
            void Panel(int side,int colour,int finish,int across,float roll,params Pleat[] rows)
            {
                // Both scarf ends have a turned hem. Measure its border
                // along the sloping cut. The two bands are woven into the
                // face of the cloth so they cannot pull away on a turn.
                bool tail=finish==Silk && scarf && rows[rows.Length-1].h<400;
                var hem=rows[rows.Length-1];
                Vector2 Border(float u,float y)=>new(Mathf.Min(u,1-u),Mathf.Max(0,y-hem.h-hem.lean*(u-.5f))+
                    (roll==10?400:200));
                int first=g.PassengerStart;
                for(int i=0;i<rows.Length;i++)
                for(int k=0;k<=across;k++)
                {
                    float u=side<0?1-k/(float)across:k/(float)across;
                    var row=rows[i];
                    float x=side*Mathf.Lerp(row.l,row.r,u),y=row.h+row.lean*(u-.5f);
                    // Set the tie on the bias. All stripes and the knot-end
                    // dimple use the same pattern as the silk underneath.
                    if(finish==Silk && !scarf)
                        x+=(style==3?-1:1)*Mathf.Clamp01((468-y)/104)*Mathf.Clamp01((y-202)/115)*3.2f;
                    float fullness=4*u*(1-u);
                    float z=Front(x,y)+row.lift+roll*fullness;
                    float shade=1;
                    if(finish==Silk && scarf)
                    {
                        float flute=Mathf.Sin(u*10+1.2f+y*.028f)*fullness;
                        // The broad front wrap and its diagonal pleat turn
                        // back into the neckband. Keep the knot proud and
                        // let the two tails hang clear below the throat.
                        float wrap=Mathf.SmoothStep(0,1,(Mathf.Abs(x)-32)/35)*
                            Mathf.SmoothStep(0,1,(y-462)/22);
                        // Leave the wrap proud of the blouse and lapel.
                        z+=flute*3.2f-Mathf.Max(0,row.lift-7.5f)*wrap;
                        shade+=flute*.16f;
                    }
                    else if(finish==Silk)
                    {
                        float dimple=Mathf.Clamp01(1-Mathf.Abs(y-465)/49);
                        float channel=Mathf.Pow(fullness,13)*dimple;
                        z-=3.7f*channel;
                        shade-=.24f*channel;
                    }
                    else if(finish==Wool && roll>=5)
                    {
                        // The revers curls away from the shirt along the
                        // inner break line, rolling out flat at the notch.
                        float curl=Mathf.SmoothStep(0,1,(439-y)/85)*Mathf.SmoothStep(0,1,(y-163)/82);
                        z+=curl*fullness*(1-u)*8;
                        shade+=curl*(.065f-.16f*u);
                    }
                    if(finish==Poplin && roll<3)
                    {
                        float tuck=Mathf.Clamp01(1-Mathf.Abs(y-320)/155);
                        z+=tuck*(1.4f*Mathf.Sin(.22f*x+y*.033f)+1.1f*Mathf.Sin(.11f*x-y*.04f));
                        // The folded collar leaves a penumbra on the shirt,
                        // especially along the sides of the knot.
                        float fall=Mathf.SmoothStep(0,1,(y-408)/64);
                        shade-=fall*(scarf?.12f:.19f);
                        if(!scarf)
                        {
                            // Curve the shirt edge behind the facing. Keep
                            // the upper corners out of the seam on a side view.
                            float inset=Mathf.SmoothStep(0,1,(Mathf.Abs(x)-39)/17);
                            z-=inset*Mathf.SmoothStep(0,1,(y-375)/90)*11;
                        }
                    }
                    else if(finish==Poplin)
                    {
                        // A pressed point with a rounded roll near the neck
                        // and a slightly raised stitched edge near the tip.
                        float bend=Mathf.SmoothStep(0,1,(y-430)/74);
                        float curl=Pucker(u-.21f+.09f*bend,.21f)*fullness;
                        // The long outside edge slips under the lapel.
                        float tuck=Mathf.SmoothStep(0,1,(Mathf.Abs(x)-40)/19);
                        z+=bend*curl*3.7f+(1-bend)*(1.4f-3.6f*fullness)-(6+7*bend)*tuck;
                        shade+=bend*curl*.12f-.11f*u*u-.13f*tuck;
                    }
                    if(k==0 || k==across)shade*=finish==Poplin?.94f:.83f;
                    else if(k==(side<0?1:across-1))shade*=1.04f;
                    // The coat is cut down at the front of the neck.
                    // Drop the top collar by the same amount as the shell
                    // so the ends meet the shoulder in a rear view.
                    if(finish==Wool && roll>=5)
                        y-=19*Mathf.InverseLerp(466,512,y);
                    if(finish==Poplin || finish==Silk && scarf)
                        y-=12*Mathf.InverseLerp(467,507,y);
                    int c=Shade(colour,shade);
                    int p=g.PassengerPoint(new(x,y,z),c,finish);
                    // Signed panel code in UV.y, millimetres from the
                    // outer edge in UV.x. Follow the real notch, including
                    // the sloped corners and the longer double-breasted cut.
                    if(finish==Wool && roll>=5)
                        g.PassengerUV(p,new((1-u)*(row.r-row.l),-2));
                    if(finish==Poplin && roll>=5)
                        g.PassengerUV(p,new(u*(row.r-row.l),-3));
                    if(tail)g.PassengerUV(p,Border(u,y));
                    if(k!=0 && i!=0)Join(g,p-1,p,p-across-1,p-across-2);
                }
                // Turn the long edges back under the raised cloth. Use a
                // separate row of normals for the narrow shadow at the fold.
                if(roll>=5 && rows.Length>2)
                for(int edge=0;edge<=across;edge+=across)
                for(int i=0;i<rows.Length;i++)
                {
                    var p=g.PassengerLocal(first+i*(across+1)+edge);
                    int a=g.PassengerPoint(p,Shade(colour,.76f),finish);
                    var backing=p-Vector3.forward*Mathf.Clamp(rows[i].lift,2,7);
                    if(finish==Wool)
                    {
                        backing.z-=6;
                        backing.y-=11*Mathf.InverseLerp(435,493,p.y);
                    }
                    else if(finish==Poplin || finish==Silk && scarf)
                        backing.y-=14*Mathf.InverseLerp(458,494,p.y);
                    g.PassengerPoint(backing,Shade(colour,.59f),finish);
                    if(tail)
                    {
                        float u=(edge==0)==(side>0)?0:1;
                        var border=Border(u,p.y);
                        g.PassengerUV(a,border);
                        g.PassengerUV(a+1,border);
                    }
                    if(finish==Wool)
                    {
                        // The underside follows the same grain, without
                        // any surface stitching in the return.
                        g.PassengerUV(a,new(0,-2));
                        g.PassengerUV(a+1,new(0,-2));
                    }
                    if(i==0)continue;
                    if(edge==0)Join(g,a-2,a-1,a+1,a);
                    else Join(g,a,a+1,a-1,a-2);
                }
                g.PassengerFinish(first);
            }

            Panel(1,shirt,Poplin,16,1,new(513,-48,48,-22),new(507,-58,58,-7),
                new(501,-64,64,4),new(493,-66,66,5),new(481,-73,73,5),
                new(451,-75,75,5),new(419,-75,75,5),new(378,-73,73,5),new(349,-70,70,5),
                new(313,-61,61,5),new(269,-45,45,5),new(210,-22,22,5),new(165,-4,4,5));

            for(int s=-1;s<=1;s+=2)
            {
                int point=style switch {2=>159,3=>149,4=>129,5=>123,_=>141};
                // Separate top collar and notched revers.
                int peak=style==3?18:0;
                int spread=style is 2 or 4?5:style==5?-3:0;
                // The jacket closes over the ends of the shirt collar but
                // leaves more room for a scarf gathered over the blouse.
                if(!scarf)spread-=10;
                Panel(s,0xe9e6e1,Wool,10,7,new(439,68+spread,111,10,1),new(428+peak*.25f,66+spread,point,10,6+peak),
                    new(409,63+spread,point-6,11),new(388,60+spread,point-12,11),new(373,58+spread,point-18,11),new(349,54+spread,point-27,11),
                    new(315,scarf?46:40,point-39,10),new(269,scarf?31:28,79,9),new(216,11,47,8),
                    new(174,0,19,7),new(157,0,6,6));
                Panel(s,White,Wool,8,6,new(512,scarf?57:50,78,2),new(494,scarf?61:52,101,6),
                    new(461,64+spread,129,10),new(445,65+spread,134,12,-7),new(434,66+spread,108,12,9),new(415,66+spread,70+spread,12));
                if(!scarf && s==-1)
                {
                    // Bound lapel buttonhole, following the angle of the notch.
                    float centre=point-29;
                    Panel(s,0xa39d96,Wool,4,3,new(407,centre-13,centre+13,16.4f,7),
                        new(401,centre-13,centre+13,16.4f,7));
                    Panel(s,0x524f48,Wool,4,3,new(405,centre-11,centre+11,17.2f,6),
                        new(403,centre-11,centre+11,17.2f,6));
                }
                // Shirt collar points have a raised roll and a shadowed underside.
                if(!scarf)
                {
                    int tip=style switch {0=>432,2=>419,3=>425,_=>447};
                    int edge=style==3?1:-1;
                    int pointX=73+spread+edge*s;
                    Panel(s,Shade(shirt,1.045f),Poplin,8,5,
                        new(544,46,50,-12,4),new(535,28,51,-5,8),new(524,16,51,2,10),
                        new(514,13,52,9,8),new(503,15,54,12,7),new(490,19,58,14,5),
                        new(476,26,61,14),new(tip+19,pointX-14,pointX+4,13,-6),
                        new(tip+s*edge*2,pointX-1,pointX+2,11,-2));
                }
                // Angled lower flaps and welt. The underside is darkened.
                Panel(s,0xbab8b6,Wool,10,1,new(89,57,156,4,12),new(50,58,155,4,12));
                Panel(s,White,Wool,10,3,new(90,57,156,7,12),new(77,57,156,7,12),
                    new(59,57,156,7,12),new(55,63,150,6,12));
                Panel(s,0xdad8d5,Wool,10,1,new(93,55,158,8,12),new(88,55,158,8,12));
            }

            if(scarf)
            {
                // Folded foulard. The tails overlap and finish at uneven points.
                Cut(g,accent,Silk,26,Form.Scarf,new(548,55,57,6),new(546,65,68,6),
                    new(532,71,76,8),new(518,77,93,10),new(507,81,104,8),new(504,77,100,8));
                int fall=style==1?1:-1;
                // Sweep both sides into the knot, extending the underside
                // under the rolled edge even where the neck turns away.
                Panel(fall,accent,Silk,14,6,new(521,-51,43,-20,8),
                    new(509,-65,59,-3,6),new(501,-71,69,9,2),
                    new(494,-65,66,14,-2),new(481,-43,47,17,-11),new(476,-11,28,16,-7));
                Panel(fall,Shade(accent,.78f),Silk,9,7,new(492,-29,23,17),new(454,-9,43,14),
                    new(402,8,55,13),new(361,20,45,10,-22));
                Panel(fall,accent,Silk,10,10,new(490,-17,25,21),new(463,-37,9,24),
                    new(434,-51,2,23),new(396,-59,-1,19),new(363,-50,-10,17,19),
                    new(352,-47,-16,15,22));

                // A narrow oblique fold runs under the knot and over the blouse.
                Panel(fall,Shade(accent,.87f),Silk,8,6,new(509,-56,-42,2,1),
                    new(493,-58,5,17,-10),new(481,-26,17,24,-7),new(468,0,9,16));
                Cut(g,accent,Silk,16,Form.ScarfKnot,new(509,13,10,114,17*fall,3),
                    new(497,29,17,128,15*fall,9*fall),new(483,26,21,135,10*fall,6*fall),
                    new(469,20,16,135,3*fall,3*fall),new(461,11,9,134,0));
            }
            else
            {
                int w=style==5?23:style==2?33:29;
                Panel(1,accent,Silk,10,5,new(488,-14,15,14),new(464,-14,14,10),
                    new(447,-16,16,9),new(425,-18,18,9),new(375,-22,22,9),new(343,-w+2,w-2,9),
                    new(315,-w,w,9),new(269,-w,w,9),new(216,-13,14,9),new(179,-4,5,8));
                // The woven stripes now share the blade's surface. Separate
                // strips bridged the dimple and floated off the folded silk.
                // Tuck the wide edge into the collar stand. Vary the width
                // and tilt of the wrap while keeping the blade centred.
                int width=style==2?22:style==5?17:20;
                int bias=style==3?-2:style==5?3:1;
                Cut(g,Shade(accent,1.06f),Silk,16,Form.TieKnot,
                    new(518,width-5,14,70,bias,bias),new(511,width,17,90,bias,bias),
                    new(503,width-1,15,108,bias,bias),new(496,width-3,14,115,0,bias*2),
                    new(485,13,11,124),new(480,11,8,127));
                if(style is 2 or 5)g.Box(.004f,.324f,.164f,.056f,.005f,.004f,0xbca078,Metal,roll:2);
                // Folded handkerchief behind a slanted breast welt.
                Panel(-1,shirt,Fabric,7,3,new(361,105,131,9,5),new(333,101,139,7));
                Panel(-1,Shade(shirt,.92f),Fabric,6,2,new(358,121,148,10,-7),new(338,110,151,8));
                Panel(-1,0xbfbdbd,Wool,10,1,new(346,84,157,10,10),new(326,84,157,10,10));
                Panel(-1,White,Wool,10,2,new(345,84,157,12,10),new(331,84,157,12,10));
            }

            // Front overlap and rear centre seam follow the waist and hips.
            for(int i=0;i<coat.Length-2;i++)
            {
                var a=coat[i];var b=coat[i+1];
                if(a.h>165)continue;
                float seam=style==3?42:17;
                // The two front panels curve up towards the opening. Stop
                // the stitched overlap inside the higher of their hems.
                float end=style==3?-64:-49;
                if(a.h>end)
                    Panel(1,0xc4c1bc,Wool,2,1,new(a.h,seam,seam+3,4),new(Mathf.Max(b.h,end),seam,seam+3,4));
                float bottom=b.h<0?7:2;
                g.Face(new(-.002f,b.h*.001f,(b.z-b.d-3)*.001f),new(-.002f,a.h*.001f,(a.z-a.d-3)*.001f),
                    new(bottom*.001f,a.h*.001f,(a.z-a.d-3)*.001f),new(bottom*.001f,b.h*.001f,(b.z-b.d-3)*.001f),0xc6c1bb,Wool);
            }
            int buttons=style is 2 or 3 or 4?3:2;
            for(int i=0;i<buttons;i++)
            {
                float y=145-i*85;
                if(style==3)
                    foreach(int s in new[]{-1,1})Button(g,new(s*33,y,Front(33,y)+4),0,9,Buttons);
                else Button(g,new(5,y,Front(5,y)+4),0,scarf?10:9,scarf?0x806346:Buttons);
            }
        }

        static void Cuff(Geometry g,int s,int style)
        {
            // The round coat cuff is part of the continuous upper-arm
            // mesh. The shirt and buttons follow the turning wrist.
            int shirt=Shirt(style);
            Cut(g,shirt,Fabric,16,Form.Plain,new(-229,40,43),new(-241,43,46),
                new(-252,44,46),new(-257,43,45),new(-259,39,43));
            for(int i=0;i<(style==5?2:3);i++)
                Button(g,new(s*(49-i),-223+i*15,-13),s,5.8f,Buttons);
            Button(g,new(s*43,-249,3),s,3.7f,0xc7b9a7);
        }

        // Slightly deeper colour at the exposed wrist, less yellow at
        // the knuckles. All the tones follow the wearer's own complexion.
        static int HandTone(int c)=>Shade(c,.91f)+0x01010a;

        static void Arm(Geometry g,int s,int skin,int style,bool gripping=false)
        {
            Cuff(g,s,style);
            skin=HandTone(skin);
            if(gripping){Grip(g,skin);return;}
            Palm(g,s,skin,false);
            for(int i=0;i<4;i++)
            {
                // The outside two fingers fold first, with the little finger
                // set lower at the root. Keep the index slightly extended.
                float z=31-19.5f*i;
                float size=i switch {1=>1.04f,2=>.96f,3=>.84f,_=>1};
                float flex=style switch {1=>.8f,2=>1.13f,4=>.89f,_=>1};
                float curl=(15+6*i)*flex;
                float tip=(i switch {0=>393,1=>399,2=>392,_=>377})-(flex-1)*19;
                float fan=(1.6f-i)*2;
                Section Pad(float y,float x,float breadth,float thickness,float spread=0)
                    =>new(-y,breadth*size,thickness*size,z+fan*spread,x*s);
                int start=g.PassengerStart;
                Finger(g,skin,s,false,false,
                    Pad(311,4,12,11),Pad(324,6,12,10.6f),Pad(333,5,10.2f,9.4f),
                    Pad(tip-39,4-.05f*curl,8.8f,8.8f,.2f),
                    Pad(tip-32,4-.12f*curl,9.8f,9.4f,.32f),
                    Pad(tip-26,4-.23f*curl,8.6f,8.3f,.42f),
                    Pad(tip-17,4-.41f*curl,8.1f,7.8f,.68f),
                    Pad(tip-13,4-.51f*curl,8.4f,8,.75f),
                    Pad(tip-8,4-.68f*curl,8,7.6f,.87f),
                    Pad(tip-3,4-.87f*curl,6.5f,6.4f,.95f),
                    Pad(tip,4-curl,2.9f,3,1));
                // Signed digit number, plus the displacement at full
                // extension. Each ring moves as a unit, including the nail.
                for(int j=start;j<g.PassengerStart;j++)
                    g.PassengerUV(j,new Vector2(s*(i+1),curl*.001f));
            }
        }

        // One closed surface through the ball of the thumb. Build the
        // right and left hands in the same palm coordinates, with u
        // towards the palm, h away from the wrist and z towards the index.
        // Four columns by three rows are left open for the thumb web.
        static void Palm(Geometry g,int s,int skin,bool reading)
            =>BuildPalm(g,s,skin,reading,false);

        static void BuildPalm(Geometry g,int s,int skin,bool reading,bool pinch)
        {
            int first=g.PassengerStart;
            float offset=reading?5:2;
            Section[] palm={new(-237,28,34),new(-257,24,34),
                new(-269,21,32),new(-284,21,35,1),new(-300,19,39,2,offset),
                new(-316,17,40,2,offset),new(-325,14,38,2,offset),new(-332,8,32,3,offset)};
            int Vertex(Vector3 p,int tint,Vector2 pose)
            {
                int id=g.PassengerPoint(new(-p.x*s,-p.y,p.z),tint,Cabin);
                if(!reading)g.PassengerUV(id,pose);
                return id;
            }
            void Tri(int a,int b,int c)
            {
                if(s>0)g.PassengerTriangle(a,b,c);
                else g.PassengerTriangle(a,c,b);
            }
            void Panel(int a,int b,int c,int d){Tri(a,b,c);Tri(a,c,d);}
            int[,] ids=new int[palm.Length,16];
            Vector2 fixedSkin=new(0,s);
            for(int r=0;r<palm.Length;r++)
            {
                var row=palm[r];
                for(int k=0;k<16;k++)
                {
                    if(r>2 && r<5 && k>0 && k<4)continue;
                    float a=k*Mathf.PI/8,x=Mathf.Sin(a),z=Mathf.Cos(a);
                    x*=1+.36f*z*z;
                    // Round the heel into the first metacarpal and carry
                    // the web a little farther up the index side.
                    float pad=(r==2?3:r==5?4:0)*Mathf.Max(0,1-Mathf.Abs(k-2)*.5f);
                    float web=k==0 && r==4?3:0;
                    ids[r,k]=Vertex(new(row.w*x-row.x+pad,-row.h,row.d*z+row.z+web),
                        Shade(skin,.88f+.1f*x*x),fixedSkin);
                }
                if(r==0)continue;
                for(int k=0;k<16;k++)
                {
                    if(r>2 && r<=5 && k<4)continue;
                    int next=(k+1)%16;
                    Panel(ids[r-1,k],ids[r-1,next],ids[r,next],ids[r,k]);
                }
            }
            int wrist=Vertex(new(0,237,0),skin,fixedSkin);
            int end=Vertex(new(-offset,332,3),skin,fixedSkin);
            for(int k=0;k<16;k++)
            {
                int next=(k+1)%16;
                Tri(wrist,ids[0,next],ids[0,k]);
                Tri(end,ids[7,k],ids[7,next]);
            }

            // Continue the fourteen boundary vertices into the thumb.
            // Rings rotate with the joint, so the pad keeps its volume
            // when it swings away from the palm to wave.
            int[] rim={ids[2,0],ids[2,1],ids[2,2],ids[2,3],ids[2,4],
                ids[3,4],ids[4,4],ids[5,4],ids[5,3],ids[5,2],ids[5,1],
                ids[5,0],ids[4,0],ids[3,0]};
            float tuck=reading?0:8;
            Section[] thumb={new(-293,17,16,28,23),new(-304,14,13,33,25),
                new(-315,11,12,37,26),new(-324,11.5f,12,40,28),
                new(-332,10,10,41,32),new(-338,10,10,40,35),
                new(-343,9.7f,9,38+tuck*.5f,37),new(reading?-349:-347,7,7.5f,36+tuck,38),
                new(reading?-351:-349,3,3,35+tuck,38)};
            // The two margins bow in different directions. Bring the
            // thumb pad forward progressively, leaving its web in place.
            float press=pinch?(s<0?5:9):0;
            Vector3 Centre(int i)=>new(thumb[i].x,-thumb[i].h+
                press*Mathf.SmoothStep(0,1,(i-1)*.2f),thumb[i].z);
            var axis=new Vector3(.56f,.61f,.56f).normalized;
            var across=new Vector3(.71f,0,-.71f);
            int root=g.PassengerStart;
            int n=rim.Length;
            for(int i=0;i<thumb.Length;i++)
            {
                var segment=thumb[i];
                if(i>0)axis=(Centre(Mathf.Min(i+1,thumb.Length-1))-Centre(i-1)).normalized;
                across=(across-axis*Vector3.Dot(axis,across)).normalized;
                Vector3 down=Vector3.Cross(axis,across);
                for(int k=0;k<n;k++)
                {
                    float a=(k-2)*2*Mathf.PI/n,u=Mathf.Sin(a),v=-Mathf.Cos(a);
                    float hue=.984f-.072f*v*v-(i is 2 or 5?.048f:0);
                    int tone=Shade(skin,hue);
                    if(i>=5 && i<8 && u<-.78f)
                    {
                        tone=Shade(skin,i==7?1.12f:1.015f)+0x000811;
                        u=.17f*u-.74f;
                    }
                    var p=Centre(i)+across*(u*segment.w)+down*(v*segment.d);
                    Vertex(p,tone,new(5*s,i==0?.12f:i==1?.46f:i==2?.83f:1));
                }
                int row=root+i*n;
                for(int k=0;k<n;k++)
                {
                    int next=(k+1)%n;
                    int Prev(int j)=>i==0?rim[j]:row-n+j;
                    Panel(Prev(k),Prev(next),row+next,row+k);
                }
            }
            int tip=Vertex(Centre(thumb.Length-1),skin,new(5*s,1));
            for(int k=0;k<n;k++)Tri(tip,tip-n+k,tip-n+(k+1)%n);
            g.PassengerFinish(first);
        }

        // In the page frame -Y runs through the sheet, Z up the column.
        // The thumb presses the reader's face of the fold. Stagger the
        // remaining pads along its curved reverse, just inside the edge.
        static void PaperArm(Geometry g,int s,int skin,int style)
        {
            Cuff(g,s,style);
            skin=HandTone(skin);
            BuildPalm(g,s,skin,true,true);
            for(int i=0;i<4;i++)
            {
                float z=31-19.5f*i;
                float size=i switch {1=>1.03f,2=>.94f,3=>.83f,_=>1};
                float reach=i switch {0=>-41,1=>-48,2=>-42,_=>-30};
                float rise=i switch {0=>4,1=>1,2=>-1,_=>-4};
                float pad=18+EveningPaper.Depth(s*(211+reach*.79f)/190,(z+rise-92)/248)+7.5f*size;
                float lift=15+3*i;
                Section Ring(float x,float depth,float r,float offset=0)
                    =>new(-340-depth,r*size,r*.95f*size,z+offset,x*s);
                Finger(g,skin,s,false,false,
                    Ring(4,-29,11),Ring(5,-17,11),Ring(5,-7,10.3f),
                    Ring(5,3,9.8f),Ring(2,lift-3,9.5f),Ring(-3,lift+2,9.1f),
                    Ring(-9,pad-3,8.5f),Ring(-15,pad-1,8.7f,rise*.35f),
                    Ring(reach*.56f,pad,8.2f,rise*.7f),Ring(reach*.79f,pad,7.8f,rise),
                    Ring(reach*.93f,pad,6.4f,rise),Ring(reach,pad,3,rise));
            }
        }

        static void ReadingArm(Geometry g,int s,int skin,int style)
        {
            Cuff(g,s,style);
            skin=HandTone(skin);
            Palm(g,s,skin,true);
            // The outside edge sits at 205 mm. Route the fingers round it
            // before bringing the pads back against the far side of the fold.
            // Both sleeves and the guide move with the torso during breathing.
            var wrist=Quaternion.Inverse(Quaternion.Euler(-40,0,9*s)*Quaternion.Euler(-91,s,-3*s));
            for(int i=0;i<4;i++)
            {
                float z=31-19.5f*i;
                float size=i switch {1=>1.03f,2=>.94f,3=>.83f,_=>1};
                float reach=i switch {0=>177,1=>166,2=>177,_=>196};
                float high=-8-18*i;
                float depth=i switch {0=>17.4f,1=>21,2=>18,_=>27};
                Section Pad(float x,float y,float d,float r)
                {
                    var p=wrist*new Vector3(s*(x-220.8f),y+54,d-19);
                    return new(p.y-340,r*size,r*.96f*size,p.z,p.x);
                }
                Finger(g,skin,s,false,false,new(-312,11,10,z,6*s),new(-326,11,10,z,7*s),
                    new(-336,10,9,z,6*s),Pad(221,high-16,7+11*i,9.4f),
                    Pad(217,high-10,14+8*i,10),Pad(212,high-6,17+5*i,8.9f),
                    Pad(Mathf.Lerp(212,reach,.14f),high-3,depth+2,8),
                    Pad(Mathf.Lerp(212,reach,.32f),high,depth,8.7f),
                    Pad(Mathf.Lerp(212,reach,.57f),high+1,depth-1,8),
                    Pad(Mathf.Lerp(212,reach,.86f),high+1,depth-1,6.8f),
                    Pad(reach,high,depth-1,3));
            }
        }

        // Sweep across the knuckle, not along a fixed world axis. The
        // flattened nail and its pale edge share vertices with the pad.
        static void Finger(Geometry g,int skin,int side,bool thumb,bool grip,params Section[] rings)
        {
            int n=grip?12:10;
            var reference=thumb?Vector3.left:Vector3.forward;
            int first=g.PassengerStart,last=rings.Length-1;
            Vector3 Centre(int i)=>new(rings[i].x,rings[i].h,rings[i].z);
            for(int i=0;i<=last;i++)
            {
                var axis=(Centre(Mathf.Min(last,i+1))-Centre(Mathf.Max(0,i-1))).normalized;
                var across=Vector3.Cross(reference,axis).normalized;
                var width=Vector3.Cross(axis,across);
                for(int j=0;j<n;j++)
                {
                    float a=(j+(grip?0:.5f))*2*Mathf.PI/n;
                    float u=Mathf.Sin(a),v=Mathf.Cos(a),back=grip && thumb?v:u*side;
                    bool nail=i>=last-3 && i<last && back>.78f;
                    float tone=i switch {0=>.76f,1=>.88f,2=>.94f,4=>.9f,7=>.935f,_=>.99f};
                    tone*=1-.094f*v*v+.035f*back;
                    int pigment=nail?Shade(skin,i==last-1?1.12f:1.015f)+0x000811:
                        Shade(skin,tone)+(i is 4 or 7?0x070102:0);
                    if(nail && !grip)u=side*(.74f+.17f*back);
                    g.PassengerPoint(Centre(i)+across*(rings[i].w*u)+width*(rings[i].d*v),pigment,Cabin);
                }
                if(i==0)continue;
                int row=first+i*n;
                for(int j=0;j<n;j++)
                {
                    int a=row+j,b=row+(j+1)%n;
                    Join(g,a,b,b-n,a-n);
                }
            }
            int start=g.PassengerPoint(Centre(0),skin,Cabin);
            int tip=g.PassengerPoint(Centre(last),skin,Cabin);
            for(int j=0;j<n;j++)
            {
                int k=(j+1)%n;
                g.PassengerTriangle(start,first+j,first+k);
                g.PassengerTriangle(tip,first+last*n+k,first+last*n+j);
            }
            g.PassengerFinish(first);
        }

        static void Grip(Geometry g,int skin,bool straight=false)
        {
            // Shift the heel of the hand out to +X, leaving the centre of
            // the strap at (0,-340,0). The thumb opposes the first two pads.
            Cut(g,skin,Cabin,18,Form.Palm,new(-237,28,34),new(-257,24,34),
                new(-270,22,33,0,2),new(-283,22,35,1,6),new(-299,21,39,1,10),
                new(-311,20,41,1,14),new(-320,17,41,1,18),new(-327,14,40,1,20),
                new(-333,12,38,1,22),new(-340,10,35,1,23),new(-345,6,29,0,22));
            Cut(g,Shade(skin,1.03f),Cabin,14,Form.Plain,
                new(-270,6,10,17,-7),new(-282,14,17,21,-9),
                new(-296,16,19,26,-10),new(-306,15,16,31,-15),
                new(-317,12,12,36,-20),new(-324,6,8,37,-24));
            Finger(g,skin,1,true,true,new(-300,12,11,31,-14),new(-310,13,12,36,-20),
                new(-319,12,12,37,-27),new(-326,11,11,35,-32),
                new(-331,10,10,31,-36),new(-335,10.5f,10.3f,26,-37),
                new(-339,9.8f,10,20,-37),new(-342,9,9,14,-37),
                new(-344,7,7,10,-36),new(-345,3,3,8,-35));
            for(int i=0;i<4;i++)
            {
                float z=28.5f-19*i+(i==3?1:0);
                float size=i switch {1=>1.02f,2=>.97f,3=>.89f,_=>1};
                float end=i switch {0=>227,1=>248,2=>239,_=>212};
                // Let each knuckle follow the 68 mm hoop. The inside pad
                // rests on the 9 mm tube while the outside bends round it.
                // The leather handle is straight and slightly thicker than
                // the hanging ring. Spread the outer pads instead of burying
                // the last two fingers in the handle.
                float y=straight?-340:-340-z*z/136;
                Section Arc(float degrees,float radius,float width)
                {
                    float a=degrees*Mathf.Deg2Rad;
                    float r=(straight?11.1f:9.4f)+Mathf.Max(7.7f,radius*size);
                    return new(y-r*Mathf.Sin(a),radius*size,width*size,z,r*Mathf.Cos(a));
                }
                Finger(g,skin,1,false,true,new(-322,11*size,10*size,z,21),
                    Arc(-23,11,10),Arc(0,10.2f,9.4f),Arc(23,9.7f,9.2f),
                    Arc(45,9.4f,9),Arc(62,10.1f,9.3f),Arc(76,9.6f,9.1f),
                    Arc(97,9.1f,8.9f),Arc(Mathf.Lerp(97,end-55,.25f),8.9f,8.7f),
                    Arc(Mathf.Lerp(97,end-55,.5f),9.4f,9),Arc(Mathf.Lerp(97,end-55,.75f),9.2f,8.8f),
                    Arc(end-55,8.8f,8.5f),Arc(end-38,8.2f,8.3f),
                    Arc(end-22,8,8.1f),Arc(end-10,6.5f,6.6f),Arc(end,2.5f,3));
            }
        }

    }
}
