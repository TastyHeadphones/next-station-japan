using System;
using UnityEngine;
using static Shiosai.OtemachiPlan;

namespace Shiosai
{
    public sealed partial class OtemachiTraffic
    {
        // Each door has one arriving traveller and one waiting for this train.
        // One walk spans two calls. Between calls they circulate past the gates
        // and rejoin the queue. The crowd never claims a seat or moves the player.
        public sealed class Exchange
        {
            readonly Circuit path,board;
            readonly Vector3 aboard,queue,axis;
            readonly float towardTrain,alight,entry;
            public readonly int Direction;
            public readonly float Door;
            public double QueueAt=>alight+path.Period;
            public double InsideAt=>entry+board.Period;

            public Exchange(TokyoLine line,int direction,int lane)
            {
                Direction=direction;
                var d=Find(line.Code,direction);
                int side=d.Pair?-direction:direction;
                int end=lane%2==0?-1:1;
                var f=d.Stairs[end<0?0:d.Stairs.Count-1];
                float foot=d.Local(f.Bottom).z;
                float bottom=foot-end*(d.Code=="T"?1.15f:1.35f);
                Door=line.DoorNear(foot-end*(lane<2?17.2f:31.1f));
                float edge=-side*d.Width*.5f;
                float approach=edge+side*(d.Pair?.73f:1.02f);
                float returnLane=edge+side*(d.Pair?.94f:1.77f);
                alight=2.75f+lane*.74f+(direction==1?0:.42f);
                entry=11.6f+lane*3.6f;
                float pace=lane<2?1.27f:1.42f;
                axis=d.Forward;
                towardTrain=d.Yaw-side*90;
                aboard=d.World(side*(.66f-d.Mid),Door);
                path=new Circuit(pace,aboard);
                path.To(d.World(approach,Door));
                path.To(d.World(approach,bottom));
                path.Stair(f,-f.Right*.605f,true);
                // Pass through the next gate in the row on the way back.
                path.Stair(f,f.Right*.605f,false);
                path.To(d.World(returnLane,bottom));
                path.To(d.World(returnLane,Door-end*1.16f));
                queue=d.World(approach,Door-end*1.16f);
                path.To(queue);
                board=new Circuit(1.18f,queue);
                board.To(d.World(approach,Door));
                board.To(aboard);
            }

            // Seconds are relative to the call this person arrived on. With
            // a negative time the person is still inside the approaching car.
            public Walker At(double seconds,double interval,float offset)
            {
                if(seconds<alight || seconds>=interval+InsideAt)
                    return new(aboard+axis*offset,towardTrain+180,0,0,0,Surface.Floor);
                if(seconds<QueueAt)return path.At(seconds-alight);
                if(seconds<interval+entry)return new(queue,towardTrain,0,0,0,Surface.Floor);
                return board.At(seconds-interval-entry);
            }
        }
    }
}
