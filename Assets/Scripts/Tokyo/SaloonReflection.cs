using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Shiosai.Geometry;

namespace Shiosai
{
    // One offscreen view of the occupied train. Glass and station meshes stay
    // out of this pass, so we can't sample a pane inside its own reflection.
    internal sealed class SaloonReflection
    {
        public const int Layer=28;
        static readonly int Image=Shader.PropertyToID("_SaloonImage");
        static readonly int Side=Shader.PropertyToID("_SaloonSide");
        readonly Transform root;
        readonly Camera view;
        Camera lens;
        RenderTexture target;
        int width;

        public SaloonReflection(Transform root,Camera view)
        {
            this.root=root;
            this.view=view;
            Hide();
        }

        public bool Enabled=>width!=0;
        public void Quality(int level)
        {
            int size=level switch {1=>480,2=>832,3=>1152,_=>0};
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)size=0;
            if(size==width)return;
            Release();
            width=size;
        }

        public void Hide()=>Shader.SetGlobalFloat(Side,0);
        public void Release()
        {
            Hide();
            if(!target)return;
            Shader.SetGlobalTexture(Image,Texture2D.blackTexture);
            if(lens)lens.targetTexture=null;
            target.Release();
            Object.Destroy(target);
            target=null;
        }

        void Allocate()
        {
            if(!lens)
            {
                lens=Root("Carriage glass",root).gameObject.AddComponent<Camera>();
                lens.enabled=false;
                var data=lens.GetUniversalAdditionalCameraData();
                data.requiresColorOption=CameraOverrideOption.Off;
                data.requiresDepthOption=CameraOverrideOption.Off;
                data.renderShadows=false;
                data.renderPostProcessing=false;
            }
            if(target)return;
            target=new RenderTexture(width,width*9/16,24,RenderTextureFormat.DefaultHDR){
                name="Carriage reflection",useMipMap=true,autoGenerateMips=true,
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
            };
        }

        public void Draw(Transform car,Transform passenger)
        {
            Hide();
            if(!Enabled || !car || !car.gameObject.activeInHierarchy)return;
            float bearing=Vector3.Dot(view.transform.forward,car.right);
            // Both panes recede to the edge of the image along the aisle.
            // Fade in a single pass on the side being looked at.
            if(Mathf.Abs(bearing)<.12f)return;
            float side=Mathf.Sign(bearing);
            var inward=car.right*-side;
            var point=car.position-inward*1.4295f;
            var eye=view.transform.position;
            float distance=Vector3.Dot(eye-point,inward);
            if(distance<.09f)return;
            Allocate();

            lens.CopyFrom(view);
            lens.enabled=false;
            lens.targetTexture=target;
            lens.aspect=view.aspect;
            lens.allowMSAA=false;
            lens.cullingMask=1<<Layer;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Color.black;
            lens.farClipPlane=20;
            // Reflect the eye and both viewing axes in this car's pane.
            // Keep the camera right-handed and flip X when sampling. Relying
            // on GL.invertCulling here can show the inside of passenger heads
            // with Metal and URP. The car rotates on the Sōbu curve.
            var look=Quaternion.LookRotation(Vector3.Reflect(view.transform.forward,inward),
                Vector3.Reflect(view.transform.up,inward));
            lens.transform.SetPositionAndRotation(eye-2*distance*inward,look);
            lens.ResetWorldToCameraMatrix();
            lens.ResetProjectionMatrix();
            var matrix=lens.worldToCameraMatrix;
            var n=matrix.MultiplyVector(inward).normalized;
            // Clip both the glazing and the slightly inset sliding door leaves.
            var p=matrix.MultiplyPoint(point+inward*.128f);
            lens.projectionMatrix=lens.CalculateObliqueMatrix(new(n.x,n.y,n.z,-Vector3.Dot(p,n)));
            bool hidden=passenger && !passenger.gameObject.activeSelf;
            try
            {
                if(hidden)passenger.gameObject.SetActive(true);
                lens.Render();
            }
            finally
            {
                if(hidden)passenger.gameObject.SetActive(false);
            }
            Shader.SetGlobalTexture(Image,target);
            Shader.SetGlobalFloat(Side,side*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.53f,Mathf.Abs(bearing))));
        }
    }
}
