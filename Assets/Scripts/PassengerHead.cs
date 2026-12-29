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

    // Six original adult profiles. No textures, objects or materials are created
    // per feature. Commuter bakes the entire head as a single articulated part.
    internal sealed class PassengerHead
    {
        readonly Geometry g;
        readonly int style,skin,hair,first;
        readonly float width,eyeX;
        const float Tau=2*Mathf.PI;
        const int Half=14,Stride=Half*2+10;
        // Passenger.shader reads these finishes on the existing shared mesh.
        const int Strand=40,Lid=41,EyeSurface=42;

        public static int Skin(int style)=>(style%6) switch
        {
            0=>0xdba17c,1=>0xeab696,2=>0xb77c5b,3=>0xd3a080,4=>0xc48b6f,_=>0xe1ad88
        };

        public static void Build(Geometry g,int style,bool period)
        {
            var head=new PassengerHead(g,style%6);
            head.Sculpt();
            head.Mouth();
            for(int s=-1;s<=1;s+=2)
            {
                head.Ear(s);
                head.Eye(s);
            }
            head.Hair();
            if(head.style is 0 or 3)head.Frames(period);
            g.PassengerFinish(head.first);
        }

        PassengerHead(Geometry mesh,int profile)
        {
            g=mesh;style=profile;first=g.PassengerStart;
            skin=Skin(style);
            hair=style switch {0=>0x332622,1=>0x493024,2=>0x231f20,3=>0x76736d,4=>0x2b2020,_=>0x392920};
            width=style switch {0=>1.02f,1=>.96f,2=>1.05f,3=>.98f,4=>.985f,_=>1};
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
            (-103,15,80,68,51,0),(-99,28,89,57,25,0),(-92,41,94,39,6,0),
            (-80,55,96,17,-14,0),(-70,61,94,8,-31,0),(-62,64,92,3,-43,0),
            (-55,67,96,0,-55,0),(-46,69,98,-1,-65,0),(-39,71,99,-2,-72,0),
            (-33,73,97,-3,-77,0),(-27,75,95,-3,-82,2),(-23,76,94,-3,-85,10),
            (-20,76,94,-3,-87,20),(-15,77,94,-3,-90,26),(-9,78,94,-3,-93,23),
            (0,79,94,-4,-97,17),(9,79,94,-4,-101,11),(18,79,93,-5,-103,8),
            (26,79,94,-5,-105,6),(35,79,97,-5,-106,4),(47,79,96,-5,-105,1),
            (63,77,92,-5,-103,0),(80,73,84,-6,-97,0),(94,64,72,-7,-88,0),
            (108,49,54,-8,-71,0),(119,29,32,-8,-49,0)
        };
        static readonly float[] Fractions={0,5,10,15,20,26,32,38,44,50,58,65,72,77,80};

        void Sculpt()
        {
            float jaw=style switch {0=>1.01f,1=>.88f,2=>1.07f,3=>.99f,4=>.93f,_=>.965f};
            float nose=style switch {1=>.84f,2=>.92f,3=>1.12f,4=>.91f,_=>1};
            for(int r=0;r<Sections.Length;r++)
            {
                var row=Sections[r];
                float y=row.y,w=row.w*width*Mathf.Lerp(1,jaw,Mathf.Clamp01((-y-24)/50));
                for(int i=-Half;i<=Half;i++)
                {
                    float u=Fractions[Mathf.Abs(i)]/80,x=w*u;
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
                    int c=Mix(skin,0x713b2e,.26f*u*u+.4f*socket+.24f*temple+.21f*hollow
                        +.33f*Falloff((y+26)/7)*Falloff(x/23)+fold*(style==3?.29f:.14f)
                        +.26f*Falloff((y+61)/8)*Falloff(x/21));
                    c=Mix(c,0x68434a,trough*(style is 0 or 3 or 5?.29f:.17f));
                    c=Mix(c,0xd65b53,cheek*.27f+wing*.18f);
                    c=Mix(c,0xffc6a2,brow*.14f+upper*.16f+chin*.11f);
                    c=Mix(c,0xffd9af,.15f*Falloff(x/9)*Falloff((y+5)/27));
                    c=Mix(c,0x603328,Mathf.Clamp01((-y-73)/37)*(.42f+.26f*u));
                    if(style is 0 or 2 or 5)c=Mix(c,0x544a47,.21f*Falloff((y+69)/39));
                    Point(i<0?-x:x,y,z,c);
                }
                for(int i=1;i<10;i++)
                {
                    float a=i*Mathf.PI/10;
                    Point(w*Mathf.Cos(a),y,Mathf.Lerp(row.side,row.back,Mathf.Sin(a)),Mix(skin,0x6e4033,.21f));
                }
                if(r>0)Join(first+(r-1)*Stride,Stride);
            }
            int bottom=Point(0,-103,64,Mix(skin,0x69352a,.3f));
            int top=Point(0,125,-10,skin),last=first+(Sections.Length-1)*Stride;
            for(int i=0;i<Stride;i++)
            {
                int j=(i+1)%Stride;
                g.PassengerTriangle(bottom,first+j,first+i);
                g.PassengerTriangle(top,last+i,last+j);
            }
        }

        // Project the small features onto the same cheek and brow contours.
        float Depth(float x,float y)
        {
            int r=0;
            while(r<Sections.Length-2 && Sections[r+1].y<y)r++;
            float t=Mathf.InverseLerp(Sections[r].y,Sections[r+1].y,y);
            int a=first+r*Stride;
            for(int i=a;i<a+2*Half;i++)
            {
                var p=Vector3.Lerp(g.PassengerLocal(i),g.PassengerLocal(i+Stride),t);
                var q=Vector3.Lerp(g.PassengerLocal(i+1),g.PassengerLocal(i+Stride+1),t);
                if(x<=q.x)return Mathf.Lerp(p.z,q.z,Mathf.InverseLerp(p.x,q.x,x));
            }
            return 0;
        }

        // A column through a ribbon, from its lower edge to its upper edge.
        void Strip(int column,int count)
        {
            if(column==0)return;
            int b=g.PassengerStart-count;
            for(int i=0;i<count-1;i++,b++)Quad(b-count,b,b+1,b+1-count);
        }

        void Spot(float x,float y,float z,float w,float h,int bottom,int top,int finish=0)
        {
            int centre=Point(x,y,z+.5f,Mix(bottom,top,.5f),finish);
            float baseZ=Depth(x,y);
            for(int i=0;i<10;i++)
            {
                float a=Tau*i/10,dy=Mathf.Sin(a),u=x+w*Mathf.Cos(a),v=y+h*dy;
                float contour=Depth(u,finish==Cabin?v:y)-baseZ;
                Point(u,v,z+contour,Mix(bottom,top,.5f+.5f*dy),finish);
            }
            for(int i=0;i<10;i++)g.PassengerTriangle(centre,centre+1+i,centre+1+(i+1)%10);
        }

        void Eye(int side)
        {
            float x0=eyeX*side,y0=18+side*(style%2==0?.34f:-.23f);
            float h=style switch {1=>4.9f,2=>3.95f,3=>3.6f,4=>4.7f,_=>4.25f};
            int lash=Mix(hair,0x231717,.68f),shade=Mix(skin,0x6e3428,.43f);
            int ivory=Mix(0xc7c2b8,skin,.18f);
            // Store the displacement to a closed lid per vertex. Outer lid
            // edges stay fixed; both eyes of a profile blink together.
            int firstEye=g.PassengerStart;
            for(int i=0;i<=12;i++)
            {
                float t=i/6f-1,arch=1-t*t,x=x0+t*14.8f;
                float y=y0+t*side*(style==3?-.95f:.84f);
                float low=y-h*.76f*arch,high=y+h*arch;
                float z=Depth(x,y)+1.4f+3.2f*arch;
                Point(x,low-3.1f*arch-.2f,Depth(x,low-3)+1.2f,Mix(skin,shade,.65f),Lid);
                Point(x,low-1.6f*arch,z-.5f,Mix(skin,0xffc0a3,.27f),Lid);
                Point(x,low-.2f,z-.3f,shade,Lid);
                Point(x,high+.3f,z-.3f,lash,Lid);
                Point(x,high+.7f+arch*1.35f,z+.2f,lash,Lid);
                Point(x,high+3.6f*arch+1,Depth(x,high+4)+1.6f,skin,Lid);
                Point(x,high+4.5f*arch+1,Depth(x,high+5)+1.25f,shade,Lid);
                Strip(i,7);
            }
            int white=g.PassengerStart;
            for(int i=0;i<=12;i++)
            {
                float t=i/6f-1,arch=1-t*t,x=x0+t*14.8f;
                float y=y0+t*side*(style==3?-.95f:.84f);
                float z=Depth(x,y)+1.6f+3.2f*arch;
                int c=Mix(shade,ivory,Mathf.Sqrt(arch));
                Point(x,y-h*.76f*arch-.1f,z,c,EyeSurface);
                Point(x,y+h*arch+.1f,z,Mix(c,shade,.39f),EyeSurface);
                Strip(i,2);
            }
            float iris=Depth(x0,y0)+5.5f;
            Spot(x0,y0+.45f,iris,5.95f,h*.91f,0x38231e,0x130f10,EyeSurface);
            Spot(x0,y0+.24f,iris+.55f,5.05f,h*.77f,0x976043,0x241516,EyeSurface);
            Spot(x0,y0+.6f,iris+1.2f,3.1f,h*.64f,0x1d1311,0x0f0b0a,EyeSurface);
            Spot(x0-1.6f,y0+1.9f,Depth(x0-1.6f,y0)+7.6f,.94f,.8f,0xbfb4a8,0xfffbe6,EyeSurface);
            for(int i=firstEye;i<g.PassengerStart;i++)
            {
                var p=g.PassengerLocal(i);
                float t=(p.x-x0)/14.8f;
                float shut=y0+t*side*(style==3?-.95f:.84f)-1.75f*(1-t*t);
                float delta=shut-p.y;
                if(i<white)delta=((i-firstEye)%7) switch
                {
                    2=>delta-.2f,3=>delta+.1f,4=>delta+1.2f,_=>0
                };
                g.PassengerUV(i,new(delta*.001f,style+1));
            }
            int brow=Mix(hair,0x37241c,style==3?.33f:.56f);
            for(int i=0;i<=7;i++)
            {
                float t=i/3.5f-1,v=t*side,x=x0+21*t;
                float y=33+5*Falloff((v-.17f)/1.17f)-(style==2?0:2)*v+(style is 1 or 4?2:0)+.62f*side;
                float thick=(style is 2 or 5?6.9f:5.3f)*(.82f-.24f*v-.37f*v*v);
                int c=Mix(brow,skin,.11f+.32f*Mathf.Pow(t,6));
                Point(x,y-thick*.5f,Depth(x,y-thick*.5f)+1.2f,c,0);
                Point(x,y+thick*.5f,Depth(x,y+thick*.5f)+1.2f,Mix(c,skin,.18f),0);
                Strip(i,2);
            }
            // A soft crease under the eye, plus broken lines on older brows.
            for(int line=0;line<(style==3?3:1);line++)
            for(int i=0;i<=8;i++)
            {
                float t=i/4f-1,fade=1-t*t;
                float x=line==0?x0+14*t:side*21+(line==1?21:17)*t;
                float y=line==0?11-4*fade+2*t*side:49+line*8+1.2f*Mathf.Sin(x*.12f);
                int c=Mix(skin,0x6a3e32,fade*(line==0?(style is 0 or 3?.48f:.32f):.25f));
                Point(x,y-.84f,Depth(x,y-.84f)+1.1f,c);
                Point(x,y+.55f,Depth(x,y+.55f)+1.1f,Mix(skin,shade,.34f));
                Strip(i,2);
            }
        }

        void Mouth()
        {
            int upper=Mix(skin,0x863e38,style is 1 or 4?.65f:.39f);
            int lower=Mix(skin,0xba5750,style is 1 or 4?.58f:.36f);
            float lift=style switch {1=>3.8f,2=>.75f,3=>.1f,4=>3.2f,5=>2,_=>1.6f};
            for(int i=0;i<=14;i++)
            {
                float t=i/7f-1,x=t*(style==3?25:23)*width,shape=1-t*t;
                float y=-46+lift*t*t+.7f*Falloff((Mathf.Abs(t)-.3f)/.32f)+t*(style%2==0?.92f:-.7f);
                float top=y+shape*(4.25f+1.7f*Falloff((Mathf.Abs(t)-.25f)/.28f));
                float z=Depth(x,y)+1;
                Point(x,y-7.9f*shape-1.05f,Depth(x,y-7.9f*shape)+.7f,Mix(skin,0x6c3427,.28f));
                Point(x,y-5.6f*shape-.9f,z+2*shape,lower);
                Point(x,y-2.9f*shape-.72f,z+3*shape,Mix(lower,0xffcbad,.24f));
                Point(x,y-.55f,z+2.7f*shape,Mix(lower,0x6c3027,.6f));
                Point(x,y+.45f,z+2.85f*shape,Mix(upper,0x49221c,.6f));
                Point(x,y+(top-y)*.55f+.6f,z+3.1f*shape,upper);
                Point(x,top+.7f,Depth(x,top)+1,Mix(upper,skin,.18f));
                Strip(i,7);
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*10.7f;
                Spot(x,-21,Depth(x,-21)+1.6f,3.4f,1.55f,Mix(skin,0x5e2d22,.67f),0x53291b,Cabin);
            }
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
            const int count=104,rows=11;
            bool bob=style==1,waves=style==4;
            float crest=style switch {0=>146,1=>144,2=>134,3=>141,4=>149,_=>151};
            float sweep=style switch {0=>.91f,1=>-.14f,2=>.06f,3=>-.68f,4=>.26f,_=>.17f};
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
                        1=>55+3*Mathf.Sin(13*a)+4*s+3*Mathf.Sin(19*a),
                        2=>76+7*s*s,3=>84-6*s+11*part+5*s*s,
                        4=>67+14*Mathf.Sin(5*a)-9*s,_=>88-10*Falloff(s/.34f)
                    };
                    float nape=style switch {1=>-90,2=>-36,4=>-76,5=>-63,_=>-54};
                    nape+=11*s*s+(waves?7:3)*Mathf.Sin(8*a);
                    float side=bob?-73:waves?-61+13*Mathf.Sin(9*a):29;
                    float burn=bob?-43:waves?-35:style==2?10:-7;
                    float root=c<0?Mathf.Lerp(side,nape,Mathf.SmoothStep(0,1,-c*1.45f)):
                        c<.28f?Mathf.Lerp(side,burn,Mathf.SmoothStep(0,1,c/.28f)):
                        Mathf.Lerp(burn,front,Mathf.SmoothStep(0,1,(c-.28f)/.46f));
                    root+=(Mathf.Sin(23*a)+.67f*Mathf.Sin(37*a+.91f))*(style==2?.72f:1.57f);
                    float y=Mathf.Lerp(root,crest,Mathf.Sin(t*Mathf.PI*.5f));
                    float radius=Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(Mathf.Max(0,y-38)/(crest-38),2)));
                    float locks=(waves?4:.74f)*Mathf.Cos(11*a+t*4)+(waves?3:.65f)*Mathf.Cos(7*a-t*6);
                    locks+=Mathf.Cos(23*a+.65f*Mathf.Sin(4*t+a))*.85f+.5f*Mathf.Cos(39*a-3*t);
                    float thickness=style switch {1=>10,2=>2,4=>12,5=>6,_=>5};
                    float rim=row==0?-10:row==1?-2:row==2?1.4f:3;
                    float q=a+sweep*t+.018f*Mathf.Sin(7*a+4*t);
                    if(waves)q+=.115f*Mathf.Sin(11*t+3*a);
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
                    float sheen=(.5f+.25f*Mathf.Cos(23*a+1.1f)+.25f*Mathf.Sin(39*a-3*t))*Mathf.Sin(t*Mathf.PI);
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
                // Taper the outer locks along the part and at the nape. Their
                // lengths and comb directions differ from the waves above.
                float a=Tau*(i+.5f)/count;
                float fall=(.57f+.24f*Mathf.Sin(i*2.73f)+.19f*Mathf.Cos(i*1.23f))*
                    (style==2?4:bob||waves?12:8);
                var edge=(g.PassengerLocal(start+count+i)+g.PassengerLocal(start+count+j))*.5f;
                var tip=edge+new Vector3(-sweep*Mathf.Cos(a)-.16f*Mathf.Sin(a),-1,
                    sweep*Mathf.Sin(a)-.16f*Mathf.Cos(a))*fall;
                int k=g.PassengerPoint(tip,Mix(hair,0x171116,.27f),Strand);
                g.PassengerUV(k,new(Mathf.Repeat(a+Mathf.PI,Tau),-.06f));
                g.PassengerTriangle(k,start+count+j,start+count+i);
            }
        }

        void Frames(bool period)
        {
            bool round=style==3;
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
