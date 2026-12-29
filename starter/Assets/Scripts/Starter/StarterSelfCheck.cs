using System;
using System.Collections.Generic;
using System.Globalization;
using NightbayRedline.Core;

namespace NightbayRedline.Starter
{
    /// <summary>
    /// Starter acceptance entry point. It checks the public behaviour required by
    /// task/TASK.zh-CN.md against the Core implementation in this starter project.
    /// On the untouched starter most checks fail; that is expected.
    ///
    /// In Unity press F3 in the running shell (or call StarterSelfCheck.RunAll()).
    /// Outside Unity this file also compiles into a small console runner:
    ///   csc /out:StarterCheck.exe Assets/Scripts/Core/*.cs Assets/Scripts/Starter/StarterSelfCheck.cs
    /// </summary>
    public sealed class StarterCheck
    {
        public string Id;
        public string Description;
        public string Expected;
        public string Actual;
        public bool Passed;
    }

    public sealed class StarterCheckReport
    {
        public readonly List<StarterCheck> Checks = new List<StarterCheck>();

        public int Total { get { return Checks.Count; } }
        public int Failed
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Checks.Count; i++) if (!Checks[i].Passed) n++;
                return n;
            }
        }
        public int Passed { get { return Total - Failed; } }

        public void Print()
        {
            for (int i = 0; i < Checks.Count; i++)
            {
                StarterCheck c = Checks[i];
                Console.WriteLine((c.Passed ? "[PASS] " : "[FAIL] ") + c.Id + " " + c.Description);
                Console.WriteLine("       expected: " + c.Expected);
                Console.WriteLine("       actual:   " + c.Actual);
            }
            Console.WriteLine("SUMMARY total=" + Total + " passed=" + Passed + " failed=" + Failed);
        }
    }

    public static class StarterSelfCheck
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static StarterCheckReport RunAll()
        {
            StarterCheckReport report = new StarterCheckReport();

            // S01 - the shared Track data is supplied with the starter.
            Track track = new Track();
            Check(report, "S01", "Track has 600 samples, 18 checkpoints and 3 laps",
                "count=600 gates=18 laps=3", "count=" + track.Count + " gates=" + Track.CheckpointCount + " laps=" + Track.RaceLaps,
                track.Count == 600 && Track.CheckpointCount == 18 && Track.RaceLaps == 3 && track.Length > 2500f);

            // S02 - the shared MapRaster is supplied with the starter.
            Rgba[] map = MapRaster.Render(track, 320, 240);
            int road = 0, kerb = 0, wallPixels = 0, background = 0;
            for (int i = 0; i < map.Length; i++)
            {
                if (map[i].R == MapRaster.Road.R && map[i].G == MapRaster.Road.G && map[i].B == MapRaster.Road.B) road++;
                else if (map[i].R == MapRaster.KerbRed.R && map[i].G == MapRaster.KerbRed.G) kerb++;
                else if (map[i].R == MapRaster.Wall.R && map[i].G == MapRaster.Wall.G) wallPixels++;
                else if (map[i].R == MapRaster.Background.R && map[i].G == MapRaster.Background.G) background++;
            }
            Check(report, "S02", "Map raster contains road, kerb, wall and background pixels",
                "all four colour classes > 0", "road=" + road + " kerb=" + kerb + " wall=" + wallPixels + " background=" + background,
                road > 0 && kerb > 0 && wallPixels > 0 && background > 0);

            // S03 - a new race starts in the menu.
            RaceSim fresh = new RaceSim(0, false, 0);
            Check(report, "S03", "A new simulation starts in Menu", "Menu", fresh.State.ToString(),
                fresh.State == RaceState.Menu);

            // S04 - countdown is exactly 180 ticks and then the race starts.
            RaceSim sim = new RaceSim(0, false, 0);
            sim.StartRace();
            int countdownTicks = 0;
            while (sim.State == RaceState.Countdown && countdownTicks < 400)
            {
                sim.Step();
                countdownTicks++;
            }
            Check(report, "S04", "StartRace enters Countdown and 180 ticks later it is Racing",
                "ticks=180 state=Racing", "ticks=" + countdownTicks + " state=" + sim.State,
                countdownTicks == 180 && sim.State == RaceState.Racing);

            // S05 - nothing moves while the countdown is running.
            RaceSim still = new RaceSim(0, false, 0);
            still.StartRace();
            Vec2 p0 = still.Cars[0].Pos;
            for (int i = 0; i < 60; i++) still.Step();
            Check(report, "S05", "Cars stay still during the countdown",
                "position delta = 0", F((still.Cars[0].Pos - p0).Length),
                still.State == RaceState.Countdown && (still.Cars[0].Pos - p0).Length < 1e-4f);

            // S06 - throttle accelerates from rest.
            RaceSim accel = StartSingle();
            accel.PlayerInput = new CarInput(1f, 0f, false, false);
            for (int i = 0; i < 120; i++) accel.Step();
            Check(report, "S06", "Full throttle from rest for 2 s reaches more than 80 speed units",
                "speed > 80", F(accel.Cars[0].Speed), accel.Cars[0].Speed > 80f);

            // S07 - braking slows the car down.
            RaceSim brake = StartSingle();
            brake.SetCarForTest(0, 100f, 0f, 0f, 200f, 0f);
            brake.PlayerInput = new CarInput(-1f, 0f, false, false);
            for (int i = 0; i < 30; i++) brake.Step();
            Check(report, "S07", "Braking from speed 200 for 0.5 s slows below 150",
                "speed < 150", F(brake.Cars[0].Speed), brake.Cars[0].Speed < 150f);

            // S08 - reverse gear.
            RaceSim reverse = StartSingle();
            reverse.PlayerInput = new CarInput(-1f, 0f, false, false);
            for (int i = 0; i < 120; i++) reverse.Step();
            Check(report, "S08", "Reverse throttle from rest produces VLong < -20",
                "VLong < -20", F(reverse.Cars[0].VLong), reverse.Cars[0].VLong < -20f);

            // S09 - steering changes heading.
            RaceSim steer = StartSingle();
            steer.SetCarForTest(0, 100f, 0f, 0f, 120f, 0f);
            float heading0 = steer.Cars[0].Heading;
            steer.PlayerInput = new CarInput(0f, 1f, false, false);
            for (int i = 0; i < 30; i++) steer.Step();
            float turned = MathUtil.Abs(MathUtil.WrapAngle(steer.Cars[0].Heading - heading0));
            Check(report, "S09", "Steering at speed changes heading by more than 0.05 rad",
                "|delta heading| > 0.05", F(turned), turned > 0.05f);

            // S10 - handbrake produces a slide.
            RaceSim drift = StartSingle();
            drift.SetCarForTest(0, 100f, 0f, 0f, 160f, 0f);
            drift.PlayerInput = new CarInput(1f, 1f, true, false);
            bool sawDrift = false;
            float maxLat = 0f;
            for (int i = 0; i < 40; i++)
            {
                drift.Step();
                if (drift.Cars[0].Drifting) sawDrift = true;
                float lat = MathUtil.Abs(drift.Cars[0].VLat);
                if (lat > maxLat) maxLat = lat;
            }
            Check(report, "S10", "Handbrake plus steering produces drift with |VLat| > 12",
                "Drifting=true and max |VLat| > 12", "Drifting=" + sawDrift + " max|VLat|=" + F(maxLat),
                sawDrift && maxLat > 12f);

            // S11 - drifting charges nitro.
            RaceSim charge = StartSingle();
            charge.SetCarForTest(0, 100f, 0f, 0f, 160f, 0f);
            charge.PlayerInput = new CarInput(1f, 1f, true, false);
            for (int i = 0; i < 60; i++) charge.Step();
            Check(report, "S11", "Drifting charges the nitro tank above 0.5",
                "Nitro > 0.5", F(charge.Cars[0].Nitro), charge.Cars[0].Nitro > 0.5f);

            // S12 - nitro gives a higher top speed than the same car without nitro.
            RaceSim plain = StartSingle();
            plain.SetCarForTest(0, 100f, 0f, 0f, 200f, 0f);
            plain.Cars[0].Nitro = 100f;
            plain.PlayerInput = new CarInput(1f, 0f, false, false);
            for (int i = 0; i < 30; i++) plain.Step();
            RaceSim boosted = StartSingle();
            boosted.SetCarForTest(0, 100f, 0f, 0f, 200f, 0f);
            boosted.Cars[0].Nitro = 100f;
            boosted.PlayerInput = new CarInput(1f, 0f, false, true);
            for (int i = 0; i < 30; i++) boosted.Step();
            Check(report, "S12", "Nitro boost is faster than the same car without nitro",
                "boost speed > plain speed + 5", "plain=" + F(plain.Cars[0].Speed) + " boost=" + F(boosted.Cars[0].Speed),
                boosted.Cars[0].Speed > plain.Cars[0].Speed + 5f && boosted.Cars[0].NitroUsed > 0f);

            // S13 - 18 checkpoints then the finish line completes a lap.
            RaceSim lapSim = StartSingle();
            lapSim.SetCarForTest(0, lapSim.Track.Length - 5f, 0f, 0f, 120f, 0f);
            lapSim.Cars[0].GatesCrossed = 18;
            lapSim.Cars[0].Lap = 0;
            lapSim.Cars[0].LapStartTick = lapSim.RaceTicks;
            lapSim.PlayerInput = new CarInput(1f, 0f, false, false);
            int lapGuard = 0;
            while (lapSim.Cars[0].Lap == 0 && lapGuard < 120)
            {
                lapSim.Step();
                lapGuard++;
            }
            Check(report, "S13", "Crossing the finish line with all 18 gates counts a lap",
                "Lap=1", "Lap=" + lapSim.Cars[0].Lap, lapSim.Cars[0].Lap == 1);

            // S14 - pause freezes the race clock; restart resets the race.
            RaceSim pause = StartSingle();
            for (int i = 0; i < 10; i++) pause.Step();
            pause.TogglePause();
            int pausedTicks = pause.RaceTicks;
            for (int i = 0; i < 60; i++) pause.Step();
            bool frozen = pause.State == RaceState.Paused && pause.RaceTicks == pausedTicks;
            pause.TogglePause();
            pause.Restart();
            bool restarted = pause.State == RaceState.Countdown && pause.RaceTicks == 0;
            Check(report, "S14", "Pause freezes RaceTicks and Restart returns to Countdown at tick 0",
                "Paused with frozen clock; after Restart Countdown/0",
                "frozen=" + frozen + " restarted=" + restarted, frozen && restarted);

            // S15 - the wall clamps the car's lateral position.
            RaceSim wallSim = StartSingle();
            wallSim.SetCarForTest(0, 100f, 70f, 0f, 0f, 0f);
            wallSim.Step();
            Check(report, "S15", "A car placed beyond the wall is clamped to |Lateral| <= 60.05",
                "|Lateral| <= 60.05", F(MathUtil.Abs(wallSim.Cars[0].Lateral)),
                MathUtil.Abs(wallSim.Cars[0].Lateral) <= 60.05f);

            // S16 - two overlapping cars are separated, not left on top of each other.
            RaceSim collision = StartWithAi(1);
            collision.SetCarForTest(0, 100f, 0f, 0f, 0f, 0f);
            collision.SetCarForTest(1, 100f, 5f, 0f, 0f, 0f);
            collision.PlayerInput = CarInput.Neutral;
            collision.Step();
            float gap = (collision.Cars[1].Pos - collision.Cars[0].Pos).Length;
            Check(report, "S16", "Overlapping cars are separated to at least 16.9 units",
                "distance >= 16.9", F(gap), gap >= 16.9f);

            // S17 - the three AI profiles can complete the whole race without the player.
            RaceSim ai = new RaceSim(3, false, 0);
            ai.StartRace();
            int aiGuard = 0;
            while (ai.State == RaceState.Countdown && aiGuard < 400) { ai.Step(); aiGuard++; }
            ai.SetCarForTest(0, 100f, 55f, 0f, 0f, 0f);
            bool allAiDone = false;
            for (int i = 0; i < 60 * 180; i++)
            {
                ai.Step();
                allAiDone = true;
                for (int c = 1; c < ai.Cars.Length; c++) if (!ai.Cars[c].Finished) allAiDone = false;
                if (allAiDone) break;
            }
            Check(report, "S17", "All three AI cars finish 3 laps in a headless race",
                "all AI Finished=true within 180 s", "allAiDone=" + allAiDone,
                allAiDone);

            // S18 - identical inputs produce the same non-zero deterministic state hash.
            ulong h1 = ScriptedHash();
            ulong h2 = ScriptedHash();
            Check(report, "S18", "Two identical scripted runs produce the same non-zero state hash",
                "h1 == h2 and h1 != 0", "h1=" + h1 + " h2=" + h2,
                h1 == h2 && h1 != 0UL);

            return report;
        }

        private static RaceSim StartSingle()
        {
            RaceSim sim = new RaceSim(0, false, 0);
            sim.StartRace();
            int guard = 0;
            while (sim.State == RaceState.Countdown && guard < 400)
            {
                sim.Step();
                guard++;
            }
            return sim;
        }

        private static RaceSim StartWithAi(int aiCount)
        {
            RaceSim sim = new RaceSim(aiCount, false, 0);
            sim.StartRace();
            int guard = 0;
            while (sim.State == RaceState.Countdown && guard < 400)
            {
                sim.Step();
                guard++;
            }
            return sim;
        }

        private static ulong ScriptedHash()
        {
            RaceSim sim = StartSingle();
            for (int i = 0; i < 300; i++)
            {
                sim.PlayerInput = new CarInput(1f, (((i / 45) % 5) - 2f) * 0.3f, false, false);
                sim.Step();
            }
            return sim.StateHash();
        }

        private static void Check(StarterCheckReport report, string id, string description,
            string expected, string actual, bool passed)
        {
            StarterCheck c = new StarterCheck();
            c.Id = id;
            c.Description = description;
            c.Expected = expected;
            c.Actual = actual;
            c.Passed = passed;
            report.Checks.Add(c);
        }

        private static string F(float v)
        {
            return v.ToString("F3", Inv);
        }

#if !UNITY_5_3_OR_NEWER
        public static int Main(string[] args)
        {
            StarterCheckReport report = RunAll();
            report.Print();
            return report.Failed == 0 ? 0 : 1;
        }
#endif
    }
}
