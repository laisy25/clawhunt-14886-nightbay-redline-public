# C-辅助：headless AI 脚本代驾回放

这不是 Unity 内的正式 Agent 试玩（正式方案见 `playtest/AGENT_PLAYTEST.md`），也不是真人试玩。它只在纯 C# 规则层运行，用于：

1. 证明玩家车辆可以仅通过 `RaceSim.PlayerInput` 通道、按固定策略完成 3 圈并进前二；
2. 写出一份可复现的轨迹/摘要（2 Hz CSV + JSON），供验收方对照；
3. 给 Unity 内试玩提供难度/走线参考。

## 使用

```powershell
# 题包根目录
powershell -ExecutionPolicy Bypass -File .\acceptance\agent-playtest\run-agent-playtest.ps1 -RunId NB-AGENT-FINAL-14886
# 可选： -Rebuild  重新编译 AgentPlaytest.exe； -OutDir <dir> 自定义输出目录
```

构建与运行只使用 .NET Framework 4.x 的 csc/运行时；不依赖 Unity、SDK、网络。

## 输出

- `evidence/agent-playtest.txt`：控制台日志（本文生成）。
- `evidence/agent-playtest.json`：run_id/mode/seed/policy、模拟与墙钟时长、玩家与 AI 摘要、checks、事件、state_hash。
- `evidence/agent-playtest-trace.csv`：2 Hz 轨迹（tick/t/state/pos/lap/place/gates/s/lateral/speed/vlong/vlat/nitro/nitroUsed/wallHits/carHits/throttle/steer/handbrake/nitroBtn）。

## 策略与判定

- `RaceSim(3, false, 0)`；玩家策略使用 `RaceSim.Profiles[3]`（DEMO：前视 120、横向加速度 980、目标 258）；每个 tick 用 `AiController.Compute` 算输入并写入 `RaceSim.PlayerInput` 后 `Step()`。AI 车用各自档位。
- PASS 条件：3 圈完赛、名次 1–2、氮气消耗 >10、撞墙 ≤3、数值有限、名次唯一、AI 圈/门合法。
- 本次实测：run_id `NB-AGENT-FINAL-14886`，3 圈，第 2 名，48.533 s，最佳圈 15.717 s，氮气 168.667，撞墙 0，`AGENT_PLAYTEST PASS`；state_hash `5286787766758722913`。
- 注意：玩家完赛时比赛立即结束，因此 AI 可能在结算时尚未完赛；AI 的 3 圈能力由 `core-tests` G11-05/06（AI-only）单独验证。Unity 的 P11 应在“玩家不触发完赛”的单独观察轮中看 AI。

## 源码

`AgentPlaytest.cs`（console harness，约 12 KB）。它只引用 `reference/Assets/Scripts/Core` 的公开 API；不是参考规则的一部分。`build-agent-playtest.ps1` 把 Core 与 harness 编译成 exe。

## 与 Unity 验收的边界

本回放不经过 `ApexDriftApp`、IMGUI、Unity 输入、音频、场景加载或构建；不能用于给 Unity rubric 的 P01、P04、P08（视觉/手感）、P11（画面观察）、P12、P13、P14、P15 打分。不要把它写成“Agent 在 Unity 中试玩通过”。
