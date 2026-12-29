<#
    Runs the standalone NIGHTBAY REDLINE core acceptance suite.

    No Unity installation, .NET SDK or network connection is required:
    ApexDrift.CoreTests.exe targets .NET Framework 4.x, which is present on
    Windows 10/11. The suite prints, for every case, the case id, expected
    value, actual value and PASS/FAIL line, and writes a machine-readable
    JSON result. The process exits non-zero if any case fails.

    Usage:
        powershell -ExecutionPolicy Bypass -File .\run-core-tests.ps1
        powershell -ExecutionPolicy Bypass -File .\run-core-tests.ps1 -JsonPath C:\temp\result.json
        powershell -ExecutionPolicy Bypass -File .\run-core-tests.ps1 -Rebuild
        powershell -ExecutionPolicy Bypass -File .\run-core-tests.ps1 -PrintHashes
#>
[CmdletBinding()]
param(
    [string]$JsonPath = "",
    [string]$LogPath = "",
    [switch]$Rebuild,
    [switch]$PrintHashes
)

$ErrorActionPreference = "Stop"

$testsDir = $PSScriptRoot
$projectRoot = Split-Path -Parent (Split-Path -Parent $testsDir)
$exe = Join-Path $testsDir "ApexDrift.CoreTests.exe"

if (-not $JsonPath) { $JsonPath = Join-Path $projectRoot "evidence\core-tests.json" }
if (-not $LogPath) { $LogPath = Join-Path $projectRoot "evidence\core-tests.txt" }

if ($Rebuild) {
    & (Join-Path $testsDir "build-core-tests.ps1")
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

if (-not (Test-Path $exe)) {
    throw "ApexDrift.CoreTests.exe was not found at $exe. Run build-core-tests.ps1 first."
}

$jsonDir = Split-Path -Parent $JsonPath
if ($jsonDir -and -not (Test-Path $jsonDir)) { New-Item -ItemType Directory -Force -Path $jsonDir | Out-Null }
$logDir = Split-Path -Parent $LogPath
if ($logDir -and -not (Test-Path $logDir)) { New-Item -ItemType Directory -Force -Path $logDir | Out-Null }

$utf8 = New-Object System.Text.UTF8Encoding($false)

if ($PrintHashes) {
    $lines = @(& $exe --print-hashes)
    $code = $LASTEXITCODE
    [System.IO.File]::WriteAllLines($LogPath, [string[]]$lines, $utf8)
    $lines | ForEach-Object { Write-Host $_ }
    Write-Host "Exit code: $code"
    exit $code
}

$lines = @(& $exe --json $JsonPath)
$code = $LASTEXITCODE
[System.IO.File]::WriteAllLines($LogPath, [string[]]$lines, $utf8)
$lines | ForEach-Object { Write-Host $_ }

$summary = $lines | Where-Object { $_ -like "SUMMARY *" } | Select-Object -Last 1
if (-not $summary) {
    Write-Host "ERROR: the runner did not print a SUMMARY line."
    exit 1
}

$textInv = [System.Globalization.CultureInfo]::InvariantCulture
if ($summary -match "total=(\d+) passed=(\d+) failed=(\d+)") {
    $total = [int]$Matches[1]
    $passed = [int]$Matches[2]
    $failed = [int]$Matches[3]
    Write-Host ""
    Write-Host ("Suite result: {0}/{1} passed, {2} failed. JSON: {3}" -f $passed, $total, $failed, $JsonPath)
    Write-Host ("Log: {0}" -f $LogPath)
    if ($failed -ne 0 -or $code -ne 0) { exit 1 }
    if ($total -lt 90 -or $passed -ne $total) {
        Write-Host "ERROR: suite count/integrity gate failed (expected at least 90 all-passing cases)."
        exit 1
    }
    exit 0
}

Write-Host "ERROR: could not parse the SUMMARY line."
exit 1
