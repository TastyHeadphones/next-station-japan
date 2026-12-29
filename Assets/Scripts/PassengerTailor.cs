using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    // Mesh ownership lives with the scene. A full room, the crowd, and the
    // passenger editor share six sets of body parts and one cloth material.
    internal sealed class PassengerTailor
    {
        public const int Styles=6;
        public enum Part { Jacket, Head, Sleeve, LeftHand, RightHand, Leg, Shin }
        const int Wool=9, Buttons=0x342820;
        readonly Mesh[,] patterns=new Mesh[Styles,7];
        public readonly Material Cloth;
        readonly Mesh shade;
        readonly Material shadow;
        public readonly MaterialPropertyBlock Dye=new();

        public PassengerTailor()
        {
            shadow=new Material(Resources.Load<Shader>("Showa/Footfall"));
            var g=new Geometry();
            g.Face(new(-.49f,0,-.53f),new(-.49f,0,.53f),new(.49f,0,.53f),new(.49f,0,-.53f),White);
            shade=g.FinishMesh("Contact");
            Cloth=new Material(Resources.Load<Shader>("Showa/Passenger"));
            Cloth.SetTexture("_Weave",Resources.Load<Texture2D>("Showa/denim_fabric_Diffuse"));
        }

        public Transform Contact(Transform parent)
        {
            var foot=Root("Contact",parent);
            foot.gameObject.AddComponent<MeshFilter>().sharedMesh=shade;
            var r=foot.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=shadow;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
            return foot;
        }

        public void Dispose()
        {
            foreach(var mesh in patterns)if(mesh)Object.Destroy(mesh);
            if(Cloth)Object.Destroy(Cloth);
            if(shadow)Object.Destroy(shadow);
            if(shade)Object.Destroy(shade);
        }

        public Mesh Get(int style,Part part)
        {
            if(patterns[style,(int)part])return patterns[style,(int)part];
            var g=new ShowaMesh(Cloth);
            int skin=PassengerHead.Skin(style);
            int trousers=style switch {1=>0x665045,2=>0x454543,3=>0x4a4748,4=>0x343338,_=>0x303643};
            switch(part)
            {
                case Part.Head:PassengerHead.Build(g,style,true);break;
                case Part.Jacket:Jacket(g,style,skin);break;
                case Part.Sleeve:
                    Cut(g,White,Wool,new(.065f,.011f,.012f),new(.041f,.056f,.062f),new(0,.069f,.079f),
                        new(-.074f,.064f,.073f),new(-.193f,.054f,.061f),new(-.214f,.059f,.062f),
                        new(-.228f,.052f,.055f),new(-.246f,.055f,.061f),new(-.277f,.048f,.051f),
                        new(-.302f,.026f,.026f));
                    break;
                case Part.LeftHand:case Part.RightHand:
                    Arm(g,part==Part.LeftHand?-1:1,skin);
                    break;
                case Part.Leg:
                    Cut(g,trousers,Fabric,new(.082f,.014f,.022f),new(.044f,.074f,.104f),
                        new(-.029f,.079f,.095f),new(-.158f,.089f,.103f),new(-.351f,.073f,.084f),
                        new(-.388f,.075f,.088f),new(-.425f,.064f,.076f),new(-.444f,.045f,.058f),
                        new(-.458f,.01f,.01f));
                    break;
                case Part.Shin:
                    Cut(g,trousers,Fabric,new(.052f,.039f,.047f),new(.013f,.073f,.083f),
                        new(-.042f,.07f,.079f),new(-.164f,.073f,.081f,-.011f),
                        new(-.304f,.066f,.071f),new(-.334f,.075f,.078f,.006f),
                        new(-.348f,.063f,.065f),new(-.366f,.073f,.083f,.005f),new(-.375f,.028f,.036f));
                    Cut(g,0x282322,0,new(-.324f,.05f,.066f),new(-.369f,.06f,.091f,.014f),
                        new(-.395f,.062f,.119f,.045f),new(-.404f,.063f,.142f,.068f),
                        new(-.428f,.065f,.144f,.069f),new(-.439f,.065f,.144f,.069f));
                    Cut(g,0x151414,0,new(-.435f,.068f,.147f,.069f),new(-.453f,.067f,.146f,.069f),
                        new(-.454f,.007f,.012f,.069f));
                    for(int i=0;i<4;i++)g.Box(0,-.37f-.007f*i,.089f+i*.016f,.064f,.005f,.006f,0x51453c);
                    break;
            }
            return patterns[style,(int)part]=g.FinishMesh(part+" • "+style);
        }

        readonly struct Section
        {
            public readonly float h,w,d,z;
            public Section(float height,float halfWidth,float depth,float centre=0)
            {h=height;w=halfWidth;d=depth;z=centre;}
            public Vector3 Vertex(float x,float y)=>new(x*w,h,z+y*d);
        }

        // Elliptical sections let the jacket follow the shoulder and waist.
        // Continuous normals across the seam preserve curved cloth highlights.
        static void Cut(Geometry g,int colour,int material,params Section[] rings)
        {
            const int n=16;
            var vertices=new Vector3[rings.Length,n];
            var normals=new Vector3[rings.Length,n];
            for(int j=0;j<n;j++)
            {
                float t=j*2*Mathf.PI/n;
                for(int i=0;i<rings.Length;i++)vertices[i,j]=rings[i].Vertex(Mathf.Sin(t),Mathf.Cos(t));
            }
            for(int i=0;i<rings.Length;i++)
            for(int j=0;j<n;j++)
            {
                var side=vertices[i,(j+1)%n]-vertices[i,(j+n-1)%n];
                var up=vertices[Mathf.Max(i-1,0),j]-vertices[Mathf.Min(i+1,rings.Length-1),j];
                normals[i,j]=Vector3.Cross(side,up).normalized;
            }
            // Moving sleeves expose their end rings when the shoulder swings.
            // Close each section with a fan using the same cloth normals at the rim.
            int last=rings.Length-1;
            var top=rings[0].Vertex(0,0);
            var bottom=rings[last].Vertex(0,0);
            for(int j=0;j<n;j++)
            {
                int k=(j+1)%n;
                g.SoftFace(top,vertices[0,j],vertices[0,k],top,Vector3.up,
                    normals[0,j],normals[0,k],Vector3.up,colour,material);
                g.SoftFace(bottom,vertices[last,k],vertices[last,j],bottom,Vector3.down,
                    normals[last,k],normals[last,j],Vector3.down,colour,material);
            }
            for(int i=1;i<rings.Length;i++)
            for(int j=0;j<n;j++)
            {
                int k=(j+1)%n;
                g.SoftFace(vertices[i,j],vertices[i,k],vertices[i-1,k],vertices[i-1,j],
                    normals[i,j],normals[i,k],normals[i-1,k],normals[i-1,j],colour,material);
            }
        }

        static void Jacket(Geometry g,int style,int skin)
        {
            bool scarf=style==1||style==4;
            Cut(g,White,Wool,new(.526f,.075f,.079f),new(.499f,.163f,.104f),
                new(.472f,.209f,.113f),new(.445f,.223f,.118f),
                new(.348f,.191f,.139f,.009f),new(.271f,.182f,.133f,.009f),
                new(.152f,scarf?.151f:.17f,.119f),new(.129f,.174f,.129f),new(.116f,.17f,.127f),
                new(.081f,.18f,.135f),new(-.056f,.2f,.158f),new(-.078f,.202f,.156f),
                new(-.082f,.011f,.011f));
            g.Rod(new(0,.455f,0),new(0,.649f,.018f),.061f,skin,Cabin,16,.048f);
            g.Rod(new(0,.431f,0),new(0,.546f,0),.103f,0xf3ede2,Fabric,18,.079f);
            // Collar, shirt front, folded lapels and pressed seams.
            int accent=style switch {1=>0x98452b,2=>0x735f37,3=>0x632736,4=>0x20454d,_=>0x253958};
            // Cut all layers to the same curved chest. The white shirt must
            // stay beneath both lapels even viewed at a grazing angle.
            Vector3 At(float x,float y,float z,float extra=0)
                =>new(x,y,z-.74f*x*x/.31f+extra);
            void Band(float left,float right,float y,float z,float upperLeft,float upperRight,
                float top,float back,int col,int finish,float lift)
            {
                const int slices=6;
                Vector3 Row(float u)=>At(Mathf.Lerp(left,right,u),y,z,lift);
                Vector3 Upper(float u)=>At(Mathf.Lerp(upperLeft,upperRight,u),top,back,lift);
                for(int i=0;i<slices;i++)
                {
                    float t=i/(float)slices,q=(i+1)/(float)slices;
                    Vector3 N(Vector3 a)=>new Vector3(a.x*4.7f,(back-z)/(y-top),1).normalized;
                    var a=Row(t);var b=Row(q);var c=Upper(q);var d=Upper(t);
                    g.SoftFace(a,b,c,d,N(a),N(b),N(c),N(d),col,finish);
                }
            }
            void Row(float y,float z,float w,float tie,float top,float depth,float neck,float knot)
            {
                Band(-w,w,y,z,-neck,neck,top,depth,0xf2ead9,Fabric,0);
                Band(-tie,tie,y,z,-knot,knot,top,depth,accent,Fabric,.004f);
            }
            Row(.17f,.142f,.006f,.005f,.3f,.161f,.057f,scarf?.042f:.027f);
            Row(.3f,.161f,.057f,scarf?.042f:.027f,.4f,.159f,.088f,scarf?.04f:.021f);
            Row(.4f,.159f,.088f,scarf?.04f:.021f,.471f,.135f,.081f,.017f);
            Row(.471f,.135f,.081f,.017f,.515f,.111f,.055f,.028f);
            for(int s=-1;s<=1;s+=2)
            {
                void Fold(float x1,float x2,float y,float z,float x3,float x4,float top,float depth,int col,int finish=Wool)
                {
                    if(s==1) Band(x1,x2,y,z,x3,x4,top,depth,col,finish,.008f);
                    else Band(-x2,-x1,y,z,-x4,-x3,top,depth,col,finish,.008f);
                }
                Fold(0,.011f,.164f,.137f,.049f,.099f,.3f,.16f,0xe4e3e4);
                Fold(.049f,.099f,.3f,.16f,.078f,.15f,.4f,.157f,0xe4e3e4);
                Fold(.078f,.15f,.4f,.157f,.09f,.101f,.433f,.15f,0xe4e3e4);
                Fold(.074f,.085f,.39f,.163f,.073f,.136f,.456f,.147f,White);
                Fold(.073f,.136f,.456f,.147f,.061f,.083f,.505f,.108f,White);
                Fold(.053f,.054f,.412f,.161f,.016f,.085f,.486f,.135f,0xfdf7e9,Fabric);
                Fold(.016f,.085f,.486f,.135f,.035f,.065f,.53f,.087f,0xfdf7e9,Fabric);
                g.Box(s*.11f,.082f,.111f,.101f,.017f,.012f,0xc6c2be,Wool,yaw:s*29,roll:s*6);
                g.Box(s*.11f,.088f,.112f,.098f,.005f,.012f,White,Wool,yaw:s*29,roll:s*6);
            }
            for(int i=0;i<3;i++)g.Oval(.006f,.152f-.091f*i,.134f+i*.006f,.009f,.01f,.005f,Buttons);
            if(scarf)
            {
                g.Oval(0,.51f,.049f,.103f,.044f,.079f,accent,Fabric,14);
                g.Box(-.018f,.449f,.165f,.066f,.101f,.014f,accent,Fabric,pitch:-12,roll:-22);
            }
            else
            {
                g.Box(-.126f,.336f,.127f,.079f,.009f,.017f,0xcecac1,Wool,yaw:-32);
                g.Box(-.132f,.349f,.129f,.042f,.017f,.01f,0xe7e1d5,Fabric,yaw:-32,roll:9);
            }

        }

        static void Arm(Geometry g,int s,int skin)
        {
            Cut(g,White,Wool,new(.053f,.02f,.021f),new(.026f,.052f,.051f),
                new(-.006f,.056f,.061f),new(-.054f,.055f,.062f),
                new(-.216f,.048f,.054f),new(-.236f,.05f,.055f),new(-.241f,.038f,.039f));
            for(int i=0;i<3;i++)g.Oval(s*.048f,-.222f+i*.018f,-.014f,.004f,.006f,.006f,Buttons);
            g.Rod(new(0,-.259f,0),new(0,-.227f,0),.043f,0xf7eee0,Fabric,14);
            Cut(g,skin,Cabin,new(-.233f,.03f,.037f),new(-.276f,.027f,.039f),
                new(-.321f,.022f,.043f),new(-.351f,.018f,.04f),new(-.374f,.013f,.037f),new(-.383f,.004f,.022f));
            g.Oval(-s*.018f,-.306f,.025f,.016f,.034f,.019f,skin,Cabin,10);
            g.Rod(new(-s*.013f,-.281f,.034f),new(-s*.027f,-.334f,.049f),.013f,skin,Cabin,8,.009f);
            for(int i=0;i<4;i++)
            {
                float z=.032f-.019f*i,tip=-.393f+Mathf.Abs(i-1)*.007f;
                g.Rod(new(0,-.314f,z),new(-s*.007f,-.363f,z),.011f,skin,Cabin,8,.01f);
                g.Rod(new(-s*.007f,-.363f,z),new(-s*.017f,tip,z+.001f),.01f,skin,Cabin,8,.008f);
                g.Oval(-s*.017f,tip,z+.001f,.008f,.007f,.008f,skin,Cabin);
            }
        }
    }
}
