# 试玩反馈（headless AI 脚本回放）

> **性质声明**：本反馈来自 `acceptance/agent-playtest` 的**纯 C# 规则层 headless 脚本代驾**，不是 Unity 画面/键鼠试玩，不是真人试玩，也不是 LLM 在 Unity 中的实机操作。
> 对应证据：`evidence/agent-playtest.txt`、`evidence/agent-playtest.json`、`evidence/agent-playtest-trace.csv`。
> Unity 内的 Agent 试玩方案与 15 项 rubric 见 `playtest/AGENT_PLAYTEST.md` / `rubric.json`，尚未由交付方执行（无 Unity）。

## 1. 本次回放

| 字段 | 值 |
|---|---|
| run_id | `NB-AGENT-FINAL-14886` |
| harness | AgentPlaytest.cs 1.0.1 |
| mode | headless_scripted_agent（`human_playtest=false`） |
| seed | 0（核心无 RNG；仅为记录格式） |
| 策略 | DEMO：前视 120、横向加速度 980、目标速度 258；经 `RaceSim.PlayerInput` 驾驶玩家车 |
| 模拟时长 | 2912 ticks = 48.533 s（墙钟 36 ms） |
| 结果 | 玩家 3 圈完赛，第 2 名；ACE 第 1（48.167 s）；PRO/ROOKIE 在玩家完赛时未完赛（第 2 圈，CP 16/12） |
| 玩家最佳圈 | 15.717 s（圈 2、3 均为 15.717） |
| 氮气 | 玩家消耗 168.667；结束时剩 17.895 |
| 碰撞 | 玩家 wallHits 0、carHits 0；三辆 AI 均 0/0 |
| 状态哈希 | `5286787766758722913`（含 `PlayerAutopilotProfile`；与 `RaceSim(3,true,3)` 的 demo_hash 不同属预期） |
| 判定 | `AGENT_PLAYTEST PASS`（3 圈、前二、使用氮气、撞墙≤3、数值有限、名次唯一、AI 圈/门合法） |

逐圈事件：

```
lap_complete t=17.100 lap=1 lastLap=15.883 place=2
lap_complete t=32.817 lap=2 lastLap=15.717 place=2
lap_complete t=48.533 lap=3 lastLap=15.717 place=2
```

## 2. 从回放观察到的行为

- 起步后 3 秒倒计时内 4 车静止，之后正常起步（核心测试 G12 也覆盖）。
- 玩家 3 圈都能完成；前两圈圈时 15.883 → 15.717，说明氮气/走线在改善；完赛时间 48.533 s，第 2 名，符合目标 G1。
- 全程无撞墙、无车-车碰撞：固定弯道限速 + 车道偏移策略足以稳定跑完；这也说明赛道宽度/护墙/碰撞逻辑没有把正常走线逼到墙上。
- 氮气有实际使用（累计 168.667，约相当于 7.7 秒满耗），符合目标 G2；结束时余量 17.895，未越界。
- 玩家完赛时 AI 尚未全部完赛（ACE 完赛，PRO/ROOKIE 仍在第 2 圈）。这是当前“玩家完赛即结束比赛”规则的直接结果；**AI 能否完整跑 3 圈由 AI-only 整场测试单独验证**：`acceptance/core-tests` G11-05/06 显示 ACE/PRO/ROOKIE 在 180 s 内全部完赛且顺序正确（时间约 48.2/50.5/54.4 s）。Unity 的 P11 观察应在“玩家停在原地、不触发完赛”的单独观察轮中做。
- 演示档（DEMO）以 258 目标速度跑 2 圈仅用 15.717 s/圈；对玩家而言要拿前二需要在弯道/漂移/氮气上保持节奏，困难度符合“困难”定位（本判断来自圈时与 AI 完赛数据，不是 Unity 手感实测）。

## 3. 发现的问题与本版处理

| 发现 | 处理 | 复核 |
|---|---|---|
| AI 前视 62/90/118 与中标承诺 60/90/120 不一致 | 改 60/90/120；重跑 G11/G14 | 165/165；AI-only 三车仍完赛 |
| 地图贴图 2048×1152 与承诺 2048×1536 不一致 | 改 1536；静态编译 | Unity API 编译 exit 0 |
| 测试只对失败例打印 expected/actual，不符合“每条打印”承诺 | 改为所有例都打印；重建 exe | `evidence/core-tests.txt` 每例 3 行 |
| 缺 starter 初始失败的可复现证据 | 新增 StarterSelfCheck（18 项）+ 两目标对照 | starter 4/18（exit 1），reference 18/18（exit 0） |
| 缺 headless 代驾回放 | 新增 harness 并实跑 | `AGENT_PLAYTEST PASS` |
| 初始交付缺题面/环境/授权/验收矩阵 | 本版补齐 | 文件清单 + `MANIFEST.sha256` |

## 4. 尚未验证、需要 Unity 实机反馈的事项

以下是 headless 回放**看不到**的，必须在 Unity 里按 `playtest/AGENT_PLAYTEST.md` 试玩才能判断：

- 菜单/倒计时/暂停/结算在 1280×720 与 1920×1080 下的可读性（P01/P12/P15）；
- 键盘输入的响应、键位冲突、输入与倒计时/暂停的边界（P02–P04、P09）；
- 手刹漂移的“可感知性”与可恢复性（P05；核心只验证了 |VLat| 数值）；
- 氮气条、速度、圈时的视觉/听觉反馈（P06/P13/P14）；
- 撞墙/车-车碰撞的观感、音效与是否穿透（P08）；
- 真实键鼠操作 3 圈进前二的难度是否合适（目标 G1–G3）；
- AI 在画面中的避让/刹车是否自然，是否出现卡墙/抖动（P11）；
- 帧率、GC、IMGUI 绘制开销（P14/P15）。

如上述任何一项在 Unity 中失败，请按失败项 ID、实际现象、复现输入与 Console/截图反馈；本交付方按 1 轮范围内缺陷修正处理。

## 5. 给后续试玩者的建议

1. 用 F2（DEMO）先看一圈参考走线，再关掉 F2 自己开；不要把 F2 成绩当作目标成绩。
2. 手刹只在小半径弯使用，直道用 Shift 氮气；漂移充电后立刻接氮气能明显压缩圈时（回放中第二/三圈 15.717 s 与第一圈 15.883 s 的差异来自此）。
3. 撞墙计数按可见事件，不按“擦墙帧数”；如果你沿墙滑行，请如实记录。
4. 若 Player 完赛时 AI 尚未完赛，结算表显示其圈/检查点是预期行为；AI 完赛能力请看单独观察轮或 `core-tests` 的 G11。
