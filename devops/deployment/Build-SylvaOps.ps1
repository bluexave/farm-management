param(
    [Parameter(Mandatory = $true)]
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$project = Join-Path $repositoryRoot 'backend\Sylva.Api\Sylva.Api.csproj'
$backoffice = Join-Path $repositoryRoot 'frontend\backoffice'
$output = [IO.Path]::GetFullPath($OutputPath)

if (Test-Path -LiteralPath $output) {
    throw "Build output already exists: $output"
}
if (-not (Test-Path -LiteralPath $project -PathType Leaf)) {
    throw "API project not found: $project"
}
if (-not (Test-Path -LiteralPath (Join-Path $backoffice 'node_modules') -PathType Container)) {
    throw 'Backoffice dependencies are missing. Run npm ci in frontend\backoffice.'
}
Get-Command npm.cmd, dotnet -ErrorAction Stop | Out-Null

& dotnet publish $project -c Release -r win-x64 --self-contained true -o $output
if ($LASTEXITCODE -ne 0) { throw 'API publish failed.' }
$webRoot = Join-Path $output 'wwwroot'

$previousApiBase = $env:VITE_API_BASE_URL
Push-Location $backoffice
try {
    $env:VITE_API_BASE_URL = '/api'
    & npm.cmd run build -- --outDir $webRoot --emptyOutDir
    if ($LASTEXITCODE -ne 0) { throw 'Backoffice build failed.' }
}
finally {
    $env:VITE_API_BASE_URL = $previousApiBase
    Pop-Location
}
if (-not (Test-Path -LiteralPath (Join-Path $webRoot 'index.html') -PathType Leaf)) {
    throw 'The backoffice build does not contain index.html.'
}
Write-Host "Build complete: $output"
