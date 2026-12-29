# reference/ — NIGHTBAY REDLINE 参考工程

Unity **2021.3.33f1**，Windows x64，Built-in Render Pipeline。**不需要预制体/挂载脚本**；最小场景 `Assets/Scenes/Main.unity` 只有一台相机与 AudioListener，游戏由 `ApexDriftBoot` 的 `RuntimeInitializeOnLoadMethod` 自举。

## 打开 / 运行

1. Unity Hub → Add project from disk → 选择本目录（不是题包根目录）。
2. 打开 `Assets/Scenes/Main.unity`，按 **Play**。
3. 菜单按 `Enter`（或 `Space`）开始。按键：
   - `W/S`（或 `↑/↓`）油门/刹车/倒车，`A/D`（或 `←/→`）转向；
   - `Space` 手刹，`Shift` 氮气，`P/Esc` 暂停，`R` 重开；
   - `Enter` 菜单开始 / 结算回菜单，`F2` 演示自动驾驶，`M` 静音。

完整 12 步冒烟见题包 `docs/UNITY_SMOKE.md`。构建见 `runtime/ENVIRONMENT.md`。

## 代码结构

| 文件 | 职责 |
|---|---|
| `Assets/Scripts/Core/Track.cs` | 24 控制点闭合 B 样条、600 采样、18 门/起终点、最近点查询 |
| `Assets/Scripts/Core/CarPhysics.cs` | 60 Hz 二维车辆模型：转向、抓地、手刹、氮气、路面 |
| `Assets/Scripts/Core/RaceSim.cs` | 4 车状态机、检查点/计圈、碰撞、名次、计时、状态哈希 |
| `Assets/Scripts/Core/AiController.cs` | 三档 AI 的前视/限速/避让/氮气 |
| `Assets/Scripts/Core/MapRaster.cs` | 2048×1536 赛道贴图预栅格化 |
| `Assets/Scripts/Core/SpriteRaster.cs` | 32×64 车体贴图生成 |
| `Assets/Scripts/Core/Car.cs`、`RaceTypes.cs`、`Vec2.cs`、`MathUtil.cs`、`Rgba.cs` | 状态、输入、数学 |
| `Assets/Scripts/Unity/ApexDriftBoot.cs` | 场景加载后自举 |
| `Assets/Scripts/Unity/ApexDriftApp.cs` | 固定步累加、输入、IMGUI 世界/HUD/覆盖层、合成音效 |

`Core/` 不引用 `UnityEngine`，可以脱离 Unity 编译并由 `acceptance/core-tests` 独立测试。玩法规则与数值验收见题包 `task/TASK.zh-CN.md` R3–R12。

## 资源与许可

- 无第三方包/图片/字体/音频/模型；画面与声音全部运行时生成。
- `Packages/manifest.json` 只列 Unity 内置模块；无需联网。
- 代码 MIT；内容 CC BY 4.0（见题包 `licenses/`）。
- 本项目完整记录了“Unity 编辑器未执行”的验证边界：见题包 `evidence/UNITY_STATUS.md`。打开/Play 的实机验收由买方按 `docs/UNITY_SMOKE.md` 执行。

## 首次打开说明

- `ProjectSettings/ProjectVersion.txt` 固定 2021.3.33f1；`EditorBuildSettings.asset` 已包含 `Main.unity`。
- 未携带完整的默认 `ProjectSettings/*.asset`；Unity 首次打开会生成其余默认设置。若需固定 Player Settings（公司名、产品名、窗口尺寸），请在编辑器中设置后保存。
- 若 Editor 提示升级工程或要求切换到新 Input System，请保持 2021.3.33f1 与旧 Input Manager；本工程只使用 `UnityEngine.Input`。
