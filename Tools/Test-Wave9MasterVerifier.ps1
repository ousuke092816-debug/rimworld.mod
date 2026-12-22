param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261218-wave9'
$sandbox = Join-Path $out ('452b-selftest-' + [guid]::NewGuid().ToString('N'))
foreach ($dir in @('Source','Mods','Build','Tools','work\codex-sprint-20261218-wave9\content-xml')) {
    New-Item -ItemType Directory -Force -Path (Join-Path $sandbox $dir) | Out-Null
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Run-Wave9AllVerifiers.ps1') -Destination (Join-Path $sandbox 'Tools')
$ids = @(382..421) + @(437..451)
$utf8 = New-Object Text.UTF8Encoding($false)
$reportDir = Join-Path $sandbox 'work\codex-sprint-20261218-wave9'
function Set-Fixtures([int]$exitCode, [bool]$writeReport) {
    foreach ($id in $ids) {
        $name = if ($id -le 421) { "Verify-Batch${id}_Wave9.ps1" } else { "Test-ContentPack${id}_Wave9.ps1" }
        $body = if ($writeReport) { "`$p = Join-Path (Split-Path `$PSScriptRoot -Parent) 'work\codex-sprint-20261218-wave9\${id}b-Verification.md'`r`n[IO.File]::WriteAllText(`$p, 'fixture')`r`nexit $exitCode`r`n" } else { "exit $exitCode`r`n" }
        [IO.File]::WriteAllText((Join-Path $sandbox "Tools\$name"), $body, $utf8)
    }
}
function Invoke-Case([string]$name, [int]$fixtureExit, [bool]$writeReport, [int]$expectedExit, [string]$expectedStatus) {
    Set-Fixtures $fixtureExit $writeReport
    $log = Join-Path $out ("452b-$name-" + [IO.Path]::GetFileName($sandbox) + '.log')
    $old = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $sandbox 'Tools\Run-Wave9AllVerifiers.ps1') *> $log
    $code = $LASTEXITCODE
    $ErrorActionPreference = $old
    $summary = Join-Path $reportDir '452a-Wave9MasterVerifierSummary.md'
    if (!(Test-Path -LiteralPath $summary)) { throw "$name summary missing; exit=$code log=$log" }
    $text = [IO.File]::ReadAllText($summary)
    $rows = @($text -split "`r?`n" | Where-Object { $_ -match '^\| \d+b \|' })
    $matching = @($rows | Where-Object { $_ -match ('\| ' + $expectedStatus + ' \| ' + $fixtureExit + ' \|') })
    $ok = ($code -eq $expectedExit -and $rows.Count -eq 55 -and $matching.Count -eq 55)
    [pscustomobject]@{ Name=$name; Exit=$code; Rows=$rows.Count; Matching=$matching.Count; Expected=$expectedStatus; Ok=$ok; Log=$log }
}
$cases = @(
    Invoke-Case 'nonzero-with-report' 17 $true 1 'FAIL'
    Invoke-Case 'zero-with-report' 0 $true 0 'PASS'
    Invoke-Case 'zero-without-report' 0 $false 1 'FAIL'
)
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 9 master verifier self-test (452b)')
$lines.Add('')
$lines.Add(('UTC: ' + [DateTime]::UtcNow.ToString('o')))
$lines.Add(('Isolated fixture root: ' + $sandbox))
$lines.Add('The original master script was copied unchanged into an isolated root; all 55 expected verifier names were replaced with controlled fixtures. Each run creates its own isolated master run directory.')
$lines.Add('')
$lines.Add('| Case | Master exit | Summary rows | Expected rows | Result |')
$lines.Add('| --- | ---: | ---: | ---: | --- |')
foreach ($c in $cases) { $lines.Add(('| {0} | {1} | {2} | {3}/55 {4} | {5} |' -f $c.Name,$c.Exit,$c.Rows,$c.Matching,$c.Expected,$(if ($c.Ok) {'PASS'} else {'FAIL'}))) }
$lines.Add('')
$lines.Add('Nonzero fixtures emit a report before exit 17, isolating exit-code detection. Missing-report fixtures exit 0. The passing control verifies the harness can recognize success. This tests the fixture scenarios, not all possible failure modes or actual game behavior.')
$lines.Add('Usage limits tool unavailable; start/end observations missing.')
foreach ($c in $cases) { $lines.Add(('- {0} log: {1}' -f $c.Name,$c.Log)) }
[IO.File]::WriteAllLines((Join-Path $out '452b-Verification.md'), $lines, $utf8)
$cases | Format-Table -AutoSize
if (@($cases | Where-Object { -not $_.Ok }).Count -ne 0) { exit 1 }
