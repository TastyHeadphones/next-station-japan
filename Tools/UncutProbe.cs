// Installed by check_uncut.py in its disposable, mixer-disabled player only.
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
        static void StartUncutTrial()
        {
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"-nsj-uncut");
            if(Application.identifier!="jp.shiosai.windowtrial" || at<0 || at+1>=args.Length ||
               Array.IndexOf(args,"-noaudio")<0 || Array.IndexOf(args,"-nsj-offline")<0 ||
               Array.IndexOf(args,"-nsj-window-test")<0 || !Directory.Exists(args[at+1]))
            {
                Application.Quit(2);
                return;
            }
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            var game=FindAnyObjectByType<Journey>();
            game.StartCoroutine(GuardUncut(game.UncutTrial(args[at+1])));
        }

        static IEnumerator GuardUncut(IEnumerator take)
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

        IEnumerator UncutTrial(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            const int fps=30, frames=32*fps, warm=24;
            Time.captureFramerate=fps;
            Hour=1;Season=2;Weather=0;
            Text.Choose(0);
            var video=VideoSettings.Preset(3);
            video.motionReduction=2;
            video.crowd=1;
            ApplyVideo(video);
            Visit("T","大手町",-1);
            hidden=true;
            // Set up on the B2 side of the ticket gates before the take. Advance
            // to an incoming service once. From here only Journey.Update runs time.
            const float lane=.67f, start=-55.4f;
            Trip.Feet=new Vector3(-Trip.Mid+lane,0,-33);
            Trip.Yaw=180;
            Trip.Walk(Vector2.up,-33-start);
            float seek=Trip.Remaining+83-26-(warm+1f)/fps;
            Trip.Advance(seek);
            Clock+=seek;
            if(Trip.Hub.Level!=2 || Trip.Hub.OnStairs || Mathf.Abs(Trip.Feet.z-start)>.02f)
                throw new InvalidOperationException("Missed B2 gate approach at "+Trip.Feet);
            float door=Trip.Line.DoorNear(-8);
            var end=new WaitForEndOfFrame();
            long bytes=0;
            using var trace=new StreamWriter(Path.Combine(folder,"walk.csv"));
            trace.WriteLine("frame,clock,eyeX,eyeY,eyeZ,yaw,pitch,zone,trainZ,open,board,hud");
            for(int i=-warm;i<frames;i++)
            {
                float s=Mathf.Max(0,i)/(float)fps;
                float Turn(float a,float b)=>Mathf.SmoothStep(0,1,(s-a)/(b-a));
                // Look down the two flights, track the approaching cab, then
                // turn towards the arriving doorway. Movement stays in the
                // normal walk envelope and uses the game's collision resolver.
                Trip.Yaw=2-4*Turn(0,4)+17*Turn(9,14)+13*Turn(14,16)-15*Turn(17,21)
                          +56*Turn(21,27)+24*Turn(26,33);
                Trip.Pitch=4+17*Turn(2,6)-19*Turn(8,12)+3*Turn(18,24)-4*Turn(26,33);
                float v=Mathf.Clamp01((s-24)/5);
                float travel=Mathf.Min(s,24)+5*(v-v*v*v*(1-.5f*v));
                float z=Mathf.Lerp(start,door,travel/26.5f);
                float x=-Trip.Mid+lane+1.58f*Turn(11,15)+1.66f*Turn(24,30);
                if(i>0)
                {
                    var delta=new Vector3(x-Trip.Feet.x,0,z-Trip.Feet.z);
                    if(delta.magnitude>2.63f/fps)
                        throw new InvalidOperationException($"Blocked at frame {i} feet={Trip.Feet:F3}");
                    var input=Quaternion.Euler(0,-Trip.Yaw,0)*delta;
                    Trip.Walk(new Vector2(input.x,input.z).normalized,delta.magnitude);
                }
                if(i==28*fps)hidden=false;
                yield return null;
                yield return end;
                if(i<0)continue;
                var eye=View.transform.position;
                if(!Silent || online || Screen.width!=1280 || Screen.height!=720 || ThirdPerson ||
                   Trip.Riding || Trip.Line.Code!="T" || Trip.Stop.Name!="大手町" || Trip.Direction!=-1 ||
                   Page!=Page.Ride || Video.Quality!=3 || Time.timeScale!=1 || Mathf.Abs(Time.deltaTime-1f/fps)>.00001f ||
                   Mathf.Abs(Trip.Feet.x-x)>.02f || Mathf.Abs(Trip.Feet.z-z)>.02f ||
                   Vector3.Distance(eye,Trip.Feet+Vector3.up*1.609f)>.02f ||
                   Quaternion.Angle(View.transform.rotation,Quaternion.Euler(Trip.Pitch,Trip.Yaw,0))>.25f)
                    throw new InvalidOperationException($"Unexpected frame {i} eye={eye:F3} feet={Trip.Feet:F3} dt={Time.deltaTime} screen={Screen.width}x{Screen.height}");
                string zone=Trip.Hub.OnStairs?"stair":Trip.Hub.OnPlatform?"platform":"hall";
                int board=Trip.Prompt==Action.Board && !SuppressDoorPrompt?1:0;
                trace.WriteLine(FormattableString.Invariant($"{Time.frameCount},{Clock:F7},{eye.x:F5},{eye.y:F5},{eye.z:F5},{Trip.Yaw:F4},{Trip.Pitch:F4},{zone},{Trip.TrainZ:F5},{Trip.DoorOpen:F5},{board},{(hidden?0:1)}"));
                var image=ScreenCapture.CaptureScreenshotAsTexture();
                var data=image.EncodeToJPG(95);
                Destroy(image);
                bytes+=data.Length;
                if(bytes>900000000)throw new InvalidOperationException("Frame budget exceeded");
                File.WriteAllBytes(Path.Combine(folder,i.ToString("D4")+".jpg"),data);
            }
            Debug.Log($"[WindowTest] PASS-Uncut {Application.version} {frames}");
        }
    }
}
#endif
