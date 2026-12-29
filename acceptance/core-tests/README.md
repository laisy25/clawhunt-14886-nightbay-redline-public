# A. 可执行核心测试（不依赖 Unity）

`.NET Framework 4.x` 的独立控制台程序；在 Windows 10/11 上直接用系统自带运行时运行，不需要 Unity、.NET SDK、NuGet 或网络。

## 文件

| 文件 | 用途 |
|---|---|
| `ApexDrift.CoreTests.exe` | 预编译测试程序（本次用 .NET Framework csc 14.8.10001.0 构建） |
| `Program.cs` | 16 组断言、CLI、JSON 输出（约 59 KB） |
| `RaceFixtures.cs` | 整场 demo/AI-only/脚本轨迹的固定输入夹具 |
| `build-core-tests.ps1` | 用系统 `csc.exe` 重新构建 exe（Core 源码取自 `reference/Assets/Scripts/Core`） |
| `run-core-tests.ps1` | 运行、打印、写 `evidence/core-tests.txt/.json`、校验 total ≥90 与 0 失败、返回退出码 |
| `../../reference/Assets/Scripts/Core/*.cs` | 被测的纯 C# 规则核心（不在本目录重复拷贝，避免两份漂移） |

## 运行

```powershell
# 在题包根目录
powershell -ExecutionPolicy Bypass -File .\acceptance\core-tests\run-core-tests.ps1
```

预期尾部：

```
SUMMARY total=165 passed=165 failed=0 elapsed_ms=132
Suite result: 165/165 passed, 0 failed. JSON: ...\evidence\core-tests.json
```

- 每个用例都打印：`[PASS|FAIL] <ID> <description>`、`expected: ...`、`actual: ...`。
- `--json <path>` 写出 `suite`, `version`, `timestamp_utc`, `elapsed_ms`, `total`, `passed`, `failed`, `cases[{id,group,description,expected,actual,pass}]`。
- `--print-hashes` 打印 `demo_hash`、`ai_hash`、`trace600_hash`、`trace300_hash`、整场车辆摘要（不运行断言）。
- 任一断言失败，程序返回退出码 1；`run-core-tests.ps1` 额外校验 `total>=90`。
- 默认路径：`evidence/core-tests.txt` / `evidence/core-tests.json`，可传 `-LogPath` / `-JsonPath`。
- 可用 `-Rebuild` 先重建；也可以单独运行 `build-core-tests.ps1`。

## 16 组（165 例）

| 组 | 例数 | 覆盖 |
|---|---|---|
| G01 | 8 | 向量、点积、叉积、归一化、角度、MoveTowards |
| G02 | 15 | 赛道采样数/长度/间距、绕回、起点/切线、世界边界、曲率、最近点、门位置 |
| G03 | 10 | 油门/刹车/倒车/滑行/速度上限/阻力 |
| G04 | 9 | 转向方向、速度敏感转向、横摆、转向速率、限速 |
| G05 | 9 | 手刹侧滑、漂移判定、侧滑衰减、可恢复性 |
| G06 | 9 | 氮气速度/加速度/消耗/上限/空罐/阈值/倒车不生效/漂移充能 |
| G07 | 10 | 路面/路肩/草地速度；门顺序；漏点/逆行/越界；墙面 |
| G08 | 14 | 过点状态、GatesCrossed 重置、越界/反向不计、起终点、圈 |
| G09 | 13 | 圈时、最佳圈、三次有效圈、完赛时间、AI-only 三车完赛 |
| G10 | 6 | 车-车分离、双方计数、迎面/尾随、完赛车不碰撞、整场不重叠 |
| G11 | 15 | 三档 AI 参数/顺序、AI-only 完赛、演示代驾前二/用氮气、不变量 |
| G12 | 12 | Menu→Countdown→Racing→Paused↔Racing→Finished→Menu、180 tick、冻结、重开、菜单 |
| G13 | 8 | 发车格、圈/门/距离排名、完赛排名、名次唯一 |
| G14 | 7 | 同输入同哈希、不同输入不同哈希、金标轨迹/金标 demo、暂停不改终态、双实例一致 |
| G15 | 9 | 极值与 NaN、整场不变量、60 秒 soak、门投影、墙/圈/时间非负、暂停不推进 |
| G16 | 11 | 地图像素/颜色/门/起点；小图；车体贴图尺寸/颜色/透明/占比 |

## 确定性金标

- `GoldenTrace600 = 7939640260881850227`（固定输入 600 tick，单玩家）
- `GoldenDemoHash = 9171892793124611062`（3 AI + DEMO 代驾，完整 3 圈；本版把 AI 前视对齐到 60/90/120 后的值）
- 其它哈希见 `evidence/hash-probe.txt`（本版重生成）。
- 修改物理/AI 参数后金标会变，必须同步更新常量并在 `docs/DESIGN_ITERATIONS.md`/证据中说明；不要静默改金标来“通过”。

## 实测

- 本次：`evidence/core-tests.txt`、`evidence/core-tests.json`（165/165，0 failed，~132 ms）。
- 起始工程用同一套行为检查（18 项）的对照见 `acceptance/starter-check/`。
- 本目录的测试**不覆盖** UnityEngine 渲染、输入、音频、场景加载或构建；这些在 `docs/UNITY_SMOKE.md` 中人工验收。测试通过不表示 Unity Play 已通过。
