using System;

namespace NightbayRedline.Core
{
    public enum RaceState
    {
        Menu = 0,
        Countdown = 1,
        Racing = 2,
        Paused = 3,
        Finished = 4
    }

    public enum SurfaceKind
    {
        Road = 0,
        Kerb = 1,
        Grass = 2
    }

    /// <summary>Driver input in the same channel used by the human and by the AI.</summary>
    public struct CarInput
    {
        public float Throttle;   // -1 brake/reverse, 0 coast, +1 throttle
        public float Steer;      // -1 left, +1 right
        public bool Handbrake;
        public bool Nitro;

        public CarInput(float throttle, float steer, bool handbrake, bool nitro)
        {
            Throttle = throttle;
            Steer = steer;
            Handbrake = handbrake;
            Nitro = nitro;
        }

        public static CarInput Neutral
        {
            get { return new CarInput(0f, 0f, false, false); }
        }
    }

    /// <summary>AI tuning values. All AI cars use exactly the same physics as the player.</summary>
    public sealed class AiProfile
    {
        public string Name;
        public float Lookahead;
        public float LatAccel;
        public float TopSpeed;
        public float SteerGain;
        public float LaneOffset;
        public bool UseNitro;
        public bool AvoidCars;
        public float SpeedHorizon;

        public AiProfile(string name, float lookahead, float latAccel, float topSpeed, float steerGain, float laneOffset, bool useNitro, bool avoidCars, float speedHorizon)
        {
            Name = name;
            Lookahead = lookahead;
            LatAccel = latAccel;
            TopSpeed = topSpeed;
            SteerGain = steerGain;
            LaneOffset = laneOffset;
            UseNitro = useNitro;
            AvoidCars = avoidCars;
            SpeedHorizon = speedHorizon;
        }
    }
}
