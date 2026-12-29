using UnityEngine;
using UnityEngine.InputSystem;
using static Shiosai.CounterJourney.Step;

namespace Shiosai
{
    public sealed partial class Journey
    {
        public CounterJourney Fare {get;private set;}
        bool CarryingFare=>Fare?.Phase is Issued or Clipped or Aboard or Tokyo;
        Texture2D card;
        float reveal,windowHint;
        bool InspectCard=>!overlayActive && (Application.isFocused || Application.isBatchMode) &&
            (Down(Key.B) || Gamepad.current?.dpad.up.isPressed==true);
        bool ReadingSouvenir=>Down(Key.B) || Gamepad.current?.rightShoulder.isPressed==true;
        string CardKey=>(Gamepad.current==null?"B":"B / ↑")+"   "+L("paperHold");

        void OpenWindow()
        {
            Fare=new CounterJourney(Trip);
            windowHint=Time.unscaledTime+35;
            reveal=0;
            city.WindowTime=-1;
        }

        public bool TakeTicket()
        {
            if(!InTokyo || Page!=Page.Ride || TicketActive || Fare==null || !Fare.Collect())return false;
            city.WindowTime=0;
            reveal=Time.unscaledTime+4.2f;
            return true;
        }

        void ObserveFare()
        {
            if(Fare==null)return;
            var old=Fare.Phase;
            var phase=Fare.Observe();
            if(phase==old)return;
            if(phase==Clipped && old==Issued)reveal=Time.unscaledTime+2.7f;
            if(phase==Stamped)
            {
                reveal=Time.unscaledTime+6;
                if(journal.Keep(Fare))StoreJournal();
            }
            if(phase==Ended)Say("paperLost",4);
        }

        void Card(int state,float centre,float top,float w)
        {
            card??=Resources.Load<Texture2D>("Showa/CounterTicket");
            float h=w*550/1200;
            var rect=R(centre-w/2,top,w,h);
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(-3.8f,rect.center);
            Rect uv=new(0,(2-state)/3f,1,1f/3);
            var tint=GUI.color;
            GUI.color=new Color(.06f,.04f,.02f,.63f);
            GUI.DrawTextureWithTexCoords(new(rect.x+2*scale,rect.y+5*scale,rect.width,rect.height),card,uv);
            GUI.color=tint;
            GUI.DrawTextureWithTexCoords(rect,card,uv);
            GUI.matrix=matrix;
        }

        bool OfferingWalk=>!walkingTour && !TicketActive && !journal.Kept && Fare?.Phase==Window &&
            Time.unscaledTime<=windowHint && Trip.Hub!=null && !Trip.Riding &&
            Trip.Line.Code=="M" && Trip.Direction==1;
        void FareHud()
        {
            if(Event.current.type!=EventType.Repaint || recording || TicketActive || Fare==null)return;
            var phase=Fare.Phase;
            if(phase==Ended)return;
            var hub=Trip.Hub;
            bool fresh=phase==Window;
            bool home=phase==Stamped;
            bool read=!fresh && !Trip.Seated && InspectCard;
            bool show=reveal>Time.unscaledTime && (phase!=Issued || city.WindowTime>=.86f);
            float mid=width*.5f;
            if(read || show)
            {
                float w=read?648:home?462:361;
                float lift=read?0:Mathf.SmoothStep(0,1,1-(reveal-Time.unscaledTime)*4);
                float x=read || home?mid:width-242;
                float top=read?height*.5f-148:height-(home?126:98)-w*.46f+lift*400;
                Card(home?2:phase==Issued?0:1,x,top,w);
                if(!home && !read && Trip.InPassage)
                {
                    Box(x-171,height-83,342,38,Charcoal,.9f,4);
                    Center(CardKey,x-164,height-83,328,38,17,Linen);
                }
            }
            if(home)
            {
                if(show)
                {
                    Box(mid-233,height-115,466,36,Charcoal,.92f,4);
                    Center(L("paperEnd"),mid-225,height-115,450,36,18,Linen);
                }
                return;
            }
            if(phase==Issued && reveal>Time.unscaledTime && hub!=null && hub.Position.z>195 && Mathf.Abs(hub.Position.x-212)<1.6f)return;
            if(Trip.Seated || noticeUntil>Time.unscaledTime || !Trip.InPassage &&
                (!Trip.Moving && Trip.Remaining<5 || Trip.Moving && Trip.Riding &&
                    (Trip.Remaining<9 || Trip.Time<Trip.Dwell+7)))return;
            var m=Network1980.Line("M");
            string tokyo=Call(m.Stops[m.Index("東京")]);
            string aim,detail;
            if(fresh)
            {
                if(hub==null || Trip.Riding || walkingTour && !Fare.AtWindow)return;
                var p=hub.Position;
                if(!(hub.Level==1 && p.z is >176 and <207 && p.x>199) &&
                   !OfferingWalk)return;
                if(Fare.AtWindow)
                {
                    Box(mid-226,height-154,452,62,Charcoal,.93f,4);
                    Box(mid-216,height-144,64,42,Linen,1,3);
                    Center(Gamepad.current==null?"E":"E / A",mid-216,height-144,64,42,21,Charcoal);
                    Center(L("paperGet")+"   ·   "+tokyo,mid-145,height-154,355,62,20,Linen);
                    return;
                }
                aim=L("window3")+"   →   "+tokyo;
                detail=hub.GuideWindow(false)+"    /    B1F   ·   "+L("paperExtra");
            }
            else if(phase==Issued)
            {
                aim=L("paperGate");
                detail=hub.GuideWindow(true)+"     /     "+L("paperVia");
            }
            else if(phase==Clipped)
            {
                aim=Fare.AtPlatform?L("paperVia"):L("ticketOnFoot");
                detail=Fare.AtPlatform?Route(m)+"     /     "+CardKey:hub.GuideTo("M",1)+"     /     "+L("paperVia");
            }
            else
            {
                aim=(phase==Tokyo?L("leave"):L("ticketRide"))+"   ·   "+tokyo;
                detail=Route(m)+"     /     "+CardKey;
            }
            Box(mid-224,26,448,82,Charcoal,.9f,4);
            Box(mid-224,26,6,82,m.Colour);
            Center(aim,mid-208,32,416,36,21,Linen);
            Center(detail,mid-208,68,416,31,17,Brass,false);
        }
    }
}
