<#
    Builds AgentPlaytest.exe from the pure C# Core and the headless driver.
    Usage:
        powershell -ExecutionPolicy Bypass -File .\build-agent-playtest.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"

$here = $PSScriptRoot
$projectRoot = Split-Path -Parent (Split-Path -Parent $here)
$coreDir = Join-Path $projectRoot "reference\Assets\Scripts\Core"
$source = Join-Path $here "AgentPlaytest.cs"
$outExe = Join-Path $here "AgentPlaytest.exe"

$csc = @(
    (Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"),
    (Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe")
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) { throw "C# compiler csc.exe (.NET Framework 4.x) was not found." }
if (-not (Test-Path $source)) { throw "Source not found: $source" }

$coreFiles = @(Get-ChildItem -Path $coreDir -Filter *.cs | Sort-Object Name | ForEach-Object { $_.FullName })
$compilerArgs = @(
    "/nologo", "/optimize+", "/target:exe", "/platform:anycpu", "/out:$outExe", $source
) + $coreFiles

& $csc @compilerArgs
if ($LASTEXITCODE -ne 0) {
    Write-Error "Compilation failed with exit code $LASTEXITCODE"
    exit $LASTEXITCODE
}
$item = Get-Item $outExe
Write-Host ("Built {0} ({1} bytes)" -f $item.Name, $item.Length)
exit 0
