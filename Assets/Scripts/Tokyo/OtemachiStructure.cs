using System.Collections.Generic;
using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;
using static Shiosai.OtemachiPlan;

namespace Shiosai
{
    internal sealed partial class OtemachiStructure
    {
        public readonly Transform Body;
        readonly TokyoNetwork network;
        readonly Material finish;
        readonly ShowaMesh g;
        readonly List<Texture2D> floorMaps=new();
        readonly Dictionary<Deck,(Transform anchor,Texture2D lamps,Vector4 bounds)> passengerLights=new();

        // The two Marunouchi platforms have identical rows of ceiling tubes.
        // Both can use the same texture, offset by their centre separation.
        void LightPassengers(Deck deck)
        {
            var field=passengerLights[deck];
            float other=deck.Pair?Vector3.Dot(Find("M",-deck.Direction).Origin-deck.Origin,deck.Right):0;
            Shader.SetGlobalTexture("_DeckTubes",field.lamps);
            Shader.SetGlobalVector("_DeckUV",field.bounds);
            Shader.SetGlobalMatrix("_DeckSpace",field.anchor.worldToLocalMatrix);
            Shader.SetGlobalVector("_DeckExtent",new Vector4(deck.Width*.5f,deck.Half,other,deck.Height));
        }
        readonly List<(Vector3 centre,Vector3 half)> signs=new();

        // Store the horizontal footprint at construction. The platform can
        // change under a transfer or a train reversal, so always convert the
        // current camera position to station coordinates before testing.
        public Vector3 UnderSigns(Vector3 eye)
        {
            var site=Body.InverseTransformPoint(eye);
            float limit=site.y;
            foreach(var sign in signs)
            {
                var d=site-sign.centre;
                if(d.y<-.67f || d.y>1.75f)continue;
                float x=Mathf.Max(0,Mathf.Abs(d.x)-sign.half.x);
                float z=Mathf.Max(0,Mathf.Abs(d.z)-sign.half.z);
                if(x*x+z*z>=3.24f)continue;
                // Dip before the near clip plane crosses the fascia. Easing
                // back out prevents a camera pop as the walker passes it.
                float away=Mathf.InverseLerp(.43f,1.8f,Mathf.Sqrt(x*x+z*z));
                float low=sign.centre.y-.66f;
                limit=Mathf.Min(limit,Mathf.SmoothStep(low,site.y,away));
            }
            eye.y+=limit-site.y;
            return eye;
        }
        readonly List<Transform> beltSteps=new();
        readonly List<(Transform hour,Transform minute)> clocks=new();
        const int Mocha=0xad8568, Pearl=0xe7e2cf, Charcoal=0x292823;

        public OtemachiStructure(Transform root,Material skin,TokyoNetwork network)
        {
            Body=Root("大手町 • 昭和55年",root);
            this.network=network;
            finish=new Material(skin);
            finish.SetFloat("_Interchange",1);
            finish.SetTexture("_CarriageMaps",Resources.Load<Texture2D>("Showa/CarriageMaps"));
            finish.SetTexture("_StationPlan",Resources.Load<Texture2D>("Showa/StationPlan"));
            g=new(finish);
            foreach(var d in Decks)Platform(d);
            foreach(var f in Flights)Stair(f);
            Concourse(1);
            Concourse(2);
        }

        public static void ClearPassengerLights()
        {
            Shader.SetGlobalVector("_DeckExtent",Vector4.zero);
            Shader.SetGlobalTexture("_DeckTubes",null);
        }

        public void Dispose()
        {
            ClearPassengerLights();
            foreach(var texture in floorMaps)Object.Destroy(texture);
            Object.Destroy(finish);
        }

        public void Place(string code,int sign,float distance,float hour,double clock)
        {
            Deck deck=Find(code,sign);
            int side=deck.Pair?-sign:sign;
            Body.localRotation=Quaternion.Euler(0,-deck.Yaw,0);
            Body.localPosition=new Vector3(side*deck.Mid,0,distance)-Body.localRotation*deck.Origin;
            LightPassengers(deck);
            for(int i=0;i<beltSteps.Count;i++)
            {
                float s=Mathf.Repeat(i*.32f+(float)(clock*.48%Run),Run);
                beltSteps[i].localPosition=new(1.8f,s*Rise/Run,s);
            }
            foreach(var face in clocks)
            {
                face.hour.localRotation=Quaternion.Euler(0,0,-hour*30);
                face.minute.localRotation=Quaternion.Euler(0,0,-hour*360);
            }
        }

        // Black arrow panels and coloured open circles follow the early system
        // pictured in photograph 12 in the Chiyoda construction history.
        void Sign(Transform parent,Vector3 origin,float yaw,string routes,string arrows,
                  string extra=null,string translation=null,float ceiling=Ceiling,string reverse=null,
                  string backRoutes=null,string backArrows=null)
        {
            var mount=Root("乗換",parent,origin);
            mount.localRotation=Quaternion.Euler(0,yaw,0);
            var box=new ShowaMesh(finish);
            // One suspension and camera footprint, even when the faces list
            // different numbers of lines. The wider panel sets the casing.
            float Pitch(int count)=>count>=3?1.42f:1.61f;
            float width=routes.Length==0?3.1f:Pitch(routes.Length)*routes.Length;
            if(routes.Length==1 && reverse!=null)width=2.06f;
            if(backRoutes!=null)width=Mathf.Max(width,Pitch(backRoutes.Length)*backRoutes.Length);
            const float y=2.48f;
            var centre=Body.InverseTransformPoint(mount.TransformPoint(Vector3.up*y));
            var axis=Body.InverseTransformDirection(mount.right);
            var half=Mathf.Abs(axis.x)>.5f?new Vector3(width*.5f+.035f,0,.12f):
                                         new Vector3(.12f,0,width*.5f+.035f);
            signs.Add((centre,half));
            for(int s=-1;s<=1;s+=2)
                box.Box(s*width*.38f,(ceiling+y)/2,0,.043f,ceiling-y,.042f,Nickel,Steel);
            box.Box(0,y,0,width+.07f,.56f,.135f,0x504f48,Enamel);
            void Panel(Transform face,string codes,string directions)
            {
                int count=codes.Length;
                float pitch=Pitch(count);
                box.Box(0,y,-.068f,width,.507f,.028f,0xfff9e6,Backlit);
                for(int i=0;i<count;i++)
                {
                    var line=network.Line(codes[i].ToString());
                    float x=(i-(count-1)*.5f)*pitch;
                    box.Box(x-pitch*.5f+.163f,y,-.083f,.326f,.503f,.012f,Black);
                    Label(face,directions[i].ToString(),x-pitch*.5f+.163f,y+.005f,-.099f,.284f,White);
                    float dot=x-pitch*.5f+.497f;
                    box.Tube(dot,y,-.087f,.013f,.134f,line.Colour,Enamel,32);
                    box.Tube(dot,y,-.095f,.009f,.082f,White,Backlit,28);
                    Label(face,extra??line.Name,x+.303f,y+.076f,-.095f,
                          extra==null?(line.Name.Length==4?.183f:.206f):Mathf.Min(.17f,.92f/extra.Length),Black);
                    Label(face,translation??line.Roman,x+.303f,y-.129f,-.095f,translation==null?.121f:Mathf.Min(.121f,1.51f/translation.Length),Charcoal);
                }
                if(count==0)
                {
                    box.Box(0,y,-.091f,width,.498f,.018f,0xffcc4c,Backlit);
                    Label(face,directions+"   "+extra+"    "+translation,0,y,-.111f,.202f,Black);
                }
                box.Bake("行先",face);
            }
            Panel(mount,routes,arrows);
            if(backRoutes!=null)
            {
                // The second print is in the approaching passenger's frame.
                // Rotate its labels and relief together onto the other side.
                var back=Root("案内",mount);
                back.localRotation=Quaternion.Euler(0,180,0);
                Panel(back,backRoutes,backArrows);
            }
            else if(reverse!=null)
            {
                var back=Root("案内",mount,new(0,0,.072f));
                back.localRotation=Quaternion.Euler(0,180,0);
                box.Box(0,y,0,width-.028f,.498f,.024f,reverse.Contains("Transfer")?0xffd363:0xecead9,Backlit);
                Label(back,reverse,0,y,-.024f,.183f,Black);
                box.Bake("案内",back);
            }
        }

        void Clock(Transform parent,Vector3 p,float yaw,float ceiling)
        {
            var mount=Root("時計",parent,p);
            mount.localRotation=Quaternion.Euler(0,yaw,0);
            var clock=new ShowaMesh(finish);
            clock.Box(0,(ceiling-p.y)*.5f,0,.054f,ceiling-p.y,.046f,Nickel,Steel);
            clock.Box(0,ceiling-p.y-.032f,0,.224f,.064f,.172f,0x54544d,Steel);
            clock.Box(0,.368f,0,.143f,.058f,.104f,Nickel,Bright);
            clock.Panel(0,0,0,.692f,.7f,.29f,.056f,0x302e2a,Enamel);
            // Passengers approach from both ends. Keep both dial faces in the
            // housing mesh and rotate the rear hands in their own frame.
            for(int side=-1;side<=1;side+=2)
            {
                clock.Panel(0,0,side*.151f,.655f,.66f,.02f,.035f,Aluminium,Bright);
                clock.Panel(0,0,side*.169f,.616f,.618f,.02f,.022f,0xfff1c9,Backlit);
                for(int k=0;k<60;k++)
                {
                    float a=k*Mathf.PI/30;
                    clock.Box(.269f*Mathf.Sin(a),.269f*Mathf.Cos(a),side*.185f,
                        k%5==0?.023f:.006f,k%5==0?.061f:.021f,.008f,Black,roll:-k*6);
                }
                clock.Tube(0,0,side*.202f,.06f,.023f,Black);
            }
            clock.Bake("文字盤",mount);
            void Hands(Transform face)
            {
                clock.Box(0,.079f,0,.029f,.191f,.007f,Black);
                Transform hour=clock.Bake("時",face,new(0,0,-.199f));
                clock.Box(0,.109f,0,.017f,.267f,.006f,Black);
                clocks.Add((hour,clock.Bake("分",face,new(0,0,-.21f))));
            }
            Hands(mount);
            var rear=Root("裏面",mount);
            rear.localRotation=Quaternion.Euler(0,180,0);
            Hands(rear);
        }

        void LampPair(OtemachiLighting lighting,float x,float y,float z,float length,bool east=false,float floor=0)
        {
            lighting.Add(x,z,length,east,y-.089f-floor);
            float a=east?90:0;
            g.Box(x,y,z,.334f,.112f,length+.09f,0x999991,Steel,yaw:a);
            g.Box(x,y-.056f,z,.297f,.022f,length,White,Enamel,yaw:a);
            for(int s=-1;s<=1;s+=2)
            {
                var cap=new Vector3(x,y-.083f,z)+(east?Vector3.right:Vector3.forward)*(s*(length*.5f-.015f));
                g.Box(cap.x,cap.y,cap.z,.276f,.088f,.063f,0xc0bbaa,Enamel,yaw:a);
                var mid=new Vector3(x,y-.089f,z)+(east?Vector3.forward:Vector3.right)*(.076f*s);
                var span=(east?Vector3.right:Vector3.forward)*(length*.5f-.041f);
                g.Rod(mid-span,mid+span,.032f,0xf5ffe9,Lamp,8);
            }
        }

        void Advert(Vector3 p,float yaw,int picture,float w=1.22f,float h=1.66f)
        {
            Vector3 v=Quaternion.Euler(0,yaw,0)*Vector3.back;
            void Layer(float d,float inset,int col,int type)
            {
                Vector3 a=p+v*d;
                g.Box(a.x,a.y,a.z,w-inset,h-inset,.033f,col,type,yaw:yaw);
            }
            Layer(.017f,0,0x484941,Steel);
            Layer(.04f,.026f,Nickel,Bright);
            Layer(.059f,.078f,0xfffee8,Poster+(picture&3));
        }

        void Bench(float x,float z,int sign)
        {
            for(int j=-3;j<=3;j++)
            {
                g.Box(x+j*.076f,.443f,z,.068f,.055f,3.02f,0x995532+(j+3)*0x050301,Timber);
                g.Box(x-sign*(.247f+.011f*j),.746f+j*.072f,z,.041f,.065f,3.02f,0xa86337,Timber,roll:sign*8);
            }
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(x,.218f,z+s*1.179f,.432f,.416f,.092f,0x3b3a35,Steel);
                g.Box(x-sign*.281f,.612f,z+s*1.179f,.055f,.716f,.065f,0x3b3a35,Steel,roll:sign*8);
                g.Box(x,.635f,z+s*1.466f,.53f,.059f,.062f,0x613923,Timber);
                g.Box(x+sign*.175f,.483f,z+s*1.466f,.043f,.283f,.045f,0x454541,Steel);
            }
        }

        // A destination belongs to the track, regardless of which way the
        // passenger faces. The sign frame, lip and clips share one housing.
        void TrackLightbox(Transform platform,Vector3 centre,float ceiling,TokyoLine line,int direction)
        {
            var mount=Root("番線",platform,centre);
            int track=InterchangeTrack.Number(line,line.Index("大手町"),direction);
            string heading=line.Direction(0,direction)+"方面";
            string roman=line.Stops[direction>0?line.Count-1:0].Roman;
            var position=Body.InverseTransformPoint(mount.position);
            var half=Mathf.Abs(Body.InverseTransformDirection(mount.right).x)>.5f?
                new Vector3(1.025f,0,.12f):new Vector3(.12f,0,1.025f);
            signs.Add((position,half));
            var box=new ShowaMesh(finish);
            float hang=ceiling-centre.y;
            for(int end=-1;end<=1;end+=2)
            {
                float x=end*.746f;
                box.Box(x,hang*.5f,0,.033f,hang,.042f,Nickel,Steel);
                box.Box(x,hang-.015f,0,.146f,.03f,.12f,Charcoal,Steel);
                box.Box(x,.296f,0,.111f,.038f,.102f,Aluminium,Bright);
            }
            box.Box(0,0,0,2.05f,.568f,.152f,0x494842,Steel);
            box.Box(0,0,0,2.024f,.548f,.166f,Nickel,Bright);
            box.Box(0,0,0,2.002f,.529f,.17f,Charcoal,Enamel);
            box.Bake("灯箱",mount);
            for(int side=0;side<2;side++)
            {
                var face=Root("行先",mount);
                face.localRotation=Quaternion.Euler(0,180*side,0);
                box.Box(0,0,-.085f,1.987f,.506f,.014f,0xfff9e6,Backlit);
                box.Box(-.789f,0,-.093f,.409f,.506f,.011f,0x191c1a,Enamel);
                Label(face,track.ToString(),-.789f,.008f,-.108f,.354f,White);
                box.Tube(-.369f,0,-.093f,.013f,.144f,line.Colour,Enamel,40);
                box.Tube(-.369f,0,-.101f,.009f,.089f,White,Backlit,36);
                Label(face,heading,.384f,.084f,-.102f,Mathf.Min(.178f,1.126f/heading.Length),Black);
                Label(face,roman,.384f,-.116f,-.102f,Mathf.Min(.131f,1.72f/roman.Length),Charcoal);
                for(int end=-1;end<=1;end+=2)
                {
                    box.Box(end*.879f,-.272f,-.078f,.087f,.026f,.039f,Aluminium,Bright);
                    box.Tube(end*.879f,-.272f,-.097f,.007f,.008f,Charcoal,Steel,8);
                }
                box.Bake("番線",face);
            }
        }

        // A recessed wall board faces its track. Each side reads in travel order.
        void StationBoard(Transform parent,TokyoLine line,float x,float z,int hand)
        {
            var board=Root("大手町",parent,new(x,1.723f,z));
            board.localRotation=Quaternion.Euler(0,90*hand,0);
            var mesh=new ShowaMesh(finish);
            mesh.Box(0,0,0,3.32f,1.009f,.108f,0x484742,Steel);
            mesh.Box(0,0,-.062f,3.266f,.955f,.033f,Aluminium,Bright);
            mesh.Box(0,0,-.081f,3.202f,.892f,.017f,0xfff9e1,Backlit);
            mesh.Box(0,-.248f,-.098f,3.202f,.069f,.018f,line.Colour,Enamel);
            Label(board,"大 手 町",0,.202f,-.113f,.348f,Black);
            Label(board,"おおてまち     Ōtemachi",0,-.078f,-.113f,.147f,Black);
            int index=line.Index("大手町");
            for(int s=-1;s<=1;s+=2)
            {
                string next=line.Stops[index-hand*s].Name;
                Label(board,s<0?"← "+next:next+" →",s*1.069f,-.353f,-.117f,.122f,Black);
            }
            // The wall marker stays visible across an empty track even when
            // the nearest suspended board is behind the passenger.
            int number=InterchangeTrack.Number(line,index,-hand);
            mesh.Box(-2.115f,0,0,.677f,.738f,.084f,0x474945,Steel);
            mesh.Box(-2.115f,0,-.046f,.645f,.704f,.02f,Nickel,Bright);
            mesh.Box(-2.115f,0,-.059f,.603f,.666f,.014f,Charcoal,Enamel);
            mesh.Box(-2.115f,-.295f,-.069f,.603f,.076f,.012f,line.Colour,Enamel);
            Label(board,number.ToString(),-2.115f,.04f,-.083f,.456f,White);
            mesh.Bake("駅名標",board);
        }

        // The running tunnel moves on a different grid and only covers the
        // active track. Close both ends of each platform around the openings.
        // All dimensions here are from track centre, positive toward the
        // platform. Opposing side platforms share the central dividing wall.
        void Portal(Deck deck,int side,int end)
        {
            float x=side*deck.Mid,lip=deck.Half,top=deck.Height;
            float z=end*(lip+11.95f);
            const float depth=24.1f;
            float free=deck.Pair?1.96f:2.16f;
            float height=Mathf.Min(3.22f,top-.08f);
            g.Box(x,3.565f,z,free*2+.05f,.25f,depth,0x322f2c,Cement);
            g.Box(x,-1.224f,z,free*2+.04f,.214f,depth,0x34302b,Cement);
            g.Box(x-side*1.77f,1.082f,z,.30f,4.81f,depth,0x474139,Cement);
            if(!deck.Pair || side==1)
                g.Box(x+side*free,1.082f,z,.32f,4.81f,depth,0x352f2e,Cement);
            float lintel=top-height+.2f;
            g.Box(x+side*.2f,height+lintel*.5f,end*lip,free+1.92f,lintel,.51f,0x71665b,Cement);
            for(int s=-1;s<=1;s+=2)
            {
                float wall=x+s*side*(s<0?1.63f:free-.14f);
                g.Box(wall,height*.5f-.47f,end*lip,.138f,height+1.24f,.43f,0x534c41,Steel);
                for(int k=0;k<3;k++)
                    g.Tube(wall-s*side*.061f,.08f+k*.112f,z,depth,.035f,0x353430,Steel,8);
                for(int k=0;k<5;k++)
                    g.Box(wall,1.11f,end*(lip+1.6f+4.8f*k),.137f,4.31f,.117f,0x37322d,Steel);
                float rail=x+s*(deck.Pair?.715f:.534f);
                g.Box(rail,-.927f,z,.08f,.116f,depth,0x5e5247,Steel);
            }
            g.Box(x-side*1.56f,2.37f,end*(lip+2),.036f,.073f,1.23f,0xf3cf81,Lamp);
        }

        void Platform(Deck d)
        {
            var line=network.Line(d.Code);
            var parent=Root(line.Name,Body,d.Origin);
            parent.localRotation=Quaternion.Euler(0,d.Yaw,0);
            float w=d.Width/2,h=d.Height,l=d.Half;
            var shade=new OtemachiShadows(-w-1,-l-1,d.Width+2,l*2+2,12);
            var lighting=new OtemachiLighting(-w-5,-l-1,d.Width+10,l*2+2,3);
            shade.Contact(0,l,d.Width,.22f);
            shade.Contact(0,-l,d.Width,.22f);
            int trim=d.Code switch {"C"=>0x628a78,"I"=>0x6e8893,"M"=>0x805137,_=>0x47838b};
            int wall=d.Code switch {"C"=>0xcadbce,"I"=>0xbac6bf,"M"=>0xcea889,_=>0xc7d5d5};
            int sign=d.Direction;
            g.Box(0,-.62f,0,d.Width,1.16f,l*2,0x79716a,Cement);
            g.Box(0,-.032f,0,d.Width,.064f,l*2,d.Pair?0xbda997:0xbab7aa,Terrazzo);
            // Leave genuine openings in the slab above each flight.
            float last=-l;
            float core=d.Stairs[0].Width*.5f;
            foreach(var f in d.Stairs)
            {
                float z=d.Local(f.Bottom).z,end=d.Local(f.Top).z;
                float start=Mathf.Min(z,end);
                g.Box(0,h+.1f,(start+last)/2,core*2,.2f,start-last,Pearl,d.Pair?Plaster:Soffit);
                last=start+Run;
                int up=end>z?1:-1;
                string routes=d.Code switch {"M"=>"TCI","C"=>"TMI","T"=>"MCI",_=>"CTM"};
                shade.Contact(0,(z+end)*.5f,core,Run*.5f);
                if(d.Pair && up<0)
                    Sign(parent,new(0,0,z+.88f),180,"","↑","反対側","Opposite side",h,"丸ノ内線    Marunouchi");
                else Sign(parent,new(0,0,z-up*.88f),up>0?0:180,routes,"↑↑↑",ceiling:h,reverse:line.Name+"     "+line.Roman);
            }
            g.Box(0,h+.1f,(l+last)/2,core*2,.2f,l-last,Pearl,d.Pair?Plaster:Soffit);

            for(int s=-1;s<=1;s+=2)
            {
                bool behind=d.Pair && sign!=s;
                shade.Contact(s*w,0,.033f,l,behind?.86f:.47f);
                float outer=behind?w:d.Pair?w+3.58f:w+3.78f;
                g.Box(s*(core+outer)*.5f,h+.104f,0,outer-core,.208f,l*2,Pearl,d.Pair?Plaster:Soffit);
                if(!behind)
                {
                    g.PlatformEdge(s,w,l);
                    // The active track is supplied by TokyoScenery.
                    float track=s*d.Mid;
                    // Leave no opening to the sky between the two track beds.
                    float bed=d.Pair?3.59f:3.78f;
                    g.Box(s*(w+.5f*bed),-1.232f,0,bed,.21f,l*2,0x514e49,Cement);
                    for(float z=-l+.3f;z<l;z+=.6f)g.Box(track,-1.082f,z,2.32f,.146f,.212f,0x514134,Timber);
                    for(int k=-1;k<=1;k+=2)
                    {
                        float rail=track+k*(d.Pair?.715f:.534f);
                        g.Box(rail,-.938f,0,.059f,.124f,l*2,0x73503a,Steel);
                        g.Box(rail,-.882f,0,.084f,.043f,l*2,Nickel,Bright);
                    }
                    for(int k=0;k<5;k++)g.Tube(s*(outer-.134f),-.64f+k*.118f,0,l*2,.049f,0x43382f,Steel,8);
                }
                if(!d.Pair||behind)
                {
                    // The 1966 photograph across the Tōzai tracks shows small
                    // glazed rectangles in running bond, not the upright hall tiles.
                    g.Box(s*(outer+.08f),(h-1.3f)*.5f,0,.16f,h+1.3f,l*2,wall,
                        d.Code=="T"?RunningBond:Porcelain);
                    g.Box(s*(outer-.021f),.144f,0,.047f,.288f,l*2,0x634d3d,Steel);
                    g.Box(s*(outer-.026f),2.748f,0,.056f,.17f,l*2,trim,Enamel);
                    g.Box(s*(outer-.035f),2.866f,0,.039f,.032f,l*2,Nickel,Bright);
                    for(int i=-(int)((l-4)/14);i<=(l-4)/14;i++)
                    {
                        float z=i*14;
                        StationBoard(parent,line,s*(outer-.076f),z,s);
                        for(int k=-1;k<=1;k+=2)
                            Advert(new(s*outer,1.55f,z+3.6f*k),s*90,i+2*s+k,1.97f,1.37f);
                    }
                }
                float lampX=s*(w-(d.Pair?.94f:1.31f));
                float fixture=d.Pair?3.82f:h-.09f;
                g.Box(lampX,fixture+.04f,0,.369f,.129f,l*2,Nickel,Steel);
                if(d.Pair)
                {
                    g.Box(lampX,4.42f,0,.56f,.76f,l*2,0xddd3bf,Plaster);
                    // The light channel hangs under a deep beam, below the slab.
                    g.Box(lampX,3.983f,0,.25f,.13f,l*2,0x66665d,Steel);
                }
                if(!behind)
                {
                    // Electrical conduits in the narrow bay between the lamp
                    // and ventilation grilles. Keep clear of the sign brackets.
                    for(int k=0;k<2;k++)
                        g.Tube(s*(w-.25f+.116f*k),h-.078f,0,2*l,k==0?.036f:.027f,
                            k==0?0x918878:0xb5ac99,Steel,10);
                }
                for(float z=-l+1.35f;z<l;z+=2.7f)
                {
                    LampPair(lighting,lampX,fixture-.06f,z,2.51f);
                    if(!behind)
                    {
                        float centre=s*(w+.343f);
                        g.Box(s*(w-.192f),h-.064f,z,.306f,.129f,.036f,0x716d64,Steel);
                        g.Box(centre,h-.045f,z,.495f,.1f,.664f,0x878476,Steel);
                        g.Box(centre,h-.16f,z,.44f,.14f,.612f,0x413f39,Steel);
                        g.Box(centre,h-.237f,z,.477f,.022f,.649f,0xaca696,Steel);
                        g.Box(centre,h-.25f,z,.412f,.009f,.588f,0x292d2c,Steel);
                        for(int k=-3;k<=3;k++)g.Box(centre,h-.26f,z+k*.076f,.418f,.024f,.023f,Aluminium,Steel,pitch:25);
                    }
                }
                g.Box(0,h*.5f,s*(l-.02f),d.Width,h,.22f,wall,Porcelain);
                if(!behind)
                    for(int end=-1;end<=1;end+=2)Portal(d,s,end);
                g.Box(0,1.1f,s*(l-.155f),1.34f,2.2f,.16f,0x535c58,Steel);
                g.Box(0,1.63f,s*(l-.245f),.729f,.298f,.045f,White,Backlit);
                Label(parent,"関係者以外",0,1.63f,s*(l-.28f),.126f,Black,s<0?180:0);
            }
            int ordinal=0;
            foreach(float z in d.Posts)
            {
                float x=d.PostX,r=d.Pair?.354f:.336f;
                shade.Column(x,z,r+.012f);
                g.Rod(new(x,0,z),new(x,h,z),r,d.Pair?Mocha:wall,d.Pair?Porcelain:Enamel,32);
                g.Rod(new(x,0,z),new(x,.176f,z),r+.012f,0x65584f,Steel,32);
                g.Rod(new(x,.168f,z),new(x,.192f,z),r+.014f,Nickel,Bright,32,r+.005f);
                float cap=d.Pair?3.982f:h;
                g.Rod(new(x,cap-.074f,z),new(x,cap-.022f,z),r+.006f,0x847e72,Steel,32,r+.046f);
                g.Rod(new(x,cap-.022f,z),new(x,cap,z),r+.054f,0x5e5a51,Steel,32);
                for(int k=0;k<2;k++)
                    g.Rod(new(x,2.211f+k*.151f,z),new(x,2.294f+k*.151f,z),r+.006f,trim,Enamel,32);
                if(d.Pair)g.Box(x,4.39f,z,1.08f,.817f,1.09f,0xe4d7bb,Plaster);
                if(ordinal++%2==0)
                {
                    int face=d.Pair?-sign:1;
                    g.Box(x+face*r,1.525f,z,.063f,1.236f,.289f,0xf0eace,Backlit);
                    Label(parent,"大\n手\n町",x+face*(r+.041f),1.563f,z,.216f,Black,-90*face);
                    g.Box(x+face*(r+.034f),1.048f,z,.021f,.052f,.28f,line.Colour,Enamel);
                }
            }
            foreach(float z in d.Benches)
            {
                Bench(d.BenchX,z,sign);
                shade.Contact(d.BenchX,z,.27f,1.49f,.75f);
            }
            Clock(parent,new(d.Pair?-sign*.66f:1.55f,2.56f,8.21f),0,h);
            Clock(parent,new(d.Pair?-sign*.66f:-1.55f,2.56f,-14.72f),180,h);
            for(int s=-1;s<=1;s+=2)
            {
                if(d.Pair && s!=sign)continue;
                int direction=d.Pair?sign:-s;
                foreach(float z in OtemachiBoard.Destinations(d.Code))
                    TrackLightbox(parent,new(s*(w-1.16f),2.48f,z),h,line,direction);
            }
            if(d.Pair)
            {
                Sign(parent,new(-sign*.88f,0,13.3f),0,"TCI","↑↑↑",ceiling:h);
                Sign(parent,new(-sign*.88f,0,-23.7f),0,"TCI","↑↑↑",ceiling:h,reverse:"反対側    Opposite platform     ↑");
            }
            var mesh=g.Bake("ホーム",parent);
            floorMaps.Add(shade.Apply(mesh));
            var field=lighting.Apply(mesh,d);
            floorMaps.Add(field);
            passengerLights.Add(d,(mesh,field,lighting.Bounds));
        }
    }
}
