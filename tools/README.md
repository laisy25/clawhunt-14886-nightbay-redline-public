# tools/ — 开发期工具（非运行依赖）

这些工具只用于生成/复核文档预览，不随游戏运行加载，也不需要放入 Unity 工程。

| 文件 | 用途 |
|---|---|
| `RenderPreview.cs` | 调用 `reference` 的 `MapRaster.Render`，把赛道图输出为二进制 PPM |
| `ppm-to-png.mjs` | 用 Node 的 zlib 把 PPM 转 PNG（只用于把预览图放进 evidence） |
| `make-track-map.ps1` | 用 Windows 自带 csc 编译并运行预览，生成 `evidence/track-map.png`（无 Node 时保留 .ppm） |

## 重新生成预览图

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\make-track-map.ps1
```

- 输出为 1024×768 的**完整世界预览**（世界 1920×1440，4:3，等比例缩小），用于文档；游戏启动时真正的贴图是 `ApexDriftApp` 里的 2048×1536。
- 预览图不参与游戏运行，也不改变 Core 的任何数值。
- 需要 .NET Framework 4.x 的 `csc.exe`；PNG 转换需要 Node.js。没有 Node 时会留下 `track-map.ppm`。

## 说明

- 本目录不含赛道数据副本：`RenderPreview.cs` 直接引用 `reference/Assets/Scripts/Core`。
- 不做发布/打包/上传；这些由交付流程处理。
