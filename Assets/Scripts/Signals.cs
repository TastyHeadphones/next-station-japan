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

    // Local presentation only. A group signal has no position of its own.
    // Bind the one-shot animation to the pose visible at receipt.
    public struct SignalGesture
    {
        byte signal;
        Pose origin;
        double began;
        public bool Active=>signal!=0;
        public bool Wave=>signal is 1 or 8;
        public static bool Supports(byte id)=>id is 1 or 7 or 8;
        public void Begin(byte id,Pose pose,double now)
        {
            if(!Supports(id) || !double.IsFinite(now) || pose.reading || pose.wave)return;
            signal=id;
            origin=pose;
            began=now;
        }

        public bool Matches(Pose pose)=>!pose.wave && !pose.reading &&
            pose.seat==origin.seat && TokyoPresence.SameDestination(origin,pose) &&
            (pose.seat<0 || (pose.feet-origin.feet).sqrMagnitude<.0001f);

        public void Clear()=>this=default;

        public (float thanks,bool wave) Sample(double now)
        {
            double t=now-began;
            if(!Active)return default;
            if(!(t>=0 && t<1.65)){Clear();return default;}
            if(Wave)return (0,true);
            float phase=(float)System.Math.Min(t/.55,(1.65-t)/.85);
            return (Mathf.SmoothStep(0,1,phase),false);
        }
    }

    public sealed partial class Journey
    {
        SignalGesture mySignal;
        bool SignalsEnabled=>online && Playing && textEnabled && !pendingRemoval && Video.Motion>0;
        bool CanSignal=>SignalsEnabled && Time.time>=waveUntil && !ReadingMap &&
            (!InTokyo || !CrossingDoor && !benchMotion.Active);
        bool CanSignalFor(Peer p)=>SignalsEnabled && !p.Muted && !p.Blocked && p.Seen && p.Visible &&
            p.Model!=null && p.Model.Body && p.Model.Body.gameObject.activeInHierarchy &&
            p.SeenAt<=Time.unscaledTime && Time.unscaledTime-p.SeenAt<.35f;

        void ClearMySignal()
        {
            if(mySignal.Wave){visitor?.ResetWave();myself?.ResetWave();}
            mySignal.Clear();
        }

        void ClearSignals()
        {
            ClearMySignal();
            foreach(var peer in peers.Values)peer.ClearSignal();
        }

        // Only ReadChat calls here, including for the sender's server echo.
        // Never copy an automatic wave into LocalPose. Pose recipients do
        // not necessarily consent to receiving chat from this passenger.
        void AnimateSignal(ChatLine line)
        {
            if(!SignalsEnabled || !SignalGesture.Supports(line.signal))return;
            if(line.id==net.LocalId)
            {
                if(CanSignal)mySignal.Begin(line.signal,LocationPose(),Time.unscaledTimeAsDouble);
                return;
            }
            if(peers.TryGetValue(line.id,out var p) && CanSignalFor(p) && Project(p.Pose,out _,out _))
                p.Signal.Begin(line.signal,p.Pose,Time.unscaledTimeAsDouble);
        }

        (float thanks,bool wave) OwnGesture()
        {
            if(!mySignal.Active)return default;
            if(!CanSignal || !mySignal.Matches(LocationPose())){ClearMySignal();return default;}
            return mySignal.Sample(Time.unscaledTimeAsDouble);
        }

        (float thanks,bool wave) GestureFor(Peer p)
        {
            if(!p.Signal.Active)return default;
            if(!CanSignalFor(p) || !p.Signal.Matches(p.Pose)){p.ClearSignal();return default;}
            return p.Signal.Sample(Time.unscaledTimeAsDouble);
        }

        public float MyThankYou=>OwnGesture().thanks*Video.Motion;
        public bool MySignalWave=>OwnGesture().wave;
        public float ThankYouFor(int peer)=>peers.TryGetValue(peer,out var p)?GestureFor(p).thanks*Video.Motion:0;
        public bool SignalWaveFor(int peer)=>peers.TryGetValue(peer,out var p) && GestureFor(p).wave;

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
                bool gesture=CanSignal && SignalGesture.Supports(id);
                Write(L(QuickChat.Key(id)),a+58,b+(gesture?4:0),249,gesture?30:61,19,hover?Navy:ready?Paper:Fog,true);
                if(gesture)
                {
                    Box(a+58,b+41,13,3,hover?Navy:Mint);
                    Write(L(id==7?"bow":"wave"),a+78,b+30,229,25,15,hover?Navy:ready?Mint:Fog,true);
                }
                if(MenuButton(hit,GUIContent.none,GUIStyle.none) && SendSignal(id)){Show(Page.Ride);return;}
            }
            if(!ready)Box(x+32,y+416,656*Mathf.Clamp01((nextChat-Time.unscaledTime)/.8f),3,Mint);
            if(Button(L("cancel"),x+32,y+430,656,47,false,""))Back();
        }
    }
}
