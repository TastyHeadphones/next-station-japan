using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    public sealed partial class Journey
    {
        // Requesting the nth call at a platform (including a train already
        // boarding there) works even when the requested leg spans the cycle.
        public static double CallAt(double clock,int station,int row,out int index)
        {
            double wait=Line.NextTrain(clock,station,out index);
            double arrival=wait>0 ? clock+wait : clock-Line.At(clock).Time;
            for(int i=0;i<row;i++)
            {
                do
                {
                    arrival+=Line.Legs[index].Duration;
                    index=(index+1)%Line.Legs.Length;
                } while(Line.Legs[index].From!=station);
            }
            return arrival;
        }

        public void WaitFor(int row)
        {
            if(online || Rider.Riding || !Rider.Inside || row<0 || row>=5)return;
            Clock=System.Math.Max(Clock,CallAt(Clock,Rider.Station,row,out _)+2.7);
            Show(Page.Ride);
        }

        void Departures(float x,float y)
        {
            int station=Rider.Riding?Train.Trip.To:Rider.Station;
            bool canWait=Rider.Inside && !Rider.Riding && !online;
            Write(L("route"),x,y,208,39,21,Mint,true);
            Right(LocalTime,x+272,y,212,39,21);
            for(int i=0;i<3;i++)
            {
                float a=x+82+i*164;
                if(i<2)Box(a,y+74,164,4,Mint);
                Box(a-27,y+49,54,54,station==i?Mint:Teal,1,27);
                Center("S0"+(i+1),a-26,y+49,52,54,17,station==i?Navy:Paper);
                Center(NameAt(i),a-73,y+103,146,44,17);
            }
            Write((Rider.Riding?L("next")+"   ":"")+NameAt(station),x,y+152,490,40,22,Paper,true);
            for(int i=0;i<5;i++)
            {
                double arrival=CallAt(Clock,station,i,out int trip);
                var leg=Line.Legs[trip];
                float top=y+201+i*53;
                bool hover=canWait && R(x,top,492,48).Contains(Event.current.mousePosition);
                Box(x,top,492,48,hover?0x306377:0x143945,1,10);
                Write(Seconds((float)(arrival+leg.Dwell-Clock)),x+14,top,80,48,18,Paper,true);
                Write(ServiceName(trip),x+109,top,113,48,17,leg.Kind==Service.Local?Mint:0xffb286,true);
                Write("→  "+NameAt(leg.To>leg.From?2:0),x+236,top,212,48,18,Paper,true);
                if(!canWait)continue;
                Right("›",x+448,top,30,48,24,Mint);
                if(GUI.Button(R(x,top,492,48),GUIContent.none,GUIStyle.none)) WaitFor(i);
            }
            Center(canWait?L("boardInfo"):L("stampInfo"),x,y+472,492,37,16,Fog,false);
        }
    }
}
