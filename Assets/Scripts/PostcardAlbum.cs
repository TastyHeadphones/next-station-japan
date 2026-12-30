using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shiosai
{
    public sealed partial class Journey
    {
        PostcardRoll roll;
        string[] prints=Array.Empty<string>();
        Texture2D proof;
        int plateIndex;
        bool albumError;

        void CloseRoll()
        {
            if(proof)Destroy(proof);
            proof=null;
            prints=Array.Empty<string>();
            roll=null;
            plateIndex=0;
            albumError=false;
        }

        void OpenRoll()
        {
            CloseRoll();
            try
            {
                roll=CurrentRoll();
                prints=roll.Index();
                if(prints.Length>0)Turn(0);
            }
            catch(Exception){albumError=true;}
        }

        void Turn(int change)
        {
            if(prints.Length==0)return;
            if(proof)Destroy(proof);
            proof=null;
            albumError=false;
            plateIndex=(plateIndex+change+prints.Length)%prints.Length;
            try
            {
                var data=roll.Read(prints[plateIndex]);
                proof=new Texture2D(2,2,TextureFormat.RGBA32,true,false){wrapMode=TextureWrapMode.Clamp};
                if(!proof.LoadImage(data,true) || proof.width!=Postcard.Width || proof.height!=Postcard.Height)
                    throw new InvalidDataException();
            }
            catch(Exception)
            {
                if(proof)Destroy(proof);
                proof=null;albumError=true;
            }
        }

        void AlbumKeys(Gamepad pad)
        {
            if(Press(Key.LeftArrow) || pad?.leftShoulder.wasPressedThisFrame==true)Turn(-1);
            if(Press(Key.RightArrow) || pad?.rightShoulder.wasPressedThisFrame==true)Turn(1);
        }

        void AlbumArrow(float x,float y,int delta)
        {
            Rect r=R(x,y,80,80);
            Box(x,y,80,80,r.Contains(MenuPointer)?Rust:0x2b3537,1,40);
            Center(delta<0?"‹":"›",x,y-6,80,80,48,Linen);
            if(MenuButton(r,GUIContent.none,GUIStyle.none))Turn(delta);
        }

        void AlbumPanel()
        {
            float left=(width-960)*.5f,y=(height-640)*.5f;
            Box(0,0,width,height,0x101719,.99f);
            Box(left,y-67,6,40,Rust);
            Write(L("album"),left+20,y-79,380,60,32,Linen,true);
            Center(prints.Length==0?"":(plateIndex+1).ToString("D2")+"   /   "+prints.Length.ToString("D2"),
                left+385,y-74,190,55,21,Brass);
            if(roll?.Folder!=null && prints.Length>0 &&
               TicketButton(L("albumFolder"),left+686,y-72,274,49,false,""))
            {
                try{Application.OpenURL(new Uri(roll.Folder+Path.DirectorySeparatorChar).AbsoluteUri);}
                catch(Exception){albumError=true;}
            }
            Box(left+7,y+10,960,640,0x000000,.42f);
            if(proof)
            {
                // Preserve the original sRGB print. GUI.DrawTexture gamma-corrects it twice.
                if(Event.current.type==EventType.Repaint)Graphics.DrawTexture(R(left,y,960,640),proof);
            }
            else
            {
                Box(left,y,960,640,Linen);
                InkStamp(0,left+390,y+158,180,Rust);
                Center(L(albumError?"cardMissing":Printing?"printing":"cardHint"),left+45,y+356,870,75,27,Charcoal);
                Center("C     /     L3",left+45,y+430,870,54,22,SlateInk);
            }
            if(prints.Length>1)
            {
                AlbumArrow(left-120,y+280,-1);
                AlbumArrow(left+1000,y+280,1);
            }
            Write(L(proof || albumError?"cardHint":"localOnly"),left,y+652,706,38,19,Linen,true);
            if(proof || albumError)Write(prints.Length>1?"←   →    /    LB   RB      "+L("localOnly"):L("localOnly"),
                left,y+687,707,32,16,Fog);
            if(TicketButton(L("back"),left+730,y+658,230,52,true,"‹"))Back();
        }
        void CameraHint(float x,float y,float span,float h,bool coast)
        {
            bool pad=UnityEngine.InputSystem.Gamepad.current!=null;
            Box(x,y,span,h,coast?Navy:Charcoal,.87f,coast?12:4);
            float inset=(h-29)*.5f;
            Box(x+12,y+inset,pad?66:31,29,coast?Mint:Linen,1,3);
            Center(pad?"C / L3":"C",x+12,y,pad?66:31,h,16,Charcoal);
            float offset=pad?84:49;
            Center(L(Printing?"printing":"album"),x+offset,y,span-offset-9,h,16,coast?Paper:Linen);
        }
        const int SlateInk=0x53605c;
    }
}
