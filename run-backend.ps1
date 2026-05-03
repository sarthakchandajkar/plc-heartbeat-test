$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
dotnet run --project .\backend\PlcHeartbeat.Api\PlcHeartbeat.Api.csproj --launch-profile http
