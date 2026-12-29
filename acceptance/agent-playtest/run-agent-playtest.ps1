<#
    Runs the headless scripted agent playtest and writes evidence.

    This is an AI-script driver, not a human playtest and not a Unity UI test.
    It drives the player car through RaceSim.PlayerInput, then records a
    2 Hz trace, a JSON summary and a console log.

    Usage:
        powershell -ExecutionPolicy Bypass -File .\run-agent-playtest.ps1
        powershell -ExecutionPolicy Bypass -File .\run-agent-playtest.ps1 -RunId NB-AGENT-REVIEW
        powershell -ExecutionPolicy Bypass -File .\run-agent-playtest.ps1 -Rebuild
#>
[CmdletBinding()]
param(
    [string]$RunId = "",
    [string]$OutDir = "",
    [switch]$Rebuild
)
$ErrorActionPreference = "Stop"

$here = $PSScriptRoot
$projectRoot = Split-Path -Parent (Split-Path -Parent $here)
$exe = Join-Path $here "AgentPlaytest.exe"
if (-not $OutDir) { $OutDir = Join-Path $projectRoot "evidence" }
if (-not $RunId) { $RunId = "NB-AGENT-" + (Get-Date).ToUniversalTime().ToString("yyyyMMddTHHmmssZ") }

if ($Rebuild) {
    & (Join-Path $here "build-agent-playtest.ps1")
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
if (-not (Test-Path $exe)) { throw "AgentPlaytest.exe not found at $exe. Run build-agent-playtest.ps1 first." }
if (-not (Test-Path $OutDir)) { New-Item -ItemType Directory -Force -Path $OutDir | Out-Null }

# Prefer a project-relative output directory in the generated log so that the
# checked-in evidence does not embed a machine-specific absolute path.
$runOutArg = $OutDir
if ($OutDir.StartsWith($projectRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
    $runOutArg = $OutDir.Substring($projectRoot.Length).TrimStart('\')
    if (-not $runOutArg) { $runOutArg = "." }
}
Push-Location $projectRoot
try {
    $lines = @(& $exe $runOutArg $RunId)
    $code = $LASTEXITCODE
} finally {
    Pop-Location
}
$utf8 = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllLines((Join-Path $OutDir "agent-playtest.txt"), [string[]]$lines, $utf8)
$lines | ForEach-Object { Write-Host $_ }
Write-Host "Exit code: $code"
exit $code
