<#
    Rebuilds ApexDrift.CoreTests.exe from source with the .NET Framework 4.x
    C# compiler that ships with Windows 10/11. No SDK, NuGet package or
    network access is required.

    Usage:
        powershell -ExecutionPolicy Bypass -File .\build-core-tests.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"

$testsDir = $PSScriptRoot
$projectRoot = Split-Path -Parent (Split-Path -Parent $testsDir)
$coreDir = Join-Path $projectRoot "reference\Assets\Scripts\Core"
$program = Join-Path $testsDir "Program.cs"
$fixtures = Join-Path $testsDir "RaceFixtures.cs"
$outExe = Join-Path $testsDir "ApexDrift.CoreTests.exe"

$cscCandidates = @(
    (Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"),
    (Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe")
)
$csc = $cscCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) {
    throw "C# compiler csc.exe (.NET Framework 4.x) was not found. Windows 10/11 normally provides it."
}
if (-not (Test-Path $coreDir)) { throw "Core source directory not found: $coreDir" }
if (-not (Test-Path $program)) { throw "Test source not found: $program" }
if (-not (Test-Path $fixtures)) { throw "Fixture source not found: $fixtures" }

$coreFiles = @(Get-ChildItem -Path $coreDir -Filter *.cs | Sort-Object Name | ForEach-Object { $_.FullName })
if ($coreFiles.Count -eq 0) { throw "No Core .cs files found in $coreDir" }

Write-Host "Core files : $($coreFiles.Count)"
Write-Host "Compiler   : $csc"
Write-Host "Output     : $outExe"

$compilerArgs = @(
    "/nologo",
    "/optimize+",
    "/target:exe",
    "/platform:anycpu",
    "/out:$outExe",
    $program,
    $fixtures
) + $coreFiles

& $csc @compilerArgs
if ($LASTEXITCODE -ne 0) {
    Write-Error "Compilation failed with exit code $LASTEXITCODE"
    exit $LASTEXITCODE
}
if (-not (Test-Path $outExe)) {
    Write-Error "Compiler reported success but $outExe was not produced."
    exit 1
}

$item = Get-Item $outExe
Write-Host ("Built {0} ({1} bytes)" -f $item.Name, $item.Length)
exit 0
