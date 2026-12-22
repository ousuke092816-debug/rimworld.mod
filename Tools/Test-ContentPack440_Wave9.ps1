Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$inputDir = Join-Path $root 'work\codex-sprint-20261218-wave9\content-xml'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\440b-Verification.md'
$files = @(Get-ChildItem -LiteralPath $inputDir -Filter '440a-WhitecrownQuests_*.xml' -File)
$lines = @(
    '# Batch 440b verification',
    '',
    'Status: BLOCKED. No verification checks have passed.',
    ('Matching XML files found: {0}.' -f $files.Count),
    'Batch 440a reports that the candidate pack was not generated (see 440a-report.md).',
    'Strict XML parsing, duplicate and existing Def collision checks, JA/EN keys and placeholders, terminology, DLC terms, and required tags remain unverified.',
    'This script is only an input guard; the validator still requires implementation against the completed candidate pack.',
    'Dedicated build: RimWorld 1.7.5041 rev1065; exit 0, no warnings or errors reported.',
    'Usage limits tool unavailable; usage observations were not recorded.'
)
[System.IO.File]::WriteAllLines($report, $lines, [System.Text.Encoding]::UTF8)
throw 'Verification blocked: candidate pack missing or validator not yet implemented. See 440b-Verification.md.'
