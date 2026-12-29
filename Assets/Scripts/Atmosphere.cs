using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Shiosai.Geometry;

namespace Shiosai
{
    public sealed class Atmosphere
    {
        readonly Light sun;
        readonly Bloom glow;
        readonly ColorAdjustments grade;
        readonly WhiteBalance balance;
        readonly FilmGrain grain;
        readonly DepthOfField lens;
        public float FocusDistance=>lens.active?lens.focusDistance.value:0;

        // Unity's Bokeh pass takes millimetres for the lens, metres for
        // focus distance and a vertical field of view from Cinemachine.
        // Use a 24 mm film height, including the temporary inspection zoom.
        internal void Focus(float metres,float fStop,float verticalAngle)
        {
            lens.active=metres>0;
            if(!lens.active)return;
            lens.focusDistance.value=metres;
            lens.aperture.value=fStop;
            lens.focalLength.value=12/Mathf.Tan(.5f*verticalAngle*Mathf.Deg2Rad);
        }

        public void Configure(VideoSettings settings)
        {
            // Preserve the original neutral rendering for existing saves. The
            // white balance applies only to the 3D view. HUD inks stay legible.
            int film=settings.film;
            grade.postExposure.value=.06f+settings.Exposure;
            grade.contrast.value=film switch {1=>14,2=>11,3=>22,_=>6};
            grade.saturation.value=film switch {1=>9,2=>-7,3=>-100,_=>2};
            balance.temperature.value=film switch {1=>11,2=>-17,_=>0};
            balance.tint.value=film switch {1=>2,2=>5,_=>0};
            grain.active=settings.grain>0;
            grain.type.value=settings.grain==2?FilmGrainLookup.Medium1:FilmGrainLookup.Thin1;
            grain.intensity.value=settings.grain switch {1=>.19f,2=>.38f,_=>0};
            grain.response.value=.71f;
            glow.active=settings.bloom;
            glow.highQualityFiltering.value=settings.detail>=2;
            sun.shadows=settings.shadow switch {0=>LightShadows.None,1=>LightShadows.Hard,_=>LightShadows.Soft};
        }
        readonly ParticleSystem drops;
        readonly Material sky;
        int weather = -1;
        float relativeSpeed;
        public static readonly string[] Skies = {"clear","rain","snow","change"};
        public static readonly string[] Seasons = {"summer","autumn","winter","spring"};
        public static readonly string[] Hours = {"sunset","day","night","dawn"};
        public static readonly float[] Start = {16.98f,11,21,6.4f};
        public int Weather => weather;

        public Atmosphere(Camera camera,Light light, Volume post)
        {
            sun = light;
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = .3f;
            sun.shadowNormalBias = .32f;
            sun.shadowStrength = .94f;
            RenderSettings.sun = sun;
            RenderSettings.skybox = sky = new Material(Resources.Load<Shader>("BaySky"));
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.farClipPlane = 400;
            camera.nearClipPlane = .043f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            post.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            glow=post.profile.Add<Bloom>(true);
            grade=post.profile.Add<ColorAdjustments>(true);
            balance=post.profile.Add<WhiteBalance>(true);
            grain=post.profile.Add<FilmGrain>(true);
            lens=post.profile.Add<DepthOfField>(true);
            lens.mode.value=DepthOfFieldMode.Bokeh;
            lens.bladeCount.value=6;
            lens.bladeCurvature.value=.58f;
            lens.active=false;
            glow.threshold.value=.94f;
            glow.intensity.value=.245f;
            glow.scatter.value=.52f;
            var edge=post.profile.Add<Vignette>(true);
            edge.intensity.value=.17f;
            edge.smoothness.value=.44f;
            drops=Root("Precipitation").gameObject.AddComponent<ParticleSystem>();
            drops.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = drops.main;
            main.maxParticles=4600;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startLifetime=1.78f;
            main.startColor=(Color)Paint(0xe5f5ff);
            var shape=drops.shape;
            shape.shapeType=ParticleSystemShapeType.Box;
            drops.transform.rotation=Quaternion.Euler(90,0,0);
            shape.scale=new(35,38,.12f);
            var renderer=drops.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=new Material(Resources.Load<Shader>("Weather"));
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }

        public void Set(Vector3 eye,float carZ, float hour, int mode,int season, double clock,TokyoTrip train=null)
        {
            Shader.SetGlobalFloat("_CarZ",carZ);
            float phase=(hour-6)*Mathf.PI/12;
            float alt=Mathf.Sin(phase);
            float day=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.17f,.22f,alt));
            float warm=day*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.61f,alt)));
            int now=mode==3 ? (int)(clock/95)%3 : mode;
            float wet=now==0 ? 0 : .83f;
            sun.transform.rotation=Quaternion.Euler(Mathf.Max(7,alt*70),hour>12?-133:57,0);
            sun.intensity=day*(1.33f-.88f*wet);
            sun.color=Color.Lerp(Paint(0xfff3d8),Paint(0xffb277),warm);
            Color haze=Color.Lerp(Paint(0x354862),Color.Lerp(Paint(0xc2e5f5),Paint(0xffbe83),warm),day);
            Color zenith=Color.Lerp(Paint(0x0a1638),Color.Lerp(Paint(0x388ad3),Paint(0x386cb1),warm),day);
            Shader.SetGlobalColor("_Haze",Color.Lerp(haze,Paint(day>.5f?0xbbc4c8:0x3c4955),wet).linear);
            Shader.SetGlobalColor("_Zenith",Color.Lerp(zenith,Paint(day>.5f?0x77818f:0x171c2b),wet).linear);
            Shader.SetGlobalVector("_Solar",-sun.transform.forward);
            Shader.SetGlobalFloat("_Day",day);
            Shader.SetGlobalFloat("_Wet",wet);
            Shader.SetGlobalFloat("_Snow",now==2?1:0);
            Shader.SetGlobalFloat("_Visibility",.0043f+wet*.005f);
            Shader.SetGlobalVector("_Foliage",season switch {
                1 => new Vector4(3.1f,.68f,.36f,1), 2 => new Vector4(.89f,.77f,1.1f,1),
                3 => new Vector4(4.8f,1.68f,5.4f,1), _ => Vector4.one });
            if(now!=weather)
            {
                weather=now;
                drops.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=drops.main;
                main.startSpeed=now==1?13:3;
                main.startSize=now==1 ? .023f : .071f;
                main.startLifetime=now==1?1.25f:4;
                var emission=drops.emission;
                emission.rateOverTime=now==1?3600:1100;
                var r=drops.GetComponent<ParticleSystemRenderer>();
                r.renderMode=now==1?ParticleSystemRenderMode.Stretch:ParticleSystemRenderMode.Billboard;
                r.velocityScale=.015f;
                if(now!=0)drops.Play();
            }
            Shader.SetGlobalFloat("_TokyoRain",train!=null?1:0);
            float speed=train is {Riding:true}?train.Speed*train.Direction:0;
            if(speed!=relativeSpeed)
            {
                relativeSpeed=speed;
                var velocity=drops.velocityOverLifetime;
                velocity.space=ParticleSystemSimulationSpace.World;
                velocity.z=-speed;
                velocity.enabled=speed!=0;
            }
            // Centre the falling sheet on the eye when the drops reach it.
            // At full speed snow drifts much further than rain before arrival.
            float offset=speed*8/(now==2?3:13);
            drops.transform.position=eye+new Vector3(0,8,offset);
        }
    }
}
