param([string]$BaseUrl = 'http://localhost:5080')
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$idFile = Join-Path $repo 'data/lab11-demo-id.txt'
if (-not (Test-Path $idFile)) { throw 'First run scripts/lab11-demo-create.ps1.' }
$id = (Get-Content $idFile -Raw).Trim()
$response = Invoke-RestMethod -Uri "$BaseUrl/api/sensors/$id" -Method Get
if ($response.id -ne $id) { throw "Unexpected id: $($response.id)" }
Write-Host "LAB11 PERSISTENCE PASSED: $($response.id) $($response.model) still exists after restart." -ForegroundColor Green
$response | ConvertTo-Json -Depth 4
