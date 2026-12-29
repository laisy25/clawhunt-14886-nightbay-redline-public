using System;

namespace NightbayRedline.Core
{
    /// <summary>Mutable state of one car. All gameplay state lives here; no UnityEngine types.</summary>
    public sealed class Car
    {
        public int Index;
        public string Name;
        public int AiProfileIndex; // -1 for the human player car

        public Vec2 Pos;
        public float Heading;      // radians, 0 = +x
        public float VLong;        // world velocity projected on the forward axis
        public float VLat;         // world velocity projected on the right axis
        public float Steer;        // smoothed steering input (-1..1)
        public float Nitro;        // 0..100
        public float NitroUsed;    // cumulative drain for telemetry/tests
        public bool Drifting;
        public bool HandbrakeActive;

        public float S;            // distance along the circuit
        public float Lateral;      // positive to the right of the centreline
        public float Curvature;
        public SurfaceKind Surface;
        public bool OffTrack;
        public bool WrongWay;
        public int WrongWayTicks;

        public int Lap;            // valid completed laps
        public int GatesCrossed;   // 0..18; 18 means the finish line is the next gate
        public float DistanceToNextGate;
        public int LapStartTick;
        public float LastLap;
        public float BestLap;

        public bool Finished;
        public float FinishTime;
        public int FinishPlace;    // 1-based finish order, 0 while not finished
        public int Position;       // 1-based live position

        public int WallHits;
        public int CarHits;

        public float Speed
        {
            get { return (float)Math.Sqrt(VLong * VLong + VLat * VLat); }
        }

        public Vec2 Forward
        {
            get { return Vec2.FromAngle(Heading); }
        }

        public Vec2 Right
        {
            get { Vec2 f = Vec2.FromAngle(Heading); return new Vec2(f.Y, -f.X); }
        }
    }
}
