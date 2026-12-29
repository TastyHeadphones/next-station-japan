#if !DISABLESTEAMWORKS
using Steamworks;
using System;
using UnityEngine;

namespace Mirror.FizzySteam
{
    public class NextClient : NextCommon, IClient
    {
        public bool Connected { get; private set; }
        public bool Error { get; private set; }

        readonly FizzySteamworks transport;
        readonly double deadline;
        Callback<SteamNetConnectionStatusChangedCallback_t> status;
        CSteamID owner;
        HSteamNetConnection socket;
        bool stopped;

        // Only the currently installed client may raise events. Steam sends status
        // changes for all sockets, including those from a previous hosting role.
        bool Live => !stopped && transport.IsCurrent(this);

        private NextClient(FizzySteamworks transport)
        {
            this.transport = transport;
            deadline = Time.realtimeSinceStartupAsDouble + Math.Max(1, transport.Timeout);
        }

        public static NextClient CreateClient(FizzySteamworks transport, string host)
        {
            var c = new NextClient(transport);
            try
            {
#if UNITY_SERVER
                SteamGameServerNetworkingUtils.InitRelayNetworkAccess();
#else
                SteamNetworkingUtils.InitRelayNetworkAccess();
#endif
                c.owner = new CSteamID(ulong.Parse(host));
                SteamNetworkingIdentity remote = new SteamNetworkingIdentity();
                remote.SetSteamID(c.owner);
                c.status = Callback<SteamNetConnectionStatusChangedCallback_t>.Create(c.OnConnectionStatusChanged);
                c.socket = SteamNetworkingSockets.ConnectP2P(ref remote, 0, 0, Array.Empty<SteamNetworkingConfigValue_t>());
                c.Error = c.socket == HSteamNetConnection.Invalid;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Steam connection failed ({ex.GetType().Name}).");
                c.Error = true;
            }
            // Mirror installs its NetworkConnection after ClientConnect returns.
            // Deliver immediate errors from the next update, once it is installed.
            return c;
        }

        private void OnConnectionStatusChanged(SteamNetConnectionStatusChangedCallback_t change)
        {
            if (!Live || socket == HSteamNetConnection.Invalid || change.m_hConn != socket ||
                change.m_info.m_hListenSocket != HSteamListenSocket.Invalid) return;

            switch (change.m_info.m_eState)
            {
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected:
                    if (Connected) return;
                    if (change.m_info.m_identityRemote.GetSteamID() != owner)
                    {
                        Disconnect();
                        return;
                    }
                    Connected = true;
                    transport.OnClientConnected?.Invoke();
                    break;
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer:
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally:
                    Disconnect();
                    break;
            }
        }

        public void Disconnect()
        {
            if (stopped) return;
            stopped = true;
            Connected = false;
            Dispose();
            var closing = socket;
            socket = HSteamNetConnection.Invalid;
            try
            {
                if (closing != HSteamNetConnection.Invalid)
                    SteamNetworkingSockets.CloseConnection(closing, 0, "Disconnected", false);
            }
            finally
            {
                transport.ClientStopped(this);
            }
        }

        protected void Dispose()
        {
            status?.Dispose();
            status = null;
        }

        public void ReceiveData()
        {
            if (!Live) return;
            if (!Connected)
            {
                // No delayed continuations can run after a cancel or role change.
                if (Error || Time.realtimeSinceStartupAsDouble >= deadline)
                {
                    Error = true;
                    Disconnect();
                }
                return;
            }
            // Steam queues messages until we have reported the connected event.
            ReceiveBatch(socket, Deliver);
        }

        private bool Deliver(ArraySegment<byte> data, int channel)
        {
            transport.OnClientDataReceived?.Invoke(data, channel);
            return Live;
        }

        public void Send(byte[] data, int channelId)
        {
            if (!Live || !Connected) return;
            EResult result;
            try
            {
                result = SendSocket(socket, data, channelId);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Steam send failed ({ex.GetType().Name}).");
                Disconnect();
                return;
            }
            if (result == EResult.k_EResultNoConnection || result == EResult.k_EResultInvalidParam)
                Disconnect();
        }

        public void FlushData()
        {
            if (Live && Connected) SteamNetworkingSockets.FlushMessagesOnConnection(socket);
        }
    }
}
#endif // !DISABLESTEAMWORKS
