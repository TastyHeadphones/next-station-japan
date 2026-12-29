using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    // Riverside street level in the bridge's site coordinates. The fronts
    // follow the railway view. Individual plots and setbacks are estimates.
    internal static class KandaTown
    {
        const float StreetY=7.7f,West=-122,East=123.5f;
        const int Stonework=0xc9c1aa,Asphalt=0x535452,Verde=0x527770,Roof=0x42484a;
        static readonly int[] Walls={0xb4b0a3,0xe4dcc1,0x8c6656,0xc9bfad,0xd2cdb7,0xb1bcb7};
        static readonly int[] Awnings={0x903628,0x20566a,0x98512a,0x406452,0x74352e};
        static readonly int[] Glints={0x435960,0x35484f,0x6b7877,0x39494c,0x787e78,0x4c5e62};

        public static void Build(Transform root,Material skin,Material foliage)
        {
            var g=new ShowaMesh(skin);
            var trees=new ShowaMesh(foliage);
            var random=new System.Random(198010);
            void Section(int s,float start,float end,bool shops=false)
            {
                // Split the city into short independently culled sections.
                int count=Mathf.CeilToInt((end-start)/95);
                for(int n=0;n<count;n++)
                {
                    float a=Mathf.Lerp(start,end,n/(float)count),b=Mathf.Lerp(start,end,(n+1f)/count);
                    float edge=s<0?-55:18;
                    string name=(s<0?"Yushima":"Surugadai")+" • "+Mathf.RoundToInt(a);
                    Road(g,edge,s,a,b);
                    if(shops)Arcade(g,edge,s,a,b,random);
                    for(float z=a+10;z<b-7;z+=20)
                    {
                        float height=random.Next(7,13);
                        if(!shops)Tree(trees,edge+13*s,z,height,random.Next(4));
                        if(s<0 && z>West && z<East)Tree(trees,edge+18*s,z,height+2,random.Next(4));
                    }
                    for(float z=a+9;z<b-8;z+=16)
                    {
                        if(!shops && (s>0 || z<West))
                        {
                            float h=random.Next(4,9)*3.17f;
                            House(g,edge+16*s,s,z,h,15.4f,random);
                        }
                        // Recessed bands of offices and flats behind the street.
                        for(int j=0;j<3;j++)
                        {
                            float depth=49+47*j;
                            if(j<2 && ((s<0 && z>West) || (s>0 && z>138 && z<200)))continue;
                            float h=random.Next(4,11)*3.1f+j*3;
                            if(s>0 && z>60 && z<200)h*=.63f;
                            House(g,edge+depth*s,s,z,h,random.Next(12,17),random);
                        }
                    }
                    g.Bake(name,root);
                    if(!shops)trees.Bake(name+" • canopy",root);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                var edge=s<0?-55:18;
                float end=s<0?230:460;
                g.Box(edge+116*s,StreetY-.23f,(end-410)*.5f,232,.46f,end+410,Asphalt,Cement);
                Junction(g,edge,s,West);
                Junction(g,edge,s,East);
                g.Bake(s<0?"University approaches":"Station approaches",root);
                Section(s,-410,West-14);
                Section(s,West+14,East-14,s>0);
                Section(s,East+14,s<0?216:460);
            }
            // Lower street below the tied arch. It sits below the approach
            // to the university, behind the stepped river wall.
            const float y=1.04f;
            g.Box(-151,y-.45f,341,192,.9f,222,Asphalt,Cement);
            for(int i=0;i<9;i++)
            {
                float x=-62-19*i;
                g.Box(x,y+.01f,327,8,.017f,.22f,0xeee3c6,Grip);
                g.Box(x,y+.01f,331,8,.017f,.16f,0xdddac9,Grip);
                g.Box(x,y+.01f,318,8,.017f,.18f,0xeee3c6,Grip);
            }
            for(int t=-1;t<=1;t+=2)
            {
                float z=325+11*t;
                g.Box(-151,y+.11f,z,192,.22f,2.82f,0xbdb5a6,Cement);
                for(int i=0;i<13;i++)
                {
                    float x=-62-14*i;
                    if(Mathf.Abs(x+68)<15)continue;
                    g.Box(x,y+4,z,.158f,8,.158f,0x6d6b65,Steel);
                    g.Box(x,y+8,z-1.4f*t,.19f,.15f,3.07f,0x6d6b65,Steel);
                    g.Box(x,y+7.81f,z-2.6f*t,.58f,.23f,1.22f,0xb4aba1,Enamel);
                }
            }
            for(int i=0;i<12;i++)
            {
                float z=239+i*17;
                if(Mathf.Abs(z-325)<20)continue;
                float x=-146-Mathf.Max(0,z-365)*.64f;
                House(g,x,-1,z,random.Next(4,10)*3.21f,16.38f,random,y);
                if(z<276 || z>369)House(g,-57,-1,z,random.Next(2,5)*3.15f,16.47f,random,y);
            }
            g.Bake("Matsuzumi • lower road",root);
            Hospital(g);
            g.Bake("University • wards and clinical wings",root);
            Court(g,trees);
            g.Bake("Yushima • copper tiles",root);
            trees.Bake("Yushima • grove",root);
            Cathedral(g);
            g.Bake("Surugadai • cupola and belfry",root);
        }

        static void Tree(ShowaMesh trees,float x,float z,float height,int species)
        {
            Vector3 c=new(x,StreetY+.08f,z);
            var up=Vector3.up*height;
            for(int n=-1;n<=1;n++)
            {
                float angle=n*1.0472f+.22f*Mathf.Sin(z);
                Vector3 v=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*height*.485f;
                trees.Face(c-v,c-v+up,c+v+up,c+v,n==0?0xeeeeee:0xbdbdbd,species);
            }
        }

        static void Junction(ShowaMesh g,float edge,int s,float z)
        {
            // The bridge ramps occupy the first 1.8 m. Keep an uninterrupted
            // 28 m opening right through both street fronts at each end.
            for(int k=-1;k<=1;k+=2)
            {
                for(int i=0;i<10;i++)
                    g.Box(edge+s*(3.2f+i*.78f),StreetY+.009f,z+k*11.7f,.46f,.015f,2.8f,0xd5d0c0,Grip);
                for(int i=0;i<18;i++)
                    g.Box(edge+s*15.9f,StreetY+.009f,z+k*(.52f+i*.56f),3.1f,.015f,.33f,0xccc7b8,Grip);
                g.Box(edge+s*7,StreetY+.008f,z+k*13.6f,8,.014f,.31f,0xddd7c4,Grip);
            }
            for(int i=0;i<16;i++)g.Box(edge+s*(21+8*i),StreetY+.008f,z,4,.013f,.15f,0xe7d9a6,Grip);
        }

        static void Road(ShowaMesh g,float edge,int s,float a,float b)
        {
            float X(float d)=>edge+s*d;
            float y=StreetY,z=(a+b)*.5f,length=b-a;
            g.Box(X(1.39f),y+.077f,z,2.78f,.154f,length,0xada798,Cement);
            g.Box(X(13.2f),y+.08f,z,4.4f,.16f,length,0xa7a090,Cement);
            g.Box(X(2.71f),y+.104f,z,.17f,.19f,length,Stonework,Cement);
            g.Box(X(11.07f),y+.104f,z,.17f,.19f,length,Stonework,Cement);
            g.Box(X(.28f),y+.31f,z,.48f,.42f,length,0x97968d,Cement);
            for(float v=a+.1f;v<b;v+=2.2f)
                g.Box(X(.3f),y+.84f,v,.096f,1.06f,.095f,0x475050,Steel);
            for(int i=0;i<3;i++)g.Box(X(.3f),y+.69f+i*.325f,z,.083f,.07f,length,0x4a5857,Steel);
            for(float v=a+2;v<b-2;v+=7.5f)
                g.Box(X(6.9f),y+.009f,v,.13f,.012f,3.5f,0xebe1c5,Grip);

            // Concrete service poles, ceramic insulators and sagging cable spans.
            int spans=Mathf.CeilToInt((length-4)/31);
            float pitch=(length-4)/spans;
            for(int i=0;i<=spans;i++)
            {
                float v=a+2+pitch*i;
                float x=X(11.8f);
                g.Rod(new(x,y,v),new(x,y+10.2f,v),.147f,0x979589,Cement,7,.088f);
                g.Box(x,y+9.6f,v,2.03f,.105f,.103f,0x4a4642,Steel);
                if(i%2==0)
                {
                    g.Box(x-s*.33f,y+7.93f,v,.48f,.82f,.72f,0x706e65,Steel);
                    g.Box(x-s*.33f,y+8.32f,v,.55f,.08f,.8f,0x434442,Steel);
                }
                g.Rod(new(x,y+6.1f,v),new(x-s*1.72f,y+6.92f,v),.056f,Nickel,Steel,5);
                g.Box(x-s*1.91f,y+6.89f,v,.78f,.18f,.29f,0x707577,Steel);
                g.Box(x-s*1.93f,y+6.8f,v,.65f,.068f,.255f,0xffedbb,Backlit);
                for(int wire=-1;wire<=1;wire++)
                {
                    float w=x+wire*.84f;
                    g.Box(w,y+9.74f,v,.14f,.23f,.14f,Cream,Porcelain);
                    if(i==spans)continue;
                    Vector3 P(int n)=>new(w,y+9.84f-.15f*n*(4-n),v+pitch*n*.25f);
                    for(int n=0;n<4;n++)
                    {
                        var p=P(n);var q=P(n+1);
                        var t=new Vector3(.013f,.018f,0);
                        g.Face(p-t,p+t,q+t,q-t,0x29292a);
                        g.Face(q-t,q+t,p+t,p-t,0x29292a);
                    }
                }
            }
            if(s>0 && a>-110 && b<110)
            {
                for(int i=0;i<3;i++)Taxi(g,X(4.14f),z+(i-1)*6.83f,i);
            }
        }

        static void Taxi(ShowaMesh g,float x,float z,int variant)
        {
            float y=StreetY;
            int colour=variant==0?0xd5ac53:variant==1?0x374346:0x789d83;
            g.Box(x,y+.58f,z,1.74f,.61f,4.69f,colour,Enamel);
            g.Box(x,y+.91f,z,1.7f,.08f,4.52f,colour,Enamel);
            g.Box(x,y+1.13f,z,1.49f,.45f,2.27f,0x24363c,Window);
            g.Box(x,y+1.4f,z,1.58f,.12f,2.32f,colour,Enamel);
            g.Box(x,y+1.54f,z,.45f,.22f,.19f,0xffe5aa,Backlit);
            for(int t=-1;t<=1;t+=2)
            {
                g.Box(x,y+.42f,z+t*2.34f,1.81f,.13f,.14f,Aluminium,Bright);
                g.Box(x+t*.866f,y+.69f,z,.047f,.116f,4.64f,0xe2dabe,Enamel);
                g.Box(x,y+1.12f,z+t*1.28f,1.48f,.57f,.047f,0x354654,Window,pitch:-t*34);
                for(int j=-1;j<=1;j+=2)
                {
                    g.Box(x+j*.754f,y+1.13f,z+t*1.11f,.078f,.46f,.095f,colour,Enamel);
                    g.Box(x+j*.63f,y+.699f,z+t*2.35f,.32f,.185f,.039f,t<0?0xf4d8ac:0xa53d24,Enamel);
                }
                g.Box(x+t*.75f,y+1.13f,z,.064f,.47f,.072f,Nickel,Steel);
                g.Rod(new(x-.91f,y+.316f,z+t*1.48f),new(x+.91f,y+.316f,z+t*1.48f),.315f,0x202021,0,10);
            }
        }

        static void House(ShowaMesh g,float x,int s,float z,float h,float width,System.Random r,float y=StreetY)
        {
            if(s>0 && z>138 && z<200)h=8.4f;
            g.Box(x+7*s,y+h*.5f,z,14,h,width,0xd2cec5,Street+r.Next(4));
            g.Box(x+7*s,y+h,z,14.38f,.31f,width+.16f,0xaeafa5,Cement);
            g.Box(x+6*s,y+h+1.25f,z+2,5,2.51f,4.6f,0x989386,Cement);
            if(r.Next(3)==0)
                g.Box(x+6*s,y+h+3.24f,z+2,3.6f,1.54f,3.7f,0x635f57,Steel);
        }

        // Use thin facing quads for blinds and mullions. Reserve solid geometry
        // for slabs, the fascia and rooftop structures that cut the skyline.
        static void Front(ShowaMesh g,float x,int s,float y,float z,float h,float width,int color,int finish=0)
        {
            float lo=y-h*.5f,hi=lo+h,l=z+s*width*.5f,r=z-s*width*.5f;
            g.Face(new(x,lo,l),new(x,hi,l),new(x,hi,r),new(x,lo,r),color,finish);
        }

        static void Ribbon(ShowaMesh g,float x,int s,float y,float z,float width,int row,bool clinic)
        {
            int n=Mathf.Max(3,Mathf.RoundToInt(width/(clinic?2.24f:1.78f)));
            float pitch=width/n,h=clinic?1.94f:1.76f;
            Front(g,x-s*.032f,s,y,z,h+.24f,width+.19f,0x282f30);
            for(int i=0;i<n;i++)
            {
                int key=(i*71+row*119+Mathf.RoundToInt(z)*31)&255;
                float v=z-width*.5f+pitch*(i+.5f);
                Front(g,x-s*.06f,s,y,v,h,pitch-.09f,Glints[key%Glints.Length],Window);
                if(key%4==0)
                {
                    float shade=.33f+(key%11)*.12f;
                    Front(g,x-s*.085f,s,y+(h-shade)/2,v,shade,pitch-.14f,
                        key%8==0?0xa69d86:0x96978b,Cloth);
                }
                Front(g,x-s*.104f,s,y,v-pitch*.5f,h+.08f,.079f,0xacaea6,Steel);
            }
            Front(g,x-s*.118f,s,y+.37f,z,.072f,width,0x9c9a8f,Steel);
            g.Box(x-s*.107f,y-h*.5f-.16f,z,.36f,.14f,width+.35f,0xc5bfae,Cement);
        }

        static void Arcade(ShowaMesh g,float edge,int s,float a,float b,System.Random r)
        {
            float y=StreetY;
            int count=Mathf.RoundToInt((b-a)/11.6f);
            float width=(b-a)/count;
            for(int i=0;i<count;i++)
            {
                float z=a+(i+.5f)*width;
                int floors=r.Next(3,7);
                float h=3.21f*floors;
                int key=r.Next(5);
                float x=edge+15.7f+r.Next(3)*.6f;
                int wall=Walls[r.Next(Walls.Length)],paint=Awnings[key];
                g.Box(x+7,y+h*.5f,z,14,h,width-.21f,wall,Cement);
                g.Box(x+7,y+h,z,14.55f,.32f,width-.06f,0xc1b9a8,Cement);
                g.Box(x+7,y+h-.26f,z,14.4f,.22f,width-.1f,0x524d44);
                for(int floor=1;floor<floors;floor++)
                {
                    float u=y+floor*3.21f+1.72f;
                    Ribbon(g,x,s,u,z,width-1.48f,floor,false);
                    if(key%2==0)g.Box(x+7,u,z-width*.5f+.065f,11,1.52f,.091f,0x39464a,Window);
                    if((floor+key)%3==1)
                    {
                        g.Box(x-.31f,u-.79f,z+3,.53f,.72f,1.07f,0xa39f90,Enamel);
                        Front(g,x-.595f,s,u-.79f,z+3,.54f,.77f,0x454a49);
                    }
                }
                for(int t=-1;t<=1;t+=2)
                    g.Box(x-.12f,y+h*.5f,z+t*(width*.5f-.34f),.32f,h,.32f,Stonework,Cement);
                Front(g,x-.041f,1,y+1.54f,z,2.87f,width-.7f,0x1f2e32,Window);
                for(int j=-3;j<=3;j++)g.Box(x-.09f,y+1.45f,z+j*1.32f,.142f,2.82f,.083f,0x999287,Steel);
                g.Box(x-.75f,y+2.89f,z,1.65f,.14f,width-.68f,paint,Cloth,roll:16);
                g.Box(x-1.5f,y+2.48f,z,.11f,.354f,width-.68f,paint,Cloth);
                g.Box(x-.13f,y+3.51f,z,.31f,.82f,width-.82f,key%2==1?paint:Cream,Enamel);
                g.Box(x-.89f,y+5.32f,z+width*.42f,1.69f,3.76f,.38f,paint,Enamel);
                for(int j=-2;j<=2;j++)
                    g.Box(x-.92f,y+5.32f+j*.59f,z+width*.42f,1.16f,.2f,.414f,Cream,Enamel);

                // Lift cabins, TV aerials and unbranded rooftop advertising.
                g.Box(x+9,y+h+1.28f,z+1,4.8f,2.7f,4.4f,wall,Cement);
                g.Box(x+9,y+h+2.71f,z+1,5.1f,.21f,4.7f,0x615e58,Steel);
                g.Box(x+8,y+h+4.55f,z+2,.089f,4.38f,.089f,0x484844,Steel);
                g.Box(x+8,y+h+6.18f,z+2,2.73f,.063f,.064f,0x4e514b,Steel);
                for(int j=-3;j<=3;j++)
                    g.Box(x+8+j*.36f,y+h+6.18f,z+2,.055f,.058f,1.47f-j*.126f,Nickel,Steel);
                if(i%2==0)
                {
                    for(int j=-1;j<=1;j++)
                    {
                        g.Box(x+1.17f,y+h+2.44f,z+j*4,.15f,4.86f,.17f,0x4e4440,Steel);
                        g.Box(x+2.68f,y+h+1.78f,z+j*4,.115f,4.58f,.132f,0x615753,Steel,roll:43);
                    }
                    g.Box(x+1,y+h+3.21f,z,.23f,3.2f,9.2f,Cream,Enamel);
                    Board(g,x+.82f,y+h+3.18f,z,paint,(i+(int)(a+108))%3);
                }
            }
        }

        // Three invented rooftop wordmarks in hand-set block capitals.
        static void Board(ShowaMesh g,float x,float y,float z,int ink,int variant)
        {
            string[] glyphs=variant switch {
                0=>new[]{"110101110101110","111101101101111","111101101101111","101101110101101"},
                1=>new[]{"111100110100100","010101111101101","111100100100111","111010010010111"},
                _=>new[]{"111101111100100","010101111101101","110101110101101","101101110101101"}
            };
            for(int k=0;k<4;k++)
            for(int j=0;j<15;j++)if(glyphs[k][j]=='1')
                Front(g,x,1,y+(2-j/3)*.456f,z+(1.5f-k)*2.03f+(1-j%3)*.48f,.47f,.492f,ink,Enamel);
            Front(g,x,1,y-1.357f,z,.136f,9,ink,Enamel);
        }

        static void Hospital(ShowaMesh g)
        {
            float y=StreetY;
            void Ward(float x,float z,float width,int n,int wall)
            {
                float h=n*3.38f;
                g.Box(x-7,y+h*.5f,z,14,h,width,wall,Cement);
                g.Box(x-7,y+h-.31f,z,14.24f,.43f,width+.08f,0x7e7a71,Cement);
                g.Box(x-7,y+h,z,14.66f,.42f,width+.45f,0xcfcbbb,Cement);
                for(int j=0;j<n;j++)
                {
                    float u=y+1.84f+j*3.38f;
                    Ribbon(g,x,-1,u,z,width-1.25f,j,true);
                    for(int t=-1;t<=1;t+=2)
                        g.Box(x-7,u,z+t*(width*.5f+.036f),9.45f,1.85f,.081f,0x415055,Window);
                }
                for(float t=-width*.5f+.64f;t<width*.5f;t+=6.72f)
                    g.Box(x+.19f,y+h*.5f,z+t,.48f,h,.34f,wall,Cement);
                float core=z+width*.3f;
                g.Box(x+.54f,y+h*.5f+1.23f,core,2.96f,h+2.46f,5.98f,0xb6b5a9,Cement);
                g.Box(x+2.057f,y+h*.5f+.5f,core,.19f,h-1,3.4f,0x35484b,Window);
                for(int j=1;j<=n;j++)
                    g.Box(x+2.17f,y+j*3.38f-.7f,core,.19f,.44f,3.56f,0x999b93,Cement);
                g.Box(x-5.67f,y+h+1.82f,core,8.33f,3.61f,8.3f,wall,Cement);
                g.Box(x-5.67f,y+h+3.69f,core,8.83f,.27f,8.64f,0x827968,Cement);
                for(int j=-1;j<=1;j++)
                {
                    float v=z-7+j*4.28f;
                    g.Box(x-6,y+h+1.65f,v,4.5f,2.92f,3.62f,0x929588,Steel);
                    for(int k=0;k<5;k++)Front(g,x-3.722f,-1,y+h+.89f+k*.36f,v,.204f,3.14f,0x414947);
                    g.Rod(new(x-6,y+h+3.09f,v),new(x-6,y+h+3.82f,v),1.55f,0x676f6b,Steel,10,1.29f);
                }
            }
            Ward(-79,-71,59,8,0xcfcbbc);
            Ward(-84,-9,57,5,0xbab8a9);
            Ward(-76,43,41,6,0xd8d4c3);
            Ward(-86,88,34,5,0xbbb6a8);
            Ward(-113,-8,66,8,0xb3b4ac);
            Ward(-107,73,59,7,0xc8c0a9);
            for(int j=-1;j<=1;j++)
            {
                float z=-9+j*6.1f;
                g.Box(-77,y+4.08f,z,14.48f,.67f,6.1f,Stonework,Cement);
                g.Box(-71,y+1.86f,z,.44f,3.75f,.44f,0xa7a290,Cement);
            }
            for(int i=0;i<3;i++)
            {
                float x=-126-i*3.67f;
                g.Rod(new(x,y,-72),new(x,y+38,-72),1.23f,0x9f9585,Cement,10,.72f);
                for(int j=0;j<3;j++)
                    g.Rod(new(x,y+28+j*4,-72),new(x,y+30+j*4,-72),.89f,0x974939,Enamel,10,.863f);
            }
        }

        static void Court(ShowaMesh g,ShowaMesh trees)
        {
            const float z=176;
            float y=StreetY;
            // White plaster perimeter with a dark plinth and projecting tile cap.
            g.Box(-72.8f,y+1.6f,z,.84f,3.2f,76,0xcfc4a7,Plaster);
            g.Box(-72.8f,y+.48f,z,1.06f,.97f,76,0x645c4e,Cement);
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(-72.8f+s*.425f,y+3.36f,z,1.07f,.21f,76,Roof,Steel,roll:-s*22);
                g.Box(-107,y+1.53f,z+s*37.62f,68,3.12f,.72f,Stonework,Plaster);
                g.Box(-107,y+3.21f,z+s*37.62f,68,.37f,1.24f,Roof,Steel);
                g.Box(-106.5f,y+2.5f,z+s*18,30,4.97f,4.4f,0x312e27,Timber);
                for(int t=-1;t<=1;t+=2)
                    g.Box(-106.5f,y+5.37f,z+s*18+t*1.66f,31,.38f,3.82f,Verde,Steel,pitch:t*25);
                for(int k=0;k<8;k++)
                {
                    Tree(trees,-80-k*7.06f,z+s*(26+2.4f*Mathf.Cos(k*4.12f)),12+(k*5)%8,(k+3)&3);
                    if(k<5)Tree(trees,-77-k*4.31f,z+s*(8.4f+2.4f*k),7+(k*3)%6,k&3);
                }
            }
            void Hall(float x,float w,float h,float d)
            {
                g.Box(x,y+.65f,z,w+3.1f,1.3f,d+3.2f,0x827e6f,Cement);
                g.Box(x,y+h*.5f,z,w,h,d,0x2a2924,Timber);
                int count=Mathf.RoundToInt(d/3.26f);
                for(int i=0;i<=count;i++)
                {
                    float v=z+d*(i/(float)count-.5f);
                    g.Box(x+w*.5f+.63f,y+h*.5f,v,.51f,h,.51f,0x292724,Timber);
                    g.Box(x+w*.5f+.73f,y+h-.77f,v,1.5f,.79f,1.11f,0x35332d,Timber);
                    if(i<count)
                        Front(g,x+w*.5f+.04f,-1,y+h*.49f,v+d/(count*2),h*.55f,d/count-.53f,0x484034,Timber);
                }
                g.Box(x,y+h-.24f,z,w+3.88f,.63f,d+3.85f,0x25251f,Timber);
                HipRoof(g,x,y+h,z,w*.5f+2.6f,d*.5f+2.6f,h*.54f);
            }
            Hall(-125,14,10.6f,34);
            Hall(-91,6,6.3f,15);
        }

        // Four pitched faces meet at a short ridge. Lift the eave corners,
        // and catch the light on the rolled seams of the copper tiles.
        static void HipRoof(ShowaMesh g,float x,float y,float z,float rx,float rz,float height)
        {
            const int courses=5;
            for(int face=0;face<4;face++)
            {
                int s=face<2?1:-1;
                int strips=Mathf.CeilToInt(((face&1)==0?rz:rx)*2);
                Vector3 Point(float i,float j)
                {
                    float t=j/courses,u=i/strips*2-1;
                    float a=rx*(1-t),b=rz-rx*t;
                    float rise=height*t*(.38f+.62f*t)+.82f*(1-t)*u*u*u*u;
                    return (face&1)==0?new(x+s*a,y+rise,z+u*s*b):new(x-u*s*a,y+rise,z+s*b);
                }
                for(int i=0;i<strips;i++)
                {
                    for(int j=0;j<courses;j++)
                    {
                        var a=Point(i,j);var b=Point(i,j+1);
                        g.Face(a,b,Point(i+1,j+1),Point(i+1,j),i%3==0?0x496b60:Verde,Steel);
                        var up=Vector3.up*.052f;
                        g.Face(a+up,b+up,Point(i+.12f,j+1)+up,Point(i+.12f,j)+up,0x739085,Steel);
                    }
                    var p=Point(i,0);var q=Point(i+1,0);
                    g.Face(p-Vector3.up*.37f,p,q,q-Vector3.up*.37f,0x303f39,Steel);
                }
            }
            g.Box(x,y+height,z,.61f,.74f,(rz-rx)*2+.64f,0x3b584e,Steel);
            for(int s=-1;s<=1;s+=2)
            {
                float v=z+s*(rz-rx);
                g.Oval(x,y+height+.41f,v,.53f,.8f,.53f,0x405f50,Steel);
                g.Rod(new(x,y+height+.53f,v),new(x,y+height+1.73f,v+s*.63f),.42f,Verde,Steel,8,.065f);
            }
        }

        static void Cathedral(ShowaMesh g)
        {
            const float x=96,z=168;
            const int wall=0xddd8c6;
            float y=StreetY;
            // Cruciform masonry body, verdigris dome and lower western belfry.
            g.Box(x,y+6.8f,z,16.5f,13.61f,37,wall,Plaster);
            g.Box(x,y+6.82f,z,31,13.65f,15.2f,wall,Plaster);
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(x+s*4.36f,y+15.17f,z,9.63f,.45f,37.8f,Verde,Steel,roll:-s*22);
                g.Box(x,y+15.27f,z+s*4.08f,31.81f,.47f,9,Verde,Steel,pitch:s*23);
                for(int j=-2;j<=2;j++)
                {
                    float v=z+j*2.74f;
                    g.Box(x+s*15.51f,y+7.55f,v,.087f,5.37f,1.46f,0x313e40,Window);
                    g.Rod(new(x+s*15.51f,y+10.21f,v),new(x+s*15.62f,y+10.21f,v),.72f,0x34464a,Window,12);
                }
            }
            void Drum(float center,float low,float high,float radius,int count)
            {
                void Band(float baseY,float h,float r,int paint)=>
                    g.Rod(new(x,baseY,center),new(x,baseY+h,center),r,paint,Cement,count);
                Band(low,high-low,radius,wall);
                Band(low,.74f,radius+.47f,0xaba997);
                Band(low+.74f,.45f,radius+.25f,wall);
                Band(high-.87f,.28f,radius+.24f,0xb6ad9b);
                Band(high-.59f,.58f,radius+.62f,wall);
                for(int i=0;i<count;i++)
                {
                    float angle=(i+.5f)*2*Mathf.PI/count;
                    Vector3 normal=new(Mathf.Sin(angle),0,Mathf.Cos(angle));
                    float yaw=angle*Mathf.Rad2Deg;
                    Vector3 c=new(x,high-2.78f,center);
                    var p=c+normal*(radius*Mathf.Cos(Mathf.PI/count)+.041f);
                    float width=radius*3.29f/count;
                    float h=high-low-4.45f;
                    g.Box(p.x,p.y-h*.5f,p.z,width,h,.14f,0x35484c,Window,yaw:yaw);
                    g.Rod(p-normal*.066f,p+normal*.091f,width*.5f,0x35484c,Window,10);
                    g.Box(p.x,p.y-h*.5f,p.z,.09f,h+1.36f,.21f,Stonework,Cement,yaw:yaw);
                    p+=new Vector3(normal.z,0,-normal.x)*(width*.72f);
                    g.Box(p.x,(low+high)*.5f,p.z,.27f,high-low-.56f,.361f,wall,Plaster,yaw:yaw);
                }
            }
            void Cross(float v,float b,float h)
            {
                g.Box(x,b+h*.49f,v,.16f,h,.16f,0x997b46,Bright);
                g.Box(x,b+h*.64f,v,.16f,.156f,h*.65f,0x997b46,Bright);
                g.Box(x,b+h*.84f,v,.16f,.12f,h*.34f,0x997b46,Bright);
                g.Box(x,b+h*.27f,v,.16f,.115f,h*.38f,0x997b46,Bright,pitch:17);
            }
            Drum(z,y+14.23f,y+24,8.42f,20);
            Vector3 Dome(float angle,int step)
            {
                float arc=step*Mathf.PI/18;
                float r=8.92f*Mathf.Cos(arc);
                return new(x+Mathf.Sin(angle)*r,y+24+8.31f*Mathf.Sin(arc),z+Mathf.Cos(angle)*r);
            }
            for(int i=0;i<40;i++)
            for(int j=0;j<9;j++)
            {
                float a=i*Mathf.PI/20,b=(i+1)*Mathf.PI/20;
                g.Face(Dome(a,j),Dome(b,j),Dome(b,j+1),Dome(a,j+1),i%4<2?0x588277:Verde,Steel);
                if(i%2==0)g.Rod(Dome(a,j),Dome(a,j+1),.104f,0x42685f,Steel,5);
            }
            g.Rod(new(x,y+31.68f,z),new(x,y+33.7f,z),1.45f,Verde,Steel,14,1);
            g.Oval(x,y+33.9f,z,1.04f,1.12f,1.04f,Verde,Steel,16);
            Cross(z,y+34.78f,3.05f);
            const float bell=z-19.25f;
            g.Box(x,y+8.4f,bell,9.2f,16.8f,9.21f,wall,Plaster);
            Drum(bell,y+16.6f,y+24.9f,4.74f,8);
            g.Rod(new(x,y+24.9f,bell),new(x,y+30.21f,bell),5.33f,Verde,Steel,8,.79f);
            g.Oval(x,y+30.65f,bell,.89f,1,.89f,Verde,Steel,12);
            Cross(bell,y+31.52f,2.42f);
        }
    }
}
