using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    // Two different stations in one district. For dates and the limits of the
    // historical record, see Docs/Shinjuku.md. All distances are scene metres.
    sealed partial class TokyoPlatform
    {
        bool NewLine => shinjuku && line.Code=="S";
        bool ShinjukuIsland => shinjuku && (line.Code=="M" || line.Code=="S");
        bool ShinjukuLink(int s) => s>0 && ShinjukuIsland && ShinjukuWalk.Available(line,stop);

        const int Slate=0x25323b, Wheat=0xe5bc79, Golden=0xb48643, Silver=0xb8c2c2;

        // West from the Marunouchi island and east from the New Line island
        // both run towards positive z. No cross-station arrows in the demo.
        void WalkLetter(float z,float y,float size)
        {
            Letter(NewLine?"↑ 新線口    丸ノ内線へ":"↑ 西口    新宿線へ",
                mid,y+.106f,z,size,Black);
            Letter(NewLine?"Walk to Marunouchi Line":"Walk to Shinjuku Line",
                mid,y-.131f,z,size*.7f,Black);
        }

        void ShinjukuLanding(float top)
        {
            // No barriers at the intermediate landing. Continuous fluted wall
            // strips guide the return walk to the stair opening.
            float length=half-layout.South-8;
            for(int k=-1;k<=1;k+=2)
            {
                float wall=mid+k*(width*.5f-.123f), z=half-length*.5f;
                g.Box(wall,4.133f,z,.055f,.257f,length,Slate,Steel);
                g.Box(wall,5.781f,z,.061f,.197f,length,Silver,Bright);
                g.Box(wall,5.665f,z,.058f,.028f,length,trim,Enamel);
                for(int p=1;p<length;p++)
                    g.Box(wall,4.945f,half-p,.037f,1.349f,.023f,0x899598,Steel);
                g.Box(mid+k*2.34f,6.727f,z,.426f,.153f,length,Slate,Steel);
                g.Box(mid+k*2.34f,6.633f,z,.386f,.046f,length,0xf2fffb,Backlit);
                g.Box(mid+k*1.69f,6.571f,top,.04f,.438f,.052f,Nickel,Bright);
            }
            g.Box(mid,6.075f,top,4.589f,.642f,.195f,Slate,Steel);
            g.Box(mid,6.075f,top-.102f,4.496f,.578f,.021f,0xffce44,Backlit);
            WalkLetter(top-.13f,6.075f,.229f);
            g.Box(mid,6.075f,top+.102f,4.496f,.578f,.021f,0xfff7df,Backlit);
            Letter("↑   4     新宿線     5   ↑",mid,6.075f,top+.13f,.237f,Black,180);
        }

        void ShinjukuWall(float edge,int side)
        {
            // Warm panels with lettering directly below the red frieze on M.
            // Corrugated ceramic fields and stainless rails on the newer line.
            float X(float inset)=>edge-side*inset;
            int yaw=side*90, direction=-side*hand;
            float span=half*2;
            g.Box(X(.172f),2.551f,0,.039f,NewLine?.186f:.223f,span,NewLine?Silver:trim,NewLine?Bright:Enamel);
            g.Box(X(.194f),2.422f,0,.053f,.033f,span,NewLine?Slate:Golden,Steel);
            g.Box(X(.187f),.897f,0,.04f,.138f,span,NewLine?Silver:trim,NewLine?Bright:Enamel);
            float pitch=NewLine?.341f:.72f;
            for(float z=-half+pitch;z<=half;z+=pitch)
            {
                g.Box(X(.153f),1.683f,z,.026f,1.414f,NewLine?.053f:.014f,NewLine?0xbcc5c5:0x9e8e74,Steel);
                if(NewLine)g.Box(X(.163f),1.683f,z+.027f,.019f,1.414f,.019f,White,Enamel);
            }
            int count=(int)((half-1.99f)/5.4f);
            for(int i=-count;i<=count;i++)
            {
                float z=i*5.4f;
                g.Box(X(.208f),.132f,z,.126f,.857f,.047f,0x796f63,Steel);
                if(i%3!=0)
                {
                    g.Box(X(.221f),1.696f,z,.117f,1.343f,2.034f,Slate,Steel);
                    g.Box(X(.278f),1.696f,z,.036f,1.302f,1.994f,Nickel,Bright);
                    g.Box(X(.303f),1.696f,z,.019f,1.262f,1.893f,White,Poster+((i+index+side)&3));
                    continue;
                }
                string next=NewLine?(direction>0?"新宿三丁目":"初台"):line.Stops[index+direction].Name;
                if(NewLine)
                {
                    g.Box(X(.22f),1.727f,z,.146f,.992f,3.665f,Slate,Steel);
                    g.Box(X(.301f),1.727f,z,.049f,.946f,3.594f,Silver,Bright);
                    g.Box(X(.322f),1.727f,z,.038f,.884f,3.539f,0xffffed,Backlit);
                    g.Box(X(.344f),1.366f,z,.021f,.085f,3.537f,0x323e50,Enamel);
                    Letter("新  宿",X(.368f),1.947f,z,.317f,Black,yaw);
                    Letter("Shinjuku",X(.368f),1.581f,z,.161f,Black,yaw);
                    Letter(next+" →",X(.368f),1.591f,z+direction*1.149f,.146f,Black,yaw);
                }
                else
                {
                    Letter("新   宿",X(.191f),1.976f,z,.423f,Black,yaw);
                    Letter("SHINJUKU",X(.191f),1.585f,z,.188f,Black,yaw);
                    Letter(next+" →",X(.191f),1.248f,z+direction*1.1f,.143f,Black,yaw);
                }
            }
        }

        void ShinjukuPier(float x,float z,int side,int bay)
        {
            if(NewLine)
            {
                // Two rows of sheet-clad piers, folded edge guards, removable
                // service panels and a recessed strip along the outer face.
                g.Box(x,1.76f,z,.932f,3.52f,.789f,0xd7d6c6,Tile);
                g.Box(x,.158f,z,.973f,.315f,.817f,Slate,Steel);
                g.Box(x,.309f,z,.993f,.04f,.832f,Silver,Bright);
                g.Box(x,2.551f,z,.971f,.219f,.81f,Silver,Bright);
                g.Box(x,2.431f,z,.971f,.029f,.818f,Slate,Enamel);
                g.Box(x,3.133f,z,1.017f,.257f,.929f,0x768181,Steel);
                g.Box(x,3.051f,z,1.03f,.044f,.951f,Silver,Bright);
                for(int k=-1;k<=1;k+=2)
                {
                    g.Box(x+k*.461f,1.398f,z,.059f,2.123f,.039f,Nickel,Bright);
                    for(int j=-1;j<=1;j+=2)
                        g.Box(x+k*.457f,1.402f,z+j*.387f,.047f,2.093f,.05f,Silver,Bright);
                }
                if((bay&1)!=0)
                {
                    float face=x+side*.492f;
                    g.Box(face,1.592f,z,.048f,.857f,.641f,0x4b5553,Steel);
                    for(int j=-4;j<=4;j++)
                        g.Box(face+side*.031f,1.592f+.083f*j,z,.049f,.044f,.59f,Silver,Steel);
                }
                else PierName(x,z,side);
                return;
            }

            // Single row of rounded porcelain corners under a stepped lintel.
            g.Box(x,1.737f,z,.916f,3.474f,.733f,0xf3ce8a,Porcelain);
            g.Box(x,.174f,z,.982f,.348f,.825f,0x503f36,Terrazzo);
            g.Box(x,.346f,z,.979f,.044f,.831f,Golden,Bright);
            g.Box(x,2.56f,z,.972f,.202f,.826f,trim,Enamel);
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(x,2.56f+k*.119f,z,.977f,.028f,.833f,Golden,Bright);
                for(int q=-1;q<=1;q+=2)
                {
                    Vector3 corner=new(x+k*.44f,.357f,z+q*.345f);
                    g.Rod(corner,corner+Vector3.up*2.094f,.047f,0xc79448,Bright,10);
                }
                if((bay&1)==0)PierName(x,z,k);
            }
            g.Box(x,2.923f,z,1.019f,.156f,.9f,0xb69366,Plaster);
            g.Box(x,3.052f,z,1.211f,.139f,1.056f,0xefddb4,Plaster);
            g.Box(x,3.214f,z,1.389f,.191f,1.211f,0xceb78a,Plaster);
        }

        void PierName(float x,float z,int side)
        {
            float f=x+side*.495f;
            g.Box(f,1.463f,z,.065f,1.659f,.443f,NewLine?Slate:0x583f26,Steel);
            g.Box(f+side*.034f,1.463f,z,.027f,1.606f,.388f,NewLine?Silver:Wheat,Bright);
            g.Box(f+side*.049f,1.463f,z,.017f,1.539f,.347f,NewLine?0xeaf7f6:0xffefcc,Backlit);
            g.Box(f+side*.063f,1.017f,z,.018f,.056f,.345f,line.Colour,Enamel);
            Letter("新\n宿",f+side*.082f,1.644f,z,.275f,Black,-side*90);
            Letter("Shinjuku",f+side*.082f,.84f,z,.075f,Black,-side*90);
        }

        void ShinjukuDestination(float x,float z,int face)
        {
            int direction=x<mid?hand:-hand, yaw=face<0?0:180;
            float number=x+face*hand*.815f,text=x-face*hand*.216f;
            string ja=NewLine?(direction>0?"岩本町・東大島方面":"初台方面"):
                direction>0?"中野坂上・荻窪方面":"東京・池袋方面";
            string en=NewLine?(direction>0?"Higashi-ojima":"Hatsudai"):
                direction>0?"Ogikubo":"Tokyo    Ikebukuro";
            g.Box(number,2.607f,z+face*.109f,.387f,.413f,.021f,NewLine?Slate:trim,Enamel);
            Letter(InterchangeTrack.Number(line,index,direction).ToString(),number,2.603f,z+face*.13f,.323f,Cream,yaw);
            Letter(ja,text,2.681f,z+face*.12f,.159f,Black,yaw);
            Letter(en,text,2.473f,z+face*.12f,.116f,Black,yaw);
        }

        void ShinjukuFinish()
        {
            float centre=(layout.South-layout.North)*.5f, span=layout.South+layout.North;
            if(NewLine)
            {
                // Inset light wells and transverse louvres between the two rows.
                g.Box(mid,3.313f,centre,2.647f,.192f,span,0x50585b,Steel);
                for(int k=-1;k<=1;k+=2)
                {
                    g.Box(mid+k*1.247f,3.144f,centre,.208f,.204f,span,Silver,Steel);
                    g.Box(mid+k*.959f,3.167f,centre,.303f,.067f,span,0xecfaff,Backlit);
                    g.Box(mid+k*layout.Posts,.002f,centre,1.022f,.004f,span,0x717f82,Terrazzo);
                }
                for(float z=-layout.North+.14f;z<layout.South;z+=.238f)
                    g.Box(mid,3.163f,z,1.579f,.14f,.039f,0x858e91,Steel);
                TrackIndicators(2.7f);
                TrackIndicators(-18.9f);
            }
            else
            {
                // Cove edges and a pair of opal strips under the axial beam.
                g.Box(mid,3.33f,centre,1.229f,.464f,span,0xd7bf95,Plaster);
                for(int side=-1;side<=1;side+=2)
                {
                    g.Fillet(mid+side*.614f,3.483f,centre,.545f,.385f,span,
                        side>0?-90:180,side>0?0:270,0xe5d4aa,Plaster);
                    g.Box(mid+side*1.164f,3.332f,centre,.169f,.226f,span,0x895e37,Enamel);
                    g.Box(mid+side*1.169f,3.204f,centre,.131f,.055f,span,0xffe7bb,Backlit);
                    g.Box(mid+side*.702f,.002f,centre,.117f,.004f,span,0x855747,Terrazzo);
                    for(int s=-1;s<=1;s+=2)
                        SubwayGallery(side,s*(layout.Flight(s)+4.331f));
                }
            }

            // Metal shutter box and vents above the existing newspaper stall.
            g.Box(mid,2.786f,layout.Kiosk,1.775f,.413f,3.572f,NewLine?Slate:0x603b25,Steel);
            for(int side=-1;side<=1;side+=2)
            {
                float z=layout.Kiosk;
                for(int i=0;i<5;i++)
                    g.Box(mid+side*.902f,2.648f+.063f*i,z,.054f,.032f,3.467f,NewLine?Silver:Golden,Bright);
                g.Box(mid,3.005f,z+side*1.79f,1.839f,.046f,.084f,Nickel,Bright);
                for(int i=-3;i<=3;i++)
                {
                    float p=z+i*.474f;
                    g.Box(mid+side*.799f,.559f,p,.029f,.655f,.446f,NewLine?0x536270:0x975238,NewLine?Enamel:Timber);
                    g.Box(mid+side*.829f,.793f,p,.036f,.024f,.152f,Nickel,Bright);
                }
                if(NewLine)
                {
                    float wall=mid+side*1.514f;
                    for(int s=-1;s<=1;s+=2)
                    {
                        float a=s*(layout.Flight(s)+4.338f);
                        g.Box(wall,1.912f,a,.052f,1.356f,7.954f,Slate,Steel);
                        for(int j=-1;j<=1;j++)
                        {
                            float p=a+j*2.61f;
                            g.Box(wall+side*.031f,1.912f,p,.043f,1.246f,2.517f,Silver,Bright);
                            g.Box(wall+side*.057f,1.912f,p,.022f,1.137f,2.417f,0xfffae8,Backlit);
                            g.Box(wall+side*.071f,1.912f,p,.014f,1.105f,1.658f,White,Poster+((j+s+2)&3));
                            g.Box(wall+side*.074f,2.62f,p,.101f,.069f,2.572f,Nickel,Bright);
                        }
                    }
                }
            }
        }

        // Suspended sign boxes and hand-set destination strips, inspired by the
        // opening-day photograph. No invented departure times or service numbers.
        void TrackIndicators(float z)
        {
            const int yellow=0xffd15a;
            g.Box(mid,2.636f,z,2.364f,.804f,.206f,0x191e21,Steel);
            for(int side=-1;side<=1;side+=2)
            {
                g.Box(mid+side*.89f,3.126f,z,.042f,.356f,.061f,Silver,Bright);
                g.Box(mid+side*.89f,3.027f,z,.165f,.051f,.15f,Nickel,Steel);
                int yaw=side<0?0:180;
                for(int k=-1;k<=1;k+=2)
                {
                    float x=mid+k*.582f;
                    int number=InterchangeTrack.Number(line,index,-k*hand);
                    g.Box(x,2.64f,z+side*.112f,1.117f,.746f,.036f,0x59656a,Steel);
                    g.Box(x,2.75f,z+side*.139f,1.069f,.477f,.033f,0x12171b,Enamel);
                    g.Box(x,2.387f,z+side*.139f,1.069f,.178f,.033f,yellow,Backlit);
                    float num=x+k*.375f, dest=x-k*.139f;
                    g.Box(num,2.751f,z+side*.163f,.268f,.428f,.02f,0xfffcdd,Backlit);
                    Letter(number.ToString(),num,2.749f,z+side*.181f,.237f,Black,yaw);
                    Letter(number==5?"東大島":"初台",dest,2.801f,z+side*.176f,.173f,Cream,yaw);
                    Letter(number==5?"Higashi-ojima":"Hatsudai",dest,2.609f,z+side*.176f,.084f,White,yaw);
                    Letter(number==5?"新宿三丁目方面":"初台方面",x,2.387f,z+side*.176f,.105f,Black,yaw);
                    g.Box(x,2.495f,z+side*.16f,1.096f,.028f,.022f,Nickel,Bright);
                }
            }
        }

        // A new illustration in the spirit of the 1966 subway exhibition at
        // Shinjuku. The windows show trains against three different skylines.
        void SubwayGallery(int side,float z)
        {
            int yaw=-side*90;
            float X(float depth)=>mid+side*(1.499f+depth);
            float Z(float right)=>z+side*hand*right;
            void Print(float right,float y,float depth,float w,float h,int ink,int finish=Enamel)
                =>g.Box(X(depth),y,Z(right),.006f,h,w,ink,finish);

            g.Box(X(.013f),1.876f,z,.049f,1.521f,7.767f,0x5b442b,Timber);
            Print(0,1.876f,.042f,7.657f,1.427f,0xffedc2,Backlit);
            Print(-2.881f,1.876f,.052f,1.736f,1.305f,0x3f5958);
            Letter("世界の地下鉄",X(.071f),2.132f,Z(-2.881f),.206f,Cream,yaw);
            Letter("WORLD SUBWAYS",X(.071f),1.801f,Z(-2.881f),.122f,Cream,yaw);
            for(int i=0;i<3;i++)
                Print(-2.881f,1.481f+i*.055f,.064f,1.342f,.019f,i==0?Golden:Cream);

            for(int i=0;i<3;i++)
            {
                float cx=-.997f+i*1.891f;
                int colour=i==0?0xae3724:i==1?0x486c83:0x416a53;
                Print(cx,1.876f,.053f,1.829f,1.313f,i==0?0xe4b376:i==1?0x92afb1:0xd4c274);
                for(int j=-5;j<=5;j++)
                {
                    float height=.116f+.21f*(.5f+.5f*Mathf.Cos(3.7f*j+1.86f*i));
                    Print(cx+j*.153f,2.069f+height*.5f,.061f,.15f,height,0x696758);
                }
                Print(cx,1.784f,.07f,1.82f,.078f,0x46443e);
                Print(cx,1.959f,.076f,1.566f,.288f,colour);
                for(int j=-4;j<=4;j++)
                    Print(cx+j*.166f,1.999f,.082f,.117f,.123f,Cream,Backlit);
                Print(cx,1.862f,.086f,1.567f,.034f,Cream);
                Print(cx,1.49f,.072f,1.816f,.48f,0xffedc2,Backlit);
                Letter(i==0?"TOKYO":i==1?"LONDON":"PARIS",X(.089f),1.492f,Z(cx),.144f,Black,yaw);
            }
            for(int k=-1;k<=1;k+=2)
                g.Box(X(.06f),1.876f+k*.745f,z,.103f,.062f,7.788f,Golden,Bright);
        }
    }
}
