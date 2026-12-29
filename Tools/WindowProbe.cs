// Tools/check_mac_window.py adds this partial class only to its temporary project.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace Shiosai
{
    public sealed partial class Journey
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartProbe()
        {
            var args=Environment.GetCommandLineArgs();
            if(Application.identifier!="jp.shiosai.windowtrial" || Array.IndexOf(args,"-noaudio")<0 ||
               Array.IndexOf(args,"-nsj-offline")<0 || Array.IndexOf(args,"-nsj-window-test")<0)
            {
                Application.Quit(2);
                return;
            }
            var game=FindAnyObjectByType<Journey>();
            int office=Array.IndexOf(args,"-nsj-counter");
            if(office>=0)
            {
                game.StartCoroutine(game.CheckCounter(args[office+1],Array.IndexOf(args,"-nsj-restart")>=0));
                return;
            }
            int prints=Array.IndexOf(args,"-nsj-postcards");
            if(prints>=0)
            {
                game.StartCoroutine(game.CheckPrints(args[prints+1],Array.IndexOf(args,"-nsj-restart")>=0));
                return;
            }
            if(Array.IndexOf(args,"-nsj-frame-test")>=0)
            {
                UnityEngine.InputSystem.InputSystem.settings.updateMode=
                    UnityEngine.InputSystem.InputSettings.UpdateMode.ProcessEventsManually;
                game.StartCoroutine(game.MeasureFrames(Array.IndexOf(args,"-nsj-focus-pairs")>=0));
                return;
            }
            game.StartCoroutine(game.NativeWindowTest(Array.IndexOf(args,"-nsj-restart")>=0));
        }

        // Diagnostic only. Keep this out of retail players and measure actual
        // elapsed frame intervals without screenshots, artificial frame times or VSync.
        IEnumerator MeasureFrames(bool pairs)
        {
            yield return new WaitForSecondsRealtime(1.5f);
            if(!Silent || !CanChangeDisplay || Screen.width!=1280 || Screen.height!=720 ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null ||
               SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Metal)
            {
                Debug.LogError("Invalid timing configuration");
                Application.Quit(1);
                yield break;
            }
            const int count=120;
            var values=new int[count];
            int draws=0;
            void OnFrame(UnityEngine.Rendering.ScriptableRenderContext context,Camera camera)
            {
                if(camera==View)draws++;
            }
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=OnFrame;
            try
            {
                foreach(string route in pairs?new[]{"M","Readers"}:new[]{"M","C","Tunnel","Rain"})
                {
                    // Sample the same frozen journey at High in ABBA order.
                    // Change the camera bearing once per rendered frame. The
                    // timer is real elapsed time, independent of gameplay time.
                    if(pairs)Time.timeScale=0;
                    for(int step=0;step<(pairs?8:4);step++)
                    {
                        int level=pairs?2:step;
                        bool focused=pairs && (step%4 is 1 or 2);
                        bool readers=route=="Readers";
                        bool rain=route=="Rain";
                        bool aboard=rain || route=="Tunnel" || readers;
                        Hour=rain?2:1;
                        Weather=Season=rain?1:0;
                        Visit(aboard?(rain?"JY":"M"):route,rain?"新宿":"大手町");
                        if(aboard)
                        {
                            if(Trip.Use()!=Action.Board)
                            {
                                Debug.LogError("Could not board for timing check");
                                Application.Quit(1);
                                yield break;
                            }
                            Trip.Advance(Trip.Dwell-Trip.Time+Trip.Run*.4f);
                        }
                        hidden=true;
                        var settings=VideoSettings.Preset(level,5);
                        settings.crowd=1;
                        if(pairs)
                        {
                            settings.motionReduction=2;
                            settings.focus=focused?8:0;
                            settings.aperture=1;
                        }
                        ApplyVideo(settings);
                        Trip.Feet=readers?new Vector3(.2f,0,3.60f):aboard?new Vector3(.55f,0,rain?-5.084f:-5.85f):
                            route=="M"?new Vector3(-5.68f,0,-5.5f):new Vector3(-26,5.28f,1);
                        float yaw=readers?-52:aboard?90:route=="M"?54:-89;
                        Trip.Pitch=readers?14:4;
                        Trip.Yaw=yaw;
                        for(int k=0;k<36;k++)yield return null;
                        int before=draws;
                        double previous=Time.realtimeSinceStartupAsDouble;
                        for(int i=0;i<count;i++)
                        {
                            Trip.Yaw=yaw+9*Mathf.Sin(i*(2*Mathf.PI/count));
                            yield return null;
                            double now=Time.realtimeSinceStartupAsDouble;
                            values[i]=(int)Math.Round((now-previous)*1000000);
                            previous=now;
                        }
                        bool location=aboard?Trip.Riding && Trip.Moving && Trip.Speed>0:Trip.Hub!=null;
                        bool mirror=Shader.GetGlobalFloat(aboard?"_SaloonSide":"_ReflectOn")!=0;
                        // This pan looks into the near Marunouchi windows. The
                        // other three poses must never inherit a platform image.
                        bool platformGlass=Shader.GetGlobalFloat("_PlatformAmount")>0;
                        if(draws-before<count || !Silent || !InTokyo || !location || Page!=Page.Ride ||
                           Video.Quality!=level || Video.CrowdLimit!=36 || Screen.width!=1280 || Screen.height!=720 ||
                           QualitySettings.vSyncCount!=0 || Application.targetFrameRate!=-1 ||
                           platformGlass!=(route=="M" && level>=2) ||
                           (pairs?(LensDistance!=settings.FocusMetres || Time.timeScale!=0):mirror!=(level>0)))
                        {
                            Debug.LogError($"Timing check failed for {route} {level} with {draws-before} renders, preset {Video.Quality}, rate {Application.targetFrameRate}, mirror {mirror}, platform glass {platformGlass}, location {location}");
                            Application.Quit(1);
                            yield break;
                        }
                        Debug.Log($"[WindowFrames] {route} {(pairs?step:level)} {draws-before} {string.Join(",",values)}");
                    }
                }
            }
            finally { UnityEngine.Rendering.RenderPipelineManager.endCameraRendering-=OnFrame; }
            if(pairs)Time.timeScale=1;
            Debug.Log($"[WindowTest] {(pairs?"PASS-Lens":"PASS-Frames")} {Application.version} 1280x720 Metal");
            Application.Quit(0);
        }

        bool pressHudRow;

        // Use the real menu cursor and the row's ordinary button handler in
        // this hidden window. Never synthesize host keyboard or pointer input.
        void ProbeHudRow()
        {
            if(!pressHudRow || Page!=Page.Options || Event.current.type!=EventType.Layout)return;
            pressHudRow=false;
            menuPad.Enter(Page,MenuCanvas,true);
            menuPad.Tick(MenuCanvas,.02f,Vector2.zero,Vector2.zero,0,true,false);
            dispatchPad=true;
        }

        IEnumerator NativeWindowTest(bool restart)
        {
            yield return new WaitForSecondsRealtime(1.5f);
            void Report(string step)
            {
                Debug.Log($"[WindowTest] {Time.realtimeSinceStartup:F2} s {step} {Screen.width}x{Screen.height} "+
                          $"{Screen.fullScreenMode} menu={Page} fov={Video.FieldOfView} crowd={Video.CrowdLimit} focus={Video.focus} stop={Video.aperture} frame={Time.frameCount} "+
                          $"ready={trial?.Ready} pending={trial?.Pending} restoring={trial?.Restoring} failed={displayFailed}");
            }
            void Fail(string step){Report("FAIL "+step);Application.Quit(1);}
            Show(Page.Options);
            if(restart && (CompactHud || PlayerPrefs.GetInt(RideHudKey,1)!=0))
            {
                Fail("full HUD after restart");
                yield break;
            }
            // Always change the preference before quitting. A previous
            // interrupted trial may already have saved the full layout.
            if(!restart && !CompactHud)
            {
                pressHudRow=true;
                yield return new WaitForEndOfFrame();
                if(!CompactHud){Fail("reset HUD");yield break;}
            }
            pressHudRow=true;
            yield return new WaitForEndOfFrame();
            if(pressHudRow || Page!=Page.Options || CompactHud!=restart ||
                PlayerPrefs.GetInt(RideHudKey,-1)!=(restart?1:0))
            {
                Fail("HUD selection");
                yield break;
            }
            Report(restart?"Full HUD loaded, Compact restored":"Full HUD selected");
            Show(Page.Graphics);
            var before=ReadDisplay();
            var original=new Vector2Int(1280,720);
            var trialSize=new Vector2Int(960,540);
            var confirmed=new Vector2Int(1024,576);
            Report("Start");
            if(!Silent || !CanChangeDisplay || before.Mode!=FullScreenMode.Windowed ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
            {
                Fail("player configuration");
                yield break;
            }
            if(restart)
            {
                int expected=Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-70")>=0?70:74;
                int people=Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-light")>=0?12:36;
                if(Video.CrowdLimit!=people || !PlayerPrefs.HasKey(VideoKey) || savedVideo.FieldOfView!=expected ||
                   before.Size!=confirmed || Video.FieldOfView!=expected || Video.focus!=8 || Video.aperture!=1 ||
                   savedVideo.focus!=8 || savedVideo.aperture!=1 || Mathf.Abs(LensDistance-2)>.01f)
                {
                    Fail("restart");
                    yield break;
                }
                Report("PASS-Restart");
                Application.Quit(0);
                yield break;
            }
            if(before.Size!=original || Array.IndexOf(sizes,trialSize)<0 || Array.IndexOf(sizes,confirmed)<0)
            {
                Fail("window sizes unavailable");
                yield break;
            }
            var args=Environment.GetCommandLineArgs();
            int tickets=Array.IndexOf(args,"-nsj-ticket-screens");
            if(tickets>=0)
            {
                int previous=Text.Current;
                Show(Page.Tickets);
                for(int i=0;i<Words.Codes.Length;i++)
                {
                    Text.Choose(i);
                    for(int n=13;n<=16;n++)
                    {
                        chosenTicket=n-1;
                        if(journal.Tickets[chosenTicket].Ordinal!=n) {Fail("ticket number");yield break;}
                        yield return null;
                        yield return new WaitForEndOfFrame();
                        var frame=ScreenCapture.CaptureScreenshotAsTexture();
                        if(!frame || frame.width!=original.x || frame.height!=original.y)
                        {
                            Fail("ticket resolution");
                            yield break;
                        }
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(args[tickets+1],n+"-"+i+".png"),frame.EncodeToPNG());
                        Destroy(frame);
                    }
                }
                Text.Choose(previous);
                Show(Page.Graphics);
                Report("Tickets");
            }
            int portraits=Array.IndexOf(args,"-nsj-portraits");
            if(portraits>=0)
            {
                int previous=Text.Current;
                Text.Choose(0);
                Show(Page.Passenger);
                closePortrait=true;
                for(int i=0;i<PassengerTailor.Styles*2;i++)
                {
                    draftStyle=i%PassengerTailor.Styles;
                    draftCoat=draftStyle;
                    portraitYaw=i<PassengerTailor.Styles?-14:64;
                    for(int j=0;j<4;j++)yield return null;
                    yield return new WaitForEndOfFrame();
                    var frame=ScreenCapture.CaptureScreenshotAsTexture();
                    if(!frame || frame.width!=original.x || frame.height!=original.y)
                    {
                        Fail("portrait resolution");
                        yield break;
                    }
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(args[portraits+1],i+".png"),frame.EncodeToPNG());
                    Destroy(frame);
                }
                Text.Choose(previous);
                Show(Page.Graphics);
                Report("Portraits");
            }
            var menus=Array.IndexOf(args,"-nsj-menus");
            if(menus>=0)
            {
                int previous=Text.Current;
                preview=VideoSettings.Preset(2);
                preview.crowd=1;preview.focus=8;preview.aperture=1;
                ApplyVideo(preview);
                for(int i=0;i<Words.Codes.Length;i++)
                {
                    Text.Choose(i);
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    var frame=ScreenCapture.CaptureScreenshotAsTexture();
                    if(!frame || frame.width!=original.x || frame.height!=original.y)
                    {
                        Fail("menu resolution");
                        yield break;
                    }
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(args[menus+1],i+".png"),frame.EncodeToPNG());
                    Destroy(frame);
                }
                Text.Choose(previous);
                preview=savedVideo;
                ApplyVideo(preview);
                Report("Menus");
            }
            var started=Time.realtimeSinceStartupAsDouble;
            selectedSize=Array.IndexOf(sizes,trialSize);
            ChangeDisplay();
            yield return new WaitForSecondsRealtime(1.4f);
            if(!trial.Ready || !trial.Pending || ReadDisplay().Size!=trialSize)
            {
                Fail("initial resize");
                yield break;
            }
            Report("Resized");
            while((trial.Pending || trial.Restoring) && Time.realtimeSinceStartupAsDouble-started<20)
                yield return new WaitForSecondsRealtime(.1f);
            if(trial.Pending || trial.Restoring || displayFailed || !ReadDisplay().Matches(before) ||
               Time.realtimeSinceStartupAsDouble-started<15)
            {
                Fail("timeout");
                yield break;
            }
            Report("After-timeout");
            selectedSize=Array.IndexOf(sizes,trialSize);
            ChangeDisplay();
            yield return new WaitForSecondsRealtime(1.4f);
            if(!trial.Ready || !trial.Pending || ReadDisplay().Size!=trialSize)
            {
                Fail("second resize");
                yield break;
            }
            Report("Before-cancel");
            RevertDisplay();
            yield return new WaitForSecondsRealtime(1.2f);
            if(trial.Restoring || displayFailed || !ReadDisplay().Matches(before))
            {
                Fail("cancel");
                yield break;
            }
            Report("After-cancel");
            selectedSize=Array.IndexOf(sizes,confirmed);
            // Alternate saved values so a second run cannot pass on stale preferences.
            preview.angleStep=Video.angleStep==2?1:2;
            preview.crowd=Video.crowd==1?-1:1;
            preview.focus=8;preview.aperture=1;
            int targetCrowd=preview.CrowdLimit;
            int targetFov=preview.FieldOfView;
            ChangeDisplay();
            yield return new WaitForSecondsRealtime(1.4f);
            if(!trial.Keep(Time.realtimeSinceStartupAsDouble)){Fail("confirm");yield break;}
            SaveVideo();
            yield return new WaitForSecondsRealtime(1f);
            if(Page!=Page.Options || ReadDisplay().Size!=confirmed || Video.FieldOfView!=targetFov || Video.CrowdLimit!=targetCrowd)
            {
                Fail("save");
                yield break;
            }
            Report("PASS-Confirm");
            Application.Quit(0);
        }
    }
}
#endif
