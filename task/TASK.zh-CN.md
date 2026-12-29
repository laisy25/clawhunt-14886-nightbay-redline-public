# 《夜湾赤环 NIGHTBAY REDLINE》完整题面（R1–R12）

> 本文件是在客户原文基础上补写的可开发、可验收题面。客户原文见同目录 `BRIEF.zh-CN.md`，本文件不改写原文。
> 目标版本：**Unity 2021.3.33f1 / Windows 10 或 11 x64 / 内置渲染管线 / 纯键盘**。
> 难度：困难。交付形态：一份完整题包（任务说明 + 起始工程 + 运行环境说明 + 参考成品 + 验收材料 + 来源与授权）。
> 本项目是 **2D 俯视**赛车竞速：世界坐标与车辆物理在二维平面内计算，画面由 IMGUI 在当前屏幕空间绘制，不使用 Unity 3D 物理、不使用 Rigidbody/WheelCollider、不使用任何第三方包。

## R1 交付物与目录

必须同时提供以下内容（路径均相对题包根目录）：

| 内容 | 路径 | 最低要求 |
|---|---|---|
| 原始需求 | `task/BRIEF.zh-CN.md` | 逐字收录平台提供的客户原文与 5 条验收标准 |
| 补写题面 | `task/TASK.zh-CN.md` | 本文件 R1–R12，每条可判定 |
| 起始工程 | `starter/` | 可被 Unity 2021.3.33f1 打开、可编译；只含外壳与空实现，初始验收检查失败 |
| 运行环境 | `runtime/ENVIRONMENT.md` | 写明系统、Unity 版本、打开/Play/构建/测试步骤 |
| 参考成品 | `reference/` | 可打开、可 Play 的完整参考工程 |
| 可执行测试 | `acceptance/core-tests/` | 源码、预编译 exe、运行脚本；不依赖 Unity |
| 试玩方案 | `playtest/AGENT_PLAYTEST.md` + `playtest/rubric.json` | 操作说明、目标、15 项评分 rubric 与阈值 |
| 验收映射 | `docs/ACCEPTANCE_MATRIX.md` | 客户 5 条验收与原始需求逐项映射到文件、命令、期望值 |
| 设计/过程记录 | `docs/DESIGN_ITERATIONS.md`、`docs/AI_BUILD_LOG.md`、`docs/PLAYTEST_FEEDBACK.md` | 改版记录、AI 制作轨迹、试玩反馈 |
| 来源与授权 | `docs/SOURCES_AND_LICENSES.md`、`licenses/` | 逐项来源、MIT 与 CC BY 4.0 全文、AI 训练/评测/改写授权 |
| 证据 | `evidence/` | 测试日志、编译日志、回放、环境信息、清单；未执行项如实标注 |

验收方式：逐项检查文件存在且非空；`docs/ACCEPTANCE_MATRIX.md` 必须能引到实际文件而非空占位；`licenses/` 必须含完整许可证正文。

## R2 运行环境、自举与构建

- Unity 版本固定为 **2021.3.33f1**，Windows 10/11 x64，内置渲染管线。
- 工程只依赖 Unity 内置模块（见 `Packages/manifest.json`）；不得依赖第三方包、联网下载、外部字体/图片/音频文件。
- 参考工程必须能在编辑器中直接打开；`Assets/Scenes/Main.unity` 为最小场景。游戏由 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` 自举，无需把任何脚本挂到场景对象上。
- 按 Play 后必须出现菜单；不要求预先配置预制体、层、材质或导航网格。
- 构建目标是 Windows Standalone x64（Mono 或 IL2CPP 均可）；`Main.unity` 必须在 Build Settings 的 Scenes In Build 中。构建步骤见 `runtime/ENVIRONMENT.md`。
- 运行时不得写磁盘、不得发起网络请求、不得读取平台账号或凭据。

验收方式：
1. 在 Unity 2021.3.33f1 打开 `reference/`，Console 无编译错误；打开 `Assets/Scenes/Main.unity` 按 Play 出现菜单（人工/Unity 环境）。
2. 打开 `starter/`，Console 无编译错误；按 Play 出现带 `STARTER SHELL` 标识的外壳（人工/Unity 环境）。
3. 代码静态检查：`reference/Assets/Scripts/**` 不引用任何第三方命名空间、不调用 `Application.OpenURL`/`WWW`/`UnityWebRequest`/文件写入 API。

## R3 赛道与世界

- 一条闭合环线，24 个控制点，用闭合均匀三次 B 样条平滑后按等弧长重采样为 **600** 个采样点；总长应在 3500–4000 世界单位之间（参考值约 3776.84）。
- 世界范围 x∈[0,1920]（东）、y∈[0,1440]（北），为 4:3（与 2048×1536 地图等比例，避免像素各向异性）；起终点在底部直道，s=0 即起终点线。镜头视口 16:9（680×382.5 世界单位），赛道位于世界下部，正常比赛中镜头不会看到上部的空带。
- 赛道分层：路面半宽 46，路肩外沿 52，护墙在横向 ±60；路面/路肩/护墙外侧背景使用不同颜色（参考：路面 #2A2E36、红白路肩、护墙 #7A848E、背景 #111F18）。
- 18 个顺序检查点均布在环线上（`gateS = L*(g+1)/19`，g=0..17）；起终点线另计，不占这 18 个门。
- 起点发车格：4 辆车，玩家在第 3 排（最靠后），横向 ±17；任意车初始 s = L − 24 − 列×30（玩家列=3，即 L−114）。发车顺序为 ACE、PRO、ROOKIE、YOU。
- 地图贴图在启动时用一次遍历预栅格化为 **2048×1536** RGBA 像素（`MapRaster.Render`）；必须在世界坐标语义下正确显示（4 车、护墙、路肩、检查点、起终点格纹）。

验收方式：`acceptance/core-tests` 的 G02（600 点/总长/门位置/曲率/最近点）、G16（地图像素）；在 Unity 中观察赛道、护墙、18 门与起终点线（`docs/UNITY_SMOKE.md` 第 1、7 步）。

## R4 比赛流程与基础输入

- 状态机：`Menu → Countdown → Racing → Paused ↔ Racing → Finished → Menu`。
- 菜单：显示标题 `NIGHTBAY REDLINE`、`3 LAPS / 4 CARS / 18 CHECKPOINTS`、全部按键说明；`Enter`（或小键盘 Enter）或 `Space` 从菜单进入倒计时。
- 倒计时为 **180 个固定 tick（3 秒）**，显示 3、2、1，随后 `Racing` 开始并显示 `GO!`；倒计时期间车辆禁止移动，输入被忽略（但可被暂停/重开逻辑按 R 处理）。
- 玩家与 3 名 AI 同场，共 4 车，跑 **3 圈**。
- 键盘（输入适配层必须使用 Unity 旧输入 API，不依赖新 Input System）：
  - `W`/`↑` 油门，`S`/`↓` 刹车/倒车，`A`/`←` 左转，`D`/`→` 右转；
  - `Space` 手刹，`Shift`（左右均可）氮气，`P`/`Esc` 暂停/继续；
  - `R` 重开；`Enter`/`Space` 菜单开始；`F2` 切换演示自动驾驶；`M` 静音。
- 游戏必须能在 1280×720 与 1920×1080 两个窗口下完整显示；逻辑分辨率 1280×720，按屏幕等比缩放并居中留黑边。

验收方式：`acceptance/core-tests` 的 G12（状态机/倒计时/暂停/重开）；Unity 冒烟第 1、2、9 步与两个分辨率。

## R5 车辆物理（固定 60 Hz）

所有车辆（玩家与 AI）使用同一套确定性二维物理，步长固定为 **1/60 s**，不读取墙钟、不使用随机数、不与 Unity 物理世界交互。核心方程与参考参数如下（允许等价实现，但必须通过行为阈值的验收）：

- 坐标系：x 向右、y 向上；`heading` 以 +x 为 0，逆时针为正；`VLong` 为车身前向速度，`VLat` 为车身右向速度。
- 速度相关转向：最大转向角随速度从低速约 0.55 rad 线性降到高速约 0.085 rad（在 240 速度处封顶）；转向输入以 6 rad/s 的速率平滑；偏航角速度 `yaw = −(VLong/17)·tan(steerAngle)`，并限制在 ±2.6 rad/s。
- 油门：加速度约 165，受路面抓地系数调制（`0.35 + 0.65×surfaceGrip`）；刹车减速度约 340；倒车最大约 78，倒车加速度约 90；松油门滚动减速度约 12；速度阻力系数约 0.12。
- 普通最高速度 **260**（任何输入下的稳态上限）；倒车最低 −78。
- 横向抓地：`VLat` 每秒按 `exp(-9.5×surfaceGrip×dt)` 衰减（手刹时系数为 0.28 倍，见 R6）。
- 转向/输入被夹到 [−1,1]；NaN、无穷大输入必须被安全处理，不得污染状态。
- 玩家输入经 `RaceSim.PlayerInput`（`CarInput`）进入；AI 也必须经同一 `CarPhysics.Step`，不得瞬移或直接改位置。

验收方式：`acceptance/core-tests` 的 G03（油门/刹车/倒车/滑行/上限）、G04（转向/限速转向）、G05（侧滑/手刹）、G15（极值/NaN/区间不变量）。行为阈值：2 秒全油门后速度 >80；200 速度刹车 0.5 秒后 <90；倒车 2 秒后 VLong < −30；转向 0.5 秒后 |Δheading| > 0.1。

## R6 漂移与氮气

- 手刹（Space）在行驶中降低后轮抓地（抓地系数 ×0.28）、增大偏航响应（×1.35），并施加约 55 的纵向减速；结果必须产生明显的横向滑移（速度 160 时 0.5 秒内 |VLat| 超过 20）。
- 当 `|VLat| > 12` 且速度 >45 时进入漂移；漂移每秒按 20×(min(|VLat|,40)/40) 的速率给氮气充能，氮气上限 100。
- 氮气仅在油门>0、氮气>0 且 VLong>5 时生效：消耗 22/s，推进加速度 ×1.5，速度上限 ×1.18（约 306.8）；耗尽即停。
- HUD 必须显示氮气条（0–100），玩家只能看到自己的氮气；`NitroUsed` 等遥测字段供测试钩子读取。
- 手刹/氮气不得在倒车或静止时产生非法加速。

验收方式：`acceptance/core-tests` 的 G05（手刹侧滑）、G06（氮气：消耗、超过 260 上限、低于阈值不生效、条不越界）、G11（演示代驾至少使用一次氮气）。行为阈值：手刹 0.5 秒 |VLat| ≥ 20；氮气速度 >260。

## R7 检查点、计圈与时序

- 每圈必须按顺序通过 18 个检查点，再越过起终点线才计 1 个有效圈；共 3 圈。
- 过点条件：车辆处于路面/路肩内（`|lateral| ≤ 52`）且沿赛道方向正向越过该门（相邻 tick 的 s 增量 > 0，且越过门位置）。
- 漏点、越界（`|lateral| > 52`）或逆行（持续反向行驶超过 45 tick 即 `WrongWay=true`）不得计圈；逆序/反向穿门不得累加检查点。
- 起终点线：若过线时 `GatesCrossed < 18`，不计圈并把该圈检查点清零；若 `GatesCrossed = 18` 且在路面内，则 Lap+1、记录 LastLap、BestLap（更小者）、重置该圈起点 tick，然后检查点清零。
- 计时：`RaceTicks` 仅在 Racing 且未暂停时递增；圈时 = 本圈 tick 差 ×1/60；总时间 = 完成时的 RaceTicks×1/60；BestLap 为已完成圈的最小圈时。
- 3 圈后该车 `Finished=true`、`FinishTime`、`FinishPlace`；玩家完成时比赛从 `Racing` 转 `Finished`，之后所有车辆冻结（`Step` 不再推进），未完成 AI 保留当前圈数/检查点数显示。
- 名次排序：已完赛按 FinishPlace；未完赛按圈数 > 检查点数 > 离下一门距离更近；完全并列按车辆索引。玩家与 AI 名次唯一。

验收方式：`acceptance/core-tests` 的 G07（门/漏点/逆行/越界）、G08（GatesCrossed 状态）、G09（圈时/最佳圈/完赛）、G13（名次/发车格）、G12（Finished 冻结）。行为阈值：3 圈完赛；有效圈计时在 9.5–10.5 s（测试用近门摆位）；AI-only 的 ACE/PRO/ROOKIE 全部完赛且完赛时间递增。

## R8 碰撞、护墙与路面

- 车-墙：车辆位置相对中心线的横向距离超过 60 时，贴回护墙；若速度指向墙外，法向速度按 1.25 倍反弹并整体速度 ×0.78，记一次 `WallHits`；不得穿墙。
- 车-车：两车中心距离小于 17 时分离到至少 17（各推开一半），沿法向交换/反弹速度，两个都记 `CarHits`；已完赛车辆不再参与碰撞；不得互相穿透/叠放。
- 路面：路面 grip=1.0/speed=1.0；路肩 0.82/0.94；草地（`|lateral| > 52`）0.55/0.56。草地必须有明显减速（同油门稳态速度低于路肩，路肩低于路面）。
- 车-墙/车-车碰撞必须在每 tick 物理之后、计圈与名次之前结算。
- 碰撞必须可被玩家感知（HUD 不强制显示计数，但参考实现用 `WallHits`/`CarHits` 触发短促音效；验收以位移/速度/计数为准）。

验收方式：`acceptance/core-tests` 的 G07（路面速度序）、G10（分离、双方计数、完赛车不碰撞、整场不重叠）、G15（60 秒 soak 不越界/不 NaN）。行为阈值：分离后距离 ≥16.9；墙外位置被夹回；草地最高速度低于路面。

## R9 AI 车手

- 至少 3 档固定 AI（ROOKIE/PRO/ACE），前视距离分别为 **60 / 90 / 120**（世界单位），并具有不同的弯道限速、目标速度和横向走线；使用同一 `CarPhysics.Step`，不得瞬移、不得直接设置速度/位置（测试钩子与初始化除外）。
- 建议参数（参考实现）：弯道横向加速度 650/830/900；目标速度 212/242/250；走线偏移 −18/+18/0；ROOKIE 不用氮气，PRO/ACE 可用；全部启用车距避碰。
- AI 需根据前视曲率建立速度包络，提前刹车；遇到前方车辆应横向避让并在近距离减速；AI 必须能仅靠固定策略完成 3 圈。
- 演示自动驾驶 `F2` 使用单独的 `DEMO` 档（前视 120、目标 258、横向加速度 980），其成绩仅用于演示，不写入任何持久化成绩/排行榜（本作无排行榜与存档）。
- AI 与玩家同场时，玩家完赛即结束比赛；AI-only 场景（玩家停在草地）必须三车全部完成 3 圈。

验收方式：`acceptance/core-tests` 的 G11（档位、AI-only 完赛与顺序、演示代驾前二/使用氮气）、G09（AI 圈时合理）。行为阈值：AI-only 三车全部完赛且在 180 s 内；ACE 第一、PRO 第二、ROOKIE 第三；演示代驾（玩家位置）3 圈进前二且使用氮气。

## R10 状态机、暂停、重开与结算

- `Menu`：初始状态；`StartRace` 仅在 Menu/Finished 时有效（Countdown/Racing/Paused 时忽略）。
- `Countdown`：Step 减计时；到 0 自动进入 Racing；期间 `TogglePause` 不生效。
- `Racing`：Step 推进物理、碰撞、计圈、名次；`TogglePause` → Paused；`R` → Restart。
- `Paused`：`Step` 必须立即返回，`RaceTicks`、位置、计时、名次全部冻结；`TogglePause` 恢复 Racing。
- `Restart`：清空车辆/圈/计时/碰撞计数，回到 Countdown（180 tick），RaceTicks=0；`ReturnToMenu`：清空并回 Menu。
- `Finished`：Step 不再推进；结算界面显示名次、总时间、最佳圈、各车状态；`Enter` 回菜单，`R` 重新开始。
- 玩家完赛时 `FinishPlace` 与 `Position` 正确；AI 未完赛时显示当前圈/检查点，不伪造完赛时间。
- 暂停界面与菜单必须显示有效按键提示；暂停/结算覆盖层不遮挡关键 HUD 的可读性。

验收方式：`acceptance/core-tests` 的 G12（状态机/暂停冻结/重开/菜单）、G13（名次唯一）、G09（完赛结算）；Unity 冒烟第 9–11 步。

## R11 渲染、HUD 与运行时音效

- 参考实现必须使用运行时代码生成**全部**图形与音频，不随包提供图片/字体/音频文件：
  - 2048×1536 赛道贴图（R3），一次性预栅格化；
  - 4 辆车各一张 32×64 RGBA 车体贴图（不同主色/点缀色），按 heading 旋转绘制；
  - 摄像机以玩家为中心跟随，并夹在世界边界内，视口约 680×382.5 世界单位（16:9）。
- HUD（英文，避免字体依赖；使用 Unity 默认 IMGUI 字体，不引入字体资产）至少显示：
  - `LAP x/3`、`POS x/4`、`CP n/18`、当前圈时间（mm:ss.cc）、`SPEED n`、`NITRO` 条、`TOTAL` 与 `BEST`；
  - `SPEED` 显示核心速度数值本身（普通上限 260、氮气约 306.8），不得再乘 1.2 等隐藏显示倍率；
  - `WRONG WAY` 与 `OFF TRACK` 有明确提示。
- 车辆贴图的旋转枢轴必须换算到**屏幕坐标**后再调用 `GUIUtility.RotateAroundPivot`（该 API 以屏幕像素为输入）；在 1920×1080 等非 1 倍缩放下，不得直接传逻辑坐标枢轴。`1280×720` 与 `1920×1080` 下车辆都必须绕自身屏幕位置旋转、保持在相机视野中心，不得出现随角度漂移或位置跳变。
- 菜单/倒计时/暂停/结算覆盖层显示：标题、3-2-1-GO、PAUSED、RACE COMPLETE、名次表与操作提示。
- 音效：启动时合成至少一段循环引擎音和一段碰撞短音；音量/音高随玩家速度变化，静音键 M 生效；音频不可用时不得崩溃或阻断游戏。
- 逻辑分辨率 1280×720，按屏幕等比缩放居中；1280×720 与 1920×1080 两档下 HUD 不裁切、不重叠到不可读；车辆旋转在缩放下位置正确。

验收方式：Unity 冒烟第 1–12 步（人工观察，见 `docs/UNITY_SMOKE.md`）；静态检查 `reference/Assets` 无图片/音频/字体二进制资产（本交付只有 .cs、场景与 meta）；`acceptance/core-tests` 的 G16（车贴图与地图内容）只验证像素生成，不替代 Unity 视觉验收。

## R12 确定性、测试钩子与验收体系

- 核心不得使用 `UnityEngine`、`System.Random`、`DateTime.Now`、`Environment.TickCount`、线程、异步、文件/网络 I/O；相同初始状态 + 相同逐步输入必须产生完全相同的状态哈希。
- 必须提供测试/遥测钩子：`RaceSim.SetCarForTest(index, s, lateral, headingOffsetRad, vLong, vLat)`、`RaceSim.StateHash()`、`RaceSim.PlayerInput`、`RaceSim.Profiles`、`RaceSim.PlayerAutopilotProfile`；测试钩子不得改变正常游戏规则。
- 无参数 `Step` 的物理步长固定为 1/60；外部只能通过 `Step` 推进，不能依赖 `Time.deltaTime` 决定物理步数（外壳可以用累加器）。
- `acceptance/core-tests/ApexDrift.CoreTests.exe` 必须：
  - 16 组、至少 90 个用例；本交付为 **16 组 165 例**（G01–G16）；
  - 每例打印用例 ID、预期、实际、PASS/FAIL；
  - 支持 `--json <path>` 输出机读结果，支持 `--print-hashes` 打印确定性格；
  - 任一失败返回非零退出码；`run-core-tests.ps1` 在 0 失败时再校验用例总数 ≥90；
  - 至少覆盖：向量/角度、赛道、油门/刹车/倒车、转向/限速、侧滑/手刹、氮气、检查点顺序/漏点/逆行/越界、计圈/圈时/最佳圈、碰撞、草地、AI 三档整场、状态机/暂停/重开、名次、确定性/金标、Soak/NaN、地图/车贴图。
- `starter/` 的验收入口为 `StarterSelfCheck`（内部 18 项，F3 触发；也提供纯控制台入口）；初始应大量失败（本交付初始 4/18 通过，预期失败），以参考核心替换后应 18/18 通过。这是“起始工程初始失败”的可复现证据。
- 交付方自检（本单实际执行）与买方复验步骤分开记录在 `evidence/` 与 `runtime/ENVIRONMENT.md`；Unity Editor 内的 Play/构建若未执行必须显式标注，不得写成已执行。

验收方式：`acceptance/core-tests/run-core-tests.ps1` 退出码 0 且 `total >= 90`；`--json` 可解析且 failed=0；`evidence/core-tests.txt` 与本次实跑一致；determinism/金标用例 G14 通过。

## 非目标（不在本单范围）

- 多赛道、多模式、联机、排行榜、账号、存档、云同步、移动/主机平台、手柄/触屏、付费素材、真人配音、真人试玩视频。
- 3D 画面、真实车辆数据、真实城市 GIS 数据、任何真实品牌/车队/赛事。
- Unity 编辑器/许可证分发；本包不包含 Unity 安装器或许可。
- 对 Unity 编辑器内 Play/构建的代理执行：本环境未安装 Unity Editor，相关验收步骤由买方/验收方在合法 Unity 2021.3.33f1 环境中执行；交付中不含伪造的运行截图或日志。
