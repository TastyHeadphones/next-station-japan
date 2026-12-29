using System.Collections.Generic;
using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    // The public west-side walk. X east, Z north, origin at the B1 level.
    // The storefronts and fittings are fictional period scenery. The shop
    // windows and closed railway barrier sit outside the walkable footprint.
    internal sealed class ShinjukuHall
    {
        public readonly Transform Body;
        readonly Material finish,glass;
        readonly ShowaMesh g,panes;
        readonly List<Texture2D> shadows=new();
        const int Claret=0x8a3d32, Pine=0x29655e, Brass=0xc09e5d, Walnut=0x865037,
            Sand=0xd3bf9f, Pearl=0xece7d6, Slate=0x41505b, Jade=0x8da644, Red=0xcf3431;
        const float Top=3.42f;

        public ShinjukuHall(Transform parent,Material skin)
        {
            Body=Root("新宿 • 西口地下通路",parent);
            finish=new Material(skin);
            finish.SetFloat("_Interchange",1);
            glass=new Material(Resources.Load<Shader>("Showa/Glazing"));
            g=new(finish);
            panes=new(finish,glass);
            NorthLink();
            WestPassage();
            SouthLink();
            Descent();
        }

        public void Dispose()
        {
            foreach(var shadow in shadows)Object.Destroy(shadow);
            Object.Destroy(glass);
            Object.Destroy(finish);
        }

        Transform Room(string name,float x,float y,float z,float yaw)
        {
            var t=Root(name,Body,new(x,y,z));
            t.localRotation=Quaternion.Euler(0,yaw,0);
            return t;
        }

        // Keep the vertices local to each floor for the light pools, brushed
        // metal, terrazzo reflections and contact shadows in the station shader.
        OtemachiShadows Shell(float w,float lo,float hi,int floor,int accent)
        {
            float z=(lo+hi)/2,d=hi-lo;
            var shade=new OtemachiShadows(-w-1,lo-1,2*w+2,d+2,7);
            g.Box(0,-.09f,z,2*w,.18f,d,floor,Terrazzo);
            g.Box(0,Top+.09f,z,2*w,.18f,d,0xdedccc,Soffit);
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*(w-(w<3.65f?.94f:1.31f));
                g.Box(x,.001f,z,.31f,.005f,d,accent,Terrazzo);
                g.Box(x-s*.234f,.001f,z,.036f,.005f,d,Pearl,Terrazzo);
                g.Box(x,Top-.053f,z,.435f,.106f,d,0x58554c,Steel);
                g.Box(x,Top-.112f,z,.394f,.028f,d,0xe4ded0,Enamel);
                g.Box(s*.54f,Top-.014f,z,.041f,.033f,d,0x656357,Steel);
                for(float a=lo;a<hi-.1f;a+=2.7f)
                {
                    float len=Mathf.Min(hi-a,2.7f);
                    int col=Mathf.FloorToInt(a*3)%7==0?0xffedbe:0xecfcff;
                    for(int j=-1;j<=1;j+=2)
                        g.Box(x+.084f*j,Top-.163f,a+len/2,.073f,.082f,len-.09f,col,Lamp);
                    g.Box(x,Top-.163f,a+.043f,.368f,.092f,.058f,Nickel,Steel);
                }
            }
            for(float q=lo+2;q<hi-1;q+=7.99f)
            {
                g.Box(0,Top-.029f,q,.88f,.055f,.64f,0x3a3834,Steel);
                for(int j=-4;j<=4;j++)g.Box(0,Top-.063f,q+j*.064f,.859f,.025f,.032f,Nickel,Steel);
                g.Box(0,Top-.038f,q+.55f,2*w,.077f,.058f,0xa59982,Plaster);
            }
            return shade;
        }

        void Bake(Transform room,OtemachiShadows shade)
        {
            shadows.Add(shade.Apply(g.Bake("床 • 照明",room)));
        }

        void Wall(OtemachiShadows shade,float x,float a,float b,int trim,int tile=Pearl)
        {
            float s=Mathf.Sign(x),z=(a+b)/2,len=b-a;
            g.Box(x+s*.085f,Top/2,z,.17f,Top,len,tile,Tile);
            g.Box(x-s*.013f,.12f,z,.031f,.24f,len,0x5b554c,Terrazzo);
            g.Box(x-s*.014f,.96f,z,.033f,.07f,len,trim,Porcelain);
            g.Box(x-s*.013f,2.83f,z,.036f,.18f,len,trim,Porcelain);
            g.Box(x-s*.016f,2.685f,z,.038f,.028f,len,Brass,Bright);
            shade.Contact(x,z,.025f,len/2);
        }

        void End(OtemachiShadows shade,float x,float w,float z,int s,int trim)
        {
            g.Box(x,Top/2,z+s*.085f,w,Top,.17f,Pearl,Tile);
            g.Box(x,.13f,z-s*.017f,w,.26f,.037f,Slate,Terrazzo);
            g.Box(x,2.83f,z-s*.017f,w,.18f,.037f,trim,Porcelain);
            shade.Contact(x,z,w/2,.016f);
        }

        // The adjoining station landings have 2.82 m of clear headroom.
        void Lintel(float width,float z,int trim)
        {
            g.Box(0,3.125f,z,width,.61f,.25f,trim,Enamel);
            g.Box(0,2.843f,z,width,.061f,.281f,Nickel,Bright);
        }

        // In local coordinates the front face is read walking in +Z.
        // Early signs use a coloured ring with an empty centre.
        void Sign(Transform t,float z,bool towardM,string ahead="↑",string back="↑")
        {
            const float y=2.61f;
            g.Box(0,y,z,3.15f,.704f,.194f,0x34302c,Steel);
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(s*1.19f,3,z,.049f,.87f,.057f,Nickel,Bright);
                float yaw=s==1?0:180;
                bool marunouchi=s==1?towardM:!towardM;
                g.Box(0,y,z-s*.098f,3.082f,.629f,.022f,0xfff9dc,Backlit);
                g.Box(-1.256f*s,y,z-s*.116f,.57f,.628f,.016f,Black);
                g.Tube(-.64f*s,y,z-s*.116f,.018f,.222f,marunouchi?Red:Jade,Enamel,32);
                g.Tube(-.64f*s,y,z-s*.129f,.014f,.143f,White,Backlit,28);
                Label(t,s>0?ahead:back,-1.256f*s,y,z-s*.144f,.412f,White,yaw);
                Label(t,marunouchi?"丸ノ内線":"新宿線",.545f*s,y+.084f,z-s*.136f,.26f,Black,yaw);
                Label(t,marunouchi?"Marunouchi Line":"Shinjuku Line",.545f*s,y-.16f,z-s*.136f,.14f,Ink,yaw);
            }
        }

        void Banner(Transform t,float z,string name,string roman,int col)
        {
            g.Box(0,2.76f,z,4.32f,.65f,.192f,Brass,Bright);
            g.Box(0,2.76f,z,4.24f,.56f,.204f,col,Enamel);
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(s*1.5f,3.22f,z,.05f,.41f,.05f,Brass,Bright);
                Label(t,name,0,2.849f,z-s*.118f,.236f,White,s>0?0:180,5);
                Label(t,roman,0,2.611f,z-s*.118f,.118f,Cream,s>0?0:180,5);
            }
        }

        void Posters(float x,float z,int n)
        {
            float s=Mathf.Sign(x);
            g.Box(x-s*.061f,1.69f,z,.089f,1.423f,4.16f,0x5b544f,Steel);
            g.Box(x-s*.113f,1.69f,z,.026f,1.357f,4.074f,Cream,Enamel);
            for(int j=-1;j<=1;j+=2)
                g.Box(x-s*.136f,1.69f,z+j*1.005f,.014f,1.264f,1.925f,White,Poster+((n+j)&3));
        }

        // A ceramic sunburst and a stepped skyline, repeated at the turns.
        void Mural(Transform t,float z,int s,string title,string subtitle)
        {
            g.Box(0,1.61f,z-s*.046f,6.24f,2.1f,.068f,Brass,Bright);
            g.Box(0,1.61f,z-s*.088f,6.14f,2.01f,.024f,0x315469,Porcelain);
            g.Tube(-1.88f*s,1.669f,z-s*.113f,.019f,.771f,0xf6ae45,Enamel,48);
            for(int j=0;j<29;j++)
            {
                float h=.166f+((j*j*5+7*j)%13)*.047f;
                if(j==4 || j==6 || j==10)h+=.64f;
                float x=(j-14)*.206f*s;
                g.Box(x,.64f+h/2,z-s*.127f,.201f,h,.023f,j%2==0?0x152e40:0x213949,Porcelain);
                for(int k=1;k<h*8;k+=2)
                    g.Box(x,.656f+.12f*k,z-s*.145f,.121f,.02f,.014f,0xffd37d,Backlit);
            }
            Label(t,title,1.05f*s,2.04f,z-s*.169f,.319f,White,s==1?0:180);
            Label(t,subtitle,1.05f*s,1.646f,z-s*.169f,.158f,Cream,s==1?0:180);
        }

        void NorthLink()
        {
            var t=Room("丸ノ内線 • 西口",-75,0,0,90);
            var shade=Shell(4.8f,0,17,Sand,Claret);
            Lintel(9.6f,16.88f,Claret);
            for(int s=-1;s<=1;s+=2)
            {
                End(shade,s*4.2f,1.2f,0,-1,Claret);
                Wall(shade,s*4.8f,0,17,Claret,0xf3dfb2);
                Posters(s*4.8f,8.5f,s+2);
            }
            Sign(t,10,true);
            Bake(t,shade);

            t=Room("西口への連絡通路",-114,0,0,90);
            shade=Shell(3.6f,0,39,0xd0bca1,Pine);
            for(int s=-1;s<=1;s+=2)
            {
                Wall(shade,s*3.6f,0,39,Pine);
                for(int i=0;i<3;i++)Posters(3.6f*s,7+i*12,i+s);
            }
            Sign(t,4,true,"↑","←");
            Banner(t,23,"西口地下通路","West Passage",Pine);
            Bake(t,shade);
        }

        void WestPassage()
        {
            var t=Room("新宿駅 • 西口",-119,0,0,0);
            var shade=Shell(5,-381.6f,3.6f,0xcdbfa7,0x7c5340);
            End(shade,0,10,3.6f,1,Pine);
            End(shade,0,10,-381.6f,-1,Claret);
            Mural(t,3.6f,1,"新　宿","SHINJUKU");
            Mural(t,-381.6f,-1,"西　口","WEST EXIT");
            Wall(shade,-5,-140,3.6f,Pine);
            Wall(shade,-5,-226,-220,Pine);
            Wall(shade,-5,-381.6f,-286,Claret);
            Wall(shade,5,-160,-3.6f,Pine);
            Wall(shade,5,-284,-200,Claret);
            Wall(shade,5,-374.4f,-344,Claret);
            for(int i=1;i<=15;i++)
            for(int s=-1;s<=1;s+=2)
            {
                float x=2.9f*s,z=-24*i;
                int trim=i<6?Pine:i<10?Slate:Claret;
                g.Box(x,1.71f,z,.703f,3.42f,.703f,i<10?0xe6dfcc:0xe6cda1,Tile);
                g.Box(x,.173f,z,.74f,.346f,.74f,0x504d45,Terrazzo);
                g.Box(x,1.428f,z,.72f,.23f,.72f,trim,Porcelain);
                g.Box(x,1.258f,z,.724f,.035f,.724f,Brass,Bright);
                g.Box(x,3.23f,z,.844f,.41f,.844f,trim,Enamel);
                g.Box(x,3.395f,z,1.283f,.102f,1.283f,0xc1bcae,Plaster);
                shade.Column(x,z,.416f);
                if((i+s)%3==0)
                {
                    g.Box(x,1.88f,z,.413f,1.161f,.734f,trim,Enamel);
                    for(int f=-1;f<=1;f+=2)
                        Label(t,"新\n宿",x,1.88f,z-f*.383f,.248f,Cream,f>0?0:180);
                }
            }
            for(int i=0;i<9;i++)
            {
                float z=-12-i*15;
                Posters(-5,z,i);
                Posters(5,z-7,i+1);
            }
            for(int i=0;i<5;i++)Posters(5,-210-15*i,i+1);
            for(int i=0;i<6;i++)Posters(-5,-296-15*i,i);
            Posters(5,-355,3);
            Posters(5,-369,2);
            for(int i=0;i<=8;i++)
                Sign(t,-5-i*46,true,i==0?"→":"↑",i==8?"←":"↑");
            Banner(t,-161,"西口地下通路","West Passage",Slate);
            Banner(t,-225,"新宿西口地下名店街","Shinjuku West Shopping Arcade",Claret);
            Banner(t,-284,"新宿西口地下街","Shinjuku West Underground Mall",Pine);
            Rail(-4.944f,-220,-140,true);
            Rail(4.944f,-200,-160,false);
            shade.Contact(-5,-180,.07f,40);
            shade.Contact(5,-180,.07f,20);
            shade.Contact(-5,-256,.06f,30);
            shade.Contact(5,-314,.06f,30);
            Bake(t,shade);
            panes.Bake("広場 • ガラス",t,default,true);
            Railway();
            Arcade(-124,-256,-90,0);
            Arcade(-114,-314,90,1);
        }

        void Rail(float x,float a,float b,bool glazing)
        {
            float z=(a+b)/2,d=b-a;
            g.Box(x,.074f,z,.11f,.148f,d,Slate,Steel);
            g.Box(x,1.04f,z,.09f,.075f,d,Nickel,Bright);
            g.Box(x,1.113f,z,.11f,.08f,d,Walnut,Timber);
            int count=Mathf.RoundToInt(d/1.6f);
            for(int j=0;j<=count;j++)
            {
                float p=a+j*1.6f;
                g.Box(x,.563f,p,.068f,1.08f,.068f,Ink,Steel);
                g.Box(x,.162f,p,.114f,.11f,.108f,Nickel,Bright);
                if(j==count)break;
                if(glazing)panes.Box(x,.578f,p+.8f,.016f,.832f,1.525f,White);
                else for(int k=1;k<10;k++)g.Box(x,.58f,p+.16f*k,.026f,.862f,.026f,Ink,Steel);
            }
        }

        void Booth(OtemachiShadows shade,float x,float z,int colour)
        {
            g.Box(x,.072f,z,.367f,.144f,1.17f,0x46433f,Steel);
            g.Box(x,.497f,z,.338f,.766f,1.125f,colour,Enamel);
            g.Box(x,.873f,z,.354f,.063f,1.167f,Nickel,Bright);
            g.Box(x,.94f,z,.364f,.076f,1.172f,Walnut,Timber);
            g.Box(x,.983f,z,.277f,.012f,.526f,0x333f35,Vinyl);
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(x,.493f,z+s*.565f,.274f,.602f,.029f,Aluminium,Steel);
                g.Box(x,.647f,z+s*.582f,.168f,.042f,.012f,Black,Steel);
                g.Box(x,1.003f,z+s*.433f,.226f,.052f,.154f,Brass,Bright);
                g.Box(x,1.03f,z+s*.433f,.179f,.01f,.105f,Ink,Enamel);
            }
            shade.Contact(x,z,.192f,.595f,.96f);
        }

        void Railway()
        {
            var t=Room("東都鉄道 • 西口",-114,0,-180,90);
            var shade=Shell(20,0,7,0xb6aa96,Slate);
            Wall(shade,-20,0,7,Pine);
            Wall(shade,20,0,7,Pine);
            End(shade,0,40,7,1,Slate);
            for(int j=-4;j<=4;j++)
            {
                g.Box(4*j,3.25f,3.2f,.232f,.3f,6.4f,Aluminium,Steel);
                g.Box(4*j,3.077f,3.2f,.156f,.057f,5.72f,Cream,Lamp);
            }
            for(int j=-8;j<=8;j++)
            {
                float x=j*1.0625f;
                Booth(shade,x,2.25f,Pine);
                if(j%2==0)g.Box(x,2.035f,2.25f,.056f,2.77f,.059f,Nickel,Bright);
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=14.5f*s;
                g.Box(x,1.61f,1.98f,11,3.22f,.288f,Pine,Porcelain);
                g.Box(x,1.622f,1.799f,10.62f,1.381f,.112f,Black,GlassBlack);
                g.Box(x,.936f,1.607f,10.74f,.094f,.617f,Walnut,Timber);
                for(int k=-4;k<=4;k++)
                {
                    g.Box(x+k*1.16f,1.619f,1.745f,.058f,1.42f,.134f,Brass,Bright);
                    if(k<4)g.Box(x+(k+.5f)*1.16f,1.083f,1.705f,.39f,.2f,.056f,Pearl,Backlit);
                }
                Label(t,"きっぷうりば    Tickets",x,2.656f,1.81f,.312f,Cream);
                g.Box(6.32f*s,1.62f,6.88f,3.82f,2.84f,.31f,Slate,Steel);
                g.Box(6.32f*s,1.699f,6.688f,3.52f,2.35f,.103f,Cream,Poster+(s+1));
            }
            g.Box(0,2.753f,2,18.2f,1.022f,.434f,Ink,Enamel);
            g.Box(0,2.742f,1.764f,18.08f,.889f,.052f,Cream,Backlit);
            g.Box(-6.3f,2.746f,1.726f,.239f,.639f,.044f,0x73a334,Enamel);
            g.Box(4.34f,2.746f,1.726f,.239f,.639f,.044f,0xe57324,Enamel);
            Label(t,"東都鉄道　 新宿駅　 西口",0,2.86f,1.687f,.383f,Ink,0,7);
            Label(t,"SHINJUKU STATION     WEST EXIT",0,2.431f,1.687f,.18f,Ink);
            Label(t,"山手線",-5.21f,2.742f,1.687f,.37f,Ink);
            Label(t,"中央線",5.43f,2.742f,1.687f,.37f,Ink);
            Bake(t,shade);
        }

        // Six-metre shopfronts. The public passage stops in front of the
        // glazing. Display case interiors have real depth when seen in motion.
        void Arcade(float x,float z,float yaw,int row)
        {
            string[] names=row==0?
                new[]{"喫茶　あかね","千鳥書房","花の小径","珈琲　はるか","紅葉堂","西口生花店","甘味　春風","新宿文庫","緑苑","茶房　しずく"}:
                new[]{"洋菓子　すみれ","西口書房","花と緑","喫茶　こだま","旅の本","青葉園","純喫茶　白鳥","文具　つばめ","花の森","洋菓子　月光"};
            int[] colours={Claret,Slate,Pine,0x884729,0x2b4764,0x596438};
            int[] goods={0x986843,0xe2c578,0x487473,0xe1976a,0x985b5d,0xf3e4c7};
            var t=Room(row==0?"新宿西口地下名店街":"新宿西口地下街",x,0,z,yaw);
            for(int i=0;i<10;i++)
            {
                float a=-27+i*6;
                int tint=colours[(i+row*3)%6];
                g.Box(a,Top/2,1.07f,6,Top,.126f,0x70412d,Timber);
                g.Box(a,2.916f,.423f,6,1.008f,.978f,tint,Enamel);
                g.Box(a,2.871f,-.082f,5.88f,.763f,.056f,Brass,Bright);
                g.Box(a,2.871f,-.119f,5.787f,.685f,.036f,tint,Enamel);
                Label(t,names[i],a,2.877f,-.152f,.332f,Cream,0,6);
                g.Box(a,2.377f,.248f,5.776f,.059f,.119f,0xffe7b8,Lamp);
                g.Box(a,.243f,.474f,6,.486f,1.019f,tint,Porcelain);
                g.Box(a,.501f,.474f,6,.058f,1.042f,Brass,Bright);
                g.Box(a-2.106f,1.217f,.012f,1.509f,2.434f,.156f,Walnut,Timber);
                g.Box(a-2.106f,1.377f,-.079f,1.247f,1.847f,.037f,Black,GlassBlack);
                g.Box(a-1.653f,1.043f,-.13f,.044f,.396f,.056f,Brass,Bright);
                g.Box(a-2.106f,1.625f,-.115f,.673f,.271f,.04f,Cream,Enamel);
                Label(t,"営業中",a-2.106f,1.625f,-.153f,.126f,tint);
                panes.Box(a+.769f,1.434f,.019f,4.222f,1.908f,.018f,White);
                for(int j=0;j<=2;j++)
                    g.Box(a-1.34f+j*2.141f,1.447f,.037f,.056f,1.975f,.071f,Brass,Bright);
                for(int s=-1;s<=1;s+=2)
                    g.Box(a+2.928f*s,1.208f,.479f,.143f,2.416f,1.142f,Walnut,Timber);
                for(int j=0;j<3;j++)
                {
                    float y=.645f+j*.541f;
                    g.Box(a+.766f,y-.051f,.482f,4.163f,.085f,.676f,Walnut,Timber);
                    g.Box(a+.766f,y-.035f,.142f,4.172f,.034f,.034f,Brass,Bright);
                    int count=i%3==1?17:6;
                    for(int k=0;k<count;k++)
                    {
                        float u=a-1.244f+(k+.5f)*4/count;
                        int col=goods[(k*5+j+2*i)%goods.Length];
                        if(i%3==1)
                        {
                            float h=.239f+.034f*((k+j*2+i)%6);
                            g.Box(u,y+h/2,.348f,.213f,h,.071f,col,Cloth);
                            g.Box(u,y+h*.71f,.302f,.148f,.064f,.019f,Cream,Enamel);
                        }
                        else if(i%3==2)
                        {
                            g.Rod(new(u,y,.431f),new(u,y+.22f,.431f),.085f,col,Enamel,7,.126f);
                            g.Oval(u,y+.283f,.431f,.173f,.117f,.143f,0x60804d,Leaf,6);
                            g.Oval(u-.044f,y+.388f,.35f,.074f,.058f,.067f,k%2==0?0xf0a079:0xf2dfab,Cloth,6);
                        }
                        else
                        {
                            g.Rod(new(u,y,.42f),new(u,y+.032f,.42f),.219f,Cream,Porcelain,9);
                            g.Rod(new(u,y+.033f,.42f),new(u,y+.207f,.42f),.159f,col,Enamel,9);
                            g.Rod(new(u,y+.209f,.42f),new(u,y+.24f,.42f),.166f,White,Porcelain,9);
                            g.Oval(u+.048f,y+.273f,.42f,.047f,.055f,.047f,Red,Enamel,5);
                        }
                    }
                }
            }
            g.Bake("商店 • 飾り窓",t);
            panes.Bake("ショーウインドー",t,default,true);
        }

        void SouthLink()
        {
            var t=Room("新宿線 • 連絡通路",-114,0,-378,90);
            var shade=Shell(3.6f,0,28.6f,0xc4bab0,Slate);
            Wall(shade,-3.6f,0,28.6f,Slate);
            Wall(shade,3.6f,0,21.4f,Slate);
            End(shade,0,7.2f,28.6f,1,Slate);
            Mural(t,28.6f,1,"新宿線","SHINJUKU LINE");
            Posters(-3.6f,8,2);
            Posters(3.6f,14,1);
            Sign(t,5,false,"↑","→");
            Sign(t,19,false,"→","↑");
            Bake(t,shade);

            t=Room("新宿線 • 改札口",-89,0,-381.6f,180);
            shade=Shell(3.6f,0,11.4f,0xbab9b0,Slate);
            for(int s=-1;s<=1;s+=2)Wall(shade,3.6f*s,0,11.4f,Jade,0xe1e6e5);
            for(int k=-2;k<=2;k++)Booth(shade,1.175f*k,8.4f,Slate);
            Sign(t,2,false,"↑","←");
            Banner(t,8.4f,"京央市電　新宿線","Shinjuku Line   •   Higashi-ōjima",Slate);
            Bake(t,shade);
        }

        void Descent()
        {
            // Local +Z runs south. Local +X points west. The up escalator
            // and its dividing balustrade occupy x=.94 .. 3.6 in this frame.
            for(int flight=0;flight<3;flight++)
            {
                float start=14*flight;
                float run=flight==2?12:14;
                float mid=(start+run*.5f)*.45f;
                var segment=Room("階段 "+(flight+1),-89,-mid,-393-start,180);
                float Level(float z)=>mid-(start+z)*.45f;
                float Tread(float z)=>mid-6*flight-Mathf.Min(6,z*.5f);
                for(int s=-1;s<=1;s+=2)
                {
                    void Strip(float h,float depth,float inset,int tint,int material)
                    {
                        float x=s*(3.6f-inset);
                        Vector3 a=new(x,Level(0)+h,0),b=a+Vector3.up*depth;
                        Vector3 d=new(x,Level(run)+h,run),c=d+Vector3.up*depth;
                        if(s<0)g.Face(a,b,c,d,tint,material);
                        else g.Face(d,c,b,a,tint,material);
                    }
                    Strip(-1.08f,Top+1.09f,0,0xe2e6df,Tile);
                    Strip(2.645f,.158f,.016f,Jade,Porcelain);
                    Strip(2.846f,.038f,.019f,Slate,Steel);
                    int lights=flight==2?5:6;
                    float pitch=run/lights;
                    for(int j=0;j<lights;j++)
                    {
                        float p=(j+.5f)*pitch;
                        float x=s*2.51f,y=Level(p)+Top-.103f;
                        g.Box(x,y,p,.417f,.153f,pitch*1.05f,Nickel,Steel,24.228f);
                        g.Box(x,y-.093f,p,.289f,.073f,pitch,White,Lamp,24.228f);
                    }
                }
                g.Face(new(-3.6f,Level(0)+Top,0),new(3.6f,Level(0)+Top,0),
                       new(3.6f,Level(run)+Top,run),new(-3.6f,Level(run)+Top,run),Pearl,Soffit);
                for(int k=0;k<36;k++)
                {
                    float z=(k+.5f)/3,y=Tread(z);
                    g.Box(-1.33f,y-.16f,z,4.54f,.32f,1f/3,0xb4b0a3,Terrazzo);
                    g.Box(-1.33f,y+.005f,z+.096f,4.54f,.012f,.092f,0x3c403f,Grip);
                    g.Box(-1.33f,y-.012f,z+.158f,4.54f,.043f,.032f,Nickel,Bright);
                }
                if(run>12)g.Box(-1.33f,Tread(12)-.11f,13,4.54f,.22f,2,0xbfb9ac,Terrazzo);
                for(int k=0;k<=7;k++)
                {
                    float z=12*k/7f,y=Tread(z)+.785f;
                    g.Box(-3.52f,y,z,.16f,.045f,.053f,Nickel,Bright);
                    g.Box(-3.454f,y+.065f,z,.034f,.141f,.042f,Nickel,Steel);
                }
                void RailSegment(float a,float b)
                {
                    g.Rod(new(-3.454f,Tread(a)+.931f,a),new(-3.454f,Tread(b)+.931f,b),.039f,Walnut,Timber,10);
                    g.Rod(new(-3.57f,Tread(a)+.081f,a),new(-3.57f,Tread(b)+.081f,b),.074f,Slate,Steel);
                }
                RailSegment(0,12);
                if(run>12)RailSegment(12,14);
                g.Box(-3.57f,Tread(11)+1.554f,11,.052f,.612f,1.072f,Slate,Enamel);
                Label(segment,"B"+(flight+2),-3.526f,Tread(11)+1.554f,11,.355f,White,-90);
                g.Bake("階段 • 36段",segment);
            }

            var t=Room("地下四階 • 踊り場",-89,-18,-433,180);
            var shade=Shell(3.6f,0,4.4f,0xbdbdb2,Slate);
            for(int s=-1;s<=1;s+=2)Wall(shade,3.6f*s,0,4.4f,Jade,0xe1e6e5);
            Sign(t,2.8f,false,"→","↑");
            Bake(t,shade);

            t=Room("地下四階 • 新宿線",-110,-18,-443,90);
            shade=Shell(5.6f,0,24.6f,0xbdbdb2,Slate);
            Lintel(11.2f,.12f,Slate);
            Wall(shade,-5.6f,0,17.4f,Jade,0xe1e6e5);
            Wall(shade,5.6f,0,24.6f,Jade,0xe1e6e5);
            End(shade,0,11.2f,24.6f,1,Slate);
            Mural(t,24.6f,1,"西口地下通路","WEST PASSAGE");
            Posters(-5.6f,7,1);
            Posters(5.6f,9,2);
            Sign(t,14,true,"←","↑");
            Bake(t,shade);
        }
    }
}
