param([string]$RepoPath = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path $RepoPath).Path
function StartWindow([string]$Project) {
    $path = Join-Path $repo $Project
    $cmd = "Set-Location -LiteralPath '" + $repo.Replace("'","''") + "'; dotnet run --project '" + $path.Replace("'","''") + "' --no-build --launch-profile http"
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($cmd))
    Start-Process powershell.exe -ArgumentList @('-NoProfile','-NoExit','-EncodedCommand',$encoded)
}
StartWindow 'src/Api/Api.csproj'
StartWindow 'src/Web/Web.csproj'
Write-Host 'API: http://localhost:5080/scalar/v1'
Write-Host 'Web: http://localhost:5090/sensors'
Write-Host 'Wait for Now listening in both windows, then open the Web address.'
Write-Host 'Stop both processes with Ctrl+C in their windows.'
