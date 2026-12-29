using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    // 東京 on the Marunouchi Line only. Keep the original island, stair openings,
    // and collision envelopes. Sources and estimated finishes in Docs/TokyoPlatform.md.
    sealed partial class TokyoPlatform
    {
        const int Bronze=0xb39564, BronzeShadow=0x594736, Oxide=0x824031, Plinth=0x434440;

        void MarunouchiIsland()
        {
            // A central bank of opal diffusers between the two lines of piers.
            // Stay within the level soffit between the existing stair apertures.
            float centre=(layout.South-layout.North)*.5f, span=layout.South+layout.North;
            for(int side=-1;side<=1;side+=2)
            {
                float x=mid+side*layout.Posts;
                g.Box(x,3.211f,centre,.855f,.28f,span,0xcac5ad,Plaster);
                g.Box(x,3.078f,centre,.868f,.046f,span,0x9e8465,Enamel);
                g.Box(x-side*.448f,3.157f,centre,.075f,.156f,span,0x62594d,Steel);
                g.Box(x-side*.479f,3.19f,centre,.045f,.053f,span,0xffeacc,Backlit);
                // Terrazzo inlays. Stop at the mouths of both stair flights.
                g.Box(x,.002f,centre,.914f,.003f,span,0x827665,Terrazzo);
                for(int edge=-1;edge<=1;edge+=2)
                    g.Box(x+edge*.476f,.003f,centre,.023f,.004f,span,Bronze,Bright);

                // Glazed ticket-box trims and the shallow ticket trays sit within
                // the existing manual gate housings at the mezzanine.
                float z=side*(layout.Flight(side)+12);
                for(int i=-2;i<=2;i++)
                {
                    float px=mid+i*1.175f;
                    g.Box(px,4.123f,z,.359f,.209f,1.152f,Plinth,Steel);
                    g.Box(px,5.038f,z,.346f,.046f,1.153f,0x513a28,Timber);
                    for(int k=-1;k<=1;k+=2)
                    {
                        g.Box(px,4.651f,z+k*.578f,.247f,.529f,.023f,0x323c38,Steel);
                        g.Box(px,4.652f,z+k*.592f,.215f,.492f,.012f,0x778476,Enamel);
                        g.Box(px,4.79f,z+k*.606f,.165f,.042f,.028f,Black,Grip);
                        g.Box(px,4.819f,z+k*.611f,.172f,.017f,.047f,Aluminium,Bright);
                    }
                    g.Box(px,5.065f,z,.287f,.022f,.331f,Bronze,Bright);
                    g.Box(px,5.079f,z,.245f,.013f,.289f,0x262621,Grip);
                }

                // Two enamel panels on the blank exterior faces of each stair.
                for(int k=-1;k<=1;k+=2)
                    StationRelief(mid+k*1.508f,1.843f,side*(layout.Flight(side)+4.33f),k,6.28f,1.177f);
            }

            for(int i=-6;i<=4;i++)
            {
                float z=(i+.5f)*5.4f;
                g.Box(mid,3.415f,z,1.933f,.148f,4.841f,0x5e5d50,Steel);
                g.Box(mid,3.317f,z,1.842f,.063f,4.746f,0xd4c7a8,Enamel);
                g.Box(mid,3.279f,z,1.691f,.022f,4.562f,0xffefd2,Backlit);
                for(int j=-3;j<=3;j++)
                    g.Box(mid,3.249f,z+j*.575f,1.773f,.055f,.033f,Nickel,Bright);
                for(int k=-1;k<=1;k+=2)
                {
                    g.Box(mid+k*.863f,3.249f,z,.041f,.074f,4.692f,BronzeShadow,Steel);
                    g.Box(mid,3.249f,z+k*2.286f,1.771f,.079f,.046f,BronzeShadow,Steel);
                }
            }

            // A central name case hangs between two piers. Keep the floor
            // below it clear for passengers walking down the middle aisle.
            g.Panel(mid,2.617f,0,2.163f,.696f,.159f,.053f,0x302f28,Steel);
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(mid+k*.693f,3.112f,0,.037f,.386f,.041f,Nickel,Bright);
                g.Box(mid+k*.693f,3.272f,0,.146f,.049f,.143f,Plinth,Steel);
                g.Panel(mid,2.617f,k*.085f,2.114f,.649f,.024f,.042f,Bronze,Bright);
                g.Box(mid,2.619f,k*.101f,2.043f,.571f,.019f,0xfff5de,Backlit);
                g.Box(mid,2.351f,k*.116f,2.043f,.039f,.012f,line.Colour,Enamel);
                Letter("東   京",mid,2.741f,k*.129f,.253f,Black,k<0?0:180);
                Letter("TOKYO",mid,2.481f,k*.129f,.137f,Black,k<0?0:180);
            }
            KioskFinish();
        }

        void MarunouchiDestination(float x,float z,int face)
        {
            int direction=x<mid?hand:-hand;
            int yaw=face<0?0:180;
            float plate=x+face*hand*.817f, text=x-face*hand*.218f;
            g.Box(plate,2.61f,z+face*.103f,.409f,.435f,.016f,0x242a2b,Enamel);
            Letter(InterchangeTrack.Number(line,index,direction).ToString(),plate,2.609f,z+face*.123f,.332f,Cream,yaw);
            Letter(direction>0?"新宿・荻窪方面":"大手町・池袋方面",text,2.679f,z+face*.109f,.178f,Black,yaw);
            Letter(direction>0?"Shinjuku   Ogikubo":"Otemachi   Ikebukuro",text,2.475f,z+face*.109f,.107f,Black,yaw);
        }

        void MarunouchiWallBoard(float edge,float z,int side)
        {
            // Reading to the right points down the track in that face's
            // direction of travel. Compensate for Body's reflected transform.
            int direction=-side*hand, yaw=side*90;
            float x=edge-side*.235f;
            g.Box(x,1.714f,z,.149f,1.286f,3.93f,0x333331,Steel);
            g.Box(x-side*.078f,1.714f,z,.032f,1.247f,3.861f,0xc4af8a,Bright);
            g.Box(x-side*.094f,1.714f,z,.019f,1.173f,3.786f,0xfffae9,Backlit);
            g.Box(x-side*.107f,1.427f,z,.016f,.121f,3.785f,line.Colour,Enamel);
            g.Box(x-side*.107f,1.247f,z,.016f,.239f,3.786f,0x343939,Enamel);
            float text=x-side*.124f;
            Letter("東  京",text,2.01f,z,.41f,Black,yaw);
            Letter("TOKYO",text,1.655f,z,.193f,Black,yaw);
            Letter(line.Stops[index-direction].Name,text,1.251f,z-direction*1.38f,.166f,Cream,yaw);
            Letter(line.Stops[index+direction].Name+" →",text,1.251f,z+direction*1.38f,.166f,Cream,yaw);
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(x,2.426f,z+k*1.791f,.197f,.152f,.068f,Nickel,Steel);
                g.Box(x-side*.099f,1.714f,z+k*1.931f,.062f,1.256f,.028f,Nickel,Bright);
            }
        }

        void MarunouchiPier(float x,float z,int side,int bay)
        {
            // New glazed skin over the existing 688 x 790 mm core. Continuous
            // metal guards turn the lower corners, beneath the vitreous belt.
            g.Box(x,1.78f,z,.688f,3.56f,.79f,paint,Porcelain);
            g.Box(x,.204f,z,.738f,.408f,.841f,Plinth,Terrazzo);
            g.Box(x,.061f,z,.756f,.122f,.853f,0x292b2a,Steel);
            g.Box(x,.413f,z,.747f,.034f,.846f,Nickel,Bright);
            g.Box(x,2.545f,z,.724f,.269f,.822f,Oxide,Porcelain);
            g.Box(x,2.932f,z,.805f,.308f,.911f,0xe3d8be,Plaster);
            g.Box(x,2.818f,z,.821f,.04f,.931f,BronzeShadow,Enamel);
            g.Box(x,3.032f,z,.979f,.144f,1.131f,0xc6bba3,Plaster);
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(x,2.545f+k*.152f,z,.728f,.027f,.826f,Bronze,Bright);
                for(int q=-1;q<=1;q+=2)
                    g.Box(x+q*.339f,1.411f,z+k*.391f,.033f,1.984f,.033f,Nickel,Bright);
            }
            float face=x+side*.368f;
            if((bay&1)==0)
            {
                g.Box(face,1.41f,z,.076f,1.718f,.434f,0x352d27,Steel);
                g.Box(face+side*.043f,1.41f,z,.029f,1.668f,.391f,Bronze,Bright);
                g.Box(face+side*.061f,1.41f,z,.015f,1.619f,.343f,0xfff6e1,Backlit);
                g.Box(face+side*.073f,.988f,z,.01f,.051f,.344f,line.Colour,Enamel);
                Letter("東\n京",face+side*.083f,1.622f,z,.275f,Black,-side*90);
                Letter("TOKYO",face+side*.083f,.79f,z,.08f,Black,-side*90);
            }
            else
            {
                // Flush poster case with a top hinge and metal retaining lip.
                g.Box(face,1.551f,z,.068f,1.131f,.718f,0x52493b,Steel);
                g.Box(face+side*.041f,1.551f,z,.024f,1.086f,.682f,Nickel,Bright);
                g.Box(face+side*.059f,1.551f,z,.019f,1.027f,.626f,0x423e36,Steel);
                // Two landscape cards keep the 3:2 aspect of the original art.
                for(int row=0;row<2;row++)
                    g.Box(face+side*.072f,1.315f+row*.472f,z,.011f,.404f,.606f,
                        White,Poster+((bay+side+2+row)&3));
                g.Box(face+side*.07f,2.11f,z,.073f,.035f,.712f,Aluminium,Bright);
            }
        }

        // Original enamel artwork of the two-storey, postwar surface station.
        // Modelled in low relief, with the roof, parapet, sills and window
        // recesses at separate depths. The small pair caps the newspaper kiosk.
        void StationRelief(float x,float y,float z,int side,float w,float h)
        {
            const int roof=0x354442, rust=0x9a4834, stone=0xefd0a1;
            float X(float depth)=>x+side*depth;
            float Z(float along)=>z+side*w*along;
            float Y(float up)=>y+up*h;
            void Bar(float along,float up,float depth,float width,float height,int col,int finish=Enamel)
                =>g.Box(X(depth),Y(up),Z(along),.007f,h*height,w*width,col,finish);
            void Roof(float along,float up,float width,float rise)
            {
                Vector3 P(float a,float b)=>new(X(.068f),Y(up+b),Z(along+a*width));
                g.Face(P(-.5f,0),P(-.24f,rise),P(.24f,rise),P(.5f,0),roof,Enamel);
            }

            g.Box(X(.016f),y,z,.061f,h,w,0x3b3931,Steel);
            Bar(0,0,.049f,.988f,.955f,Bronze,Bright);
            Bar(0,0,.055f,.973f,.904f,0x769697,Enamel);
            Bar(0,.28f,.061f,.968f,.332f,0x9fb2a9,Enamel);
            Bar(0,-.282f,.063f,.968f,.325f,0x485d5d);
            for(int j=0;j<5;j++)
                Bar((j-2)*.176f,.314f+.053f*Mathf.Sin(j*4),.067f,.089f,.025f,0xf1dec0);
            Bar(0,-.123f,.073f,.908f,.361f,rust);
            Bar(0,.065f,.079f,.909f,.022f,stone);
            Bar(0,-.113f,.081f,.904f,.017f,stone);
            Bar(0,-.296f,.082f,.916f,.034f,stone);
            Roof(0,.075f,.921f,.076f);
            for(int s=-1;s<=1;s+=2)
            {
                float pavilion=s*.351f;
                Bar(pavilion,-.087f,.087f,.114f,.394f,rust);
                Bar(pavilion,.117f,.095f,.119f,.035f,stone);
                Roof(pavilion,.132f,.134f,.155f);
                for(int k=-1;k<=1;k+=2)
                    Bar(pavilion+k*.051f,-.087f,.096f,.008f,.39f,stone);
            }
            for(int j=-14;j<=14;j++)
            {
                float a=j*.03f;
                bool tower=Mathf.Abs(j-12)<=1 || Mathf.Abs(j+12)<=1;
                Bar(a,tower?.009f:-.029f,.103f,.015f,.097f,roof);
                Bar(a,-.205f,.102f,.019f,.132f,0x32393a);
                if(w>5)Bar(a,-.063f+(tower?.038f:0),.108f,.021f,.015f,stone);
            }
            Bar(0,-.085f,.116f,.139f,.411f,0xb85f40);
            Bar(0,.119f,.121f,.151f,.021f,stone);
            for(int j=-2;j<=2;j++)
            {
                Bar(j*.025f,-.185f,.123f,.018f,.192f,roof);
                Bar(j*.025f,.031f,.126f,.014f,.09f,stone);
            }
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(X(.069f),Y(k*.481f),z,.102f,.028f,w,0x665039,Bright);
                g.Box(X(.069f),y,Z(k*.495f),.102f,h,.025f,0x665039,Bright);
            }
        }

        void KioskFinish()
        {
            float z=layout.Kiosk;
            g.Box(mid,2.801f,z,1.728f,.467f,3.59f,0x443c31,Steel);
            g.Box(mid,3.044f,z,1.931f,.064f,3.873f,Nickel,Bright);
            for(int s=-1;s<=1;s+=2)
            {
                StationRelief(mid+s*.865f,2.801f,z,s,3.594f,.459f);
                g.Box(mid+s*.882f,2.142f,z,.085f,.037f,3.564f,Bronze,Bright);
                g.Box(mid+s*.834f,.483f,z,.112f,.858f,3.452f,0x652f24,Timber);
                g.Box(mid+s*.896f,.201f,z,.024f,.062f,3.49f,Bronze,Bright);
                for(int j=-4;j<=4;j++)
                {
                    // Bundled print stock, folded spines and dark binding straps.
                    float p=z+j*.339f,top=1.096f+(j*j%5)*.017f;
                    g.Box(mid+s*.829f,(top+1.022f)/2,p,.011f,top-1.022f,.297f,0xddd1b5,Ivory);
                    for(int k=-1;k<=1;k+=2)
                    {
                        g.Box(mid+s*.628f,top+.007f,p+k*.092f,.431f,.005f,.008f,0x705c43,Timber);
                        g.Box(mid+s*.84f,(top+1.023f)/2,p+k*.092f,.007f,top-1.018f,.008f,0x705c43,Timber);
                    }
                }
                for(int j=-3;j<=3;j++)
                {
                    float p=z+j*.47f;
                    g.Box(mid+s*.893f,.56f,p,.018f,.565f,.432f,0x81432e,Timber);
                    g.Box(mid+s*.91f,.807f,p,.025f,.019f,.107f,Bronze,Bright);
                }
                g.Box(mid,.496f,z+s*1.741f,1.514f,.741f,.043f,0x4e352a,Timber);
                for(int k=-1;k<=1;k+=2)
                {
                    g.Box(mid+k*.406f,.509f,z+s*1.769f,.725f,.624f,.036f,0x884231,Enamel);
                    g.Box(mid+k*.142f,.697f,z+s*1.796f,.139f,.028f,.036f,Nickel,Bright);
                    g.Box(mid+k*.599f,2.816f,z+s*1.815f,.429f,.309f,.044f,0x242d2c,Steel);
                    for(int j=-2;j<=2;j++)
                        g.Box(mid+k*.599f,2.816f+j*.056f,z+s*1.856f,.41f,.023f,.052f,Nickel,Steel);
                }
            }
        }
    }
}
