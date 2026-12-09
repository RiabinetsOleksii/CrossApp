param([string]$RepoPath = (Get-Location).Path)
$ErrorActionPreference = 'Stop'
Set-Location $RepoPath
function Run([string]$Description, [string[]]$Arguments) {
    Write-Host "`n=== $Description ===" -ForegroundColor Cyan
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "FAILED: $Description (exit $LASTEXITCODE)" }
}
Run 'Restore solution' @('restore','CrossApp.slnx')
Run 'Build solution' @('build','CrossApp.slnx','--no-restore')
Run 'Core tests - net8.0' @('test','tests/Core.Tests/Core.Tests.csproj','-f','net8.0','--no-restore')
Run 'Lab10 API tests - net10.0' @('test','tests/Api.Tests/Api.Tests.csproj','-f','net10.0','--no-restore')
Run 'Lab11 SQLite tests - net10.0' @('test','tests/Infrastructure.Tests/Infrastructure.Tests.csproj','-f','net10.0','--no-restore')
Run 'List EF migrations' @('ef','migrations','list','--project','src/Infrastructure','--startup-project','src/Api','--context','AppDbContext')
if (-not (Test-Path 'data/app.db')) { throw 'data/app.db missing - run dotnet ef database update' }
Write-Host "`nLAB11: BUILD, TESTS AND DATABASE CHECKS PASSED" -ForegroundColor Green
