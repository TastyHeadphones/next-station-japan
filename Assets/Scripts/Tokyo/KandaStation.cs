using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    // The two islands, stairwells and passages share KandaWalk's site frame.
    // Opening widths leave the extra space either side of the walker's centre.
    internal static class KandaStation
    {
        const float Island=KandaWalk.Island,Half=4.8f,Run=KandaWalk.Landing-KandaWalk.Stairs;
        const int Frame=0x505b54,Blue=0x214150,Sage=0x80938a,IvoryPaint=0xded8bf,
            DarkPaint=0x2d3937,Flashing=0x747976,Rust=0x754b39,Rapid=0xb84321,Local=0xe4b53e;
        public sealed class Clocks
        {
            readonly Transform[] hours=new Transform[8],minutes=new Transform[8];
            internal void Add(int i,Transform h,Transform m)
            {
                hours[i]=h;
                minutes[i]=m;
            }
            public void TimeAt(float hour)
            {
                for(int i=0;i<8;i++)
                {
                    if(!hours[i])continue;
                    float angle=(i%2==0?-1:1)*30*hour;
                    hours[i].localRotation=Quaternion.Euler(0,0,angle);
                    minutes[i].localRotation=Quaternion.Euler(0,0,angle*12);
                }
            }
        }

        public static void Build(Transform root,Material skin,Clocks clocks=null)
        {
            clocks??=new Clocks();
            var g=new ShowaMesh(skin);
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*Island;
                var platform=Root(s>0?"Ōchanomizu • 1 / 2":"Ōchanomizu • 3 / 4",root);
                Deck(g,x);
                g.Bake("Concrete island and edge blocks",platform);
                Canopy(g,x);
                for(int j=-10;j<=10;j++)Post(g,x,j*6);
                g.Bake("Riveted butterfly canopy",platform);
                for(int t=-1;t<=1;t+=2)
                {
                    Clock(g,skin,platform,x,t*21,clocks,(s>0?4:0)+(t>0?2:0));
                    for(int k=-1;k<=1;k++)
                    {
                        int track=KandaWalk.Number(s==t?"JC":"JB",t);
                        Name(g,platform,x+1.87f*t,t,36*k+3,track);
                        Direction(g,platform,x+2.21f*t,36*k-9,track);
                    }
                    Stair(g,platform,x,t);
                    g.Bake(t>0?"Stairs • Hijiribashi":"Stairs • Ochanomizubashi",platform);
                }
            }
            for(int t=-1;t<=1;t+=2)
            {
                Passage(g,root,t);
                g.Bake(t>0?"Eastern overbridge":"Western overbridge",root);
            }
            clocks.TimeAt(8);
        }

        static void Deck(ShowaMesh g,float x)
        {
            g.Box(x,-.717f,0,9.11f,.942f,208,0x675f56,Cement);
            g.Box(x,-.183f,0,9.58f,.183f,208,0x908a7d,Cement);
            g.Box(x,-.047f,0,9.6f,.094f,208,0x948e83,Paving);
            for(int s=-1;s<=1;s+=2)
            {
                float outer=x+s*Half;
                g.Box(outer-.097f*s,-.173f,0,.162f,.084f,208,0x514c44,Cement);
                g.Box(outer-.303f*s,.003f,0,.602f,.013f,208,0xc1beaf,Cement);
                g.Box(outer-.664f*s,.006f,0,.117f,.014f,208,0xf9edca,Grip);
                for(int j=0;j<4;j++)
                    g.Box(outer-s*(.064f+.068f*j),.011f,0,.015f,.005f,208,0x6c695e);
                for(int i=-103;i<104;i++)
                    g.Box(outer-s*.303f,.011f,i,.6f,.005f,.012f,0x5d5a50);
                for(int i=-20;i<=20;i++)if(i%2==0)
                    g.Box(outer-.32f*s,-.36f,i*5,.53f,.234f,.36f,0x777168,Cement);
                for(int car=-5;car<5;car++)
                for(int j=0;j<4;j++)
                for(int k=-1;k<=1;k+=2)
                    g.Box(outer-.96f*s,.006f,car*20+3+j*14f/3+k*.76f,.37f,.014f,.059f,0xe6e1cb,Grip);
                float end=103.84f*s;
                for(int p=-2;p<=2;p++)
                    g.Box(x+p*2.26f,.51f,end,.081f,1.02f,.083f,Frame,Steel);
                for(int p=0;p<3;p++)
                    g.Box(x,.33f+p*.34f,end,9.12f,.062f,.073f,Frame,Steel);
            }
            for(int i=-16;i<=16;i++)
                g.Box(x,.002f,i*6+1.8f,8.26f,.004f,.013f,0x645f56);
        }

        static void Canopy(ShowaMesh g,float x)
        {
            // Centre gutter, shallow corrugated wings, hanging lamp channels.
            g.Box(x,3.37f,0,.45f,.23f,128,0x57564a,Steel);
            g.Box(x,3.221f,0,.24f,.073f,128,0x756958,Steel);
            for(int s=-1;s<=1;s+=2)
            {
                float roof=x+s*2.42f;
                g.Box(roof,3.858f,0,4.94f,.107f,128,0xbeb7a5,Steel,roll:s*9);
                g.Box(roof,3.94f,0,4.97f,.081f,128,0x706e66,Steel,roll:s*9);
                for(int j=0;j<8;j++)
                {
                    float d=.42f+j*.592f;
                    g.Box(x+d*s,3.385f+d*.1584f,0,.112f,.091f,128,0x8d8876,Steel,roll:9*s);
                    g.Box(x+d*s,3.534f+d*.1584f,0,.054f,.058f,128,0x68665d,Steel,roll:9*s);
                }
                g.Box(x+4.814f*s,4.19f,0,.085f,.337f,128,Frame,Steel);
                g.Box(x+4.85f*s,4.078f,0,.059f,.091f,128,0x87897f,Steel);
                g.Box(x+.526f*s,3.003f,0,.36f,.12f,128,0x544f45,Steel);
                g.Tube(x+.623f*s,2.931f,0,128,.042f,0x292725,Steel,7);
                float light=x+2.87f*s;
                g.Box(light,3.471f,0,.169f,.16f,128,Frame,Steel);
                for(int n=-21;n<=20;n++)
                {
                    float z=3*n+1.5f;
                    g.Box(light,3.337f,z,.298f,.118f,2.68f,0xaaa993,Enamel);
                    g.Box(light,3.27f,z,.31f,.044f,2.64f,0xe3decf,Enamel);
                    for(int k=-1;k<=1;k+=2)
                    {
                        g.Tube(light+.067f*k,3.211f,z,2.482f,.032f,0xcbd4c8,Lamp,7);
                        g.Box(light,3.221f,z+k*1.253f,.239f,.095f,.049f,0x999a8f,Steel);
                    }
                }
            }
        }

        static void Post(ShowaMesh g,float x,float z)
        {
            g.Box(x,.126f,z,.53f,.252f,.61f,0x77766e,Cement);
            g.Box(x,.28f,z,.465f,.062f,.5f,Rust,Steel);
            g.Box(x,1.719f,z,.247f,2.93f,.098f,Frame,Steel);
            g.Box(x,3.121f,z,.523f,.245f,.429f,Frame,Steel);
            g.Tube(x,3.036f,z,.51f,.086f,DarkPaint,Steel,8);
            for(int t=-1;t<=1;t+=2)
            {
                g.Box(x+t*.135f,1.699f,z,.064f,2.874f,.318f,Sage,Steel);
                g.Box(x+t*.135f,.531f,z,.074f,.476f,.329f,DarkPaint,Steel);
                g.Box(x+t*.21f,.333f,z,.048f,.092f,.064f,0x8f7154,Steel);
                g.Box(x+t*2.39f,3.642f,z,4.9f,.206f,.133f,Frame,Steel,roll:t*9);
                g.Box(x+t*2.39f,3.526f,z,4.9f,.046f,.235f,Sage,Steel,roll:t*9);
                g.Box(x+t*1.09f,2.939f,z,2.17f,.142f,.128f,Frame,Steel,roll:t*28);
                g.Box(x+t*.498f,2.678f,z,.651f,.13f,.104f,Frame,Steel);
                g.Box(x+t*.3f,2.614f,z,.32f,.098f,.169f,Sage,Steel);
                g.Box(x+t*.509f,3.037f,z,.44f,.058f,.266f,Nickel,Steel);
                for(int side=-1;side<=1;side+=2)
                {
                    float v=z+side*.143f;
                    g.Box(x+t*.175f,1.944f,v,.034f,.118f,.041f,Rust,Steel);
                    g.Box(x+t*.175f,.963f,v,.034f,.118f,.041f,Rust,Steel);
                    g.Box(x+t*.135f,2.792f,z+side*.85f,.086f,.088f,1.928f,Frame,Steel,pitch:-28*side);
                }
            }
            // Drain from the central valley, strapped to the column.
            g.Rod(new(x,.26f,z+.247f),new(x,3.291f,z+.247f),.062f,0x676b5c,Steel,7);
            for(int j=0;j<3;j++)g.Box(x,.494f+j*1.144f,z+.227f,.176f,.059f,.194f,Nickel,Steel);
        }

        static void Name(ShowaMesh g,Transform parent,float x,int side,float z,int track)
        {
            bool rapid=track is 1 or 4;
            int yaw=-side*90;
            float face=x+.104f*side;
            g.Box(x,2.661f,z,.161f,.921f,3.39f,Frame,Steel);
            g.Box(x+side*.083f,2.661f,z,.024f,.852f,3.303f,0xf5edcf,Enamel);
            for(int t=-1;t<=1;t+=2)
            {
                g.Box(x,3.351f,z+t*1.36f,.038f,.514f,.047f,Nickel,Steel);
                g.Box(x+side*.101f,2.697f,z+t*1.176f,.015f,.039f,.743f,0x434639,Enamel);
            }
            Label(parent,"おちゃのみず",face,2.926f,z,.159f,Black,yaw,2.1f);
            Label(parent,"御 茶 ノ 水",face,2.678f,z,.293f,Black,yaw,2.2f);
            Label(parent,"OCHANOMIZU",face,2.387f,z,.142f,Blue,yaw,2);
            Label(parent,rapid?"四ツ谷":"水道橋",face,2.46f,z-.996f,.138f,Black,yaw,1);
            Label(parent,rapid?"神田":"秋葉原",face,2.46f,z+.996f,.138f,Black,yaw,1);
        }

        static void Direction(ShowaMesh g,Transform parent,float x,float z,int track)
        {
            bool rapid=track is 1 or 4;
            string route=rapid?"中央線  快速":"中央・総武線";
            var stop=KandaWalk.TrackDestination(track);
            string end=stop.name+"   "+stop.roman;
            // Folded sheet frame with an overhanging rain lip, seam,
            // enamel inset and a fastener through each corner.
            g.Box(x,2.692f,z,2.32f,.851f,.184f,Frame,Steel);
            g.Box(x,3.123f,z,2.374f,.041f,.327f,0x63716b,Steel);
            g.Box(x,2.253f,z,2.328f,.049f,.233f,0x313a37,Steel);
            for(int endCap=-1;endCap<=1;endCap+=2)
            {
                float edge=x+1.14f*endCap;
                g.Box(edge,2.692f,z,.042f,.839f,.245f,Nickel,Steel);
                g.Box(x+.832f*endCap,3.17f,z,.132f,.079f,.13f,Frame,Steel);
                for(int j=-1;j<=1;j+=2)
                    g.Tube(x+1.078f*endCap,2.692f+.343f*j,z,.248f,.017f,0x8c8170,Steel,6);
            }
            for(int s=-1;s<=1;s+=2)
            {
                int yaw=s<0?0:180;
                float u=z+s*.125f;
                g.Box(x+s*.832f,3.291f,z,.049f,.56f,.049f,Nickel,Steel);
                g.Box(x,2.692f,z+s*.093f,2.234f,.782f,.023f,0xe6e0c9,Enamel);
                g.Box(x+s*.783f,2.692f,z+s*.111f,.659f,.779f,.018f,rapid?Rapid:Local,Enamel);
                Label(parent,track.ToString(),x+s*.783f,2.694f,u,.498f,rapid?White:Black,yaw,.644f);
                Label(parent,route,x-s*.33f,2.854f,u,.176f,Black,yaw,1.53f);
                Label(parent,end,x-s*.33f,2.531f,u,.135f,Blue,yaw,1.53f);
            }
        }

        static void Clock(ShowaMesh g,Material skin,Transform parent,float x,float z,Clocks clocks,int first)
        {
            const float y=2.592f;
            g.Box(x,3.074f,z,.061f,.493f,.067f,Nickel,Steel);
            g.Tube(x,y,z,.258f,.399f,Frame,Enamel,40);
            g.Tube(x,y,z,.271f,.365f,Aluminium,Bright,40);
            g.Tube(x,y,z,.284f,.338f,0xebdfbc,Backlit,40);
            g.Tube(x,y,z,.336f,.03f,Black,Steel);
            var hand=new ShowaMesh(skin);
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<60;j++)
                {
                    float a=j*Mathf.PI/30;
                    bool major=j%5==0;
                    g.Box(x+.3f*Mathf.Sin(a),y+.3f*Mathf.Cos(a),z+s*.145f,
                        major?.026f:.009f,major?.056f:.024f,.005f,Black,roll:-6*j);
                }
                hand.Box(0,.078f,0,.034f,.214f,.007f,Black);
                var hour=hand.Bake("Hour",parent,new(x,y,z+s*.153f));
                hand.Box(0,.098f,0,.022f,.294f,.007f,Black);
                var minute=hand.Bake("Minute",parent,new(x,y,z+s*.162f));
                clocks.Add(first+(s>0?1:0),hour,minute);
            }
        }

        static void Stair(ShowaMesh g,Transform root,float x,int t)
        {
            float Z(float run)=>t*(KandaWalk.Stairs+run);
            const int steps=26;
            const float rise=4f/steps,tread=Run/steps;
            for(int i=0;i<steps;i++)
            {
                float h=(i+1)*rise;
                // Leave the last 24 mm to the separate wearing course.
                g.Box(x,(h-.024f)*.5f,Z((i+.5f)*tread),2.7f,h-.024f,tread,0xa49c89,Cement);
                g.Box(x,h-.012f,Z((i+.5f)*tread),2.7f,.024f,tread+.01f,0xb6ae9a,Paving);
                g.Box(x,h-.018f,Z(i*tread+.018f),2.703f,.048f,.077f,0x4e4940,Steel);
                for(int k=0;k<2;k++)g.Box(x,h+.008f,Z(i*tread+.018f+k*.026f),2.69f,.008f,.013f,0xd5bb83,Grip);
            }
            // Pitched stair enclosures join the cross-track gallery. Lower
            // boarding and wire guards are confined to the stair footprint.
            float mid=Z(Run*.5f);
            float angle=-t*26.56505f;
            g.Box(x,5.26f,mid,3.47f,.158f,9.16f,0x666a60,Steel,pitch:angle);
            g.Box(x,5.146f,mid,3.15f,.063f,9.03f,0xbcb9a9,Soffit,pitch:angle);
            for(int s=-1;s<=1;s+=2)
            {
                float wall=x+s*1.44f;
                for(int n=0;n<16;n++)
                    g.Box(wall,.55f+n*.125f,Z(.25f+n*.5f),.154f,1.1f+n*.25f,.495f,IvoryPaint,Plaster);
                g.Box(wall,2.609f,mid,.179f,1.139f,8.91f,0xbfb9a5,Plaster,pitch:angle);
                g.Box(wall,3.261f,mid,.217f,.128f,8.98f,Frame,Steel,pitch:angle);
                g.Box(wall,4.58f,mid,.181f,.658f,8.952f,IvoryPaint,Timber,pitch:angle);
                g.Box(wall,4.175f,mid,.139f,.084f,8.973f,Sage,Steel,pitch:angle);
                g.Box(wall,5.093f,mid,.326f,.217f,9.067f,DarkPaint,Steel,pitch:angle);
                for(int k=0;k<=10;k++)
                {
                    float u=k*.8f;
                    g.Box(wall,u*.5f+1.51f,Z(u),.196f,3.07f,.098f,Frame,Timber);
                    if(k%2==0)
                    {
                        g.Box(x+s*1.339f,u*.5f+.947f,Z(u),.196f,.06f,.086f,Nickel,Bright);
                        g.Box(x+s*1.257f,u*.5f+1.001f,Z(u),.053f,.132f,.053f,Nickel,Bright);
                        g.Box(x,3.007f+u*.5f,Z(u),2.95f,.162f,.137f,Frame,Steel);
                    }
                }
                // Unbroken polished handrail. The first and last returns are
                // inside the same side wall, leaving both landing paths open.
                g.Rod(new(x+s*1.264f,1.057f,Z(0)),new(x+s*1.264f,5.057f,Z(Run)),.04f,0xada692,Bright,10);
                g.Box(x+s*1.42f,1.958f,Z(8.183f),.31f,3.88f,.418f,Frame,Steel);
                g.Box(wall,2.24f,Z(7.944f),.18f,3.95f,.188f,Frame,Steel);
                g.Box(wall,2.858f,Z(7.67f),.189f,1.829f,.72f,Frame,Timber);
                // Side posters and end cabinets face along the platform.
                float v=Z(6.29f);
                g.Box(wall+s*.094f,1.568f,v,.064f,1.321f,2.27f,DarkPaint,Steel);
                g.Box(wall+s*.139f,1.568f,v,.025f,1.24f,2.18f,White,Poster+(t>0?0:2)+(s>0?1:0));
            }
            for(int k=0;k<2;k++)
            {
                float u=2.4f+k*3.2f;
                g.Box(x,2.981f+u*.5f,Z(u),1.619f,.139f,.267f,Flashing,Enamel);
                g.Box(x,2.899f+u*.5f,Z(u),1.53f,.048f,.197f,0xd5ded1,Lamp);
            }
            g.Box(x,2.676f,Z(-.17f),2.81f,.623f,.144f,DarkPaint,Steel);
            g.Box(x,2.676f,Z(-.257f),2.752f,.551f,.04f,0xe4b948,Enamel);
            Label(root,t>0?"↑  聖橋口":"↑  御茶ノ水橋口",x,2.682f,Z(-.285f),.241f,Black,t>0?0:180,2.65f);
            // Fill the service recess below the far end of the stair.
            g.Box(x,1.874f,Z(8.214f),2.78f,3.749f,.428f,0xaaad9d,Cement);
            g.Box(x,1.143f,Z(8.454f),1.081f,2.277f,.085f,Frame,Steel);
            g.Box(x,1.107f,Z(8.502f),.94f,2.126f,.028f,Sage,Steel);
            for(int j=0;j<6;j++)g.Box(x,.31f+.061f*j,Z(8.526f),.782f,.037f,.033f,DarkPaint,Steel);
            g.Box(x+.34f,1.022f,Z(8.561f),.041f,.19f,.064f,Nickel,Bright);
        }

        // Two enamel panels sit in a folded frame. Their coloured track
        // numbers repeat the platform boards. Only the landing directing
        // people across the tracks has an arrow. The return panel above
        // the stair identifies the two tracks immediately below it.
        static void BridgeSign(ShowaMesh g,Transform parent,int island,int t,float x,float z,bool across)
        {
            int face=across?t:-t;
            int yaw=face>0?0:180;
            float y=across?5.658f:6.249f;
            float w=across?4.56f:2.88f,h=across?.704f:.44f;
            float arrow=across?1.01f:0,span=(w-.09f-arrow)*.5f;
            var tracks=KandaWalk.BridgeSign(across?-island:island,t);
            float X(float dx)=>x+face*dx;
            float Z(float depth)=>z-face*depth;
            g.Box(x,y,z,w,h,.134f,DarkPaint,Steel);
            g.Box(x,y,Z(.071f),w-.055f,h-.052f,.032f,0xede1c1,Enamel);
            for(int side=-1;side<=1;side+=2)
            {
                g.Box(x,y+side*(h-.025f)/2,z,w+.02f,.029f,.201f,Frame,Steel);
                for(int j=-1;j<=1;j+=2)
                    g.Tube(X(side*(w/2-.064f)),y+j*(h/2-.063f),z,.2f,.014f,Nickel,Steel,8);
            }
            if(across)
            {
                float a=X(tracks.arrow*(w-arrow-.09f)*.5f);
                g.Box(a,y,Z(.091f),arrow-.02f,h-.074f,.012f,Blue,Enamel);
                Label(parent,tracks.arrow>0?"→":"←",a,y+.128f,Z(.108f),.33f,White,yaw,.83f);
                Label(parent,"のりかえ",a,y-.116f,Z(.108f),.152f,White,yaw,.88f);
                Label(parent,"TRANSFER",a,y-.234f,Z(.108f),.086f,White,yaw,.86f);
            }
            for(int i=0;i<2;i++)
            {
                int track=i==0?tracks.first:tracks.second;
                var stop=KandaWalk.TrackDestination(track);
                bool rapid=track is 1 or 4;
                float left=span*(i-1)-tracks.arrow*arrow*.5f;
                float swatch=across?.486f:.362f;
                float number=X(left+swatch*.5f+.028f);
                float name=X(left+(span+swatch)*.5f);
                g.Box(number,y,Z(.091f),swatch,h-.115f,.013f,rapid?Rapid:Local,Enamel);
                Label(parent,track.ToString(),number,y,Z(.108f),across?.368f:.252f,rapid?White:Black,yaw,swatch);
                Label(parent,stop.name,name,y+h*.121f,Z(.107f),across?.229f:.167f,Black,yaw,span-swatch);
                Label(parent,stop.roman,name,y-h*.201f,Z(.107f),across?.156f:.113f,Blue,yaw,span-swatch);
            }
        }

        static void Passage(ShowaMesh g,Transform root,int t)
        {
            float z=76*t;
            g.Box(0,3.877f,z,25.8f,.194f,8,0x77766e,Cement);
            g.Box(0,3.986f,z,25.8f,.028f,8,0xb5ab96,Paving);
            // Keep the underside clear for both inner tracks. The overbridge
            // has an open strip of sash lights above its lined timber dado.
            void Wall(float left,float right,float v)
            {
                float width=right-left,mid=(left+right)/2;
                int frames=Mathf.CeilToInt(width/1.27f);
                g.Box(mid,4.586f,v,width,1.18f,.144f,IvoryPaint,Timber);
                g.Box(mid,4.122f,v,width,.236f,.177f,Frame,Steel);
                g.Box(mid,5.17f,v,width,.111f,.24f,0x70513d,Timber);
                g.Box(mid,5.987f,v,width,.054f,.097f,Frame,Timber);
                g.Box(mid,6.561f,v,width,.294f,.137f,IvoryPaint,Timber);
                g.Box(mid,6.424f,v,width,.081f,.178f,Sage,Steel);
                for(int j=0;j<=frames;j++)
                {
                    float x=left+width*j/frames;
                    bool post=j%3==0 || j==frames;
                    g.Box(x,post?5.336f:5.801f,v,post?.132f:.058f,post?2.69f:1.226f,
                        post?.161f:.099f,post?Frame:Sage,Timber);
                    if(j<frames)g.Box(x+width*.5f/frames,5.816f,v,.036f,1.234f,.065f,Sage,Timber);
                }
            }
            Wall(-12.89f,12.89f,t*79.981f);
            Wall(-12.89f,-Island-1.416f,t*72.05f);
            Wall(-Island+1.416f,Island-1.416f,t*72.05f);
            Wall(Island+1.416f,12.89f,t*72.05f);
            g.Box(0,6.736f,z,25.95f,.137f,8.32f,0xd0c9b6,Soffit);
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*12.883f;
                g.Box(x,5.367f,z,.137f,2.759f,8.016f,IvoryPaint,Timber);
                g.Box(x,4.121f,z,.213f,.239f,8,Frame,Steel);
                g.Box(x,5.592f,z,.193f,1.358f,6.45f,Frame,Steel);
                g.Box(x,5.592f,z,.207f,1.226f,6.291f,0x576360,Window);
                for(int k=-3;k<=3;k++)g.Box(x,5.592f,z+k*.952f,.24f,1.23f,.067f,0x929889,Steel);
                g.Box(x,5.913f,z,.238f,.044f,6.29f,Nickel,Steel);
                g.Box(0,6.994f,z+2.14f*s,26.39f,.122f,4.435f,Flashing,Steel,pitch:s*9);
                g.Box(0,6.706f,z+s*4.189f,26.42f,.247f,.162f,Frame,Timber);
                for(int j=-13;j<=13;j++)
                    g.Box(j,7.083f,z+2.14f*s,.067f,.066f,4.399f,0x58594e,Steel,pitch:s*9);
                for(int j=0;j<4;j++)
                    g.Box(0,6.555f,z+s*(.6f+j*1.051f),25.71f,.118f,.092f,0x928a76,Timber);
                for(int j=-3;j<=3;j++)
                {
                    g.Box(j*3.61f,6.406f,z+s*1.77f,2.331f,.154f,.303f,Nickel,Steel);
                    for(int k=-1;k<=1;k+=2)
                        g.Box(j*3.61f,6.308f,z+s*1.77f+k*.068f,2.231f,.058f,.088f,0xe4efdb,Lamp);
                }
                // Direction panels face the crossing and repeat over the
                // correct staircase. The low walls between stairs stay solid.
                float u=s*Island;
                BridgeSign(g,root,s,t,u,z-3.515f*t,false);
                BridgeSign(g,root,s,t,u,z+3.809f*t,true);
                for(int k=-1;k<=1;k+=2)
                {
                    float p=u+3*k;
                    g.Box(p,4.811f,z+3.859f*t,1.88f,1.24f,.151f,Frame,Steel);
                    g.Box(p,4.811f,z+3.756f*t,1.795f,1.162f,.074f,White,Poster+(s>0?1:0)+(k>0?2:0));
                }
            }
            g.Box(0,7.357f,z,26.461f,.171f,.241f,RoofCap,Steel);
            // Centre each stair opening in its own bay. A uniform spacing
            // ran the third tie straight through the first track number.
            for(int j=-4;j<=4;j++)
            {
                float x=Mathf.Abs(j)==3?Mathf.Sign(j)*(2*Island-6.30f):3.15f*j;
                g.Box(x,6.498f,z,.15f,.323f,7.894f,Frame,Timber);
            }
        }
        const int RoofCap=0x525856;
    }
}
