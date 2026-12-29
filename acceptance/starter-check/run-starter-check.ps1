<#
    Compiles the pure C# starter acceptance entry (StarterSelfCheck) against
    either the starter Core (expected: mostly failing) or the reference Core
    (expected: all passing). It does not need Unity; it uses only the .NET
    Framework C# compiler on Windows 10/11.

    Usage:
        powershell -ExecutionPolicy Bypass -File .\run-starter-check.ps1
        powershell -ExecutionPolicy Bypass -File .\run-starter-check.ps1 -UseReference
        powershell -ExecutionPolicy Bypass -File .\run-starter-check.ps1 -LogPath C:\temp\out.txt
#>
[CmdletBinding()]
param(
    [switch]$UseReference,
    [string]$LogPath = ""
)
$ErrorActionPreference = "Stop"

$here = $PSScriptRoot
$projectRoot = Split-Path -Parent (Split-Path -Parent $here)
$starterRoot = Join-Path $projectRoot "starter"
$selfCheck = Join-Path $starterRoot "Assets\Scripts\Starter\StarterSelfCheck.cs"
$coreDir = if ($UseReference) {
    Join-Path $projectRoot "reference\Assets\Scripts\Core"
} else {
    Join-Path $starterRoot "Assets\Scripts\Core"
}
if (-not $LogPath) {
    $name = if ($UseReference) { "starter-check-reference.txt" } else { "starter-check-starter.txt" }
    $LogPath = Join-Path $projectRoot ("evidence\" + $name)
}

$csc = @(
    (Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"),
    (Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe")
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) { throw "C# compiler csc.exe (.NET Framework 4.x) was not found." }
if (-not (Test-Path $selfCheck)) { throw "StarterSelfCheck.cs not found: $selfCheck" }

$coreFiles = @(Get-ChildItem -Path $coreDir -Filter *.cs | Sort-Object Name | ForEach-Object { $_.FullName })
$tempExe = Join-Path ([System.IO.Path]::GetTempPath()) ("NightbayStarterCheck-" + [guid]::NewGuid().ToString("N") + ".exe")
$compilerArgs = @("/nologo", "/optimize+", "/target:exe", "/platform:anycpu", "/out:$tempExe", $selfCheck) + $coreFiles

& $csc @compilerArgs
if ($LASTEXITCODE -ne 0) {
    Write-Error "Starter check compilation failed with exit code $LASTEXITCODE"
    exit $LASTEXITCODE
}

$lines = @(& $tempExe)
$code = $LASTEXITCODE
Remove-Item -Force $tempExe -ErrorAction SilentlyContinue

$logDir = Split-Path -Parent $LogPath
if ($logDir -and -not (Test-Path $logDir)) { New-Item -ItemType Directory -Force -Path $logDir | Out-Null }
[System.IO.File]::WriteAllLines($LogPath, [string[]]$lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Host $_ }

$summary = $lines | Where-Object { $_ -like "SUMMARY *" } | Select-Object -Last 1
Write-Host ("Mode: {0} core" -f $(if ($UseReference) { "reference" } else { "starter" }))
Write-Host ("Log: {0}" -f $LogPath)
Write-Host ("Exit code: {0}" -f $code)
exit $code
