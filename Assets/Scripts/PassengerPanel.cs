using UnityEngine;
using UnityEngine.InputSystem;

namespace Shiosai
{
    public sealed partial class Journey
    {
        PassengerStudio portrait;
        int draftStyle,draftCoat,draftPose;
        float portraitYaw;
        bool closePortrait;
        void LoadPassenger()
        {
            // The offline profile keeps the original bare Coat key. New
            // demo and Steam profiles must never inherit another user's look.
            Coat=Mathf.Clamp(PlayerPrefs.GetInt(Profile("Coat"),0),0,Palette.Length-1);
            Style=Mathf.Clamp(PlayerPrefs.GetInt(Profile("PassengerStyle")),0,PassengerTailor.Styles-1);
        }
        void OpenPortrait()
        {
            draftStyle=Style;draftCoat=Coat;draftPose=0;
            portraitYaw=-14;closePortrait=false;
            portrait=new PassengerStudio(transform,Style,Palette[Coat]);
            UpdatePortrait();
        }
        void ClosePortrait()
        {
            portrait?.Dispose();
            portrait=null;
        }
        void UpdatePortrait()=>portrait?.Update(draftStyle,Palette[draftCoat],draftPose,closePortrait,portraitYaw);
        void ApplyPortrait()
        {
            Style=draftStyle;
            Coat=draftCoat;
            PlayerPrefs.SetInt(Profile("PassengerStyle"),Style);
            PlayerPrefs.SetInt(Profile("Coat"),Coat);
            PlayerPrefs.Save();
            Show(Page.Options);
        }
        void PortraitKeys()
        {
            if(Press(Key.LeftArrow))draftStyle=(draftStyle+PassengerTailor.Styles-1)%PassengerTailor.Styles;
            if(Press(Key.RightArrow))draftStyle=(draftStyle+1)%PassengerTailor.Styles;
            if(Press(Key.UpArrow))draftCoat=(draftCoat+Palette.Length-1)%Palette.Length;
            if(Press(Key.DownArrow))draftCoat=(draftCoat+1)%Palette.Length;
            if(Press(Key.Space))closePortrait=!closePortrait;
            if(Down(Key.Q)||Gamepad.current?.leftShoulder.isPressed==true)portraitYaw+=108*Time.unscaledDeltaTime;
            if(Down(Key.E)||Gamepad.current?.rightShoulder.isPressed==true)portraitYaw-=108*Time.unscaledDeltaTime;
            if(Press(Key.Enter))ApplyPortrait();
        }
        void PassengerPanel()
        {
            float x=(width-1080)/2,y=(height-710)/2;
            Box(0,0,width,height,Charcoal,.72f);
            Box(x,y,1080,710,Charcoal,.98f,10);
            Box(x,y,1080,6,Rust);
            float a=x+32,b=y+38,form=x+511;
            Box(a,b,438,634,Linen,1,4);
            if(portrait.Picture && Event.current.type==EventType.Repaint)
                GUI.DrawTexture(R(a+10,b+10,418,557.33f),portrait.Picture,ScaleMode.StretchToFill,false);
            if(Arrow("‹",a+10,b+576))portraitYaw+=30;
            if(Arrow("›",a+379,b+576))portraitYaw-=30;
            if(MenuButton(R(a+64,b+574,310,54),GUIContent.none,GUIStyle.none))closePortrait=!closePortrait;
            Center(L(closePortrait?"fullBody":"closeUp"),a+64,b+574,310,54,19,Rust);
            Write(L("myPassenger"),form,b-6,446,55,36,Linen,true);
            Right((draftStyle+1).ToString("D2"),form+458,b-5,78,55,33,Brass);
#if NSJ_OTEMACHI_DEMO
            const string tip="appearanceSolo";
#else
            const string tip="appearanceTip";
#endif
            Write(L(tip),form,b+54,533,37,18,Fog);
            Box(form,b+105,534,1,0x586365);
            Write(L("profile"),form,b+118,490,40,21,Linen,true);
            for(int i=0;i<PassengerTailor.Styles;i++)
            {
                float u=form+90*i;
                bool selected=draftStyle==i;
                var target=R(u,b+167,82,90);
                Box(u,b+167,82,90,selected?Brass:target.Contains(MenuPointer)?Linen:0x394649,1,4);
                if(portrait.Profiles && Event.current.type==EventType.Repaint)
                    GUI.DrawTextureWithTexCoords(R(u+3,b+170,76,76),portrait.Profiles,new(i/6f,0,1f/6,1),false);
                if(MenuButton(target,GUIContent.none,GUIStyle.none))draftStyle=i;
            }
            Write(L("coat"),form,b+277,510,40,21,Linen,true);
            for(int i=0;i<Palette.Length;i++)
            {
                float u=form+i*90;
                var r=R(u,b+321,82,70);
                Box(u+8,b+322,66,66,draftCoat==i?Brass:r.Contains(MenuPointer)?Linen:0x314247,1,33);
                Box(u+11,b+325,60,60,Charcoal,1,30);
                Box(u+14,b+328,54,54,Palette[i],1,27);
                if(i==draftCoat)Center("✓",u,b+320,82,67,23,i==2||i==5?Charcoal:Linen);
                if(MenuButton(r,GUIContent.none,GUIStyle.none))draftCoat=i;
            }
            Write(L("pose"),form,b+407,500,44,21,Linen,true);
            for(int i=0;i<4;i++)
            {
                float u=form+i*135;
                var target=R(u,b+457,127,57);
                string key=i switch {1=>"walking",2=>"wave",3=>"sit",_=>"stand"};
                Box(u,b+457,127,57,i==draftPose?Linen:target.Contains(MenuPointer)?0x536267:0x303e42,1,4);
                Center(L(key),u+9,b+456,109,57,17,i==draftPose?Charcoal:Linen);
                if(MenuButton(target,GUIContent.none,GUIStyle.none))
                {
                    draftPose=i;
                    if(i!=0)closePortrait=false;
                    if(i==3)portraitYaw=-51;
                }
            }
            Box(form,b+546,532,1,0x586365);
            if(Button(L("cancel"),form,b+576,219,57,false,"")){Show(Page.Options);return;}
            if(Button(L("apply"),form+235,b+576,297,57,true,"✓"))ApplyPortrait();
        }
    }
}
