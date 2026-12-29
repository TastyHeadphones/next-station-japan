#if !DISABLESTEAMWORKS
using Steamworks;
using System;
using System.Runtime.InteropServices;
using UnityEngine;
#if UNITY_SERVER
using Sockets = Steamworks.SteamGameServerNetworkingSockets;
#else
using Sockets = Steamworks.SteamNetworkingSockets;
#endif

namespace Mirror.FizzySteam
{
    public abstract class NextCommon
    {
        protected const int MAX_MESSAGES = 256;
        readonly IntPtr[] batch = new IntPtr[MAX_MESSAGES];

        // Mirror has already consumed this batch. Keeping the connection open
        // after Steam rejects a reliable batch would silently skip control
        // messages, including changes to privacy settings.
        protected static bool MustDisconnect(EResult result, int channelId)
        {
            if (result == EResult.k_EResultOK) return false;
            return channelId != Channels.Unreliable ||
                   (result != EResult.k_EResultLimitExceeded && result != EResult.k_EResultIgnored);
        }

        protected virtual void CloseSocket(HSteamNetConnection socket)
        {
            Sockets.CloseConnection(socket, 0, "Disconnected", false);
        }

        protected virtual EResult SendSocket(HSteamNetConnection conn, byte[] data, int channelId)
        {
            Array.Resize(ref data, data.Length + 1);
            data[data.Length - 1] = (byte)channelId;

            GCHandle pinnedArray = GCHandle.Alloc(data, GCHandleType.Pinned);
            try
            {
                IntPtr pData = pinnedArray.AddrOfPinnedObject();
                int sendFlag = channelId == Channels.Unreliable ? Constants.k_nSteamNetworkingSend_Unreliable : Constants.k_nSteamNetworkingSend_Reliable;
                EResult res = Sockets.SendMessageToConnection(conn, pData, (uint)data.Length, sendFlag, out long _);
                if (res != EResult.k_EResultOK) Debug.LogWarning($"Send issue: {res}");
                return res;
            }
            finally
            {
                pinnedArray.Free();
            }
        }

        protected (byte[], int) ProcessMessage(IntPtr ptrs)
        {
            try
            {
                SteamNetworkingMessage_t data = Marshal.PtrToStructure<SteamNetworkingMessage_t>(ptrs);
                if (data.m_cbSize < 2 || data.m_cbSize > Constants.k_cbMaxSteamNetworkingSocketsMessageSizeSend)
                    return (null, 0);
                int channel = Marshal.ReadByte(data.m_pData, data.m_cbSize - 1);
                if (channel != Channels.Reliable && channel != Channels.Unreliable) return (null, 0);
                byte[] managedArray = new byte[data.m_cbSize - 1];
                Marshal.Copy(data.m_pData, managedArray, 0, managedArray.Length);
                return (managedArray, channel);
            }
            finally
            {
                SteamNetworkingMessage_t.Release(ptrs);
            }
        }

        // A Mirror message handler can close the socket in the middle of a batch.
        // Release remaining native messages without passing them to a new session.
        protected void ReceiveBatch(HSteamNetConnection connection, Func<ArraySegment<byte>, int, bool> deliver)
        {
            int count = Sockets.ReceiveMessagesOnConnection(connection, batch, MAX_MESSAGES);
            int next = 0;
            try
            {
                while (next < count)
                {
                    var (data, channel) = ProcessMessage(batch[next++]);
                    if (data != null && !deliver(new ArraySegment<byte>(data), channel)) break;
                }
            }
            finally
            {
                while (next < count) SteamNetworkingMessage_t.Release(batch[next++]);
            }
        }
    }
}
#endif // !DISABLESTEAMWORKS
