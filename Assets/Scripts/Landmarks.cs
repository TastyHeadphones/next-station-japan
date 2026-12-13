using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    public sealed partial class Station
    {
        void Landmarks()
        {
            // Forecourt paving, shop awnings, street furniture and local landmarks.
            g.Box(-40,-.91f,0,22,.16f,44,0x535c66,Stone);
            for(int i=-4;i<=4;i++) g.Box(-38,-.817f,3.7f*i,.12f,.035f,1.97f,White);
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(-16.5f,.33f,8.8f*s,7.21f,.66f,.21f,Dark,Stone);
                g.Box(-26,.27f,s*7.89f,3.337f,.54f,1.19f,0x858783,Stone);
                for(int h=-2;h<=2;h++)g.Oval(-26+h*.56f,.7f,s*7.89f,.58f,.499f,.512f,0x699656,Leaf);
                g.Box(-28.45f,2.12f,s*6.63f,.114f,4.24f,.12f,Ink,Metal);
                g.Box(-28.17f,4.1f,s*6.63f,.74f,.15f,.27f,Ink);
                g.Box(-28.07f,4.014f,s*6.63f,.534f,.068f,.206f,White,Lamp);
                g.Box(-25.6f,.007f,s*3.98f,5.89f,.02f,.062f,accent);
                g.Box(-23.245f,1.315f,s*8.45f,.196f,2.63f,.168f,Dark);
                g.Box(-24.74f,2.586f,s*8.45f,3.34f,.219f,.266f,accent);
            }
            switch(id)
            {
                case 0: Arcade();break;
                case 1: Garden();break;
                case 2: Harbour();break;
            }
            g.Bake("Forecourt • "+Line.Names[id],root);
        }

        void Arcade()
        {
            int[] colours={0xe36a3f,0x237c87,0xd2a044,0xba4b5d};
            string[] boards={"食\n堂","書\n店","喫\n茶","旅\n館"};
            for(int j=0;j<4;j++)
            {
                float z=16*j-23;
                float x=13+j%2*2;
                g.Box(x,3.711f,z,.65f,6.282f,1.785f,Dark,Metal);
                g.Box(x-.117f,3.775f,z,.659f,5.965f,1.606f,colours[j],Lamp);
                Label(root,boards[j],x-.472f,3.88f,z,1.077f,White,90);
                for(int h=-1;h<=1;h++) g.Box(x+2,h*2.53f+3.7f,z,4.841f,.111f,.189f,Chrome,Metal);
            }
            for(int i=-2;i<=2;i++)
            {
                float z=i*3.21f;
                g.Box(-30.877f,1.624f,z,.665f,3.63f,3.177f,0x545758);
                g.Box(-30.521f,1.708f,z,.035f,2.965f,2.916f,Glass,Window);
                g.Box(-30.14f,3.129f,z,.96f,.188f,3.18f,colours[(i+2)%4],roll:-13);
                g.Box(-30.303f,2.74f,z,.227f,.516f,3.132f,White,Lamp);
                Label(root,i%2==0?"朝凪商店街":"ASANAGI",-30.16f,2.74f,z,.308f,Ink,-90);
                g.Box(-30.449f,1.277f,z,.096f,2.404f,.12f,Chrome);
            }
            g.Box(-30.842f,5.194f,0,1,3.508f,16.14f,0x913f38);
            g.Box(-30.029f,5.156f,0,.83f,2.676f,14.2f,0x126776,Lamp);
            Label(root,"朝凪  •  CENTRAL",-29.594f,5.17f,0,1.34f,White,-90,14);
        }

        void Garden()
        {
            const int wood=0x824437;
            for(int i=-6;i<=6;i++)
            {
                float z=i*1.202f;
                g.Box(-20.61f,3.522f,z,.082f,.641f,.078f,wood);
                g.Oval(-20.61f,3.016f,z,.229f,.341f,.232f,i%2==0?0xed6746:0xffca83,Lamp,12);
                for(int s=-1;s<=1;s+=2) g.Box(-20.61f,3.016f+s*.296f,z,.209f,.09f,.207f,Ink);
                g.Box(-8.98f,1.575f,z+16,.145f,1.055f,.116f,wood);
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=-33, z=s*5.2f;
                g.Rod(new(x,-1.01f,z),new(x,4,z),.415f,wood,0,11,.195f);
                for(int k=0;k<9;k++)
                {
                    float a=k*2.399f;
                    float h=3.9f+k*.357f;
                    float xx=x+Mathf.Cos(a)*2.48f, zz=z+Mathf.Sin(a)*2.32f;
                    g.Rod(new(x,1.567f,z),new(xx,h,zz),.152f,wood,0,7,.066f);
                    g.Oval(xx,h,zz,2,1.875f,2.13f,0x7ba652,Leaf);
                }
                g.Box(-6.23f,2.614f,6.29f*s,.412f,.705f,.395f,0xffcb83,Lamp);
                g.Box(-6.23f,3.236f,6.29f*s,.06f,.714f,.062f,wood);
                g.Box(-6.23f,2.948f,6.29f*s,.514f,.095f,.462f,wood);
            }
            g.Box(-29.11f,1,0,.408f,2,4.04f,wood);
            g.Box(-28.888f,1.182f,0,.087f,1.334f,3.838f,White);
            Label(root,"川森公園",-28.802f,1.224f,0,.521f,wood,-90);
        }

        void Harbour()
        {
            g.Rod(new(42,-5,38),new(42,2.4f,38),8.245f,0x6c747a,Stone,14,5.502f);
            g.Rod(new(42,2.4f,38),new(42,15,38),2.117f,White,0,18,1.267f);
            g.Rod(new(42,8,38),new(42,11.68f,38),1.788f,0xd55543,0,18,1.54f);
            g.Rod(new(42,14.73f,38),new(42,15.38f,38),1.84f,Ink,0,18);
            g.Rod(new(42,15.38f,38),new(42,16.85f,38),1.04f,0xffda8a,Lamp,16);
            g.Rod(new(42,16.88f,38),new(42,18,38),1.7f,Coral,0,16,.125f);
            for(int j=-1;j<=1;j++)
            {
                float z=4.969f*j;
                g.Box(-30.953f,1.438f,z,2.49f,3.09f,4.85f,White);
                g.Box(-29.655f,1.32f,z,.161f,2.32f,4.227f,Glass,Window);
                for(int i=-5;i<=5;i++)
                    g.Box(-29.274f,2.841f,z+.44f*i,1.342f,.131f,.446f,i%2==0?accent:White,roll:-16);
                g.Box(-29.541f,.451f,z,.39f,.14f,4.478f,0x996347);
            }
            g.Box(-29.873f,3.757f,0,.371f,1.494f,8.451f,accent);
            Label(root,"茜浜   •   MARINA",-29.661f,3.717f,0,.737f,White,-90,9);
        }
    }
}
