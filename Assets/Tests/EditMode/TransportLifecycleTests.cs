using System;
using System.Reflection;
using Mirror.FizzySteam;
using NUnit.Framework;
using Steamworks;
using UnityEngine;

namespace Shiosai.Tests
{
    // No Steam client or native sockets are needed to deliver simulated stale
    // notifications. Keep the GameObject inactive to avoid relay initialization.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class TransportLifecycleTests
    {
        const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly FieldInfo Current=typeof(FizzySteamworks).GetField("client",Hidden);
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
            UnityEngine.Object.DestroyImmediate(root);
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
