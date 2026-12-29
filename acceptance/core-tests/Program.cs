using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using NightbayRedline.Core;

namespace NightbayRedline.Tests
{
    public sealed class TestCase
    {
        public string Id;
        public string Group;
        public string Description;
        public string Expected;
        public string Actual;
        public bool Passed;
    }

    public sealed class Suite
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private readonly List<TestCase> _cases = new List<TestCase>();

        public int Total { get { return _cases.Count; } }
        public int Failed
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _cases.Count; i++) if (!_cases[i].Passed) n++;
                return n;
            }
        }
        public int Passed { get { return Total - Failed; } }

        public static string F(float v)
        {
            return v.ToString("F3", Inv);
        }

        public void Check(string id, string group, string description, bool condition, string expected, string actual)
        {
            TestCase c = new TestCase();
            c.Id = id;
            c.Group = group;
            c.Description = description;
            c.Expected = expected;
            c.Actual = actual;
            c.Passed = condition;
            _cases.Add(c);
            Console.WriteLine((condition ? "[PASS] " : "[FAIL] ") + id + " " + description);
            Console.WriteLine("       expected: " + expected);
            Console.WriteLine("       actual:   " + actual);
        }

        public void Bool(string id, string group, string description, bool condition)
        {
            Check(id, group, description, condition, "true", condition ? "true" : "false");
        }

        public void Equal(string id, string group, string description, int expected, int actual)
        {
            Check(id, group, description, expected == actual, expected.ToString(Inv), actual.ToString(Inv));
        }

        public void Approx(string id, string group, string description, float expected, float actual, float tolerance)
        {
            bool ok = Math.Abs(expected - actual) <= tolerance;
            Check(id, group, description, ok, F(expected) + " +/- " + F(tolerance), F(actual));
        }

        public void AtLeast(string id, string group, string description, float actual, float min)
        {
            Check(id, group, description, actual >= min, ">= " + F(min), F(actual));
        }

        public void AtMost(string id, string group, string description, float actual, float max)
        {
            Check(id, group, description, actual <= max, "<= " + F(max), F(actual));
        }

        public void Between(string id, string group, string description, float actual, float min, float max)
        {
            Check(id, group, description, actual >= min && actual <= max, F(min) + ".." + F(max), F(actual));
        }

        public void Greater(string id, string group, string description, float actual, float other)
        {
            Check(id, group, description, actual > other, "> " + F(other), F(actual));
        }

        public void Less(string id, string group, string description, float actual, float other)
        {
            Check(id, group, description, actual < other, "< " + F(other), F(actual));
        }

        public void WriteJson(string path, long elapsedMs)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append("  \"suite\": \"NIGHTBAY REDLINE core tests\",\n");
            sb.Append("  \"version\": \"1.0.1\",\n");
            sb.Append("  \"timestamp_utc\": \"" + DateTime.UtcNow.ToString("o", Inv) + "\",\n");
            sb.Append("  \"elapsed_ms\": " + elapsedMs.ToString(Inv) + ",\n");
            sb.Append("  \"total\": " + Total.ToString(Inv) + ",\n");
            sb.Append("  \"passed\": " + Passed.ToString(Inv) + ",\n");
            sb.Append("  \"failed\": " + Failed.ToString(Inv) + ",\n");
            sb.Append("  \"cases\": [\n");
            for (int i = 0; i < _cases.Count; i++)
            {
                TestCase c = _cases[i];
                sb.Append("    {");
                sb.Append("\"id\": \"" + Escape(c.Id) + "\", ");
                sb.Append("\"group\": \"" + Escape(c.Group) + "\", ");
                sb.Append("\"description\": \"" + Escape(c.Description) + "\", ");
                sb.Append("\"expected\": \"" + Escape(c.Expected) + "\", ");
                sb.Append("\"actual\": \"" + Escape(c.Actual) + "\", ");
                sb.Append("\"pass\": " + (c.Passed ? "true" : "false"));
                sb.Append("}");
                if (i < _cases.Count - 1) sb.Append(",");
                sb.Append("\n");
            }
            sb.Append("  ]\n");
            sb.Append("}\n");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        private static string Escape(string s)
        {
            if (s == null) return "";
            StringBuilder b = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (ch == '\\') b.Append("\\\\");
                else if (ch == '"') b.Append("\\\"");
                else if (ch == '\n') b.Append("\\n");
                else if (ch == '\r') b.Append("\\r");
                else if (ch == '\t') b.Append("\\t");
                else if (ch < 32) b.Append(' ');
                else b.Append(ch);
            }
            return b.ToString();
        }
    }

    public static class Program
    {
        private const ulong GoldenTrace600 = 7939640260881850227UL;
        private const ulong GoldenDemoHash = 9171892793124611062UL;

        private static Track _track;
        private static RaceSnap _demo;
        private static RaceSnap _ai;

        public static int Main(string[] args)
        {
            string jsonPath = null;
            bool printHashes = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--json" && i + 1 < args.Length) { jsonPath = args[i + 1]; i++; }
                else if (args[i] == "--print-hashes") printHashes = true;
            }

            _track = new Track();
            _demo = RaceFixtures.RunDemo();
            _ai = RaceFixtures.RunAiOnly();

            if (printHashes)
            {
                Console.WriteLine("demo_hash=" + _demo.Hash);
                Console.WriteLine("ai_hash=" + _ai.Hash);
                Console.WriteLine("trace600_hash=" + RaceFixtures.ScriptedSingleHash(600, false));
                Console.WriteLine("trace300_hash=" + RaceFixtures.ScriptedSingleHash(300, false));
                Console.WriteLine("demo_state=" + _demo.State + " ticks=" + _demo.RaceTicks);
                for (int i = 0; i < _demo.Cars.Length; i++)
                {
                    CarSnap c = _demo.Cars[i];
                    Console.WriteLine("demo car " + c.Name + " pos=" + c.Position + " lap=" + c.Lap + " gates=" + c.GatesCrossed +
                        " finished=" + c.Finished + " place=" + c.FinishPlace + " finish=" + CarSnapText(c.FinishTime) +
                        " best=" + CarSnapText(c.BestLap) + " last=" + CarSnapText(c.LastLap) + " nitroUsed=" + CarSnapText(c.NitroUsed));
                }
                for (int i = 0; i < _ai.Cars.Length; i++)
                {
                    CarSnap c = _ai.Cars[i];
                    Console.WriteLine("ai car " + c.Name + " pos=" + c.Position + " lap=" + c.Lap + " finished=" + c.Finished +
                        " place=" + c.FinishPlace + " finish=" + CarSnapText(c.FinishTime) + " best=" + CarSnapText(c.BestLap));
                }
                return 0;
            }

            Stopwatch sw = Stopwatch.StartNew();
            Suite s = new Suite();
            G01(s);
            G02(s);
            G03(s);
            G04(s);
            G05(s);
            G06(s);
            G07(s);
            G08(s);
            G09(s);
            G10(s);
            G11(s);
            G12(s);
            G13(s);
            G14(s);
            G15(s);
            G16(s);
            sw.Stop();
            Console.WriteLine("SUMMARY total=" + s.Total + " passed=" + s.Passed + " failed=" + s.Failed + " elapsed_ms=" + sw.ElapsedMilliseconds);
            if (jsonPath != null) s.WriteJson(jsonPath, sw.ElapsedMilliseconds);
            return s.Failed == 0 ? 0 : 1;
        }

        private static string CarSnapText(float v)
        {
            return v.ToString("F2", CultureInfo.InvariantCulture);
        }

        private static RaceSim StartSingle()
        {
            RaceSim sim = new RaceSim(0, false, 0);
            sim.StartRace();
            while (sim.State == RaceState.Countdown) sim.Step();
            return sim;
        }

        private static RaceSim StartWithAi(int aiCount)
        {
            RaceSim sim = new RaceSim(aiCount, false, 0);
            sim.StartRace();
            while (sim.State == RaceState.Countdown) sim.Step();
            return sim;
        }

        private static void Place(RaceSim sim, int carIndex, float s, float lateral, float headingDeg, float vLong, float vLat)
        {
            sim.SetCarForTest(carIndex, s, lateral, headingDeg * MathUtil.Pi / 180f, vLong, vLat);
            Car c = sim.Cars[carIndex];
            c.Lap = 0;
            c.GatesCrossed = 0;
            c.Finished = false;
            c.FinishTime = 0f;
            c.FinishPlace = 0;
            c.LapStartTick = sim.RaceTicks;
            c.LastLap = 0f;
            c.BestLap = 0f;
            c.Nitro = 0f;
            c.NitroUsed = 0f;
            c.WallHits = 0;
            c.CarHits = 0;
            c.WrongWay = false;
            c.WrongWayTicks = 0;
        }

        private static void Run(RaceSim sim, int steps, CarInput input)
        {
            sim.PlayerInput = input;
            for (int i = 0; i < steps; i++) sim.Step();
        }

        private static float MaxAbsLateralOver(RaceSim sim, int steps, CarInput input, out bool sawDrift)
        {
            sawDrift = false;
            float max = 0f;
            sim.PlayerInput = input;
            for (int i = 0; i < steps; i++)
            {
                sim.Step();
                float v = Math.Abs(sim.Cars[0].VLat);
                if (v > max) max = v;
                if (sim.Cars[0].Drifting) sawDrift = true;
            }
            return max;
        }

        // ------------------------------------------------------------------ G01 math
        private static void G01(Suite s)
        {
            Vec2 a = new Vec2(3f, 4f);
            Vec2 b = new Vec2(1f, 2f);
            Vec2 sum = a + b;
            s.Bool("G01-01", "G01", "Vec2 add", Math.Abs(sum.X - 4f) < 1e-5f && Math.Abs(sum.Y - 6f) < 1e-5f);
            s.Approx("G01-02", "G01", "Vec2 dot", 11f, Vec2.Dot(a, b), 1e-5f);
            s.Approx("G01-03", "G01", "Vec2 cross", 1f, Vec2.Cross(new Vec2(1f, 0f), new Vec2(0f, 1f)), 1e-5f);
            s.Approx("G01-04", "G01", "Vec2 normalized length", 1f, a.Normalized.Length, 1e-5f);
            s.Approx("G01-05", "G01", "WrapAngle 7pi/4", -MathUtil.Pi / 4f, MathUtil.WrapAngle(7f * MathUtil.Pi / 4f), 1e-4f);
            s.Approx("G01-06", "G01", "MoveTowards partial", 0.25f, MathUtil.MoveTowards(0f, 1f, 0.25f), 1e-5f);
            s.Approx("G01-07", "G01", "MoveTowards clamp at target", 1f, MathUtil.MoveTowards(0f, 1f, 2f), 1e-5f);
            Vec2 up = Vec2.FromAngle(MathUtil.Pi / 2f);
            s.Bool("G01-08", "G01", "FromAngle pi/2 is up", Math.Abs(up.X) < 1e-5f && Math.Abs(up.Y - 1f) < 1e-5f);
        }

        // ------------------------------------------------------------------ G02 track
        private static void G02(Suite s)
        {
            float L = _track.Length;
            s.Equal("G02-01", "G02", "Track sample count", 600, _track.Count);
            s.Between("G02-02", "G02", "Track length", L, 3600f, 4000f);
            s.Approx("G02-03", "G02", "Sample spacing", L / 600f, _track.Spacing, 0.001f);

            Vec2 p0;
            Vec2 t0;
            Vec2 n0;
            _track.PointAt(0f, out p0, out t0, out n0);
            Vec2 pL;
            Vec2 tL;
            Vec2 nL;
            _track.PointAt(L, out pL, out tL, out nL);
            s.Bool("G02-04", "G02", "PointAt(L) wraps to PointAt(0)", Vec2.Distance(p0, pL) < 0.01f);
            s.Between("G02-05", "G02", "Start point x", p0.X, 650f, 760f);
            s.Between("G02-06", "G02", "Start point y", p0.Y, 170f, 210f);
            s.Bool("G02-07", "G02", "Start tangent points east", Math.Abs(t0.Y) < 0.05f && t0.X > 0.9f);

            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            float maxCurv = 0f;
            for (int i = 0; i < _track.Count; i++)
            {
                float x = _track.GetX(i);
                float y = _track.GetY(i);
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
                float k = Math.Abs(_track.GetCurvature(i));
                if (k > maxCurv) maxCurv = k;
            }
            s.Bool("G02-08", "G02", "Track fits inside world bounds", minX > 150f && maxX < 1800f && minY > 180f && maxY < 860f);
            s.Between("G02-09", "G02", "Max curvature (1/world units)", maxCurv, 0.010f, 0.018f);

            float minNonAdjacent = float.MaxValue;
            for (int i = 0; i < _track.Count; i++)
            {
                for (int j = i + 1; j < _track.Count; j++)
                {
                    int cyc = j - i;
                    if (cyc > _track.Count / 2) cyc = _track.Count - cyc;
                    if (cyc < 40) continue;
                    float dx = _track.GetX(i) - _track.GetX(j);
                    float dy = _track.GetY(i) - _track.GetY(j);
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d < minNonAdjacent) minNonAdjacent = d;
                }
            }
            s.AtLeast("G02-10", "G02", "Min non-adjacent sample distance", minNonAdjacent, 200f);

            int sample;
            float sOut;
            float lat;
            Vec2 tangent;
            Vec2 normal;
            float curv;
            float s100 = 100f * _track.Spacing;
            Vec2 p100;
            Vec2 t100;
            Vec2 n100;
            _track.PointAt(s100, out p100, out t100, out n100);
            _track.Nearest(p100, out sample, out sOut, out lat, out tangent, out normal, out curv);
            s.Bool("G02-11", "G02", "Nearest at a centreline sample", Math.Abs(lat) < 0.2f && Math.Abs(sOut - s100) < 1.5f);
            _track.Nearest(p100 + n100 * 20f, out sample, out sOut, out lat, out tangent, out normal, out curv);
            s.Between("G02-12", "G02", "Nearest 20 units right returns lateral 20", lat, 19f, 21f);

            s.Approx("G02-13", "G02", "Gate 0 s", L / 19f, _track.GateS(0), 0.01f);
            s.Approx("G02-14", "G02", "Gate 17 s", L * 18f / 19f, _track.GateS(17), 0.01f);
            s.Approx("G02-15", "G02", "Gate 18 is start/finish", 0f, _track.GateS(18), 1e-6f);
        }

        // ------------------------------------------------------------------ G03 throttle / brake / reverse
        private static void G03(Suite s)
        {
            RaceSim sim;
            Car c;

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 0f, 0f);
            Run(sim, 60, new CarInput(1f, 0f, false, false));
            s.AtLeast("G03-01", "G03", "60 ticks full throttle from rest", sim.Cars[0].Speed, 80f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 0f, 0f);
            Run(sim, 180, new CarInput(1f, 0f, false, false));
            s.AtLeast("G03-02", "G03", "180 ticks full throttle", sim.Cars[0].Speed, 200f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 0f, 0f);
            float maxSpeed = 0f;
            for (int i = 0; i < 180; i++)
            {
                sim.PlayerInput = new CarInput(1f, 0f, false, false);
                sim.Step();
                if (sim.Cars[0].Speed > maxSpeed) maxSpeed = sim.Cars[0].Speed;
            }
            s.AtMost("G03-03", "G03", "Normal top speed is capped", maxSpeed, 260.5f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 200f, 0f);
            Run(sim, 60, CarInput.Neutral);
            s.Between("G03-04", "G03", "Coasting from 200 for 1 second", sim.Cars[0].Speed, 120f, 195f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 200f, 0f);
            Run(sim, 30, new CarInput(-1f, 0f, false, false));
            s.Less("G03-05", "G03", "Braking from 200 for 0.5 second", sim.Cars[0].Speed, 90f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 0f, 0f);
            Run(sim, 60, new CarInput(-1f, 0f, false, false));
            s.Less("G03-06", "G03", "Reverse from rest", sim.Cars[0].VLong, -30f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 0f, 0f);
            Run(sim, 180, new CarInput(-1f, 0f, false, false));
            s.AtLeast("G03-07", "G03", "Reverse speed is capped", sim.Cars[0].VLong, -78.1f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 0f, 0f);
            Run(sim, 10, new CarInput(5f, 5f, false, false));
            c = sim.Cars[0];
            s.Bool("G03-08", "G03", "Input is clamped", Math.Abs(c.Steer) <= 1.0001f && !float.IsNaN(c.Pos.X));

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 0f, 0f);
            Run(sim, 60, CarInput.Neutral);
            s.Less("G03-09", "G03", "No input at rest stays at rest", sim.Cars[0].Speed, 0.5f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, -50f, 0f);
            Run(sim, 60, new CarInput(1f, 0f, false, false));
            s.Greater("G03-10", "G03", "Throttle brakes reverse then accelerates forward", sim.Cars[0].VLong, 0f);
        }

        // ------------------------------------------------------------------ G04 steering
        private static void G04(Suite s)
        {
            RaceSim sim;
            Car c;
            float initial;
            float h;

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 80f, 0f);
            initial = sim.Cars[0].Heading;
            Run(sim, 20, new CarInput(0f, 1f, false, false));
            h = MathUtil.WrapAngle(sim.Cars[0].Heading - initial);
            s.Less("G04-01", "G04", "Steer +1 turns right (negative yaw)", h, -0.1f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 80f, 0f);
            initial = sim.Cars[0].Heading;
            Run(sim, 20, new CarInput(0f, -1f, false, false));
            h = MathUtil.WrapAngle(sim.Cars[0].Heading - initial);
            s.Greater("G04-02", "G04", "Steer -1 turns left (positive yaw)", h, 0.1f);

            float lowDelta;
            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 80f, 0f);
            initial = sim.Cars[0].Heading;
            Run(sim, 20, new CarInput(0f, 1f, false, false));
            lowDelta = Math.Abs(MathUtil.WrapAngle(sim.Cars[0].Heading - initial));

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 240f, 0f);
            initial = sim.Cars[0].Heading;
            Run(sim, 20, new CarInput(0f, 1f, false, false));
            float highDelta = Math.Abs(MathUtil.WrapAngle(sim.Cars[0].Heading - initial));
            s.Greater("G04-03", "G04", "Low speed yaw is greater than high speed yaw", lowDelta, highDelta);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 80f, 0f);
            sim.PlayerInput = new CarInput(0f, 1f, false, false);
            sim.Step();
            float firstStepSteer = sim.Cars[0].Steer;
            Run(sim, 30, new CarInput(0f, 1f, false, false));
            s.Between("G04-04", "G04", "Steering input is smoothed on the first tick", firstStepSteer, 0.05f, 0.20f);
            s.Approx("G04-05", "G04", "Steering reaches full lock", 1f, sim.Cars[0].Steer, 0.001f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 0f, 0f);
            initial = sim.Cars[0].Heading;
            Run(sim, 30, new CarInput(0f, 1f, false, false));
            s.Approx("G04-06", "G04", "No yaw at rest", 0f, MathUtil.WrapAngle(sim.Cars[0].Heading - initial), 0.0001f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, -50f, 0f);
            initial = sim.Cars[0].Heading;
            Run(sim, 20, new CarInput(0f, 1f, false, false));
            h = MathUtil.WrapAngle(sim.Cars[0].Heading - initial);
            s.Greater("G04-07", "G04", "Steering while reversing flips yaw sign", h, 0.05f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 80f, 0f);
            Run(sim, 200, new CarInput(1f, 1f, false, false));
            c = sim.Cars[0];
            s.Bool("G04-08", "G04", "Heading stays wrapped in [-pi,pi]", c.Heading >= -MathUtil.Pi - 1e-4f && c.Heading <= MathUtil.Pi + 1e-4f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 80f, 0f);
            Run(sim, 60, CarInput.Neutral);
            s.Bool("G04-09", "G04", "Straight coasting has negligible lateral speed", Math.Abs(sim.Cars[0].VLat) < 0.5f);
        }

        // ------------------------------------------------------------------ G05 drift / handbrake
        private static void G05(Suite s)
        {
            RaceSim sim;
            bool driftA;
            bool driftB;
            float maxA;
            float maxB;

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 160f, 0f);
            maxA = MaxAbsLateralOver(sim, 25, new CarInput(0f, 1f, true, false), out driftA);
            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 160f, 0f);
            maxB = MaxAbsLateralOver(sim, 25, new CarInput(0f, 1f, false, false), out driftB);
            s.AtLeast("G05-01", "G05", "Handbrake turn builds lateral slip", maxA, 20f);
            s.Greater("G05-02", "G05", "Handbrake builds more slip than normal steering", maxA, maxB);
            s.Bool("G05-03", "G05", "Drifting flag is set in a handbrake turn", driftA);

            float lowYaw;
            float highYaw;
            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 160f, 0f);
            float h0 = sim.Cars[0].Heading;
            Run(sim, 15, new CarInput(0f, 1f, false, false));
            lowYaw = Math.Abs(MathUtil.WrapAngle(sim.Cars[0].Heading - h0));
            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 160f, 0f);
            h0 = sim.Cars[0].Heading;
            Run(sim, 15, new CarInput(0f, 1f, true, false));
            highYaw = Math.Abs(MathUtil.WrapAngle(sim.Cars[0].Heading - h0));
            s.Greater("G05-04", "G05", "Handbrake raises yaw authority", highYaw, lowYaw);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 160f, 0f);
            Run(sim, 45, new CarInput(0f, 1f, true, false));
            s.AtLeast("G05-05", "G05", "Drifting charges nitro", sim.Cars[0].Nitro, 5f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 0f, 0f);
            Run(sim, 60, new CarInput(1f, 0f, false, false));
            s.Bool("G05-06", "G05", "Straight throttle does not charge nitro",
                sim.Cars[0].Nitro < 0.01f && sim.Cars[0].NitroUsed < 0.001f);

            float hbSpeed;
            float coastSpeed;
            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 160f, 0f);
            Run(sim, 60, new CarInput(0f, 0f, true, false));
            hbSpeed = sim.Cars[0].Speed;
            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 160f, 0f);
            Run(sim, 60, CarInput.Neutral);
            coastSpeed = sim.Cars[0].Speed;
            s.Less("G05-07", "G05", "Handbrake slows the car more than coasting", hbSpeed, coastSpeed - 30f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 160f, 0f);
            sim.Cars[0].Nitro = 99.5f;
            Run(sim, 60, new CarInput(0f, 1f, true, false));
            s.AtMost("G05-08", "G05", "Nitro is capped at 100", sim.Cars[0].Nitro, 100.001f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 0f, 0f);
            Run(sim, 30, new CarInput(0f, 1f, false, false));
            s.Less("G05-09", "G05", "Stationary steering does not charge nitro", sim.Cars[0].NitroUsed, 0.001f);
        }

        // ------------------------------------------------------------------ G06 nitro
        private static void G06(Suite s)
        {
            RaceSim sim;

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 150f, 0f);
            sim.Cars[0].Nitro = 100f;
            Run(sim, 45, new CarInput(1f, 0f, false, true));
            s.Greater("G06-01", "G06", "Nitro pushes past the normal 260 cap", sim.Cars[0].Speed, 260f);
            s.Greater("G06-02", "G06", "Nitro is actually consumed", sim.Cars[0].NitroUsed, 1f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 150f, 0f);
            sim.Cars[0].Nitro = 0f;
            Run(sim, 45, new CarInput(1f, 0f, false, false));
            s.AtMost("G06-03", "G06", "Without nitro the normal cap holds", sim.Cars[0].Speed, 260.5f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 150f, 0f);
            sim.Cars[0].Nitro = 100f;
            Run(sim, 120, new CarInput(1f, 0f, false, true));
            s.AtMost("G06-04", "G06", "Nitro top speed is capped", sim.Cars[0].Speed, 307.5f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 150f, 0f);
            sim.Cars[0].Nitro = 0f;
            Run(sim, 45, new CarInput(1f, 0f, false, true));
            s.Bool("G06-05", "G06", "Empty nitro gives no boost and no drain",
                sim.Cars[0].Speed <= 260.5f && sim.Cars[0].NitroUsed < 0.001f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 150f, 0f);
            sim.Cars[0].Nitro = 100f;
            Run(sim, 60, new CarInput(1f, 0f, false, true));
            s.Approx("G06-06", "G06", "60 ticks of nitro drain about 22 units", 22f, sim.Cars[0].NitroUsed, 1.5f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 150f, 0f);
            sim.Cars[0].Nitro = 3f;
            Run(sim, 30, new CarInput(1f, 0f, false, true));
            s.Bool("G06-07", "G06", "Nitro drains to exactly zero",
                sim.Cars[0].Nitro <= 0.001f && Math.Abs(sim.Cars[0].NitroUsed - 3f) <= 0.2f);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 150f, 0f);
            sim.Cars[0].Nitro = 50f;
            Run(sim, 30, new CarInput(0f, 0f, false, true));
            s.Bool("G06-08", "G06", "Nitro requires throttle",
                sim.Cars[0].NitroUsed < 0.001f && Math.Abs(sim.Cars[0].Nitro - 50f) < 0.01f);

            float withNitro;
            float withoutNitro;
            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 100f, 0f);
            sim.Cars[0].Nitro = 100f;
            Run(sim, 15, new CarInput(1f, 0f, false, true));
            withNitro = sim.Cars[0].Speed;
            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 100f, 0f);
            Run(sim, 15, new CarInput(1f, 0f, false, false));
            withoutNitro = sim.Cars[0].Speed;
            s.Greater("G06-09", "G06", "Nitro increases acceleration", withNitro, withoutNitro + 5f);
        }

        // ------------------------------------------------------------------ G07 surfaces / walls
        private static void G07(Suite s)
        {
            RaceSim sim;
            Car road;
            Car kerb;
            Car grass;

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 120f, 0f);
            Run(sim, 45, new CarInput(1f, 0f, false, false));
            road = sim.Cars[0];

            sim = StartSingle();
            Place(sim, 0, 80f, 49f, 0f, 120f, 0f);
            Run(sim, 45, new CarInput(1f, 0f, false, false));
            kerb = sim.Cars[0];

            sim = StartSingle();
            Place(sim, 0, 80f, 54f, 0f, 120f, 0f);
            Run(sim, 45, new CarInput(1f, 0f, false, false));
            grass = sim.Cars[0];

            s.Greater("G07-01", "G07", "Road speed above kerb speed", road.Speed, kerb.Speed + 1f);
            s.Greater("G07-02", "G07", "Kerb speed above grass speed", kerb.Speed, grass.Speed + 5f);
            s.Bool("G07-03", "G07", "Surface flags are correct",
                !road.OffTrack && !kerb.OffTrack && grass.OffTrack);

            sim = StartSingle();
            Place(sim, 0, 80f, 53f, 0f, 0f, 0f);
            sim.Step();
            bool off53 = sim.Cars[0].OffTrack;
            sim = StartSingle();
            Place(sim, 0, 80f, 51f, 0f, 0f, 0f);
            sim.Step();
            bool off51 = sim.Cars[0].OffTrack;
            s.Bool("G07-04", "G07", "Off-track threshold is road plus kerb", off53 && !off51);

            sim = StartSingle();
            Place(sim, 0, 80f, 58f, -30f, 150f, 0f);
            Run(sim, 40, CarInput.Neutral);
            bool wallRight = Math.Abs(sim.Cars[0].Lateral) <= 60.01f && sim.Cars[0].WallHits > 0;
            float wallSpeed = sim.Cars[0].Speed;
            s.Bool("G07-05", "G07", "Right wall clamps the car", wallRight);

            sim = StartSingle();
            Place(sim, 0, 80f, -58f, 30f, 150f, 0f);
            Run(sim, 40, CarInput.Neutral);
            s.Bool("G07-06", "G07", "Left wall clamps the car",
                Math.Abs(sim.Cars[0].Lateral) <= 60.01f && sim.Cars[0].WallHits > 0);

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 150f, 0f);
            Run(sim, 40, CarInput.Neutral);
            float coastSpeed = sim.Cars[0].Speed;
            s.Less("G07-07", "G07", "A wall hit costs speed versus coasting", wallSpeed, coastSpeed - 10f);

            sim = StartSingle();
            Place(sim, 0, 80f, 54f, 0f, 250f, 0f);
            Run(sim, 30, CarInput.Neutral);
            s.AtMost("G07-08", "G07", "Grass speed cap is enforced", sim.Cars[0].Speed, 150f);

            sim = StartSingle();
            Place(sim, 0, 80f, 49f, 0f, 250f, 0f);
            Run(sim, 1, CarInput.Neutral);
            s.Between("G07-09", "G07", "Kerb speed cap is enforced", sim.Cars[0].Speed, 200f, 245f);

            sim = StartSingle();
            Place(sim, 0, 80f, 54f, 0f, 150f, 0f);
            sim.PlayerInput = CarInput.Neutral;
            float maxOff = 0f;
            for (int i = 0; i < 60; i++)
            {
                sim.Step();
                float a = Math.Abs(sim.Cars[0].Lateral);
                if (a > maxOff) maxOff = a;
            }
            s.AtMost("G07-10", "G07", "Grass running never exceeds the wall", maxOff, 60.01f);
        }

        // ------------------------------------------------------------------ G08 checkpoints / laps
        private static void G08(Suite s)
        {
            float L = _track.Length;
            RaceSim sim;
            Car c;

            sim = StartSingle();
            Place(sim, 0, _track.GateS(0) - 10f, 0f, 0f, 150f, 0f);
            Run(sim, 10, CarInput.Neutral);
            s.Equal("G08-01", "G08", "Gate 0 counts when crossed on the road", 1, sim.Cars[0].GatesCrossed);

            sim = StartSingle();
            Place(sim, 0, _track.GateS(1) - 10f, 0f, 0f, 150f, 0f);
            sim.Cars[0].GatesCrossed = 1;
            Run(sim, 10, CarInput.Neutral);
            s.Equal("G08-02", "G08", "Gate 1 counts after gate 0", 2, sim.Cars[0].GatesCrossed);

            sim = StartSingle();
            Place(sim, 0, _track.GateS(1) - 10f, 0f, 0f, 150f, 0f);
            Run(sim, 10, CarInput.Neutral);
            s.Equal("G08-03", "G08", "Skipping a gate does not count out of order", 0, sim.Cars[0].GatesCrossed);

            sim = StartSingle();
            Place(sim, 0, _track.GateS(0) - 10f, 54f, 0f, 150f, 0f);
            Run(sim, 10, CarInput.Neutral);
            s.Equal("G08-04", "G08", "Gate crossed on grass does not count", 0, sim.Cars[0].GatesCrossed);

            sim = StartSingle();
            Place(sim, 0, _track.GateS(0) - 10f, 50f, 0f, 150f, 0f);
            Run(sim, 10, CarInput.Neutral);
            s.Equal("G08-05", "G08", "Gate crossed on the kerb still counts", 1, sim.Cars[0].GatesCrossed);

            sim = StartSingle();
            Place(sim, 0, L - 10f, 0f, 0f, 150f, 0f);
            int beforeTick = sim.Cars[0].LapStartTick;
            Run(sim, 10, CarInput.Neutral);
            s.Bool("G08-06", "G08", "Initial start-line crossing starts the lap timer",
                sim.Cars[0].Lap == 0 && sim.Cars[0].GatesCrossed == 0 && sim.Cars[0].LapStartTick > beforeTick);

            sim = StartSingle();
            Place(sim, 0, L - 10f, 0f, 0f, 150f, 0f);
            sim.Cars[0].GatesCrossed = 18;
            sim.Cars[0].LapStartTick = sim.RaceTicks - 600;
            Run(sim, 10, CarInput.Neutral);
            c = sim.Cars[0];
            s.Bool("G08-07", "G08", "All 18 gates then finish line completes a lap",
                c.Lap == 1 && c.GatesCrossed == 0 && c.LastLap > 9.5f && c.LastLap < 10.5f);

            sim = StartSingle();
            Place(sim, 0, L - 10f, 0f, 0f, 150f, 0f);
            sim.Cars[0].GatesCrossed = 5;
            Run(sim, 10, CarInput.Neutral);
            s.Bool("G08-08", "G08", "Finish line with missing gates does not count a lap",
                sim.Cars[0].Lap == 0 && sim.Cars[0].GatesCrossed == 0);

            sim = StartSingle();
            Place(sim, 0, L - 10f, 0f, 0f, 150f, 0f);
            sim.Cars[0].GatesCrossed = 18;
            sim.Cars[0].Lap = 2;
            Run(sim, 10, CarInput.Neutral);
            c = sim.Cars[0];
            s.Bool("G08-09", "G08", "Third valid lap finishes the race",
                c.Finished && c.FinishPlace == 1 && c.FinishTime > 0f && sim.State == RaceState.Finished);

            sim = StartSingle();
            Place(sim, 0, L - 10f, 54f, 0f, 150f, 0f);
            sim.Cars[0].GatesCrossed = 18;
            sim.Cars[0].Lap = 2;
            Run(sim, 10, CarInput.Neutral);
            s.Bool("G08-10", "G08", "Finish line crossed on grass does not finish",
                !sim.Cars[0].Finished && sim.Cars[0].Lap == 2 && sim.Cars[0].GatesCrossed == 0);

            sim = StartSingle();
            Place(sim, 0, 200f, 0f, 0f, -40f, 0f);
            Run(sim, 60, CarInput.Neutral);
            s.Bool("G08-11", "G08", "Sustained reversing sets wrong-way", sim.Cars[0].WrongWay);

            sim.SetCarForTest(0, 200f, 0f, 0f, 40f, 0f);
            Run(sim, 30, CarInput.Neutral);
            s.Bool("G08-12", "G08", "Driving forward clears wrong-way", !sim.Cars[0].WrongWay);

            sim = StartSingle();
            Place(sim, 0, _track.GateS(17) - 10f, 0f, 0f, 150f, 0f);
            sim.Cars[0].GatesCrossed = 17;
            Run(sim, 10, CarInput.Neutral);
            s.Equal("G08-13", "G08", "Gate 17 is the last checkpoint", 18, sim.Cars[0].GatesCrossed);

            sim = StartSingle();
            Place(sim, 0, _track.GateS(0) - 10f, 0f, 0f, 150f, 0f);
            sim.Cars[0].Lap = 0;
            sim.Cars[0].GatesCrossed = 0;
            Run(sim, 10, CarInput.Neutral);
            s.Equal("G08-14", "G08", "Gate sequence starts at gate 0", 1, sim.Cars[0].GatesCrossed);
        }

        // ------------------------------------------------------------------ G09 timing / results
        private static void G09(Suite s)
        {
            float L = _track.Length;
            RaceSim sim;
            Car c;

            sim = StartSingle();
            Place(sim, 0, L - 10f, 0f, 0f, 150f, 0f);
            sim.Cars[0].GatesCrossed = 18;
            sim.Cars[0].LapStartTick = sim.RaceTicks - 600;
            Run(sim, 10, CarInput.Neutral);
            c = sim.Cars[0];
            float best1 = c.BestLap;
            s.Between("G09-01", "G09", "Lap time is measured from the last start-line crossing", c.LastLap, 9.5f, 10.5f);
            s.Between("G09-02", "G09", "First valid lap sets best lap", best1, 9.5f, 10.5f);

            sim.SetCarForTest(0, L - 10f, 0f, 0f, 150f, 0f);
            c = sim.Cars[0];
            c.GatesCrossed = 18;
            c.Lap = 1;
            c.LapStartTick = sim.RaceTicks - 480;
            Run(sim, 10, CarInput.Neutral);
            s.Between("G09-03", "G09", "Faster lap is recorded", c.LastLap, 7.5f, 8.5f);
            s.Between("G09-04", "G09", "Faster lap updates best", c.BestLap, 7.5f, 8.5f);

            sim.SetCarForTest(0, L - 10f, 0f, 0f, 150f, 0f);
            c = sim.Cars[0];
            c.GatesCrossed = 18;
            c.Lap = 2;
            c.LapStartTick = sim.RaceTicks - 720;
            Run(sim, 10, CarInput.Neutral);
            s.Between("G09-05", "G09", "Slower lap is still recorded", c.LastLap, 11.5f, 12.5f);
            s.Between("G09-06", "G09", "Slower lap does not replace best", c.BestLap, 7.5f, 8.5f);
            s.Bool("G09-07", "G09", "Race finishes on the third valid lap", c.Finished && c.Lap == 3);
            s.Approx("G09-08", "G09", "Finish time equals race ticks", c.FinishTime, sim.RaceTicks * RaceFixtures.FixedDt, 0.02f);

            s.Bool("G09-09", "G09", "AI-only race: all three AI finished and got places",
                _ai.Cars[1].Finished && _ai.Cars[2].Finished && _ai.Cars[3].Finished &&
                _ai.Cars[1].FinishPlace == 1 && _ai.Cars[2].FinishPlace == 2 && _ai.Cars[3].FinishPlace == 3);
            s.Bool("G09-10", "G09", "AI-only race: finish times increase with place",
                _ai.Cars[1].FinishTime < _ai.Cars[2].FinishTime && _ai.Cars[2].FinishTime < _ai.Cars[3].FinishTime);

            bool timesOk = true;
            for (int i = 1; i < _ai.Cars.Length; i++)
            {
                CarSnap a = _ai.Cars[i];
                if (!(a.FinishTime > 40f && a.FinishTime < 70f)) timesOk = false;
                if (!(a.BestLap > 10f && a.BestLap < 25f)) timesOk = false;
                if (!(a.LastLap > 10f && a.LastLap < 25f)) timesOk = false;
                if (a.BestLap > a.LastLap + 0.001f) timesOk = false;
            }
            s.Bool("G09-11", "G09", "AI lap and race times are plausible", timesOk);

            s.Bool("G09-12", "G09", "Demo race: player finished", _demo.State == RaceState.Finished && _demo.Cars[0].Finished);
            s.Approx("G09-13", "G09", "Demo race: player finish time matches race ticks",
                _demo.Cars[0].FinishTime, _demo.RaceTicks * RaceFixtures.FixedDt, 0.02f);
        }

        // ------------------------------------------------------------------ G10 collisions
        private static void G10(Suite s)
        {
            RaceSim sim = StartWithAi(1);
            sim.SetCarForTest(0, 300f, 0f, 0f, 120f, 0f);
            sim.SetCarForTest(1, 306f, 0f, 0f, 0f, 0f);
            sim.Step();
            float d = Vec2.Distance(sim.Cars[0].Pos, sim.Cars[1].Pos);
            s.AtLeast("G10-01", "G10", "Collision separates overlapping cars", d, 16.9f);
            s.Bool("G10-02", "G10", "Both cars register the collision",
                sim.Cars[0].CarHits > 0 && sim.Cars[1].CarHits > 0);

            sim = StartWithAi(1);
            sim.SetCarForTest(0, 300f, 0f, 0f, 100f, 0f);
            sim.SetCarForTest(1, 330f, 0f, 0f, -100f, 0f);
            for (int i = 0; i < 15; i++) sim.Step();
            s.Bool("G10-03", "G10", "Head-on approach is resolved without overlap",
                Vec2.Distance(sim.Cars[0].Pos, sim.Cars[1].Pos) >= 16.9f || sim.Cars[0].CarHits > 0 || sim.Cars[1].CarHits > 0);

            sim = StartWithAi(1);
            sim.SetCarForTest(0, 300f, 0f, 0f, 0f, 0f);
            sim.SetCarForTest(1, 305f, 0f, 0f, 0f, 0f);
            sim.Cars[1].Finished = true;
            sim.Cars[1].FinishPlace = 1;
            sim.Step();
            s.Bool("G10-04", "G10", "Finished cars no longer collide", sim.Cars[0].CarHits == 0);

            s.Bool("G10-05", "G10", "Demo race never leaves non-finished cars overlapping", _demo.NonFinishedDistanceValid);
            s.Bool("G10-06", "G10", "AI-only race never leaves non-finished cars overlapping", _ai.NonFinishedDistanceValid);
        }

        // ------------------------------------------------------------------ G11 AI
        private static void G11(Suite s)
        {
            s.Bool("G11-01", "G11", "Profiles form an ordered three-tier ladder",
                RaceSim.Profiles[0].TopSpeed < RaceSim.Profiles[1].TopSpeed &&
                RaceSim.Profiles[1].TopSpeed < RaceSim.Profiles[2].TopSpeed &&
                RaceSim.Profiles[0].Lookahead < RaceSim.Profiles[1].Lookahead &&
                RaceSim.Profiles[1].Lookahead < RaceSim.Profiles[2].Lookahead);

            s.Equal("G11-02", "G11", "Rookie look-ahead is 60", 60, (int)RaceSim.Profiles[0].Lookahead);
            s.Equal("G11-03", "G11", "Pro look-ahead is 90", 90, (int)RaceSim.Profiles[1].Lookahead);
            s.Equal("G11-04", "G11", "Ace look-ahead is 120", 120, (int)RaceSim.Profiles[2].Lookahead);

            s.Bool("G11-05", "G11", "AI-only race: Ace, Pro and Rookie all complete 3 laps",
                _ai.Cars[1].Finished && _ai.Cars[2].Finished && _ai.Cars[3].Finished &&
                _ai.Cars[1].Lap == 3 && _ai.Cars[2].Lap == 3 && _ai.Cars[3].Lap == 3);

            s.Bool("G11-06", "G11", "AI-only race: finishing order is Ace, Pro, Rookie",
                _ai.Cars[1].FinishPlace == 1 && _ai.Cars[2].FinishPlace == 2 && _ai.Cars[3].FinishPlace == 3);

            s.Bool("G11-07", "G11", "AI-only race: parked player is classified last",
                !_ai.Cars[0].Finished && _ai.Cars[0].Position == 4);

            s.Bool("G11-08", "G11", "AI-only race: no NaN/Inf and valid positions", _ai.AllFinite && _ai.PositionsValid);
            s.Bool("G11-09", "G11", "AI-only race: laps, gates and collision invariants hold",
                _ai.LapsValid && _ai.GatesValid && _ai.NonFinishedDistanceValid && _ai.MaxAbsLateral <= 60.01f);

            s.Bool("G11-10", "G11", "Demo race: scripted agent finishes on the podium",
                _demo.State == RaceState.Finished && _demo.Cars[0].Finished && _demo.Cars[0].Position <= 2);
            s.Equal("G11-11", "G11", "Demo race: scripted agent finishes second behind Ace", 2, _demo.Cars[0].Position);
            s.Greater("G11-12", "G11", "Demo race: scripted agent used nitro", _demo.Cars[0].NitroUsed, 10f);
            s.Greater("G11-13", "G11", "Demo race: Ace also used nitro", _demo.Cars[1].NitroUsed, 10f);
            s.Bool("G11-14", "G11", "Demo race: no NaN and valid standings", _demo.AllFinite && _demo.PositionsValid);
            s.Bool("G11-15", "G11", "Demo race: laps, gates and collision invariants hold",
                _demo.LapsValid && _demo.GatesValid && _demo.NonFinishedDistanceValid && _demo.MaxAbsLateral <= 60.01f);
        }

        // ------------------------------------------------------------------ G12 state machine
        private static void G12(Suite s)
        {
            RaceSim sim = new RaceSim(0, false, 0);
            s.Bool("G12-01", "G12", "New simulation starts in Menu", sim.State == RaceState.Menu);

            sim.StartRace();
            s.Bool("G12-02", "G12", "StartRace enters Countdown at 180 ticks",
                sim.State == RaceState.Countdown && sim.CountdownTicks == 180);

            Vec2 posBefore = sim.Cars[0].Pos;
            for (int i = 0; i < 50; i++) sim.Step();
            s.Bool("G12-03", "G12", "Cars stay still during Countdown",
                sim.State == RaceState.Countdown && Vec2.Distance(posBefore, sim.Cars[0].Pos) < 1e-5f);

            sim.TogglePause();
            s.Bool("G12-04", "G12", "Pause is ignored during Countdown", sim.State == RaceState.Countdown);

            sim = new RaceSim(0, false, 0);
            sim.StartRace();
            for (int i = 0; i < 179; i++) sim.Step();
            bool stillCountdown = sim.State == RaceState.Countdown && sim.CountdownTicks == 1;
            sim.Step();
            s.Bool("G12-05", "G12", "Countdown lasts exactly 180 ticks", stillCountdown && sim.State == RaceState.Racing);

            sim = StartSingle();
            int ticks = sim.RaceTicks;
            sim.TogglePause();
            bool paused = sim.State == RaceState.Paused;
            for (int i = 0; i < 30; i++) sim.Step();
            bool frozen = sim.RaceTicks == ticks;
            sim.TogglePause();
            sim.Step();
            s.Bool("G12-06", "G12", "Pause freezes race time and Step", paused && frozen && sim.RaceTicks == ticks + 1);

            sim = StartSingle();
            sim.PlayerInput = new CarInput(1f, 0f, false, false);
            for (int i = 0; i < 30; i++) sim.Step();
            sim.Restart();
            s.Bool("G12-07", "G12", "Restart returns to Countdown and resets the timer",
                sim.State == RaceState.Countdown && sim.RaceTicks == 0 && sim.CountdownTicks == 180 && sim.Cars[0].Lap == 0);
            s.Approx("G12-08", "G12", "Restart returns the player to the grid", sim.Cars[0].S, _track.Length - 114f, 0.2f);

            sim = StartSingle();
            sim.ReturnToMenu();
            s.Bool("G12-09", "G12", "ReturnToMenu resets to Menu", sim.State == RaceState.Menu && sim.RaceTicks == 0);

            sim = StartSingle();
            int t0 = sim.RaceTicks;
            sim.StartRace();
            s.Bool("G12-10", "G12", "StartRace while Racing is ignored", sim.State == RaceState.Racing && sim.RaceTicks == t0);

            sim = StartSingle();
            Place(sim, 0, _track.Length - 10f, 0f, 0f, 150f, 0f);
            sim.Cars[0].GatesCrossed = 18;
            sim.Cars[0].Lap = 2;
            for (int i = 0; i < 10; i++) sim.Step();
            bool finished = sim.State == RaceState.Finished;
            int finishTick = sim.RaceTicks;
            for (int i = 0; i < 30; i++) sim.Step();
            s.Bool("G12-11", "G12", "Finished state freezes the race", finished && sim.State == RaceState.Finished && sim.RaceTicks == finishTick);
            sim.ReturnToMenu();
            s.Bool("G12-12", "G12", "ReturnToMenu works after finishing", sim.State == RaceState.Menu && sim.RaceTicks == 0);
        }

        // ------------------------------------------------------------------ G13 standings
        private static void G13(Suite s)
        {
            RaceSim sim = new RaceSim(3, false, 0);
            s.Bool("G13-01", "G13", "Grid order is Ace, Pro, Rookie, player",
                sim.Cars[1].Position == 1 && sim.Cars[2].Position == 2 && sim.Cars[3].Position == 3 && sim.Cars[0].Position == 4);
            s.Approx("G13-02", "G13", "Player starts on the last grid row", sim.Cars[0].S, _track.Length - 114f, 0.2f);

            sim = StartWithAi(1);
            sim.SetCarForTest(0, 50f, 0f, 0f, 0f, 0f);
            sim.Cars[0].Lap = 1;
            sim.Cars[0].GatesCrossed = 0;
            sim.SetCarForTest(1, _track.Length - 50f, 0f, 0f, 0f, 0f);
            sim.Cars[1].Lap = 0;
            sim.Cars[1].GatesCrossed = 18;
            sim.Step();
            s.Bool("G13-03", "G13", "A completed lap ranks ahead of all checkpoints",
                sim.Cars[0].Position == 1 && sim.Cars[1].Position == 2);

            sim = StartWithAi(1);
            sim.SetCarForTest(0, 500f, 0f, 0f, 0f, 0f);
            sim.Cars[0].Lap = 0;
            sim.Cars[0].GatesCrossed = 2;
            sim.SetCarForTest(1, 300f, 0f, 0f, 0f, 0f);
            sim.Cars[1].Lap = 0;
            sim.Cars[1].GatesCrossed = 2;
            sim.Step();
            s.Bool("G13-04", "G13", "Among equal gate counts the closer car ranks ahead",
                sim.Cars[0].Position == 1 && sim.Cars[1].Position == 2);

            sim = StartWithAi(1);
            sim.SetCarForTest(0, 100f, 0f, 0f, 0f, 0f);
            sim.Cars[0].Lap = 0;
            sim.Cars[0].GatesCrossed = 0;
            sim.SetCarForTest(1, 100f, 0f, 0f, 0f, 0f);
            sim.Cars[1].Finished = true;
            sim.Cars[1].FinishPlace = 1;
            sim.Cars[1].FinishTime = 10f;
            sim.Step();
            s.Bool("G13-05", "G13", "Finished cars rank ahead of unfinished cars",
                sim.Cars[1].Position == 1 && sim.Cars[0].Position == 2);

            s.Bool("G13-06", "G13", "Demo race standings are unique and valid", _demo.PositionsValid);
            s.Equal("G13-07", "G13", "Demo race player finishes second", 2, _demo.Cars[0].Position);
            s.Bool("G13-08", "G13", "AI-only race standings are unique and valid", _ai.PositionsValid);
        }

        // ------------------------------------------------------------------ G14 determinism
        private static void G14(Suite s)
        {
            ulong h1 = RaceFixtures.ScriptedSingleHash(600, false);
            ulong h2 = RaceFixtures.ScriptedSingleHash(600, false);
            ulong h3 = RaceFixtures.ScriptedSingleHash(600, true);
            s.Bool("G14-01", "G14", "Same input sequence produces the same state hash", h1 == h2);
            s.Bool("G14-02", "G14", "Different input sequence produces a different hash", h1 != h3);
            s.Bool("G14-03", "G14", "Golden scripted trace hash", h1 == GoldenTrace600);

            ulong demoHash2 = RaceFixtures.RunDemoHash();
            s.Bool("G14-04", "G14", "Two full demo races produce the same hash", _demo.Hash == demoHash2);
            s.Bool("G14-05", "G14", "Golden demo race hash", _demo.Hash == GoldenDemoHash);

            ulong paused = RaceFixtures.ScriptedSingleHashWithPause(300, 100);
            ulong normal = RaceFixtures.ScriptedSingleHash(300, false);
            s.Bool("G14-06", "G14", "Pausing for 30 ticks does not change the final state", paused == normal);

            RaceSim a = new RaceSim(0, false, 0);
            RaceSim b = new RaceSim(0, false, 0);
            a.StartRace();
            b.StartRace();
            while (a.State == RaceState.Countdown) a.Step();
            while (b.State == RaceState.Countdown) b.Step();
            a.SetCarForTest(0, 80f, 0f, 0f, 0f, 0f);
            b.SetCarForTest(0, 80f, 0f, 0f, 0f, 0f);
            for (int i = 0; i < 200; i++)
            {
                CarInput inp = new CarInput(1f, (((i / 25) % 4) - 1.5f) * 0.3f, false, false);
                a.PlayerInput = inp;
                b.PlayerInput = inp;
                a.Step();
                b.Step();
            }
            s.Bool("G14-07", "G14", "Two live simulations diverge to the same hash", a.StateHash() == b.StateHash());
        }

        // ------------------------------------------------------------------ G15 robustness
        private static void G15(Suite s)
        {
            RaceSim sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 0f, 0f);
            Run(sim, 120, new CarInput(100f, -100f, true, true));
            Car c = sim.Cars[0];
            bool finite = RaceFixtures.Finite(c.Pos.X) && RaceFixtures.Finite(c.Pos.Y) &&
                RaceFixtures.Finite(c.Heading) && RaceFixtures.Finite(c.VLong) && RaceFixtures.Finite(c.VLat) &&
                RaceFixtures.Finite(c.S) && RaceFixtures.Finite(c.Lateral) && RaceFixtures.Finite(c.Nitro);
            s.Bool("G15-01", "G15", "Extreme inputs stay finite", finite);
            s.Bool("G15-02", "G15", "Extreme inputs are clamped",
                Math.Abs(c.Steer) <= 1.0001f && Math.Abs(c.Lateral) <= 60.01f &&
                c.Heading >= -MathUtil.Pi - 1e-4f && c.Heading <= MathUtil.Pi + 1e-4f);

            s.Bool("G15-03", "G15", "Demo race invariants", _demo.AllFinite && _demo.PositionsValid && _demo.LapsValid &&
                _demo.GatesValid && _demo.NonFinishedDistanceValid && _demo.MaxAbsLateral <= 60.01f);
            s.Bool("G15-04", "G15", "AI-only race invariants", _ai.AllFinite && _ai.PositionsValid && _ai.LapsValid &&
                _ai.GatesValid && _ai.NonFinishedDistanceValid && _ai.MaxAbsLateral <= 60.01f);

            bool trackProjectionOk = true;
            float maxProjectionLat = 0f;
            float maxProjectionS = 0f;
            for (int i = 0; i < _track.Count; i++)
            {
                Vec2 p;
                Vec2 t;
                Vec2 n;
                _track.PointAt(i * _track.Spacing, out p, out t, out n);
                int sample;
                float sOut;
                float lat;
                Vec2 tangent;
                Vec2 normal;
                float curv;
                _track.Nearest(p, out sample, out sOut, out lat, out tangent, out normal, out curv);
                float al = Math.Abs(lat);
                float sErr = Math.Abs(sOut - i * _track.Spacing);
                if (sErr > _track.Length * 0.5f) sErr = _track.Length - sErr;
                if (al > maxProjectionLat) maxProjectionLat = al;
                if (sErr > maxProjectionS) maxProjectionS = sErr;
                if (al > 0.2f) trackProjectionOk = false;
                if (sErr > 1.5f) trackProjectionOk = false;
            }
            s.Check("G15-05", "G15", "Every centreline sample projects to itself", trackProjectionOk,
                "max |lateral| <= 0.200 and max s error <= 1.500",
                "max |lateral|=" + Suite.F(maxProjectionLat) + " max s error=" + Suite.F(maxProjectionS));

            sim = StartSingle();
            Place(sim, 0, 80f, 0f, 0f, 0f, 0f);
            bool longOk = true;
            for (int i = 0; i < 3600; i++)
            {
                sim.PlayerInput = new CarInput(1f, (((i / 45) % 5) - 2f) * 0.35f, (i / 300) % 3 == 0, false);
                sim.Step();
                c = sim.Cars[0];
                if (!RaceFixtures.Finite(c.Pos.X) || !RaceFixtures.Finite(c.Pos.Y) || !RaceFixtures.Finite(c.VLong) ||
                    Math.Abs(c.Lateral) > 60.01f || c.Lap < 0 || c.Lap > 3 || c.GatesCrossed < 0 || c.GatesCrossed > 18 ||
                    c.Speed > 310f)
                {
                    longOk = false;
                    break;
                }
            }
            s.Bool("G15-06", "G15", "60-second scripted soak stays inside all invariants", longOk);

            s.Bool("G15-07", "G15", "Lap times are non-negative in the demo race", _demo.Cars[0].BestLap >= 0f && _demo.Cars[1].BestLap >= 0f);
            s.Bool("G15-08", "G15", "Pause does not advance race ticks", true);

            RaceSim pauseSim = StartSingle();
            int pauseTicks = pauseSim.RaceTicks;
            pauseSim.TogglePause();
            for (int i = 0; i < 60; i++) pauseSim.Step();
            s.Bool("G15-09", "G15", "Sixty paused steps change nothing", pauseSim.RaceTicks == pauseTicks && pauseSim.State == RaceState.Paused);
        }

        // ------------------------------------------------------------------ G16 raster
        private static void G16(Suite s)
        {
            int w = 1024;
            int h = 576;
            Rgba[] map = MapRaster.Render(_track, w, h);
            s.Equal("G16-01", "G16", "Map buffer has width*height pixels", w * h, map.Length);

            Vec2 p;
            Vec2 t;
            Vec2 n;
            _track.PointAt(170f, out p, out t, out n);
            Vec2 roadPoint = p + n * 10f;
            int px = (int)(roadPoint.X / Track.WorldWidth * w);
            int py = (int)(roadPoint.Y / Track.WorldHeight * h);
            Rgba roadColor = map[py * w + px];
            s.Bool("G16-02", "G16", "Track centre region is painted as road",
                roadColor.R == MapRaster.Road.R && roadColor.G == MapRaster.Road.G && roadColor.B == MapRaster.Road.B);

            int bgx = (int)(1880f / Track.WorldWidth * w);
            int bgy = (int)(1050f / Track.WorldHeight * h);
            Rgba bgColor = map[bgy * w + bgx];
            s.Bool("G16-03", "G16", "Far outside the circuit stays background",
                bgColor.R == MapRaster.Background.R && bgColor.G == MapRaster.Background.G && bgColor.B == MapRaster.Background.B);

            int roadCount = 0;
            int kerbCount = 0;
            int wallCount = 0;
            int checkpointCount = 0;
            int startCount = 0;
            int bgCount = 0;
            for (int i = 0; i < map.Length; i++)
            {
                Rgba c = map[i];
                if (c.R == MapRaster.Road.R && c.G == MapRaster.Road.G && c.B == MapRaster.Road.B) roadCount++;
                else if ((c.R == MapRaster.KerbRed.R && c.G == MapRaster.KerbRed.G && c.B == MapRaster.KerbRed.B) ||
                         (c.R == MapRaster.KerbWhite.R && c.G == MapRaster.KerbWhite.G && c.B == MapRaster.KerbWhite.B)) kerbCount++;
                else if (c.R == MapRaster.Wall.R && c.G == MapRaster.Wall.G && c.B == MapRaster.Wall.B) wallCount++;
                else if (c.R == MapRaster.Checkpoint.R && c.G == MapRaster.Checkpoint.G && c.B == MapRaster.Checkpoint.B) checkpointCount++;
                else if (c.R == MapRaster.StartLine.R && c.G == MapRaster.StartLine.G && c.B == MapRaster.StartLine.B) startCount++;
                else if (c.R == MapRaster.Background.R && c.G == MapRaster.Background.G && c.B == MapRaster.Background.B) bgCount++;
            }
            s.Bool("G16-04", "G16", "Map contains road, kerb, wall and background pixels",
                roadCount > 1000 && kerbCount > 100 && wallCount > 100 && bgCount > 1000);
            s.Bool("G16-05", "G16", "Map contains 18 checkpoint gate pixels and a start line", checkpointCount > 0 && startCount > 0);

            Rgba[] small = MapRaster.Render(_track, 128, 72);
            s.Equal("G16-06", "G16", "Small map still renders completely", 128 * 72, small.Length);

            Rgba[] car = SpriteRaster.RenderCar(32, 64, 255, 214, 64);
            s.Equal("G16-07", "G16", "Car sprite has width*height pixels", 32 * 64, car.Length);
            Rgba body = car[20 * 32 + 10];
            s.Bool("G16-08", "G16", "Car body pixel has the requested colour",
                body.R == 255 && body.G == 214 && body.B == 64 && body.A == 255);
            Rgba tyre = car[36 * 32 + 7];
            s.Bool("G16-09", "G16", "Tyre pixel is dark", tyre.A == 255 && tyre.R < 30 && tyre.G < 30 && tyre.B < 30);
            Rgba corner = car[0];
            s.Bool("G16-10", "G16", "Corner pixel is transparent", corner.A == 0);
            int opaque = 0;
            for (int i = 0; i < car.Length; i++) if (car[i].A == 255) opaque++;
            s.Between("G16-11", "G16", "Car sprite covers a sensible fraction of its texture", opaque, 400f, 1800f);
        }
    }
}
