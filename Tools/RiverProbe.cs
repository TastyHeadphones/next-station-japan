// Only installed in the disposable silent macOS player by check_river.py.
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
        static void StartRiverWalk()
        {
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"-nsj-river");
            if(Application.identifier!="jp.shiosai.windowtrial" || at<0 || at+1>=args.Length ||
               Array.IndexOf(args,"-noaudio")<0 || Array.IndexOf(args,"-nsj-offline")<0 ||
               Array.IndexOf(args,"-nsj-window-test")<0 || !Directory.Exists(args[at+1]))
            {
                Application.Quit(2);
                return;
            }
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            var game=FindAnyObjectByType<Journey>();
            game.StartCoroutine(GuardRiver(game.RiverWalk(args[at+1])));
        }

        static IEnumerator GuardRiver(IEnumerator take)
        {
            while(true)
            {
                try { if(!take.MoveNext())break; }
                catch(Exception error)
                {
                    Debug.LogException(error);
                    Application.Quit(2);
                    yield break;
                }
                yield return take.Current;
            }
            Application.Quit(0);
        }

        // Integral of a trapezoidal walking speed, including the two corners.
        static float ProgressAlong(float t,float duration)
        {
            t=Mathf.Clamp(t,0,duration);
            const float ramp=1.6f;
            float left=duration-t;
            return t<ramp?t*t/(2*ramp*(duration-ramp)):
                left<ramp?1-left*left/(2*ramp*(duration-ramp)):(t-ramp*.5f)/(duration-ramp);
        }

        IEnumerator RiverWalk(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            const int fps=30,frames=50*fps;
            Time.captureFramerate=fps;
            Hour=1;Season=2;Weather=0;
            Text.Choose(0);
            var video=VideoSettings.Preset(3);
            video.crowd=1;
            video.motionReduction=0;
            ApplyVideo(video);
            Visit("JB","御茶ノ水",1);
            // Stage only the initial position next to track 3. Walk from there,
            // leaving stairs, collisions, line changes and train timing to the game.
            Trip.Feet=Trip.Kanda.Local(new Vector3(-5.19f,0,43));
            hidden=false;
            var end=new WaitForEndOfFrame();
            long bytes=0;
            using var trace=new StreamWriter(Path.Combine(folder,"walk.csv"));
            trace.WriteLine("frame,clock,x,y,z,yaw,pitch,code,direction,track,trainZ,open,board");
            for(int i=-24;i<frames;i++)
            {
                float t=Mathf.Max(0,i)/(float)fps;
                float Ease(float a,float b)=>Mathf.SmoothStep(0,1,(t-a)/(b-a));
                float x=-5.19f-2.34f*Ease(1,9)+16.51f*ProgressAlong(t-18,11)+2.85f*Ease(38,47);
                float z=43+33.5f*(ProgressAlong(t,18)-ProgressAlong(t-29,19));
                float yaw=76-85*Ease(0,5)+9*Ease(6,11)+96*Ease(17,21)-38*Ease(21,24)
                        +124*Ease(24,29)-8*Ease(31,35)-47*Ease(35,41)-34*Ease(41,50);
                float pitch=5-6*Ease(0,5)-9*Ease(8,12)+12*Ease(12,17)-5*Ease(18,21)
                        +11*Ease(21,24)-12*Ease(24,28)+28*Ease(29,33)-18*Ease(34,39)-5*Ease(42,50);
                Trip.Yaw=Mathf.DeltaAngle(Trip.Kanda.Bearing,yaw);
                Trip.Pitch=pitch;
                var delta=Trip.Kanda.Local(new Vector3(x,Trip.Feet.y,z))-Trip.Feet;
                if(delta.magnitude>2.63f/fps)
                    throw new InvalidOperationException($"Blocked at {i} site={Trip.Kanda.Position:F3}");
                var input=Quaternion.Euler(0,-Trip.Yaw,0)*delta;
                if(i>0)Trip.Walk(new Vector2(input.x,input.z).normalized,delta.magnitude);
                yield return null;
                yield return end;
                if(i<0)continue;
                var site=Trip.Kanda.Position;
                var code=Trip.Line.Code;
                int sign=Trip.Direction;
                var eye=KandaWalk.Site(code,sign,View.transform.position);
                var look=View.transform.eulerAngles;
                float heading=Mathf.Repeat(look.y+Trip.Kanda.Bearing,360);
                if(!Silent || online || Screen.width!=1280 || Screen.height!=720 || ThirdPerson ||
                   Trip.Riding || Trip.Seated || Trip.Stop.Name!="御茶ノ水" || hidden || TicketActive ||
                   Page!=Page.Ride || Video.Quality!=3 || Time.timeScale!=1 || Mathf.Abs(Time.deltaTime-1f/fps)>.00001f ||
                   Mathf.Abs(site.x-x)>.01f || Mathf.Abs(site.z-z)>.01f ||
                   Vector3.Distance(eye,site+Vector3.up*1.609f)>.025f ||
                   Mathf.Abs(Mathf.DeltaAngle(heading,yaw))>.25f || Mathf.Abs(Mathf.DeltaAngle(look.x,pitch))>.25f)
                    throw new InvalidOperationException($"Unexpected frame {i} eye={eye:F3} site={site:F3} view={look:F2}");
                int board=Trip.Prompt==Action.Board && !SuppressDoorPrompt?1:0;
                trace.WriteLine(FormattableString.Invariant($"{Time.frameCount},{Clock:F7},{eye.x:F5},{eye.y:F5},{eye.z:F5},{heading:F4},{Mathf.DeltaAngle(0,look.x):F4},{code},{sign},{KandaWalk.Number(code,sign)},{Trip.TrainZ:F5},{Trip.DoorOpen:F5},{board}"));
                var image=ScreenCapture.CaptureScreenshotAsTexture();
                var data=image.EncodeToJPG(95);
                Destroy(image);
                bytes+=data.Length;
                if(bytes>850000000)throw new InvalidOperationException("Frame budget exceeded");
                File.WriteAllBytes(Path.Combine(folder,i.ToString("D4")+".jpg"),data);
            }
            Debug.Log($"[WindowTest] PASS-River {Application.version} {frames}");
        }
    }
}
#endif
