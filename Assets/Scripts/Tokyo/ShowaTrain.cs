using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    sealed partial class ShowaTrain
    {
        public readonly Transform Body;
        readonly TokyoLine line;
        readonly ShowaMesh g,glass;
        readonly int paint,belt,seat,lining,wall,divider,posterOffset;
        readonly float length;
        readonly Transform leading,trailing;
        readonly Transform[] cars;
        readonly Transform[] indicators;
        int lampSide;
        public Transform CarAt(float z)=>cars[line.Car(z)];
        readonly bool playerTrain;
        bool curved;
        readonly List<Transform> leaves=new();
        readonly TextMeshPro[] destination=new TextMeshPro[2];
        int direction;

        public ShowaTrain(Transform parent,Material skin,Material panes,TokyoLine route,bool playerTrain=false)
        {
            this.playerTrain=playerTrain;
            line=route;length=line.CarLength;
            Body=Root(line.Operator+" • "+line.Name,parent);
            g=new ShowaMesh(skin,panes); glass=new ShowaMesh(skin,panes);
            bool twoTone=line.Code is "JO" or "JT" or "JU" or "JTk";
            paint=line.Code switch {
                "M" or "Mb"=>0xb22223,"G"=>0xe9a441,"JC"=>0xe25b23,"JY"=>0x87a83a,
                "JK"=>0x348ab4,"JO"=>0x253e5f,"JT" or "JU" or "JTk"=>0x245543,"A"=>0xce533d,
                _=>line.National?line.Colour:0xbcbfbb
            };
            belt=line.Small?0xf6e9cb:twoTone?line.Code=="JO"?0xefe1b6:0xdd6e21:line.Colour;
            // Each fleet has its own combination of moquette, wall covering
            // and end panels. Keep the finish on the mesh, not the shared
            // material, so two trains can meet without exchanging colours.
            (seat,lining,wall,divider,posterOffset)=line.Code switch {
                "C"=>(0x8d414a,Veneer,0xd3a676,0xb58455,1),
                "I"=>(0x235858,Ivory,0xc3d2c6,0x97afa1,3),
                "M" or "Mb"=>(0x8c3134,Ivory,0xe4ccc2,0xc7a9a0,0),
                "T"=>(0x274f72,Ivory,0xdedacd,0xb9b5a4,2),
                _=>(line.Small?0x8c3134:0x274f72,Ivory,0xe0d7c1,0xd3c4a3,0)
            };
            var prototype=Root("Car 1",Body);
            Shell(prototype);
            cars=new Transform[line.Cars];
            indicators=new Transform[line.Cars];
            for(int i=0;i<line.Cars;i++)
            {
                Transform car=i==0?prototype:Object.Instantiate(prototype,Body);
                cars[i]=car;
                indicators[i]=car.Find("Door indicators");
                car.name="Car "+(i+1);
                car.localPosition=new(0,0,line.Centre(i));
                for(int k=0;k<4;k++)leaves.Add(car.GetChild(k));
            }
            if(playerTrain)PackRacks();
            leading=Cab(1);trailing=Cab(-1);
            g=glass=null; // The meshes are uploaded. Drop staging buffers for parked trains.
        }

        void Shell(Transform car)
        {
            float d=length-.27f;
            // Two meshes per side move all the leaves of that hand in unison.
            for(int s=-1;s<=1;s+=2)for(int part=-1;part<=1;part+=2)
            {
                for(int n=0;n<line.Doors;n++)
                {
                    float z=line.Door(n)+part*.327f,x=s*1.379f;
                    g.CoachPanel(line,x,.518f,z,.049f,1.024f,.647f,paint);
                    int leaf=line.Code switch
                    {
                        "M" or "Mb"=>0xdac1b6,"I"=>0xbccabe,"T"=>0xd7d3c5,"C"=>0xc9aa8b,_=>0xd2c7af
                    };
                    g.Box(x-s*.033f,.518f,z,.023f,1.023f,.635f,leaf,Ivory);
                    g.Box(x-s*.046f,.106f,z,.009f,.175f,.619f,0x8f8b80,Steel);
                    g.Box(x-s*.051f,.193f,z,.004f,.009f,.612f,Aluminium,Bright);
                    g.CoachPanel(line,x+s*.031f,.686f,z,.018f,.166f,.645f,belt,true);
                    g.CoachPanel(line,x,1.962f,z,.054f,.168f,.64f,paint);
                    g.Box(x-s*.037f,1.962f,z,.022f,.168f,.642f,leaf,Ivory);
                    for(int j=-1;j<=1;j+=2)
                    {
                        g.Box(x,1.45f,z+j*.283f,.064f,.875f,.076f,Aluminium,Steel);
                        g.Box(x,1.451f,z+j*.236f,.071f,.86f,.026f,Black,Enamel);
                        g.Box(x,1.453f+j*.415f,z,.07f,.035f,.495f,Black,Enamel);
                    }
                    glass.Box(x-s*.009f,1.448f,z,.01f,.806f,.448f,Glass);
                    // Two-sided decal on the lower corner of the droplight.
                    // Each half travels with its own sliding leaf.
                    float labelZ=z-part*.121f;
                    PrintCard(s,x-s*.016f,1.135f,labelZ,.164f,0);
                    PrintCard(-s,x-s*.002f,1.135f,labelZ,.164f,0);
                    g.Box(x,.98f,z-part*.317f,.083f,2.05f,.024f,Black);
                    // A flush finger pull fits inside the sliding door pocket.
                    g.Box(x-s*.046f,.891f,z-part*.195f,.011f,.192f,.057f,Nickel,Bright);
                    g.Box(x-s*.053f,.891f,z-part*.195f,.005f,.159f,.035f,0x393934,Enamel);
                    g.Box(x-s*.056f,.891f,z-part*.18f,.007f,.159f,.009f,Aluminium,Bright);
                }
                var door=g.Bake("Sliding doors",car);
                if(playerTrain)door.gameObject.layer=SaloonReflection.Layer;
                glass.Bake("Door lights",door,default,true);
            }

            g.Box(0,-.152f,0,2.829f,.296f,d,0x242422,Steel);
            g.CoachFloor(line,d);
            g.Box(0,2.466f,0,2.22f,.14f,d,0xf8edcf,Ivory);
            g.Box(0,2.63f,0,2.25f,.176f,d,0x666867,Steel);
            for(int s=-1;s<=1;s+=2)
            {
                float x=1.422f*s;
                g.Fillet(1.065f*s,2.253f,0,.402f,.471f,d,s>0?0:90,s>0?90:180,0x737676,Steel,13);
                g.Fillet(.99f*s,2.031f,0,.35f,.379f,d,s>0?90:180,s>0?0:90,0xefe6d1,Ivory);
                g.CoachPanel(line,x,2.171f,0,.113f,.285f,d,paint);
                g.Box(s*1.481f,2.294f,0,.041f,.052f,d,0x7e3931,Steel);
                g.Box(x-s*.081f,2.151f,0,.078f,.218f,d,wall,lining);
                g.CoachPanel(line,s*1.455f,-.04f,0,.064f,.107f,d,paint);
                for(int j=0;j<line.Doors;j++)
                {
                    float z=line.Door(j);
                    DoorSurround(s,z);
                    g.Box(s*1.346f,.021f,z,.275f,.033f,1.345f,Aluminium,Steel);
                    g.Box(s*1.255f,2.133f,z,.238f,.201f,1.413f,Cream,Ivory);
                    g.Box(s*1.125f,2.131f,z,.028f,.183f,1.276f,0x797971,Bright);
                    g.Box(s*1.109f,2.131f,z,.006f,.169f,1.25f,0x433d33,Enamel);
                    // Both plates read from left to right as seen from the aisle.
                    float front=s*1.105f,from=z+s*.613f,to=z-s*.613f;
                    g.Face(new(front,2.054f,from),new(front,2.208f,from),
                        new(front,2.208f,to),new(front,2.054f,to),0xffffff,Map+line.Diagram);
                    for(int r=-2;r<=2;r++)
                        g.Box(s*(1.35f+r*.033f),.038f,z,.009f,.004f,1.28f,0x46453e,Steel);
                    for(int k=-1;k<=1;k+=2)
                    {
                        g.Box(s*1.465f,1.005f,z+k*.69f,.064f,2.024f,.074f,Black);
                    g.Box(s*1.269f,1.033f,z+k*.709f,.118f,2.04f,.097f,wall,lining);
                        g.Box(s*1.227f,1.432f,z+k*.71f,.028f,.126f,.071f,0xa44236,Enamel);
                    }
                }
                for(int a=0;a<=line.Doors;a++)
                {
                    float start=a==0?-d*.5f:line.Door(a-1)+.7f;
                    float end=a==line.Doors?d*.5f:line.Door(a)-.7f;
                    float z=(start+end)*.5f, span=end-start;
                    Bay(s,z,span,a==0||a==line.Doors,a);
                }
                for(int j=0;j<8;j++)g.Fluorescent(s*.766f,(j-3.5f)*d/8,d/8);
                for(int j=0;j<4;j++)g.Ventilator(s*.31f,(j-1.5f)*d/4,line.Code=="I");
                // The panels seat behind the reflector. Shadow line on the
                // folded edge and a narrow bead between transverse sheets.
                g.Box(s*.594f,2.392f,0,.016f,.012f,d,0xb9b39f,Steel);
                g.Box(s*.607f,2.391f,0,.012f,.014f,d,Cream,Ivory);
                for(int j=1;j<=7;j++)
                    g.Box(0,2.394f,s*d*j/16,1.17f,.006f,.014f,0xbab4a1,Steel);
                for(int j=-1;j<=1;j+=2)
                {
                    g.Box(s*.889f,1.142f,j*d*.494f,.93f,2.29f,.061f,wall,lining);
                    g.Box(s*.889f,1.43f,j*(d*.494f-.04f),.57f,.799f,.053f,Black,Enamel);
                    g.Box(s*.889f,1.43f,j*(d*.494f-.073f),.53f,.747f,.02f,0x384444,GlassBlack);
                    // End-wall droplight, aluminium surround and safety rail.
                    float face=j*(d*.494f-.085f);
                    for(int k=-1;k<=1;k+=2)
                    {
                        g.Box(s*.889f+k*.26f,1.43f,face,.018f,.744f,.016f,Nickel,Bright);
                        g.Box(s*.889f,1.43f+k*.369f,face,.525f,.017f,.016f,Nickel,Bright);
                        g.Tube(s*.889f+k*.311f,1.154f,face,.139f,.022f,Nickel,Bright,8);
                    }
                    g.Rod(new(s*.889f-.312f,1.154f,face-j*.067f),new(s*.889f+.312f,1.154f,face-j*.067f),.014f,Aluminium,Bright);
                    g.Box(s*.889f,1.489f,face,.519f,.023f,.029f,Nickel,Bright);
                    g.Box(s*.889f,1.511f,face-j*.016f,.099f,.024f,.033f,0x8c846a,Bright);
                    g.Box(s*.448f,1.04f,j*d*.498f,.096f,2.087f,.26f,0x34332f,Steel);
                    g.Box(s*.451f,1.038f,j*(d*.498f-.134f),.072f,2.075f,.019f,0xaca697,Bright);
                    g.Box(s*.451f,1.036f,j*(d*.498f-.146f),.021f,2.072f,.009f,0x514c43,Enamel);
                    g.Box(s*.368f,2.172f,j*(d*.495f-.109f),.265f,.129f,.022f,0x837d70,Bright);
                    for(int n=-2;n<=2;n++)
                        g.Box(s*.368f,2.172f+n*.021f,j*(d*.495f-.122f),.225f,.011f,.009f,0x353630,Enamel);
                }
                g.Box(0,2.201f,s*d*.495f,1.118f,.337f,.21f,wall,lining);
                g.Box(0,.007f,s*d*.5f,.81f,.046f,.32f,0x6d706b,Steel);
                Bogie(s*d*.342f);
            }
            for(int k=-2;k<=2;k++)
            {
                g.Box(0,2.789f,k*2.66f,.98f,.178f,1.184f,0x696b64,Steel);
                g.Box(0,2.905f,k*2.66f,1.077f,.049f,1.27f,Nickel,Steel);
                float box=k*1.923f;
                g.Box(0,-.52f,box,2.311f,.489f,1.733f,0x323534,Steel);
                for(int side=-1;side<=1;side+=2)
                {
                    g.Box(side*1.16f,-.509f,box,.039f,.35f,1.52f,0x474841,Steel);
                    for(int vent=0;vent<4;vent++)
                        g.Box(side*1.184f,-.59f+vent*.054f,box,.022f,.022f,1.21f,0x20211f,Steel);
                    for(int end=-1;end<=1;end+=2)
                        g.Box(side*1.193f,-.515f,box+end*.68f,.042f,.231f,.048f,0x77766b,Steel);
                }
            }
            if(!line.Small && line.Code!="JX")
            {
                for(int s=-1;s<=1;s+=2)
                {
                    g.Rod(new(s*.56f,2.752f,-1),new(s*.56f,3.421f,0),.034f,Black);
                    g.Rod(new(s*.56f,3.421f,0),new(s*.56f,4.12f,-1),.034f,Black);
                }
                g.Box(0,4.13f,-1,1.929f,.055f,.119f,Black);
            }
            SaloonDetails(d);
            var shell=g.Bake("Enamel body and upholstered saloon",car);
            if(playerTrain)shell.gameObject.layer=SaloonReflection.Layer;
            glass.Bake("Window lights",car,default,true);
            // One mesh for all the illuminated lenses on this car. Both
            // sides have unlit fittings. Rotate the lit faces to the active
            // side so they also follow the car on the curved Sōbu tracks.
            for(int n=0;n<line.Doors;n++)
            {
                float z=line.Door(n)+PilotOffset;
                g.Rod(new(1.528f,PilotY,z),new(1.545f,PilotY,z),.043f,0xf41308,Lamp,16,.035f);
                g.Rod(new(1.545f,PilotY,z),new(1.551f,PilotY,z),.035f,0xff3c16,Lamp,16,.021f);
            }
            var lights=g.Bake("Door indicators",car);
            lights.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            lights.gameObject.SetActive(false);
        }

        const float PilotY=1.838f,PilotOffset=.945f;
        void DoorSurround(int s,float z)
        {
            // Rolled stainless reveal, black weather strip, recessed lintel
            // and drip rail. The doors slide behind the fixed metalwork.
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(s*1.487f,1.039f,z+k*.73f,.031f,2.014f,.023f,Nickel,Bright);
                g.Box(s*1.503f,1.042f,z+k*.722f,.009f,2.02f,.011f,Aluminium,Bright);
                g.Box(s*1.485f,1.035f,z+k*.746f,.012f,2.016f,.01f,0x464139,Steel);
            }
            g.Box(s*1.451f,2.043f,z,.091f,.036f,1.406f,Black,Enamel);
            g.Box(s*1.485f,2.064f,z,.041f,.023f,1.469f,Aluminium,Bright);
            g.Box(s*1.495f,2.112f,z,.074f,.024f,1.589f,Nickel,Bright);
            g.Box(s*1.529f,2.127f,z,.012f,.026f,1.589f,Aluminium,Bright);

            // A ruby lens in a nickel bezel to the right of each doorway.
            // Its state indicates door movement, never permission to board.
            float c=z+s*PilotOffset;
            Vector3 At(float x)=>new(s*x,PilotY,c);
            g.Box(s*1.49f,PilotY,c,.015f,.188f,.136f,0x343333,Enamel);
            g.Box(s*1.498f,PilotY,c,.012f,.18f,.13f,Nickel,Bright);
            g.Rod(At(1.504f),At(1.52f),.062f,Black,Enamel,16,.057f);
            g.Rod(At(1.519f),At(1.529f),.058f,Aluminium,Bright,16,.05f);
            g.Rod(At(1.529f),At(1.542f),.042f,0x66150f,Enamel,16,.034f);
            g.Rod(At(1.542f),At(1.548f),.034f,0x92251b,Enamel,16,.02f);
            for(int k=-1;k<=1;k+=2)
                g.Rod(At(1.504f)+Vector3.up*(k*.073f),At(1.508f)+Vector3.up*(k*.073f),.007f,0x403e38,Steel,6);
        }

        void SaloonDetails(float d)
        {
            for(int k=-1;k<=1;k+=2)
            {
                float face=k*(d*.494f-.041f);
                // End bulkhead and the dark concertina between adjacent cars.
                g.Box(0,2.323f,face,2.211f,.154f,.078f,0xe4d8be,Ivory);
                g.Box(0,2.294f,face-k*.046f,2.223f,.023f,.024f,Nickel,Bright);
                for(int s=-1;s<=1;s+=2)
                {
                    g.Box(s*1.151f,2.28f,face,.12f,.088f,.066f,0xe4d8be,Ivory);
                    g.Box(s*.447f,1.027f,k*(length*.5f-.11f),.081f,2.055f,.23f,0x251f1a,Steel);
                    for(int r=0;r<3;r++)
                    {
                        float p=k*(length*.5f-.023f-r*.056f);
                        g.Box(s*.416f,1.025f,p,.044f,2.05f,.019f,0x5d5851,Enamel);
                        g.Box(s*.211f,2.052f,p,.422f,.041f,.019f,0x494843,Enamel);
                    }
                }
                g.Box(0,2.174f,k*(length*.5f-.113f),.972f,.232f,.238f,0x252524,Steel);

                // Twin paper inserts hung above the aisle, readable on either side.
                float rail=k*d*.169f;
                for(int s=-1;s<=1;s+=2)
                {
                    g.Box(.51f*s,2.354f,rail,.013f,.093f,.018f,Nickel,Bright);
                    if(!playerTrain)AisleCard(line.Cars/2,k,s,rail);
                }
                g.Box(0,2.317f,rail,1.074f,.029f,.018f,Aluminium,Bright);
                g.Box(0,2.007f,rail,1.036f,.012f,.013f,Nickel,Bright);
            }
            if(line.Small||line.Code=="C")for(int k=-1;k<=1;k++)CeilingFan(k*d*.34f);
        }

        void CeilingFan(float z)
        {
            var centre=new Vector3(0,2.235f,z);
            g.Rod(centre+Vector3.up*.147f,centre+Vector3.up*.165f,.127f,0xc0bda7,Steel,16,.151f);
            g.Rod(centre,centre+Vector3.up*.16f,.084f,0x777765,Steel,12,.106f);
            g.Hoop(centre,.249f,.007f,0xa9ac98,Bright,true);
            g.Hoop(centre-Vector3.up*.056f,.208f,.004f,Aluminium,Bright,true);
            g.Hoop(centre-Vector3.up*.068f,.136f,.004f,Aluminium,Bright,true);
            for(int n=0;n<16;n++)
            {
                Vector3 dir=Quaternion.Euler(0,n*22.5f,0)*Vector3.right;
                var rim=centre+dir*.249f;
                var bend=centre+dir*.209f-Vector3.up*.056f;
                g.Rod(rim,bend,.0031f,Aluminium,Bright,4);
                g.Rod(bend,centre+dir*.054f-Vector3.up*.078f,.0031f,Aluminium,Bright,4);
                if(n%4!=0)continue;
                g.Rod(rim,centre+dir*.06f+Vector3.up*.094f,.005f,Nickel,Bright,5);
                var tangent=Vector3.Cross(dir,Vector3.up);
                g.Blade(centre+dir*.038f,centre+dir*.194f+tangent*.069f+Vector3.up*.017f,
                    centre+dir*.219f-tangent*.043f-Vector3.up*.014f,centre+dir*.042f-tangent*.052f,z);
            }
            g.Rod(centre-Vector3.up*.085f,centre,.054f,0xcfc7a8,Ivory,16,.071f);
            g.Rod(centre-Vector3.up*.087f,centre-Vector3.up*.085f,.033f,0x31574d,Enamel,16);
        }

        // A continuous pad with a rolled front and a shallow crown. The hip
        // still rests on the 501 mm plane, clear of the raked back cushion.
        // Follow each section from underneath, up the aisle side, then down
        // the window side. Millimetres in a right-hand bay.
        static readonly Vector2[] Cushion={
            new(705,359),new(666,365),new(642,379),new(629,403),new(626,430),
            new(630,454),new(644,477),new(668,491),new(705,497),new(803,501),
            new(988,501),new(1065,499),new(1100,493),new(1120,479),
            new(1127,458),new(1127,376),new(1106,359)
        };
        static readonly Vector2[] Backrest={
            new(1161,452),new(1139,464),new(1128,485),new(1126,524),
            new(1139,639),new(1155,755),new(1171,875),new(1178,905),
            new(1191,936),new(1214,956),new(1247,964),new(1274,957),
            new(1294,934),new(1302,905),new(1302,471),new(1280,452)
        };

        void Upholstery(int side,float z,float span,int seats,Vector2[] section,int cord,Vector2 centre)
        {
            // Only three strips per section, independent of seat count. The
            // short bevel folds the cover around each end by the partition.
            float half=span*.5f-.126f;
            float flat=half-.014f;
            Vector3 Point(Vector2 p,float along)=>new(side*p.x*.001f,p.y*.001f,z+side*along);
            Vector2 Fold(Vector2 p)=>Vector2.MoveTowards(p,centre,11);
            Vector3 Normal(int i)
            {
                var a=section[(i+section.Length-1)%section.Length];
                var b=section[i];var c=section[(i+1)%section.Length];
                var v=((b-a).normalized+(c-b).normalized).normalized;
                return new(-side*v.y,v.x,0);
            }
            // UV0.x is the seat number. UV0.y measures cloth around the
            // curve from the piping. The positive offset distinguishes seat
            // faces from ordinary cloth and from the moving strap pivots.
            float Phase(float d)=>seats*(.5f+d/(span-.15f));
            float arc=3;
            for(int i=1;i<=cord;i++)arc-=Vector2.Distance(section[i-1],section[i])*.001f;
            for(int i=0;i<section.Length;i++)
            {
                int j=(i+1)%section.Length;
                var a=section[i];var b=section[j];
                var na=Normal(i);var nb=Normal(j);
                var foldedA=Fold(a);var foldedB=Fold(b);
                float next=arc+Vector2.Distance(a,b)*.001f;
                for(int k=-1;k<=1;k++)
                {
                    float l=k<0?-half:k>0?flat:-flat;
                    float r=k>0?half:k<0?-flat:flat;
                    var al=Point(k<0?foldedA:a,l);var ar=Point(k>0?foldedA:a,r);
                    var bl=Point(k<0?foldedB:b,l);var br=Point(k>0?foldedB:b,r);
                    var outwards=Vector3.forward*(side*k);
                    Vector3 Turn(Vector3 n)=>(n*.31f+outwards).normalized;
                    int start=g.PassengerStart;
                    g.SoftFace(al,ar,br,bl,
                        k<0?Turn(na):na,k>0?Turn(na):na,k>0?Turn(nb):nb,k<0?Turn(nb):nb,seat,Cloth);
                    g.PassengerUV(start,new(Phase(l),arc));
                    g.PassengerUV(start+1,new(Phase(r),arc));
                    g.PassengerUV(start+2,new(Phase(r),next));
                    g.PassengerUV(start+3,new(Phase(l),next));
                    if(k==0)continue;
                    var c=Point(centre,k*half);
                    g.Face(c,k<0?al:br,k<0?bl:ar,c,seat,Cloth);
                }
                arc=next;
            }
        }

        // Both ends disappear into the sockets. Share the radial normals
        // across each join so a reflected window moves smoothly on the pole.
        void Handrail(Vector3 a,Vector3 b,float radius)
        {
            var axis=(b-a).normalized;
            var u=Vector3.forward;
            var v=Vector3.Cross(axis,u);
            var p=u;
            const int sides=16;
            for(int i=1;i<=sides;i++)
            {
                float angle=2*Mathf.PI*i/sides;
                var q=i==sides?u:Mathf.Cos(angle)*u+Mathf.Sin(angle)*v;
                g.SoftFace(a+p*radius,a+q*radius,b+q*radius,b+p*radius,
                    p,q,q,p,Aluminium,Bright);
                p=q;
            }
        }

        internal static int Straps(float span)=>Mathf.RoundToInt(span/.476f);
        internal static float StrapZ(float z,float span,int straps,int k)=>
            z+(k-(straps-1)*.5f)*(span-.15f)/straps;

        void Bay(int s,float z,float span,bool end,int a)
        {
            float x=1.436f*s;
            g.Sill(s,z,span);
            g.CoachPanel(line,x,.443f,z,.09f,.949f,span,paint);
            g.CoachPanel(line,x,1.997f,z,.097f,.17f,span,paint);
            g.CoachPanel(line,x+s*.047f,.686f,z,.024f,.18f,span,belt,true);
            g.CoachPanel(line,x+s*.05f,.535f,z,.021f,.029f,span,belt,true);
            g.Box(x-s*.099f,.486f,z,.045f,.963f,span,wall,lining);
            g.Box(x-s*.095f,1.997f,z,.041f,.172f,span,wall,lining);
            // Leave a solid sliding pocket between each jamb and the first
            // window. A door leaf travels behind the lining when open.
            const float pocket=.61f;
            float start=z-span*.5f,clear=span;
            for(int k=-1;k<=1;k+=2)
            {
                if(k<0?a==0:a==line.Doors)continue;
                float centre=z+k*(span-pocket)*.5f;
                g.CoachPanel(line,s*1.461f,1.422f,centre,.049f,1.056f,pocket,paint);
                // On longer cars alternate the framed cards with plain
                // pockets so one view never repeats an entire row of artwork.
                if(k<0 && (a==line.Doors || (a+(s>0?0:1))%2==1))
                {
                    g.Box(s*1.276f,1.46f,centre,.022f,.315f,.462f,Nickel,Bright);
                    g.Box(s*1.264f,1.46f,centre,.005f,.301f,.449f,0x574b37,Enamel);
                    if(playerTrain)printFrames.Add((s,centre,a));
                    else FramedCard(line.Cars/2,s,centre,a);
                }
                else if(k>0)
                {
                    int face=a==0?3:1;
                    g.Box(s*1.278f,1.734f,centre,.023f,.138f,.206f,0x6a6055,Steel);
                    PrintCard(s,s*1.265f,1.734f,centre,.192f,face);
                }
                g.Box(s*1.299f,1.431f,centre,.026f,1.014f,pocket+.008f,wall,lining);
                g.Box(s*1.283f,1.431f,centre+k*.252f,.011f,.983f,.012f,Nickel,Bright);
                clear-=pocket;
                if(k<0)start+=pocket;
            }
            int count=Mathf.Max(1,Mathf.RoundToInt(clear/1.185f));
            float stride=clear/count;
            for(int j=0;j<count;j++)
            {
                float m=start+stride*(j+.5f);
                g.WindowSeal(s,m,stride);
                g.CoachPanel(line,x,1.424f,m-stride*.5f,.111f,1.048f,.139f,paint);
                g.Box(x-s*.089f,1.43f,m-stride*.5f,.078f,1.013f,.161f,wall,lining);
                for(int k=-1;k<=1;k+=2)
                {
                    g.Box(x,1.435f,m+k*(stride/2-.071f),.135f,1.035f,.062f,Black,Rubber);
                    g.Box(x,1.425f+k*.496f,m,.135f,.068f,stride-.066f,Black,Rubber);
                    g.Box(x-s*.075f,1.434f,m+k*(stride/2-.101f),.042f,.975f,.024f,Aluminium,Bright);
                    g.Box(x-s*.089f,1.427f+k*.465f,m,.035f,.033f,stride-.168f,Nickel,Bright);
                    g.Box(x+s*.068f,1.427f+k*.461f,m,.021f,.021f,stride-.188f,Nickel,Bright);
                    g.Box(x+s*.067f,1.427f,m+k*(stride/2-.107f),.018f,.924f,.017f,Nickel,Bright);
                }
                g.Box(x,1.477f,m,.145f,.041f,stride-.188f,Aluminium,Bright);
                // The catch turns over a dark, inset meeting rail. Its inner
                // lip and the felt-lined sash runners stand clear of the glass.
                g.Box(s*1.355f,1.468f,m,.027f,.031f,stride-.219f,0x484843,Rubber);
                g.Box(s*1.34f,1.485f,m,.021f,.024f,stride-.218f,0xc9c9be,Bright);
                for(int k=-1;k<=1;k+=2)
                {
                    float runner=m+k*(stride*.5f-.11f);
                    g.Box(s*1.332f,1.43f,runner,.028f,.943f,.024f,0x49473e,Rubber);
                    g.Box(s*1.313f,1.43f,runner-k*.008f,.016f,.952f,.022f,Aluminium,Bright);
                }
                g.Box(s*1.321f,1.907f,m,.066f,.059f,stride-.172f,wall,lining);
                g.Box(s*1.293f,1.877f,m,.018f,.013f,stride-.188f,Nickel,Steel);
                g.Box(x-s*.075f,1.501f,m,.065f,.044f,.162f,Nickel,Bright);
                g.Box(x-s*.111f,1.502f,m,.014f,.019f,.093f,0x554f45,Enamel);
                g.Box(x-s*.123f,1.516f,m,.035f,.012f,.098f,Aluminium,Bright);
                glass.Box(x,1.431f,m,.013f,.947f,stride-.166f,Glass);
            }
            g.CoachPanel(line,x,1.407f,start+clear-.04f,.122f,1.046f,.091f,paint);
            g.Box(s*1.312f,.927f,z,.19f,.039f,span,Nickel,Bright);
            g.Box(s*.997f,.208f,z,.591f,.369f,span-.085f,0x8b8072,Steel);
            int straps=Straps(span);
            g.Box(s*1.208f,.422f,z,.203f,.091f,span-.256f,0x413b35,Steel);
            Upholstery(s,z,span,straps,Cushion,8,new(890,431));
            Upholstery(s,z,span,straps,Backrest,6,new(1221,694));
            g.Box(s*.701f,.338f,z,.014f,.028f,span-.109f,0x463d38,Steel);
            g.Box(s*.697f,.067f,z,.015f,.088f,span-.11f,0x534e44,Steel);
            g.Box(s*.688f,.099f,z,.008f,.013f,span-.112f,Aluminium,Bright);
            g.Box(s*.704f,.025f,z,.038f,.023f,span-.091f,0x342f29,Rubber);
            for(int r=0;r<3;r++)
                g.Box(s*.698f,.122f+r*.041f,z,.01f,.014f,span-.268f,0x413e37,Steel);
            for(int k=-1;k<=1;k+=2)
            {
                float b=z+k*(span*.5f-.103f);
                Vector3 Post(float h)=>new(s*.651f,h,b);
                Handrail(Post(.151f),Post(1.994f),.022f);
                Handrail(Post(.774f),new(s*1.345f,.774f,b),.023f);
                // A steel rim captures the dark gasket and the warm laminate.
                // Cap nuts show on both faces of the low end screen.
                g.Box(s*.987f,.568f,b,.620f,.360f,.035f,Nickel,Bright);
                g.Box(s*.987f,.568f,b,.596f,.334f,.038f,0x675843,Enamel);
                g.Box(s*.987f,.568f,b,.587f,.325f,.041f,divider,lining);
                if(line.Code=="I")
                {
                    // Twin rails across the open upper half of the partition.
                    // Stay inside the divider's existing 41 mm thickness.
                    for(int bar=0;bar<2;bar++)
                    {
                        float h=.927f+bar*.14f;
                        Handrail(Post(h),new(s*1.272f,h,b),.014f);
                        g.Tube(s*.653f,h,b,.041f,.031f,Nickel,Bright,12);
                        g.Box(s*1.277f,h,b,.024f,.061f,.04f,Nickel,Bright);
                    }
                }
                if(line.Code=="C")
                {
                    // Recessed edge band and raised D-shaped grab by the
                    // door. Its foot fits between the glass and the cushion.
                    Vector3 edge=new(s*1.264f,.774f,b),top=edge+Vector3.up*.341f;
                    Handrail(edge,top,.017f);
                    Handrail(top,Post(top.y),.017f);
                    g.Tube(top.x,top.y,b,.04f,.027f,Nickel,Bright,12);
                    g.Tube(s*.651f,top.y,b,.04f,.03f,Nickel,Bright,12);
                    g.Box(s*.987f,.653f,b,.542f,.017f,.042f,0x72472d,Timber);
                }
                // Matching inset on the plinth with a scuff strip at shoe height.
                g.Box(s*.997f,.221f,b+k*.063f,.553f,.298f,.008f,divider,lining);
                g.Box(s*.997f,.057f,b+k*.064f,.565f,.034f,.011f,Nickel,Bright);
                for(int endX=-1;endX<=1;endX+=2)
                    g.Tube(s*(.987f+endX*.261f),.699f,b,.046f,.008f,Nickel,Bright,8);
                g.Box(s*.976f,.748f,b,.607f,.011f,.042f,0x675843,Timber);
                g.Tube(s*.651f,.774f,b,.058f,.032f,Nickel,Bright,10);
                // A tapered metal shoe on a dark rubber floor gasket. Keep
                // the old 74 mm footprint and the clear aisle beside it.
                g.Rod(Post(.011f),Post(.028f),.037f,0x383631,Enamel,12);
                g.Rod(Post(.026f),Post(.158f),.035f,Nickel,Bright,12,.028f);
                g.Rod(Post(.155f),Post(.173f),.031f,Aluminium,Bright,12,.024f);
                g.Tube(s*.651f,2,b,.068f,.035f,Nickel,Bright,10);
                g.Rod(new(s*.65f,2,b),new(s*1.37f,2,b),.025f,Aluminium,Bright);
            }
            g.Tube(s*.65f,2,z,span,.024f,Aluminium,Bright);
            for(int n=0;n<6;n++)g.Tube(s*(.79f+n*.085f),1.982f,z,span,.013f,Aluminium,Bright,8);
            for(int k=0;k<straps;k++)
            {
                float b=StrapZ(z,span,straps,k);
                g.Handhold(s*.65f,b,playerTrain,line.Code);
            }
            if(!end)
            {
                for(int j=-1;j<=1;j++)
                    g.Box(s*1.21f,2.249f,z+j*.705f,.029f,.37f,.638f,White,Poster+((a+j+(s+1)+posterOffset)&3),roll:s*37);
            }
        }

        void Bogie(float pivot)
        {
            // The same rail centres and crown height drive the wheelsets
            // and the permanent way. Only the inner flange dips below the head.
            const float radius=.362f, axle=TokyoScenery.RailTop+radius;
            float gauge=TokyoScenery.HalfGauge(line);
            g.Box(0,-.391f,pivot,2.026f,.212f,.526f,0x282a28,Steel);
            for(int end=-1;end<=1;end+=2)
            {
                float z=pivot+end*.964f;
                g.Rod(new(-1.12f,axle,z),new(1.12f,axle,z),.079f,0x37342f,Steel,10);
                for(int side=-1;side<=1;side+=2)
                {
                    void Disc(float x,float width,float r,int colour,int finish,int facets=16)
                        =>g.Rod(new(side*x,axle,z),new(side*(x+width),axle,z),r,colour,finish,facets);
                    Disc(gauge-.075f,.027f,radius+.026f,0x483d35,Steel);
                    Disc(gauge-.048f,.111f,radius,0x88837b,Bright);
                    Disc(gauge+.063f,.012f,.33f,0x343333,Steel);
                    Disc(gauge+.075f,.045f,.141f,0x514e48,Steel,10);
                    g.Box(side*1.066f,axle,z,.227f,.224f,.335f,0x494844,Steel);
                    Disc(1.179f,.044f,.113f,0x272928,Steel,10);
                    Disc(1.223f,.017f,.073f,0x767269,Steel,8);
                    float spring=z-end*.304f;
                    g.Box(side*1.052f,-.42f,spring,.168f,.254f,.163f,Black,Steel);
                    for(int j=0;j<4;j++)
                        g.Box(side*1.052f,-.51f+j*.056f,spring,.204f,.027f,.193f,0x62605a,Steel);
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                g.Box(side*.99f,-.553f,pivot,.157f,.168f,2.46f,0x363731,Steel);
                g.Box(side*1.073f,-.58f,pivot,.048f,.045f,1.31f,0x595950,Steel);
                g.Box(side*1.099f,-.42f,pivot,.239f,.259f,.481f,0x272925,Rubber);
                g.Box(side*1.115f,-.534f,pivot,.268f,.048f,.536f,0x59574e,Steel);
            }
        }

        void Headlamp(int s,float z)
        {
            const float y=2.309f;
            g.Rod(new(0,y,z-s*.082f),new(0,y,z+s*.064f),.214f,0x343837,Steel,32,.199f);
            g.Rod(new(0,y,z+s*.064f),new(0,y,z+s*.113f),.201f,Nickel,Bright,32,.18f);
            g.Tube(0,y,z+s*.106f,.028f,.166f,Black,Enamel,32);
            g.Tube(0,y,z+s*.119f,.014f,.153f,s>0?0xe7be7c:0x928d7a,Bright,32);
            g.Rod(new(0,y,z+s*.125f),new(0,y,z+s*.144f),.139f,s>0?0xffcf8d:0x777566,s>0?Backlit:Bright,32,.124f);
            g.Rod(new(0,y,z+s*.143f),new(0,y,z+s*.158f),.123f,s>0?0xffe6b2:0x454942,s>0?Lamp:Bright,32,.09f);
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3;
                g.Tube(Mathf.Cos(a)*.173f,y+Mathf.Sin(a)*.173f,z+s*.112f,.012f,.007f,0x514d45,Bright,6);
            }
        }

        void Marker(int s,int k,float z)
        {
            float x=k*1.076f;
            const float y=.365f;
            g.Tube(x,y,z+s*.035f,.057f,.131f,0x3f3833,Steel,24);
            g.Rod(new(x,y,z+s*.047f),new(x,y,z+s*.099f),.124f,Aluminium,Bright,24,.105f);
            g.Tube(x,y,z+s*.097f,.017f,.094f,Black,Enamel,24);
            g.Rod(new(x,y,z+s*.104f),new(x,y,z+s*.125f),.082f,0x831714,Enamel,24,.071f);
            g.Rod(new(x,y,z+s*.124f),new(x,y,z+s*.138f),.07f,s<0?0xff2112:0xbb261f,s<0?Lamp:Enamel,24,.044f);
            g.Tube(x,y,z+s*.138f,.005f,.031f,s<0?0xff6331:0x951c1a,s<0?Lamp:Enamel,20);
            for(int i=-1;i<=1;i+=2)
                g.Tube(x+i*.115f,y,z+s*.073f,.019f,.009f,0x665e52,Bright,6);
        }

        void Coupler(int s,float z)
        {
            // Drawbar, cast head, guiding horn and the recessed mating face.
            g.Panel(0,-.294f,z+s*.111f,.593f,.319f,.061f,.045f,0x464642,Steel);
            g.Tube(0,-.298f,z+s*.204f,.212f,.135f,0x252722,Steel,12);
            g.Panel(0,-.3f,z+s*.311f,.411f,.245f,.106f,.042f,0x52524e,Steel);
            g.Panel(0,-.3f,z+s*.366f,.36f,.192f,.022f,.022f,0x282823,Steel);
            g.Box(s*.112f,-.295f,z+s*.412f,.113f,.164f,.103f,0x66665f,Steel,yaw:17);
            g.Box(-s*.115f,-.294f,z+s*.382f,.116f,.122f,.016f,0x101311,Enamel);
            g.Box(0,-.448f,z+s*.255f,.319f,.067f,.176f,0x46423c,Steel);
            for(int k=-1;k<=1;k+=2)
            {
                for(int j=-1;j<=1;j+=2)
                    g.Tube(k*.237f,-.296f+j*.092f,z+s*.143f,.027f,.023f,Nickel,Bright,6);
                g.Tube(k*.79f,-.417f,z+s*.179f,.101f,.052f,0x676356,Bright,10);
                g.Tube(k*.79f,-.417f,z+s*.231f,.011f,.032f,Black,Steel,10);
                g.Box(k*.977f,-.244f,z+s*.111f,.31f,.18f,.053f,0x534f44,Steel);
                g.Box(k*.977f,-.244f,z+s*.14f,.237f,.123f,.017f,0x191916,Steel);
                g.Box(k*.977f,-.338f,z+s*.15f,.341f,.028f,.143f,0x777669,Bright);
            }
        }

        // The two end meshes exchange places at a reversal, so lamp lenses can
        // be baked with the bodywork. Route blinds remain on their own mounts.
        Transform Cab(int s)
        {
            float end=length*line.Cars*.5f-.048f;
            float z=s*end;
            g.Panel(0,1.369f,z-s*.237f,2.913f,2.698f,.268f,.443f,0x60645f,Steel);
            g.Panel(0,1.25f,z-s*.148f,2.872f,2.571f,.252f,.331f,paint,Enamel);
            g.Panel(0,1.23f,z-s*.062f,2.816f,2.469f,.131f,.274f,paint,Enamel);
            g.Panel(0,1.24f,z-s*.012f,2.765f,2.413f,.049f,.242f,paint,Enamel);
            g.Box(0,.695f,z+s*.016f,2.726f,.18f,.02f,belt,Enamel);
            g.Box(0,.531f,z+s*.017f,2.723f,.03f,.027f,belt,Enamel);
            g.Box(0,.049f,z,2.732f,.091f,.091f,0x2b2b25,Steel);
            g.Box(0,-.274f,z,2.367f,.33f,.204f,0x35342e,Steel);
            Coupler(s,z);
            g.Box(0,1.076f,z+s*.015f,.74f,2.096f,.023f,Black,Steel);
            g.Box(0,1.076f,z+s*.03f,.707f,2.046f,.03f,paint,Enamel);
            g.Box(0,.696f,z+s*.055f,.673f,.176f,.02f,belt,Enamel);
            g.Box(0,.531f,z+s*.055f,.673f,.03f,.02f,belt,Enamel);
            for(int k=-1;k<=1;k++)
            {
                float x=k*.865f,w=k==0?.567f:.832f;
                g.Panel(x,1.457f,z+s*.057f,w+.011f,.932f,.096f,.088f,0x111513,Enamel);
                g.Panel(x,1.457f,z+s*.106f,w-.038f,.878f,.018f,.068f,Nickel,Bright);
                g.Panel(x,1.457f,z+s*.116f,w-.061f,.848f,.016f,.058f,0x111513,Enamel);
                g.Panel(x,1.457f,z+s*.126f,w-.086f,.82f,.013f,.051f,0x102025,GlassBlack);
                if(k==0)continue;
                // Pantograph wiper linkage, rubber blade and its pivot nut.
                g.Rod(new(x-s*.25f,1.013f,z+s*.16f),new(x+s*.105f,1.42f,z+s*.17f),.009f,0x464b47,Bright);
                g.Rod(new(x-s*.207f,1.008f,z+s*.157f),new(x+s*.148f,1.42f,z+s*.166f),.006f,Nickel,Bright);
                g.Rod(new(x-s*.077f,1.391f,z+s*.15f),new(x+s*.298f,1.45f,z+s*.15f),.015f,Black,Enamel);
                g.Box(x+s*.123f,1.42f,z+s*.169f,.081f,.029f,.032f,Nickel,Bright,roll:9*s);
                g.Tube(x-s*.207f,1.008f,z+s*.144f,.054f,.018f,Black,Steel);
                g.Tube(x-s*.25f,1.013f,z+s*.183f,.017f,.017f,0x535854,Bright,6);
                Marker(s,k,z);
                g.Panel(k*.714f,.354f,z+s*.024f,.379f,.192f,.035f,.028f,0x383532,Steel);
                g.Panel(k*.714f,.354f,z+s*.044f,.355f,.163f,.018f,.017f,Black,Enamel);
                for(int j=-2;j<=2;j++)
                    g.Box(k*.714f,.36f+j*.032f,z+s*.059f,.339f,.017f,.042f,paint,Enamel,pitch:31*s);
                g.Panel(k*.826f,2.123f,z+s*.028f,.845f,.297f,.073f,.035f,0x262625,Steel);
                g.Panel(k*.826f,2.123f,z+s*.066f,.781f,.251f,.011f,.023f,0x090d0c,Enamel);
                g.Box(k*.826f,2.286f,z+s*.084f,.857f,.022f,.117f,paint,Enamel);
                g.Rod(new(x-s*.25f,1.013f,z+s*.119f),new(x-s*.25f,1.013f,z+s*.182f),.03f,Nickel,Bright,14);
                for(int n=0;n<4;n++)
                    g.Tube(k*1.276f,.16f+n*.055f,z+s*.022f,.028f,.012f,Nickel,Bright,8);
                g.Rod(new(k*.413f,.09f,z+s*.01f),new(k*.413f,.09f,z+s*.149f),.026f,Black,Steel,12);
                g.Rod(new(k*.413f,.09f,z+s*.149f),new(k*.49f,-.255f,z+s*.214f),.032f,Black,Steel,12);
                g.Rod(new(k*.49f,-.255f,z+s*.214f),new(k*.79f,-.417f,z+s*.184f),.033f,Black,Steel,12);
                g.Rod(new(k*.422f,.214f,z+s*.087f),new(k*.422f,.904f,z+s*.087f),.019f,Aluminium,Bright);
                foreach(float y in new[]{.214f,.904f})
                {
                    g.Tube(k*.422f,y,z+s*.033f,.033f,.046f,0x383938,Steel);
                    g.Tube(k*.422f,y,z+s*.071f,.069f,.023f,Nickel,Bright);
                }
                for(int j=-1;j<=1;j+=2)
                    g.Tube(k*.826f+j*.4f,2.122f,z+s*.068f,.022f,.009f,Nickel,Bright,6);
            }
            g.Panel(s*.279f,.862f,z+s*.063f,.083f,.155f,.039f,.017f,0x636158,Bright);
            g.Tube(s*.279f,.884f,z+s*.104f,.059f,.026f,Nickel,Bright);
            g.Rod(new(s*.279f,.884f,z+s*.13f),new(s*.145f,.87f,z+s*.13f),.017f,Aluminium,Bright);
            g.Tube(s*.279f,.822f,z+s*.085f,.012f,.013f,Black);
            Headlamp(s,z);
            int yaw=s<0?0:180;
            var cab=g.Bake("Cab • route blinds",Body);
            destination[s>0?1:0]=Label(cab,"",-.826f*s,2.12f,z+s*.079f,.187f,0xffedc0,yaw);
            Label(cab,"  ３７  ",.826f*s,2.12f,z+s*.079f,.202f,0xffedbe,yaw);
            Label(cab,line.Small?"５１８":"３６２",0,.384f,z+s*.08f,.13f,Cream,yaw);
            return cab;
        }

        // Articulate the visible formation on the Sōbu climb. Camera and
        // collision coordinates stay tangent to the car the player occupies.
        public void AlignLocal(Transform site,float centre,int sign)
        {
            float lane=KandaWalk.Rail("JB",sign);
            void Place(Transform item,float z,bool end)
            {
                float d=centre+z;
                var p=site.TransformPoint(KandaRail.Local(d,lane));
                var forward=site.TransformDirection(KandaRail.Local(d+1,lane)-KandaRail.Local(d-1,lane));
                var rot=Quaternion.LookRotation(forward);
                if(end)
                {
                    p-=rot*new Vector3(0,0,z);
                    if(direction<0)rot*=Quaternion.Euler(0,180,0);
                }
                item.SetPositionAndRotation(p,rot);
            }
            for(int i=0;i<cars.Length;i++)Place(cars[i],line.Centre(i),false);
            Place(leading,line.Centre(direction>0?line.Cars-1:0),true);
            Place(trailing,line.Centre(direction>0?0:line.Cars-1),true);
            curved=true;
        }

        internal void ShowService(TokyoTrip trip,float time,Vector3 p,float angle)
        {
            Body.SetLocalPositionAndRotation(p,Quaternion.Euler(0,angle,0));
            Operate(trip,trip.Direction,time,trip.Side);
        }

        internal void AtIsland(TokyoTrip viewer,int sign,float phase,int side)=>
            Operate(viewer,sign,phase,side,31);

        public void Move(TokyoTrip trip,bool opposite=false)
        {
            int service=opposite?-trip.Direction:trip.Direction;
            if(opposite && trip.OtemachiInView)
            {
                Body.localPosition=trip.OtemachiTrain(service,out _,out float phase);
                int side=trip.Line.Stops[trip.OtemachiIndex].SidePlatforms?-service:service;
                Operate(trip,service,phase,side,TokyoTrip.HubDwell);
                return;
            }
            float time=opposite?trip.OppositeTime:trip.Time;
            float z=opposite?trip.OffsetAt(time,service):trip.TrainZ;
            float x=opposite?trip.PassingTrack:0;
            if(opposite && trip.Central!=null && line.Code=="JO")x+=trip.Side*2*CentralWalk.Split;
            Body.localPosition=new(x,0,z);
            if(curved && !KandaScene.InRange(trip))
            {
                for(int i=0;i<cars.Length;i++)
                    cars[i].SetLocalPositionAndRotation(Vector3.forward*line.Centre(i),Quaternion.identity);
                leading.localPosition=trailing.localPosition=Vector3.zero;
                direction=0;
                curved=false;
            }
            Operate(trip,service,time,opposite?-trip.Side:trip.Side);
        }

        void Operate(TokyoTrip trip,int service,float time,int edge,float? dwell=null)
        {
            if(direction!=service)
            {
                direction=service;
                leading.localRotation=trailing.localRotation=direction>0?Quaternion.identity:Quaternion.Euler(0,180,0);
                foreach(var text in destination)
                {
                    text.text=line.Direction(trip.Index,direction);
                    text.fontSize=Mathf.Min(1.87f,7.35f/text.text.Length);
                }
            }
            float opening=TokyoTrip.DoorsAt(time,dwell??trip.Dwell);
            int active=opening>0?edge:0;
            if(active!=lampSide)
            {
                lampSide=active;
                var rotation=active<0?Quaternion.Euler(0,180,0):Quaternion.identity;
                foreach(var lamp in indicators)
                {
                    lamp.localRotation=rotation;
                    lamp.gameObject.SetActive(active!=0);
                }
            }
            for(int i=0;i<leaves.Count;i++)
            {
                int side=(i%4<2?-1:1);
                leaves[i].localPosition=Vector3.forward*((i%2==0?-1:1)*.665f*(edge==side?opening:0));
            }
        }
    }
}
