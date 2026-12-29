# 运行环境与复现步骤

## 1. 目标环境

| 项目 | 要求 |
|---|---|
| 操作系统 | Windows 10 或 Windows 11，x64 |
| Unity | **2021.3.33f1**（revision `ee5a2aa03ab2`），Unity Personal 或更高许可 |
| 渲染管线 | Built-in Render Pipeline（内置渲染管线） |
| 包依赖 | 仅 Unity 内置模块（`Packages/manifest.json`）；无第三方包、无网络请求、无 Asset Store 资源 |
| 输入 | 键盘（旧 Input Manager / `UnityEngine.Input`），无需手柄或触屏 |
| 显示 | 1280×720 或 1920×1080；其他 16:9 分辨率可等比缩放；逻辑分辨率 1280×720 |
| 独立测试 | Windows 10/11 自带的 .NET Framework 4.8 运行时；测试构建使用同版本自带的 C# 编译器（本次为 14.8.10001.0 / C# 5） |
| 构建工具（可选） | 上述 .NET Framework `csc.exe`；PowerShell 5.1+ |

Unity 编辑器、Unity 许可、Windows、.NET Framework 与 PowerShell 均由验收方提供，**不随包分发**。本包不包含 Unity 安装器或许可证文件。

> 本次交付的自检环境没有安装 Unity 编辑器/许可以及 Unity Hub；因此 **Unity 编辑器内的 Play、Windows 构建与游戏内截图未由交付方执行**。本包能做的是：Unity 2021.3.33f1 官方引用程序集静态编译通过、纯 C# 核心完整测试通过、Unity 外壳不依赖编辑器 API。Play/构建属于买方验收步骤，见 `docs/UNITY_SMOKE.md` 与 `evidence/UNITY_STATUS.md`。不要把静态编译当作已运行。

## 2. 校验和与目录

包根目录包含：

```
task/          BRIEF.zh-CN.md（客户原文）、TASK.zh-CN.md（R1–R12）
starter/       Unity 起始工程（外壳 + 空实现 + 初始验收入口）
reference/     Unity 参考工程（完整成品）
acceptance/    core-tests/（165 例独立测试）、starter-check/、agent-playtest/、unity-api-compile/
playtest/      AGENT_PLAYTEST.md、rubric.json
runtime/       ENVIRONMENT.md
docs/          ACCEPTANCE_MATRIX、UNITY_SMOKE、DESIGN_ITERATIONS、AI_BUILD_LOG、PLAYTEST_FEEDBACK、SOURCES_AND_LICENSES 等
licenses/      MIT、CC BY 4.0 全文
evidence/      实跑日志、JSON、回放、清单
README.md      交付总览
```

`reference/` 与 `starter/` 都是独立可打开的 Unity 工程根目录（含 `Assets/`、`Packages/`、`ProjectSettings/`）。不要把题包根目录直接作为 Unity 工程打开；请分别打开这两个子目录。

## 3. 参考工程：打开与 Play

1. 安装/启动 **Unity 2021.3.33f1**（Windows x64 模块）。可在 Unity Hub 中用 “Add project from disk” 添加 `reference/`，或者在命令行启动：  
   `"<Unity 2021.3.33f1>\Editor\Unity.exe" -projectPath "<path>\reference"`
2. 首次打开时 Unity 会导入脚本、生成 `Library/`，并补齐缺失的默认 ProjectSettings。`ProjectSettings/ProjectVersion.txt` 已固定为 2021.3.33f1，`EditorBuildSettings.asset` 已把 `Assets/Scenes/Main.unity` 加入构建列表。
3. 打开 `Assets/Scenes/Main.unity`（场景本身只有一台相机/监听器；游戏由 `RuntimeInitializeOnLoadMethod` 自动创建，不需要把脚本拖到场景）。
4. 按 **Play**。应出现 `NIGHTBAY REDLINE` 菜单；按 `Enter` 或 `Space` 开始。
5. 逐项观察见 `docs/UNITY_SMOKE.md`（12 步，1280×720 与 1920×1080 各做一轮）。重点记录 Console 是否 0 error。

说明：如果 Unity 提示 “This project was made with a different Unity version”，请确认安装的正是 2021.3.33f1；不要升级/降级后把结果当作本包验收。若编辑器询问是否启用新输入系统，请保持旧 Input Manager（本包使用 `UnityEngine.Input`）。

### 构建 Windows x64

1. `File > Build Settings...`，平台选 `Windows x64`（Standalone Windows 64-bit）。
2. 确认 `Assets/Scenes/Main.unity` 在 **Scenes In Build** 且勾选。
3. `Build`，选择空目录（例如 `Builds\NightbayRedline\`）。正常应得到 `NightbayRedline.exe`。
4. 运行生成的 exe，重复 `docs/UNITY_SMOKE.md` 的 12 步。

本交付**未执行**上述构建；不要把“脚本静态编译通过”写成“已构建”。如果构建失败，请保留完整 Console/Editor.log 和失败步骤，按 `docs/UNITY_SMOKE.md` 第 12 步记录。

## 4. 起始工程：打开与初始验收

1. 用同样方式打开 `starter/`（Unity 2021.3.33f1），打开 `Assets/Scenes/Main.unity`，按 Play。
2. 外壳会显示赛道、车辆、HUD 与黄色水印 `STARTER SHELL - CORE NOT IMPLEMENTED`。
3. 按 **F3** 运行 `StarterSelfCheck`（18 项）。未修改的起始工程预期为 **4/18 通过、14 项失败**（S01/S02/S03/S05 通过；其余因物理/规则/AI 未实现而失败）。这是设计上的初始失败，不是环境错误。
4. 在 `starter/Assets/Scripts/Core/` 实现 `CarPhysics.cs`、`RaceSim.cs`、`AiController.cs`（以及必要的常量/状态），不要引用 `UnityEngine`。公开 API 必须与 `StarterSelfCheck.cs`、`acceptance/core-tests` 和外壳保持一致。
5. 反复按 F3，直到 18/18；再运行独立核心测试（下一节）。起始工程初始 4/18 的实跑记录见 `evidence/starter-check-starter.txt`；用参考核心替换后 18/18 的记录见 `evidence/starter-check-reference.txt`。

## 5. 核心测试（不需要 Unity）

在题包根目录执行：

```powershell
powershell -ExecutionPolicy Bypass -File .\acceptance\core-tests\run-core-tests.ps1
```

- 默认运行 `acceptance\core-tests\ApexDrift.CoreTests.exe`，写 `evidence\core-tests.txt` 与 `evidence\core-tests.json`。
- 预期：`SUMMARY total=165 passed=165 failed=0 ...`，退出码 0；JSON 中 `failed` 应为 0，`total` ≥90。
- 每个用例打印 ID、描述、`expected`、`actual`、`[PASS]/[FAIL]`。
- 其他用法：
  - `...\run-core-tests.ps1 -JsonPath C:\temp\result.json -LogPath C:\temp\result.txt`
  - `...\run-core-tests.ps1 -Rebuild`（用 .NET Framework `csc.exe` 从源码重编 exe；需要包内 `reference/Assets/Scripts/Core/*.cs` 与 `Program.cs`、`RaceFixtures.cs`）
  - `...\run-core-tests.ps1 -PrintHashes`（打印确定性哈希与整场摘要）
- 只运行预编译 exe 也可以：`.\acceptance\core-tests\ApexDrift.CoreTests.exe --json result.json`，失败时返回非零退出码。
- 测试不需要 .NET SDK、NuGet、网络或 Unity。Windows 10/11 自带 .NET Framework 4.8；本次构建实际使用 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`（14.8.10001.0）。

### 起始工程 vs 参考核心（可选对照）

```powershell
powershell -ExecutionPolicy Bypass -File .\acceptance\starter-check\run-starter-check.ps1
powershell -ExecutionPolicy Bypass -File .\acceptance\starter-check\run-starter-check.ps1 -UseReference
```

前者预期 4/18、退出码 1；后者预期 18/18、退出码 0。它们只编译纯 C# 的 `StarterSelfCheck.cs` 与对应 Core，不经过 Unity。

## 6. Headless Agent 试玩（AI 脚本，不是真人）

```powershell
powershell -ExecutionPolicy Bypass -File .\acceptance\agent-playtest\run-agent-playtest.ps1 -RunId NB-AGENT-FINAL-14886
```

- 该程序仅在 `RaceSim.PlayerInput` 通道里用 DEMO 策略驾驶玩家车；输出 `evidence\agent-playtest.txt`、`.json`、`-trace.csv`。
- 预期最后一行 `AGENT_PLAYTEST PASS`，退出码 0；本次实测 3 圈、第 2 名、使用氮气、撞墙 0 次，详见 `docs/PLAYTEST_FEEDBACK.md`。
- 这只是规则层回放，不是 Unity 画面/输入/音效验收，也不是人类试玩或 LLM 实机试玩。Unity 内的 Agent 试玩 rubric 见 `playtest/AGENT_PLAYTEST.md`。

## 7. 常见问题

- **PowerShell 拒绝执行脚本**：使用 `powershell -ExecutionPolicy Bypass -File <script>`，或把策略放宽到本目录。不要修改系统全局策略。
- **找不到 csc.exe**：确认系统为 Windows 10/11 且 .NET Framework 4.x 已安装；32 位系统会让 64 位路径不存在，脚本会回退到 `Framework\v4.0.30319`。预编译 exe 不依赖 csc。
- **Unity 打开后剧本/场景丢失**：确认打开的是 `reference/` 或 `starter/` 子目录而不是题包根目录；确认 `Assets/Scenes/Main.unity` 存在。若 Package Manager 试图联网，请检查是否误删 `Packages/manifest.json`；内置模块不需要联网。
- **没有 Unity 许可**：本包不解决许可。请使用合法的 Unity Personal/Plus/Pro 许可；在无许可环境下 Unity 不会进入 Play，这与工程内容无关。
- **Console 出现 “No cameras rendering”**：参考场景已自带相机；若被删除，可重新添加 Main Camera；IMGUI 本身不依赖相机，但建议保留以免 Game 视图黑屏/提示。
- **Vulkan/显卡问题**：本包只用 IMGUI，不依赖高级图形特性；若启动异常，可在 Player Settings 使用默认图形 API；记录实际编辑器版本与显卡驱动。

## 8. 本次验证环境快照

见 `evidence/ENVIRONMENT.txt`。摘要：

- Windows 11 家庭版 中文版 10.0.26300，x64
- PowerShell 5.1.26100.10248
- .NET Framework 4.8.1（Release 534296；csc 14.8.10001.0）
- Unity 编辑器：**未安装**（因此 Play/构建/截图未执行）
- Unity 引用程序集：UnityEngine.Modules 2021.3.33，net45，66 个 DLL（只用于静态编译，不随包分发）
- 核心测试：165/165；起始自检 4/18（参考核心 18/18）；headless Agent 回放 PASS
