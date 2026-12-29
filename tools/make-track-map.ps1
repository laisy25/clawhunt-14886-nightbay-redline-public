#
# Development-only: regenerate evidence/track-map.png (1024x768 preview of the
# MapRaster output) without Unity. Requires the Windows .NET Framework csc.exe
# and, for PNG conversion, Node.js. If Node.js is unavailable the PPM is kept.
#
# Usage:
#   powershell -File .\tools\make-track-map.ps1
#   powershell -File .\tools\make-track-map.ps1 -Width 1024 -Height 576
#
[CmdletBinding()]
param(
    [int]$Width = 1024,
    [int]$Height = 768,
    [string]$OutPng = ""
)
$ErrorActionPreference = "Stop"

$here = $PSScriptRoot
$projectRoot = Split-Path -Parent $here
$coreDir = Join-Path $projectRoot "reference\Assets\Scripts\Core"
$previewSource = Join-Path $here "RenderPreview.cs"
$converter = Join-Path $here "ppm-to-png.mjs"
if (-not $OutPng) { $OutPng = Join-Path $projectRoot "evidence\track-map.png" }

$csc = @(
    (Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"),
    (Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe")
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) { throw "csc.exe (.NET Framework 4.x) was not found." }
$coreFiles = @(Get-ChildItem -Path $coreDir -Filter *.cs | Sort-Object Name | ForEach-Object { $_.FullName })
$tempExe = Join-Path ([System.IO.Path]::GetTempPath()) ("NightbayPreview-" + [guid]::NewGuid().ToString("N") + ".exe")
$tempPpm = Join-Path ([System.IO.Path]::GetTempPath()) ("NightbayPreview-" + [guid]::NewGuid().ToString("N") + ".ppm")

& $csc /nologo /optimize+ /target:exe /platform:anycpu /out:$tempExe $previewSource @coreFiles
if ($LASTEXITCODE -ne 0) { throw "RenderPreview compile failed." }
& $tempExe $tempPpm $Width $Height
if ($LASTEXITCODE -ne 0) { throw "RenderPreview run failed." }

$node = Get-Command node -ErrorAction SilentlyContinue
if ($node -and (Test-Path $converter)) {
    & $node.Source $converter $tempPpm $OutPng
    if ($LASTEXITCODE -ne 0) { throw "PPM->PNG conversion failed." }
    Write-Host "Wrote $OutPng"
} else {
    $ppmOut = [System.IO.Path]::ChangeExtension($OutPng, ".ppm")
    Copy-Item $tempPpm $ppmOut -Force
    Write-Host "Node.js was not available; wrote $ppmOut instead."
}

Remove-Item $tempExe, $tempPpm -Force -ErrorAction SilentlyContinue
