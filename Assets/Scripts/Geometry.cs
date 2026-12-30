using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shiosai
{
    // Bake small architectural details into a single mesh per moving part or city block.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class Geometry
    {
        public const int Lamp = 1, Window = 2, Metal = 3, Leaf = 4, Water = 5, Stone = 6, Fabric = 7, Cabin = 8;
        public const int Ink = 0x1b303a, White = 0xf7f3e7, Teal = 0x007c83, Coral = 0xf06942,
                         Dark = 0x233d4e, Chrome = 0xb5c0bd, Glass = 0x446579, Yellow = 0xffbd32;
        readonly List<Vector3> positions = new();
        protected List<Vector2> uv;
        protected Material material, glazing;
        readonly List<Vector3> normals = new();
        readonly List<Color32> colours = new();
        readonly List<int> triangles = new();
        public static Material Surface, Pane;
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static PassengerTailor Tailor;
        public static TMP_FontAsset Signs;
        public static Color32 Paint(int c, int finish = 255) => new((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)finish);
        public static Transform Root(string name, Transform parent = null, Vector3 position = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        public static TextMeshPro Label(Transform parent, string text, float x,float y,float z,
            float height, int colour = White, float yaw = 0, float width = 4)
        {
            var t = Root(text, parent,new(x,y,z));
            t.localRotation = Quaternion.Euler(0,yaw,0);
            var label = t.gameObject.AddComponent<TextMeshPro>();
            label.font = Signs;
            label.fontSize = height * 10;
            label.rectTransform.sizeDelta = new(width, height*1.6f);
            label.color = Paint(colour);
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.richText = false;
            label.text = text;
            label.renderer.shadowCastingMode = ShadowCastingMode.Off;
            return label;
        }

        public Transform Bake(string name, Transform parent, Vector3 origin = default, bool glass = false)
        {
            Transform t = Root(name,parent,origin);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = FinishMesh(name);
            t.gameObject.AddComponent<GeneratedMesh>();
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = glass ? glazing ?? Pane : material ?? Surface;
            r.lightProbeUsage = LightProbeUsage.Off;
            if (glass) r.shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }

        internal Mesh FinishMesh(string name,int[] overlay=null)
        {
            var mesh = new Mesh { name = name };
            if (positions.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetColors(colours);
            if(uv!=null){ mesh.SetUVs(0,uv); uv.Clear(); }
            if(groom!=null){ mesh.SetUVs(1,groom); groom=null; }
            mesh.SetTriangles(triangles,0);
            if(overlay!=null)
            {
                mesh.subMeshCount=2;
                mesh.SetTriangles(overlay,1);
            }
            mesh.UploadMeshData(true);
            positions.Clear(); normals.Clear(); colours.Clear(); triangles.Clear();
            return mesh;
        }

        public void SoftFace(Vector3 a,Vector3 b,Vector3 c,Vector3 d,
            Vector3 na,Vector3 nb,Vector3 nc,Vector3 nd,int col,int finish=0)
        {
            int i=positions.Count;
            Face(a,b,c,d,col,finish);
            normals[i]=na;normals[i+1]=nb;normals[i+2]=nc;normals[i+3]=nd;
        }

        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int col, int finish = 0)
        {
            int i = positions.Count;
            var n = Vector3.Cross(b-a,c-a).normalized;
            var color = Paint(col,finish);
            if(uv!=null)
            {
                uv.Add(Vector2.zero); uv.Add(Vector2.up);
                uv.Add(Vector2.one); uv.Add(Vector2.right);
            }
            positions.Add(a); positions.Add(b); positions.Add(c); positions.Add(d);
            for(int j=0;j<4;j++) { normals.Add(n); colours.Add(color); }
            triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
            triangles.Add(i); triangles.Add(i+2); triangles.Add(i+3);
        }

        public void Box(float x,float y,float z,float w,float h,float d,int col,int finish = 0,
                        float pitch = 0, float yaw = 0, float roll = 0)
        {
            var center = new Vector3(x,y,z);
            var r = Quaternion.Euler(pitch,yaw,roll);
            Vector3 u = r*Vector3.right*(w*.5f), v = r*Vector3.up*(h*.5f), f = r*Vector3.forward*(d*.5f);
            Vector3 a=center-u-v-f, b=center-u+v-f, c=center+u+v-f, e=center+u-v-f;
            Vector3 g=a+2*f, k=b+2*f, l=c+2*f, m=e+2*f;
            Face(a,b,c,e,col,finish); Face(m,l,k,g,col,finish);
            Face(g,k,b,a,col,finish); Face(e,c,l,m,col,finish);
            Face(b,k,l,c,col,finish); Face(g,a,e,m,col,finish);
        }

        public void Rod(Vector3 a, Vector3 b, float radius, int col, int finish = 0, int sides = 8, float end = -1)
        {
            var dir = (b-a).normalized;
            var u = Vector3.Cross(dir, Mathf.Abs(dir.y) < .9f ? Vector3.up : Vector3.right).normalized;
            var v = Vector3.Cross(dir,u);
            if (end < 0) end = radius;
            var p = u;
            for (int i=1;i<=sides;i++)
            {
                float phi = i * (2*Mathf.PI/sides);
                var q = u * Mathf.Cos(phi) + v * Mathf.Sin(phi);
                Face(a+p*radius,a+q*radius,b+q*end,b+p*end,col,finish);
                Face(b,b+p*end,b+q*end,b,col,finish);
                Face(a,a+q*radius,a+p*radius,a,col,finish);
                p = q;
            }
        }

        public void Oval(float x,float y,float z,float w,float h,float d,int col,int finish = 0,int steps = 8)
        {
            Vector3 Point(float angle,float lat)
            {
                float r = Mathf.Cos(lat);
                return new(x+w*r*Mathf.Sin(angle),y+h*Mathf.Sin(lat),z+d*r*Mathf.Cos(angle));
            }
            for(int j=-2;j<2;j++)
            for(int i=0;i<steps;i++)
            {
                float q=i*Mathf.PI*2/steps, q2=(i+1)*Mathf.PI*2/steps;
                float p=j*Mathf.PI*.2499f, p2=(j+1)*Mathf.PI*.2499f;
                Face(Point(q,p),Point(q2,p),Point(q2,p2),Point(q,p2),col,finish);
            }
        }
    }
}
