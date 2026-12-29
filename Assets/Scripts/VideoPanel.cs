using UnityEngine;
using UnityEngine.InputSystem;

namespace Shiosai
{
    public sealed partial class Journey
    {
        static readonly string[] Levels={"low","balanced","high","ultra"};
        static readonly string[] Edges={"off","FXAA","MSAA 2×","MSAA 4×","MSAA 4× + SMAA"};
        static readonly string[] FilmLooks={"filmNatural","filmDay","filmLamp","filmMono"};
        static readonly string[] GrainLevels={"off","grainFine","grainCoarse"};
        static readonly string[] CrowdLevels={"off","crowdLight","crowdNormal","crowdBusy"};
        bool FullPreview=>Page==Page.Graphics && displayDeadline<=0 &&
            (Down(Key.Space) || Gamepad.current?.rightTrigger.isPressed==true);
        bool requestedBorderless,displayFailed;
        int selectedSize;
        Vector2Int desktop;
        Vector2Int[] sizes;
        DisplayTrial trial;
        DisplayChoice initial;
        double displayDeadline=>trial?.Deadline??0;
        bool CanChangeDisplay=>!Application.isEditor && !Application.isBatchMode;

        static DisplayChoice ReadDisplay()=>new(new Vector2Int(Screen.width,Screen.height),Screen.fullScreenMode);
        static void SetDisplay(DisplayChoice choice)=>Screen.SetResolution(choice.Size.x,choice.Size.y,choice.Mode);

        void ResetDisplay(DisplayChoice choice,bool failed=false)
        {
            initial=choice;
            displayFailed=failed;
            requestedBorderless=choice.Mode!=FullScreenMode.Windowed;
            var info=Screen.mainWindowDisplayInfo;
            desktop=new Vector2Int(info.width,info.height);
            if(desktop.x<=0 || desktop.y<=0)
            {
                var fallback=Screen.currentResolution;
                desktop=new Vector2Int(fallback.width,fallback.height);
                if(desktop.x<=0 || desktop.y<=0)desktop=choice.Size;
            }
            var current=requestedBorderless?Vector2Int.zero:choice.Size;
            sizes=WindowSizes.Choices(desktop,info.workArea,info.physicalDpi,current);
            selectedSize=WindowSizes.Selected(sizes,current);
        }

        void OpenGraphics()
        {
            preview=savedVideo;
            if(!CanChangeDisplay)return;
            trial??=new DisplayTrial(ReadDisplay,SetDisplay);
            if(trial.Pending)RevertDisplay();
            ResetDisplay(trial.Restoring?trial.Original:ReadDisplay());
        }
        void VideoTick()
        {
            avgFrameTime=Mathf.Lerp(avgFrameTime,Time.unscaledDeltaTime,.08f);
            if(trial!=null && (trial.Pending || trial.Restoring))
            {
                bool pending=trial.Pending;
                trial.Tick(Time.realtimeSinceStartupAsDouble);
                if(pending && !trial.Pending)ResetDisplay(trial.Original,trial.Failed);
                if(!trial.Restoring && !trial.Pending && !ReadDisplay().Matches(trial.Original))
                    ResetDisplay(ReadDisplay(),true);
            }
            if(!dirtyVideo)return;
            dirtyVideo=false;
            ApplyVideo(preview);
        }

        void CancelPreview()
        {
            if(displayDeadline>0)RevertDisplay();
            dirtyVideo=false;
            if(!Video.Equals(savedVideo))ApplyVideo(savedVideo);
        }
        void SaveVideo()
        {
            savedVideo=preview;
            PlayerPrefs.SetString(VideoKey,JsonUtility.ToJson(savedVideo));
            PlayerPrefs.Save();
            ApplyVideo(savedVideo);
            Show(Page.Options);
        }

        void ChangeDisplay()
        {
            if(!CanChangeDisplay){SaveVideo();return;}
            if(trial.Restoring || trial.Pending)return;
            var current=ReadDisplay();
            // The player may have used an OS shortcut or moved to another display.
            // Re-check the work area at Apply, without forcing an unrelated resize.
            var size=sizes[selectedSize];
            bool borderless=requestedBorderless;
            if(!current.Matches(initial)){ResetDisplay(current,true);return;}
            if(borderless && current.Mode!=FullScreenMode.Windowed ||
                !borderless && current.Mode==FullScreenMode.Windowed && size==current.Size)
            {
                SaveVideo();
                return;
            }
            ResetDisplay(current);
            if(!borderless && System.Array.IndexOf(sizes,size)<0){displayFailed=true;return;}
            var target=borderless?new DisplayChoice(desktop,FullScreenMode.FullScreenWindow)
                                 :new DisplayChoice(size,FullScreenMode.Windowed);
            trial.Begin(target,Time.realtimeSinceStartupAsDouble);
            displayFailed=trial.Failed;
        }

        void RevertDisplay()
        {
            if(displayDeadline<=0)return;
            trial.Cancel(Time.realtimeSinceStartupAsDouble);
            ResetDisplay(trial.Original,trial.Failed);
        }

        void OnDisable()=>RevertDisplay();
        void OnApplicationQuit()=>RevertDisplay();

        bool Arrow(string glyph,float x,float y)
        {
            Rect hit=R(x,y,49,49);
            bool hover=hit.Contains(MenuPointer);
            Box(x,y,49,49,hover?0x526269:0x1b2529,1,4);
            Center(glyph,x,y-2,49,49,27,hover?Brass:Linen);
            return MenuButton(hit,GUIContent.none,GUIStyle.none);
        }

        int VideoRow(string key,string value,float x,float y,int option,int count,bool wrap=true)
        {
            Box(x,y,512,49,0x263235,.95f,4);
            Write(L(key),x+16,y,213,49,18,Linen);
            Center(value,x+286,y,164,49,17,Brass);
            if(Arrow("‹",x+231,y))return wrap?(option+count-1)%count:Mathf.Max(0,option-1);
            if(Arrow("›",x+463,y))return wrap?(option+1)%count:Mathf.Min(count-1,option+1);
            return option;
        }

        void CrowdAndWindowPanel()
        {
            // Anchor the last row above the camera panel. Editor and headless
            // players still have the crowd control without a window-size row.
            bool window=CanChangeDisplay;
            float rows=window?136:80;
            float x=width*.962f-544,y=height*.5f-182-rows;
            Box(x-32,y,576,rows,Charcoal,.975f,8);
            Box(x-32,y,7,rows,Rust,1,4);
            int density=preview.crowd+2;
            preview.crowd=VideoRow("stationCrowds",L(CrowdLevels[density]),x,y+15,density,CrowdLevels.Length,false)-2;
            if(!window)return;
            float row=y+71;
            var size=requestedBorderless?desktop:sizes[selectedSize];
            string value=size.x+" × "+size.y;
            if(requestedBorderless || sizes.Length==1)
            {
                Box(x,row,512,49,0x263235,.95f,4);
                Write(L("windowSize"),x+16,row,213,49,18,Fog);
                Center(value,x+286,row,164,49,17,Fog);
            }
            else selectedSize=VideoRow("windowSize",value,x,row,selectedSize,sizes.Length);
            if(!displayFailed)return;
            Box(x-32,y-95,576,83,Charcoal,.975f,8);
            Explanation(L("displayFailed"),x,y-86,512,65,Brass);
        }

        string FocusLabel(float distance)=>distance==0?L("off"):distance.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+" m";
        static string StopLabel(float fStop)=>"f/"+fStop.ToString("0.#",System.Globalization.CultureInfo.InvariantCulture);

        void LensReadout()
        {
            if(hidden || Page!=Page.Ride || inspect<=0 || ReadingMap || overlayActive)return;
            float x=width*.5f-299,y=height*.69f;
            Box(x,y,432,43,Charcoal,.91f,6);
            Write(L("focusDistance"),x+17,y,166,43,17,Fog);
            string f=LensDistance==0?"":"    "+StopLabel(Video.FStop);
            string keys=Gamepad.current?.leftTrigger.isPressed==true?"←  →":"[  ]";
            Center(FocusLabel(LensDistance)+f,x+183,y,166,43,18,Linen);
            Center(keys,x+348,y,72,43,19,Brass);
            Box(x+438,y,160,43,Charcoal,.91f,6);
            Write(L("album"),x+450,y,103,43,16,Linen,true);
            Right(Gamepad.current?.leftTrigger.isPressed==true?"L3":"C",x+552,y,34,43,17,Brass);
        }

        void CameraPanel()
        {
            float x=width*.962f-544,y=height*.5f-170;
            Box(x-32,y,576,545,Charcoal,.975f,8);
            Box(x-32,y,7,545,Rust,1,4);
            Write(L("camera"),x,y+9,219,51,25,Linen,true);
            Right(L("lookCloser")+"   Z / LT",x+224,y+10,288,51,16,Brass);
            Box(x,y+63,512,2,0x37454b);
            preview.angleStep=VideoRow("fieldOfView",preview.FieldOfView+"°",x,y+81,preview.angleStep+4,10,false)-4;
            int motion=Mathf.RoundToInt(preview.Motion*100);
            preview.motionReduction=2-VideoRow("cameraMotion",motion==0?L("off"):motion+"%",x,y+137,2-preview.motionReduction,3,false);
            string ev=preview.Exposure.ToString("+0.0;-0.0;0.0",System.Globalization.CultureInfo.InvariantCulture)+" EV";
            preview.exposureStep=VideoRow("exposure",ev,x,y+193,preview.exposureStep+8,17,false)-8;
            preview.film=VideoRow("film",L(FilmLooks[preview.film]),x,y+249,preview.film,FilmLooks.Length);
            preview.grain=VideoRow("grain",L(GrainLevels[preview.grain]),x,y+305,preview.grain,GrainLevels.Length);
            preview.focus=VideoRow("focusDistance",FocusLabel(preview.FocusMetres),x,y+361,preview.focus,VideoSettings.Distances.Length);
            preview.aperture=VideoRow("aperture",StopLabel(preview.FStop),x,y+417,preview.aperture,VideoSettings.FStops.Length,false);
            Center(L("holdPreview")+"    SPACE  /  RT",x,y+480,512,46,17,Fog);
        }

        void VideoPanel()
        {
            if(displayDeadline>0)
            {
                float left=(width-502)*.5f,top=(height-214)*.5f;
                Box(left,top,502,214,Charcoal,.98f,8);
                Center(L("keepDisplay"),left+24,top+20,454,48,26,Linen);
                Center(Screen.width+" × "+Screen.height+"    /    "+
                    Mathf.CeilToInt((float)(displayDeadline-Time.realtimeSinceStartupAsDouble))+" s",
                    left+24,top+68,454,42,20,Brass);
                if(!trial.Ready)Center(L("apply"),left+25,top+133,219,56,20,Fog);
                else if(TicketButton(L("apply"),left+25,top+133,219,56,true,""))
                {
                    if(trial.Keep(Time.realtimeSinceStartupAsDouble))SaveVideo();
                    else if(!trial.Pending)ResetDisplay(trial.Original,trial.Failed);
                    return;
                }
                if(TicketButton(L("revert"),left+258,top+133,219,56,false,""))RevertDisplay();
                return;
            }
            if(FullPreview)return;
            float x=width*.038f+32,y=(height-750)*.5f;
            Box(x-32,y,576,750,Charcoal,.975f,8);
            Box(x-32,y,7,750,Rust,1,4);
            Write(L("graphics"),x,y+17,310,55,33,Linen,true);
            int fps=Mathf.RoundToInt(1/Mathf.Max(avgFrameTime,.001f));
            Right(Screen.width+" × "+Screen.height+"     "+fps+" FPS",x+288,y+23,224,45,16,Fog);
            Box(x,y+79,512,2,0x37454b);
            Write(L("preset"),x,y+88,375,36,18,Fog,true);
            int preset=preview.Quality;
            if(preset<0)Right(L("custom"),x+313,y+88,199,36,17,Brass);
            VideoSettings previous=preview;
            for(int i=0;i<4;i++)
            {
                float a=x+130*i;
                Rect hit=R(a,y+132,122,46);
                Box(a,y+132,122,46,i==preset?Linen:hit.Contains(MenuPointer)?0x414b4d:0x2c383a,1,5);
                Center(L(Levels[i]),a+6,y+132,110,46,17,i==preset?Charcoal:Linen);
                if(MenuButton(hit,GUIContent.none,GUIStyle.none))preview=preview.WithQuality(i);
            }
            float b=y+197;
            preview.scale=VideoRow("renderScale",VideoSettings.Percent[preview.scale]+"%",x,b,preview.scale,VideoSettings.Percent.Length);
            preview.aa=VideoRow("smooth",preview.aa==0?L("off"):Edges[preview.aa],x,b+56,preview.aa,Edges.Length);
            preview.detail=VideoRow("materials",L(Levels[preview.detail]),x,b+112,preview.detail,4);
            preview.shadow=VideoRow("shadows",L(preview.shadow==0?"off":Levels[preview.shadow]),x,b+168,preview.shadow,4);
            preview.reflections=VideoRow("reflection",L(preview.reflections==0?"off":Levels[preview.reflections]),x,b+224,preview.reflections,4);
            preview.bloom=VideoRow("glow",L(preview.bloom?"on":"off"),x,b+280,preview.bloom?1:0,2)==1;
            int cap=VideoSettings.Rates[preview.frameRate];
            preview.frameRate=VideoRow("frameLimit",cap==0?"VSync":cap<0?L("unlimited"):cap+" FPS",
                x,b+336,preview.frameRate,VideoSettings.Rates.Length);
            if(CanChangeDisplay)
                requestedBorderless=VideoRow("displayMode",L(requestedBorderless?"fullscreen":"windowed"),
                    x,b+392,requestedBorderless?1:0,2)==1;
            else
            {
                Box(x,b+392,512,49,0x263235,.95f,4);
                Write(L("displayMode"),x+16,b+392,213,49,18,Fog);
                Center("Unity Editor",x+286,b+392,164,49,16,Fog);
            }
            CrowdAndWindowPanel();
            CameraPanel();
            Box(x,y+656,512,2,0x37454b);
            if(TicketButton(L("cancel"),x,y+676,145,51,false,"")){Show(Page.Options);return;}
            if(TicketButton(L("resetGraphics"),x+152,y+676,162,51,false,""))
            {
                preview=VideoSettings.Preset(2);
                if(CanChangeDisplay)ResetDisplay(trial.Restoring?trial.Original:ReadDisplay());
            }
            if(TicketButton(L("apply"),x+321,y+676,191,51,true,"")){ChangeDisplay();return;}
            if(!preview.Equals(previous))dirtyVideo=true;
        }
    }
}
