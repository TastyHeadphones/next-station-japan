using UnityEngine;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    sealed partial class ShowaTrain
    {
        // The shell mesh is shared by the entire train. Keep the empty
        // frames there and print the inserts with each coach's luggage.
        readonly System.Collections.Generic.List<(int side,float z,int bay)> printFrames=new();

        internal static int PrintFinish(int campaign)=>campaign==0?Print+2:Campaign+campaign-1;

        internal static int CampaignAt(int offset,int car,int bay,int side)=>
            (offset+2*car+bay+(side>0?2:0))%5;

        // Use the same reference coach on fleets of different lengths.
        int CampaignCar(int car)=>car+5-((line.Cars-1)/2)%5;

        void FramedCard(int car,int side,float z,int bay)
        {
            int art=CampaignAt(posterOffset,CampaignCar(car),bay,side);
            PrintCard(side,side*1.26f,1.46f,z,.421f,PrintFinish(art)-Print);
        }

        void AisleCard(int car,int end,int side,float rail)
        {
            // A single horizontal spread pairs an illustrated local advert
            // with a photographic print. Alternate the order down the aisle.
            int relative=CampaignCar(car);
            int index=relative+posterOffset;
            int finish=side==end
                ?PrintFinish(CampaignAt(posterOffset,relative,0,end))
                :Poster+((index+(end>0?2:0))&3);
            g.Box(.257f*side,2.16f,rail,.511f,.299f,.008f,Geometry.White,finish);
        }

        // A printed face rather than a textured box. Reverse the four
        // corners on the outside so the lettering always reads correctly.
        void PrintCard(int side,float x,float y,float z,float width,int cell)
        {
            float h=width/3,edge=side*width*.5f;
            g.Face(new(x,y-h,z+edge),new(x,y+h,z+edge),new(x,y+h,z-edge),new(x,y-h,z-edge),
                0xffffff,Print+cell);
        }

        // One batch per coach stays attached to that particular rack, even
        // on the curved viaduct. The four door spacings use the same formula.
        void PackRacks()
        {
            for(int car=0;car<cars.Length;car++)
            {
                foreach(var frame in printFrames)FramedCard(car,frame.side,frame.z,frame.bay);
                int seed=car*7+line.Code[line.Code.Length-1];
                for(int s=-1;s<=1;s+=2)
                {
                    for(int end=-1;end<=1;end+=2)
                        AisleCard(car,end,s,end*(length-.27f)*.169f);
                    int bay=(seed+(s>0?1:0))%(line.Doors-1);
                    float a=line.Door(bay)+.7f,b=line.Door(bay+1)-.7f;
                    float mid=(a+b)*.5f;
                    float z=mid+s*Mathf.Min(.68f,(b-a)*.13f);
                    int tone=(seed+(s>0?3:0))%5;
                    int shell=tone switch {
                        0=>0x793d23,1=>0x5a3023,2=>0x4e5844,3=>0x393236,_=>0x633a2b
                    };
                    if(tone==2 || tone==3)Roll(s,z,shell);
                    else Case(s,z,shell);
                    if((seed+s)%3==0)Hat(s,mid-s*.52f);
                }
                var rack=g.Bake("網棚",cars[car]);
                rack.gameObject.layer=SaloonReflection.Layer;
            }
        }

        const int Brass=0xc39958,Binding=0x3f2a21;

        void Case(int s,float z,int colour)
        {
            float x=.924f*s;
            const float y=2.073f;
            g.Panel(x,y,z,.313f,.157f,.503f,.027f,colour,Hide);
            // Brass corners, piping along the lid, and two leather belts.
            g.Box(x,y+.015f,z,.314f,.009f,.505f,0x321f17,Hide);
            for(int k=-1;k<=1;k+=2)
            {
                float band=z+.175f*k;
                g.Panel(x,y,band,.321f,.164f,.032f,.03f,Binding,Hide);
                g.Panel(x,y,z+.246f*k,.318f,.16f,.018f,.029f,Binding,Hide);
                g.Box(s*.76f,y,band,.009f,.045f,.044f,Brass,Bright);
                g.Box(s*.754f,y,band,.006f,.032f,.028f,0x6f4a31,Hide);
                g.Box(s*.748f,y+.008f,band,.008f,.027f,.006f,Brass,Bright);
                for(int r=-1;r<=1;r+=2)
                {
                    g.Box(s*.766f,y+r*.051f,z+.231f*k,.01f,.021f,.036f,Brass,Bright);
                    g.Rod(new(s*.755f,y+r*.051f,z+.227f*k),new(s*.76f,y+r*.051f,z+.227f*k),
                        .005f,0x78562f,Steel,7);
                }
                float pivot=z+k*.087f;
                g.Box(s*.762f,y-.007f,pivot,.016f,.035f,.037f,Brass,Bright);
                g.Rod(new(s*.76f,y-.009f,pivot),new(s*.714f,y-.019f,z+k*.068f),.009f,Binding,Hide,8);
            }
            g.Tube(s*.714f,y-.019f,z,.147f,.013f,0x412c24,Hide,10);
            g.Box(x,y+.08f,z+.045f,.087f,.004f,.121f,0xdaceaa,Ivory,yaw:13);
        }

        void Roll(int s,float z,int colour)
        {
            float x=.912f*s;
            const float y=2.108f;
            g.Tube(x,y,z,.51f,.113f,colour,Cloth,24);
            for(int k=-1;k<=1;k+=2)
            {
                g.Tube(x,y,z+.246f*k,.025f,.115f,Binding,Hide,24);
                g.Tube(x,y,z+.146f*k,.033f,.117f,0xb8a57c,Cloth,24);
                g.Box(s*.794f,y,z+.146f*k,.008f,.047f,.043f,Brass,Bright);
                g.Box(s*.788f,y,z+.146f*k,.008f,.033f,.03f,0x705a39,Hide);
                g.Rod(new(s*.793f,y-.005f,z+k*.124f),new(s*.766f,y-.028f,z+k*.07f),.009f,Binding,Hide,8);
            }
            g.Tube(s*.766f,y-.028f,z,.151f,.012f,0x715239,Hide,10);
        }

        void Hat(int s,float z)
        {
            float x=.923f*s;
            Vector3 At(float y)=>new(x,y,z);
            g.Rod(At(1.996f),At(2.005f),.156f,0xa48968,Cloth,28,.165f);
            g.Rod(At(2.004f),At(2.088f),.106f,0xb49773,Cloth,28,.087f);
            g.Rod(At(2.006f),At(2.034f),.109f,0x41312b,Hide,28,.103f);
            g.Rod(At(2.088f),At(2.106f),.087f,0xb59976,Cloth,28,.067f);
        }
    }
}
