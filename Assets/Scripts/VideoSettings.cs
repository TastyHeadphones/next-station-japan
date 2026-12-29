using System;
using System.Collections.Generic;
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
        // Older saves omit crowd. Zero keeps normal foot traffic at the station.
        public int crowd;
        // Optical focus is optional. Zero keeps old saves sharp at every distance.
        public int focus,aperture;
        public static readonly float[] Distances={0,.45f,.6f,.8f,1,1.2f,1.5f,1.8f,2,2.5f,3,4,6,10,20,50};
        public static readonly float[] FStops={1.8f,2.8f,4,5.6f,8,11};
        public float FocusMetres=>Distances[focus];
        public float FStop=>FStops[aperture];
        public int CrowdLimit=>crowd switch {-2=>0,-1=>12,1=>36,_=>24};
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
            result.crowd=crowd;
            result.focus=focus;
            result.aperture=aperture;
            return result;
        }

        public int Quality=>Equals(WithQuality(detail))?detail:-1;
        public bool Valid=>detail is >=0 and <=3 && scale>=0 && scale<Percent.Length &&
            aa is >=0 and <=4 && shadow is >=0 and <=3 && reflections is >=0 and <=3 &&
            frameRate>=0 && frameRate<Rates.Length && angleStep is >=-4 and <=5 &&
            motionReduction is >=0 and <=2 && exposureStep is >=-8 and <=8 &&
            film is >=0 and <=3 && grain is >=0 and <=2 && crowd is >=-2 and <=1 &&
            focus>=0 && focus<Distances.Length && aperture>=0 && aperture<FStops.Length;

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

    public static class WindowSizes
    {
        static readonly Vector2Int[] Typical={
            new(800,450),new(800,600),new(960,540),new(1024,576),new(1024,768),
            new(1152,648),new(1280,720),new(1280,800),new(1366,768),new(1440,900),
            new(1600,900),new(1680,1050),new(1920,1080),new(1920,1200),new(1920,810),
            new(2048,1152),new(2560,1080),new(2560,1440),new(2560,1600),new(2880,1620),
            new(3200,1800),new(3440,1440),new(3840,1080),new(3840,1600),new(3840,2160)
        };

        public static Vector2Int[] Choices(Vector2Int desktop,RectInt workArea,float dpi,Vector2Int current)
        {
            // DisplayInfo reports pixels. Leave room for the OS window frame even on
            // a scaled desktop. Work area offsets (e.g. a dock on the left) aren't sizes.
            int w=workArea.width>0?Math.Min(workArea.width,desktop.x):desktop.x;
            int h=workArea.height>0?Math.Min(workArea.height,desktop.y):desktop.y;
            float scale=dpi>0?Mathf.Clamp(dpi/96,1,3):Mathf.Clamp(h/1080f,1,3);
            w=Math.Max(1,w-Math.Min(w/8,Mathf.CeilToInt(24*scale)));
            h=Math.Max(1,h-Math.Min(h/5,Mathf.CeilToInt(52*scale)));
            var sizes=new List<Vector2Int>();
            void Add(Vector2Int size)
            {
                if(size.x>0 && size.y>0 && !sizes.Contains(size))sizes.Add(size);
            }
            foreach(var s in Typical)if(s.x<=w && s.y<=h)Add(s);
            // Include a large option at the monitor's actual aspect, even for 32:9.
            float fit=Mathf.Min(w/(float)Math.Max(1,desktop.x),h/(float)Math.Max(1,desktop.y));
            Add(new Vector2Int(Math.Max(1,Mathf.FloorToInt(desktop.x*fit/2)*2),
                               Math.Max(1,Mathf.FloorToInt(desktop.y*fit/2)*2)));
            // Never resize an existing non-standard window on a quality-only Apply.
            Add(current);
            sizes.Sort((a,b)=>{
                int area=((long)a.x*a.y).CompareTo((long)b.x*b.y);
                return area==0?a.x.CompareTo(b.x):area;
            });
            return sizes.ToArray();
        }

        public static int Selected(Vector2Int[] sizes,Vector2Int current)
        {
            int best=0;
            for(int i=0;i<sizes.Length;i++)
            {
                if(sizes[i]==current)return i;
                if(sizes[i].x<=1600 && sizes[i].y<=900)best=i;
            }
            return best;
        }
    }

    public readonly struct DisplayChoice
    {
        public readonly Vector2Int Size;
        public readonly FullScreenMode Mode;
        public DisplayChoice(Vector2Int size,FullScreenMode mode){Size=size;Mode=mode;}
        public bool Matches(DisplayChoice other)=>Mode==other.Mode && Size==other.Size;
    }

    // SetResolution is asynchronous. Only a stable, observed mode can be committed.
    // Inject the actual screen boundary so tests never touch the desktop.
    public sealed class DisplayTrial
    {
        readonly Func<DisplayChoice> read;
        readonly System.Action<DisplayChoice> request;
        DisplayChoice target;
        double switchBy,matchedSince,retryAt;
        int restoreChecks;
        public DisplayChoice Original {get;private set;}
        public double Deadline {get;private set;}
        public bool Pending=>Deadline>0;
        public bool Restoring=>restoreChecks>0;
        public bool Ready {get;private set;}
        public bool Failed {get;private set;}

        public DisplayTrial(Func<DisplayChoice> read,System.Action<DisplayChoice> request)
        {this.read=read;this.request=request;}

        public void Begin(DisplayChoice choice,double now)
        {
            if(Pending || Restoring)return;
            Original=read();
            target=choice;
            Deadline=now+15;
            switchBy=now+3;
            matchedSince=-1;
            Ready=Failed=false;
            try{request(target);}
            catch(Exception){Failed=true;Cancel(now);}
        }

        public void Tick(double now)
        {
            if(Restoring)
            {
                if(now<retryAt)return;
                if(read().Matches(Original)){restoreChecks=0;return;}
                if(--restoreChecks>0)Restore(now);
                else Failed=true;
                return;
            }
            if(!Pending)return;
            if(now>=Deadline){Cancel(now);return;}
            if(read().Matches(target))
            {
                if(matchedSince<0)matchedSince=now;
                Ready=now-matchedSince>=.25;
                return;
            }
            matchedSince=-1;
            if(Ready || now>=switchBy){Failed=true;Cancel(now);}
        }

        public bool Keep(double now)
        {
            Tick(now);
            if(!Ready || !Pending)return false;
            Deadline=0;
            Ready=false;
            return true;
        }

        public void Cancel(double now)
        {
            if(!Pending)return;
            Deadline=0;
            Ready=false;
            restoreChecks=4;
            Restore(now);
        }

        void Restore(double now)
        {
            // Even a very early Escape must supersede the queued end-of-frame switch.
            retryAt=now+.5;
            try{request(Original);}
            catch(Exception){Failed=true;}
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
