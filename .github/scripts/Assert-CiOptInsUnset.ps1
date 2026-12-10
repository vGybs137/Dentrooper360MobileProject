# Fails when a destructive SQL, benchmark, provisioning, or installer-lifecycle
# opt-in is present. Values are not printed.
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string[]]$Name
)

$ErrorActionPreference = 'Stop'
$failed = $false
$names = New-Object System.Collections.Generic.List[string]

# -File passes "A,B" as one argument. A PowerShell script splits that array.
foreach ($variable in $Name) {
    foreach ($part in ($variable -split ',')) {
        $trimmed = $part.Trim()
        if (-not [string]::IsNullOrWhiteSpace($trimmed)) {
            $names.Add($trimmed) | Out-Null
        }
    }
}

foreach ($variable in $names) {
    $value = [Environment]::GetEnvironmentVariable($variable)
    if ([string]::IsNullOrWhiteSpace($value)) {
        Write-Host "$variable is unset."
        continue
    }

    Write-Host "$variable is set. Normal CI leaves this opt-in unset so destructive tests stay skipped."
    $failed = $true
}

if ($failed) {
    exit 1
}
