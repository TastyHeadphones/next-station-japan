using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    // Local lengths are exact within a segment. Only the pieces within the far
    // clip plane are resident, and scenery is recycled on a 48 metre grid.
    sealed partial class TokyoScenery
    {
        const int Count=15, Length=48;
        readonly Transform[] tracks=new Transform[Count],bores=new Transform[Count];
        readonly Transform[] streets=new Transform[Count],banks=new Transform[Count];
        readonly ShowaMesh g,trees;
        readonly Transform[] adjacent=new Transform[Count];
        readonly Transform[] freight=new Transform[Count];
        readonly Transform crossing;
        readonly TokyoLine line;
        readonly Transform root;
        readonly AlignmentGrid grid;

        // Measure from a fixed point on the line. Trip.Travel starts over
        // on each arrival, including a turnback or a shared-clock catch-up.
        internal sealed class AlignmentGrid
        {
            readonly double[] metres;
            internal readonly double Pitch=Length,TrafficSpan=672;
            internal AlignmentGrid(TokyoLine route)
            {
                metres=new double[route.Count];
                for(int i=1;i<metres.Length;i++)
                    metres[i]=metres[i-1]+route.Metres(i-1,i);
                if(!route.Circular)return;
                // Fit whole repetitions around the ring. Anchor the scenery
                // at Harajuku so the shopfronts stay in their authored bays.
                double loop=metres[route.Count-1]+route.Metres(route.Count-1,0);
                int anchor=route.Index("原宿");
                double offset=anchor<0?0:metres[anchor];
                for(int i=0;i<metres.Length;i++)metres[i]-=offset;
                Pitch=loop/(Count*System.Math.Max(1,System.Math.Round(loop/(Count*Length))));
                TrafficSpan=loop/System.Math.Ceiling(loop/TrafficSpan);
            }

            internal double Position(int index,int direction,float travelled)=>metres[index]+direction*travelled;
            internal int Nearest(double position)=>(int)System.Math.Floor(position/Pitch+.5);
            internal float Centre(int tile,double position)=>(float)(tile*Pitch-position);
            internal static int Slot(int tile)=>((tile+Count/2)%Count+Count)%Count;
        }

        public TokyoScenery(Transform root,Material skin,Material foliage,TokyoLine line)
        {
            this.root=root;this.line=line;
            grid=new AlignmentGrid(line);
            g=new ShowaMesh(skin);trees=new ShowaMesh(foliage);
            Rail();Tunnel();Bank();crossing=Bridge();
            if(!Rural && line.Stops.Exists(stop=>stop.Daylight))Fleet();
            for(int i=0;i<Count;i++)
            {
                if(i>0)
                {
                    tracks[i]=Object.Instantiate(tracks[0],root);
                    bores[i]=Object.Instantiate(bores[0],root);
                    banks[i]=Object.Instantiate(banks[0],root);
                }
                if(i<5)Block(i);else streets[i]=Object.Instantiate(streets[i%5],root);
            }
            // Add only after cloning the streets, or later tiles inherit
            // a second copy. Both tracks reuse the same chairs and rails.
            for(int i=0;i<Count;i++)
            {
                var scale=new Vector3(1,1,(float)(grid.Pitch/Length));
                streets[i].localScale=banks[i].localScale=scale;
                adjacent[i]=Object.Instantiate(tracks[0],streets[i]);
                if(!line.Small && line.Code!="JX")
                {
                    if(i==0)
                    {
                        Contact(0);
                        g.Bake("Passing contact line",adjacent[i]);
                    }
                    else Object.Instantiate(adjacent[0].GetChild(0),adjacent[i]);
                }
                if(line.Code!="JY")continue;
                if(i>0)freight[i]=Object.Instantiate(freight[0],streets[i]);
                else
                {
                    freight[i]=Root("Yamanote freight alignment",streets[i]);
                    for(int n=1;n<=2;n++)
                    {
                        float x=n*4.15f;
                        Object.Instantiate(tracks[0],freight[i]).localPosition=Vector3.right*x;
                        Contact(x);
                    }
                    g.Bake("Freight contact lines",freight[i]);
                }
            }
        }

        internal const float RailTop=-.8555f;
        internal static float HalfGauge(TokyoLine route)=>route.Small||route.Code=="A"?.715f:.534f;

        void Rail()
        {
            g.Box(0,-1.227f,0,3.236f,.216f,Length,0x645e58,Ballast);
            for(int side=-1;side<=1;side+=2)
            {
                var a=new Vector3(1.617f*side,-1.119f,-24);
                var b=new Vector3(1.97f*side,-1.48f,-24);
                var dz=Vector3.forward*48;
                if(side>0)g.Face(a,a+dz,b+dz,b,0x5a544d,Ballast);
                else g.Face(b,b+dz,a+dz,a,0x5a544d,Ballast);
            }
            float gauge=HalfGauge(line);
            for(float z=-23.7f;z<24;z+=.6f)
            {
                g.Box(0,-1.081f,z,2.324f,.148f,.22f,0x594537,Timber);
                for(int s=-1;s<=1;s+=2)
                {
                    float rail=gauge*s;
                    g.Box(rail,-.994f,z,.278f,.035f,.17f,0x483b35,Steel);
                    // Staggered spike heads overlap the foot. Omit buried
                    // faces on the shared mesh used by every passing track.
                    for(int edge=-1;edge<=1;edge+=2)
                    {
                        float x=rail+edge*.093f,centre=z+edge*.031f;
                        Vector3 a=new(x-.031f,-.949f,centre-.024f);
                        Vector3 b=a+Vector3.forward*.048f,c=b+Vector3.right*.062f,d=a+Vector3.right*.062f;
                        var drop=Vector3.down*.028f;
                        g.Face(a,b,c,d,0x937763,Steel);
                        g.Face(a,a+drop,b+drop,b,0x604c42,Steel);
                        g.Face(c,c+drop,d+drop,d,0x604c42,Steel);
                        g.Face(d,d+drop,a+drop,a,0x53443e,Steel);
                        g.Face(b,b+drop,c+drop,c,0x53443e,Steel);
                    }
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=gauge*s;
                g.Box(x,-.937f,0,.048f,.116f,Length,0x704535,Steel);
                g.Box(x,RailTop-.0225f,0,.081f,.045f,Length,0xb6afa9,Bright);
                g.Box(x,-.99f,0,.152f,.029f,Length,0x775043,Steel);
            }
            tracks[0]=g.Bake("Permanent way",root);
        }

        void Tunnel()
        {
            g.Box(0,3.58f,0,5.245f,.271f,Length,0x73685c,Cement);
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(s*2.549f,1.11f,0,.35f,5.848f,Length,0x847867,Cement);
                g.Box(s*2.017f,-1.12f,0,.94f,.409f,Length,0x5a554f,Cement);
                g.Box(s*2.22f,3.145f,0,.784f,.224f,Length,0x514d42,Cement,roll:s*-49);
                for(int k=0;k<5;k++)g.Tube(s*2.257f,.13f+k*.109f,0,Length,.044f,0x2b2a27,Steel,8);
                g.Tube(s*2.269f,2.268f,0,Length,.103f,0x444340,Steel,10);
                for(int j=-5;j<=5;j++)
                {
                    g.Box(s*2.243f,1.284f,j*4f,.214f,4.497f,.186f,0x4c453b,Steel);
                    g.Box(s*2.1f,.324f,j*4f,.183f,.762f,.059f,0x6f6458,Steel);
                }
                for(int j=-1;j<=1;j+=2)
                {
                    g.Box(s*2.138f,2.009f,j*12,.154f,.163f,1.282f,Nickel,Steel);
                    g.Box(s*2.039f,2.009f,j*12,.041f,.062f,1.113f,0xc2b577,Lamp);
                }
            }
            bores[0]=g.Bake("Twin track bore",root);
        }

        void Tree(float x,float baseY,float z,float size,int kind)
        {
            Vector3 bottom=new(x,baseY,z);
            var up=Vector3.up*size;
            for(int k=-1;k<=1;k++)
            {
                float angle=k*.993f+Mathf.Sin(z)*.19f;
                Vector3 r=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*size*.49f;
                trees.Face(bottom-r,bottom-r+up,bottom+r+up,bottom+r,k==0?White:0xb8b9ab,kind&3);
            }
        }

        Transform Bridge()
        {
            // Painted plate girders and masonry abutments over the Kanda cutting.
            for(int i=-1;i<=1;i+=2)
            {
                g.Box(27*i,1,0,5,12,11,0x8c8270,Cement);
                g.Box(0,6.77f,i*4.54f,53,1.4f,.32f,0x345849,Steel);
                g.Box(0,6.11f,i*4.54f,53,.14f,.67f,0x345849,Steel);
                for(int j=-13;j<=13;j++)
                {
                    g.Box(j*2,6.74f,i*4.54f,.101f,1.347f,.574f,0x466154,Steel);
                    g.Box(j*2,7.89f,i*4.54f,.072f,1.24f,.073f,Black,Steel);
                }
                for(int n=0;n<3;n++)g.Box(0,7.88f+n*.296f,i*4.54f,52,.058f,.054f,0x474a3b,Steel);
            }
            g.Box(0,7.339f,0,56,.388f,9.17f,0x827768,Cement);
            for(int n=-12;n<=12;n++)g.Box(n*2,6.804f,0,.174f,.68f,9.1f,0x345849,Steel);
            return g.Bake("Kanda bridge",root);
        }

        void Contact(float x)
        {
            g.Tube(x,4.177f,0,Length,.019f,0x342b20,Steel,6);
            g.Tube(x,4.96f,0,Length,.017f,0x443934,Steel,6);
            for(int j=-3;j<3;j++)
                g.Box(x,4.568f,4+j*8,.017f,.782f,.017f,0x4a413c,Steel);
            g.Box(x,5.066f,0,.094f,.272f,.103f,0x60584f,Steel);
        }

        void Block(int i)
        {
            var rand=new System.Random(162+i*4731);
            float R(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rand.NextDouble());
            bool rural=Rural;
            g.Box(0,-2.386f,0,30,1.817f,Length,0x656360,Ballast);
            g.Box(0,-6.25f,0,192,.35f,Length,0x564e47,Cement);
            for(int s=-1;s<=1;s+=2)
            {
                float x=14.86f*s;
                if(traffic[0]!=null)Frontage(s,i);
                g.Box(x,-1.263f,0,.218f,.514f,Length,0x9b9385,Cement);
                for(int j=0;j<3;j++)g.Tube(x,.33f*j-.73f,0,Length,.037f,Nickel,Steel);
                for(int j=-8;j<8;j++)g.Box(x,-.527f,3*j,.067f,1.054f,.069f,0x6f6b62,Steel);
                // Drainage channel and covered signal cable run inside the fence.
                g.Box(s*14.47f,-1.45f,0,.32f,.168f,Length,0x393634,Cement);
                for(int j=-12;j<12;j++)
                    g.Box(s*14.47f,-1.35f,1+j*2,.388f,.064f,1.971f,0x878077,Cement);
                if(i%2==0)
                {
                    g.Box(s*14.34f,-.89f,s*6,.48f,1.06f,.79f,0x77766b,Steel);
                    g.Box(s*14.34f,-.333f,s*6,.574f,.058f,.867f,0x575853,Steel);
                    for(int v=0;v<4;v++)g.Box(s*14.09f,-.56f-v*.059f,s*6,.025f,.029f,.54f,0x2f3433,Steel);
                }
                for(int j=-1;j<=1;j++)
                {
                    var z=j*16;
                    int kind=rand.Next(4);
                    float h=kind==3?9.7f:R(13,25),a=rural?R(19,26):R(25,28);
                    if(rural)
                    {
                        for(int n=-1;n<=1;n++)Tree(s*R(16,27),-4,z+n*4,R(7,14),rand.Next(4));
                        g.Box(s*33,-2.8f,z,39,4.9f,16,0x585f3d,Cement);
                        for(int n=-1;n<=1;n++)Tree(s*R(32,47),-.5f,z+n*5,R(10,22),rand.Next(4));
                        if(kind!=3)continue;
                        h=11;a=24;
                    }
                    if(kind==0 || kind==2)Tree(s*(a-(rural?3:2.1f)),rural?-5.37f:RoadY+.14f,z+6,R(8,15),rand.Next(4));
                    g.Box(s*(a+5),h*.5f-6,z,9.9f,h,15.8f,0xd7d5cd,Street+kind);
                    g.Box(s*(a+5),h-6,z,10.42f,.237f,16,0xb2ae9e,Cement);
                    g.Box(s*(a+5),h-5.16f,z+2,3.2f,1.82f,4.01f,0x817867,Steel);
                    if(j!=1)
                    {
                        g.Rod(new(s*(a+6),h-6,z),new(s*(a+6),h-1,z),.059f,Nickel,Steel);
                        for(int n=0;n<6;n++)g.Box(s*(a+6),h-1,z+n*.247f,1.14f,.033f,.034f,Nickel,Steel);
                    }
                    if(kind==1||kind==3)
                    {
                        g.Box(s*(a-.66f),rural?-1.42f:RoadY+2.95f,z,1.56f,.163f,14.2f,0x9f3f32,Enamel,roll:s*16);
                        if(rural)g.Box(s*(a-.68f),1.56f,z+6,1.35f,4.332f,.39f,0xf8d794,Enamel);
                        else ShopBlade(s,a,z+6,kind==1);
                    }
                }
                for(int j=-1;j<=1;j++)
                {
                    if(rural)continue;
                    float h=R(16,48);
                    g.Box(s*R(51,74),h*.5f-6,j*16,20,h,16,0xbdb8b3,Street);
                }
                // Telegraph lines, balcony shadows and the second pair of rails
                // give different parallax to the foreground and background.
                for(int j=-1;j<=1;j+=2)
                {
                    g.Rod(new(s*14.87f,-2,j*12),new(s*14.87f,7,j*12),.145f,0x938979,Cement,10,.084f);
                    g.Box(s*14.87f,5.85f,j*12,2.41f,.084f,.059f,0x585347,Steel);
                    g.Box(s*14.87f,2.23f,j*12,.25f,.449f,.409f,Aluminium,Steel);
                    for(int n=-2;n<=2;n++)
                    {
                        g.Rod(new(s*(14.87f+n*.51f),5.82f,j*12),new(s*(14.87f+n*.51f),6.056f,j*12),.068f,Cream,Porcelain);
                        if(j<0)g.Tube(s*(14.87f+n*.51f),5.97f,0,Length,.024f,Black,Steel,5);
                    }
                }
            }
            if(line.Code!="JX")
            {
                g.Box(0,5.271f,0,30.61f,.21f,.254f,0x64645b,Steel);
                for(int k=-1;k<=1;k+=2)
                {
                    g.Box(k*14.88f,1.858f,0,.21f,7.18f,.27f,0x64645b,Steel);
                    g.Box(k*14.33f,4.61f,0,1.6f,.148f,.149f,0x64645b,Steel,roll:-k*45);
                }
            }
            if(!line.Small && line.Code!="JX")Contact(0);
            streets[i]=g.Bake("Shōwa shopfronts • "+i,root);
            trees.Bake("Street trees",streets[i]);
        }

        void Bank()
        {
            g.Box(0,-2.12f,0,7.4f,1.574f,Length,0x874b33,Brick);
            g.Box(0,-4.352f,0,112,.168f,Length,0x435c50,Water);
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(s*3.467f,-3.14f,0,.275f,4.44f,Length,0x887969,Cement);
                g.Box(s*27,-3.997f,0,5,2.155f,Length,0x756d56,Cement);
                for(int k=0;k<4;k++)g.Tube(s*3.47f,-.596f+k*.215f,0,Length,.039f,0x34534c,Steel);
                for(int k=-8;k<8;k++)g.Box(s*3.47f,-.364f,k*3,.058f,1.433f,.056f,0x34534c,Steel);
                g.Box(s*39,4.5f,0,16,17,36,0xdad6c8,Street+2);
                for(int k=-3;k<=3;k++)
                {
                    Tree(s*(26.5f+Mathf.Sin(k*5)),-3.05f,k*7,9+2*Mathf.Cos(k*1.83f),k+s);
                    Tree(s*(29+Mathf.Sin(k*4)),-2.56f,k*7+2,13+3*Mathf.Sin(k*2.5f),k-2);
                    g.Box(s*25.01f,-3.4f,k*7,.38f,2.26f,6.88f,0x777065,Cement);
                    g.Box(s*25.17f,-2.179f,k*7,.12f,1.87f,.132f,0x3c4736,Steel);
                }
            }
            banks[0]=g.Bake("Sotobori embankment",root);
            trees.Bake("Riverbank trees",banks[0]);
        }

        static bool IsRiver(TokyoTrip t,float distance)
        {
            int low=Mathf.Min(t.Index,t.Target);
            if(t.Line.Code=="M" && low==5)
            {
                float fromOchanomizu=t.Index==5?distance:t.Distance-distance;
                return fromOchanomizu>71 && fromOchanomizu<182;
            }
            if(t.Line.Code=="M" && (low==12||low==13))
                return Mathf.Abs(t.Index==13?distance:t.Distance-distance)<195;
            if(t.Line.Code=="JC" && low==2 || t.Line.Code=="JB" && low>=13 && low<=16)
                return distance>0 && distance<t.Distance;
            return false;
        }

        public static bool Underground(TokyoTrip t,float d)
        {
            if(IsRiver(t,d))return false;
            float end=t.Distance;
            if(t.Stop.Daylight==t.Next.Daylight)return !t.Stop.Daylight;
            float open=t.Line.National?end*.46f:Mathf.Min(end*.42f,247);
            return t.Stop.Daylight?d>open:d<end-open;
        }

        public void Move(TokyoTrip trip,double clock)
        {
            float p=trip.Travel;
            int low=Mathf.Min(trip.Index,trip.Target);
            bool area=KandaScene.InRange(trip);
            bool subway=KandaRail.Metro(trip);
            float station=area?KandaRail.StationZ(trip):0;
            bool bridge=line.Code=="JB" && low==16 && !area;
            float bridgeAt=line.Code=="M"?126:245;
            float bridgeZ=trip.Direction*((trip.Index==low?bridgeAt:trip.Distance-bridgeAt)-p);
            crossing.gameObject.SetActive(bridge&&Mathf.Abs(bridgeZ)<320);
            if(bridge)crossing.localPosition=Vector3.forward*bridgeZ;
            double along=grid.Position(trip.Index,trip.Direction,p);
            float extent=(float)(grid.Pitch*.5);
            int middle=grid.Nearest(along);
            float other=trip.PassingTrack;
            bool parallel=line.Code=="JY" && line.Stops[low].Name is "代々木" or "原宿" or "渋谷";
            for(int i=0;i<Count;i++)
            {
                int tile=middle+i-Count/2;
                int j=AlignmentGrid.Slot(tile);
                float z=grid.Centre(tile,along);
                // Tunnel mouths and bespoke bridges are still specified
                // relative to the current station in the travel direction.
                float d=p+trip.Direction*z;
                bool special=area && !subway && Mathf.Abs(z-station)<399;
                bool tunnel=!special && (subway || Underground(trip,d));
                bool river=IsRiver(trip,d) && Mathf.Min(Mathf.Abs(d),Mathf.Abs(d-trip.Distance))>trip.Half+extent;
                var position=new Vector3(0,0,z);
                if(special||subway)river=false;
                // Preserve the two tunnel approaches on the same tiles as
                // the bridge ends. Only the open span has its own track bed.
                float left=z-extent,right=z+extent;
                if(area && subway && left<station+KandaRail.South && right>station+KandaRail.North)
                {
                    if(left<station+KandaRail.North)right=station+KandaRail.North;
                    else left=station+KandaRail.South;
                }
                tracks[j].gameObject.SetActive(!special && right>left);
                tracks[j].localPosition=Vector3.forward*((left+right)*.5f);
                tracks[j].localScale=new(1,1,(right-left)/Length);
                streets[j].gameObject.SetActive(!special&&!tunnel&&!river);
                banks[j].gameObject.SetActive(river);
                if(river)banks[j].localPosition=position;
                if(!tunnel)
                {
                    streets[j].localPosition=position;
                    adjacent[j].localPosition=Vector3.right*other;
                    if(freight[j])
                    {
                        freight[j].gameObject.SetActive(parallel);
                        freight[j].localRotation=other>0?Quaternion.Euler(0,180,0):Quaternion.identity;
                    }
                }
                float a=d-extent,b=d+extent;
                for(int id=0;id<2;id++)
                {
                    float c=id*trip.Distance;
                    float half=trip.LengthAt(id==0?trip.Stop:trip.Next);
                    if(Mathf.Abs(d-c)<half+extent)
                    {
                        if(d<c)b=Mathf.Min(b,c-half);
                        else a=Mathf.Max(a,c+half);
                    }
                }
                if(area && subway)
                {
                    // Clip at the actual river walls in either direction rather
                    // than snapping the opening to the 48 m recycling grid.
                    float lo=p+trip.Direction*(station+KandaRail.North);
                    float hi=p+trip.Direction*(station+KandaRail.South);
                    if(lo>hi)(lo,hi)=(hi,lo);
                    if(a<hi && b>lo)
                    {
                        if(a<lo)b=lo;
                        else a=hi;
                    }
                }
                bores[j].gameObject.SetActive(tunnel&&b>a);
                if(tunnel&&b>a)
                {
                    bores[j].localPosition=new(0,0,trip.Direction*((a+b)*.5f-p));
                    bores[j].localScale=new(1,1,(b-a)/Length);
                }
            }
            if(traffic[0]!=null)MoveTraffic(along,clock);
        }
    }
}
