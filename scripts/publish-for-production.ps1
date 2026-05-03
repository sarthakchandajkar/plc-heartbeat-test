<#
.SYNOPSIS
  Build release artifacts: ASP.NET API + Next.js (with API URL baked in at build time).

.PARAMETER PublicApiBaseUrl
  Base URL the browser will use to call the API, e.g. http://10.0.0.5:5192
  (no trailing slash). Use the URL as clients on the network will see it.

.PARAMETER OutputRoot
  Folder under the repo root that receives `api` and `frontend` subfolders.

.PARAMETER SelfContained
  If set, publishes the API as win-x64 self-contained (no .NET runtime install on server).
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $PublicApiBaseUrl,

    [string] $OutputRoot = "artifacts",

    [switch] $SelfContained
)

$ErrorActionPreference = "Stop"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
Set-Location $RepoRoot

$artifactRoot = Join-Path $RepoRoot $OutputRoot
$outApi = Join-Path $artifactRoot "api"
$outFrontend = Join-Path $artifactRoot "frontend"

if (Test-Path $outApi) { Remove-Item $outApi -Recurse -Force }
if (Test-Path $outFrontend) { Remove-Item $outFrontend -Recurse -Force }
New-Item -ItemType Directory -Path $outApi -Force | Out-Null
New-Item -ItemType Directory -Path $outFrontend -Force | Out-Null

Write-Host "Publishing API -> $outApi" -ForegroundColor Cyan
$pubArgs = @(
    "publish",
    (Join-Path $RepoRoot "backend\PlcHeartbeat.Api\PlcHeartbeat.Api.csproj"),
    "-c", "Release",
    "-o", $outApi
)
if ($SelfContained) {
    $pubArgs += @("-r", "win-x64", "--self-contained", "true")
}
else {
    $pubArgs += @("--self-contained", "false")
}
& dotnet @pubArgs
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

Write-Host "Building Next.js (NEXT_PUBLIC_API_BASE_URL = $PublicApiBaseUrl) -> $outFrontend" -ForegroundColor Cyan
Push-Location (Join-Path $RepoRoot "frontend")
if (-not (Test-Path "node_modules")) {
    npm ci
    if ($LASTEXITCODE -ne 0) { throw "npm ci failed" }
}
# `.env.local` overrides process env at build time; move it aside so the URL you pass wins.
$envLocal = Join-Path (Get-Location) ".env.local"
$envLocalBackup = $null
if (Test-Path $envLocal) {
    $envLocalBackup = "$envLocal.publish-temp"
    Move-Item -LiteralPath $envLocal -Destination $envLocalBackup -Force
}
try {
    $env:NEXT_PUBLIC_API_BASE_URL = $PublicApiBaseUrl
    $env:NODE_ENV = "production"
    npm run build
    if ($LASTEXITCODE -ne 0) { throw "npm run build failed" }
}
finally {
    if ($envLocalBackup -and (Test-Path $envLocalBackup)) {
        Move-Item -LiteralPath $envLocalBackup -Destination $envLocal -Force
    }
}

# Standalone output: .next + node_modules + package files required to run `next start`
$items = @(
    ".next",
    "node_modules",
    "package.json",
    "package-lock.json",
    "next.config.ts",
    "public"
)
foreach ($name in $items) {
    $src = Join-Path (Get-Location) $name
    if (Test-Path $src) {
        Copy-Item $src (Join-Path $outFrontend $name) -Recurse -Force
    }
}

Pop-Location

$readme = @"

Artifacts written under: $(Join-Path $OutputRoot "<api|frontend>")

On the Windows server (after copying this folder):

1) Install .NET 10 Runtime / Hosting Bundle (skip if you used -SelfContained for the API)
   https://dotnet.microsoft.com/download/dotnet/10.0

2) API (PowerShell), adjust env as needed:
   cd $(Join-Path $OutputRoot "api")
   `$env:ASPNETCORE_URLS = "http://0.0.0.0:5192"
   `$env:ASPNETCORE_ENVIRONMENT = "Production"
   `$env:Plc__Ip = "192.168.0.71"
   .\PlcHeartbeat.Api.exe

3) UI (Node.js LTS on the server; second PowerShell window):
   cd $(Join-Path $OutputRoot "frontend")
   # If you copied node_modules from the build PC, run:
   npm run start:public
   # Else: npm ci --omit=dev   then   npm run start:public
   # Listens on 0.0.0.0:3000 via package.json script start:public.

Firewall (elevated PowerShell), example:
  New-NetFirewallRule -DisplayName "PLC Heartbeat API 5192" -Direction Inbound -Protocol TCP -LocalPort 5192 -Action Allow
  New-NetFirewallRule -DisplayName "PLC Heartbeat UI 3000" -Direction Inbound -Protocol TCP -LocalPort 3000 -Action Allow

Test:
  Invoke-RestMethod http://127.0.0.1:5192/api/heartbeat
"@ 
$readmePath = Join-Path $artifactRoot "README-DEPLOY.txt"
Set-Content -Path $readmePath -Value $readme.TrimEnd() -Encoding UTF8

Write-Host ""
Write-Host "Done. See $readmePath" -ForegroundColor Green
