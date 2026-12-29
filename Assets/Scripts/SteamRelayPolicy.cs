using System;
using System.Runtime.InteropServices;
using Steamworks;

namespace Shiosai
{
    // Fizzy's SteamNetworkingSockets path inherits the process defaults when
    // creating both the P2P listener and the client socket. Keep Steam Datagram
    // Relay available and prevent ICE from exchanging direct IP candidates.
    public static class SteamRelayPolicy
    {
        // Report only the route class. Avoid the SDK's free-form debug
        // description, which includes connection handles and peer information.
        public static string Route(int flags,uint relay)
        {
            if((flags & Constants.k_nSteamNetworkConnectionInfoFlags_LoopbackBuffers)!=0)return "loopback";
            if((flags & Constants.k_nSteamNetworkConnectionInfoFlags_Relayed)==0)return "unconfirmed";
            return relay!=0?"relay with POP":"relay without POP";
        }

        public delegate bool Write(ESteamNetworkingConfigValue key,ESteamNetworkingConfigScope scope,
            IntPtr instance,ESteamNetworkingConfigDataType type,IntPtr data);
        public delegate ESteamNetworkingGetConfigValueResult Read(ESteamNetworkingConfigValue key,
            ESteamNetworkingConfigScope scope,IntPtr instance,out ESteamNetworkingConfigDataType type,
            IntPtr data,ref ulong size);

        public static bool Configure(Write write,Read read)
        {
            const ESteamNetworkingConfigValue key=ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_P2P_Transport_ICE_Enable;
            const ESteamNetworkingConfigScope scope=ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Global;
            const ESteamNetworkingConfigDataType type=ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32;
            const int disabled=Constants.k_nSteamNetworkingConfig_P2P_Transport_ICE_Enable_Disable;
            var data=Marshal.AllocHGlobal(sizeof(int));
            try
            {
                // A null pointer restores Steam defaults. Pass an actual int32
                // zero, then require a successful and unambiguous readback.
                Marshal.WriteInt32(data,disabled);
                if(!write(key,scope,IntPtr.Zero,type,data))return false;
                Marshal.WriteInt32(data,-1);
                ulong size=sizeof(int);
                return read(key,scope,IntPtr.Zero,out var actual,data,ref size)==
                    ESteamNetworkingGetConfigValueResult.k_ESteamNetworkingGetConfigValue_OK &&
                    actual==type && size==sizeof(int) && Marshal.ReadInt32(data)==disabled;
            }
            catch(Exception error) when(error is DllNotFoundException or EntryPointNotFoundException or
                BadImageFormatException or TypeInitializationException or InvalidOperationException)
            {
                return false;
            }
            finally {Marshal.FreeHGlobal(data);}
        }
    }
}
