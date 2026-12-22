param(
    [string]$AuditPath = (Join-Path $PSScriptRoot 'Audit-ScribeAndZeroDlcV3_Wave10.ps1'),
    [string]$ReportPath = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261219-wave10\474b-Verification.md')
)
$ErrorActionPreference = 'Stop'
$lines = @(
    '# Batch 474b verification',
    '',
    'Status: NOT VERIFIED. 0/8 synthetic judgments executed.',
    '',
    ('Required auditor: {0}' -f $AuditPath)
)
if (-not (Test-Path -LiteralPath $AuditPath -PathType Leaf)) {
    $lines += 'The required v3 auditor is missing. No synthetic judgment was run.'
} else {
    $lines += 'The v3 auditor exists, but its input and output contract and the eight synthetic judgments are not defined in this verification script. No synthetic judgment was run.'
}
$lines += ''
$lines += 'Dedicated build: Core, World and Colony succeeded with no warnings or errors; RimWorld 1.7.5041 rev1065. This does not establish auditor correctness or 0-DLC runtime behavior.'
$lines += 'Usage-limit tool was unavailable; start and end observations are missing.'
[IO.Directory]::CreateDirectory((Split-Path $ReportPath -Parent)) | Out-Null
[IO.File]::WriteAllLines($ReportPath, $lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
exit 1
