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
            if(page==Journey11Page)return page==0 || journeyPhoto!=null;
            if(page==0)journeyPhoto=null;
            else
            {
                string key=page switch {
                    1=>"Journey11/Local",2=>"Journey11/Crossing",
                    3=>"Journey11/Rapid",_=>"Journey11/Together"
                };
                var image=Resources.Load<Texture2D>(key);
                if(!image)return false;
                journeyPhoto=image;
            }
            Journey11Page=page;
            Journey11Details=false;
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

        void Journey11Keys()
        {
            var pad=Gamepad.current;
            if(Press(Key.D) || pad?.buttonNorth.wasPressedThisFrame==true)ToggleJourney11Details();
            else if(Journey11Details)return;
            else if(Press(Key.LeftArrow) || pad?.leftShoulder.wasPressedThisFrame==true)TurnJourney11(-1);
            else if(Press(Key.RightArrow) || pad?.rightShoulder.wasPressedThisFrame==true)TurnJourney11(1);
        }

        void Journey11Card()
        {
            const int ink=0x293536, muted=0x635744, tan=0xd9c9a8, stub=0xeee1c5;
            float x=(width-1260)*.5f,y=(height-760)*.5f;
            int page=Journey11Page;
            // The last photograph revisits the departure, not a fourth stop.
            bool together=page==4;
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
            if(together)Write(L("journeyPrivate"),x+24,y+6,928,59,30,ink,true);
            else
            {
                Box(x+24,y+17,114,39,Rust,1,2);
                Center("No.  11",x+24,y+17,114,39,21,Linen);
                Write(L("journeyPreview"),x+159,y+6,548,59,30,ink,true);
                Right("昭 和  55 年  10 月",x+723,y+13,229,45,19,muted);
            }
            Box(x+22,y+72,932,526,ink);
            // As in the postcard album, preserve the sRGB exposure of the print.
            if(Event.current.type==EventType.Repaint && journeyPhoto)
                Graphics.DrawTexture(R(x+24,y+74,928,522),journeyPhoto);
            if(together)
            {
                Center(L("journeyTogether"),x+24,y+601,928,34,23,ink);
                Center(L("journeyCopies"),x+24,y+635,928,31,20,muted,false);
            }
            else
            {
                string caption=page switch{1=>"journeyLocal",2=>"journeyCross",_=>"journeyRapid"};
                Center(L(caption),x+24,y+601,928,65,23,ink);
            }

            // The two coloured segments follow the stamps' JB and JC route inks.
            Center(L(together?"journeyExample":"tickets"),x+997,y+14,240,44,20,together?Rust:muted);
            Box(x+999,y+69,236,2,tan);
            Box(x+1014,y+131,8,137,0xdfb324);
            Box(x+1014,y+268,8,137,0xed652c);
            void Stop(int i,string name,string roman)
            {
                float cy=y+131+(i-1)*137;
                bool here=i==(together?1:page);
                int mark=here?Rust:ink;
                bool pair=here && together;
                float w=pair?48:28;
                Box(x+1018-w/2,cy-14,w,28,mark,1,14);
                Box(x+1023-w/2,cy-9,w-10,18,stub,1,9);
                if(here)Box(x+(pair?1003:1013),cy-5,10,10,Rust,1,5);
                if(pair)Box(x+1023,cy-5,10,10,Rust,1,5);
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

        void Journey11Guide(float x,float y)
        {
            const int ink=0x293536, muted=0x635744, rule=0xd9c9a8, stub=0xeee1c5;
            void Section(float top,string heading,string first,string second=null)
            {
                Box(x+24,y+top,928,2,rule);
                Box(x+24,y+top+22,7,27,Rust);
                Write(L(heading),x+47,y+top+13,894,44,26,ink,true);
                Write(L(first),x+47,y+top+59,894,40,22,ink);
                if(second!=null)Write(L(second),x+47,y+top+98,894,40,22,ink);
            }
            Section(72,"journeyDemo","journeySample","journeyStamps");
            Section(230,"journeyRoutes","journeyNetwork","journeyOverlap");
            Section(388,"tickets","journeyTickets");
            Section(506,"journeyPrivate","journeyTogether","journeyCopies");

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

            if(TicketButton(L("journeyPhotos"),x,y+696,326,56,false,"‹"))Back();
        }
    }
}
