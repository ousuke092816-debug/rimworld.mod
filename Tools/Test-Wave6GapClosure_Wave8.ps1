$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$root = Split-Path $PSScriptRoot -Parent
$base = Join-Path $root ('work\codex-sprint-20261218-wave8\367b-fixture-' + [guid]::NewGuid().ToString('N'))
$toolDir = Join-Path $base 'Tools'
$wave = Join-Path $base 'work\codex-sprint-20261216-wave6'
$out = Join-Path $base 'work\codex-sprint-20261218-wave8\367a-Wave6GapClosureAudit.md'
New-Item -ItemType Directory -Force -Path $toolDir, $wave | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Audit-Wave6GapClosure_Wave8.ps1') -Destination $toolDir
$enc = New-Object Text.UTF8Encoding($true)
foreach ($name in @('279a-Wave6TestSummary.md','276b-Verification.md')) {
    [IO.File]::WriteAllText((Join-Path $wave $name), 'synthetic: no failures', $enc)
}
foreach ($i in 250..257) {
    [IO.File]::WriteAllText((Join-Path $wave ("prompt-${i}b.txt")), "Tests\Batch$i\ExampleTests.cs Source\Core\Example$i.cs", $enc)
    [IO.File]::WriteAllText((Join-Path $wave ("${i}b-report.md")), 'synthetic report without historical claim', $enc)
}
function Run-Audit {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $toolDir 'Audit-Wave6GapClosure_Wave8.ps1') | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Audit failed: $LASTEXITCODE" }
    return [IO.File]::ReadAllText($out)
}
$passed = 0; $failed = 0
function Check([bool]$condition, [string]$name) {
    if ($condition) { $script:passed++; Write-Output "PASS $name" }
    else { $script:failed++; Write-Output "FAIL $name" }
}
$missing = Run-Audit
foreach ($i in 250..257) {
    Check ($missing -match ("(?m)^\| $i \| .*ExampleTests\.cs.*不存在.*Example$i\.cs.*不存在")) "batch $i both missing"
    $testDir = Join-Path $base "Tests\Batch$i"
    New-Item -ItemType Directory -Force -Path $testDir | Out-Null
    [IO.File]::WriteAllText((Join-Path $testDir 'ExampleTests.cs'), '', $enc)
}
$testsPresent = Run-Audit
foreach ($i in 250..257) {
    Check ($testsPresent -match ("(?m)^\| $i \| .*ExampleTests\.cs.*：存在.*Example$i\.cs.*不存在")) "batch $i test present model missing"
}
$modelDir = Join-Path $base 'Source\Core'
New-Item -ItemType Directory -Force -Path $modelDir | Out-Null
foreach ($i in 250..257) { [IO.File]::WriteAllText((Join-Path $modelDir "Example$i.cs"), '', $enc) }
$present = Run-Audit
foreach ($i in 250..257) {
    Check ($present -match ("(?m)^\| $i \| .*ExampleTests\.cs.*：存在.*Example$i\.cs.*：存在")) "batch $i both present"
}
# A synthetic input explicitly stating no failures must not be treated as evidence of three failures.
Check (-not $missing.Contains('記録済み 4 PASS / 3 FAIL')) 'no fabricated self-test failure result'
Check (-not $missing.Contains('各 b 報告はモデル未作成')) 'no unsupported historical claim'
foreach ($case in @('FAQ version failure', 'relative link failure', 'language failure')) {
    [IO.File]::WriteAllText((Join-Path $wave '276b-Verification.md'), ("synthetic failure: " + $case), $enc)
    $result = Run-Audit
    Check ($result.Contains($case)) "self-test input classified: $case"
}
Write-Output ("Result: $passed passed; $failed failed. Fixture: $base")
if ($failed -gt 0) { exit 1 }
