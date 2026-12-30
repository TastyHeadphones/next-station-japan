using System;
using System.Collections.Generic;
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

        public static bool Akasaka(TokyoNetwork n,Pose p)
        {
            var line=Line(n,p);
            return line!=null && p.stop<line.Count && AkasakaWalk.Available(line,line.Stops[p.stop]);
        }

        public static bool Central(TokyoNetwork n,Pose p)
        {
            var line=Line(n,p);
            return line!=null && p.stop<line.Count && CentralWalk.Available(line,line.Stops[p.stop]);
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
            if(l==null || !RideSession.ValidReading(p) || p.ticket>TransferTickets.Total || p.ticket>TransferTickets.DemoTotal && n.Line("S")==null || p.stop>=l.Count || (p.direction!=1 && p.direction!=-1)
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
            if(Akasaka(n,p))return AkasakaWalk.ValidWalker(l,p);
            if(Central(n,p))return CentralWalk.ValidWalker(l,p);
            if(West(n,p))return ShinjukuWalk.ValidWalker(n,p);
            var stop=l.Stops[p.stop];
            return x>=1.8f && x<=1.7f+TokyoLayout.At(l,stop).Width && z<=l.HalfLength
                && p.feet.y>=0 && p.feet.y<=4.01f;
        }

        // Classify an already shared pose only. A walker's validation does
        // not depend on the timetable, even when a train is approaching.
        public static bool OnPlatform(TokyoNetwork n,Pose p)
        {
            if(n==null || p.riding || !Valid(n,p,0))return false;
            var line=Line(n,p);
            var stop=line.Stops[p.stop];
            if(stop.Name=="大手町")return OtemachiWalk.AtPlatform(n,p);
            if(CentralWalk.Available(line,stop))return CentralWalk.AtPlatform(line,p);
            if(ShinjukuWalk.Available(line,stop))return ShinjukuWalk.RiderFrame(line,p.direction,p.feet).y==0;
            if(AkasakaWalk.Available(line,stop))return p.feet.y==AkasakaWalk.Origin(line.Code,p.direction).y;
            if(p.feet.y!=0)return false;
            if(KandaWalk.Available(line,stop))return true;

            // Ordinary stops report train-relative metres. Reuse the same
            // stair enclosures, kiosk and columns as the standard platforms.
            var layout=TokyoLayout.At(line,stop);
            float across=Mathf.Abs(p.feet.x)-(1.62f+layout.Width*.5f);
            return CentralWalk.PlatformClear(line,false,layout,across,p.feet.z,0,.29f);
        }

        public static bool SameTrain(Pose a,Pose b) =>
            a.route==b.route && a.stop==b.stop && a.direction==b.direction &&
            Math.Abs(a.arrival-b.arrival)<.2;

        // A roster action is for a particular platform or train. Walking
        // down the aisle is fine. A different departure at that stop is not.
        public static bool SameDestination(Pose a,Pose b)=>a.riding==b.riding &&
            (a.riding?SameTrain(a,b):a.route==b.route && a.stop==b.stop && a.direction==b.direction);

        // A Welcome transmits one numbered standing position, never the
        // occupants used to choose it. Nine places fit inside each door bay.
        // In a packed carriage a standing passenger between grid points can
        // cover four of them. Even the two-door stock has 72 in four cars.
        static int SpotCount(TokyoLine line)=>Mathf.Min(4,line.Cars)*line.Doors*9;

        static Vector3 Spot(TokyoLine line,int home,int index)
        {
            int door=index/9,rank=door/line.Doors;
            int first=Mathf.Clamp(home-1,0,Mathf.Max(0,line.Cars-4));
            int car=first+rank-1;
            if(rank==0)car=home;
            else if(car>=home)car++;
            return new Vector3((index/3%3-1)*.62f,0,
                line.Centre(car)+line.Door(door%line.Doors)+(index%3-1)*.62f);
        }

        public static bool ValidStandingSpot(TokyoNetwork network,Pose anchor,int id,byte spot)
        {
            if(id==0)return spot==0;
            if(!anchor.riding)return spot==0 || OtemachiWalk.WalkingSpot(network,anchor,null,spot,out _)!=0;
            var line=Line(network,anchor);
            if(line==null || spot==0 || spot>SpotCount(line))return false;
            var point=Spot(line,line.Car(anchor.feet.z),spot-1);
            return Vector3.Distance(point,anchor.feet)>=.59f;
        }

        internal static byte ChooseSpot(TokyoNetwork network,Pose target,double now,
            IReadOnlyList<Pose> nearby,out Vector3 place)
        {
            var line=Line(network,target);
            int car=line.Car(target.feet.z);
            float best=float.PositiveInfinity;
            place=default;
            byte chosen=0;
            for(int i=0;i<SpotCount(line);i++)
            {
                // Never move away from the host's car if it has any space.
                if(i==line.Doors*9 && chosen!=0)break;
                var spot=Spot(line,car,i);
                var delta=target.feet-spot;
                float gap=delta.magnitude;
                if(gap<.59f)continue;
                float cost=Mathf.Abs(gap-1.7f)+Mathf.Abs(spot.x)*.12f;
                if(gap<.8f)cost+=line.CarLength+2;
                if(cost>=best)continue;
                bool obscured=false;
                for(int j=0;j<(nearby?.Count??0);j++)
                {
                    var p=nearby[j];
                    if(!p.riding || !SameTrain(target,p) && !AcrossArrival(network,target,p,now))continue;
                    var offset=p.feet-spot;
                    if(offset.sqrMagnitude<.59f*.59f){cost=float.PositiveInfinity;break;}
                    float along=Vector3.Dot(offset,delta)/delta.sqrMagnitude;
                    if(along>0 && along<.95f && (offset-delta*along).sqrMagnitude<.32f*.32f)obscured=true;
                }
                if(obscured)cost+=2;
                if(cost<best){place=spot;best=cost;chosen=(byte)(i+1);}
            }
            return chosen;
        }

        // A roster meeting can use recently shared positions. Initial arrivals
        // instead consume the host allocation once, before publishing a pose.
        public static bool TryMeetAboard(TokyoTrip guest,Pose target,IReadOnlyList<Pose> nearby=null,byte assigned=0)
        {
            if(guest is not {Shared:true,Riding:true,Seated:false} || !target.riding)return false;
            var line=guest.Line;
            var me=Describe(guest);
            if(!Valid(line.Network,target,guest.SyncSeconds) ||
                !SameTrain(me,target) && !AcrossArrival(line.Network,me,target,guest.SyncSeconds))return false;
            Vector3 place;
            if(assigned!=0)
            {
                if(!ValidStandingSpot(line.Network,target,1,assigned))return false;
                place=Spot(line,line.Car(target.feet.z),assigned-1);
            }
            else if(ChooseSpot(line.Network,target,guest.SyncSeconds,nearby,out place)==0)return false;
            var look=target.feet-place;
            guest.Feet=place;
            guest.Yaw=Mathf.Atan2(look.x,look.z)*Mathf.Rad2Deg;
            // A sanitized anchor doesn't transmit a seat claim. Match the
            // lower eye level along the bench by the position alone.
            bool atBench=Mathf.Abs(target.feet.x)>.9f &&
                Mathf.Abs(target.feet.z-line.DoorNear(target.feet.z))>1.12f;
            guest.Pitch=Mathf.Atan2(atBench?.46f:.09f,look.magnitude)*Mathf.Rad2Deg;
            return true;
        }

        // Arrival changes the run stamp and sometimes the direction, but never
        // the carriage coordinates. Two packets can straddle that instant only
        // while both legs of this exact service pass the live clock checks.
        internal static bool AcrossArrival(TokyoNetwork n,Pose a,Pose b,double now)
        {
            if(!a.riding || !b.riding || a.route!=b.route || a.stop==b.stop)return false;
            var line=Line(n,a);
            if(line==null || a.stop>=line.Count || b.stop>=line.Count)return false;
            if(a.arrival>b.arrival)(a,b)=(b,a);
            if(line.Neighbour(a.stop,a.direction)!=b.stop)return false;
            int onward=line.Neighbour(b.stop,a.direction)<0?-a.direction:a.direction;
            return b.direction==onward &&
                Math.Abs(a.arrival+line.Timetable.Duration(a.stop,a.direction)-b.arrival)<.2 &&
                Valid(n,a,now) && Valid(n,b,now);
        }

        public static bool Conflict(Pose a,Pose b)=>Conflict(null,a,b,0);
        public static bool Conflict(TokyoNetwork n,Pose a,Pose b,double now) =>
            a.riding && b.riding && a.seat>=0 && b.seat>=0 &&
            Mathf.Sign(a.feet.x)==Mathf.Sign(b.feet.x) && Mathf.Abs(a.feet.z-b.feet.z)<.54f &&
            (SameTrain(a,b) || n!=null && AcrossArrival(n,a,b,now));

        // Common frame and voice eligibility. Sight across the tracks is
        // resolved separately, against the viewer's actual rendered services.
        public static bool Visible(TokyoNetwork n,Pose a,Pose b)
        {
            if(!a.riding && !b.riding && (Hub(n,a) && Hub(n,b) || West(n,a) && West(n,b) || River(n,a) && River(n,b) ||
                Akasaka(n,a) && Akasaka(n,b) || Central(n,a) && Central(n,b)))return true;
            if(a.route!=b.route || a.stop!=b.stop || a.direction!=b.direction)return false;
            return !a.riding && !b.riding || SameTrain(a,b);
        }

        // A train entering the station still reports the preceding stop.
        // Match the scheduled arrival at this platform, including the last
        // packet before the stop changes. The previous run may still be live.
        static bool DisplayedRun(TokyoLine line,int station,Pose peer,double now,out float offset)
        {
            offset=0;
            if(!Valid(line.Network,peer,now))return false;
            var clock=line.Timetable;
            int sign=peer.direction;
            double stamp=peer.arrival;
            if(peer.stop!=station)
            {
                if(line.Neighbour(peer.stop,sign)!=station)return false;
                stamp+=clock.Duration(peer.stop,sign);
                // The station clock is indexed by the next departure. The
                // approaching train still reports its direction before reversal.
                if(line.Neighbour(station,sign)<0)sign=-sign;
            }
            double arrival=clock.Arrival(station,sign,now);
            offset=TokyoTrip.SharedOffset(line,station,sign,(float)(now-arrival),out bool inbound);
            if(inbound)arrival+=clock.Interval;
            return Math.Abs(stamp-arrival)<=.05;
        }

        // Ōchanomizu has four tracks in one scene. Walking across the
        // island changes the viewer's railway axis, not a friend's platform
        // or departure. This transform is for rendering only, never voice.
        static bool ProjectRiver(TokyoTrip viewer,TokyoLine line,int station,Pose peer,
            ref Vector3 position,ref float yaw)
        {
            if(!KandaScene.InRange(viewer))return false;
            KandaRail.Frame(viewer,out var origin,out var rotation);
            if(!peer.riding)
            {
                position=origin+rotation*peer.feet;
                yaw+=Mathf.DeltaAngle(0,rotation.eulerAngles.y);
                return true;
            }
            bool main=line==viewer.Line && peer.direction==viewer.Direction;
            // The viewer's own service is handled by the normal carriage
            // projection. Never place a second service inside that train.
            if(main && viewer.Riding)return false;
            int sign=peer.direction;
            if(!DisplayedRun(line,station,peer,viewer.SyncSeconds,out float offset))return false;
            if(main)offset=viewer.TrainZ;
            var centre=origin+rotation*KandaRail.Site(line.Code,sign,offset);
            if(!main && !KandaScene.TrafficVisible(line.Code,offset,centre))return false;
            if(line.Code=="JB")
                yaw+=KandaScene.LocalCar(line,sign,offset,origin,rotation,ref position,position.z).eulerAngles.y;
            else
            {
                var car=rotation*Quaternion.Euler(0,180,0);
                position=centre+car*peer.feet;
                yaw+=Mathf.DeltaAngle(0,car.eulerAngles.y);
            }
            return true;
        }

        static bool ProjectAkasaka(TokyoTrip viewer,TokyoLine line,int station,Pose peer,ref Vector3 position)
        {
            if(peer.riding)
            {
                // When riding, the viewer's own train occupies this track.
                // Same-carriage companions take the normal in-car path.
                if(!viewer.Shared || viewer.Riding && viewer.Line==line && viewer.Direction==peer.direction ||
                    !DisplayedRun(line,station,peer,viewer.SyncSeconds,out float offset) ||
                    !AkasakaStation.TrainVisible(line,offset))return false;
                position+=AkasakaWalk.Origin(line.Code,peer.direction)+Vector3.forward*offset;
            }
            float z=viewer.Akasaka!=null?viewer.FromZ:viewer.ToZ;
            position+=Vector3.forward*z-AkasakaWalk.Origin(viewer.Line.Code,viewer.Direction);
            return Mathf.Abs(position.z-viewer.Feet.z)<135;
        }

        public static bool TryProject(TokyoTrip viewer,Pose peer,out Vector3 position,out float yaw)
        {
            position=peer.feet;
            yaw=peer.yaw;
            var line=viewer.Line;
            var n=line.Network;
            var local=Describe(viewer);
            if(viewer.Shared && AcrossArrival(n,local,peer,viewer.SyncSeconds))
            {
                // Rebase just this display copy. Keep the original stamps for
                // voice, rendezvous, and subsequent network updates.
                peer.stop=local.stop;
                peer.direction=local.direction;
                peer.arrival=local.arrival;
            }
            if(viewer.Shared && (viewer.Kanda!=null || viewer.Riding && KandaWalk.Available(line,viewer.Next)) &&
                !(local.riding && peer.riding && SameTrain(local,peer)))
            {
                var other=Line(n,peer);
                if(other!=null && (other.Code is "JB" or "JC") && peer.stop<other.Count)
                {
                    int station=peer.stop;
                    if(peer.riding && !KandaWalk.Available(other,other.Stops[station]))
                        station=other.Neighbour(station,peer.direction);
                    if(station>=0 && KandaWalk.Available(other,other.Stops[station]))
                        return ProjectRiver(viewer,other,station,peer,ref position,ref yaw);
                }
            }
            if((viewer.Akasaka!=null || viewer.Shared && viewer.Riding && AkasakaWalk.Available(line,viewer.Next)) &&
                !(local.riding && peer.riding && SameTrain(local,peer)))
            {
                var other=Line(n,peer);
                if(other!=null && (other.Code is "G" or "M") && peer.stop<other.Count)
                {
                    int station=peer.stop;
                    if(peer.riding && !AkasakaWalk.Available(other,other.Stops[station]))
                        station=other.Neighbour(station,peer.direction);
                    if(station>=0 && station<other.Count && AkasakaWalk.Available(other,other.Stops[station]))
                        return ProjectAkasaka(viewer,other,station,peer,ref position);
                }
            }
            if(viewer.Shared && local.route==peer.route && (local.riding || peer.riding) &&
                (viewer.Hub!=null || viewer.Riding && viewer.Next.Name=="大手町") &&
                !(local.riding && peer.riding && SameTrain(local,peer)))
            {
                int station=viewer.OtemachiIndex;
                bool inbound=peer.riding && peer.stop<line.Count &&
                    line.Neighbour(peer.stop,peer.direction)==station;
                if(peer.stop==station || inbound)
                {
                    if(!viewer.OtemachiInView)return false;
                    if(peer.riding)
                    {
                        if(!Valid(n,peer,viewer.SyncSeconds))return false;
                        // Incoming packets still identify the run by its previous
                        // stop. Compare both legs at the same scheduled arrival.
                        double stamp=peer.arrival;
                        if(inbound)stamp+=line.Timetable.Duration(peer.stop,peer.direction);
                        var origin=viewer.OtemachiTrain(peer.direction,out double arrival,out _);
                        if(Math.Abs(stamp-arrival)>.05 || !viewer.OverlapsOtemachi(origin.z-viewer.OtemachiZ))
                            return false;
                        position+=origin;
                    }
                    else
                    {
                        // Walkers already report absolute station metres. This
                        // also works before the rider has switched stop indices.
                        var deck=OtemachiPlan.Find(line.Code,viewer.Direction);
                        position=deck.Local(peer.feet);
                        position.x+=deck.Mid*(deck.Pair?-1:1)*viewer.Direction;
                        position.z+=viewer.OtemachiZ;
                        yaw-=deck.Yaw;
                    }
                    return true;
                }
            }
            // Single-track view on ordinary platforms. The adjacent service
            // must never inherit a rider from the outgoing train when the
            // timetable switches the displayed consist to the next arrival.
            if(viewer.Shared && local.route==peer.route && local.riding!=peer.riding && peer.stop<line.Count)
            {
                if(peer.riding)
                {
                    if(local.direction!=peer.direction && TokyoTrip.Through(line,viewer.Index))return false;
                    if(!DisplayedRun(line,viewer.Index,peer,viewer.SyncSeconds,out float offset) ||
                        Mathf.Abs(offset)>viewer.Half+line.Cars*line.CarLength*.5f)return false;
                    position.z+=offset;
                    return true;
                }
                if(peer.stop==viewer.Index &&
                    Mathf.Abs(viewer.FromZ)>viewer.Half+line.Cars*line.CarLength*.5f)return false;
                if(peer.stop==viewer.Target)
                {
                    int onward=line.Neighbour(peer.stop,local.direction)<0?-local.direction:local.direction;
                    if(peer.direction!=onward)return false;
                    if(Mathf.Abs(viewer.ToZ)>viewer.LengthAt(viewer.Next)+line.Cars*line.CarLength*.5f)return false;
                    if(Central(n,peer))position=CentralWalk.RiderFrame(line,peer.direction,position);
                    if(West(n,peer))
                    {
                        position=ShinjukuWalk.RiderFrame(line,peer.direction,position);
                        yaw-=line.Code=="M"?-90:90;
                    }
                    position.z+=viewer.ToZ;
                    return true;
                }
            }
            if(!Visible(n,local,peer))return false;
            if(peer.riding)
            {
                if(line.Code=="JB" && KandaScene.InRange(viewer))
                    yaw+=KandaScene.CarPoint(viewer,ref position,position.z).eulerAngles.y;
                else position.z+=viewer.TrainZ;
            }
            else
            {
                if(viewer.Hub!=null)position=viewer.Hub.Track(position);
                else if(viewer.Kanda!=null)position=viewer.Kanda.Local(position);
                else if(viewer.Central!=null)position=viewer.Central.Track(position);
                else if(viewer.West!=null)position=viewer.West.Track(position);
                yaw-=viewer.Transfer?.Bearing??0;
                position.z+=viewer.FromZ;
            }
            return true;
        }

        // Test the vertical gap only after conversion to a shared frame.
        // A train floor is always zero in carriage space, including B3 at
        // Ōtemachi. The two long transfer shafts have no intervening slab.
        static bool VoiceRange(TokyoNetwork n,Pose a,Pose b,Vector3 delta)
        {
            if(!(delta.sqrMagnitude<144))return false;
            if(Mathf.Abs(delta.y)<3)return true;
            if(a.riding || b.riding)return false;
            static bool CentralFlight(Vector3 p)=>p.z is >CentralWalk.Lower and <CentralWalk.Upper &&
                Mathf.Abs(p.x-CentralWalk.Axis)<=3.6f;
            static bool WestFlight(Vector3 p)=>p.z is >ShinjukuWalk.Lower and <ShinjukuWalk.Upper;
            return Central(n,a) && Central(n,b) && CentralFlight(a.feet) && CentralFlight(b.feet) ||
                West(n,a) && West(n,b) && WestFlight(a.feet) && WestFlight(b.feet);
        }

        public static bool Nearby(TokyoNetwork n,Pose a,Pose b,double now)
        {
            if(Akasaka(n,a) && Akasaka(n,b))
            {
                // Do not transmit through a solid platform slab. Neighbours on
                // the stairs may talk across the mid-flight coordinate change.
                Vector3 Point(Pose x)=>x.riding?x.feet+AkasakaWalk.Origin(Line(n,x).Code,x.direction):x.feet;
                bool Dwell(Pose x)=>!x.riding || now>=x.arrival && now-x.arrival<=31;
                if(a.riding && b.riding && SameTrain(a,b))return VoiceRange(n,a,b,a.feet-b.feet);
                if(!Dwell(a) || !Dwell(b))return false;
                return VoiceRange(n,a,b,Point(a)-Point(b));
            }
            if(!Visible(n,a,b))return false;
            if(a.riding==b.riding)return VoiceRange(n,a,b,a.feet-b.feet);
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
            else if(Central(n,rider))walker.feet=CentralWalk.RiderFrame(Line(n,rider),rider.direction,walker.feet);
            else if(West(n,rider))walker.feet=ShinjukuWalk.RiderFrame(Line(n,rider),rider.direction,walker.feet);
            return VoiceRange(n,rider,walker,rider.feet-walker.feet);
        }
    }

    public sealed partial class Journey
    {
        double railEpoch;
        public double RailTime=>Clock+railEpoch;

        partial void PrepareTokyoRide(bool hosting)
        {
            if(!InTokyo && SampleTrip.Pair && hosting)StartTicket(SampleTrip.Ticket);
            else if(!InTokyo)Visit(selected.Code,selected.Stops[start].Name,sign);
            // Preserve the current door state for a newly hosted journey.
            if(hosting && !Trip.Shared)
            {
                railEpoch=Trip.Line.Timetable.Offset(Trip.Index,Trip.Direction)+Trip.Time-Clock;
                if(Trip.Riding)Trip.AnchorRun(RailTime-Trip.Time);
                Trip.SyncTo(RailTime);
            }
        }

        internal bool MeetPassenger(Pose anchor,byte standingSpot=0)
        {
            double now=RailTime;
            if(!InTokyo || !TokyoPresence.Valid(Network1980,anchor,now))return false;
            var line=TokyoPresence.Line(Network1980,anchor);
            var t=new TokyoTrip(line,anchor.stop,anchor.direction);
            t.SyncTo(now);
            List<Pose> nearby=null;
            if(standingSpot==0 && (anchor.riding || t.Hub!=null))
                foreach(var peer in peers.Values)
                    if(peer.Seen && !peer.Blocked && peer.Pose.riding==anchor.riding &&
                        CompanionLink.Fresh(peer.SeenAt,Time.unscaledTime,true))
                        (nearby??=new List<Pose>(peers.Count)).Add(peer.Pose);
            if(anchor.riding)
            {
                // A pose may still be valid for display in the timetable's
                // grace interval when that train can no longer be joined.
                if(!t.Rendezvous(now,anchor.arrival) || !t.Riding)return false;
                if(!TokyoPresence.TryMeetAboard(t,anchor,nearby,standingSpot))return false;
            }
            else if(t.Transfer==null && !t.TryMeetPlatform(anchor) ||
                t.Hub!=null && !OtemachiWalk.TryMeet(t,anchor,nearby,standingSpot) ||
                t.Akasaka!=null && !t.Akasaka.Meet(anchor) ||
                t.Central!=null && !t.Central.Meet(anchor) ||
                t.Kanda!=null && !t.Kanda.Meet(anchor) ||
                t.West!=null && !ShinjukuWalk.TryMeet(t,anchor))return false;
            ClearTicket();
            Trip=t;walkingTour=false;
            OpenWindow();
            Show(Page.Ride);
            return true;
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
            return TokyoPresence.TryProject(Trip,p,out position,out yaw);
        }

        internal void RejectSeat(Pose rejected)
        {
            if(!online || !seatAttempt.Denied(Network1980,RailTime,LocalPose(),rejected))return;
            seatAttempt.Release();
            if(InTokyo)Trip.Use();
            else Rider.Unseat();
            Say("seatBusy");
        }
    }
}
