param([string]$BaseUrl = 'http://localhost:5080')
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$body = @{ controllerId='ESP-DEMO'; model='DHT22'; pingIntervalMs=1000; status='New' } | ConvertTo-Json
Write-Host "Creating sensor in SQLite..." -ForegroundColor Cyan
$response = Invoke-RestMethod -Uri "$BaseUrl/api/sensors" -Method Post -Body $body -ContentType 'application/json'
$id = $response.id
if ([string]::IsNullOrWhiteSpace($id)) { throw 'POST did not return id.' }
$folder = Join-Path $repo 'data'
New-Item -ItemType Directory -Path $folder -Force | Out-Null
Set-Content -Path (Join-Path $folder 'lab11-demo-id.txt') -Value $id -Encoding UTF8
Write-Host "Created sensor id: $id" -ForegroundColor Green
Write-Host 'Now stop the API with Ctrl+C, restart it, then run scripts/lab11-demo-verify.ps1.'
