using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Shiosai.Geometry;

namespace Shiosai
{
    // Isolate the fitting room from the railway and the reflection camera.
    // Only open it while editing. No audio sources, network peers or gameplay
    // cameras are attached to the preview scene.
    internal sealed class PassengerStudio
    {
        public const int Layer=29;
        public readonly RenderTexture Picture,Profiles;
        readonly Transform room;
        readonly Commuter passenger;
        readonly Camera atlas,lens;
        readonly Transform bench,headAnchor;
        readonly int opened;
        const float Floor=2048;
        const float Span=.347f;
        public PassengerStudio(Transform parent,int style,int jacket)
        {
            room=Root("Passenger studio",parent);
            opened=Time.frameCount;
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
            Picture=Target("Passenger portrait",756,1008);
            Profiles=Target("Face strip",1152,192);
            lens=Lens(Picture);
            atlas=Lens(Profiles);
            atlas.orthographicSize=Span*.5f;
            atlas.transform.position=new(0,Floor+5,3);
            passenger=new Commuter(room,jacket,style,true);
            headAnchor=passenger.Body.Find("Hips/Jacket/Head");
            var g=new ShowaMesh(Tailor.Cloth);
            var props=Tailor.Dye;
            props.SetFloat("_Studio",1);
            Transform Prop(string name)
            {
                var obj=g.Bake(name,room,new(0,Floor,0));
                obj.gameObject.layer=Layer;
                var renderer=obj.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.SetPropertyBlock(props);
                return obj;
            }
            g.Face(new(-3,-2,-1),new(3,-2,-1),new(3,3,-1),new(-3,3,-1),White,25);
            Prop("Backdrop");
            g.Box(0,.235f,.036f,.592f,.358f,.391f,0x5f5d54);
            g.Box(0,.072f,.036f,.598f,.099f,.397f,0x303637);
            g.Box(0,.4f,.066f,.622f,.114f,.459f,0x862e25,Fabric);
            g.Box(0,.319f,.066f,.635f,.042f,.458f,0xc3b392,Metal);
            g.Box(0,.687f,-.194f,.622f,.512f,.094f,0x812b21,Fabric,pitch:-6);
            for(int i=-1;i<=1;i+=2)
            {
                g.Box(i*.306f,.681f,-.196f,.015f,.5f,.101f,0xab8f79,Metal,pitch:-6);
                g.Box(i*.306f,.401f,.063f,.015f,.106f,.467f,0xab8f79,Metal);
            }
            bench=Prop("Bench");
            for(int i=0;i<PassengerTailor.Styles;i++)
            {
                var head=new Commuter(room,0x4e6068,i,true);
                head.Pose(new((2.5f-i)*Span,Floor+5,0),0,false,false);
                head.Body.localScale=Vector3.one;
                head.Body.position+=Vector3.up*(Floor+5.003f-head.Body.Find("Hips/Jacket/Head").position.y);
            }
        }
        static RenderTexture Target(string label,int width,int height)
        {
            var format=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)?
                RenderTextureFormat.ARGBHalf:RenderTextureFormat.ARGB32;
            var t=new RenderTexture(width,height,24,format,RenderTextureReadWrite.Linear){
                name=label,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
            };
            t.Create();
            return t;
        }
        Camera Lens(RenderTexture frame)
        {
            var c=Root(frame.name,room).gameObject.AddComponent<Camera>();
            c.targetTexture=frame;
            c.orthographic=true;
            c.aspect=(float)frame.width/frame.height;
            c.nearClipPlane=.1f;
            c.farClipPlane=6;
            c.depth=-10;
            c.cullingMask=1<<Layer;
            c.clearFlags=CameraClearFlags.SolidColor;
            c.backgroundColor=((Color)Paint(0x4b6264)).linear;
            c.transform.rotation=Quaternion.Euler(0,180,0);
            var data=c.GetUniversalAdditionalCameraData();
            data.renderShadows=false;
            data.renderPostProcessing=false;
            data.requiresColorOption=CameraOverrideOption.Off;
            data.requiresDepthOption=CameraOverrideOption.Off;
            return c;
        }
        public void Update(int style,int jacket,int pose,bool close,float angle)
        {
            if(!lens)return;
            atlas.enabled=Time.frameCount<=opened+2;
            passenger.Dress(jacket,style);
            bool seated=pose==3;
            var root=new Vector3(0,Floor,0);
            bench.gameObject.SetActive(seated);
            bench.localRotation=Quaternion.Euler(0,angle,0);
            passenger.Pose(root,angle,seated,pose==1,pose==2);
            lens.orthographicSize=close?.326f:seated?.777f:.976f;
            var aim=close?headAnchor.position-Vector3.up*.101f:root+Vector3.up*(seated?.67f:.849f);
            if(!close && seated)aim+=passenger.Body.forward*.2f;
            lens.transform.position=aim+Vector3.forward*3;
        }
        public void Dispose()
        {
            room.gameObject.SetActive(false);
            if(lens)lens.targetTexture=null;
            if(atlas)atlas.targetTexture=null;
            if(Picture)Object.Destroy(Picture);
            if(Profiles)Object.Destroy(Profiles);
            Object.Destroy(room.gameObject);
        }
    }
}
