using System;

namespace NightbayRedline.Core
{
    /// <summary>
    /// Bakes the whole circuit into one RGBA buffer. One pass over the 600 centerline segments
    /// is cheap enough to run at startup, and keeping it in Core makes it testable without Unity.
    /// </summary>
    public static class MapRaster
    {
        public static readonly Rgba Background = new Rgba(17, 31, 24, 255);
        public static readonly Rgba Road = new Rgba(42, 46, 54, 255);
        public static readonly Rgba KerbRed = new Rgba(196, 62, 54, 255);
        public static readonly Rgba KerbWhite = new Rgba(224, 224, 220, 255);
        public static readonly Rgba Wall = new Rgba(122, 132, 142, 255);
        public static readonly Rgba Lane = new Rgba(196, 196, 152, 255);
        public static readonly Rgba StartLine = new Rgba(240, 240, 240, 255);
        public static readonly Rgba StartDark = new Rgba(20, 20, 24, 255);
        public static readonly Rgba Checkpoint = new Rgba(80, 190, 230, 255);

        public static Rgba[] Render(Track track, int width, int height)
        {
            Rgba[] buf = new Rgba[width * height];
            for (int i = 0; i < buf.Length; i++) buf[i] = Background;

            float sx = (float)width / Track.WorldWidth;
            float sy = (float)height / Track.WorldHeight;
            float sw = (sx + sy) * 0.5f;
            float roadR = Track.HalfWidth * sw;
            float kerbR = (Track.HalfWidth + Track.ShoulderWidth) * sw;
            float wallR = Track.WallOffset * sw;

            int n = track.Count;
            // Fill the corridor union from the outside in. Each pass paints a filled capsule
            // around every segment; later passes overwrite the inner discs. This paints the
            // distance bands correctly (a per-segment ring would leave rings inside the road,
            // because points can be at the ring radius measured from a different segment).
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float ax = track.GetX(i) * sx;
                float ay = track.GetY(i) * sy;
                float bx = track.GetX(j) * sx;
                float by = track.GetY(j) * sy;
                PaintBand(buf, width, height, ax, ay, bx, by, 0f, wallR, Wall);
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float ax = track.GetX(i) * sx;
                float ay = track.GetY(i) * sy;
                float bx = track.GetX(j) * sx;
                float by = track.GetY(j) * sy;
                PaintBand(buf, width, height, ax, ay, bx, by, 0f, wallR - 1.8f * sw, Background);
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float ax = track.GetX(i) * sx;
                float ay = track.GetY(i) * sy;
                float bx = track.GetX(j) * sx;
                float by = track.GetY(j) * sy;
                Rgba kerb = (i / 8) % 2 == 0 ? KerbRed : KerbWhite;
                PaintBand(buf, width, height, ax, ay, bx, by, 0f, kerbR, kerb);
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float ax = track.GetX(i) * sx;
                float ay = track.GetY(i) * sy;
                float bx = track.GetX(j) * sx;
                float by = track.GetY(j) * sy;
                PaintBand(buf, width, height, ax, ay, bx, by, 0f, roadR, Road);
            }
            // Dashed centre line on every other group of 8 segments.
            for (int i = 0; i < n; i++)
            {
                if ((i / 8) % 2 != 0) continue;
                int j = (i + 1) % n;
                float ax = track.GetX(i) * sx;
                float ay = track.GetY(i) * sy;
                float bx = track.GetX(j) * sx;
                float by = track.GetY(j) * sy;
                PaintBand(buf, width, height, ax, ay, bx, by, 0f, 0.9f * sw, Lane);
            }
            // Start/finish line, drawn as alternating blocks.
            DrawGate(buf, width, height, track, 18, sx, sy, sw, roadR + 2f * sw, true);
            // 18 checkpoint gates.
            for (int g = 0; g < Track.CheckpointCount; g++)
            {
                DrawGate(buf, width, height, track, g, sx, sy, sw, roadR, false);
            }
            return buf;
        }

        private static void DrawGate(Rgba[] buf, int width, int height, Track track, int gate, float sx, float sy, float sw, float halfLength, bool checker)
        {
            float s = track.GateS(gate);
            Vec2 pos;
            Vec2 tangent;
            Vec2 normal;
            track.PointAt(s, out pos, out tangent, out normal);
            float halfThickness = (gate == 18 ? 2.4f : 1.4f) * sw;

            if (!checker)
            {
                Vec2 a = pos - normal * halfLength;
                Vec2 b = pos + normal * halfLength;
                PaintBand(buf, width, height, a.X * sx, a.Y * sy, b.X * sx, b.Y * sy, 0f, halfThickness, Checkpoint);
                return;
            }

            int blocks = 8;
            for (int k = 0; k < blocks; k++)
            {
                Vec2 a = pos - normal * halfLength + normal * (2f * halfLength * k / blocks);
                Vec2 b = pos - normal * halfLength + normal * (2f * halfLength * (k + 1) / blocks);
                Rgba color = (k % 2 == 0) ? StartLine : StartDark;
                PaintBand(buf, width, height, a.X * sx, a.Y * sy, b.X * sx, b.Y * sy, 0f, halfThickness, color);
            }
        }

        private static void PaintBand(Rgba[] buf, int width, int height, float ax, float ay, float bx, float by, float innerR, float outerR, Rgba color)
        {
            float minXf = Math.Min(ax, bx) - outerR;
            float maxXf = Math.Max(ax, bx) + outerR;
            float minYf = Math.Min(ay, by) - outerR;
            float maxYf = Math.Max(ay, by) + outerR;
            int minX = (int)Math.Floor(minXf);
            int maxX = (int)Math.Ceiling(maxXf);
            int minY = (int)Math.Floor(minYf);
            int maxY = (int)Math.Ceiling(maxYf);
            if (minX < 0) minX = 0;
            if (minY < 0) minY = 0;
            if (maxX > width - 1) maxX = width - 1;
            if (maxY > height - 1) maxY = height - 1;
            if (minX > maxX || minY > maxY) return;

            float abx = bx - ax;
            float aby = by - ay;
            float len2 = abx * abx + aby * aby;
            float invLen2 = len2 > 1e-9f ? 1f / len2 : 0f;
            float outer2 = outerR * outerR;
            float inner2 = innerR * innerR;

            for (int y = minY; y <= maxY; y++)
            {
                float py = y + 0.5f - ay;
                int row = y * width;
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f - ax;
                    float t = invLen2 > 0f ? (px * abx + py * aby) * invLen2 : 0f;
                    if (t < 0f) t = 0f;
                    if (t > 1f) t = 1f;
                    float dx = px - abx * t;
                    float dy = py - aby * t;
                    float d2 = dx * dx + dy * dy;
                    if (d2 <= outer2 && d2 > inner2)
                    {
                        buf[row + x] = color;
                    }
                }
            }
        }
    }
}
