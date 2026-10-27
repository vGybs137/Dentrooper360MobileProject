param(
    [string]$Configuration = 'Release',
    [Parameter(Mandatory = $true)]
    [string]$Destination
)

$ErrorActionPreference = 'Stop'

$srcRoot = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$versionNode = Select-Xml -Path (Join-Path $srcRoot 'Dentrooper360SyncService.Worker\Dentrooper360SyncService.Worker.csproj') -XPath '/Project/PropertyGroup/Version'
$version = $versionNode.Node.InnerText.Trim()
if ([string]::IsNullOrWhiteSpace($version)) {
    Write-Host 'Dentrooper360SyncService.Worker.csproj must define Version.'
    exit 1
}

$setupSource = Join-Path $srcRoot "Dentrooper360SyncService.Bundle\bin\$Configuration\Dentrooper360SyncServiceSetup.exe"
$msiSource = Join-Path $srcRoot "Dentrooper360SyncService.Installer\bin\$Configuration\Dentrooper360SyncService.msi"
foreach ($source in @($setupSource, $msiSource)) {
    if (-not (Test-Path -LiteralPath $source)) {
        Write-Host "Installer output was not found: $source"
        exit 1
    }
}

New-Item -ItemType Directory -Force -Path $Destination | Out-Null
$setupName = "Dentrooper360SyncServiceSetup-$version.exe"
$msiName = "Dentrooper360SyncService-$version.msi"
Copy-Item -LiteralPath $setupSource -Destination (Join-Path $Destination $setupName) -Force
Copy-Item -LiteralPath $msiSource -Destination (Join-Path $Destination $msiName) -Force

$statusPath = Join-Path $srcRoot 'Dentrooper360SyncService.Installer\obj\signing-status.txt'
$status = 'unsigned'
if (Test-Path -LiteralPath $statusPath) {
    $status = [System.IO.File]::ReadAllText($statusPath).Trim()
}

$signingNote = if ($status -eq 'signed') {
    'Signed with the Authenticode certificate from the CI secret store.'
} else {
    'Unsigned. Set AUTHENTICODE_PFX_BASE64 and AUTHENTICODE_PASSWORD to sign the service executable, MSI, and bundle.'
}

$lines = @(
    "# Signing: $status",
    "# $signingNote"
)
foreach ($name in @($setupName, $msiName)) {
    $hash = (Get-FileHash -LiteralPath (Join-Path $Destination $name) -Algorithm SHA256).Hash.ToLowerInvariant()
    $lines += "$hash  $name"
}

$checksumPath = Join-Path $Destination 'SHA256SUMS.txt'
[System.IO.File]::WriteAllLines($checksumPath, $lines)
Write-Host ($lines -join [Environment]::NewLine)

if ($env:GITHUB_STEP_SUMMARY) {
    $summary = @(
        '## Installer artifacts',
        '',
        "- $setupName",
        "- $msiName",
        '- SHA256SUMS.txt',
        '',
        $signingNote
    ) -join [Environment]::NewLine
    Add-Content -Path $env:GITHUB_STEP_SUMMARY -Value $summary
}
