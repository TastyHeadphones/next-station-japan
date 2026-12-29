using System;
using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    public sealed partial class Journey
    {
        Font body, display;
        GUIStyle type;
        Texture2D shade;
        const int Mint=0x83f2d2, Paper=0xfffdf5, Navy=0x0b2232, Fog=0xcbdadc;
        float width,height,scale;
        bool resetFocus;
        // This is a local display preference. Older installs have no entry.
        const string RideHudKey="CompactHud";
        public bool CompactHud { get; set; }=true;
        readonly string[] verbs = {"","buy","enter","exit","board","leave","sit","stand","stamp"};
        string L(string key) => Text[key];
        string NameAt(int index) => Text.Station(index);
        string ServiceName(int trip) => L(Line.Services[(int)Line.Legs[trip].Kind]);
        static string Seconds(float delta) => TimeSpan.FromSeconds(Mathf.Ceil(delta)).ToString(@"mm\:ss");
        string LocalTime => TimeSpan.FromHours(TimeOfDay).ToString(@"hh\:mm");
        void PrepareHud()
        {
            CompactHud=PlayerPrefs.GetInt(RideHudKey,1)!=0;
            body=Resources.Load<Font>("Shiosai550");
            display=Resources.Load<Font>("Shiosai800");
            shade=new Texture2D(128,1,TextureFormat.RGBA32,false,false);
            shade.wrapMode=TextureWrapMode.Clamp;
            for(int i=0;i<128;i++) shade.SetPixel(i,0,new Color(.012f,.041f,.065f,1-Mathf.SmoothStep(0,1,i/127f)));
            shade.Apply();
        }

        void GUIFocusReset() => resetFocus=true;
        Rect R(float x,float y,float w,float h)=>new(x*scale,y*scale,w*scale,h*scale);
        void Box(float x,float y,float w,float h,int colour,float alpha=1,float radius=0)
        {
            if(Event.current.type!=EventType.Repaint) return;
            var c=((Color)Paint(colour)).linear;
            c.a=alpha;
            GUI.DrawTexture(R(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius*scale);
        }

        void Write(string text,float x,float y,float w,float h,float size,int colour=Paper,
                   bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
        {
            if(Event.current.type!=EventType.Repaint || string.IsNullOrEmpty(text)) return;
            type.font=bold?display:body;
            type.fontSize=Mathf.RoundToInt(size*scale);
            type.normal.textColor=Paint(colour);
            type.alignment=align;
            float span=type.CalcSize(new GUIContent(text)).x;
            if(span>w*scale) type.fontSize=Mathf.Max(8,(int)(type.fontSize*w*scale/span));
            GUI.Label(R(x,y,w,h),text,type);
        }
        void Explanation(string message,float x,float y,float w,float h,int colour)
        {
            if(Event.current.type!=EventType.Repaint)return;
            type.font=body;
            type.normal.textColor=Paint(colour);
            type.alignment=TextAnchor.MiddleCenter;
            type.fontSize=Mathf.RoundToInt(19*scale);
            type.wordWrap=true;
            var content=new GUIContent(message);
            while(type.fontSize>10 && type.CalcHeight(content,w*scale)>h*scale)type.fontSize--;
            GUI.Label(R(x,y,w,h),content,type);
            type.wordWrap=false;
        }

        void Center(string text,float x,float y,float w,float h,float size,int c=Paper,bool bold=true) =>
            Write(text,x,y,w,h,size,c,bold,TextAnchor.MiddleCenter);
        void Right(string text,float x,float y,float w,float h,float size,int c=Paper,bool bold=true) =>
            Write(text,x,y,w,h,size,c,bold,TextAnchor.MiddleRight);

        bool Button(string text,float x,float y,float w,float h,bool primary=false,string suffix="›")
        {
            Rect rect=R(x,y,w,h);
            bool hover=rect.Contains(MenuPointer);
            Box(x,y,w,h,primary?(hover?Paper:Mint):(hover?0x274754:Navy),primary?1:.92f,13);
            int c=primary?Navy:Paper;
            Write(text,x+21,y,w-(suffix==""?42:64),h,h<48?16:21,c,true);
            if(suffix!="") Right(suffix,x+w-47,y-1,27,h,26,c);
            return MenuButton(rect,GUIContent.none,GUIStyle.none);
        }

        void OnGUI()
        {
            if(!body || TakingPicture && !SteamAccountLost) return;
            type??=new GUIStyle{padding=new RectOffset(),richText=false,clipping=TextClipping.Overflow};
            scale=Mathf.Min(Screen.width/1330f,Screen.height/820f);
            width=Screen.width/scale;
            height=Screen.height/scale;
            if(SteamAccountNotice())return;
            BeginMenuPad();
            if(resetFocus){ GUI.FocusControl(null);resetFocus=false; }
            if(ViewingPlan)StationPlan();
            else if(Page==Page.Title) Title();
            else if(Page==Page.Graphics) VideoPanel();
            else if(Page==Page.Passenger) PassengerPanel();
            else if(Page==Page.Album)AlbumPanel();
            else if(Page==Page.Together && companionsOpen && online && !Recovering && !HasInvitation)CompanionPanel();
            else if(Page==Page.Signals)Signals();
            else if(Page==Page.Journal) Journal();
            else if(Page==Page.Tickets) TicketPanel();
            else if(Page==Page.Atlas) Atlas();
            else if(Page==Page.Other) Other();
            else if(InTokyo && (Page==Page.Ride||Page==Page.Chat)){if(!hidden && Page==Page.Ride)CityHud();NetworkHud();}
            else if(InTokyo && Page==Page.Pause)CityPause();
            else if(Page==Page.Ride || Page==Page.Chat)
            {
                if(!hidden) RideHud();
                NetworkHud();
            }
            else Menu();
            LensReadout();
            RecoveryHud();
            InviteFeedback();
            EndMenuPad();
        }

        void InviteFeedback()
        {
            if(Event.current.type!=EventType.Repaint || Page is not (Page.Title or Page.Together) ||
                HasInvitation || !room.CanOfferInvitation)return;
            string problem=invitePreview.Notice(Time.unscaledTimeAsDouble);
            if(problem==null)return;
            float x=width*.5f-318;
            Box(x,7,636,44,Charcoal,.97f,7);
            Center("Steam",x+8,7,84,44,17,Brass);
            Box(x+99,18,1,22,Brass,.65f);
            Center(L(problem),x+112,7,510,44,18,Linen);
        }

        void Menu()
        {
            Box(0,0,width,height,Navy,.58f);
            float x=width/2-280,y=height/2-350;
            Box(x,y,560,700,0x102c3a,.986f,23);
            string key=Page switch { Page.Pause=>"menu",Page.Options=>"settings",Page.Languages=>"language",Page.Board=>"timetable",_=>"social" };
            Write(L(key),x+35,y+24,465,62,37,Paper,true);
            x+=34;y+=98;
            if(Page==Page.Board) Departures(x,y);
            if(Page==Page.Pause)
            {
                if(Button(L("resume"),x,y,492,59,true)) Show(Page.Ride);
                if(Button(L("settings"),x,y+71,242,57)) Show(Page.Options);
                if(Button(L("album"),x+250,y+71,242,57))Show(Page.Album);
                if(!TokyoNetwork.Demo && Button(L("social"),x,y+140,492,57)) Show(Page.Together);
                Write(L("stamps"),x,y+232,391,44,22,Mint,true);
                if(Button(L("timetable"),x+285,y+224,207,49)) Show(Page.Board);
                for(int i=0;i<3;i++)
                {
                    float a=x+82+164*i;
                    bool done=(Rider.Stamps&(1<<i))!=0;
                    Box(a-47,y+292,94,94,done?Coral:0x345361,1,47);
                    Center(Line.Kanji[i],a-44,y+304,88,38,24);
                    Center("S0"+(i+1),a-45,y+337,90,32,16);
                    Center(NameAt(i),a-74,y+388,148,47,17);
                }
                Write(L("stampInfo"),x,y+434,481,35,16,Fog);
                Write(L("complete")+"    "+Rider.Journeys,x,y+468,455,37,17,Mint);
                if(Button(L("home"),x,y+519,492,53)) Home();
            }
            if(Page==Page.Options)
            {
                // Eight rows above Graphics. The default gamepad cursor lands
                // on Ride HUD, clear of the sound control in either launch mode.
                const int step=56;
                if(Row(L("language"),Words.Names[Text.Current],x,y)) Show(Page.Languages);
                if(Row(L("time"),L(Atmosphere.Hours[Hour]),x,y+step,!SharedClock))Hour=(Hour+1)%4;
                if(Row(L("weather"),L(Atmosphere.Skies[Weather]),x,y+2*step,!SharedClock))Weather=(Weather+1)%4;
                if(Row(L("season"),L(Atmosphere.Seasons[Season]),x,y+3*step,!SharedClock))Season=(Season+1)%4;
                if(Row(L("rideHud"),L(CompactHud?"hudCompact":"hudFull"),x,y+4*step))
                {
                    CompactHud=!CompactHud;
                    PlayerPrefs.SetInt(RideHudKey,CompactHud?1:0);
                    PlayerPrefs.Save();
                }
                if(Silent)SilentRow("volume",x,y+5*step,50);
                else if(Row(L("volume"),Mathf.RoundToInt(VolumeLevel*100)+"%",x,y+5*step))
                    VolumeLevel=(Mathf.RoundToInt(VolumeLevel*10)+1)%11*.1f;
                if(Row(L("look"),Look.ToString("F2")+"×",x,y+6*step)) Look=Look>=2 ? .5f:Look+.25f;
                if(Row(L("myPassenger"),"",x,y+7*step)) Show(Page.Passenger);
                Box(x+407,y+7*step+8,34,34,Palette[Coat],1,17);
                if(Button(L("graphics"),x,y+8*step,492,54))Show(Page.Graphics);
            }
            if(Page==Page.Languages)
                for(int i=0;i<10;i++)
                    if(Button(Words.Names[i],x+(i%2)*251,y+(i/2)*92,241,77,Text.Current==i,""))
                    { Text.Choose(i); Save(); Show(Page.Options); }
            if(Page==Page.Together) LobbyHud(x,y);
            if(Page!=Page.Pause && Button(L("back"),x,y+519,492,53,false,"‹")) Back();
        }

        void SilentRow(string key,float x,float y,float h=54)
        {
            Box(x,y,492,h,Navy,.92f,13);
            Write(L(key),x+21,y,300,h,20,Fog,true);
            Right(L("off"),x+329,y,142,h,18,Fog);
        }

        bool Row(string label,string value,float x,float y,bool enabled=true)
        {
            bool pressed=Button("",x,y,492,50,false,enabled?"›":"");
            // Fit translated labels and values independently.
            Write(label,x+21,y,string.IsNullOrEmpty(value)?372:206,50,21,Paper,true);
            Right(value,x+235,y,206,50,18,enabled?Mint:Fog);
            return enabled && pressed;
        }

        void RideHud()
        {
            var state=Train;
            bool here=state.Station==Rider.Station;
            bool train=Rider.Riding;
            float wait=Line.NextTrain(Clock,Rider.Station,out int trip);
            bool waiting=!train && wait>0;
            int place=train?(state.Stopped?state.Station:state.Trip.To):Rider.Station;
            float seconds=waiting?wait:state.Remaining;
            Box(29,28,374,106,Navy,.935f,16);
            Box(46,45,69,69,Station.Colours[place],1,14);
            Center("S0"+(place+1),46,45,69,69,24);
            Write(train&&!state.Stopped?L("next"):L("route"),132,39,243,32,16,Mint,true);
            Write(NameAt(place),131,63,243,55,32,Paper,true);
            Box(width-276,28,247,106,Navy,.935f,16);
            Write(LocalTime,width-255,37,107,47,27,Paper,true);
            Right(ServiceName(waiting?trip:state.Index),width-153,39,103,43,17,Mint);
            Write(L(waiting||!state.Stopped?"arr":"dep"),width-255,80,138,35,16,Fog);
            Right(Seconds(seconds),width-120,77,70,40,19);
            if(train) {
                Box(29,148,165,42,Navy,.86f,10);
                Center(Mathf.RoundToInt(state.Speed*3.6f)+" km/h",29,148,165,42,18);
            }
            if(!train && Rider.Ticket)
            {
                Box(29,148,210,42,Mint,.95f,10);
                Center("✓   "+L("pass"),38,148,192,42,17,Navy);
            }
            float bottom=height-81;
            if(Rider.Prompt(state)==Action.None && (!train || Rider.Seat<0))
            {
                string hint=L(!Rider.Ticket?"find":!Rider.Inside?"gate":!train?"platform":"relax");
                if(waiting && Rider.Inside) hint=(SharedClock?"":"[ F ]    ")+L("wait");
                Box(29,bottom,372,53,Navy,.91f,12);
                Box(43,bottom+17,5,19,Mint,1,3);
                Write(hint,63,bottom,321,53,18,Paper,true);
            }
            CameraHint(width-919,bottom,178,53,true);
            Box(width-733,bottom,704,53,Navy,.91f,12);
            Center("WASD   "+L("move")+"      TAB   "+L("camera")+"      M   "+L("timetable")+"      H   HUD      ESC   "+L("menu"),width-716,bottom,670,53,16,Paper);
            if(Rider.Inside && !train && !Rider.Stamped && Vector3.Distance(Rider.Feet,Passenger.Stand)>1.92f)
            {
                var p=View.WorldToViewportPoint(Passenger.Stand+Vector3.forward*Line.Stops[Rider.Station]+Vector3.up*2);
                if(p.z>0 && p.z<18 && p.y<.78f && p.y>.25f)
                {
                    Box(p.x*width-19,(1-p.y)*height-19,38,38,Coral,.95f,19);
                    Center("印",p.x*width-18,(1-p.y)*height-19,36,38,21);
                }
            }
            if(!train)
            {
                var aim=!Rider.Ticket ? Passenger.Machine+Vector3.up*1.84f :
                    !Rider.Inside ? new Vector3(-9.5f,1.95f,0) : new Vector3(-1.91f,1.66f,Line.NearestDoor(Rider.Feet.z));
                if(Rider.Prompt(state)==Action.None) Beacon(aim+Vector3.forward*Line.Stops[Rider.Station]);
            }
            Center("•",width*.5f-15,height*.5f-15,30,30,18);
            Action verb=Rider.Prompt(state);
            if(verb!=Action.None)
            {
                string msg=L(verbs[(int)verb])+(verb==Action.Buy?"   ¥420":"");
                float left=width*.5f-171;
                Box(left,height-181,342,63,Navy,.956f,16);
                Box(left+12,height-170,42,41,Mint,1,9);
                Center("E",left+12,height-170,42,41,22,Navy);
                Center(msg,left+61,height-181,267,63,20);
            }
            if(noticeUntil>Time.unscaledTime)
                Banner(L(notice)+(notice=="pass"?"   ¥420   ·   ¥"+Rider.Credits:""));
            else if(train||here)
            {
                if(state.Stopped && state.Remaining<5.25f) Banner(L("closing"));
                else if(!state.Stopped && state.Remaining<8) Banner(string.Format(L("arrival"),NameAt(state.Trip.To)));
                else if(!state.Stopped && state.Time<state.Trip.Dwell+6) Banner(string.Format(L("depart"),NameAt(state.Trip.To)));
            }
        }


        void Beacon(Vector3 point)
        {
            Vector3 p=View.WorldToViewportPoint(point);
            if(p.z<0) p.x=p.x>.5f?-.1f:1.1f;
            float a=Mathf.Clamp(width*p.x,52,width-52),b=Mathf.Clamp(height*(1-p.y),216,height-219);
            Box(a-28,b-24,56,48,Navy,.89f,19);
            Center(p.x<.015f?"←":p.x>.985f?"→":Mathf.CeilToInt(Vector3.Distance(point,Position))+" m",a-25,b-24,50,48,17,Mint);
        }

        void Banner(string text)
        {
            // An active transfer ticket occupies the top centre, including
            // its rider count. Keep the station call readable underneath.
            float y=InTokyo && TicketActive && !recording && !ReadingMap && noticeUntil<=Time.unscaledTime?155:49;
            Box(width*.5f-245,y,490,56,Navy,.94f,14);
            Center(text,width*.5f-228,y,456,56,18);
        }
        partial void LobbyHud(float x,float y);
        partial void NetworkHud();
        static readonly int[] Palette={0x3e8394,0x953f36,0xe5a94e,0x535a7a,0x476654,0xdfd1c1};
    }
}
