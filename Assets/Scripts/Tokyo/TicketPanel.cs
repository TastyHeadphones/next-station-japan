using UnityEngine;
using UnityEngine.InputSystem;
using static Shiosai.TransferPhase;

namespace Shiosai
{
    public sealed partial class Journey
    {
        public TransferRun CurrentTicket {get;private set;}
        public bool TicketActive=>CurrentTicket!=null && CurrentTicket.Phase is not (Complete or Interrupted);
        public PlatformCue TicketPlatform
        {
            get
            {
                if(!TicketActive)return PlatformCue.None;
                var cue=CurrentTicket.PlatformInstruction(Connection);
                return cue is PlatformCue.Board or PlatformCue.Approach && MissingBoardingSignal?
                    PlatformCue.Hold:cue;
            }
        }
        int chosenTicket;
        Page ticketBack;
        bool confirmTrip,browsedCompletion,leftArrival,arrivalKeyboard,bySigns;
        float receiptUntil;

        // The group shares a route number only. No stamps or profile data go
        // over the wire and each passenger must make their own journey.
        bool Offering(Peer p)=>!p.Blocked && CompanionFresh(p) &&
            p.Pose.ticket>0 && p.Pose.ticket<=journal.Tickets.Length;
        public int HostTicket=>online && InTokyo && peers.TryGetValue(0,out var host) &&
            Offering(host)?host.Pose.ticket:0;
        public int TicketRiders(int ordinal)
        {
            int count=TicketActive && CurrentTicket.Ticket.Ordinal==ordinal?1:0;
            if(online && InTokyo)
                foreach(var p in peers.Values)if(Offering(p) && p.Pose.ticket==ordinal)count++;
            return count;
        }

        public void ClearTicket()
        {
            arrival=default;
            CurrentTicket=null;
            browsedCompletion=leftArrival=arrivalKeyboard=bySigns=false;
            Fare=null;
            if(city!=null)city.WindowTime=-1;
            receiptUntil=0;
        }

        public bool StartTicket(int ordinal)
        {
            if(ordinal<1 || ordinal>journal.Tickets.Length || SharedClock && !InTokyo)return false;
            var t=journal.Tickets[ordinal-1];
            Visit(t.First.Code,t.First.Stops[t.Origin].Name,t.FirstDirection);
            CurrentTicket=new TransferRun(t,Trip);
            return TicketActive;
        }

        void ObserveTicket()
        {
            if(SharedClock)bySigns=false;
            // A completed ticket remains available to the journal even
            // after boarding another service. End the photo on departure.
            if(arrival.rider!=null && (!WithArrivingPeer(Partner) ||
               (!Trip.Riding && !TokyoPresence.OnPlatform(Network1980,TokyoPresence.Describe(Trip)))))
                arrival=default;
            // Stepping on and off the standing train is reversible. Once
            // actually underway, returning here is an ordinary free ride.
            if(CurrentTicket?.Phase==Complete && (Trip.Riding && Trip.Moving ||
               Trip.Line!=CurrentTicket.Ticket.Second || Trip.Index!=CurrentTicket.Ticket.Destination))
                leftArrival=true;
            if(notice=="ticketPass" && !NextRideAvailable)noticeUntil=0;
            if(!TicketActive || !CurrentTicket.Observe(Trip))return;
            if(journal.Stamp(CurrentTicket))StoreJournal();
            arrivalKeyboard=Press(Key.E);
            receiptUntil=Time.unscaledTime+9;
        }

        // Ordinals follow the printed book. A shared ride always offers
        // the same successor, regardless of either passenger's private stamps.
        public static int FollowingTicket(TravelJournal book,int completed,bool shared)
        {
            if(book==null || completed<1 || completed>book.Tickets.Length)return 0;
            int n=book.Tickets.Length;
            if(!shared)
                for(int i=0;i<n-1;i++)
                {
                    var ticket=book.Tickets[(completed+i)%n];
                    if(!book.HasStamp(ticket))return ticket.Ordinal;
                }
            return completed%n+1;
        }

        // The arrival train and the next ticket are independent. Preserve
        // the rider’s choice after browsing, without moving them or their peer.
        public bool NextRideAvailable=>InTokyo && !leftArrival && CurrentTicket?.Phase==Complete &&
            Trip is {Riding:false,InPassage:false} && Trip.Line==CurrentTicket.Ticket.Second &&
            Trip.Index==CurrentTicket.Ticket.Destination && !CarryingFare && Fare?.Phase!=CounterJourney.Step.Stamped;
        bool ShowingReceipt=>NextRideAvailable && receiptUntil>Time.unscaledTime;
        int SuggestedOrdinal=>browsedCompletion?chosenTicket+1:
            FollowingTicket(journal,CurrentTicket.Ticket.Ordinal,SharedClock);

        bool ArrivalPad=>Gamepad.current!=null && !arrivalKeyboard;

        // A replay is a normal ticket, with only its live walking directions
        // folded away. Leave the timetable, door cues and paper plan usable.
        public bool BySigns=>bySigns && TicketActive && !SharedClock;
        public bool FindingBySigns=>BySigns && GuidingTransfer;
        bool SoloTicketInput=>Page==Page.Ride && !SharedClock && !attempt && !InLobby &&
            !SampleTrip.Active && !HasInvitation && !CrossingDoor && !overlayActive &&
            !ViewingPlan && !hidden && inspect<=0 && !TakingPicture &&
            (Application.isFocused || Application.isBatchMode);
        public bool CanReplayBySigns=>NextRideAvailable && SoloTicketInput;

        bool SignShortcut(Gamepad pad)
        {
            if(!Press(Key.L) && pad?.rightStickButton.wasPressedThisFrame!=true)return false;
            // Never turn a camera, timetable or boarding action into a restart.
            if(!SoloTicketInput || Down(Key.E) || Down(Key.Space) || Down(Key.C) || Press(Key.F) ||
               Press(Key.H) || Press(Key.P) || Press(Key.Tab) || Press(Key.M) || Press(Key.R) ||
               Press(Key.G) || pad!=null && (pad.buttonSouth.isPressed || pad.rightTrigger.isPressed ||
               pad.leftStickButton.isPressed || pad.buttonWest.wasPressedThisFrame ||
               pad.buttonNorth.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame ||
               pad.rightShoulder.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame))return false;
            if(FindingBySigns)
            {
                bySigns=false;
                return false; // Keep walking on the frame help is requested.
            }
            if(!NextRideAvailable || !StartTicket(CurrentTicket.Ticket.Ordinal))return false;
            bySigns=true;
            return true;
        }

        // Do not reuse the alight/confirm button at an arrival door. A
        // distinct press boards without a hold, double tap or timed choice.
        // Nothing is queued while the door is closed, or in another menu.
        bool ArrivalDoorInput(Gamepad pad,bool use)
        {
            if(!NextRideAvailable)return false;
            bool trigger=pad?.rightTrigger.wasPressedThisFrame==true;
            if(Keys?.anyKey.wasPressedThisFrame==true)arrivalKeyboard=true;
            if(pad!=null && (trigger || pad.buttonSouth.wasPressedThisFrame ||
               pad.leftStick.ReadValue().sqrMagnitude>.2f || pad.rightStick.ReadValue().sqrMagnitude>.2f))
                arrivalKeyboard=false;
            if(Trip.AtStairs || Trip.Prompt!=Action.Board)return false;
            if(use)
            {
                if(!ShowingReceipt && noticeUntil<=Time.unscaledTime)Say("ticketPass",2);
                return true;
            }
            if(!trigger && !Press(Key.Space))return false;
            if(!overlayActive && !ViewingPlan && (Application.isFocused || Application.isBatchMode))
                UseTokyoAction();
            return true;
        }

        bool OpenNextTicket(Gamepad pad)
        {
            if(pad?.dpad.up.wasPressedThisFrame!=true || !NextRideAvailable)return SignShortcut(pad);
            arrivalKeyboard=false;
            Show(Page.Tickets);
            Journey11Pad=true;
            Cursor.visible=false;
            // Returning the D-pad and walking stick to neutral comes first.
            ticketDirections.Step(Vector2.zero,Vector2.up,Time.unscaledTime,true);
            return true;
        }

        void NextRideShortcut(float left,float bottom,float space,bool pad)
        {
            var next=journal.Tickets[SuggestedOrdinal-1];
            if(CanReplayBySigns)
            {
                // Give the actual ride the paper strip. Keep both secondary
                // choices in the same footprint as the old two-line leaflet.
                bool preview=CanPreviewArrival;
                float y=bottom-(preview?64:32);
                Box(left,y,space,46,Linen,.97f,4);
                Box(left+7,y+7,46,32,Rust,1,4);
                Center(pad?"R3":"L",left+7,y+7,46,32,17,Linen);
                Write(string.Format(L("ticketBySigns"),Serial(CurrentTicket.Ticket.Ordinal)),
                    left+64,y,space-75,46,18,Charcoal,true);
                y+=50;
                Box(left,y,space,preview?60:28,Charcoal,.9f,4);
                float badge=pad?78:40;
                Center(pad?"D-pad ↑":"K",left+4,y,badge,28,16,Brass);
                Write(L("ticketAnother"),left+badge+10,y,space-badge-183,28,16,Linen,true);
                Right(Serial(next.Ordinal)+"  "+Call(next.Second.Stops[next.Destination]),
                    left+space-172,y,160,28,16,Linen);
                if(preview)
                {
                    Center(pad?"RB":"P",left+4,y+31,badge,28,16,Brass);
                    Write(L("journeyPreview"),left+badge+10,y+31,space-badge-22,28,16,Linen,true);
                }
                return;
            }
            if(CanPreviewArrival)ArrivalShortcut(left,bottom-62,space,pad);
            Box(left,bottom,space,46,Linen,.97f,4);
            float key=pad?72:36;
            Box(left+7,bottom+7,key,32,Rust,1,4);
            Center(pad?"D-pad ↑":"K",left+7,bottom+7,key,32,17,Linen);
            Write(L("ticketAnother"),left+key+17,bottom,space-key-191,46,17,Charcoal,true);
            Right(Serial(next.Ordinal)+"  "+Call(next.Second.Stops[next.Destination]),
                  left+space-172,bottom,160,46,17,Rust);
        }

        void PrepareTickets()
        {
            ticketBack=Page;
            confirmTrip=false;
            if(ArrivalPreview)return;
            if(CurrentTicket?.Phase==Complete)
            {
                if(Press(Key.K))arrivalKeyboard=true;
                // Suggest only when the player opens the book. Keep their
                // subsequent selection, including a deliberately viewed host
                // ticket, until the next trip. Starting still requires input.
                if(!browsedCompletion)
                {
                    chosenTicket=SuggestedOrdinal-1;
                    browsedCompletion=true;
                }
            }
            else if(CurrentTicket!=null)chosenTicket=CurrentTicket.Ticket.Ordinal-1;
            else if(Page==Page.Title)
            {
                // K, the title card and the ordinary ticket button all open
                // the same review. Starting a trip still takes a fresh input.
                var suggested=TitleTripCard(journal,SampleTrip.Current);
                chosenTicket=SampleTrip.Active?SampleTrip.Ticket-1:(suggested?.Ordinal??1)-1;
            }
            else
            {
                chosenTicket=0;
                for(int i=0;i<journal.Tickets.Length;i++)
                    if(!journal.HasStamp(journal.Tickets[i])){chosenTicket=i;break;}
            }
        }

        void UseTicket()
        {
            if(TicketActive || CarryingFare)
            {
                if(TicketActive && CurrentTicket.Ticket==journal.Tickets[chosenTicket]){Show(Page.Ride);return;}
                if(!confirmTrip){confirmTrip=true;return;}
            }
            // The host's ticket can be accepted without companion guidance.
            // Leave the same space at the door as the paired start does.
            int ordinal=chosenTicket+1;
            if(StartTicket(ordinal) && HostTicket==ordinal)
                MakeBoardingRoom(Trip,peers[0].Pose);
        }

        // One axis at a time. The lower release threshold keeps a held
        // stick steady. A slow frame delivers one move, never a queued burst.
        public struct TicketDirections
        {
            Vector2Int held;
            float repeat;
            bool neutral;

            public Vector2Int Step(Vector2 stick,Vector2 dpad,float now,bool interrupt=false)
            {
                var v=dpad.sqrMagnitude>.1f?dpad:stick;
                float x=Mathf.Abs(v.x),y=Mathf.Abs(v.y);
                if(interrupt || Mathf.Max(x,y)<.32f)
                {
                    neutral=interrupt && Mathf.Max(x,y)>=.32f;
                    return held=default;
                }
                if(neutral)return default;
                var move=x>y?new Vector2Int(v.x>0?1:-1,0):new Vector2Int(0,v.y>0?1:-1);
                if(move!=held)
                {
                    if(Mathf.Max(x,y)<.55f)return default;
                    // Avoid page turns when the stick grazes a diagonal.
                    if(held!=default && Mathf.Abs(x-y)<.15f)return default;
                    repeat=now+.39f;
                    return held=move;
                }
                if(now<repeat)return default;
                repeat=now+.135f;
                return move;
            }
        }

        TicketDirections ticketDirections;
        Vector2Int ticketStep;
        bool ticketDropFocus,ticketConfirm,ticketY,ticketX;
        int ticketHorizontal;
        bool OnCurrentTicket=>TicketActive && journal.Tickets[chosenTicket]==CurrentTicket.Ticket;

        void TicketPadTick(Gamepad pad)
        {
            var mouse=Mouse.current;
            bool desktop=Keys?.anyKey.wasPressedThisFrame==true || mouse!=null &&
                (mouse.delta.ReadValue().sqrMagnitude>.01f || mouse.scroll.ReadValue().sqrMagnitude>.01f ||
                 mouse.leftButton.isPressed || mouse.leftButton.wasReleasedThisFrame || mouse.rightButton.isPressed);
            bool wasPad=Journey11Pad;
            ticketStep=default;
            ticketConfirm=ticketY=ticketX=false;
            ticketHorizontal=0;
            if(pad==null)
            {
                Journey11Pad=ticketDropFocus=false;
                ticketDirections=default;
                return;
            }
            var left=pad.leftStick.ReadValue();
            var right=pad.rightStick.ReadValue();
            bool a=pad.buttonSouth.wasPressedThisFrame,b=pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
            bool x=pad.buttonWest.wasPressedThisFrame,y=pad.buttonNorth.wasPressedThisFrame;
            int shoulder=(pad.rightShoulder.wasPressedThisFrame?1:0)-(pad.leftShoulder.wasPressedThisFrame?1:0);
            bool button=a || b || x || y || shoulder!=0;
            ticketStep=ticketDirections.Step(left.sqrMagnitude>=right.sqrMagnitude?left:right,
                pad.dpad.ReadValue(),Time.unscaledTime,desktop || button);
            Journey11Pad=PreviewPadMode(wasPad,true,button || ticketStep!=default,desktop);
            if(!Journey11Pad){ticketDropFocus=false;return;}
            // First A after a mouse/keyboard handoff shows the target. Only
            // a fresh press can start a journey or accept a replacement.
            ticketConfirm=wasPad && a && !x && !y && !b && shoulder==0;
            ticketY=y;
            ticketX=x;
            ticketHorizontal=shoulder!=0?shoulder:ticketStep.x;
        }

        void DropCurrentTicket()
        {
            if(!OnCurrentTicket || confirmTrip)return;
            ClearTicket();
            OpenWindow();
            Show(Page.Ride);
        }

        void TicketKeys()
        {
            if(Press(Key.K)){Back();return;}
            if(Journey11Page!=0){Journey11Keys();return;}
            if((Press(Key.P) || ticketY) && CanPreviewJourney11){PreviewJourney11();return;}
            if(ticketConfirm && ticketDropFocus){DropCurrentTicket();return;}
            if(Press(Key.Enter) || ticketConfirm){UseTicket();return;}
            if(confirmTrip)return;
            int n=journal.Tickets.Length;
            int direction=Press(Key.LeftArrow)?-1:Press(Key.RightArrow)?1:ticketHorizontal;
            if(direction!=0)
            {
                chosenTicket=(chosenTicket+n+direction)%n;
                ticketDropFocus=false;
            }
            else if(ticketStep.y!=0)ticketDropFocus=ticketStep.y<0 && OnCurrentTicket;
        }

        static string Serial(int number)=>number.ToString("00");

        // A track belongs to the platform where this leg starts. A stop
        // count belongs to the route between two stations. Ordinary platforms
        // without numbered signs should show just the train's direction.
        public static (int track,string platform,string stops) PrintedLeg(TransferTicket t,bool onward,
            string trackLabel,string stopsLabel)
        {
            int track=onward?InterchangeTrack.Number(t.Second,t.SecondHub,t.SecondDirection):
                InterchangeTrack.Number(t.First,t.Origin,t.FirstDirection);
            return (track,track>0?string.Format(trackLabel,track):null,
                string.Format(stopsLabel,onward?t.SecondStops:t.FirstStops));
        }

        // Russian and Polish share these three forms for counts 1–20.
        // Use a number-neutral field label for a longer custom route.
        public static string StopCountKey(int n)=>n switch
        {
            1=>"ticketOneStop",
            >=2 and <=4=>"ticketFewStops",
            >=5 and <=20=>"ticketManyStops",
            _=>"ticketStops"
        };

        public static string TicketOrderKey(TravelJournal book,TransferTicket t)=>
            t.Id=="otemachi-shimbashi" && book.HasStamp(book.Tickets[0])?"ticketTokyoReturn":"ticketOrder";

        public static string TicketTipKey(TransferTicket t)=>t.Id=="tokyo-hibiya"?"ticketGreenTip":
            t.First.Stops[t.FirstHub].Name switch
            {
                "新宿"=>"westTip","御茶ノ水"=>"riverTip","東京"=>"tokyoTip",AkasakaWalk.Station=>"akasakaTip",_=>"ticketTip"
            };

        void TicketPanel()
        {
            if(Journey11Page!=0){Journey11Card();return;}
            const int tan=0xe2d5b8,ink=0x303333;
            Box(0,0,width,height,Charcoal,.77f);
            float a=(width-1056)*.5f,b=(height-688)*.5f;
            Box(a-28,b-17,1112,723,Charcoal,.94f,9);
            var t=journal.Tickets[chosenTicket];
            bool done=journal.HasStamp(t),current=OnCurrentTicket;
            Write(L("tickets"),a,b+1,709,54,37,Linen,true);
            Right(L("stamps")+"     "+journal.TicketCount+" / "+journal.Tickets.Length,a+735,b+9,321,41,20,Brass);
            string Stops(int n)=>L(StopCountKey(n))+(n is >=1 and <=20?"":"  {0}");
            var first=PrintedLeg(t,false,L("changeTrack"),Stops(t.FirstStops));
            var onward=PrintedLeg(t,true,L("changeTrack"),Stops(t.SecondStops));
            var tip=TicketTipKey(t);
            string guidance=tip=="ticketGreenTip"?
                string.Format(L(tip),onward.track,Towards(t.Second,t.SecondHub,t.SecondDirection)):L(tip);
            Write(guidance,a,b+61,1054,34,18,Fog);
            float y=b+111;
            Box(a,y,1056,316,Linen,1,6);
            Box(a+814,y,242,316,0xeee1c5,1,5);
            for(int i=0;i<31;i++)Box(a+813,y+5+i*10,2,6,0xbcae92);
            Box(a+805,y-9,18,18,Charcoal,1,9);
            Box(a+805,y+307,18,18,Charcoal,1,9);
            Write("乗 継 乗 車 券      /      昭 和 55 年 10 月",a+37,y+15,379,36,17,Rust,true);
            Right(string.Format(Stops(t.Stops),t.Stops)+"       /       "+(t.Metres/1000f).ToString("0.0")+"  km",a+447,y+14,330,38,17,ink);
            Box(a+36,y+59,742,2,tan);
            var origin=t.First.Stops[t.Origin];
            var hub=t.First.Stops[t.FirstHub];
            var end=t.Second.Stops[t.Destination];
            void Station(TokyoStop stop,int x)
            {
                Center(stop.Name,a+x-103,y+69,206,61,38,ink);
                Center(stop.Roman,a+x-108,y+126,216,35,20,ink);
            }
            Station(origin,136);
            Station(hub,406);
            Station(end,679);
            Center("→",a+242,y+86,60,48,32,Rust);
            Center("→",a+514,y+86,60,48,32,Rust);
            Box(a+136,y+178,270,6,t.First.Colour);
            Box(a+406,y+178,273,6,t.Second.Colour);
            for(int i=0;i<3;i++)
            {
                int x=i==0?136:i==1?406:679;
                Box(a+x-10,y+171,20,20,ink,1,10);
                Box(a+x-6,y+175,12,12,Linen,1,6);
            }
            void Leg(TokyoLine line,int from,int direction,int x,int midpoint,(int track,string platform,string stops) print)
            {
                Box(a+midpoint-63,y+165,126,32,0xe9dec5,1,16);
                Center(print.stops,a+midpoint-58,y+165,116,32,16,ink);
                Box(a+x,y+221,42,42,line.Colour,1,21);
                Box(a+x+6,y+227,30,30,Linen,1,15);
                Center(line.Code,a+x+6,y+225,30,31,18,ink);
                Write(Route(line),a+x+57,y+211,print.track>0?176:280,32,19,ink,true);
                if(print.track>0)
                {
                    Box(a+x+242,y+211,95,32,ink,1,4);
                    Center(print.platform,a+x+248,y+211,83,32,17,Linen);
                }
                Write(L("direction")+"   "+Towards(line,from,direction),a+x+57,y+242,281,40,17,0x5d5547);
            }
            Leg(t.First,t.Origin,t.FirstDirection,54,271,first);
            Leg(t.Second,t.SecondHub,t.SecondDirection,441,543,onward);
            Box(a+406,y+217,2,60,tan);
            Center("No.   55 – 10 – "+Serial(t.Ordinal),a+828,y+16,214,40,17,Rust);
            InkStamp(chosenTicket,a+844,y+63,182,done?Rust:0xbeb093);
            Center(done?"乗 車 済":"記 念 ス タ ン プ",a+827,y+253,216,42,18,done?Rust:0x756851);
            int count=journal.Tickets.Length;
            float gap=count>12?6:16,cell=(1056+gap)/count,w=cell-gap;
            for(int i=0;i<journal.Tickets.Length;i++)
            {
                var other=journal.Tickets[i];
                float x=a+i*cell,z=b+446;
                var rect=R(x,z,w,110);
                bool active=chosenTicket==i,hover=rect.Contains(MenuPointer) && !confirmTrip;
                int paper=active?(Journey11Pad && !ticketDropFocus?Brass:Linen):hover?0x465155:0x2c3538;
                Box(x,z,w,110,paper,1,4);
                Box(x,z,w*.5f,5,other.First.Colour);
                Box(x+w*.5f,z,w*.5f,5,other.Second.Colour);
                InkStamp(i,x+w*.5f-30,z+14,60,journal.HasStamp(other)?(active?Rust:0xf48368):active?0x847a68:0x919991);
                Center(Serial(other.Ordinal)+(count>12?" ":"  ")+other.First.Code+"›"+other.Second.Code,x+1,z+73,w-2,33,count>10?13:16,active?ink:Linen);
                if(!confirmTrip && MenuButton(rect,GUIContent.none,GUIStyle.none))chosenTicket=i;
            }
            string hint=confirmTrip?L("ticketReplace"):online?L("ticketGroup"):NextRideAvailable?L("ticketFresh"):
                ticketBack==Page.Title && !SampleTrip.Active && journal.TicketCount>0?L(TicketOrderKey(journal,t)):"";
            Write(hint,a,b+565,1056,39,18,confirmTrip?Brass:Fog,true);
            if(Journey11Pad && !confirmTrip)
            {
                Center("←",a-28,b+446,28,110,22,Brass);
                Center("→",a+1056,b+446,28,110,22,Brass);
            }
            bool Button(string label,float left,float size,bool primary,string key,string shortcut)
            {
                if(!Journey11Pad)return TicketButton(L(label),left,b+617,size,58,primary,key);
                Box(left,b+617,size,58,primary?Rust:0x304148,1,4);
                Write(L(label),left+17,b+617,size-76,58,20,Linen,true);
                if(shortcut=="↑" || shortcut=="↓")Center(shortcut,left+size-46,b+617,34,58,24,Brass);
                else PreviewFace(shortcut,left+size-49,b+628,36);
                return MenuButton(R(left,b+617,size,58),GUIContent.none,GUIStyle.none);
            }
            if(Button(confirmTrip?"cancel":"back",a,228,false,"‹","B")){Back();return;}
            if(CanPreviewJourney11)Journey11Button(a+244,b+617);
            if(current && Button("ticketDrop",a+244,362,ticketDropFocus,"",ticketDropFocus?"A":"↓"))
            {DropCurrentTicket();return;}
            if(Button(current?"resume":"start",a+623,433,!ticketDropFocus,"→",ticketDropFocus?"↑":"A"))UseTicket();
        }

        void TicketHud()
        {
            if(Event.current.type!=EventType.Repaint || CurrentTicket==null || recording)return;
            var run=CurrentTicket;
            var t=run.Ticket;
            if(ShowingReceipt)
            {
                // Stay inside the nameplate exclusion and below the station
                // banner. This is a hint only. The platform stays interactive.
                float a=width*.5f-243;
                Box(a,121,486,104,Linen,.97f,5);
                InkStamp(t.Ordinal-1,a+9,129,88,Rust);
                Box(a+101,131,1,84,Rust,.3f);
                Write(L("ticketStamped")+"   /   "+Serial(t.Ordinal),a+110,124,269,28,17,Rust,true);
                Box(a+390,128,84,24,Charcoal,1,4);
                Center(journal.TicketCount+" / "+journal.Tickets.Length,a+392,128,80,24,16,Linen);
                Write(t.Second.Stops[t.Destination].Name+"   "+t.Second.Stops[t.Destination].Roman,
                    a+110,152,364,34,23,Charcoal,true);
                Box(a+110,187,364,1,Charcoal,.26f);
                Write(L("ticketPass"),a+110,189,364,33,18,Charcoal,true);
                return;
            }
            if(!TicketActive || noticeUntil>Time.unscaledTime)return;
            var l=run.NextLine;
            bool walkNow=run.Phase==Walk;
            bool leave=run.Phase is LeaveFirst or LeaveSecond;
            string aim=Call(l.Stops[run.NextIndex]);
            var door=TicketPlatform;
            string action=walkNow?L("ticketOnFoot"):Trip.Riding?L(run.RideInstruction??"ticketRide"):
                L(door switch
                {
                    PlatformCue.Board=>"board", PlatformCue.Approach=>"pairDoor",
                    PlatformCue.Hold=>HoldMessage,
                    PlatformCue.Opening=>"doorsSoon", PlatformCue.Closing=>"closing",
                    PlatformCue.Departing=>"trainLeaving", PlatformCue.Arriving=>"trainComing",
                    _=>"wait"
                });
            string target=leave||Trip.Riding?aim:Route(l);
            if(door is not (PlatformCue.None or PlatformCue.Board))target="";
            string detail=Trip.Riding?L("ticketStops")+"   "+run.RemainingStops+"     /     "+Route(l):
                L("direction")+"   "+Towards(l,0,run.NextDirection)+"     /     "+L("ticketRide")+"   "+aim;
            bool signs=FindingBySigns;
            if(walkNow)detail=signs?Route(l)+"   →   "+Towards(l,0,run.NextDirection):
                Trip.Transfer.GuideTo(l.Code,run.NextDirection)+"     /     "+L("direction")+"   "+Towards(l,0,run.NextDirection);
            if(run.ThroughStop)
            {
                target="";
                detail=L(run.Phase==RideSecond?"ticketDestination":"ticketChangeAt")+"   "+aim+"     /     "+L("ticketStops")+"   "+run.RemainingStops;
            }
            else if((run.Phase is LeaveFirst or LeaveSecond) && !run.WrongWay)
            {
                detail=run.Phase==LeaveFirst ? L("switch")+"    /    "+Route(t.Second) : Route(l);
            }
            if(run.WrongWay && !leave)
            {
                action=L("ticketWrong");
                target=aim;
                detail=Trip.Riding?L("leave"):Trip.Transfer==null?"R   "+L("reverse"):signs?L("ticketOpposite"):
                    Trip.Transfer.GuideTo(l.Code,run.NextDirection)+"   "+L("ticketOpposite");
            }
            // A waiting companion may let an entire train pass. Avoid
            // telling them to board while the other panel says to wait.
            if(door==PlatformCue.Hold)
            {
                detail=Route(l)+"   →   "+Towards(l,0,run.NextDirection);
            }
            // A printed track is useful in solo play too. A line can
            // serve two sides of an island, and not every stop is signed.
            int number=run.BoardingTrack;
            if(number>0)
            {
                if(walkNow)
                {
                    target=" /   "+TrackText(number);
                    if(!signs)detail=Trip.Transfer.GuideTo(l.Code,run.NextDirection)+"     /     "+Route(l)+"   →   "+Towards(l,0,run.NextDirection);
                }
                else if(door==PlatformCue.Hold)detail=TrackText(number)+"   /   "+detail;
                else detail=TrackText(number)+"   /   "+L("ticketRide")+"   "+aim;
            }
            float x=width*.5f-245;
            int ink=run.WrongWay || door is PlatformCue.Closing or PlatformCue.Departing?Brass:door==PlatformCue.Board?Mint:Linen;
            string title=target.Length==0?action:action+"    "+target;
            if(signs && SoloTicketInput)
            {
                float y=CompactHud?104:122;
                Box(x+102,y,286,32,Charcoal,.9f,4);
                Center((Gamepad.current==null?"L":"L / R3")+"    "+L("ticketArrows"),
                    x+109,y,272,32,16,Mint);
            }
            if(CompactHud)
            {
                Box(x,26,490,76,Charcoal,.91f,5);
                Box(x,26,7,76,l.Colour);
                Write(title,x+22,30,451,35,21,ink,true);
                Write(detail,x+22,63,451,31,17,Brass);
                return;
            }
            Box(x,26,490,94,Charcoal,.89f,5);
            Box(x+12,38,67,70,Linen,1,3);
            Box(x+12,38,67,6,l.Colour);
            Center("K",x+16,45,59,23,14,Charcoal);
            Center(Serial(t.Ordinal),x+16,65,59,35,24,Rust);
            Write(title,x+95,35,377,36,21,ink,true);
            Write(detail,x+95,72,377,33,17,Brass);
            int riders=TicketRiders(t.Ordinal);
            if(riders>1)
            {
                Box(x+102,121,286,30,Charcoal,.9f,4);
                Center(L("routeCount")+"   "+riders,x+109,121,272,30,16,Linen);
            }
        }
    }
}
