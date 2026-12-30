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
        // Centre of a 90 degree bend in either direction. The arc
        // starts 103 mm either side of the hinge, so its midpoint moves
        // 103 / 4 mm on each axis. The cuff follows the full swing.
        [TestCase(9,-.065f,"_Elbow",0f)]
        [TestCase(9,-.265f,"_Elbow",25.75f)]
        [TestCase(9,-.465f,"_Elbow",200f)]
        // A thumb 63 mm from the saddle sweeps through .315 rad.
        // The pads rotate around the grip. The covered wrist stays put.
        [TestCase(8,-.38f,"_Flexion",20f)]
        [TestCase(8,-.24f,"_Flexion",0f)]
        [TestCase(8,-.349f,"_OpenHand",18.54f)]
        [TestCase(8,-.315f,"_OpenHand",6.81f)]
        [TestCase(8,-.28f,"_OpenHand",0f)]
        [TestCase(40,-.075f,"_Locks",6.74f)]
        [TestCase(47,.25f,"_Hem",7f)]
        [TestCase(47,.36f,"_Drape",6f)]
        [TestCase(47,.35f,"_Drape",11f)]
        [TestCase(47,.49f,"_Drape",0f)]
        [TestCase(40,.13f,"_Locks",0f)]
        [TestCase(47,.49f,"_Hem",0f)]
        [TestCase(46,.25f,"_Hem",0f)]
        [TestCase(43,-.075f,"_Locks",0f)]
        [TestCase(43,.036f,"brow",3f)]
        [TestCase(43,.036f,"opposite",.8f)]
        [TestCase(43,-.075f,"jaw",-1.68f)]
        [TestCase(43,-.108f,"jaw",0f)]
        public void MeasuredMovementMatchesThePoseInColourAndDepthNormals(int finish,float height,string driver,float millimetres)
        {
            const int size=160;
            var swatch=new Mesh();
            var colour=new Color32(170,120,79,(byte)finish);
            // Use a smaller patch over the curved crook. The inner
            // fibres compress, shifting a broad patch's centroid.
            bool elbow=driver=="_Elbow";
            float width=elbow?.005f:.01f,half=elbow?.0025f:.004f;
            // Rotate a face patch into the measuring axis. It must be
            // in front of the ear plane for the face controls to apply.
            bool face=driver is "brow" or "opposite" or "jaw";
            float x=driver=="opposite"?-.031f:.031f;
            if(face){width=.003f;half=.0012f;}
            float range=face?.012f:elbow?.02f:.04f;
            swatch.vertices=new[]{new Vector3(-width,height-half,0),new Vector3(-width,height+half,0),
                new Vector3(width,height+half,0),new Vector3(width,height-half,0)};
            if(face)
            {
                var patch=swatch.vertices;
                for(int j=0;j<patch.Length;j++)patch[j]+=new Vector3(x,0,.085f);
                swatch.vertices=patch;
            }
            swatch.normals=new[]{Vector3.back,Vector3.back,Vector3.back,Vector3.back};
            swatch.colors32=new[]{colour,colour,colour,colour};
            var root=height>.09f?Vector2.up:Vector2.down*.08f;
            if(driver=="_Drape")root=new Vector2(.5f,height>.4f?532:height>.355f?200:400);
            if(finish==8)root=new Vector2(5,height<-.33f?1:height<-.30f?.83f:0);
            swatch.uv=new[]{root,root,root,root};
            swatch.triangles=new[]{0,1,2,0,2,3,2,1,0,3,2,0};
            var material=new Material(Resources.Load<Shader>("Showa/Passenger"));
            var previous=RenderTexture.active;
            var target=RenderTexture.GetTemporary(size,size,24,RenderTextureFormat.ARGB32);
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            using var cmd=new CommandBuffer();
            float Centre(float amount,int pass)
            {
                float dx=0,dy=0;
                if(elbow)
                {
                    Quaternion turn=Quaternion.AngleAxis(amount*90,Vector3.forward);
                    material.SetVector(driver,new Vector4(turn.x,turn.y,turn.z,turn.w));
                    // Recenter the test window over the expected
                    // position. Counted pixels still have to land there.
                    dx=amount*millimetres*.001f;
                    dy=Mathf.Abs(dx);
                }
                else if(driver=="_Flexion")
                {
                    var turn=Quaternion.AngleAxis(amount*30,Vector3.forward);
                    material.SetVector(driver,new Vector4(turn.x,turn.y,turn.z,turn.w));
                }
                else if(face)material.SetVector("_Locks",driver=="jaw"?
                    new Vector4(0,0,0,amount):new Vector4(0,0,amount,0));
                else if(driver=="_OpenHand")material.SetFloat(driver,amount);
                else material.SetVector(driver,new Vector4(amount,0,0,amount));
                cmd.Clear();
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(true,true,Color.magenta);
                var projection=Matrix4x4.Ortho(-range,range,-range,range,.01f,2);
                cmd.SetViewProjectionMatrices(Matrix4x4.identity,GL.GetGPUProjectionMatrix(projection,true));
                var transform=face?Matrix4x4.TRS(new(-height,x,-1),Quaternion.Euler(0,0,-90),Vector3.one)
                    :Matrix4x4.Translate(new(-dx,-height-dy,-1));
                cmd.DrawMesh(swatch,transform,material,0,pass);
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
                return 2000*range/size*total/n+1000*dx;
            }
            try
            {
                foreach(int pass in new[]{0,material.FindPass("DepthNormals")})
                {
                    Assert.That(pass,Is.GreaterThanOrEqualTo(0));
                    float idle=Centre(0,pass);
                    Assert.That(Centre(1,pass)-idle,Is.EqualTo(millimetres).Within(.4f),$"pass {pass}");
                    if(driver!="_OpenHand" && !face)Assert.That(Centre(-1,pass)-idle,Is.EqualTo(-millimetres).Within(.4f),$"pass {pass}");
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
