using System;
using UnityEngine;

namespace Shiosai
{
    public enum Service { Local, Rapid, Express }

    // All distances are metres. Evaluate the same absolute schedule on each peer.
    public static class Line
    {
        public static readonly float[] Stops = { 0, 660, 1420 };
        public static readonly string[] Names = { "Asanagi", "Kawamori", "Akanehama" };
        public static readonly string[] Kanji = { "朝凪", "川森", "茜浜" };
        public static readonly float[] Doors = { -6.4f, 0, 6.4f };
        public static readonly string[] Services = { "local", "rapid", "express" };
        public static readonly Leg[] Legs = {
            new(0,1), new(1,2), new(2,1), new(1,0),
            new(0,2,Service.Rapid), new(2,1), new(1,0),
            new(0,2,Service.Express), new(2,0,Service.Express)
        };
        public static readonly double Period;
        static Line()
        {
            foreach (var leg in Legs) Period += leg.Duration;
        }

        public readonly struct Leg
        {
            public readonly int From, To;
            public readonly Service Kind;
            public readonly float Dwell, Run, Peak, Ramp;
            public float Duration => Dwell + Run;
            public Leg(int from, int to, Service kind = Service.Local)
            {
                From = from;
                To = to;
                Kind = kind;
                Dwell = from == 1 ? 23 : 42;
                Peak = kind == Service.Local ? 19 : kind == Service.Rapid ? 24 : 29;
                // A raised cosine ramp keeps acceleration continuous at both ends.
                Ramp = Peak * 1.38f;
                Run = Mathf.Abs(Stops[to] - Stops[from]) / Peak + Ramp;
            }

            public float Distance(float t)
            {
                if (t >= Run) return Mathf.Abs(Stops[To] - Stops[From]);
                if (t > Run - Ramp) return Mathf.Abs(Stops[To] - Stops[From]) - Distance(Run - t);
                if (t >= Ramp) return Peak * (t - Ramp * .5f);
                return Peak * .5f * (t - Ramp / Mathf.PI * Mathf.Sin(Mathf.PI * t / Ramp));
            }
        }

        public readonly struct State
        {
            public readonly int Index;
            public readonly float Time, Z, Speed, Door;
            public Leg Trip => Legs[Index];
            public int Station => Stopped ? Trip.From : -1;
            public bool Stopped => Time < Trip.Dwell;
            public float Remaining => (Stopped ? Trip.Dwell : Trip.Duration) - Time;
            public bool CanBoard => Door > .97f && Remaining > 2.5f;

            public State(int index, float time)
            {
                Index = index;
                Time = time;
                var leg = Legs[index];
                float t = Mathf.Max(0, time - leg.Dwell);
                float fraction = Mathf.Clamp01(Mathf.Min(t, leg.Run - t) / leg.Ramp);
                Speed = leg.Peak * .5f * (1 - Mathf.Cos(Mathf.PI * fraction));
                Z = Stops[leg.From] + Math.Sign(leg.To - leg.From) * leg.Distance(t);
                Door = Mathf.SmoothStep(0, 1, Mathf.Min(time - .6f, leg.Dwell - time - 1) / 1.5f);
            }
        }

        public static State At(double clock)
        {
            double t = Math.Max(0,clock) % Period;
            for (int i = 0; i < Legs.Length; i++)
            {
                if (t < Legs[i].Duration) return new State(i, (float)t);
                t -= Legs[i].Duration;
            }
            return new State(0, 0);
        }

        public static float NextTrain(double clock, int station, out int index)
        {
            var state = At(clock);
            index = state.Index;
            if (state.Station == station && state.Remaining > 2.5f) return 0;
            float wait = state.Trip.Duration - state.Time;
            index = (index + 1) % Legs.Length;
            while (Legs[index].From != station)
            {
                wait += Legs[index].Duration;
                index = (index + 1) % Legs.Length;
            }
            return wait;
        }

        public static Vector3 Seat(int id) =>
            new((id % 2 == 0 ? -1 : 1) * 1.03f, 0, (id < 12 ? -3.2f : 3.2f) + ((id / 2) % 6 - 2.5f) * .69f);
        public static bool Reserved(int id) => id == 1 || id == 8 || id == 18 || id == 21;
        public static float NearestDoor(float z) => Mathf.Clamp(Mathf.Round(z/6.4f), -1, 1) * 6.4f;
    }
}
