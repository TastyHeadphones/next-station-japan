using System;
using System.Text;

namespace Shiosai
{
    // Exposes only the two small file operations needed here. A fake can fail
    // any step without a Steam client, a user account or local PlayerPrefs.
    public interface IProgressStore
    {
        ulong User {get;}
        uint App {get;}
        bool Available {get;}
        bool Exists(string name);
        int Size(string name);
        int Read(string name,byte[] data);
        bool Write(string name,byte[] data);
    }

    public enum ProgressSyncState { Pending, Current, Unavailable, Unverified, LocalFailure, WriteFailure }

    // The Steam cache has no compare-and-swap. Read and validate again just
    // before replacing a file. If it changed, merge the newer version on retry.
    public sealed class CloudProgress
    {
        public const string PassportFile="shiosai-passport-v1.bin", JournalFile="tokyo-journal-v1.txt";
        sealed class Slot
        {
            public readonly string Name;
            public bool Seen,LocalDirty;
            public double Due,Delay=5;
            public ProgressSyncState State=ProgressSyncState.Pending;
            public Slot(string name)=>Name=name;
            public void Request()
            {
                // A save during an outage must not defeat the retry backoff.
                if(State!=ProgressSyncState.Current)return;
                State=ProgressSyncState.Pending;
                Due=0;
            }
        }

        readonly Slot passport=new(PassportFile),journal=new(JournalFile);
        readonly IProgressStore store;
        readonly ulong owner;
        readonly uint app;
        readonly System.Action<string> persist,warning;
        public ProgressSyncState Passport=>passport.State;
        public ProgressSyncState Journal=>journal.State;

        public CloudProgress(IProgressStore store,ulong owner,uint app,
            System.Action<string> persist,System.Action<string> warning)
        {
            this.store=store;
            this.owner=owner;
            this.app=app;
            this.persist=persist??throw new ArgumentNullException(nameof(persist));
            this.warning=warning;
        }

        public void RequestPassport()=>passport.Request();
        public void RequestJournal()=>journal.Request();

        public void Tick(Passenger rider,TravelJournal book,double now,bool shutdown=false)
        {
            if(rider==null || book==null || !double.IsFinite(now))return;
            if(shutdown || now>=passport.Due)Sync(passport,rider,book,now);
            if(shutdown || now>=journal.Due)Sync(journal,rider,book,now);
        }

        bool Ready=>owner!=0 && app!=0 && app!=480 && store.User==owner && store.App==app && store.Available;

        void Sync(Slot slot,Passenger rider,TravelJournal book,double now)
        {
            var failure=ProgressSyncState.Unverified;
            ProgressSyncState result;
            try
            {
                result=Reconcile(slot,rider,book,ref failure);
            }
            catch(Exception e) when(e is not OutOfMemoryException)
            {
                // Keep Steam/storage failures isolated from play and the other
                // file. Never include a user ID, native error or path in logs.
                result=failure;
            }
            if(slot.State!=result && result is ProgressSyncState.Unverified or
                ProgressSyncState.LocalFailure or ProgressSyncState.WriteFailure)
                warning?.Invoke("Progress sync deferred for "+slot.Name+" ("+result+"). Will retry.");
            slot.State=result;
            if(result==ProgressSyncState.Current)
            {
                slot.Due=double.PositiveInfinity;
                slot.Delay=5;
            }
            else
            {
                slot.Due=now+slot.Delay;
                slot.Delay=Math.Min(60,slot.Delay*2);
            }
        }

        ProgressSyncState Reconcile(Slot slot,Passenger rider,TravelJournal book,ref ProgressSyncState failure)
        {
            // A failed local save remains due even if Steam goes offline.
            if(slot.LocalDirty)Persist(slot,ref failure);
            if(!Ready)return ProgressSyncState.Unavailable;
            if(!Snapshot(slot,out byte[] before) || !Ready)return ProgressSyncState.Unverified;
            byte[] outgoing=null;
            if(slot==passport)
            {
                int marks=before==null?0:BitConverter.ToInt32(before,0);
                int trips=before==null?0:BitConverter.ToInt32(before,4);
                if(!Valid(marks,trips) || !Valid(rider.Stamps,rider.Journeys))return ProgressSyncState.Unverified;
                int merged=marks|rider.Stamps,maximum=Math.Max(trips,rider.Journeys);
                if(merged!=rider.Stamps || maximum!=rider.Journeys)
                {
                    rider.Stamps=merged;
                    rider.Journeys=maximum;
                    Persist(slot,ref failure);
                }
                if(merged!=marks || maximum!=trips)
                {
                    outgoing=new byte[8];
                    BitConverter.GetBytes(merged).CopyTo(outgoing,0);
                    BitConverter.GetBytes(maximum).CopyTo(outgoing,4);
                }
            }
            else
            {
                string original=book.Export();
                bool needWrite=original.Length>0;
                if(before!=null)
                {
                    // ASCII decoding substitutes '?' for non-ASCII bytes.
                    // The strict parser rejects that and all unknown tokens.
                    if(!book.MergeCloud(Encoding.ASCII.GetString(before),out needWrite))
                        return ProgressSyncState.Unverified;
                    if(book.Export()!=original)Persist(slot,ref failure);
                }
                if(needWrite)
                {
                    outgoing=Encoding.ASCII.GetBytes(book.Export());
                    if(outgoing.Length>512)return ProgressSyncState.Unverified;
                }
            }
            if(outgoing==null)return ProgressSyncState.Current;
            if(!Ready || !Snapshot(slot,out var check) || !Equal(before,check) || !Ready)
                return ProgressSyncState.Unverified;

            failure=ProgressSyncState.WriteFailure;
            if(!store.Write(slot.Name,outgoing))return ProgressSyncState.WriteFailure;
            slot.Seen=true;
            return ProgressSyncState.Current;
        }

        void Persist(Slot slot,ref ProgressSyncState failure)
        {
            slot.LocalDirty=true;
            failure=ProgressSyncState.LocalFailure;
            persist(slot.Name);
            slot.LocalDirty=false;
            failure=ProgressSyncState.Unverified;
        }

        static bool Valid(int marks,int trips)=>Passenger.ValidStamps(marks) && Passenger.ValidJourneys(trips);

        bool Snapshot(Slot slot,out byte[] data)
        {
            data=null;
            bool exists=store.Exists(slot.Name);
            if(exists)slot.Seen=true;
            int size=store.Size(slot.Name);
            // A zero length file is different from a confirmed absence. Once
            // seen, a disappearing file is ambiguous until it reappears.
            if(!exists && size==0)return !slot.Seen;
            slot.Seen=true;
            if(!exists || (slot==passport?size!=8:size<=0 || size>512))return false;
            data=new byte[size];
            return store.Read(slot.Name,data)==size && store.Size(slot.Name)==size && store.Exists(slot.Name);
        }

        static bool Equal(byte[] a,byte[] b)
        {
            if(a==null || b==null)return a==b;
            if(a.Length!=b.Length)return false;
            for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
            return true;
        }
    }
}
