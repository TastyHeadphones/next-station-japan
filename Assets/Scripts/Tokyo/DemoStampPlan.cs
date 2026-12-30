using System;
using System.Collections.Generic;
using System.Globalization;

namespace Shiosai
{
    // A snapshot for the confirmation card. Only additive, demo-earned marks.
    // The demo has no Steam identity, so this is never an automatic migration.
    public sealed class DemoStampPlan
    {
        public readonly string Source,Destination,Lines,Tickets,Seaside,Result;
        public readonly int PriorBits,AddedBits,Count,FirstTicket;
        public readonly bool Walk,Paper;
        public readonly struct Mark
        {
            public readonly int Row,Bit;
            public readonly string Code,Label;
            internal Mark(int row,string code,string label,int bit=0)
            {
                Row=row;Code=code;Label=label;Bit=bit;
            }
        }
        public readonly IReadOnlyList<Mark> Marks;
        public int All=>(1<<Count)-1;
        readonly TravelJournal original;
        readonly int markCount;
        public bool CurrentFor(TravelJournal target,int stamps)=>
            target==original && target.MarkCount==markCount && stamps==PriorBits;

        // Only missing stamps have controls. Tab walks them in reading order,
        // while vertical arrows skip empty rows and keep the nearest column.
        public int MoveFocus(int index,int direction,bool vertical)
        {
            int step=direction<0?-1:1;
            if((uint)index>=(uint)Count)return step<0?Count-1:0;
            if(!vertical)return (index+step+Count)%Count;
            int row=Marks[index].Row,first=index;
            while(first>0 && Marks[first-1].Row==row)first--;
            int next=index;
            do
            {
                next=(next+step+Count)%Count;
                if(next==index)return index;
            }while(Marks[next].Row==row);
            int target=Marks[next].Row;
            while(next>0 && Marks[next-1].Row==target)next--;
            for(int n=0;n<index-first && next+1<Count && Marks[next+1].Row==target;n++)next++;
            return next;
        }

        // Each choice refers to this preview only. Rebuild from its allowlist
        // rather than interpreting a caller-supplied code as a new stamp.
        public DemoStampPlan Selected(TravelJournal target,int mask)
        {
            if(mask<=0 || (mask & ~All)!=0 || !CurrentFor(target,PriorBits))return null;
            if(mask==All)return this;
            var saved=new HashSet<string>(StringComparer.Ordinal);
            int chosen=0;
            for(int i=0;i<Count;i++)if((mask&(1<<i))!=0)
            {
                var item=Marks[i];
                if(item.Bit!=0)chosen|=item.Bit;
                else saved.Add(item.Code);
            }
            return new DemoStampPlan(target,PriorBits,saved,PriorBits|chosen);
        }

        public static DemoStampPlan Preview(TravelJournal target,int stamps,Func<int,string> read,int demoStamps)
        {
            if(target==null || target.Tickets.Length!=TransferTickets.Total || stamps is <0 or >7)return null;
            var saved=new HashSet<string>(StringComparer.Ordinal);
            // Old builds can roll forward to a new slot. Never modify, log or
            // copy an unknown token, even if retail would understand it.
            for(int i=0;i<16;i++)
            {
                string raw=read(i);
                if(string.IsNullOrEmpty(raw))break;
                if(raw.Length>512)continue;
                foreach(var token in raw.Split(','))saved.Add(token);
            }
            var plan=new DemoStampPlan(target,stamps,saved,demoStamps);
            return plan.Count==0?null:plan;
        }

        DemoStampPlan(TravelJournal target,int stamps,HashSet<string> saved,int demoStamps)
        {
            original=target;
            markCount=target.MarkCount;
            Destination=target.Export();
            PriorBits=stamps;
            AddedBits=demoStamps is >=0 and <=7?demoStamps & ~stamps:0;
            var marks=new List<string>();
            for(int n=0;n<3;n++)
                if((AddedBits & (1<<n))!=0)marks.Add((n+1).ToString("00",CultureInfo.InvariantCulture));
            Seaside=string.Join("   ",marks);
            var present=new HashSet<string>(Destination.Split(','),StringComparer.Ordinal);
            var added=new List<string>();
            var items=new List<Mark>();
            var numbers=new List<string>();
            foreach(var line in new[]{"M","T","C","I"})
                if(saved.Contains(line) && !present.Contains(line))
                {
                    added.Add(line);
                    items.Add(new Mark(0,line,line));
                }
            Lines=string.Join("   ",added);
            Walk=!target.Walked && saved.Contains("@O");
            Paper=!target.Kept && saved.Contains("@P");
            if(Walk)added.Add("@O");
            if(Paper)added.Add("@P");
            FirstTicket=-1;
            foreach(var t in target.Tickets)
            {
                if(t.Ordinal>TransferTickets.DemoTotal || target.HasStamp(t) || !saved.Contains("@T"+t.Id))continue;
                if(FirstTicket<0)FirstTicket=t.Ordinal-1;
                numbers.Add(t.Ordinal.ToString("00",CultureInfo.InvariantCulture));
                added.Add("@T"+t.Id);
                items.Add(new Mark(1,"@T"+t.Id,numbers[numbers.Count-1]));
            }
            Tickets=string.Join("   ",numbers);
            Source=string.Join(",",added);
            if(Walk)items.Add(new Mark(2,"@O","済"));
            if(Paper)items.Add(new Mark(3,"@P","済"));
            for(int n=0;n<3;n++)
                if((AddedBits & (1<<n))!=0)items.Add(new Mark(4,null,(n+1).ToString("00",CultureInfo.InvariantCulture),1<<n));
            Marks=items.AsReadOnly();
            Count=items.Count;
            Result=target.PreviewMerge(Source);
        }

        public bool Matches(DemoStampPlan current)=>current!=null && Source==current.Source &&
            Destination==current.Destination && PriorBits==current.PriorBits && AddedBits==current.AddedBits;

        // PlayerPrefs stages changes before flushing. A failed setter must
        // not prevent recovery of a sibling key that was already staged.
        public static void SaveChanges(System.Action writeBits,System.Action writeBook,System.Action flush,
                                       System.Action restoreBits,System.Action restoreBook)
        {
            bool bits=false,book=false;
            try
            {
                if(writeBits!=null){writeBits();bits=true;}
                if(writeBook!=null){writeBook();book=true;}
                flush();
            }
            catch(UnityEngine.PlayerPrefsException)
            {
                try {if(bits)restoreBits();}
                finally {if(book)restoreBook();}
                if(bits || book)flush();
                throw;
            }
        }

        // The caller persists the exact proposed result first. Never leak an
        // unsaved card into the running journal or the normal Cloud retry loop.
        public bool Apply(TravelJournal target,Passenger rider,Action<string,int> save)
        {
            if(rider==null || save==null || !CurrentFor(target,rider.Stamps) || target.Export()!=Destination)return false;
            save(Result,PriorBits|AddedBits);
            target.Merge(Source);
            rider.Stamps|=AddedBits;
            return true;
        }
    }
}
