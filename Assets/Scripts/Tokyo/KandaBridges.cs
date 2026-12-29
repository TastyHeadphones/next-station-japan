using UnityEngine;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    // X runs south from the university bank across the river, then the railway.
    // The two bridge meshes keep their own Z origin for texturing and culling.
    internal static class KandaBridges
    {
        const float Centre=-36.5f, Spring=18.15f, North=-55, South=18;
        const int Mortar=0xb9b3a4, Coping=0xd3cbb9, Underside=0x696960, Joint=0x464b46,
            Green=0x477e70, Flange=0x619382, Web=0x345e55, Patina=0x37504c;

        public static void Build(Transform root,Material skin)
        {
            var g=new ShowaMesh(skin);
            Deck(g,true);
            Hijiri(g);
            g.Bake("聖橋 • 1927",root,new(0,0,123.5f));
            Deck(g,false);
            Ochanomizu(g);
            g.Bake("お茶の水橋 • 1931",root,new(0,0,-122));
        }

        // Extrude a slice of a curved member. Adjacent slices share their end
        // profiles. Give soffits and inward edges their own bounced-light tint.
        static void Slice(ShowaMesh g,float x0,float x1,float low0,float low1,float high0,float high1,
            float z,float width,int colour,int under,int finish)
        {
            float face=z+width*.5f;
            Vector3 a=new(x0,low0,face),b=new(x1,low1,face);
            Vector3 c=new(x1,high1,face),d=new(x0,high0,face);
            var back=Vector3.back*width;
            g.Face(a,b,c,d,colour,finish);
            g.Face(b+back,a+back,d+back,c+back,colour,finish);
            g.Face(a,a+back,b+back,b,under,finish);
            g.Face(d,c,c+back,d+back,colour,finish);
        }

        static void Deck(ShowaMesh g,bool east)
        {
            int trim=east?Coping:0xaca496;
            g.Box(-18.5f,7.57f,0,73,.62f,21.94f,east?Mortar:0x978f80,Cement);
            g.Box(-18.5f,7.94f,0,73,.12f,22,0x555659,Cement);
            for(int s=-1;s<=1;s+=2)
            {
                float end=s<0?North:South;
                float x0=s<0?end-1.8f:end;
                Slice(g,x0,x0+1.8f,7.64f,7.64f,s<0?7.71f:8,s<0?8:7.71f,0,22,0x555659,Underside,Cement);
                float kerb=east?7.6f:8.3f;
                g.Box(-18.5f,8.071f,s*(11+kerb)*.5f,73,.142f,11-kerb,0xa39d90,Cement);
                g.Box(-18.5f,8.077f,s*kerb,73,.154f,.17f,trim,Plaster);
                g.Box(-18.5f,8.004f,s*(kerb-.23f),73,.009f,.13f,0xcfc7ab,Enamel);
                g.Box(-18.5f,7.86f,11*s,73,.23f,.17f,trim,Plaster);
                g.Box(-18.5f,7.66f,10.992f*s,73,.15f,.093f,Underside,Cement);
                g.Box(-18.5f,8.193f,s*10.81f,73,.18f,.355f,trim,Plaster);
                for(int i=0;i<9;i++)
                {
                    float x=North+4.4f+i*8;
                    g.Box(x,8.007f,s*3.64f,3.6f,.014f,.105f,0xece2c6,Plaster);
                    g.Box(x,7.24f,s*10.64f,.32f,.25f,.31f,0x76756b,Cement);
                    g.Box(x,7.098f,s*10.64f,.17f,.045f,.166f,Joint,Steel);
                }
                // Expansion joints and the pair of contrasting end stones.
                g.Box(end-s*.25f,8.006f,0,.086f,.012f,kerb*2-.2f,Joint,Steel);
                for(int a=-1;a<=1;a+=2)
                {
                    float x=end-s*.48f,z=a*10.6f;
                    g.Box(x,8.76f,z,.94f,1.29f,.79f,0xa19885,Cement);
                    for(int k=0;k<4;k++)g.Box(x,8.28f+k*.322f,z,1,.308f,.86f,trim,Cement);
                    g.Box(x,9.58f,z,1.09f,.119f,.95f,trim,Plaster);
                    g.Box(x+s*.512f,8.91f,z,.052f,.35f,.52f,Patina,Steel);
                }
                Railing(g,s,east);
                for(int i=0;i<4;i++)Lantern(g,North+4.4f+i*21.4f,s*(kerb+.32f),s,east);
            }
            g.Box(-18.5f,8.007f,0,73,.014f,.132f,0xdba967,Enamel);
        }

        static void Railing(ShowaMesh g,int s,bool east)
        {
            float z=s*10.81f;
            int colour=east?0xc9c2ae:Patina;
            int bays=east?24:28;
            float pitch=71.4f/bays;
            for(int j=0;j<3;j++)
                g.Box(-18.5f,8.43f+j*.324f,z,71.4f,j==2?.128f:.077f,
                    j==2?.19f:.092f,j==2&&east?Coping:colour,east?Plaster:Steel);
            for(int i=0;i<=bays;i++)
            {
                float x=North+.8f+i*pitch;
                if(east || i%4==0)
                {
                    g.Box(x,8.72f,z,.34f,.92f,.32f,Mortar,Plaster);
                    g.Box(x,9.157f,z,.453f,.116f,.395f,Coping,Plaster);
                    g.Box(x,8.35f,z,.474f,.21f,.36f,0xa59d8d,Cement);
                }
                else g.Box(x,8.697f,z,.1f,.86f,.134f,Patina,Steel);
                if(i==bays)continue;
                if(east)
                {
                    g.Box(x+pitch*.5f,8.704f,z,.098f,.88f,.122f,Mortar,Plaster);
                    continue;
                }
                for(int j=1;j<8;j++)
                    g.Box(x+pitch*j/8,8.714f,z,.037f,.796f,.052f,Green,Steel);
                g.Box(x+pitch*.5f,8.576f,z,.403f,.37f,.065f,Patina,Steel,roll:45);
                g.Box(x+pitch*.5f,8.576f,z,.231f,.231f,.07f,Flange,Enamel,roll:45);
            }
        }

        static void Lantern(ShowaMesh g,float x,float z,int side,bool east)
        {
            int col=east?0x55574e:Patina;
            g.Rod(new(x,8.14f,z),new(x,8.86f,z),.174f,col,Steel,8,.131f);
            g.Rod(new(x,8.86f,z),new(x,13.63f,z),.095f,col,Steel,8,.054f);
            g.Box(x,8.204f,z,.39f,.124f,.39f,col,Steel);
            g.Rod(new(x,13.61f,z),new(x,14.19f,z-side*.33f),.055f,col,Steel,6);
            g.Rod(new(x,14.19f,z-side*.33f),new(x,14.37f,z-side*1.57f),.055f,col,Steel,6);
            g.Box(x,14.32f,z-side*1.79f,.391f,.153f,.94f,0x777a72,Steel);
            g.Oval(x,14.234f,z-side*1.83f,.17f,.105f,.401f,0x958358,Geometry.Lamp,8);
        }

        // Cast ribs above the 36.3 m river opening. Two concentric arcs make a
        // deep springing and a relatively thin crown. All spandrels are open.
        static float Intrados(float u)=>5.62f-18.75f+Mathf.Sqrt(18.75f*18.75f-u*u);
        static float Extrados(float u)=>7.14f-20.27f+Mathf.Sqrt(20.27f*20.27f-u*u);

        static void Hijiri(ShowaMesh g)
        {
            const int steps=48;
            float limit=Mathf.Asin(Spring/18.75f);
            for(int rib=0;rib<6;rib++)
            {
                float z=(rib-2.5f)*3.92f;
                bool edge=rib==0 || rib==5;
                float width=edge?1.4f:1.23f;
                int colour=edge?Mortar:0x999889;
                for(int j=0;j<steps;j++)
                {
                    float a=18.75f*Mathf.Sin(limit*(2f*j/steps-1));
                    float b=18.75f*Mathf.Sin(limit*(2f*(j+1)/steps-1));
                    float l=Intrados(a),r=Intrados(b),t=Extrados(a),u=Extrados(b);
                    Slice(g,Centre+a,Centre+b,l,r,t,u,z,width,colour,Underside,Cement);
                    if(edge)
                    {
                        float lip=z+Mathf.Sign(z)*.742f;
                        Slice(g,Centre+a,Centre+b,l+.047f,r+.047f,l+.24f,r+.24f,lip,.1f,0x9c998e,Joint,Plaster);
                        Slice(g,Centre+a,Centre+b,t-.116f,u-.116f,t,u,lip,.12f,Coping,Underside,Plaster);
                    }
                }
                for(int j=-4;j<4;j++)
                {
                    float a=j*1.54f,b=a+1.54f;
                    Slice(g,Centre+a,Centre+b,Extrados(a)-.06f,Extrados(b)-.06f,
                        7.27f,7.27f,z,width*.83f,colour,Underside,Cement);
                }
                for(int hand=-1;hand<=1;hand+=2)Spandrels(g,z,hand,width,edge);
            }
            // Short diaphragms between ribs and wide feet at the water's edge.
            for(int i=-3;i<=3;i++)
            {
                float u=5.48f*i;
                g.Box(Centre+u,Extrados(u)-.68f,0,.53f,1.08f,19.6f,0x818173,Cement);
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=Centre+s*18.11f;
                g.Box(x,-8.09f,0,1.87f,7.94f,21.1f,0x858074,Cement);
                g.Box(x,-9.935f,0,2.27f,1.83f,21.7f,0x595c4f,Cement);
                g.Box(x,-8.94f,0,2.19f,.208f,21.44f,0x999585,Cement);
                g.Box(x,1.29f,0,.948f,12.03f,21.09f,0x969184,Cement);
                g.Box(x,5.33f,0,1.27f,.37f,21.22f,Mortar,Cement);
                for(int f=-1;f<=1;f+=2)
                {
                    float z=10.62f*f;
                    g.Box(x,1.51f,z,.767f,12.44f,.36f,Mortar,Plaster);
                    g.Box(x,7.21f,z,.99f,.7f,.486f,Coping,Plaster);
                    g.Box(x,8.18f,z,.746f,2.16f,.581f,Mortar,Plaster);
                    g.Box(x,9.29f,z,.83f,.144f,.654f,Coping,Plaster);
                }
            }
            // The railway side span has steel webs behind a mortar-clad fascia.
            for(int i=-3;i<=3;i++)
            {
                float z=i*3.4f;
                bool edge=Mathf.Abs(i)==3;
                for(int j=0;j<20;j++)
                {
                    float a=j*1.8f-18,b=a+1.8f;
                    float l=6.14f-.00225f*a*a,r=6.14f-.00225f*b*b;
                    Slice(g,a,b,l,r,7.28f,7.28f,z,edge?.74f:.12f,edge?Mortar:Joint,Joint,edge?Cement:Steel);
                    Slice(g,a,b,l-.075f,r-.075f,l+.048f,r+.048f,z,edge?.878f:.499f,
                        edge?0xaaa596:0x565753,Joint,edge?Plaster:Steel);
                }
            }
            Bracing(g,-17.55f,17.55f,3.4f,false);
            SouthBearing(g,false);
        }

        static void Spandrels(ShowaMesh g,float z,int hand,float width,bool edge)
        {
            // The narrow arches rise to rounded points in Mamoru Yamada's design.
            int colour=edge?0xb6b0a0:0x939286;
            float depth=width*.86f;
            for(int k=0;k<5;k++)
            {
                float u=6.15f+k*2.4f,x=Centre+hand*u;
                float foot=Extrados(u)-.28f;
                g.Box(x,(foot+7.32f)/2,z,.49f,7.32f-foot,depth,colour,Cement);
                float drop=Mathf.Min(4.6f,6.86f-Extrados(u+.22f));
                for(int i=0;i<8;i++)
                {
                    float a=i*.125f,b=a+.125f;
                    float x0=Centre+hand*(u+.224f+1.952f*a);
                    float x1=Centre+hand*(u+.224f+1.952f*b);
                    float y0=6.946f-drop*Mathf.Pow(Mathf.Abs(2*a-1),2.65f);
                    float y1=6.946f-drop*Mathf.Pow(Mathf.Abs(2*b-1),2.65f);
                    if(hand<0){(x0,x1)=(x1,x0);(y0,y1)=(y1,y0);}
                    Slice(g,x0,x1,y0,y1,7.28f,7.28f,z,depth,colour,Underside,Cement);
                }
            }
        }

        // The west crossing is a riveted steel frame, with seven parallel
        // longitudinal plate girders at the recorded 3.505 m pitch.
        static float WebBase(float x)
        {
            float d=Mathf.Min(Mathf.Abs(x+50.45f),Mathf.Abs(x+19.97f));
            return 6.055f-.68f*Mathf.Pow(Mathf.Clamp01(1-d/9),2);
        }

        static void Ochanomizu(ShowaMesh g)
        {
            for(int i=-3;i<=3;i++)
            {
                float z=i*3.505f;
                bool outer=Mathf.Abs(i)==3;
                for(int j=0;j<36;j++)
                {
                    float a=North+73*j/36f,b=North+73*(j+1)/36f;
                    float h=WebBase(a),k=WebBase(b);
                    Slice(g,a,b,h,k,7.28f,7.28f,z,.106f,outer?Green:Web,Joint,Steel);
                    Slice(g,a,b,h-.038f,k-.038f,h+.092f,k+.092f,z,.545f,Flange,Web,Steel);
                    if(!outer && j%2==1)continue;
                    float w=j%6==0?.184f:.085f;
                    g.Box(a,(h+7.289f)*.5f,z,w,7.18f-h,.404f,outer?Flange:Green,Steel);
                    if(outer)
                    {
                        float outZ=z+Mathf.Sign(z)*.218f;
                        for(int rivet=0;rivet<4;rivet++)
                            g.Box(a,Mathf.Lerp(h+.215f,7.08f,rivet/3f),outZ,.044f,.044f,.045f,Web,Steel,roll:45);
                    }
                }
                g.Box(-18.5f,7.181f,z,73,.169f,.522f,Green,Steel);
                if(outer)g.Box(-18.5f,7.075f,z,73,.051f,.356f,Web,Steel);
                for(int s=-1;s<=1;s+=2)
                {
                    float x=s<0?-50.45f:-19.97f;
                    float foot=x+s*1.14f;
                    // A tapered steel knee spreads into the deck. Its two
                    // flange plates continue to a pinned shoe above the river.
                    g.Box(foot,-1.43f,z,.84f,13.84f,.164f,outer?Green:Web,Steel);
                    for(int f=-1;f<=1;f+=2)
                    {
                        g.Box(foot+f*.409f,-1.43f,z,.096f,13.84f,.525f,Flange,Steel);
                        for(int j=0;j<9;j++)
                        {
                            float a0=j/9f,a1=(j+1)/9f;
                            float u=f>0?a0:a1,v=f>0?a1:a0;
                            float x0=foot+f*(.32f+u*2.85f),x1=foot+f*(.32f+v*2.85f);
                            float y0=5.51f-5.71f*Mathf.Pow(1-u,3),y1=5.51f-5.71f*Mathf.Pow(1-v,3);
                            // The station side of the south knee stays outside
                            // the railway clearance until the high-level flange.
                            if(s==1 && f==1 && x1> -17.58f)continue;
                            Slice(g,x0,x1,y0,y1,5.99f,5.99f,z,.17f,Green,Web,Steel);
                            Slice(g,x0,x1,y0-.082f,y1-.082f,y0+.041f,y1+.041f,z,.518f,Flange,Web,Steel);
                        }
                    }
                    for(int n=0;n<5;n++)
                        g.Box(foot,-7.56f+n*2.685f,z,.829f,.091f,.395f,Green,Steel);
                    g.Box(foot,-8.328f,z,1.13f,.222f,.805f,Web,Steel);
                    g.Tube(foot,-8.084f,z,.915f,.194f,0x4c514a,Steel,8);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=s<0?-51.59f:-18.83f;
                g.Box(x,-9.889f,0,1.853f,3.09f,21.85f,0x7a7361,Cement);
                g.Box(x,-8.558f,0,1.971f,.281f,21.96f,0x9b917e,Cement);
                g.Box(x,-10.416f,0,1.91f,.47f,21.94f,0x485345,Cement);
                for(int k=0;k<6;k++)
                {
                    float z=(k-2.5f)*3.505f;
                    for(int j=0;j<3;j++)
                    {
                        float y=-6.21f+j*4.26f;
                        g.Box(x,y,z,.173f,.219f,3.51f,Web,Steel);
                        g.Box(x,y+2.09f,z,.145f,.151f,5.43f,Green,Steel,pitch:(k%2==0?1:-1)*50);
                    }
                }
            }
            Bracing(g,-54.2f,17.2f,3.505f,true);
            g.Box(-54.78f,-2.22f,0,.584f,16.4f,21.85f,0x827b69,Cement);
            g.Box(-54.75f,5.83f,0,.78f,.366f,21.96f,0x9b917e,Cement);
            SouthBearing(g,true);
        }

        static void Bracing(ShowaMesh g,float x0,float x1,float pitch,bool steel)
        {
            int n=steel?12:6;
            int dark=steel?Web:0x515451,light=steel?Green:0x6a6c68;
            for(int j=0;j<=n;j++)
            {
                float x=Mathf.Lerp(x0,x1,(float)j/n);
                g.Box(x,6.894f,0,.145f,.614f,pitch*6,dark,Steel);
                g.Box(x,6.557f,0,.324f,.079f,pitch*6,light,Steel);
                if(j==n)continue;
                float step=(x1-x0)/n;
                for(int k=-3;k<3;k++)
                {
                    float yaw=Mathf.Atan2(pitch,step)*Mathf.Rad2Deg;
                    g.Box(x+step*.5f,6.483f,(k+.5f)*pitch,Mathf.Sqrt(step*step+pitch*pitch),
                        .081f,.132f,light,Steel,yaw:(k+j)%2==0?yaw:-yaw);
                }
            }
        }

        static void SouthBearing(ShowaMesh g,bool steel)
        {
            // Back wall and bearing bench stop short of the outer rail.
            int colour=steel?0x968f80:0xaaa598;
            g.Box(17.788f,1.34f,0,.534f,7.97f,21.927f,colour,Cement);
            g.Box(17.76f,5.193f,0,.639f,.285f,21.982f,0x776f60,Cement);
            for(int i=-3;i<=3;i++)
            {
                float z=i*(steel?3.505f:3.4f);
                g.Box(17.775f,steel?5.694f:5.34f,z,.496f,steel?.728f:.085f,1.02f,Joint,Steel);
                g.Box(17.697f,5.343f,z,.482f,.097f,1.16f,0x6e6860,Steel);
            }
        }
    }
}
