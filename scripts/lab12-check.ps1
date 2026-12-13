param([string]$RepoPath = (Split-Path -Parent $PSScriptRoot), [switch]$SkipSmoke)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $RepoPath
function Run([string]$Title, [string[]]$Arguments) {
    Write-Host "`n=== $Title ===" -ForegroundColor Cyan
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "FAILED: $Title (exit $LASTEXITCODE)" }
}
Run 'Restore' @('restore','CrossApp.slnx')
Run 'Build' @('build','CrossApp.slnx','--no-restore')
Run 'Core tests' @('test','tests/Core.Tests/Core.Tests.csproj','-f','net8.0','--no-build')
Run 'API tests (CRUD, validation, sorting, CORS)' @('test','tests/Api.Tests/Api.Tests.csproj','-f','net10.0','--no-build')
Run 'Infrastructure tests (SQLite)' @('test','tests/Infrastructure.Tests/Infrastructure.Tests.csproj','-f','net10.0','--no-build')
Run 'Web client tests' @('test','tests/Web.Tests/Web.Tests.csproj','-f','net10.0','--no-build')
$webFiles = Get-ChildItem 'src/Web' -Recurse -File | Where-Object { $_.Extension -in '.cs','.razor' -and $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }
$violations = @($webFiles | ForEach-Object {
    Select-String -LiteralPath $_.FullName -Pattern 'localhost|ConnectionStrings|Microsoft\.EntityFrameworkCore'
})
if ($violations.Count -gt 0) {
    $violations | Out-Host
    throw 'Forbidden hardcoded host or DB access in Web code'
}
[xml]$webProject = [IO.File]::ReadAllText((Join-Path $RepoPath 'src/Web/Web.csproj'))
$refs = @($webProject.Project.ItemGroup.ProjectReference | Where-Object { $_ })
if ($refs.Count -ne 1 -or $refs[0].Include -notmatch 'Contracts\.csproj$') { throw 'Web must reference only Contracts' }
Write-Host 'PASS: Web isolation and configuration' -ForegroundColor Green
if (-not $SkipSmoke) { & (Join-Path $PSScriptRoot 'lab12-smoke.ps1') -RepoPath $RepoPath }
Write-Host 'LAB12: BUILD AND AUTOMATED TESTS PASSED' -ForegroundColor Green
if ($SkipSmoke) { Write-Host 'WARNING: isolated process smoke test skipped.' -ForegroundColor Yellow }
Write-Host 'Manual browser checks and real screenshot still required.' -ForegroundColor Yellow
