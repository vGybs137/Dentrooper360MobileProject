#Requires -Version 5.1
<#
.SYNOPSIS
  Publishes Clinic.Api (Release, net9.0, framework-dependent) for IIS.

.PARAMETER Destination
  Optional folder to copy the publish output into (e.g. a network share or
  local staging path used to deploy to the Windows Server).

.EXAMPLE
  .\publish-iis.ps1

.EXAMPLE
  .\publish-iis.ps1 -Destination '\\fileserver\deploy\clinic-api'
#>
[CmdletBinding()]
param(
    [string]$Destination
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $repoRoot 'src\Clinic.Api\Clinic.Api.csproj'
$profile = 'IIS-Mobile'

if (-not (Test-Path $apiProject)) {
    throw "Clinic.Api project not found at $apiProject"
}

Write-Host "Publishing Clinic.Api with profile '$profile'..."
dotnet publish $apiProject -c Release -p:PublishProfile=$profile
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

$publishDir = Join-Path $repoRoot 'src\Clinic.Api\bin\Release\net9.0\publish'
if (-not (Test-Path $publishDir)) {
    throw "Publish output not found at $publishDir"
}

Write-Host "Publish output: $publishDir"

if ($Destination) {
    New-Item -ItemType Directory -Force -Path $Destination | Out-Null
    Write-Host "Copying publish output to $Destination ..."
    Copy-Item -Path (Join-Path $publishDir '*') -Destination $Destination -Recurse -Force
    Write-Host "Copied to $Destination"
}

Write-Host 'Done. See windows-server-2022.md for IIS setup on the server.'
