# Run AFTER the API is listening at http://localhost:5080 (in another terminal).
param([string]$BaseUrl = 'http://localhost:5080')
$ErrorActionPreference = 'Stop'

function Request($method, $url, $body = $null) {
    $params = @{
        Uri = $url
        Method = $method
        UseBasicParsing = $true
        ErrorAction = 'Stop'
    }
    if ($null -ne $body) {
        $params['Body'] = ($body | ConvertTo-Json -Depth 10)
        $params['ContentType'] = 'application/json'
    }
    try {
        $r = Invoke-WebRequest @params
        return @{ Status = [int]$r.StatusCode; Location = $r.Headers['Location']; Content = $r.Content }
    } catch {
        $response = $_.Exception.Response
        if ($null -eq $response) { throw }
        $status = [int]$response.StatusCode
        $location = $response.Headers['Location']
        $content = ''
        if ($response -is [System.Net.HttpWebResponse]) {
            $stream = $response.GetResponseStream()
            if ($null -ne $stream) {
                $reader = New-Object System.IO.StreamReader($stream)
                $content = $reader.ReadToEnd()
                $reader.Dispose()
            }
        } elseif ($response.Content) {
            $content = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        }
        return @{ Status = $status; Location = $location; Content = $content }
    }
}
function Expect($resp, [int]$code, [string]$label) {
    if ($resp.Status -ne $code) {
        throw "$label expected $code but got $($resp.Status): $($resp.Content)"
    }
    Write-Host "$label => $code OK" -ForegroundColor Green
}

Expect (Request 'GET' "$BaseUrl/health") 200 'health'
Expect (Request 'GET' "$BaseUrl/openapi/v1.json") 200 'openapi'
Expect (Request 'GET' "$BaseUrl/scalar/v1") 200 'scalar'
$newSensor = @{ controllerId='ESP-DEMO'; model='DHT22'; pingIntervalMs=1000; status='New' }
$created = Request 'POST' "$BaseUrl/api/sensors" $newSensor
Expect $created 201 'POST'
$id = ($created.Content | ConvertFrom-Json).id
if ([string]::IsNullOrWhiteSpace($id)) { throw 'No sensor id in POST result' }
Expect (Request 'GET' "$BaseUrl/api/sensors/$id") 200 'GET'
$updated = @{ controllerId='ESP-DEMO'; model='HC-SR04'; pingIntervalMs=2000; location='IoT Lab'; status='Active' }
Expect (Request 'PUT' "$BaseUrl/api/sensors/$id" $updated) 200 'PUT'
$invalid = @{ controllerId=''; model=''; pingIntervalMs=-1; status='New' }
Expect (Request 'POST' "$BaseUrl/api/sensors" $invalid) 400 'Validation'
Expect (Request 'GET' "$BaseUrl/api/sensors?page=1&pageSize=1&search=HC-SR04") 200 'Pagination'
Expect (Request 'DELETE' "$BaseUrl/api/sensors/$id") 204 'DELETE'
Expect (Request 'GET' "$BaseUrl/api/sensors/$id") 404 'GET after DELETE'
$broken = @{ controllerId='ESP-DEMO'; model='DHT22'; pingIntervalMs=1000; location='Workshop'; status='Broken' }
$createdBroken = Request 'POST' "$BaseUrl/api/sensors" $broken
Expect $createdBroken 201 'POST Broken'
$brokenId = ($createdBroken.Content | ConvertFrom-Json).id
Expect (Request 'PUT' "$BaseUrl/api/sensors/$brokenId" $newSensor) 409 'Domain conflict'
Write-Host "`nLAB10: ALL HTTP SMOKE CHECKS PASSED" -ForegroundColor Green
