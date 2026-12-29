// Injected by check_riverside.py only in the temporary, mixer-disabled Mac player.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shiosai
{
    public sealed partial class Journey
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartRiversideTrial()
        {
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"-nsj-river-shots");
            if(Application.identifier!="jp.shiosai.windowtrial" || at<0 || at+1>=args.Length ||
               Array.IndexOf(args,"-noaudio")<0 || Array.IndexOf(args,"-nsj-offline")<0 ||
               Array.IndexOf(args,"-nsj-window-test")<0 || !Directory.Exists(args[at+1]))
            {
                Application.Quit(2);
                return;
            }
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            var game=FindAnyObjectByType<Journey>();
            game.StartCoroutine(game.RiverViews(args[at+1]));
        }

        IEnumerator RiverViews(string directory)
        {
            yield return new WaitForSecondsRealtime(1f);
            if(!Silent || online || Screen.width!=1920 || Screen.height!=1080 ||
                SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Metal ||
                FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent 1920 x 1080 Metal test player");

            Time.timeScale=0;
            IEnumerator Frame(string name,int hour,int weather,int direction,float yaw,float pitch,int crowd=1)
            {
                Hour=hour;Weather=weather;Season=2;
                Visit("JC","御茶ノ水",direction);
                hidden=true;
                var video=VideoSettings.Preset(3);
                video.crowd=crowd;
                video.motionReduction=2;
                ApplyVideo(video);
                // The rapid has departed. Leave the same platform, passengers,
                // traffic schedule and camera height in every rendering.
                Trip.Advance(Trip.Dwell-Trip.Time+35f);
                Trip.Yaw=yaw;
                Trip.Pitch=pitch;
                var spot=Trip.Kanda.Position;
                for(int i=0;i<18;i++)yield return null;
                yield return new WaitForEndOfFrame();
                if(!hidden || Trip.Riding || Mathf.Abs(Trip.TrainZ)<105 ||
                    !Trip.Kanda.OnPlatform || Trip.Kanda.Position!=spot || Trip.Direction!=direction ||
                    Video.CrowdLimit!=(crowd==1?36:0) || Mathf.Abs(Trip.Yaw-yaw)>.05f)
                    throw new InvalidOperationException("Unexpected platform, camera or crowd in "+name);
                var image=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(directory,name+".png"),image.EncodeToPNG());
                Destroy(image);
                Debug.Log("[WindowTest] River "+name+" site="+spot.ToString("F3")+
                    " yaw="+yaw+" pitch="+pitch+" hour="+hour+" weather="+weather+
                    " crowd="+Video.CrowdLimit+" track="+KandaWalk.Number("JC",direction));
            }
            yield return Frame("island",1,0,-1,23,-1);
            yield return Frame("quiet",1,0,-1,23,-1,-2);
            yield return Frame("river",1,0,-1,67,9,-2);
            yield return Frame("dusk",0,0,-1,36,1);
            yield return Frame("rain",2,1,-1,-16,2);
            yield return Frame("west",1,0,1,164,2);
            Debug.Log("[WindowTest] PASS-Riverside "+Application.version);
            Application.Quit(0);
        }
    }
}
#endif
