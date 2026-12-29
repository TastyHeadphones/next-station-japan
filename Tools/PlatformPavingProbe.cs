// Injected by check_paving.py only in the temporary, mixer-disabled Mac player.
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
        static void StartPavingTrial()
        {
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"-nsj-paving-shots");
            if(Application.identifier!="jp.shiosai.windowtrial" || at<0 || at+1>=args.Length ||
               Array.IndexOf(args,"-noaudio")<0 || Array.IndexOf(args,"-nsj-offline")<0 ||
               Array.IndexOf(args,"-nsj-window-test")<0 || !Directory.Exists(args[at+1]))
            {
                Application.Quit(2);
                return;
            }
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            var game=FindAnyObjectByType<Journey>();
            game.StartCoroutine(game.PavingViews(args[at+1]));
        }

        IEnumerator PavingViews(string directory)
        {
            yield return new WaitForSecondsRealtime(1f);
            if(!Silent || online || Screen.width!=1920 || Screen.height!=1080 ||
                SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Metal ||
                FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent 1920 x 1080 Metal test player");

            Time.timeScale=0;
            IEnumerator Frame(string name,string route,string stop,int direction,float yaw,float pitch,
                int preset=3,int weather=0,int hour=1,bool end=false,bool reflect=true,float shift=0)
            {
                Hour=hour;Weather=weather;Season=weather==2?3:2;
                Visit(route,stop,direction);
                hidden=true;ThirdPerson=false;
                var video=VideoSettings.Preset(preset);
                video.crowd=1;
                video.motionReduction=2;
                if(!reflect)video.reflections=0;
                ApplyVideo(video);
                if(end)Trip.Feet=new Vector3(Trip.Side*2.83f,0,-Trip.Layout.North+5);
                if(shift>0)Trip.Advance(shift);
                Trip.Yaw=yaw;Trip.Pitch=pitch;
                var spot=Trip.Feet;
                for(int i=0;i<22;i++)yield return null;
                yield return new WaitForEndOfFrame();
                if(!hidden || Trip.Riding || Trip.Feet!=spot || Trip.Direction!=direction ||
                   Trip.Stop.Name!=stop || Trip.Line.Code!=route || Video.CrowdLimit!=36 ||
                   sky.Weather!=weather || Mathf.Abs(Trip.Yaw-yaw)>.05f || !Silent || online)
                    throw new InvalidOperationException("Unexpected station state "+name);
                var image=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(directory,name+".png"),image.EncodeToPNG());
                if(name is "Local" or "Crossing" or "Rapid")
                    File.WriteAllBytes(Path.Combine(directory,name+".jpg"),image.EncodeToJPG(96));
                Destroy(image);
                Debug.Log("[WindowTest] Paving "+name+" "+route+" "+stop+" "+direction+" "+
                    spot.ToString("F3")+" yaw="+yaw+" pitch="+pitch+" hour="+hour+" weather="+weather+
                    " preset="+preset+" mirror="+Shader.GetGlobalFloat("_ReflectOn"));
            }
            yield return Frame("Local","JB","水道橋",1,166,1);
            yield return Frame("Crossing","JC","御茶ノ水",-1,13,-1,shift:10);
            yield return Frame("Rapid","JC","神田",-1,169,1);
            for(int level=0;level<4;level++)
                yield return Frame("Detail"+level,"JB","水道橋",1,166,24,level);
            yield return Frame("NoMirror","JB","水道橋",1,166,24,reflect:false);
            yield return Frame("Dusk","JB","水道橋",1,166,14,hour:0);
            yield return Frame("Night","JB","水道橋",1,166,14,hour:2);
            yield return Frame("DryEnd","JB","水道橋",1,182,17,end:true);
            yield return Frame("RainEnd","JB","水道橋",1,182,17,weather:1,end:true);
            yield return Frame("SnowEnd","JB","水道橋",1,182,17,weather:2,end:true);
            yield return Frame("Rain","JB","水道橋",1,166,24,weather:1);
            yield return Frame("Shinjuku","JY","新宿",1,14,8);
            yield return Frame("Underground","M","大手町",1,14,3);
            Debug.Log("[WindowTest] PASS-Paving "+Application.version);
            Application.Quit(0);
        }
    }
}
#endif
