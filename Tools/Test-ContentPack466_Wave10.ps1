$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dir = Join-Path $root 'work\codex-sprint-20261219-wave10\content-xml'
$report = Join-Path $root 'work\codex-sprint-20261219-wave10\466b-Verification.md'
$names = @('466a-ReductionSwarmUnits_Defs.xml', '466a-ReductionSwarmUnits_Keyed_JA.xml', '466a-ReductionSwarmUnits_Keyed_EN.xml')
$missing = @($names | Where-Object { -not (Test-Path -LiteralPath (Join-Path $dir $_) -PathType Leaf) })
$lines = @('# Batch 466b verification', '', '**FAIL / incomplete**', '')
if ($missing.Count -gt 0) {
    $lines += 'Required 466a XML inputs are missing:'
    $lines += @($missing | ForEach-Object { '- `content-xml/' + $_ + '`' })
} else {
    $lines += 'Inputs exist, but the full validation has not been implemented. No PASS is claimed.'
}
$lines += @('', 'Eight units, Def collisions, localization parity, simplified Chinese, and Anomaly exclusion were not verified.', 'See `content-xml/466a-ReductionSwarmUnits_Manifest.md` for the upstream incomplete-work record.', '', 'Dedicated Core/World/Colony build: succeeded against RimWorld 1.7.5041 rev1065, with no warnings or errors reported. This does not validate XML.', 'Usage limits tool was unavailable; usage observations are missing.')
[System.IO.File]::WriteAllLines($report, [string[]]$lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | Write-Output
exit 1
