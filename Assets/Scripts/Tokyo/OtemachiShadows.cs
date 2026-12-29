using UnityEngine;

namespace Shiosai
{
    // Generate one local occlusion mask per floor while assembling the station.
    // A moving train origin and a mirrored camera both sample the same footprints.
    internal sealed class OtemachiShadows
    {
        readonly float left,bottom,scale;
        readonly int width,height;
        readonly byte[] mask;
        public OtemachiShadows(float x,float z,float w,float length,float resolution)
        {
            left=x;bottom=z;scale=resolution;
            width=Mathf.CeilToInt(w*scale);
            height=Mathf.CeilToInt(length*scale);
            mask=new byte[width*height];
            System.Array.Fill(mask,(byte)255);
        }

        public void Column(float x,float z,float radius)
        {
            // A short dense core at the base plate and a softer, circular
            // footprint from the light arriving from both rows of tubes.
            Contact(x,z,radius,radius,.97f,true);
        }

        public void Contact(float x,float z,float rx,float rz,float intensity=.74f,bool round=false)
        {
            int x0=Mathf.Max(0,Mathf.FloorToInt((x-rx-left-2)*scale));
            int x1=Mathf.Min(width,Mathf.CeilToInt((x+rx-left+2)*scale));
            int z0=Mathf.Max(0,Mathf.FloorToInt((z-rz-bottom-2)*scale));
            int z1=Mathf.Min(height,Mathf.CeilToInt((z+rz-bottom+2)*scale));
            for(int j=z0;j<z1;j++)
            {
                float dz=Mathf.Max(0,Mathf.Abs((j+.5f)/scale+bottom-z)-rz);
                for(int i=x0;i<x1;i++)
                {
                    float dx=Mathf.Max(0,Mathf.Abs((i+.5f)/scale+left-x)-rx);
                    float r=Mathf.Sqrt(dx*dx+dz*dz);
                    int idx=j*width+i;
                    float shade=intensity/(1+r*(5+6*r));
                    if(round)
                    {
                        float a=(i+.5f)/scale+left-x,b=(j+.5f)/scale+bottom-z;
                        float d=Mathf.Max(0,Mathf.Sqrt(a*a+b*b)-rx);
                        shade=intensity*(.66f/(1+d*10)+.34f/(1+d*d*5));
                    }
                    mask[idx]=(byte)Mathf.Min(mask[idx],255*(1-shade));
                }
            }
        }

        public Texture2D Apply(Transform floor)
        {
            var texture=new Texture2D(width,height,TextureFormat.R8,true,true){
                name="Floor occlusion",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
            };
            texture.SetPixelData(mask,0);
            texture.Apply(true,true);
            var block=new MaterialPropertyBlock();
            block.SetTexture("_ContactMap",texture);
            block.SetVector("_ContactRect",new(left,bottom,scale/width,scale/height));
            floor.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            return texture;
        }
    }
}
