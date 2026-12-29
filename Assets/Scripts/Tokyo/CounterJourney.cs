using UnityEngine;

namespace Shiosai
{
    // Optional paper fare, local to a single passenger even on a shared train.
    // The ticket changes hands at the window. A stamp requires a continuous
    // trip, an actual gate crossing and a completed leg in the right direction.
    public sealed class CounterJourney
    {
        public enum Step { Window, Issued, Clipped, Aboard, Tokyo, Stamped, Ended }
        public Step Phase {get;private set;}
        readonly TokyoTrip trip;
        Vector3 previous;


        public CounterJourney(TokyoTrip trip){this.trip=trip;}
        public bool AtWindow
        {
            get
            {
                if(trip.Riding || trip.Hub==null || Phase!=Step.Window)return false;
                var p=trip.Hub.Position;
                return p.y==OtemachiPlan.Rise && p.z is >195.65f and <197.35f && Mathf.Abs(p.x-212)<.95f &&
                    Mathf.Abs(Mathf.DeltaAngle(0,trip.Yaw+trip.Hub.Bearing))<62;
            }
        }

        public bool Collect()
        {
            if(!AtWindow)return false;
            previous=trip.Hub.Position;
            Phase=Step.Issued;
            return true;
        }

        public bool AtPlatform=>!trip.Riding && trip.Hub is {OnPlatform:true} &&
            trip.Line.Code=="M" && trip.Direction==1;

        static bool Entered(Vector3 a,Vector3 b)
        {
            var barrier=OtemachiPlan.TokyoGate;
            if(a.z>=barrier.z || b.z<barrier.z || (a-b).sqrMagnitude>1f)return false;
            var point=Vector3.Lerp(a,b,(barrier.z-a.z)/(b.z-a.z));
            float lane=Mathf.Abs(point.x-barrier.x);
            return Mathf.Abs(point.y-barrier.y)<.01f && lane<2*1.21f &&
                Mathf.Abs(lane-Mathf.Round(lane/1.21f)*1.21f)>.16f;
        }

        public Step Observe()
        {
            if(Phase is Step.Window or Step.Ended or Step.Stamped)return Phase;
            bool correct=trip.Line.Code=="M" && trip.Direction==1;
            if(!trip.Riding)
            {
                if(Phase==Step.Tokyo)
                    return Phase=correct && trip.Stop.Name=="東京" && trip.Journeys==1?Step.Stamped:Step.Ended;
                if(trip.Hub==null)return Phase=Step.Ended;
                if(Phase==Step.Aboard)Phase=Step.Clipped; // Stepped back through the open door.
                var next=trip.Hub.Position;
                if(Phase==Step.Issued && Entered(previous,next))Phase=Step.Clipped;
                previous=next;
                return Phase;
            }
            if(!correct || Phase==Step.Issued)return Phase=Step.Ended;
            if(trip.Journeys==0 && trip.Stop.Name=="大手町")return Phase=Step.Aboard;
            if(Phase is Step.Aboard or Step.Tokyo && trip.Journeys==1 && trip.Stop.Name=="東京" && !trip.Moving)
                return Phase=Step.Tokyo;
            return Phase=Step.Ended;
        }
    }
}
