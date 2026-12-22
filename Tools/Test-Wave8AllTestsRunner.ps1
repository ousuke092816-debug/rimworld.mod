param([int]$TimeoutSeconds = 180)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$base = Join-Path $root 'work\codex-sprint-20261218-wave8'
$run = Join-Path $base ('379b-selftest-' + [guid]::NewGuid().ToString('N'))
$sandbox = Join-Path $run 'isolated'
$report = Join-Path $base '379b-Verification.md'
$utf8 = New-Object Text.UTF8Encoding($false)
New-Item -ItemType Directory -Force -Path (Join-Path $sandbox 'Tools'), (Join-Path $sandbox 'Tests'), (Join-Path $sandbox 'Source') | Out-Null
Copy-Item -LiteralPath (Join-Path $root 'Tools\Run-Wave8AllTests.ps1') -Destination (Join-Path $sandbox 'Tools\Run-Wave8AllTests.ps1')
foreach ($id in 322..366) {
    $source = Join-Path $root ('Tests\Batch' + $id)
    if (Test-Path -LiteralPath $source) { Copy-Item -LiteralPath $source -Destination (Join-Path $sandbox 'Tests') -Recurse }
}
Copy-Item -Path (Join-Path $root 'Source\*') -Destination (Join-Path $sandbox 'Source') -Recurse
$runner = Join-Path $sandbox 'Tools\Run-Wave8AllTests.ps1'
$summary = Join-Path $sandbox 'work\codex-sprint-20261218-wave8\379a-Wave8TestSummary.md'
$checks = New-Object 'System.Collections.Generic.List[object]'
function Invoke-Scenario([string]$name) {
    $log = Join-Path $run ($name + '.log')
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $runner -TimeoutSeconds $TimeoutSeconds *> $log
    $code = $LASTEXITCODE
    if (-not (Test-Path -LiteralPath $summary)) { throw "Missing summary for $name; exit $code" }
    $content = [IO.File]::ReadAllText($summary)
    Copy-Item -LiteralPath $summary -Destination (Join-Path $run ($name + '-summary.md'))
    return @{ Code = $code; Content = $content }
}
try {
    $normal = Invoke-Scenario 'normal'
    $normalOk = $normal.Code -eq 0 -and $normal.Content -match 'Suites: 45\s+\|\s+PASS: 45\s+\|\s+Other: 0' -and $normal.Content -match 'Discovered: 45/45'
    $checks.Add([pscustomobject]@{Name='Normal'; Ok=$normalOk; Detail=('exit ' + $normal.Code + '; 45 suites required')})
    $candidate = @(Get-ChildItem (Join-Path $sandbox 'Tests\Batch322') -Recurse -File -Filter '*.cs')
    if ($candidate.Count -ne 1) { throw 'Expected exactly one Batch322 test for controlled mutation.' }
    $test = $candidate[0].FullName
    $original = [IO.File]::ReadAllBytes($test)
    try {
        [IO.File]::WriteAllText($test, 'using System; public static class RunnerInjectedFailure { public static int Main() { Console.WriteLine("FAIL: injected failure"); Console.WriteLine("1 passed, 1 failed"); return 1; } }', $utf8)
        $failed = Invoke-Scenario 'injected-fail'
        $failOk = $failed.Code -ne 0 -and $failed.Content -match 'Suites: 45\s+\|\s+PASS: 44\s+\|\s+Other: 1' -and $failed.Content -match '(?m)^\| Tests[\\/]Batch322[\\/].*\| FAIL \|.*Exit 1;.*1 passed, 1 failed'
        $checks.Add([pscustomobject]@{Name='Injected FAIL'; Ok=$failOk; Detail=('exit ' + $failed.Code + '; injected suite must be FAIL')})
        [IO.File]::WriteAllText($test, 'using System; public static class RunnerZeroCases { public static int Main() { Console.WriteLine("0 passed, 0 failed"); return 0; } }', $utf8)
        $zero = Invoke-Scenario 'zero-cases'
        $zeroOk = $zero.Code -ne 0 -and $zero.Content -match 'Suites: 45\s+\|\s+PASS: 44\s+\|\s+Other: 1' -and $zero.Content -match '(?m)^\| Tests[\\/]Batch322[\\/].*\| FAIL \|.*Exit 0;.*0 passed, 0 failed'
        $checks.Add([pscustomobject]@{Name='Zero cases'; Ok=$zeroOk; Detail=('exit ' + $zero.Code + '; zero-case suite must be FAIL')})
    } finally { [IO.File]::WriteAllBytes($test, $original) }
} catch {
    $checks.Add([pscustomobject]@{Name='Execution'; Ok=$false; Detail=$_.Exception.ToString()})
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 8 runner self-test (379b)')
$lines.Add('')
$lines.Add('UTC: ' + [DateTime]::UtcNow.ToString('u'))
$lines.Add('Isolated run and original logs: `' + $run + '`')
$lines.Add('Runner SHA256: `' + (Get-FileHash -Algorithm SHA256 (Join-Path $root 'Tools\Run-Wave8AllTests.ps1')).Hash + '`')
$lines.Add('The runner and inputs were copied; only the isolated Batch322 test was replaced for the negative scenarios. Original files and the original runner summary were not changed.')
$lines.Add('')
$lines.Add('| Scenario | Result | Evidence |')
$lines.Add('| --- | --- | --- |')
foreach ($check in $checks) { $result = if ($check.Ok) { 'PASS' } else { 'FAIL' }; $lines.Add(('| ' + $check.Name + ' | ' + $result + ' | ' + ($check.Detail -replace '[\r\n|]+',' ') + ' |')) }
$lines.Add('')
$lines.Add('Per-scenario summaries and console logs are retained in the isolated run directory. These checks do not establish game or save compatibility.')
$lines.Add('Usage-limit tool unavailable; usage observations were not recorded.')
[IO.File]::WriteAllLines($report, $lines.ToArray(), $utf8)
Get-Content -LiteralPath $report
if ($checks.Count -ne 3 -or @($checks | Where-Object { -not $_.Ok }).Count -ne 0) { exit 1 }
exit 0
