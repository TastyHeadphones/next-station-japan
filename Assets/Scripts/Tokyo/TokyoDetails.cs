using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    sealed class PlatformClock
    {
        readonly Transform[] longHand=new Transform[2],shortHand=new Transform[2];
        public PlatformClock(ShowaMesh g,Material skin,Transform parent,float x,float y,float z)
        {
            g.Box(x,y+.476f,z,.061f,.667f,.071f,Nickel,Bright);
            g.Tube(x,y,z,.226f,.367f,0x34332c,Enamel,48);
            g.Tube(x,y,z,.235f,.341f,Aluminium,Bright,48);
            g.Tube(x,y,z,.242f,.321f,0xf8edcf,Backlit,48);
            g.Tube(x,y,z,.302f,.029f,Black,Steel);
            for(int j=0;j<60;j++)
            {
                float a=j*Mathf.PI/30;
                for(int k=-1;k<=1;k+=2)
                    g.Box(x+.289f*Mathf.Sin(a),y+.289f*Mathf.Cos(a),z+k*.123f,
                        j%5==0?.024f:.008f,j%5==0?.054f:.021f,.004f,Black,roll:-6*j);
            }
            for(int k=-1;k<=1;k+=2)
            {
                int n=k>0?1:0;
                var h=new ShowaMesh(skin);
                h.Box(0,.082f,0,.033f,.208f,.008f,Black);
                shortHand[n]=h.Bake("Hour",parent,new(x,y,z+k*.132f));
                h.Box(0,.104f,0,.018f,.283f,.009f,Black);
                longHand[n]=h.Bake("Minute",parent,new(x,y,z+k*.143f));
            }
        }

        public void Set(float hour,int hand=1)
        {
            for(int n=0;n<2;n++)
            {
                float angle=(n==0?-1:1)*hour*hand;
                shortHand[n].localRotation=Quaternion.Euler(0,0,angle*30);
                longHand[n].localRotation=Quaternion.Euler(0,0,angle*360);
            }
        }
    }

    sealed partial class TokyoPlatform
    {
        readonly PlatformClock[] clocks=new PlatformClock[2];

        string Connections()
        {
            if(shinjuku)return line.Code switch {
                "S" or "M"=>"中央線   山手線",
                _=>"丸ノ内線  新宿線"
            };
            if(tokyo)return line.National?"丸ノ内線   地下鉄":"中央線   山手線   総武線";
            return line.Name;
        }

        void ClockFace(int s)
        {
            clocks[s>0?1:0]=new PlatformClock(g,gSkin,Body,3.41f,2.574f,13.36f*s);
        }

        public void TimeAt(float hour)
        {
            if(layout.Kiosk==0)return;
            int mirror=TokyoMarunouchi || ShinjukuIsland?hand:1;
            foreach(var clock in clocks)clock.Set(hour,mirror);
        }

        void Newsstand()
        {
            float z=layout.Kiosk;
            int cladding=tokyo?0x73332a:shinjuku?0x1f5448:0x19384f;
            if(ShinjukuIsland)cladding=NewLine?0x283d53:0x85442e;
            g.Box(mid,.47f,z,1.58f,.94f,3.48f,cladding,Enamel);
            g.Box(mid,.096f,z,1.63f,.186f,3.53f,0x34352e,Steel);
            g.Box(mid,1.644f,z,.112f,1.48f,3.26f,0x574539,Timber);
            g.Box(mid,.979f,z,1.749f,.088f,3.66f,Nickel,Bright);
            g.Box(mid,2.358f,z,1.84f,.384f,3.749f,cladding,Enamel);
            for(int s=-1;s<=1;s+=2)
            {
                float face=mid+s*.839f;
                g.Box(mid,2.554f+s*.014f,z,1.926f,.03f,3.795f,Aluminium,Bright);
                g.Box(face,2.117f,z,.129f,.066f,3.365f,Cream,Lamp);
                g.Box(mid+s*.927f,2.36f,z,.026f,.298f,3.644f,0xffeabb,Backlit);
                Letter("新 聞   ・   雑 誌   ・   煙 草",mid+s*.95f,2.36f,z,.196f,Black,-s*90);
                for(int k=-1;k<=1;k+=2)
                    g.Box(mid+s*.727f,1.615f,z+1.654f*k,.064f,1.29f,.065f,Nickel,Bright);
                for(int j=0;j<3;j++)
                {
                    g.Box(mid+s*.252f,1.136f+j*.319f,z,.48f,.051f,3.344f,0xb2a58a,Timber);
                    for(int i=0;i<10;i++)
                    {
                        float a=z+(i-4.5f)*.318f;
                        g.Box(mid+s*.381f,1.285f+j*.319f,a,.186f,.241f,.277f,Cream,Poster+((i+j+index)&3));
                    }
                }
                for(int i=-4;i<=4;i++)
                {
                    float h=.061f+(i*i%5)*.017f;
                    g.Box(mid+s*.62f,1.023f+h*.5f,z+.339f*i,.415f,h,.307f,0xede4d2,Ivory);
                    g.Box(mid+s*.628f,1.026f+h,z+.339f*i,.41f,.017f,.304f,White,Poster+((i+1)&3));
                }
                float end=z+s*1.757f;
                g.Box(mid,1.556f,end,1.564f,1.196f,.085f,0x534d3d,Steel);
                g.Box(mid,1.568f,end+s*.051f,1.498f,1.12f,.041f,White,Poster+(shinjuku?0:2));
                Letter("売  店",mid,2.365f,z+s*1.893f,.234f,Cream,s>0?180:0);
            }
        }

        void Concourse(int s,float top)
        {
            int yaw=s>0?0:180;
            float edge=mid+width*.5f;
            float depth=Mathf.Min(6,half-Mathf.Abs(top)-.48f);
            float z=top+s*depth/2;
            // Recessed service window with wired screen, grille, counter and till.
            g.Box(edge-1.025f,4.55f,z,2.04f,1.1f,depth,trim,Enamel);
            g.Box(edge-1.095f,5.108f,z,2.222f,.075f,depth+.224f,Nickel,Bright);
            g.Box(edge-1.08f,6.406f,z,2.254f,.414f,depth+.223f,trim,Enamel);
            g.Box(edge-1.069f,5.718f,top,2.093f,1.248f,.049f,0x294042,GlassBlack);
            g.Box(edge-2.067f,5.718f,z,.078f,1.248f,depth,0x304248,GlassBlack);
            for(int i=0;i<=4;i++)
            {
                g.Box(edge-.127f-i*.483f,5.721f,top-s*.053f,.047f,1.163f,.073f,Nickel,Bright);
                g.Box(edge-2.13f,5.726f,top+s*depth*i/4,.071f,1.178f,.052f,Nickel,Bright);
            }
            g.Box(edge-1.059f,5.721f,top-s*.116f,.927f,.385f,.04f,0xe7d7ae,Backlit);
            Letter("精 算 所",edge-1.059f,5.73f,top-s*.15f,.176f,Black,yaw);
            if(!ShinjukuLink(s))
            {
                float far=s*(half-.18f);
                float span=width-2.6f;
                float cx=mid-1.055f;
                g.Box(cx,5.4f,far,span,2.8f,.116f,shinjuku?0x9f9b8b:paint,tokyo?Brick:Tile);
                g.Box(cx,5.989f,far-s*.082f,span-.242f,.574f,.076f,0xf3ebce,Backlit);
                string name=Central && s>0?"←   横須賀線   総武線   Yokosuka   Sobu":(ShinjukuIsland?"":"↑   ")+Connections();
                Letter(name,cx,6,far-s*.134f,.268f,Black,yaw);
                for(int k=-1;k<=1;k++)
                {
                    float x=cx+k*span*.313f;
                    g.Box(x,4.916f,far-s*.094f,span*.256f,1.227f,.127f,0x413f39,Steel);
                    g.Box(x,4.916f,far-s*.167f,span*.256f-.09f,1.138f,.041f,White,Poster+((k+index+2)&3));
                }
            }
            for(float p=2;p<half-Mathf.Abs(top)-1;p+=3.8f)
            {
                float a=top+s*p;
                g.Box(mid,6.69f,a,width-.2f,.207f,.329f,paint,Plaster);
                if(!Central || s<0 || a<47.8f || a>56.2f)g.Box(mid-width*.5f+.16f,5.474f,a,.19f,2.957f,.327f,trim,Tile);
                g.Box(mid-1.722f,6.537f,a,2.11f,.082f,.183f,Cream,Lamp);
            }
        }
    }
}
