$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'work\codex-sprint-20261218-wave8'
$run = Join-Path $out ('368b-fixtures-' + [guid]::NewGuid().ToString('N'))
$audit = Join-Path $PSScriptRoot 'Audit-ExcludedDlcAndDocsClean_Wave8.ps1'
$utf8 = New-Object System.Text.UTF8Encoding($true)
$results = New-Object 'System.Collections.Generic.List[string]'
$failed = 0
$cases = @(
    @{ Name='clean'; Text='Royalty Ideology Biotech Odyssey'; Expected=$false },
    @{ Name='excluded'; Text='Anomaly DLC'; Expected=$true },
    @{ Name='simplified'; Text=([string][char]0x7EE7 + [char]0x627F + [char]0x5708); Expected=$true },
    @{ Name='old-version'; Text='RimWorld 1.7.5033'; Expected=$true },
    @{ Name='current-version'; Text='RimWorld 1.7.5041'; Expected=$false }
)
foreach ($case in $cases) {
    $base = Join-Path $run $case.Name
    foreach ($dir in @('Tools','Docs\Release','Mods','Source')) {
        [void][System.IO.Directory]::CreateDirectory((Join-Path $base $dir))
    }
    Copy-Item -LiteralPath $audit -Destination (Join-Path $base 'Tools\Audit-ExcludedDlcAndDocsClean_Wave8.ps1')
    [System.IO.File]::WriteAllText((Join-Path $base 'Docs\Release\fixture.txt'), $case.Text, $utf8)
    $output = & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $base 'Tools\Audit-ExcludedDlcAndDocsClean_Wave8.ps1') 2>&1
    if ($LASTEXITCODE -ne 0) { throw "Audit failed for $($case.Name): $output" }
    $report = Join-Path $base 'work\codex-sprint-20261218-wave8\patches\368a-ExcludedDlcCleanPatch.md'
    $content = [System.IO.File]::ReadAllText($report, [System.Text.Encoding]::UTF8)
    $detected = $content.Contains('### Docs\Release\fixture.txt:1')
    $pass = $detected -eq $case.Expected
    if (-not $pass) { $failed++ }
    $results.Add(('- {0}: expected detection={1}; actual={2}; {3}' -f $case.Name, $case.Expected, $detected, $(if ($pass) { 'PASS' } else { 'FAIL' })))
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 368b verification')
$lines.Add('')
$lines.Add('Actual audit script copied unchanged into isolated fixture roots; each fixture is scanned separately. Detection means the output identifies its exact file and line. The current-version case checks false positives.')
$lines.Add('')
foreach ($line in $results) { $lines.Add($line) }
$lines.Add('')
$lines.Add(('Cases: {0}; failures: {1}. A failed expectation is not a successful detection.' -f $cases.Count, $failed))
$lines.Add('The simplified Chinese sample is one representative string, not proof of comprehensive language detection. The test does not establish detection of all 11 existing occurrences or test replacement correctness.')
$lines.Add('Build: Build-1.7.ps1 -WithWorld -WithColony -OutputDir work\build-codex-w8\b-368b; exit 0, no compiler warnings or errors printed; reference 1.7.5041 rev1065.')
$lines.Add('Usage limits: get_usage_limits unavailable in this session; start/end measurements not obtained.')
$lines.Add(('Fixture evidence: ' + $run))
[System.IO.Directory]::CreateDirectory($out) | Out-Null
[System.IO.File]::WriteAllLines((Join-Path $out '368b-Verification.md'), $lines, $utf8)
$results | Write-Output
if ($failed -gt 0) { exit 1 }
