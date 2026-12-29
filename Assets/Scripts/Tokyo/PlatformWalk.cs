using UnityEngine;

namespace Shiosai
{
    // A single visit starts on a platform and ends at boarding or a location
    // change. The rail axis switches during a transfer, the walk stays intact.
    public sealed class PlatformWalk
    {
        public static readonly string[] Lines={"M","T","C","I"};
        TokyoTrip trip;
        OtemachiWalk hub;
        int seen;
        public bool Has(int index)=>(seen&(1<<index))!=0;
        public int Count {get;private set;}
        public bool Observe(TokyoTrip current)
        {
            if(current!=trip || current.Hub!=hub || current.Riding)
            {
                seen=Count=0;trip=current;hub=current.Hub;
            }
            if(hub==null || current.Riding || !hub.OnPlatform)return false;
            int index=System.Array.IndexOf(Lines,current.Line.Code);
            if(index<0 || Has(index))return false;
            seen|=1<<index;
            Count++;
            return Count==Lines.Length;
        }
    }

    public sealed partial class Journey
    {
        readonly PlatformWalk walk=new();
        bool walkingTour;

        void StartWalk()
        {
            Visit("M","大手町",1);
            walkingTour=true;
            walk.Observe(Trip);
            Say("walkHelp",10);
        }

        void TrackPlatforms()
        {
            if(Trip.Riding || Trip.Hub==null)walkingTour=false;
            if(!walk.Observe(Trip))return;
            if(journal.CompleteWalk())StoreJournal();
            Say("walkComplete",7);
        }

        void WalkHud()
        {
            if(!walkingTour && walk.Count<2)return;
            const int x=26,y=132;
            Box(x,y,352,56,Charcoal,.88f,5);
            Write(L("tour"),x+18,y,154,56,16,Linen,true);
            for(int i=0;i<PlatformWalk.Lines.Length;i++)
            {
                string id=PlatformWalk.Lines[i];
                int left=x+179+i*42;
                var line=Network1980.Line(id);
                Box(left,y+12,32,32,line.Colour,1,16);
                Box(left+4,y+16,24,24,walk.Has(i)?Linen:Charcoal,1,12);
                Center(walk.Has(i)?"済":id,left+3,y+14,26,28,14,walk.Has(i)?Charcoal:Linen);
            }
        }
    }
}
