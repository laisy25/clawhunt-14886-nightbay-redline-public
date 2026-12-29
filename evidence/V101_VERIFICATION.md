# v1.0.1 验证记录：车辆旋转枢轴、HUD 速度与仓库可见性

日期：2026-12-29。基线：v1.0.0（修复前版本；本公开交付仓库仅含本单 v1.0.1 交付历史（不含旧私有历史））。
本文件记录 v1.0.1 的三项改动、可复核的推导/命令与仍未执行的 Unity 实机限制。它是版本记录，不是 Unity Play 证明。

## 1. 1920×1080 车辆旋转枢轴

### 1.1 代码与接口事实

`ApexDriftApp.OnGUI` 在绘制世界前设置：

```
GUI.matrix = Matrix4x4.TRS((_offsetX, _offsetY, 0), identity, (_scale, _scale, 1))
```

`_scale = min(Screen.width/1280, Screen.height/720)`，`_offsetX/Y` 是黑边偏移。`DrawCar` 用逻辑坐标 `(x,y)` 计算车辆中心，然后调用 `GUIUtility.RotateAroundPivot(angle, pivot)`。Unity 2021.3 的 `GUIUtility.RotateAroundPivot`（见 UnityCsReference 的 `Modules/IMGUI/GUIUtility.cs`）行为是：

```
Matrix4x4 mat = GUI.matrix;
GUI.matrix = Matrix4x4.identity;
Vector2 point = GUIClip.Unclip(pivotPoint);
Matrix4x4 newMat = Matrix4x4.TRS(point, Quaternion.Euler(0,0,angle), Vector3.one)
                 * Matrix4x4.TRS(-point, Quaternion.identity, Vector3.one);
GUI.matrix = newMat * mat;
```

因此传给它的 `pivotPoint` 是**屏幕坐标**；在 `mat` 已含缩放/黑边时继续传逻辑坐标 `(x,y)`，只会在 `scale=1, offset=0`（1280×720）时碰巧正确。

### 1.2 v1.0.0 的错误结果（矩阵复算）

以玩家车中心在逻辑 `(640,360)`、朝向正东（`angle=90°`）、纹理中心绘制在 `(640,360)` 为例：

| 分辨率 | `scale` | `offset` | 正确屏幕中心 | v1.0.0 实际屏幕中心（错误枢轴） |
|---|---|---|---|---|
| 1280×720 | 1.0 | (0,0) | (640,360) | (640,360)（碰巧正确） |
| 1920×1080 | 1.5 | (0,0) | (960,540) | **约 (460,680)**，偏差约 519 px |
| 1024×768（4:3，上下黑边） | 0.8 | (0,96) | (512,384) | **约 (616,232)** |

复算方法（1920×1080）：`mat(640,360)=(960,540)`；旧枢轴 `P=(640,360)`；`R(90°)·((960,540)-P)+P = R(90°)·(320,180)+P = (-180,320)+P = (460,680)`。其他分辨率同理。车辆不在屏幕中心时同样绕错点，偏差随位置变化；这正是“车辆绕错误枢轴旋转”的来源。

### 1.3 v1.0.1 修正

reference 与 starter 的 `DrawCar` 同步改为把逻辑点换算成屏幕枢轴：

```
// diff (both reference and starter)
- GUIUtility.RotateAroundPivot(angle, new Vector2(x, y));
+ Vector2 pivot = new Vector2(_offsetX + x * _scale, _offsetY + y * _scale);
+ GUIUtility.RotateAroundPivot(angle, pivot);
```

- 1280×720：`(1*x+0, 1*y+0)` → 与旧值相同，不破坏已验收的画面。
- 1920×1080：`(1.5*x, 1.5*y)` → 玩家中心 `(640,360)` 的枢轴为 `(960,540)`，与屏幕中心一致。
- 4:3 黑边：`(0.8*x, 0.8*y+96)` → 中心 `(512,384)`，同样与纹理中心一致。
- 旋转后 `GUI.matrix = old` 恢复原矩阵，其他 HUD/世界绘制不受影响。
- 代码改动仅在 `reference/Assets/Scripts/Unity/ApexDriftApp.cs` 与 `starter/Assets/Scripts/Unity/ApexDriftApp.cs` 的 `DrawCar`；Core 与物理未改。
- 静态复核：`evidence/unity-api-compile-reference.log`、`evidence/unity-api-compile-starter.log` 均 exit 0（修正后重跑）。

### 1.4 仍未执行

本环境没有 Unity Editor/许可；无法进入 Play。因此 **1920×1080 实机画面尚未由交付方复验**。`docs/UNITY_SMOKE.md` 第 3、5、6、12 步已明确要求在两档分辨率下确认车辆旋转位置；验收方需在合法 Unity 中执行。这不等于本次修正已被实机证明；它是对上述确定性矩阵问题的源码修正 + 静态复算。

## 2. HUD `SPEED` 隐藏倍率

- v1.0.0：`Mathf.RoundToInt(p.Speed * 1.2f)`。普通上限 260 → 显示 312；氮气上限 `260*1.18=306.8` → 显示约 368。
- v1.0.1：`Mathf.RoundToInt(p.Speed)`。普通上限 260、氮气约 306.8，与 `task/TASK.zh-CN.md`（R5/R11）、`docs/UNITY_SMOKE.md` 第 3/6 步、`playtest/rubric.json` P06 一致。
- 改动同样在 reference 与 starter 的 `DrawHud`；核心物理、AI、计时未改，165 例结果不变。
- 影响面：仅 HUD 显示数字；`Car.Speed`、测试阈值、`Engine` 音高比例（`p.Speed/300`）不变。

## 3. 仓库可见性与交付方式

- 原投标方案写“默认不公开”；v1.0.0 曾因交付字段公开，v1.0.1 曾按原方案短暂转私有。**最终：买方已明确授权本单公开交付**；交付仓库为公开 `https://github.com/laisy25/clawhunt-14886-nightbay-redline-public`（干净公开仓库，仅含本单交付提交，匿名可克隆），不再依赖平台附件或私有协作授权。
- 公开交付只改变访问方式；题包内容、提交、许可、测试与未执行的 Unity 边界不变。仓库不含 `submission.json`、内部流程记录、报价/工时、平台对话或本机路径；`MANIFEST.sha256` 覆盖题包文件。

## 4. 重跑结果（v1.0.1 提交）

- 核心测试：165/165，exit 0（`evidence/core-tests.txt` / `.json`）。
- starter 自检：4/18（预期失败，exit 1）；reference core：18/18（exit 0）。
- 起始/参考的 Unity 引用程序集静态编译：均 exit 0。
- headless AI 脚本回放：`NB-AGENT-FINAL-14886`，3 圈、第 2、48.533 s、氮气 168.667、撞墙 0，`AGENT_PLAYTEST PASS`。
- `MANIFEST.sha256`：全部文件校验通过。
- **未执行**：Unity Play、Windows 构建、1920×1080 实机截图/复验、Unity 内 rubric、真人试玩。

## 5. 复验点（验收方）

1. 在合法 Unity 2021.3.33f1 打开 `reference/`，Game 视图 1920×1080，按 Play。
2. 完成 `docs/UNITY_SMOKE.md` 第 3/5/6/12 步：车辆应始终绕自身位置旋转，不随角度漂移；`SPEED` 普通上限 260、氮气约 306.8，不出现 312/368。
3. 重复 1280×720（回归）与 1920×1080；记录 Console 0 error 与截图。
4. 如仍有问题，请给步骤、实际屏幕位置/数值、复现输入与 Console 原文。
