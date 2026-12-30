using UnityEngine;

namespace Shiosai
{
    // Seats on Tokyo benches are continuous positions in train metres. A
    // suggestion neither reserves space nor changes the host's conflict rules.
    public static class CompanionBench
    {
        public const float Spacing=.64f;
        internal const int Fits=3;

        public static bool SameCar(TokyoTrip trip,Pose friend,double now)
        {
            if(trip is not {Shared:true,Riding:true} || !friend.riding || friend.seat!=1)return false;
            var line=trip.Line;
            if(!TokyoPresence.Valid(line.Network,friend,now) ||
                line.Car(trip.Feet.z)!=line.Car(friend.feet.z))return false;
            var me=TokyoPresence.Describe(trip);
            return TokyoPresence.SameTrain(me,friend) ||
                TokyoPresence.AcrossArrival(line.Network,me,friend,now);
        }

        public static bool Together(TokyoTrip trip,Pose friend,double now)
        {
            if(!SameCar(trip,friend,now) || !trip.Seated || trip.Feet.x*friend.feet.x<=0)return false;
            float gap=Mathf.Abs(trip.Feet.z-friend.feet.z);
            // Two valid positions this close cannot span a doorway.
            return gap>=.54f && gap<=.85f;
        }

        // Called only with the current visible, consenting partner. Reuse
        // the host's door, car-end, regular-passenger and timetable checks.
        public static bool Candidate(TokyoTrip trip,Pose friend,double now,bool alternate,out Pose claim,int fit=0)
        {
            claim=default;
            // A continuous cushion can have a little less than a full place
            // between two passengers. Keep a margin over the 54 cm minimum
            // even at the ends of a long train where floats round differently.
            float spacing=fit switch {0=>Spacing,1=>.58f,2=>.55f,_=>0};
            if(spacing==0)return false;
            if(!SameCar(trip,friend,now) || trip.Seated)return false;
            var line=trip.Line;
            float direction=trip.Feet.z>=friend.feet.z?1:-1;
            float z=friend.feet.z+(alternate?-direction:direction)*spacing;
            if(line.Car(z)!=line.Car(friend.feet.z) || Mathf.Abs(z-line.DoorNear(z))<=1.22f)return false;
            var seat=TokyoPresence.Describe(trip);
            seat.feet=new Vector3(.988f*Mathf.Sign(friend.feet.x),0,z);
            seat.seat=1;
            if(!TokyoPresence.Valid(line.Network,seat,now))return false;
            claim=seat;
            return true;
        }

        public static bool WithinReach(TokyoTrip trip,Vector3 seat)=>
            trip.Prompt==Action.Sit && seat.x*trip.SeatSide>0 && Mathf.Abs(trip.Feet.z-seat.z)<=.34f;
    }

    public sealed partial class Journey
    {
        public bool SittingTogether=>InTokyo && Trip.Seated && CompanionVisible &&
            CompanionBench.Together(Trip,Partner.Pose,RailTime);

        // Consult only claims the rider can already see. The host still
        // arbitrates simultaneous attempts and seats hidden by a filter.
        bool VisibleSeatTaken(Pose claim,double now)
        {
            float time=Time.unscaledTime;
            foreach(var peer in peers.Values)
            {
                // Pair guidance expires first. A visible body still occupies
                // its cushion until the ordinary avatar timeout.
                if(!peer.Visible || peer.Blocked || !peer.Seen || peer.SeenAt>time ||
                    !CompanionLink.Fresh(peer.SeenAt,time,false))continue;
                if(TokyoPresence.Conflict(Trip.Line.Network,claim,peer.Pose,now))return true;
            }
            return false;
        }

        public bool NearbySeat(out Vector3 target)
        {
            target=default;
            if(!InTokyo || !Trip.Riding || Trip.Seated || !CompanionVisible)return false;
            var friend=Partner;
            double now=RailTime;
            // Prefer the original spacing on either side before trying a
            // closer fit. A moving observer or a different roster order must
            // never move a seated passenger or change a claim in flight.
            for(int fit=0;fit<CompanionBench.Fits;fit++)
            for(int side=0;side<2;side++)
            {
                if(!CompanionBench.Candidate(Trip,friend.Pose,now,side==1,out var claim,fit))continue;
                if(VisibleSeatTaken(claim,now))continue;
                target=claim.feet;
                return true;
            }
            return false;
        }

        // Resolve the actual destination before moving. An adjacent seat
        // can be clear even if the unadjusted position overlaps a rider.
        // The HUD and action key both query the latest received poses.
        public Action TokyoPrompt(out Vector3? beside)
        {
            beside=null;
            if(!InTokyo || Trip==null)return Action.None;
            var action=Trip.Prompt;
            if(action!=Action.Sit || !online || !Trip.Shared || peers.Count==0)return action;
            if(NearbySeat(out var seat) && CompanionBench.WithinReach(Trip,seat))
            {
                beside=seat;
                return Action.Sit;
            }
            var ordinary=TokyoPresence.Describe(Trip);
            ordinary.seat=1;
            ordinary.feet.x=.988f*Trip.SeatSide;
            return VisibleSeatTaken(ordinary,RailTime)?Action.None:Action.Sit;
        }

        public bool CanSitBeside=>TokyoPrompt(out var seat)==Action.Sit && seat.HasValue;

        public Action UseTokyoAction()
        {
            // A small adjustment along the cushion as the passenger sits.
            // Recalculate at input time. Leave, stand and ordinary sit retain
            // their normal interaction, including after a lost signal.
            if(TokyoPrompt(out var beside)==Action.None)
            {
                if(InTokyo && Trip?.Prompt==Action.Sit)Say("seatBusy");
                return Action.None;
            }
            var start=Trip.Feet;
            if(beside is Vector3 seat)Trip.Feet.z=seat.z;
            float yaw=Trip.Yaw,pitch=Trip.Pitch;
            var action=Trip.Use();
            if(action==Action.Sit && notice=="seatBusy")noticeUntil=0;
            if(action is Action.Board or Action.Leave)StartDoorStep(start,yaw,pitch);
            else if(action is Action.Sit or Action.Stand)StartBenchMotion(start,yaw);
            return action;
        }

        void SeatPointer(Vector3 target,float panelX,float panelBottom)
        {
            if((target-Trip.Feet).sqrMagnitude>25f)return;
            KandaScene.CarPoint(Trip,ref target,target.z);
            var point=View.WorldToViewportPoint(target+Vector3.up*.54f);
            if(point.z<.25f || point.x<.04f || point.x>.96f)return;
            float x=point.x*width,y=(1-point.y)*height;
            if(y<196 || y>height-(CompactHud?92:170) || y<433 && x<563 ||
                x>panelX-32 && y<panelBottom+44 || NameOverTicket(x,y-42))return;
            Box(x-17,y-41,34,32,Charcoal,.9f,6);
            Center("▼",x-16,y-42,32,32,21,Mint);
        }
    }
}
