using System;
using Steamworks;

namespace Shiosai
{
    public interface IRideVoiceInput
    {
        void Start();
        void Stop();
        EVoiceResult Read(byte[] buffer,out uint count);
    }

    sealed class SteamVoiceInput : IRideVoiceInput
    {
        public void Start()=>SteamUser.StartVoiceRecording();
        public void Stop()=>SteamUser.StopVoiceRecording();
        public EVoiceResult Read(byte[] buffer,out uint count)=>
            SteamUser.GetVoice(true,buffer,(uint)buffer.Length,out count);
    }

    // Track push-to-talk separately from Steam's capture buffer. A key already
    // down on entering a ride can belong to chat, the overlay or another app.
    public sealed class RideVoiceCapture
    {
        readonly IRideVoiceInput input;
        readonly byte[] buffer=new byte[16384];
        bool armed,requested;

        public RideVoiceCapture(IRideVoiceInput source)=>input=source;

        public void Interrupt(ref bool recording,ref bool drain)
        {
            armed=requested=false;
            if(!recording)return;
            input.Stop();
            recording=false;
            drain=true;
        }

        public byte[] Tick(bool allowed,bool held,bool pressed,ref bool recording,ref bool drain)
        {
            if(!allowed || !held)
            {
                Interrupt(ref recording,ref drain);
                armed=allowed;
            }
            else
            {
                if(armed && pressed)requested=true;
                armed=false;
                if(requested && !drain && !recording)
                {
                    input.Start();
                    recording=drain=true;
                }
            }
            if(!drain)return null;

            // Steam continues capturing briefly after Stop. Even with no
            // available bytes, poll GetVoice through NotRecording. Never
            // forward this tail or start the next capture on top of it.
            var result=input.Read(buffer,out uint count);
            if(result==EVoiceResult.k_EVoiceResultNotRecording)
            {
                if(recording)armed=requested=false;
                recording=drain=false;
                return null;
            }
            if(!recording || result!=EVoiceResult.k_EVoiceResultOK || count==0 || count>4096)return null;
            var packet=new byte[count];
            Buffer.BlockCopy(buffer,0,packet,0,(int)count);
            return packet;
        }
    }
}
