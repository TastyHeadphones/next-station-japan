using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shiosai
{
    // A line is credited only when the passenger actually alights after a leg.
    // Stable line codes keep the save valid when route order changes.
    public sealed class TravelJournal
    {
        readonly HashSet<string> entries=new(),stamps=new();
        public readonly TransferTicket[] Tickets;
        public int TicketCount=>stamps.Count;
        public bool HasStamp(TransferTicket ticket)=>stamps.Contains(ticket.Id);
        public bool Stamp(TransferRun run)=>run!=null && run.Phase==TransferPhase.Complete &&
            Array.IndexOf(Tickets,run.Ticket)>=0 && stamps.Add(run.Ticket.Id);
        readonly TokyoNetwork network;
        public int Count=>entries.Count;
        // A journal only grows. This includes the two one-off souvenirs so
        // a review can detect a cloud merge without exporting each GUI frame.
        internal int MarkCount=>Count+TicketCount+(Walked?1:0)+(Kept?1:0);
        public bool Kept {get;private set;}
        public bool Keep(CounterJourney fare)
        {
            if(Kept || fare?.Phase!=CounterJourney.Step.Stamped)return false;
            return Kept=true;
        }
        public bool Walked {get;private set;}
        public bool CompleteWalk()
        {
            if(Walked)return false;
            return Walked=true;
        }
        public TravelJournal(TokyoNetwork network){this.network=network;Tickets=TransferTickets.All(network);}
        public bool Has(TokyoLine line)=>entries.Contains(line.Code);
        public bool Collect(TokyoTrip trip)=>trip!=null && !trip.Riding && trip.Journeys>0 &&
            network.Lines.Contains(trip.Line) && entries.Add(trip.Line.Code);
        public string Export()
        {
            var codes=new List<string>(entries);
            codes.Sort(StringComparer.Ordinal);
            if(Walked)codes.Add("@O");
            if(Kept)codes.Add("@P");
            foreach(var ticket in Tickets)if(HasStamp(ticket))codes.Add("@T"+ticket.Id);
            return string.Join(",",codes);
        }
        internal string PreviewMerge(string additional)
        {
            var preview=new TravelJournal(network);
            preview.Merge(Export());
            preview.Merge(additional);
            return preview.Export();
        }
        public void Merge(string saved)
        {
            if(string.IsNullOrEmpty(saved)||saved.Length>512)return;
            foreach(var code in saved.Split(','))
                if(code=="@O")Walked=true;
                else if(code=="@P")Kept=true;
                else if(code.StartsWith("@T",StringComparison.Ordinal))
                {
                    foreach(var ticket in Tickets)
                        if(code=="@T"+ticket.Id)stamps.Add(ticket.Id);
                }
                else if(network.Line(code)!=null)entries.Add(code);
        }

        bool Understood(string saved,out HashSet<string> remote)
        {
            remote=null;
            if(string.IsNullOrEmpty(saved) || saved.Length>512)return false;
            remote=new HashSet<string>(saved.Split(','),StringComparer.Ordinal);
            foreach(string code in remote)
            {
                if(code=="@O" || code=="@P" || network.Line(code)!=null)continue;
                if(!code.StartsWith("@T",StringComparison.Ordinal) ||
                    !Array.Exists(Tickets,t=>"@T"+t.Id==code))return false;
            }
            return true;
        }

        // Preserve a newer local journal across a downgrade. Read contiguous
        // slots through the first unused one. Write only to an understood or
        // unused slot. A compatible player can union them back into slot zero.
        public int LoadLocal(Func<int,string> read)
        {
            int writable=-1;
            for(int index=0;;index++)
            {
                string saved=read(index);
                if(string.IsNullOrEmpty(saved))return writable<0?index:writable;
                Merge(saved);
                if(writable<0 && Understood(saved,out _))writable=index;
            }
        }

        // Unlike the tolerant legacy importer, a cloud replacement needs to
        // understand every token. Never partially apply an opaque future save.
        internal bool MergeCloud(string saved,out bool missingLocal)
        {
            missingLocal=false;
            if(!Understood(saved,out var remote))return false;
            foreach(string code in Export().Split(','))
                if(code.Length>0 && !remote.Contains(code))missingLocal=true;
            Merge(saved);
            return true;
        }
    }

    public sealed partial class Journey
    {
        string journalKey;
#if NSJ_NETWORK_LAB
        string initialJournalKey;
#endif
        string LocalJournalKey(int index)=>Profile(index==0?"TokyoJournal1":
            "TokyoJournal1."+index.ToString(System.Globalization.CultureInfo.InvariantCulture));
        TravelJournal journal;
        int journalPage;

        void LoadJournal()
        {
            journal=new TravelJournal(Network1980);
            int slot=journal.LoadLocal(i=>prefs.GetString(LocalJournalKey(i)));
            journalKey=LocalJournalKey(slot);
#if NSJ_NETWORK_LAB
            initialJournalKey=journalKey;
#endif
            // Both the passenger and journal now exist in the correct profile.
            progress?.Tick(Rider,journal,Time.unscaledTimeAsDouble);
        }

        void StoreJournal()
        {
            // Native lab probes explicitly install their own disposable
            // journal key and read it through PlayerPrefs after the ride.
            bool temporary=prefs.Temporary;
#if NSJ_NETWORK_LAB
            temporary&=journalKey==initialJournalKey;
#endif
            if(temporary)
            {
                prefs.SetString(journalKey,journal.Export());
                return;
            }
            SaveMergedProgress(CloudProgress.JournalFile);
            progress?.RequestJournal();
            progress?.Tick(Rider,journal,Time.unscaledTimeAsDouble);
        }

        (int start,int direction) SuggestedRide(TokyoLine line)
        {
            string origin=line.Code switch
            {
                "M" or "T" or "C" or "I"=>"大手町",
                "JC" or "JB"=>"御茶ノ水",
                "S"=>"新宿","JY" or "JO" or "JK" or "JT"=>"東京",
                "G"=>"浅草","H"=>"上野","Z"=>"渋谷","Y"=>"池袋",
                "A"=>"浅草","JA"=>"赤羽","JE"=>"立川",_=>line.Stops[0].Name
            };
            int index=Math.Max(0,line.Index(origin));
            return (index,index==line.Count-1?-1:1);
        }

        void Journal()
        {
            Box(0,0,width,height,Charcoal,.79f);
            if(reviewingDemo){DemoReviewPanel();return;}
            float x=(width-992)/2,y=(height-718)/2;
            Box(x,y,992,718,Charcoal,.98f,8);
            bool offer=demoOffer!=null;
            Write(L("journal"),x+40,y+24,offer?403:612,54,37,Linen,true);
            if(offer)
            {
                if(TicketButton(L("demoImport"),x+461,y+25,333,50,false,menuPad.Active?"A":"I"))
                {ReviewDemoStamps();return;}
                Box(x+461,y+35,4,30,Mint);
            }
            Right(journal.Count+" / "+Network1980.Lines.Count,x+802,y+27,147,44,26,Brass);
            Box(x+41,y+91,910,4,0x37454b);
            Box(x+41,y+91,910f*journal.Count/Network1980.Lines.Count,4,Rust);
            string tip=demoNotice=="demoImportDone"?L("demoImportDone")+"   ·   "+L("demoImportAdded")+"   "+copiedCount:
                L(demoNotice??"journalTip");
            Write(tip,x+40,y+110,journal.Kept?551:910,40,18,
                demoNotice==null?Fog:demoNotice=="demoImportDone"?Mint:Brass);
            if(journal.Kept)
            {
                if(Event.current.type==EventType.Repaint)Card(2,x+651,y+104,106);
                Right((UnityEngine.InputSystem.Gamepad.current==null?"B":"B / RB")+"   "+L("paperHold"),x+717,y+110,233,40,17,Brass);
                if(ReadingSouvenir)
                {
                    if(Event.current.type==EventType.Repaint)Card(2,width*.5f,y+215,693);
                    Center("大手町    →    東京",x+158,y+554,676,42,24,Linen);
                    return;
                }
            }
            const int pageSize=6;
            int pages=(Network1980.Lines.Count+pageSize-1)/pageSize;
            for(int i=0;i<pageSize;i++)
            {
                int k=journalPage*pageSize+i;
                if(k>=Network1980.Lines.Count)break;
                var l=Network1980.Lines[k];
                float a=x+40+(i%2)*463,b=y+172+(i/2)*145;
                var (origin,direction)=SuggestedRide(l);
                var s=l.Stops[origin];
                bool done=journal.Has(l);
                Rect rect=R(a,b,448,129);
                Box(a,b,448,129,rect.Contains(MenuPointer)?0xfff9ed:Linen,1,5);
                Box(a,b,8,129,l.Colour,1,3);
                Write(Route(l),a+23,b+12,309,29,19,Charcoal,true);
                Write(s.Name+"   "+s.Roman,a+23,b+46,310,34,22,Charcoal,true);
                Write("→   "+Call(l.Stops[l.Neighbour(origin,direction)]),a+23,b+84,306,32,17,0x49433a);
                int ink=done?Rust:0xb5ab98;
                Box(a+343,b+22,84,84,ink,1,42);
                Box(a+346,b+25,78,78,Linen,1,39);
                Center(done?"済":"昭 55",a+344,b+24,82,78,done?41:17,ink);
                if(MenuButton(rect,GUIContent.none,GUIStyle.none))Visit(l.Code,s.Name,direction);
            }
            if(TicketButton(L("back"),x+40,y+621,144,57,false,"‹"))Back();
            if(TicketButton((journal.Walked?"済    ":"")+L("tour"),x+194,y+621,220,57,journal.Walked,"→"))StartWalk();
            if(TicketButton(L("tickets"),x+424,y+621,220,57))Show(Page.Tickets);
            if(pages==1)return;
            if(TicketButton("‹",x+671,y+621,79,57,false,""))journalPage=(journalPage+pages-1)%pages;
            Center((journalPage+1)+" / "+pages,x+751,y+621,119,57,19,Brass);
            if(TicketButton("›",x+870,y+621,79,57,false,""))journalPage=(journalPage+1)%pages;
        }
    }
}
