using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;

namespace Shiosai.Tests
{
    public sealed class CloudProgressTests
    {
        const string Pass="shiosai-passport-v1.bin", Book="tokyo-journal-v1.txt";
        sealed class MemoryStore : IProgressStore
        {
            public ulong User {get;set;}=73;
            public uint App {get;set;}=742;
            public bool Available {get;set;}=true;
            public readonly Dictionary<string,byte[]> Files=new();
            public int Reads,Attempts;
            public string Short,ThrowRead,FailWrite,ThrowWrite;
            public System.Action<string> AfterRead;
            public bool Exists(string name)=>Files.ContainsKey(name);
            public int Size(string name)=>Files.TryGetValue(name,out var data)?data.Length:0;
            public int Read(string name,byte[] data)
            {
                Reads++;
                if(name==ThrowRead)throw new IOException("Sensitive detail");
                int n=data.Length-(Short==name?1:0);
                Array.Copy(Files[name],data,n);
                AfterRead?.Invoke(name);
                return n;
            }
            public bool Write(string name,byte[] data)
            {
                Attempts++;
                if(name==ThrowWrite)throw new IOException("Sensitive detail");
                if(name==FailWrite)return false;
                Files[name]=(byte[])data.Clone();
                return true;
            }
            public string Journal
            {
                get=>Encoding.ASCII.GetString(Files[Book]);
                set=>Files[Book]=Encoding.ASCII.GetBytes(value);
            }
        }

        readonly List<string> warnings=new(),saves=new();
        MemoryStore store;
        CloudProgress sync;
        Passenger rider;
        TravelJournal journal;
        TokyoNetwork network;

        [SetUp]
        public void SetUp()
        {
            warnings.Clear();saves.Clear();
            store=new MemoryStore();
            rider=new Passenger();
            network=new TokyoNetwork(false);
            journal=new TravelJournal(network);
            sync=new CloudProgress(store,store.User,store.App,saves.Add,warnings.Add);
        }

        void Tick(double now=0,bool shutdown=false)=>sync.Tick(rider,journal,now,shutdown);

        static byte[] Passport(int stamps,int journeys)
        {
            byte[] bytes=new byte[8];
            BitConverter.GetBytes(stamps).CopyTo(bytes,0);
            BitConverter.GetBytes(journeys).CopyTo(bytes,4);
            return bytes;
        }

        // Exercise the actual game reader and writer against temporary
        // preferences. The inactive component never initializes Steam.
        sealed class LocalPassport : IDisposable
        {
            const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
            const string Prefix="Steam.73.";
            readonly UnityEngine.GameObject root=new("Passport recovery");
            readonly Journey game;
            readonly RidePreferences prefs=new(true);
            public string Fail;
            public LocalPassport(int? bits,int? trips)
            {
                root.SetActive(false);
                game=root.AddComponent<Journey>();
                typeof(Journey).GetField("prefs",Private).SetValue(game,prefs);
                typeof(Journey).GetField("profilePrefix",Private).SetValue(game,Prefix);
                if(bits.HasValue)prefs.SetInt(Prefix+"Stamps",bits.Value);
                if(trips.HasValue)prefs.SetInt(Prefix+"Journeys",trips.Value);
            }
            public int Read(string name)=>prefs.GetInt(Prefix+name,-99);
            public Passenger Load(CloudProgress progress=null)
            {
                typeof(Journey).GetField("progress",Private).SetValue(game,progress);
                var passenger=(Passenger)typeof(Journey).GetMethod("NewRider",Private).Invoke(game,null);
                typeof(Journey).GetProperty("Rider").SetValue(game,passenger);
                return passenger;
            }
            public void Save()=>typeof(Journey).GetMethod("Save",Private).Invoke(game,null);
            public void Stage(string file)
            {
                if(file!=Pass)throw new InvalidOperationException();
                void Write(string key,int value)
                {
                    if(key==Prefix+Fail)throw new UnityEngine.PlayerPrefsException("Write failed");
                    prefs.SetInt(key,value);
                }
                typeof(Journey).GetMethod("StagePassport",Private).Invoke(game,
                    new object[]{(System.Action<string,int>)Write});
            }
            public void Dispose()=>UnityEngine.Object.DestroyImmediate(root);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void MissingLocalFieldRestoresFromCloudWithoutCreatingAnInvalidBackup(bool missingBits)
        {
            using var local=new LocalPassport(missingBits?null:1,missingBits?17:null);
            rider=local.Load();
            store.Files[Pass]=Passport(4,12);
            sync=new CloudProgress(store,store.User,store.App,local.Stage,warnings.Add);
            Tick();
            Assert.AreEqual(ProgressSyncState.Current,sync.Passport);
            Assert.AreEqual(missingBits?4:5,local.Read("Stamps"));
            Assert.AreEqual(missingBits?17:12,local.Read("Journeys"));
            Assert.AreEqual(-99,local.Read("Stamps.invalid"));
            Assert.AreEqual(-99,local.Read("Journeys.invalid"));
            CollectionAssert.AreEqual(Passport(local.Read("Stamps"),local.Read("Journeys")),store.Files[Pass]);
        }

        [Test]
        public void FailedCloudReadLeavesDamagedOriginalUntilAConfirmedRecovery()
        {
            using var local=new LocalPassport(-1,15);
            rider=local.Load();
            store.Files[Pass]=Passport(2,8);
            store.ThrowRead=Pass;
            sync=new CloudProgress(store,store.User,store.App,local.Stage,warnings.Add);
            Tick();
            store.ThrowRead=null;
            store.Files.Remove(Pass);
            Tick(5);
            Assert.AreEqual(ProgressSyncState.Unverified,sync.Passport);
            Assert.AreEqual(-1,local.Read("Stamps"));
            Assert.AreEqual(-99,local.Read("Stamps.invalid"));
            Assert.AreEqual(0,store.Attempts);
            store.Files[Pass]=Passport(2,8);
            Tick(15);
            Assert.AreEqual(ProgressSyncState.Current,sync.Passport);
            Assert.AreEqual(-1,local.Read("Stamps.invalid"));
            Assert.AreEqual(2,local.Read("Stamps"));
            CollectionAssert.AreEqual(Passport(2,15),store.Files[Pass]);
        }

        [TestCase(-1,int.MaxValue,2,12,0)]
        [TestCase(11,34,2,34,1)]
        [TestCase(1,-10,3,12,1)]
        [TestCase(2,100000001,2,12,0)]
        public void CorruptLocalFieldsCannotMaxOutAHealthyCloudPassport(
            int bits,int trips,int expectedBits,int expectedTrips,int writes)
        {
            using var local=new LocalPassport(bits,trips);
            rider=local.Load();
            Assert.AreEqual(bits,local.Read("Stamps"));
            Assert.AreEqual(trips,local.Read("Journeys"));
            Assert.AreEqual(-99,local.Read("Stamps.invalid"));
            Assert.AreEqual(-99,local.Read("Journeys.invalid"));
            store.Files[Pass]=Passport(2,12);
            sync=new CloudProgress(store,store.User,store.App,local.Stage,warnings.Add);
            Tick();
            Assert.AreEqual(ProgressSyncState.Current,sync.Passport);
            Assert.AreEqual(writes,store.Attempts);
            CollectionAssert.AreEqual(Passport(expectedBits,expectedTrips),store.Files[Pass]);
            Assert.AreEqual(bits is >=0 and <=7?-99:bits,local.Read("Stamps.invalid"));
            Assert.AreEqual(trips is >=0 and <=100000000?-99:trips,local.Read("Journeys.invalid"));
            var restored=local.Load();
            Assert.AreEqual(expectedBits,restored.Stamps);
            Assert.AreEqual(expectedTrips,restored.Journeys);
        }

        [TestCase("Stamps.invalid")]
        [TestCase("Journeys.invalid")]
        public void FailedBackupKeepsBothOriginalsAndRetriesBeforeReplacingThem(string field)
        {
            using var local=new LocalPassport(-1,int.MaxValue){Fail=field};
            rider=local.Load();
            store.Files[Pass]=Passport(1,19);
            sync=new CloudProgress(store,store.User,store.App,local.Stage,warnings.Add);
            Tick();
            Assert.AreEqual(ProgressSyncState.LocalFailure,sync.Passport);
            Assert.AreEqual(-1,local.Read("Stamps"));
            Assert.AreEqual(int.MaxValue,local.Read("Journeys"));
            Assert.AreEqual(0,store.Attempts);
            local.Fail=null;
            rider.Stamps|=4;
            // Home and Begin can both replace the passenger before a retry.
            // Losing Steam after the read must not lose the restored values.
            rider=local.Load(sync);
            rider=local.Load(sync);
            store.Available=false;
            Tick(5);
            Assert.AreEqual(ProgressSyncState.Unavailable,sync.Passport);
            Assert.AreEqual(0,store.Attempts);
            Assert.AreEqual(-1,local.Read("Stamps.invalid"));
            Assert.AreEqual(int.MaxValue,local.Read("Journeys.invalid"));
            Assert.AreEqual(5,local.Read("Stamps"));
            Assert.AreEqual(19,local.Read("Journeys"));
            store.Available=true;
            Tick(15);
            Assert.AreEqual(ProgressSyncState.Current,sync.Passport);
            CollectionAssert.AreEqual(Passport(5,19),store.Files[Pass]);
        }

        [Test]
        public void OfflineSaveKeepsUnreadableOriginalsThroughLaterSaves()
        {
            using var local=new LocalPassport(15,int.MinValue);
            rider=local.Load();
            Assert.AreEqual(0,rider.Stamps);
            Assert.AreEqual(0,rider.Journeys);
            rider.Stamps=2;
            local.Save();
            rider.Journeys=1;
            local.Save();
            Assert.AreEqual(15,local.Read("Stamps.invalid"));
            Assert.AreEqual(int.MinValue,local.Read("Journeys.invalid"));
            var restored=local.Load();
            Assert.AreEqual(2,restored.Stamps);
            Assert.AreEqual(1,restored.Journeys);
        }

        [TestCase(99999999)]
        [TestCase(100000000)]
        public void CompletingAnotherTripAtTheLimitKeepsStampSyncAvailable(int trips)
        {
            rider.Journeys=trips;
            rider.Riding=true;
            rider.Origin=0;
            rider.Feet=UnityEngine.Vector3.zero;
            Assert.AreEqual(Action.Leave,rider.Use(new Line.State(1,5)));
            Assert.AreEqual(100000000,rider.Journeys);
            rider.Stamps=1;
            store.Files[Pass]=Passport(4,11);
            Tick();
            Assert.AreEqual(ProgressSyncState.Current,sync.Passport);
            CollectionAssert.AreEqual(Passport(5,100000000),store.Files[Pass]);
        }

        [Test]
        public void OnlyApprovedDemoMarksEnterTheCurrentCloudProfile()
        {
            store.Journal="C,JB,@Tsuidobashi-kanda";
            store.Files[Pass]=Passport(2,4);
            Tick();
            var plan=DemoStampPlan.Preview(journal,rider.Stamps,i=>i==0?"M,C,@P,@Ttokyo-hibiya":null,5);
            Tick(5);
            Assert.AreEqual(0,store.Attempts);
            Assert.IsTrue(plan.Apply(journal,rider,(_,_)=>{}));
            sync.RequestPassport();
            sync.RequestJournal();
            store.User++;
            Tick(6);
            Assert.AreEqual(0,store.Attempts);
            store.User--;
            store.Journal+=",S";
            Tick(30);
            Assert.AreEqual("C,JB,M,S,@P,@Ttokyo-hibiya,@Tsuidobashi-kanda",store.Journal);
            CollectionAssert.AreEqual(Passport(7,4),store.Files[Pass]);
        }

        [TestCase("M",0)]
        [TestCase("@P",0)]
        [TestCase("@O",0)]
        [TestCase("@Ttokyo-hibiya",0)]
        [TestCase(null,4)]
        public void DelayedCloudMergeInvalidatesOpenDemoReview(string remote,int marks)
        {
            store.Available=false;
            Tick();
            DemoStampPlan Offer()=>DemoStampPlan.Preview(journal,rider.Stamps,
                i=>i==0?"M,@P,@O,@Ttokyo-hibiya":null,5);
            var snapshot=Offer();
            var choice=snapshot.Selected(journal,1);
            Assert.IsTrue(snapshot.CurrentFor(journal,rider.Stamps));
            if(remote!=null)store.Journal=remote;
            store.Files[Pass]=Passport(marks,0);
            store.Available=true;
            Tick(5);
            Assert.IsFalse(snapshot.CurrentFor(journal,rider.Stamps));
            Assert.IsFalse(choice.Apply(journal,rider,(_,_)=>Assert.Fail("Stale selection saved")));
            Assert.AreEqual(snapshot.Count-1,Offer().Count);
            Assert.AreEqual(0,store.Attempts);
        }

        [Test]
        public void DowngradeKeepsTheNewerLocalJournalAndRecoversKnownGains()
        {
            // Simulate a reader unaware of a line in the original record.
            const string newer="M,S,@O";
            string[] local={newer,null,null};
            var limited=new TravelJournal(new TokyoNetwork(true));
            int slot=limited.LoadLocal(i=>local[i]);
            Assert.That(slot,Is.EqualTo(1));
            Assert.That(limited.Export(),Is.EqualTo("M,@O"));
            limited.Merge("T");
            local[slot]=limited.Export();
            Assert.That(local[0],Is.EqualTo(newer));
            var restart=new TravelJournal(new TokyoNetwork(true));
            Assert.That(restart.LoadLocal(i=>local[i]),Is.EqualTo(1));
            Assert.That(restart.Export(),Is.EqualTo("M,T,@O"));
            Assert.That(journal.LoadLocal(i=>local[i]),Is.Zero);
            Assert.That(journal.Export(),Is.EqualTo("M,S,T,@O"));
        }

        [Test]
        public void ALocalMergeFromCloudAlsoPreservesOpaquePreferenceSlots()
        {
            string[] local={"M,@Tfuture-ticket",new string('T',513),null};
            int slot=journal.LoadLocal(i=>local[i]);
            Assert.That(slot,Is.EqualTo(2));
            store.Journal="C";
            sync=new CloudProgress(store,store.User,store.App,
                name=>{if(name==Book)local[slot]=journal.Export();},warnings.Add);
            Tick();
            Assert.That(local[0],Is.EqualTo("M,@Tfuture-ticket"));
            Assert.That(local[1].Length,Is.EqualTo(513));
            Assert.That(local[2],Is.EqualTo("C,M"));
            Assert.That(store.Journal,Is.EqualTo("C,M"));
        }

        [Test]
        public void StartupMergesBothWaysAndRetainsTheLiveJournal()
        {
            rider.Stamps=1;rider.Journeys=5;
            store.Files[Pass]=Passport(4,12);
            journal.Merge("M,@Tnihombashi-tokyo");
            var ticket=journal.Tickets[0];
            store.Journal="@O,T,@Ttokyo-hibiya,T";
            Tick();
            Assert.That(rider.Stamps,Is.EqualTo(5));
            Assert.That(rider.Journeys,Is.EqualTo(12));
            Assert.That(store.Files[Pass],Is.EqualTo(Passport(5,12)));
            Assert.That(journal.Tickets[0],Is.SameAs(ticket));
            Assert.That(journal.Export(),Is.EqualTo("M,T,@O,@Tnihombashi-tokyo,@Ttokyo-hibiya"));
            Assert.That(store.Journal,Is.EqualTo(journal.Export()));
            Assert.That(saves,Is.EquivalentTo(new[]{Pass,Book}));
            Assert.That(store.Attempts,Is.EqualTo(2));
            Assert.That(sync.Passport,Is.EqualTo(ProgressSyncState.Current));
            Assert.That(sync.Journal,Is.EqualTo(ProgressSyncState.Current));
            int reads=store.Reads;
            Tick(120);
            Assert.That(store.Reads,Is.EqualTo(reads));
            Tick(121,true);
            Assert.That(store.Attempts,Is.EqualTo(2));
        }

        [Test]
        public void EveryKnownStampFitsAndAnOldPassportMergesWithoutAddingCountsTwice()
        {
            foreach(var line in network.Lines)journal.Merge(line.Code);
            foreach(var ticket in journal.Tickets)journal.Merge("@T"+ticket.Id);
            journal.CompleteWalk();
            rider.Journeys=20;
            store.Files[Pass]=Passport(2,18);
            Tick();
            Assert.That(store.Files[Pass],Is.EqualTo(Passport(2,20)));
            Assert.That(store.Journal.Length,Is.LessThanOrEqualTo(512));
            journal=new TravelJournal(network);
            sync=new CloudProgress(store,store.User,store.App,saves.Add,warnings.Add);
            Tick();
            Assert.That(journal.Walked,Is.True);
            Assert.That(journal.Count,Is.EqualTo(network.Lines.Count));
            Assert.That(journal.TicketCount,Is.EqualTo(journal.Tickets.Length));
            Assert.That(store.Attempts,Is.EqualTo(2));
        }

        [Test]
        public void FreshReadBeforeSaveProtectsNewerRemoteEntries()
        {
            Tick();
            Assert.That(store.Attempts,Is.Zero);
            rider.Stamps=1;rider.Journeys=6;
            journal.Merge("C");
            store.Files[Pass]=Passport(2,13);
            store.Journal="T";
            sync.RequestPassport();sync.RequestJournal();
            Tick(1);
            Assert.That(store.Files[Pass],Is.EqualTo(Passport(3,13)));
            Assert.That(store.Journal,Is.EqualTo("C,T"));
            Assert.That(saves.Count,Is.EqualTo(2));
        }

        [TestCase(Pass)]
        [TestCase(Book)]
        public void ShortReadDoesNotAuthorizeAWriteOrAnAccidentalRecreation(string file)
        {
            rider.Stamps=2;
            journal.Merge("C");
            store.Files[Pass]=Passport(1,5);
            store.Journal="M,T";
            store.Short=file;
            var original=store.Files[file];
            Tick();
            Assert.That(store.Files[file],Is.SameAs(original));
            Assert.That(store.Attempts,Is.EqualTo(1),"Healthy sibling still reconciles");
            Assert.That(warnings.Count,Is.EqualTo(1));
            store.Short=null;
            store.Files.Remove(file);
            Tick(5);
            Assert.That(store.Files.ContainsKey(file),Is.False);
            store.Files[file]=original;
            Tick(15);
            Assert.That(store.Files[Pass],Is.EqualTo(Passport(3,5)));
            Assert.That(store.Journal,Is.EqualTo("C,M,T"));
        }

        [TestCase(-1,1)]
        [TestCase(8,1)]
        [TestCase(1,-1)]
        [TestCase(1,100000001)]
        public void InvalidPassportIsPreserved(int marks,int trips)
        {
            var invalid=Passport(marks,trips);
            store.Files[Pass]=invalid;
            rider.Journeys=12;
            Tick();
            Assert.That(store.Files[Pass],Is.SameAs(invalid));
            Assert.That(sync.Passport,Is.EqualTo(ProgressSyncState.Unverified));
            Assert.That(rider.Journeys,Is.EqualTo(12));
            Assert.That(rider.Stamps,Is.Zero);
        }

        [TestCase("")]
        [TestCase("M,,T")]
        [TestCase("M,@Tfuture-stamp")]
        [TestCase("T,new-line")]
        [TestCase("T,?")]
        public void UnknownJournalIsNeverPartiallyAppliedOrRewritten(string value)
        {
            journal.Merge("C");
            store.Journal=value;
            var original=store.Files[Book];
            Tick();
            Tick(1,true);
            Assert.That(sync.Journal,Is.EqualTo(ProgressSyncState.Unverified));
            Assert.That(store.Files[Book],Is.SameAs(original));
            Assert.That(journal.Export(),Is.EqualTo("C"));
            Assert.That(warnings.Count,Is.EqualTo(1));
        }

        [Test]
        public void WrongSizesAreRejectedBeforeReadingAndNonAsciiIsOpaque()
        {
            store.Files[Pass]=new byte[9];
            store.Files[Book]=new byte[513];
            rider.Journeys=1;journal.Merge("M");
            Tick();
            Assert.That(store.Reads,Is.Zero);
            store.Files[Pass]=new byte[7];
            store.Files[Book]=new byte[]{84,44,255};
            Tick(5);
            Assert.That(store.Attempts,Is.Zero);
            Assert.That(journal.Export(),Is.EqualTo("M"));
        }

        [Test]
        public void DisabledCloudRetainsChangesAndRetriesWithoutAnotherSave()
        {
            store.Available=false;
            Tick();
            rider.Stamps=2;journal.Merge("M");
            sync.RequestPassport();sync.RequestJournal();
            store.Available=true;
            Tick(4);
            Assert.That(store.Attempts,Is.Zero);
            Tick(5);
            Assert.That(store.Files[Pass],Is.EqualTo(Passport(2,0)));
            Assert.That(store.Journal,Is.EqualTo("M"));
        }

        [TestCase(0,742)]
        [TestCase(73,0)]
        [TestCase(73,480)]
        [TestCase(74,742)]
        [TestCase(73,743)]
        public void NeverUseAnotherAccountAppOrDevelopmentApp(int user,int app)
        {
            store.User=(ulong)user;store.App=(uint)app;
            if(user==0 || app==0 || app==480)
                sync=new CloudProgress(store,store.User,store.App,saves.Add,warnings.Add);
            store.Files[Pass]=Passport(1,8);
            store.Journal="M";journal.Merge("T");
            Tick();
            Tick(100,true);
            Assert.That(store.Reads,Is.Zero);
            Assert.That(store.Attempts,Is.Zero);
            Assert.That(sync.Passport,Is.EqualTo(ProgressSyncState.Unavailable));
        }

        [Test]
        public void SwitchingIdentityDuringReadDoesNotMixProfiles()
        {
            store.Files[Pass]=Passport(1,11);
            store.AfterRead=_=>store.User=99;
            rider.Stamps=2;
            Tick();
            Assert.That(rider.Stamps,Is.EqualTo(2));
            Assert.That(store.Attempts,Is.Zero);
            Assert.That(saves,Is.Empty);
        }

        [Test]
        public void AConcurrentSameLengthEditIsMergedOnRetry()
        {
            store.Journal="T";journal.Merge("M");
            store.AfterRead=name=>{if(name==Book)store.Journal="C";};
            Tick();
            Assert.That(store.Attempts,Is.Zero);
            Assert.That(store.Journal,Is.EqualTo("C"));
            Assert.That(journal.Export(),Is.EqualTo("M,T"));
            store.AfterRead=null;
            Tick(5);
            Assert.That(store.Journal,Is.EqualTo("C,M,T"));
        }

        [Test]
        public void WriteFailureBacksOffAndRereadsBeforeShutdownRetry()
        {
            store.FailWrite=Pass;store.ThrowWrite=Book;
            rider.Stamps=1;journal.Merge("M");
            Tick();
            Assert.That(sync.Passport,Is.EqualTo(ProgressSyncState.WriteFailure));
            Assert.That(sync.Journal,Is.EqualTo(ProgressSyncState.WriteFailure));
            Assert.That(warnings.Count,Is.EqualTo(2));
            Assert.That(string.Join(",",warnings),Does.Not.Contain("Sensitive"));
            sync.RequestPassport();sync.RequestJournal();
            Tick(1);
            Assert.That(store.Attempts,Is.EqualTo(2));
            store.FailWrite=store.ThrowWrite=null;
            store.Files[Pass]=Passport(4,12);
            store.Journal="T";
            Tick(2,true);
            Assert.That(store.Files[Pass],Is.EqualTo(Passport(5,12)));
            Assert.That(store.Journal,Is.EqualTo("M,T"));
            Assert.That(sync.Journal,Is.EqualTo(ProgressSyncState.Current));
        }

        [Test]
        public void ReadExceptionAndLocalPersistenceFailureDoNotAuthorizeReplacement()
        {
            store.ThrowRead=Book;
            store.Journal="M";
            journal.Merge("T");
            bool localFailure=true;
            sync=new CloudProgress(store,store.User,store.App,
                name=>{if(localFailure)throw new IOException();saves.Add(name);},warnings.Add);
            Tick();
            Assert.That(sync.Journal,Is.EqualTo(ProgressSyncState.Unverified));
            store.ThrowRead=null;
            Tick(5);
            Assert.That(sync.Journal,Is.EqualTo(ProgressSyncState.LocalFailure));
            Assert.That(store.Attempts,Is.Zero);
            localFailure=false;
            Tick(15);
            Assert.That(store.Journal,Is.EqualTo("M,T"));
            Assert.That(saves,Is.EquivalentTo(new[]{Book}));
        }
    }
}
