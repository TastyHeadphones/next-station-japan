using System;
using System.Reflection;
using Mirror.FizzySteam;
using NUnit.Framework;
using Steamworks;
using UnityEngine;
using Channels=Mirror.Channels;

namespace Shiosai.Tests
{
    // No Steam client or native sockets are needed to deliver simulated stale
    // notifications. Keep the GameObject inactive to avoid relay initialization.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class TransportLifecycleTests
    {
        const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly FieldInfo Current=typeof(FizzySteamworks).GetField("client",Hidden);
        static readonly FieldInfo Server=typeof(FizzySteamworks).GetField("server",Hidden);
        static readonly FieldInfo Socket=typeof(NextClient).GetField("socket",Hidden);
        GameObject root;
        FizzySteamworks transport;
        NextClient NewClient()=>(NextClient)Activator.CreateInstance(typeof(NextClient),Hidden,
            null,new object[]{transport},null);

        [SetUp]
        public void Create()
        {
            root=new GameObject("Transport lifecycle");
            root.SetActive(false);
            transport=root.AddComponent<FizzySteamworks>();
        }

        [TearDown]
        public void Dispose()
        {
            Current.SetValue(transport,null);
            Server.SetValue(transport,null);
            UnityEngine.Object.DestroyImmediate(root);
        }

        // Replace only the native send/close calls. Exercise the actual
        // transport's channel handling, socket ownership and Mirror events.
        sealed class Guest : NextClient
        {
            readonly EResult result;
            public int Closed;
            public Guest(FizzySteamworks transport,EResult result):base(transport)
            {
                this.result=result;
                Socket.SetValue(this,new HSteamNetConnection(7));
                typeof(NextClient).GetProperty(nameof(Connected)).SetValue(this,true);
            }
            protected override EResult SendSocket(HSteamNetConnection conn,byte[] data,int channelId)=>result;
            protected override void CloseSocket(HSteamNetConnection socket)=>Closed++;
        }

        sealed class Host : NextServer
        {
            public HSteamNetConnection Closed;
            public Host(FizzySteamworks transport):base(transport,2)
            {
                typeof(NextServer).GetField("listener",Hidden).SetValue(this,new HSteamListenSocket(5));
                var sockets=(BidirectionalDictionary<HSteamNetConnection,int>)typeof(NextServer)
                    .GetField("sockets",Hidden).GetValue(this);
                var users=(BidirectionalDictionary<CSteamID,int>)typeof(NextServer)
                    .GetField("users",Hidden).GetValue(this);
                sockets.Add(new HSteamNetConnection(7),1);
                sockets.Add(new HSteamNetConnection(8),2);
                users.Add(new CSteamID(81),1);
                users.Add(new CSteamID(82),2);
            }
            protected override EResult SendSocket(HSteamNetConnection conn,byte[] data,int channelId)=>
                conn==new HSteamNetConnection(7)?EResult.k_EResultLimitExceeded:EResult.k_EResultOK;
            protected override void CloseSocket(HSteamNetConnection socket)=>Closed=socket;
        }

        [TestCase(Channels.Reliable,EResult.k_EResultOK,false)]
        [TestCase(Channels.Reliable,EResult.k_EResultLimitExceeded,true)]
        [TestCase(Channels.Reliable,EResult.k_EResultIgnored,true)]
        [TestCase(Channels.Reliable,EResult.k_EResultFail,true)]
        [TestCase(Channels.Unreliable,EResult.k_EResultOK,false)]
        [TestCase(Channels.Unreliable,EResult.k_EResultLimitExceeded,false)]
        [TestCase(Channels.Unreliable,EResult.k_EResultIgnored,false)]
        [TestCase(Channels.Unreliable,EResult.k_EResultInvalidState,true)]
        [TestCase(Channels.Unreliable,EResult.k_EResultNoConnection,true)]
        [TestCase(Channels.Unreliable,EResult.k_EResultInvalidParam,true)]
        public void LostReliableBatchEndsOnlyTheAffectedGuestConnection(int channel,EResult result,bool stop)
        {
            var guest=new Guest(transport,result);
            var next=NewClient();
            Current.SetValue(transport,guest);
            int disconnected=0;
            transport.OnClientDisconnected=()=>{
                disconnected++;
                Current.SetValue(transport,next);
            };
            transport.ClientSend(new ArraySegment<byte>(new byte[]{1}),channel);
            guest.Send(new byte[]{2},channel);
            Assert.That(guest.Closed,Is.EqualTo(stop?1:0));
            Assert.That(disconnected,Is.EqualTo(stop?1:0));
            Assert.That(Current.GetValue(transport),Is.SameAs(stop?next:guest));
        }

        [Test]
        public void HostToleratesDroppedPoseButReleasesOnlyTheGuestWhoseReliableQueueFilled()
        {
            var host=new Host(transport);
            Server.SetValue(transport,host);
            var packet=new ArraySegment<byte>(new byte[]{1});
            var disconnected=new System.Collections.Generic.List<int>();
            transport.OnServerDisconnected=disconnected.Add;
            transport.ServerSend(1,packet,Channels.Unreliable);
            Assert.That(disconnected,Is.Empty);
            transport.ServerSend(1,packet,Channels.Reliable);
            transport.ServerSend(1,packet,Channels.Reliable);
            transport.ServerSend(2,packet,Channels.Reliable);
            CollectionAssert.AreEqual(new[]{1},disconnected);
            Assert.That(host.Closed,Is.EqualTo(new HSteamNetConnection(7)));
            Assert.That(transport.ServerGetClientAddress(1),Is.Empty);
            Assert.That(transport.ServerGetClientAddress(2),Is.EqualTo(new CSteamID(82).ToString()));
            Assert.That(transport.ServerActive());
        }

        [Test]
        public void CancellingAnUnconnectedClientCannotDisconnectItsReplacement()
        {
            var first=NewClient();
            var second=NewClient();
            int calls=0;
            Current.SetValue(transport,first);
            transport.OnClientDisconnected=()=>{
                calls++;
                if(calls==1)Current.SetValue(transport,second);
            };
            transport.ClientDisconnect();
            first.Disconnect();
            Assert.That(calls,Is.EqualTo(1));
            Assert.That(Current.GetValue(transport),Is.SameAs(second));
            transport.ClientDisconnect();
            transport.ClientDisconnect();
            Assert.That(calls,Is.EqualTo(2));
            Assert.That(transport.ClientActive(),Is.False);
        }

        [Test]
        public void UnrelatedSteamCallbacksCannotAffectAReplacementSocket()
        {
            var old=NewClient();
            var next=NewClient();
            int disconnected=0;
            transport.OnClientDisconnected=()=>disconnected++;
            Current.SetValue(transport,next);
            Socket.SetValue(next,new HSteamNetConnection(7));
            Socket.SetValue(old,new HSteamNetConnection(3));
            var cb=typeof(NextClient).GetMethod("OnConnectionStatusChanged",Hidden);
            var message=new SteamNetConnectionStatusChangedCallback_t {
                m_hConn=new HSteamNetConnection(3),
                m_info=new SteamNetConnectionInfo_t {
                    m_eState=ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer
                }
            };
            cb.Invoke(old,new object[]{message});
            cb.Invoke(next,new object[]{message});
            message.m_hConn=new HSteamNetConnection(7);
            message.m_info.m_hListenSocket=new HSteamListenSocket(2);
            cb.Invoke(next,new object[]{message});
            Assert.That(disconnected,Is.Zero);
            Assert.That(Current.GetValue(transport),Is.SameAs(next));
            Assert.That(Socket.GetValue(next),Is.EqualTo(new HSteamNetConnection(7)));
        }

        [Test]
        public void TimeoutDisconnectsOnlyTheInstalledClientOnce()
        {
            var abandoned=NewClient();
            var live=NewClient();
            Current.SetValue(transport,live);
            int disconnected=0;
            transport.OnClientDisconnected=()=>disconnected++;
            var until=typeof(NextClient).GetField("deadline",Hidden);
            until.SetValue(abandoned,-1d);
            until.SetValue(live,-1d);
            abandoned.ReceiveData();
            Assert.That(disconnected,Is.Zero);
            live.ReceiveData();
            live.ReceiveData();
            Assert.That(disconnected,Is.EqualTo(1));
            Assert.That(live.Error);
            Assert.That(transport.ClientActive(),Is.False);
        }
    }
}
