using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Shiosai
{
    [Serializable]
    public struct VideoSettings
    {
        public int detail,scale,aa,shadow,reflections,frameRate;
        public bool bloom;
        // Zero is the existing camera profile, including graphics saves from 0.4.0.
        public int angleStep,motionReduction,exposureStep,film,grain;
        public int FieldOfView=>66+angleStep*4;
        public float Motion=>1-motionReduction*.5f;
        public float Exposure=>exposureStep*.1f;
        public static readonly int[] Percent={67,80,90,100,110,125,150};
        public static readonly int[] Rates={30,60,90,120,144,-1,0};

        public static VideoSettings Preset(int level,int rate=1)
        {
            level=Mathf.Clamp(level,0,3);
            return new VideoSettings {
                detail=level,scale=level switch {0=>1,3=>5,_=>3},
                aa=level switch {0=>1,1=>2,2=>3,_=>4},
                shadow=level,reflections=level,bloom=level>0,
                frameRate=Mathf.Clamp(rate,0,Rates.Length-1)
            };
        }
        public VideoSettings WithQuality(int level)
        {
            var result=Preset(level,frameRate);
            result.angleStep=angleStep;
            result.motionReduction=motionReduction;
            result.exposureStep=exposureStep;
            result.film=film;
            result.grain=grain;
            return result;
        }

        public int Quality=>Equals(WithQuality(detail))?detail:-1;
        public bool Valid=>detail is >=0 and <=3 && scale>=0 && scale<Percent.Length &&
            aa is >=0 and <=4 && shadow is >=0 and <=3 && reflections is >=0 and <=3 &&
            frameRate>=0 && frameRate<Rates.Length && angleStep is >=-4 and <=5 &&
            motionReduction is >=0 and <=2 && exposureStep is >=-8 and <=8 &&
            film is >=0 and <=3 && grain is >=0 and <=2;

        public static VideoSettings Decode(string data)
        {
            if(!string.IsNullOrEmpty(data)&&data.Length<=384 && data.Contains("\"frameRate\"") && data.Contains("\"detail\""))
            {
                try
                {
                    var settings=JsonUtility.FromJson<VideoSettings>(data);
                    if(settings.Valid)return settings;
                }
                catch(ArgumentException){}
            }
            return Preset(2);
        }
    }

    public sealed partial class Journey
    {
        const string VideoKey="Graphics.v1";
        RenderPipelineAsset originalPipeline;
        UniversalRenderPipelineAsset pipeline;
        AnisotropicFiltering originalFilter;
        int oldFrameLimit,oldSync;
        VideoSettings savedVideo,preview;
        bool dirtyVideo;
        float avgFrameTime;
        public VideoSettings Video {get;private set;}

        void InitVideo()
        {
            oldFrameLimit=Application.targetFrameRate;
            oldSync=QualitySettings.vSyncCount;
            originalPipeline=QualitySettings.renderPipeline;
            originalFilter=QualitySettings.anisotropicFiltering;
            if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset source &&
               SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
            {
                // Keep the imported project asset unchanged across Play Mode,
                // successive scene loads and simultaneous local clients.
                pipeline=Instantiate(source);
                pipeline.hideFlags=HideFlags.DontSave;
                QualitySettings.renderPipeline=pipeline;
            }
            savedVideo=VideoSettings.Decode(PlayerPrefs.GetString(VideoKey));
            ApplyVideo(savedVideo);
        }

        void DisposeVideo()
        {
            if(displayDeadline>0)RevertDisplay();
            if(pipeline)
            {
                if(QualitySettings.renderPipeline==pipeline)QualitySettings.renderPipeline=originalPipeline;
                Destroy(pipeline);
            }
            QualitySettings.anisotropicFiltering=originalFilter;
            QualitySettings.vSyncCount=oldSync;
            Application.targetFrameRate=oldFrameLimit;
            Shader.SetGlobalFloat("_ShowaDetail",0);
        }

        public void ApplyVideo(VideoSettings s)
        {
            if(!s.Valid)return;
            Video=s;
            if(pipeline)
            {
                pipeline.renderScale=VideoSettings.Percent[s.scale]*.01f;
                pipeline.msaaSampleCount=s.aa switch {2=>2,3 or 4=>4,_=>1};
                pipeline.shadowDistance=s.shadow switch {0=>0,1=>36,2=>65,_=>100};
                pipeline.mainLightShadowmapResolution=s.shadow switch {0 or 1=>1024,2=>2048,_=>4096};
                pipeline.shadowCascadeCount=s.shadow<2?2:4;
            }
            var cam=View.GetUniversalAdditionalCameraData();
            cam.antialiasing=s.aa switch {
                1=>AntialiasingMode.FastApproximateAntialiasing,
                4=>AntialiasingMode.SubpixelMorphologicalAntiAliasing,
                _=>AntialiasingMode.None
            };
            cam.antialiasingQuality=AntialiasingQuality.High;
            cam.renderShadows=s.shadow>0;
            QualitySettings.anisotropicFiltering=s.detail<2?AnisotropicFiltering.Enable:AnisotropicFiltering.ForceEnable;
            int fps=VideoSettings.Rates[s.frameRate];
            QualitySettings.vSyncCount=fps==0?1:0;
            Application.targetFrameRate=fps==0?-1:fps;
            sky.Configure(s);
            city.ReflectionQuality(s.reflections);
            Shader.SetGlobalFloat("_ShowaDetail",s.detail);
        }
    }
}
