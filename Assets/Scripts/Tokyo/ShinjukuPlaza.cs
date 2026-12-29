using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    // The parking ramp is a view across the rail. Pedestrians stay in the
    // arcade. See Docs/ShinjukuWalk.md for the dated photographs and estimates.
    internal sealed class ShinjukuPlaza
    {
        readonly Transform hall,voidRoot,flight;
        readonly Material daylight,indoor;
        readonly Transform[] treads=new Transform[125];
        readonly Commuter[] passengers=new Commuter[28];
        const int Concrete=0xaea79a,Asphalt=0x444847;

        public ShinjukuPlaza(Transform hall,Material skin)
        {
            this.hall=hall;
            daylight=new Material(skin);
            daylight.SetFloat("_Interchange",2);
            indoor=new Material(skin);
            indoor.SetFloat("_Interchange",1);
            voidRoot=Root("西口 • 吹抜け",hall,new(-155,0,-180));
            flight=Root("新線口 • 上り",hall,new(-91.27f,0,ShinjukuWalk.Upper));
            Spiral();
            Portal();
            Escalator();
            int[] coats={0x5c5148,0x223240,0x936348,0x413e48,0x607363,0xccb18d,0x702f25};
            for(int i=0;i<passengers.Length;i++)passengers[i]=new Commuter(hall,coats[i%coats.Length],i);
        }

        public void Dispose()
        {
            Object.Destroy(daylight);
            Object.Destroy(indoor);
        }

        void Spiral()
        {
            var g=new ShowaMesh(daylight);
            const int div=120;
            Vector3 Arc(float a,float r,float y)=>new(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r);
            const float aperture=26.3f;
            for(int i=0;i<div;i++)
            {
                float a=Mathf.PI*2*i/div,b=Mathf.PI*2*(i+1)/div;
                float t=(a+b)/2,yaw=-t*Mathf.Rad2Deg;
                // Square outer soffit cut around a circular sun well. The
                // structural ring has a rounded coffer and a recessed light.
                Vector3 Edge(float angle,float y)
                {
                    Vector3 v=Arc(angle,1,0);
                    float d=Mathf.Min((v.x>0?31:43)/Mathf.Max(.0001f,Mathf.Abs(v.x)),
                        40/Mathf.Max(.0001f,Mathf.Abs(v.z)));
                    return v*d+Vector3.up*y;
                }
                g.Face(Arc(a,aperture,3.43f),Edge(a,3.43f),Edge(b,3.43f),Arc(b,aperture,3.43f),0xc6c1af,Plaster);
                g.Face(Arc(a,aperture,4.34f),Arc(b,aperture,4.34f),Edge(b,4.34f),Edge(a,4.34f),Asphalt,Cement);
                void Ring(float radius,float y,float thickness,float height,int col,int finish)
                {
                    var v=Arc(t,radius,0);
                    g.Box(v.x,y,v.z,thickness,height,radius*.0524f+.02f,col,finish,0,yaw);
                }
                Ring(aperture,3.84f,.38f,1.16f,Concrete,Cement);
                Ring(aperture,3.31f,.82f,.12f,0x8d897b,Cement);
                Ring(aperture+.24f,3.24f,.17f,.043f,0xfff4cf,Backlit);
                Ring(aperture-.13f,4.7f,.16f,.6f,0xede1cd,Cement);
                Ring(aperture-.18f,5.19f,.09f,.077f,Nickel,Bright);
                if((i&1)==0)Ring(aperture-.18f,5.07f,.08f,.3f,Nickel,Bright);
                // The descending, banked concrete road opens towards the back
                // of the well. Build continuous top and underside strips.
                float aa=a+Mathf.PI,bb=b+Mathf.PI;
                float h0=4.36f*(1-i/(float)div),h1=4.36f*(1-(i+1)/(float)div);
                Vector3 V(float theta,float h,float r)=>Arc(theta,r,h+(r-18)*.017f);
                g.Face(V(aa,h0,14.5f),V(bb,h1,14.5f),V(bb,h1,21.5f),V(aa,h0,21.5f),Asphalt,Cement);
                g.Face(V(aa,h0-.34f,14.5f),V(aa,h0-.34f,21.5f),V(bb,h1-.34f,21.5f),V(bb,h1-.34f,14.5f),Concrete,Cement);
                for(int edge=0;edge<2;edge++)
                {
                    float radius=edge==0?14.5f:21.5f;
                    Vector3 l=V(aa,h0,radius),r=V(bb,h1,radius);
                    var mid=(l+r)*.5f;
                    float angle=Mathf.Atan2(l.y-r.y,Vector3.Distance(l,r))*Mathf.Rad2Deg;
                    g.Box(mid.x,mid.y+.21f,mid.z,.279f,1.09f,radius*.0524f+.04f,0xd4cabc,Cement,angle,yaw);
                    g.Box(mid.x,mid.y+.768f,mid.z,.322f,.076f,radius*.0524f+.04f,0x625d52,Steel,angle,yaw);
                    g.Rod(l+Vector3.up*1.04f,r+Vector3.up*1.04f,.048f,Nickel,Bright);
                    if(i%2==0)g.Rod(l+Vector3.up*.76f,l+Vector3.up*1.04f,.036f,Nickel,Bright);
                    if(i%4==0)
                        g.Box(mid.x,mid.y+.573f,mid.z,.3f,.134f,.29f,0xffd376,Backlit,yaw:yaw);
                }
                if(i%12==2 && h0>1.35f)
                {
                    var v=Arc(aa,18.5f,0);
                    g.Rod(v,v+Vector3.up*(h0-.33f),.59f,Concrete,Cement,20,.78f);
                    g.Box(v.x,h0-.5f,v.z,6.84f,.57f,.84f,Concrete,Cement,yaw:-aa*Mathf.Rad2Deg);
                }
                if(i%15==0)
                {
                    var v=Arc(t,27.8f,0);
                    g.Rod(v,v+Vector3.up*2.96f,.38f,0x888477,Tile,24);
                    g.Rod(v+Vector3.up*2.95f,v+Vector3.up*3.46f,.38f,Concrete,Cement,24,.97f);
                    g.Rod(v,v+Vector3.up*.32f,.405f,0x4d4840,Steel,24);
                }
                if(i%5==0)
                {
                    var v=Arc(t,27.3f,0);
                    g.Box(v.x,3.374f,v.z,.24f,.074f,1.8f,0xfff4d8,Lamp,yaw:yaw);
                }
            }
            g.Bake("螺旋車路 • concrete ribbons",voidRoot);
        }

        void Portal()
        {
            var g=new ShowaMesh(daylight);
            g.Box(-6,-.155f,0,74,.30f,80,Asphalt,Cement);
            g.Box(28.91f,-.056f,0,4.17f,.11f,80,0x999686,Terrazzo);
            g.Box(26.74f,.005f,0,.23f,.14f,80,0xd6cbb6,Cement);
            for(int i=-9;i<=9;i++)g.Box(21.95f,.008f,i*4.2f,.11f,.014f,2.36f,0xd9d1b4,Grip);
            for(int i=-3;i<=3;i++)
            {
                g.Box(24.56f,.006f,20+i*.65f,4.71f,.008f,.41f,0xcec6b2,Grip);
                g.Box(24.56f,.006f,-20+i*.65f,4.71f,.008f,.41f,0xcec6b2,Grip);
            }
            g.Box(-42.9f,2,0,.3f,4,80,0x373731,Cement);
            for(int i=0;i<2;i++)
            {
                g.Box(-6,2,i==0?-40:40,74,4,.3f,0x484839,Cement);
            }
            for(int i=-6;i<=6;i++)
            {
                float x=-49-(i*i%3)*4,z=i*12,height=12+((i+6)*13%17);
                g.Box(x,height*.5f+4,z,13,height,11.96f,0xa59880,Cement);
                for(int floor=0;floor<height/3.2f;floor++)
                {
                    g.Box(x+6.54f,5.84f+floor*3.2f,z,.11f,1.71f,11.7f,0x435763,Window);
                    for(int j=-3;j<=3;j++)g.Box(x+6.61f,5.84f+floor*3.2f,z+j*1.51f,.15f,1.75f,.12f,Aluminium,Steel);
                }
                if(i%2==0)g.Box(x,height+5.15f,z,6.62f,2.32f,8.48f,0x655f50,Steel);
            }
            for(int k=-1;k<=1;k+=2)
            for(int i=0;i<6;i++)
            {
                float x=-33+i*11.3f,z=k*40;
                g.Box(x,12.6f,z,11.25f,17.2f,7.2f,0x897864,Cement);
                for(int j=0;j<4;j++)g.Box(x,7.5f+j*3.4f,z-k*3.68f,10.7f,2.3f,.16f,0x61737b,Window);
            }
            for(int i=-3;i<=3;i++)
            {
                float z=9.08f*i;
                g.Box(-42.62f,2.1f,z,.18f,1.2f,7.4f,0xddd0ac,Backlit);
                g.Box(-42.32f,3.11f,z,.09f,.09f,6.98f,0xffecc4,Lamp);
            }
            // The low loading canopy frames the taxi queue. The ramp remains
            // visible above the cars and beyond both ends of the shelter.
            for(int end=-1;end<=1;end+=2)
            {
                for(int i=0;i<10;i++)
                {
                    float x=-36+6*i;
                    g.Box(x,1.95f,end*39.7f,5.87f,3.85f,.28f,0x69655d,Tile);
                    g.Box(x,1.58f,end*39.43f,5.36f,2.65f,.12f,0x232827,Window);
                    g.Box(x,3.06f,end*39.14f,5.02f,.18f,.22f,0xfff0d3,Backlit);
                }
            }
            for(int i=0;i<3;i++)Taxi(g,24.61f,-11+i*6.32f,i==0?0x1e5744:i==1?0xb64b26:0xe89024);
            g.Box(27.64f,1.92f,5.4f,.118f,3.84f,.118f,0x6a6050,Steel);
            g.Box(27.64f,2.44f,5.4f,.119f,.84f,3.23f,0x174439,Enamel);
            g.Box(27.71f,2.103f,5.4f,.036f,.093f,3.23f,0xf3be39,Enamel);
            Label(voidRoot,"タクシー  TAXI",27.728f,2.488f,5.4f,.291f,Cream,-90,5);
            for(int j=0;j<3;j++)
            {
                float z=-11+j*6.32f;
                Label(voidRoot,"空車",25.434f,1.017f,z+.858f,.098f,0xff785d,-90);
                Label(voidRoot,"東都ハイヤー",25.49f,.664f,z-.549f,.087f,0xfff7ce,-90);
            }
            g.Bake("西口 • taxi rank",voidRoot);
        }

        static void Taxi(ShowaMesh g,float x,float z,int paint)
        {
            // The changing cross section keeps the windscreen, roof pillars
            // and rear window in a single profile with a sloped belt line.
            void Shell(float y0,float y1,float w0,float w1,float nose0,float nose1,
                float tail0,float tail1,int col,int finish)
            {
                Vector3 At(int side,bool top,bool front)=>new Vector3(
                    x+side*(top?w1:w0),top?y1:y0,z+(front?(top?nose1:nose0):-(top?tail1:tail0)));
                for(int k=-1;k<=1;k+=2)
                {
                    bool front=k>0;
                    g.Face(At(k,false,front),At(k,false,!front),At(k,true,!front),At(k,true,front),col,finish);
                    g.Face(At(-k,false,front),At(k,false,front),At(k,true,front),At(-k,true,front),col,finish);
                }
                g.Face(At(-1,true,false),At(-1,true,true),At(1,true,true),At(1,true,false),col,finish);
            }
            Shell(.23f,.58f,.769f,.862f,2.13f,2.239f,2.13f,2.21f,paint,Enamel);
            Shell(.58f,.754f,.862f,.863f,2.239f,2.233f,2.21f,2.18f,paint,Enamel);
            Shell(.754f,.822f,.867f,.849f,2.233f,2.211f,2.18f,2.156f,0xf8c962,Enamel);
            Shell(.822f,.904f,.849f,.806f,2.211f,2.19f,2.156f,2.11f,paint,Enamel);
            Shell(.908f,.94f,.811f,.798f,1.369f,1.34f,1.528f,1.51f,Nickel,Bright);
            Shell(.94f,1.355f,.798f,.698f,1.34f,.808f,1.51f,1.112f,0x273a3d,Window);
            Shell(1.355f,1.423f,.713f,.684f,.833f,.765f,1.132f,1.077f,0xf2e6ce,Enamel);
            g.Box(x,1.444f,z-.104f,.671f,.054f,.354f,0x38372c,Steel);
            g.Box(x,1.548f,z-.103f,.536f,.155f,.247f,0xffe7be,Backlit);
            g.Box(x,1.637f,z-.103f,.476f,.034f,.202f,0xf2a441,Enamel);
            for(int s=-1;s<=1;s+=2)
            {
                void Pillar(float bottom,float top,float radius,int col)=>
                    g.Rod(new(x+s*.807f,.922f,z+bottom),new(x+s*.702f,1.373f,z+top),radius,col,Bright,8);
                Pillar(1.35f,.812f,.034f,Aluminium);
                Pillar(.118f,.066f,.041f,0x464036);
                Pillar(-1.52f,-1.117f,.063f,paint);
                Pillar(-1.23f,-.973f,.054f,paint);
                g.Box(x+s*.708f,1.355f,z-.141f,.024f,.033f,1.963f,Nickel,Bright);
                g.Rod(new(x+s*.729f,.889f,z+1.518f),new(x+s*.89f,1.013f,z+1.465f),.017f,Nickel,Bright);
                g.Box(x+s*.909f,1.033f,z+1.461f,.162f,.109f,.063f,Nickel,Bright);
                g.Box(x+s*.909f,1.033f,z+1.425f,.147f,.091f,.014f,0x627278,Window);
                g.Box(x+s*.827f,.406f,z,.035f,.038f,3.995f,Nickel,Bright);
                g.Box(x,.365f,z+2.216f*s,1.706f,.131f,.116f,Aluminium,Bright);
                g.Box(x,.531f,z+s*2.249f,.431f,.178f,.029f,0x223f2c,Enamel);
                g.Box(x,.725f,z+s*2.241f,.881f,.178f,.043f,0x25272a,Steel);
                for(int i=-2;i<=2;i++)g.Box(x,.724f+i*.031f,z+2.268f*s,.875f,.011f,.017f,Nickel,Bright);
                for(int k=-1;k<=1;k+=2)
                {
                    var wheel=new Vector3(x+s*.797f,.319f,z+1.357f*k);
                    g.Rod(wheel,wheel+Vector3.right*(s*.072f),.34f,0x161410,Grip,28);
                    g.Rod(wheel,wheel+Vector3.right*(s*.11f),.301f,0x252321,Grip,28);
                    g.Rod(wheel,wheel+Vector3.right*(s*.12f),.185f,Nickel,Bright,24);
                    g.Rod(wheel,wheel+Vector3.right*(s*.131f),.119f,0x4b4e45,Steel);
                    g.Rod(wheel,wheel+Vector3.right*(s*.137f),.066f,Aluminium,Bright);
                    g.Box(x+s*.87f,.715f,z+k*.455f,.037f,.029f,.164f,Nickel,Bright);
                    g.Box(x+s*.864f,.617f,z+.106f+k*.899f,.013f,.285f,.014f,0x393932);
                    g.Box(x+s*.862f,.617f,z+.106f,.013f,.285f,.014f,0x393932);
                    g.Box(x+s*.62f,.703f,z+2.24f*k,.347f,.161f,.053f,Nickel,Bright);
                    g.Box(x+s*.62f,.707f,z+2.274f*k,.309f,.139f,.021f,k>0?0xfff3bc:0x9c201a,Backlit);
                    g.Box(x+s*.798f,.619f,z+2.223f*k,.077f,.084f,.031f,0xea8721,Enamel);
                }
            }
        }

        void Escalator()
        {
            var g=new ShowaMesh(indoor);
            const float pitch=-24.228f;
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*1.205f;
                g.Box(x,-8.63f,-20,.222f,1.143f,43.86f,0x808783,Steel,pitch);
                g.Box(x,-8.066f,-20,.25f,.118f,43.95f,0x3e3734,Grip,pitch);
                g.Box(x-s*.118f,-8.216f,-20,.032f,.055f,43.81f,0xffdaa2,Backlit,pitch);
                g.Box(x-s*.117f,-8.898f,-20,.069f,.093f,43.81f,Nickel,Bright,pitch);
                for(int j=0;j<27;j++)
                    g.Box(x-s*.115f,-17.61f+18*j/26f,-40+40*j/26f,.037f,.839f,.043f,0x494d43,Steel,pitch);
                for(int i=0;i<2;i++)
                {
                    float y=i==0?0:-18,z=i==0?0:-40,sign=i==0?1:-1;
                    g.Box(x,y+.42f,z+sign*.355f,.263f,.848f,.71f,Nickel,Bright);
                    g.Box(x,y+.881f,z+sign*.356f,.274f,.097f,.748f,0x33322d,Grip);
                    g.Box(x,y+.61f,z+sign*.72f,.133f,.133f,.024f,i==0?0xe14a26:0x62c283,Backlit);
                }
            }
            g.Box(0,-9.324f,-20,2.29f,.321f,43.86f,Black,Grip,pitch);
            g.Box(0,.013f,.36f,2.19f,.032f,.711f,Nickel,Steel);
            g.Box(0,-17.987f,-40.36f,2.19f,.032f,.711f,Nickel,Steel);
            for(int j=-16;j<=16;j++)
            {
                g.Box(j*.064f,.035f,.219f,.019f,.016f,.397f,Black,Steel);
                g.Box(j*.064f,-17.965f,-40.219f,.019f,.016f,.397f,Black,Steel);
            }
            g.Box(0,-15.58f,-39.8f,2.19f,.52f,.12f,0x294b42,Enamel);
            g.Bake("新線口 • balustrades",flight);
            g.Box(0,-.087f,0,2.184f,.173f,.322f,0x605f57,Steel);
            g.Box(0,-.063f,-.162f,2.175f,.122f,.013f,0x30332d,Grip);
            g.Box(0,.003f,-.126f,2.176f,.007f,.037f,0xf0c466,Enamel);
            for(int j=-17;j<=17;j++)g.Box(j*.061f,.002f,.016f,.019f,.007f,.251f,Nickel,Bright);
            treads[0]=g.Bake("上り • step",flight);
            for(int i=1;i<treads.Length;i++)
            {
                var step=Root("上り",flight);
                step.gameObject.AddComponent<MeshFilter>().sharedMesh=treads[0].GetComponent<MeshFilter>().sharedMesh;
                var r=step.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterial=indoor;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
                treads[i]=step;
            }
            Label(flight,"↑   西口    West",0,-15.56f,-39.9f,.23f,White,0);
        }

        public void Tick(Vector3 site,float hour,int crowdLimit)
        {
            voidRoot.gameObject.SetActive(site.z is >-305 and <-55);
            flight.gameObject.SetActive(site.z< -344);
            if(flight.gameObject.activeSelf)
            {
                for(int i=0;i<treads.Length;i++)
                {
                    float d=Mathf.Repeat(.32f*i-Time.time*.49f,40);
                    treads[i].localPosition=new(0,-.45f*d,-d);
                }
            }
            for(int i=0;i<passengers.Length;i++)
            {
                float lane=i%4,phase=Mathf.Repeat(hour*360*(1.05f+i%3*.139f)+i*53,726);
                float z=-7-Mathf.PingPong(phase,363);
                var p=new Vector3(-119+(lane-1.5f)*1.24f,0,z);
                bool near=i%3<crowdLimit/12 && (site-p).sqrMagnitude<92*92;
                var person=passengers[i];
                person.Body.gameObject.SetActive(near);
                if(near)person.Pose(hall.TransformPoint(p),hall.eulerAngles.y+(phase<363?180:0),false,true);
            }
        }
    }
}
