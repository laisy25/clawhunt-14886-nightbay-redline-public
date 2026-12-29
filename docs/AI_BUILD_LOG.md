# AI 开发轨迹（构建记录）

> 性质：本交付由 AI 代理（DeepSeek Harness）在本机工具环境中生成、修改与验证，发布账号为 `laisy25`。
> 说明：这是一份**基于文件与命令记录的重建式轨迹**，不是逐 token 的完整对话日志（不包含内部商业信息）。只记录实际发生过、可从当前仓库/证据核对的动作与结果。
> 版本：1.0.1，2026-12-29（1.0.0 首版 + 1.0.1 修订）。客户端系统为 Windows 11 x64；Unity Editor 未安装。

## 阶段 0：接单与既有资料

- 输入：平台订单 #14886（客户代发子项 #05874，Unity / 赛车竞速 / 困难）、客户原文与 5 条验收标准、中标承诺、前序会话留下的 `project/`。
- 接手时 `project/` 已有：`reference/Assets/Scripts/Core/*.cs`、`reference/Assets/Scripts/Unity/*.cs`、`acceptance/core-tests/`（exe + 源码）、`evidence/`（旧测试/编译/哈希/track-map）。
- 缺口：`task/`、`starter/`、`runtime/`、`docs/`、`licenses/`、`playtest/` 为空；参考工程缺 Unity 工程骨架（Packages/ProjectSettings/Scene/meta）；测试缺运行脚本、PASS 用例不打印 expected/actual；没有 starter 自检与 headless Agent 回放；没有交付文本。
- 复核：`evidence/core-tests.txt` 显示 165/165（旧版只有 PASS 行）；`evidence/compile-check.log` 显示 Unity API 静态编译 exit 0；`evidence/hash-probe.txt` 显示 demo/ai 哈希与完赛统计。

## 阶段 1：规则核心与独立测试复核

- 读取并核对 `Track.cs`（24 CP、600 采样、18 门、3 圈）、`CarPhysics.cs`、`RaceSim.cs`、`AiController.cs`、`Car.cs`、`RaceTypes.cs`。
- 用 Windows 自带 `csc.exe`（.NET Framework 4.x，14.8.10001.0）重建测试 exe：
  `csc /nologo /optimize+ /target:exe /out:ApexDrift.CoreTests.exe Program.cs RaceFixtures.cs Core\*.cs`
- 结果：编译 exit 0；`SUMMARY total=165 passed=165 failed=0 elapsed_ms=132`。
- 接手时曾见一条历史编译错误（Program.cs 局部变量 p/t 重名），当前源码已修复并成功重编；该旧日志不进入交付证据。

## 阶段 2：按承诺修订两处实现

| 改动 | 原因 | 复核 |
|---|---|---|
| AI 前视 62/90/118 → 60/90/120 | 与中标承诺一致 | G11-02..04 更新；AI-only 仍在 180 s 内 ACE/PRO/ROOKIE 全员完赛；demo_hash 由 `8678957165833192180` 变为 `9171892793124611062`，同步更新 `GoldenDemoHash`；165/165 通过 |
| 地图贴图高度 1152 → 1536，世界高度 1080 → 1440 | 与中标承诺“2048×1536”一致，同时保持地图像素各向同性（世界 4:3，sx=sy） | Unity API 静态编译通过；165/165；G16 通过；镜头 16:9 不受影响（赛道在 y≈190–840） |

这两处是本次交付相对前序成果的实质代码改动；其它阶段以补齐交付物与证据为主。

## 阶段 3：Unity 工程骨架

- 为 `reference/` 与 `starter/` 增加：`ProjectSettings/ProjectVersion.txt`（2021.3.33f1，revision `ee5a2aa03ab2`）、`ProjectSettings/EditorBuildSettings.asset`（Main.unity 入构建列表）、`Packages/manifest.json`（只列 Unity 内置模块）、`Assets/Scenes/Main.unity`（最小场景：相机 + AudioListener，其余由 RuntimeInitializeOnLoadMethod 自举）。
- 为 `Assets/` 下的脚本、场景、文件夹生成稳定的 `.meta`（GUID 由路径 MD5 生成，每个项目内唯一）。
- 未放入 `ProjectSettings.asset` 等完整默认设置：Unity 首次打开时按版本补默认值；`ProjectVersion.txt` 固定版本，避免携带未知/过时的第三方设置。若验收环境需要严格锁定的 Player Settings，请按 `runtime/ENVIRONMENT.md` 的构建步骤在编辑器内设置并保存。
- 静态编译（UnityEngine.Modules 2021.3.33 net45，66 个 DLL）：
  - reference 13 个源文件 → exit 0，临时 DLL 35,840 bytes；
  - starter 14 个源文件 → exit 0，临时 DLL 38,400 bytes。
  - 证据：`evidence/unity-api-compile-reference.log`、`evidence/unity-api-compile-starter.log`。
- **未做**：Unity 编辑器内打开/Play/构建/截图（无 Unity Editor/许可）。没有伪造截图、Editor.log 或构建产物。

## 阶段 4：起始工程与初始验收入口

- 将共享数据/渲染/数学类复制到 starter（Track、MapRaster、SpriteRaster、MathUtil、Vec2、Rgba、Car、RaceTypes），外壳复用 `ApexDriftApp`（增加 `STARTER SHELL` 水印与 F3 自检），物理/规则/AI 置为带 TODO 的公开接口空实现。
- `StarterSelfCheck` 共 18 项（S01–S18），可 Unity 内 F3 运行，也可脱离 Unity 由 `csc` 编译成控制台程序。
- 实测：
  - 对 starter Core：`SUMMARY total=18 passed=4 failed=14`（S01/S02/S03/S05 通过；其余因空实现失败），退出码 1；
  - 对 reference Core：`SUMMARY total=18 passed=18 failed=0`，退出码 0。
- 证据：`evidence/starter-check-starter.txt`、`evidence/starter-check-reference.txt`。这条对照说明 starter 的“初始失败”来自未实现的核心，而不是编译/环境问题。

## 阶段 5：Headless Agent 试玩

- 新增 `acceptance/agent-playtest/AgentPlaytest.cs`：创建 3 AI + 玩家的 `RaceSim`，用 DEMO 档策略经 `RaceSim.PlayerInput` 逐 tick 驾驶玩家车，输出 JSON 摘要与 2 Hz CSV 轨迹。
- 实跑 `run_id=NB-AGENT-FINAL-14886`：3 圈、第 2 名、48.533 s、最佳圈 15.717 s、氮气消耗 168.667、撞墙 0、车-车碰撞 0；`AGENT_PLAYTEST PASS`，退出码 0；state_hash `5286787766758722913`。
- 明确性质：AI 脚本、headless、规则层；不是真人，不是 Unity 画面/键鼠输入，不用于替代 Unity rubric。证据：`evidence/agent-playtest.txt`、`.json`、`-trace.csv`。

## 阶段 6：文档、验收矩阵与授权

- 写 `task/BRIEF.zh-CN.md`（逐字收录）、`task/TASK.zh-CN.md`（R1–R12 可判定）、`runtime/ENVIRONMENT.md`、`playtest/`、`docs/`（ACCEPTANCE_MATRIX、UNITY_SMOKE、DESIGN_ITERATIONS、AI_BUILD_LOG、PLAYTEST_FEEDBACK、SOURCES_AND_LICENSES、PROMISE）。
- 添加 MIT 与 CC BY 4.0 全文；逐项来源表；明确 AI 训练/评测/改写/再分发授权；明确四件事（虚构场景、来源许可、制作人资格、制作过程）。
- `evidence/UNITY_STATUS.md` 如实写“Unity Play/构建未执行”，并给出复验步骤。

## 阶段 7：打包、清单与最终复核

- 生成 `MANIFEST.sha256`（除自身外的仓库文件）；`evidence/INDEX.md` 列出证据用途；运行最终一轮：
  - 核心测试 165/165；
  - starter 自检 4/18（预期失败）与 reference 自检 18/18；
  - Unity API 静态编译 reference/starter exit 0；
  - Agent headless 回放 PASS；
  - `rubric.json` JSON 语法校验；
  - 文本扫描：无真实凭据/PII/第三方图片/音频/字体（Unity 与 .NET 是运行环境，不随包）。
- 交付仓库：初始化 git、提交并发布；最终提交号写在本轮交付说明，不在仓库内再写一遍以避免“写日志又改版本”的循环。`submission.json` 只在仓库外，不放入仓库。

## 工具与环境清单（本次实际使用）

- Windows 11 x64；PowerShell 5.1；Git 2.56.1；GitHub CLI 2.100.0；Node 24.14（仅开发期预览图工具，不是运行依赖）。
- .NET Framework 4.8.1（Release 534296）；`csc.exe` 14.8.10001.0（C# 5）。
- Unity **未安装**；仅开发期使用 2021.3.33 官方引用程序集（`UnityEngine.Modules` 2021.3.33，net45，66 DLL，非随包分发）做静态编译。
- 未使用 Unity Hub、未申请/读取任何 Unity 许可或账号凭据；未访问任何客户真实系统/数据。

## 阶段 8：v1.0.1 修订记录

在 1.0.0 的复核中发现一个会阻断验收的 Unity 渲染缺陷与两项次要一致性问题；处理如下：

1. **1920×1080 车辆旋转枢轴**：复核发现 `DrawCar` 在缩放后的 `GUI.matrix` 下把逻辑坐标传给 `GUIUtility.RotateAroundPivot`。核对 Unity 2021.3 参考实现（UnityCsReference：`mat = GUI.matrix; GUI.matrix = identity; point = GUIClip.Unclip(pivotPoint); GUI.matrix = T(point)·R·T(-point)·mat`）后，确认为真。修正为 `pivot = (_offsetX + x*_scale, _offsetY + y*_scale)`；reference 与 starter 同步修改。1280×720 下 `scale=1` 原本掩盖问题，1920×1080 下 `(640,360)` 正确枢轴为 `(960,540)`。静态编译通过；具体推导、检查点和仍未执行的 Unity 限制见 `evidence/V101_VERIFICATION.md`。
2. **HUD 速度倍率**：去掉 `p.Speed * 1.2f`，HUD 显示核心速度（260 / 306.8），与 TASK/UNITY_SMOKE/rubric 一致；核心物理不变，165 例仍全过。
3. **仓库可见性**：原方案默认不公开，历经公开/私有设置；最终买方明确授权本单公开交付，使用干净的公开交付仓库（仅含本单交付提交、匿名可读），不再依赖平台附件或私有授权；详见 README 与最终交付正文。
4. 辅助改动：包版本 1.0.1；核心测试 JSON 的 suite version 与 Agent harness version 同步为 1.0.1；证据文件 `V101_VERIFICATION.md` 新增并在 INDEX 登记；所有验证日志在修正后重跑。

## 失败与修正记录（可核对）

1. 旧测试构建日志有局部变量重名错误 → 当前源码修复，重建通过；旧错误日志不入库。
2. 首次生成本仓库 `.meta` 的脚本误用了 `New-Guid`（与 PowerShell 内置 cmdlet 重名），导致 GUID 重复/为空；已改为自建 MD5 函数重新生成，校验“metas=19 unique=19”（reference）与“metas=21 unique=21”（starter）。
3. 首轮 AI 前视 62/90/118 与承诺不符 → 改 60/90/120 并更新金标。
4. 首轮地图贴图高 1152 与承诺不符 → 改 1536。
5. 首轮测试只对失败例打印 expected/actual → 改为所有用例都打印，按承诺。
6. starter 自检首次编译因 `wall` 变量与 S02 的计数变量重名失败 → 改名 `wallPixels`/`wallSim`，两目标均编译通过。
7. 交付证据中的绝对路径（含本机用户名）已在生成脚本中改为项目相对路径后重跑；不让机器路径进入公开仓库证据。

## 未执行 / 无法核对

- Unity Play、Unity 构建、游戏内截图、帧率、音频输出、真实键鼠手感：**未执行**。
- 真实客户委托/真实跨团队验收、真人试玩/专家评审：**没有**；需求由平台代发，题面是原创虚构；制作过程为 AI 代理。
- 平台私有题库全量查重、与其他订单证据的互证：未做；其他订单的处理结果不能替代本单证据。
