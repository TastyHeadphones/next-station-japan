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
        internal static float RoadZ(int lane,int slot,double clock,float travel,int direction)
        {
            const double span=672;
            double speed=lane switch {0=>7.6,1=>9.1,2=>8.4,_=>6.8};
            // Offset the queues so opposing cars do not pass in formation.
            double phase=lane switch {0=>37,1=>59,2=>92,_=>111};
            double z=Heading(lane)*speed*clock+slot*(span/LaneCars)+phase-direction*travel;
            return (float)(z-span*System.Math.Floor((z+span*.5)/span));
        }

        void MoveTraffic(float travel,int direction,double clock)
        {
            for(int i=0;i<traffic.Length;i++)
            {
                int lane=i/LaneCars;
                float z=RoadZ(lane,i%LaneCars,clock,travel,direction);
                var car=traffic[i];
                float centre=travel+direction*z;
                bool OnRoad(float d)
                {
                    int tile=Mathf.RoundToInt(d/Length);
                    return streets[(tile+Count/2+Count)%Count].gameObject.activeSelf;
                }
                bool visible=OnRoad(centre-2.5f)&&OnRoad(centre+2.5f);
                if(car.gameObject.activeSelf!=visible)car.gameObject.SetActive(visible);
                if(visible)car.localPosition=new(LaneX(lane),RoadY,z);
            }
        }

        void Sedan(int variant)
        {
            bool taxi=variant==0,wagon=variant==1;
            int paint=variant switch {0=>0xce933c,1=>0xc5c1af,2=>0x445a60,_=>0x653735};
            g.Box(0,.29f,0,1.47f,.18f,4.12f,Black,Rubber);
            g.Box(0,.59f,0,1.71f,.49f,4.52f,paint,Enamel);
            g.Box(0,.853f,0,1.68f,.088f,4.45f,paint,Enamel);
            if(wagon)
            {
                g.Box(0,1.11f,-1.665f,1.54f,.48f,.96f,0x334049,GlassBlack);
                g.Box(0,1.387f,-1.687f,1.56f,.087f,.98f,paint,Enamel);
                for(int k=-1;k<=1;k+=2)
                {
                    g.Box(k*.772f,1.117f,-2.101f,.073f,.481f,.092f,paint,Enamel);
                    g.Box(k*.58f,1.465f,-.53f,.044f,.091f,2.62f,Nickel,Bright);
                    g.Box(0,1.504f,-.53f+k*.91f,1.25f,.043f,.056f,Nickel,Bright);
                }
            }
            g.Box(0,1.113f,-.14f,1.54f,.48f,2.09f,0x23333d,GlassBlack);
            g.Box(0,1.387f,-.14f,1.56f,.087f,2.12f,paint,Enamel);
            if(taxi)g.Box(0,1.52f,-.15f,.486f,.184f,.16f,0xffe3a9,Backlit);
            for(int s=-1;s<=1;s+=2)
            {
                if(!wagon||s>0)g.Box(0,1.115f,s*1.21f-.14f,1.517f,.608f,.047f,0x384653,GlassBlack,pitch:-s*34);
                g.Box(0,.421f,s*2.276f,1.758f,.11f,.106f,Nickel,Bright);
                g.Box(0,.544f,s*2.284f,.32f,.158f,.045f,0xe9e5cf,Enamel);
                g.Box(s*.862f,.708f,0,.029f,taxi?.113f:.032f,4.46f,taxi?0xf5e7c2:Nickel,Enamel);
                g.Box(s*.78f,1.13f,-.14f,.048f,.47f,.074f,paint,Enamel);
                g.Box(s*.627f,.65f,-2.269f,.354f,.143f,.037f,0x842a22,Enamel);
                g.Box(s*.627f,.65f,2.269f,.341f,.16f,.037f,0xe2dfc8,Bright);
                g.Box(s*.858f,.979f,1.5f,.136f,.084f,.075f,Nickel,Bright);
                for(int t=-1;t<=1;t+=2)
                {
                    if(wagon&&t<0)g.Box(s*.77f,1.12f,-1.18f,.073f,.48f,.065f,paint,Enamel);
                    else g.Box(s*.765f,1.12f,t*1.21f-.14f,.073f,.616f,.058f,paint,Enamel,pitch:-t*34);
                    float z=t*1.417f;
                    g.Rod(new(s*.72f,.316f,z),new(s*.89f,.316f,z),.316f,Black,Rubber,12);
                    g.Rod(new(s*.891f,.316f,z),new(s*.906f,.316f,z),.174f,Nickel,Bright,10);
                }
            }
            g.Box(0,.715f,2.263f,.86f,.149f,.054f,Black,Steel);
            for(int j=0;j<3;j++)g.Box(0,.67f+j*.045f,2.296f,.86f,.011f,.012f,Nickel,Bright);
        }
    }
}
