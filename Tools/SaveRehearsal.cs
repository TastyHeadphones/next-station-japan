// Standalone Mono console test. Only check_install.py invokes it, against
// the verified package's managed classes and disposable synthetic data.
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Shiosai;

sealed class SaveRehearsal : IProgressStore
{
    public ulong User {get {return 42;}}
    public uint App {get {return 90000;}}
    public bool Available {get {return true;}}
    readonly Dictionary<string,byte[]> files=new Dictionary<string,byte[]>();
    int writes;
    public bool Exists(string name){return files.ContainsKey(name);}
    public int Size(string name){return Exists(name)?files[name].Length:0;}
    public int Read(string name,byte[] data){files[name].CopyTo(data,0);return data.Length;}
    public bool Write(string name,byte[] data){writes++;files[name]=data;return true;}

    static void Check(bool ok,string step)
    {
        if(!ok)throw new InvalidDataException(step);
    }

    // The normal network constructor calls Unity's native Resources.Load.
    // Feed the installed route table directly into the packaged parsers.
    static TokyoNetwork Network()
    {
        var n=(TokyoNetwork)FormatterServices.GetUninitializedObject(typeof(TokyoNetwork));
        var lines=new List<TokyoLine>();
        typeof(TokyoNetwork).GetField("Lines").SetValue(n,lines);
        TokyoLine line=null;
        foreach(string raw in File.ReadLines("Tokyo1980.txt"))
        {
            if(string.IsNullOrWhiteSpace(raw))continue;
            string[] fields=raw.Trim().Split('|');
            if(fields[0].StartsWith("@"))
            {
                line=new TokyoLine(fields);
                if(TokyoNetwork.Demo && !new[]{"M","T","C","I"}.Contains(line.Code))line=null;
                if(line!=null)lines.Add(line);
            }
            else if(line!=null)line.Stops.Add(new TokyoStop(fields));
        }
        return n;
    }

    static string Local(int slot)
    {
        return slot==0?"TokyoJournal1":"TokyoJournal1."+slot;
    }

    static void Main(string[] args)
    {
        string phase=args[0];
        var network=Network();
        var book=new TravelJournal(network);
        // This same source compiles against the pre-counter rollback player.
        // Include the new token only in the catalog of a player that knows it.
        var extras=typeof(TravelJournal).GetProperty("Kept")==null?new[]{"@O"}:new[]{"@O","@P"};
        var codes=network.Lines.Select(x=>x.Code).Concat(extras).Concat(book.Tickets.Select(x=>"@T"+x.Id)).ToArray();
        Check(codes.Distinct().Count()==codes.Length && string.Join(",",codes).Length<=512,"journal capacity or duplicate ID");
        const string pass="shiosai-passport-v1.bin",journal="tokyo-journal-v1.txt";
        Check(CloudProgress.PassportFile==pass && CloudProgress.JournalFile==journal,"save names");
        var store=new SaveRehearsal();
        var rider=new Passenger();
        // Even a patch with no new tickets must handle unknown future entries.
        var future=new TravelJournal(network);
        const string opaque="M,@Tqa-future-ticket";
        Check(future.LoadLocal(i=>i==0?opaque:null)==1 && future.Export()=="M","unsafe local rollback");
        store.files[journal]=Encoding.ASCII.GetBytes(opaque);
        future.Merge("C");
        var trial=new CloudProgress(store,store.User,store.App,_=>{},null);
        trial.Tick(rider,future,1);
        Check(trial.Journal==ProgressSyncState.Unverified && Encoding.ASCII.GetString(store.files[journal])==opaque,
            "opaque remote overwritten");

        Directory.SetCurrentDirectory(args[1]);
        int slot=book.LoadLocal(i=>File.Exists(Local(i))?File.ReadAllText(Local(i)):null);
        string prior=book.Export();
        bool recover=phase=="recover";
        if(phase=="clean")
        {
            book.Merge("M,@O,@T"+book.Tickets[0].Id);
            rider.Stamps=1;rider.Journeys=5;
            store.files[pass]=new byte[]{2,0,0,0,7,0,0,0};
            store.files[journal]=Encoding.ASCII.GetBytes("T");
        }
        else
        {
            if(recover)
            {
                Check(!TokyoNetwork.Demo && slot==0 && prior=="" &&
                    !File.Exists("Stamps") && !File.Exists("Journeys"),"expected fresh non-demo profile");
            }
            else
            {
                rider.Stamps=int.Parse(File.ReadAllText("Stamps"));
                rider.Journeys=int.Parse(File.ReadAllText("Journeys"));
            }
            store.files[pass]=File.ReadAllBytes(pass);
            store.files[journal]=File.ReadAllBytes(journal);
            if(phase=="update")
            {
                book.Merge(string.Join(",",codes.Where(x=>x!="C")));
                rider.Stamps|=4;rider.Journeys++;
            }
            else if(phase=="rollback"){book.Merge("C");rider.Journeys++;}
        }
        Action<string> persist=file=>{
            if(file==journal)File.WriteAllText(Local(slot),book.Export());
            else if(file==pass)
            {
                File.WriteAllText("Stamps",rider.Stamps.ToString());
                File.WriteAllText("Journeys",rider.Journeys.ToString());
            }
            else throw new InvalidDataException("unexpected save target");
        };
        // On a replacement PC the merge itself must populate preferences.
        // A pre-seeded local export would conceal missing persistence calls.
        if(!recover){persist(pass);persist(journal);}
        store.writes=0;
        var sync=new CloudProgress(store,store.User,store.App,persist,null);
        sync.Tick(rider,book,2);
        Check(sync.Passport==ProgressSyncState.Current,"passport reconciliation failed");
        if(recover)
        {
            Check(store.writes==0,"recovery wrote to remote storage");
            var reopened=new TravelJournal(network);
            Check(reopened.LoadLocal(i=>File.Exists(Local(i))?File.ReadAllText(Local(i)):null)==0 &&
                  reopened.Export()==book.Export(),"recovered journal did not survive reopen");
        }
        File.WriteAllBytes(pass,store.files[pass]);
        File.WriteAllBytes(journal,store.files[journal]);
        Console.WriteLine("SAVE|"+string.Join(",",codes)+"|"+slot+"|"+sync.Journal+"|"+prior+"|"+book.Export());
    }
}
