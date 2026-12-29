using System;

namespace NightbayRedline.Core
{
    /// <summary>Small, allocation-free math helpers shared by the simulation and the renderer.</summary>
    public static class MathUtil
    {
        public const float Pi = 3.14159265358979f;
        public const float TwoPi = 6.28318530717959f;

        public static float Clamp(float v, float min, float max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        public static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }

        public static float WrapAngle(float radians)
        {
            while (radians > Pi) radians -= TwoPi;
            while (radians < -Pi) radians += TwoPi;
            return radians;
        }

        public static float Sqrt(float v)
        {
            if (v <= 0f) return 0f;
            return (float)Math.Sqrt(v);
        }

        public static float Sin(float radians) { return (float)Math.Sin(radians); }
        public static float Cos(float radians) { return (float)Math.Cos(radians); }
        public static float Atan2(float y, float x) { return (float)Math.Atan2(y, x); }
        public static float Abs(float v) { return v < 0f ? -v : v; }
        public static float Min(float a, float b) { return a < b ? a : b; }
        public static float Max(float a, float b) { return a > b ? a : b; }
        public static int MinInt(int a, int b) { return a < b ? a : b; }
        public static int MaxInt(int a, int b) { return a > b ? a : b; }
    }
}
