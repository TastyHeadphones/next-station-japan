using System;
using System.Runtime.InteropServices;
using NUnit.Framework;
using Steamworks;

namespace Shiosai.Tests
{
    public sealed class SteamRelayPolicyTests
    {
        // Exercise the same native argument layout through managed stand-ins.
        // No Steam client, socket, login or network connection is involved.
        sealed class Settings
        {
            public int? Effective=0;
            public bool Accept=true;
            public int Reads;
            public ulong Size=sizeof(int);
            public ESteamNetworkingConfigDataType Type=ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32;
            public ESteamNetworkingGetConfigValueResult Result=
                ESteamNetworkingGetConfigValueResult.k_ESteamNetworkingGetConfigValue_OK;

            static void Check(ESteamNetworkingConfigValue key,ESteamNetworkingConfigScope scope,
                IntPtr instance,IntPtr data)
            {
                Assert.That(key,Is.EqualTo(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_P2P_Transport_ICE_Enable));
                Assert.That(scope,Is.EqualTo(ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Global));
                Assert.That(instance,Is.EqualTo(IntPtr.Zero));
                Assert.That(data,Is.Not.EqualTo(IntPtr.Zero));
            }

            bool Write(ESteamNetworkingConfigValue key,ESteamNetworkingConfigScope scope,IntPtr instance,
                ESteamNetworkingConfigDataType type,IntPtr data)
            {
                Check(key,scope,instance,data);
                Assert.That(type,Is.EqualTo(ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32));
                Assert.That(Marshal.ReadInt32(data),Is.Zero);
                return Accept;
            }

            ESteamNetworkingGetConfigValueResult Read(ESteamNetworkingConfigValue key,
                ESteamNetworkingConfigScope scope,IntPtr instance,out ESteamNetworkingConfigDataType type,
                IntPtr data,ref ulong size)
            {
                Check(key,scope,instance,data);
                Assert.That(size,Is.EqualTo(sizeof(int)));
                Reads++;
                type=Type;
                size=Size;
                if(Effective.HasValue)Marshal.WriteInt32(data,Effective.Value);
                return Result;
            }

            public bool Configure()=>SteamRelayPolicy.Configure(Write,Read);
        }

        [Test]
        public void RouteEvidenceRequiresRelayFlagAndNeverDisclosesTheRelayNumber()
        {
            const int relayed=Constants.k_nSteamNetworkConnectionInfoFlags_Relayed;
            const int loopback=Constants.k_nSteamNetworkConnectionInfoFlags_LoopbackBuffers;
            Assert.That(SteamRelayPolicy.Route(0,12345),Is.EqualTo("unconfirmed"));
            Assert.That(SteamRelayPolicy.Route(relayed|loopback,12345),Is.EqualTo("loopback"));
            Assert.That(SteamRelayPolicy.Route(relayed,0),Is.EqualTo("relay without POP"));
            Assert.That(SteamRelayPolicy.Route(relayed,12345),Is.EqualTo("relay with POP"));
        }

        [Test]
        public void RequiresVerifiedZeroBeforeEveryConnection()
        {
            var settings=new Settings();
            Assert.That(settings.Configure());
            settings.Effective=Constants.k_nSteamNetworkingConfig_P2P_Transport_ICE_Enable_Public;
            Assert.That(settings.Configure(),Is.False);
            Assert.That(settings.Reads,Is.EqualTo(2));
        }

        [Test]
        public void RefusesUnsupportedOrUnverifiedIceSettings()
        {
            var settings=new Settings{Accept=false};
            Assert.That(settings.Configure(),Is.False);
            Assert.That(settings.Reads,Is.Zero);
            settings.Accept=true;
            foreach(var value in new int?[]{null,-1,1,2,4,int.MaxValue})
            {
                settings.Effective=value;
                Assert.That(settings.Configure(),Is.False);
            }
            Assert.That(new Settings{Size=0}.Configure(),Is.False);
            Assert.That(new Settings{Type=ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int64}.Configure(),Is.False);
            Assert.That(new Settings{Result=ESteamNetworkingGetConfigValueResult.k_ESteamNetworkingGetConfigValue_BadValue}
                .Configure(),Is.False);
        }
    }
}
