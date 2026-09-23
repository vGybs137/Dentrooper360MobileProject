param(
    [string]$WizardDir = $env:WIZARD_DIR,
    [string]$Output = $env:WIZARD_PAYLOAD_WXS
)

if ([string]::IsNullOrWhiteSpace($WizardDir) -or [string]::IsNullOrWhiteSpace($Output)) {
    throw "WIZARD_DIR and WIZARD_PAYLOAD_WXS are required."
}

$root = (Resolve-Path $WizardDir).Path.TrimEnd('\')
$sqlRoot = Join-Path $root 'sql'
$files = Get-ChildItem -Path $root -Recurse -File | Where-Object {
    ($_.Extension -in '.dll', '.json' -or ($sqlRoot -and $_.FullName.StartsWith($sqlRoot, [StringComparison]::OrdinalIgnoreCase))) -and
    $_.Name -ne '.gitkeep'
}

function Format-Xml([string]$value) {
    return $value.Replace('&', '&amp;').Replace('"', '&quot;').Replace('<', '&lt;')
}

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('<Wix xmlns="http://wixtoolset.org/schemas/v4/wxs">')
$lines.Add('  <Fragment>')
$lines.Add('    <PayloadGroup Id="WizardPayloads">')
foreach ($file in $files) {
    $relative = $file.FullName.Substring($root.Length + 1)
    $id = 'pay_' + (($relative -replace '\\', '_') -replace '[^A-Za-z0-9_]', '_')
    $source = Format-Xml ($file.FullName.Replace('\', '/'))
    $lines.Add("      <Payload Id=`"$id`" SourceFile=`"$source`" Name=`"$(Format-Xml $relative)`" />")
}

$lines.Add('    </PayloadGroup>')
$lines.Add('  </Fragment>')
$lines.Add('</Wix>')
$outputDirectory = Split-Path $Output -Parent
if (-not (Test-Path $outputDirectory)) {
    New-Item -ItemType Directory -Path $outputDirectory | Out-Null
}

[System.IO.File]::WriteAllLines($Output, $lines)
