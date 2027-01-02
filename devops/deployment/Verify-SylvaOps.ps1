param(
    [Parameter(Mandatory = $true)]
    [string]$ServiceName,
    [Parameter(Mandatory = $true)]
    [string]$BaseUrl
)

$ErrorActionPreference = 'Stop'
if ((Get-Service -Name $ServiceName).Status -ne 'Running') {
    throw "Service $ServiceName is not running."
}

$base = $BaseUrl.TrimEnd('/')
$ready = $false
for ($attempt = 1; $attempt -le 15; $attempt++) {
    try {
        $response = Invoke-WebRequest -Uri "$base/" -UseBasicParsing -TimeoutSec 5
        if ($response.StatusCode -eq 200 -and $response.Headers['Content-Type'] -match '^text/html') {
            $ready = $true
            break
        }
    }
    catch [System.Net.WebException] {
        if ($attempt -eq 15) { throw "The backoffice did not become available at $base." }
    }
    Start-Sleep -Seconds 2
}
if (-not $ready) {
    throw "The backoffice did not return an HTML page at $base."
}

try {
    $response = Invoke-WebRequest -Uri "$base/api/auth/admin/login" -Method Post `
        -ContentType 'application/json' -Body '{"username":"","password":""}' -UseBasicParsing -TimeoutSec 5
    throw "The API returned an unexpected status: $($response.StatusCode)."
}
catch [System.Net.WebException] {
    if ($null -eq $_.Exception.Response -or [int]$_.Exception.Response.StatusCode -ne 400) {
        throw 'The API did not return the expected validation response.'
    }
}

Write-Host "Verified service and HTTP endpoints at $base."
