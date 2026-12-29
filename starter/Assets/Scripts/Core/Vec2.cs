using System;

namespace NightbayRedline.Core
{
    /// <summary>2D vector in world units. World x grows east, world y grows north.</summary>
    public struct Vec2
    {
        public float X;
        public float Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public static Vec2 Zero { get { return new Vec2(0f, 0f); } }

        public static Vec2 operator +(Vec2 a, Vec2 b) { return new Vec2(a.X + b.X, a.Y + b.Y); }
        public static Vec2 operator -(Vec2 a, Vec2 b) { return new Vec2(a.X - b.X, a.Y - b.Y); }
        public static Vec2 operator *(Vec2 a, float s) { return new Vec2(a.X * s, a.Y * s); }
        public static Vec2 operator *(float s, Vec2 a) { return new Vec2(a.X * s, a.Y * s); }
        public static Vec2 operator /(Vec2 a, float s) { return new Vec2(a.X / s, a.Y / s); }

        public float LengthSquared { get { return X * X + Y * Y; } }
        public float Length { get { return (float)Math.Sqrt(X * X + Y * Y); } }

        public Vec2 Normalized
        {
            get
            {
                float len = Length;
                if (len < 1e-6f) return new Vec2(0f, 0f);
                return new Vec2(X / len, Y / len);
            }
        }

        public static float Dot(Vec2 a, Vec2 b) { return a.X * b.X + a.Y * b.Y; }
        public static float Cross(Vec2 a, Vec2 b) { return a.X * b.Y - a.Y * b.X; }
        public static float Distance(Vec2 a, Vec2 b) { return (a - b).Length; }

        public static Vec2 Lerp(Vec2 a, Vec2 b, float t)
        {
            return new Vec2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }

        public static Vec2 FromAngle(float radians)
        {
            return new Vec2((float)Math.Cos(radians), (float)Math.Sin(radians));
        }

        /// <summary>Right-hand normal of a unit tangent with y-up coordinates.</summary>
        public static Vec2 RightNormal(Vec2 tangent)
        {
            return new Vec2(tangent.Y, -tangent.X);
        }
    }
}
