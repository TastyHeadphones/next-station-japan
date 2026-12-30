using System;
using UnityEngine;

namespace Shiosai
{
    public enum Action { None, Buy, Enter, Exit, Board, Leave, Sit, Stand, Stamp }
    public sealed class Passenger
    {
        public int Station, Seat = -1, Origin = -1;
        public bool Ticket, Inside, Riding;
        public Vector3 Feet = new(-16.35f, 0, -.75f);
        public float Yaw = 129, Pitch = 9;
        public int Stamps, Journeys, Credits = 2000;
        // Both the local passport and the original eight-byte Steam record
        // have the same limits. A real trip at the maximum must remain savable.
        const int MaximumJourneys=100000000;
        internal static bool ValidStamps(int bits)=>bits is >=0 and <=7;
        internal static bool ValidJourneys(int count)=>count is >=0 and <=MaximumJourneys;
        internal void CompleteJourney()
        {
            if(Journeys<MaximumJourneys)Journeys++;
        }
        public const int Fare = 420;
        public const float Gate = -9.5f;
        public static readonly Vector3 Machine = new(-14.5f, 0, -3.1f);
        public static readonly Vector3 Stand = new(-6.6f, 0, 8);
        public Vector3 World(Line.State state) => Feet + Vector3.forward * (Riding ? state.Z : Line.Stops[Station]);
        public Vector3 Eye => Vector3.up * (Seat >= 0 ? 1.17f : 1.61f);
        public Func<int, bool> Occupied = _ => false;
        public bool Stamped => (Stamps & (1 << Station)) != 0;

        int NearestSeat()
        {
            int result = -1;
            float best = 1.86f;
            for (int i = 0; i < 24; i++)
            {
                if (Line.Reserved(i) || Occupied(i)) continue;
                var delta = Line.Seat(i) - Feet;
                float score = delta.magnitude - .3f * Vector3.Dot(delta, Quaternion.Euler(0,Yaw,0)*Vector3.forward);
                if (score < best) { best = score; result = i; }
            }
            return result;
        }

        public Action Prompt(Line.State state)
        {
            if (Seat >= 0) return Action.Stand;
            bool atDoor = Mathf.Abs(Feet.z - Line.NearestDoor(Feet.z)) < 1.3f;
            if (Riding)
            {
                if (state.CanBoard && atDoor && Feet.x < .62f) return Action.Leave;
                if (Mathf.Abs(Feet.z-Line.NearestDoor(Feet.z))<.78f) return Action.None;
                return NearestSeat() >= 0 ? Action.Sit : Action.None;
            }
            if (!Ticket && Vector3.Distance(Feet, Machine) < 3.45f) return Action.Buy;
            if (Mathf.Abs(Feet.x - Gate) < 2.65f && Mathf.Abs(Feet.z) < 2)
                return Inside ? Action.Exit : Ticket ? Action.Enter : Action.None;
            if (Inside && !Stamped && Vector3.Distance(Feet, Stand) < 1.9f) return Action.Stamp;
            if (Inside && Feet.x > -4.25f && state.Station == Station && state.CanBoard && atDoor) return Action.Board;
            return Action.None;
        }

        public Action Use(Line.State state)
        {
            var action = Prompt(state);
            switch (action)
            {
                case Action.Buy:
                    Ticket = true;
                    Credits -= Fare;
                    Yaw = 84; Pitch = 3;
                    break;
                case Action.Enter:
                    Inside = true;
                    Feet = new(-7.85f,0,0);
                    Yaw = 90; Pitch = 1;
                    break;
                case Action.Exit:
                    Inside = false;
                    Feet = new(-11.2f,0,0);
                    Yaw = -90;
                    break;
                case Action.Board:
                    Riding = true;
                    Origin = Station;
                    Feet = new(-.25f,0,Line.NearestDoor(Feet.z));
                    Yaw = Feet.z > 1 ? 175 : 5; Pitch = 4;
                    break;
                case Action.Leave:
                    Station = state.Station;
                    Riding = false;
                    if (Origin != Station) CompleteJourney();
                    Feet = new(-2.65f,0,Line.NearestDoor(Feet.z));
                    Yaw = -90; Pitch = 2;
                    break;
                case Action.Sit:
                    Seat = NearestSeat();
                    Feet = Line.Seat(Seat);
                    Yaw = Feet.x > 0 ? -90 : 90; Pitch = 0;
                    break;
                case Action.Stand: Unseat(); break;
                case Action.Stamp: Stamps |= 1 << Station; break;
            }
            return action;
        }

        public void Unseat() { Seat = -1; Feet.x = 0; }

        // The carriage uses its own frame of reference. The platform edge remains
        // impassable even during a dropped frame or a last-moment door closure.
        public void Walk(Vector2 input, float distance, Line.State state)
        {
            if (Seat >= 0) return;
            var delta = Quaternion.Euler(0,Yaw,0) * new Vector3(input.x,0,input.y) * distance;
            var p = Feet + delta;
            if (Riding)
            {
                if (p.x < -1.12f && Prompt(state) == Action.Leave) { Use(state); return; }
                p.z = Mathf.Clamp(p.z,-8.43f,8.43f);
                float limit = Mathf.Abs(p.z - Line.NearestDoor(p.z)) < .82f ? 1.13f : .54f;
                p.x = Mathf.Clamp(p.x,-limit,limit);
            }
            else if (Inside)
            {
                if (p.x > -1.93f && Prompt(state) == Action.Board) { Use(state); return; }
                p.x = Mathf.Clamp(p.x, -8.74f,-1.93f);
                p.z = Mathf.Clamp(p.z,-23.9f,23.9f);
                Avoid(ref p,Stand.x,Stand.z,.63f,.65f);
                for (int i = -3; i < 3; i++)
                    Avoid(ref p,-5.65f,i * 6+3,.4f,.42f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Avoid(ref p,-7.3f,side*12,.72f,2.1f);
                    Avoid(ref p,-7.45f,side*17,.8f,1.54f);
                }
            }
            else
            {
                p.x = Mathf.Clamp(p.x,-28.5f,-10.68f);
                p.z = Mathf.Clamp(p.z,-8.32f,8.32f);
                Avoid(ref p,Machine.x,Machine.z,2.44f,.77f);
                Avoid(ref p,-13.5f,6,2.5f,1);
                for(int s=-1;s<=1;s+=2)
                {
                    Avoid(ref p,-21.08f,4.13f*s,.49f,.49f);
                    Avoid(ref p,-26,7.89f*s,1.96f,.92f);
                }
            }
            Feet = p;
        }

        void Avoid(ref Vector3 p, float x, float z, float dx, float dz)
        {
            if (Mathf.Abs(p.x-x) >= dx || Mathf.Abs(p.z-z) >= dz) return;
            if (Mathf.Abs(Feet.x-x) >= dx) p.x = Feet.x;
            else p.z = Feet.z;
        }
    }
}
