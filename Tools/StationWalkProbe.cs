// Only installed in check_station_walk.py's disposable offline Mac player.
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
        static void StartStationCheck()
        {
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"-nsj-station-walk");
            if(Application.identifier!="jp.shiosai.windowtrial" || at<0 || at+1>=args.Length ||
               Array.IndexOf(args,"-noaudio")<0 || Array.IndexOf(args,"-nsj-offline")<0 ||
               Array.IndexOf(args,"-nsj-window-test")<0 || !Directory.Exists(args[at+1]))
            {
                Application.Quit(2);
                return;
            }
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            var game=FindAnyObjectByType<Journey>();
            game.StartCoroutine(StationGuard(game.StationCheck(args[at+1])));
        }

        static IEnumerator StationGuard(IEnumerator tour)
        {
            while(true)
            {
                try { if(!tour.MoveNext())break; }
                catch(Exception e)
                {
                    Debug.LogException(e);
                    Application.Quit(2);
                    yield break;
                }
                yield return tour.Current;
            }
            Application.Quit(0);
        }

        IEnumerator StationCheck(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || online || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
               FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null)
                throw new InvalidOperationException("Expected silent offline Metal player");
            Time.captureFramerate=30;
            Hour=1; Season=2; Weather=0;
            Text.Choose(0);
            var video=VideoSettings.Preset(3);
            video.motionReduction=2;
            video.crowd=1;
            ApplyVideo(video);
            StartWalk();
            hidden=true;
            var trip=Trip;
            var hub=trip.Hub;
            // Follow the actual station coordinates in OtemachiTests. Angles
            // here are measured clockwise from north in the station, not the
            // heading of each train. Intermediate corners don't need photos.
            var route=new (string id,float x,float z,float yaw,float down,int count)[]{
                ("start",trip.Hub.Position.x,trip.Hub.Position.z,174,3,1),
                ("",219.34f,trip.Hub.Position.z,0,0,1),
                ("redStairs",219.34f,208,180,-6,1),
                ("",219.34f,183,0,0,1),
                ("hall",202,183,-90,1,1),
                ("bank",172,183,172,1,1),
                ("passage",172,94,180,3,1),
                ("",172,-2.6f,0,0,1),
                ("link",181,-2.6f,92,13,1),
                ("",201,-2.6f,0,0,1),
                ("blueStairs",201,.61f,90,10,1),
                ("",223,.61f,0,0,2),
                ("tozai",223,2.82f,79,4,2),
                ("",223,.61f,0,0,2),
                ("",201,.61f,0,0,2),
                ("return",201,-5.3f,274,-5,2),
                ("",174,-5.3f,0,0,2),
                ("",174,0,0,0,2),
                ("junction",159,0,-90,2,2),
                ("",.61f,0,0,0,2),
                ("greenStairs",.61f,1.7f,0,8,2),
                ("",.61f,25,0,0,3),
                ("chiyoda",2.85f,25,14,3,3),
                ("",.61f,25,0,0,3),
                ("south",.61f,-22,180,1,3),
                ("gates",.61f,-67,270,0,3),
                ("greyStairs",-28.61f,-67,180,8,3),
                ("",-28.61f,-87,0,0,4),
                ("mita",-30.86f,-87,197,4,4),
            };
            var end=new WaitForEndOfFrame();
            using var trace=new StreamWriter(Path.Combine(folder,"path.csv"));
            trace.WriteLine("step,id,line,level,count,x,y,z,yaw,pitch,platform");
            int n=0,steps=0;
            void Check()
            {
                if(Trip!=trip || trip.Hub!=hub || trip.Riding || trip.Stop.Name!="大手町" || online ||
                   !Silent || !walkingTour || Page!=Page.Ride || ThirdPerson || Video.Quality!=3)
                    throw new InvalidOperationException("Left the walking tour at "+hub.Position);
            }
            void Record(string id)
            {
                var p=hub.Position;
                trace.WriteLine(FormattableString.Invariant($"{steps},{id},{trip.Line.Code},{hub.Level},{walk.Count},{p.x:F5},{p.y:F5},{p.z:F5},{trip.Yaw+hub.Bearing:F3},{trip.Pitch:F3},{(hub.OnPlatform?1:0)}"));
            }
            foreach(var goal in route)
            {
                var delta=new Vector3(goal.x,0,goal.z)-hub.Position;
                delta.y=0;
                int strides=Mathf.CeilToInt(delta.magnitude/.145f);
                if(strides>0)trip.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg-hub.Bearing;
                for(int s=0;s<strides;s++)
                {
                    var p=hub.Position;
                    trip.Walk(Vector2.up,delta.magnitude/strides);
                    TrackPlatforms();
                    Check();
                    steps++;
                    var advance=Vector3.Distance(hub.Position,p);
                    if(advance>.18f || advance<.0001f)
                        throw new InvalidOperationException($"Discontinuous step {p:F3} -> {hub.Position:F3} toward {goal}");
                    Record("");
                    // Batch strides between renders. This measures path length,
                    // not travel time. Never place a camera on a second trip.
                    if(steps%24==0)yield return null;
                }
                if(Mathf.Abs(hub.Position.x-goal.x)>.04f || Mathf.Abs(hub.Position.z-goal.z)>.04f ||
                   walk.Count!=goal.count)
                    throw new InvalidOperationException($"Missed {goal} at {hub.Position:F3} count={walk.Count}");
                if(goal.id.Length==0)continue;
                trip.Yaw=goal.yaw-hub.Bearing;
                trip.Pitch=goal.down;
                for(int frame=0;frame<12;frame++)yield return null;
                yield return end;
                Check();
                if(Screen.width!=1920 || Screen.height!=1080 ||
                   Vector3.Distance(View.transform.position,trip.Feet+Vector3.up*1.609f)>.02f ||
                   Quaternion.Angle(View.transform.rotation,Quaternion.Euler(trip.Pitch,trip.Yaw,0))>.3f)
                    throw new InvalidOperationException("Camera at "+goal.id);
                Record(goal.id);
                var image=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder,(++n).ToString("D2")+".jpg"),image.EncodeToJPG(95));
                Destroy(image);
                trace.Flush();
                Debug.Log($"[WindowTest] Walk {n} {goal.id} {hub.Position:F3} B{hub.Level} lines={walk.Count}");
            }
            if(n!=16 || !hub.OnPlatform || trip.Line.Code!="I" || walk.Count!=4)
                throw new InvalidOperationException("Did not reach Mita");
            Debug.Log($"[WindowTest] PASS-Walk {Application.version} {steps} {n}");
        }
    }
}
#endif
