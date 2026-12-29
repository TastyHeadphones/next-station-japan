using TMPro;
using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    // All dimensions in metres. The passenger's track is always the local origin.
    // The opposite hand is mirrored, including compensation for the sign lettering.
    sealed partial class TokyoPlatform
    {
        readonly ShowaMesh g;
        readonly Material gSkin;
        public readonly Transform Body;
        public readonly float Shift;
        readonly bool second;
        bool Sobu=>tokyo && line.Code=="JO";
        bool Central=>CentralWalk.Available(line,stop);
        readonly TokyoStop stop;
        readonly TokyoLine line;
        readonly int hand, index;
        readonly float width, mid, half;
        readonly TokyoLayout layout;
        readonly bool tokyo,shinjuku,covered;
        bool TokyoMarunouchi => tokyo && line.Code=="M";
        readonly int trim,paint;
        public Vector2 Detail => new(layout.Posts,AkasakaWalk.Available(line,stop)?-10:Sobu?-2*CentralWalk.Split:layout.Kiosk==0?1000:layout.Kiosk);
        public Vector4 Canopy
        {
            get
            {
                if(covered)return Vector4.zero;
                if(KandaWalk.Available(line,stop))
                    return new Vector4(hand*(KandaWalk.Island-KandaWalk.Inner),Body.localPosition.z,4.86f,64);
                return new Vector4(mid*hand+Shift,Body.localPosition.z,width*.5f+.25f,layout.North);
            }
        }
        public Vector4 Light => new(Body.localPosition.z,half,mid*hand+Shift,covered?1:0);
        public TokyoPlatform(Transform parent,Material skin,TokyoLine line,int index,int direction,bool paired=false)
        {
            this.line=line;this.index=index;stop=line.Stops[index];
            bool akasaka=AkasakaWalk.Available(line,stop);
            hand=akasaka?AkasakaWalk.Side(line.Code):KandaWalk.Available(line,stop)?KandaWalk.PlatformSide(line.Code,direction):direction*(stop.SidePlatforms?-1:1);
            second=paired;
            bool fixedIsland=Central && line.Code=="M";
            if(fixedIsland)hand=1;
            Body=Root(stop.Name+" • "+line.Name,parent);
            Body.localScale=new Vector3(hand,1,1);
            layout=TokyoLayout.At(line,stop);
            width=layout.Width;
            mid=1.62f+width*.5f;
            Shift=fixedIsland?(direction-1)*mid:0;
            half=akasaka?AkasakaWalk.Half:stop.Name=="大手町"?OtemachiPlan.Find(line.Code,direction).Half:line.HalfLength;
            covered=!stop.Daylight;
            tokyo=stop.Name=="東京";shinjuku=stop.Name=="新宿";
            if(akasaka || stop.Name=="大手町" || KandaWalk.Available(line,stop))return;
            trim=Sobu?0x3b795c:tokyo?0x81422f:shinjuku?0x29655e:line.Colour;
            paint=Sobu?0xe6e5da:tokyo?0xf4e7ca:shinjuku?0xd9e6df:0xede5d5;
            if(ShinjukuIsland)
            {
                trim=NewLine?0x405261:0x992f25;
                paint=NewLine?0xe1e6e5:0xf3dfb2;
            }
            gSkin=skin;g=new ShowaMesh(skin);
            Deck();
            if(covered) Vault();else Awning();
            Columns();
            if(layout.Kiosk!=0)Newsstand();
            for(int s=-1;s<=1;s+=2){ Staircase(s);Wayfinding(s); }
            if(TokyoMarunouchi)MarunouchiIsland();
            if(Sobu)
            {
                SobuFinish();
                if(!second)
                {
                    var far=new TokyoPlatform(Body,skin,line,index,-direction,true);
                    far.Body.localPosition=new(2*(mid+CentralWalk.Split),0,0);
                    far.Body.localScale=new(-1,1,1);
                }
            }
            if(ShinjukuIsland)ShinjukuFinish();
            g.Bake("Public platform • "+stop.Roman,Body);
        }

        TextMeshPro Letter(string text,float x,float y,float z,float size,int colour,int angle=0)
        {
            var label=Label(Body,text,x,y,z,size,colour,angle,12);
            if(hand<0)label.transform.localScale=new Vector3(-1,1,1);
            return label;
        }

        int DeckFinish=>covered?Terrazzo:Paving;

        void Deck()
        {
            g.Box(mid,-.578f,0,width,1.1f,half*2,0x99948a,Cement);
            int floor=Sobu?0xbebeb6:ShinjukuIsland?(NewLine?0xb3b8b7:0xd2bfa3):0xc3bbae;
            g.Box(mid,-.026f,0,width,.052f,half*2,floor,DeckFinish);
            for(int s=-1;s<=1;s+=2)
            {
                float edge=mid+s*(width*.5f-.2f);
                g.Box(edge,.004f,0,.401f,.016f,half*2,0xb1b1a8,Cement);
                g.Box(edge+s*.19f,.017f,0,.021f,.019f,half*2,Aluminium,Steel);
                g.Box(edge-s*.272f,.012f,0,.097f,.016f,half*2,0xf5d697,Grip);
                for(int i=0;i<7;i++)g.Box(edge+s*(i-3)*.042f,.014f,0,.016f,.01f,half*2,0x494945,Steel);
                for(float z=-half;z<half;z+=1.2f)
                    g.Box(edge,.019f,z,.4f,.005f,.009f,0x413c34);
                for(int i=0;i<line.Cars;i++)
                    for(int j=0;j<line.Doors;j++)
                    {
                        float z=line.Centre(i)+line.Door(j);
                        for(int k=-1;k<=1;k+=2)
                            g.Box(edge-s*.51f,.009f,z+k*.76f,.33f,.013f,.053f,0xf1eee1);
                    }
            }
            if(stop.SidePlatforms)
            {
                SecondTrack(-3.93f);
                g.Box(-5.55f-width/2,-.58f,0,width,1.14f,half*2,0xb4ac99,DeckFinish);
                g.Box(-5.91f,.007f,0,.14f,.02f,half*2,0xedda9b);
            }
            else SecondTrack(Shift<0?0:width+3.24f);
            if(second)SecondTrack(0);
        }

        void SecondTrack(float x)
        {
            g.Box(x,-1.211f,0,3.21f,.14f,half*2,0x4b4942,Cement);
            float gauge=line.Small||line.Code=="A"?.715f:.534f;
            for(int s=-1;s<=1;s+=2)g.Box(x+s*gauge,-.931f,0,.08f,.12f,2*half,Nickel,Steel);
            for(float z=-half+.3f;z<half;z+=.65f)g.Box(x,-1.09f,z,2.49f,.115f,.21f,0x45372c,Timber);
        }

        void Vault()
        {
            float lo=stop.SidePlatforms?-5.56f-width:-2.26f;
            float hi=stop.SidePlatforms?1.62f+width:mid+width/2+3.87f;
            if(Sobu)hi=mid+CentralWalk.Split;
            for(int side=-1;side<=1;side+=2)
            {
                if(Sobu && side>0)continue;
                float edge=side<0?lo:hi;
                g.Box(edge,1.266f,0,.28f,5.24f,half*2,paint,Tile);
                g.Box(edge-side*.15f,.188f,0,.042f,1.3f,half*2,0x555348,Cement);
                g.Box(edge-side*.156f,2.55f,0,.035f,.127f,half*2,trim,Enamel);
                g.Box(edge-side*.156f,.916f,0,.036f,.088f,half*2,trim,Enamel);
                for(int k=0;k<5;k++)g.Tube(edge-side*.232f,.12f*k-.12f,0,half*2,.033f,Black,Steel,8);
                for(int a=0;a<2;a++)
                    g.Tube(edge-side*(.41f+.24f*a),3.19f,0,half*2,.087f,0x685e53,Steel);
                if(ShinjukuIsland)
                {
                    ShinjukuWall(edge,side);
                    continue;
                }
                for(int i=-(int)(half/5.4f);i<=half/5.4f;i++)
                {
                    float z=i*5.4f;
                    g.Box(edge-side*.206f,.134f,z,.121f,.86f,.052f,0x756656,Steel);
                    if(TokyoMarunouchi && i%3==0)
                    {
                        MarunouchiWallBoard(edge,z,side);
                        continue;
                    }
                    g.Box(edge-side*.19f,1.72f,z,.074f,1.338f,2.033f,Black,Steel);
                    if(i%3==0)
                        Nameboard(edge-side*.25f,z,side);
                    else
                    {
                        g.Box(edge-side*.241f,1.72f,z,.027f,1.287f,1.969f,0xfffdfa,Poster+((i+index+(side<0?1:3))&3));
                    }
                }
            }
            // A continuous soffit over each track. Only the narrow middle strip
            // has openings, so the stairwells lead to a genuinely separate storey.
            g.Box((lo+mid-1.52f)*.5f,3.67f,0,mid-1.52f-lo,.33f,half*2,0xc1bdab,Soffit);
            g.Box((hi+mid+1.52f)*.5f,3.67f,0,hi-mid-1.52f,.33f,half*2,0xc1bdab,Soffit);
            g.Box(mid,3.67f,(layout.South-layout.North)*.5f,3.04f,.33f,layout.South+layout.North,0xdcdac9,Soffit);
            for(int s=-1;s<=1;s+=2)
            {
                float x=mid+s*(width*.5f-1.77f);
                g.Box(x,3.289f,0,.375f,.238f,half*2,0x655f57,Steel);
                g.Box(x,3.18f,0,.36f,.051f,half*2,Cream,Enamel);
                for(int k=-1;k<=1;k+=2)
                {
                    g.Tube(x+k*.188f,3.148f,0,2*half,.016f,0x595749);
                    for(float z=-half+1.35f;z<half;z+=2.7f)
                        g.Tube(x+k*.081f,3.128f,z,2.53f,.039f,0xf1faff,Lamp,10);
                }
                for(int k=0;k<3;k++)
                    g.Tube(mid+s*(width*.5f-.3f-k*.143f),3.11f,.0f,half*2,.046f,0x857a68,Steel);
            }
            for(int i=-(int)(half/5.4f);i<=half/5.4f;i++)
            {
                float z=i*5.4f;
                if(Mathf.Abs(z)<layout.Flight(z)-.3f)
                    g.Box((lo+hi)/2,3.415f,z,hi-lo,.247f,.58f,0xa69d8a,Plaster);
                for(int k=-1;k<=1;k+=2)
                {
                    float x=mid+k*(width*.5f-1.77f);
                    g.Box(x,3.284f,z,.395f,.426f,.056f,0x7c7e76,Steel);
                    g.Box(x,3.489f,z,1.2f,.034f,.838f,0x4e4b44,Steel);
                    for(int j=-4;j<=4;j++)g.Box(x,3.457f,z+j*.081f,1.16f,.015f,.027f,0x908e85,Steel);
                }
            }
            // The platform end opens into the smaller track bore.
            foreach(int s in new[]{-1,1})
            {
                g.Box(mid,1.8f,s*half,width,3.6f,.25f,0x736f63,Cement);
                g.Box(mid,1.71f,s*(half-.14f),1.37f,2.84f,.064f,0x3d4946,Steel);
                g.Box(mid,2.15f,s*(half-.187f),.94f,.45f,.035f,0x202329);
            }
        }

        void Awning()
        {
            float stair=layout.North;
            if(line.National && (tokyo || shinjuku || stop.Name=="上野"))
            {
                // The neighbouring island and its platform canopy are scenery.
                SecondTrack(-3.68f);
                g.Box(-8.59f,-.58f,0,6.44f,1.141f,2*half,0x928a7c,Paving);
                g.Box(-5.752f,.008f,0,.091f,.017f,2*half,0xead286,Grip);
                g.Box(-8.59f,3.922f,0,6.58f,.142f,half*1.64f,0x978f83,Steel);
                g.Box(-6.62f,3.554f,0,.186f,.11f,half*1.64f,Cream,Lamp);
                for(float a=-half*.8f;a<half*.8f;a+=5.4f)
                {
                    g.Box(-8.59f,1.927f,a,.338f,3.855f,.363f,0x858179,Steel);
                    g.Box(-8.59f,3.748f,a,6.442f,.24f,.164f,0x77746e,Steel);
                    g.Box(-8.59f,1.325f,a,.351f,.168f,.384f,line.Colour,Enamel);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=mid+s*width/4;
                g.Box(x,4.122f,0,width/2+.536f,.128f,stair*2,0x827e72,Steel,roll:s*8);
                g.Box(x,3.45f,0,.28f,.081f,stair*2,0xf0f3dc,Lamp);
                for(float z=-stair;z<=stair;z+=4.6f)
                {
                    g.Box(x,3.85f,z,width/2+.57f,.24f,.15f,0x8e887a,Steel,roll:s*8);
                    g.Box(mid+s*.95f,3.082f,z,2.66f,.147f,.145f,0x918f83,Steel,roll:s*45);
                }
            }
        }

        void Columns()
        {
            float p=layout.Posts;
            for(int i=-(int)((layout.North-1)/5.4f);i<=(layout.South-1)/5.4f;i++)
            {
                float z=i*5.4f;
                for(int k=-1;k<=(p==0?-1:1);k+=2)
                {
                    float x=mid+p*k;
                    if(Sobu){SobuPier(x,z,k,i);continue;}
                    if(ShinjukuIsland)
                    {
                        ShinjukuPier(x,z,k,i);
                        continue;
                    }
                    if(TokyoMarunouchi)
                    {
                        MarunouchiPier(x,z,k,i);
                        continue;
                    }
                    float r=shinjuku?.48f:.344f;
                    g.Box(x,1.78f,z,r*2,3.56f,.79f,paint,covered?Porcelain:Steel);
                    g.Box(x,.138f,z,r*2+.048f,.276f,.834f,0x555451,Steel);
                    g.Box(x,2.544f,z,r*2+.031f,shinjuku?.37f:.128f,.822f,trim,Enamel);
                    g.Box(x,3.166f,z,r*2+.313f,.3f,1.134f,paint,Plaster);
                    for(int q=-1;q<=1;q+=2)g.Box(x+q*r,1.446f,z-.391f,.025f,2.862f,.032f,Aluminium,Bright);
                    if((i&1)==0)
                    {
                        float face=x+k*(r+.032f);
                        g.Box(face,1.61f,z,.047f,1.767f,.347f,Cream,Backlit);
                        g.Box(face+k*.024f,1.062f,z,.016f,.092f,.347f,line.Colour,Enamel);
                        Letter(string.Join("\n",stop.Name.ToCharArray()),face+k*.033f,1.754f,z,
                            Mathf.Min(.272f,1.08f/stop.Name.Length),0x171c1b,-k*90);
                    }
                }
            }
        }

        void Nameboard(float x,float z,int side)
        {
            int yaw=side*90;
            g.Box(x,1.72f,z,.035f,1.29f,1.98f,0xfff9e7,Backlit);
            g.Box(x-side*.023f,1.435f,z,.018f,.104f,1.98f,line.Colour,Enamel);
            x-=side*.036f;
            Letter(stop.Name,x,2.018f,z,Mathf.Min(.4f,1.64f/stop.Name.Length),0x191916,yaw);
            Letter(stop.Roman,x,1.663f,z,Mathf.Min(.177f,2.48f/stop.Roman.Length),0x181814,yaw);
            int n=line.Neighbour(index,-side*hand);
            if(n>=0)Letter("→  "+line.Stops[n].Name,x,1.24f,z,.148f,0x28251c,yaw);
        }

        void Staircase(int s)
        {
            float stair=layout.Flight(s), start=s*stair;
            for(int j=0;j<24;j++)
            {
                float y=(j+1)/6f,z=start+s*(j+.5f)/3f;
                g.Box(mid,y-.096f,z,2.77f,.19f,.345f,0xa8a39c,DeckFinish);
                g.Box(mid,y+.004f,z-s*.139f,2.78f,.015f,.044f,0x615746,Steel);
            }
            bool lower=Sobu && s>0;
            bool east=Central && TokyoMarunouchi && s>0;
            for(int k=-1;k<=1;k+=2)
            {
                float x=mid+k*1.39f;
                g.Box(x,1.664f,start+s*4.36f,.211f,3.34f,8.84f,paint,Tile);
                g.Box(x,5.166f,start+s*4.36f,.206f,3.72f,8.84f,paint,Tile);
                g.Box(x-k*.107f,4.668f,start+s*4.32f,.021f,.129f,8.68f,trim,Enamel);
                if(covered && !lower)
                {
                    // Close the shoulder between the top landing and the stair wall.
                    float w=width/2-1.416f;
                    g.Box(mid+k*(width/2-w/2),5.404f,start+s*7.961f,w,3.12f,.132f,paint,Tile);
                }
                g.Box(x,1.06f,start+s*4.36f,.246f,.09f,8.9f,trim,Enamel);
                g.Rod(new(x-k*.148f,.93f,start),new(x-k*.148f,4.93f,start+s*8),.036f,Nickel,Bright,14);
                for(int j=0;j<5;j++)
                    g.Rod(new(x-k*.148f,j+.93f,start+s*j*2),new(x-k*.148f,j,start+s*j*2),.021f,Aluminium,Bright);
                if(east && k<0)
                {
                    g.Box(mid-width*.5f,5.47f,42.5f,.21f,3.18f,11,paint,Tile);
                    g.Box(mid-width*.5f,5.47f,57,.21f,3.18f,2,paint,Tile);
                }
                else if(!lower)g.Box(mid+k*width*.5f,5.47f,s*(stair+8+(half-stair-8)/2),.21f,3.18f,half-stair-8,paint,Tile);
            }
            // Looking back from the upper landing must reveal a lintel, not
            // the sky or the back of the platform ceiling. Cover the full
            // 3.04 m aperture above the headroom of the lower platform.
            if(covered)
            {
                g.Box(mid,5.274f,start-s*.056f,3.079f,3.59f,.187f,paint,Tile);
                g.Box(mid,3.558f,start+s*.043f,2.586f,.143f,.14f,trim,Enamel);
                g.Box(mid,4.47f,start+s*.058f,2.143f,1.113f,.064f,0x232928,Steel);
                g.Box(mid,4.47f,start+s*.103f,2.066f,1.04f,.044f,Cream,Backlit);
                g.Box(mid,4.119f,start+s*.136f,2.066f,.087f,.024f,line.Colour,Enamel);
                Letter(stop.Name,mid,4.719f,start+s*.141f,Mathf.Min(.317f,1.76f/stop.Name.Length),Black,s>0?180:0);
                Letter(stop.Roman,mid,4.343f,start+s*.141f,Mathf.Min(.186f,2.36f/stop.Roman.Length),Black,s>0?180:0);
            }
            float length=half-stair-8;
            if(!lower)g.Box(mid,3.82f,start+s*(8+length/2),width,.36f,length,0xb2aca1,DeckFinish);
            else
            {
                g.Box(mid,3.61f,start+8+length/2,3.05f,.21f,length,0xddd9ce,Soffit);
                g.Box(mid,6.985f,start+4,3.05f,.21f,8,0xc8c0b1,Soffit);
                for(int i=1;i<=3;i++)g.Box(mid,6.8f,start+i*2.25f,1.93f,.12f,.26f,Cream,Lamp);
            }
            g.Box(mid,1.81f,start+s*8.677f,2.921f,3.65f,.21f,paint,Tile);
            float panel=start+s*8.862f;
            int yaw=s>0?180:0;
            g.Box(mid,1.654f,panel,2.483f,1.345f,.157f,0x282921,Steel);
            g.Box(mid,1.654f,panel+s*.083f,2.406f,1.27f,.028f,0xfff5de,Backlit);
            g.Box(mid,1.317f,panel+s*.102f,2.411f,.086f,.015f,line.Colour,Enamel);
            Letter(stop.Name,mid,1.942f,panel+s*.121f,Mathf.Min(.441f,2.11f/stop.Name.Length),Black,yaw);
            Letter(stop.Roman,mid,1.575f,panel+s*.121f,Mathf.Min(.19f,3.24f/stop.Roman.Length),Black,yaw);
            Letter(line.Operator+"   "+line.Name,mid,1.138f,panel+s*.121f,.11f,Black,yaw);
            g.Box(mid,.103f,panel,2.962f,.206f,.114f,0x413f3e,Steel);
            if(lower)return;
            bool link=ShinjukuLink(s);
            if(!link)g.Box(mid,5.46f,s*half,width,3.1f,.23f,paint,Porcelain);
            g.Box(mid,6.93f,s*(stair+half)/2,width,.22f,half-stair,0xe4decd,Soffit);
            for(float d=2;d<half-stair;d+=3.3f)g.Box(mid,6.738f,start+s*d,2.03f,.085f,.19f,Cream,Lamp);
            // Manned ticket controls and a zinc-edged window at the head of each flight.
            float top=start+s*12;
            if(link && NewLine)
            {
                // This landing is B4. The gate line is upstairs on B1.
                ShinjukuLanding(top);
                return;
            }
            if(layout.Kiosk!=0)Concourse(s,top);
            for(int j=-2;j<=2;j++)
            {
                g.Box(mid+j*1.175f,4.48f,top,.345f,.96f,1.14f,0x52675f,Enamel);
                g.Box(mid+j*1.175f,4.99f,top,.382f,.06f,1.19f,Aluminium,Bright);
            }
            g.Box(mid,6.02f,top,4.55f,.586f,.156f,0xffd259,Backlit);
            if(link)WalkLetter(top-.106f,6.02f,.235f);
            else Letter(Exit(s)+"   ↑",mid,6.012f,top-s*.09f,.287f,0x161817,s>0?0:180);
        }

        string Exit(int s)
        {
            bool a=s>0;
            if(Central && a)return Sobu?"丸ノ内線   Subway":"横須賀線   Yokosuka";
            if(tokyo)return a?"丸の内南口   South":"丸の内北口   North";
            if(NewLine)return a?"新線口   South":"新都心口   West";
            if(shinjuku)return a?"西口   West":"東口   East";
            return "出口   Exit";
        }
        void Wayfinding(int s)
        {
            float stair=layout.Flight(s),z=s*(stair-.65f);
            g.Box(mid,2.554f,z,2.833f,.65f,.135f,0x292825,Steel);
            g.Box(mid,2.554f,z-s*.075f,2.78f,.581f,.033f,0xffce54,Backlit);
            if(ShinjukuLink(s))WalkLetter(z-.112f,2.56f,.188f);
            else Letter("↑ "+Exit(s),mid,2.568f,z-s*.098f,.231f,Black,s>0?0:180);
            string links=Connections();
            if(layout.Kiosk!=0)ClockFace(s);
            for(int j=0;j<2;j++)
            {
                float d=s*(8.03f+16.2f*j);
                if(Mathf.Abs(d)>stair-1)break;
                float offset=width*.5f-1.68f;
                HangingBoard(mid-offset,d,j==0,links);
                if((TokyoMarunouchi || ShinjukuIsland) && j==0)HangingBoard(mid+offset,d,true,links);
            }
        }

        void HangingBoard(float x,float d,bool station,string links)
        {
            for(int k=-1;k<=1;k+=2)
                g.Box(x+k*.66f,2.987f,d,.027f,.735f,.035f,0x524c41,Steel);
            g.Box(x,2.577f,d,2.187f,.585f,.157f,0x2a2824,Steel);
            for(int k=-1;k<=1;k+=2)
            {
                int yaw=k<0?0:180;
                g.Box(x,2.582f,d+k*.083f,2.11f,.514f,.019f,0xfff8e1,Backlit);
                g.Box(x,2.363f,d+k*.096f,2.11f,.051f,.012f,line.Colour,Enamel);
                if(station)
                {
                    if(ShinjukuIsland)
                    {
                        ShinjukuDestination(x,d,k);
                        continue;
                    }
                    if(TokyoMarunouchi)
                    {
                        MarunouchiDestination(x,d,k);
                        continue;
                    }
                    int platform=InterchangeTrack.Number(line,index,hand);
                    float shift=platform>0?-k*hand*.226f:0;
                    if(platform>0)
                    {
                        float px=x+k*hand*.817f;
                        g.Box(px,2.61f,d+k*.102f,.425f,.441f,.014f,0x272928,Enamel);
                        Letter(platform.ToString(),px,2.603f,d+k*.117f,.352f,Cream,yaw);
                    }
                    Letter(stop.Name,x+shift,2.684f,d+k*.105f,Mathf.Min(.231f,1.86f/stop.Name.Length),Black,yaw);
                    Letter(stop.Roman,x+shift,2.471f,d+k*.105f,.12f,Black,yaw);
                }
                else Letter(links,x,2.591f,d+k*.105f,.165f,Black,yaw);
            }
        }
    }
}
