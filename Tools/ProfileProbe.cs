// check_profile_notice.py adds this file only to its disposable, mixer-disabled player.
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
        static void StartProfileTrial()
        {
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"-nsj-profile-notice");
            if(Application.identifier!="__TRIAL_ID__" || at<0 || at+1>=args.Length ||
                Array.IndexOf(args,"-noaudio")<0 || Array.IndexOf(args,"-nsj-offline")<0 ||
                Array.IndexOf(args,"-nsj-window-test")<0 || !Directory.Exists(args[at+1]))
            {
                Application.Quit(2);
                return;
            }
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            var game=FindAnyObjectByType<Journey>();
            game.StartCoroutine(game.ProfileTrial(args[at+1]));
        }

        IEnumerator ProfileTrial(string output)
        {
            void Check(bool ok,string reason)
            {
                if(ok)return;
                Application.Quit(3);
                throw new InvalidOperationException("Profile trial: "+reason);
            }
            yield return new WaitForSecondsRealtime(1);
            Check(Silent && !steam && !online && !localTest && !SharedClock && steamAccount==null &&
                progress==null && !Playing && !TokyoNetwork.Demo && Page==Page.Title &&
                FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)==null,"expected silent offline title");
            Check(Screen.fullScreenMode==FullScreenMode.Windowed && Screen.width==1600 && Screen.height==900 &&
                SystemInfo.graphicsDeviceType==GraphicsDeviceType.Metal,"expected windowed Metal player");
            Check(Words.Codes.Length==10 && StartTicket(2),"expected guided ticket");
            double initial=Clock;
            float begin=Trip.Time;
            yield return new WaitForSecondsRealtime(.35f);
            Check(Clock>initial && Trip.Time>begin && TicketActive && Page==Page.Ride && Time.timeScale>0,
                "trip was not advancing");

            // Exercise the real identity latch and lock screen without an
            // initialized Steam client, account or callback dispatcher.
            ulong user=1;
            steamAccount=new SteamAccountGate(user,1,()=>(user,1u));
            Check(steamAccount.Check(),"initial fake profile");
            user=2;
            Check(!steamAccount.Check() && SteamAccountLost,"account change missed");
            LockSteamAccount();
            double clock=Clock;
            float elapsed=Time.time,phase=Trip.Time;
            var ticket=CurrentTicket;
            var trip=Trip;
            var feet=Trip.Feet;
            string book=journal.Export();
            yield return null;
            user=1;
            bool dispatched=false;
            Check(!steamAccount.Dispatch(()=>dispatched=true) && !dispatched,"return reactivated callbacks");
            for(int i=0;i<Words.Codes.Length;i++)
            {
                Text.Choose(i);
                Check(L("steamAccountChanged").Contains("Steam") && L("quit")!="quit","missing translation");
                yield return null;
                yield return new WaitForEndOfFrame();
                Check(!steam && !online && !steamAccount.Check() && SteamAccountLost && overlayActive &&
                    Cursor.lockState==CursorLockMode.None && !SharedClock && Page==Page.Ride &&
                    Clock==clock && Trip==trip && Trip.Time==phase && Trip.Feet==feet &&
                    CurrentTicket==ticket && TicketActive && journal.Export()==book,"trip resumed or state changed");
                string code=Words.Codes[i];
                var frame=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(output,code+".png"),frame.EncodeToPNG());
                Destroy(frame);
                Debug.Log("[WindowTest] Profile "+code);
            }
            Check(Time.time>elapsed && Time.timeScale>0,"simulation paused externally");
            Debug.Log("[WindowTest] PASS-Profile "+Application.version);
            Application.Quit(0);
        }
    }
}
#endif
