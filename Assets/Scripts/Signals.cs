using Mirror;
using UnityEngine;

namespace Shiosai
{
    // Signal IDs are part of the lobby protocol. Zero is filtered free text.
    public static class QuickChat
    {
        static readonly string[] Keys={"greet","gather","waitForMe","thisWay","boardingNow","getOffNext","thanks","goodbye"};
        public static int Count=>Keys.Length;
        public static string Key(byte id)=>id>0 && id<=Count?Keys[id-1]:null;

        public static bool Normalize(ref ChatLine message)
        {
            if(message.signal!=0)return Key(message.signal)!=null && string.IsNullOrEmpty(message.text);
            if(string.IsNullOrEmpty(message.text) || message.text.Length>160)return false;
            message.text=RideSession.Clean(message.text);
            return message.text.Length!=0;
        }
    }

    public sealed partial class Journey
    {
        float nextChat;
        public bool SendText(string text)=>SendMessageToGroup(new ChatLine{text=text});
        public bool SendSignal(byte id)=>SendMessageToGroup(new ChatLine{signal=id});

        bool SendMessageToGroup(ChatLine message)
        {
            if(!online || !NetworkClient.isConnected || !textEnabled || Time.unscaledTime<nextChat ||
                !QuickChat.Normalize(ref message))return false;
            NetworkClient.Send(message);
            nextChat=Time.unscaledTime+.8f;
            return true;
        }

        void Signals()
        {
            float x=width*.5f-360,y=height*.5f-250;
            Box(0,0,width,height,0x071319,.48f);
            Box(x,y,720,500,0x182529,.98f,9);
            Box(x,y,720,6,Mint);
            Write(L("quick"),x+31,y+25,510,44,31,Paper,true);
            Right((peers.Count+1)+"  /  16",x+552,y+25,136,44,21,Mint);
            Write(L("quickHint"),x+32,y+72,656,29,17,Fog);
            bool ready=Time.unscaledTime>=nextChat;
            for(byte id=1;id<=QuickChat.Count;id++)
            {
                float a=x+32+((id-1)%2)*334,b=y+124+((id-1)/2)*72;
                Rect hit=R(a,b,322,61);
                bool hover=ready && hit.Contains(MenuPointer);
                Box(a,b,322,61,hover?Mint:0x304144,1,5);
                Box(a+13,b+14,33,33,hover?Navy:0x192729,1,17);
                Center(id.ToString(),a+13,b+14,33,33,16,Mint);
                Write(L(QuickChat.Key(id)),a+58,b,249,61,19,hover?Navy:ready?Paper:Fog,true);
                if(MenuButton(hit,GUIContent.none,GUIStyle.none) && SendSignal(id)){Show(Page.Ride);return;}
            }
            if(!ready)Box(x+32,y+416,656*Mathf.Clamp01((nextChat-Time.unscaledTime)/.8f),3,Mint);
            if(Button(L("cancel"),x+32,y+430,656,47,false,""))Back();
        }
    }
}
