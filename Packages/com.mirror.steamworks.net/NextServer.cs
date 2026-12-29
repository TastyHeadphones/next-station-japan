#if !DISABLESTEAMWORKS
using Steamworks;
using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_SERVER
using Sockets = Steamworks.SteamGameServerNetworkingSockets;
#else
using Sockets = Steamworks.SteamNetworkingSockets;
#endif

namespace Mirror.FizzySteam
{
    public class NextServer : NextCommon, IServer
    {
        readonly FizzySteamworks transport;
        readonly int maxConnections;
        readonly Dictionary<HSteamNetConnection, CSteamID> pending = new Dictionary<HSteamNetConnection, CSteamID>();
        readonly BidirectionalDictionary<HSteamNetConnection, int> sockets = new BidirectionalDictionary<HSteamNetConnection, int>();
        readonly BidirectionalDictionary<CSteamID, int> users = new BidirectionalDictionary<CSteamID, int>();
        readonly List<HSteamNetConnection> snapshot = new List<HSteamNetConnection>();
        int nextConnectionID = 1;
        HSteamListenSocket listener;
        Callback<SteamNetConnectionStatusChangedCallback_t> status;

        bool Live => listener != HSteamListenSocket.Invalid && transport.IsCurrent(this);

        private NextServer(FizzySteamworks transport, int maxConnections)
        {
            this.transport = transport;
            this.maxConnections = maxConnections;
        }

        public static NextServer CreateServer(FizzySteamworks transport, int maxConnections)
        {
            var server = new NextServer(transport, maxConnections);
            try
            {
#if UNITY_SERVER
                server.status = Callback<SteamNetConnectionStatusChangedCallback_t>.CreateGameServer(server.OnConnectionStatusChanged);
#else
                server.status = Callback<SteamNetConnectionStatusChangedCallback_t>.Create(server.OnConnectionStatusChanged);
#endif
                server.listener = Sockets.CreateListenSocketP2P(0, 0, Array.Empty<SteamNetworkingConfigValue_t>());
                if (server.listener == HSteamListenSocket.Invalid)
                    throw new InvalidOperationException("Steam could not open a P2P listener.");
                return server;
            }
            catch
            {
                server.Shutdown();
                throw;
            }
        }

        private void OnConnectionStatusChanged(SteamNetConnectionStatusChangedCallback_t change)
        {
            var socket = change.m_hConn;
            if (!Live || socket == HSteamNetConnection.Invalid || change.m_info.m_hListenSocket != listener) return;

            switch (change.m_info.m_eState)
            {
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting:
                    if (pending.ContainsKey(socket) || sockets.Contains(socket)) return;
                    var user = change.m_info.m_identityRemote.GetSteamID();
                    // Never let a second socket overwrite an existing identity, even
                    // if both arrived before the first Connected notification.
                    if (!user.IsValid() || sockets.Count + pending.Count >= maxConnections ||
                        users.Contains(user) || pending.ContainsValue(user) ||
                        Sockets.AcceptConnection(socket) != EResult.k_EResultOK)
                    {
                        Sockets.CloseConnection(socket, 0, "Connection refused", false);
                        return;
                    }
                    pending.Add(socket, user);
                    break;
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected:
                    if (!pending.TryGetValue(socket, out var accepted)) return;
                    pending.Remove(socket);
                    if (accepted != change.m_info.m_identityRemote.GetSteamID() || users.Contains(accepted))
                    {
                        Sockets.CloseConnection(socket, 0, "Connection refused", false);
                        return;
                    }
                    int id = nextConnectionID++;
                    sockets.Add(socket, id);
                    users.Add(accepted, id);
                    transport.OnServerConnectedWithAddress?.Invoke(id, accepted.ToString());
                    break;
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer:
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally:
                    if (pending.Remove(socket))
                        Sockets.CloseConnection(socket, 0, "Connection ended", false);
                    else if (sockets.TryGetValue(socket, out int disconnected))
                        Disconnect(disconnected);
                    break;
            }
        }

        public void Disconnect(int connectionId)
        {
            if (!sockets.TryGetValue(connectionId, out var socket)) return;
            // Remove both mappings first. Mirror may synchronously call Disconnect
            // or shut the server down when notified.
            sockets.Remove(connectionId);
            users.Remove(connectionId);
            try
            {
                Sockets.CloseConnection(socket, 0, "Disconnected", false);
            }
            finally
            {
                if (Live) transport.OnServerDisconnected?.Invoke(connectionId);
            }
        }

        public void FlushData()
        {
            if (!Live) return;
            foreach (var socket in sockets.FirstTypes)
                Sockets.FlushMessagesOnConnection(socket);
        }

        public void ReceiveData()
        {
            if (!Live) return;
            snapshot.Clear();
            snapshot.AddRange(sockets.FirstTypes);
            foreach (var socket in snapshot)
            {
                if (!Live) break;
                if (!sockets.TryGetValue(socket, out int id)) continue;
                ReceiveBatch(socket, (data, channel) =>
                {
                    transport.OnServerDataReceived?.Invoke(id, data, channel);
                    return Live && sockets.TryGetValue(socket, out int current) && current == id;
                });
            }
        }

        public void Send(int connectionId, byte[] data, int channelId)
        {
            if (!Live || !sockets.TryGetValue(connectionId, out var socket)) return;
            EResult result;
            try
            {
                result = SendSocket(socket, data, channelId);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Steam send failed ({ex.GetType().Name}).");
                Disconnect(connectionId);
                return;
            }
            if (result == EResult.k_EResultNoConnection || result == EResult.k_EResultInvalidParam)
                Disconnect(connectionId);
        }

        public string ServerGetClientAddress(int connectionId)
        {
            return users.TryGetValue(connectionId, out var steamId) ? steamId.ToString() : string.Empty;
        }

        public void Shutdown()
        {
            var closing = listener;
            listener = HSteamListenSocket.Invalid;
            status?.Dispose();
            status = null;
            if (closing == HSteamListenSocket.Invalid) return;
            // Steam closes every remaining accepted and pending connection when
            // the listener closes. Disposal precedes any queued status change.
            Sockets.CloseListenSocket(closing);
            pending.Clear();
        }
    }
}
#endif // !DISABLESTEAMWORKS
