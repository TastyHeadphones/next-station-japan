using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    // Measured along the centre of the pair of local tracks, positive east.
    // The alignment and grades outside the documented bridge spans are estimates.
    public static class KandaRail
    {
        public const float WaterY=-10.6f,MetroY=-6.34f,MetroZ=173,MetroOrigin=162;
        public const float North=107,South=144;
        const float Start=147,Radius=208,Angle=.49f;
        const int Green=0x397462,Edge=0x668d77,Web=0x274f4c, Rust=0x5b4339;
        public static bool Metro(TokyoTrip t)=>t.Line.Code=="M" &&
            (t.Stop.Name=="御茶ノ水" && t.Next.Name=="淡路町" || t.Next.Name=="御茶ノ水" && t.Stop.Name=="淡路町");
        public static float StationZ(TokyoTrip t)=>t.Stop.Name=="御茶ノ水"?t.FromZ:t.ToZ;
        public static bool Present(TokyoTrip t)=>Metro(t) ||
            KandaWalk.Available(t.Line,t.Stop) || KandaWalk.Available(t.Line,t.Next);
        public static float Turn(float d)=>Mathf.Clamp((d-Start)/Radius,0,Angle);
        public static Vector3 Local(float d,float offset=0)
        {
            var a=Turn(d);
            float ext=Mathf.Max(0,d-Start-Radius*Angle);
            float c=Mathf.Cos(a),s=Mathf.Sin(a);
            float h=Mathf.Clamp((d-110)*.055f,0,6.35f);
            return new((Radius+offset)*c-Radius-ext*s,h,Mathf.Min(d,Start)+(Radius+offset)*s+ext*c);
        }

        public static Vector3 Site(string code,int sign,float distance)
        {
            if(code=="M")return new(distance-MetroOrigin,MetroY,MetroZ-sign*1.96f);
            float x=KandaWalk.Rail(code,sign);
            return code=="JB"?Local(distance,x):new(x,0,-distance);
        }

        public static float Yaw(string code,float distance)=>
            code=="M"?90:code=="JC"?180:-Turn(distance)*Mathf.Rad2Deg;

        public static void Frame(TokyoTrip t,out Vector3 origin,out Quaternion rotation)
        {
            float pivot=t.Riding?t.Feet.z:0;
            float d=pivot-StationZ(t);
            rotation=Quaternion.Euler(0,-Yaw(t.Line.Code,d),0);
            origin=Vector3.forward*pivot-rotation*Site(t.Line.Code,t.Direction,d);
        }

        static void Beam(ShowaMesh g,Vector3 a,Vector3 b,float w,float h,int colour,int finish=Steel)
        {
            var d=b-a; var c=(a+b)*.5f;
            float pitch=-Mathf.Asin(d.y/d.magnitude)*Mathf.Rad2Deg;
            g.Box(c.x,c.y,c.z,w,h,d.magnitude+.009f,colour,finish,pitch,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg);
        }

        // Cast coping, a safety railing and drain outlets on the far bank.
        // Stop short of the eastern abutment. The subway crosses at z=173.
        static void Quay(ShowaMesh g,Transform parent)
        {
            const float face=-53.86f;
            const int paint=0x485650;
            for(int bay=-12;bay<=12;bay++)
            {
                float z=bay*10.8f;
                if(Mathf.Abs(z)>99)continue;
                // Ochre stone coping above a darker drip course.
                g.Box(face,7.18f,z,.27f,.17f,10.8f,0x53524b,Cement);
                g.Box(face+.08f,7.31f,z,.37f,.16f,10.8f,0xb1a080,Cement);
                g.Tube(face-.36f,8.81f,z,10.81f,.059f,paint,Steel,7);
                g.Tube(face-.36f,8.16f,z,10.81f,.033f,paint,Steel,6);
                for(int j=0;j<4;j++)
                {
                    float along=z-5.4f+j*2.7f;
                    g.Box(face-.36f,8.21f,along,.093f,1.19f,.093f,paint,Steel);
                    g.Box(face-.36f,7.78f,along,.28f,.26f,.28f,0x938c7c,Cement);
                }
                if(bay%3!=0)continue;
                // A pair of straps holds a cast iron downpipe clear of the
                // masonry. A flared rim and a dark aperture terminate it.
                float x=face+.13f;
                g.Rod(new(x,-4.4f,z),new(x,7.38f,z),.14f,0x424843,Steel,9);
                for(int i=0;i<5;i++)
                {
                    float y=6.4f-i*2.48f;
                    g.Box(face,y,z,.39f,.141f,.54f,0x62564a,Steel);
                    g.Rod(new(x,y-.09f,z),new(x,y+.09f,z),.184f,0x67503f,Steel);
                }
                g.Rod(new(x,-4.33f,z),new(x+.61f,-4.98f,z),.15f,0x3e4843,Steel);
                g.Rod(new(x+.48f,-4.84f,z),new(x+.65f,-5.02f,z),.185f,0x88684e,Steel);
                g.Rod(new(x+.64f,-5.01f,z),new(x+.66f,-5.03f,z),.138f,Black);
            }
            g.Bake("Quay • parapet and storm drains",parent);

            // Carry the cables below the top of the railway fence, out
            // of the walking envelope and clear of the rapid track.
            for(int bay=-8;bay<8;bay++)
            {
                float z=bay*12+6;
                g.Tube(-17.44f,-.76f,z,12,.069f,0x423c34,Steel,7);
                g.Tube(-17.44f,-.92f,z,12,.046f,0x292f31,Steel,7);
                for(int j=-2;j<2;j++)
                {
                    float along=z+j*3;
                    g.Box(-17.42f,-1.297f,along,.412f,.284f,.419f,0x958c79,Cement);
                    g.Box(-17.42f,-1.138f,along,.302f,.048f,.302f,0x634633,Steel);
                    g.Box(-17.42f,.281f,along,.113f,.045f,.131f,0x9b8e79,Steel);
                    g.Box(-17.362f,-.831f,along,.105f,.381f,.112f,0x8c7561,Steel);
                    if(j==0)
                    {
                        g.Box(-17.351f,-.108f,along,.069f,.401f,.65f,0xd7c79f,Enamel);
                        for(int stripe=-1;stripe<=1;stripe++)
                            g.Box(-17.308f,-.108f,along+stripe*.194f,.019f,.389f,.101f,
                                0x363731,Steel,pitch:23);
                    }
                }
            }
            g.Bake("Track 4 • line cables and guardrail",parent);
        }

        internal static void Build(Transform root,Material skin,Material foliage)
        {
            var g=new ShowaMesh(skin);
            var trees=new ShowaMesh(foliage);
            // Leave a real aperture in each river wall. The red line passes
            // through the two abutments and below the four national tracks.
            for(int i=0;i<12;i++)
            {
                float z=-414+i*72+36;
                g.Box(-36.5f,WaterY-.12f,z,37.2f,.24f,72,0x436057,Water);
                g.Box(0,-2.012f,z,36,1.16f,72,0x6c655a,Cement);
                g.Box(18.44f,2.7f,z,.94f,10,72,0x918473,Brick);
                g.Box(17.94f,7.48f,z,.32f,.37f,72,0xbfb3a1,Cement);
                g.Box(17.86f,2.54f,z,.24f,.24f,72,0x675d52,Cement);
                for(int n=-3;n<3;n++)
                {
                    float a=z+12*n;
                    g.Box(17.86f,2.57f,a,.43f,9.74f,.45f,0x9c9584,Cement);
                    g.Box(17.68f,1.68f,a+1,.102f,7.5f,.151f,0x373a36,Steel);
                    for(int m=0;m<4;m++)g.Box(17.64f,-1+2*m,a+1,.16f,.067f,.224f,Nickel,Steel);
                    if(Mathf.Abs(Mathf.Abs(a)-122)>15 && Mathf.Abs(a)>85)
                        Crown(trees,16.82f,4.9f,a,6.72f,n&3);
                    if(a<228 && Mathf.Abs(Mathf.Abs(a)-122)>14)
                    {
                        float crown=6.7f+2.2f*Mathf.Cos(a*2.4f);
                        Crown(trees,-55.6f,7.53f,a+1,crown,n&3);
                    }
                }
                g.Tube(-17.42f,.23f,z,72,.036f,0x534c42,Steel,6);
                g.Tube(-17.42f,-.44f,z,72,.046f,0x534c42,Steel,6);
                for(int n=-12;n<12;n++)
                    g.Box(-17.42f,-.53f,z+n*3,.082f,1.65f,.093f,0x4f493e,Steel);
                g.Bake("神田川 • embankment "+i,root);
                trees.Bake("Gingko and zelkova",root);
            }
            foreach(int side in new[]{-1,1})
            {
                float x=side<0?-55:-18,top=side<0?7.7f:-1.42f;
                void Wall(float a,float b,float lo,float hi)
                {
                    float z=(a+b)*.5f;
                    g.Box(x-side*.46f,(lo+hi)*.5f,z,.99f,hi-lo,b-a,0x857968,Cement);
                    for(float k=a+.15f;k<b;k+=5.4f)
                        g.Box(x-side*.997f,(lo+hi)*.5f,k,.19f,hi-lo,.19f,0x776a5d,Steel);
                    g.Box(x-side*.51f,hi-.182f,z,1.25f,.38f,b-a,0xd3c7a9,Cement);
                    if(lo>WaterY)return;
                    for(float block=a+1;block<b-.4f;block+=6.8f)
                    {
                        float e=Mathf.Min(block+3.4f,b);
                        float face=x-side*.97f;
                        g.Box(face,hi-1.45f,e,.27f,.17f,.68f,0x423f38,Cement);
                        g.Box(face,hi-1.59f,e,.39f,.082f,.82f,0x706d5f,Cement);
                        g.Box(face,-6.19f,e,.12f,.107f,.12f,0x635f55,Steel);
                    }
                }
                // Side points into the channel from the northern wall.
                Wall(-414,MetroZ-4.15f,WaterY-.2f,top);
                if(side>0)Wall(MetroZ+4.15f,450,WaterY-.2f,top);
                else
                {
                    Wall(MetroZ+4.15f,230,WaterY-.2f,top);
                    // Drop the quay below the railway before the skew crossing.
                    Wall(230,450,WaterY-.2f,1.04f);
                    g.Box(-132,4.4f,230,154,6.61f,.35f,0x776d5f,Cement);
                }
                Wall(MetroZ-4.15f,MetroZ+4.15f,MetroY+3.32f,top);
                Wall(MetroZ-4.15f,MetroZ+4.15f,WaterY-.2f,MetroY-1.43f);
                for(float z=-420;z<410;z+=6)
                {
                    if(Mathf.Abs(z-MetroZ)<7)continue;
                    g.Box(x-side*1.02f,-9.91f,z,.22f,1.67f,5.98f,0x373d30,Brick);
                    g.Box(x-side*1.07f,-8.84f,z,.14f,.5f,5.98f,0x575843,Brick);
                }
                for(int j=-1;j<=1;j+=2)
                {
                    g.Box(x,MetroY+.775f,MetroZ+j*4.17f,1.63f,5.76f,.62f,0xaba18a,Cement);
                    g.Box(x,MetroY+3.45f,MetroZ+j*2.03f,1.82f,.452f,4.74f,0xaca38e,Cement);
                }
                g.Box(x,MetroY+.92f,MetroZ,.92f,4.89f,.3f,0x858579,Steel);
            }
            g.Bake("Stone walls and portal heads",root);
            Quay(g,root);
            MetroBridge(g,root);
            for(int z=-450;z<414;z+=72)
            {
                float h=z+36;
                for(int j=-1;j<=1;j+=2)
                {
                    float x=j*KandaWalk.Outer;
                    for(int n=-1;n<=1;n+=2)
                        g.Box(x+.534f*n,-.955f,h,.09f,.155f,72,0xb4a697,Steel);
                    g.Box(x,-1.31f,h,3.24f,.35f,72,0x554f45,Cement);
                    for(int k=0;k<108;k++)
                        g.Box(x,-1.115f,z+k*(2f/3f),2.28f,.161f,.211f,0x493832,Timber);
                    float Wire(float p)=>4.1f-.72f*Mathf.Clamp01((65-Mathf.Abs(p-214))/40);
                    for(int k=0;k<6;k++)
                    {
                        float start=z+12*k;
                        var a=new Vector3(x,Wire(start),start);
                        var b=new Vector3(x,Wire(start+12),start+12);
                        Beam(g,a,b,.043f,.043f,0x383533);
                        Beam(g,a+Vector3.up*.31f,b+Vector3.up*.31f,.027f,.027f,0x383533);
                        g.Box(x,a.y+.15f,start,.021f,.31f,.018f,Black);
                    }
                }
                for(int k=0;k<2;k++)
                {
                    float p=z+18+k*36;
                    if(Mathf.Abs(Mathf.Abs(p)-76)<6 || Mathf.Abs(Mathf.Abs(p)-122)<13 || p>150 && p<270)continue;
                    g.Box(0,5.23f,p,34.22f,.19f,.16f,0x565751,Steel);
                    for(int j=-1;j<=1;j+=2)
                    {
                        g.Box(16.97f*j,2.07f,p,.237f,7.5f,.269f,0x686861,Steel);
                        g.Box(15.35f*j,4.03f,p,4,.14f,.12f,0x555854,Steel,roll:j*34);
                        for(int c=0;c<2;c++)
                        {
                            float x=j*(c==0?KandaWalk.Outer:KandaWalk.Inner);
                            g.Box(x,4.92f,p,.16f,.61f,.16f,Cream,Porcelain);
                            g.Box(x,4.41f,p,.065f,.56f,.058f,Black,Steel);
                        }
                    }
                }
                g.Bake("Rapid line • "+z,root);
            }
            LocalGirders(g,root);
        }

        static void Crown(ShowaMesh g,float x,float y,float z,float size,int kind)
        {
            Vector3 p=new(x,y,z);
            for(int k=-1;k<=1;k++)
            {
                var dir=new Vector3(Mathf.Sin(k*1.06f),0,Mathf.Cos(k*1.06f))*size*.5f;
                g.Face(p-dir,p-dir+Vector3.up*size,p+dir+Vector3.up*size,p+dir,White,kind);
            }
        }

        static void MetroBridge(ShowaMesh g,Transform root)
        {
            const float z=MetroZ,y=MetroY,x=-36.5f;
            g.Box(x,y-1.46f,z,37.5f,.27f,7.53f,0x383834,Steel);
            for(int j=-1;j<=1;j+=2)
            {
                float edge=z+j*3.791f;
                g.Box(x,y-.93f,edge,36,1.43f,.351f,0x3f625b,Steel);
                for(int n=-1;n<=1;n+=2)
                    g.Box(x,y-.93f+n*.7f,edge,36,.083f,.63f,Green,Steel);
                for(int n=-12;n<=12;n++)
                {
                    g.Box(x+n*1.5f,y-.936f,edge,.108f,1.398f,.54f,Edge,Steel);
                    g.Box(x+n*1.5f,y+.215f,edge,.053f,.91f,.059f,Green,Steel);
                }
                for(int n=0;n<3;n++)g.Box(x,y+.12f+n*.267f,edge,36,.041f,.041f,Edge,Steel);
                for(int rail=-1;rail<=1;rail+=2)
                    g.Box(x,y-.95f,z+j*1.96f+rail*.716f,37,.152f,.078f,Nickel,Steel);
                for(int n=-30;n<=30;n++)
                    g.Box(x+n*.60f,y-1.11f,z+j*1.96f,.221f,.16f,2.45f,Rust,Timber);
                g.Box(x,y-.66f,z+j*3.21f,37,.115f,.18f,0x98846b,Steel);
                // Short dark returns seen through the mouths from the upper tracks.
                for(int end=-1;end<=1;end+=2)
                {
                    float at=x+end*35;
                    g.Box(at,y+1,z+j*4,33,5.4f,.28f,0x4e4940,Cement);
                    if(j>0)g.Box(at,y+3.49f,z,33,.17f,8.01f,0x52514d,Cement);
                    if(j>0)g.Box(at,y-1.32f,z,33,.13f,8.01f,0x45413d,Cement);
                }
            }
            g.Bake("Marunouchi • through plate girders",root);
        }

        static void LocalGirders(ShowaMesh g,Transform root)
        {
            // A rising viaduct crosses the Tokyo-bound rapid track. Beyond
            // the splayed river pier the separate tied arch spans the road.
            for(int i=-6;i<7;i++)
            {
                float a=i*72;
                for(int k=0;k<24;k++)
                {
                    float d=a+k*3;
                    void Run(float offset,float height,float w,float h,int c,int f=Steel)
                        =>Beam(g,Local(d,offset)+Vector3.up*height,Local(d+3,offset)+Vector3.up*height,w,h,c,f);
                    Run(0,-1.34f,7.65f,.28f,0x565148,Cement);
                    if(d>112)
                    {
                        for(int j=-1;j<=1;j+=2)
                        {
                            Run(j*3.72f,-1.1f,.23f,.83f,Web);
                            Run(j*3.72f,-.704f,.39f,.108f,Edge);
                            Run(j*3.74f,.17f,.05f,.056f,Edge);
                            if(d<192 || d>240)
                                Run(j*2.35f,-1.84f,.39f,1.34f,Green);
                            var q=Local(d,3.74f*j);
                            g.Box(q.x,q.y-.212f,q.z,.067f,1.016f,.067f,Edge,Steel);
                        }
                    }
                    for(int j=-1;j<=1;j+=2)
                    {
                        float x=KandaWalk.Inner*j;
                        void Wire(float at,float away,float gauge,int c)
                        {
                            Vector3 Point(float s)=>Local(s,x)+Vector3.up*
                                Mathf.Lerp(at,away,Mathf.Clamp01((Mathf.Abs(s)-137)/32));
                            Beam(g,Point(d),Point(d+3),gauge,gauge,c);
                        }
                        Wire(3.44f,4.1f,.037f,0x403e33);
                        Wire(3.65f,4.65f,.022f,0x3d3833);
                        for(int r=-1;r<=1;r+=2)Run(x+r*.534f,-.953f,.084f,.149f,Nickel);
                        for(int n=0;n<4;n++)
                        {
                            var p=Local(d+n*.75f,x);
                            g.Box(p.x,p.y-1.106f,p.z,2.36f,.18f,.206f,0x533d2f,Timber,yaw:Yaw("JB",d));
                        }
                    }
                }
                g.Bake("Local line • "+i,root);
            }
            for(int d=156;d<=480;d+=24)
            {
                var p=Local(d);
                float yaw=Yaw("JB",d);
                if(d<300 || d>386)
                {
                    g.Box(p.x,p.y+5.3f,p.z,9,.19f,.16f,0x484d47,Steel,yaw:yaw);
                    for(int s=-1;s<=1;s+=2)
                    {
                        var u=Local(d,4.19f*s);
                        g.Box(u.x,u.y+2.01f,u.z,.164f,6.76f,.169f,0x565956,Steel,yaw:yaw);
                    }
                }
                if(d<=204)
                {
                    float seat=p.y-(d<192?2.51f:1.48f);
                    g.Box(p.x,seat-.31f,p.z,7.15f,.64f,2.45f,0xb5aa91,Cement,yaw:yaw);
                    g.Box(p.x,(seat-2.11f)*.5f,p.z,3.47f,seat+.93f,1.87f,0x9b8c77,Cement,yaw:yaw);
                    continue;
                }
                if(d<386)continue;
                g.Box(p.x,p.y-2.79f,p.z,7.15f,1f,2.8f,0xb5aa91,Cement,yaw:yaw);
                for(int k=-1;k<=1;k+=2)
                {
                    var foot=Local(d,1.77f*k);
                    float cap=p.y-3.27f,baseY=WaterY-1;
                    g.Box(foot.x,(cap+baseY)*.5f,foot.z,1.9f,cap-baseY,2.35f,0x9b8c77,Cement,yaw:yaw);
                }
            }
            // JSCE G4-010. The transverse steel frame opens over the water.
            // Its cap crosses the oblique track girders, so each rests on a
            // different part of the cap. Keep the approach clear of track 4.
            const float centre=-36.5f;
            var crossing=Local(274.5f);
            float z=crossing.z,top=crossing.y-3.43f;
            for(int s=-1;s<=1;s+=2)
            {
                float bank=centre+s*17.72f;
                float abutmentZ=Local(s>0?237:312).z;
                g.Box(bank,(top+WaterY)*.5f,abutmentZ,1.82f,top-WaterY,16.95f,0x948c7a,Cement);
                g.Box(bank,top+.35f,abutmentZ,2.04f,1.2f,17.4f,0xb5aa91,Cement);
                float toe=centre+s*16.98f;
                g.Box(toe,WaterY+.84f,z,2.91f,2.68f,5.6f,0x7f796e,Cement);
                g.Box(toe,WaterY+2.19f,z,3.08f,.31f,5.91f,0xb5aa91,Cement);
                for(int j=-1;j<=1;j+=2)
                {
                    float plane=z+1.51f*j;
                    Vector3 a=new(toe,WaterY+2.56f,plane),b=new(centre+s*7.31f,top,plane);
                    g.Box(toe,a.y,plane,1.86f,.52f,1.42f,Web,Steel);
                    g.Tube(toe,a.y+.23f,plane,1.5f,.26f,Edge,Steel,12);
                    Beam(g,a,b,.83f,1.31f,Green);
                    var normal=Vector3.Cross(Vector3.forward,(b-a).normalized);
                    for(int f=-1;f<=1;f+=2)
                    {
                        var lip=normal*(f*.65f);
                        Beam(g,a+lip,b+lip,1.07f,.085f,Edge);
                    }
                    for(int r=1;r<8;r++)
                    {
                        var q=Vector3.Lerp(a,b,r/8f);
                        Beam(g,q-normal*.64f,q+normal*.64f,1.03f,.086f,Web);
                        if(j>0 && r%2==0)g.Box(q.x,q.y,z,.39f,.37f,3.02f,Web,Steel);
                    }
                }
                g.Box(centre,top,z+s*1.51f,15.53f,1.42f,1.07f,Green,Steel);
                for(int f=-1;f<=1;f+=2)
                    g.Box(centre,top+f*.71f,z+s*1.51f,15.73f,.124f,1.23f,Edge,Steel);
            }
            for(int j=-3;j<=3;j++)
                g.Box(centre+j*2.32f,top,z,.21f,1.36f,4.21f,Web,Steel);
            for(int s=-1;s<=1;s+=2)
            for(int j=-1;j<=1;j+=2)
            {
                float at=274.5f+(1.51f*s-2.35f*j*Mathf.Sin(Angle))/Mathf.Cos(Angle);
                var bearing=Local(at,2.35f*j);
                g.Box(bearing.x,top+.838f,bearing.z,.84f,.21f,.86f,Web,Steel);
            }
            g.Bake("Kanda crossing • splayed pier",root);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 Rib(float d,float up)=>Local(312+d,4.23f*s)+Vector3.up*(up+12.8f*d*(72-d)/1296);
                for(int k=0;k<36;k++)
                {
                    float d=k*2;
                    var q=Rib(d,0);
                    Beam(g,q,Rib(d+2,0),.55f,.41f,Green);
                    Beam(g,Rib(d,1.38f),Rib(d+2,1.38f),.47f,.39f,Edge);
                    Beam(g,q,Rib(d+2,1.38f),.27f,.24f,Green);
                    Beam(g,Rib(d,1.38f),Rib(d+2,0),.26f,.21f,Green);
                    if(k%2==0)
                    {
                        Beam(g,q,Local(312+d,4.23f*s)+Vector3.down*.96f,.185f,.243f,Green);
                        if(s>0 && q.y>12)
                            Beam(g,q,Rib(d,0)-8.46f*(Quaternion.Euler(0,Yaw("JB",312),0)*Vector3.right),.3f,.25f,Green);
                    }
                }
            }
            g.Bake("Matsuzumi • tied arch",root);
        }
    }
}
