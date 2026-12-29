using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    // The glazed arcade, separate gate lines, intervening shaft and lower
    // distributor have independent lighting fields in their own floor frames.
    sealed partial class CentralHall
    {
        const int Amber=0xe6ad4c,Green=0x336954,Indigo=0x254167,Red=0xa9362d,
            Sand=0xd5c8ae,Ash=0x4b5250,Wood=0x76452e,Brass=0xb09461;
        readonly Material finish,glass;
        readonly ShowaMesh g,panes;
        public readonly Transform Body;
        readonly System.Collections.Generic.List<Texture2D> maps=new();
        readonly Transform[] flights=new Transform[2];
        readonly Commuter[] people=new Commuter[CentralTraffic.Capacity];
        readonly Transform[] bags=new Transform[CentralTraffic.Capacity];
        readonly Transform leather,black;
        static readonly int[] Coats={0x343440,0x725143,0x375568,0x843e35,0x313536,0x425851,
                                    0x673742,0x3e494f,0x685746,0x464055,0x514b3b,0x9e8664,0x293749};
        Transform room;
        OtemachiShadows shade;
        OtemachiLighting field;
        public CentralHall(Transform root,Material skin)
        {
            Body=Root("東京 • 地下中央口",root);
            finish=new(skin);
            finish.SetFloat("_Interchange",1);
            g=new(finish);
            glass=new Material(Resources.Load<Shader>("Showa/Glazing"));
            panes=new(finish,glass);
            leather=OtemachiCrowd.Case(Body,skin,0x57392b);
            black=OtemachiCrowd.Case(Body,skin,0x26282a);
            Arcade();
            Distributor();
            Descent();
        }
        public void Dispose()
        {
            foreach(var texture in maps)Object.Destroy(texture);
            Object.Destroy(finish);Object.Destroy(glass);
        }

        void Floor(string name,float x,float y,float z,float w,float d,int tile)
        {
            room=Root(name,Body,new(x,y,z));
            shade=new(-w/2-1,-d/2-1,w+2,d+2,9);
            field=new(-w/2-1,-d/2-1,w+2,d+2,5);
            g.Box(0,-.126f,0,w,.252f,d,tile,Terrazzo);
            g.Box(0,3.521f,0,w,.21f,d,0xd3cfc2,Soffit);
            for(int k=-1;k<=1;k+=2)
            {
                float edge=(d/2-2.27f)*k;
                g.Box(0,.001f,edge,w,.004f,.49f,0x827668,Terrazzo);
                g.Box(0,.003f,edge+.31f*k,w,.005f,.035f,Brass,Bright);
                g.Box(0,3.36f,edge,w,.183f,.82f,Ash,Steel);
                for(int j=-1;j<=1;j+=2)
                    g.Box(0,3.216f,edge+j*.406f,w,.157f,.067f,Cream,Enamel);
                for(float q=-w/2;q<w/2-.03f;q+=2.46f)
                {
                    float len=Mathf.Min(2.46f,w/2-q),p=q+len/2;
                    for(int j=-1;j<=1;j+=2)
                        g.Box(p,3.201f,edge+.145f*j,len-.056f,.067f,.123f,0xfffade,Lamp);
                    g.Box(p,3.153f,edge,len-.043f,.04f,.712f,0xffefd4,Backlit);
                    field.Add(p,edge,len,true,3.15f);
                }
            }
            for(float a=-w/2+1;a<w/2-.5f;a+=2)
            {
                g.Box(a,3.404f,0,.028f,.045f,d,Nickel,Steel);
                g.Box(a,.001f,0,.011f,.004f,d,0x796953,Steel);
            }
        }

        void Bake()
        {
            var t=g.Bake("人の流れ • Concourse",room);
            maps.Add(shade.Apply(t));
            maps.Add(field.Apply(t));
        }

        void Wall(float x,float z,float w,float d,int col)
        {
            g.Box(x,1.696f,z,w,3.42f,d,0xe3dfcd,Tile);
            g.Box(x,.122f,z,w+.038f,.244f,d+.038f,Ash,Terrazzo);
            g.Box(x,1.078f,z,w+.04f,.157f,d+.04f,col,Porcelain);
            g.Box(x,2.89f,z,w+.05f,.106f,d+.05f,col,Enamel);
            g.Box(x,2.801f,z,w+.055f,.021f,d+.055f,Brass,Bright);
            shade.Contact(x,z,w/2,d/2);
        }

        void Sign(float x,float z,float w,float yaw,int colour,string jp,string en)
        {
            var q=Quaternion.Euler(0,yaw,0);
            Vector3 centre=new(x,2.625f,z);
            void Box(float dy,float depth,float width,float h,float d,int col,int mat)
            {
                var a=centre+q*new Vector3(0,dy,depth);
                g.Box(a.x,a.y,a.z,width,h,d,col,mat,yaw:yaw);
            }
            Box(0,0,w,.758f,.146f,0x262923,Steel);
            Box(0,-.082f,w-.102f,.668f,.03f,0xfff6d7,Backlit);
            Box(-.288f,-.104f,w-.11f,.083f,.02f,colour,Enamel);
            var point=centre+q*Vector3.back*.126f;
            Label(room,jp,point.x,point.y+.143f,point.z,.239f,Black,yaw,w);
            Label(room,en,point.x,point.y-.132f,point.z,.148f,colour,yaw,w);
            for(int s=-1;s<=1;s+=2)
            {
                var a=centre+q*Vector3.right*(s*w*.36f);
                g.Box(a.x,3.183f,a.z,.033f,.45f,.033f,Nickel,Bright);
            }
        }

        void Arcade()
        {
            // Origin at -37.05,52. The east end opens onto the descent.
            Floor("B1 • 丸の内",-37.05f,0,52,63.9f,12,0xc6b79e);
            Wall(-32.05f,0,.2f,12,Green);
            Wall(32.05f,-5,.2f,2,Red);
            Wall(32.05f,5,.2f,2,Red);
            Wall(-17.25f,6.11f,29.4f,.22f,Green);
            Wall(14.7f,6.83f,34.5f,.22f,Green);
            Wall(-29.25f,-6.11f,5.4f,.22f,Green);
            Wall(-10.95f,-6.11f,16.8f,.22f,Green);
            Wall(14.7f,-6.83f,34.5f,.22f,Green);
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(14.7f,.015f,k*6.39f,34.5f,.071f,.91f,Ash,Steel);
                g.Box(14.7f,3.028f,k*6.36f,34.5f,.832f,.99f,Sand,Plaster);
                g.Box(30.87f,1.66f,k*6.07f,2.16f,3.37f,.158f,Wood,Timber);
                g.Box(-1.842f,1.66f,k*6.07f,1.49f,3.37f,.158f,Wood,Timber);
            }
            g.Box(31.9f,3.096f,0,.301f,.61f,8.2f,Wood,Enamel);
            for(int j=0;j<6;j++)
            {
                float x=26.05f-8*j;
                for(int k=-1;k<=1;k+=2)
                {
                    float z=k*3.73f;
                    g.Rod(new(x,0,z),new(x,3.28f,z),.391f,0xe7e3d7,Ivory,32);
                    g.Rod(new(x,0,z),new(x,.19f,z),.408f,Ash,Terrazzo,32);
                    g.Rod(new(x,.19f,z),new(x,.217f,z),.414f,Nickel,Bright,32);
                    g.Rod(new(x,2.975f,z),new(x,3.124f,z),.447f,Brass,Bright,32);
                    g.Box(x,.451f,z-k*.395f,.122f,.154f,.019f,Black,Steel);
                    shade.Column(x,z,.415f);
                }
                g.Box(x,3.388f,0,1.29f,.074f,.79f,Black,Steel);
                for(int i=-6;i<=6;i++)g.Box(x+i*.091f,3.339f,0,.045f,.063f,.761f,Nickel,Steel);
            }
            for(int i=0;i<4;i++)
            {
                float x=25.87f-i*7.78f;
                new ArcadeShop(this,x,1,i);
                new ArcadeShop(this,x,-1,i+4);
            }
            for(int i=-4;i<=4;i++)Gate(i*1.18f);
            Sign(-5.67f,.1f,5.6f,-90,Indigo,"↑    東都鉄道     横須賀線   総武快速線","Yokosuka   /   Sobu Rapid     B5");
            Sign(-8.01f,.1f,5.56f,90,Red,"↑    地下鉄     丸ノ内線","Subway     Marunouchi Line     B2");
            Sign(24.3f,0,4.68f,90,Red,"↑    丸ノ内線     池袋    荻窪","Marunouchi Line     Ikebukuro   /   Ogikubo");
            Sign(-18.3f,0,4.41f,-90,Indigo,"←    地下ホーム   1  •  4","Yokosuka   /   Sobu Rapid");
            Sign(-22.95f,-5.7f,4.69f,180,Indigo,"↓   横須賀線   総武快速線","B4    /    B5      Yokosuka   •   Sobu");
            Sign(-22.95f,5.7f,5.56f,0,Red,"→    出口    丸ノ内線","Exit       Subway    /    Marunouchi Line");
            for(int i=-1;i<=1;i++)
            {
                float x=-22.95f+i*2.35f;
                g.Box(x,1.31f,5.939f,2.126f,1.42f,.124f,Black,Steel);
                g.Box(x,1.31f,5.866f,2.044f,1.324f,.027f,Cream,Poster+((i+2)%4));
            }
            panes.Bake("Showcases",room,default,true);
            Bake();
        }

        void Gate(float z)
        {
            const float x=-6.95f;
            g.Box(x,.478f,z,1.13f,.939f,.342f,0x547266,Enamel);
            g.Box(x,.111f,z,1.16f,.222f,.355f,Ash,Steel);
            g.Box(x,.969f,z,1.163f,.052f,.366f,Nickel,Bright);
            g.Box(x,.998f,z,1.097f,.027f,.319f,Wood,Timber);
            for(int i=-1;i<=1;i+=2)
            {
                float a=x+i*.492f;
                g.Rod(new(a,.93f,z),new(a,1.179f,z),.021f,Nickel,Bright);
                g.Box(x+i*.571f,.655f,z,.031f,.433f,.205f,Aluminium,Bright);
                g.Box(x+i*.591f,.776f,z,.018f,.055f,.166f,Black,Grip);
            }
            g.Rod(new(x-.492f,1.18f,z),new(x+.492f,1.18f,z),.025f,Nickel,Bright);
            shade.Contact(x,z,.59f,.177f);
        }

        void Distributor()
        {
            Floor("B4 • のりかえ",-60,-14,13,28.8f,10,0xbdbcb5);
            for(int k=-1;k<=1;k+=2)
            {
                Wall(k*14.51f,0,.219f,10,Green);
                Wall(k*9,5.106f,10.8f,.211f,Green);
                Wall(k*12.34f,-5.105f,4.12f,.21f,Green);
                float x=9*k;
                g.Box(x,3.161f,-5.014f,2.76f,.658f,.245f,Ash,Enamel);
                Sign(x,-4.86f,3.73f,180,Indigo,k<0?"1    新橋    横浜方面":"4    新日本橋    千葉方面",
                    k<0?"Shimbashi    /    Yokohama":"Shin-nihombashi    /    Chiba");
                Sign(k*5.21f,0,3.64f,k>0?-90:90,Red,"↑    地下鉄   丸ノ内線","Subway     /     B1");
                Sign(k*5.37f,0,3.64f,k>0?90:-90,Indigo,k>0?"4   千葉   ↑":"1   新橋   ↑",k>0?"Chiba":"Shimbashi");
                for(int j=-1;j<=1;j+=2)
                {
                    g.Box(x+j*1.438f,1.406f,-4.886f,.246f,2.812f,.216f,0x364943,Steel);
                    g.Box(x+j*1.437f,1.41f,-4.764f,.173f,2.675f,.045f,0xf2efd7,Backlit);
                }
            }
            Wall(0,-5.105f,15.44f,.21f,Green);
            for(int k=-1;k<=1;k+=2)
            {
                float a=5.05f*k;
                g.Box(a,1.27f,-4.923f,4.69f,1.592f,.137f,Ash,Steel);
                g.Box(a,1.27f,-4.838f,4.552f,1.463f,.039f,Cream,Backlit);
                g.Box(a,1.261f,-4.799f,3.75f,.063f,.018f,Indigo,Enamel);
                for(int i=-1;i<=1;i++)
                {
                    float x=a+k*i*1.694f;
                    g.Tube(x,1.261f,-4.778f,.04f,.106f,i<0?Red:Indigo,Enamel,24);
                    g.Tube(x,1.261f,-4.75f,.023f,.054f,Cream,Backlit,24);
                    string name=i<0?"東京":k<0?i==0?"新橋":"品川":i==0?"新日本橋":"馬喰町";
                    Label(room,name,x,1.639f,-4.782f,.232f,Black,180);
                }
                Label(room,k<0?"Tokyo      Shimbashi      Shinagawa":"Bakurocho      Shin-nihombashi      Tokyo",a,.884f,-4.782f,.158f,Indigo,180,5);
            }
            Sign(0,-4.894f,7.117f,180,Indigo,"←    4     総武快速線                  横須賀線     1    →",
                "Shin-nihombashi     /     Chiba                         Shimbashi     /     Yokohama");
            Sign(0,3.56f,4.93f,0,Red,"↑   出口    丸ノ内線","B1      Exit     /     Marunouchi Line");
            Sign(0,3.72f,4.93f,180,Indigo,"←    4      千葉       新橋     1    →","Chiba                         Shimbashi");
            for(int j=-1;j<=1;j++)
            {
                float a=j*1.55f;
                g.Box(a,1.225f,-4.924f,1.325f,1.671f,.117f,0x403a31,Steel);
                g.Box(a,1.225f,-4.856f,1.258f,1.587f,.029f,0xe9d6b2,Poster+((j+4)%4));
            }
            Bake();
        }
        void Descent()
        {
            room=Root("B1 ↔ B4 • Escalators",Body,new(-60,-14,18));
            const float pitch=-26.56505f,span=31.305f;
            g.Box(0,3.305f,0,7.27f,.248f,.64f,Ash,Steel);
            g.Box(0,17.305f,27.901f,7.27f,.231f,.582f,Ash,Steel);
            g.Box(0,10.56f,14,7.33f,.26f,span,0xdddacb,Soffit,pitch);
            g.Box(0,6.67f,14,7.35f,.322f,span,Ash,Steel,pitch);
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(k*3.714f,8.59f,14,.228f,3.648f,span+1.9f,Sand,Tile,pitch);
                for(int j=0;j<2;j++)
                {
                    float x=k*(j==0?1.65f:3.48f);
                    g.Box(x,7.353f,14,.238f,1.048f,span+.43f,Ash,Steel,pitch);
                    g.Box(x,7.544f,14,.252f,.45f,span+.27f,Aluminium,Bright,pitch);
                    g.Box(x,7.928f,14,.248f,.114f,span+.18f,Black,Grip,pitch);
                    g.Rod(new(x,.97f,0),new(x,14.97f,28),.053f,Black,Grip,12);
                    if(j==0)g.Rod(new(x*.879f,.866f,0),new(x*.879f,14.866f,28),.036f,Brass,Bright,12);
                }
                for(int i=0;i<12;i++)
                {
                    float z=i*2.32f+1.24f,y=z*.5f;
                    g.Box(k*1.847f,y+3.341f,z,.493f,.165f,2.609f,Ash,Steel,pitch);
                    g.Box(k*1.847f,y+3.226f,z,.423f,.067f,2.516f,0xe2f8fc,Lamp,pitch);
                    g.Box(k*3.547f,y+2.075f,z,.153f,.265f,2.58f,Green,Enamel,pitch);
                    g.Box(0,y+3.349f,z,.046f,.073f,2.66f,Nickel,Steel,pitch);
                }
                g.Box(k*2.564f,.013f,-.35f,1.71f,.034f,.71f,Nickel,Bright);
                g.Box(k*2.564f,14.01f,28.35f,1.71f,.034f,.71f,Nickel,Bright);
                for(int i=0;i<2;i++)
                {
                    float y=i==0?2.63f:16.65f;
                    g.Box(k*2.776f,y,i==0?.275f:27.735f,.451f,.466f,.116f,Black,Enamel);
                    g.Box(k*2.776f,y+.404f,i==0?.275f:27.735f,.041f,.487f,.041f,Nickel,Steel);
                    Label(room,i==0?k>0?"↑":"×":k<0?"↓":"×",k*2.776f,y,
                        i==0?.2f:27.81f,.303f,(i==0)==(k>0)?0x82f4cc:0xff847e,i==0?0:180);
                }
            }
            for(int i=0;i<84;i++)
            {
                float z=(i+.5f)/3,y=(i+1)/6f;
                g.Box(0,y-.115f,z,3.14f,.23f,.338f,0xb4ada2,Terrazzo);
                g.Box(0,y+.007f,z-.132f,3.145f,.015f,.063f,Ash,Grip);
            }
            g.Bake("Stair lane",room);
            // Translate an entire endless bank by one pitch. The comb plates
            // overlap both ends so the reset is invisible from the landing.
            for(int side=0;side<2;side++)
            {
                for(int i=-1;i<70;i++)
                {
                    float z=(i+.5f)*.4f,y=(i+1)*.2f;
                    g.Box(0,y-.124f,z,1.63f,.248f,.405f,0x55595a,Steel);
                    g.Box(0,y-.019f,z-.179f,1.63f,.05f,.047f,Amber,Enamel);
                    for(int j=-1;j<=1;j+=2)
                        g.Box(.76f*j,y+.004f,z,.038f,.012f,.395f,Amber,Enamel);
                }
                flights[side]=g.Bake(side==0?"下り":"上り",room);
            }
        }

        public void Tick(double seconds,int limit,Vector3 viewer)
        {
            for(int side=0;side<2;side++)
            {
                float offset=Mathf.Repeat((float)(seconds%5)*.48f*(side*2-1),.4f);
                flights[side].localPosition=new((side*2-1)*2.565f,offset*.5f,offset);
            }
            for(int i=0;i<people.Length;i++)
            {
                bool visible=i<limit;
                var c=people[i];
                if(c==null)
                {
                    if(!visible)continue;
                    int profile=(i*5+i/6+3)%6;
                    c=people[i]=new Commuter(Body,Coats[(i*7+i/4)%Coats.Length],profile);
                    c.Carrying=i%4 is 0 or 2 || i%7==3;
                    if(c.Carrying)
                    {
                        var source=i%3==0?leather:black;
                        var item=bags[i]=Root("通勤鞄",c.Body);
                        item.gameObject.AddComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
                        var r=item.gameObject.AddComponent<MeshRenderer>();
                        r.sharedMaterial=source.GetComponent<MeshRenderer>().sharedMaterial;
                        r.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
                    }
                }
                var p=visible?CentralTraffic.Sample(i,seconds):default;
                // Oncoming riders should not enclose the camera. Skip people
                // far above or below the current floor, hidden by the shaft.
                var diff=p.Feet-viewer;
                visible=visible && diff.sqrMagnitude>.25f && Mathf.Abs(diff.y)<10;
                if(c.Body.gameObject.activeSelf!=visible)c.Body.gameObject.SetActive(visible);
                if(!visible)continue;
                float yaw=p.Yaw+Body.eulerAngles.y;
                c.PoseAt(Body.TransformPoint(p.Feet),yaw,false,p.Speed>0,
                    p.Speed>0?p.StrideTime:seconds,103+i*31,p.Speed);
                if(c.Carrying)
                {
                    float lean=p.Speed>0?Mathf.Sin((float)(p.StrideTime*6.3)+i)*3:0;
                    bags[i].SetPositionAndRotation(c.RightGrip,Quaternion.Euler(0,yaw+90,lean));
                }
            }
        }
    }
}
