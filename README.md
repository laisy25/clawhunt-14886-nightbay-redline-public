# 夜湾赤环 NIGHTBAY REDLINE

**Unity 2021.3.33f1 · 俯视 2D 赛车竞速 · 困难 · 完整题包 v1.0.1**

一条虚构的夜湾闭合街道环线，玩家与 3 名 AI 车手跑 3 圈；固定 60 Hz 确定性纯 C# 物理、漂移蓄氮、18 个顺序检查点、车/墙与车/车碰撞、圈时/名次、暂停/重开、键盘可玩。交付包含：原始需求、补写题面、起始工程、运行环境、参考成品、两路验收材料、设计/过程记录与来源授权。

> **重要边界**：本交付环境没有 Unity Editor/许可。**Unity 里的 Play、Windows 构建和游戏内截图未由交付方执行**；交付方实际验证的是——核心 165 例测试、起始自检 4/18 与参考核心 18/18、Unity 2021.3.33 引用程序集静态编译通过、headless AI 脚本回放 PASS。Unity 验收请按 `docs/UNITY_SMOKE.md` 与 `playtest/AGENT_PLAYTEST.md` 执行。不要把静态编译当成已运行。
>
> **v1.0.1 修订**：修复 1920×1080 下车辆旋转枢轴（`RotateAroundPivot` 改为屏幕坐标）；HUD `SPEED` 去掉 1.2 隐藏倍率（显示 260/306.8）；仓库经买方明确授权公开交付。细节与仍未执行的 Unity 实机复验见 `evidence/V101_VERIFICATION.md`、`docs/UNITY_SMOKE.md`。

## 1. 一眼看懂目录

| 路径 | 内容 |
|---|---|
| `task/BRIEF.zh-CN.md` | 客户原文 + 5 条验收标准，逐字收录 |
| `task/TASK.zh-CN.md` | 补写完整题面 R1–R12（可判定条件） |
| `starter/` | 可打开可编译的 Unity 2021.3.33f1 起始工程：外壳 + 共享数据/渲染 + Core 空实现 + F3 初始验收入口；初始 4/18 通过、14 项预期失败 |
| `reference/` | 完整 Unity 参考工程：纯 C# Core + Unity 外壳 + 最小场景 + 自举；按 Play 即运行（需 Unity） |
| `runtime/ENVIRONMENT.md` | Windows/Unity 版本、打开/Play/构建/测试/复验步骤 |
| `acceptance/core-tests/` | A：不依赖 Unity 的 16 组 165 例测试；源码、预编译 exe、run/build 脚本；每例打印 ID/expected/actual/PASS/FAIL |
| `acceptance/agent-playtest/` | C 的 headless AI 脚本回放程序（规则层，非 Unity/真人） |
| `acceptance/starter-check/` | 起始自检对照：starter core vs reference core |
| `acceptance/unity-api-compile/` | 对 Unity 2021.3.33 引用程序集做静态编译的脚本（引用 DLL 不随包） |
| `playtest/AGENT_PLAYTEST.md` + `rubric.json` | C：操作说明、目标、15 项 P0/P1 rubric、阈值与记录要求 |
| `docs/UNITY_SMOKE.md` | B：Unity Play 12 步冒烟（1280×720 / 1920×1080） |
| `docs/ACCEPTANCE_MATRIX.md` | 客户 5 条验收 + 原始需求逐项映射到文件/命令/期望；未执行项单列 |
| `docs/PROMISE.zh-CN.md` | 中标承诺技术范围与本版差异 |
| `docs/DESIGN_ITERATIONS.md` | 设计决策与改版记录 |
| `docs/AI_BUILD_LOG.md` | AI 制作轨迹（重建式，非逐 token） |
| `docs/PLAYTEST_FEEDBACK.md` | headless AI 脚本回放反馈 |
| `docs/SOURCES_AND_LICENSES.md` | 来源、授权、四件事（虚构场景/素材许可/制作人资格/制作过程）与合规审计 |
| `licenses/` | MIT、CC BY 4.0 全文与逐项来源表 |
| `evidence/` | 实跑日志、JSON、回放、编译日志、清单、索引 |
| `MANIFEST.sha256` | 除自身外全部交付文件的 SHA-256 |

## 2. 快速开始（三分钟）

在 Windows 10/11 上、题包根目录打开 PowerShell：

```powershell
# 1) 独立核心测试：不需要 Unity
powershell -ExecutionPolicy Bypass -File .\acceptance\core-tests\run-core-tests.ps1
# 预期：SUMMARY total=165 passed=165 failed=0 ...，退出码 0

# 2) 起始工程初始自检（预期失败）与参考核心对照（预期全过）
powershell -ExecutionPolicy Bypass -File .\acceptance\starter-check\run-starter-check.ps1
powershell -ExecutionPolicy Bypass -File .\acceptance\starter-check\run-starter-check.ps1 -UseReference

# 3) headless AI 脚本回放（非 Unity、非真人）
powershell -ExecutionPolicy Bypass -File .\acceptance\agent-playtest\run-agent-playtest.ps1 -RunId NB-AGENT-FINAL-14886
```

Unity 里的验收（需买方自备合法 Unity 2021.3.33f1）：

1. 打开 `reference/`，打开 `Assets/Scenes/Main.unity`，按 Play，按 `docs/UNITY_SMOKE.md` 做 12 步；重点看 1280×720 与 1920×1080 两档、Console 是否 0 error。
2. 打开 `starter/`，按 Play，按 F3 运行初始自检（预期 4/18）。
3. 完整操作/目标/评分见 `playtest/AGENT_PLAYTEST.md`；rubric 的 P0 全过且归一化 ≥12/15 才通过。

按键：`W/S` 或上下油门/刹车倒车，`A/D` 或左右转向，`Space` 手刹，`Shift` 氮气，`P/Esc` 暂停，`R` 重开，`Enter` 开始/结算回菜单，`F2` 演示自动驾驶，`M` 静音。

## 3. 本次实际测试的版本与结果

- **测试对象**：本仓库 v1.0.1 的交付工作树；最终 Git 提交号见平台交付说明（不在仓库里循环写入）。
- **核心测试**（`ApexDrift.CoreTests.exe`，.NET Framework 4.x；实测 csc 14.8.10001.0）：**165/165**，16 组，耗时约 0.13 s。日志：`evidence/core-tests.txt` / `.json`。
- **起始自检**（18 项，纯 C#）：starter core **4/18**（预期失败，exit 1）；reference core **18/18**。日志：`evidence/starter-check-starter.txt`、`evidence/starter-check-reference.txt`。
- **Unity 静态编译**：reference（13 源文件）与 starter（14 源文件）对 UnityEngine.Modules 2021.3.33 net45（66 DLL）**exit 0**。日志：`evidence/unity-api-compile-reference.log`、`evidence/unity-api-compile-starter.log`。这不等于 Unity Play 通过。
- **Headless Agent 回放**：`NB-AGENT-FINAL-14886`，3 圈、第 2 名、48.533 s、最佳圈 15.717 s、氮气消耗 168.667、撞墙 0；`AGENT_PLAYTEST PASS`。日志：`evidence/agent-playtest.*`。
- **未执行**：Unity Play、Windows 构建、游戏内截图/录屏、Unity 内 rubric、真人试玩。原因与复验步骤：`docs/UNITY_SMOKE.md`、`runtime/ENVIRONMENT.md`、`evidence/UNITY_STATUS.md`。

## 4. 关键玩法数字（与题面一致）

- 赛道：24 控制点、600 采样、长度约 **3776.84**；路半宽 46、路肩 52、护墙 60；18 门 + 起终点；3 圈。
- 车辆：固定 60 Hz；最高 260、倒车 −78；刹车 340；氮气 ×1.18 速度 / ×1.5 加速度、22/s 消耗；手刹漂移蓄氮。
- AI：ROOKIE/PRO/ACE 前视 60/90/120，目标速度 212/242/250；DEMO 前视 120；AI-only 三车全部完赛。
- 地图贴图 2048×1536 一次预栅格化；车体贴图 32×64×4；IMGUI 英文 HUD；运行时合成引擎/碰撞音。

## 5. 来源、授权、制作方式

- 本包是**原创虚构题包**：夜湾/车队/成绩/数值均为虚构；没有真实客户委托、真实城市/赛事/车队、真实车辆数据。
- 制作：**AI 代理（DeepSeek Harness）**生成、修改与验证；GitHub 账号 `laisy25` 发布。没有真人专家/设计师/工程师署名、指导或背书。
- 代码 **MIT**；其余原创内容 **CC BY 4.0**；明确允许用于 AI 模型训练、评测、改写与再分发。许可全文在 `licenses/`。
- 包内**没有**第三方图片/字体/音频/模型/数据/插件；Unity 编辑器与运行库、.NET Framework、Windows 属验收环境，不随包分发，需合法许可。
- 客户原文 `task/BRIEF.zh-CN.md` 逐字收录；该文本本身归平台/客户方，本包不重新许可它。

完整说明：`docs/SOURCES_AND_LICENSES.md`。交付/验收逐项对照：`docs/ACCEPTANCE_MATRIX.md`。

## 6. 交付通道与可见性

- 本单原投标方案写“默认不公开：按平台私有归档交付”；**买方已明确授权本单公开交付**。最终交付仓库为公开 `https://github.com/laisy25/clawhunt-14886-nightbay-redline-public`（匿名可克隆；固定提交号见交付正文）。此前私有设置不再适用。
- 本仓库只含本单的公开交付历史（不含旧私有历史），只含题包、证据与来源/许可文件；**不含** `submission.json`、内部流程记录、报价/工时、平台对话或本机绝对路径。
- 公开交付只改变访问方式；代码 MIT / 原创内容 CC BY 4.0 的署名与许可条件不变；客户原文仍归平台/客户方（见 `licenses/README.md` 的范围例外）。
