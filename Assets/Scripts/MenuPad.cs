using UnityEngine;
using UnityEngine.InputSystem;

namespace Shiosai
{
    // Coordinates are top-left IMGUI pixels, including any offset of the HUD.
    // This class is independent of input devices and the number of OnGUI passes.
    public sealed class MenuPadCursor
    {
        public Vector2 Position { get; private set; }
        public bool Active { get; private set; }
        Rect bounds;
        Page page;
        Vector2 velocity,lastDirection;
        float nudgeTime,wheelTime;
        int wheelDirection,wheel;
        bool click,waitForNeutral;

        public static bool IsMenu(Page value) => value!=Page.Ride && value!=Page.Chat;
        static float Scale(Rect view) => Mathf.Min(view.width/1330f,view.height/820f);

        static Vector2 StartButton(Rect view) =>
            view.min+new Vector2(view.width*.057f+169*Scale(view),view.height*.213f+249*Scale(view));

        public void Enter(Page next,Rect view,bool fromPad,bool tokyo=false)
        {
            bool usePad=fromPad || Active;
            Release();
            page=next;
            bounds=view;
            Active=usePad && IsMenu(next);
            float s=Scale(view);
            // Title A keeps the original Start journey shortcut. Other menus open
            // near their controls without selecting a passenger, invite or setting.
            Position=next switch {
                Page.Title=>StartButton(view),
                Page.Graphics=>view.min+new Vector2(view.width*.038f+288*s,view.height*.5f-187*s),
                Page.Pause=>view.center+Vector2.up*((tokyo?-143:-223)*s),
                _=>view.center
            };
        }

        public void ClearActions(){click=false;wheel=0;}

        public void Release(bool wait=false)
        {
            Active=false;
            waitForNeutral=wait;
            ClearActions();
            velocity=lastDirection=Vector2.zero;
            nudgeTime=wheelTime=0;
            wheelDirection=0;
        }

        public void Tick(Rect view,float seconds,Vector2 stick,Vector2 dpad,int scroll,bool select,bool mouse,bool cancel=false)
        {
            ClearActions();
            if(!IsMenu(page) || view.width<1 || view.height<1){Release();return;}
            if(bounds!=view)
            {
                Vector2 fraction=Rect.PointToNormalized(bounds,Position);
                Position=Rect.NormalizedToPoint(view,fraction);
                bounds=view;
                select=false; // A pending press may belong to the old display mode.
            }

            const float dead=.13f;
            bool analog=stick.sqrMagnitude>dead*dead;
            bool precise=dpad.sqrMagnitude>.1f;
            if(page!=Page.Atlas)scroll=0;
            bool held=analog || precise || scroll!=0;
            if(mouse){Release(held);return;}
            // Back can close a nested panel (display confirmation or safety)
            // without changing Page. Never pass A through to its parent.
            if(cancel)return;
            if(waitForNeutral)
            {
                if(held)return;
                waitForNeutral=false;
            }
            if(!Active && !held && !select)return;
            // A pad taking over from the mouse first reveals its cursor. Never
            // activate an unseen control, especially in a changing online roster.
            if(!Active && page==Page.Title)Position=StartButton(view);
            click=select && (Active || page==Page.Title);
            Active=true;
            if(click)return; // Select exactly the target visible before this frame.
            float dt=Mathf.Clamp(seconds,0,.06f),s=Scale(view);

            Vector2 direction=precise?new Vector2(dpad.x,-dpad.y).normalized:Vector2.zero;
            if(direction!=lastDirection)nudgeTime=0;
            if(precise)
            {
                // Tap to move three design pixels. Hold for continuous fine motion.
                if(direction!=lastDirection)Position+=direction*(3*s);
                nudgeTime+=dt;
                if(nudgeTime>.17f)Position+=direction*(dt*s*Mathf.Lerp(95,285,nudgeTime-.17f));
            }
            lastDirection=direction;
            if(analog && !precise)
            {
                float strength=Mathf.InverseLerp(dead,1,stick.magnitude);
                Vector2 target=new Vector2(stick.x,-stick.y).normalized*Mathf.Lerp(36,1300,strength*strength);
                velocity=Vector2.MoveTowards(velocity,target,7400*dt);
                Position+=velocity*(dt*s);
            }
            else velocity=Vector2.zero;

            Position=new Vector2(Mathf.Clamp(Position.x,view.xMin,view.xMax-1),
                                 Mathf.Clamp(Position.y,view.yMin,view.yMax-1));
            wheelTime-=dt;
            if(scroll!=0 && (scroll!=wheelDirection || wheelTime<=0))
            {
                wheel=scroll;
                wheelTime=scroll==wheelDirection?0.105f:0.36f;
            }
            wheelDirection=scroll;
        }

        public bool Select(Rect area)
        {
            if(!click || !area.Contains(Position))return false;
            ClearActions();
            return true;
        }

        public int Scroll(Rect area)
        {
            if(wheel==0 || !area.Contains(Position))return 0;
            int delta=wheel;
            wheel=0;
            return delta;
        }
    }

    public sealed partial class Journey
    {
        readonly MenuPadCursor menuPad=new();
        bool dispatchPad;
        static Rect MenuCanvas=>new(0,0,Screen.width,Screen.height);
        Vector2 MenuPointer=>Page==Page.Tickets && Journey11Pad?new Vector2(-1,-1):
            menuPad.Active?menuPad.Position:Event.current.mousePosition;

        void MenuPadPage()
        {
            var pad=Gamepad.current;
            bool fromPad=pad!=null && (pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame ||
                        pad.buttonSouth.wasPressedThisFrame ||
                        pad.buttonEast.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame);
            menuPad.Enter(Page,MenuCanvas,fromPad,InTokyo);
            dispatchPad=false;
            // Tickets have direct focus and commands. Never let the old
            // pointer click through a change of ticket, page or overlay.
            Journey11Pad=Page==Page.Tickets && menuPad.Active && !Press(Key.K);
            if(Page==Page.Tickets)
            {
                menuPad.Release();
                ticketDirections=default;
                ticketDropFocus=false;
            }
            if(menuPad.Active || Journey11Pad)Cursor.visible=false;
        }

        void MenuPadTick(Gamepad pad)
        {
            if(!MenuPadCursor.IsMenu(Page))return;
            if(Page==Page.Tickets)
            {
                TicketPadTick(Application.isFocused && !overlayActive?pad:null);
                if(Cursor.visible==Journey11Pad)Cursor.visible=!Journey11Pad;
                return;
            }
            if(pad==null || !Application.isFocused || overlayActive)
            {
                if(menuPad.Active)Cursor.visible=true;
                menuPad.Release();
                return;
            }
            var mouse=Mouse.current;
            bool native=mouse!=null && (mouse.delta.ReadValue().sqrMagnitude>.01f ||
                mouse.scroll.ReadValue().sqrMagnitude>.01f || mouse.leftButton.isPressed ||
                mouse.leftButton.wasReleasedThisFrame || mouse.rightButton.isPressed);
            int down=pad.rightShoulder.isPressed || pad.rightTrigger.isPressed?1:0;
            int up=pad.leftShoulder.isPressed || pad.leftTrigger.isPressed?1:0;
            bool cancel=Press(Key.Escape) || pad.startButton.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame;
            Vector2 left=pad.leftStick.ReadValue(),right=pad.rightStick.ReadValue();
            menuPad.Tick(MenuCanvas,Time.unscaledDeltaTime,left.sqrMagnitude>=right.sqrMagnitude?left:right,
                pad.dpad.ReadValue(),down-up,pad.buttonSouth.wasPressedThisFrame,native,cancel);
            bool showMouse=!menuPad.Active;
            if(Cursor.visible!=showMouse)Cursor.visible=showMouse;
        }

        void BeginMenuPad()
        {
            var e=Event.current;
            if(menuPad.Active && (overlayActive || !Application.isFocused ||
               e.type==EventType.MouseDown || e.type==EventType.ScrollWheel ||
               (e.type==EventType.MouseMove && e.delta.sqrMagnitude>.01f)))
            {
                menuPad.Release(true);
                Cursor.visible=true;
            }
            dispatchPad=menuPad.Active && GUIUtility.hotControl==0 &&
                        (e.type==EventType.Layout || e.type==EventType.Repaint);
        }

        bool MenuButton(Rect area,GUIContent content,GUIStyle style)
        {
            // Keep native control allocation intact and never synthesize Enter,
            // OS clicks, device events or chat submissions.
            if(GUI.Button(area,content,style))
            {
                menuPad.ClearActions();
                return true;
            }
            return dispatchPad && GUI.enabled && menuPad.Select(area);
        }

        int MenuPadScroll(Rect area)=>dispatchPad?menuPad.Scroll(area):0;

        void EndMenuPad()
        {
            if(dispatchPad)menuPad.ClearActions();
            dispatchPad=false;
            if(!menuPad.Active || FullPreview || Event.current.type!=EventType.Repaint)return;
            Vector2 p=menuPad.Position/scale;
            // An enamel route marker with a light centre and contrasting rim.
            float u=Mathf.Max(1,.78f/scale);
            void Dot(float radius,int ink)
            {
                float r=radius*u;
                Box(p.x-r,p.y-r,r*2,r*2,ink,1,r);
            }
            Dot(13,Navy);Dot(11,Paper);
            Dot(8,Gamepad.current?.buttonSouth.isPressed==true?Mint:Rust);
            Dot(3,Navy);Dot(1.6f,Paper);
        }
    }
}
