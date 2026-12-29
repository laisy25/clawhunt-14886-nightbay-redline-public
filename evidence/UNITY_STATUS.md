# Unity 运行自检状态：未执行（如实声明）

## 结论

- **参考工程在 Unity 2021.3.33f1 内的 Play、Windows 构建与游戏内截图，交付方未执行。**
- 原因：本次交付环境没有安装 Unity Editor、Unity Hub 或任何 Unity 许可；交付方不伪造运行结果，不把静态编译或核心测试写成 Unity Play 通过。
- 这是中标承诺中预留的情况：中标承诺明确“若窗口内取不到可用环境，交付时如实标注第 2 条未自检并给复验步骤，不冒充已运行”。本文件与 `docs/UNITY_SMOKE.md` 即该声明与复验步骤。
- 客户验收标准第 2 条“参考工程能在所述环境运行”**尚待验收方在 Unity 2021.3.33f1 中执行确认**；本包提供的是“可编译、核心可测、外壳按 API 编译通过”的旁证，不是 Unity 运行证明。
- **v1.0.1 修订**：复核发现 1920×1080 下 `GUIUtility.RotateAroundPivot` 用了逻辑坐标枢轴、HUD 速度有 1.2 隐藏倍率；1.0.1 已修正为屏幕坐标枢轴与核心速度显示。修正后的矩阵推导、静态编译与仍未执行的 Unity 复验见 `evidence/V101_VERIFICATION.md`；`docs/UNITY_SMOKE.md` 第 3、5、6、12 步为验收方复验点。

## 已由交付方实际完成的旁证

| 项目 | 结果 | 证据 |
|---|---|---|
| Unity 2021.3.33 官方引用程序集静态编译 reference | exit 0 | `evidence/unity-api-compile-reference.log` |
| 同上 starter | exit 0 | `evidence/unity-api-compile-starter.log` |
| 纯 C# 核心 16 组 165 例 | 165/165 | `evidence/core-tests.txt` / `.json` |
| starter 初始自检 / 参考核心对照 | 4/18（预期失败）/ 18/18 | `evidence/starter-check-starter.txt` / `-reference.txt` |
| Headless AI 脚本回放 | PASS（3 圈、第 2、撞墙 0） | `evidence/agent-playtest.*` |

**这些不能替代**：Unity 场景加载、Play、IMGUI 绘制、键盘输入、音频播放、12 步冒烟、两档分辨率、构建、帧率，以及 `playtest/rubric.json` 的 Unity 内评分。

## 验收方复验步骤（最小闭环）

1. 安装/激活合法 Unity 2021.3.33f1（revision ee5a2aa03ab2）与 Windows x64 模块。
2. 打开 `reference/`，打开 `Assets/Scenes/Main.unity`，Console 清空后按 Play；按 `docs/UNITY_SMOKE.md` 的 12 步，在 1280×720 与 1920×1080 各做一轮，记录每步 PASS/FAIL 与截图。
3. 如要构建：`File > Build Settings` → Windows x64 → 确认 `Main.unity` 在 Scenes In Build → Build；运行 exe 再做 12 步。
4. 打开 `starter/`，Play → F3，确认初始 4/18（预期失败）；实现 Core 后应 18/18。
5. 按 `playtest/AGENT_PLAYTEST.md` 跑一次 Unity 内 Agent 试玩，按 `rubric.json` 评分（P0 全过且归一化 ≥12/15）。
6. 将结果写入 `evidence/unity-smoke-<日期>.md`（或回传平台）；若失败，请给失败步骤、实际现象、复现输入、Console 原文。属于本包范围内的问题按 1 轮缺陷修正处理。

## 如交付窗口内能提供可用环境

若平台/买方能提供已激活的 Unity 2021.3.33f1 环境（本机或远程），交付方可按上述步骤补跑并把日志/截图写入本目录；这不改变已交付的核心测试/静态编译结果。未获得该环境前，本包保持“未执行”的标注。
