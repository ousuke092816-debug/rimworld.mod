param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$audit = Join-Path $PSScriptRoot 'Audit-HotPathAndHygiene_Wave11.ps1'
$base = Join-Path $root 'work\codex-terra-wave11'
[System.IO.Directory]::CreateDirectory($base) | Out-Null
$sandbox = Join-Path $base ('518b-fixture-' + [Guid]::NewGuid().ToString('N'))
$results = New-Object 'System.Collections.Generic.List[string]'
$failed = 0
$cases = @(
    @{ Name='every-tick'; Guard=''; Expected=$true },
    @{ Name='throttled'; Guard='if (tick % 250 != 0) return;'; Expected=$false }
)
try {
    foreach ($case in $cases) {
        $caseRoot = Join-Path $sandbox $case.Name
        foreach ($dir in @('Tools','Source\Core','Source\World','Source\Colony')) {
            [System.IO.Directory]::CreateDirectory((Join-Path $caseRoot $dir)) | Out-Null
        }
        Copy-Item -LiteralPath $audit -Destination (Join-Path $caseRoot 'Tools\Audit-HotPathAndHygiene_Wave11.ps1')
        $code = @"
class Fixture {
    int tick;
    void WorldComponentTick() {
        $($case.Guard)
        foreach (var def in DefDatabase<ThingDef>.AllDefs) { Consume(def); }
    }
}
"@
        [System.IO.File]::WriteAllText((Join-Path $caseRoot 'Source\Core\Fixture.cs'), $code)
        & (Join-Path $caseRoot 'Tools\Audit-HotPathAndHygiene_Wave11.ps1') | Out-Host
        $reportPath = Join-Path $caseRoot 'work\codex-terra-wave11\518a-StaticHygieneAndHotPathReport.md'
        $report = [System.IO.File]::ReadAllText($reportPath)
        $match = [regex]::Match($report, '(?m)^- \[6\] `Source/Core/Fixture\.cs:\d+` WorldComponentTick - DefDatabase enumeration, loop:')
        $detected = $match.Success
        $pass = $detected -eq $case.Expected
        if (-not $pass) { $failed++ }
        $results.Add(('| {0} | {1} | {2} | {3} |' -f $case.Name, $case.Expected, $detected, $(if ($pass) { 'PASS' } else { 'FAIL' })))
    }
    $lines = New-Object 'System.Collections.Generic.List[string]'
    $lines.Add('# Wave 11 Batch 518b: self-test verification')
    $lines.Add('')
    $lines.Add('Result: ' + $(if ($failed -eq 0) { 'PASS' } else { 'FAIL' }))
    $lines.Add('The requested classification treats an unthrottled costly operation as a hit and a throttled operation as a non-hit. Both fixtures execute the original audit in isolated roots with identical costly operations; the latter adds an early-return interval guard.')
    $lines.Add('')
    $lines.Add('| Fixture | Expected hit | Actual hit | Result |')
    $lines.Add('| --- | --- | --- | --- |')
    foreach ($result in $results) { $lines.Add($result) }
    $lines.Add('')
    $lines.Add("Cases: $($cases.Count); failures: $failed. This finite fixture set cannot establish universal 100% discrimination.")
    $lines.Add('The audit is a lexical inventory: it explicitly does not account for tick guards or control flow. A throttled operation is still reported. A hit is a review candidate, not a confirmed defect; absence of a hit is not evidence of safety.')
    $lines.Add('No game execution, compilation, XML or DLC input was involved. Usage-limit tool was unavailable; no usage observation was invented.')
    $lines.Add(('Audit SHA-256: ' + (Get-FileHash -LiteralPath $audit -Algorithm SHA256).Hash))
    $lines.Add(('Fixture and original audit output: `' + $sandbox.Substring($root.Length + 1).Replace('\','/') + '`'))
    [System.IO.File]::WriteAllLines((Join-Path $base '518b-Verification.md'), $lines, (New-Object System.Text.UTF8Encoding($true)))
    $lines | ForEach-Object { Write-Host $_ }
    if ($failed -gt 0) { exit 1 }
} catch {
    Write-Error $_
    exit 2
}
