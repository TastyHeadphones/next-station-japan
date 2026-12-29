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
            game.StartCoroutine(game.NativeWindowTest(Array.IndexOf(args,"-nsj-restart")>=0));
        }

        IEnumerator NativeWindowTest(bool restart)
        {
            yield return new WaitForSecondsRealtime(1.5f);
            void Report(string step)
            {
                Debug.Log($"[WindowTest] {Time.realtimeSinceStartup:F2} s {step} {Screen.width}x{Screen.height} "+
                          $"{Screen.fullScreenMode} menu={Page} fov={Video.FieldOfView} frame={Time.frameCount} "+
                          $"ready={trial?.Ready} pending={trial?.Pending} restoring={trial?.Restoring} failed={displayFailed}");
            }
            void Fail(string step){Report("FAIL "+step);Application.Quit(1);}
            Show(Page.Options);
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
                if(!PlayerPrefs.HasKey(VideoKey) || savedVideo.FieldOfView!=expected ||
                   before.Size!=confirmed || Video.FieldOfView!=expected)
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
            int targetFov=preview.FieldOfView;
            ChangeDisplay();
            yield return new WaitForSecondsRealtime(1.4f);
            if(!trial.Keep(Time.realtimeSinceStartupAsDouble)){Fail("confirm");yield break;}
            SaveVideo();
            yield return new WaitForSecondsRealtime(1f);
            if(Page!=Page.Options || ReadDisplay().Size!=confirmed || Video.FieldOfView!=targetFov)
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
