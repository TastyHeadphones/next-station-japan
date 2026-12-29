using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;
using static Shiosai.OtemachiPlan;

namespace Shiosai
{
    internal sealed partial class OtemachiStructure
    {
        // Manual ticket stations. All trim stays within the existing
        // collision footprint. Both approaches see the return tray and lock.
        void TicketPillar(Vector3 gate,float yaw)
        {
            var centre=new Vector3(gate.x,0,gate.z);
            var axis=Quaternion.Euler(0,yaw,0);
            void Part(float x,float y,float z,float width,float height,float depth,int col,int type)
            {
                Vector3 p=centre+axis*new Vector3(x,y,z);
                g.Box(p.x,y,p.z,width,height,depth,col,type,yaw:yaw);
            }
            Part(0,.15f,0,.288f,.027f,.932f,Nickel,Bright);
            Part(0,1.018f,0,.272f,.034f,.925f,0x392e23,Timber);
            Part(0,1.12f,0,.244f,.023f,.832f,0x634229,Timber);
            Part(0,1.15f,0,.17f,.062f,.215f,0x3f403d,Steel);
            Part(0,1.188f,0,.19f,.023f,.23f,Nickel,Bright);
            Part(0,1.201f,0,.144f,.009f,.178f,0x443629,Timber);
            for(int s=-1;s<=1;s+=2)
            {
                Part(0,.585f,s*.452f,.217f,.756f,.026f,0x48463d,Steel);
                Part(0,.585f,s*.467f,.194f,.732f,.014f,0x9c937b,Enamel);
                Part(0,.858f,s*.477f,.151f,.063f,.021f,0x5c5347,Steel);
                Part(0,.858f,s*.489f,.11f,.03f,.007f,0x25211c,Grip);
                Part(0,.894f,s*.484f,.152f,.013f,.025f,Aluminium,Bright);
                Vector3 lockAt=centre+axis*new Vector3(.049f,.701f,s*.473f);
                var normal=axis*Vector3.forward*s;
                g.Rod(lockAt,lockAt+normal*.014f,.023f,0xcbb37e,Bright,10);
                Part(.049f,.701f,s*.488f,.006f,.025f,.005f,Black,Steel);
                Part(0,1.133f,s*.269f,.167f,.011f,.21f,0x362f28,Grip);
                Part(0,1.138f,s*.375f,.175f,.025f,.015f,0xb9ac84,Bright);
                for(int k=-1;k<=1;k+=2)
                {
                    Part(k*.09f,1.138f,s*.268f,.015f,.025f,.228f,0xb9ac84,Bright);
                    Part(k*.126f,.58f,s*.429f,.025f,.85f,.037f,Nickel,Bright);
                }
            }
        }

        // Original relief landscapes in enamel and brushed metal. The two
        // sides share a railway horizon, one above hills and one over a city.
        void PromenadeArt(int side)
        {
            const int blue=0x203f50,brass=0xc1a36e;
            bool city=side>0;
            float Z(float depth)=>side*(4.1f-depth);
            void Layer(float x,float y,float depth,float w,float h,int colour,int finish=Enamel)
                =>g.Box(Crossing+side*x,y,Z(depth),w,h,.006f,colour,finish);

            g.Box(Crossing,.602f,Z(.019f),6.88f,1.082f,.04f,0x3e3b35,Steel);
            Layer(0,.602f,.041f,6.807f,1.035f,brass,Bright);
            Layer(0,.602f,.048f,6.754f,.986f,city?0xd8b88b:0x98bdc3);
            g.Tube(Crossing+side*(city?-1.84f:1.81f),.848f,Z(.056f),.009f,.169f,
                city?0xb74628:0xffdf9c,Enamel,40);
            for(int j=0;j<7;j++)
                Layer(-2.62f+.856f*j,.903f+.046f*Mathf.Sin(j*7.3f),.063f,
                      .306f+.067f*(j%4),.014f,0xf1dcc0);

            for(int j=0;j<42;j++)
            {
                float a=j*.16f-3.36f;
                float b=a+.16f;
                if(city)
                {
                    float h=.15f+.263f*(.5f+.5f*Mathf.Sin(j*4.42f))+.114f*Mathf.Cos(j*.46f);
                    Layer(a+.08f,.392f+h*.5f,.07f,.159f,h,j%3==0?0x887660:0x6c756f);
                    if(h>.347f)
                        Layer(a+.081f,.354f+h,.078f,.112f,.017f,0xd4b98b);
                }
                else
                {
                    float Ridge(float x)=>.599f+.146f*Mathf.Sin(x*2.18f)+.045f*Mathf.Cos(x*5.43f);
                    Vector3 P(float x,float y)=>new(Crossing+side*x,y,Z(.071f));
                    g.Face(P(a,.39f),P(a,Ridge(a)),P(b,Ridge(b)),P(b,.39f),0x486960,Enamel);
                }
            }
            Layer(0,.262f,.081f,6.742f,.301f,city?0x456477:0x37656b);
            for(int j=0;j<25;j++)
                Layer(-3.1f+.258f*j,.254f+.098f*Mathf.Sin(j*2.57f),.089f,.215f,.013f,
                    j%4==0?0xc2b48e:0x8ba9a9);
            for(int j=-4;j<=4;j++)
                Layer(j*.736f,.349f,.096f,.075f,.333f,blue);
            Layer(0,.507f,.103f,6.748f,.067f,blue);
            Layer(0,.552f,.111f,6.748f,.015f,brass,Bright);
            for(int j=-2;j<=2;j++)
            {
                float x=.683f*j+(city?.72f:-.83f);
                Layer(x,.633f,.114f,.673f,.151f,0xf3e2bc);
                Layer(x,.589f,.121f,.673f,.029f,city?0xb7412d:0x236582);
                for(int k=-3;k<=3;k++)
                    Layer(x+k*.086f,.657f,.121f,.066f,.057f,blue);
            }
            // Recessed metal frame stands proud of the cut relief.
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(Crossing,.602f+s*.525f,Z(.072f),6.878f,.031f,.117f,0x534338,Timber);
                g.Box(Crossing+s*3.423f,.602f,Z(.072f),.031f,1.02f,.117f,0x534338,Timber);
            }
        }

        // Original diagram of the playable transfer loop, in station north.
        // Each plate is physically attached to a wall at reading height.
        // Reuse the train diagrams, in track order, in a wall-mounted
        // route directory. Keep the four strips upright on either wall.
        void LineCase(Vector3 origin,int yaw)
        {
            var rotation=Quaternion.Euler(0,yaw,0);
            Vector3 At(float x,float y,float d)=>origin+rotation*new Vector3(x,y,-d);
            void Plate(float y,float d,float w,float h,float thick,int colour,int finish)
            {
                var p=At(0,y,d);
                g.Box(p.x,p.y,p.z,w,h,thick,colour,finish,yaw:yaw);
            }
            Plate(1.37f,.026f,2.346f,1.342f,.058f,0x413d32,Steel);
            Plate(1.37f,.059f,2.327f,1.321f,.028f,Nickel,Bright);
            Plate(1.37f,.074f,2.273f,1.266f,.012f,0x2a382f,Enamel);
            Plate(2.037f,.084f,2.36f,.055f,.126f,0x62625c,Steel);
            Plate(2.003f,.114f,2.234f,.018f,.038f,0xffefc8,Backlit);
            float centre=1.8185f;
            foreach(string code in new[]{"M","T","C","I"})
            {
                const float r=1.085f,h=.136f;
                g.Face(At(-r,centre-h,.082f),At(-r,centre+h,.082f),
                       At(r,centre+h,.082f),At(r,centre-h,.082f),White,ShowaMesh.Map+network.Line(code).Diagram);
                centre-=.299f;
            }
        }

        void ServicePanel(Vector3 origin,int yaw)
        {
            var rotation=Quaternion.Euler(0,yaw,0);
            void Part(float x,float y,float d,float w,float h,float depth,int colour,int finish)
            {
                var p=origin+rotation*new Vector3(x,y,-d);
                g.Box(p.x,p.y,p.z,w,h,depth,colour,finish,yaw:yaw);
            }
            Part(0,.876f,.019f,1.04f,1.28f,.051f,0x494941,Steel);
            Part(0,.876f,.045f,1.017f,1.253f,.012f,0xb6aa90,Enamel);
            Part(0,.876f,.053f,.958f,1.19f,.007f,0x403f39,Steel);
            for(int s=-1;s<=1;s+=2)
            {
                Part(s*.238f,.876f,.058f,.469f,1.174f,.021f,0xbcb49f,Enamel);
                Part(s*.056f,.927f,.071f,.048f,.147f,.01f,0x4c4740,Steel);
                Part(s*.056f,.922f,.078f,.016f,.094f,.009f,Nickel,Bright);
                for(int k=-2;k<=2;k++)Part(s*.238f,.46f+k*.035f,.069f,.309f,.016f,.015f,0x58554c,Steel);
                for(int k=-1;k<=1;k+=2)Part(s*.477f,.876f+k*.431f,.072f,.025f,.104f,.019f,Nickel,Bright);
            }
        }

        void Map(Transform hall,float x,float z,int yaw,int level)
        {
            var plate=Root("大手町駅構内案内",hall,new(x,1.399f,z));
            plate.localRotation=Quaternion.Euler(0,yaw,0);
            var board=new ShowaMesh(finish);
            const float w=2.64f,h=w*.55f;
            board.Box(0,0,0,2.748f,1.537f,.073f,0x3d3c34,Enamel);
            board.Box(0,0,-.05f,2.701f,1.502f,.043f,Nickel,Bright);
            board.Box(0,0,-.071f,2.659f,1.471f,.018f,0x362e29,Grip);
            board.Face(new(-w/2,-h/2,-.082f),new(-w/2,h/2,-.082f),
                       new(w/2,h/2,-.082f),new(w/2,-h/2,-.082f),0xffffff,GuidePlate);
            var pin=OtemachiWalk.OnPlan(new Vector3(x,0,z),level);
            float dx=w*(pin.x/1000-.5f),dy=h*(.5f-pin.y/550);
            board.Tube(dx,dy,-.084f,.003f,.03f,0xfff9df,Ivory,24);
            board.Tube(dx,dy,-.087f,.003f,.023f,0xb83224,Enamel,24);
            board.Tube(dx,dy,-.09f,.003f,.008f,0xfff9df,Ivory,16);
            board.Bake("駅構内",plate);
        }

        // Steel sashes, timber counter, aluminium ticket trays and rate boards
        // in the southern hall. Keep all walking lanes open.
        void TicketOffice(Transform hall,OtemachiShadows shade)
        {
            const float x=212,z=197.7f;
            shade.Contact(x,z+4.65f,3.55f,4.65f);
            // Hollow the middle bay back to the ticket stock room.
            g.Box(x,Ceiling*.5f,z+5.46f,7.07f,Ceiling,7.72f,Mocha,Porcelain);
            foreach(int side in new[]{-1,1})
                g.Box(x+side*2.086f,Ceiling*.5f,z+.8f,2.898f,Ceiling,1.6f,Mocha,Porcelain);
            g.Box(x,.483f,z+.098f,1.3f,.966f,.24f,Mocha,Porcelain);
            g.Box(x,2.727f,z+.054f,1.3f,.786f,.141f,Mocha,Porcelain);
            g.Box(x,.123f,z,7.112f,.246f,.129f,0x4d4641,Steel);
            g.Box(x,2.637f,z-.064f,7.197f,.603f,.272f,0x62432c,Timber);
            g.Box(x,2.642f,z-.21f,5.071f,.48f,.058f,Pearl,Backlit);
            Label(hall,"き っ ぷ う り ば      Tickets",x,2.647f,z-.249f,.274f,Black);
            g.Box(x,1.005f,z-.16f,6.896f,.096f,.447f,0x805331,Timber);
            g.Box(x,.949f,z-.363f,6.887f,.049f,.041f,Aluminium,Bright);
            for(int i=-2;i<=2;i++)
            {
                float bay=x+i*1.306f;
                SalesWindow(hall,bay,z,i);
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
