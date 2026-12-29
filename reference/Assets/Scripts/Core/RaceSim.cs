using System;

namespace NightbayRedline.Core
{
    /// <summary>
    /// Complete deterministic race: four cars (human + up to three AI), countdown, 3 laps,
    /// 18 ordered checkpoints, collisions, live standings, pause and results. Pure C#.
    /// </summary>
    public sealed class RaceSim
    {
        public const float FixedDt = CarPhysics.FixedDt;
        public const int CountdownTotalTicks = 180;
        public const float CountdownSeconds = 3f;
        public const float CarCollisionDistance = 17f;

        public static readonly AiProfile[] Profiles = new AiProfile[]
        {
            new AiProfile("ROOKIE", 60f, 650f, 212f, 2.2f, -18f, false, true, 260f),
            new AiProfile("PRO", 90f, 830f, 242f, 2.4f, 18f, true, true, 300f),
            new AiProfile("ACE", 120f, 900f, 250f, 2.6f, 0f, true, true, 330f),
            new AiProfile("DEMO", 120f, 980f, 258f, 2.7f, 0f, true, true, 340f)
        };

        public readonly Track Track;
        public readonly Car[] Cars;
        public RaceState State;
        public int CountdownTicks;
        public int RaceTicks;
        public int PlayerAutopilotProfile;
        public CarInput PlayerInput;
        public readonly int[] FinishOrder;
        public int FinishCount;

        private readonly float[][] _speedLimits;
        private readonly float[] _prevS;
        private readonly int[] _order;
        private readonly float _length;

        public RaceSim(int aiCount, bool playerAutopilot, int autopilotProfile)
        {
            if (aiCount < 0) aiCount = 0;
            if (aiCount > 3) aiCount = 3;

            Track = new Track();
            _length = Track.Length;
            Cars = new Car[1 + aiCount];
            for (int i = 0; i < Cars.Length; i++)
            {
                Cars[i] = new Car();
                Cars[i].Index = i;
            }

            _speedLimits = new float[Profiles.Length][];
            for (int p = 0; p < Profiles.Length; p++)
            {
                _speedLimits[p] = AiController.BuildSpeedLimits(Track, Profiles[p]);
            }

            FinishOrder = new int[Cars.Length];
            _prevS = new float[Cars.Length];
            _order = new int[Cars.Length];
            PlayerAutopilotProfile = playerAutopilot ? autopilotProfile : -1;
            PlayerInput = CarInput.Neutral;
            State = RaceState.Menu;
            CountdownTicks = 0;
            RaceTicks = 0;
            FinishCount = 0;

            ResetCars();
            UpdateStandings();
        }

        public int CarCount { get { return Cars.Length; } }

        public void ResetCars()
        {
            int cc = Cars.Length;
            for (int i = 0; i < cc; i++)
            {
                Car c = Cars[i];
                c.Name = i == 0 ? "YOU" : (i == 1 ? "ACE" : (i == 2 ? "PRO" : "ROOKIE"));
                c.AiProfileIndex = i == 0 ? -1 : (i == 1 ? 2 : (i == 2 ? 1 : 0));
                int rowOrder = i == 0 ? 3 : i - 1;
                float s = _length - 24f - rowOrder * 30f;
                float lateral = (rowOrder % 2 == 0) ? -17f : 17f;
                Vec2 p;
                Vec2 t;
                Vec2 n;
                Track.PointAt(s, out p, out t, out n);
                c.Pos = p + n * lateral;
                c.Heading = MathUtil.Atan2(t.Y, t.X);
                c.VLong = 0f;
                c.VLat = 0f;
                c.Steer = 0f;
                c.Nitro = 0f;
                c.NitroUsed = 0f;
                c.Drifting = false;
                c.HandbrakeActive = false;
                c.S = s;
                c.Lateral = lateral;
                c.Curvature = Track.CurvatureAt(s);
                c.WrongWay = false;
                c.WrongWayTicks = 0;
                c.Lap = 0;
                c.GatesCrossed = 0;
                c.LapStartTick = 0;
                c.LastLap = 0f;
                c.BestLap = 0f;
                c.Finished = false;
                c.FinishTime = 0f;
                c.FinishPlace = 0;
                c.WallHits = 0;
                c.CarHits = 0;
                c.Position = i + 1;
                c.OffTrack = false;
                c.DistanceToNextGate = GateDistance(s, 0);
                _prevS[i] = s;
                SetSurface(c);
            }
            for (int i = 0; i < FinishOrder.Length; i++) FinishOrder[i] = 0;
            FinishCount = 0;
        }

        public void StartRace()
        {
            if (State == RaceState.Racing || State == RaceState.Countdown || State == RaceState.Paused) return;
            if (State == RaceState.Menu || State == RaceState.Finished) ResetCars();
            State = RaceState.Countdown;
            CountdownTicks = CountdownTotalTicks;
            RaceTicks = 0;
            PlayerInput = CarInput.Neutral;
            UpdateStandings();
        }

        public void Restart()
        {
            ResetCars();
            State = RaceState.Countdown;
            CountdownTicks = CountdownTotalTicks;
            RaceTicks = 0;
            PlayerInput = CarInput.Neutral;
            UpdateStandings();
        }

        public void ReturnToMenu()
        {
            ResetCars();
            State = RaceState.Menu;
            CountdownTicks = 0;
            RaceTicks = 0;
            PlayerInput = CarInput.Neutral;
            UpdateStandings();
        }

        public void TogglePause()
        {
            if (State == RaceState.Racing) State = RaceState.Paused;
            else if (State == RaceState.Paused) State = RaceState.Racing;
        }

        public void SetPlayerAutopilot(bool enabled, int profileIndex)
        {
            if (!enabled)
            {
                PlayerAutopilotProfile = -1;
                return;
            }
            int p = profileIndex;
            if (p < 0) p = 0;
            if (p >= Profiles.Length) p = Profiles.Length - 1;
            PlayerAutopilotProfile = p;
        }

        public void Step()
        {
            if (State == RaceState.Countdown)
            {
                if (CountdownTicks > 0) CountdownTicks--;
                if (CountdownTicks <= 0)
                {
                    CountdownTicks = 0;
                    State = RaceState.Racing;
                }
                return;
            }
            if (State != RaceState.Racing) return;

            RaceTicks++;
            int cc = Cars.Length;
            for (int i = 0; i < cc; i++) _prevS[i] = Cars[i].S;

            for (int i = 0; i < cc; i++)
            {
                Car c = Cars[i];
                CarInput input;
                if (i == 0 && PlayerAutopilotProfile >= 0)
                {
                    int p = PlayerAutopilotProfile;
                    if (p >= Profiles.Length) p = Profiles.Length - 1;
                    input = AiController.Compute(c, this, Profiles[p], _speedLimits[p]);
                }
                else if (i == 0)
                {
                    input = PlayerInput;
                }
                else
                {
                    int p = c.AiProfileIndex;
                    input = AiController.Compute(c, this, Profiles[p], _speedLimits[p]);
                }
                CarPhysics.Step(c, input, SurfaceGrip(c.Surface), SurfaceSpeed(c.Surface), FixedDt);
            }

            ResolveCollisions();

            for (int i = 0; i < cc; i++) UpdateTrackPose(Cars[i]);
            for (int i = 0; i < cc; i++) UpdateProgress(Cars[i], _prevS[i]);
            UpdateStandings();

            if (Cars[0].Finished) State = RaceState.Finished;
        }

        private static float SurfaceGrip(SurfaceKind kind)
        {
            if (kind == SurfaceKind.Road) return 1f;
            if (kind == SurfaceKind.Kerb) return 0.82f;
            return 0.55f;
        }

        private static float SurfaceSpeed(SurfaceKind kind)
        {
            if (kind == SurfaceKind.Road) return 1f;
            if (kind == SurfaceKind.Kerb) return 0.94f;
            return 0.56f;
        }

        private void SetSurface(Car c)
        {
            float a = MathUtil.Abs(c.Lateral);
            if (a <= Track.HalfWidth) c.Surface = SurfaceKind.Road;
            else if (a <= Track.HalfWidth + Track.ShoulderWidth) c.Surface = SurfaceKind.Kerb;
            else c.Surface = SurfaceKind.Grass;
            c.OffTrack = a > Track.HalfWidth + Track.ShoulderWidth;
        }

        private float GateDistance(float s, int gates)
        {
            float gateS = Track.GateS(gates);
            float d = gateS - s;
            if (d < 0f) d += _length;
            return d;
        }

        private void ResolveCollisions()
        {
            int cc = Cars.Length;
            for (int i = 0; i < cc; i++)
            {
                Car a = Cars[i];
                for (int j = i + 1; j < cc; j++)
                {
                    Car b = Cars[j];
                    if (a.Finished || b.Finished) continue;
                    Vec2 d = b.Pos - a.Pos;
                    float d2 = d.LengthSquared;
                    float minDist = CarCollisionDistance;
                    if (d2 >= minDist * minDist) continue;

                    float dist = MathUtil.Sqrt(d2);
                    Vec2 nrm;
                    if (dist > 1e-5f) nrm = d / dist;
                    else nrm = new Vec2(1f, 0f);

                    float overlap = minDist - dist;
                    a.Pos = a.Pos - nrm * (overlap * 0.5f);
                    b.Pos = b.Pos + nrm * (overlap * 0.5f);

                    Vec2 va = VelocityWorld(a);
                    Vec2 vb = VelocityWorld(b);
                    float rel = Vec2.Dot(vb - va, nrm);
                    if (rel < 0f)
                    {
                        float impulse = -(1f + 0.25f) * rel * 0.5f;
                        va = (va - nrm * impulse) * 0.92f;
                        vb = (vb + nrm * impulse) * 0.92f;
                        SetVelocityWorld(a, va);
                        SetVelocityWorld(b, vb);
                        a.CarHits++;
                        b.CarHits++;
                    }
                }
            }
        }

        private static Vec2 VelocityWorld(Car c)
        {
            Vec2 fwd = Vec2.FromAngle(c.Heading);
            Vec2 right = new Vec2(fwd.Y, -fwd.X);
            return fwd * c.VLong + right * c.VLat;
        }

        private static void SetVelocityWorld(Car c, Vec2 worldVel)
        {
            Vec2 fwd = Vec2.FromAngle(c.Heading);
            Vec2 right = new Vec2(fwd.Y, -fwd.X);
            c.VLong = Vec2.Dot(worldVel, fwd);
            c.VLat = Vec2.Dot(worldVel, right);
        }

        private void UpdateTrackPose(Car c)
        {
            int sample;
            float s;
            float lat;
            float curv;
            Vec2 t;
            Vec2 n;
            Track.Nearest(c.Pos, out sample, out s, out lat, out t, out n, out curv);
            float absLat = MathUtil.Abs(lat);

            if (absLat > Track.WallOffset)
            {
                float sign = lat >= 0f ? 1f : -1f;
                float clamped = sign * Track.WallOffset;
                Vec2 center;
                Vec2 ct;
                Vec2 cn;
                Track.PointAt(s, out center, out ct, out cn);
                c.Pos = center + cn * clamped;

                Vec2 fwd = Vec2.FromAngle(c.Heading);
                Vec2 right = new Vec2(fwd.Y, -fwd.X);
                Vec2 wv = fwd * c.VLong + right * c.VLat;
                Vec2 wallN = cn * sign;
                float vn = Vec2.Dot(wv, wallN);
                if (vn > 0f)
                {
                    wv = wv - wallN * (vn * 1.25f);
                    wv = wv * 0.78f;
                    c.VLong = Vec2.Dot(wv, fwd);
                    c.VLat = Vec2.Dot(wv, right);
                    c.WallHits++;
                }
                c.S = s;
                c.Lateral = clamped;
                c.Curvature = curv;
            }
            else
            {
                c.S = s;
                c.Lateral = lat;
                c.Curvature = curv;
            }
            SetSurface(c);
        }

        private void UpdateProgress(Car c, float prevS)
        {
            float ds = c.S - prevS;
            if (ds > _length * 0.5f) ds -= _length;
            if (ds < -_length * 0.5f) ds += _length;

            if (ds < -0.02f) c.WrongWayTicks++;
            else c.WrongWayTicks = 0;
            c.WrongWay = c.WrongWayTicks > 45;

            if (c.Finished)
            {
                c.DistanceToNextGate = 0f;
                return;
            }

            bool onRoad = MathUtil.Abs(c.Lateral) <= Track.HalfWidth + Track.ShoulderWidth;
            bool crossedFinish = ds > 0f && (prevS + ds) >= _length - 0.001f;

            if (crossedFinish)
            {
                if (c.GatesCrossed >= Track.CheckpointCount && onRoad)
                {
                    c.Lap++;
                    float lapTime = (RaceTicks - c.LapStartTick) * FixedDt;
                    c.LastLap = lapTime;
                    if (c.BestLap <= 0f || lapTime < c.BestLap) c.BestLap = lapTime;
                    c.LapStartTick = RaceTicks;
                    c.GatesCrossed = 0;
                    if (c.Lap >= Track.RaceLaps)
                    {
                        c.Finished = true;
                        c.FinishTime = RaceTicks * FixedDt;
                        c.FinishPlace = ++FinishCount;
                        if (c.FinishPlace <= FinishOrder.Length)
                        {
                            FinishOrder[c.FinishPlace - 1] = c.Index;
                        }
                    }
                }
                else
                {
                    c.GatesCrossed = 0;
                    c.LapStartTick = RaceTicks;
                }
            }
            else if (ds > 0f && c.GatesCrossed < Track.CheckpointCount)
            {
                float gateS = Track.GateS(c.GatesCrossed);
                float gateDist = gateS - prevS;
                if (gateDist < 0f) gateDist += _length;
                if (ds + 0.001f >= gateDist && onRoad)
                {
                    c.GatesCrossed++;
                }
            }

            c.DistanceToNextGate = GateDistance(c.S, c.GatesCrossed);
        }

        private void UpdateStandings()
        {
            int cc = Cars.Length;
            for (int i = 0; i < cc; i++) _order[i] = i;
            for (int i = 1; i < cc; i++)
            {
                int key = _order[i];
                int j = i - 1;
                while (j >= 0 && CompareCars(Cars[_order[j]], Cars[key]) > 0)
                {
                    _order[j + 1] = _order[j];
                    j--;
                }
                _order[j + 1] = key;
            }
            for (int i = 0; i < cc; i++)
            {
                Cars[_order[i]].Position = i + 1;
            }
        }

        private static int CompareCars(Car a, Car b)
        {
            if (a.Finished && b.Finished)
            {
                if (a.FinishPlace < b.FinishPlace) return -1;
                if (a.FinishPlace > b.FinishPlace) return 1;
            }
            else if (a.Finished) return -1;
            else if (b.Finished) return 1;

            if (a.Lap != b.Lap) return a.Lap > b.Lap ? -1 : 1;
            if (a.GatesCrossed != b.GatesCrossed) return a.GatesCrossed > b.GatesCrossed ? -1 : 1;
            if (a.DistanceToNextGate < b.DistanceToNextGate) return -1;
            if (a.DistanceToNextGate > b.DistanceToNextGate) return 1;
            return a.Index < b.Index ? -1 : (a.Index > b.Index ? 1 : 0);
        }

        /// <summary>Test/telemetry hook: place a car on the circuit at an arbitrary pose.</summary>
        public void SetCarForTest(int index, float s, float lateral, float headingOffsetRadians, float vLong, float vLat)
        {
            Car c = Cars[index];
            s %= _length;
            if (s < 0f) s += _length;
            Vec2 p;
            Vec2 t;
            Vec2 n;
            Track.PointAt(s, out p, out t, out n);
            c.Pos = p + n * lateral;
            c.Heading = MathUtil.WrapAngle(MathUtil.Atan2(t.Y, t.X) + headingOffsetRadians);
            c.VLong = vLong;
            c.VLat = vLat;
            c.Steer = 0f;
            c.S = s;
            c.Lateral = lateral;
            c.Curvature = Track.CurvatureAt(s);
            c.DistanceToNextGate = GateDistance(s, c.GatesCrossed);
            _prevS[index] = s;
            SetSurface(c);
        }

        public ulong StateHash()
        {
            ulong h = 14695981039346656037UL;
            h = HashInt(h, (int)State);
            h = HashInt(h, CountdownTicks);
            h = HashInt(h, RaceTicks);
            h = HashInt(h, FinishCount);
            h = HashInt(h, PlayerAutopilotProfile);
            for (int i = 0; i < FinishOrder.Length; i++) h = HashInt(h, FinishOrder[i]);
            for (int i = 0; i < Cars.Length; i++)
            {
                Car c = Cars[i];
                h = HashFloat(h, c.Pos.X);
                h = HashFloat(h, c.Pos.Y);
                h = HashFloat(h, c.Heading);
                h = HashFloat(h, c.VLong);
                h = HashFloat(h, c.VLat);
                h = HashFloat(h, c.Steer);
                h = HashFloat(h, c.Nitro);
                h = HashFloat(h, c.S);
                h = HashFloat(h, c.Lateral);
                h = HashFloat(h, c.DistanceToNextGate);
                h = HashInt(h, c.Lap);
                h = HashInt(h, c.GatesCrossed);
                h = HashInt(h, c.Finished ? 1 : 0);
                h = HashInt(h, c.FinishPlace);
                h = HashInt(h, c.Position);
                h = HashInt(h, c.WrongWay ? 1 : 0);
            }
            return h;
        }

        private static ulong HashInt(ulong h, int v)
        {
            h = HashByte(h, (byte)(v & 0xFF));
            h = HashByte(h, (byte)((v >> 8) & 0xFF));
            h = HashByte(h, (byte)((v >> 16) & 0xFF));
            h = HashByte(h, (byte)((v >> 24) & 0xFF));
            return h;
        }

        private static ulong HashFloat(ulong h, float v)
        {
            return HashInt(h, BitConverter.ToInt32(BitConverter.GetBytes(v), 0));
        }

        private static ulong HashByte(ulong h, byte b)
        {
            h ^= b;
            h *= 1099511628211UL;
            return h;
        }
    }
}
