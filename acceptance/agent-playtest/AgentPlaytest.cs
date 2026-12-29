using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using NightbayRedline.Core;

namespace NightbayRedline.Playtest
{
    /// <summary>
    /// Headless, scripted "agent" playtest. The script drives the human player car
    /// only through RaceSim.PlayerInput, using the same look-ahead policy as the
    /// in-game demo autopilot (profile index 3). It is NOT a human playtest and
    /// it does not exercise Unity input, rendering, audio or IMGUI.
    /// </summary>
    public static class AgentPlaytestMain
    {
        private const string HarnessVersion = "1.0.1";
        private const int Seed = 0;
        private const int MaxTicks = 60 * 240;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static int Main(string[] args)
        {
            string outDir = args.Length > 0 ? args[0] : ".";
            string runId = args.Length > 1 ? args[1] : "NB-AGENT-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ", Inv);
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

            Stopwatch wall = Stopwatch.StartNew();
            RaceSim sim = new RaceSim(3, false, 0);
            AiProfile profile = RaceSim.Profiles[3];
            float[] speedLimits = AiController.BuildSpeedLimits(sim.Track, profile);

            sim.StartRace();
            while (sim.State == RaceState.Countdown)
            {
                sim.PlayerInput = CarInput.Neutral;
                sim.Step();
            }

            List<string> events = new List<string>();
            List<string> trace = new List<string>();
            trace.Add("tick,t,state,pos,lap,place,gates,s,lateral,speed,vlong,vlat,nitro,nitroUsed,wallHits,carHits,throttle,steer,handbrake,nitroBtn");
            int lastLap = sim.Cars[0].Lap;
            int queuedSteps = 0;
            int tick = 0;
            string finishReason = "tick_limit";

            while (sim.State == RaceState.Racing && tick < MaxTicks)
            {
                Car p = sim.Cars[0];
                CarInput input = AiController.Compute(p, sim, profile, speedLimits);
                sim.PlayerInput = input;
                sim.Step();
                tick++;
                queuedSteps = sim.RaceTicks;

                if (sim.Cars[0].Lap != lastLap)
                {
                    lastLap = sim.Cars[0].Lap;
                    events.Add("lap_complete t=" + F(sim.RaceTicks / 60f) + " lap=" + lastLap +
                        " lastLap=" + F(sim.Cars[0].LastLap) + " place=" + sim.Cars[0].Position);
                }
                if (sim.State == RaceState.Finished)
                {
                    finishReason = "player_finished";
                }

                // 2 Hz trace plus every lap-boundary / final tick.
                if (sim.RaceTicks % 30 == 0 || sim.RaceTicks <= 1 || sim.State == RaceState.Finished)
                {
                    trace.Add(TraceLine(sim, input));
                }
            }

            wall.Stop();
            Car player = sim.Cars[0];
            bool allFinite = true;
            bool validPositions = true;
            for (int i = 0; i < sim.Cars.Length; i++)
            {
                Car c = sim.Cars[i];
                if (float.IsNaN(c.Pos.X) || float.IsInfinity(c.Pos.X) ||
                    float.IsNaN(c.Pos.Y) || float.IsInfinity(c.Pos.Y) ||
                    float.IsNaN(c.VLong) || float.IsInfinity(c.VLong) ||
                    float.IsNaN(c.VLat) || float.IsInfinity(c.VLat)) allFinite = false;
                if (c.Position < 1 || c.Position > sim.Cars.Length) validPositions = false;
            }
            for (int i = 0; i < sim.Cars.Length; i++)
                for (int j = i + 1; j < sim.Cars.Length; j++)
                    if (sim.Cars[i].Position == sim.Cars[j].Position) validPositions = false;

            bool threeLaps = player.Finished && player.Lap == Track.RaceLaps;
            bool podium = player.FinishPlace >= 1 && player.FinishPlace <= 2;
            bool usedNitro = player.NitroUsed > 10f;
            bool cleanWall = player.WallHits <= 3;
            bool aiPlausible = true;
            for (int i = 1; i < sim.Cars.Length; i++)
            {
                Car c = sim.Cars[i];
                if (c.Lap < 0 || c.Lap > 3 || c.GatesCrossed < 0 || c.GatesCrossed > 18) aiPlausible = false;
            }

            string jsonPath = Path.Combine(outDir, "agent-playtest.json");
            string csvPath = Path.Combine(outDir, "agent-playtest-trace.csv");
            File.WriteAllText(csvPath, string.Join("\n", trace.ToArray()) + "\n", new UTF8Encoding(false));
            File.WriteAllText(jsonPath, BuildJson(runId, sim, profile, wall.ElapsedMilliseconds, tick,
                finishReason, allFinite, validPositions, threeLaps, podium, usedNitro, cleanWall, aiPlausible, events),
                new UTF8Encoding(false));

            Console.WriteLine("NIGHTBAY REDLINE - headless scripted agent playtest");
            Console.WriteLine("run_id=" + runId);
            Console.WriteLine("seed=" + Seed + " (no RNG in the core; seed is recorded for format compatibility)");
            Console.WriteLine("policy=" + profile.Name + " lookahead=" + F(profile.Lookahead) + " via RaceSim.PlayerInput");
            Console.WriteLine("sim_ticks=" + sim.RaceTicks + " sim_seconds=" + F(sim.RaceTicks / 60f) +
                " wall_ms=" + wall.ElapsedMilliseconds + " trace_rows=" + (trace.Count - 1));
            Console.WriteLine("player finished=" + player.Finished + " laps=" + player.Lap + " place=" + player.FinishPlace +
                " finish=" + F(player.FinishTime) + " best=" + F(player.BestLap) +
                " nitroUsed=" + F(player.NitroUsed) + " wallHits=" + player.WallHits + " carHits=" + player.CarHits);
            for (int i = 1; i < sim.Cars.Length; i++)
            {
                Car c = sim.Cars[i];
                Console.WriteLine("ai " + c.Name + " finished=" + c.Finished + " laps=" + c.Lap + " place=" + c.FinishPlace +
                    " gates=" + c.GatesCrossed + " wallHits=" + c.WallHits + " carHits=" + c.CarHits);
            }
            Console.WriteLine("checks threeLaps=" + threeLaps + " podium=" + podium + " usedNitro=" + usedNitro +
                " cleanWall=" + cleanWall + " finite=" + allFinite + " positions=" + validPositions +
                " aiPlausible=" + aiPlausible);
            Console.WriteLine("state_hash=" + sim.StateHash());
            Console.WriteLine("wrote " + jsonPath);
            Console.WriteLine("wrote " + csvPath);

            bool pass = threeLaps && podium && usedNitro && cleanWall && allFinite && validPositions && aiPlausible;
            Console.WriteLine(pass ? "AGENT_PLAYTEST PASS" : "AGENT_PLAYTEST FAIL");
            return pass ? 0 : 2;
        }

        private static string TraceLine(RaceSim sim, CarInput input)
        {
            Car p = sim.Cars[0];
            return string.Join(",", new string[]
            {
                I(sim.RaceTicks), F(sim.RaceTicks / 60f), sim.State.ToString(), I(p.Position), I(p.Lap), I(p.FinishPlace),
                I(p.GatesCrossed), F(p.S), F(p.Lateral), F(p.Speed), F(p.VLong), F(p.VLat), F(p.Nitro), F(p.NitroUsed),
                I(p.WallHits), I(p.CarHits), F(input.Throttle), F(input.Steer),
                input.Handbrake ? "1" : "0", input.Nitro ? "1" : "0"
            });
        }

        private static string BuildJson(string runId, RaceSim sim, AiProfile profile, long wallMs, int driverTicks,
            string finishReason, bool allFinite, bool validPositions, bool threeLaps, bool podium, bool usedNitro,
            bool cleanWall, bool aiPlausible, List<string> events)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append("  \"run_id\": \"" + Escape(runId) + "\",\n");
            sb.Append("  \"harness\": \"AgentPlaytest.cs " + HarnessVersion + "\",\n");
            sb.Append("  \"mode\": \"headless_scripted_agent\",\n");
            sb.Append("  \"human_playtest\": false,\n");
            sb.Append("  \"seed\": " + Seed + ",\n");
            sb.Append("  \"deterministic_core\": true,\n");
            sb.Append("  \"policy\": {\"name\": \"" + Escape(profile.Name) + "\", \"lookahead\": " + F(profile.Lookahead) +
                      ", \"lat_accel\": " + F(profile.LatAccel) + ", \"top_speed\": " + F(profile.TopSpeed) +
                      ", \"input_channel\": \"RaceSim.PlayerInput\"},\n");
            sb.Append("  \"started_utc\": \"" + DateTime.UtcNow.ToString("o", Inv) + "\",\n");
            sb.Append("  \"wall_ms\": " + wallMs.ToString(Inv) + ",\n");
            sb.Append("  \"driver_ticks\": " + driverTicks.ToString(Inv) + ",\n");
            sb.Append("  \"sim_ticks\": " + sim.RaceTicks.ToString(Inv) + ",\n");
            sb.Append("  \"sim_seconds\": " + F(sim.RaceTicks / 60f) + ",\n");
            sb.Append("  \"finish_reason\": \"" + Escape(finishReason) + "\",\n");
            sb.Append("  \"state\": \"" + sim.State + "\",\n");
            sb.Append("  \"state_hash\": " + sim.StateHash().ToString(Inv) + ",\n");
            sb.Append("  \"player\": ");
            AppendCar(sb, sim.Cars[0]);
            sb.Append(",\n  \"ai\": [\n");
            for (int i = 1; i < sim.Cars.Length; i++)
            {
                sb.Append("    ");
                AppendCar(sb, sim.Cars[i]);
                if (i < sim.Cars.Length - 1) sb.Append(",");
                sb.Append("\n");
            }
            sb.Append("  ],\n");
            sb.Append("  \"checks\": {\n");
            sb.Append("    \"three_laps\": " + B(threeLaps) + ",\n");
            sb.Append("    \"podium_top2\": " + B(podium) + ",\n");
            sb.Append("    \"used_nitro\": " + B(usedNitro) + ",\n");
            sb.Append("    \"wall_hits_le_3\": " + B(cleanWall) + ",\n");
            sb.Append("    \"all_finite\": " + B(allFinite) + ",\n");
            sb.Append("    \"positions_unique\": " + B(validPositions) + ",\n");
            sb.Append("    \"ai_laps_valid\": " + B(aiPlausible) + "\n");
            sb.Append("  },\n");
            sb.Append("  \"events\": [");
            for (int i = 0; i < events.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append("\"" + Escape(events[i]) + "\"");
            }
            sb.Append("]\n}\n");
            return sb.ToString();
        }

        private static void AppendCar(StringBuilder sb, Car c)
        {
            sb.Append("{\"name\": \"" + Escape(c.Name) + "\", \"finished\": " + B(c.Finished) +
                      ", \"lap\": " + c.Lap.ToString(Inv) + ", \"gates\": " + c.GatesCrossed.ToString(Inv) +
                      ", \"place\": " + c.FinishPlace.ToString(Inv) + ", \"position\": " + c.Position.ToString(Inv) +
                      ", \"finish_time\": " + F(c.FinishTime) + ", \"best_lap\": " + F(c.BestLap) +
                      ", \"last_lap\": " + F(c.LastLap) + ", \"wall_hits\": " + c.WallHits.ToString(Inv) +
                      ", \"car_hits\": " + c.CarHits.ToString(Inv) + ", \"nitro_used\": " + F(c.NitroUsed) +
                      ", \"nitro_left\": " + F(c.Nitro) + "}");
        }

        private static string F(float v) { return v.ToString("F3", Inv); }
        private static string I(int v) { return v.ToString(Inv); }
        private static string B(bool v) { return v ? "true" : "false"; }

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
                else b.Append(ch);
            }
            return b.ToString();
        }
    }
}
