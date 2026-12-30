using UnityEngine;
using static Shiosai.OtemachiPlan;

namespace Shiosai
{
    public sealed partial class Commuter
    {
        // Keep the direction in station metres. A viewer can change rail axes
        // or be on a moving train while looking at the very same walker.
        Vector3? lastSite;
        Vector3 uphill;
        float extreme,lookOffset;
        int direction;

        public void PoseTraveller(TokyoTrip trip,Vector3 position,float yaw,bool walking,bool wave)
        {
            var hub=trip.Riding?null:trip.Hub;
            PoseAtStation(position,yaw,trip.Seated,walking,wave,hub?.Position,hub?.Bearing??0);
        }

        public void PosePeer(TokyoNetwork network,Pose peer,Vector3 position,float yaw,Vector3? travel=null)
        {
            if(!initialized)
            {
                // The same passenger can enter view at very different world
                // positions. Keep their rest stance and step phase consistent.
                seed=(peer.id^(peer.id>>16))&4095;
                progress=Offset(seed);
                initialized=true;
            }
            bool hub=network!=null && !peer.riding && TokyoPresence.Hub(network,peer);
            PoseAtStation(position,yaw,peer.seat>=0,peer.walking,peer.wave,hub?peer.feet:null,peer.yaw-yaw,travel);
        }

        void PoseAtStation(Vector3 position,float yaw,bool seated,bool walking,bool wave,
                           Vector3? station,float bearing,Vector3? floorTravel=null)
        {
            var previous=lastSite;
            lastSite=station;
            if(!seated && station is Vector3 site && OtemachiWalk.TreadAt(site,ref position,
                out var axis,out float along,out float span,out float tread,out float rise))
            {
                float forward=Mathf.Atan2(axis.x,axis.z)*Mathf.Rad2Deg-bearing;
                var delta=site-previous.GetValueOrDefault(site);
                if(direction==0 || uphill!=axis || delta.sqrMagnitude>1)
                {
                    // First sighting may be halfway up a flight. Prefer observed
                    // motion over gaze, then hold stance while paused or strafing.
                    float moved=delta.sqrMagnitude<=1?Vector3.Dot(delta,axis):0;
                    direction=Mathf.Abs(moved)>.001f?(moved>0?1:-1):
                        Mathf.Abs(Mathf.DeltaAngle(forward,yaw))<=90?1:-1;
                    uphill=axis;
                    extreme=along;
                    lookOffset=0;
                }
                // Require 18 mm of actual reverse travel. Interpolated peers
                // and small yaw corrections shouldn't flip the supporting leg.
                float advance=(along-extreme)*direction;
                if(advance<-.018f){direction=-direction;extreme=along;lookOffset=0;}
                else if(advance>0)extreme=along;
                float travel=forward+(direction<0?180:0);
                float offset=Mathf.DeltaAngle(travel,yaw);
                if(Mathf.Abs(offset)>170 && Mathf.Abs(lookOffset)>150)
                    offset=Mathf.Sign(lookOffset)*Mathf.Abs(offset);
                lookOffset=offset;
                waving=Mathf.MoveTowards(waving,wave?1:0,Time.deltaTime*4.4f);
                StairPose(position,travel,Time.timeAsDouble,identity,direction>0?along:span-along,
                    tread,direction*rise,waving,offset,span);
                return;
            }
            direction=0;
            PoseOnFloor(position,yaw,seated,walking,wave,floorTravel??position-Body.position);
        }
    }

    public sealed partial class OtemachiWalk
    {
        // Mesh coordinates from OtemachiStructure.Stair and Underpass. A
        // network sample interpolated over a landing may miss the ramp by
        // a few centimetres. Never match a different floor at the same X,Z.
        internal static bool TreadAt(Vector3 site,ref Vector3 position,out Vector3 axis,out float along,
            out float span,out float tread,out float rise)
        {
            axis=default;
            along=span=tread=rise=0;
            if(Mathf.Abs(site.z)<SideRail && Mathf.Abs(site.y-HallHeight(2,site))<.045f)
            {
                // The first underpass nosing is half a step beyond the
                // continuous ramp foot. The last merges into the upper hall.
                float x=site.x-Crossing;
                float d=Mathf.Abs(x)-Landing-StepLength*.5f;
                if(d<=0)
                {
                    position.y+=-Drop-site.y;
                    return false;
                }
                if(d>0 && d<Risers*StepLength)
                {
                    axis=Vector3.right*Mathf.Sign(x);
                    along=d;
                    span=Risers*StepLength;
                    tread=StepLength;
                    rise=StepRise;
                    position.y+=-Drop+d*rise/tread-site.y;
                    return true;
                }
            }
            foreach(var f in Flights)
            {
                if(!f.Inside(site) || f.OnBelt(site) || !InLane(f,f.Across(site),0))continue;
                float d=f.Distance(site);
                if(d>=Span && d<=Run-Span)continue;
                float ramp=f.Bottom.y+Flight.Height(d);
                if(Mathf.Abs(ramp-site.y)>.045f)continue;
                axis=f.Forward;
                position.y+=ramp-site.y;
                along=d<Span?d:d-(Run-Span);
                span=Span;
                tread=Span/16;
                rise=Rise/32;
                return true;
            }
            return false;
        }
    }
}
