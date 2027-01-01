using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    sealed partial class TokyoScenery
    {
        const float RoadY=-1.16f;
        const int LaneCars=6;
        readonly Transform[] traffic=new Transform[4*LaneCars];
        bool Rural=>line.Code is "JX" or "JI" or "JE";

        void Frontage(int side,int block)
        {
            float X(float x)=>side*x;
            const int marking=0xe6dfc8;
            // The road surface, gutter and sidewalk continue across every
            // 48 m join. Leave the original elevated railway wall in place.
            g.Box(X(18.6f),RoadY-.095f,0,6.6f,.19f,Length,0x464649,Cement);
            g.Box(X(15.13f),RoadY-.14f,0,.34f,.54f,Length,0x958f85,Cement);
            g.Box(X(25.25f),RoadY-.068f,0,6.7f,.396f,Length,0x998f7e,Paving);
            for(int s=-1;s<=1;s+=2)
            {
                float x=18.6f+s*3.31f;
                g.Box(X(x),RoadY+.066f,0,.16f,.185f,Length,0xbeb6a8,Cement);
                g.Box(X(x-s*.18f),RoadY+.008f,0,.2f,.015f,Length,0x655e54,Cement);
                g.Box(X(x-s*.43f),RoadY+.009f,0,.092f,.012f,Length,marking,Grip);
                for(int n=-1;n<=1;n++)
                {
                    float z=n*16+3;
                    g.Box(X(x-s*.18f),RoadY+.021f,z,.184f,.017f,.62f,0x292e2d,Steel);
                    for(int j=-2;j<=2;j++)
                        g.Box(X(x-s*.18f),RoadY+.032f,z+j*.11f,.18f,.018f,.021f,Nickel,Steel);
                }
                // Worn running bands separated by the dashed centre line.
                for(int wheel=-1;wheel<=1;wheel+=2)
                    g.Box(X(18.6f+s*1.6f+wheel*.69f),RoadY+.002f,0,.4f,.004f,Length,0x414142,Cement);
            }
            for(int j=-3;j<3;j++)
                g.Box(X(18.6f),RoadY+.009f,4+8*j,.116f,.015f,3.84f,marking,Grip);

            // Small utility cuts sit inside one lane, clear of the paint.
            float coverX=X(18.6f+(block%2==0?1.18f:-1.18f));
            float coverZ=side*(block%5)*3.35f;
            g.Box(coverX,RoadY+.004f,coverZ,1.12f,.006f,1.56f,0x383a3b,Cement,yaw:side*4);
            Vector3 cover=new(coverX,RoadY+.008f,coverZ);
            g.Rod(cover,cover+Vector3.up*.005f,.357f,0x242625,Steel,16);
            g.Rod(cover+Vector3.up*.005f,cover+Vector3.up*.01f,.308f,0x58544c,Steel,16);
            for(int j=-2;j<=2;j++)
                g.Box(coverX+j*.092f,RoadY+.021f,coverZ,.019f,.005f,.515f-.044f*j*j,0x262727,Steel);

            for(int pole=-1;pole<=1;pole+=2)
            {
                float x=X(22.47f),z=pole*12;
                g.Rod(new(x,RoadY,z),new(x,6.58f,z),.143f,0x969289,Cement,8,.092f);
                for(int b=0;b<3;b++)
                    g.Box(x,RoadY+.57f+b*.32f,z,.3f,.146f,.305f,0xdba53c,Enamel);
                g.Box(x,6.15f,z,1.83f,.094f,.103f,0x424342,Steel);
                g.Rod(new(x,3.55f,z),new(X(20.94f),4.34f,z),.048f,Nickel,Steel,6);
                g.Box(X(20.8f),4.32f,z,.74f,.13f,.22f,0x606560,Steel);
                g.Box(X(20.8f),4.247f,z,.63f,.041f,.18f,0xffebbd,Backlit);
                if((block+pole+side)%3==0)
                {
                    g.Box(x-side*.38f,5.04f,z,.53f,.84f,.58f,0x53625f,Steel);
                    g.Box(x-side*.38f,5.5f,z,.62f,.093f,.66f,0x303432,Steel);
                }
                for(int w=-1;w<=1;w++)
                {
                    float wire=x+w*.69f;
                    g.Box(wire,6.27f,z,.116f,.202f,.122f,Cream,Porcelain);
                    // Half-spans meet at the low point at both tile boundaries.
                    for(int k=-2;k<2;k++)
                    {
                        Vector3 P(int n)=>new(wire,6.39f-.102f*Mathf.Abs(n)*(4-Mathf.Abs(n)),z+n*6);
                        Vector3 a=P(k),b=P(k+1),t=new(.01f,.017f,0);
                        g.Face(a-t,a+t,b+t,b-t,Black);g.Face(b-t,b+t,a+t,a-t,Black);
                    }
                }
            }
        }

        void ShopBlade(int side,float wall,float z,bool blue)
        {
            float x=side*(wall-.79f),y=RoadY+4.99f;
            int ink=blue?0x254363:0x9a3425;
            g.Box(x,y,z,1.31f,2.92f,.246f,0x413e37,Steel);
            g.Box(x,y,z,1.215f,2.813f,.26f,ink,Enamel);
            for(int d=-1;d<=1;d+=2)
            {
                g.Box(side*(wall-.04f),y+d*.96f,z,.38f,.093f,.104f,Nickel,Steel);
                g.Box(x,y+d*1.21f,z,1.225f,.079f,.271f,Cream,Enamel);
                g.Box(x,y+d*1.325f,z,1.225f,.031f,.271f,Cream,Enamel);
            }
            // A two-sided enamel crest faces approaching road traffic.
            void Disc(float radius,float depth,int colour)=>
                g.Rod(new(x,y+.42f,z-depth),new(x,y+.42f,z+depth),radius,colour,Enamel,16);
            Disc(.494f,.14f,Cream);
            Disc(.391f,.15f,ink);
            Disc(.217f,.16f,Cream);
            for(int j=-1;j<=1;j++)
                g.Box(x+j*.301f,y-.61f,z,.145f,.643f,.294f,Cream,Enamel,roll:22);
            g.Box(side*(wall-1.436f),y,z,.055f,2.91f,.254f,ink,Enamel);
        }

        void Fleet()
        {
            for(int i=0;i<traffic.Length;i++)
            {
                int variant=(i+i/LaneCars)%4;
                if(i<4)
                {
                    Sedan(variant);
                    traffic[i]=g.Bake("Street traffic "+variant,root);
                }
                else traffic[i]=Object.Instantiate(traffic[variant],root);
                traffic[i].localRotation=Quaternion.Euler(0,Heading(i/LaneCars)>0?0:180,0);
            }
        }

        static int Heading(int lane)=>lane%2==0?1:-1;
        internal static float LaneX(int lane)=>(lane<2?-18.6f:18.6f)-Heading(lane)*1.6f;

        // Evaluate motion in route space so the train can overtake a car
        // without carrying it along when the scenery tiles are recycled.
        internal static float RoadZ(int lane,int slot,double clock,double along,double span)
        {
            double speed=lane switch {0=>7.6,1=>9.1,2=>8.4,_=>6.8};
            // Offset the queues so opposing cars do not pass in formation.
            double phase=lane switch {0=>37,1=>59,2=>92,_=>111};
            double z=Heading(lane)*speed*clock+slot*(span/LaneCars)+phase-along;
            return (float)(z-span*System.Math.Floor((z+span*.5)/span));
        }

        void MoveTraffic(double along,double clock)
        {
            for(int i=0;i<traffic.Length;i++)
            {
                int lane=i/LaneCars;
                float z=RoadZ(lane,i%LaneCars,clock,along,grid.TrafficSpan);
                var car=traffic[i];
                double centre=along+z;
                bool OnRoad(double d)=>streets[AlignmentGrid.Slot(grid.Nearest(d))].gameObject.activeSelf;
                bool visible=OnRoad(centre-2.5f)&&OnRoad(centre+2.5f);
                if(car.gameObject.activeSelf!=visible)car.gameObject.SetActive(visible);
                if(visible)car.localPosition=new(LaneX(lane),RoadY,z);
            }
        }

        // Connect clipped corners at the sill, waist, windows and roof.
        // Each car is still baked once, with no separate window renderers.
        void Coachwork(int paint,bool wagon)
        {
            Vector3[] Ring(float y,float x,float rear,float front,float cut)=>new Vector3[]
            {
                new(x,y,rear+cut),new(x,y,front-cut),new(x-cut,y,front),new(-x+cut,y,front),
                new(-x,y,front-cut),new(-x,y,rear+cut),new(-x+cut,y,rear),new(x-cut,y,rear)
            };
            void Band(Vector3[] lower,Vector3[] upper,int colour,int finish)
            {
                for(int j=0;j<8;j++)
                {
                    int k=(j+1)%8;
                    g.Face(lower[j],upper[j],upper[k],lower[k],colour,finish);
                }
            }
            void Cap(Vector3[] p)
            {
                g.Face(p[0],p[5],p[4],p[1],paint,Enamel);
                g.Face(p[1],p[4],p[3],p[2],paint,Enamel);
                g.Face(p[0],p[7],p[6],p[5],paint,Enamel);
            }
            var skirt=Ring(.29f,.78f,-2.17f,2.17f,.125f);
            var waist=Ring(.48f,.855f,-2.26f,2.26f,.094f);
            var crease=Ring(.755f,.855f,-2.26f,2.26f,.094f);
            var deck=Ring(.876f,.808f,-2.2f,2.17f,.123f);
            Band(skirt,waist,paint,Enamel);
            Band(waist,crease,paint,Enamel);
            Band(crease,deck,paint,Enamel);
            Cap(deck);
            var belt=Ring(.875f,.795f,wagon?-2.15f:-1.68f,1.28f,.083f);
            var eave=Ring(1.353f,.703f,wagon?-2.015f:-1.17f,.817f,.088f);
            var crown=Ring(1.427f,.631f,wagon?-1.94f:-1.103f,.733f,.116f);
            for(int j=0;j<8;j+=2)
                g.Face(belt[j],eave[j],eave[j+1],belt[j+1],0x293b46,GlassBlack);
            Band(eave,crown,paint,Enamel);
            Cap(crown);
            for(int j=0;j<8;j+=2)
            {
                int k=j+1;
                g.Rod(eave[j],eave[k],.018f,Nickel,Bright,6);
                g.Rod(belt[j],belt[k],.021f,Nickel,Bright,6);
                g.Rod(belt[k],eave[k],.042f,paint,Enamel,6);
                g.Rod(belt[j],eave[j],.042f,paint,Enamel,6);
                g.Face(belt[k],eave[k],eave[(k+1)%8],belt[(k+1)%8],paint,Enamel);
            }
            for(int s=-1;s<=1;s+=2)
            {
                void Post(float z,float lean)=>g.Rod(new(s*.797f,.88f,z),
                    new(s*.709f,1.35f,z+lean),.041f,paint,Enamel,6);
                Post(-.142f,-.054f);
                if(wagon)Post(-1.21f,.067f);
                foreach(float z in new[]{-1.125f,-.142f,.964f})
                    g.Box(s*.856f,.611f,z,.007f,.285f,.012f,0x373839,Rubber);
                for(int j=0;j<2;j++)
                    g.Box(s*.865f,.747f,-.95f+.989f*j,.028f,.034f,.157f,Aluminium,Bright);
                g.Box(s*.855f,.374f,0,.038f,.047f,2.1f,Nickel,Bright);
            }
        }

        void Sedan(int variant)
        {
            bool taxi=variant==0,wagon=variant==1;
            int paint=variant switch {0=>0xce933c,1=>0xc5c1af,2=>0x445a60,_=>0x653735};
            g.Box(0,.29f,0,1.47f,.18f,4.12f,Black,Rubber);
            g.Box(0,.027f,0,1.58f,.007f,4.08f,0x222324,Cement);
            Coachwork(paint,wagon);
            if(wagon)
            {
                for(int k=-1;k<=1;k+=2)
                {
                    g.Box(k*.58f,1.465f,-.53f,.044f,.091f,2.62f,Nickel,Bright);
                    g.Box(0,1.504f,-.53f+k*.91f,1.25f,.043f,.056f,Nickel,Bright);
                }
            }
            if(taxi)g.Box(0,1.52f,-.15f,.486f,.184f,.16f,0xffe3a9,Backlit);
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(0,.421f,s*2.276f,1.758f,.11f,.106f,Nickel,Bright);
                g.Box(0,.544f,s*2.284f,.32f,.158f,.045f,0xe9e5cf,Enamel);
                g.Box(s*.862f,.708f,0,.029f,taxi?.113f:.032f,4.46f,taxi?0xf5e7c2:Nickel,Enamel);
                g.Box(s*.627f,.65f,-2.269f,.354f,.143f,.037f,0x842a22,Enamel);
                g.Box(s*.627f,.65f,2.269f,.341f,.16f,.037f,0xe2dfc8,Bright);
                g.Rod(new(s*.712f,.863f,1.51f),new(s*.854f,.988f,1.46f),.022f,Nickel,Bright,6);
                g.Box(s*.858f,1.007f,1.46f,.136f,.084f,.075f,Nickel,Bright);
                for(int t=-1;t<=1;t+=2)
                {
                    float z=t*1.417f;
                    g.Rod(new(s*.85f,.354f,z),new(s*.862f,.354f,z),.349f,Black,Rubber,16);
                    g.Rod(new(s*.72f,.316f,z),new(s*.89f,.316f,z),.316f,Black,Rubber,16);
                    g.Rod(new(s*.891f,.316f,z),new(s*.906f,.316f,z),.191f,Nickel,Bright,14);
                    g.Rod(new(s*.906f,.316f,z),new(s*.929f,.316f,z),.116f,Aluminium,Bright,12,.072f);
                }
            }
            g.Box(0,.715f,2.263f,.86f,.149f,.054f,Black,Steel);
            for(int j=0;j<3;j++)g.Box(0,.67f+j*.045f,2.296f,.86f,.011f,.012f,Nickel,Bright);
        }
    }
}
