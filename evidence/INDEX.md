# Evidence index

交付版本：v1.0.1（1.0.0 首版 + 修订）。测试对象为本仓库 v1.0.1 交付树；最终 Git 提交号见平台交付说明（不在仓库内循环记录）。
所有证据在本机 Windows 11 x64 生成，日期 2026-12-29（Asia/Shanghai）。来源说明见 `docs/SOURCES_AND_LICENSES.md`。

| 文件 | 记录内容 | 如何重新生成 | 关键值 |
|---|---|---|---|
| `core-tests.txt` | 核心测试逐例输出（ID/expected/actual/PASS） | `acceptance/core-tests/run-core-tests.ps1` | 165/165，`SUMMARY total=165 passed=165 failed=0`，约 132 ms |
| `core-tests.json` | 同一轮机读结果（每例 id/group/description/expected/actual/pass） | 同上 | `total=165, passed=165, failed=0` |
| `starter-check-starter.txt` | starter 空实现上的 18 项自检 | `acceptance/starter-check/run-starter-check.ps1` | 4/18，14 失败（预期） |
| `starter-check-reference.txt` | 参考核心上的同一 18 项自检 | 同上加 `-UseReference` | 18/18 |
| `agent-playtest.txt` | headless AI 脚本回放控制台日志 | `acceptance/agent-playtest/run-agent-playtest.ps1 -RunId NB-AGENT-FINAL-14886` | `AGENT_PLAYTEST PASS`，3 圈，第 2，48.533 s，氮气 168.667，撞墙 0 |
| `agent-playtest.json` | 回放摘要（run_id/seed/mode/policy/车辆/checks/events/state_hash） | 同上 | state_hash `5286787766758722913` |
| `agent-playtest-trace.csv` | 2 Hz 轨迹（99 行数据） | 同上 | 玩家/AI 状态与输入 |
| `hash-probe.txt` | 确定性格与整场摘要 | `ApexDrift.CoreTests.exe --print-hashes` | demo_hash `9171892793124611062`；ai_hash `4737315451235181171`；trace600 `7939640260881850227`；trace300 `15603763380200103919` |
| `unity-api-compile-reference.log` | reference 对 2021.3.33 引用程序集（66 DLL）静态编译 | `acceptance/unity-api-compile/compile-unity-scripts.ps1 -Project reference -UnityAssemblies <dir>` | exit 0；13 源文件；临时 DLL 35,840 bytes |
| `unity-api-compile-starter.log` | starter 同项编译 | 同上 `-Project starter` | exit 0；14 源文件；临时 DLL 38,400 bytes |
| `ENVIRONMENT.txt` | 本机系统、.NET/csc、工具版本与实测结果 | 手工/命令采集 | Unity 未安装 |
| `UNITY_STATUS.md` | Unity Play/构建/截图“未执行”的声明与复验步骤 | 手工 | 未执行（无 Unity） |
| `V101_VERIFICATION.md` | v1.0.1 的 3 项修正：依据、矩阵推导与验证边界 | 手工 | 1920×1080 枢轴、HUD 速度、买方授权公开交付；Unity 实机仍待验收方 |
| `track-map.png` | MapRaster 的 1024×768 完整世界预览（4:3，非贴图原尺寸） | `tools/RenderPreview` 流程（见 `tools/README.md`） | 赛道/路肩/墙/门/起终点线 |
| `MANIFEST.sha256`（仓库根） | 除自身外全部交付文件哈希 | 打包脚本 | 用于核对交付完整性 |

## 已执行 / 未执行

- **已执行**：核心 165/165；starter 4/18 与 reference 18/18；Unity 引用程序集静态编译（reference/starter）；headless AI 脚本回放；验收与许可文件审阅。
- **未执行**：Unity Play、Windows 构建、游戏内截图/录屏、帧率/音频实测、Unity 内 Agent rubric、真人试玩、真实客户验收。原因：没有 Unity Editor/许可；不伪造。

## 版本差异说明

- **1.0.0** 相对接手时的前序成果：代码上的实质改动只有两处（AI 前视 62/90/118→60/90/120、地图贴图高 1152→1536、世界 1080→1440 以保持像素各向同性）与测试输出补 expected/actual；其余为补齐 starter、脚本、题面、文档、许可、工程骨架与证据。详见 `docs/DESIGN_ITERATIONS.md` D9 与 `docs/AI_BUILD_LOG.md`。
- **1.0.1**：修复 1920×1080 车辆旋转枢轴、HUD `SPEED` 去掉 1.2 倍率、经买方授权改为公开交付；相关证据重跑。细节见 `evidence/V101_VERIFICATION.md`。代码修复不改变核心物理、165 例结果与 Agent headless 结果；Unity 实机 Play 仍因无许可未执行。
- 不要把旧 `work/` 中的历史日志或 1.0.0 版本当成本版交付证据。
