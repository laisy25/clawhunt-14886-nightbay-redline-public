<#
    Compiles the Unity-facing C# sources against Unity reference assemblies.
    This is a development-time static compile check, not a substitute for
    opening the project and pressing Play in a licensed Unity Editor.

    The Unity reference assemblies are NOT distributed with this package.
    Point -UnityAssemblies at a directory containing UnityEngine*.dll, for
    example the UnityEngine folder of a Unity 2021.3.33f1 installation, or a
    Unity 2021.3.33 WebGL/Windows reference assembly set you already have.

    Usage:
        powershell -ExecutionPolicy Bypass -File .\compile-unity-scripts.ps1 `
            -Project reference -UnityAssemblies "C:\path\to\UnityEngine\2021.3.33f1"
        ... -Project starter
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("reference", "starter")]
    [string]$Project,
    [string]$UnityAssemblies = "",
    [string]$LogPath = ""
)
$ErrorActionPreference = "Stop"

$here = $PSScriptRoot
$projectRoot = Split-Path -Parent (Split-Path -Parent $here)
$projDir = Join-Path $projectRoot $Project

if (-not $UnityAssemblies) {
    $candidates = @(
        (Join-Path $projectRoot "UnityReferenceAssemblies")
    )
    $UnityAssemblies = $candidates | Where-Object { Test-Path (Join-Path $_ "UnityEngine.CoreModule.dll") } | Select-Object -First 1
}
if (-not $UnityAssemblies) {
    Write-Host "Unity reference assemblies were not found. This check is optional and is not required to run the core tests."
    Write-Host "Pass -UnityAssemblies <directory containing UnityEngine*.dll> to run it."
    exit 2
}

$refDlls = @(Get-ChildItem -Path $UnityAssemblies -Filter "UnityEngine*.dll" | Sort-Object Name)
if ($refDlls.Count -eq 0) { throw "No UnityEngine*.dll files found in $UnityAssemblies" }

$csc = @(
    (Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"),
    (Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe")
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) { throw "C# compiler csc.exe (.NET Framework 4.x) was not found." }

$sources = @()
$sources += Get-ChildItem (Join-Path $projDir "Assets\Scripts\Core") -Filter *.cs | Sort-Object Name | ForEach-Object { $_.FullName }
$sources += Get-ChildItem (Join-Path $projDir "Assets\Scripts\Unity") -Filter *.cs | Sort-Object Name | ForEach-Object { $_.FullName }
if ($Project -eq "starter") {
    $sources += Get-ChildItem (Join-Path $projDir "Assets\Scripts\Starter") -Filter *.cs | Sort-Object Name | ForEach-Object { $_.FullName }
}

$tempOut = Join-Path ([System.IO.Path]::GetTempPath()) ("nightbay-" + $Project + "-unity-api-" + [guid]::NewGuid().ToString("N") + ".dll")
$compilerArgs = @("/nologo", "/target:library", "/optimize+", "/platform:anycpu", "/out:$tempOut")
if ($Project -eq "starter") { $compilerArgs += "/define:UNITY_5_3_OR_NEWER" }
$compilerArgs += ($refDlls | ForEach-Object { "/r:$($_.FullName)" })
$compilerArgs += $sources

$started = Get-Date
$compilerOutput = @(& $csc @compilerArgs 2>&1 | ForEach-Object { "$_" })
$code = $LASTEXITCODE
$elapsed = [int]((Get-Date) - $started).TotalMilliseconds
$produced = Test-Path $tempOut
$size = if ($produced) { (Get-Item $tempOut).Length } else { 0 }
Remove-Item -Force $tempOut -ErrorAction SilentlyContinue

$lines = @()
$lines += "NIGHTBAY REDLINE - Unity API static compile check"
$lines += "Project: $Project"
$lines += "Target Unity: 2021.3.33f1 (reference assemblies supplied by the caller; not distributed)"
$lines += "Compiler: $(& $csc /help 2>&1 | Select-Object -First 1)"
# Do not record the caller's local path in evidence; only the count and version matter.
$lines += "Reference DLLs: $($refDlls.Count) (<caller-supplied Unity 2021.3.33 assemblies; location not recorded>)"
$lines += "Source files: $($sources.Count)"
$lines += ($sources | ForEach-Object { "  " + $_.Substring($projDir.Length + 1) })
$lines += "ExitCode: $code"
$lines += "ElapsedMs: $elapsed"
$lines += "OutputProduced: $produced ($size bytes, temporary and removed)"
$lines += "CompilerOutput:"
$lines += $compilerOutput

if (-not $LogPath) {
    $LogPath = Join-Path $projectRoot ("evidence\unity-api-compile-" + $Project + ".log")
}
$logDir = Split-Path -Parent $LogPath
if ($logDir -and -not (Test-Path $logDir)) { New-Item -ItemType Directory -Force -Path $logDir | Out-Null }
[System.IO.File]::WriteAllLines($LogPath, $lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Host $_ }
Write-Host ("Log: {0}" -f $LogPath)
exit $(if ($code -eq 0 -and $produced) { 0 } else { 1 })
