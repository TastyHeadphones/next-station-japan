using UnityEngine;
using UnityEngine.InputSystem;

namespace Shiosai
{
    public sealed partial class Journey
    {
        // This is a page in the demo's ticket book. No full-network ticket,
        // journey state or collectible is created when opening the photographs.
        public bool CanPreviewJourney11=>TokyoNetwork.Demo && Page==Page.Tickets &&
            !SharedClock && !SampleTrip.Active && !TicketActive && !CarryingFare &&
            !confirmTrip && journal!=null && journal.TicketCount>0;
        public int Journey11Page {get;private set;}
        public bool Journey11Details {get;private set;}
        public bool Journey11Alternate {get;private set;}
        const int Journey11Pages=4;
        Texture2D journeyPhoto;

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
            Box(x+315,y+14,31,30,hover?Rust:Charcoal,1,4);
            Center(menuPad.Active?"A":"P",x+315,y+14,31,30,17,Linen);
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
                    1=>"Journey11/Local",2=>"Journey11/Crossing",
                    _=>"Journey11/Rapid"
                };
                var image=Resources.Load<Texture2D>(key);
                if(!image)return false;
                journeyPhoto=image;
            }
            Journey11Page=page;
            Journey11Details=false;
            Journey11Alternate=false;
            menuPad.ClearActions();
            GUIFocusReset();
            return true;
        }

        void TurnJourney11(int direction)=>
            PreviewJourney11(1+(Journey11Page-1+direction+Journey11Pages)%Journey11Pages);

        void ToggleJourney11Details()
        {
            if(!Journey11Details && (Journey11Page==0 || !CanPreviewJourney11))return;
            Journey11Details=!Journey11Details;
            menuPad.ClearActions();
            GUIFocusReset();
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

        void Journey11Keys()
        {
            var pad=Gamepad.current;
            if(Press(Key.D) || pad?.buttonNorth.wasPressedThisFrame==true)ToggleJourney11Details();
            else if(Journey11Details)return;
            else if(Journey11Page==4 && (Press(Key.F) || pad?.buttonWest.wasPressedThisFrame==true))FlipJourney11Guide();
            else if(Press(Key.LeftArrow) || pad?.leftShoulder.wasPressedThisFrame==true)TurnJourney11(-1);
            else if(Press(Key.RightArrow) || pad?.rightShoulder.wasPressedThisFrame==true)TurnJourney11(1);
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
                Write(L("journeyDetails"),x+24,y+6,670,59,30,ink,true);
                Right("昭 和  55 年  10 月",x+723,y+13,229,45,19,muted);
                Journey11Guide(x,y);
                return;
            }
            if(page==4)Journey11Transfers(x,y);
            else Journey11Print(x,y,page);

            if(TicketButton(L("back"),x,y+696,228,56,false,"‹")){Back();return;}
            Rect details=R(x+246,y+696,598,56);
            bool hover=details.Contains(MenuPointer);
            Box(x+246,y+696,598,56,hover?Paper:Brass,1,4);
            Center(L("journeyDetails"),x+306,y+696,478,29,20,Charcoal);
            Box(x+805,y+701,28,22,Charcoal,1,4);
            Center(menuPad.Active?"Y":"D",x+805,y+701,28,22,16,Linen);
            Center(L("journeyScope"),x+255,y+721,580,29,18,Charcoal,false);
            if(MenuButton(details,GUIContent.none,GUIStyle.none)){ToggleJourney11Details();return;}
            Center(Serial(page)+"   /   "+Serial(Journey11Pages),x+995,y+691,129,46,21,Linen);
            for(int i=0;i<Journey11Pages;i++)Box(x+1004+i*29,y+741,23,4,page==i+1?Brass:muted);
            void Arrow(int direction,float left)
            {
                Rect rect=R(left,y+696,116,56);
                Box(left,y+696,116,56,rect.Contains(MenuPointer)?Paper:Linen,1,4);
                Center(direction<0?"←":"→",left,y+696,116,56,29,ink);
                if(MenuButton(rect,GUIContent.none,GUIStyle.none))TurnJourney11(direction);
            }
            Arrow(-1,x+862);
            Arrow(1,x+1144);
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
            Box(x+1014,y+131,8,137,0xdfb324);
            Box(x+1014,y+268,8,137,0xed652c);
            void Stop(int i,string name,string roman)
            {
                float cy=y+131+(i-1)*137;
                bool here=i==page;
                int mark=here?Rust:ink;
                Box(x+1004,cy-14,28,28,mark,1,14);
                Box(x+1009,cy-9,18,18,stub,1,9);
                if(here)Box(x+1013,cy-5,10,10,Rust,1,5);
                Write(name,x+1049,cy-43,188,49,32,mark,true);
                Write(roman,x+1050,cy+4,186,33,20,mark,here);
            }
            Stop(1,"水道橋","Suidōbashi");
            Stop(2,"御茶ノ水","Ochanomizu");
            Stop(3,"神田","Kanda");
            Write("JB   /   "+L("local"),x+1050,y+179,185,34,16,muted,true);
            Write("JC   /   "+L("rapid"),x+1050,y+316,185,34,16,muted,true);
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
            "C"=>("千代田線","Chiyoda"),
            "S"=>("新宿線","Shinjuku"),
            "JC"=>("中央線 快速","Chūō Rapid"),
            "JO"=>("横須賀・総武快速線","Yokosuka / Sōbu Rapid"),
            "G"=>("銀座線","Ginza"),
            _=>throw new System.ArgumentOutOfRangeException(nameof(code))
        };

        // A side view of the walk, left to right. Use ITransferWalk.Level
        // (1 on the open-air island). The horizontal gaps are schematic.
        public static (int start,int high,int end) PreviewWalk(int ticket)=>ticket switch {
            1=>(3,1,2), 2=>(2,1,2),
            9 or 13=>(2,1,5), 10 or 14=>(5,1,2),
            11 or 12 or 15=>(1,1,1), 16=>(2,1,1),
            _=>throw new System.ArgumentOutOfRangeException(nameof(ticket))
        };

        void PrintWalk(float x,float y,int number,int first,int second,string cue)
        {
            const int ink=0x394641;
            var (start,high,end)=PreviewWalk(number);
            int depth=Mathf.Max(start,end)-high;
            float step=depth>2?4:7;
            float At(int floor)=>y+15+(floor-high-depth*.5f)*step;
            Box(x,y,806,30,0xebe2cb,1,4);
            // Level runs and short risers join the two service colours.
            // A longer central run distinguishes the west plaza at Shinjuku.
            float span=number is 9 or 10?22:34;
            void Flight(float left,int from,int to)
            {
                int n=Mathf.Abs(to-from);
                float dx=span/(n+1);
                int sign=to<from?-1:1;
                for(int i=0;i<=n;i++)
                {
                    float top=At(from+i*sign),u=left+i*dx;
                    Box(u,top-1,dx+1,2,ink);
                    if(i<n)Box(u+dx-1,top-1+(sign<0?-step:0),2,step+2,ink);
                }
            }
            Flight(x+17,start,high);
            Box(x+17+span,At(high)-1,108-2*span,2,ink);
            Flight(x+125-span,high,end);
            void Dot(float center,int floor,int colour)
            {
                Box(center-6,At(floor)-6,12,12,colour,1,6);
                Box(center-3,At(floor)-3,6,6,Paper,1,3);
            }
            Dot(x+17,start,first);
            Dot(x+125,end,second);
            Box(x+142,y+5,1,20,0xb7a789);
            Write(L(cue),x+158,y,634,30,18,ink);
        }

        void Journey11Transfers(float x,float y)
        {
            // Register the button on every IMGUI pass, including mouse down.
            Rect flip=R(x+993,y+609,246,51);
            bool over=flip.Contains(MenuPointer);
            if(MenuButton(flip,GUIContent.none,GUIStyle.none))FlipJourney11Guide();
            if(Event.current.type!=EventType.Repaint)return;
            const int ink=0x293536, muted=0x635744, rule=0xd9c9a8;
            Write(L("journeyTransfers"),x+24,y+6,670,59,30,ink,true);
            Right("昭 和  55 年  10 月",x+723,y+13,229,45,19,muted);
            Write(L("tickets"),x+995,y+14,185,44,19,muted,true);
            Box(x+1193,y+16,41,39,ink,1,3);
            Center(Journey11Alternate?"B":"A",x+1193,y+16,41,39,21,Linen);
            for(int i=0;i<5;i++)
            {
                var t=TransferExample(i,Journey11Alternate);
                bool both=t.number<=TransferTickets.DemoTotal;
                float top=y+70+106*i,cy=top+53;
                int stripe=both?0x186452:Rust;
                Box(x+24,top,928,2,rule);
                Box(x+995,top,243,2,rule);
                Box(x+24,top+16,7,74,stripe);
                InkStamp(t.number-1,x+43,cy-40,80,stripe);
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
            Box(x+24,y+600,928,2,rule);
            Center(L("journeyThrough"),x+24,y+602,928,61,21,ink,false);
            Box(x+993,y+609,246,51,over?Rust:ink,1,4);
            Box(x+1005,y+619,32,31,Brass,1,4);
            Center(menuPad.Active?"X":"F",x+1005,y+619,32,31,18,ink);
            Center(string.Format(L("journeyFlip"),Journey11Alternate?"A":"B"),x+1046,y+609,181,51,18,Linen);
        }

        void Journey11Guide(float x,float y)
        {
            const int ink=0x293536, muted=0x635744, rule=0xd9c9a8, stub=0xeee1c5;
            void Section(float top,string heading,string first,string second,string third=null,string fourth=null)
            {
                Box(x+24,y+top,928,2,rule);
                Box(x+24,y+top+15,7,25,Rust);
                Write(L(heading),x+47,y+top+6,894,40,25,ink,true);
                Write(L(first),x+47,y+top+48,894,32,21,ink);
                Write(L(second),x+47,y+top+81,894,32,21,ink);
                if(third!=null)Write(L(third),x+47,y+top+114,894,32,21,ink);
                if(fourth!=null)Write(L(fourth),x+47,y+top+147,894,32,21,ink);
            }
            Section(72,"journeyDemo","journeySample","journeyCoast");
            Section(197,"journeyRoutes","journeyNetwork","journeyOverlap","journeyTickets");
            Section(355,"journeyTransfers","journeyWalk","journeyThrough");
            Section(480,"demoImport","journeyStamps","journeyStampKinds","journeyStampLocal","journeyStampLimits");

            // The two selectable services share the end stops of this section.
            // Print only this short example without loading a full TokyoNetwork.
            Center(L("journeyStops"),x+997,y+14,240,44,20,muted);
            Box(x+999,y+69,236,2,rule);
            void Service(float left,float top,int colour,string label)
            {
                Box(x+left,y+top,7,606-top,colour);
                Box(x+left,y+top,1072-left,7,colour);
                Write(L(label),x+1084,y+top-13,156,33,17,ink,true);
            }
            Service(1011,99,0xdfb324,"local");
            Service(1041,137,0xed652c,"rapid");
            void Stop(int i,string name,string roman)
            {
                float cy=y+202+i*100;
                bool both=i==0 || i==4;
                float w=both?54:24;
                Box(x+1002,cy-12,w,24,ink,1,12);
                Box(x+1007,cy-7,w-10,14,stub,1,7);
                Write(name,x+1070,cy-34,170,39,26,ink,true);
                Write(roman,x+1071,cy+3,169,31,18,muted);
            }
            Stop(0,"御茶ノ水","Ochanomizu");
            Stop(1,"水道橋","Suidōbashi");
            Stop(2,"飯田橋","Iidabashi");
            Stop(3,"市ケ谷","Ichigaya");
            Stop(4,"四ツ谷","Yotsuya");

            if(TicketButton(L("journeyPreviewBack"),x,y+696,326,56,false,"‹"))Back();
        }
    }
}
