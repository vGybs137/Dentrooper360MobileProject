param(
    [Parameter(Mandatory = $true)]
    [string]$Path
)

$ErrorActionPreference = 'Stop'

$pfx = $env:AUTHENTICODE_PFX_BASE64
$password = $env:AUTHENTICODE_PASSWORD
$pfxSet = -not [string]::IsNullOrWhiteSpace($pfx)
$passwordSet = -not [string]::IsNullOrWhiteSpace($password)

$installerRoot = Split-Path $PSScriptRoot -Parent
$statusPath = Join-Path $installerRoot 'obj\signing-status.txt'
New-Item -ItemType Directory -Force -Path (Split-Path $statusPath -Parent) | Out-Null

function Set-SigningStatus([string]$Status) {
    [System.IO.File]::WriteAllText($statusPath, $Status)
}

if (-not $pfxSet -and -not $passwordSet) {
    Write-Host "Authenticode certificate is not configured. Leaving unsigned: $Path"
    Set-SigningStatus 'unsigned'
    exit 0
}

if (-not $pfxSet -or -not $passwordSet) {
    Write-Host 'Set both AUTHENTICODE_PFX_BASE64 and AUTHENTICODE_PASSWORD, or omit both to leave the installer unsigned.'
    exit 1
}

if (-not (Test-Path -LiteralPath $Path)) {
    Write-Host "Cannot sign because the file was not found: $Path"
    exit 1
}

$tempPfx = Join-Path ([System.IO.Path]::GetTempPath()) ("d360-sign-" + [guid]::NewGuid().ToString('N') + '.pfx')
try {
    [System.IO.File]::WriteAllBytes($tempPfx, [Convert]::FromBase64String($pfx.Trim()))
    $sdkRoot = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
    $signtool = Get-ChildItem -Path $sdkRoot -Recurse -Filter signtool.exe -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match '\\x64\\signtool.exe$' } |
        Sort-Object FullName -Descending |
        Select-Object -First 1
    if (-not $signtool) {
        Write-Host 'signtool.exe was not found in the Windows SDK.'
        exit 1
    }

    & $signtool.FullName sign /fd SHA256 /td SHA256 /tr http://timestamp.digicert.com /f $tempPfx /p $password $Path
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }

    Set-SigningStatus 'signed'
}
finally {
    if (Test-Path -LiteralPath $tempPfx) {
        Remove-Item -LiteralPath $tempPfx -Force
    }
}
