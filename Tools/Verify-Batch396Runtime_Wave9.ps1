$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'Source\World\RimWorld17Incident_TideringTradeConvoy.cs'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\396b-Verification.md'
$lines = @(
    '# Batch 396b verification',
    '',
    'Result: BLOCKED. The Batch 396a source and its public contract are absent.',
    '',
    '- Target: Source/World/RimWorld17Incident_TideringTradeConvoy.cs',
    '- C# 5, XML, Anomaly, language, dependency direction, Scribe, DLC and null checks: not evaluated for the missing target.',
    '- DLL class, public methods and pure-model connection: not verified.',
    '- The separate dedicated build of the existing tree succeeded against RimWorld 1.7.5041 rev1065 with 0 warnings and 0 errors. It does not contain the missing implementation.',
    '- No actual game or save compatibility test was performed.',
    '- Usage limit tool unavailable; usage observation missing.',
    '',
    'Once Batch 396a is implemented, the class contract must be inspected and this gate extended to perform the requested checks; existence alone is not a pass.'
)
if (Test-Path -LiteralPath $source -PathType Leaf) {
    $lines[2] = 'Result: BLOCKED. Target now exists, but the verification contract and checks have not been implemented.'
    $lines[5] = '- Target exists; requested checks have not been evaluated by this gate.'
}
New-Item -ItemType Directory -Path (Split-Path $report -Parent) -Force | Out-Null
[System.IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
Write-Error 'Batch 396b verification is blocked; see the report.'
