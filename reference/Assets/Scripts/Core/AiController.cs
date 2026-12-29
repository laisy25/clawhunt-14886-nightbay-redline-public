using System;

namespace NightbayRedline.Core
{
    /// <summary>
    /// Look-ahead racer controller. It drives the same CarPhysics as the player and never
    /// teleports; the three AI profiles differ only in their target speed and look-ahead.
    /// </summary>
    public static class AiController
    {
        private const float CornerSafety = 0.94f;
        private const float BrakeBudget = 260f;

        /// <summary>
        /// Highest speed at which the car's speed-sensitive steering can still follow a circle
        /// of the supplied radius. Derived from the same MaxSteerAt() used by the physics.
        /// </summary>
        public static float SteerLimitedSpeed(float radius)
        {
            if (radius < 1f) radius = 1f;
            float need = MathUtil.Atan2(CarPhysics.Wheelbase, radius);
            if (need <= CarPhysics.MaxSteerHigh) return CarPhysics.MaxSpeed;
            if (need >= CarPhysics.MaxSteerLow) return 0f;
            float v = CarPhysics.SteerFullSpeed * (CarPhysics.MaxSteerLow - need) / (CarPhysics.MaxSteerLow - CarPhysics.MaxSteerHigh);
            return MathUtil.Clamp(v, 0f, CarPhysics.MaxSpeed);
        }

        public static float[] BuildSpeedLimits(Track track, AiProfile profile)
        {
            float[] limits = new float[track.Count];
            for (int i = 0; i < track.Count; i++)
            {
                float k = MathUtil.Abs(track.GetCurvature(i));
                float radius = 1f / MathUtil.Max(k, 1e-4f);
                float byGrip = MathUtil.Sqrt(profile.LatAccel * radius) * CornerSafety;
                float bySteer = SteerLimitedSpeed(radius) * CornerSafety;
                float lim = MathUtil.Min(profile.TopSpeed, MathUtil.Min(byGrip, bySteer));
                if (lim < 38f) lim = 38f;
                limits[i] = lim;
            }
            return limits;
        }

        public static CarInput Compute(Car car, RaceSim sim, AiProfile profile, float[] limits)
        {
            Track track = sim.Track;
            int n = track.Count;
            float ds = track.Spacing;
            float s = car.S;
            float speed = car.Speed;

            float lane = profile.LaneOffset;
            bool brakeHard = false;

            if (profile.AvoidCars)
            {
                Vec2 fwd = car.Forward;
                Vec2 right = car.Right;
                for (int i = 0; i < sim.Cars.Length; i++)
                {
                    Car other = sim.Cars[i];
                    if (other.Index == car.Index) continue;
                    Vec2 rel = other.Pos - car.Pos;
                    float ahead = Vec2.Dot(rel, fwd);
                    float side = Vec2.Dot(rel, right);
                    if (ahead > -2f && ahead < 72f && MathUtil.Abs(side) < 25f)
                    {
                        lane += side >= 0f ? -17f : 17f;
                        if (ahead < 28f && MathUtil.Abs(side) < 15f)
                        {
                            brakeHard = true;
                        }
                    }
                }
                lane = MathUtil.Clamp(lane, -(Track.HalfWidth - 14f), Track.HalfWidth - 14f);
            }

            Vec2 targetPos;
            Vec2 ct;
            Vec2 cn;
            track.PointAt(s + profile.Lookahead, out targetPos, out ct, out cn);
            targetPos = targetPos + cn * lane;

            Vec2 toTarget = targetPos - car.Pos;
            float targetHeading = MathUtil.Atan2(toTarget.Y, toTarget.X);
            float diff = MathUtil.WrapAngle(targetHeading - car.Heading);
            float steer = MathUtil.Clamp(-diff * profile.SteerGain, -1f, 1f);

            // Speed envelope: the lowest feasible limit in the braking horizon.
            float target = profile.TopSpeed;
            float horizon = profile.SpeedHorizon;
            int idx = (int)(s / ds);
            if (idx < 0) idx = 0;
            int blocks = (int)(horizon / ds);
            for (int d = 0; d <= blocks; d++)
            {
                int j = (idx + d) % n;
                float dist = d * ds;
                float lim = limits[j];
                float vAllowed = MathUtil.Sqrt(lim * lim + 2f * BrakeBudget * dist);
                if (vAllowed < target) target = vAllowed;
            }
            if (brakeHard) target = MathUtil.Min(target, 26f);
            if (target < 26f) target = 26f;

            bool nitro = false;
            if (profile.UseNitro && car.Nitro > 18f && speed > 85f && MathUtil.Abs(diff) < 0.30f)
            {
                float aheadCurv = MathUtil.Abs(track.CurvatureAt(s + 45f));
                float farCurv = MathUtil.Abs(track.CurvatureAt(s + 110f));
                if (aheadCurv < 0.003f && farCurv < 0.004f) nitro = true;
            }

            float effectiveTarget = nitro ? target * CarPhysics.NitroSpeedFactor : target;
            float throttle;
            if (speed > effectiveTarget + 5f) throttle = -1f;
            else if (speed > effectiveTarget + 1f) throttle = -0.4f;
            else throttle = 1f;

            if (MathUtil.Abs(diff) > 1.1f) throttle = MathUtil.Min(throttle, 0.35f);

            return new CarInput(throttle, steer, false, nitro);
        }
    }
}
