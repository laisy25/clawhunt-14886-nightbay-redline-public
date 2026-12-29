# Unity API 静态编译检查（开发期旁证）

本目录只包含一个 PowerShell 脚本。它把 `reference/` 或 `starter/` 的 Unity 相关 C# 源文件（Core + Unity，starter 另含 Starter）用 Windows 自带的 .NET Framework `csc.exe` 编译，并把编译结果写到**临时 DLL**（编译后删除），用于在没有 Unity 编辑器的环境里核对 API 引用/语法/类型。

**这不是 Unity 运行验证**：不能证明 Unity 内 Play、场景加载、IMGUI 绘制、音频、构建或帧率。真正的验收见 `docs/UNITY_SMOKE.md`。

## 使用

```powershell
powershell -ExecutionPolicy Bypass -File .\acceptance\unity-api-compile\compile-unity-scripts.ps1 `
  -Project reference -UnityAssemblies "<内含 UnityEngine*.dll 的目录>"
powershell -ExecutionPolicy Bypass -File .\acceptance\unity-api-compile\compile-unity-scripts.ps1 `
  -Project starter -UnityAssemblies "<同上>"
```

- `-UnityAssemblies` 应指向 Unity 2021.3.33 的引用程序集目录（例如从 Unity 安装目录/官方 NuGet 包取得）。引用 DLL **不随包分发**。
- 找不到引用目录时脚本打印提示并以 2 退出，不视为工程失败。
- 输出：`evidence/unity-api-compile-reference.log` / `...starter.log`。
- 本交付实际使用的引用：`UnityEngine.Modules 2021.3.33`，`net45`，66 个 `UnityEngine*.dll`；编译结果 exit 0、临时 DLL 35,840 / 38,400 bytes。

## 产物

- `reference`：13 个源文件（11 Core + 2 Unity）。
- `starter`：14 个源文件（11 Core + 2 Unity + 1 Starter）。
- 不含 `UnityEditor` DLL 引用；运行时脚本不引用 `UnityEditor` 命名空间（`ApexDriftApp`/`ApexDriftBoot` 只使用 `UnityEngine`）。

## 限制

- 对 Unity 2021.3.33 API 的静态核对不能发现运行时问题（例如材质/字体/图形 API 的实际行为、Input 设置、场景字段）。
- 引用程序集版本若与 2021.3.33f1 不一致，结果不能替代；请使用 2021.3.33。
- 没有 Unity 编辑器/许可时，不得用本检查替代 `docs/UNITY_SMOKE.md`。
