using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class RideLabelsTests
    {
        [Test]
        public void FullRoomAgreesDespiteRosterOrderAndRepeatedSlotTurnover()
        {
            var server=new RideLabels();
            var client=new RideLabels();
            var current=new Dictionary<ulong,string>();
            // All sixteen identities have the same low bits.
            for(ulong i=0;i<16;i++)
            {
                ulong user=1+(i<<24);
                string label=server.Join(user);
                Assert.That(label,Does.Match("^P[0-9]{2}$"));
                Assert.IsFalse(current.ContainsValue(label));
                current.Add(user,label);
            }
            for(int i=15;i>=0;i--)
            {
                ulong user=1+((ulong)i<<24);
                Assert.AreEqual(current[user],client.Join(user,current[user]));
            }
            ulong leaving=1+(15UL<<24);
            current.Remove(leaving);
            for(ulong user=500;user<720;user++)
            {
                server.Leave(leaving);
                client.Leave(leaving);
                string label=server.Join(user);
                Assert.IsFalse(current.ContainsValue(label));
                Assert.AreEqual(label,client.Join(user,label));
                leaving=user;
            }
            foreach(var pair in current)
            {
                Assert.AreEqual(pair.Value,server.Join(pair.Key));
                Assert.AreEqual(pair.Value,client.Join(pair.Key));
            }
        }

        [Test]
        public void ReturningIdentityKeepsItsNumberAcrossHandoffUntilTheRoomEnds()
        {
            var client=new RideLabels();
            Assert.AreEqual("P01",client.Join(1));
            Assert.AreEqual("P02",client.Join(24));
            client.Leave(24);
            Assert.AreEqual("P03",client.Join(25));
            Assert.AreEqual("P02",client.Join(24));
            client.Suspend();
            var successor=new RideLabels();
            successor.Reset(client);
            Assert.AreEqual("P02",successor.Join(24));
            Assert.AreEqual("P04",successor.Join(64));
            Assert.AreEqual("P01",successor.Join(1));
            Assert.AreEqual("P03",successor.Join(25));
            successor.Reset();
            Assert.AreEqual("P01",successor.Join(25));
        }

        [Test]
        public void DuplicateOffersNeverRenameAPassengerOrEchoUntrustedText()
        {
            foreach(string name in new[]{null,"","P00","P01x","p08","P\u0660\u0668","P-3",
                "Passenger 1883324021","<b>Host</b>","P08\n","\u202eP08"})
            {
                var labels=new RideLabels();
                Assert.IsNull(labels.Join(0,name));
                Assert.AreEqual("P01",labels.Join(ulong.MaxValue,name));
                Assert.AreEqual("P02",labels.Join(4,"P01"));
                Assert.AreEqual("P02",labels.Join(4,"P99"));
                Assert.AreEqual("P99",labels.Join(5,"P99"));
            }
        }

        [Test]
        public void RosterAndChatUseTheSameLabelsIncludingOurOwnWithoutChangingModerationIds()
        {
            // Deliver introductions to inactive components. No network,
            // player initialization, device access or saved preferences.
            var root=new GameObject("Local passenger labels");
            root.SetActive(false);
            try
            {
                const BindingFlags hidden=BindingFlags.NonPublic|BindingFlags.Instance;
                var game=root.AddComponent<Journey>();
                var session=root.AddComponent<RideSession>();
                FieldInfo Field(string key)=>typeof(Journey).GetField(key,hidden);
                Field("net").SetValue(game,session);
                Field("localTest").SetValue(game,true);
                Field("online").SetValue(game,true);
                const int self=-1777777777,other=1883324021;
                typeof(RideSession).GetProperty("LocalId").SetValue(session,self);
                typeof(RideSession).GetProperty("LocalUser",hidden).SetValue(session,24UL);
                game.Meet(new Introduction{id=self,user=66,name="P76"});
                game.Meet(new Introduction{id=self,user=24,name="P02"});
                game.Meet(new Introduction{id=other,user=85,name="P03"});
                var peers=(IDictionary)Field("peers").GetValue(game);
                Assert.AreEqual(1,peers.Count);
                var peer=peers[other];
                var info=(Introduction)peer.GetType().GetField("Info").GetValue(peer);
                Assert.AreEqual(other,info.id);
                Assert.AreEqual(85UL,info.user);
                Assert.AreEqual("P03",info.name);
                var chat=(Queue<string>)Field("lines").GetValue(game);
                game.ReadChat(new ChatLine{id=self,text="self"});
                game.ReadChat(new ChatLine{id=other,text="other"});
                CollectionAssert.AreEqual(new[]{"P02   self","P03   other"},chat);
                Assert.That(game.SetMuted(other,true));
                game.ReadChat(new ChatLine{id=other,text="hidden"});
                Assert.IsEmpty(chat);
                game.Forget(other);
                game.Meet(new Introduction{id=other,user=95,name="P04"});
                Assert.IsFalse(game.IsMuted(other));
                game.ReadChat(new ChatLine{id=other,text="new"});
                Assert.AreEqual("P04   new",chat.Dequeue());
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
