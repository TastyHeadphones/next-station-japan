// Installed only by check_hud.py in an offline Mac test player.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shiosai
{
    public sealed partial class Journey
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void MeasureHud()
        {
            var args=Environment.GetCommandLineArgs();
            bool Flag(string key)=>Array.IndexOf(args,key)>=0;
            if(Application.identifier!="jp.shiosai.windowtrial" || !Flag("-noaudio") ||
                !Flag("-nsj-offline") || !Flag("-nsj-window-test") || !Flag("-nsj-fit"))
            {
                Application.Quit(2);
                return;
            }
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            var game=FindAnyObjectByType<Journey>();
            game.StartCoroutine(game.CheckHudFit());
        }

        readonly List<(Rect rect,string label)> drawn=new();
        string measuring;
        int smallest,overlap,offscreen;

        // Use the font, size and alignment selected by the real Write method.
        // These are advance widths, not a test of the meaning of a translation.
        void MeasureLabel(string label,Rect area)
        {
            if(measuring==null || label=="•")return;
            var size=type.CalcSize(new GUIContent(label));
            float x=type.alignment switch
            {
                TextAnchor.MiddleRight=>area.xMax-size.x,
                TextAnchor.MiddleCenter=>area.center.x-size.x*.5f,
                _=>area.x
            };
            var rect=new Rect(x,area.center.y-size.y*.5f,size.x,size.y);
            smallest=Math.Min(smallest,type.fontSize);
            if(rect.xMin<0 || rect.yMin<0 || rect.xMax>Screen.width || rect.yMax>Screen.height)offscreen++;
            foreach(var prior in drawn)
            {
                var r=prior.rect;
                // Allow one pixel for rounding on either axis.
                if(Math.Min(r.xMax,rect.xMax)-Math.Max(r.xMin,rect.xMin)<=1 ||
                    Math.Min(r.yMax,rect.yMax)-Math.Max(r.yMin,rect.yMin)<=1)continue;
                Debug.Log($"[Fit] {measuring} {Words.Codes[Text.Current]} {prior.label} {r} / {label} {rect}");
                overlap++;
            }
            drawn.Add((rect,label));
        }

        IEnumerator CheckHudFit()
        {
            yield return new WaitForSecondsRealtime(1);
            void Check(bool ok,string step)
            {
                if(!ok)throw new InvalidOperationException("HUD trial failed at "+step);
            }
            Check(!steam && !online && Silent && net==null && Page==Page.Title &&
                !FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include),"initial state");
            // A Retina launch can initially use the backing resolution
            // instead of the requested window. Never count a scaled run.
            string[] args=Environment.GetCommandLineArgs();
            int Dimension(string key)
            {
                int i=Array.IndexOf(args,key);
                return i>=0 && i+1<args.Length && int.TryParse(args[i+1],out int value)?value:0;
            }
            int width=Dimension("-screen-width"),height=Dimension("-screen-height");
            Check(width>0 && height>0,"requested dimensions");
            bool Ready()=>Screen.width==width && Screen.height==height && !Screen.fullScreen;
            if(!Ready())
            {
                Debug.Log($"[Fit] Requested {width}x{height}, launch gave {Screen.width}x{Screen.height}");
                Screen.SetResolution(width,height,FullScreenMode.Windowed);
            }
            float until=Time.realtimeSinceStartup+6;
            for(int stable=0;stable<4;)
            {
                yield return new WaitForEndOfFrame();
                Check(Time.realtimeSinceStartup<until,$"stable {width}x{height} window");
                stable=Ready()?stable+1:0;
            }
            Time.timeScale=0;
            int original=Text.Current;
            IEnumerator Compare(string screen)
            {
                foreach(bool compact in new[]{true,false})
                {
                    CompactHud=compact;
                    for(int i=0;i<Words.Codes.Length;i++)
                    {
                        Text.Choose(i);
                        yield return null;
                        drawn.Clear();
                        smallest=int.MaxValue;
                        overlap=offscreen=0;
                        measuring=screen;
                        yield return new WaitForEndOfFrame();
                        measuring=null;
                        Check(drawn.Count>=4 && Text.Current==i && !hidden,"missing text");
                        if(screen=="settings")
                            Check(drawn.Exists(v=>v.label==L(compact?"hudCompact":"hudFull")),"wrong preference");
                        else
                        {
                            Check(drawn.Exists(v=>v.label.Contains(TrackText(screen=="walk"?5:2))),"missing track");
                            Check(ShowTrainClock==(screen=="board"),"wrong clock");
                        }
                        string mode=compact?"compact":"full";
                        Debug.Log($"[WindowTest] Fit {Screen.width}x{Screen.height} {screen} {mode} {Words.Codes[i]} {drawn.Count} {smallest} {overlap} {offscreen}");
                    }
                }
            }
            Show(Page.Options);
            yield return Compare("settings");
            Back();
            Check(StartTicket(2) && Trip.Prompt==Action.Board,"Tokyo");
            yield return Compare("board");
            Check(Trip.Use()==Action.Board,"board");
            ObserveTicket();
            Trip.Yaw=0;
            Trip.Walk(Vector2.up,Trip.Line.DoorNear(3)-Trip.Feet.z);
            ObserveTicket();
            Trip.Advance(Trip.Dwell+Trip.Run);
            ObserveTicket();
            Trip.Advance(4);
            ObserveTicket();
            Check(Trip.Use()==Action.Leave,"leave");
            ObserveTicket();
            Check(GuidingTransfer && !Trip.InPassage,"transfer");
            yield return Compare("walk");
            Text.Choose(original);
            Debug.Log("[WindowTest] PASS-Fit "+Application.version);
            Application.Quit(0);
        }
    }
}
#endif
