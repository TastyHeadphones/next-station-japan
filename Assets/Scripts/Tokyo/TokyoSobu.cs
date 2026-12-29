using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    sealed partial class TokyoPlatform
    {
        // The two green belts and black suspended track cases follow the
        // construction firm's 1972 photograph. Lettering and fittings are new.
        void SobuPier(float x,float z,int side,int bay)
        {
            const int fern=0x358464;
            g.Box(x,1.76f,z,.71f,3.52f,.79f,0xd4d5c8,Porcelain);
            g.Box(x,.158f,z,.749f,.316f,.835f,0x464e4c,Terrazzo);
            g.Box(x,.328f,z,.753f,.034f,.839f,Nickel,Bright);
            for(int i=-1;i<=1;i+=2)
            {
                g.Box(x,2.39f+i*.145f,z,.731f,.226f,.812f,fern,Enamel);
                g.Box(x,.464f+i*.057f,z,.729f,.082f,.81f,fern,Porcelain);
                for(int k=-1;k<=1;k+=2)
                    g.Box(x+i*.351f,1.381f,z+k*.394f,.026f,1.577f,.026f,Aluminium,Bright);
                g.Box(x,3.116f,z+i*.435f,.877f,.688f,.14f,0xd5d7cf,Plaster);
            }
            if((bay&1)==0)
            {
                float px=x+side*.387f;
                g.Box(px,1.45f,z,.077f,1.41f,.419f,0x20282a,Steel);
                g.Box(px+side*.043f,1.45f,z,.015f,1.372f,.372f,Cream,Backlit);
                Letter("東\n京",px+side*.056f,1.557f,z,.301f,Black,-side*90);
                Letter("TOKYO",px+side*.056f,.982f,z,.081f,Black,-side*90);
            }
        }

        void SobuFinish()
        {
            // Open centre between tracks 2 and 3 with a thin line of supports.
            if(!second)
            {
                float x=mid+CentralWalk.Split;
                g.Box(x,-1.197f,0,1.08f,.24f,half*2,0x414342,Cement);
                g.Box(x,3.368f,0,1.05f,.312f,half*2,0x929585,Plaster);
                for(int i=-9;i<=9;i++)
                {
                    float z=10.8f*i;
                    g.Box(x,1.061f,z,.71f,4.39f,.93f,0x7b7c6d,Cement);
                    g.Box(x,2.547f,z,.743f,.49f,.986f,0x364c43,Steel);
                    g.Box(x,1.01f,z,.814f,2.09f,.41f,0x1c2524,Steel);
                    foreach(int k in new[]{-1,1})
                    {
                        float px=x+k*.418f;
                        g.Box(px,1.01f,z,.022f,2.018f,.366f,0xf0f2ea,Backlit);
                        Letter("と\nう\nき\nょ\nう",px+k*.018f,1.06f,z,.242f,Black,-k*90);
                    }
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=mid+s*3.71f;
                g.Box(x,.003f,0,.214f,.005f,half*2,0x696e67,Terrazzo);
                for(int i=-8;i<=8;i++)
                {
                    float z=i*10.8f+2.65f;
                    if(i%3!=0)continue;
                    int number=hand>0?(s<0?1:2):(s<0?4:3);
                    g.Box(x,2.71f,z,.872f,.848f,.265f,0x18201e,Enamel);
                    g.Box(x,3.214f,z,.086f,.236f,.09f,Nickel,Steel);
                    for(int k=-1;k<=1;k+=2)
                    {
                        g.Box(x,2.71f,z+.135f*k,.767f,.761f,.017f,0x262e2b,Enamel);
                        Letter(number.ToString(),x,2.71f,z+k*.151f,.571f,Cream,k<0?0:180);
                    }
                }
                for(int j=0;j<4;j++)
                {
                    float a=mid+s*(.42f+j*.813f);
                    g.Box(a,3.482f,(layout.South-layout.North)/2,.026f,.055f,layout.South+layout.North,0x79817a,Steel);
                }
            }
            for(float z=-layout.North+.68f;z<layout.South;z+=.668f)
                g.Box(mid,3.479f,z,6.57f,.047f,.025f,0xa1a59c,Steel);
            for(int i=-4;i<=1;i++)
            {
                float z=10.8f*i-2.7f;
                g.Box(mid,3.399f,z,1.362f,.19f,2.77f,0x525c5d,Steel);
                g.Box(mid,3.288f,z,1.283f,.044f,2.68f,0xfff4d9,Backlit);
                for(int j=-5;j<=5;j++)
                    g.Box(mid,3.243f,z+j*.24f,1.313f,.06f,.026f,Nickel,Bright);
            }
            for(int i=-2;i<=0;i++)
            {
                float z=i*21.6f+2.7f;
                g.Panel(mid,2.583f,z,2.29f,.803f,.151f,.035f,0x26332c,Enamel);
                for(int k=-1;k<=1;k+=2)
                {
                    g.Box(mid+k*.835f,3.179f,z,.034f,.44f,.041f,Nickel,Steel);
                    int yaw=k<0?0:180;
                    g.Box(mid,2.583f,z+k*.082f,2.184f,.712f,.022f,0xfffef1,Backlit);
                    Letter("と う き ょ う",mid,2.738f,z+k*.104f,.232f,Black,yaw);
                    Letter("東 京     TOKYO",mid,2.457f,z+k*.104f,.158f,Black,yaw);
                    g.Box(mid,2.295f,z+.103f*k,2.174f,.041f,.013f,trim,Enamel);
                }
            }
        }
    }
}
