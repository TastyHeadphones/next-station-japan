using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    // Indexed patches let the jaw, nose and scalp share smooth normals. Work in
    // millimetres until the end so even a small eyelid has a stable cross product.
    public partial class Geometry
    {
        internal int PassengerStart=>positions.Count;
        internal Vector3 PassengerLocal(int i)=>positions[i];
        internal void PassengerUV(int i,Vector2 coord){if(uv!=null)uv[i]=coord;}

        internal int PassengerPoint(Vector3 p,int colour,int finish)
        {
            int i=positions.Count;
            positions.Add(p);
            normals.Add(Vector3.zero);
            colours.Add(Paint(colour,finish));
            uv?.Add(Vector2.zero);
            return i;
        }

        internal void PassengerTriangle(int a,int b,int c)
        {
            var n=Vector3.Cross(positions[b]-positions[a],positions[c]-positions[a]);
            triangles.Add(a);triangles.Add(b);triangles.Add(c);
            normals[a]+=n;normals[b]+=n;normals[c]+=n;
        }

        internal void PassengerFinish(int first)
        {
            for(int i=first;i<positions.Count;i++)
            {
                positions[i]*=.001f;
                normals[i]=normals[i].normalized;
            }
        }
    }

    // Six player profiles with a second set of local commuter faces. No textures, objects or materials are created
    // per feature. Commuter bakes the entire head as a single articulated part.
    internal sealed class PassengerHead
    {
        readonly Geometry g;
        readonly int style,skin,hair,first;
        readonly bool local,far;
        readonly float width,eyeX;
        const float Tau=2*Mathf.PI;
        // Passenger.shader reads these finishes on the existing shared mesh.
        const int Strand=40,FaceSkin=43;

        public static int Skin(int style)=>(style%6) switch
        {
            0=>0xdba17c,1=>0xeab696,2=>0xb77c5b,3=>0xd3a080,4=>0xc48b6f,_=>0xe1ad88
        };

        public static void Build(Geometry g,int style,bool period,bool local=false,bool far=false)
        {
            var head=new PassengerHead(g,style%6,local,far);
            head.Sculpt();
            for(int s=-1;s<=1;s+=2)
            {
                head.Ear(s);
            }
            head.Hair();
            if(local?head.style is 1 or 5:head.style is 0 or 3)head.Frames(period);
            g.PassengerFinish(head.first);
        }

        PassengerHead(Geometry mesh,int profile,bool local,bool far)
        {
            g=mesh;style=profile;first=g.PassengerStart;this.local=local;this.far=far;
            skin=Skin(style);
            hair=style switch {0=>0x332622,1=>0x493024,2=>0x231f20,3=>0x76736d,4=>0x2b2020,_=>0x392920};
            width=style switch {0=>1.02f,1=>.96f,2=>1.05f,3=>.98f,4=>.985f,_=>1};
            if(local)
            {
                hair=style switch {0=>0x51443c,1=>0x352c29,2=>0x211e1c,3=>0xa09a91,4=>0x372526,_=>0x251e1b};
                width*=style switch {0=>1.042f,1=>1.055f,2=>.977f,3=>.964f,4=>.972f,_=>1.022f};
            }
            eyeX=32*width;
        }

        static int Mix(int a,int b,float t)
        {
            int n=Mathf.RoundToInt(Mathf.Clamp01(t)*256),m=256-n;
            return ((((a&0xff00ff)*m+(b&0xff00ff)*n)>>8)&0xff00ff) |
                ((((a&0x00ff00)*m+(b&0x00ff00)*n)>>8)&0x00ff00);
        }

        static float Falloff(float x)
        {
            float v=Mathf.Max(0,1-x*x);
            return v*v;
        }

        int Point(float x,float y,float z,int colour,int finish=Cabin)
            =>g.PassengerPoint(new(x,y,z),colour,finish);

        void Quad(int a,int b,int c,int d)
        {
            g.PassengerTriangle(a,b,c);g.PassengerTriangle(a,c,d);
        }

        void Join(int start,int count)
        {
            for(int i=0;i<count;i++)
            {
                int a=start+i,b=start+(i+1)%count;
                Quad(a,b,b+count,a+count);
            }
        }

        // Chin to cranium. The front has denser samples at the nose and orbits.
        // Each section gives elevation, half-width, front, temple, rear and nose.
        static readonly (float y,float w,float front,float side,float back,float bridge)[] Sections={
            (-106,12,78,67,52,0),(-101,26,88,54,30,0),(-94,39,93,38,7,0),
            (-80,55,96,17,-14,0),(-70,61,94,8,-31,0),(-62,64,92,3,-43,0),
            (-55,67,96,0,-55,0),(-52,68,97,0,-59,0),(-49,69,98,-1,-62,0),
            (-46,69,98,-1,-65,0),(-43,70,99,-2,-68,0),(-39,71,99,-2,-72,0),
            (-33,73,97,-3,-77,0),(-27,75,95,-3,-82,2),(-23,76,94,-3,-85,10),
            (-20,76,94,-3,-87,20),(-15,77,94,-3,-90,26),(-9,78,94,-3,-93,23),
            (0,79,94,-4,-97,17),(7,79,94,-4,-100,12),(10,79,94,-4,-101,11),
            (12,79,93.7f,-4,-101,10),(15,79,93.3f,-5,-102,9),(18,79,93,-5,-103,8),
            (21,79,93,-5,-104,7),(24,79,93.6f,-5,-105,6),(26,79,94,-5,-105,6),
            (31,79,96,-5,-105,5),(35,79,97,-5,-106,4),(47,79,96,-5,-105,1),
            (63,77,92,-5,-103,0),(80,73,84,-6,-97,0),(94,64,72,-7,-88,0),
            (108,49,54,-8,-71,0),(119,29,32,-8,-49,0)
        };
        static readonly float[] Fractions={0,5,10,15,20,26,32,38,44,50,58,65,72,77,80};
        // Reuse the same surface and texture coordinates at the chin, lips,
        // nose, eyes and temples. Skip small folds between those landmarks.
        static readonly int[] FarSections={0,1,2,3,5,8,12,13,15,16,18,19,23,27,28,30,31,32,33,34};
        static readonly float[] FarFractions={0,10,20,32,44,58,72,77,80};

        void Sculpt()
        {
            float jaw=style switch {0=>1.01f,1=>.88f,2=>1.07f,3=>.99f,4=>.93f,_=>.965f};
            float nose=style switch {1=>.84f,2=>.92f,3=>1.12f,4=>.91f,_=>1};
            var fractions=far?FarFractions:Fractions;
            int half=fractions.Length-1,rear=far?8:10,stride=half*2+rear;
            int rows=far?FarSections.Length:Sections.Length;
            for(int r=0;r<rows;r++)
            {
                var row=Sections[far?FarSections[r]:r];
                float y=row.y,w=row.w*width*Mathf.Lerp(1,jaw,Mathf.Clamp01((-y-24)/50));
                for(int i=-half;i<=half;i++)
                {
                    float u=fractions[Mathf.Abs(i)]/80,x=w*u;
                    float arc=Mathf.Sqrt(1-u*u)*(1+.25f*u*u);
                    float socket=Falloff((x-eyeX)/24)*Falloff((y-18)/15);
                    float cheek=Falloff((x-44)/28)*Falloff((y+5)/23);
                    float wing=Falloff((x-12)/9)*Falloff((y+18)/10);
                    float temple=Falloff((x-61)/22)*Falloff((y-30)/35);
                    float hollow=Falloff((x-49)/21)*Falloff((y+35)/32);
                    float brow=Falloff((x-28)/30)*Falloff((y-34)/11);
                    float trough=Falloff((x-31)/19)*Falloff((y-8)/8);
                    float fold=Falloff((x-22+(y+31)*.44f)/7)*Falloff((y+35)/25);
                    float chin=Falloff(x/28)*Falloff((y+80)/19);
                    float upper=Falloff((x-5)/5)*Falloff((y+32)/10);
                    float z=Mathf.Lerp(row.side,row.front,arc)+row.bridge*nose*Falloff(x/(y>0?14:16))
                        +wing*9+cheek*(style==3?3:5)+brow*2.7f+chin*(style is 2 or 5?4:1)
                        +upper*1.5f-socket*6.4f-hollow*(style is 0 or 3?4.7f:2.5f)
                        -temple*2.4f-fold*(style==3?3.8f:1.75f)-trough;
                    float lips=Falloff(x/26);
                    z+=lips*(3.4f*Falloff((y+52)/5)+2.7f*Falloff((y+46)/4));
                    z+=Falloff((x-eyeX)/17)*Falloff((y-18)/8)*3.6f;
                    int c=Mix(skin,0x713b2e,.26f*u*u+.4f*socket+.24f*temple+.21f*hollow
                        +.33f*Falloff((y+26)/7)*Falloff(x/23)+fold*(style==3?.29f:.14f)
                        +.26f*Falloff((y+61)/8)*Falloff(x/21));
                    c=Mix(c,0x68434a,trough*(style is 0 or 3 or 5?.29f:.17f));
                    c=Mix(c,0xd65b53,cheek*.27f+wing*.18f);
                    c=Mix(c,0xffc6a2,brow*.14f+upper*.16f+chin*.11f);
                    c=Mix(c,0xffd9af,.15f*Falloff(x/9)*Falloff((y+5)/27));
                    c=Mix(c,0x603328,Mathf.Clamp01((-y-73)/37)*(.42f+.26f*u));
                    if(style is 0 or 2 or 5)c=Mix(c,0x544a47,.21f*Falloff((y+69)/39));
                    FacePoint(i<0?-x:x,y,z,c);
                }
                for(int i=1;i<rear;i++)
                {
                    float a=i*Mathf.PI/rear;
                    FacePoint(w*Mathf.Cos(a),y,Mathf.Lerp(row.side,row.back,Mathf.Sin(a)),Mix(skin,0x6e4033,.21f));
                }
                if(r>0)Join(first+(r-1)*stride,stride);
            }
            int bottom=FacePoint(0,-103,64,Mix(skin,0x69352a,.3f));
            int top=FacePoint(0,125,-10,skin),last=first+(rows-1)*stride;
            for(int i=0;i<stride;i++)
            {
                int j=(i+1)%stride;
                g.PassengerTriangle(bottom,first+j,first+i);
                g.PassengerTriangle(top,last+i,last+j);
            }
        }

        // Landmark coordinates are in a 512 px tile, measured down from
        // its top left. Register the eyes, nose and lips independently to
        // the curved head. The back of the skull uses the base skin colour.
        static readonly (float l,float r,float eye,float noseX,float noseY,float lipX,float lipY)[] Map={
            (154,366,137,264,282,265,381), (160,359,154,266,300,266,387),
            (154,368,142,264,278,263,370), (159,365,148,267,303,265,399),
            (159,364,153,266,305,266,390), (163,370,151,270,302,269,399)
        };

        static readonly (float l,float r,float eye,float noseX,float noseY,float lipX,float lipY)[] Other={
            (147,380,132,266,288,264,395), (140,375,136,261,295,259,402),
            (143,379,127,264,291,265,396), (149,385,132,268,304,265,416),
            (142,381,138,262,306,264,412), (147,384,134,267,303,269,410)
        };

        int FacePoint(float x,float y,float z,int colour)
        {
            var pin=(local?Other:Map)[style];
            float nose=Mathf.InverseLerp(18,-21,y);
            float lip=Mathf.InverseLerp(-21,-49,y);
            float centre=Mathf.Lerp(Mathf.Lerp((pin.l+pin.r)*.5f,pin.noseX,nose),pin.lipX,lip);
            float span=(pin.r-pin.l)*.5f/eyeX;
            // The jaw is narrower than the brow. Ease the projected
            // width at its edge before reaching the silhouette in the tile.
            float u=centre-x*span*(1-.16f*lip*Mathf.SmoothStep(0,1,(Mathf.Abs(x)-21)/32));
            float v=y>18?pin.eye-(y-18)*3.16f:
                y>=-21?Mathf.Lerp(pin.eye,pin.noseY,nose):
                y>=-49?Mathf.Lerp(pin.noseY,pin.lipY,lip):pin.lipY+(-y-49)*(505-pin.lipY)/57;
            int i=Point(x,y,z,colour,FaceSkin);
            g.PassengerUV(i,new((512*(style%3)+Mathf.Clamp(u,18,494))/1536,
                1-(512*(style/3)+Mathf.Clamp(v,12,500))/1024));
            return i;
        }

        void Ear(int side)
        {
            // Roll the outer helix back into the skull around a recessed bowl.
            int start=g.PassengerStart;
            for(int ring=0;ring<4;ring++)
            {
                float scale=ring switch {0=>.32f,1=>.66f,2=>1,_=>.88f};
                float depth=ring switch {0=>1,1=>7,2=>4,_=>-9};
                int tint=Mix(skin,0x913f34,ring switch {0=>.55f,1=>.1f,2=>.2f,_=>.34f});
                for(int i=0;i<12;i++)
                {
                    float a=-Tau*i/12,v=Mathf.Sin(a)*scale;
                    float u=Mathf.Cos(a)*scale*(12+3*v);
                    Point(side*(79*width+depth+3*v)+u*.63f,-4+28*v,
                        2+depth*.55f-u*side-6*v,tint);
                }
                if(ring>0)Join(start+(ring-1)*12,12);
            }
            int centre=Point(side*78*width,-4,2,Mix(skin,0x804132,.65f));
            for(int j=0;j<12;j++)g.PassengerTriangle(centre,start+(j+1)%12,start+j);
        }

        void Hair()
        {
            int count=far?36:104,rows=far?6:11;
            bool bob=local?style==4:style==1,waves=local?style==1:style==4;
            float crest=style switch {0=>146,1=>144,2=>134,3=>141,4=>149,_=>151};
            float sweep=style switch {0=>.91f,1=>-.14f,2=>.06f,3=>-.68f,4=>.26f,_=>.17f};
            if(local)
            {
                crest=style switch {0=>136,1=>151,2=>145,3=>134,4=>141,_=>143};
                sweep=style switch {0=>-.49f,1=>.32f,2=>-.71f,3=>.56f,4=>-.08f,_=>-.62f};
            }
            int start=g.PassengerStart;
            for(int row=0;row<=rows;row++)
            {
                float t=Mathf.Max(0,(row-1)/(float)rows);
                for(int i=0;i<count;i++)
                {
                    float a=i*Tau/count,s=Mathf.Sin(a),c=Mathf.Cos(a);
                    float part=Falloff((s-(style==3?-.48f:.48f))/.24f);
                    float front=style switch
                    {
                        0=>65+13*s+12*part-10*Falloff((s+.19f)/.54f),
                        1=>61+2*Mathf.Sin(8*a)+7*s+6*part,
                        2=>76+7*s*s,3=>84-6*s+11*part+5*s*s,
                        4=>73+13*Mathf.Sin(5*a)-9*s,_=>88-10*Falloff(s/.34f)
                    };
                    float nape=style switch {1=>-98,2=>-36,4=>-95,5=>-63,_=>-54};
                    if(local)
                    {
                        front+=style switch {0=>17,1=>12,2=>-12,3=>6,4=>-14,_=>-23+8*s};
                        nape+=style switch {0=>13,1=>18,2=>-29,3=>12,4=>-10,_=>9};
                    }
                    nape+=11*s*s+(waves?7:3)*Mathf.Sin(8*a);
                    float side=bob?-88:waves?-77+13*Mathf.Sin(9*a):29;
                    float burn=bob?-43:waves?-35:style==2?10:-7;
                    float root=c<0?Mathf.Lerp(side,nape,Mathf.SmoothStep(0,1,-c*1.45f)):
                        c<.28f?Mathf.Lerp(side,burn,Mathf.SmoothStep(0,1,c/.28f)):
                        Mathf.Lerp(burn,front,Mathf.SmoothStep(0,1,(c-.28f)/.46f));
                    if(!far)root+=(Mathf.Sin(23*a)+.67f*Mathf.Sin(37*a+.91f))*(style==2?.72f:1.57f);
                    float y=Mathf.Lerp(root,crest,Mathf.Sin(t*Mathf.PI*.5f));
                    float radius=Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(Mathf.Max(0,y-38)/(crest-38),2)));
                    float locks=(waves?4:.74f)*Mathf.Cos(11*a+t*4)+(waves?3:.65f)*Mathf.Cos(7*a-t*6);
                    if(!far)locks+=Mathf.Cos(23*a+.65f*Mathf.Sin(4*t+a))*.85f+.5f*Mathf.Cos(39*a-3*t);
                    float thickness=style switch {1=>10,2=>2,4=>12,5=>6,_=>5};
                    if(local)thickness+=style switch {0=>-1,1=>4,2=>5,3=>-2,4=>-4,_=>1};
                    float rim=row==0?-10:row==1?-2:row==2?1.4f:3;
                    float q=a+sweep*t+.018f*Mathf.Sin(7*a+4*t);
                    if(waves)q+=.115f*Mathf.Sin(11*t+3*a);
                    if(bob)q+=.22f*Mathf.Sin(t*3.14f)*Mathf.Max(0,c);
                    float x=Mathf.Sin(q)*radius*((82+thickness+rim+locks)*width);
                    float z=Mathf.Cos(q)*radius*(109+thickness+rim+locks);
                    if(Mathf.Cos(q)>0)z*=1+.23f*Mathf.Pow(Mathf.Sin(q),2);
                    if(y<12 && !(bob||waves))z*=Mathf.Lerp(.77f,1,(y+51)/63);
                    // Lift the forelock and break up the edge of the part.
                    float forelock=Falloff((t-.28f)/.36f)*Mathf.Max(0,c);
                    if(style==0 || style==5)
                    {
                        y+=forelock*(style==5?14:9);
                        z+=forelock*(style==5?9:5);
                    }
                    if(style==2)y-=3*t;
                    float sheen=(far?.5f:.5f+.25f*Mathf.Cos(23*a+1.1f)+.25f*Mathf.Sin(39*a-3*t))*Mathf.Sin(t*Mathf.PI);
                    int tint=Mix(hair,0x120f11,row==0?.48f:.16f*(1-t));
                    tint=Mix(tint,style==3?0xe4e0d4:0xb89b84,
                        (style==3?.47f:.21f)*sheen+(style==3?.22f:.07f)*t);
                    if(style==0 || style==3)tint=Mix(tint,0x191819,part*forelock*.68f);
                    int id=Point(x-13*sweep*t,y+(row==0?5:0),z-8,tint,Strand);
                    g.PassengerUV(id,new(Mathf.Repeat(a+Mathf.PI,Tau),t));
                }
                if(row>0)Join(start+(row-1)*count,count);
            }
            // The underside of the hair is visible around the nape and ears,
            // especially through the opening between a bob and the jaw.
            int inside=Point(0,-40,-20,Mix(hair,0x130e10,.5f),Strand);
            int top=Point(-13*sweep,crest,-8,Mix(hair,0xa08876,.1f),Strand);
            for(int i=0;i<count;i++)
            {
                int j=(i+1)%count;
                g.PassengerTriangle(inside,start+j,start+i);
                g.PassengerTriangle(top,start+rows*count+i,start+rows*count+j);
                if(far)continue;
                // Taper the outer locks along the part and at the nape. Their
                // lengths and comb directions differ from the waves above.
                float a=Tau*(i+.5f)/count;
                float spread=style==2?4:bob||waves?15:9;
                Vector3 outwards=new(Mathf.Sin(a),0,Mathf.Cos(a));
                Vector3 tangent=new(outwards.z,0,-outwards.x);
                // Two overlapping locks. Bury the root in the main shell
                // and let the tips fan out over the temple and sideburns.
                for(int lockIndex=0;lockIndex<2;lockIndex++)
                {
                    float seed=i*2.73f+lockIndex*17.52f;
                    float fall=(.54f+.29f*Mathf.Sin(seed)+.17f*Mathf.Cos(seed*2.31f))*spread;
                    float strand=Mathf.Repeat(a+Mathf.PI,Tau);
                    float overhang=.48f+.25f*Mathf.Cos(seed)+lockIndex*.475f;
                    int cut=g.PassengerStart;
                    for(int n=0;n<=4;n++)
                    {
                        int row=start+(5-n)*count;
                        float t=n*.25f;
                        var ridge=Vector3.LerpUnclamped(g.PassengerLocal(row+i),g.PassengerLocal(row+j),lockIndex*.42f+.29f);
                        float drift=t*t;
                        ridge+=outwards*(Mathf.Sin(Mathf.PI*t)*overhang*1.85f-.55f+drift)
                           -Vector3.up*(drift*fall)
                           +tangent*drift*(1.82f*Mathf.Cos(seed)-fall*(sweep*.69f+(bob?.4f:0)));
                        float radius=(lockIndex==0?1.62f:.79f)*(1-.94f*drift);
                        int tint=Mix(hair,style==3?0xf6f2e6:0xb58e6e,.062f+.062f*Mathf.Sin(seed*1.7f));
                        for(int side=-1;side<=1;side+=2)
                        {
                            int k=g.PassengerPoint(ridge+side*tangent*radius,tint,Strand);
                            g.PassengerUV(k,new(strand+side*radius*.011f,(4-n)*.091f));
                        }
                        if(n>0)
                        {
                            int k=cut+2*n;
                            Quad(k,k+1,k-1,k-2);
                        }
                    }
                }
            }
        }

        void Frames(bool period)
        {
            bool round=local?style==5:style==3;
            int frame=round?(period?0x967954:0x73797d):0x2c201d;
            int finish=round?Metal:0;
            float size=round?1.55f:2.7f;
            for(int s=-1;s<=1;s+=2)
            {
                int start=g.PassengerStart;
                const int count=20;
                for(int layer=0;layer<3;layer++)
                {
                    for(int i=0;i<count;i++)
                    {
                        float a=-Tau*i/count,u=Mathf.Cos(a),v=Mathf.Sin(a);
                        if(!round)
                        {
                            u=Mathf.Sign(u)*Mathf.Pow(Mathf.Abs(u),.57f);
                            v=Mathf.Sign(v)*Mathf.Pow(Mathf.Abs(v),.57f);
                        }
                        float r=layer==0?-size:0;
                        float x=eyeX*s+u*((round?23:26)+r);
                        float y=16+v*((round?20:17)+r);
                        float z=109-Mathf.Abs(x)*.14f-(layer==2?size:0);
                        Point(x,y,z,frame,finish);
                    }
                    if(layer>0)Join(start+(layer-1)*count,count);
                }
                Arm(new(s*(eyeX+(round?22:25)),22,100),new(s*74,21,77),size,frame,finish);
                Arm(new(s*74,21,77),new(s*86,16,1),size,frame,finish);
                Arm(new(0,26,108),new(s*(eyeX-(round?21:24)),23,108),size,frame,finish);
            }
        }

        void Arm(Vector3 a,Vector3 b,float size,int colour,int finish)
        {
            var n=Vector3.Cross(b-a,Vector3.up).normalized*size*.46f;
            var h=Vector3.up*size*.64f;
            int start=g.PassengerStart;
            for(int i=0;i<2;i++)
            {
                var p=i==0?a:b;
                g.PassengerPoint(p+n+h,colour,finish);
                g.PassengerPoint(p+n-h,colour,finish);
                g.PassengerPoint(p-n-h,colour,finish);
                g.PassengerPoint(p-n+h,colour,finish);
            }
            Join(start,4);
        }
    }
}
