param([string]$RepoPath = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path $RepoPath).Path
Set-Location -LiteralPath $repo
function FreePort {
    $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    $listener.Start()
    try { return $listener.LocalEndpoint.Port } finally { $listener.Stop() }
}
$apiPort = FreePort
$webPort = FreePort
while ($webPort -eq $apiPort) { $webPort = FreePort }
$apiUrl = "http://127.0.0.1:$apiPort"
$webUrl = "http://127.0.0.1:$webPort"
$work = Join-Path $repo ('artifacts/test-results/lab12-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work -Force | Out-Null
$db = Join-Path $work 'isolated.db'
$apiDll = Join-Path $repo 'src/Api/bin/Debug/net10.0/Api.dll'
$webDll = Join-Path $repo 'src/Web/bin/Debug/net10.0/Web.dll'
if (!(Test-Path $apiDll) -or !(Test-Path $webDll)) { throw 'Build Debug solution first.' }
$apiProcess = $null; $webProcess = $null
$vars = @('ASPNETCORE_ENVIRONMENT','DOTNET_ENVIRONMENT','ConnectionStrings__AppDb','Api__BaseUrl','Cors__WebOrigin')
$old = @{}
foreach ($name in $vars) { $old[$name] = [Environment]::GetEnvironmentVariable($name,'Process') }
function StartHost([string]$Name, [string]$Dll, [string]$Url, [string]$Directory) {
    Start-Process -FilePath 'dotnet' -ArgumentList @(('"' + $Dll + '"'),'--urls',$Url) -WorkingDirectory $Directory -PassThru -RedirectStandardOutput (Join-Path $work "$Name.stdout.log") -RedirectStandardError (Join-Path $work "$Name.stderr.log")
}
function StopHost($Process) {
    if ($null -ne $Process) { $Process.Refresh(); if (-not $Process.HasExited) { Stop-Process -Id $Process.Id -Force; $Process.WaitForExit() }; $Process.Dispose() }
}
function WaitHttp([string]$Url, $Process) {
    for ($i=0; $i -lt 60; $i++) {
        $Process.Refresh(); if ($Process.HasExited) { throw "Host exited: $Url; logs: $work" }
        try { $response = Invoke-WebRequest -UseBasicParsing -Uri $Url -TimeoutSec 2; if ($response.StatusCode -eq 200) { return } } catch { }
        Start-Sleep -Milliseconds 500
    }
    throw "Host not ready: $Url; logs: $work"
}
function Expect([string]$Method,[string]$Url,[int]$Status,$Body=$null,[hashtable]$Headers=@{}) {
    $requestArgs = @{ Method=$Method; Uri=$Url; Headers=$Headers; UseBasicParsing=$true; TimeoutSec=15 }
    if ($null -ne $Body) { $requestArgs.ContentType='application/json; charset=utf-8'; $requestArgs.Body=($Body | ConvertTo-Json -Depth 8 -Compress) }
    $response = $null
    try { $response = Invoke-WebRequest @requestArgs; $actual = [int]$response.StatusCode }
    catch { if ($null -eq $_.Exception.Response) { throw }; $actual = [int]$_.Exception.Response.StatusCode }
    if ($actual -ne $Status) { throw "$Method $Url expected $Status, got $actual" }
    Write-Host "PASS $Method $Url -> $actual" -ForegroundColor Green
    return $response
}
try {
    $env:ASPNETCORE_ENVIRONMENT='Development'; $env:DOTNET_ENVIRONMENT='Development'
    $env:ConnectionStrings__AppDb="Data Source=$db"; $env:Api__BaseUrl=$apiUrl; $env:Cors__WebOrigin=$webUrl
    & dotnet ef database update --project src/Infrastructure --startup-project src/Api --context AppDbContext --no-build --connection "Data Source=$db"
    if ($LASTEXITCODE -ne 0 -or !(Test-Path $db)) { throw 'Isolated migration failed' }
    $apiProcess=StartHost 'api' $apiDll $apiUrl (Join-Path $repo 'src/Api')
    WaitHttp "$apiUrl/health" $apiProcess
    $webProcess=StartHost 'web' $webDll $webUrl (Join-Path $repo 'src/Web')
    WaitHttp "$webUrl/sensors" $webProcess
    $null=Expect GET "$webUrl/_framework/blazor.web.js" 200
    $base="$apiUrl/api/sensors"
    $empty=(Expect GET $base 200).Content | ConvertFrom-Json
    if ($empty.total -ne 0) { throw 'Expected empty isolated DB' }
    $valid=@{controllerId='ESP-LAB12-SMOKE';model='DHT22';pingIntervalMs=1000;status='New'}
    $created=(Expect POST $base 201 $valid).Content | ConvertFrom-Json
    $id=$created.id
    $other=@{controllerId='ESP-LAB12-SMOKE';model='AAA';pingIntervalMs=2000;status='New'}
    $second=(Expect POST $base 201 $other).Content | ConvertFrom-Json
    $ordered=(Expect GET "$base`?search=ESP-LAB12-SMOKE&sortBy=model&direction=desc&pageSize=1" 200).Content | ConvertFrom-Json
    if ($ordered.total -ne 2 -or $ordered.items[0].model -ne 'DHT22') { throw 'Server sort/search/paging failed' }
    $null=Expect GET "$base`?sortBy=bad" 400
    $null=Expect POST $base 400 @{controllerId='ESP';model='DHT22';pingIntervalMs=1000;status='Active'}
    $null=Expect GET "$base/missing" 404
    $valid.status='Active'; $valid.location='Lab'; $valid.pingIntervalMs=1500
    $null=Expect PUT "$base/$id" 200 $valid
    $valid.status='New'; $null=Expect PUT "$base/$id" 409 $valid
    $cors=Expect OPTIONS $base 204 $null @{Origin=$webUrl;'Access-Control-Request-Method'='POST';'Access-Control-Request-Headers'='content-type'}
    if ($cors.Headers['Access-Control-Allow-Origin'] -ne $webUrl) { throw 'CORS origin mismatch' }
    StopHost $apiProcess; $apiProcess=$null
    $apiProcess=StartHost 'api-restart' $apiDll $apiUrl (Join-Path $repo 'src/Api')
    WaitHttp "$apiUrl/health" $apiProcess
    $saved=(Expect GET "$base/$id" 200).Content | ConvertFrom-Json
    if ($saved.pingIntervalMs -ne 1500 -or $saved.status -ne 'Active') { throw 'Persistence check failed' }
    $null=Expect DELETE "$base/$id" 204
    $null=Expect GET "$base/$id" 404
    $null=Expect DELETE "$base/$($second.id)" 204
    $final=(Expect GET $base 200).Content | ConvertFrom-Json
    if ($final.total -ne 0) { throw 'Delete check failed' }
    Write-Host "LAB12: REAL API + SQLITE + WEB HOST SMOKE PASSED (isolated DB: $db)" -ForegroundColor Green
} finally {
    StopHost $webProcess; StopHost $apiProcess
    foreach ($name in $vars) { [Environment]::SetEnvironmentVariable($name,$old[$name],'Process') }
    Write-Host "Smoke logs: $work"
}
