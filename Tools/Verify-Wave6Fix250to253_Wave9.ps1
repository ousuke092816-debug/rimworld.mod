$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$root = Split-Path $PSScriptRoot -Parent
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\422b-Verification.md'
$names = @(
    'OdysseyGravshipAndOrbitalRelayContractModel',
    'ArtAndTaleRulePackGrammarModel',
    'EightScenarioStartingWealthAndRosterModel',
    'SaveMigrationSchema9To10DryRunModel'
)
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 422b verification — BLOCKED')
$lines.Add('')
$lines.Add('Preflight only. No tests were compiled or run; no PASS is claimed.')
for ($i = 0; $i -lt $names.Count; $i++) {
    $batch = 250 + $i
    $model = 'Source\Core\' + $names[$i] + '.cs'
    $test = 'Tests\Batch' + $batch + '\' + $names[$i] + 'Tests.cs'
    foreach ($path in @($model, $test)) {
        $present = Test-Path -LiteralPath (Join-Path $root $path) -PathType Leaf
        $lines.Add(('- Batch {0}: `{1}` — {2}' -f $batch, $path, $(if ($present) { 'present' } else { 'MISSING' })))
    }
}
$lines.Add('')
$lines.Add('The requested test runner and independent DTD, Anomaly, assertion-count and language verification remain unimplemented. This script fails closed even if files later appear.')
$lines.Add('Batch 422a reports that the models and tests are unimplemented and that Tier 1 design and save-compatibility decisions are pending.')
$lines.Add('Dedicated existing-product build: `work/build-codex-w9/b-422b`; exit 0, no warnings or errors reported; RimWorld 1.7.5041 rev1065. This does not validate the missing models.')
$lines.Add('Usage limit tool unavailable; start and end observations missing.')
[IO.File]::WriteAllLines($report, $lines.ToArray(), (New-Object Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
exit 1
