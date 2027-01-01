using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    // Indexed patches let the jaw, nose and scalp share smooth normals. Work in
    // millimetres until the end so even a small eyelid has a stable cross product.
    public partial class Geometry
    {
        // Only the twelve shared close heads use this stream. Skin vertices
        // hold root proximity and pigment, hair vertices the comb direction.
        internal Vector3[] groom;

        // Bake an opposite grip once in wrist space. Reflect only the
        // hand and its cuff, keeping the lettering, face and suit intact.
        internal void MirrorPalm()
        {
            for(int i=0;i<positions.Count;i++)
            {
                var p=positions[i];p.x=-p.x;positions[i]=p;
                var n=normals[i];n.x=-n.x;normals[i]=n;
            }
            for(int i=0;i<triangles.Count;i+=3)
                (triangles[i],triangles[i+1])=(triangles[i+1],triangles[i]);
        }

        internal int PassengerStart=>positions.Count;
        internal Vector3 PassengerLocal(int i)=>positions[i];
        internal void PassengerUV(int i,Vector2 coord){if(uv!=null)uv[i]=coord;}
        internal void PassengerShade(int i,float occlusion)
        {
            var c=colours[i];
            c.r=(byte)(c.r*(1-.26f*occlusion));
            c.g=(byte)(c.g*(1-.32f*occlusion));
            c.b=(byte)(c.b*(1-.36f*occlusion));
            colours[i]=c;
        }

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

        // Duplicate only the comb coordinate at the back of the head.
        // The two sides still share a lighting normal at the seam.
        internal int WrapComb(int index,float height)
        {
            int next=positions.Count;
            positions.Add(positions[index]);
            colours.Add(colours[index]);
            normals.Add(Vector3.zero);
            uv?.Add(new Vector2(2*Mathf.PI,height));
            return next;
        }

        internal void SmoothComb(int a,int b)
        {
            normals[a]=normals[b]=normals[a]+normals[b];
        }

        // Fair the combed mass before attaching smaller locks to it. Hold
        // the lower edge, parting and wrapped seam in the same coordinates
        // so the two banks and their loose ends still meet the skin.
        internal void RoundCrown(int first,int count,int rows)
        {
            // Relax each row against the previous pass, not against a row
            // that has already moved. Weight by arc length to keep the
            // highlights from changing slope in steps at the temples.
            var ring=new Vector3[(rows-2)*count];
            for(int pass=0;pass<4;pass++)
            {
                for(int row=2;row<rows;row++)
                for(int i=0;i<count;i++)
                {
                    int offset=first+row*count;
                    var p=positions[offset+i];
                    var a=positions[offset+i-count]-p;
                    var b=positions[offset+i+count]-p;
                    var across=positions[offset+(i+count-1)%count]+positions[offset+(i+1)%count]-2*p;
                    float fraction=a.magnitude/Mathf.Max(.001f,a.magnitude+b.magnitude);
                    var bend=Vector3.Lerp(a,b,fraction);
                    var normal=new Vector3(1.25f*p.x,Mathf.Max(-12,p.y-34),p.z+8).normalized;
                    // Keep most of the volume. Smooth the kinks in the
                    // sideways sweep more strongly than the radial curl.
                    bend-=normal*Vector3.Dot(bend,normal)*.56f;
                    ring[(row-2)*count+i]=p+.53f*bend+.17f*across;
                }
                for(int j=0;j<ring.Length;j++)positions[first+count*2+j]=ring[j];
            }
        }

        // Blend only the lighting normal, keeping the section edges and
        // individual flyaway silhouettes. A whole lock catches one broad
        // highlight as its fibres turn around the head.
        internal void CombNormals(int first)
        {
            for(int i=first;i<positions.Count;i++)
            {
                var p=positions[i];
                var surface=new Vector3(p.x*1.38f,Mathf.Max(-15,p.y-34),p.z+8).normalized;
                var n=normals[i].normalized;
                // A ribbon that curls back into a part can expose its back
                // face. A reversed normal made successive edges alternate
                // between black and bright as they crossed the forehead.
                if(Vector3.Dot(n,surface)<0)n=-n;
                normals[i]=Vector3.Lerp(n,surface,.73f);
            }
        }

        internal void PassengerFinish(int first)
        {
            for(int i=first;i<positions.Count;i++)
            {
                positions[i]*=.001f;
                normals[i]=normals[i].normalized;
            }
        }

        // The tucked return of the ear intersects the side of the face.
        // Match the temple's lighting along that attachment only. The
        // exposed rim at the back keeps its own normal and casts a shadow.
        internal void AttachPinna(int first,int side,int count)
        {
            for(int i=0;i<count;i++)
            {
                int rim=first+4*count+i;
                Vector3 p=positions[rim];
                float forward=Mathf.SmoothStep(0,1,(p.z+12)/27);
                float lobe=Mathf.SmoothStep(0,1,(-p.y-14)/13);
                float weight=Mathf.Max(forward,.75f*lobe);
                var skin=new Vector3(side,.005f*(p.y+8),.007f*(p.z+4)).normalized;
                normals[rim]=Vector3.Lerp(normals[rim].normalized,skin,.49f*weight);
                // The front turn sits almost flush with the cheek. Carry
                // the local skin normal along it as well as the tucked edge.
                int roll=rim+count;
                normals[roll]=Vector3.Lerp(normals[roll].normalized,skin,.83f*weight);
                int back=rim+2*count;
                normals[back]=Vector3.Lerp(normals[back].normalized,skin,.21f+.71f*weight);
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

        public static int[] Build(Geometry g,int style,bool period,bool local=false,bool far=false)
        {
            var head=new PassengerHead(g,style%6,local,far);
            head.Sculpt();
            for(int s=-1;s<=1;s+=2)
            {
                head.Ear(s);
            }
            head.Hair();
            var lens=Lenses(head.style,local);
            var panes=lens.x>0?head.Frames(period,lens):null;
            if(!far)head.Comb();
            g.PassengerFinish(head.first);
            return panes;
        }

        PassengerHead(Geometry mesh,int profile,bool local,bool far)
        {
            g=mesh;style=profile;first=g.PassengerStart;this.local=local;this.far=far;
            skin=Skin(style);
            hair=style switch {0=>0x332622,1=>0x493024,2=>0x231f20,3=>0x76736d,4=>0x2b2020,_=>0x392920};
            if(local)hair=style switch {0=>0x51443c,1=>0x352c29,2=>0x211e1c,3=>0xa09a91,4=>0x372526,_=>0x251e1b};
            width=Width(style,local);
            eyeX=32*width;
        }

        static float Width(int style,bool local)
        {
            float scale=style switch {0=>1.02f,1=>.96f,2=>1.05f,3=>.98f,4=>.985f,_=>1};
            return !local?scale:scale*(style switch {0=>1.042f,1=>1.055f,2=>.977f,3=>.964f,4=>.972f,_=>1.022f});
        }

        // Lids, portrait landmark and animated cornea share one centre.
        // The outward slope follows the sculpted lift in Sculpt, in metres.
        public static Vector4 Orbit(int style,bool local)
        {
            var f=Features[style+(local?6:0)];
            return new(.032f*Width(style,local),f.slant/6,.004f+.00038f*f.lid,
                style is 1 or 4?.0057f:.00535f);
        }

        // Lens centre, half-width, half-height and outline exponent.
        // Keep the analytic lens in the same frame as the modelled rim.
        public static Vector4 Lenses(int style,bool local)
        {
            if(local?style is not (1 or 5):style is not (0 or 3))return Vector4.zero;
            float centre=.032f*Width(style,local);
            return (local?style==5:style==3)?new(centre,.023f,.020f,2):new(centre,.026f,.017f,2/.57f);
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
            (-106,13,72,61,43,0),(-101,27,82,49,24,0),(-94,39,89,36,4,0),
            (-80,55,91,17,-14,0),(-70,61,89,8,-31,0),(-62,64,91,3,-43,0),
            (-55,67,95,0,-55,0),(-52,68,97,0,-59,0),(-49,69,96,-1,-62,0),
            (-46,69,98,-1,-65,0),(-43,70,99,-2,-68,0),(-39,71,98,-2,-72,0),
            (-33,73,96,-3,-77,0),(-27,75,95,-3,-82,.34f),(-23,76,94,-3,-85,7.2f),
            (-20,76,94,-3,-87,13.4f),(-17.5f,76.5f,94,-3,-88.5f,16.27f),
            (-15,77,94,-3,-90,17.25f),(-9,78,94,-3,-93,16.2f),
            (0,79,94,-4,-97,13.5f),(7,79,94,-4,-100,12),(10,79,94,-4,-101,11),
            (12,79,93.7f,-4,-101,10),(15,79,93.3f,-5,-102,9),(18,79,93,-5,-103,8),
            (21,79,93,-5,-104,7),(24,79,93.6f,-5,-105,6),(26,79,94,-5,-105,6),
            (31,79,96,-5,-105,5),(35,79,97,-5,-106,4),(47,79,96,-5,-105,1),
            (63,77,92,-5,-103,0),(80,73,84,-6,-97,0),(94,64,72,-7,-88,0),
            (108,49,54,-8,-71,0),(119,29,32,-8,-49,0)
        };
        static readonly float[] Fractions={0,5,10,15,20,26,32,38,44,50,58,65,72,77,80};
        // Reuse the same surface and texture coordinates at the chin, lips,
        // nose, eyes and temples. Skip small folds between those landmarks.
        static readonly int[] FarSections={0,1,2,3,5,8,12,13,15,17,19,20,24,28,29,31,32,33,34,35};
        static readonly float[] FarFractions={0,10,20,32,44,58,72,77,80};

        // Hand-shaped profiles in the order of the two portrait sheets.
        // Scale of the jaw, projection of the nose, cheekbones, eyelid
        // fold, angle between the corners of the eye and load on one brow.
        static readonly (float jaw,float nose,float cheek,float lid,float slant,float arch)[] Features={
            (1.01f,1,4.2f,1.1f,.9f,-1.4f),(.88f,.84f,5.6f,1.35f,1.2f,.7f),
            (1.07f,.92f,6.1f,.78f,-.6f,1.2f),(.99f,1.12f,3.3f,1.48f,-1.25f,.94f),
            (.93f,.91f,5.4f,1.24f,.6f,-.95f),(.965f,1,5.1f,.85f,.82f,1.4f),
            (.956f,1.05f,5.8f,.73f,1.12f,1.05f),(.92f,.96f,4.7f,1.3f,-.45f,-1.2f),
            (1.025f,.88f,6.2f,.91f,.49f,-.65f),(1.042f,1.04f,4.3f,1.06f,-.92f,-1.35f),
            (.894f,.87f,5.9f,1.4f,.8f,.83f),(.986f,1.11f,4.1f,1.19f,-.65f,-.92f)
        };

        void Sculpt()
        {
            var f=Features[style+(local?6:0)];
            var fractions=far?FarFractions:Fractions;
            int half=fractions.Length-1,rear=8,stride=half*2+rear;
            int rows=far?FarSections.Length:Sections.Length;
            for(int r=0;r<rows;r++)
            {
                var row=Sections[far?FarSections[r]:r];
                float y=row.y,w=row.w*width*Mathf.Lerp(1,f.jaw,Mathf.Clamp01((-y-24)/50));
                // Give the angle of the mandible a short, upright edge
                // below the ear. Round the turn under the masseter
                // before the jaw narrows to the chin. Both meshes use
                // the same envelope and keep the lip landmarks fixed.
                float angle=Falloff((y+57)/29),taper=Falloff((y+80)/19);
                float jaw=angle*(style is 0 or 2 or 5?2.9f:1.8f)-taper*2.1f;
                float setback=angle*6.8f-taper*2;
                for(int i=-half;i<=half;i++)
                {
                    float u=fractions[Mathf.Abs(i)]/80;
                    float cornerWeight=u*u*u*u;
                    float x=w*u+cornerWeight*jaw;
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
                    // A broad lower dome blends into the two wings. The bridge
                    // stays narrow up by the inner corners of the eyes.
                    float bulb=Falloff((y+15)/14);
                    float domeWidth=style switch {1 or 4=>6.8f,2 or 3=>9.4f,_=>8};
                    float z=Mathf.Lerp(row.side,row.front,arc)+row.bridge*f.nose*Falloff(x/(14+domeWidth*bulb))
                        -cornerWeight*setback
                        +wing*9+cheek*f.cheek+brow*2.7f+chin*(style is 2 or 5?4:1)
                        +upper*1.5f-socket*6.4f-hollow*(style is 0 or 3?4.7f:2.5f)
                        -temple*2.4f-fold*(style==3?3.8f:1.75f)-trough;
                    // Flatten the crown of each half of the tip. The short
                    // section below it turns the highlight under the nose
                    // before the steeper drop to the base of the septum.
                    z+=bulb*(1.42f*Falloff((x-5)/6)-.12f*Falloff(x/6))*f.nose;
                    z-=1.15f*Falloff(x/14)*Falloff((y+1)/16);
                    z+=1.56f*Falloff((x-14)/7)*Falloff((y+17)/8);
                    z+=1.25f*Falloff((x-18)/10)*Falloff((y+16)/13);
                    z+=1.36f*Falloff((x-6)/6)*Falloff((y+20)/6);
                    // Soften the angle below the lip without setting the
                    // entire jaw back. Vary the chin with each portrait.
                    z-=Falloff((y+69)/18)*Falloff(x/32)*(style is 1 or 4?3.1f:1.2f);
                    z+=Falloff((y+49)/15)*Falloff(x/25)*(.96f+f.arch*.54f);
                    // Carry the orbital recess around to the outer corner.
                    // In profile the cornea projects past this narrow fold.
                    z-=2.6f*Falloff((x-49)/14)*Falloff((y-18)/9);
                    // Undercut the wings of the nose, recess each nostril
                    // and keep the septum proud above the philtrum.
                    float nostril=Falloff((x-9)/6)*Falloff((y+23)/5);
                    z-=nostril*3.45f+Falloff((x-18)/5)*Falloff((y+18)/10)*1.65f;
                    z+=Falloff(x/6)*(1.7f*Falloff((y+25)/6)-1.1f*Falloff((y+35)/8));
                    // Shallow lower roll, paired peaks of the upper lip and
                    // recessed corners. The texture follows the slight tilt.
                    float lips=Falloff(x/(style is 1 or 3?29:26));
                    float corner=Falloff((x-22)/11)*Falloff((y+49)/10);
                    float peak=Falloff((x-6)/8);
                    z+=lips*((style is 1 or 4?2.15f:1.9f)*Falloff((y+53)/6)
                        +(1.98f+.82f*peak)*Falloff((y+45)/5)-.6f*Falloff((y+49)/3))-corner*1.25f;
                    // Lay the dense rings over a convex globe. Rotate its
                    // tangent away from the cheek, then drape a heavier
                    // upper lid, a crease and a shallower lower lid over it.
                    // The centre still samples the original iris landmark.
                    float dx=x-eyeX,dy=y-18;
                    float orbit=Falloff(dx/21);
                    float opening=Falloff(dx/16);
                    float inner=Falloff((dx+12)/6)*Falloff(dy/6);
                    float globe=opening*Falloff(dy/9);
                    float lid=Falloff((dy-3)/3.8f),crease=Falloff((dy-6)/3.4f);
                    float lower=Falloff((dy+4)/3.6f);
                    z+=globe*5.15f+.65f*Falloff(dx/8)*Falloff(dy/3.6f);
                    z+=orbit*Falloff(dy/11)*(.18f*dx+.62f)-1.4f*inner;
                    z+=opening*(f.lid*(1.05f*lid-.67f*crease)+.94f*lower);
                    z+=orbit*Falloff((dy+8)/3.8f)*(style==3?1.73f:.63f);
                    float eyeLift=orbit*Falloff(dy/13)*(f.slant*dx/6+.45f*(lid-lower));
                    int c=Mix(skin,0x713b2e,.26f*u*u+.4f*socket+.24f*temple+.21f*hollow
                        +.33f*Falloff((y+26)/7)*Falloff(x/23)+fold*(style==3?.29f:.14f)
                        +.26f*Falloff((y+61)/8)*Falloff(x/21));
                    c=Mix(c,0x68434a,trough*(style is 0 or 3 or 5?.29f:.17f));
                    c=Mix(c,0xd65b53,cheek*.27f+wing*.18f);
                    c=Mix(c,0xffc6a2,brow*.14f+upper*.16f+chin*.11f);
                    c=Mix(c,0xffd9af,.15f*Falloff(x/9)*Falloff((y+5)/27));
                    c=Mix(c,0x603328,Mathf.Clamp01((-y-73)/37)*(.42f+.26f*u));
                    if(style is 0 or 2 or 5)c=Mix(c,0x544a47,.21f*Falloff((y+69)/39));
                    float tilt=style switch {1=>.82f,3=>-.71f,4=>1.04f,_=>.55f};
                    float lift=corner*((local?-1:1)*Mathf.Sign(i)*tilt+(style==3?-.7f:.34f));
                    FacePoint(i<0?-x:x,y,z,c,lift+eyeLift+brow*Mathf.Sign(i)*f.arch);
                }
                for(int i=1;i<rear;i++)
                {
                    float a=i*Mathf.PI/rear;
                    float arc=Mathf.Sin(a);
                    float corner=(1-arc)*(1-arc);
                    FacePoint((w+corner*jaw)*Mathf.Cos(a),y,Mathf.Lerp(row.side,row.back,arc)
                        -corner*setback,Mix(skin,0x6e4033,.21f));
                }
                if(r>0)Join(first+(r-1)*stride,stride);
            }
            int bottom=FacePoint(0,-103,55,Mix(skin,0x69352a,.3f));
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

        int FacePoint(float x,float y,float z,int colour,float lift=0)
        {
            var pin=(local?Other:Map)[style];
            float nose=Mathf.InverseLerp(18,-21,y);
            float lip=Mathf.InverseLerp(-21,-49,y);
            float centre=Mathf.Lerp(Mathf.Lerp((pin.l+pin.r)*.5f,pin.noseX,nose),pin.lipX,lip);
            float span=(pin.r-pin.l)*.5f/eyeX;
            // The jaw is narrower than the brow. Ease the projected
            // width at its edge before reaching the silhouette in the tile.
            float u=centre-x*span*(1-.16f*lip*Mathf.SmoothStep(0,1,(Mathf.Abs(x)-21)/32));
            // Keep the lower lip at the same scale as the upper lip. Only
            // stretch the remaining skin below the crease over the chin.
            // Both levels of detail keep the -49 and -62 mm landmark rings.
            float creaseY=pin.lipY+13*(local?3.94f:3.56f);
            // Above the brow, ease into the remaining strip of forehead.
            // Clamping a constant scale here used to spread one row of
            // the portrait across the entire upper forehead.
            float v=y>47?Mathf.Lerp(pin.eye-29*3.16f,12,(y-47)/47):
                y>18?pin.eye-(y-18)*3.16f:
                y>=-21?Mathf.Lerp(pin.eye,pin.noseY,nose):
                y>=-49?Mathf.Lerp(pin.noseY,pin.lipY,lip):
                y>=-62?Mathf.Lerp(pin.lipY,creaseY,(-y-49)/13):
                Mathf.Lerp(creaseY,500,(-y-62)/44);
            int i=Point(x,y+lift,z,colour,FaceSkin);
            g.PassengerUV(i,new((512*(style%3)+Mathf.Clamp(u,18,494))/1536,
                1-(512*(style/3)+Mathf.Clamp(v,12,500))/1024));
            return i;
        }

        // Concha, antihelix, scapha, rolled rim and the return behind it.
        // Carry the helix around a rounded section. In front view the edge
        // used to run straight from the furrow to a single angular ridge.
        void Pinna(int side)
        {
            int start=g.PassengerStart;
            const int count=24;
            float size=style switch {3=>1.065f,1 or 4=>.91f,_=>1};
            // u runs towards the back of the head on both sides. Lean the
            // upper half back, leaving a rounded lobe beneath the notch.
            float lean=(local?5.2f:4.6f)+(style is 2 or 5?1.2f:-.3f);
            float swing=style switch {3=>.38f,0=>.29f,5=>.33f,_=>.26f};
            for(int r=0;r<7;r++)
            {
                float radius=r switch {0=>.285f,1=>.50f,2=>.726f,3=>.864f,4=>.971f,5=>1,_=>.91f};
                float outwards=r switch {0=>2.95f,1=>9,2=>4.2f,3=>8.17f,4=>8.55f,5=>5.31f,_=>-8.5f};
                for(int i=0;i<count;i++)
                {
                    float a=-Tau*i/count;
                    float v=Mathf.Sin(a)*radius-.165f*(1-radius);
                    float u=Mathf.Cos(a)*radius*side-.195f*(1-radius);
                    float lobe=Falloff((v+.82f)/.48f);
                    float tragus=Falloff((u+.55f)/.4f)*Falloff((v+.19f)/.29f);
                    float root=Falloff((u+.41f)/.35f)*Falloff((v-.12f)/.26f);
                    float fork=Falloff((u+.04f)/.31f)*Falloff((v-.41f)/.29f);
                    // The lower cartilage turns sharply into the lobe.
                    // Break up the parallel ovals at the notch below the
                    // tragus and let the upper rim curl back over the bowl.
                    float notch=Falloff((v+.47f)/.21f)*Falloff((u+.41f)/.35f);
                    float curl=Falloff((v-.73f)/.39f);
                    float back=u*(16.2f+2.25f*v+1.8f*Falloff((v-.38f)/.55f))+lean*v
                        +1.9f*notch-(style==3?2.1f:1.25f)*lobe+1.5f*curl;
                    // A small rise in front of the canal and a bifurcation
                    // above it. Recess the groove beneath the outer rim.
                    float depth=outwards+(r<=1?8.4f*tragus+5.6f*root-4.6f*fork-2.9f*notch:0);
                    // Carry the inner ridge toward the notch, then turn it
                    // away from the canal. Vary the lower contour independently
                    // of the fixed point where glasses rest on the ear.
                    float ridge=Falloff((u-.29f+.31f*v)/.38f)*Falloff((v+.06f)/.65f);
                    if(r==1)depth+=ridge*1.82f;
                    float lobeDrop=lobe*(style switch {0 or 3=>3.3f,2 or 5=>1.92f,_=>.78f});
                    back+=1.75f*ridge-1.42f*root;
                    if(r==2)depth+=3.8f*lobe-1.65f*curl;
                    if(r>=3 && r<=5)
                    {
                        // Narrow the cartilage below the notch. Keep the
                        // fleshy lobe a smooth continuation of the rim.
                        float tuck=Falloff((v+.37f)/.35f);
                        depth+=1.35f*curl-(r==3?.64f:1.42f)*lobe-.64f*tuck;
                        depth-=r==5?.75f*curl:0;
                    }
                    float attachment=Falloff((u+.97f)/.36f);
                    if(r==5)depth+=2.45f*attachment;
                    float x=79*width+size*(depth+swing*back-(r==6?5f:r==5?1.6f:.35f)*attachment-2.8f*lobe*lobe);
                    float z=1+size*(depth*.26f-back-1.8f*tragus+2*root);
                    float tint=r switch {0=>.34f,1=>.027f,2=>.34f,3=>.112f,4=>.035f,5=>.097f,_=>.49f-.36f*attachment};
                    int colour=Mix(skin,0x84382c,tint*(1-.72f*attachment)+.16f*fork);
                    colour=Mix(colour,0xf5a683,.24f*lobe+.13f*root+.24f*tragus);
                    int id=Point(side*x,-4+size*(30*v-lobeDrop+1.8f*notch),z,colour);
                    g.PassengerUV(id,new(.5f+.5f*u,.5f+.5f*v));
                }
                if(r>0)Join(start+(r-1)*count,count);
            }
            // Keep the bowl outside the temple even on wider faces.
            int centre=Point(side*(79*width+.55f*size),-4-5*size,1+4.8f*size,Mix(skin,0x602a21,.66f));
            g.PassengerUV(centre,new(.403f,.4175f));
            for(int j=0;j<count;j++)g.PassengerTriangle(centre,start+(j+1)%count,start+j);
            g.AttachPinna(start,side,count);
        }

        void Ear(int side)
        {
            if(!far)
            {
                Pinna(side);
                return;
            }
            // Roll the outer helix back into the skull around a recessed bowl.
            int start=g.PassengerStart;
            for(int ring=0;ring<4;ring++)
            {
                float scale=ring switch {0=>.32f,1=>.66f,2=>1,_=>.88f};
                float depth=ring switch {0=>1,1=>6,2=>5,_=>-9};
                int tint=Mix(skin,0x913f34,ring switch {0=>.6f,1=>.1f,2=>.16f,_=>.4f});
                for(int i=0;i<12;i++)
                {
                    float a=-Tau*i/12,v=Mathf.Sin(a)*scale;
                    // Narrow lobe and rolled upper helix. The little flap
                    // at the front of the canal breaks up the circular rim.
                    float back=Mathf.Cos(a)*scale*side;
                    float flap=Falloff((back+.65f)/.41f)*Falloff((v+.05f)/.43f);
                    float rim=Falloff((v-.5f)/.78f);
                    float lobe=Falloff((v+.78f)/.45f);
                    float u=back*(12+3*v+2*rim);
                    float x=79*width+depth+3*v+u*.55f+4*flap+2*lobe;
                    if(ring==2)x+=2*rim;
                    int tone=Mix(tint,0xf5ac89,.39f*flap+.29f*lobe);
                    if(ring==1)tone=Mix(tone,0x733e37,.47f*rim);
                    Point(side*x,-4+29*v,2+depth*.55f-u-7*v+2*flap,tone);
                }
                if(ring>0)Join(start+(ring-1)*12,12);
            }
            int centre=Point(side*78*width,-7,5,Mix(skin,0x59251e,.87f));
            for(int j=0;j<12;j++)g.PassengerTriangle(centre,start+(j+1)%12,start+j);
        }

        // Player and neighbourhood cuts, in atlas order. Elevations and body
        // are in mm, the part and comb angles in radians from the forehead.
        // Near and distant heads use the same sweep, temple and neck profile.
        static readonly (float crest,float nape,float body,float part,float comb,float curl,float lift)[] Cuts={
            (146,-53, 5, .58f, .81f,1.6f,15), (146,-97,11,-.21f,-.29f,1.8f, 6),
            (132,-31, 2, .23f, .12f, .8f, 3), (137,-49, 3,-.56f,-.63f,1.1f, 8),
            (155,-91,13, .26f, .45f,4.3f, 8), (153,-59, 6,-.33f,-.15f,2.6f,15),
            (139,-39, 4,-.42f,-.45f,1.2f, 6), (147,-78,11, .47f, .54f,3.8f,11),
            (148,-64, 7,-.55f,-.83f,2.3f,10), (134,-38, 2, .62f, .48f, .8f, 4),
            (141,-99, 9,-.08f,-.12f,1.4f, 5), (150,-54, 8, .33f, .57f,2.2f,12)
        };

        int cap,columns,courses,ends;

        // Intersect a horizontal ray from the centre of the head with the
        // same two profile rings that form the forehead at this height.
        // This keeps the lower return of each part buried in the scalp.
        float Scalp(float x,float y,float z)
        {
            int rows=far?FarSections.Length:Sections.Length;
            int half=(far?FarFractions:Fractions).Length-1;
            int stride=half*2+8;
            float Height(int r)=>Sections[far?FarSections[r]:r].y;
            int row=1;
            while(row+1<rows && Height(row)<y)row++;
            float t=Mathf.InverseLerp(Height(row-1),Height(row),y);
            int mid=first+(row-1)*stride+half,side=x<0?-1:1;
            Vector2 At(int n)
            {
                int i=mid+side*n;
                var p=Vector3.Lerp(g.PassengerLocal(i),g.PassengerLocal(i+stride),t);
                return new Vector2(p.x*side,p.z+8);
            }
            var ray=new Vector2(Mathf.Abs(x),z).normalized;
            var a=At(0);
            for(int n=1;n<=half;n++)
            {
                var b=At(n);
                float u=a.y*ray.x-a.x*ray.y,v=b.y*ray.x-b.x*ray.y;
                if(v<=0)return Vector2.Dot(ray,Vector2.Lerp(a,b,u/Mathf.Max(.0001f,u-v)));
                a=b;
            }
            return a.magnitude;
        }

        void Hair()
        {
            int count=far?36:104,rows=far?6:11;
            int cut=style+(local?6:0);
            var shape=Cuts[cut];
            bool longCut=cut is 1 or 4 or 7 or 10;
            bool cropped=cut is 2 or 9;
            int start=g.PassengerStart;
            float phase=cut*2.39f;
            cap=start;columns=count;courses=rows;
            for(int row=0;row<=rows;row++)
            {
                float t=Mathf.Max(0,(row-1)/(float)rows);
                float lift=Mathf.Sin(t*Mathf.PI);
                for(int i=0;i<count;i++)
                {
                    float a=i*Tau/count,s=Mathf.Sin(a),c=Mathf.Cos(a);
                    float d=Mathf.Sin(a-shape.part);
                    float front=Mathf.Clamp01(c*1.6f);
                    float part=Falloff(d/.22f)*front;
                    // Keep both silhouettes on the same root curve.
                    // Widen the part only above the brow at distance.
                    float crease=Falloff(d/(far && row>1?.18f:.101f))*front;
                    // A high, brushed-back temple, a low swept fringe and a
                    // receding hairline each uncover different areas of skin.
                    float brow=cut switch {
                        0=>72+11*s+9*part-15*Falloff((s+.21f)/.58f),
                        1=>62-12*s+7*part+3*Mathf.Sin(9*a),
                        2=>81+9*s*s-4*Falloff(s/.29f),
                        3=>83+14*s*s-6*s+9*part-7*Falloff((s-.16f)/.42f),
                        4=>72-14*s+6*part-8*Falloff((s+.24f)/.55f),
                        5=>86-12*Falloff(s/.34f)+6*part,
                        6=>82-11*s+6*part+5*s*s,
                        7=>74+12*s+11*part-10*Falloff((s+.31f)/.51f),
                        8=>65-14*s+11*part-7*Falloff((s-.38f)/.42f),
                        9=>91+10*s*s+5*part,
                        10=>57-3*s+4*part+3*Mathf.Sin(10*a),
                        _=>70+13*s+4*part-8*Falloff((s+.31f)/.48f)
                    };
                    float wave=Mathf.Sin(7*a+phase)+.51f*Mathf.Sin(13*a-1.3f*phase);
                    // A shallow break in the outline at the part, away
                    // from the heavier sweep on the other side of the brow.
                    float wavelet=Mathf.Sin(5*a+phase+1.1f*Mathf.Sin(3*a-phase));
                    brow+=front*((cropped?1.5f:longCut?1.9f:3.4f)*wavelet+3.5f*crease-2*wave);
                    // Sweep a deeper side part from the brow. The rolled
                    // fringe breaks into groups that clear the eyebrow.
                    if(cut is 5 or 8 or 11)
                        brow+=10*crease+8*Falloff((d+.12f)/.26f)-5*Falloff((d-.42f)/.38f);
                    if(longCut)brow+=3.8f*wavelet+4*crease-2.5f*wave;
                    if(cropped)brow=Mathf.Min(98,brow);
                    // The short sides narrow above the ear, leaving a
                    // temple above the sideburn rather than a full arch.
                    if(!longCut)brow+=6*Falloff((Mathf.Abs(s)-.64f)/.29f);
                    float nape=shape.nape+10*s*s+wave*(longCut?5:2);
                    float side=longCut?shape.nape+12+wave*6:31+wave*3;
                    float burn=longCut?side+29:cropped?20:4+4*wavelet;
                    // Short, square temples, a long feathered side and
                    // level ends on a rolled-under bob have different hems.
                    if(cut==10)
                    {
                        nape=-88+4*wave;
                        side=-81+3*wave;
                        burn=side+12;
                    }
                    if(cut is 5 or 8 or 11)
                    {
                        // The high side exposes an ear. Curve the opposite
                        // side down and back, ending in a narrow sideburn.
                        float tucked=Mathf.SmoothStep(0,1,.5f-.55f*s);
                        side=3+8*wave+19*tucked;
                        burn=-16+6*wavelet+9*tucked;
                    }
                    // One side of the short wave is tucked behind the ear.
                    if(cut==7 && s>0){side=26;burn=-14;}
                    if(cut==4 && s<0){side=11+wave*2;burn=-19+5*wavelet;}
                    // Leave the top of the ear exposed on short cuts. Fade
                    // the sideburn into the temple before it meets the part.
                    // The two arcs meet at the same point on both meshes.
                    // Start the sweep earlier on the short wave with glasses.
                    float corner=cut switch {
                        1 or 10=>.235f,4=>.215f,7=>.17f,_=>.28f
                    };
                    float temple=Mathf.SmoothStep(0,1,(c-corner)/(longCut?.45f:.46f));
                    if(!longCut)
                    {
                        float shelf=Falloff((c-.49f)/.265f);
                        temple+=temple*(1-temple)*(.36f+.22f*s*shape.comb)
                            -shelf*(cropped?.079f:.091f);
                    }
                    float root=c<0?Mathf.Lerp(side,nape,Mathf.SmoothStep(0,1,-c*1.45f)):
                        c<corner?Mathf.Lerp(side,burn,Mathf.SmoothStep(0,1,c/corner)):
                        Mathf.Lerp(burn,brow,temple);
                    if(!far)
                    {
                        root+=(1.4f*Mathf.Sin(17*a+phase)+.88f*Mathf.Cos(29*a-phase))*(cropped?.5f:1);
                        // Stagger the ends over each temple. The roots of
                        // the shorter tufts below follow this same outline.
                        float clumps=Falloff((c-.42f)/.61f);
                        root+=clumps*(2.24f*Mathf.Sin(37*a+phase)+1.62f*Mathf.Cos(23*a-2*phase));
                    }
                    // Some short groups lift away from the brow. Keep
                    // the part and the temples in place at both distances.
                    if(c>.53f)
                    {
                        float groupPhase=17*a+phase+.9f*Mathf.Sin(8*a);
                        float gap=Mathf.Pow(.5f+.5f*Mathf.Sin(groupPhase),3);
                        float density=cropped?2.2f:longCut?3.9f:4.6f;
                        root+=gap*density*Mathf.SmoothStep(0,1,(c-.53f)/.30f);
                    }
                    float y=Mathf.Lerp(root,shape.crest,Mathf.Sin(t*Mathf.PI*.5f));
                    float radius=Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(Mathf.Max(0,y-38)/(shape.crest-38),2)));
                    if(!longCut && y<19)radius*=Mathf.Lerp(.86f,1,(y+51)/70);
                    // Move the comb lines in towards the part as they rise.
                    // The two banks have unequal volume and a narrow valley.
                    float bank=Falloff((d+Mathf.Sign(shape.part)*.51f)/.65f)*front;
                    float q=a+shape.comb*t-(cropped?.08f:.22f)*d*lift;
                    q+=.035f*wavelet*(1-t)*(longCut?1:.58f);
                    q+=shape.curl*.016f*Mathf.Sin(8*t+3*a+phase)*(1-t);
                    if(longCut)
                    {
                        // A lock leaving the temple turns towards the ear
                        // before it reaches the cheek. Rotate it around the
                        // head so the bob keeps its volume in front view.
                        float sweep=Falloff((c-.48f)/.64f)*Falloff((y-7)/107);
                        q+=s*(cut switch {1=>.16f,4=>.51f,7=>.54f,_=>.35f})*sweep;
                        // On the short bob the front locks have been swept
                        // behind one ear. The longest ends turn back inward
                        // at the nape, independently of the upper wave.
                        if(cut==4)
                        {
                            float tucked=Mathf.SmoothStep(0,1,.5f-.75f*s);
                            q+=s*(.13f-.19f*tucked)*sweep*Falloff((y+8)/58);
                            q+=s*.062f*wavelet*sweep*Falloff((y+27)/68);
                            // Set a wave in the lock that crosses the ear.
                            // Shape the lower rows by height so the comb
                            // follows the same bend as the exposed ends.
                            float waveFront=Falloff((y-26)/27);
                            float earTurn=Falloff((y+3)/24);
                            q+=s*sweep*Falloff(t/.52f)*(.126f*earTurn-.231f*waveFront);
                        }
                    }
                    float ridge=Mathf.Cos(11*a+phase+1.2f*Mathf.Sin(5*t+a));
                    // A low wave wraps around each side of the head. Its
                    // high point trails the leading edge of the part.
                    float bend=Mathf.Sin(4*a+phase-6*t+1.2f*Mathf.Sin(3*a));
                    float body=shape.body+shape.curl*(.42f*wave+.38f*ridge);
                    body+=lift*((longCut?5.7f:cropped?1.1f:3.6f)*bend+3*bank-2*crease);
                    body+=(1-t)*((cropped?1.1f:2.3f)*wavelet-3.4f*crease);
                    if(!far)body+=.88f*Mathf.Sin(23*a+phase+2*t)+.51f*Mathf.Cos(37*a-4*t);
                    body+=(row==0?-12:row==1?-3:row==2?1:3)+lift*(5*bank-4*crease);
                    if(longCut && y<0)body-=16*Mathf.Pow(y/100,2);
                    // Shape whole sections around the ear and nape. Keep
                    // these waves coarse enough for the distant silhouette.
                    float sides=s*s;
                    float back=Mathf.Clamp01(-c*1.8f);
                    // The bulk sits high over the occiput. Part the
                    // nape in two banks that curve into the collar.
                    float neck=Falloff((y-shape.nape)/(longCut?62:47));
                    float whorl=Mathf.Sin(3*a+phase*.63f+4.6f*t);
                    q+=back*((.112f+.045f*shape.curl)*lift*whorl
                        +.15f*shape.comb*neck-.063f*neck*wave);
                    body+=back*(4.5f*lift-9*neck+2.5f*whorl);
                    if(longCut)
                        body+=sides*lift*(4.2f*whorl-1.8f*wave);
                    float overEar=Falloff((y-29)/86)*sides;
                    float turned=Falloff((y+40)/58)*(sides+.69f*back);
                    float cuff=Falloff((y+85)/32);
                    body+=cut switch {
                        1=>7*overEar+10*cuff*(sides+back),
                        4=>9*overEar+5*turned+lift*5*Mathf.Sin(6*a+13*t),
                        7=>overEar*(7-6*s)+turned*(4-3*s),
                        10=>6*overEar+10*turned-12*cuff+3*bend*lift,
                        2 or 9=>-3*overEar+3*lift*back,
                        5 or 8 or 11=>overEar*(3+4*bend+4*s)+6*lift*back-4*back*Falloff((y+46)/34),
                        _=>3*lift*back-1.5f*overEar
                    };
                    // Draw the roots in to meet the forehead instead of
                    // leaving a rigid ledge at the edge of the fringe.
                    body-=(longCut?7:4)*front*front*Falloff(t/.29f);
                    // Seat the side hair against the temples. Splay the
                    // surface of the cut away from the bank of the part.
                    if(!longCut)body-=5*Falloff((c-.56f)/.31f)*Falloff(t/.36f);
                    if(!longCut)body-=4.5f*Falloff((c-.41f)/.38f)*Falloff(t/.32f);
                    // Lay the short ends along the receding forehead.
                    // Tuck the inner ring in further than the exposed edge.
                    if(cut==9)body-=(row==0?9:4)*front*Falloff(t/.26f);
                    float x=Mathf.Sin(q)*radius*(82+body)*width;
                    float z=Mathf.Cos(q)*radius*(109+body);
                    if(z>0)z*=1+.23f*Mathf.Pow(Mathf.Sin(q),2);
                    if(y<12 && !longCut)z*=Mathf.Lerp(.79f,1,(y+51)/63);
                    float roll=shape.lift*Falloff((t-.39f)/.41f)*bank;
                    if(cut is 0 or 5 or 8 or 11)
                    {
                        // Sweep a high forelock away from the part before
                        // it rejoins the crown, with a short turn at its tip.
                        float quiff=Falloff((t-.28f)/.29f)*bank;
                        roll+=6*quiff;
                        x-=Mathf.Sign(shape.part)*11*quiff;
                        z+=6*quiff;
                    }
                    y+=roll-4.5f*crease*lift;
                    z+=roll*.56f;
                    float shade=(.24f+.17f*wave+.14f*ridge+.57f*crease)*(1-t);
                    // Grey hair has less contrast at the root. Keep a
                    // dark underlayer where the fringe meets skin.
                    float pigment=style==3?.51f:1;
                    int tint=Mix(hair,0x120f11,row==0?(style==3?.25f:.47f):shade*pigment);
                    float glint=(.48f+.23f*wave+.21f*ridge)*lift*(1-crease);
                    tint=Mix(tint,style==3?0xe4e0d4:0xaf927d,(style==3?.31f:.13f)*glint);
                    // The underside of the fringe catches reflected light
                    // from the brow. Use the same comb angle rather than a
                    // solid dark rim between the outer locks and the skin.
                    if(row==0)tint=Mix(tint,skin,(style==3?.24f:.09f)*front);
                    // Turn the underside into the scalp. At a high part,
                    // lifting the hidden edge by six millimetres can expose
                    // the dark closing fan through a slit above the brow.
                    // Hold the middle of the part where it meets the
                    // distant cut. Move its neighbours progressively.
                    float spread=Mathf.SmoothStep(0,1,Mathf.Abs(s)*5.6f);
                    if(!far && row<=1 && c>.24f && y>28)
                    {
                        float edge=Mathf.SmoothStep(0,1,(c-.24f)/.4f)*Mathf.SmoothStep(0,1,(y-28)/23);
                        float wisps=.65f*Mathf.Cos(39*a-1.76f*phase)+.35f*Mathf.Sin(17*a+phase);
                        y+=spread*edge*wisps*(cropped?2.6f:4.7f);
                    }
                    float tuck=row==0?front*Falloff((y-85)/47):0;
                    x=(x-14*shape.comb*t)*(1-.095f*tuck);
                    z*=1-.124f*tuck;
                    if(row==0)
                    {
                        y+=6-5*tuck;
                        float contact=Mathf.SmoothStep(0,1,(z-3)/26)*Mathf.SmoothStep(0,1,(y-14)/17);
                        if(contact>0)
                        {
                            float r=Mathf.Sqrt(x*x+z*z);
                            float inset=Mathf.Min(1,(Scalp(x,y,z)-2.4f)/Mathf.Max(1,r));
                            float pull=Mathf.Lerp(1,inset,contact);
                            x*=pull;z*=pull;
                        }
                    }
                    else if(!far && row==1 && longCut && z>38 && y>29)
                    {
                        // Roll the fringe towards the brow. Leave enough
                        // separation for the wisps to cross the lower edge.
                        float r=Mathf.Sqrt(x*x+z*z);
                        float gap=Scalp(x,y,z)+4.1f+1.77f*wave;
                        float pull=Mathf.SmoothStep(0,1,(z-38)/35)*Mathf.SmoothStep(0,1,(y-29)/21);
                        float taper=1-Mathf.Clamp(r-gap,0,13)*pull*spread/r;
                        x*=taper;z*=taper;
                    }
                    else if(row==1 && !longCut && y>17 && z>8)
                    {
                        // At a receding temple the exposed rim can dip under
                        // the face. Lift it just enough to keep the short
                        // tapered ends on the surface of the forehead.
                        float r=Mathf.Sqrt(x*x+z*z);
                        float seat=Scalp(x,y,z)+.85f+.44f*wave;
                        float amount=Falloff((c-.59f)/.48f)*Mathf.SmoothStep(0,1,(y-17)/15);
                        float taper=1+Mathf.Clamp(seat-r,0,6)*amount/Mathf.Max(1,r);
                        x*=taper;z*=taper;
                    }
                    int id=Point(x,y,z-8,tint,Strand);
                    g.PassengerUV(id,new(i<count/2?a+Mathf.PI:a-Mathf.PI,row==0?.052f:t));
                }
                if(row>0 && far)Join(start+(row-1)*count,count);
            }
            // Interpolating from 2 pi to zero over a single quad ran the
            // entire set of comb lines through a narrow strip at the nape.
            int wrap=g.PassengerStart;
            if(!far)
            {
                g.RoundCrown(start,count,rows);
                for(int row=0;row<=rows;row++)
                    g.WrapComb(start+row*count+count/2,row==0?.052f:(row-1)/(float)rows);
                for(int row=0;row<rows;row++)
                for(int i=0;i<count;i++)
                {
                    int a=start+row*count+i,b=start+row*count+(i+1)%count;
                    if(i==count/2-1)Quad(a,wrap+row,wrap+row+1,a+count);
                    else Quad(a,b,b+count,a+count);
                }
            }
            if(far)ShadeHairline(start,count);
            int inside=Point(0,-40,-20,Mix(hair,0x130e10,.5f),Strand);
            int top=Point(-14*shape.comb,shape.crest,-8,hair,Strand);
            ends=g.PassengerStart;
            for(int i=0;i<count;i++)
            {
                int j=(i+1)%count;
                g.PassengerTriangle(inside,start+j,start+i);
                g.PassengerTriangle(top,start+rows*count+i,start+rows*count+j);
                if(far)continue;
                // Sweep a curved section along the baked comb lines. Narrow
                // sections divide the forelock into smaller groups at the rim.
                float seed=i*2.39996f+phase;
                float offset=.5f+.28f*Mathf.Sin(seed);
                float a=(i+offset)*Tau/count;
                float group=Mathf.Sin(7*a+phase+.85f*Mathf.Sin(3*a-phase));
                float across=Mathf.Sin(a-shape.part);
                float rake=Mathf.Clamp(across*3,-1,1);
                // Two ribbons grow from the same buried root. Use the four
                // existing columns as two pairs, each following a different
                // path through the last few millimetres of the cut.
                Vector3 At(int r)=>Vector3.Lerp(g.PassengerLocal(start+r*count+i),
                    g.PassengerLocal(start+r*count+j),offset);
                var root=At(1);
                float bang=Mathf.SmoothStep(0,1,(root.z-30)/47);
                float drift=.21f*rake-.76f*shape.comb+.23f*Mathf.Sin(seed);
                float curl=(cropped?1.8f:longCut?7:5)*(.61f*group-.78f*shape.comb);
                float strand=Mathf.Repeat(a+Mathf.PI,Tau);
                bool swap=Mathf.Sin(seed*1.27f)>.1f;
                for(int n=0;n<4;n++)
                {
                    int row=n<2?1:n==2?2:4;
                    var edge=At(row);
                    var tangent=new Vector3(edge.z+8,0,-edge.x).normalized;
                    var radial=Vector3.Cross(tangent,Vector3.up);
                    var along=(At(row+1)-At(Mathf.Max(1,row-1))).normalized;
                    var normal=Vector3.Cross(tangent,along).normalized;
                    for(int k=0;k<2;k++)
                    {
                        bool thin=(k==0)==swap;
                        float side=k*2-1,phase2=seed+2.5f*k;
                        float reach=(cropped?6.8f:longCut?12.5f:9.8f)
                            *(.92f+.32f*group+.31f*Mathf.Cos(phase2))*(thin?1.08f:.72f);
                        if(root.z>56 && Mathf.Abs(root.x)<68)
                            reach=Mathf.Min(reach,Mathf.Max(.35f,root.y-42));
                        float distance=n==0?reach:n==1?.47f*reach:0;
                        float sweep=n switch {0=>-.23f,1=>.15f,2=>.85f,_=>.39f};
                        float fan=side*(n switch {0=>2.36f,1=>1.89f,2=>1.34f,_=>.78f});
                        // Turn the ends in over the sideburn. The shortest
                        // pair follows the ear instead of bristling outward.
                        float sideburn=Falloff((Mathf.Cos(a)-.37f)/.34f);
                        fan-=sideburn*Mathf.Sin(a)*(n switch {0=>4,1=>2.4f,2=>.5f,_=>0});
                        // The ends curl back toward the forehead. The mid
                        // sections turn at different rates along the comb.
                        float flick=distance*(drift+.22f*Mathf.Sin(phase2*2.7f));
                        if(n==1)flick+=bang*reach*(.13f*Mathf.Sin(phase2)+.105f*shape.comb);
                        // Taper the thinner lock down over the ear and
                        // curl its neighbour back against the temple. Vary
                        // the split without adding a layer of extra cards.
                        float roots=Falloff((Mathf.Cos(a)-.34f)/.58f);
                        float direction=Mathf.Sin(a);
                        float twist=(thin?1.1f:-.66f)+.55f*Mathf.Sin(phase2);
                        float tilt=roots*direction*twist;
                        if(n<2)
                        {
                            flick-=tilt*distance*.27f;
                            distance*=1+roots*(thin?.24f:-.21f);
                        }
                        if(longCut && n<2)
                        {
                            // Let the edge divide into small overlapping
                            // groups on the steep section above each ear.
                            float sweepBack=Falloff((Mathf.Cos(a)-.51f)/.22f);
                            distance*=1-.32f*sweepBack;
                            flick-=direction*sweepBack*distance*(thin?.85f:.45f);
                            sweep-=n==1?.265f*sweepBack:0;
                        }
                        float clearance=n switch {0=>thin?1.36f:.38f,1=>2.1f,2=>1.45f,_=>.25f};
                        if(n==1)clearance+=roots*(thin?.9f:.26f);
                        var centre=edge+tangent*(fan+flick+curl*sweep)-Vector3.up*distance
                            +normal*clearance+radial*(bang*(.42f*distance+(n==1?3.15f:n==0?1.14f:0)));
                        float radius=(thin?.45f:1.05f)*(1+.25f*Mathf.Cos(phase2*2.3f))
                            *(n switch {0=>.055f,1=>.53f,2=>1,_=>.78f});
                        float value=.5f+.23f*group+.27f*Mathf.Sin(phase2);
                        int tint=Mix(hair,0x120f13,(thin?.05f:.16f)+.06f*(3-n));
                        tint=Mix(tint,style==3?0xe9dfcf:0xb99d87,value*(style==3?.42f:.16f));
                        for(int m=-1;m<=1;m+=2)
                        {
                            float spread=m*radius;
                            int id=g.PassengerPoint(centre+tangent*spread+normal*(m*side*.16f*radius),tint,Strand);
                            g.PassengerUV(id,new(strand+(fan+spread)*.011f,n==0?-.075f:(row-1)*.091f));
                            if(n>0 && m>0)Quad(id-5,id-4,id,id-1);
                        }
                    }
                }
                int anchor=g.PassengerPoint(At(6)-new Vector3(root.x,0,root.z+8).normalized*1.4f,hair,Strand);
                g.PassengerUV(anchor,new(strand,5f/rows));
                g.PassengerTriangle(anchor-4,anchor-3,anchor);
                g.PassengerTriangle(anchor-2,anchor-1,anchor);
            }
            if(!far)
            {
                OuterLocks(start,count,rows,cut,cropped,longCut);
                Feather(start,count,cut,cropped);
                LooseEnds(start,count,cut,cropped,longCut);
                for(int row=0;row<=rows;row++)
                    g.SmoothComb(start+row*count+count/2,wrap+row);
            }
            g.CombNormals(start);
        }

        // Pairs of fine, uneven ends over the ear and at the neckline.
        // Follow the cut up from its lower ring. On longer hair the
        // tips turn under before the upper section returns to the scalp.
        void LooseEnds(int start,int count,int cut,bool cropped,bool bob)
        {
            var shape=Cuts[cut];
            for(int i=0;i<30;i++)
            {
                float seed=cut*1.73f+i*2.39996f;
                float slot=18+(i/2)*4.74f+.91f*(i%2)+.69f*Mathf.Sin(seed);
                int left=Mathf.FloorToInt(slot);
                Vector3 At(int r)=>Vector3.Lerp(g.PassengerLocal(start+r*count+left),
                    g.PassengerLocal(start+r*count+left+1),slot-left);
                var root=At(1);
                var outward=new Vector3(root.x,0,root.z+8).normalized;
                var across=Vector3.Cross(Vector3.up,outward);
                float angle=Tau*slot/count;
                float curl=Mathf.Sin(5*angle+cut*.81f);
                float sweep=(bob?8.7f:4.3f)*curl-5*shape.comb+2.4f*Mathf.Cos(seed);
                float reach=(cropped?6:bob?13:9)*(1+.31f*Mathf.Sin(seed)+.25f*curl);
                float lift=(bob?6.6f:4.8f)*(1+.42f*Mathf.Cos(3*seed));
                float breadth=.68f+.26f*Mathf.Sin(3*seed);
                int tone=Mix(hair,style==3?0xe8e4dc:0x896f5b,.105f+.09f*Mathf.Cos(seed));
                for(int j=0;j<5;j++)
                {
                    var point=j switch
                    {
                        0=>root+across*sweep-Vector3.up*reach+outward*(bob?-1:1),
                        1=>root+across*(sweep*.76f)-Vector3.up*(reach*.42f)+outward*(lift*.65f),
                        2=>root+across*(sweep*.3f)+outward*lift,
                        3=>At(2)+outward*(lift*.63f)-across*(sweep*.28f),
                        _=>At(3)-outward*2
                    };
                    float radius=breadth*(j switch {0=>.08f,1=>.52f,4=>.24f,_=>1});
                    for(int side=-1;side<=1;side+=2)
                    {
                        int id=g.PassengerPoint(point+across*(side*radius),tone,Strand);
                        g.PassengerUV(id,new(angle+Mathf.PI+side*radius*.011f,j*.046f));
                        if(j>0 && side==1)Quad(id-3,id-2,id,id-1);
                    }
                }
            }
        }

        // A few thin ribbons lift off the surface, then curve back over
        // the brow. Each pair parts at slightly different heights. Use
        // the same opaque material and comb coordinates as the cut.
        void Feather(int start,int count,int cut,bool cropped)
        {
            var shape=Cuts[cut];
            for(int f=0;f<16;f++)
            {
                float seed=2.39996f*f+cut*1.69f;
                // Mix pairs that cross near the temple with narrower,
                // denser groups at the parting above the eyes.
                float slot=(f/2-3.5f)*3.4f+.73f*(f%2)+.89f*Mathf.Sin(seed);
                // On the longer bobs, let three of the brow wisps
                // turn down in front of each ear instead. Locate the
                // sweep by height so it follows each asymmetrical cut.
                bool temple=(cut is 1 or 4 or 7 or 10) && (f<3 || f>=13);
                if(temple)
                {
                    int side=f<3?-1:1;
                    float height=43-(f%3)*7+2.3f*Mathf.Sin(seed);
                    for(int i=10;i<23;i++)
                    {
                        float Y(int k)=>g.PassengerLocal(start+count+(side*k+count)%count).y;
                        if(Y(i)<height || Y(i+1)>=height)continue;
                        slot=side*(i+Mathf.InverseLerp(Y(i),Y(i+1),height));
                        break;
                    }
                }
                int index=Mathf.FloorToInt(slot);
                int a=(index+count)%count,b=(a+1)%count;
                Vector3 At(int r)=>Vector3.Lerp(g.PassengerLocal(start+r*count+a),
                    g.PassengerLocal(start+r*count+b),slot-index);
                var root=At(1);
                var across=new Vector3(root.z+8,0,-root.x).normalized;
                var outwards=Vector3.Cross(across,Vector3.up);
                float angle=slot*Tau/count;
                float direction=Mathf.Clamp(2.6f*Mathf.Sin(angle-shape.part),-1,1);
                float rake=.45f*direction-.84f*shape.comb;
                float curl=2.58f*Mathf.Sin(seed*.72f);
                float drop=(cropped?7:12)*(1+.34f*Mathf.Cos(seed)+.22f*(f%2));
                drop=Mathf.Min(drop,Mathf.Max(.7f,root.y-42));
                float width=.412f+.104f*Mathf.Sin(3*seed);
                if(temple)
                {
                    drop=15+5*Mathf.Sin(seed)+4*(f%3);
                    rake=Mathf.Sign(root.x)*(.53f+.17f*Mathf.Cos(seed));
                    width*=1.52f;
                }
                if(temple)outwards*=.37f;
                int shade=Mix(hair,style==3?0xddd8cf:0x977660,.13f+.09f*Mathf.Sin(seed));
                for(int j=0;j<4;j++)
                {
                    var centre=j switch {
                        0=>root+across*(drop*rake+curl)-Vector3.up*drop+outwards*(3+.49f*drop),
                        1=>root+across*(drop*rake*.44f+.76f*curl)-Vector3.up*(drop*.48f)+outwards*(4+.28f*drop),
                        2=>Vector3.Lerp(root,At(2),.33f)+outwards*3.2f+across*curl,
                        _=>At(2)-outwards*1.4f
                    };
                    float radius=width*(j==0?.133f:j==1?.78f:j==2?1:.5f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        int id=g.PassengerPoint(centre+across*(side*radius),shade,Strand);
                        g.PassengerUV(id,new(angle+Mathf.PI+side*radius*.011f,j*.042f));
                        if(j>0 && side==1)Quad(id-3,id-2,id,id-1);
                    }
                }
            }
        }

        // The short fringe follows the hairline. These longer, overlapping
        // sections follow the comb from crown to ear, clearing the underlying
        // cap over the bend and disappearing back under it at the part.
        void OuterLocks(int start,int count,int rows,int cut,bool cropped,bool longCut)
        {
            var shape=Cuts[cut];
            float volume=cropped?.52f:longCut?1.21f:1;
            for(int i=0;i<count;i+=2)
            {
                float seed=2.39996f*i+cut*1.96f;
                float a=i*Tau/count;
                float bank=Mathf.Sin(a-shape.part);
                float wave=Mathf.Sin(5*a+cut+.66f*Mathf.Sin(3*a));
                float curl=.53f*Mathf.Cos(seed)-.86f*shape.comb+.68f*wave;
                // Mix narrow arcs with the broad waves. Vary the position
                // of the ends independently of the spacing of the cap rings.
                // Each section advances the seed by about 4.8 radians.
                // Sample across the cut, avoiding a near-full turn per step.
                bool fine=Mathf.Cos(.97f*seed)>.42f;
                int low=fine?1:Mathf.Sin(seed)>.28f?2:3;
                int high=rows-(Mathf.Cos(seed)<-.28f?2:0);
                float radius=(fine?1.24f:5.85f)*(1+.22f*Mathf.Sin(seed*1.72f));
                float height=volume*(fine?4.8f:3.95f)*(1+.29f*wave);
                float tint=.5f+.5f*Mathf.Sin(seed*4.47f);
                bool silver=style==3;
                int baseTone=Mix(hair,0x100e10,(silver?.29f:.33f)*(1-tint));
                int highlight=Mix(baseTone,silver?0xece6db:0xb99175,(.32f+.68f*tint)*(silver?.27f:.13f));
                // Each outer lock starts and ends at one tapered point.
                // Reinvest the 208 saved vertices in the two rolled ears.
                for(int section=0;section<6;section++)
                {
                    float t=section/5f;
                    int r=Mathf.RoundToInt(Mathf.Lerp(low,high,t));
                    float bend=Mathf.Sin(t*Mathf.PI);
                    // Sample between adjacent sections of the scalp. This
                    // also handles hair crossing the rear UV seam.
                    float sweep=volume*(1-t)*(curl+1.55f*bank)*1.38f;
                    float sector=i+sweep+.41f*Mathf.Sin(7*t+seed);
                    int j=Mathf.FloorToInt(sector);
                    int u=(j+count)%count,v=(u+1)%count;
                    Vector3 At(int row)=>Vector3.Lerp(g.PassengerLocal(start+row*count+u),
                        g.PassengerLocal(start+row*count+v),sector-j);
                    var p=At(r);
                    var up=(At(Mathf.Min(r+1,rows))-At(r-1)).normalized;
                    var right=(g.PassengerLocal(start+r*count+v)-g.PassengerLocal(start+r*count+u)).normalized;
                    var normal=Vector3.Cross(right,up).normalized;
                    // Pull the broad sections under the neighbouring hair
                    // at the sides. The fine ones trace the silhouette.
                    float half=radius*bend*(1-.42f*t);
                    float arch=height*bend;
                    if(section is 0 or 5)
                    {
                        int tip=g.PassengerPoint(p-normal*1.14f,baseTone,Strand);
                        g.PassengerUV(tip,new(Mathf.Repeat(a+Mathf.PI,Tau),(r-1)/(float)rows));
                        if(section==5)
                        {
                            g.PassengerTriangle(tip-3,tip-2,tip);
                            g.PassengerTriangle(tip-2,tip-1,tip);
                        }
                        continue;
                    }
                    for(int k=-1;k<=1;k++)
                    {
                        float depth=k==0?arch:arch*(fine?.82f:.04f);
                        int tone=k==0?highlight:baseTone;
                        int id=g.PassengerPoint(p+normal*(depth-1.14f)+right*(k*half),tone,Strand);
                        g.PassengerUV(id,new(Mathf.Repeat(a+Mathf.PI,Tau)+k*half*.011f,(r-1)/(float)rows));
                        if(k==-1)continue;
                        if(section==1)g.PassengerTriangle(id-2-k,id,id-1);
                        else Quad(id-4,id-3,id,id-1);
                    }
                }
            }
        }

        // Follow a lock through adjacent courses. A centred derivative is
        // shared by the triangles on each side and by the duplicated seam.
        // Preserve the separate direction of each small ribbon at the lip.
        void Comb()
        {
            g.groom=new Vector3[g.PassengerStart];
            int wrap=cap+columns*(courses+1);
            for(int i=0;i<columns;i++)
            {
                Vector3 Position(int row)=>g.PassengerLocal(cap+row*columns+i);
                for(int row=1;row<=courses;row++)
                {
                    var d=Position(Mathf.Min(courses,row+1))-Position(Mathf.Max(1,row-1));
                    g.groom[cap+row*columns+i]=d.normalized;
                }
                int pair=ends+17*i;
                for(int col=0;col<4;col++)
                for(int row=0;row<4;row++)
                {
                    int j=pair+row*4+col;
                    var a=g.PassengerLocal(row==0?j:j-4);
                    var b=g.PassengerLocal(row==3?pair+16:j+4);
                    g.groom[j]=(b-a).normalized;
                }
                g.groom[pair+16]=g.groom[cap+5*columns+i];
            }
            for(int row=1;row<=courses;row++)
                g.groom[wrap+row]=g.groom[cap+row*columns+columns/2];
            ShadeHairline(cap,columns);
        }

        // Bake soft contact from the outer hairline onto each face and
        // ear. Sample the neighbouring segments of the actual cut once
        // when building each shared mesh, including the coarse model.
        void ShadeHairline(int start,int count)
        {
            for(int i=first;i<start;i++)
            {
                var p=g.PassengerLocal(i);
                float a=Mathf.Atan2(p.x*1.33f/width,p.z+8);
                int nearest=Mathf.RoundToInt(a*count/Tau)+count;
                float d2=24*24,lean=0;
                for(int j=nearest-3;j<nearest+3;j++)
                {
                    var b=g.PassengerLocal(start+count+j%count);
                    var edge=g.PassengerLocal(start+count+(j+1)%count)-b;
                    float t=Mathf.Clamp01(Vector3.Dot(p-b,edge)/Mathf.Max(.001f,edge.sqrMagnitude));
                    float dist=(p-b-edge*t).sqrMagnitude;
                    if(dist>=d2)continue;
                    d2=dist;
                    if(!far)
                    {
                        var dir=g.groom[start+count+j%count];
                        lean=dir.x*Mathf.Cos(a)-dir.z*Mathf.Sin(a);
                    }
                }
                if(d2<24*24)g.PassengerShade(i,Falloff(Mathf.Sqrt(d2)/24));
                if(!far)g.groom[i]=new Vector3(1-Mathf.Sqrt(d2)/24,lean,style==3?1:0);
            }
        }

        int[] Frames(bool period,Vector4 lens)
        {
            bool round=lens.w==2;
            int frame=round?(period?0x967954:0x73797d):0x2c201d;
            int finish=round?Metal:0;
            float size=round?1.55f:2.7f;
            const int count=20;
            // Share the exact inside edge of each rim. These triangles
            // are drawn after the face and do not affect the rim normals.
            int[] glass=far?null:new int[2*(count-2)*3];
            int index=0;
            for(int s=-1;s<=1;s+=2)
            {
                int start=g.PassengerStart;
                for(int layer=0;layer<3;layer++)
                {
                    for(int i=0;i<count;i++)
                    {
                        float a=-Tau*i/count,u=Mathf.Cos(a),v=Mathf.Sin(a);
                        if(!round)
                        {
                            u=Mathf.Sign(u)*Mathf.Pow(Mathf.Abs(u),2/lens.w);
                            v=Mathf.Sign(v)*Mathf.Pow(Mathf.Abs(v),2/lens.w);
                        }
                        float r=layer==0?-size:0;
                        float x=eyeX*s+u*(lens.y*1000+r);
                        float y=16+v*(lens.z*1000+r);
                        float z=109-Mathf.Abs(x)*.14f-(layer==2?size:0);
                        float polish=.5f+.5f*v;
                        int colour=layer==2?Mix(frame,0x160f0e,.38f):
                            Mix(frame,round?0xffebbe:0xba8866,(layer==0?.05f:.23f)*polish);
                        Point(x,y,z,colour,finish);
                    }
                    if(layer>0)Join(start+(layer-1)*count,count);
                }
                if(glass!=null)
                for(int i=1;i<count-1;i++)
                {
                    glass[index++]=start;
                    glass[index++]=start+i+1;
                    glass[index++]=start+i;
                }
                // Wrap the endpiece around the rim, then run a tapered
                // temple just over the ear and turn the tip in behind it.
                // Sharing the two bends keeps the original vertex count.
                float edge=eyeX+(round?21:24.4f);
                Vector3 rim=new(s*edge,22,109-edge*.14f-size*.46f);
                Vector3 hinge=new(s*69*width,22,96);
                Vector3 rest=new(s*(79*width+5.8f),24.5f,5);
                Vector3 tip=new(s*(79*width-1),8,-24);
                int glint=Mix(frame,round?0xffebbe:0xad8161,round?.52f:.31f);
                int shade=Mix(frame,0x160f0e,.51f);
                int arm=g.PassengerStart;
                Section(rim,hinge-rim,size,frame,glint,finish);
                Section(hinge,(hinge-rim).normalized+(rest-hinge).normalized,size*1.09f,frame,glint,finish);
                Section(rest,rest-hinge,size*.74f,frame,glint,finish);
                Section(tip,tip-rest,size*.82f,shade,frame,finish);
                for(int j=0;j<3;j++)Join(arm+4*j,4);

                Vector3 centre=new(0,26,108);
                Vector3 inner=new(s*(eyeX-(round?21:24)),23,108);
                int bridge=g.PassengerStart;
                Section(centre,inner-centre,size,frame,glint,finish);
                Section(inner,inner-centre,size,frame,glint,finish);
                Join(bridge,4);
            }
            return glass;
        }

        void Section(Vector3 p,Vector3 tangent,float size,int colour,int top,int finish)
        {
            var n=Vector3.Cross(tangent,Vector3.up).normalized*size*.46f;
            var h=Vector3.up*size*.64f;
            g.PassengerPoint(p+n+h,top,finish);
            g.PassengerPoint(p+n-h,colour,finish);
            g.PassengerPoint(p-n-h,colour,finish);
            g.PassengerPoint(p-n+h,top,finish);
        }
    }
}
