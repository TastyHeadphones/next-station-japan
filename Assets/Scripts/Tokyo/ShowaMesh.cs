using System.Collections.Generic;
using UnityEngine;

namespace Shiosai
{
    // Material indices are baked into the alpha byte of each face. The car and
    // station can each draw hundreds of fittings with a single shared material.
    sealed class ShowaMesh : Geometry
    {
        public const int Terrazzo=10, Tile=11, Cement=12, Steel=13, Enamel=14, Cloth=15,
            Brick=16, Bright=17, Ivory=18, Vinyl=19, Poster=20, Street=24, Grip=28, Soffit=29,
            Plaster=30, Porcelain=31, Screen=32, GlassBlack=33, Backlit=34, Timber=35, Rotor=36, Hide=37, GuidePlate=38, Paving=39, Print=40,
            Coping=44, PaintedPanel=45, AlloyPanel=46, Waistband=47, Rubber=48, Veneer=49, Campaign=50, RunningBond=54, Ballast=55, Asphalt=56, CabPane=57, HeadLight=58, TailLight=59,
            RoadPaint=60, RoadPatch=61, RoadIron=62, Map=64;
        public const int Black=0x191b1c, Aluminium=0xb5b8b6, Nickel=0x949b99, Cream=0xf5efda;
        public ShowaMesh(Material skin,Material windows=null)
        {
            material=skin;glazing=windows;
            uv=new List<Vector2>();
        }

        public void Tube(float x,float y,float z,float length,float radius,int col,int finish=Bright,int sides=14)
            => Rod(new(x,y,z-length/2),new(x,y,z+length/2),radius,col,finish,sides);

        // Continuous gasket with a rounded aperture and a pressed metal
        // retaining strip. Mirror Z with X to keep both sides front-facing.
        public void WindowSeal(int side,float centre,float span)
        {
            const int quarter=5;
            Vector3 Point(int i,float inset,float x)
            {
                int quadrant=i/quarter;
                float a=(quadrant+(i%quarter)/(quarter-1f))*Mathf.PI*.5f;
                float y=(quadrant<2?1:-1)*.415f+(.101f-inset)*Mathf.Sin(a);
                float z=(quadrant==0||quadrant==3?1:-1)*(span*.5f-.143f)+(.101f-inset)*Mathf.Cos(a);
                return new(side*x,1.427f+y,centre+side*z);
            }
            void Lip(float outer,float front,float inner,float back,int tint,int finish)
            {
                var a=Point(4*quarter-1,outer,front);
                var b=Point(4*quarter-1,inner,back);
                for(int i=0;i<4*quarter;i++)
                {
                    var c=Point(i,inner,back);
                    var d=Point(i,outer,front);
                    Face(a,b,c,d,tint,finish);
                    a=d;b=c;
                }
            }
            Lip(0,1.501f,.012f,1.519f,0x393934,Rubber);
            Lip(.012f,1.519f,.039f,1.519f,0x292a27,Rubber);
            Lip(.039f,1.519f,.049f,1.515f,Nickel,Bright);
            Lip(.049f,1.515f,.064f,1.486f,0x333432,Rubber);
        }

        // The first UV runs inland from the track on both faces of an island.
        // Keep the painted line and the stone flush so their edges never fight.
        public const float CopingWidth=.492f;
        public void PlatformEdge(int side,float halfWidth,float halfLength)
        {
            var nose=new Vector3(side*halfWidth,.009f,0);
            var inside=nose-Vector3.right*(side*CopingWidth);
            var along=Vector3.forward*(side*halfLength);
            Face(nose+along,nose-along,inside-along,inside+along,0xb3ada1,Coping);
            int start=uv.Count-4;
            for(int i=start;i<uv.Count;i++)uv[i]=new(uv[i].x*CopingWidth,uv[i].y);
            var foot=inside-Vector3.up*.012f;
            Face(inside+along,inside-along,foot-along,foot+along,0x504c42,Cement);
            // Return the metal angle below the nosing. Stop at the modelled
            // platform limit, clear of every open door and passing car.
            float z=halfLength*2;
            Box(nose.x-side*.009f,-.05f,0,.018f,.114f,z,0x777871,Steel);
            Box(nose.x-side*.013f,-.11f,0,.026f,.013f,z,0x363835,Steel);
        }

        // A quarter-cylinder fillet along the car. The curve stays three-dimensional
        // at the silhouette, where a normal map alone would leave a hard corner.
        public void Fillet(float x,float y,float z,float rx,float ry,float d,float start,float end,
            int col,int finish,int divisions=10)
        {
            Vector3 Edge(float angle)=>new(x+rx*Mathf.Cos(angle*Mathf.Deg2Rad),y+ry*Mathf.Sin(angle*Mathf.Deg2Rad),z-d*.5f);
            var a=Edge(start); var forward=Vector3.forward*d;
            for(int j=1;j<=divisions;j++)
            {
                var b=Edge(Mathf.Lerp(start,end,(float)j/divisions));
                Face(a,b,b+forward,a+forward,col,finish);a=b;
            }
        }

        // Extruded rounded frame on the front or rear of a car. The curved edge
        // is made of strips so the enamel and the rubber seal catch separate light.
        public void Panel(float x,float y,float z,float w,float h,float depth,float radius,int colour,int finish)
        {
            var front=new Vector3(x,y,z-depth*.5f);
            var back=front+Vector3.forward*depth;
            Vector3 Point(int j)
            {
                int c=j/7;
                float angle=(c*90+(j%7)*15)*Mathf.Deg2Rad;
                return new Vector3((c==0||c==3?1:-1)*(w*.5f-radius)+radius*Mathf.Cos(angle),
                    (c<2?1:-1)*(h*.5f-radius)+radius*Mathf.Sin(angle),0);
            }
            var a=Point(27);
            for(int j=0;j<28;j++)
            {
                var b=Point(j);
                Face(front,front+b,front+a,front,colour,finish);
                Face(back,back+a,back+b,back,colour,finish);
                Face(front+a,front+b,back+b,back+a,colour,finish);
                a=b;
            }
        }

        // A continuous swept surface avoids the flat caps of joined cylinders.
        public void Hoop(Vector3 c,float radius,float tube,int colour,int finish,bool flat=false,bool triangular=false)
        {
            Vector3 up=flat?Vector3.forward:Vector3.up;
            Vector3 axis=Vector3.Cross(up,Vector3.right);
            int steps=triangular?21:20;
            int sides=flat?4:8;
            Vector3 Path(int k,out Vector3 radial)
            {
                if(!triangular)
                {
                    float angle=2*Mathf.PI*k/steps;
                    radial=up*Mathf.Cos(angle)+Vector3.right*Mathf.Sin(angle);
                    return c+radial*radius;
                }
                // Six segments per rounded corner. The seventh connects
                // the tangent points, leaving a straight bar in the palm.
                const float bend=.021f;
                int corner=k%steps/7;
                float a=(corner*120-60+(k%7)*20)*Mathf.Deg2Rad;
                radial=up*Mathf.Cos(a)+Vector3.right*Mathf.Sin(a);
                float halfHeight=radius-bend;
                Vector3 centre=corner==0?up:-up+Vector3.right*((corner==1?1:-1)*2/Mathf.Sqrt(3));
                return c+centre*halfHeight+radial*bend;
            }
            Vector3 Normal(Vector3 r,int j)
            {
                float angle=2*Mathf.PI*j/sides;
                return r*Mathf.Cos(angle)+axis*Mathf.Sin(angle);
            }
            for(int k=0;k<steps;k++)
            {
                Vector3 p=Path(k,out var l),q=Path(k+1,out var r);
                for(int j=0;j<sides;j++)
                {
                    Vector3 a=Normal(l,j),b=Normal(r,j),d=Normal(l,j+1),e=Normal(r,j+1);
                    SoftFace(p+a*tube,q+b*tube,q+e*tube,p+d*tube,a,b,e,d,colour,finish);
                }
            }
        }

        // Vinyl uses local planar coordinates. Store this particular car's
        // door layout in UV0 so an adjacent line can have different bays.
        public void CoachFloor(TokyoLine route,float length)
        {
            int first=uv.Count;
            int vinyl=route.Code switch {"I"=>0x647670,"C"=>0x815f49,"T"=>0x857366,
                "M" or "Mb"=>0x65877c,_=>0x936f53};
            Box(0,.006f,0,2.72f,.015f,length,vinyl,Vinyl);
            DoorLayout(first,route);
        }

        // The enamel, brushed aluminium and painted belt share one projection.
        // Feed the shader the actual bay spacing, including on adjacent trains.
        public void CoachPanel(TokyoLine route,float x,float y,float z,float width,float height,float depth,
            int colour,bool stripe=false)
        {
            int first=uv.Count;
            int finish=stripe?Waistband:colour==0xbcbfbb?AlloyPanel:PaintedPanel;
            Box(x,y,z,width,height,depth,colour,finish);
            DoorLayout(first,route);
        }

        void DoorLayout(int first,TokyoLine route)
        {
            var layout=new Vector2(-route.Door(0),route.Door(1)-route.Door(0));
            for(int j=first;j<uv.Count;j++)uv[j]=layout;
        }

        public void Sill(int side,float z,float span)
        {
            // A folded drip edge just below the rubber gasket. Break it at
            // each doorway, inside the stainless reveals. The black return
            // under the folded edge remains visible from the platform.
            Box(side*1.486f,.882f,z,.014f,.012f,span-.106f,0x4a423a,Steel);
            Box(side*1.493f,.897f,z,.026f,.022f,span-.096f,Nickel,Bright);
            Box(side*1.505f,.902f,z,.008f,.009f,span-.104f,0xdbd8cb,Bright);
            // Recessed kick strip at the bottom of each bay.
            Box(side*1.487f,.052f,z,.016f,.023f,span-.125f,0x665f55,Steel);
            Box(side*1.493f,.066f,z,.009f,.008f,span-.126f,Aluminium,Bright);
        }

        // Open enamel trough with folded lips. The lamp is inset between
        // two sockets so there is a dark break between consecutive tubes.
        public void Fluorescent(float x,float z,float pitch)
        {
            float body=pitch-.035f,lit=pitch-.17f;
            Box(x,2.366f,z,.155f,.069f,body,0xb6b3ab,Steel);
            Box(x,2.331f,z,.132f,.007f,body-.013f,0xf4f2de,Ivory);
            Tube(x,2.291f,z,lit,.029f,0xfff7dc,Lamp,10);
            for(int k=-1;k<=1;k+=2)
            {
                Box(x,2.303f,z+k*(lit*.5f+.019f),.078f,.091f,.038f,0x9f9d91,Steel);
                Box(x,2.291f,z+k*(lit*.5f+.004f),.068f,.069f,.013f,0x57554d,Steel);
                Vector3 a=new(x+k*.073f,2.335f,z-k*body*.5f);
                Vector3 b=new(x+k*.105f,2.276f,a.z);
                var along=Vector3.forward*(k*body);
                Face(a,b,b+along,a+along,0xf7f2dc,Ivory);
                Face(b,a,a+along,b+along,0xc4c1b5,Steel);
                Box(b.x,b.y,z,.011f,.009f,body,Nickel,Bright);
            }
        }

        // Folded slats sit inside a pressed surround. Only the two exposed
        // faces of each blade are needed, even in a reflected view.
        public void Ventilator(float x,float z,bool lengthwise)
        {
            Box(x,2.385f,z,.255f,.034f,.872f,0xbdb9a9,Steel);
            Box(x,2.369f,z,.227f,.014f,.824f,0x4b4943,Enamel);
            for(int k=-1;k<=1;k+=2)
                Box(x+k*.118f,2.36f,z,.014f,.019f,.843f,Cream,Ivory);
            int count=lengthwise?5:15;
            var centre=new Vector3(x,2.36f,z);
            Vector3 span=lengthwise?Vector3.back*.407f:Vector3.right*.11f;
            Vector3 step=lengthwise?Vector3.right*.043f:Vector3.forward*.054f;
            for(int i=0;i<count;i++)
            {
                var a=centre+step*(i-count*.5f);
                var b=a+step*.51f-Vector3.up*.011f;
                var c=b+step*.14f;
                Face(a-span,a+span,b+span,b-span,0xc8c4b6,Steel);
                Face(b-span,b+span,c+span,c-span,0xf0ebd7,Ivory);
            }
            if(lengthwise)Box(x,2.35f,z,.23f,.017f,.018f,Aluminium,Bright);
        }

        public void Handhold(float x,float z,bool moving,string fleet)
        {
            int first=uv.Count;
            int tape=fleet switch {"M" or "Mb"=>0xb79069,"I"=>0xc8bca4,"C"=>0xbbab8d,_=>0xd7c9ab};
            Box(x,1.889f,z,.012f,.208f,.036f,tape,Ivory);
            Box(x,1.973f,z,.033f,.051f,.044f,0x665742,Steel);
            Box(x,1.795f,z,.026f,.037f,.039f,0x8a6849,Hide);
            // Rolled top edge curls around the rail. The folded webbing
            // and crimped fastener at the ring move with the same pivot.
            Fillet(x,2,z,.03f,.03f,.044f,-48,228,tape,Ivory,8);
            Box(x,1.831f,z,.015f,.037f,.036f,0xa58666,Hide);
            Box(x,1.819f,z,.017f,.012f,.04f,Aluminium,Bright);
            Box(x,1.797f,z,.029f,.011f,.011f,Nickel,Bright);
            Box(x,1.966f,z,.035f,.011f,.013f,Aluminium,Bright);
            Hoop(new(x,1.717f,z),.068f,.009f,0xf0e1bd,Ivory,triangular:fleet=="C");
            // These finishes use object-space texture coordinates. Reserve
            // UV0 for the fulcrum along the rail on the boarded service.
            if(moving)for(int j=first;j<uv.Count;j++)uv[j]=new(z,-2);
        }

        public void Blade(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float centre)
        {
            Face(a,b,c,d,0x506d63,Rotor);
            Face(d,c,b,a,0x587467,Rotor);
            for(int i=1;i<=8;i++)uv[uv.Count-i]=new Vector2(centre,0);
        }
    }
}
