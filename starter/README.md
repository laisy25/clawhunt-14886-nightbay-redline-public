# starter/ — NIGHTBAY REDLINE 起始工程

Unity **2021.3.33f1**，Windows x64，Built-in Render Pipeline。这是给解题者的**外壳 + 空实现**，可打开、可编译、可 Play，但**不含**物理/规则/AI 的解题实现；初始验收检查预期失败。

## 已提供

- `Assets/Scripts/Core/Track.cs`、`MapRaster.cs`、`SpriteRaster.cs`、`Vec2.cs`、`MathUtil.cs`、`Rgba.cs`：赛道数据与程序化图形工具（与参考工程相同）。
- `Assets/Scripts/Core/Car.cs`、`RaceTypes.cs`：车辆状态、输入、AI 档位的数据契约。
- `Assets/Scripts/Core/CarPhysics.cs`、`RaceSim.cs`、`AiController.cs`：公开接口 + TODO 空实现（`Step` 不推进物理、AI 返回空输入、`StateHash` 返回 0 等）。
- `Assets/Scripts/Unity/ApexDriftBoot.cs`、`ApexDriftApp.cs`：自举、输入、固定步累加、IMGUI 世界/HUD/覆盖层、合成音效。外壳在菜单/倒计时/结算等路径上已接好；实现 Core 后即可看到正常比赛。
- `Assets/Scripts/Starter/StarterSelfCheck.cs`：18 项 S01–S18 验收入口；Unity 内 **F3** 运行，也可脱离 Unity 编译为控制台程序。
- `Assets/Scenes/Main.unity`：最小场景；`Packages/manifest.json` 只含 Unity 内置模块；`ProjectSettings/` 固定版本与构建场景。

## 初始状态（实测）

在 Unity 里按 Play 后，底部黄色水印显示 `STARTER SHELL - CORE NOT IMPLEMENTED`；按 **F3**：

- **预期 4/18 通过、14 项失败**：S01（赛道数据）、S02（地图栅格）、S03（初始 Menu）、S05（倒计时静止）通过；S04（倒计时到 Racing）、S06–S18（物理/规则/AI/确定性等）失败。退出码在控制台版本为 1。
- 这个“初始失败”是设计要求，不是环境/编译错误。
- 对照证据：`evidence/starter-check-starter.txt`（4/18）与 `evidence/starter-check-reference.txt`（用参考核心后 18/18）。

命令（题包根目录，无需 Unity）：

```powershell
powershell -ExecutionPolicy Bypass -File .\acceptance\starter-check\run-starter-check.ps1
powershell -ExecutionPolicy Bypass -File .\acceptance\starter-check\run-starter-check.ps1 -UseReference
```

## 你要实现的

按题包 `task/TASK.zh-CN.md` R1–R12 与 `acceptance/core-tests` 的行为阈值，实现至少：

1. `CarPhysics.Step`：油门/刹车/倒车、速度相关转向、横向抓地与侧滑、手刹、路面阻力、漂移蓄氮、氮气消耗/加速、极值保护；固定 60 Hz。
2. `RaceSim`：倒计时 180 tick、4 车状态机、StartRace/Restart/ReturnToMenu/TogglePause、物理调用顺序、车-墙/车-车碰撞、18 门顺序与有效圈、圈时/最佳圈/总时间、名次、Finish、`StateHash`、`SetCarForTest` 边界。
3. `AiController`：基于前视与曲率的限速、转向、避碰、氮气；三档（60/90/120）共用物理，不瞬移。

约束：

- `Core/` 不要引用 `UnityEngine`；不要引入新包/网络/外部资源。
- 不要改 `StarterSelfCheck.cs` 来“通过”；结题前应让它在你的实现下 18/18。
- 全量验收在 `acceptance/core-tests`（16 组 165 例，含金标/确定性/AI 整场），比 starter 自检更严格；不要在 starter 里跳过它。
- 外壳的按键/渲染/HUD 已给出；如需调整也不得引入外部字体/图片/音频。

## 打开 / 运行

Unity 2021.3.33f1 → Add project from disk → 本目录；打开 `Assets/Scenes/Main.unity`，按 Play。构建与完整冒烟见题包 `runtime/ENVIRONMENT.md`、`docs/UNITY_SMOKE.md`。

第一次打开时 Unity 会生成其余默认 `ProjectSettings/*.asset`；这是预期行为。若提示切换新 Input System，请保持旧 Input Manager。

## 许可与来源

共享工具与外壳来自本单参考工程的抽取，均为原创（AI 代理制作），按 MIT（代码）/ CC BY 4.0（内容）授权，详见题包 `licenses/` 与 `docs/SOURCES_AND_LICENSES.md`。无第三方素材。
