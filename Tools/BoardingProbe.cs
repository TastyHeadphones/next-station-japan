// Installed by check_boarding.py only in its offline, audio-disabled Mac test player.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shiosai
{
    public sealed partial class Journey
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BoardingTrial()
        {
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"-nsj-boarding");
            if(Application.identifier!="jp.shiosai.windowtrial" || at<0 || at+1>=args.Length ||
               Array.IndexOf(args,"-noaudio")<0 || Array.IndexOf(args,"-nsj-offline")<0 ||
               Array.IndexOf(args,"-nsj-window-test")<0 || !Directory.Exists(args[at+1]))
            {
                Application.Quit(2);
                return;
            }
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            var game=FindAnyObjectByType<Journey>();
            game.StartCoroutine(game.CheckBoarding(args[at+1]));
        }

        IEnumerator CheckBoarding(string folder)
        {
            yield return new WaitForSecondsRealtime(1);
            void Check(bool valid,string step)
            {
                if(!valid)throw new InvalidOperationException("Boarding trial failed at "+step);
            }
            Check(!steam && !online && Silent && net==null &&
                !FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include),"sound or network");
            Check(Page==Page.Title && Screen.width==1280 && Screen.height==720,"initial window");
            Time.timeScale=0;
            ApplyVideo(VideoSettings.Preset(3));
            Text.Choose(0);

            IEnumerator Frame(string label)
            {
                for(int i=0;i<5;i++)yield return null;
                yield return new WaitForEndOfFrame();
                var image=ScreenCapture.CaptureScreenshotAsTexture();
                string name=label+"-"+Words.Codes[Text.Current]+".png";
                try { File.WriteAllBytes(Path.Combine(folder,name),image.EncodeToPNG()); }
                finally { Destroy(image); }
            }

            void Walk(float x,float z)
            {
                var hub=Trip.Hub;
                var offset=new Vector3(x,hub.Position.y,z)-hub.Position;
                Trip.Yaw=Mathf.Atan2(offset.x,offset.z)*Mathf.Rad2Deg-hub.Bearing;
                int steps=Mathf.CeilToInt(offset.magnitude/.17f);
                for(int k=0;k<steps;k++)
                {
                    Trip.Walk(Vector2.up,offset.magnitude/steps);
                    ObserveTicket();
                }
                Check(Mathf.Abs(hub.Position.x-x)<.04f && Mathf.Abs(hub.Position.z-z)<.04f,
                    "collision at "+hub.Position);
            }

            IEnumerator Doors(PlatformCue cue)
            {
                Check(ShowTrainClock && TicketPlatform==cue && CurrentTicket.BoardingTrack==5 && !CurrentTicket.WrongWay &&
                    !Trip.InPassage && !Trip.Riding && !Trip.Shared && Trip.Line.Code=="C","state "+cue);
                for(int i=0;i<Words.Codes.Length;i++)
                {
                    Text.Choose(i);
                    yield return Frame("door"+cue);
                    Check(Page==Page.Ride && !hidden && !ViewingPlan && TicketPlatform==cue &&
                        CurrentTicket.BoardingTrack==5 && Text.Current==i,"HUD "+cue);
                    Check((Trip.Prompt==Action.Board && !SuppressDoorPrompt)==(cue==PlatformCue.Board),
                        "action key "+cue);
                }
                Text.Choose(0);
                Debug.Log("[WindowTest] Doors "+cue+" verified");
            }

            void Advance(float seconds)
            {
                Trip.Advance(seconds);
                ObserveTicket();
            }

            // The north stairs are covered by the shared trip. Approach the
            // middle stairs on purpose, once for each edge of this island.
            foreach(int n in new[]{2,5})
            {
                Check(StartTicket(n),"open");
                var ticket=CurrentTicket.Ticket;
                Check(Trip.Use()==Action.Board,"first train");
                ObserveTicket();
                Trip.Yaw=0;
                Trip.Walk(Vector2.up,Trip.Line.DoorNear(3)-Trip.Feet.z);
                ObserveTicket();
                for(int k=0;k<ticket.FirstStops;k++)
                {
                    Advance(Trip.Dwell+Trip.Run);
                    Advance(4);
                }
                Check(Trip.Use()==Action.Leave,"leave");
                ObserveTicket();
                Check(GuidingTransfer && !ShowTrainClock && !Trip.InPassage,"transfer");
                if(n==2)
                {
                    bool original=CompactHud;
                    for(int i=0;i<Words.Codes.Length;i++)
                    {
                        Text.Choose(i);
                        CompactHud=true;
                        yield return Frame("transfer");
                        Check(!ShowTrainClock && GuidingTransfer && Page==Page.Ride,"compact transfer");
                        CompactHud=false;
                        yield return Frame("full");
                        Check(!ShowTrainClock && GuidingTransfer && Page==Page.Ride,"full transfer");
                    }
                    Text.Choose(0);
                    CompactHud=original;
                }
                var p=Trip.Hub.Position;
                if(n==2)
                {
                    Walk(205.88f,p.z);Walk(205.88f,183);Walk(172,183);
                    foreach(var view in new[]{("west",-90),("east",90),("south",180)})
                    {
                        Trip.Yaw=view.Item2-Trip.Hub.Bearing;
                        Trip.Pitch=-4;
                        yield return Frame(view.Item1);
                    }
                    Walk(172,0);
                }
                else
                {
                    Walk(p.x,.72f);Walk(201,.72f);Walk(201,-2.6f);Walk(172,-2.6f);Walk(172,0);
                }
                int sign=-ticket.SecondDirection;
                Walk(.61f,0);Walk(.61f,25);Walk(sign*3.52f,25);Walk(sign*3.52f,27);
                ProbePlan=true;
                yield return Frame("near"+n);
                Check(ViewingPlan && stationPlan!=null && trail.Count>1 && trail[0]==Trip.Hub.PlanPosition &&
                    (trail[0]-trail[^1]).magnitude<26 && CurrentTicket.WrongWay &&
                    GuidingTransfer && !ShowTrainClock && TicketPlatform==PlatformCue.None,"wrong edge");
                Walk(sign*3.52f,25);Walk(-sign*3.52f,25);
                Check(!CurrentTicket.WrongWay && !GuidingTransfer && ShowTrainClock &&
                    CurrentTicket.BoardingTrack==(n==2?5:6),"right edge");
                yield return Frame("correct"+n);
                ProbePlan=false;
                if(n!=2)continue;

                // Advance only the solo timetable. Stop while comparing languages.
                Walk(3.52f,27);
                Trip.Pitch=4;Trip.Yaw=0;
                Advance(200);Advance(Trip.Dwell+3);
                yield return Doors(PlatformCue.Departing);
                Advance(38);
                yield return Doors(PlatformCue.Wait);
                Trip.Yaw=-166;
                Advance(25);
                yield return Doors(PlatformCue.Arriving);
                Trip.Yaw=-90;
                Advance(100);Advance(1.3f);
                yield return Doors(PlatformCue.Opening);
                Advance(3);
                Walk(3.52f,30);Trip.Yaw=-40;
                yield return Doors(PlatformCue.Approach);
                Walk(3.52f,27);Trip.Yaw=-90;
                yield return Doors(PlatformCue.Board);
                Advance(Trip.Dwell-Trip.Time-4);
                yield return Doors(PlatformCue.Closing);
            }
            Debug.Log("[WindowTest] PASS-Boarding "+Application.version);
            Application.Quit(0);
        }
    }
}
#endif
