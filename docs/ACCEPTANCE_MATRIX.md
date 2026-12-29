# 验收矩阵（客户 5 条标准 + 原始需求逐项对应）

> 约定：`<root>` 指题包根目录（Git 仓库根）。命令默认在 Windows PowerShell 中、于 `<root>` 执行。
> 状态分三类：**已实测**（本交付环境有日志）、**静态核对**（源码/结构检查，非运行）、**仅人工检查/未执行**（需 Unity 或人工观察，本交付方未执行）。
> 本次交付环境没有 Unity Editor，所以凡是 Play、构建、截图、画面/声音观察的条目均为“待验收方执行”，不能写成已完成。
>
> **v1.0.1 修订**：① 修复 1920×1080 车辆旋转枢轴（`GUIUtility.RotateAroundPivot` 现在收到 `offset + logical*scale` 的屏幕坐标）；② HUD `SPEED` 去掉 `*1.2`，直接显示 260/306.8；③ 仓库经买方明确授权公开交付。Unity 实机复验仍因无许可未执行，详见 `evidence/V101_VERIFICATION.md`、`docs/UNITY_SMOKE.md`。

## A. 客户验收标准 5 条

| # | 客户标准 | 交付文件 | 检查方法/命令 | 期望 | 本交付状态 |
|---|---|---|---|---|---|
| 1 | 一道完整的「赛车竞速·Unity」题：原始需求、起始工程/素材、运行环境、参考成品齐全 | `task/BRIEF.zh-CN.md`、`task/TASK.zh-CN.md`、`starter/`、`reference/`、`runtime/ENVIRONMENT.md` | 逐文件检查；`Get-ChildItem` 目录完整性；`TASK` R1–R12；`starter` 与 `reference` 各含 `Assets/`、`Packages/`、`ProjectSettings/`；`reference/Assets/Scenes/Main.unity` 存在 | 四件套齐全且非空；起始工程不含解题核心；参考工程含完整 Core 与 Unity 外壳 | 已实测（文件） |
| 2 | 参考工程能在所述环境运行，游戏可玩、任务可验收 | `reference/`、`runtime/ENVIRONMENT.md`、`docs/UNITY_SMOKE.md` | 在 Unity 2021.3.33f1 打开 `reference/` → `Main.unity` → Play，按 12 步冒烟；静态旁证：`evidence/unity-api-compile-reference.log`、`evidence/core-tests.txt`、`evidence/agent-playtest.json` | Unity 中 Console 0 error；菜单→倒计时→可操控→3 圈→结算；核心 165/165；headless 代驾 PASS | **Unity Play：仅人工检查/未执行**（无编辑器）；核心/静态编译已实测 |
| 3 | 至少一种验收材料（可执行测试或 Agent 试玩含 rubric），两种更佳 | A：`acceptance/core-tests/`；B：`docs/UNITY_SMOKE.md`；C：`playtest/AGENT_PLAYTEST.md` + `playtest/rubric.json` | A：`powershell -File .\acceptance\core-tests\run-core-tests.ps1`；C：`powershell -File .\acceptance\agent-playtest\run-agent-playtest.ps1 -RunId NB-AGENT-FINAL-14886`；B：Unity 人工执行 | A：165/165，退出码 0；C：15 项 rubric、P0 全过且归一化 ≥12/15 的阈值；B：12 步 | 已实测 A、C；B 待人工。已提供两种以上 |
| 4 | 每项验收对应原始需求，有明确达标条件 | 本文件 B/C/D 节；`task/TASK.zh-CN.md` R1–R12；`evidence/core-tests.json`（每例 ID/expected/actual） | 逐行查本矩阵的“对应文件/命令/期望”；检查测试用例是否覆盖 R1–R12、是否有“仅人工/未执行”单列 | 每个客户原始需求项 → 至少一个文件与可判定条件；不能自动验的明确单列 | 已实测（映射/测试）；人工项已单列 |
| 5 | 附工程与素材来源及授权说明 | `docs/SOURCES_AND_LICENSES.md`、`licenses/LICENSE`、`licenses/LICENSE-CC-BY-4.0.md`、`licenses/SOURCES.csv`、`README.md` | 查来源表、逐项许可、AI 训练/评测/改写/再分发授权句；查是否有第三方素材/真实数据；查许可证全文 | 来源逐项可追溯；代码 MIT、内容 CC BY 4.0；无真实数据/PII/凭证/未授权第三方内容；外部依赖只列不打包 | 已实测（文件审阅） |

## B. 原始需求逐项 → 验收

| 原始需求 | 交付内容 | 验证 | 达标条件 | 状态 |
|---|---|---|---|---|
| 「完整游戏开发题（引擎：Unity）」 | 任务、起始工程、运行环境、参考成品 | `task/`、`starter/`、`reference/`、`runtime/`；`directories` 完整性；Unity 静态编译 | 四件套齐全；Unity 脚本对 2021.3.33 引用程序集编译通过 | 已实测（文件+编译）；Unity Play 待执行 |
| 「赛车竞速；难度：困难」 | 闭合赛道、4 车 3 圈、18 检查点、漂移/氮气、碰撞、AI、HUD、音效 | `core-tests` G02–G16；`TASK` R3–R11；Unity 冒烟 | 核心 165/165；AI 三档 headless 完赛；起始自检 4/18 | 已实测（规则层）；画面/手感待 Unity |
| 「原始需求」 | `task/BRIEF.zh-CN.md` 逐字收录客户原文与验收标准 | 与平台原文人工比对；文件首段说明 | 不改写、不删节客户原文 | 已实测（已核对） |
| 「起始工程或素材」 | `starter/`：Unity 2021.3.33f1 工程、赛道数据、渲染/HUD/输入外壳、Core 空实现、初始验收 | 静态编译 `evidence/unity-api-compile-starter.log`；`run-starter-check.ps1` | 可打开可编译；初始自检 4/18（S01/S02/S03/S05 通过，其余因未实现而失败）；不含规则/物理/AI 解题实现 | 已实测（编译+自检） |
| 「可复现运行环境」 | `runtime/ENVIRONMENT.md` | 按文档在 Windows 10/11 + Unity 2021.3.33f1 执行；本环境无 Unity，只能给出替代旁证（API 编译、.NET 测试） | 版本、系统、打开/Play/构建/测试步骤齐全；无第三方包；无网络依赖 | 静态核对；Unity 部分待验收方 |
| 「参考成品」 | `reference/`：纯 C# Core + Unity 外壳 + 最小场景 + 自举 | `evidence/core-tests.txt`；`evidence/unity-api-compile-reference.log`；`docs/UNITY_SMOKE.md` | 核心 165/165；Unity 脚本静态编译通过；Unity Play 12 步中第 1–11 可玩、第 12 0 error | 核心/编译已实测；Play 待执行 |
| 「可执行测试程序（预设操作校验行为）」 | `acceptance/core-tests/`：源码、预编译 exe、run/build 脚本、README | `run-core-tests.ps1`；`--json`；`--print-hashes` | 16 组 165 例全过；每例打印 ID/expected/actual/PASS/FAIL；失败非零退出码；无需 Unity | 已实测（165/165） |
| 「Agent 试玩方案（操作说明/目标/评分 rubric）」 | `playtest/AGENT_PLAYTEST.md`、`playtest/rubric.json` | 人工阅读 + JSON 解析；`evidence/agent-playtest.*` 为 headless 代驾回放（非真人、非 Unity 画面） | 15 项 P0/P1；每项 0/1/2；P0 全过且归一化总分 ≥12/15；含操作、目标、记录要求；不称真人 | 已实测（rubric 文件 + headless 回放） |
| 「设计改版记录」 | `docs/DESIGN_ITERATIONS.md` | 文档审阅；对照 git 历史/证据 | 记录关键取舍与本次改动（AI 前视 60/90/120、地图 2048×1536、测试打印）；不编造未发生的历史 | 已实测（文档） |
| 「AI 开发轨迹」 | `docs/AI_BUILD_LOG.md` | 文档审阅；证据文件交叉核对 | 阶段、产物、验证命令与结果、限制；说明非 token 级完整日志 | 已实测（文档+证据） |
| 「试玩反馈」 | `docs/PLAYTEST_FEEDBACK.md` | 对照 `evidence/agent-playtest.*` | 记录本次 headless AI 脚本回放数据与发现/修正/限制；明确不是真人试玩 | 已实测（文档+日志） |
| 「权利与合规：来源可追溯」 | `docs/SOURCES_AND_LICENSES.md`、`licenses/SOURCES.csv` | 逐项清单 | 每个代码/内容组件有来源与许可；无第三方资产包 | 已实测（文件） |
| 「授权覆盖 AI 模型训练与评测并允许改写加工」 | `licenses/LICENSE`（MIT）、`licenses/LICENSE-CC-BY-4.0.md`、`docs/SOURCES_AND_LICENSES.md` | 查许可正文与明确授权句 | 明确允许复制、修改、再分发、AI 训练/评测/改写，保留署名/许可即可 | 已实测（文件） |
| 「不得含真实生产数据、有效凭证、个人隐私或无权对外交付的第三方内容」 | 全部交付物 | 文本搜索（e-mail、token、路径、真实公司/姓名/车牌等）；素材清单；本文件 | 无真实生产数据、凭证、隐私；无第三方图片/字体/音频/模型/数据；来源均为原创 | 已实测（审计）；见 `docs/SOURCES_AND_LICENSES.md` |
| 「开源或购买素材须附来源与许可证」 | 本包未使用开源/购买素材；Unity/.NET 仅环境 | `docs/SOURCES_AND_LICENSES.md` 第 3 节 | 如需引入外部素材，必须补充来源与许可证；本包无 | 已实测（无外部素材） |

## C. 中标承诺 / 本次交付范围核对

| 承诺 | 交付 | 状态/说明 |
|---|---|---|
| 《夜湾赤环 NIGHTBAY REDLINE》Unity 2021.3.33f1 俯视 2D 赛车题包（困难） | 全套 | 已交 |
| 玩家 + 3 AI，3 圈，3-2-1-GO | Core + 外壳 | 已实现（核心测试 G12/G11） |
| 24 控制点、约 600 采样、路宽/路肩/草地/护墙分层 | `Track.cs`、`MapRaster.cs` | 已实现（600 采样，L≈3776.84） |
| 固定 60Hz、确定性、无随机/墙钟 | `CarPhysics.cs`、`RaceSim.cs` | 已实现（G14 金标、G15 soak） |
| 18 顺序检查点 + 起终点线；漏点/逆行/越界不计圈 | `RaceSim.UpdateProgress` | 已实现（G07/G08/G09） |
| 漂移蓄氮、氮气容量/消耗/显示 | `CarPhysics`、HUD | 已实现（G05/G06） |
| 车/墙与车/车碰撞、护墙反弹、减速、不穿透 | `RaceSim` | 已实现（G10/G15） |
| AI 三档：前视 60/90/120、弯道限速、避碰 | `RaceSim.Profiles`、`AiController` | 已实现（G11） |
| 前视 60/90/120 | ROOKIE/PRO/ACE 实测值 | 已按承诺对齐本版（G11-02..04） |
| 2048×1536 赛道贴图一次预栅格化 | `ApexDriftApp.MapHeight=1536`、`MapRaster`、世界 1920×1440 | 已对齐本版；`evidence/track-map.png` 是 1024×768 完整世界预览（4:3，等比例缩小 1/2），不是贴图缓冲原尺寸 |
| 4 车旋转贴图、摄像机跟随、HUD | `ApexDriftApp` | 已实现；Unity 画面验收待执行 |
| 英文界面，无字体依赖 | IMGUI 默认字体 | 已实现 |
| 起始工程可打开、含外壳、Core 空实现、测试入口初始失败 | `starter/` | 静态编译通过；初始自检 4/18 已实测 |
| 参考工程完整，最小场景 + RuntimeInitializeOnLoadMethod | `reference/` | 静态编译通过；Unity Play 待执行 |
| 可执行测试 16 组 ≥90、165 例、预编译 exe、run 脚本 | `acceptance/core-tests/` | 165/165 已实测；每例现打印 expected/actual |
| Unity Play 冒烟 12 步 + 两个分辨率 | `docs/UNITY_SMOKE.md` | 已编写；**执行方待验收方**，本环境无 Unity |
| Agent 试玩 15 项 rubric + 操作/目标/阈值 | `playtest/` | 已编写；headless 回放已跑 |
| 15 项 P0/P1、评分 0/1/2、P0 全过且 ≥12/15 | `rubric.json` | 已定义：15 项（P0×10、P1×5），原始分 0–30，归一化分 = 原始分÷2（0–15），阈值 12/15，且所有 P0 ≥1 |
| 5 条客户验收逐项映射 | 本文件 | 已提供 |
| 来源/授权/许可全文；代码 MIT、内容 CC BY 4.0 | `licenses/`、`docs/SOURCES_AND_LICENSES.md` | 已提供 |
| 无第三方素材、无真实数据/隐私/凭证 | 全包 | 已审计（见来源文档） |
| 设计改版、AI 轨迹、试玩反馈 | `docs/` 三份 | 已提供 |
| 交付时限/返修 | 交付说明 | 实际交付时间与商务条款以平台记录为准；“1 轮范围内修订”为承诺，按平台/买方反馈执行 |
| 若窗口内取不到 Unity 环境，如实标注第 2 条未自检 | 本文档、`evidence/UNITY_STATUS.md`、最终交付说明 | 已如实标注：未执行 Unity Play/构建/截图，给复验步骤 |
| 原方案默认不公开；买方已明确授权公开交付 | GitHub 仓库可见性 | 最终交付仓库为**公开**、匿名可克隆；此前私有设置不再适用；内容/许可/验证边界不变 |
| 1920×1080 车辆旋转枢轴 / HUD 速度单位 | `ApexDriftApp`（reference+starter）、`evidence/V101_VERIFICATION.md` | 1.0.1 已修复：枢轴改屏幕坐标；HUD 不再乘 1.2。静态编译通过；**Unity 1920×1080 实机仍待验收方**（本环境无许可） |

## D. 需求 R1–R12 → 自动/人工验证

| 要求 | 自动化（无需 Unity） | 人工/Unity 验收 |
|---|---|---|
| R1 交付物/目录 | 文件清单、`docs/ACCEPTANCE_MATRIX.md`、`MANIFEST.sha256` | 买方抽查 |
| R2 环境/自举/构建 | Unity API 静态编译（`evidence/unity-api-compile-*.log`）；场景/包清单检查 | 打开/Play/构建/Console 0 error（`UNITY_SMOKE`） |
| R3 赛道/世界 | G02、G16；Track 校验 | 观察赛道/护墙/18 门/起终点 |
| R4 流程/输入 | G12（状态机/倒计时）；输入映射静态检查 | 菜单→倒计时→GO；两个分辨率 |
| R5 物理 | G03、G04、G15 | 手感、后视/转向、速度 HUD |
| R6 漂移/氮气 | G05、G06、G11 | 侧滑、氮气条/速度 |
| R7 检查点/圈/计时 | G07、G08、G09、G13 | CP/LAP/计时/最佳圈 |
| R8 碰撞/护墙/路面 | G07、G10、G15 | 撞墙/碰车、草地减速 |
| R9 AI | G09、G11 | 观察 AI 3 圈、避让、不瞬移 |
| R10 状态机/暂停/重开/结算 | G12、G13、G09 | 暂停冻结、R/Enter、结算表 |
| R11 渲染/HUD/音效 | G16（像素生成）；资产扫描（无图像/音频/字体文件） | 冒烟第 1–12 步、两分辨率、音效/静音 |
| R12 确定性/测试钩子/验收 | G14、G15、G16；`run-core-tests.ps1`；`StarterSelfCheck` | 复跑命令；查看输出与证据 |

## E. 仅人工检查 / 本交付未执行（不得写成已通过）

| 条目 | 原因 | 谁执行 | 复验方式 |
|---|---|---|---|
| 在 Unity 2021.3.33f1 打开 `reference/`，按 Play 出现菜单 | 本交付环境没有 Unity Editor/许可 | 买方/验收方 | `runtime/ENVIRONMENT.md` 第 3 节；`docs/UNITY_SMOKE.md` 第 1 步 |
| 1280×720 与 1920×1080 下 12 步冒烟、Console 0 error、画面/音效观察 | 同上 | 验收方 | `docs/UNITY_SMOKE.md` 全表 |
| Windows x64 构建与运行 | 同上 | 验收方 | `runtime/ENVIRONMENT.md` 第 3 节“构建” |
| 用真实键盘手感评估难度/可玩性 | 需要 Unity 与人工/Agent 实机 | 验收方/Agent | `playtest/AGENT_PLAYTEST.md` |
| Unity 内 Agent 试玩 rubric 打分（15 项） | 同上；本包只有 headless 回放 | 验收方/Agent | rubric + 录屏/截图/日志 |
| 1920×1080 下车辆旋转枢轴修复的实机复验 | 本环境无 Unity 许可；交付方仅完成源码修正、静态编译与矩阵推导 | 验收方 | `docs/UNITY_SMOKE.md` 第 3、5、6、12 步；`evidence/V101_VERIFICATION.md` |
| 第三方平台/许可证环境（Unity Personal 许可、显卡驱动） | 不随包 | 验收方 | 环境说明 |

## F. 可复现的实跑命令汇总

```powershell
# A. 核心测试（不依赖 Unity）：预期 165/165、退出码 0
powershell -ExecutionPolicy Bypass -File .\acceptance\core-tests\run-core-tests.ps1

# A2. 从源码重建核心测试（可选）：需要 Windows 自带 csc.exe
powershell -ExecutionPolicy Bypass -File .\acceptance\core-tests\run-core-tests.ps1 -Rebuild

# B. 起始工程自检（不依赖 Unity）：起始 4/18 FAIL；参考核心 18/18 PASS
powershell -ExecutionPolicy Bypass -File .\acceptance\starter-check\run-starter-check.ps1
powershell -ExecutionPolicy Bypass -File .\acceptance\starter-check\run-starter-check.ps1 -UseReference

# C. Headless AI 脚本试玩：预期 AGENT_PLAYTEST PASS
powershell -ExecutionPolicy Bypass -File .\acceptance\agent-playtest\run-agent-playtest.ps1 -RunId NB-AGENT-FINAL-14886

# D. Unity 引用程序集静态编译（需自备 2021.3.33 引用 DLL；不随包分发）
powershell -ExecutionPolicy Bypass -File .\acceptance\unity-api-compile\compile-unity-scripts.ps1 -Project reference -UnityAssemblies <dir>
powershell -ExecutionPolicy Bypass -File .\acceptance\unity-api-compile\compile-unity-scripts.ps1 -Project starter -UnityAssemblies <dir>

# E. Unity 验收（需 Unity 2021.3.33f1）：见 docs/UNITY_SMOKE.md
```

## G. 交付渠道说明

- 本单原投标方案写“默认不公开：按平台私有归档交付，不擅自建公开仓库”；**买方已明确授权本单公开交付**。
- 最终交付仓库为公开 `https://github.com/laisy25/clawhunt-14886-nightbay-redline-public`（匿名可克隆；固定提交见交付正文）；不再依赖平台附件、私有仓库或协作授权。此前私有设置不再适用。
- 公开交付只改变访问方式：代码 MIT、原创内容 CC BY 4.0、客户原文归属、来源/授权与验证边界均不变；仓库只含题包与来源/许可文件。

