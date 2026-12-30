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
            const int fps=30, frames=79*fps, boardFrame=32*fps, warm=24;
            Time.captureFramerate=fps;
            Hour=1;Season=2;Weather=0;
            Text.Choose(0);
            var video=VideoSettings.Preset(3);
            video.motionReduction=0;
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
            float exit=Trip.Line.DoorNear(-17);
            MeshRenderer guide=null,paper=null;
            bool InView(Vector3 point)
            {
                var v=View.WorldToViewportPoint(point);
                return v.z>.3f && v.z<2.5f && v.x>.07f && v.x<.93f && v.y>.07f && v.y<.93f;
            }
            int Reading(MeshRenderer m)=>m && m.enabled && !m.forceRenderingOff &&
                m.gameObject.activeInHierarchy && InView(m.bounds.center)?1:0;
            var end=new WaitForEndOfFrame();
            long bytes=0;
            using var trace=new StreamWriter(Path.Combine(folder,"walk.csv"));
            trace.WriteLine("frame,clock,eyeX,eyeY,eyeZ,yaw,pitch,zone,trainZ,open,board,hud,used,travel,speed,guide,paper,doorInView");
            for(int i=-warm;i<frames;i++)
            {
                float s=Mathf.Max(0,i)/(float)fps;
                float Turn(float a,float b)=>Mathf.SmoothStep(0,1,(s-a)/(b-a));
                // Look down the two flights, track the approaching cab, then
                // turn towards the arriving doorway. Movement stays in the
                // normal walk envelope and uses the game's collision resolver.
                float x,z;
                int used=0;
                if(i<boardFrame)
                {
                    Trip.Yaw=2-4*Turn(0,4)+17*Turn(9,14)+13*Turn(14,16)-15*Turn(17,21)
                              +56*Turn(21,27)+24*Turn(26,33);
                    Trip.Pitch=4+17*Turn(2,6)-19*Turn(8,12)+3*Turn(18,24)-4*Turn(26,33);
                    float v=Mathf.Clamp01((s-24)/5);
                    float travel=Mathf.Min(s,24)+5*(v-v*v*v*(1-.5f*v));
                    z=Mathf.Lerp(start,door,travel/26.5f);
                    x=-Trip.Mid+lane+1.58f*Turn(11,15)+1.66f*Turn(24,30);
                }
                else if(i==boardFrame)
                {
                    // One real door action. From here the retail eye path and the
                    // player's motion setting alone control the crossing.
                    if(Trip.Prompt!=Action.Board || SuppressDoorPrompt || UseTokyoAction()!=Action.Board || !CrossingDoor)
                        throw new InvalidOperationException("Missed the open door");
                    used=1;
                    x=-.28f;z=door;
                    foreach(var m in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
                    {
                        if(m.name=="Pocket guide" && Mathf.Abs(m.bounds.center.x)<1.5f &&
                           Mathf.Abs(m.bounds.center.z+13.86f)<.6f)guide=m;
                        if(m.name=="夕刊" && Mathf.Abs(m.bounds.center.x)<1.5f &&
                           Mathf.Abs(m.bounds.center.z+15.69f)<.6f)paper=m;
                    }
                    if(!guide || !paper)throw new InvalidOperationException("Missing Tōzai readers");
                }
                else if(s<33.3f)
                {
                    x=-.28f;
                    z=door;
                }
                else
                {
                    if(CrossingDoor)throw new InvalidOperationException("Doorway still occupied");
                    // Look across the aisle at the guide and the newspaper, then
                    // watch the platform through the next doorway as we pull away.
                    x=-.28f+.28f*Turn(33.3f,34.8f)+.25f*Turn(51,56);
                    z=door-4.89f*Turn(33.3f,40)-1.94f*Turn(41,47)+(exit-door+6.83f)*Turn(47,54);
                    Trip.Yaw=180-10*Turn(33.3f,36)-28*Turn(36,41)+73*Turn(41,47)
                             -25*Turn(47,51)+75*Turn(51,57)+17*Turn(57,62)-16*Turn(62,66)
                             +7*Turn(66,71)+25*Turn(71,80);
                    Trip.Pitch=2+20*Turn(33.3f,40)+4*Turn(40,45)-16*Turn(45,51)
                               -9*Turn(51,58)-8*Turn(58,62)+11*Turn(62,66)-2*Turn(66,80);
                }
                if(i>0 && (i<boardFrame || s>=33.3f))
                {
                    var delta=new Vector3(x-Trip.Feet.x,0,z-Trip.Feet.z);
                    if(delta.magnitude>2.63f/fps)
                        throw new InvalidOperationException($"Blocked at frame {i} feet={Trip.Feet:F3}");
                    var input=Quaternion.Euler(0,-Trip.Yaw,0)*delta;
                    Trip.Walk(new Vector2(input.x,input.z).normalized,delta.magnitude);
                }
                hidden=i<28*fps || i>=33*fps && i<74*fps;
                yield return null;
                yield return end;
                if(i<0)continue;
                var eye=View.transform.position;
                if(!Silent || online || Screen.width!=1280 || Screen.height!=720 || ThirdPerson ||
                   Trip.Riding!=(i>=boardFrame) || Trip.Seated || Trip.Line.Code!="T" ||
                   Trip.Stop.Name!="大手町" || Trip.Direction!=-1 ||
                   Page!=Page.Ride || Video.Quality!=3 || Time.timeScale!=1 || Mathf.Abs(Time.deltaTime-1f/fps)>.00001f ||
                   Mathf.Abs(Trip.Feet.x-x)>.02f || Mathf.Abs(Trip.Feet.z-z)>.02f ||
                   !CrossingDoor && (Vector3.Distance(eye,Trip.Feet+Vector3.up*1.609f)>.02f ||
                   Quaternion.Angle(View.transform.rotation,Quaternion.Euler(Trip.Pitch,Trip.Yaw,0))>.25f))
                    throw new InvalidOperationException($"Unexpected frame {i} eye={eye:F3} feet={Trip.Feet:F3} dt={Time.deltaTime} screen={Screen.width}x{Screen.height}");
                var angles=View.transform.eulerAngles;
                float yaw=angles.y>320?angles.y-360:angles.y;
                float pitch=Mathf.DeltaAngle(0,angles.x);
                string zone=CrossingDoor?"door":Trip.Riding?"saloon":Trip.Hub.OnStairs?"stair":Trip.Hub.OnPlatform?"platform":"hall";
                int board=Trip.Prompt==Action.Board && !SuppressDoorPrompt?1:0;
                int doorInView=Trip.Riding && InView(new Vector3(-1.379f,1.33f,exit))?1:0;
                trace.WriteLine(FormattableString.Invariant($"{Time.frameCount},{Clock:F7},{eye.x:F5},{eye.y:F5},{eye.z:F5},{yaw:F4},{pitch:F4},{zone},{Trip.TrainZ:F5},{Trip.DoorOpen:F5},{board},{(hidden?0:1)},{used},{Trip.Travel:F5},{Trip.Speed:F5},{Reading(guide)},{Reading(paper)},{doorInView}"));
                var image=ScreenCapture.CaptureScreenshotAsTexture();
                var data=image.EncodeToJPG(95);
                Destroy(image);
                bytes+=data.Length;
                if(bytes>1200000000)throw new InvalidOperationException("Frame budget exceeded");
                File.WriteAllBytes(Path.Combine(folder,i.ToString("D4")+".jpg"),data);
            }
            Debug.Log($"[WindowTest] PASS-Uncut {Application.version} {frames}");
        }
    }
}
#endif
