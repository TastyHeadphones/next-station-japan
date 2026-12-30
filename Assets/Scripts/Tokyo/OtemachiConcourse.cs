using System.Collections.Generic;
using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;
using static Shiosai.OtemachiPlan;

namespace Shiosai
{
    // One entry per physical B1 line board. Yaw is the direction of travel
    // for the front. Both faces give arrows relative to the approaching rider.
    public readonly struct OtemachiBoard
    {
        public readonly Vector3 Origin;
        public readonly int Yaw;
        public readonly string Routes,Arrows,BackRoutes,BackArrows;
        OtemachiBoard(float x,float z,int yaw,string routes,string arrows,string backRoutes=null,string backArrows=null)
        {
            Origin=new(x,0,z);Yaw=yaw;Routes=routes;Arrows=arrows;
            BackRoutes=backRoutes;BackArrows=backArrows;
        }
        // Metres from each platform centre. Leave the transverse transfer
        // boards at the stair mouths clear. Heights are deck relative.
        public static IEnumerable<float> Destinations(string code)
        {
            if(code=="M")
            {
                yield return -43.7f;
                yield return -20.2f;
                yield return 3.9f;
                yield return 25.6f;
                yield return 46.8f;
                yield break;
            }
            for(int s=-1;s<=1;s+=2)
            {
                yield return s*5.9f;
                yield return s*32.51f;
                yield return s*59.4f;
                yield return s*(code=="I"?78.3f:83.7f);
            }
        }

        public static IEnumerable<OtemachiBoard> Upper()
        {
            // East, west, south and north are 90, -90, 180 and 0 degrees.
            yield return new(212,184,-90,"TCI","↑↑↑","M","↑");
            yield return new(205.27f,186,180,"TCI","→→→");
            yield return new(218.73f,186,180,"TCI","→→→");
            yield return new(196,183,90,"M","↑","TCI","↑↑↑");
            // Flank the branch at (172,183). T turns south before the
            // junction. Once across it, only the onward lines remain.
            yield return new(177,183,-90,"TCI","←↑↑","M","↑");
            yield return new(167,183,90,"MT","↑→","CI","↑↑");
            yield return new(172,178,0,"MCI","→←←","T","↑");
            yield return new(172,126,0,"M","↑","TCI","↑↑↑");
            yield return new(172,64,0,"M","↑","TCI","↑↑↑");
            // From the divided stairs, the right turn is still available
            // while crossing the junction. The near side of the old pair
            // obscured both onward arrows just as the rider made that turn.
            yield return new(172,8,180,"TCI","←→→","M","↑");
            yield return new(166,0,90,"TM","↑←","MCI","→↑↑");
            yield return new(178,-4,90,"T","↓","MCI","→↑↑");
            for(int x=44;x<160;x+=47)
                yield return new(x,0,90,"TM","↑↑","CI","↑↑");
            yield return new(7,0,-90,"CI","→←");
            yield return new(0,4,180,"TMI","←←↑");
            yield return new(0,-5,0,"CTM","↑→→");
            yield return new(0,-62,180,"IC","→↑");
            yield return new(0,-72,0,"ITM","←↑↑");
            yield return new(-5,-67,90,"CTM","←←←");
            yield return new(-23,-67,-90,"I","←");
            yield return new(-28,-69,0,"CTM","→→→");
            yield return new(-28,-117,0,"CTM","↑↑↑");
            yield return new(-28,-179,0,"CTM","↑↑↑");
            yield return new(-28,-215,0,"CTM","↑↑↑");
            yield return new(0,-96,0,"ITM","↑↑↑");
            yield return new(0,91,0,"M","→");
            yield return new(0,99,180,"CTI","↑↑↑");
            yield return new(0,44,180,"CTI","↑↑↑");
            yield return new(0,65,0,"M","↑");
            yield return new(6,96,-90,"CTI","←←←");
            yield return new(24,96,90,"M","←");
            yield return new(30,102,180,"CTI","→→→");
            yield return new(30,177,0,"M","→");
            yield return new(36,183,-90,"CI","←←");
            yield return new(78,183,90,"M","↑");
            yield return new(100,183,-90,"CI","↑↑");
        }
    }

    internal sealed partial class OtemachiStructure
    {
        void Stair(Flight f)
        {
            var parent=Root("階段",Body,f.Bottom);
            parent.localRotation=Quaternion.LookRotation(f.Forward);
            float w=f.Width*.5f;
            var lighting=new OtemachiLighting(-w-1,-1,f.Width+2,Run+2,4);
            float stoneWidth=f.Escalator?w+Flight.Divider:w*2;
            float centre=stoneWidth/2-w;
            if(f.Escalator)
            {
                // A continuous upward belt alongside the central Chiyoda flight.
                float angle=-Mathf.Atan2(Rise,Run)*Mathf.Rad2Deg;
                float extent=Mathf.Sqrt(Rise*Rise+Run*Run);
                const float mid=1.8f;
                g.Box(mid,Rise/2-.194f,Run/2,1.49f,.32f,extent,Black,Steel,pitch:angle);
                for(int k=-1;k<=1;k+=2)
                {
                    float x=mid+.67f*k;
                    g.Box(x,Rise/2+.33f,Run/2,.169f,1.061f,extent,Nickel,Steel,pitch:angle);
                    g.Box(x,Rise/2+.899f,Run/2,.176f,.079f,extent+.11f,0x2c2925,Grip,pitch:angle);
                    g.Rod(new(x,0,.01f),new(x,.87f,.01f),.074f,Black,Grip);
                    g.Rod(new(x,Rise,Run),new(x,Rise+.88f,Run),.074f,Black,Grip);
                }
                var step=new ShowaMesh(finish);
                step.Box(0,-.086f,0,1.168f,.181f,.32f,0x575853,Steel);
                for(int k=-32;k<=32;k++)
                    step.Box(k*.0175f,.011f,0,.008f,.016f,.315f,0x9c9d92,Steel);
                step.Box(0,.01f,-.141f,1.147f,.019f,.02f,0xc4983a,Enamel);
                var first=step.Bake("エスカレーター",parent);
                beltSteps.Add(first);
                for(int i=1;i<35;i++)beltSteps.Add(Object.Instantiate(first,parent));
            }
            const float rise=Rise/32, tread=Span/16;
            for(int i=0;i<32;i++)
            {
                float d=i*tread+(i>=16?Run-2*Span:0);
                float height=rise*(i+1);
                g.Box(centre,(height-.09f)*.5f,d+tread*.5f,stoneWidth,height+.09f,tread,0xb8b3a9,Terrazzo);
                g.Box(centre,height-.016f,d+.023f,stoneWidth,.035f,.056f,Nickel,Steel);
                g.Box(centre,height+.003f,d+.045f,stoneWidth,.009f,.023f,0x474743,Grip);
            }
            g.Box(centre,Rise*.25f,Run*.5f,stoneWidth,Rise*.5f,Run-2*Span,0xc3bcad,Terrazzo);
            void Rail(float x,float y,float z,float height,float length)
            {
                Vector3 a=new(x,y+.88f,z), b=a+new Vector3(0,height,length);
                g.Rod(a,b,.044f,0x775032,Timber,14);
                g.Rod(a-Vector3.up*.063f,b-Vector3.up*.063f,.029f,Aluminium,Bright,12);
                for(int i=0;i<=length;i++)
                {
                    Vector3 point=Vector3.Lerp(a,b,i/length);
                    g.Rod(point-Vector3.up*.91f,point,.027f,Nickel,Bright,10);
                }
            }
            for(int s=-1;s<=1;s++)
            {
                if(s==0&&!f.Shared)continue;
                float x=f.Escalator&&s==1?Flight.Divider-.122f:(w-.134f)*s;
                Rail(x,0,0,Rise/2,Span);
                Rail(x,Rise/2,Span,0,Run-2*Span);
                Rail(x,Rise/2,Run-Span,Rise/2,Span);
                if(s==0)continue;
                // The side walls below the opening meet a tiled parapet above.
                float height=Rise+(f.Shared?Ceiling:1.083f);
                g.Box(s*w,height*.5f,Run/2,.125f,height,Run,0xd8d5bb,Porcelain);
                g.Box(s*w,height,Run/2,.163f,.064f,Run,Nickel,Bright);
                if(f.Shared)
                    g.Box(s*(w-.071f),Rise*.5f+1.53f,Run/2,.026f,.156f,12.38f,0x906647,Enamel,pitch:-25.24f);
                else
                {
                    g.Box(s*(w+.067f),Rise+.29f,Run/2,.022f,.094f,Run,0x706251,Enamel);
                    g.Box(s*(w-.207f),Rise+.795f,Run*.5f,.142f,.077f,Run,Nickel,Steel);
                }
            }
            if(f.Shared)
            {
                g.Box(0,Rise*.5f+Ceiling+.074f,Run*.5f,f.Width+.22f,.18f,12.51f,Pearl,Soffit,pitch:-25.24f);
                for(int k=0;k<4;k++)
                {
                    float z=(k+.5f)*Run/4;
                    LampPair(lighting,0,z*Rise/Run+Ceiling-.226f,z,2.31f,true,z*Rise/Run);
                }
            }
            else
            {
                g.Box(0,Rise+.511f,0,f.Width,1.022f,.127f,0xc5beac,Porcelain);
                g.Box(0,Rise+1.054f,0,f.Width+.12f,.102f,.16f,Nickel,Bright);
                float h=f.Platform.Height;
                g.Box(0,(Rise+h)*.5f,0,f.Width,Rise-h,.166f,0xcdc2a3,Plaster);
                g.Box(0,h*.5f,Run,f.Width,h,.088f,0xd6d0bb,Porcelain);
                Advert(new(0,1.62f,Run+.051f),180,(int)f.Bottom.x,1.79f,1.27f);
                for(int j=0;j<3;j++)LampPair(lighting,0,Rise+Ceiling-.11f,1.97f+3.6f*j,1.97f,true,Flight.Height(1.97f+3.6f*j));
                // Indicate the platform at the head of each downward flight.
                var d=f.Platform;
                string dest=d.Direction==1?"荻窪方面":"池袋方面";
                string other=d.Pair && f.Forward.z>0?"反対側   Opposite side":"↑  乗換   Transfer";
                Sign(parent,new(0,Rise,Run+.53f),180,d.Code,"↓",
                     d.Pair?dest:null,d.Pair?(d.Direction==1?"Ogikubo":"Ikebukuro"):null,reverse:other);
            }
            floorMaps.Add(lighting.Apply(g.Bake("御影石",parent)));
        }

        // Short opposing flights in the public promenade between the two Tōzai
        // ticket halls. The tunnel above is straight across the walking route.
        void Underpass(Transform parent,OtemachiShadows shade,OtemachiLighting lighting)
        {
            const float width=8.2f, bottom=-Drop-.12f;
            const int stone=0xb4b1a4, trim=0x407a84;
            g.Box(Crossing,-Drop-.06f,0,2*Landing+StepLength,.12f,width,stone,Terrazzo);
            g.Box(Crossing,Ceiling+.083f,0,2*Shoulder,.166f,width,0xd9dacb,Soffit);
            g.Box(Crossing,(Ceiling+SoffitY)/2,0,2*TunnelHalf,Ceiling-SoffitY,width,Pearl,Soffit);
            shade.Contact(Crossing,0,TunnelHalf,4,.18f);
            for(int j=-4;j<=4;j++)
                g.Box(Crossing+j*1.12f,SoffitY-.009f,0,.024f,.025f,width,Nickel,Steel);
            for(int j=-1;j<=1;j++)
                for(int s=-1;s<=1;s+=2)
                    LampPair(lighting,Crossing+j*3.37f,SoffitY-.085f,s*2.12f,2.286f,true,-Drop);

            void Handrail(Vector3 a,Vector3 b)
            {
                g.Rod(a,b,.043f,0x774932,Timber,14);
                g.Rod(a-Vector3.up*.059f,b-Vector3.up*.059f,.023f,Nickel,Bright,10);
            }
            for(int s=-1;s<=1;s+=2)
            {
                float edge=Crossing+s*TunnelHalf;
                // The signs repeat the next choice from either side of the dip.
                Sign(parent,new(edge+s*.1f,0,0),s<0?90:-90,
                    s<0?"T":"MCI",s<0?"↑":"↑↑↑");
                for(int side=-1;side<=1;side+=2)
                {
                    float centre=side*3.13f;
                    g.Box(edge+s*.023f,2.52f,centre,.059f,.413f,1.097f,Nickel,Bright);
                    g.Box(edge+s*.057f,2.52f,centre,.017f,.359f,1.046f,0x292b28,Steel);
                    for(int vane=-3;vane<=3;vane++)
                        g.Box(edge+s*.073f,2.52f+vane*.047f,centre,.052f,.017f,1.033f,
                            0x9f9d94,Steel,roll:19*s);
                }
                PromenadeArt(s);
                g.Box(edge,SoffitY+.072f,0,.063f,.144f,width,0x665d53,Steel);
                g.Box(edge+s*.04f,SoffitY+.138f,0,.022f,.046f,width,0xd4a94f,Enamel);
                g.Box(edge+s*.012f,SoffitY+.25f,0,.036f,.065f,width,Nickel,Bright);
                // The side wall and its ceramic band continue below the normal floor.
                float wall=s*width/2;
                g.Box(Crossing,(Ceiling+bottom)/2,wall+s*.074f,2*Shoulder,Ceiling-bottom,.15f,
                      0xcbd8d4,Porcelain);
                void Band(float top,float height,float z,float depth,int color,int finish)
                {
                    g.Box(Crossing,top-Drop,z,2*Landing,height,depth,color,finish);
                    float span=Shoulder-Landing;
                    float angle=Mathf.Atan2(Drop,span)*Mathf.Rad2Deg;
                    float length=Mathf.Sqrt(span*span+Drop*Drop);
                    for(int end=-1;end<=1;end+=2)
                        g.Box(Crossing+end*(Landing+span/2),top-Drop/2,z,
                              length+.04f,height,depth,color,finish,roll:end*angle);
                }
                Band(2.223f,.119f,wall-s*.01f,.021f,trim,Enamel);
                Band(2.322f,.026f,wall-s*.018f,.014f,Nickel,Bright);
                g.Box(Crossing,-Drop+.106f,wall,2*Landing+.31f,.212f,.066f,0x625449,Steel);
                shade.Contact(Crossing,wall,Shoulder,.05f,.92f);
                Handrail(new(Crossing-Landing+RailEnd,.88f-Drop,s*SideRail),
                         new(Crossing+Landing-RailEnd,.88f-Drop,s*SideRail));
                for(int j=-2;j<=2;j++)
                {
                    float x=Crossing+2.11f*j;
                    g.Rod(new(x,.811f-Drop,s*SideRail),new(x,.76f-Drop,wall),.025f,Nickel,Bright);
                }
                for(int j=0;j<Risers;j++)
                {
                    float x=Crossing+s*(Landing+(j+.5f)*StepLength);
                    float h=(j+1)*StepRise-Drop;
                    float run=j==Risers-1?StepLength/2:StepLength;
                    g.Box(x+s*run/2,(h+bottom)/2,0,run,h-bottom,width,stone,Terrazzo);
                    g.Box(x+s*.027f,h-.014f,0,.069f,.032f,width,Nickel,Steel);
                    g.Box(x+s*.041f,h+.005f,0,.031f,.009f,width,0x474743,Grip);
                    g.Box(x+s*.068f,h+.004f,0,.009f,.008f,width,0x504c45,Grip);
                    shade.Contact(x-s*.045f,0,.014f,width/2,.33f);
                    for(int side=-1;side<=1;side+=2)
                        g.Box(x+s*run/2,h+.106f,side*width/2,run,.212f,.066f,0x625449,Steel);
                }
                for(int k=-1;k<=1;k++)
                {
                    Vector3 low=new(Crossing+s*Landing,.88f-Drop,k*SideRail);
                    Vector3 high=new(Crossing+s*Shoulder,.88f,k*SideRail);
                    Vector3 extension=Vector3.right*(s*RailEnd);
                    Handrail(low-extension,low);
                    Handrail(low,high);
                    Handrail(high,high+extension);
                    void Post(Vector3 top)
                    {
                        var foot=top-Vector3.up*.88f;
                        g.Rod(foot,top,.03f,Nickel,Bright,12);
                        g.Rod(foot,foot+Vector3.up*.058f,.071f,Nickel,Steel,14);
                        shade.Contact(foot.x,foot.z,.06f,.06f);
                    }
                    Post(low-extension);
                    Post((low+high)*.5f);
                    Post(high+extension);
                }
            }
        }

        // Partition a union of rooms along wall ends and stair wells. Adjacent
        // rectangles have no internal wall. Flight mouths are the only portals.
        void Concourse(int level)
        {
            var parent=Root("B"+level+"F • 連絡通路",Body,new(0,Floor(level),0));
            var shade=level==1?new OtemachiShadows(-34,-231,264,536,4):
                                   new OtemachiShadows(191,-13,175,25,6);
            var lighting=level==1?new OtemachiLighting(-34,-231,264,536,2):
                                      new OtemachiLighting(191,-13,175,25,3);
            var xs=new SortedSet<float>();
            var zs=new SortedSet<float>();
            if(level==2)
            {
                xs.Add(Crossing-Shoulder);
                xs.Add(Crossing+Shoulder);
                Underpass(parent,shade,lighting);
            }
            foreach(Rect r in Halls[level])
            {
                xs.Add(r.xMin);xs.Add(r.xMax);
                zs.Add(r.yMin);zs.Add(r.yMax);
            }
            foreach(var f in Flights)
            {
                if(!f.Shared && f.Upper!=level)continue;
                for(int s=-1;s<=1;s+=2)
                {
                    if(!f.Shared && s==1)
                    {
                        Vector3 c=(f.Bottom+f.Top)*.5f;
                        shade.Contact(c.x,c.z,level==1?f.Width/2:Run/2,level==1?Run/2:f.Width/2);
                    }
                    Vector3 a=f.Bottom+f.Right*(s*f.Width*.5f);
                    Vector3 b=f.Top+f.Right*(s*f.Width*.5f);
                    xs.Add(a.x);xs.Add(b.x);zs.Add(a.z);zs.Add(b.z);
                }
            }
            var x=new List<float>(xs);
            var z=new List<float>(zs);
            void Wall(Vector3 p,float length,int yaw)
            {
                var n=Quaternion.Euler(0,yaw,0)*Vector3.forward;
                if(InHall(level,p+n*.014f))return;
                if(Mathf.Abs(Link.Across(p))<Link.Width*.5f &&
                    Mathf.Abs(Link.Distance(p)-(level==1?Run:0))<.016f)return;
                shade.Contact(p.x,p.z,Mathf.Abs(n.x)>.5f?.05f:length/2,Mathf.Abs(n.z)>.5f?.05f:length/2,.91f);
                void Strip(float y,float h,float offset,float w,int colour,int type)
                {
                    var v=p+n*offset;
                    g.Box(v.x,y,v.z,length,h,w,colour,type,yaw:yaw);
                }
                Strip(Ceiling*.5f,Ceiling+.056f,.074f,.15f,level==1?0xe2d7bf:0xcbd8d4,Porcelain);
                Strip(.104f,.208f,0,.067f,0x625449,Steel);
                Strip(.228f,.029f,-.031f,.019f,Nickel,Bright);
                // A course of darker ceramic above the metal skirting. Keep
                // the face behind the poster cases and service panels.
                Strip(.335f,.184f,-.006f,.018f,level==1?0xb4a389:0x92aaa5,Porcelain);
                Strip(.434f,.014f,-.009f,.022f,level==1?0x80624d:0x486d72,Enamel);
                Strip(2.223f,.119f,-.01f,.021f,level==1?0x8c6848:0x407a84,Enamel);
                Strip(2.322f,.026f,-.018f,.014f,Nickel,Bright);
                Strip(3.032f,.149f,-.037f,.082f,0x72675c,Steel);
                int count=(int)(length/6.8f);
                for(int j=0;j<count;j++)
                {
                    var m=p+Vector3.Cross(Vector3.up,n)*((j+.5f-count*.5f)*length/count);
                    int picture=Mathf.FloorToInt(m.x*.47f+m.z*.29f)+j+yaw/90;
                    int bay=(Mathf.FloorToInt((m.x+m.z)/6.8f)+yaw/90+level*2)&7;
                    if(bay==1 || bay==6)continue;
                    if(bay==3){LineCase(m,yaw);continue;}
                    if(bay==5){ServicePanel(m,yaw);continue;}
                    Advert(m+Vector3.up*1.341f,yaw,picture,1.156f,1.472f);
                    if(bay==0 || bay==4)continue;
                    float shift=j%2==0?1.35f:-1.35f;
                    Advert(m+Vector3.up*1.341f+Vector3.Cross(Vector3.up,n)*shift,yaw,
                        picture+1+Mathf.Abs(j+yaw/90)%3,1.156f,1.472f);
                }
            }
            for(int i=1;i<x.Count;i++)
            for(int j=1;j<z.Count;j++)
            {
                float w=x[i]-x[i-1],d=z[j]-z[j-1];
                if(w<.001f||d<.001f)continue;
                Vector3 p=new(x[i]-w/2,0,z[j]-d/2);
                if(!InHall(level,p))continue;
                if(level==2 && Mathf.Abs(p.x-Crossing)<Shoulder)continue;
                bool hole=false;
                foreach(var f in Flights)if(f.Upper==level&&!f.Shared&&f.Inside(p)){hole=true;break;}
                if(!hole)g.Box(p.x,-.093f,p.z,w,.186f,d,0xc1b7a3,Terrazzo);
                g.Box(p.x,Ceiling+.083f,p.z,w,.166f,d,0xd9dacb,Soffit);
                Wall(new(x[i],0,p.z),d,90);
                Wall(new(x[i-1],0,p.z),d,-90);
                Wall(new(p.x,0,z[j]),w,0);
                Wall(new(p.x,0,z[j-1]),w,180);
            }
            PassageFittings(g,level);
            foreach(Vector3 gate in Gates)
            {
                if(Mathf.Abs(gate.y-Floor(level))>.02f)continue;
                float yaw=level==1?0:90;
                shade.Contact(gate.x,gate.z,level==1?.25f:.63f,level==1?.63f:.25f,.36f);
                shade.Contact(gate.x,gate.z,level==1?.13f:.48f,level==1?.48f:.13f,.87f);
                if(gate==TokyoGate){StaffedGate(parent,gate);continue;}
                g.Box(gate.x,.548f,gate.z,.257f,1.096f,.895f,0x766348,Porcelain,yaw:yaw);
                g.Box(gate.x,.068f,gate.z,.293f,.136f,.938f,0x544538,Steel,yaw:yaw);
                g.Box(gate.x,1.073f,gate.z,.298f,.085f,.974f,Aluminium,Bright,yaw:yaw);
                TicketPillar(gate,yaw);
            }
            // Pairs of tubes set in pressed metal ceiling panels with service grilles.
            void Row(float x0,float z0,int n,bool east=false,float spacing=4)
            {
                for(int i=0;i<n;i++)
                {
                    float x=x0+(east?spacing*i:0),z=z0+(east?0:spacing*i);
                    if(level!=2 || Mathf.Abs(x-Crossing)>TunnelHalf+1.2f)
                        LampPair(lighting,x,Ceiling-.084f,z,2.286f,east);
                    if(i%3!=1)continue;
                    float y=Ceiling-.021f;
                    x+=east?1.917f:0;z+=east?0:1.917f;
                    if(level==2 && Mathf.Abs(x-Crossing)<TunnelHalf+.28f)continue;
                    g.Box(x,y,z,.52f,.052f,.47f,0x4d4b44,Steel);
                    for(int s=-5;s<=5;s++)g.Box(x+s*.043f,y-.033f,z,.019f,.025f,.436f,Nickel,Bright);
                }
            }
            if(level==1)
            {
                foreach(var c in HallColumns)
                {
                    g.Rod(new(c.x,0,c.z),new(c.x,Ceiling,c.z),.36f,Mocha,Porcelain,32);
                    g.Rod(new(c.x,0,c.z),new(c.x,.179f,c.z),.381f,0x5a5041,Steel,32);
                    g.Rod(new(c.x,2.96f,c.z),new(c.x,Ceiling,c.z),.36f,0xd9c7a6,Plaster,32,.576f);
                    shade.Column(c.x,c.z,.381f);
                }
                TicketOffice(parent,shade);
                Map(parent,212,176.12f,180,1);
                Map(parent,172,-7.88f,180,1);
                Map(parent,-2.68f,0,-90,1);
                Map(parent,-30.68f,-67,-90,1);
                Map(parent,212,299.88f,0,1);
                Row(0,-101,52);
                Row(-28,-224,41);
                Row(-24,-67,6,true);
                Row(4,96,7,true);
                Row(30,97,22);
                Row(31,183,42,true);
                Row(172,6,44);
                for(int s=-1;s<=1;s+=2)
                {
                    Row(4,s*1.89f,41,true);
                    Row(166,s*1.83f,5,true);
                    Row(170,-6.1f,4,true);
                    for(int j=0;j<5;j++)Row(201+j*5.5f,238+s*46-12,7);
                }
                Clock(parent,new(175.75f,2.532f,-.06f),90,Ceiling);
                UpperSigns(parent);
            }
            else
            {
                for(int s=-1;s<=1;s+=2)Row(207,s*2.12f,39,true);
                Row(198,-5.81f,2,true);
                Row(198,-1.34f,2,true);
                Map(parent,201,3.97f,0,2);
                Sign(parent,new(201,0,-4),90,"T","←",reverse:"乗換   Transfer");
                Sign(parent,new(204,0,0),-90,"MCI","←←←",reverse:"↑    東西線    Tōzai");
                Sign(parent,new(199,0,-4),-90,"MCI","↑↑↑",reverse:"大手町   Ōtemachi");
                Sign(parent,new(241,0,0),-90,"MCI","↑↑↑",reverse:"大手町   Ōtemachi");
                Sign(parent,new(289,0,0),-90,"MCI","↑↑↑",reverse:"大手町   Ōtemachi");
                // Use both faces here too. Two shells two metres apart
                // would place a station name in front of either direction.
                Sign(parent,new(330,0,0),-90,"MCI","↑↑↑",backRoutes:"T",backArrows:"↑");
                Sign(parent,new(356,0,0),90,"MCI","↓↓↓",reverse:"乗換   Transfer");
            }
            var mesh=g.Bake("改札口 • 地下道",parent);
            floorMaps.Add(shade.Apply(mesh));
            floorMaps.Add(lighting.Apply(mesh));
        }

        void UpperSigns(Transform p)
        {
            foreach(var board in OtemachiBoard.Upper())
            {
                string reverse=board.BackRoutes!=null?null:board.Routes.Length>1?"大手町     Ōtemachi":"大手町";
                Sign(p,board.Origin,board.Yaw,board.Routes,board.Arrows,reverse:reverse,
                     backRoutes:board.BackRoutes,backArrows:board.BackArrows);
            }
            Sign(p,new(142,0,183),-90,"","↑","大手町ビル","Ōtemachi Bldg.");
            // Both directions are reachable on foot via the north bridge.
            Sign(p,new(212,0,291),180,"","→","池袋     荻窪","←",reverse:"←   池袋   荻窪   →");
        }
    }
}
