using System;

namespace NightbayRedline.Core
{
    /// <summary>
    /// STARTER STUB. The race rules, state machine, checkpoints, collisions, standings
    /// and deterministic state hash are intentionally not implemented.
    ///
    /// The Unity shell (ApexDriftApp) already draws the track, cars, HUD and overlays
    /// and calls the methods below. Fill them in without referencing UnityEngine.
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

        public RaceSim(int aiCount, bool playerAutopilot, int autopilotProfile)
        {
            if (aiCount < 0) aiCount = 0;
            if (aiCount > 3) aiCount = 3;

            Track = new Track();
            Cars = new Car[1 + aiCount];
            for (int i = 0; i < Cars.Length; i++)
            {
                Cars[i] = new Car();
                Cars[i].Index = i;
            }
            FinishOrder = new int[Cars.Length];
            PlayerAutopilotProfile = playerAutopilot ? autopilotProfile : -1;
            PlayerInput = CarInput.Neutral;
            State = RaceState.Menu;
            CountdownTicks = 0;
            RaceTicks = 0;
            FinishCount = 0;

            // Provided scaffold: only the initial grid placement, so the shell can render
            // the four cars before the race rules are implemented.
            ResetCars();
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
                float s = Track.Length - 24f - rowOrder * 30f;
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
                c.DistanceToNextGate = 0f;
            }
            for (int i = 0; i < FinishOrder.Length; i++) FinishOrder[i] = 0;
            FinishCount = 0;
        }

        public void StartRace()
        {
            // TODO(R4/R10): Menu -> Countdown and reset the race clock.
            State = RaceState.Countdown;
            CountdownTicks = CountdownTotalTicks;
            RaceTicks = 0;
            PlayerInput = CarInput.Neutral;
        }

        public void Restart()
        {
            // TODO(R10): restart from the grid and enter Countdown.
            ResetCars();
            State = RaceState.Countdown;
            CountdownTicks = CountdownTotalTicks;
            RaceTicks = 0;
            PlayerInput = CarInput.Neutral;
        }

        public void ReturnToMenu()
        {
            // TODO(R10): reset and return to Menu.
            ResetCars();
            State = RaceState.Menu;
            CountdownTicks = 0;
            RaceTicks = 0;
            PlayerInput = CarInput.Neutral;
        }

        public void TogglePause()
        {
            // TODO(R10): Racing <-> Paused, freezing the clock while paused.
        }

        public void SetPlayerAutopilot(bool enabled, int profileIndex)
        {
            // Provided scaffold: the shell uses this only to display the AUTO indicator.
            PlayerAutopilotProfile = enabled ? profileIndex : -1;
        }

        public void Step()
        {
            // TODO(R4/R7/R8/R9/R10): countdown, fixed-step physics, collisions,
            // checkpoint/lap progress, AI, standings and the Finished transition.
        }

        /// <summary>Test/telemetry hook. Placement is provided; the rules are not.</summary>
        public void SetCarForTest(int index, float s, float lateral, float headingOffsetRadians, float vLong, float vLat)
        {
            Car c = Cars[index];
            s %= Track.Length;
            if (s < 0f) s += Track.Length;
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
        }

        public ulong StateHash()
        {
            // TODO(R12): deterministic FNV-1a hash of all rule state.
            return 0UL;
        }
    }
}
