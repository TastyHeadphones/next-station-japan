using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    public sealed partial class Station
    {
        readonly Geometry g = new();
        readonly Transform root;
        readonly int accent, id;
        readonly Transform[] paddles = new Transform[2];
        public static readonly int[] Colours = { 0x008587, 0xb86439, 0x307bb0 };

        public Station(Transform parent,int index)
        {
            id = index; accent = Colours[id];
            root = Root("S0"+(id+1)+" • "+Line.Names[id],parent,new(0,0,Line.Stops[id]));
            g.Box(-5.36f,-.703f,0,7.55f,1.124f,49,0x909693,Stone);
            
            g.Box(-5.355f,-.071f,0,7.58f,.142f,49.1f,0xb8b6ac,Stone);
            for (int z=-24;z<=24;z++)
            {
                g.Box(-5.4f,.002f,z-.49f,7.49f,.003f,.016f,0x858987);
                g.Box(-1.793f,.003f,z,.401f,.016f,.975f,0xd6d3c5,Stone);
                g.Box(-2.416f,.006f,z,.38f,.026f,.978f,0xf4ae2c);
                for (int j=0;j<6;j++)
                    g.Box(-2.566f+.06f*j,.023f,z,.027f,.014f,.921f,0xffcf44);
                if(z%6==0)
                {
                    g.Box(-2.936f,.014f,z,.35f,.025f,1.66f,accent);
                    for(int s=-1;s<=1;s+=2)
                        g.Box(-3.56f,.008f,z+s*.82f,1.42f,.009f,.058f,White);
                }
            }
            for(int i=0;i<6;i++) g.Box(-3.14f-i,.002f,0,.015f,.003f,49,0x858987);
            g.Box(-2.048f,.008f,0,.092f,.011f,49,White);
            g.Box(-1.937f,.014f,0,.026f,.013f,49,Coral);
            for(int side=-1;side<=1;side+=2)
            {
                g.Box(-5.35f,.53f,side*24.41f,7.52f,1.05f,.091f,Chrome,Metal);
                g.Box(-9.067f,.535f,side*16.63f,.12f,1.08f,15.7f,0xc5cacc,Stone);
                for(int i=0;i<13;i++) g.Box(-9.045f,1.098f,side*(9+i*1.25f),.091f,2.2f,.081f,Dark,Metal);
                g.Box(-9.05f,2.183f,side*16.6f,.115f,.081f,15.4f,Dark);
                Bench(-7.3f,side*12);
                Vending(-7.45f,side*17);
                PlatformBoard(-7.55f,side*20.5f,-90);
                PlatformBoard(-8.69f,side*4.97f,-90);
            }
            g.Bake("Platform 1 • edges, paving and furniture",root);
            Canopy();
            Concourse();
            Landmarks();
        }

        void PlatformBoard(float x,float z,float yaw)
        {
            for(int j=-1;j<=1;j+=2) g.Box(x,.963f,z+j*1.27f,.085f,1.926f,.089f,Ink);
            g.Box(x,1.797f,z,.155f,1.224f,2.994f,Ink);
            g.Box(x+.017f,1.796f,z,.157f,1.145f,2.915f,White,Lamp);
            g.Box(x+.099f,1.459f,z,.012f,.099f,2.9f,accent);
            Label(root,Line.Kanji[id],x+.113f,2.04f,z,.375f,Ink,yaw);
            Label(root,Line.Names[id],x+.114f,1.715f,z,.192f,Ink,yaw);
            Label(root,"S0"+(id+1),x+.116f,2.025f,z+1.056f,.196f,accent,yaw);
            Label(root,id==0?"川森  →":id==1?"←  朝凪                 茜浜  →":"←  川森",x+.116f,1.304f,z,.146f,Ink,yaw);
        }

        void Canopy()
        {
            int timber=id==1 ? 0x8d5a44 : 0x63747c;
            float span = id == 0 ? 30 : 20;
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(-5.53f+s*1.936f,3.881f,0,4.02f,.138f,span,0xccd3cc,Metal,roll:s*7);
                g.Box(-5.54f+s*3.89f,4.09f,0,.137f,.252f,span,accent,Metal);
                g.Box(-5.53f+s*1.567f,3.52f,0,.099f,.228f,span,timber,Metal);
                for(int i=0;i<4;i++)
                    g.Box(-5.53f+s*(.5f+i),3.61f+i*.121f,0,.082f,.092f,span,0x66777b,Metal);
                for(int j=-2;j<=2;j++) g.Box(-5.53f+s*1.56f,3.38f,j*4,.163f,.065f,2.73f,White,Lamp);
            }
            for(int i=-3;i<3;i++)
            {
                float z=i*6+3;
                if(Mathf.Abs(z)>span/2) continue;
                g.Box(-5.65f,1.72f,z,.253f,3.52f,.25f,timber,Metal);
                g.Box(-5.65f,.27f,z,.422f,.54f,.422f,0x91928c,Stone);
                g.Box(-5.65f,1.59f,z,.269f,.804f,.269f,White);
                g.Box(-5.65f,1.211f,z,.276f,.065f,.276f,accent);
                Label(root,string.Join("\n",Line.Kanji[id].ToCharArray()),-5.506f,1.575f,z,.144f,Ink,-90);
                for(int s=-1;s<=1;s+=2)
                {
                    g.Box(-5.585f+s*1.921f,3.672f,z,3.918f,.197f,.178f,timber,Metal,roll:s*7);
                    g.Box(-5.592f+s*1.22f,3.059f,z,2.712f,.126f,.14f,timber,Metal,roll:s*26);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                float z=s*(span/2-(id==2?5.05f:3.45f));
                for(int j=-1;j<=1;j+=2) g.Box(-4.035f+j*.94f,3.232f,z,.043f,.62f,.066f,Ink);
                g.Box(-4.03f,2.761f,z,2.524f,.693f,.151f,Ink);
                g.Box(-4.03f,2.469f,z,2.49f,.081f,.16f,accent,Lamp);
                float yaw=s>0?180:0;
                Label(root,"1", -4.03f+s*.941f,2.816f,z+s*.085f,.433f,White,yaw);
                Label(root,id==2?"朝凪 方面":"茜浜 方面",-4.03f-s*.3f,2.90f,z+s*.086f,.197f,White,yaw);
                Label(root,id==2?"for Asanagi":"for Akanehama",-4.03f-s*.30f,2.661f,z+s*.086f,.129f,0x9ae6d6,yaw);
            }
            g.Bake("Butterfly canopy and platform numbers",root);
        }

        void Concourse()
        {
            int wall = id==1 ? 0xb78261 : id==2 ? 0xe0ddd1 : 0x9caeb4;
            g.Box(-18.94f,-.627f,0,20.14f,1.25f,17.85f,0xbfbbae,Stone);
            for(int i=-8;i<=8;i++) g.Box(-18.9f,.001f,i,20,.003f,.019f,0x909693);
            for(int i=10;i<=28;i++) g.Box(-i,.001f,0,.014f,.003f,17.68f,0x909693);
            g.Box(-15.296f,3.898f,0,12.72f,.306f,18.56f,wall);
            g.Box(-21.596f,3.797f,0,.161f,.536f,18.56f,accent);
            for (int j=-3;j<=3;j++)
            {
                g.Box(-15.3f,3.675f,j*2.88f,12.331f,.176f,.28f,0x737775,Metal);
                g.Box(-15.3f,3.569f,j*2.88f,7,.057f,.126f,White,Lamp);
            }
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(-9.36f,1.803f,s*6,.342f,3.628f,6.05f,wall);
                g.Box(-9.36f,1.133f,s*2.4f,.227f,2.275f,1.51f,Glass,Window);
                g.Box(-15.24f,1.852f,s*8.79f,12.17f,3.775f,.232f,wall);
                g.Box(-15.24f,1.789f,s*8.647f,10.76f,1.961f,.089f,Dark,Window);
                for(int i=0;i<8;i++) g.Box(-10.2f-i*1.45f,1.8f,s*8.56f,.115f,2.076f,.115f,wall);
                g.Box(-21.08f,1.885f,s*4.13f,.459f,3.776f,.474f,wall);
                g.Box(-21.08f,1.225f,s*4.13f,.487f,.286f,.49f,accent);
                g.Box(-25.18f,.346f,s*8.69f,7.854f,.692f,.21f,wall);
                g.Box(-9.65f,.487f,s*.812f,1.896f,.975f,.418f,0xa1acb2,Metal);
                g.Box(-9.65f,.99f,s*.812f,1.936f,.08f,.434f,Ink);
                g.Box(-9.65f,.79f,s*.812f,1.938f,.267f,.438f,accent,Metal);
                g.Box(-10.312f,1.039f,s*.812f,.416f,.043f,.351f,0x58fdda,Lamp);
                g.Box(-10.627f,.53f,s*.812f,.027f,.27f,.301f,Ink);
                Label(root,"↑",-10.65f,.529f,s*.812f,.248f,0x59ffca,90);
                var leaf = new Geometry();
                leaf.Box(0,.54f,0,.087f,.592f,.59f,Coral);
                paddles[(s+1)/2]=leaf.Bake("IC gate",root,new(-9.5f,0,s*.312f));
            }
            g.Box(-28.93f,.39f,0,.22f,.803f,17.59f,wall);
            g.Box(-16.97f,.011f,0,14.95f,.012f,.371f,Yellow);
            g.Box(-9.5f,2.79f,0,.222f,.85f,5.837f,Ink);
            g.Box(-9.5f,2.41f,0,.237f,.09f,5.837f,accent,Lamp);
            Label(root,"↑   1    潮彩線     Shiosai Line",-9.629f,2.821f,0,.333f,White,90);
            Label(root,"↑   出口    Exit",-9.371f,2.821f,0,.381f,Yellow,-90);
            Label(root,Line.Kanji[id]+"駅     "+Line.Names[id],-21.702f,3.82f,0,.403f,White,90);
            g.Box(-14.5f,1.264f,-3.415f,4.558f,2.546f,.363f,Ink);
            g.Box(-14.5f,2.247f,-3.187f,4.542f,.516f,.158f,accent,Lamp);
            Label(root,"きっぷ    Tickets",-14.5f,2.238f,-3.083f,.329f,White,180);
            for(int i=-1;i<=1;i++)
            {
                float x = -14.5f+i*1.433f;
                g.Box(x,.951f,-3.077f,1.38f,1.919f,.406f,0xd5dedb,Cabin);
                g.Box(x,1.413f,-2.864f,1.182f,.805f,.097f,0x253e43);
                g.Box(x,1.448f,-2.803f,1.004f,.561f,.045f,0xcff6ea,Lamp);
                Label(root,"一日券    ¥420",x,1.557f,-2.77f,.136f,Ink,180);
                for(int k=-1;k<=1;k++) g.Box(x+k*.296f,1.322f,-2.765f,.254f,.185f,.041f,k==0?Coral:Teal,Lamp);
                g.Box(x,.918f,-2.713f,1.272f,.105f,.365f,accent);
                g.Box(x,.661f,-2.846f,.981f,.186f,.098f,Ink);
                g.Box(x,.668f,-2.786f,.534f,.033f,.022f,0x55eaba,Lamp);
            }
            g.Box(-13.5f,1.332f,6.1f,4.74f,2.665f,1.274f,wall);
            g.Box(-13.5f,1.606f,5.447f,4.1f,1.293f,.073f,Glass,Window);
            g.Box(-13.5f,2.412f,5.446f,4.56f,.428f,.107f,0x974b41);
            Label(root,"喫茶   •   珈琲とパン",-13.5f,2.417f,5.371f,.24f);
            g.Box(-6.6f,.474f,8,.667f,.957f,.63f,0xaf5038);
            g.Box(-6.6f,.989f,8,.754f,.076f,.726f,White);
            g.Rod(new(-6.6f,1.03f,8),new(-6.6f,1.283f,8),.108f,Coral);
            g.Box(-6.6f,1.373f,8.311f,.692f,.846f,.066f,Coral);
            Label(root,"記念\nSTAMP",-6.6f,1.499f,8.258f,.166f);
            g.Bake("Ticket hall and stamp desk",root);
        }

        void Bench(float x,float z)
        {
            for(int j=-2;j<=2;j++)
            {
                g.Box(x,.469f,z+j*.67f,.591f,.076f,.62f,accent);
                g.Box(x-.289f,.766f,z+j*.67f,.084f,.607f,.619f,accent,roll:9);
                g.Box(x,.216f,z+j*.67f,.095f,.44f,.096f,Chrome,Metal);
            }
        }

        void Vending(float x,float z)
        {
            for(int i=-1;i<=1;i+=2)
            {
                float a=z+i*.612f;
                g.Box(x,.939f,a,.723f,1.88f,1.195f,i<0?0xbd3931:0x34789d,Metal);
                g.Box(x+.37f,1.331f,a,.034f,.83f,1.095f,White,Lamp);
                for(int k=0;k<3;k++)
                for(int h=-4;h<=4;h++)
                {
                    int c = new[]{0xd45b33,0x327e9c,0x4b8e70,0xe3b855}[(k+h+4)%4];
                    g.Box(x+.397f,1.111f+k*.239f,a+h*.114f,.046f,.154f,.082f,c,Cabin);
                    g.Box(x+.397f,1.01f+k*.239f,a+h*.114f,.049f,.028f,.068f,BlueBlack);
                }
                g.Box(x+.362f,.303f,a,.047f,.217f,.864f,Ink);
                Label(root,i<0?"サイダー":"凪の水",x+.383f,.705f,a,.142f,White,-90);
            }
        }
        const int BlueBlack=0x235366;
        public void OpenGate(bool open)
        {
            for (int i=0;i<2;i++)
                paddles[i].localPosition = new(-9.5f,0,(2*i-1)*(open ? .802f:.312f));
        }
    }
}
