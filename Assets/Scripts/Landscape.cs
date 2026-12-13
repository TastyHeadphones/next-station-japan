using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    public sealed class Landscape
    {
        readonly Geometry g = new();
        readonly System.Random random = new(728);
        readonly Transform root;
        readonly int[] walls = {0xcfb9a3,0xabb8ba,0xe3daca,0xc49379,0xe2cfb6,0xa6a49a};
        readonly int[] roofs = {0x536774,0x824f41,0x505861,0x416c75};
        readonly int[] trees = {0x6d9657,0x537a4d,0x799d51,0x44785f};
        float R(float min, float max) => min+(float)random.NextDouble()*(max-min);
        int Pick(int[] set) => set[random.Next(set.Length)];

        public Landscape(Transform parent)
        {
            root = Root("Shiosai coast",parent);
            g.Box(0,-5,710,910,.1f,2200,0x33889d,Water);
            g.Bake("Sagari Bay",root);
            for(int z=-224;z<=1632;z+=64)
            {
                Track(z);
                Town(z);
                g.Bake("Kilometre "+(z*.001f).ToString("F3"),root);
            }
            for(int i=0;i<68;i++)
            {
                float x = i%2==0?-1:1;
                float z = R(-260,1700);
                g.Oval(x*(x>0&&z>1000?R(250,329):R(152,279)),-33,z,R(72,141),R(61,131),R(72,151),0x547881,0,13);
            }
            for(int s=-1;s<=1;s+=2)
                for(int j=-2;j<=2;j++) g.Oval(j*73,-28,s<0?-212:1624,126,R(48,103),91,0x537684,0,14);
            g.Bake("Coastal range",root);
        }

        void Track(float z)
        {
            g.Box(2,-1.852f,z,8.63f,1.216f,64,0x646467,Stone);
            for(int i=0;i<2;i++)
            {
                float x=4.18f*i;
                g.Box(x,-1.248f,z,3.61f,.152f,64,0x635959,Stone);
                for(int s=-1;s<=1;s+=2)
                {
                    g.Box(x+s*.61f,-1.144f,z,.135f,.173f,64,0x6f5142,Metal);
                    g.Box(x+s*.61f,-1.054f,z,.098f,.031f,64,Chrome,Metal);
                }
                for(int j=0;j<96;j++) g.Box(x,-1.191f,z+j*2/3f-32,2.326f,.145f,.233f,0x958777,Stone);
                g.Box(x,4.35f,z,.024f,.028f,64,Ink);
                g.Box(x,5.43f,z,.019f,.026f,64,Ink);
                for(int j=-4;j<4;j++) g.Box(x,4.89f,z+j*8,.016f,1.069f,.018f,Dark);
            }
            for(int k=-1;k<=0;k++)
            {
                float a=z+k*32+12;
                g.Rod(new(7.14f,-1.86f,a),new(7.14f,6.25f,a),.192f,0x818485,Stone,10,.129f);
                g.Box(3.05f,5.792f,a,8.361f,.147f,.18f,0x53636c,Metal);
                g.Box(5.72f,5.155f,a,3.04f,.097f,.186f,Dark,Metal,roll:-24);
                for(int j=0;j<2;j++)
                {
                    g.Box(4.18f*j,5.47f,a,.068f,.617f,.063f,Ink);
                    for(int n=0;n<4;n++) g.Box(4.18f*j,5.603f-n*.108f,a,.239f,.071f,.208f,Chrome);
                }
                g.Box(7.11f,1.27f,a,.388f,.609f,.37f,Yellow);
                for(int j=0;j<3;j++) g.Box(7.11f,1.47f-j*.194f,a,.398f,.099f,.388f,Ink);
            }
            bool bridge=z>=416 && z<=544;
            if(bridge)
            {
                g.Box(2,-3.26f,z,6,2.93f,1.88f,0xabb2ac,Stone);
                for(int s=-1;s<=1;s+=2)
                {
                    g.Box(2+s*4.31f,-.57f,z,.29f,1.468f,64,0x973e2e);
                    for(int i=-4;i<4;i++) g.Box(2+s*4.44f,-.555f,z+i*8,.124f,1.6f,.305f,Coral);
                }
            }
        }

        void Town(int z)
        {
            if (z>=416 && z<=544) return;
            bool city=z<288, coast=z>928;
            for(int side=-1;side<=1;side+=2)
            {
                if (side==1 && coast)
                {
                    g.Box(6.79f,-2.875f,z,5.6f,3.249f,64,0xa8a698,Stone);
                    for(int i=0;i<6;i++) g.Oval(R(10,18),-4.6f,z+R(-32,32),R(1,2.6f),R(1,2.4f),2,0x68757a);
                    if (z%192==32)
                    {
                        g.Box(62,-4.25f,z,3,1.5f,10,White);
                        g.Box(62,1,z,.127f,10,.124f,Ink);
                        g.Face(new(62,6,z),new(62,-3,z-4),new(62,-3,z),new(62,6,z),White);
                    }
                    continue;
                }
                g.Box(side*89,-2.135f,z,178,1.66f,64,city?0x939494:0x8c9a60,Stone);
                g.Box(side*35,-1.288f,z,7,.06f,64,0x606568,Stone);
                for(int j=0;j<16;j++) g.Box(side*35,-1.25f,z+j*4-32,.1f,.022f,2,White);
                for(int j=-2;j<2;j++)
                {
                    float a=z+j*16+8;
                    bool station=false;
                    foreach(float stop in Line.Stops)
                        if (Mathf.Abs(a-stop)<32) station=true;
                    float x=side<0 ? (station ? -45 : -16) : 19;
                    if(!city && !station && random.Next(3)==0)
                    {
                        for(int k=0;k<10;k++) g.Box(x+side*k*1.18f,-1.226f,a,.872f,.23f,13.4f,0xafac57,Leaf);
                    }
                    else House(x,a,city ? random.Next(2,7):random.Next(1,3),side);
                    if(city || random.Next(2)==0) House(x+side*R(23,51),a+4,city ? random.Next(4,13):random.Next(1,4),side);
                    for(int k=0;k<3;k++)
                    {
                        float tx=side<0 ? (station ? -31 : R(-9,-5)) : R(9,12);
                        if(!city || k==0) Tree(tx,a+R(-7,7),R(2.6f,6.3f));
                    }
                    if(side>0 || !station)
                    {
                        float xFence=side<0?-3.22f:8.4f;
                        g.Box(xFence,-.85f,a,.24f,.93f,16,0xb7b6ae,Stone);
                        g.Box(xFence,.29f,a,.092f,.07f,16,Dark,Metal);
                        for(int k=-4;k<4;k++)g.Box(xFence,-.07f,a+2*k,.081f,.79f,.075f,Dark,Metal);
                        g.Box(xFence,-.09f,a,.051f,.039f,16,Dark);
                    }
                    float pole=side<0?-30:29;
                    g.Rod(new(pole,-1.32f,a),new(pole,7.46f,a),.163f,0x5d5f62,Stone,7,.102f);
                    g.Box(pole,7.08f,a,2.413f,.117f,.094f,Ink);
                    for(int k=-1;k<=1;k++) g.Box(pole+k,7.15f,a,.031f,.032f,16,Ink);
                }
            }
        }

        void Tree(float x,float z,float size)
        {
            g.Rod(new(x,-1.32f,z),new(x,size*.56f,z),.18f,0x584234,0,6,.078f);
            for(int i=0;i<5;i++)
            {
                float angle=i*1.57f;
                float radius=i==4?0:size*.206f;
                float w=R(.23f,.36f)*size;
                float px=x+Mathf.Sin(angle)*radius, pz=z+Mathf.Cos(angle)*radius;
                float py=size*(i==4 ? .74f:.53f);
                g.Oval(px,py,pz,w,w*1.14f,w,Pick(trees),Leaf,7);
                g.Rod(new(x,0,z),new(px,py,pz),.082f,0x554137,0,5,.037f);
                for(int j=0;j<3;j++)
                {
                    float r=(i*3+j)*2.54f;
                    g.Oval(px+w*Mathf.Cos(r),py+w*(.29f+j*.12f),pz+w*Mathf.Sin(r),w*.43f,w*.45f,w*.43f,trees[(i+j)%3],Leaf,5);
                }
            }
        }

        void House(float x,float z,int floors,int side)
        {
            float h=floors*2.976f, top=h-1.3f;
            int c=Pick(walls);
            g.Box(x,h*.5f-1.33f,z,9.65f,h,11,c);
            if(floors<=2)
            {
                int roof=Pick(roofs);
                for(int j=-1;j<=1;j++)
                    g.Box(x+j*2.58f,top+.451f,z,5.779f,.227f,11.89f,roof,Stone,roll:-j*17);
                g.Box(x,top+.385f,z,6,.949f,10.88f,c);
            }
            else
            {
                g.Box(x,top,z,10,.26f,11.5f,0xc7c7bf,Stone);
                g.Box(x+1,top+.856f,z+2,3.55f,1.644f,3.64f,0xbab7ae);
                g.Rod(new(x-1.78f,top,z-2),new(x-1.78f,top+2.05f,z-2),1.07f,Chrome,Metal,10);
            }
            for(int i=0;i<floors;i++)
            {
                float y=i*2.96f+.29f;
                for(int j=-1;j<=1;j++)
                {
                    bool warm=random.Next(10)<2;
                    g.Box(x-side*4.852f,y,z+j*3.387f,.134f,1.477f,2.198f,warm?0xe9b782:0x486373,warm?Lamp:Window);
                    g.Box(x-side*4.948f,y,z+j*3.387f,.08f,1.563f,.067f,Chrome);
                    g.Box(x+j*2.846f,y,z,1.75f,1.583f,11.085f,0x496176,Window);
                }
                g.Box(x-side*5.284f,y-1.24f,z,1.443f,.147f,10.98f,c);
                g.Box(x-side*5.936f,y-.875f,z,.094f,.721f,10.974f,0xb1b1a3);
                g.Box(x-side*5.954f,y-.351f,z,.066f,.064f,10.963f,Ink);
            }
        }
    }
}
