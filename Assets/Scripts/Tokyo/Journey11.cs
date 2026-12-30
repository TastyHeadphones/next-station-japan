using UnityEngine;
using UnityEngine.InputSystem;

namespace Shiosai
{
    public sealed partial class Journey
    {
        // This is a page in the demo's ticket book. No full-network ticket,
        // journey state or collectible is created when opening the photographs.
        bool PreviewUnlocked=>TokyoNetwork.Demo && !SharedClock && !SampleTrip.Active &&
            !TicketActive && !CarryingFare && journal!=null && journal.TicketCount>0;
        public bool CanPreviewJourney11=>Page==Page.Tickets && PreviewUnlocked && !confirmTrip;
        public bool CanPreviewArrival=>Page==Page.Ride && PreviewUnlocked && !online &&
            NextRideAvailable && !CrossingDoor && !overlayActive && !ViewingPlan && !hidden;
        public bool ArrivalPreview {get;private set;}
        public int Journey11Page {get;private set;}
        public bool Journey11Details {get;private set;}
        public bool Journey11Alternate {get;private set;}
        public bool Journey11Pad {get;private set;}
        public int Journey11Focus {get;private set;}
        int enlargedRow=-1;
        const int Journey11Pages=4;
        // Always side A of the printed guide, even if the player last saw B.
        public const int Journey11ExampleRow=2;
        const string CrossingPrint="Journey11/Crossing";
        Texture2D journeyPhoto,journeyInset;

        // RB is unused in the offline ride. Y remains the camera switch.
        // Enter the illustrated guide directly, without browsing or selecting
        // any playable ticket. The normal book uses its own existing entry.
        bool ArrivalPreviewInput(Gamepad pad)
        {
            if(!CanPreviewArrival)return false;
            bool shoulder=pad?.rightShoulder.wasPressedThisFrame==true;
            if(!shoulder && !Press(Key.P))return false;
            if(Press(Key.E) || Press(Key.Space) || Press(Key.M) || pad!=null &&
               (pad.buttonSouth.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame ||
                pad.buttonNorth.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame))return false;
            return OpenArrivalPreview(shoulder);
        }

        public bool OpenArrivalPreview(bool pad)
        {
            if(!CanPreviewArrival)return false;
            ArrivalPreview=true;
            arrivalKeyboard=!pad;
            Show(Page.Tickets);
            Journey11Pad=pad;
            Cursor.visible=!pad;
            ticketDirections.Step(Vector2.zero,Vector2.up,Time.unscaledTime,true);
            PreviewJourney11(4);
            ToggleJourney11Details();
            return true;
        }

        void ArrivalShortcut(float x,float y,float span,bool pad)
        {
            Box(x,y,span,55,Charcoal,.86f,4);
            Box(x+9,y+10,52,35,0x39484b,1,4);
            Center(pad?"RB":"P",x+9,y+10,52,35,18,Linen);
            Write(L("journeyPreview"),x+74,y+1,span-85,28,17,Linen,true);
            Write(L("journeyArrival"),x+74,y+26,span-85,26,16,Mint);
        }

        // The four controls use rows 1–4 of printed side A. Row zero is
        // Ōtemachi, already available in the demo, and means no focus here.
        public static Rect ArrivalRow(int row)
        {
            if(row<1 || row>4)throw new System.ArgumentOutOfRangeException(nameof(row));
            return new Rect(24,436+(row-1)*47,928,44);
        }

        public static int ArrivalRowFocus(int row,int direction)
        {
            if((uint)row>4)throw new System.ArgumentOutOfRangeException(nameof(row));
            if(direction is not (-1 or 1))throw new System.ArgumentOutOfRangeException(nameof(direction));
            if(row==0)return direction>0?1:4;
            return 1+(row+direction+3)%4;
        }

        void ArrivalExample(int row=Journey11ExampleRow)
        {
            if(!ArrivalPreview || !Journey11Details || Journey11Alternate || enlargedRow>=0 ||
               row<1 || row>4 || !CanPreviewJourney11)return;
            enlargedRow=Journey11Focus=row;
            menuPad.ClearActions();
            GUIFocusReset();
        }

        void Journey11Button(float x,float y)
        {
            var area=R(x,y,362,58);
            bool hover=area.Contains(MenuPointer);
            Box(x,y,362,58,hover?Paper:Linen,1,4);
            // Two offset prints with a train and a rising sun. No photo loads
            // until the player deliberately opens the preview.
            Box(x+16,y+13,36,27,0xa99983,1,2);
            Box(x+21,y+17,36,28,Charcoal,1,2);
            Box(x+23,y+19,32,20,0x96bfd0);
            Box(x+43,y+21,8,8,0xc5462f,1,4);
            Box(x+23,y+29,32,9,0xeeb72b);
            for(int i=0;i<4;i++)Box(x+25+i*8,y+30,5,5,Charcoal);
            Write(L("journeyPreview"),x+71,y,235,58,20,Charcoal,true);
            if(Journey11Pad)PreviewFace("Y",x+315,y+14,30);
            else
            {
                Box(x+315,y+14,31,30,hover?Rust:Charcoal,1,4);
                Center("P",x+315,y+14,31,30,17,Linen);
            }
            if(MenuButton(area,GUIContent.none,GUIStyle.none))PreviewJourney11();
        }

        public bool PreviewJourney11(int page=1)
        {
            if(page<0 || page>Journey11Pages || page!=0 && !CanPreviewJourney11)return false;
            if(page==Journey11Page)return page==0 || page==4 || journeyPhoto!=null;
            if(page==0 || page==4)journeyPhoto=null;
            else
            {
                string key=page switch {
                    1=>"Journey11/Local",2=>CrossingPrint,
                    _=>"Journey11/Rapid"
                };
                var image=Resources.Load<Texture2D>(key);
                if(!image)return false;
                journeyPhoto=image;
            }
            if(page==0 || page==4)Journey11Focus=0;
            if(page==0)
            {
                journeyInset=null;
                ArrivalPreview=false;
            }
            Journey11Page=page;
            Journey11Details=false;
            enlargedRow=-1;
            Journey11Alternate=false;
            menuPad.ClearActions();
            GUIFocusReset();
            return true;
        }

        void TurnJourney11(int direction)=>
            PreviewJourney11(1+(Journey11Page-1+direction+Journey11Pages)%Journey11Pages);

        void ToggleJourney11Details()
        {
            if(ArrivalPreview && Journey11Details)
            {
                if(enlargedRow<0)
                {
                    arrivalKeyboard=Press(Key.Escape) || Press(Key.K) || !Journey11Pad;
                    Show(Page.Ride);
                    return;
                }
                enlargedRow=-1;
                menuPad.ClearActions();
                GUIFocusReset();
                return;
            }
            if(!Journey11Details && (Journey11Page==0 || !CanPreviewJourney11))return;
            Journey11Details=!Journey11Details;
            enlargedRow=-1;
            menuPad.ClearActions();
            GUIFocusReset();
        }

        // Both overlays share the book's Back/Escape handler. A row is a
        // position on this printed side, never a playable ticket selection.
        public static (int digit,Rect bounds) PreviewRow(int row)
        {
            if((uint)row>=5)throw new System.ArgumentOutOfRangeException(nameof(row));
            return (row+1,new Rect(8,70+106*row,1244,106));
        }

        void EnlargeJourney(int row)
        {
            if(Journey11Page!=4 || Journey11Details || !CanPreviewJourney11 || (uint)row>=5)return;
            ToggleJourney11Details();
            Journey11Focus=enlargedRow=row;
        }

        // The guide is printed on both sides. The details overlay may cover
        // either side, but closing the book or turning a page resets it.
        void FlipJourney11Guide()
        {
            if(Journey11Page!=4 || Journey11Details || !CanPreviewJourney11)return;
            Journey11Alternate=!Journey11Alternate;
            menuPad.ClearActions();
            GUIFocusReset();
        }

        // Keep the last input through neutral frames and releases.
        public static bool PreviewPadMode(bool wasPad,bool connected,bool padAction,bool desktopAction)=>
            connected && !desktopAction && (wasPad || padAction);

        public static int AdjacentPreviewRow(int row,int direction)
        {
            if((uint)row>=5)throw new System.ArgumentOutOfRangeException(nameof(row));
            if(direction is not (-1 or 1))throw new System.ArgumentOutOfRangeException(nameof(direction));
            return (row+direction+5)%5;
        }

        void TurnPreview(int direction)
        {
            if(!Journey11Details){TurnJourney11(direction);return;}
            if(enlargedRow<0)return;
            Journey11Focus=enlargedRow=AdjacentPreviewRow(enlargedRow,direction);
            menuPad.ClearActions();
            GUIFocusReset();
        }

        void Journey11Keys()
        {
            if(ArrivalPreview && enlargedRow<0)
            {
                if(Press(Key.P) || ticketY)ArrivalExample();
                else if(ticketStep.y!=0)Journey11Focus=ArrivalRowFocus(Journey11Focus,-ticketStep.y);
                else if(ticketConfirm)
                {
                    // A carried into a fresh leaflet has no selected action.
                    // Give the first row focus before accepting a fresh press.
                    if(Journey11Focus==0)Journey11Focus=1;
                    else ArrivalExample(Journey11Focus);
                }
                else for(int row=1;row<=4;row++)
                    if(Press((Key)((int)Key.Digit1+row-1))){ArrivalExample(row);break;}
                return;
            }
            if(Press(Key.D) || ticketY)ToggleJourney11Details();
            else if(Press(Key.LeftArrow) || ticketHorizontal<0)TurnPreview(-1);
            else if(Press(Key.RightArrow) || ticketHorizontal>0)TurnPreview(1);
            else if(Journey11Details)return;
            else if(Journey11Page==4)
            {
                if(Press(Key.F) || ticketX)FlipJourney11Guide();
                else if(ticketConfirm)EnlargeJourney(Journey11Focus);
                else if(ticketStep.y!=0)Journey11Focus=AdjacentPreviewRow(Journey11Focus,-ticketStep.y);
                else for(int row=0;row<5;row++)
                    if(Press((Key)((int)Key.Digit1+PreviewRow(row).digit-1))){EnlargeJourney(row);break;}
            }
        }

        void PreviewFace(string key,float x,float y,float size)
        {
            int colour=key switch{"A"=>0x12634c,"B"=>Rust,"X"=>0x1a5681,_=>Brass};
            Box(x,y,size,size,Charcoal,1,size/2);
            Box(x+2,y+2,size-4,size-4,colour,1,size/2-2);
            Center(key,x,y,size,size,size*.59f,key=="Y"?Charcoal:Paper);
        }

        // B/Esc goes back one layer. Only the platform leaflet itself
        // returns directly to the ride. Its larger label needs a full tab.
        public static (string key,int width) PreviewBackTarget(bool arrival,bool overlay)=>
            overlay?("journeyPreviewBack",326):arrival?("pairReturn",326):("back",228);

        bool PreviewBack(float x,float y,bool overlay)
        {
            var (key,w)=PreviewBackTarget(ArrivalPreview,overlay);
            Rect target=R(x,y,w,56);
            Box(x,y,w,56,target.Contains(MenuPointer)?0x365256:0x243837,1,4);
            if(Journey11Pad)PreviewFace("B",x+12,y+10,36);
            else
            {
                Box(x+10,y+12,44,32,Charcoal,1,4);
                Center("Esc",x+10,y+12,44,32,16,Brass);
            }
            Write(L(key),x+65,y,w-78,56,20,Linen,true);
            if(!MenuButton(target,GUIContent.none,GUIStyle.none))return false;
            Back();
            return true;
        }

        // Shoulder keys turn photographs or browse the five tickets on
        // the open side. Print the next ticket number and interchange here.
        bool PreviewArrow(int direction,float x,float y,bool examples)
        {
            float w=examples?449:116;
            bool left=direction<0;
            Rect area=R(x,y,w,56);
            Box(x,y,w,56,area.Contains(MenuPointer)?Paper:Linen,1,4);
            float arrow=examples?(left?x:x+w-116):x;
            if(Journey11Pad)
            {
                float shoulder=arrow+(left?10:53);
                Box(shoulder,y+12,53,32,Charcoal,1,8);
                Center(left?"LB":"RB",shoulder,y+12,53,32,18,Linen);
                arrow+=left?29:-29;
            }
            Center(left?"←":"→",arrow,y,116,56,29,Charcoal);
            if(examples)
            {
                var t=TransferExample(AdjacentPreviewRow(enlargedRow,direction),Journey11Alternate);
                string name=t.hub.Split('|')[Text.Current is 1 or 7?0:1];
                Center("No. "+Serial(t.number)+"   ·   "+name,x+(left?116:8),y,325,56,21,Charcoal);
            }
            if(!MenuButton(area,GUIContent.none,GUIStyle.none))return false;
            TurnPreview(direction);
            return true;
        }

        void Journey11Card()
        {
            const int ink=0x293536, muted=0x635744, stub=0xeee1c5;
            float x=(width-1260)*.5f,y=(height-760)*.5f;
            int page=Journey11Page;
            Box(0,0,width,height,Charcoal,.97f);
            Box(x+3,y+6,1260,674,0x090f13,.6f,6);
            Box(x,y,1260,674,Linen,1,6);
            Box(x+974,y,286,674,stub,1,6);
            for(int i=0;i<54;i++)Box(x+973,y+13+i*12,2,7,0xb4a484);
            Box(x+963,y-11,22,22,Charcoal,1,11);
            Box(x+963,y+663,22,22,Charcoal,1,11);

            if(Journey11Details)
            {
                if(enlargedRow>=0){Journey11Enlarged(x,y);return;}
                Write(L("journeyDetails"),x+24,y+6,ArrivalPreview?382:670,59,30,ink,true);
                if(!ArrivalPreview)Right("昭 和  55 年  10 月",x+723,y+13,229,45,19,muted);
                Journey11Guide(x,y);
                return;
            }
            if(page==4)Journey11Transfers(x,y);
            else Journey11Print(x,y,page);

            if(PreviewBack(x,y+696,false))return;
            Rect details=R(x+246,y+696,598,56);
            bool hover=details.Contains(MenuPointer);
            Box(x+246,y+696,598,56,hover?Paper:Brass,1,4);
            Center(L("journeyDetails"),x+306,y+696,478,29,20,Charcoal);
            if(Journey11Pad)PreviewFace("Y",x+802,y+698,30);
            else
            {
                Box(x+805,y+701,28,22,Charcoal,1,4);
                Center("D",x+805,y+701,28,22,16,Linen);
            }
            Center(L("journeyScope"),x+255,y+721,Journey11Pad?536:580,29,18,Charcoal,false);
            if(MenuButton(details,GUIContent.none,GUIStyle.none)){ToggleJourney11Details();return;}
            Center(Serial(page)+"   /   "+Serial(Journey11Pages),x+995,y+691,129,46,21,Linen);
            for(int i=0;i<Journey11Pages;i++)Box(x+1004+i*29,y+741,23,4,page==i+1?Brass:muted);
            if(PreviewArrow(-1,x+862,y+696,false))return;
            PreviewArrow(1,x+1144,y+696,false);
        }

        void Journey11Print(float x,float y,int page)
        {
            const int ink=0x293536, muted=0x635744, tan=0xd9c9a8, stub=0xeee1c5;
            Box(x+24,y+17,114,39,Rust,1,2);
            Center("No.  11",x+24,y+17,114,39,21,Linen);
            Write(L("journeyPreview"),x+159,y+6,548,59,30,ink,true);
            Right("昭 和  55 年  10 月",x+723,y+13,229,45,19,muted);
            Box(x+22,y+72,932,526,ink);
            // As in the postcard album, preserve the sRGB exposure of the print.
            if(Event.current.type==EventType.Repaint && journeyPhoto)
                Graphics.DrawTexture(R(x+24,y+74,928,522),journeyPhoto);
            string caption=page switch{1=>"journeyLocal",2=>"journeyCross",_=>"journeyRapid"};
            Center(L(caption),x+24,y+601,928,65,23,ink);
            Center(L("tickets"),x+997,y+14,240,44,20,muted);
            Box(x+999,y+69,236,2,tan);
            var route=TransferExample(Journey11ExampleRow);
            Box(x+1014,y+131,8,137,route.firstInk);
            Box(x+1014,y+268,8,137,route.secondInk);
            void Stop(int i,string pair)
            {
                var names=pair.Split('|');
                float cy=y+131+(i-1)*137;
                bool here=i==page;
                int mark=here?Rust:ink;
                Box(x+1004,cy-14,28,28,mark,1,14);
                Box(x+1009,cy-9,18,18,stub,1,9);
                if(here)Box(x+1013,cy-5,10,10,Rust,1,5);
                Write(names[0],x+1049,cy-43,188,49,32,mark,true);
                Write(names[1],x+1050,cy+4,186,33,20,mark,here);
            }
            Stop(1,route.origin);
            Stop(2,route.hub);
            Stop(3,route.destination);
            Write(route.first+"   /   "+L("local"),x+1050,y+179,185,34,16,muted,true);
            Write(route.second+"   /   "+L("rapid"),x+1050,y+316,185,34,16,muted,true);
            Box(x+999,y+463,236,2,tan);
            InkStamp(10,x+1027,y+481,180,Rust);

        }

        // Printed examples only. Each side shows one playable demo trip and
        // four additional journeys, in the same interchange order.
        public static (int number,string origin,string hub,string destination,string first,string second,
                       int firstInk,int secondInk,string tip) TransferExample(int row,bool alternate=false)=>(row,alternate) switch {
            (0,false)=>(2,"東京|Tokyo","大手町|Ōtemachi","日比谷|Hibiya","M","C",0xcf3431,0x169569,"journeyGreen"),
            (0,true)=>(1,"日本橋|Nihombashi","大手町|Ōtemachi","東京|Tokyo","T","M",0x1e9eba,0xcf3431,"journeyRed"),
            (1,false)=>(9,"中野坂上|Nakano-sakaue","新宿|Shinjuku","曙橋|Akebonobashi","M","S",0xcf3431,0x8da644,"journeyWest"),
            (1,true)=>(10,"新宿三丁目|Shinjuku-sanchōme","新宿|Shinjuku","中野坂上|Nakano-sakaue","S","M",0x8da644,0xcf3431,"journeyPlaza"),
            (2,false)=>(11,"水道橋|Suidōbashi","御茶ノ水|Ochanomizu","神田|Kanda","JB","JC",0xdfb324,0xed652c,"journeyIsland"),
            (2,true)=>(12,"秋葉原|Akihabara","御茶ノ水|Ochanomizu","四ツ谷|Yotsuya","JB","JC",0xdfb324,0xed652c,"journeyRiver"),
            (3,false)=>(13,"大手町|Ōtemachi","東京|Tokyo","新橋|Shimbashi","M","JO",0xcf3431,0x395888,"journeyArcade"),
            (3,true)=>(14,"新日本橋|Shin-nihombashi","東京|Tokyo","銀座|Ginza","JO","M",0x395888,0xcf3431,"journeySouth"),
            (4,false)=>(15,"国会議事堂前|Kokkai-gijidōmae","赤坂見附|Akasaka-mitsuke","青山一丁目|Aoyama-itchōme","M","G",0xcf3431,0xe89521,"journeyUpper"),
            (4,true)=>(16,"青山一丁目|Aoyama-itchōme","赤坂見附|Akasaka-mitsuke","四ツ谷|Yotsuya","G","M",0xe89521,0xcf3431,"journeyClimb"),
            _=>throw new System.ArgumentOutOfRangeException(nameof(row))
        };

        // These are the service names printed on the changed-to trains.
        // The demo can show their names without loading the full network.
        public static (string name,string roman) PreviewService(string code)=>code switch {
            "M"=>("丸ノ内線","Marunouchi"),
            "T"=>("東西線","Tōzai"),
            "JB"=>("中央・総武線","Chūō–Sōbu Local"),
            "C"=>("千代田線","Chiyoda"),
            "S"=>("新宿線","Shinjuku"),
            "JC"=>("中央線 快速","Chūō Rapid"),
            "JO"=>("横須賀・総武快速線","Yokosuka / Sōbu Rapid"),
            "G"=>("銀座線","Ginza"),
            _=>throw new System.ArgumentOutOfRangeException(nameof(code))
        };

        // Static print data, checked against TransferTickets and the platform
        // layouts in EditMode. A demo installation needn't load other lines.
        public static (int firstMetres,int secondMetres,int arrival,int departure,string towards,string via)
            PreviewLegs(int ticket)=>ticket switch {
            1=>(777,563,4,1,"荻窪|Ogikubo",null),
            2=>(563,1328,2,5,"代々木上原|Yoyogi-uehara","二重橋前|Nijūbashimae"),
            9=>(1770,2263,2,5,"東大島|Higashi-ōjima","新宿三丁目|Shinjuku-sanchōme"),
            10=>(768,1770,4,1,"荻窪|Ogikubo",null),
            11=>(1081,1202,3,4,"東京|Tokyo",null),
            12=>(761,4163,2,1,"高尾|Takao",null),
            13=>(563,1861,1,1,"久里浜|Kurihama",null),
            14=>(1235,1069,1,1,"荻窪|Ogikubo",null),
            15=>(962,1410,2,1,"渋谷|Shibuya",null),
            16=>(1410,1163,3,2,"荻窪|Ogikubo",null),
            _=>throw new System.ArgumentOutOfRangeException(nameof(ticket))
        };

        void Journey11Enlarged(float x,float y)
        {
            var t=TransferExample(enlargedRow,Journey11Alternate);
            var legs=PreviewLegs(t.number);
            const int ink=0x293536,rule=0xd6c7a6;
            bool both=t.number<=TransferTickets.DemoTotal;
            int stripe=both?0x186452:Rust;
            bool japanese=Text.Current is 1 or 7;
            string Name(string pair)=>pair.Split('|')[japanese?0:1];
            Box(x+25,y+17,113,42,stripe,1,3);
            Center("No.  "+Serial(t.number),x+25,y+17,113,42,23,Linen);
            Write(L("journeyPreview"),x+160,y+7,500,58,29,ink,true);
            Right(L(both?"journeyBoth":"journeyFull"),x+675,y+8,275,56,23,stripe);
            Box(x+24,y+73,927,2,rule);
            Box(x+57,y+130,12,187,t.firstInk);
            Box(x+57,y+317,12,280,t.secondInk);
            void Station(float cy,string pair,string action,int colour)
            {
                var s=pair.Split('|');
                Box(x+43,y+cy-20,40,40,colour,1,20);
                Box(x+51,y+cy-12,24,24,Linen,1,12);
                Write(s[0],x+108,y+cy-32,260,64,39,colour,true);
                Write(s[1],x+382,y+cy-30,274,60,28,colour);
                Right(L(action),x+666,y+cy-27,281,54,24,colour);
            }
            void Ride(float cy,string code,int colour,int metres,int stops)
            {
                var line=PreviewService(code);
                Box(x+106,y+cy-30,844,60,0xe9dfc6,1,5);
                Box(x+120,y+cy-23,46,46,colour,1,23);
                Box(x+125,y+cy-18,36,36,Paper,1,18);
                Center(code,x+125,y+cy-18,36,36,19,ink);
                Write(japanese?line.name:line.roman,x+183,y+cy-28,359,56,27,ink,true);
                Right(L("ticketStops")+"   "+stops,x+555,y+cy-28,202,56,24,ink);
                Box(x+779,y+cy-16,2,32,rule);
                Right((metres/1000f).ToString("0.0")+" km",x+796,y+cy-28,132,56,25,ink);
            }
            Station(131,t.origin,"board",ink);
            Ride(216,t.first,t.firstInk,legs.firstMetres,1);
            Station(303,t.hub,"ticketChangeAt",Rust);
            Write(L(t.tip+"Walk"),x+108,y+340,839,51,27,ink);
            Ride(435,t.second,t.secondInk,legs.secondMetres,legs.via==null?1:2);
            if(legs.via!=null)
            {
                Box(x+51,y+496,24,24,ink,1,12);
                Box(x+56,y+501,14,14,Linen,1,7);
                Write(L("stayAboard")+"   ·   "+Name(legs.via),x+108,y+478,838,60,24,ink);
            }
            Station(597,t.destination,"ticketFinish",ink);

            // Compare the train's direction with the stop on the ticket.
            Center(L("ticketOnFoot"),x+996,y+15,240,51,24,ink);
            Box(x+997,y+73,239,2,rule);
            WalkDiagram(x+997,y+116,t.number,t.firstInk,t.secondInk,1.68f);
            Center(string.Format(L("changeTrack"),legs.arrival)+" → "+
                string.Format(L("changeTrack"),legs.departure),x+996,y+151,240,45,23,ink);
            // The two island tickets already show both track numbers
            // above. Use the second line to confirm the level transfer.
            Center(L(t.number is 11 or 12?"journeyLevelChange":t.tip),x+996,y+197,240,44,21,ink,false);
            Box(x+997,y+260,239,2,rule);
            Center(t.second+"   ·   "+L("direction"),x+996,y+276,240,42,22,ink,false);
            var bound=legs.towards.Split('|');
            Center(bound[0],x+996,y+320,240,56,34,Rust);
            Center(bound[1],x+996,y+374,240,41,23,ink);
            Box(x+997,y+433,239,2,rule);
            InkStamp(t.number-1,x+1019,y+453,196,stripe);
            if(PreviewBack(x,y+696,true))return;
            if(PreviewArrow(-1,x+344,y+696,true))return;
            PreviewArrow(1,x+811,y+696,true);
        }

        // A side view of the walk, left to right. Use ITransferWalk.Level
        // (1 on the open-air island). The horizontal gaps are schematic.
        public static (int start,int high,int end) PreviewWalk(int ticket)=>ticket switch {
            1=>(3,1,2), 2=>(2,1,2),
            9 or 13=>(2,1,5), 10 or 14=>(5,1,2),
            11 or 12 or 15=>(1,1,1), 16=>(2,1,1),
            _=>throw new System.ArgumentOutOfRangeException(nameof(ticket))
        };

        void WalkDiagram(float x,float mid,int number,int first,int second,float size,bool compact=false)
        {
            const int ink=0x293536;
            void Mark(float left,float top,float w,float h,int c,float radius=0)=>
                Box(x+left*size,mid+top*size,w*size,h*size,c,1,radius*size);
            var (start,high,end)=PreviewWalk(number);
            int depth=Mathf.Max(start,end)-high;
            float step=depth>2?4:7;
            float At(int floor)=>(floor-high-depth*.5f)*step;
            // Level runs and short risers join the two service colours.
            // A longer central run distinguishes the west plaza at Shinjuku.
            // Shorten only the horizontal run beside the four small prints.
            // Preserve the step count, vertical relief and station dots.
            float startX=compact?9:17,endX=compact?75:125;
            float span=number is 9 or 10?(compact?15:22):(compact?23:34);
            void Flight(float left,int from,int to)
            {
                int n=Mathf.Abs(to-from);
                float dx=span/(n+1);
                int sign=to<from?-1:1;
                for(int i=0;i<=n;i++)
                {
                    float top=At(from+i*sign),u=left+i*dx;
                    Mark(u,top-1,dx+1,2,ink);
                    if(i<n)Mark(u+dx-1,top-1+(sign<0?-step:0),2,step+2,ink);
                }
            }
            Flight(startX,start,high);
            Mark(startX+span,At(high)-1,endX-startX-2*span,2,ink);
            Flight(endX-span,high,end);
            void Dot(float center,int floor,int colour)
            {
                Mark(center-6,At(floor)-6,12,12,colour,6);
                Mark(center-3,At(floor)-3,6,6,Paper,3);
            }
            Dot(startX,start,first);
            Dot(endX,end,second);
        }

        void PrintWalk(float x,float y,int number,int first,int second,string cue)
        {
            Box(x,y,806,30,0xebe2cb,1,4);
            WalkDiagram(x,y+15,number,first,second,1);
            Box(x+142,y+5,1,20,0xb7a789);
            Write(L(cue),x+158,y,634,30,19,0x293536);
        }

        // Use the same gold keys as the header. The ticket serial stays on
        // the tear-off stub, so "2" and "09" have distinct jobs on side A.
        void RowShortcut(float left,float cy,int digit,bool pointed)
        {
            const int ink=0x293536;
            if(Journey11Pad && !pointed)
            {
                // Quiet registration dots leave one unambiguous A target.
                Box(left+15,cy-5,10,10,0xb3a88e,1,5);
                return;
            }
            int plate=pointed?Rust:ink;
            Box(left,cy-37,40,74,plate,1,5);
            if(Journey11Pad)PreviewFace("A",left+4,cy-33,32);
            else
            {
                Box(left+4,cy-33,32,32,Brass,1,3);
                Center(digit.ToString(),left+4,cy-33,32,32,22,ink);
            }
            // Draw the magnifier in ink so it reads in every shipped font.
            float u=left+17,v=cy+15;
            var saved=GUI.matrix;
            try
            {
                GUIUtility.RotateAroundPivot(45,new Vector2(u,v)*scale);
                Box(u+7,v-2,12,4,Linen,1,2);
            }
            finally { GUI.matrix=saved; }
            Box(u-10,v-10,20,20,Linen,1,10);
            Box(u-7,v-7,14,14,plate,1,7);
            Box(u-4,v-1,8,2,Linen);
            Box(u-1,v-4,2,8,Linen);
        }

        // Opening a fresh leaflet leaves the rows unselected. Show the
        // navigation key alone until an A press would actually open a print.
        bool ArrivalLegend(float x,float y,out bool hover)
        {
            const int ink=0x293536;
            Rect first=R(x+664,y+13,288,44);
            hover=first.Contains(MenuPointer);
            if(MenuButton(first,GUIContent.none,GUIStyle.none) && !Journey11Pad){ArrivalExample(1);return true;}
            if(!Journey11Pad)
            {
                Box(x+664,y+13,288,44,hover?Rust:ink,1,4);
                Box(x+671,y+20,57,30,Brass,1,3);
                Center("1–4",x+671,y+20,57,30,19,ink);
                Center(L("pairView"),x+736,y+13,208,44,20,Linen);
                return false;
            }
            bool selected=Journey11Focus>0;
            float nav=x+(selected?424:774);
            Box(nav,y+13,178,44,0xe5d8ba,1,5);
            Center("↑ ↓",nav+4,y+13,58,44,23,ink);
            Center(L("place"),nav+62,y+13,109,44,20,ink);
            if(!selected)return false;
            Box(x+614,y+13,338,44,ink,1,5);
            PreviewFace("A",x+621,y+18,34);
            Center(L("pairView"),x+661,y+13,200,44,20,Linen);
            Box(x+869,y+20,76,30,Brass,1,3);
            Center("No. "+Serial(TransferExample(Journey11Focus).number),x+869,y+20,76,30,18,ink);
            return false;
        }

        void Journey11Transfers(float x,float y)
        {
            // Register the button on every IMGUI pass, including mouse down.
            Rect flip=R(x+993,y+609,246,51);
            bool over=flip.Contains(MenuPointer);
            if(MenuButton(flip,GUIContent.none,GUIStyle.none))FlipJourney11Guide();
            Rect enlarge=R(x+710,y+15,242,40);
            if(MenuButton(enlarge,GUIContent.none,GUIStyle.none)){EnlargeJourney(0);return;}
            bool overEnlarge=enlarge.Contains(MenuPointer);
            int hover=Journey11Pad?Journey11Focus:overEnlarge?0:-1;
            for(int i=0;i<5;i++)
            {
                var row=PreviewRow(i).bounds;
                var rect=R(x+row.x,y+row.y,row.width,row.height);
                if(!Journey11Pad && rect.Contains(MenuPointer))hover=i;
                if(MenuButton(rect,GUIContent.none,GUIStyle.none)){EnlargeJourney(i);return;}
            }
            if(Event.current.type!=EventType.Repaint)return;
            const int ink=0x293536, muted=0x454034, rule=0xd9c9a8;
            Write(L("journeyTransfers"),x+24,y+6,670,59,30,ink,true);
            if(Journey11Pad)
            {
                Box(x+708,y+15,50,40,0xe5d8ba,1,4);
                Center("↑ ↓",x+708,y+15,50,40,21,ink);
                Box(x+764,y+15,188,40,ink,1,4);
                PreviewFace("A",x+769,y+19,32);
                Center(L("journeyEnlarge"),x+804,y+15,144,40,19,Linen);
            }
            else
            {
                Box(x+710,y+15,242,40,overEnlarge?Rust:ink,1,4);
                Box(x+717,y+21,59,28,Brass,1,3);
                Center("1–5",x+717,y+21,59,28,18,ink);
                Center(L("journeyEnlarge"),x+782,y+15,161,40,19,Linen);
            }
            // Printed sides use underlined type, distinct from face buttons.
            Center(L("tickets"),x+993,y+2,246,33,19,muted);
            Center("A",x+1060,y+32,40,30,19,Journey11Alternate?muted:ink);
            Center("B",x+1132,y+32,40,30,19,Journey11Alternate?ink:muted);
            Box(x+1115,y+40,2,15,rule);
            Box(x+(Journey11Alternate?1137:1065),y+60,30,4,Rust);
            for(int i=0;i<5;i++)
            {
                var t=TransferExample(i,Journey11Alternate);
                bool both=t.number<=TransferTickets.DemoTotal;
                var (digit,row)=PreviewRow(i);
                float rowX=x+row.x,top=y+row.y,cy=top+row.height*.5f;
                int stripe=both?0x186452:Rust;
                Box(rowX,top,952-row.x,2,rule);
                Box(x+995,top,243,2,rule);
                if(hover==i)
                {
                    // Link the entire route to its stub across the perforation.
                    Box(rowX,top+2,row.width,row.height-2,Brass,Journey11Pad?.69f:.42f,5);
                    Box(rowX,top+2,row.width,3,ink,1,1);
                    Box(rowX,top+row.height-3,row.width,3,ink,1,1);
                }
                RowShortcut(rowX+4,cy,digit,hover==i);
                InkStamp(t.number-1,x+57,cy-38,76,stripe);
                void Stop(float left,string station,bool hub=false)
                {
                    var fields=station.Split('|');
                    Center(fields[0],x+left,top+5,202,36,hub?27:23,hub?Rust:ink);
                    Center(fields[1],x+left,top+39,202,30,19,hub?Rust:muted,hub);
                }
                void Segment(float left,string code,int colour)
                {
                    float mid=top+37;
                    Box(x+left,mid-3,53,6,colour);
                    Box(x+left,mid-23,46,46,colour,1,23);
                    Box(x+left+5,mid-18,36,36,Paper,1,18);
                    Center(code,x+left+5,mid-18,36,36,17,ink);
                    Center("→",x+left+49,mid-20,32,40,24,ink);
                }
                Stop(135,t.origin);
                Segment(342,t.first,t.firstInk);
                Stop(433,t.hub,true);
                Segment(646,t.second,t.secondInk);
                Stop(740,t.destination);
                PrintWalk(x+136,top+71,t.number,t.firstInk,t.secondInk,t.tip+"Walk");
                Box(x+994,cy-43,239,32,stripe,1,3);
                Center(Serial(t.number),x+996,cy-43,48,32,20,Linen);
                Box(x+1045,cy-37,1,20,Linen,.6f);
                Center(L(both?"journeyBoth":"journeyFull"),x+1052,cy-43,174,32,17,Linen);
                var service=PreviewService(t.second);
                string line=Text.Current is 1 or 7?service.name:service.roman;
                Center(t.second+" · "+line,x+994,cy-9,239,28,17,ink);
                Center(L(t.tip),x+994,cy+18,239,27,17,muted,false);
            }
            Box(x+8,y+600,944,2,rule);
            Center(L("journeyThrough"),x+24,y+602,928,61,21,ink,false);
            Box(x+993,y+609,246,51,over?Rust:ink,1,4);
            if(Journey11Pad)PreviewFace("X",x+1003,y+617,36);
            else
            {
                Box(x+1005,y+619,32,31,Brass,1,4);
                Center("F",x+1005,y+619,32,31,18,ink);
            }
            Center(string.Format(L("journeyFlip"),Journey11Alternate?"A":"B"),x+1046,y+609,181,51,18,Linen);
        }

        // A printed reminder on the platform leaflet, never an import
        // control. Only the full game's title-menu journal can copy stamps.
        void ArrivalStampGuide(float x,float y)
        {
            const int ink=0x293536, muted=0x635744, rule=0xd9c9a8;
            Center(L("demoImport"),x+984,y+9,266,44,21,ink);
            Box(x+995,y+57,244,2,rule);
            InkStamp(CurrentTicket.Ticket.Ordinal-1,x+1059,y+70,116,Rust);
            Center(L("journeyStampHome"),x+988,y+193,258,29,18,muted,false);
            Center(L("journal"),x+985,y+224,264,33,22,ink);
            Explanation(L("journeyStampPick"),x+989,y+261,256,88,ink);
            Box(x+995,y+356,244,2,rule);
            Explanation(L("journeyStampLogin"),x+989,y+365,256,139,ink);
            Box(x+995,y+512,244,2,rule);
            Explanation(L("journeyStampLimits"),x+989,y+521,256,139,ink);
        }

        void Journey11Stops(float x,float y)
        {
            if(Event.current.type!=EventType.Repaint)return;
            const int ink=0x293536, muted=0x635744, rule=0xcab991, stub=0xeee1c5;
            var t=TransferExample(Journey11ExampleRow);
            Box(x+995,y+15,93,37,Rust,1,3);
            Center("No. "+Serial(t.number),x+995,y+15,93,37,20,Linen);
            Write(L("journeyStops"),x+1103,y+10,139,47,23,ink,true);

            // The inset is a reprint of the interchange photograph. Keep the
            // current album photo, printed side and keyboard selection untouched.
            if(!journeyInset)journeyInset=Resources.Load<Texture2D>(CrossingPrint);
            if(journeyInset)
            {
                Box(x+995,y+64,244,139,ink);
                Graphics.DrawTexture(R(x+997,y+66,240,135),journeyInset);
            }
            void Ride(int top,int bottom,int middle,string code,int colour,string label)
            {
                Box(x+1006,y+top,9,bottom-top,colour);
                Box(x+998,y+middle-12,25,25,ink,1,13);
                Center("↓",x+998,y+middle-13,25,26,19,Linen);
                Box(x+1037,y+middle-15,43,30,colour,1,3);
                Center(code,x+1037,y+middle-15,43,30,18,ink);
                Write(L(label),x+1091,y+middle-17,150,34,19,ink,true);
            }
            void Stop(int cy,string pair,bool change=false)
            {
                var names=pair.Split('|');
                int c=change?Rust:ink;
                Box(x+996,y+cy-14,29,29,c,1,15);
                Box(x+1001,y+cy-9,19,19,stub,1,10);
                if(change)Box(x+1006,y+cy-4,9,9,Rust,1,5);
                Write(names[0],x+1037,y+cy-22,205,34,27,c,true);
                Write(names[1],x+1037,y+cy+12,205,27,19,ink,true);
            }
            Ride(260,370,322,t.first,t.firstInk,"local");
            Ride(370,536,487,t.second,t.secondInk,"rapid");
            Write(L("board"),x+1037,y+210,205,28,17,muted);
            Stop(260,t.origin);
            Stop(370,t.hub,true);
            Write(L(t.tip),x+1037,y+409,205,27,18,Rust,true);
            Write(L("journeyLevelChange"),x+1037,y+436,205,25,17,muted);
            Stop(536,t.destination);
            Write(L("ticketFinish"),x+1037,y+575,205,31,18,muted);
            Box(x+995,y+615,244,2,rule);
            Center(L("journeyFull"),x+990,y+620,254,42,20,Rust);
        }

        // Only the overview compares the two ways across Ōchanomizu.
        // Keep the detailed ticket card specific to its own platform.
        public static string TransferOverviewTip(int row)=>
            row==Journey11ExampleRow?"journeyIslandChoice":TransferExample(row).tip+"Walk";

        void Journey11Guide(float x,float y)
        {
            const int ink=0x293536, muted=0x635744, rule=0xd9c9a8;
            // The platform leaflet has a stamp stub. The album uses that
            // space for the line diagram, so its copy notes sit below the walks.
            bool leaflet=ArrivalPreview;
            int language=Text.Current is 1 or 7?0:1;
            string Name(string name)=>name.Split('|')[language];
            void Heading(float top,string key)
            {
                Box(x+24,y+top,928,2,rule);
                Box(x+24,y+top+10,7,22,Rust);
                Write(L(key),x+47,y+top+3,894,36,24,ink,true);
            }
            void Section(float top,string heading,string first,string second,string third=null,string fourth=null)
            {
                Heading(top,heading);
                float line=leaflet?34:29, start=y+top+(leaflet?43:39);
                void Note(string key,int index)=>Write(L(key),x+47,start+index*line,894,line,leaflet?21:20,ink);
                Note(first,0);
                Note(second,1);
                if(third!=null)Note(third,2);
                if(fourth!=null)Note(fourth,3);
            }
            Section(72,"journeyDemo","journeySample","journeyCoast");
            Section(leaflet?197:175,"journeyRoutes","journeyNetwork","journeyOverlap","journeyTickets");

            // Side A, omitting the demo's Ōtemachi. The diagrams and walking
            // cues describe a specific change, not every route through a hub.
            bool overEnlarge=false;
            if(leaflet)
            {
                if(ArrivalLegend(x,y,out overEnlarge))return;
                Heading(355,"journeyTransfers");
                Write(L("journeyWalk"),x+47,y+395,894,34,20,ink);
            }
            else Heading(306,"journeyWalk");
            for(int i=1;i<=4;i++)
            {
                var t=TransferExample(i);
                Rect row=leaflet?ArrivalRow(i):new Rect(24,346+(i-1)*34,928,31);
                float top=y+row.y,h=row.height;
                bool focused=false;
                if(leaflet)
                {
                    var area=R(x+row.x,top,row.width,h);
                    if(MenuButton(area,GUIContent.none,GUIStyle.none)){ArrivalExample(i);return;}
                    focused=Journey11Pad?Journey11Focus==i:area.Contains(MenuPointer) || overEnlarge && i==1;
                }
                Box(x+row.x,top,row.width,h,focused?Brass:0xebe2cb,1,3);
                if(leaflet)
                {
                    if(focused)Box(x+24,top,4,h,ink,1,2);
                    if(!Journey11Pad)
                    {
                        Box(x+31,top+7,29,30,focused?Rust:ink,1,4);
                        Center(i.ToString(),x+31,top+7,29,30,19,focused?Linen:Brass);
                    }
                    else if(focused)PreviewFace("A",x+30,top+6,32);
                    else Box(x+41,top+18,8,8,0xb3a88e,1,4);
                    InkStamp(t.number-1,x+64,top+4,36,Rust);
                }
                Write(Name(t.hub),x+(leaflet?104:37),top,181,h,20,ink,true);
                WalkDiagram(x+(leaflet?285:218),top+h*.5f,t.number,t.firstInk,t.secondInk,leaflet?.87f:.95f,leaflet);
                Write(L(TransferOverviewTip(i)),x+360,top,582,h,19,ink);
            }
            Write(L("journeyThrough"),x+37,y+(leaflet?626:482),905,30,19,muted);

            if(leaflet)ArrivalStampGuide(x,y);
            else
            {
                Section(514,"demoImport","journeyStamps","journeyStampKinds","journeyStampLocal","journeyStampLimits");
                Journey11Stops(x,y);
            }

            if(PreviewBack(x,y+696,!ArrivalPreview) || !ArrivalPreview)return;
            Rect example=R(x+344,y+696,916,56);
            Box(x+344,y+696,916,56,example.Contains(MenuPointer)?Paper:Linen,1,4);
            if(Journey11Pad)PreviewFace("Y",x+358,y+706,36);
            else
            {
                Box(x+358,y+706,36,36,Charcoal,1,4);
                Center("P",x+358,y+706,36,36,18,Linen);
            }
            Write(L("journeyExample"),x+409,y+696,332,56,20,Charcoal,true);
            var route=TransferExample(Journey11ExampleRow);
            Box(x+753,y+706,3,36,rule);
            Center(Name(route.origin)+"   →   "+Name(route.hub)+"   →   "+Name(route.destination),
                x+770,y+696,474,56,19,muted);
            if(MenuButton(example,GUIContent.none,GUIStyle.none))ArrivalExample();
        }
    }
}
