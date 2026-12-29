using System;
using NightbayRedline.Core;

namespace NightbayRedline.Tests
{
    public sealed class CarSnap
    {
        public string Name;
        public int Position;
        public int Lap;
        public int GatesCrossed;
        public bool Finished;
        public int FinishPlace;
        public float FinishTime;
        public float BestLap;
        public float LastLap;
        public float NitroUsed;
        public int WallHits;
        public int CarHits;
        public float MaxSpeed;
    }

    public sealed class RaceSnap
    {
        public RaceState State;
        public int RaceTicks;
        public ulong Hash;
        public CarSnap[] Cars;
        public bool AllFinite;
        public bool PositionsValid;
        public bool LapsValid;
        public bool GatesValid;
        public bool NonFinishedDistanceValid;
        public float MinNonFinishedDistance;
        public float MaxAbsLateral;
        public float MaxSpeed;
    }

    public static class RaceFixtures
    {
        public const float FixedDt = CarPhysics.FixedDt;

        public static RaceSnap RunDemo()
        {
            RaceSim sim = new RaceSim(3, true, 3);
            return RunDemoInternal(sim);
        }

        private static RaceSnap RunDemoInternal(RaceSim sim)
        {
            sim.StartRace();
            RaceSnap snap = new RaceSnap();
            snap.AllFinite = true;
            snap.PositionsValid = true;
            snap.LapsValid = true;
            snap.GatesValid = true;
            snap.NonFinishedDistanceValid = true;
            snap.MinNonFinishedDistance = float.MaxValue;
            snap.MaxAbsLateral = 0f;
            snap.MaxSpeed = 0f;

            int guard = 0;
            while (sim.State != RaceState.Finished && guard < 60 * 240)
            {
                sim.Step();
                guard++;
                CaptureStep(sim, snap, false);
            }
            FinishSnapshot(sim, snap);
            return snap;
        }

        public static RaceSnap RunAiOnly()
        {
            RaceSim sim = new RaceSim(3, false, 0);
            sim.StartRace();
            while (sim.State == RaceState.Countdown) sim.Step();
            // Park the human car on the grass so the AI can be measured without a
            // stationary obstacle sitting in the racing line.
            sim.SetCarForTest(0, 100f, 55f, 0f, 0f, 0f);

            RaceSnap snap = new RaceSnap();
            snap.AllFinite = true;
            snap.PositionsValid = true;
            snap.LapsValid = true;
            snap.GatesValid = true;
            snap.NonFinishedDistanceValid = true;
            snap.MinNonFinishedDistance = float.MaxValue;
            snap.MaxAbsLateral = 0f;
            snap.MaxSpeed = 0f;

            int guard = 0;
            while (guard < 60 * 180)
            {
                sim.Step();
                guard++;
                CaptureStep(sim, snap, true);
                bool all = true;
                for (int i = 1; i < sim.Cars.Length; i++) if (!sim.Cars[i].Finished) all = false;
                if (all) break;
            }
            FinishSnapshot(sim, snap);
            return snap;
        }

        private static void CaptureStep(RaceSim sim, RaceSnap snap, bool aiOnly)
        {
            int cc = sim.Cars.Length;
            for (int i = 0; i < cc; i++)
            {
                Car c = sim.Cars[i];
                if (!Finite(c.Pos.X) || !Finite(c.Pos.Y) || !Finite(c.Heading) || !Finite(c.VLong) ||
                    !Finite(c.VLat) || !Finite(c.Steer) || !Finite(c.Nitro) || !Finite(c.S) ||
                    !Finite(c.Lateral) || !Finite(c.DistanceToNextGate))
                {
                    snap.AllFinite = false;
                }
                if (c.Lap < 0 || c.Lap > Track.RaceLaps) snap.LapsValid = false;
                if (c.GatesCrossed < 0 || c.GatesCrossed > Track.CheckpointCount) snap.GatesValid = false;
                if (c.Position < 1 || c.Position > cc) snap.PositionsValid = false;
                float a = MathUtil.Abs(c.Lateral);
                if (a > snap.MaxAbsLateral) snap.MaxAbsLateral = a;
                float sp = c.Speed;
                if (sp > snap.MaxSpeed) snap.MaxSpeed = sp;
            }
            // Unique live positions (1..cc).
            bool[] seen = new bool[cc + 1];
            for (int i = 0; i < cc; i++)
            {
                int p = sim.Cars[i].Position;
                if (p < 1 || p > cc || seen[p]) snap.PositionsValid = false;
                else seen[p] = true;
            }
            // Non-finished cars must stay separated after the collision pass.
            for (int i = 0; i < cc; i++)
            {
                if (sim.Cars[i].Finished) continue;
                for (int j = i + 1; j < cc; j++)
                {
                    if (sim.Cars[j].Finished) continue;
                    float d = Vec2.Distance(sim.Cars[i].Pos, sim.Cars[j].Pos);
                    if (d < snap.MinNonFinishedDistance) snap.MinNonFinishedDistance = d;
                    if (d < 16.9f) snap.NonFinishedDistanceValid = false;
                }
            }
        }

        private static void FinishSnapshot(RaceSim sim, RaceSnap snap)
        {
            snap.State = sim.State;
            snap.RaceTicks = sim.RaceTicks;
            snap.Hash = sim.StateHash();
            snap.Cars = new CarSnap[sim.Cars.Length];
            for (int i = 0; i < sim.Cars.Length; i++)
            {
                Car c = sim.Cars[i];
                CarSnap cs = new CarSnap();
                cs.Name = c.Name;
                cs.Position = c.Position;
                cs.Lap = c.Lap;
                cs.GatesCrossed = c.GatesCrossed;
                cs.Finished = c.Finished;
                cs.FinishPlace = c.FinishPlace;
                cs.FinishTime = c.FinishTime;
                cs.BestLap = c.BestLap;
                cs.LastLap = c.LastLap;
                cs.NitroUsed = c.NitroUsed;
                cs.WallHits = c.WallHits;
                cs.CarHits = c.CarHits;
                snap.Cars[i] = cs;
            }
        }

        public static bool Finite(float v)
        {
            return !float.IsNaN(v) && !float.IsInfinity(v);
        }

        /// <summary>Deterministic scripted input (no autopilot) used by determinism tests.</summary>
        public static ulong ScriptedSingleHash(int steps, bool differentPattern)
        {
            RaceSim sim = new RaceSim(0, false, 0);
            sim.StartRace();
            while (sim.State == RaceState.Countdown) sim.Step();
            sim.SetCarForTest(0, 80f, 0f, 0f, 0f, 0f);
            sim.Cars[0].LapStartTick = sim.RaceTicks;
            for (int i = 0; i < steps; i++)
            {
                float steer;
                if (differentPattern)
                {
                    steer = (((i / 20) % 5) - 2f) * 0.35f;
                }
                else
                {
                    steer = (((i / 30) % 4) - 1.5f) * 0.4f;
                }
                bool hb = (i / 120) % 4 == 0;
                sim.PlayerInput = new CarInput(1f, steer, hb, false);
                sim.Step();
            }
            return sim.StateHash();
        }

        public static ulong RunDemoHash()
        {
            RaceSim sim = new RaceSim(3, true, 3);
            sim.StartRace();
            int guard = 0;
            while (sim.State != RaceState.Finished && guard < 60 * 240)
            {
                sim.Step();
                guard++;
            }
            return sim.StateHash();
        }

        /// <summary>Same racing steps as ScriptedSingleHash, but with 30 paused steps inserted.</summary>
        public static ulong ScriptedSingleHashWithPause(int steps, int pauseAt)
        {
            RaceSim sim = new RaceSim(0, false, 0);
            sim.StartRace();
            while (sim.State == RaceState.Countdown) sim.Step();
            sim.SetCarForTest(0, 80f, 0f, 0f, 0f, 0f);
            sim.Cars[0].LapStartTick = sim.RaceTicks;
            for (int i = 0; i < steps; i++)
            {
                float steer = (((i / 30) % 4) - 1.5f) * 0.4f;
                bool hb = (i / 120) % 4 == 0;
                if (i == pauseAt)
                {
                    sim.TogglePause();
                    for (int k = 0; k < 30; k++) sim.Step();
                    sim.TogglePause();
                }
                sim.PlayerInput = new CarInput(1f, steer, hb, false);
                sim.Step();
            }
            return sim.StateHash();
        }
    }
}
