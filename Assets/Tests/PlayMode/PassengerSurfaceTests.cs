using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shiosai.Tests
{
    public sealed class PassengerSurfaceTests
    {
        // Draw a known swatch through the actual vertex program. Reading
        // a property block alone would miss a material byte being compared
        // to a normalized colour channel, even with a correct pose.
        [TestCase(8,-.365f,"_OpenHand",18f)]
        [TestCase(8,-.28f,"_OpenHand",0f)]
        [TestCase(40,-.075f,"_Locks",6.74f)]
        [TestCase(47,.25f,"_Hem",7f)]
        [TestCase(40,.13f,"_Locks",0f)]
        [TestCase(47,.49f,"_Hem",0f)]
        [TestCase(46,.25f,"_Hem",0f)]
        [TestCase(43,-.075f,"_Locks",0f)]
        public void FreeEndsMoveAndRootsAndSkinStayStill(int finish,float height,string driver,float millimetres)
        {
            const int size=160;
            var swatch=new Mesh();
            var colour=new Color32(170,120,79,(byte)finish);
            swatch.vertices=new[]{new Vector3(-.01f,height-.004f,0),new Vector3(-.01f,height+.004f,0),
                new Vector3(.01f,height+.004f,0),new Vector3(.01f,height-.004f,0)};
            swatch.normals=new[]{Vector3.back,Vector3.back,Vector3.back,Vector3.back};
            swatch.colors32=new[]{colour,colour,colour,colour};
            var root=height>.09f?Vector2.up:Vector2.down*.08f;
            if(finish==8)root=new Vector2(5,0);
            swatch.uv=new[]{root,root,root,root};
            swatch.triangles=new[]{0,1,2,0,2,3,2,1,0,3,2,0};
            var material=new Material(Resources.Load<Shader>("Showa/Passenger"));
            var previous=RenderTexture.active;
            var target=RenderTexture.GetTemporary(size,size,24,RenderTextureFormat.ARGB32);
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            using var cmd=new CommandBuffer();
            float Centre(float amount,int pass)
            {
                if(driver=="_OpenHand")material.SetFloat(driver,amount);
                else material.SetVector(driver,new Vector4(amount,0,0,amount));
                cmd.Clear();
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(true,true,Color.magenta);
                var projection=Matrix4x4.Ortho(-.04f,.04f,-.04f,.04f,.01f,2);
                cmd.SetViewProjectionMatrices(Matrix4x4.identity,GL.GetGPUProjectionMatrix(projection,true));
                cmd.DrawMesh(swatch,Matrix4x4.Translate(new(0,-height,-1)),material,0,pass);
                Graphics.ExecuteCommandBuffer(cmd);
                RenderTexture.active=target;
                texture.ReadPixels(new Rect(0,0,size,size),0,0,false);
                int n=0,total=0;
                var pixels=texture.GetPixels32();
                for(int i=0;i<pixels.Length;i++)
                {
                    var p=pixels[i];
                    if(p.r>250 && p.g<5 && p.b>250)continue;
                    n++;total+=i%size;
                }
                Assert.That(n,Is.InRange(420,830),"Visible test surface");
                return .5f*total/n;
            }
            try
            {
                foreach(int pass in new[]{0,material.FindPass("DepthNormals")})
                {
                    Assert.That(pass,Is.GreaterThanOrEqualTo(0));
                    float idle=Centre(0,pass);
                    Assert.That(Centre(1,pass)-idle,Is.EqualTo(millimetres).Within(.4f),$"pass {pass}");
                    if(driver!="_OpenHand")Assert.That(Centre(-1,pass)-idle,Is.EqualTo(-millimetres).Within(.4f),$"pass {pass}");
                }
            }
            finally
            {
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(texture);
                Object.Destroy(material);
                Object.Destroy(swatch);
            }
        }
    }
}
