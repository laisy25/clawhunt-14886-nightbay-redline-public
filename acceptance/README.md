# acceptance/ — 验收材料总览

四类材料：

| 类别 | 路径 | 是否需要 Unity | 本交付实测 |
|---|---|---|---|
| **A 可执行核心测试** | `acceptance/core-tests/` | 否（Windows + .NET Framework 4.x） | 165/165，exit 0 |
| **B Unity Play 冒烟** | `docs/UNITY_SMOKE.md` | 是 | **未执行**（无 Unity 环境），待验收方按 12 步执行 |
| **C Agent 试玩** | `playtest/AGENT_PLAYTEST.md` + `playtest/rubric.json` | 是（Unity 内实际试玩）；另附 headless 规则层回放 | rubric 已交；headless 回放 PASS；Unity 试玩待验收方 |
| **起始自检对照** | `acceptance/starter-check/` | 否（纯 C#） | starter 4/18（预期失败），reference 18/18 |
| **Unity 静态编译** | `acceptance/unity-api-compile/` | 否（需自备引用 DLL） | reference/starter 均 exit 0 |

## A. 核心测试：运行与预期

```powershell
powershell -ExecutionPolicy Bypass -File .\acceptance\core-tests\run-core-tests.ps1
```

- 16 组 **165** 例（G01–G16）；`run-core-tests.ps1` 要求 0 失败且 `total >= 90`，否则非零退出。
- 默认输出 `evidence\core-tests.txt`（每例 ID/expected/actual/PASS|FAIL）与 `evidence\core-tests.json`（机读）。
- 只跑预编译 exe：`.\acceptance\core-tests\ApexDrift.CoreTests.exe --json <file>`；加 `--print-hashes` 可打印确定性哈希与整场摘要。
- 重建：`run-core-tests.ps1 -Rebuild` 或 `build-core-tests.ps1`；使用 Windows 自带的 .NET Framework C# 编译器，不需要 SDK/NuGet/网络。
- 详细分组与阈值：`acceptance/core-tests/README.md`。

## C. Headless Agent 回放（与 Unity 试玩分开）

```powershell
powershell -ExecutionPolicy Bypass -File .\acceptance\agent-playtest\run-agent-playtest.ps1 -RunId NB-AGENT-FINAL-14886
```

- 预期 `AGENT_PLAYTEST PASS`，退出 0；产物 `evidence\agent-playtest.txt`、`.json`、`-trace.csv`。
- 这是 AI 脚本在纯 C# 规则层/`RaceSim.PlayerInput` 通道的代驾；不是 Unity 画面/输入/音效验收，也不是真人。
- Unity 内的正式试玩按 `playtest/AGENT_PLAYTEST.md` 与 `rubric.json` 执行。

## 起始自检

```powershell
powershell -ExecutionPolicy Bypass -File .\acceptance\starter-check\run-starter-check.ps1
powershell -ExecutionPolicy Bypass -File .\acceptance\starter-check\run-starter-check.ps1 -UseReference
```

- starter 4/18、exit 1（初始失败）；reference 18/18、exit 0。
- 对应 Unity 内 F3 自检；不涉及 Unity 画面。

## Unity 静态编译（开发期旁证）

```powershell
powershell -ExecutionPolicy Bypass -File .\acceptance\unity-api-compile\compile-unity-scripts.ps1 `
  -Project reference -UnityAssemblies "<目录，内含 UnityEngine*.dll>"
powershell -ExecutionPolicy Bypass -File .\acceptance\unity-api-compile\compile-unity-scripts.ps1 `
  -Project starter -UnityAssemblies "<目录，内含 UnityEngine*.dll>"
```

- 引用程序集（Unity 2021.3.33）**不随包分发**；没有时脚本会提示并退出 2。
- 这只证明 C# 源文件可对 Unity API 编译，不证明 Unity 内 Play/构建通过。

## 状态与未执行项

- 已实测：A、starter 对照、headless 回放、Unity 引用程序集静态编译。
- 未执行：B（Unity Play 12 步）、Windows 构建、游戏内截图、Unity 内 Agent rubric；原因和验收步骤见 `docs/UNITY_SMOKE.md`、`runtime/ENVIRONMENT.md`、`evidence/UNITY_STATUS.md`。
- 未提供：真人试玩、专家评审、真实客户验收。
