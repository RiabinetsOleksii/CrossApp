param([switch]$SkipOldTests)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Set-Location $root

function Exec-Dotnet([string[]]$Argv) {
    Write-Host "`n> dotnet $($Argv -join ' ')" -ForegroundColor Cyan
    & dotnet @Argv
    if ($LASTEXITCODE -ne 0) { throw "dotnet failed with exit code $LASTEXITCODE" }
}

Exec-Dotnet -Argv @('restore', 'CrossApp.slnx')
Exec-Dotnet -Argv @('build', 'CrossApp.slnx', '--no-restore')
if (-not $SkipOldTests) {
    Exec-Dotnet -Argv @('test', 'tests/Core.Tests/Core.Tests.csproj', '-f', 'net8.0', '--no-restore')
}
Exec-Dotnet -Argv @('test', 'tests/Api.Tests/Api.Tests.csproj', '-f', 'net10.0', '--no-restore')
Write-Host "`nLAB10: BUILD AND TESTS PASSED" -ForegroundColor Green
Write-Host 'Run: dotnet run --project src/Api/Api.csproj --launch-profile http'
Write-Host 'Scalar: http://localhost:5080/scalar/v1'
