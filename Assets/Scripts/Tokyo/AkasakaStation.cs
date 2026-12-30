using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;
using static Shiosai.AkasakaWalk;

namespace Shiosai
{
    // Two platforms live in one fixed station frame. Avoid generating the
    // alignment to the next stop while a walker crosses from train to train.
    sealed class AkasakaStation
    {
        public readonly Transform Body;
        readonly Transform[] track=new Transform[4];
        readonly ShowaTrain[] units=new ShowaTrain[4];
        readonly Commuter[] people=new Commuter[24];
        readonly Commuter[] readers=new Commuter[16];
        readonly TokyoLine ginza,marunouchi;
        readonly Material stock,glass;
        readonly ShowaMesh g;
        readonly PlatformClock[] clocks=new PlatformClock[2];
        const float Edge=Rail-1.62f,Wall=7.61f;
        const int Cocoa=0x5a3c32,Brass=0xb59254,Red=0xbf3828,Gold=0xed9922,StoneGrey=0x494749;

        public AkasakaStation(Transform parent,TokyoNetwork routes,Material skin,Material stock,Material glass)
        {
            Body=Root("赤坂見附 • G + M",parent);
            ginza=routes.Line("G");marunouchi=routes.Line("M");
            this.stock=stock;this.glass=glass;
            g=new ShowaMesh(skin);
            for(int sign=1;sign>=-1;sign-=2)
            {
                float y=sign==1?0:-Rise;
                Floor(y,sign);
                clocks[sign==1?0:1]=new PlatformClock(g,skin,Body,-.36f,y+2.561f,7.85f*sign);
                for(int k=-1;k<=1;k+=2)
                {
                    var line=k<0?ginza:marunouchi;
                    int n=Number(line.Code,sign);
                    WallRun(k,y,line,sign,n);
                    RailBed(k,y,n-1,skin);
                }
                g.Bake("B"+(sign>0?"1":"2")+"F",Body);
            }
            Stair(-1);Stair(1);
            g.Bake("連絡階段",Body);
        }

        void Floor(float y,int sign)
        {
            bool upper=sign>0;
            int tile=upper?0xd8c4a1:0xb4bfb9;
            void Slab(float x,float z,float width,float length)
            {
                g.Box(x,y-.55f,z,width,1.04f,length,0x80786d,Cement);
                g.Box(x,y-.015f,z,width,.03f,length,tile,Terrazzo);
                if(!upper)g.Box(x,y+3.492f,z,width,.157f,length,0xd9d6c7,Soffit);
            }
            // The upper slab, including its soffit, has two actual openings.
            if(upper)
            {
                Slab(0,0,2.6f,2*Bottom);
                g.Box(0,y+3.51f,0,2*Edge,.19f,2*Half,0xe6ddcb,Soffit);
            }
            else g.Box(0,y-.55f,0,2.6f,1.04f,2*Half,0x80786d,Cement);
            if(!upper)
            {
                g.Box(0,y-.015f,0,2.6f,.03f,2*Half,tile,Terrazzo);
                g.Box(0,y+3.492f,0,2.6f,.157f,2*Bottom,0xd9d6c7,Soffit);
            }
            for(int k=-1;k<=1;k+=2)
            {
                if(upper)Slab(0,k*(Half+Top)/2,2.6f,Half-Top);
                else g.Box(0,y+3.492f,k*(Half+Top)/2,2.6f,.157f,Half-Top,0xd9d6c7,Soffit);
                Slab(k*(Edge+1.3f)/2,0,Edge-1.3f,2*Half);
                g.Box(k*2.065f,y+.001f,0,.766f,.003f,2*Half,upper?0xae8e70:0x788e88,Terrazzo);
                for(int a=-1;a<=1;a+=2)g.Box(k*2.065f+a*.405f,y+.003f,0,.023f,.004f,2*Half,Brass,Bright);
                g.Box(k*(Edge-.225f),y+.006f,0,.45f,.02f,2*Half,0xc6c1ad,Cement);
                g.Box(k*(Edge-.51f),y+.01f,0,.087f,.014f,2*Half,0xffe3a2,Grip);
                for(int a=1;a<=8;a++)g.Box(k*(Edge-a*.045f),y+.018f,0,.017f,.007f,2*Half,0x514e44,Grip);
                for(int a=-46;a<=46;a++)g.Box(k*(Edge-.22f),y+.022f,a*1.25f,.44f,.003f,.009f,StoneGrey);
                g.Box(0,y+1.66f,k*(Half-.04f),2*Edge,3.91f,.25f,0xe7dece,Tile);
                g.Box(0,y+1.17f,k*(Half-.205f),1.8f,2.34f,.139f,0x4f5959,Steel);
                for(int a=-1;a<=1;a+=2)
                {
                    g.Box(a*.45f,y+1.59f,k*(Half-.284f),.669f,.608f,.039f,Black,GlassBlack);
                    g.Box(a*.083f,y+1,k*(Half-.32f),.031f,.47f,.085f,Nickel,Bright);
                }
                // Louvered fluorescent strip with paired tubes and short dark joins.
                float x=k*2.08f;
                g.Box(x,y+3.225f,0,.492f,.185f,Half*2,0xa29e92,Steel);
                for(int a=-1;a<=1;a+=2)
                {
                    g.Box(x+a*.223f,y+3.086f,0,.024f,.11f,2*Half,0xded9cb,Enamel);
                    for(int i=-21;i<=21;i++)
                        g.Tube(x+a*.079f,y+3.081f,2.69f*i,2.57f,.038f,i%7==0?0xf3e4c1:0xf4fff5,Lamp,8);
                }
                for(int i=-21;i<=21;i++)
                    g.Box(x,y+3.084f,2.69f*i-1.313f,.457f,.115f,.065f,0xb6b6a8,Steel);
            }
            for(int i=-10;i<=10;i++)
            {
                float z=i*5.4f;
                if(!Pier(i))continue;
                g.Box(0,y+3.297f,z,3.36f,.28f,.68f,0xe5dfd0,Plaster);
                for(int k=-1;k<=1;k+=2)
                {
                    float x=k<0?-1.02f:.26f;
                    g.Box(x,y+1.629f,z,.527f,3.269f,.73f,upper?0xf3e2bf:0xdfe6dc,Porcelain);
                    g.Box(x,y+.156f,z,.571f,.311f,.759f,StoneGrey,Steel);
                    g.Box(x,y+.318f,z,.58f,.022f,.768f,Brass,Bright);
                    g.Box(x,y+2.629f,z,.541f,.154f,.745f,k<0?Gold:Red,Enamel);
                    for(int m=-1;m<=1;m+=2)
                    {
                        g.Box(x+k*.261f,y+1.504f,z+m*.362f,.031f,2.89f,.025f,Nickel,Bright);
                        g.Box(x,y+2.733f+m*.166f,z,.543f,.018f,.743f,Brass,Bright);
                    }
                    g.Box(x,y+3.026f,z,.714f,.261f,.955f,0xe1dbc7,Plaster);
                    if((i&1)!=0)continue;
                    g.Box(x+k*.283f,y+1.509f,z,.057f,1.852f,.398f,Cocoa,Steel);
                    g.Box(x+k*.317f,y+1.509f,z,.018f,1.804f,.359f,0xfff8df,Backlit);
                    g.Box(x+k*.331f,y+.791f,z,.015f,.088f,.362f,k<0?Gold:Red,Enamel);
                    Label(Body,"赤\n坂\n見\n附",x+k*.348f,y+1.624f,z,.234f,Black,-k*90);
                }
                if(i%2==0 && i!=0)
                {
                    g.Box(-.38f,y+1.026f,z,.778f,1.841f,.666f,0x71503a,Timber);
                    for(int k=-1;k<=1;k+=2)
                    {
                        g.Box(-.38f,y+1.216f,z+k*.35f,.683f,1.274f,.046f,Cream,Backlit);
                        g.Box(-.38f,y+1.216f,z+k*.379f,.634f,1.219f,.025f,White,Poster+((i+(k>0?1:0))&3));
                    }
                }
            }
            for(int end=-1;end<=1;end+=2)
            {
                Board(y,sign,end*12.15f);
                Board(y,sign,end*34.47f);
            }
        }

        void Board(float y,int sign,float z)
        {
            for(int k=-1;k<=1;k+=2)
            {
                float x=k*1.13f;
                g.Box(x,y+3.011f,z,.041f,.879f,.047f,Nickel,Bright);
                int n=Number(k<0?"G":"M",sign);
                string terminal=k<0?(sign>0?"渋谷":"浅草"):(sign>0?"荻窪":"池袋");
                string en=k<0?(sign>0?"Shibuya":"Asakusa"):(sign>0?"Ogikubo":"Ikebukuro");
                g.Box(x,y+2.491f,z,2.245f,.641f,.192f,Black,Enamel);
                for(int side=-1;side<=1;side+=2)
                {
                    g.Box(x,y+2.491f,z+side*.104f,2.185f,.567f,.027f,0xfff8df,Backlit);
                    g.Box(x+k*.831f,y+2.491f,z+side*.124f,.492f,.57f,.022f,k<0?Gold:Red,Enamel);
                    int yaw=side>0?180:0;
                    Label(Body,n.ToString(),x+k*.831f,y+2.499f,z+side*.145f,.387f,k<0?Black:White,yaw);
                    Label(Body,terminal+" 方面",x-k*.25f,y+2.603f,z+side*.145f,.219f,Black,yaw);
                    Label(Body,en,x-k*.25f,y+2.35f,z+side*.145f,.14f,Black,yaw);
                }
            }
        }

        void Stair(int end)
        {
            const int count=30;
            float length=Top-Bottom;
            for(int i=0;i<count;i++)
            {
                float y=(i+1)*Rise/count-Rise,z=Bottom+length*(i+.5f)/count;
                g.Box(0,y-.088f,end*z,2.48f,.177f,length/count+.008f,0xa69f92,Terrazzo);
                g.Box(0,y+.006f,end*(z-.128f),2.482f,.011f,.05f,0x49473e,Steel);
                g.Box(0,y+.009f,end*(z-.074f),2.477f,.007f,.015f,0xd4b282,Bright);
            }
            for(int k=-1;k<=1;k+=2)
            {
                float x=k*1.24f;
                g.Box(x,-1.843f,end*(Bottom+Top)*.5f,.187f,5.91f,length+.106f,0xe5dbbe,Tile);
                g.Box(x,1.154f,end*(Bottom+Top)*.5f,.21f,.09f,length+.164f,0x71422a,Timber);
                g.Box(x,.795f,end*(Bottom+Top)*.5f,.199f,.09f,length+.092f,0x466c67,Enamel);
                g.Box(x,-2.704f,end*(Bottom+Top)*.5f,.199f,.12f,length+.092f,0x537570,Enamel);
                g.Rod(new(k*1.017f,-Rise+.93f,end*Bottom),new(k*1.017f,.93f,end*Top),.038f,Brass,Bright,12);
                for(int i=0;i<=6;i++)
                {
                    float z=end*(Bottom+i*1.6f),y=-Rise+.93f+i*.8f;
                    g.Rod(new(k*1.018f,y-.051f,z),new(k*1.22f,y-.093f,z),.023f,Nickel,Bright);
                }
            }
            g.Box(0,.565f,end*(Bottom-.034f),2.47f,1.13f,.146f,0xe5dbbe,Tile);
            g.Box(0,1.154f,end*(Bottom-.034f),2.54f,.085f,.186f,0x71422a,Timber);
            g.Box(0,-2.86f,end*(Top+.034f),2.47f,3.88f,.148f,0xe1e4d3,Tile);
            for(int floor=1;floor<=2;floor++)
            {
                int face=floor==1?end:-end;
                float y=(floor==1?0:-Rise)+2.462f,z=end*(floor==1?Top:Bottom);
                g.Box(0,y,z,2.186f,.522f,.18f,Black,Steel);
                for(int k=-1;k<=1;k+=2)
                {
                    g.Box(k*.87f,y+.536f,z,.036f,.872f,.051f,Nickel,Bright);
                    float front=z+k*.103f;
                    g.Box(0,y,front,2.13f,.463f,.044f,0xffffe3,Backlit);
                    string text=k!=face?"赤坂見附":floor==1?"↓  3  浅草   4  池袋":"↑  1  渋谷   2  荻窪";
                    Label(Body,text,0,y,z+k*.139f,.193f,Black,k>0?180:0);
                }
            }
        }

        void WallRun(int k,float y,TokyoLine line,int sign,int number)
        {
            int trim=k<0?Gold:Red;
            float x=Wall*k;
            g.Box(x,y+1.1f,0,.28f,4.97f,Half*2,sign>0?0xe2d8ba:0xd5e6db,Tile);
            g.Box(x-k*.155f,y+.152f,0,.042f,1.53f,Half*2,0x53524b,Cement);
            g.Box(x-k*.166f,y+2.534f,0,.04f,.127f,Half*2,trim,Enamel);
            g.Box(x-k*.166f,y+.913f,0,.04f,.056f,Half*2,Brass,Bright);
            g.Box(k*(Rail+.295f),y+3.467f,0,3.846f,.198f,Half*2,0x989587,Cement);
            for(int i=0;i<6;i++)g.Tube(x-k*.25f,y+.153f*i-.165f,0,2*Half,.043f,0x302d29,Steel,8);
            for(int i=0;i<3;i++)g.Tube(x-k*(.37f+.34f*i),y+3.087f,0,2*Half,.114f,0x796c5d,Steel,10);
            for(int i=-10;i<=10;i++)
            {
                float z=i*5.4f;
                g.Box(x-k*.29f,y+.254f,z,.132f,1.15f,.056f,Nickel,Steel);
                g.Box(k*5.32f,y+3.241f,z,4.069f,.316f,.332f,0x9d9589,Cement);
                g.Box(x-k*.2f,y+1.731f,z,.099f,1.369f,2.189f,0x433834,Steel);
                if(i%3==0)
                {
                    g.Box(x-k*.268f,y+1.731f,z,.047f,1.307f,2.139f,White,Backlit);
                    g.Box(x-k*.294f,y+1.439f,z,.026f,.084f,2.139f,trim,Enamel);
                    float px=x-k*.324f;
                    Label(Body,AkasakaWalk.Station,px,y+2.059f,z,.38f,Black,k*90);
                    Label(Body,"Akasaka-mitsuke",px,y+1.666f,z,.164f,Ink,k*90);
                    string next=line.Stops[line.Index(AkasakaWalk.Station)+sign].Name;
                    Label(Body,k*sign>0?"←  "+next:next+"  →",px,y+1.231f,z,.158f,Black,k*90);
                }
                else g.Box(x-k*.268f,y+1.731f,z,.035f,1.309f,2.136f,White,Poster+((i+number)&3));
            }
            for(int car=0;car<line.Cars;car++)
            for(int j=0;j<line.Doors;j++)
            {
                float z=line.Centre(car)+line.Door(j);
                g.Box(k*3.106f,y+.007f,z,.092f,.01f,1.368f,trim,Enamel);
                for(int d=-1;d<=1;d+=2)
                    g.Box(k*3.17f,y+.01f,z+d*.749f,.318f,.012f,.071f,White,Enamel);
            }
        }

        void RailBed(int k,float y,int index,Material skin)
        {
            var bed=new ShowaMesh(skin);
            float x=k*Rail;
            bed.Box(x,y-1.227f,0,3.222f,.216f,2*Half,0x484544,Cement);
            for(int i=-95;i<=95;i++)bed.Box(x,y-1.081f,i*.606f,2.324f,.148f,.22f,0x524231,Timber);
            for(int d=-1;d<=1;d+=2)
            {
                bed.Box(x+d*.715f,y-.95f,0,.072f,.135f,2*Half,Nickel,Steel);
                bed.Box(x+d*.715f,y-.878f,0,.081f,.045f,2*Half,Aluminium,Bright);
                float z=d*(Half+50);
                // Recess the tunnel mouths. Trains pass a real opening,
                // and sleepers and cables continue into the darkness.
                bed.Box(x,y+1.164f,z+d*14,4.27f,4.967f,.35f,0x191716,Cement);
                float centre=d*(Half+32);
                bed.Box(x,y+3.38f,centre,4.22f,.193f,64,0x463f39,Cement);
                bed.Box(x,y-1.15f,centre,4.22f,.201f,64,0x413d38,Cement);
                for(int wall=-1;wall<=1;wall+=2)
                {
                    bed.Box(x+wall*2.048f,y+1.1f,centre,.194f,4.72f,64,0x433d37,Cement);
                    bed.Box(x+wall*.715f,y-.927f,centre,.082f,.125f,64,Nickel,Steel);
                    for(int j=0;j<3;j++)bed.Tube(x+wall*1.92f,y+.37f+j*.19f,centre,64,.044f,0x39342e,Steel,6);
                }
                for(int j=0;j<51;j++)bed.Box(x,y-1.04f,d*(Half+.26f+j*.61f),2.39f,.113f,.216f,0x564231,Timber);
                bed.Box(x+k*1.87f,y+1.94f,d*(Half+7),.079f,.067f,1.19f,0xcfa766,Lamp);
            }
            track[index]=bed.Bake("軌道 "+(index+1),Body);
        }

        internal static bool TrainVisible(TokyoLine line,float offset)=>
            Mathf.Abs(offset)<Half+line.Cars*line.CarLength/2+1;

        internal void Place(TokyoTrip t,float stationZ,int sign,bool here,float hour,int limit)
        {
            foreach(var clock in clocks)clock.Set(hour);
            var origin=Origin(t.Line.Code,sign);
            Body.localPosition=Vector3.forward*stationZ-origin;
            for(int i=0;i<4;i++)
            {
                int face=i<2?1:-1;
                var line=(i&1)==0?ginza:marunouchi;
                bool main=line==t.Line && face==sign;
                bool use=!(t.Riding && main);
                track[i].gameObject.SetActive(use);
                if(!use)
                {
                    if(units[i]!=null)units[i].Body.gameObject.SetActive(false);
                    continue;
                }
                float phase;
                if(here)phase=t.Akasaka.TimeFor(line.Code,face);
                else if(t.Shared)phase=line.Timetable.Phase(line.Index(AkasakaWalk.Station),face,t.SyncSeconds);
                else phase=Mathf.Repeat(-t.Remaining+(line==t.Line?0:line==ginza?2:-2)+(face!=sign?12:0),114);
                float distance=Offset(line,face,phase,t.Shared);
                bool near=TrainVisible(line,distance);
                if(near)
                {
                    units[i]??=new ShowaTrain(Body,stock,glass,line);
                    var unit=units[i];
                    unit.Body.localPosition=Origin(line.Code,face)+Vector3.forward*distance;
                    unit.AtIsland(t,face,phase,Side(line.Code));
                }
                if(units[i]!=null)units[i].Body.gameObject.SetActive(near);
                if(face==sign && !main)OtherCar(t,line,distance+stationZ,near);

            }
            for(int i=0;i<people.Length;i++)
            {
                int deck=(i&1)==0?1:-1,k=i%4<2?1:-1;
                bool walking=i%6<2;
                float time=hour*360*(1+.0183f*i)+i*14.3f;
                float z=walking?Mathf.PingPong(time,104)-52:(i/4-2.5f)*13.83f+k*3.411f;
                var pos=new Vector3((walking?2.03f:3.012f)*k,deck==1?0:-Rise,z);
                bool visible=i<limit && Mathf.Abs(stationZ)<176 &&
                    (pos+Body.localPosition-t.Feet).sqrMagnitude>.28f;
                if(visible)
                {
                    var c=people[i]??=new Commuter(Body,Colour(i),i%6);
                    c.Pose(pos,walking?(Mathf.Repeat(time,208)>104?180:0):k*90,false,walking);
                }
                if(people[i]!=null)people[i].Body.gameObject.SetActive(visible);
            }
        }

        // Repeat the active train's seating rule on the other edge. Use
        // identical wardrobe slots so the people remain when you cross.
        void OtherCar(TokyoTrip t,TokyoLine line,float offset,bool visible)
        {
            float x=Side(t.Line.Code)*Rail*2;
            int first=Mathf.FloorToInt((t.Feet.z-offset)/line.CarLength+(line.Cars-1)*.5f)-1;
            for(int car=first;car<first+4;car++)
            {
                int count=visible && car>=0 && car<line.Cars?TokyoPassengers.Count(line,car):0;
                for(int i=0;i<4;i++)
                {
                    int slot=(car&3)*4+i;
                    if(i<count)
                    {
                        var c=readers[slot]??=new Commuter(Body.parent,0x343948,slot+slot/4);
                        var p=TokyoPassengers.Seat(line,car,i);
                        float yaw=p.x>0?-90:90;
                        TokyoPassengers.Prepare(c,line,car,i,count);
                        c.Pose(p+new Vector3(x,0,offset),yaw,true,false);
                    }
                    if(readers[slot]!=null)readers[slot].Body.gameObject.SetActive(i<count);
                }
            }
        }
        public void Visible(bool active)
        {
            Body.gameObject.SetActive(active);
            if(!active)foreach(var c in readers)if(c!=null)c.Body.gameObject.SetActive(false);
        }

        static int Colour(int i)=>(i%5) switch {0=>0x6c392e,1=>0x837665,2=>0x394f4a,3=>0x344161,_=>0x28292e};
        internal static float Offset(TokyoLine line,int direction,float phase,bool shared)
        {
            if(shared)return TokyoTrip.SharedOffset(line,line.Index(AkasakaWalk.Station),direction,phase,out _);
            if(phase<=31)return 0;
            float t=phase-31;
            const float wait=83;
            float part=Mathf.Min(t,wait-t);
            return direction*(t<wait*.5f?1:-1)*(.475f*part*part);
        }
    }
}
