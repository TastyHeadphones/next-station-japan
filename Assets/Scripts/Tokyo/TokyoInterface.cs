using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    public sealed partial class Journey
    {
        const int Charcoal=0x161d20, Linen=0xf7eed9, Rust=0xb33326, Dim=0x8a8c84, Brass=0xf3bf62;
        string Call(TokyoStop s) => Text.Current==7||Text.Current==1?s.Name:s.Roman;
        string Route(TokyoLine l)=>Text.Current==7||Text.Current==1?l.Name:l.Roman;
        string Towards(TokyoLine l,int station,int direction)
        {
            if(l.Circular)return l.Direction(station,direction)+"  "+Call(l.Stops[l.Neighbour(station,direction)]);
            return Call(l.Stops[direction>0?l.Count-1:0]);
        }

        bool TicketButton(string label,float x,float y,float w,float h,bool primary=false,string end="›")
        {
            Rect area=R(x,y,w,h);
            bool hover=area.Contains(MenuPointer);
            Box(x,y,w,h,primary?(hover?0xda4e36:Rust):(hover?0x343e41:Charcoal),primary?1:.91f,4);
            float slot=end.Length>1?62:26;
            Write(label,x+20,y,w-(end==""?40:37+slot),h,20,Linen,true);
            Right(end,x+w-16-slot,y,slot,h,end.Length>1?17:23,primary?Linen:Brass);
            return MenuButton(area,GUIContent.none,GUIStyle.none);
        }

        // The solo feature is a normal free ride, with the same route,
        // boarding and journal rules as a visit from the atlas.
        void StartYamanote()
        {
            if(Page==Page.Title && !TokyoNetwork.Demo && !SampleTrip.Active && !SampleTrip.GroupRides)
                Visit("JY","原宿");
        }

        void StartSelection()
        {
            if(Page!=Page.Title || !SampleTrip.Active)Visit(selected.Code,selected.Stops[start].Name,sign);
            else if(SampleTrip.Pair)Show(Page.Together);
            else StartTicket(SampleTrip.Ticket);
        }

        // A regular line visit, walk or souvenir is not a transfer stamp.
        // The supervised samples keep their original ticket 02 assignment.
        public static TransferTicket FirstTripCard(TravelJournal book,SampleTrip.Mode mode)=>
            mode==SampleTrip.Mode.Standard && book?.TicketCount==0?book.Tickets[0]:null;

        // Only a title suggestion. Use this edition's journal, including
        // stamps copied from the demo. Either direction credits the same hub.
        // There is no additional save state and no dependency on a live trip.
        public static TransferTicket TitleTripCard(TravelJournal book,SampleTrip.Mode mode)
        {
            if(book==null || mode!=SampleTrip.Mode.Standard || book.TicketCount==book.Tickets.Length)return null;
            if(book.TicketCount==0)return FirstTripCard(book,mode);
            TransferTicket firstMissing=null,extra=null;
            foreach(var t in book.Tickets)
            {
                if(book.HasStamp(t))continue;
                firstMissing??=t;
                if(t.Ordinal<=TransferTickets.DemoTotal)continue;
                if(!NewInterchange(book,t))continue;
                // Ticket 01 ends at Tokyo. On 13 it is the interchange.
                if(t.First.Stops[t.FirstHub].Name=="東京")return t;
                extra??=t;
            }
            return extra??firstMissing;
        }

        public static bool NewInterchange(TravelJournal book,TransferTicket t)
        {
            if(book.TicketCount==0)return false;
            var hub=t.First.Stops[t.FirstHub].Name;
            foreach(var other in book.Tickets)
                if(other.First.Stops[other.FirstHub].Name==hub && book.HasStamp(other))return false;
            return true;
        }

        // The printed guide has direction-specific details for ten trips.
        // For the remaining Ōtemachi trips name the final stamp stop instead.
        public static string TitleTripCue(int number)=>number switch
        {
            1=>"journeyRedWalk", 2=>"journeyGreenWalk",
            9=>"journeyWestWalk", 10=>"journeyPlazaWalk",
            11=>"journeyIslandWalk", 12=>"journeyRiverWalk",
            13=>"journeyArcadeWalk", 14=>"journeySouthWalk",
            15=>"journeyUpperWalk", 16=>"journeyClimbWalk",
            _=>"ticketFinish"
        };

        void TitleTripChange(float x,float y,TransferTicket t)
        {
            if(Event.current.type!=EventType.Repaint)return;
            void Platform(float left,TokyoLine line,int stop,int direction)
            {
                int track=InterchangeTrack.Number(line,stop,direction);
                Box(x+left,y+185,34,34,line.Colour,1,17);
                Box(x+left+5,y+190,24,24,Linen,1,12);
                Center(line.Code,x+left+5,y+190,24,24,15,Charcoal);
                Write(string.Format(L("changeTrack"),track),x+left+43,y+184,111,36,19,Linen,true);
            }
            Platform(62,t.First,t.FirstHub,t.FirstDirection);
            Center("→",x+221,y+182,50,38,25,Brass);
            Platform(288,t.Second,t.SecondHub,t.SecondDirection);
            var cue=TitleTripCue(t.Ordinal);
            string detail=cue=="ticketFinish"?L(cue)+"   ·   "+Call(t.Second.Stops[t.Destination]):L(cue);
            Explanation(detail,x+17,y+220,458,51,Linen);
        }

        public static Rect FirstTripArea(float canvasWidth,float canvasHeight)=>
            new(canvasWidth-552,canvasHeight-425,492,278);

        void SampleCard(float x,float y)=>RouteCard(x,y,journal.Tickets[SampleTrip.Ticket-1],false,false);

        // Use the same changing-line diagram on the title and inside the
        // private lobby. Take station names and route inks from the ticket.
        void RouteCard(float x,float y,TransferTicket t,bool titleCard,bool hover)
        {
            bool returning=titleCard && journal.TicketCount!=0;
            bool newHub=returning && NewInterchange(journal,t);
            if(titleCard)
            {
                if(hover)Box(x-4,y-4,500,286,Brass,1,9);
                Box(x,y+165,492,113,Charcoal,.97f,6);
                if(returning)TitleTripChange(x,y,t);
                else Explanation(L("ticketTip"),x+17,y+187,458,82,Linen);
            }
            else Box(x+3,y+6,492,178,Charcoal,.4f,6);
            Box(x,y,492,178,Linen,1,6);
            Box(x+401,y,91,178,0xebdcbf,1,6);
            for(int i=0;i<17;i++)Box(x+400,y+6+i*10,2,5,0xb9a88c);
            Box(x+394,y-7,14,14,Charcoal,1,7);
            Box(x+394,y+171,14,14,Charcoal,1,7);
            if(titleCard)
            {
                // A belongs to Start journey until the cursor reaches this card.
                if(menuPad.Active && hover)PreviewFace("A",x+20,y+7,30);
                else
                {
                    Box(x+18,y+9,34,26,hover?Rust:Charcoal,1,5);
                    Center(menuPad.Active?"›":"K",x+18,y+8,34,26,17,Linen);
                }
                Write(L("pairView"),x+62,y+7,newHub?142:171,30,17,Rust,true);
                InkStamp(t.Ordinal-1,x+410,y+95,72,0x9c866a);
            }
            else Write(L(SampleTrip.Pair?"sampleTwo":"sampleSolo"),x+21,y+7,212,30,17,Rust,true);
            if(newHub)
                Right(L("ticketFreshHub"),x+213,y+8,165,29,16,Rust);
            else Right("昭和 55 年 10 月",x+236,y+8,142,29,15,Charcoal);
            Box(x+21,y+41,357,2,0xdfd0b5);
            Center("乗 継",x+409,y+18,73,32,18,Charcoal);
            Center(Serial(t.Ordinal),x+409,y+46,73,55,39,Rust);
            if(!titleCard)
            {
                Box(x+421,y+116,51,26,Charcoal,1,13);
                Center("K",x+421,y+115,51,26,16,Linen);
            }
            Box(x+71,y+131,130,6,t.First.Colour);
            Box(x+201,y+131,130,6,t.Second.Colour);
            void Stop(TokyoStop stop,int left)
            {
                float half=returning?53:60;
                Center(stop.Name,x+left-half,y+48,2*half,44,26,Charcoal);
                Center(stop.Roman,x+left-60,y+89,120,28,16,Charcoal,false);
                Box(x+left-10,y+124,20,20,Charcoal,1,10);
                Box(x+left-6,y+128,12,12,Linen,1,6);
            }
            Stop(t.First.Stops[t.Origin],71);
            Stop(t.First.Stops[t.FirstHub],201);
            Stop(t.Second.Stops[t.Destination],331);
            Center("→",x+118,y+52,36,33,19,Rust);
            Center("→",x+248,y+52,36,33,19,Rust);
            // Leave room for the complete Yokosuka / Sōbu Rapid name.
            float extra=returning?48:0;
            Center(Route(t.First),x+74-extra,y+139,124+extra,31,15,Charcoal);
            Center(Route(t.Second),x+204,y+139,124+extra,31,15,Charcoal);
        }

        void Title()
        {
#if NSJ_STEAM_PLAYTEST
            if(!steam)
            {
                Box(0,0,width,height,Charcoal,.73f);
                float left=width*.5f-258,topEdge=height*.5f-173;
                Box(left,topEdge,516,346,Charcoal,.97f,9);
                Box(left,topEdge,516,6,Rust);
                Center("Next Station Japan",left+24,topEdge+37,468,57,36,Linen);
                Center("STEAM PLAYTEST   /   "+Application.version,left+24,topEdge+99,468,32,17,Brass);
                Explanation(L("playtestAccess"),left+42,topEdge+142,432,82,Linen);
                if(TicketButton(L("quit"),left+64,topEdge+249,388,56,true,""))Application.Quit();
                return;
            }
#endif
            GUI.DrawTexture(R(0,0,width*.632f,height),shade);
            // Keep the station boards in the backdrop from reading as menu
            // destinations. Leave the train and the ticket side untouched.
            GUI.DrawTexture(R(0,0,width*.53f,height),shade);
            float x=width*.057f, y=height*.213f;
            Box(x,55,37,37,Rust,1,19);
            Write("東 京     /     昭 和 五 十 五 年",x+54,49,288,44,19,Linen,true);
            Write("Next Station",x-5,y-28,574,103,81,Linen,true);
            Write("Japan",x-4,y+45,368,116,100,Linen,true);
#if NSJ_STEAM_PLAYTEST
            Write("STEAM PLAYTEST    /    "+Application.version,x+3,y+162,358,34,19,Brass,true);
#else
            Write(TokyoNetwork.Demo?"T O K Y O    1 9 8 0    /    D E M O":"T O K Y O     1 9 8 0",x+3,y+162,358,34,19,Brass,true);
#endif
            float top=y+219;
            if(TicketButton(L(SampleTrip.Pair?"social":"start"),x,top,338,52,true,"→"))StartSelection();
            if(TicketButton(L("tickets"),x,top+59,338,47,false,journal.TicketCount+"/"+journal.Tickets.Length))Show(Page.Tickets);
            if(TicketButton(L("atlas"),x,top+113,338,47))OpenAtlas();
            if(TicketButton(L("journal"),x,top+167,338,47))Show(Page.Journal);
            if(SampleTrip.Pair)
            {
                if(TicketButton(L("sampleSolo"),x,top+221,338,47,false,"02"))StartTicket(SampleTrip.Ticket);
            }
            else if(TokyoNetwork.Demo || SampleTrip.Solo)
            {
                if(TicketButton(L("tour"),x,top+221,338,47))StartWalk();
            }
            else if(!SampleTrip.GroupRides)
            {
                var loop=Network1980.Line("JY");
                int origin=loop.Index("原宿");
                string ride=Call(loop.Stops[origin])+"  →  "+Call(loop.Stops[loop.Neighbour(origin,1)]);
                if(TicketButton(ride,x,top+221,338,47,false,"JY"))StartYamanote();
            }
            else if(TicketButton(L("social"),x,top+221,338,47))Show(Page.Together);
            if(TicketButton(L("settings"),x,top+275,SampleTrip.Active?338:164,45,false,""))Show(Page.Options);
            if(!SampleTrip.Active && TicketButton(L("other"),x+174,top+275,164,45,false,""))Show(Page.Other);
            if(MenuButton(R(x,height-82,206,47),GUIContent.none,GUIStyle.none))
            {Show(Page.Options);Show(Page.Languages);}
            Write("◎   "+Words.Names[Text.Current]+"    ›",x,height-83,197,48,18,Linen,true);
            if(MenuButton(R(x+207,height-82,131,47),GUIContent.none,GUIStyle.none))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
            }
            Right(L("quit"),x+207,height-83,131,48,18,Linen);
            if(SampleTrip.Active)
            {
                SampleCard(width-552,height-228);
                if(MenuButton(R(width-552,height-228,492,178),GUIContent.none,GUIStyle.none))
                {
                    Show(Page.Tickets);
                    chosenTicket=SampleTrip.Ticket-1;
                }
                return;
            }
            float a=width-418,b=height-129;
            // This plaque belongs to Start journey, independent of the
            // transfer-ticket suggestion above it. Both halves open the atlas.
            Box(a-134,b,143,79,Charcoal,.96f,4);
            Explanation(L("ticketRoam"),a-127,b+5,120,68,Linen);
            Box(a,b,358,79,Linen,.96f,4);
            Box(a+16,b+17,6,45,selected.Colour);
            Write(selected.Stops[start].Name+"   "+selected.Stops[start].Roman,a+35,b+7,300,36,24,Charcoal,true);
            Write(Route(selected)+"    →    "+Towards(selected,start,sign),a+35,b+40,303,31,16,Charcoal);
            if(MenuButton(R(a-134,b,492,79),GUIContent.none,GUIStyle.none))OpenAtlas();
            if(Page!=Page.Title)return;
            var suggestion=TitleTripCard(journal,SampleTrip.Current);
            if(suggestion==null)return;
            var card=FirstTripArea(width,height);
            var hit=R(card.x,card.y,card.width,card.height);
            RouteCard(card.x,card.y,suggestion,true,hit.Contains(MenuPointer));
            if(MenuButton(hit,GUIContent.none,GUIStyle.none))
            {
                // Use the same review and Back path as K. Returning the stick
                // to neutral prevents cursor travel from passing the suggestion.
                Show(Page.Tickets);
                if(Journey11Pad)ticketDirections.Step(Vector2.zero,Vector2.up,Time.unscaledTime,true);
            }
        }

        void Other()
        {
            Box(0,0,width,height,Charcoal,.67f);
            float x=(width-468)/2,y=(height-361)/2;
            Box(x-31,y-33,530,420,Charcoal,.97f,7);
            Write(L("route"),x,y,480,54,34,Linen,true);
            Write("凪 海 電 鉄   /   潮 彩 線",x,y+53,420,31,16,Brass);
            if(TicketButton(L("start"),x,y+111,468,60,true))Begin();
            if(SampleTrip.GroupRides && TicketButton(L("social"),x,y+188,468,60))Show(Page.Together);
            if(TicketButton("‹   "+L("back"),x,y+276,468,57,false,""))Back();
        }

        void CityPause()
        {
            Box(0,0,width,height,Charcoal,.53f);
            float x=(width-453)/2,y=(height-558)/2;
            Box(x-31,y-33,515,623,Charcoal,.96f,7);
            Write(Trip.Stop.Name+"   "+Trip.Stop.Roman,x,y,453,51,31,Linen,true);
            Write(Route(Trip.Line)+"    →    "+Towards(Trip.Line,Trip.Index,Trip.Direction),x,y+51,441,33,18,Brass);
            if(TicketButton(L("resume"),x,y+106,453,60,true))Show(Page.Ride);
            if(TicketButton(L("atlas"),x,y+173,453,60))OpenAtlas();
            if(TicketButton(L("tickets"),x,y+240,224,60))Show(Page.Tickets);
            if(TicketButton(L("journal"),x+231,y+240,222,60))Show(Page.Journal);
            if(!SampleTrip.GroupRides)
            {
                if(TicketButton(L("tour"),x,y+307,453,60))StartWalk();
            }
            else if(TicketButton(L("social")+(online?"   "+(1+PeerCount)+"/"+SteamLobbyPolicy.Capacity:""),x,y+307,453,60))Show(Page.Together);
            if(TicketButton(L("settings"),x,y+374,224,60))Show(Page.Options);
            if(TicketButton(L("album"),x+231,y+374,222,60,false,"C"))Show(Page.Album);
            if(TicketButton(L("home"),x,y+441,453,60))Home();
            Write(L("complete")+"     "+Rider.Journeys,x,y+512,452,43,17,Fog);
        }

        // From alighting through the last platform crossing, the local
        // timetable belongs to a different service than the one we want.
        public bool GuidingTransfer=>InTokyo && Trip is {Riding:false,Transfer:not null} &&
            TicketActive && CurrentTicket.NeedsTransferWalk;
        public bool ShowTrainClock=>InTokyo && Trip!=null && !ReadingMap && !Trip.InPassage && !GuidingTransfer;

        void CityShortcuts(bool walking)
        {
            float bottom=height-72;
            var t=Trip;
            bool pad=NextRideAvailable?ArrivalPad:UnityEngine.InputSystem.Gamepad.current!=null;
            bool reverse=t.Transfer==null && !t.Riding && t.Line.Neighbour(t.Index,-t.Direction)>=0;
            if(CompactHud)
            {
                // Leave the lower left to the party bar and the centre
                // to contextual actions and the unfolded paper ticket.
                float space=Mathf.Min(422,width*.5f-264);
                if(!online)
                {
                    Box(26,bottom,space,46,Charcoal,.83f,4);
                    if(pad && NextRideAvailable)
                        Center("SELECT   "+L("atlas")+"      L3   "+L(Printing?"printing":"album")+"      B   "+L("menu"),37,bottom,space-22,46,16,Linen,false);
                    else Center("M   "+L("atlas")+"      "+(pad?"C / L3":"C")+"   "+L(Printing?"printing":"album")+
                        "      ESC   "+L("menu"),37,bottom,space-22,46,16,Linen,false);
                }
                if(NextRideAvailable){NextRideShortcut(width-26-space,bottom,space,pad);return;}
                string keys=t.Hub!=null && !t.Riding && !recording?(pad?"N / D-pad ↓":"N")+"   "+L("holdPlan"):
                    t.Seated?(pad?"B / D-pad ↑":"B")+"   "+L("holdMap"):"TAB   "+L("camera");
                if(reverse)keys+="      R   "+L("reverse");
                if(!walking && !SharedClock)keys+="      F   "+L("advance");
                else if(online)keys+="      ESC   "+L("menu");
                Box(width-26-space,bottom,space,46,Charcoal,.83f,4);
                Center(keys,width-15-space,bottom,space-22,46,16,Linen,false);
                return;
            }
            if(t.Hub!=null && !t.Riding)PlanHint();
            if(t.InPassage)return;
            Box(26,bottom,572,46,Charcoal,.83f,4);
            if(NextRideAvailable && pad)
                Center("LS  "+L("move")+"      Y  "+L("camera")+"      SELECT  "+L("atlas")+"      B  "+L("menu"),37,bottom,550,46,16,Linen,false);
            else Center("WASD  "+L("move")+"      TAB  "+L("camera")+"      M  "+L("atlas")+"      H  HUD      ESC  "+L("menu"),37,bottom,550,46,16,Linen,false);
            if(NextRideAvailable)
            {
                Box(606,bottom,192,46,Charcoal,.87f,4);
                Center((pad?"L3":"C")+"   "+L(Printing?"printing":"album"),614,bottom,176,46,16,Linen,false);
            }
            else CameraHint(606,bottom,192,46,false);
            if(NextRideAvailable){NextRideShortcut(width-445,bottom,419,pad);return;}
            string right=(SharedClock || walking?"J   "+L("journal"):"F   "+L("advance"))+(reverse?"       R   "+L("reverse"):"");
            Box(width-445,bottom,419,46,Charcoal,.83f,4);
            Center(right,width-433,bottom,395,46,16,Linen,false);
            if(t.Riding && t.Seated)
            {
                Box(width-445,bottom-52,419,42,Charcoal,.88f,5);
                Center((pad?"B  /  D-pad ↑":"B")+"    "+L("holdMap"),width-439,bottom-52,407,42,17,Linen,true);
            }
        }

        void CityHud()
        {
            var t=Trip;
            var l=t.Line;
            var stop=t.Moving&&t.Riding?t.Next:t.Stop;
            if(ReadingMap)
            {
                Box(26,26,410,56,Charcoal,.86f,5);
                Box(26,26,7,56,l.Colour);
                Write(Call(stop),46,33,370,42,22,Linen,true);
                if(noticeUntil>Time.unscaledTime)Banner(L(notice));
                return;
            }
            TicketHud();
            FareHud();
            if(t.Hub!=null && !t.Riding && (!CompactHud || !TicketActive || walkingTour))WalkHud();
            bool walking=!ShowTrainClock;
            CityShortcuts(walking);
            if(walking)
            {
                Box(26,26,352,76,Charcoal,.88f,5);
                string label=(t.Kanda==null?"B":"")+t.Transfer.Level+"F    "+L("switch");
                if(GuidingTransfer)label+="    ·    "+L("noTimeLimit");
                Write(label,46,32,312,29,16,Brass,true);
                Write(stop.Name+"   "+stop.Roman,46,56,312,39,23,Linen,true);
                if(noticeUntil>Time.unscaledTime)Banner(L(notice));
                return;
            }
            int h=CompactHud?76:94;
            Box(26,26,352,h,Charcoal,.88f,5);
            Box(26,26,7,h,l.Colour);
            string heading=NextRideAvailable?L("complete")+"   /   "+Route(l):t.Moving && t.Riding?L("next")+"   /   "+Route(l):
                Route(l)+"    →    "+Towards(l,t.Index,t.Direction);
            Write(heading,47,CompactHud?30:36,314,30,16,Brass,true);
            Write(stop.Name+"   "+stop.Roman,46,CompactHud?52:62,317,45,CompactHud?23:25,Linen,true);
            Box(width-237,26,211,h,Charcoal,.88f,5);
            int lower=CompactHud?62:73;
            // Only the simulated time of day is accelerated. Keep the
            // multiplier beside the clock, clear of the real-time countdown.
            int clockY=CompactHud?28:34;
            Write(LocalTime,width-222,clockY,63,39,21,Linen,true);
            Write("×"+DayRate,width-156,clockY,29,39,13,Fog,true);
            Right(NextRideAvailable?L("time"):t.Riding?Mathf.RoundToInt(t.Speed*3.6f)+" km/h":L(t.Moving?"nextTrain":"thisTrain"),width-125,clockY,85,39,16,Fog);
            if(NextRideAvailable)
                Center(L("noTimeLimit"),width-227,lower,191,32,17,Mint);
            else
            {
                Write(L(t.Moving?"arr":"dep"),width-219,lower,112,32,16,Linen);
                Right(Seconds(t.Remaining),width-107,lower,63,32,17,Brass);
                if(!t.Moving)
                {
                    // Show the full stop shrinking to zero, including when
                    // successive stations have the same scheduled dwell.
                    Box(width-225,20+h,187,3,Dim,.42f);
                    Box(width-225,20+h,187*Mathf.Clamp01(t.Remaining/t.Dwell),3,t.Remaining<5?0xff9068:Brass);
                }
            }
            Center("•",width/2-13,height/2-15,26,31,15);
            Vector3? beside=null;
            var act=CrossingDoor?Action.None:TokyoPrompt(out beside);
            string prompt=t.AtStairs?L("switch"):act!=Action.None?L(verbs[(int)act]):null;
            if(beside.HasValue)prompt=L("pairSit");
            if(act==Action.Board && OfferingWalk)prompt=L("paperSkip");
            if(act is Action.Board or Action.Leave && SuppressDoorPrompt)
            {
                if(act==Action.Leave && CurrentTicket.MayStepBack(Connection))
                {
                    // Show the reversible action only while a friend is
                    // outside at the boarding stop and this door is usable.
                    float x=width*.5f-188,y=height-(CompactHud?78:154);
                    Box(x,y,376,48,Charcoal,.9f,5);
                    Center(UnityEngine.InputSystem.Gamepad.current==null?"E":"E / A",x+6,y,58,48,18,Mint);
                    Center(L("stepBack"),x+68,y,297,48,17,Linen,false);
                }
                // A lost signal leaves an explicit solo choice. An earlier
                // train on a known split still shows the reason to wait.
                if(CanBoardSeparately)
                {
                    float x=width*.5f-191,y=height-(CompactHud?82:158);
                    Box(x,y,382,56,Charcoal,.95f,5);
                    Box(x,y+7,5,42,Brass);
                    Center(UnityEngine.InputSystem.Gamepad.current==null?"E":"E / A",x+8,y,58,56,18,Brass);
                    Center(L("boardSolo"),x+69,y,301,56,18,Linen,false);
                }
                else if(act==Action.Board && LetTrainPass)
                {
                    float x=width*.5f-184,y=height-(CompactHud?82:158);
                    Box(x,y,368,56,Charcoal,.95f,5);
                    Box(x,y+7,5,42,Trip.Line.Colour);
                    Center(L("pairHold"),x+10,y,348,56,19,Brass);
                }
                prompt=null;
            }
            if(act==Action.Board && NextRideAvailable)
            {
                // Keep a distinct, optional way to board alongside the
                // ticket book, including while the receipt is visible.
                float x=width*.5f-184,y=height-(CompactHud?84:158);
                Box(x,y,368,58,Charcoal,.93f,4);
                Box(x+10,y+10,98,38,0x39484b,1,4);
                Center(ArrivalPad?"RT":L("ticketSpace"),x+13,y+10,92,38,17,Linen);
                Write(L("ticketExplore"),x+120,y+2,236,27,17,Linen,true);
                Write(l.Code+"   →   "+Towards(l,t.Index,t.Direction),x+120,y+28,236,27,16,Mint,true);
                prompt=null;
            }
            if(prompt!=null && !(Fare?.Phase==CounterJourney.Step.Stamped && reveal>Time.unscaledTime && act==Action.Board))
            {
                float x=width*.5f-144,y=height-(CompactHud?82:158);
                Box(x,y,288,56,Charcoal,.93f,4);
                Box(x+9,y+9,38,38,Linen,1,3);
                Center(UnityEngine.InputSystem.Gamepad.current==null?"E":"E / A",x+9,y+9,38,38,19,Charcoal);
                Center(prompt,x+50,y,229,56,19,Linen);
            }
            if(noticeUntil>Time.unscaledTime)Banner(L(notice));
            else if(!NextRideAvailable && t.Closing && TicketPlatform!=PlatformCue.Closing)Banner(L("closing"));
            else if(t.Riding && t.Moving && t.Remaining<9)Banner(string.Format(L("arrival"),Call(t.Next)));
            else if(t.Riding && t.Moving && t.Time<t.Dwell+7)Banner(string.Format(L("depart"),Call(t.Next)));
        }

        // A door is still usable if the player chooses to travel separately.
        // On foot, the instruction to change lines takes priority even solo.
        public bool CanBoardSeparately=>Trip?.Prompt==Action.Board && MissingBoardingSignal &&
            TicketPlatform==PlatformCue.Hold;

        public bool SuppressDoorPrompt=>Trip!=null && TicketActive &&
            (Trip.Prompt==Action.Board && TicketPlatform!=PlatformCue.Board ||
             Trip.Prompt==Action.Leave && (CurrentTicket.ThroughStop || MissingBoardingSignal) ||
             ConflictingDoorHint(Trip.Prompt,CurrentTicket.Phase,Connection));

        public static bool ConflictingDoorHint(Action action,TransferPhase phase,DepartureCue cue)
        {
            if(action==Action.Board)return phase==TransferPhase.Walk || cue==DepartureCue.WaitHere;
            return action==Action.Leave && phase is TransferPhase.RideFirst or TransferPhase.RideSecond &&
                cue is DepartureCue.Regroup or DepartureCue.Together or DepartureCue.OnboardWait;
        }

        void SelectLine(TokyoLine l)
        {
            string station=selected.Stops[start].Name;
            int found=l.Connection(station);
            selected=l;
            start=Mathf.Max(0,found);
            sign=start==l.Count-1?-1:1;
            stopScroll=Mathf.Max(0,(start-4)*43);
            int row=Network1980.Lines.IndexOf(l);
            if(row<routeScroll/47||row>routeScroll/47+9)routeScroll=Mathf.Max(0,row-3)*47;
        }

        // A geographic stop diagram, independent of the railway's period maps.
        void Diagram(float x,float y,float w,float h)
        {
            Vector2 lo=selected.Stops[0].Location,hi=lo;
            foreach(var stop in selected.Stops)
            {
                lo=Vector2.Min(lo,stop.Location);
                hi=Vector2.Max(hi,stop.Location);
            }
            float zoom=Mathf.Min((w-48)/Mathf.Max(1,hi.x-lo.x),(h-44)/Mathf.Max(1,hi.y-lo.y));
            Vector2 Point(int i)
            {
                Vector2 p=(selected.Stops[i].Location-(hi+lo)*.5f)*zoom;
                return new Vector2(x+w*.5f+p.x,y+h*.5f-p.y);
            }
            Box(x,y,w,h,0xe9e2d0,1,3);
            for(int i=1;i<selected.Stops.Count;i++)
            {
                Vector2 a=Point(i-1),d=Point(i)-a;
                var saved=GUI.matrix;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a*scale);
                Box(a.x,a.y-2,d.magnitude,4,selected.Colour);
                GUI.matrix=saved;
            }
            for(int i=0;i<selected.Count;i++)
            {
                var p=Point(i);
                float r=i==start?8:3.9f;
                Box(p.x-r,p.y-r,r*2,r*2,Charcoal,1,r);
                Box(p.x-r+2,p.y-r+2,r*2-4,r*2-4,i==start?Rust:Linen,1,r);
                if(MenuButton(R(p.x-r-2,p.y-r-2,r*2+4,r*2+4),GUIContent.none,GUIStyle.none))
                {start=i;stopScroll=Mathf.Max(0,(i-4)*43);}
            }
        }

        int ListStart(float x,float y,float w,int count,int page,float gap,ref float scroll)
        {
            scroll+=MenuPadScroll(R(x,y,w,page*gap))*gap;
            var e=Event.current;
            if(e.type==EventType.ScrollWheel && R(x,y,w,page*gap).Contains(e.mousePosition))
            {scroll+=Mathf.Sign(e.delta.y)*gap*2;e.Use();}
            if(count>page)
            {
                if(TicketButton("↑",x,y+page*gap+7,w*.5f-3,39,false,""))scroll-=page*gap;
                if(TicketButton("↓",x+w*.5f+3,y+page*gap+7,w*.5f-3,39,false,""))scroll+=page*gap;
                Right((Mathf.RoundToInt(Mathf.Clamp(scroll/gap,0,count-page))+1)+" / "+count,x+40,y+page*gap+7,w*.5f-57,39,15,Fog);
            }
            scroll=Mathf.Clamp(scroll,0,Mathf.Max(0,count-page)*gap);
            return Mathf.RoundToInt(scroll/gap);
        }

        void Atlas()
        {
            float left=(width-1222)/2,top=(height-732)/2;
            Box(0,0,width,height,0x0c1215,.77f);
            Box(left,top,1222,732,Charcoal,.983f,8);
            float x=left+32,y=top+103;
            Box(x,top+28,30,30,Rust,1,15);
            Write("東京    1980     /     "+L("atlas"),x+48,top+17,804,50,28,Linen,true);
            if(TicketButton("‹   "+L("back"),left+1029,top+19,160,44,false,""))Back();
            Box(x,top+77,1158,1,Dim,.43f);
            Write(L("lines"),x,y,338,30,17,Brass,true);
            Write(L("place"),x+362,y,330,30,17,Brass,true);
            Right(selected.Operator,left+766,top+29,234,30,17,Brass);
            y+=41;
            int row=ListStart(x,y,333,Network1980.Lines.Count,11,47,ref routeScroll);
            for(int i=row;i<Mathf.Min(row+11,Network1980.Lines.Count);i++)
            {
                var l=Network1980.Lines[i];
                float a=y+(i-row)*47;
                Rect area=R(x,a,333,44);
                bool over=area.Contains(MenuPointer),on=l==selected;
                Box(x,a,333,44,on?Linen:over?0x41474b:0x242d30,1,3);
                Box(x+9,a+8,6,28,l.Colour);
                Write(Route(l),x+25,a,215,44,18,on?Charcoal:Linen,on);
                Right(L(l.National?"railway":"subway"),x+242,a,79,44,13,on?Charcoal:Fog);
                if(MenuButton(area,GUIContent.none,GUIStyle.none))SelectLine(l);
            }
            float sx=x+362;
            row=ListStart(sx,y,344,selected.Count,12,43,ref stopScroll);
            for(int i=row;i<Mathf.Min(row+12,selected.Count);i++)
            {
                var station=selected.Stops[i];
                float a=y+(i-row)*43;
                Rect area=R(sx,a,344,41);
                bool on=start==i;
                Box(sx,a,344,41,on?Linen:area.Contains(MenuPointer)?0x41474b:0x242d30,1,3);
                Box(sx+10,a+15,11,11,selected.Colour,1,6);
                Write(station.Name,sx+32,a,131,41,18,on?Charcoal:Linen,on);
                Right(station.Roman,sx+164,a,166,41,16,on?Charcoal:Fog);
                if(MenuButton(area,GUIContent.none,GUIStyle.none))start=i;
            }
            float a0=x+736,b0=top+100;
            Diagram(a0,b0,422,213);
            var stop=selected.Stops[start];
            if(selected.Neighbour(start,sign)<0)sign=-sign;
            Write(stop.Name+"   "+stop.Roman,a0,b0+219,422,47,25,Linen,true);
            if(TicketButton("→  "+Towards(selected,start,sign),a0,b0+269,422,48,false,
                selected.Neighbour(start,-sign)<0?"":"↔")&&selected.Neighbour(start,-sign)>=0)sign=-sign;
            var transfers=Network1980.Transfers[stop.Name];
            Write(L("switch"),a0,b0+323,402,37,16,Brass,true);
            int slot=0;
            foreach(var l in transfers)
            {
                if(l==selected)continue;
                float a=a0+(slot%2)*215,b=b0+364+(slot/2)*48;
                Box(a,b,207,43,0x343e41,1,3); Box(a,b,5,43,l.Colour);
                var link=l.Stops[l.Connection(stop.Name)];
                Write(Route(l)+(link.Name==stop.Name?"":"  ·  "+Call(link)),a+15,b,181,43,16,Linen);
                if(MenuButton(R(a,b,207,43),GUIContent.none,GUIStyle.none)){SelectLine(l);break;}
                slot++;
            }
            if(slot==0)Write("—",a0,b0+361,180,41,21,Dim);
            if(TicketButton(L("start"),a0,top+647,422,59,true,"→"))Visit(selected.Code,stop.Name,sign);
        }
    }
}
