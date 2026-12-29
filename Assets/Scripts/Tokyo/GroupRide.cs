using System;
using UnityEngine;

namespace Shiosai
{
    // Shiosai uses route zero. All other route numbers are one-based references
    // into the versioned Tokyo table. Ōtemachi pedestrians use station metres
    // and compass bearing, even when their cameras follow different rail axes.
    public static class TokyoPresence
    {
        public static TokyoLine Line(TokyoNetwork n,Pose p) =>
            p.route>0 && p.route<=n.Lines.Count?n.Lines[p.route-1]:null;
        public static bool Hub(TokyoNetwork n,Pose p)
        {
            var line=Line(n,p);
            return line!=null && p.stop<line.Count && line.Stops[p.stop].Name=="大手町";
        }

        public static bool West(TokyoNetwork n,Pose p)
        {
            var line=Line(n,p);
            return line!=null && p.stop<line.Count && ShinjukuWalk.Available(line,line.Stops[p.stop]);
        }

        public static bool River(TokyoNetwork n,Pose p)
        {
            var line=Line(n,p);
            return line!=null && p.stop<line.Count && KandaWalk.Available(line,line.Stops[p.stop]);
        }

        public static Pose Describe(TokyoTrip trip)
        {
            var hub=trip.Riding?null:trip.Transfer;
            return new Pose {
                route=(byte)(1+trip.Line.Network.Lines.IndexOf(trip.Line)),
                stop=(ushort)trip.Index, direction=(sbyte)trip.Direction,
                arrival=trip.RunStart, riding=trip.Riding,
                feet=hub?.Position??trip.Feet, yaw=trip.Yaw+(hub?.Bearing??0),
                seat=trip.Seated?1:-1
            };
        }

        public static bool Valid(TokyoNetwork n,Pose p,double now)
        {
            var l=Line(n,p);
            if(l==null || p.ticket>TransferTickets.Total || p.ticket>TransferTickets.DemoTotal && n.Line("S")==null || p.stop>=l.Count || (p.direction!=1 && p.direction!=-1)
                || l.Neighbour(p.stop,p.direction)<0 || !double.IsFinite(p.arrival)
                || !double.IsFinite(now) || !float.IsFinite(p.feet.sqrMagnitude)
                || !float.IsFinite(p.yaw) || p.coat>=6 || p.style>=PassengerTailor.Styles || p.seat is not (-1 or 1))return false;
            float x=Mathf.Abs(p.feet.x),z=Mathf.Abs(p.feet.z);
            if(p.riding)
            {
                // Validate the claimed departure against the same schedule used for rendering.
                double start=l.Timetable.Arrival(p.stop,p.direction,p.arrival+.1);
                double duration=l.Timetable.Duration(p.stop,p.direction);
                if(Math.Abs(start-p.arrival)>.05 || now-start < -3 || now-start>duration+3 ||
                   x>1.18f || z>l.Cars*l.CarLength/2 || Mathf.Abs(p.feet.y)>.01f)return false;
                if(p.seat>=0 && (Mathf.Abs(x-.988f)>.01f || Mathf.Abs(l.DoorNear(p.feet.z)-p.feet.z)<=1.12f
                    || Mathf.Abs(p.feet.z-l.Centre(l.Car(p.feet.z)))>=l.CarLength*.5f-2.3f
                    || TokyoPassengers.Occupied(l,p.feet.z,Mathf.Sign(p.feet.x))))return false;
                return true;
            }
            if(p.seat!=-1)return false;
            if(Hub(n,p))return OtemachiWalk.ValidWalker(n,p);
            if(River(n,p))return KandaWalk.ValidWalker(l,p);
            if(West(n,p))return ShinjukuWalk.ValidWalker(n,p);
            var stop=l.Stops[p.stop];
            return x>=1.8f && x<=1.7f+TokyoLayout.At(l,stop).Width && z<=l.HalfLength
                && p.feet.y>=0 && p.feet.y<=4.01f;
        }

        public static bool SameTrain(Pose a,Pose b) =>
            a.route==b.route && a.stop==b.stop && a.direction==b.direction &&
            Math.Abs(a.arrival-b.arrival)<.2;
        public static bool Conflict(Pose a,Pose b) =>
            a.riding && b.riding && a.seat>=0 && b.seat>=0 && SameTrain(a,b)
            && Mathf.Sign(a.feet.x)==Mathf.Sign(b.feet.x) && Mathf.Abs(a.feet.z-b.feet.z)<.54f;

        public static bool Visible(TokyoNetwork n,Pose a,Pose b)
        {
            if(!a.riding && !b.riding && (Hub(n,a) && Hub(n,b) || West(n,a) && West(n,b) || River(n,a) && River(n,b)))return true;
            if(a.route!=b.route || a.stop!=b.stop || a.direction!=b.direction)return false;
            return !a.riding && !b.riding || SameTrain(a,b);
        }

        public static bool Nearby(TokyoNetwork n,Pose a,Pose b,double now)
        {
            if(!Visible(n,a,b))return false;
            if(a.riding==b.riding)return (a.feet-b.feet).sqrMagnitude<144;
            var rider=a.riding?a:b;
            var walker=a.riding?b:a;
            var station=Line(n,rider).Stops[rider.stop].Name;
            double elapsed=now-rider.arrival;
            if(elapsed<0 || elapsed>(station is "新宿" or "東京" or "大手町"?43:31))return false;
            if(station=="大手町")
            {
                var deck=OtemachiPlan.Find(Line(n,rider).Code,rider.direction);
                walker.feet=deck.Local(walker.feet)+Vector3.right*deck.Mid*(deck.Pair?-1:1)*rider.direction;
            }
            else if(River(n,rider))walker.feet=KandaWalk.Track(Line(n,rider).Code,rider.direction,walker.feet);
            else if(West(n,rider))walker.feet=ShinjukuWalk.RiderFrame(Line(n,rider),rider.direction,walker.feet);
            return (rider.feet-walker.feet).sqrMagnitude<144;
        }
    }

    public sealed partial class Journey
    {
        double railEpoch;
        public double RailTime=>Clock+railEpoch;

        partial void PrepareTokyoRide(bool hosting)
        {
            if(!InTokyo)Visit(selected.Code,selected.Stops[start].Name,sign);
            // Preserve the current door state for a newly hosted journey.
            if(hosting && !Trip.Shared)
            {
                railEpoch=Trip.Line.Timetable.Offset(Trip.Index,Trip.Direction)+Trip.Time-Clock;
                if(Trip.Riding)Trip.AnchorRun(RailTime-Trip.Time);
                Trip.SyncTo(RailTime);
            }
        }

        internal void MeetPassenger(Pose anchor)
        {
            if(!InTokyo || !TokyoPresence.Valid(Network1980,anchor,RailTime))return;
            var line=TokyoPresence.Line(Network1980,anchor);
            var t=new TokyoTrip(line,anchor.stop,anchor.direction);
            t.SyncTo(RailTime);
            if(anchor.riding && t.Rendezvous(RailTime,anchor.arrival))
            {
                // Join standing near a door. A late join never inherits an occupied seat.
                t.Feet.z=line.DoorNear(anchor.feet.z);
                t.Feet.x=anchor.feet.x>=0?-.41f:.41f;
            }
            else if(!anchor.riding && t.Hub!=null)OtemachiWalk.TryMeet(t,anchor);
            else if(!anchor.riding && t.Kanda!=null && !t.Kanda.Meet(anchor))return;
            else if(!anchor.riding && t.West!=null && !ShinjukuWalk.TryMeet(t,anchor))return;
            ClearTicket();
            Trip=t;walkingTour=false;
            Show(Page.Ride);
        }

        internal bool Project(Pose p,out Vector3 position,out float yaw)
        {
            yaw=p.yaw;
            position=p.feet;
            if(!InTokyo)
            {
                if(p.riding)position.z+=Train.Z;
                return p.route==0;
            }
            if(!TokyoPresence.Visible(Network1980,TokyoPresence.Describe(Trip),p))return false;
            if(p.riding)
            {
                if(Trip.Line.Code=="JB" && KandaScene.InRange(Trip))
                    yaw+=KandaScene.CarPoint(Trip,ref position,position.z).eulerAngles.y;
                else position.z+=Trip.TrainZ;
            }
            else
            {
                if(Trip.Hub!=null)
                {
                    position=Trip.Hub.Track(position);
                    yaw-=Trip.Hub.Bearing;
                }
                else if(Trip.Kanda!=null)
                {
                    position=Trip.Kanda.Local(position);
                    yaw-=Trip.Kanda.Bearing;
                }
                else if(Trip.West!=null)
                {
                    position=Trip.West.Track(position);
                    yaw-=Trip.West.Bearing;
                }
                position.z+=Trip.FromZ;
            }
            return true;
        }

        internal void RejectSeat(Pose rejected)
        {
            // A reliable denial can arrive after a move to another seat or train.
            if(!online || !RideSession.SameClaim(LocalPose(),rejected))return;
            if(InTokyo)Trip.Use();
            else Rider.Unseat();
            Say("seatBusy");
        }
    }
}
