# Starter acceptance entry (`StarterSelfCheck`)

The starter project ships a pure-C# acceptance entry at
`starter/Assets/Scripts/Starter/StarterSelfCheck.cs` (18 checks, S01–S18).
It is the "initial acceptance entry" required through the starter: the Unity shell
runs it on **F3** and logs/overlays each failing check, and the same file compiles
as a console program outside Unity.

The check file is intentionally **not** a solution. It only asserts observable
behaviour (countdown length, acceleration, braking, reverse, steering, drift,
nitro, checkpoint/lap, pause/restart, wall clamp, car separation, AI completion,
determinism) against the shared Core API.

## Reproduce without Unity

From the package root on Windows 10/11 (PowerShell):

```powershell
powershell -ExecutionPolicy Bypass -File .\acceptance\starter-check\run-starter-check.ps1
powershell -ExecutionPolicy Bypass -File .\acceptance\starter-check\run-starter-check.ps1 -UseReference
```

The script temporarily compiles `StarterSelfCheck.cs` with the C# compiler that
ships with .NET Framework; it writes only to the system temp directory and the
requested evidence log.

| Target core | Expected | Evidence |
|---|---|---|
| `starter/Assets/Scripts/Core` | `SUMMARY total=18 passed=4 failed=14`, exit code 1 | `evidence/starter-check-starter.txt` |
| `reference/Assets/Scripts/Core` | `SUMMARY total=18 passed=18 failed=0`, exit code 0 | `evidence/starter-check-reference.txt` |

The 4 checks that pass on the untouched starter are the shared infrastructure:
track geometry (S01), map raster (S02), initial menu state (S03), and cars
staying still during the countdown (S05). Everything that depends on the
unimplemented physics, rules or AI fails. That is the intended "initially
failing" state; it is not a defect in the shell.

The same file inside Unity is compiled with `UNITY_5_3_OR_NEWER`, so its
`Main` method is excluded there and the Unity shell calls
`StarterSelfCheck.RunAll()` instead.

## Unity-side usage

1. Open `starter/` with Unity 2021.3.33f1, open `Assets/Scenes/Main.unity`, press Play.
2. Press **F3**. The shell runs all 18 checks, logs failing ids with
   expected/actual values and overlays the first ten failures for 12 seconds.
3. Implement the stubs in `starter/Assets/Scripts/Core/` and repeat until
   `18/18`. The full acceptance suite (`acceptance/core-tests`) goes much further
   (165 cases, including golden hashes) and should be run as well.

This script and the pure-C# check do **not** exercise Unity rendering, IMGUI,
input, audio or asset import. Those remain on the Unity smoke checklist.
