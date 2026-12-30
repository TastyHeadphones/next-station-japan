// Injected only by check_journey11.py in the isolated, mixer-disabled Mac demo.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Shiosai
{
    public sealed partial class Journey
    {
        Gamepad trialPad;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartJourney11Trial()
        {
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"-nsj-journey11");
            if(Application.identifier!="jp.shiosai.windowtrial" || at<0 || at+1>=args.Length ||
               Array.IndexOf(args,"-noaudio")<0 || Array.IndexOf(args,"-nsj-offline")<0 ||
               Array.IndexOf(args,"-nsj-window-test")<0 || !Directory.Exists(args[at+1]))
            {
                Application.Quit(2);
                return;
            }
            var game=FindAnyObjectByType<Journey>();
            game.StartCoroutine(game.Journey11Trial(args[at+1]));
        }

        IEnumerator Journey11Trial(string directory)
        {
            yield return new WaitForSecondsRealtime(1f);
            void Check(bool ok,string reason)
            {
                if(!ok)throw new InvalidOperationException("Journey 11: "+reason);
            }
            Check(Silent && !online && TokyoNetwork.Demo && Screen.width==1920 && Screen.height==1080 &&
                SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Metal &&
                FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)==null,"expected silent offline Metal demo");
            Time.timeScale=0;
            profilePrefix="Test.Journey11."+Guid.NewGuid().ToString("N")+".";
            Text.Choose(0);
            LoadJournal();
            Show(Page.Tickets);
            Check(journal.Tickets.Length==8 && journal.Export()=="" && !CanPreviewJourney11 &&
                !PreviewJourney11() && !PreviewJourney11(4) && Journey11Page==0,"empty book admitted");
            string saved="@T"+journal.Tickets[0].Id;
            PlayerPrefs.SetString(journalKey,saved);
            LoadJournal();
            PrepareTickets();
            ticketBack=Page.Title;
            Check(journal.TicketCount==1 && chosenTicket==1 && CanPreviewJourney11,"first stamp");
            var trip=Trip;
            var kb=InputSystem.AddDevice<Keyboard>();
            kb.MakeCurrent();
            IEnumerator Tap(Key key)
            {
                InputSystem.QueueStateEvent(kb,new KeyboardState(key));
                yield return null;
                InputSystem.QueueStateEvent(kb,new KeyboardState());
                yield return null;
            }
            void Unchanged(int page,bool details=false)
            {
                Check(Page==Page.Tickets && Journey11Page==page && Journey11Details==details && CanPreviewJourney11 &&
                    (page==4 || !Journey11Alternate) &&
                    chosenTicket==1 && !confirmTrip && CurrentTicket==null && Trip==trip &&
                    !Playing && !online && journal.Export()==saved && PlayerPrefs.GetString(journalKey)==saved,
                    "unexpected selection, trip or save on page "+page);
            }
            IEnumerator Shot(string name,int page,bool details=false)
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                Unchanged(page,details);
                Check(Journey11Pad==name.StartsWith("en-Pad",StringComparison.Ordinal) && !menuPad.Active,
                    "wrong device or cursor in "+name);
                var frame=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(directory,name+".png"),frame.EncodeToPNG());
                Destroy(frame);
                Debug.Log("[WindowTest] Card "+name+" page="+page);
            }
            yield return Tap(Key.D);
            yield return Shot("selector",0);
            string[] photos={"Local","Crossing","Rapid"};
            Check(!PreviewJourney11(-1) && !PreviewJourney11(5) && Journey11Page==0,"invalid page admitted");
            Check(Words.Codes.Length==10,"language count");
            int[] enlarged={9,11,13,15,2,10,16,12,14,1};
            for(int i=0;i<Words.Codes.Length;i++)
            {
                Text.Choose(i);
                foreach(string key in new[]{"journeyScope","journeyPreview","journeyLocal","journeyCross","journeyRapid",
                    "journeyThrough","journeyWalk","journeyDetails","journeyRoutes","journeyNetwork",
                    "journeyDemo","journeySample","journeyTransfers","journeyBoth","journeyFull","journeyPreviewBack",
                    "journeyGreen","journeyWest","journeyIsland","journeyArcade","journeyUpper",
                    "journeyFlip","journeyRed","journeyPlaza","journeyRiver","journeySouth","journeyClimb",
                    "journeyOverlap","journeyStops","journeyTickets","journeyStamps","journeyEnlarge",
                    "direction","stayAboard","changeTrack","ticketOnFoot","ticketStops","ticketFinish"})
                    Check(!string.IsNullOrWhiteSpace(L(key)) && L(key)!=key,"translation "+key);
                foreach(bool side in new[]{false,true})
                    for(int row=0;row<5;row++)
                    {
                        var t=TransferExample(row,side);
                        string key=t.tip+"Walk";
                        Check(!string.IsNullOrWhiteSpace(L(key)) && L(key)!=key,"walking cue "+key);
                    }
                yield return Tap(Key.P);
                // Terms should be discoverable on the first picture as well as the last.
                yield return Tap(Key.D);
                Unchanged(1,true);
                yield return Tap(Key.D);
                Unchanged(1);
                for(int j=0;j<photos.Length;j++)
                {
                    if(j>0)yield return Tap(Key.RightArrow);
                    Check(journeyPhoto && journeyPhoto==Resources.Load<Texture2D>("Journey11/"+photos[j]) &&
                        journeyPhoto.width==1920 && journeyPhoto.height==1080,"incorrect photo "+photos[j]);
                    yield return Shot(Words.Codes[i]+"-"+photos[j],j+1);
                }
                yield return Tap(Key.RightArrow);
                Check(!journeyPhoto && Journey11Page==4 && PreviewJourney11(4) && !Journey11Alternate,
                    "expected first side of printed transfer guide");
                yield return Shot(Words.Codes[i]+"-Transfers",4);
                yield return Tap(Key.F);
                Check(Journey11Alternate && !journeyPhoto,"second side of printed transfer guide");
                yield return Shot(Words.Codes[i]+"-Alternates",4);
                yield return Tap(Key.D);
                yield return Shot(Words.Codes[i]+"-Details",4,true);
                Check(!steam && !SharedClock && !HasInvitation && !InLobby,"preview attempted online access");
                yield return Tap(Key.RightArrow);
                if(i==0)yield return Tap(Key.F);
                Unchanged(4,true);
                yield return Tap(Key.Escape);
                Unchanged(4);
                Check(!journeyPhoto && Journey11Alternate,"details lost the selected side");
                bool sideB=i>=5;
                if(!sideB)
                {
                    yield return Tap(Key.F);
                    Check(!Journey11Alternate,"did not flip back");
                }
                int target=Array.FindIndex(new[]{0,1,2,3,4},r=>TransferExample(r,sideB).number==enlarged[i]);
                Check(target>=0,"wrong side for enlarged route");
                yield return Tap((Key)((int)Key.Digit1+target));
                Check(enlargedRow==target && Journey11Alternate==sideB,"wrong enlarged route");
                yield return Shot(Words.Codes[i]+"-Enlarged",4,true);
                yield return Tap(Key.F);
                Check(enlargedRow==target && Journey11Alternate==sideB,"flip behind enlarged route");
                yield return Tap(Key.Escape);
                Unchanged(4);
                Check(enlargedRow==-1 && Journey11Alternate==sideB,"Back lost side after enlarged route");
                yield return Tap(Key.Enter);
                Unchanged(4);
                yield return Tap(Key.LeftArrow);
                Unchanged(3);
                yield return Tap(Key.LeftArrow);
                Unchanged(2);
                if(i==0)
                {
                    yield return Tap(Key.LeftArrow);
                    Unchanged(1);
                    yield return Tap(Key.LeftArrow);
                    Unchanged(4);
                    yield return Tap(Key.RightArrow);
                    Unchanged(1);
                    Back();
                }
                else yield return Tap(Key.Escape);
                Unchanged(0);
                Check(!journeyPhoto,"photo left open");
            }
            Text.Choose(0);
            var pad=trialPad=InputSystem.AddDevice<Gamepad>();
            pad.MakeCurrent();
            IEnumerator Move(GamepadState state)
            {
                InputSystem.QueueStateEvent(pad,state);
                yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return null;
                Check(Journey11Pad && !menuPad.Active,"controller prompts missing or cursor visible");
            }
            IEnumerator Face(GamepadButton button)=>Move(new GamepadState().WithButton(button));
            Check(!Journey11Pad,"unused pad took over prompts");
            yield return Face(GamepadButton.South);
            Unchanged(0);
            yield return Face(GamepadButton.DpadRight);
            Check(chosenTicket==2 && !TicketActive,"D-pad missed ticket 03");
            yield return Move(new GamepadState{rightStick=Vector2.left});
            yield return Shot("en-PadSelector",0);
            yield return Face(GamepadButton.North);
            Unchanged(1);
            yield return Face(GamepadButton.North);
            Unchanged(1,true);
            yield return Face(GamepadButton.East);
            Unchanged(1);
            yield return Shot("en-PadLocal",1);
            yield return Face(GamepadButton.LeftShoulder);
            Unchanged(4);
            Check(Journey11Focus==0,"guide lost first focus");
            yield return Face(GamepadButton.DpadUp);
            Check(Journey11Focus==4,"previous row wrap");
            yield return Face(GamepadButton.DpadDown);
            Check(Journey11Focus==0,"next row wrap");
            yield return Move(new GamepadState{leftStick=Vector2.down});
            Check(Journey11Focus==1,"left stick skipped Shinjuku");
            yield return Face(GamepadButton.DpadDown);
            Check(Journey11Focus==2,"D-pad missed Ochanomizu");
            yield return Shot("en-PadTransfers",4);
            yield return Face(GamepadButton.West);
            Check(Journey11Alternate,"pad flip");
            yield return Face(GamepadButton.North);
            Unchanged(4,true);
            yield return Face(GamepadButton.East);
            Unchanged(4);
            Check(Journey11Alternate && Journey11Focus==2,"flip or details lost focus");
            yield return Face(GamepadButton.South);
            Unchanged(4,true);
            Check(enlargedRow==2 && Journey11Alternate,"pad A missed row three");
            yield return Shot("en-PadEnlarged",4,true);
            yield return Face(GamepadButton.DpadRight);
            Check(enlargedRow==3 && Journey11Alternate,"D-pad left the enlarged side");
            yield return Tap(Key.LeftArrow);
            Check(enlargedRow==2 && !Journey11Pad,"keyboard did not regain the enlarged guide");
            yield return Face(GamepadButton.LeftShoulder);
            Check(enlargedRow==1 && Journey11Alternate,"LB lost ticket or prompts");
            yield return Face(GamepadButton.LeftShoulder);
            yield return Face(GamepadButton.LeftShoulder);
            Check(enlargedRow==4 && Journey11Alternate,"LB did not wrap");
            yield return Face(GamepadButton.RightShoulder);
            Check(enlargedRow==0 && Journey11Alternate,"RB did not wrap");
            Unchanged(4,true);
            yield return Face(GamepadButton.East);
            Unchanged(4);
            Check(enlargedRow==-1 && Journey11Alternate && Journey11Focus==0,"pad Back lost focus or side");
            yield return Face(GamepadButton.South);
            Check(enlargedRow==0 && Journey11Alternate,"reopen did not follow focus");
            yield return Face(GamepadButton.East);
            yield return Move(new GamepadState{rightStick=Vector2.right});
            Unchanged(1);
            InputSystem.RemoveDevice(pad);
            trialPad=null;
            yield return Tap(Key.D);
            Check(!Journey11Pad,"keyboard prompts missing on disconnect");
            Unchanged(1,true);
            Show(Page.Title);
            Check(Journey11Page==0 && !Journey11Details && !journeyPhoto,"guide left open on page change");
            Show(Page.Tickets);
            Unchanged(0);
            foreach(bool alternate in new[]{false,true})
                for(int i=1;i<5;i++)
                    Check(!StartTicket(TransferExample(i,alternate).number),"printed ticket became playable");
            Check(StartTicket(2),"demo ticket limits");
            Show(Page.Tickets);
            var active=CurrentTicket;
            yield return Tap(Key.P);
            Check(TicketActive && CurrentTicket==active && !CanPreviewJourney11 && !PreviewJourney11() &&
                !PreviewJourney11(4) && Journey11Page==0 && journal.Export()==saved,"active journey changed");
            PlayerPrefs.DeleteKey(journalKey);
            Debug.Log("[WindowTest] PASS-Journey11 "+Application.version);
            Application.Quit(0);
        }
    }
}
#endif
