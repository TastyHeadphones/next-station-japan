using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    sealed partial class CentralHall
    {
        // All eight displays share the concourse's opaque and glazed batches.
        // In a shop's coordinates +x reads left to right, +z goes into the
        // shop. Rotating both axes keeps print, door furniture and diagonals
        // the right way around on the opposite side of the passage.
        sealed class ArcadeShop
        {
            readonly CentralHall hall;
            readonly ShowaMesh mesh;
            readonly float centre,side,yaw;
            readonly int frame,trim;
            const int Walnut=0x643b29,Paper=0xffedcd,InkBlue=0x193453,
                Sage=0x3b705a,Ruby=0xa32e28,Ochre=0xd49a43;

            Vector3 At(float x,float y,float z)=>new(centre+x*side,y,(6+z)*side);

            void Box(float x,float y,float z,float w,float h,float d,int colour,int finish,
                float pitch=0,float roll=0)
            {
                var p=At(x,y,z);
                mesh.Box(p.x,p.y,p.z,w,h,d,colour,finish,pitch,yaw,roll);
            }

            // Flat inlaid details and printed packaging only need a front.
            void Print(float x,float y,float z,float w,float h,int col,int finish=Ivory)
            {
                float l=x-w/2,r=x+w/2,b=y-h/2,t=y+h/2;
                mesh.Face(At(l,b,z),At(l,t,z),At(r,t,z),At(r,b,z),col,finish);
            }

            void Pane(float x,float low,float high,float w,float z=.064f)
            {
                float l=x-w/2,r=x+w/2;
                hall.panes.Face(At(l,low,z),At(l,high,z),At(r,high,z),At(r,low,z),0xafd8d0);
            }

            void Bar(float x,float y,float z,float dx,float dy,float dz,float radius,int col,int finish=Steel)
                =>mesh.Rod(At(x,y,z),At(x+dx,y+dy,z+dz),radius,col,finish,8);

            // Front-facing discs, including thin annular graduations. Keeping
            // their geometry flat avoids piling hidden lens caps in the batch.
            void Disc(float x,float y,float z,float radius,int col,int finish=Enamel,int n=16,float inner=0)
            {
                Vector3 Edge(int i,float r)
                {
                    float a=2*Mathf.PI*i/n;
                    return At(x+r*Mathf.Sin(a),y+r*Mathf.Cos(a),z);
                }
                for(int i=0;i<n;i++)
                    mesh.Face(Edge(i,inner),Edge(i,radius),Edge(i+1,radius),Edge(i+1,inner),col,finish);
            }

            // Profile runs from the foot towards the rim. A final zero radius
            // turns the surface inward over a lid, a drink or the top of a jar.
            void Turn(float x,float y,float z,int col,int finish,int n,params (float h,float r)[] profile)
            {
                Vector3 Point(int j,int i)
                {
                    float a=2*Mathf.PI*j/n;
                    var p=profile[i];
                    return At(x+p.r*Mathf.Sin(a),y+p.h,z+p.r*Mathf.Cos(a));
                }
                for(int i=1;i<profile.Length;i++)
                for(int j=0;j<n;j++)
                    mesh.Face(Point(j,i-1),Point(j+1,i-1),Point(j+1,i),Point(j,i),col,finish);
            }

            void Spot(float x,float w,int tint,float height=2.28f)
            {
                Box(x,height+.038f,.326f,w,.074f,.24f,frame,Steel);
                Box(x,height,.256f,w-.062f,.032f,.105f,tint,Lamp);
                hall.field.Add(centre+x*side,side*5.96f,w,true,height);
            }

            void Counter(float x,float w,float h,int tile=Timber)
            {
                Box(x,h/2,.345f,w,h,.597f,frame,tile);
                Box(x,h-.084f,.039f,w,.024f,.024f,trim,Bright);
                Box(x,h,.336f,w+.014f,.052f,.653f,trim,Enamel);
                Box(x,.113f,.043f,w,.194f,.046f,Black,Steel);
            }

            void Shelf(float x,float w,float y,int col,float z=.347f)
            {
                Box(x,y-.022f,z,w,.044f,.535f,col,Timber);
                Box(x,y-.013f,z-.269f,w,.022f,.015f,trim,Bright);
            }

            void GlassDoor(float x,float w,bool twin=false)
            {
                int count=twin?2:1;
                float width=w/count;
                for(int i=0;i<count;i++)
                {
                    float a=x+(i-(count-1)*.5f)*width;
                    Box(a,1.187f,.24f,width,2.362f,.12f,frame,Timber);
                    Box(a,1.428f,.158f,width-.135f,1.617f,.044f,0x283734,GlassBlack);
                    Box(a,.304f,.137f,width-.138f,.453f,.036f,trim,Timber);
                    for(int j=-1;j<=1;j+=2)
                        Box(a+j*(width/2-.028f),1.181f,.109f,.054f,2.33f,.136f,trim,Steel);
                    Box(a,.589f,.105f,width,.054f,.145f,trim,Steel);
                    Box(a,.093f,.095f,width,.112f,.044f,Nickel,Steel);
                    float handle=a+(i==0?1:-1)*(width/2-.151f);
                    Bar(handle,.881f,.039f,0,.505f,0,.019f,Brass,Bright);
                    for(int j=0;j<2;j++)Box(handle,.912f+j*.441f,.088f,.03f,.031f,.108f,Brass,Bright);
                    Pane(a,.611f,2.25f,width-.107f,.119f);
                }
            }

            void Cornice(string name,int bg,int fg,float width,float x=0,float size=.278f)
            {
                Box(0,2.596f,-.065f,7.618f,.593f,.226f,frame,Timber);
                Box(x,2.6f,-.208f,width,.49f,.081f,bg,Backlit);
                for(int j=-1;j<=1;j+=2)
                    Box(0,2.6f+j*.272f,-.19f,7.59f,.033f,.095f,trim,Bright);
                var p=At(x,2.61f,-.262f);
                Label(hall.room,name,p.x,p.y,p.z,size,fg,yaw,width-.09f);
            }

            public ArcadeShop(CentralHall owner,float x,int k,int id)
            {
                hall=owner;mesh=owner.g;centre=x;side=k;yaw=k>0?0:180;
                (frame,trim)=id switch
                {
                    0=>(Walnut,Brass),1=>(Sage,0xe7c775),2=>(0x1d2939,Nickel),3=>(0x334935,Ochre),
                    4=>(0x76312c,0xe0c290),5=>(0x74a4a0,Aluminium),6=>(0x6b4931,0xb9a37c),_=>(0x233b43,Brass)
                };
                // The walking footprint ends at z=0. Only fixtures over the
                // passenger's head project into the passage. No new colliders.
                Box(0,1.337f,.659f,7.735f,2.635f,.104f,frame,Timber);
                for(int j=-1;j<=1;j+=2)
                {
                    Box(j*3.824f,1.445f,.335f,.125f,2.85f,.654f,frame,Timber);
                    Box(j*3.824f,1.51f,.013f,.044f,2.705f,.02f,trim,Bright);
                }
                Box(0,2.341f,.259f,7.567f,.137f,.682f,frame,Timber);
                owner.shade.Contact(x,k*5.997f,3.79f,.058f);
                switch(id)
                {
                    case 0:Coffee();break;
                    case 1:News();break;
                    case 2:Camera();break;
                    case 3:Flowers();break;
                    case 4:Sweets();break;
                    case 5:Barber();break;
                    case 6:Pottery();break;
                    case 7:Timepieces();break;
                }
            }

            void Coffee()
            {
                Cornice("純 喫 茶      •      COFFEE",0x47231a,Paper,4.37f,-.89f);
                GlassDoor(2.845f,1.79f,true);
                Counter(-.884f,5.636f,.813f);
                Pane(-.884f,.838f,2.31f,5.636f);
                for(int i=0;i<22;i++)Box(-3.603f+i*.257f,.461f,.04f,.026f,.538f,.036f,0x965d3e,Timber);
                for(int i=0;i<3;i++)
                {
                    float x=-2.735f+i*1.84f;
                    Box(x,1.576f,.574f,1.745f,1.504f,.045f,0x40251e,Brick);
                    Box(x+.928f,1.51f,.061f,.061f,1.56f,.106f,Brass,Bright);
                    // Tulip shades, dark flex and a lit opal diffuser.
                    Bar(x,1.909f,.269f,0,.424f,0,.013f,Black);
                    Turn(x,1.774f,.269f,0xb04b2d,Enamel,16,(0,.218f),(.04f,.208f),(.182f,.071f),(.232f,.056f));
                    Turn(x,1.756f,.269f,0xffbb65,Backlit,16,(0,.116f),(.017f,.209f));
                    hall.field.Add(centre+x*side,side*6.08f,.394f,true,1.78f);
                    Shelf(x,1.695f,1.328f,Walnut,.361f);
                    for(int j=0;j<3;j++)
                    {
                        float a=x+(j-1)*.428f;
                        int band=j==1?Ruby:0x456f67;
                        Turn(a,1.328f,.415f,0xc19b6c,Porcelain,10,(0,.113f),(.226f,.113f),(.249f,.088f),(.249f,0));
                        Print(a,1.447f,.297f,.129f,.081f,band);
                        Print(a,1.447f,.291f,.084f,.015f,Paper);
                        Turn(a,.839f,.28f,Cream,Porcelain,12,(0,.144f),(.018f,.148f),(.028f,.078f),
                            (.045f,.061f),(.17f,.101f),(.175f,.093f));
                        Turn(a,1.009f,.28f,0x3c1e13,Enamel,12,(0,.091f),(0,0));
                        Disc(a+.098f,.942f,.258f,.047f,Cream,Porcelain,10,.032f);
                        Print(a,.907f,.194f,.117f,.013f,band);
                    }
                }
            }

            void News()
            {
                Cornice("新 聞    ・    雑 誌       NEWS",0xf0d380,0x253a2b,7.528f);
                Counter(0,7.51f,.732f,Enamel);
                Spot(0,5.6f,0xffe6ac);
                for(int sidePanel=-1;sidePanel<=1;sidePanel+=2)
                {
                    float u=sidePanel*2.332f;
                    Box(u,1.496f,.586f,2.78f,1.562f,.041f,Walnut,Timber);
                    for(int i=0;i<3;i++)
                    {
                        float y=.771f+i*.434f;
                        Shelf(u,2.746f,y,Walnut);
                        for(int j=0;j<8;j++)
                        {
                            float x=u+(j-3.5f)*.333f;
                            int title=(j*3+i+sidePanel+1)%7;
                            int c=title switch {0=>0xb03f2f,1=>0x678e99,2=>0x4f6247,3=>0xbd733b,
                                4=>0x3c3f50,5=>0x923648,_=>0xada45c};
                            float h=.305f+((i+j)%4)*.027f;
                            Box(x,y+h/2,.289f,.292f,h,.202f,c,Ivory);
                            Print(x,y+h-.058f,.186f,.252f,.071f,title==3?Black:Paper);
                            if(title is 1 or 4 or 6)
                                Print(x,y+.101f,.184f,.261f,.156f,Cream,Poster+title%4);
                            else
                            {
                                Print(x-.039f,y+.108f,.183f,.132f,.163f,0xdba76a);
                                Print(x+.078f,y+.125f,.181f,.046f,.125f,Paper);
                                Print(x+.053f,y+.061f,.178f,.164f,.028f,Black);
                            }
                        }
                        Box(u,y+.041f,.137f,2.756f,.023f,.034f,Brass,Bright);
                    }
                    Box(u-sidePanel*1.407f,1.511f,.29f,.075f,1.545f,.568f,trim,Enamel);
                }
                // Newspaper bundles and a mechanical till at the open hatch.
                for(int j=-1;j<=1;j++)
                {
                    float x=-.293f+j*.409f;
                    float h=.77f+.029f*(1-j);
                    Box(x,h,.273f,.375f,.065f+.055f*(1-j),.41f,0xbdb79e,Ivory);
                    Box(x,1.015f,.364f,.369f,.446f,.117f,0xebe5d2,Ivory);
                    Print(x,1.18f,.304f,.34f,.071f,Black);
                    for(int i=-3;i<=3;i++)Print(x+i*.043f,1.011f,.301f,.02f,.211f,i%2==0?0x777264:Nickel);
                    Print(x-.064f,1.018f,.298f,.126f,.112f,0x37464a);
                }
                Box(.549f,.893f,.317f,.483f,.245f,.381f,0x98aa8e,Enamel);
                Box(.549f,1.093f,.451f,.484f,.202f,.134f,0x98aa8e,Enamel);
                Print(.549f,1.118f,.382f,.35f,.082f,Black);
                for(int j=0;j<6;j++)Print(.437f+j*.045f,1.118f,.38f,.024f,.055f,j<4?Paper:Amber);
                for(int i=-2;i<=2;i++)Box(.549f+i*.074f,1.036f,.214f,.058f,.041f,.107f,Black,Grip);
                Box(0,1.823f,.559f,1.773f,.609f,.065f,Black,Steel);
                for(int i=0;i<4;i++)
                    Print((i-1.5f)*.43f,1.823f,.522f,.403f,.56f,Paper,Poster+i);
            }

            void Camera()
            {
                Cornice("カ メ ラ     ・     写 真",0x173b57,Paper,5.86f,-.827f);
                for(int i=-1;i<=1;i++)Box(2.896f,2.603f+i*.107f,-.19f,1.618f,.076f,.049f,
                    i==1?Ruby:i==0?Ochre:0x45968f,Backlit);
                GlassDoor(-3.05f,1.387f);
                Counter(.702f,6.048f,.629f,Steel);
                Pane(.702f,.658f,2.29f,6.016f);
                Spot(-.763f,2.76f,0xcfeeff);
                Spot(2.201f,2.79f,0xcfeeff);
                // Film-strip border framing a backlit enlargement.
                Box(.687f,1.452f,.479f,1.159f,1.404f,.144f,Black,Grip);
                Print(.687f,1.456f,.402f,.932f,1.347f,Cream,Poster+3);
                for(int s=-1;s<=1;s+=2)
                {
                    for(int i=0;i<13;i++)Print(.687f+s*.521f,.852f+.101f*i,.402f,.046f,.061f,Paper);
                    float u=.687f+s*1.814f;
                    Box(.687f+s*.613f,1.445f,.069f,.045f,1.647f,.106f,Nickel,Bright);
                    for(int h=0;h<2;h++)
                    {
                        float y=.79f+.698f*h;
                        Shelf(u,2.306f,y,Black);
                        for(int j=0;j<4;j++)
                        {
                            float x=u+(j-1.5f)*.549f;
                            int cap=(j+h+s+1)%3==1?Black:Aluminium;
                            float lift=(j+h)%2==1?.124f:.046f;
                            Box(x,y+lift/2,.321f,.363f,lift,.367f,0x466b75,Cloth);
                            float top=y+lift;
                            if(j==3 && h==1)
                            {
                                // A stack of boxed film and a metal cartridge.
                                for(int i=0;i<3;i++)
                                {
                                    Box(x-.061f,top+.055f+i*.109f,.302f,.185f,.103f,.158f,Ochre,Enamel);
                                    Print(x-.061f,top+.055f+i*.109f,.217f,.141f,.045f,Red);
                                }
                                Turn(x+.109f,top,.263f,Black,Steel,10,(0,.065f),(.2f,.065f),(.2f,.023f),(.22f,.023f));
                                Print(x+.11f,top+.113f,.196f,.103f,.129f,Amber);
                            }
                            else
                            {
                                Box(x,top+.102f,.377f,.314f,.19f,.13f,Black,Grip);
                                Box(x,top+.194f,.377f,.325f,.046f,.143f,cap,Bright);
                                Box(x,top+.23f,.379f,.116f,.055f,.132f,cap,Steel);
                                Print(x-.116f,top+.154f,.301f,.047f,.031f,Paper);
                                Box(x-.101f,top+.225f,.383f,.053f,.028f,.09f,Aluminium,Bright);
                                float front=(j+h)%2==0?.119f:.174f;
                                Bar(x,top+.097f,front,0,0,.324f-front,.092f,Black,Grip);
                                Disc(x,top+.097f,front-.002f,.094f,Nickel,Bright,14,.077f);
                                Disc(x,top+.097f,front-.004f,.064f,0x2c5060,GlassBlack,14);
                                Disc(x-.021f,top+.121f,front-.007f,.013f,0xa6c9d2,Backlit,7);
                            }
                            Box(x,y+.045f,.087f,.149f,.085f,.023f,Paper,Ivory);
                            Print(x,y+.044f,.073f,.098f,.018f,Black);
                        }
                    }
                }
            }

            void Flowers()
            {
                Cornice("生 花 店       •       FLOWERS",0x315641,Paper,4.23f);
                GlassDoor(-1.95f,1.472f);
                // Striped canvas valance. Each scallop has a stitched edge.
                for(int i=-11;i<=11;i++)
                {
                    int c=i%2==0?0xe9dcb4:0x698053;
                    Box(i*.323f,2.292f,-.131f,.321f,.277f,.034f,c,Cloth,pitch:-65);
                    Disc(i*.323f,2.215f,-.256f,.156f,c,Cloth,12);
                }
                Spot(1.22f,4.49f,0xffebae);
                for(int i=0;i<5;i++)
                {
                    float x=i==0?-3.231f:-.572f+(i-1)*1.221f;
                    float h=i switch {0=>.718f,1=>.539f,2=>.329f,3=>.671f,_=>.435f};
                    Counter(x,i==0?1.004f:1.223f,h);
                    for(int j=-1;j<=1;j+=2)
                    {
                        float a=x+j*.241f;
                        int petal=((i*2+j+1)%5) switch {0=>0xe68876,1=>0xffeac1,2=>0xa94046,3=>0xe4ac49,_=>0xdb7932};
                        Turn(a,h+.026f,.335f,j<0?0xb56241:Nickel,j<0?Terrazzo:Steel,10,
                            (0,.126f),(.293f,.174f),(.301f,.192f),(.342f,.192f),(.342f,.163f));
                        // A fan of cut stems, folded leaves and layered flowers.
                        for(int n=0;n<5;n++)
                        {
                            float dx=(n-2)*.096f;
                            float y=h+.861f+.041f*((i+3*n+j+3)%6)-.041f*(n-2)*(n-2);
                            float z=.264f+.123f*(n%2);
                            Bar(a,h+.243f,.33f,dx,y-h-.243f,z-.33f,.009f,0x526234,Enamel);
                            int sign=n%2==0?1:-1;
                            var baseLeaf=At(a+dx*.45f,h+.384f,.273f);
                            var tip=At(a+dx+sign*.16f,y-.17f,.255f);
                            mesh.Face(baseLeaf,At(a+dx*.61f-.071f,y-.334f,.203f),
                                tip,At(a+dx*.61f+.071f,y-.334f,.203f),n%2==0?0x81994a:0x467043,Cloth);
                            Turn(a+dx,y-.104f,z,petal,Cloth,7,(0,.025f),(.058f,.078f),(.122f,.081f),(.131f,.046f),(.097f,0));
                            Disc(a+dx,y-.006f,z-.075f,.037f,0xffd276,Porcelain,7);
                        }
                    }
                    Print(x,h-.105f,.016f,.219f,.098f,Paper);
                    Print(x,h-.11f,.012f,.14f,.015f,Black);
                }
                Pane(-3.23f,.739f,2.29f,1.002f);
                Pane(1.255f,.376f,2.29f,4.895f);
            }

            void Sweets()
            {
                Cornice("和 菓 子       甘 味",0x7a2921,Paper,3.55f);
                Counter(-.855f,5.708f,.808f);
                GlassDoor(2.877f,1.684f,true);
                Pane(-.855f,.84f,1.59f,5.677f);
                Spot(-1,4.764f,0xffcf81,1.683f);
                // Shop curtains hung on a brass rail. The repeated plum-blossom
                // motif is cut from five round petals around a gold centre.
                Bar(-3.715f,2.273f,.045f,7.43f,0,0,.02f,Brass,Bright);
                for(int i=-4;i<=4;i++)
                {
                    float x=i*.82f;
                    Box(x,2.009f,.07f,.786f,.559f,.056f,i%2==0?Ruby:0x89312c,Cloth);
                    Print(x,1.767f,.037f,.782f,.018f,0xe3b37c);
                    for(int j=0;j<5;j++)
                    {
                        float a=j*2*Mathf.PI/5;
                        Disc(x+Mathf.Sin(a)*.098f,2.021f+Mathf.Cos(a)*.098f,.033f,.064f,Paper,Cloth,8);
                    }
                    Disc(x,2.021f,.026f,.046f,Amber,Enamel,8);
                }
                Box(-.849f,1.6f,.315f,5.736f,.037f,.546f,Brass,Bright);
                for(int i=0;i<4;i++)
                {
                    float x=-2.973f+i*1.418f;
                    Box(x-.706f,1.208f,.061f,.044f,.789f,.065f,Brass,Bright);
                    Box(x,1.01f,.448f,1.38f,.342f,.285f,0xaa7040,Timber);
                    // Tied gift boxes above lacquered trays of round sweets.
                    for(int j=0;j<4;j++)
                    {
                        float a=x+(j-1.5f)*.324f;
                        int pack=(i+j)%3==1?0xc6786e:(i+j)%3==0?0xe5c888:0x779870;
                        Box(a,1.318f,.428f,.304f,.269f,.197f,pack,Cloth);
                        Print(a,1.326f,.324f,.031f,.252f,Paper);
                        Print(a,1.343f,.318f,.304f,.028f,Ruby);
                        Print(a,1.323f,.313f,.061f,.079f,Paper);
                    }
                    Box(x,.86f,.177f,1.292f,.047f,.244f,0x5e291d,Enamel);
                    for(int j=0;j<7;j++)
                    {
                        float a=x+(j-3)*.17f;
                        int c=i switch{0=>0xf4d7c0,1=>0xc07145,2=>0xa3b871,_=>Paper};
                        Turn(a,.884f,.192f,c,Porcelain,9,(0,.059f),(.033f,.076f),(.074f,.059f),(.091f,.029f),(.092f,0));
                    }
                    Print(x,.687f,.017f,.352f,.139f,Paper);
                    Print(x,.693f,.012f,.252f,.031f,Ruby);
                }
            }

            void Barber()
            {
                Cornice("バ ー バ ー       BARBER",0xe4f0e8,0x1d3c48,5.814f,.761f);
                GlassDoor(-2.704f,1.972f,true);
                Counter(.973f,5.418f,.287f,Tile);
                Pane(.961f,.311f,2.299f,5.376f);
                // Continuous diagonal stripes wind around a glass cylinder.
                float x=-1.455f;
                for(int j=0;j<2;j++)
                {
                    float y=.572f+j*1.312f;
                    Turn(x,y,.212f,Nickel,Bright,18,(0,.136f),(.039f,.167f),(.12f,.167f),(.14f,.143f),(.14f,0));
                }
                Vector3 Spiral(int i,int band)
                {
                    float a=i*2*Mathf.PI/20;
                    float y=Mathf.Clamp(.699f+band*.156f+i*.0312f,.699f,1.897f);
                    return At(x+.131f*Mathf.Sin(a),y,.212f+.131f*Mathf.Cos(a));
                }
                for(int band=-4;band<8;band++)
                for(int j=0;j<20;j++)
                    mesh.Face(Spiral(j,band),Spiral(j+1,band),Spiral(j+1,band+1),Spiral(j,band+1),
                        band%2!=0?Paper:band%4==0?Ruby:0x245ba2,Backlit);
                Bar(x,2.021f,.212f,0,.193f,0,.105f,Paper,Backlit);
                // Pair of chrome hydraulic chairs in front of lit dressing mirrors.
                for(int i=0;i<2;i++)
                {
                    float a=.121f+i*2.318f;
                    Spot(a,1.482f,0xd3fcff);
                    Box(a,1.654f,.573f,1.79f,1.194f,.066f,Aluminium,Bright);
                    Print(a,1.658f,.535f,1.578f,1.099f,0x799ca0,GlassBlack);
                    Box(a,1.114f,.476f,2.039f,.108f,.271f,Cream,Porcelain);
                    Turn(a,.316f,.273f,Nickel,Bright,16,(0,.257f),(.054f,.239f),(.075f,.096f),(.345f,.096f));
                    Box(a,.703f,.289f,.749f,.175f,.477f,0x76372d,Vinyl);
                    Box(a,.937f,.429f,.662f,.437f,.118f,0x76372d,Vinyl,pitch:8);
                    Box(a,1.229f,.481f,.324f,.137f,.117f,0x8c4034,Vinyl);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Box(a+s*.854f,1.673f,.521f,.057f,1.045f,.032f,0xc9e6e2,Backlit);
                        Box(a+s*.371f,.862f,.266f,.051f,.288f,.047f,Nickel,Bright);
                        Box(a+s*.371f,.991f,.288f,.088f,.062f,.441f,Walnut,Timber);
                        for(int j=0;j<3;j++)
                        {
                            float xx=a+s*(.514f+j*.149f),h=.143f+.036f*((j+i)%3);
                            Box(xx,1.176f+h/2,.454f,.092f,h,.095f,j==0?Green:j==1?Cream:Amber,Enamel);
                            Box(xx,1.19f+h,.454f,.048f,.039f,.044f,Nickel,Bright);
                        }
                    }
                }
            }

            void Pottery()
            {
                Cornice("や き も の      ・      工 房",0xe3c58f,0x392819,5.84f);
                GlassDoor(0,1.638f,true);
                for(int s=-1;s<=1;s+=2)
                {
                    float u=s*2.286f;
                    Counter(u,2.868f,.416f);
                    Pane(u,.447f,2.312f,2.841f);
                    Spot(u,1.737f,0xffe5b3);
                    Box(u,1.389f,.585f,2.863f,1.819f,.042f,0xc3b594,Plaster);
                    // Thin bamboo lattice with deliberately uneven shelves.
                    for(int i=-6;i<=6;i++)Box(u+i*.216f,1.356f,.561f,.026f,1.825f,.035f,Walnut,Timber);
                    for(int i=-3;i<=3;i++)Box(u,1.303f+i*.238f,.542f,2.848f,.018f,.023f,Walnut,Timber);
                    Box(u-.44f*s,1.413f,.327f,.054f,1.823f,.554f,Walnut,Timber);
                    Shelf(u+.471f*s,1.818f,1.276f,Walnut);
                    Shelf(u-.94f*s,.858f,.677f,Walnut);
                    float hero=u-.94f*s;
                    int glaze=s<0?Indigo:0x408581;
                    Turn(hero,.678f,.33f,glaze,Porcelain,20,(0,.111f),(.034f,.117f),(.204f,.192f),
                        (.503f,.245f),(.701f,.205f),(.803f,.11f),(1.028f,.084f),(1.087f,.126f),
                        (1.112f,.126f),(1.112f,.091f),(1.028f,.071f));
                    for(int i=0;i<3;i++)
                        Turn(hero,1.133f+i*.023f,.33f,Paper,Porcelain,20,(0,.247f),(.009f,.247f));
                    for(int h=0;h<2;h++)
                    for(int i=0;i<3;i++)
                    {
                        float x=u+s*(.471f+(i-1)*.54f);
                        float y=h==0?.444f:1.277f;
                        int c=(i+h)%2==0?Cream:0x914b38;
                        if((i+h+s+1)%3==0)
                        {
                            Turn(x,y,.346f,c,Porcelain,14,(0,.091f),(.022f,.097f),(.171f,.183f),
                                (.315f,.142f),(.397f,.076f),(.474f,.074f),(.485f,.09f),(.485f,.058f));
                            Turn(x,y+.139f,.346f,Indigo,Porcelain,14,(0,.17f),(.036f,.186f));
                        }
                        else
                        {
                            for(int j=0;j<=i;j++)
                                Turn(x,y+j*.085f,.34f,c,Porcelain,12,(0,.091f),(.07f,.145f),
                                    (.166f,.207f),(.17f,.191f),(.08f,.125f),(.07f,0));
                        }
                        Print(x,y+.041f,.085f,.185f,.082f,Paper);
                        Print(x,y+.039f,.08f,.091f,.014f,Walnut);
                    }
                }
            }

            void Timepieces()
            {
                Cornice("時 計 店      CLOCKS",0x162a30,0xf8e6b7,4.51f);
                GlassDoor(2.911f,1.65f);
                Counter(-.823f,5.777f,.698f);
                Pane(-.823f,.727f,2.298f,5.778f);
                Spot(-.906f,4.76f,0xf5e6be);
                Box(-.823f,1.531f,.572f,5.672f,1.584f,.052f,0x304245,Cloth);
                for(int j=0;j<5;j++)
                {
                    float a=-3.105f+j*1.137f;
                    if(j>0)Box(a-.56f,1.508f,.062f,.038f,1.546f,.085f,Brass,Bright);
                    float r=j==2?.465f:j%2==0?.349f:.263f;
                    float y=j==2?1.756f:1.812f;
                    if(j%2==1)
                    {
                        Box(a,1.556f,.472f,.719f,1.235f,.121f,Walnut,Timber);
                        Box(a,1.258f,.394f,.427f,.48f,.045f,0x261e18,GlassBlack);
                        Print(a,1.327f,.355f,.037f,.518f,Brass,Bright);
                        Disc(a,1.18f,.344f,.121f,Ochre,Bright);
                    }
                    Bar(a,y,.291f,0,0,.117f,r,j%2==0?Brass:Nickel,Bright);
                    Disc(a,y,.284f,r,0x51351f,Timber,24);
                    Disc(a,y,.278f,r*.941f,Brass,Bright,24);
                    Disc(a,y,.271f,r*.876f,Paper,Ivory,24);
                    for(int i=0;i<12;i++)
                    {
                        float theta=i*Mathf.PI/6;
                        Box(a+r*.759f*Mathf.Sin(theta),y+r*.759f*Mathf.Cos(theta),.264f,r*.049f,
                            r*(i%3==0?.155f:.099f),.009f,Black,Enamel,roll:-i*30);
                    }
                    // Every clock in the window agrees, ten past ten.
                    Box(a+r*.287f,y+r*.166f,.251f,r*.049f,r*.663f,.013f,Black,Enamel,roll:-60);
                    Box(a-r*.203f,y+r*.142f,.248f,r*.065f,r*.496f,.013f,Black,Enamel,roll:55);
                    Disc(a,y,.231f,r*.072f,Amber,Enamel,8);
                    for(int i=-1;i<=1;i++)
                    {
                        float x=a+i*.269f;
                        Box(x,.808f,.308f,.232f,.158f,.344f,0x804632,Timber);
                        Box(x,.943f,.306f,.138f,.193f,.119f,Sand,Cloth);
                        Print(x,.956f,.241f,.064f,.191f,(i+j)%2==0?Black:Walnut);
                        Disc(x,.966f,.233f,.063f,Brass,Bright,10);
                        Disc(x,.966f,.229f,.049f,i==0?InkBlue:Paper,Porcelain,10);
                        Print(x,.796f,.129f,.119f,.043f,Paper);
                    }
                }
            }
        }
    }
}
