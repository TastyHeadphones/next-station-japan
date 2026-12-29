// check_platforms.py installs this only in the isolated, audio-disabled test build.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Shiosai
{
    public sealed partial class Journey
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartPlatformTrial()
        {
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"-nsj-platforms");
            if(Application.identifier!="jp.shiosai.windowtrial" || at<0 || at+1>=args.Length ||
               Array.IndexOf(args,"-noaudio")<0 || Array.IndexOf(args,"-nsj-offline")<0 ||
               Array.IndexOf(args,"-nsj-window-test")<0 || !Directory.Exists(args[at+1]))
            {
                Application.Quit(2);
                return;
            }
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            var game=FindAnyObjectByType<Journey>();
            game.StartCoroutine(game.PlatformViews(args[at+1]));
        }

        IEnumerator PlatformViews(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");

            Time.timeScale=0;
            Hour=1; Season=2; Weather=0;
            int draws=0;
            void Count(ScriptableRenderContext context,Camera camera)
            {
                if(camera==View)draws++;
            }
            RenderPipelineManager.endCameraRendering+=Count;
            try
            {
                foreach(var (line,x,z,yaw,pitch) in new[]{
                    ("M",-.68f,27.5f,14f,3f),
                    ("T",-2.84f,-27f,174f,3f),
                    ("C",.15f,-26.1f,-1f,1f),
                    ("I",-2.93f,26f,-18f,4f)})
                {
                    Visit(line,"大手町");
                    hidden=true;
                    ThirdPerson=false;
                    var deck=OtemachiPlan.Find(line,1);
                    if(deck.Blocked(x,z,.235f))throw new InvalidOperationException("Obstruction on "+line);
                    Vector3 site=deck.World(x,z);
                    Trip.Feet=Trip.Hub.Track(site);
                    Trip.Yaw=yaw;
                    Trip.Pitch=pitch;
                    float train=Trip.TrainZ;
                    Vector3 eye=default;
                    Quaternion turn=default;
                    // Keep camera and passengers fixed while changing the quality
                    // exactly as in the menu. Capture after timing to exclude PNG encoding.
                    foreach(string variant in new[]{"0","1","2","3","off","plain","lit"})
                    {
                        // Custom captures keep the render scale,
                        // AA, shadow and bloom controls at High.
                        bool preset=variant.Length==1;
                        int level=preset?variant[0]-'0':2;
                        var settings=VideoSettings.Preset(level,5);
                        if(!preset)settings.reflections=0;
                        if(variant=="plain")settings.detail=0;
                        if(variant=="lit")settings.detail=1;
                        settings.motionReduction=2;
                        ApplyVideo(settings);
                        for(int i=0;i<32;i++)yield return null;
                        var intervals=new int[preset?120:0];
                        int before=draws;
                        double previous=Time.realtimeSinceStartupAsDouble;
                        for(int i=0;i<intervals.Length;i++)
                        {
                            yield return null;
                            double now=Time.realtimeSinceStartupAsDouble;
                            intervals[i]=(int)Math.Round((now-previous)*1000000);
                            previous=now;
                        }
                        int samples=draws-before;
                        yield return new WaitForEndOfFrame();
                        if(level==0){eye=View.transform.position;turn=View.transform.rotation;}
                        if(!hidden || Trip.Riding || Trip.Hub==null || !Trip.Hub.OnPlatform ||
                            Vector3.Distance(Trip.Hub.Position,site)>.001f || Trip.TrainZ!=train ||
                            Vector3.Distance(eye,View.transform.position)>.001f || Quaternion.Angle(turn,View.transform.rotation)>.06f ||
                            Trip.Line.Code!=line || Video.CrowdLimit!=24 || !Video.Equals(settings) ||
                            !Mathf.Approximately(pipeline.renderScale,VideoSettings.Percent[settings.scale]*.01f) ||
                            Shader.GetGlobalFloat("_ShowaDetail")!=settings.detail ||
                            (Shader.GetGlobalFloat("_ReflectOn")!=0)!=(settings.reflections>0) ||
                            Screen.width!=1920 || Screen.height!=1080 || samples<intervals.Length ||
                            QualitySettings.vSyncCount!=0 || Application.targetFrameRate!=-1 || Time.timeScale!=0)
                            throw new InvalidOperationException($"Unexpected platform or settings at {line} {variant}");
                        var image=ScreenCapture.CaptureScreenshotAsTexture();
                        File.WriteAllBytes(Path.Combine(folder,line+variant+".png"),image.EncodeToPNG());
                        Destroy(image);
                        if(preset)Debug.Log($"[WindowFrames] {line} {level} {samples} {string.Join(",",intervals)}");
                        Debug.Log($"[WindowTest] {line}{variant} site={site:F3} yaw={yaw} pitch={pitch} scale={VideoSettings.Percent[settings.scale]}%");
                    }
                }
            }
            finally { RenderPipelineManager.endCameraRendering-=Count; }
            Debug.Log("[WindowTest] PASS-Platforms "+Application.version);
            Application.Quit(0);
        }
    }
}
#endif
