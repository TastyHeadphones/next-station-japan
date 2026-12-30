using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class RidePreferencesTests
    {
        [Test]
        public void HostFifteenGuestsAndRefusedPassengerNeverShareAProfile()
        {
            var riders=new RidePreferences[17];
            for(int i=0;i<riders.Length;i++)
            {
                var prefs=riders[i]=new RidePreferences(true);
                Assert.That(prefs.Temporary);
                Assert.That(prefs.GetString("TokyoJournal1"),Is.Empty);
                Assert.That(prefs.GetInt("Journeys"),Is.Zero);
                Assert.That(prefs.GetFloat("Look",1f),Is.EqualTo(1f));
                prefs.SetInt("Journeys",i+1);
                prefs.SetString("TokyoJournal1","ticket"+i);
                prefs.SetFloat("Look",i+.5f);
                prefs.SetString("Graphics.v1","video"+i);
                prefs.SetInt("TextChat",i%2);
                prefs.SetInt("Language",i%10);
                prefs.Save();
            }
            for(int i=riders.Length-1;i>=0;i--)
            {
                Assert.That(riders[i].GetInt("Journeys"),Is.EqualTo(i+1));
                Assert.That(riders[i].GetString("TokyoJournal1"),Is.EqualTo("ticket"+i));
                Assert.That(riders[i].GetFloat("Look",1f),Is.EqualTo(i+.5f));
                Assert.That(riders[i].GetString("Graphics.v1"),Is.EqualTo("video"+i));
                Assert.That(riders[i].GetInt("TextChat"),Is.EqualTo(i%2));
                Assert.That(riders[i].GetInt("Language"),Is.EqualTo(i%10));
            }
            var restart=new RidePreferences(true);
            Assert.IsEmpty(restart.GetString("Graphics.v1"));
            Assert.IsEmpty(restart.GetString("TokyoJournal1"));
            Assert.AreEqual(1,restart.GetInt("TextChat",1));
            Assert.AreEqual(-1,restart.GetInt("Language",-1));
        }

        [Test]
        public void NonKcpLaunchKeepsExistingPreferencesAndDoesNotMigrateTestProgress()
        {
            var normal=new RidePreferences(false);
            Assert.IsFalse(normal.Temporary);
            string key="Test.Preferences."+Guid.NewGuid().ToString("N")+".";
            try
            {
                PlayerPrefs.SetString(key+"TokyoJournal1","M,@Tfuture");
                PlayerPrefs.SetInt(key+"Stamps",3);
                PlayerPrefs.SetFloat(key+"Look",1.75f);
                var temporary=new RidePreferences(true);
                Assert.AreEqual("",temporary.GetString(key+"TokyoJournal1"));
                Assert.AreEqual(0,temporary.GetInt(key+"Stamps"));
                Assert.AreEqual(1f,temporary.GetFloat(key+"Look",1f));
                temporary.SetString(key+"TokyoJournal1","T");
                temporary.SetInt(key+"Stamps",7);
                temporary.SetFloat(key+"Look",.5f);
                temporary.Save();
                Assert.AreEqual("M,@Tfuture",normal.GetString(key+"TokyoJournal1"));
                Assert.AreEqual(3,normal.GetInt(key+"Stamps"));
                Assert.AreEqual(1.75f,normal.GetFloat(key+"Look",1f));
                normal.SetString(key+"TokyoJournal1","M,T");
                normal.SetInt(key+"Stamps",5);
                normal.SetFloat(key+"Look",2f);
                normal.Save();
                Assert.AreEqual("M,T",PlayerPrefs.GetString(key+"TokyoJournal1"));
                Assert.AreEqual(5,PlayerPrefs.GetInt(key+"Stamps"));
                Assert.AreEqual(2f,PlayerPrefs.GetFloat(key+"Look"));
            }
            finally
            {
                foreach(var suffix in new[]{"TokyoJournal1","Stamps","Look"})PlayerPrefs.DeleteKey(key+suffix);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void ActualJournalPassportAndWardrobeUseMemoryThroughoutLocalRide()
        {
            // Inactive Journey never starts a camera or network. A private test
            // prefix stands in for a guest whose journal already has two slots.
            var root=new GameObject("KCP preferences");
            root.SetActive(false);
            string prefix="Test.Kcp."+Guid.NewGuid().ToString("N")+".";
            try
            {
                var game=root.AddComponent<Journey>();
                const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
                FieldInfo Field(string key)=>typeof(Journey).GetField(key,hidden);
                object Call(string key)=>typeof(Journey).GetMethod(key,hidden).Invoke(game,null);
                var local=new RidePreferences(true);
                Field("localTest").SetValue(game,true);
                Field("prefs").SetValue(game,local);
                Field("profilePrefix").SetValue(game,prefix);
                typeof(Journey).GetProperty("Network1980").SetValue(game,new TokyoNetwork(false));
                PlayerPrefs.SetString(prefix+"TokyoJournal1","M,@Tfuture");
                PlayerPrefs.SetString(prefix+"TokyoJournal1.1","M,G");
                PlayerPrefs.SetInt(prefix+"Stamps",3);
                PlayerPrefs.SetInt(prefix+"Journeys",34);
                PlayerPrefs.SetInt(prefix+"Coat",4);
                Call("LoadJournal");
                var book=(TravelJournal)Field("journal").GetValue(game);
                Assert.AreEqual("",book.Export());
                Assert.AreEqual(prefix+"TokyoJournal1",Field("journalKey").GetValue(game));
                var rider=(Passenger)Call("NewRider");
                Assert.AreEqual(0,rider.Stamps);
                Assert.AreEqual(0,rider.Journeys);
                typeof(Journey).GetProperty("Rider").SetValue(game,rider);
                Call("LoadPassenger");
                Assert.AreEqual(0,game.Coat);
                rider.Stamps=1;
                rider.Journeys=2;
                book.Merge("C,T,@O");
                Call("Save");
                Call("StoreJournal");
                Call("LoadJournal");
                Assert.AreEqual("C,T,@O",((TravelJournal)Field("journal").GetValue(game)).Export());
                var again=(Passenger)Call("NewRider");
                Assert.AreEqual(1,again.Stamps);
                Assert.AreEqual(2,again.Journeys);
                Assert.IsFalse((bool)Call("CanCopyDemo"));
                Assert.AreEqual("M,@Tfuture",PlayerPrefs.GetString(prefix+"TokyoJournal1"));
                Assert.AreEqual("M,G",PlayerPrefs.GetString(prefix+"TokyoJournal1.1"));
                Assert.AreEqual(3,PlayerPrefs.GetInt(prefix+"Stamps"));
                Assert.AreEqual(34,PlayerPrefs.GetInt(prefix+"Journeys"));
                Assert.IsFalse(PlayerPrefs.HasKey(prefix+"TokyoJournal1.2"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                foreach(var suffix in new[]{"TokyoJournal1","TokyoJournal1.1","TokyoJournal1.2","Stamps","Journeys","Coat"})
                    PlayerPrefs.DeleteKey(prefix+suffix);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void TemporaryAlbumsAreIndependentAndCreateNoFolder()
        {
            var guest=PostcardRoll.Temporary();
            var host=PostcardRoll.Temporary();
            Assert.IsNull(guest.Folder);
            byte[] source={1,2,3};
            var now=DateTime.UtcNow;
            var first=guest.Save(source,now);
            source[0]=4;
            var last=guest.Save(source,now.AddSeconds(1));
            CollectionAssert.AreEqual(new[]{last,first},guest.Index());
            Assert.IsEmpty(host.Index());
            Assert.Throws<FileNotFoundException>(()=>host.Read(first));
            guest.Read(first)[1]=7;
            CollectionAssert.AreEqual(new byte[]{1,2,3},guest.Read(first));
            Assert.Throws<InvalidDataException>(()=>guest.Read("../"+first));
        }
    }
}
