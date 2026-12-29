using UnityEngine;

namespace Shiosai
{
    // A local irradiance map for each room. The whole interchange moves and turns
    // relative to the train, so world-space light probes would slide across it.
    public sealed class OtemachiLighting
    {
        readonly int width,height;
        readonly float scale,x0,z0;
        readonly Color32[] pixels;
        public Vector4 Bounds=>new(x0,z0,scale/width,scale/height);

        public OtemachiLighting(float left,float bottom,float span,float length,float samplesPerMetre)
        {
            x0=left;
            z0=bottom;
            scale=samplesPerMetre;
            width=Mathf.CeilToInt(span*scale);
            height=Mathf.CeilToInt(length*scale);
            pixels=new Color32[width*height];
        }

        // R stores combined illuminance. G and B accumulate the horizontal
        // direction of incident light, biased by R/2 so unlit cells are black.
        // A isolates the nearest tube for the ceiling wash and floor highlight.
        public void Add(float x,float z,float length,bool east,float clearance)
        {
            float half=length*.5f;
            float spread=Mathf.Clamp(clearance*.71f,1.4f,2.7f);
            float inv=1/(spread*spread);
            float power=78*Mathf.Clamp(3.15f/clearance,.76f,1.2f);
            const float reach=6;
            float ex=reach+(east?half:0),ez=reach+(east?0:half);
            int i0=Mathf.Max(0,Mathf.FloorToInt((x-ex-x0)*scale));
            int i1=Mathf.Min(width,Mathf.CeilToInt((x+ex-x0)*scale));
            int j0=Mathf.Max(0,Mathf.FloorToInt((z-ez-z0)*scale));
            int j1=Mathf.Min(height,Mathf.CeilToInt((z+ez-z0)*scale));
            for(int j=j0;j<j1;j++)
            {
                float dz=z-(z0+(j+.5f)/scale);
                float endZ=east?dz:dz-Mathf.Clamp(dz,-half,half);
                for(int i=i0;i<i1;i++)
                {
                    float dx=x-(x0+(i+.5f)/scale);
                    float endX=east?dx-Mathf.Clamp(dx,-half,half):dx;
                    float gap=endX*endX+endZ*endZ;
                    if(gap>=reach*reach)continue;
                    // A softened line source, fading continuously at the boundary.
                    float r2=.55f*gap+.45f*(dx*dx+dz*dz);
                    float k=(1-gap/(reach*reach))/(1+inv*r2);
                    int index=j*width+i;
                    var p=pixels[index];
                    int energy=Mathf.Min(255-p.r,(int)(power*k*k+.5f));
                    float weight=energy*.5f;
                    float scaleDir=1/Mathf.Sqrt(spread*spread+r2);
                    p.r+=(byte)energy;
                    p.g+=(byte)(weight*(1+(.55f*endX+.45f*dx)*scaleDir)+.5f);
                    p.b+=(byte)(weight*(1+(.55f*endZ+.45f*dz)*scaleDir)+.5f);
                    p.a=(byte)Mathf.Max(p.a,(int)(255/(1+gap*8)));
                    pixels[index]=p;
                }
            }
        }

        public Color32 Sample(float x,float z)
        {
            int i=Mathf.FloorToInt((x-x0)*scale),j=Mathf.FloorToInt((z-z0)*scale);
            return i<0 || j<0 || i>=width || j>=height?default:pixels[j*width+i];
        }

        internal Texture2D Apply(Transform room,OtemachiPlan.Deck platform=null)
        {
            var field=new Texture2D(width,height,TextureFormat.RGBA32,true,true){
                name="Fluorescent light",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
            };
            field.SetPixelData(pixels,0);
            field.Apply(true,true);
            var renderer=room.GetComponent<MeshRenderer>();
            var block=new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetTexture("_TubeMap",field);
            block.SetVector("_TubeRect",Bounds);
            if(platform!=null)
                block.SetVector("_PlatformSection",new(platform.Width*.5f,platform.Height,platform.Half,
                    platform.Pair?platform.Direction:0));
            renderer.SetPropertyBlock(block);
            return field;
        }
    }
}
