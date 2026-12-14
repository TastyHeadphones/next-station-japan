using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;
using static Shiosai.OtemachiPlan;

namespace Shiosai
{
    internal sealed partial class OtemachiStructure
    {
        // Original diagram of the playable transfer loop, in station north.
        // Each plate is physically attached to a wall at reading height.
        void Map(Transform hall,float x,float z,int yaw,string here)
        {
            var plate=Root("大手町駅構内案内",hall,new(x,1.399f,z));
            plate.localRotation=Quaternion.Euler(0,yaw,0);
            var board=new ShowaMesh(finish);
            board.Box(0,0,0,2.748f,1.537f,.073f,0x413a31,Enamel);
            board.Box(0,0,-.053f,2.691f,1.486f,.048f,0xfff6d9,Ivory);
            Label(plate,"大手町駅   乗換案内       Ōtemachi",0,.587f,-.084f,.131f,Black);
            board.Box(0,.459f,-.081f,2.55f,.01f,.008f,Black);
            void Passage(float a,float b,float w,float h) =>
                board.Box(a,b,-.091f,w,h,.018f,0x8f8370);
            Passage(-.196f,.256f,1.52f,.049f);
            Passage(-.928f,.033f,.058f,.44f);
            Passage(-.26f,-.162f,1.394f,.045f);
            Passage(.432f,.043f,.048f,.457f);
            Passage(.619f,-.162f,.417f,.048f);
            Passage(-.871f,-.316f,.05f,.29f);
            Passage(-.471f,-.455f,.846f,.045f);
            void Line(string code,float a,float b)
            {
                var line=network.Line(code);
                board.Tube(a,b,-.107f,.015f,.081f,line.Colour,Enamel,24);
                board.Tube(a,b,-.117f,.011f,.044f,Pearl,Backlit,24);
                Label(plate,line.Name,a+.323f,b+.045f,-.119f,.104f,Black);
                Label(plate,line.Roman,a+.323f,b-.065f,-.119f,.086f,Black);
            }
            Line("M",.59f,.255f);
            Line("C",-.906f,-.151f);
            Line("I",-.05f,-.455f);
            Line("T",.782f,-.156f);
            Label(plate,"大手町ビル",-.32f,.36f,-.12f,.086f,Charcoal);
            Vector2 point=here switch {
                "B"=>new(.42f,-.16f),"M"=>new(.478f,.256f),"I"=>new(-.15f,-.45f),
                "C"=>new(-.856f,-.246f),_=>new(.671f,-.158f)
            };
            board.Tube(point.x,point.y,-.143f,.016f,.053f,0xc12d17,Enamel,24);
            Label(plate,"●  現在地    You are here",.805f,-.581f,-.136f,.078f,0xad1d0b);
            board.Bake("駅構内",plate);
        }

        // Steel sashes, timber counter, aluminium ticket trays and rate boards
        // in the southern hall. The architecture is decorative, the lanes are open.
        void TicketOffice(Transform hall,OtemachiShadows shade)
        {
            const float x=212,z=197.7f;
            shade.Contact(x,z+4.65f,3.55f,4.65f);
            g.Box(x,Ceiling*.5f,z+4.66f,7.07f,Ceiling,9.32f,Mocha,Porcelain);
            g.Box(x,.123f,z,7.112f,.246f,.129f,0x4d4641,Steel);
            g.Box(x,2.637f,z-.064f,7.197f,.603f,.272f,0x62432c,Timber);
            g.Box(x,2.642f,z-.21f,5.071f,.48f,.058f,Pearl,Backlit);
            Label(hall,"き っ ぷ う り ば      Tickets",x,2.647f,z-.249f,.274f,Black);
            g.Box(x,1.005f,z-.16f,6.896f,.096f,.447f,0x805331,Timber);
            g.Box(x,.949f,z-.363f,6.887f,.049f,.041f,Aluminium,Bright);
            for(int i=-2;i<=2;i++)
            {
                float bay=x+i*1.306f;
                g.Box(bay,1.678f,z-.061f,1.231f,1.314f,.139f,Nickel,Bright);
                g.Box(bay,1.683f,z-.132f,1.172f,1.24f,.027f,0x383a35,GlassBlack);
                g.Box(bay,2.056f,z-.149f,1.174f,.037f,.038f,Aluminium,Bright);
                g.Box(bay,1.482f,z-.192f,.03f,1.12f,.051f,Nickel,Bright);
                g.Box(bay,2.181f,z-.159f,.398f,.179f,.021f,0xf5efe2,Backlit);
                Label(hall,(i+3).ToString(),bay,2.181f,z-.183f,.137f,Black);
                g.Box(bay,1.147f,z-.235f,.467f,.197f,.175f,0x403527,Steel);
                g.Box(bay,1.088f,z-.29f,.389f,.041f,.306f,Aluminium,Bright);
                g.Box(bay-.266f,1.662f,z-.173f,.36f,.52f,.018f,0xe2dbb3,Ivory);
                for(int row=0;row<6;row++)
                    g.Box(bay-.266f,1.831f-row*.071f,z-.186f,.284f,.012f,.012f,row==0?0x8d3d31:Black);
            }
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(x+s*3.54f,1.653f,z+2.2f,.075f,1.391f,3.721f,Nickel,Steel);
                g.Box(x+s*3.59f,1.652f,z+2.2f,.045f,1.285f,3.607f,0x23312d,GlassBlack);
                for(int j=0;j<6;j++)
                    g.Box(x+s*3.627f,1.65f,z+.678f+j*.6f,.038f,1.26f,.031f,Aluminium,Bright);
                Advert(new(x+s*3.55f,1.47f,z+5.6f),-s*90,s+1);
            }

            // The Tokyo-end mezzanine looks out over both tracks.
            var cabin=Root("放送室",Body,new(x,0,205.4f));
            var booth=new ShowaMesh(finish);
            booth.Box(0,4.266f,0,7.04f,1.788f,3.2f,0x9e8260,Porcelain);
            booth.Box(0,3.389f,0,7.12f,.169f,3.27f,0x574539,Steel);
            booth.Box(0,4.116f,1.607f,6.868f,1.16f,.058f,Nickel,Steel);
            booth.Box(0,4.116f,1.656f,6.781f,1.074f,.054f,0x292a29,GlassBlack);
            for(int i=-4;i<=4;i++)booth.Box(i*.746f,4.111f,1.69f,.051f,1.082f,.059f,Aluminium,Bright);
            booth.Bake("東京方面",cabin);
        }
    }
}
