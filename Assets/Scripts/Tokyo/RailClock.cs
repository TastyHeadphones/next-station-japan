using System;
using UnityEngine;

namespace Shiosai
{
    // One repeating diagram per line. Choose an integral number of trains around
    // the full circuit so opposite termini and the Yamanote seam stay in phase.
    public sealed class RailClock
    {
        // Protocol 18 rejected every on-foot Welcome with a standing spot.
        public const ushort Protocol=19;
        readonly double[] up,down;
        readonly double period;
        public readonly double Interval;
        public RailClock(TokyoLine line)
        {
            up=new double[line.Count];
            down=new double[line.Count];
            double seconds=0;
            for(int i=0;i<line.Count-1;i++)
            {
                seconds+=Segment(line,i,1);
                up[i+1]=seconds;
            }
            if(line.Circular)
            {
                seconds+=Segment(line,line.Count-1,1);
                double reverse=Segment(line,0,-1);
                for(int i=line.Count-1;i>0;i--)
                {
                    down[i]=reverse;
                    reverse+=Segment(line,i,-1);
                }
            }
            else
            {
                for(int i=line.Count-1;i>0;i--)
                {
                    down[i]=seconds;
                    seconds+=Segment(line,i,-1);
                }
            }
            period=seconds;
            Interval=seconds/Math.Max(2,Math.Round(seconds/126));
        }
        static double Segment(TokyoLine line,int i,int sign)
        {
            var t=new TokyoTrip(line,i,sign);
            return t.Dwell+t.Run;
        }

        public double Duration(int index,int sign)
        {
            int next=(index+sign+up.Length)%up.Length;
            double delta=Offset(next,sign)-Offset(index,sign);
            // At a terminus the next departure has the opposite direction.
            if(sign>0 && next==up.Length-1 && down[next]==up[next])return up[next]-up[index];
            return delta>0?delta:delta+period;
        }
        public double Offset(int index,int sign)=>(sign>0?up:down)[index];
        public double Arrival(int index,int sign,double now)
        {
            double start=Offset(index,sign);
            return start+Interval*Math.Floor((now-start)/Interval);
        }
        public float Phase(int index,int sign,double now)=>(float)(now-Arrival(index,sign,now));
    }
}
