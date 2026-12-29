using System;
using System.Collections.Generic;

namespace NightbayRedline.Core
{
    /// <summary>
    /// Closed 24-control-point circuit, smoothed with a closed uniform cubic B-spline and
    /// resampled to 600 equal-arc-length samples. Pure C#, no UnityEngine dependency.
    /// World bounds: x in [0,1920], y in [0,1440]; world y grows north. The 4:3 world
    /// matches the 2048x1536 map texture so map pixels are square. The 16:9 camera
    /// window (680x382.5) never reaches the empty upper band of this circuit.
    /// </summary>
    public sealed class Track
    {
        public const int SampleCount = 600;
        public const int ControlPointCount = 24;
        public const int CheckpointCount = 18;
        public const int RaceLaps = 3;
        public const float HalfWidth = 46f;
        public const float ShoulderWidth = 6f;
        public const float WallOffset = 60f;
        public const float WorldWidth = 1920f;
        public const float WorldHeight = 1440f;

        // Start/finish is at sample 0 on the long bottom straight (about x=706.7,y=190).
        private static readonly float[,] Ctrl =
        {
            { 720f, 190f }, { 960f, 200f }, { 1200f, 210f }, { 1420f, 215f },
            { 1600f, 265f }, { 1720f, 380f }, { 1755f, 520f }, { 1725f, 660f },
            { 1620f, 770f }, { 1460f, 825f }, { 1280f, 840f }, { 1100f, 815f },
            { 950f, 760f }, { 820f, 680f }, { 690f, 605f }, { 560f, 575f },
            { 270f, 572f }, { 199f, 548f }, { 170f, 477f }, { 170f, 390f },
            { 170f, 315f }, { 199f, 244f }, { 270f, 215f }, { 400f, 200f }
        };

        private readonly float[] _x;
        private readonly float[] _y;
        private readonly float[] _tx;
        private readonly float[] _ty;
        private readonly float[] _curv;
        private readonly float _length;
        private readonly float _spacing;
        private readonly int _n;

        public Track()
        {
            _n = SampleCount;
            _x = new float[_n];
            _y = new float[_n];
            _tx = new float[_n];
            _ty = new float[_n];
            _curv = new float[_n];

            const int perSegment = 32;
            int cp = ControlPointCount;
            int denseCount = cp * perSegment;
            float[] dx = new float[denseCount];
            float[] dy = new float[denseCount];

            int di = 0;
            for (int i = 0; i < cp; i++)
            {
                int i0 = (i - 1 + cp) % cp;
                int i1 = i;
                int i2 = (i + 1) % cp;
                int i3 = (i + 2) % cp;
                for (int k = 0; k < perSegment; k++)
                {
                    float u = (float)k / perSegment;
                    float u2 = u * u;
                    float u3 = u2 * u;
                    float b0 = (1f - 3f * u + 3f * u2 - u3) / 6f;
                    float b1 = (4f - 6f * u2 + 3f * u3) / 6f;
                    float b2 = (1f + 3f * u + 3f * u2 - 3f * u3) / 6f;
                    float b3 = u3 / 6f;
                    dx[di] = b0 * Ctrl[i0, 0] + b1 * Ctrl[i1, 0] + b2 * Ctrl[i2, 0] + b3 * Ctrl[i3, 0];
                    dy[di] = b0 * Ctrl[i0, 1] + b1 * Ctrl[i1, 1] + b2 * Ctrl[i2, 1] + b3 * Ctrl[i3, 1];
                    di++;
                }
            }

            float[] cum = new float[denseCount + 1];
            cum[0] = 0f;
            for (int i = 0; i < denseCount; i++)
            {
                int j = (i + 1) % denseCount;
                float ddx = dx[j] - dx[i];
                float ddy = dy[j] - dy[i];
                cum[i + 1] = cum[i] + (float)Math.Sqrt(ddx * ddx + ddy * ddy);
            }
            _length = cum[denseCount];
            _spacing = _length / _n;

            int ptr = 0;
            for (int i = 0; i < _n; i++)
            {
                float target = _length * i / _n;
                while (ptr < denseCount - 1 && cum[ptr + 1] < target) ptr++;
                float segLen = cum[ptr + 1] - cum[ptr];
                float t = segLen > 1e-9f ? (target - cum[ptr]) / segLen : 0f;
                int j = (ptr + 1) % denseCount;
                _x[i] = dx[ptr] + (dx[j] - dx[ptr]) * t;
                _y[i] = dy[ptr] + (dy[j] - dy[ptr]) * t;
            }

            for (int i = 0; i < _n; i++)
            {
                int a = (i - 1 + _n) % _n;
                int b = (i + 1) % _n;
                float tx = _x[b] - _x[a];
                float ty = _y[b] - _y[a];
                float len = (float)Math.Sqrt(tx * tx + ty * ty);
                if (len < 1e-7f) { tx = 1f; ty = 0f; len = 1f; }
                _tx[i] = tx / len;
                _ty[i] = ty / len;
            }

            for (int i = 0; i < _n; i++)
            {
                int a = (i - 1 + _n) % _n;
                int b = (i + 1) % _n;
                float a0 = MathUtil.Atan2(_ty[a], _tx[a]);
                float a1 = MathUtil.Atan2(_ty[b], _tx[b]);
                float diff = MathUtil.WrapAngle(a1 - a0);
                _curv[i] = diff / (2f * _spacing);
            }
        }

        public int Count { get { return _n; } }
        public float Length { get { return _length; } }
        public float Spacing { get { return _spacing; } }

        public float GetX(int i) { return _x[i]; }
        public float GetY(int i) { return _y[i]; }
        public float GetTx(int i) { return _tx[i]; }
        public float GetTy(int i) { return _ty[i]; }
        public float GetCurvature(int i) { return _curv[i]; }

        /// <summary>s of gate 0..17 (checkpoints) or gate 18 (start/finish line, s=0).</summary>
        public float GateS(int gate)
        {
            if (gate >= CheckpointCount) return 0f;
            return _length * (gate + 1) / (CheckpointCount + 1);
        }

        public void PointAt(float s, out Vec2 pos, out Vec2 tangent, out Vec2 normal)
        {
            s %= _length;
            if (s < 0f) s += _length;
            float f = s / _spacing;
            int i = (int)f;
            if (i >= _n) i = _n - 1;
            if (i < 0) i = 0;
            float t = f - i;
            int j = (i + 1) % _n;
            pos = new Vec2(_x[i] + (_x[j] - _x[i]) * t, _y[i] + (_y[j] - _y[i]) * t);
            float tx = _tx[i] + (_tx[j] - _tx[i]) * t;
            float ty = _ty[i] + (_ty[j] - _ty[i]) * t;
            float len = (float)Math.Sqrt(tx * tx + ty * ty);
            if (len < 1e-7f) { tx = 1f; ty = 0f; len = 1f; }
            tangent = new Vec2(tx / len, ty / len);
            normal = Vec2.RightNormal(tangent);
        }

        public float CurvatureAt(float s)
        {
            s %= _length;
            if (s < 0f) s += _length;
            float f = s / _spacing;
            int i = (int)f;
            if (i >= _n) i = _n - 1;
            float t = f - i;
            int j = (i + 1) % _n;
            return _curv[i] + (_curv[j] - _curv[i]) * t;
        }

        /// <summary>Brute-force nearest-sample search then refinement on the two adjacent segments.</summary>
        public void Nearest(Vec2 p, out int sample, out float s, out float lateral, out Vec2 tangent, out Vec2 normal, out float curvature)
        {
            float best = float.MaxValue;
            int bestI = 0;
            for (int i = 0; i < _n; i++)
            {
                float ddx = p.X - _x[i];
                float ddy = p.Y - _y[i];
                float d2 = ddx * ddx + ddy * ddy;
                if (d2 < best) { best = d2; bestI = i; }
            }

            int segA = (bestI - 1 + _n) % _n;
            int segB = bestI;
            bool have = false;
            float bestSegD2 = float.MaxValue;
            float bestS = 0f;
            float bestLat = 0f;
            Vec2 bestT = new Vec2(1f, 0f);
            float bestCurv = 0f;

            for (int pass = 0; pass < 2; pass++)
            {
                int j = pass == 0 ? segA : segB;
                int k = (j + 1) % _n;
                float ax = _x[j];
                float ay = _y[j];
                float bx = _x[k];
                float by = _y[k];
                float abx = bx - ax;
                float aby = by - ay;
                float len2 = abx * abx + aby * aby;
                float t = 0f;
                if (len2 > 1e-9f)
                {
                    t = ((p.X - ax) * abx + (p.Y - ay) * aby) / len2;
                    if (t < 0f) t = 0f;
                    if (t > 1f) t = 1f;
                }
                float qx = ax + abx * t;
                float qy = ay + aby * t;
                float ddx = p.X - qx;
                float ddy = p.Y - qy;
                float d2 = ddx * ddx + ddy * ddy;
                if (!have || d2 < bestSegD2)
                {
                    have = true;
                    bestSegD2 = d2;
                    float len = (float)Math.Sqrt(len2);
                    if (len < 1e-7f) { abx = 1f; aby = 0f; len = 1f; }
                    float ntx = abx / len;
                    float nty = aby / len;
                    float nrmx = nty;
                    float nrmy = -ntx;
                    float ss = (j + t) * _spacing;
                    if (ss >= _length) ss -= _length;
                    bestS = ss;
                    bestT = new Vec2(ntx, nty);
                    bestLat = ddx * nrmx + ddy * nrmy;
                    bestCurv = _curv[j] + (_curv[k] - _curv[j]) * t;
                }
            }

            sample = bestI;
            s = bestS;
            lateral = bestLat;
            tangent = bestT;
            normal = Vec2.RightNormal(bestT);
            curvature = bestCurv;
        }
    }
}
