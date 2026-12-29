using System;

namespace NightbayRedline.Core
{
    /// <summary>
    /// Deterministic 60 Hz arcade car model. No UnityEngine, no randomness, no wall clock.
    /// Steering is deliberately speed sensitive; handbrake lowers lateral grip and raises yaw
    /// authority so the same car can be drifted through the tight left complex.
    /// </summary>
    public static class CarPhysics
    {
        public const float FixedDt = 1f / 60f;
        public const float Wheelbase = 17f;
        public const float MaxSpeed = 260f;
        public const float ReverseMax = 78f;
        public const float MaxSteerLow = 0.55f;
        public const float MaxSteerHigh = 0.085f;
        public const float SteerFullSpeed = 240f;
        public const float SteerRate = 6f;
        public const float EngineAccel = 165f;
        public const float BrakeDecel = 340f;
        public const float ReverseAccel = 90f;
        public const float RollingDecel = 12f;
        public const float Drag = 0.12f;
        public const float LateralGrip = 9.5f;
        public const float HandbrakeGripFactor = 0.28f;
        public const float HandbrakeYawFactor = 1.35f;
        public const float HandbrakeDecel = 55f;
        public const float NitroDrain = 22f;
        public const float NitroSpeedFactor = 1.18f;
        public const float NitroAccelFactor = 1.5f;
        public const float DriftMinLateral = 12f;
        public const float DriftMinSpeed = 45f;
        public const float DriftChargeRate = 20f;
        public const float MaxYawRate = 2.6f;

        public static float MaxSteerAt(float speed)
        {
            return MathUtil.Lerp(MaxSteerLow, MaxSteerHigh, MathUtil.Clamp01(speed / SteerFullSpeed));
        }

        public static void Step(Car car, CarInput input, float surfaceGrip, float surfaceSpeed, float dt)
        {
            float throttle = MathUtil.Clamp(input.Throttle, -1f, 1f);
            float steerInput = MathUtil.Clamp(input.Steer, -1f, 1f);
            car.Steer = MathUtil.MoveTowards(car.Steer, steerInput, SteerRate * dt);

            float speed = car.Speed;
            float maxSteer = MaxSteerAt(speed);
            float steerAngle = car.Steer * maxSteer;

            float yawRate = 0f;
            if (car.VLong > 1f || car.VLong < -1f)
            {
                yawRate = -(car.VLong / Wheelbase) * (float)Math.Tan(steerAngle);
            }
            if (input.Handbrake) yawRate *= HandbrakeYawFactor;
            yawRate = MathUtil.Clamp(yawRate, -MaxYawRate, MaxYawRate);

            // Rotate the chassis but keep the world velocity: the difference becomes slip.
            Vec2 fwd = Vec2.FromAngle(car.Heading);
            Vec2 right = new Vec2(fwd.Y, -fwd.X);
            Vec2 worldVel = fwd * car.VLong + right * car.VLat;
            car.Heading = MathUtil.WrapAngle(car.Heading + yawRate * dt);
            fwd = Vec2.FromAngle(car.Heading);
            right = new Vec2(fwd.Y, -fwd.X);
            car.VLong = Vec2.Dot(worldVel, fwd);
            car.VLat = Vec2.Dot(worldVel, right);

            bool nitroActive = input.Nitro && throttle > 0.001f && car.Nitro > 0.01f && car.VLong > 5f;
            float speedCap = MaxSpeed * surfaceSpeed * (nitroActive ? NitroSpeedFactor : 1f);
            float engineFactor = 0.35f + 0.65f * surfaceGrip;

            if (throttle > 0.001f)
            {
                if (car.VLong < -1f)
                {
                    car.VLong = MathUtil.MoveTowards(car.VLong, 0f, BrakeDecel * throttle * dt);
                }
                else
                {
                    car.VLong += throttle * EngineAccel * engineFactor * (nitroActive ? NitroAccelFactor : 1f) * dt;
                }
            }
            else if (throttle < -0.001f)
            {
                if (car.VLong > 1f)
                {
                    car.VLong = MathUtil.MoveTowards(car.VLong, 0f, BrakeDecel * (-throttle) * dt);
                }
                else
                {
                    car.VLong = MathUtil.MoveTowards(car.VLong, -ReverseMax, ReverseAccel * (-throttle) * dt);
                }
            }
            else
            {
                car.VLong = MathUtil.MoveTowards(car.VLong, 0f, RollingDecel * dt);
            }

            car.VLong -= car.VLong * Drag * dt;
            if (input.Handbrake)
            {
                car.VLong = MathUtil.MoveTowards(car.VLong, 0f, HandbrakeDecel * dt);
            }
            if (nitroActive)
            {
                float drain = NitroDrain * dt;
                if (drain > car.Nitro) drain = car.Nitro;
                car.Nitro -= drain;
                car.NitroUsed += drain;
                if (car.Nitro < 0f) car.Nitro = 0f;
            }
            if (car.VLong > speedCap) car.VLong = speedCap;
            if (car.VLong < -ReverseMax) car.VLong = -ReverseMax;

            float grip = LateralGrip * surfaceGrip;
            if (input.Handbrake) grip *= HandbrakeGripFactor;
            car.VLat *= (float)Math.Exp(-grip * dt);

            float absLat = MathUtil.Abs(car.VLat);
            bool drifting = absLat > DriftMinLateral && speed > DriftMinSpeed;
            car.Drifting = drifting;
            if (drifting)
            {
                car.Nitro = MathUtil.Min(100f, car.Nitro + DriftChargeRate * MathUtil.Clamp01(absLat / 40f) * dt);
            }
            car.Nitro = MathUtil.Clamp(car.Nitro, 0f, 100f);
            car.HandbrakeActive = input.Handbrake;

            fwd = Vec2.FromAngle(car.Heading);
            right = new Vec2(fwd.Y, -fwd.X);
            car.Pos = car.Pos + (fwd * car.VLong + right * car.VLat) * dt;
        }
    }
}
