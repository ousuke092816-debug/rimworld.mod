param([string]$WorkRoot = (Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) 'work\codex-sprint-20261216-wave5\selftest-222'))
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$audit = Join-Path $root 'Tools\Audit-Wave5ScribeKeyRegistry.ps1'
$run = Join-Path $WorkRoot ([guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run -Force | Out-Null
$utf8 = New-Object System.Text.UTF8Encoding($true)
$duplicate = 'P1 ' + ([string][char]0x91cd + [char]0x8907 + [char]0x5019 + [char]0x88dc)
$prefix = 'P2 ' + ([string][char]0x63a5 + [char]0x982d + [char]0x8f9e + [char]0x8981 + [char]0x78ba + [char]0x8a8d)
$dynamic = 'P2 ' + ([string][char]0x52d5 + [char]0x7684 + [char]0x30ad + [char]0x30fc)
$restore = 'P2 ' + ([string][char]0x5fa9 + [char]0x5143 + [char]0x8981 + [char]0x78ba + [char]0x8a8d)
$default = 'P2 ' + ([string][char]0x65e2 + [char]0x5b9a + [char]0x5024 + [char]0x8981 + [char]0x78ba + [char]0x8a8d)
$passed = 0; $failed = 0; $missing = 0; $extra = 0
function Test-Case([string]$name, [string]$source, [hashtable]$expected, [int]$calls, [bool]$reject = $false) {
    $case = Join-Path $run $name
    foreach ($dir in 'Tools','Source\Core','Source\World','Source\Colony') { New-Item -ItemType Directory -Path (Join-Path $case $dir) -Force | Out-Null }
    Copy-Item -LiteralPath $audit -Destination (Join-Path $case 'Tools\Audit-Wave5ScribeKeyRegistry.ps1')
    [IO.File]::WriteAllText((Join-Path $case 'Source\Core\RimWorld17Synthetic.cs'), $source, $utf8)
    $report = Join-Path $case 'report.md'
    $log = Join-Path $case 'audit.log'
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = 'powershell.exe'
    $psi.Arguments = '-NoProfile -ExecutionPolicy Bypass -File "' + (Join-Path $case 'Tools\Audit-Wave5ScribeKeyRegistry.ps1') + '" -ReportPath "' + $report + '"'
    $psi.UseShellExecute = $false
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $process = [Diagnostics.Process]::Start($psi)
    $stdout = $process.StandardOutput.ReadToEnd()
    $stderr = $process.StandardError.ReadToEnd()
    $process.WaitForExit()
    $code = $process.ExitCode
    [IO.File]::WriteAllText($log, $stdout + $stderr, $utf8)
    if ($reject) {
        if ($code -ne 0 -and -not (Test-Path -LiteralPath $report)) { $script:passed++; Write-Host "PASS $name rejected" }
        else { $script:failed++; Write-Host "FAIL $name expected rejection, exit=$code" }
        return
    }
    if ($code -ne 0 -or -not (Test-Path -LiteralPath $report)) { $script:failed++; Write-Host "FAIL $name audit exit=$code"; return }
    $lines = [IO.File]::ReadAllLines($report, [Text.Encoding]::UTF8)
    $actual = @{}
    foreach ($line in $lines) {
        if ($line -match '^\| (P[12] [^|]+) \| .*?:(\d+) \|') {
            $id = $matches[1] + ':' + $matches[2]
            if (-not $actual.ContainsKey($id)) { $actual[$id] = 0 }
            $actual[$id]++
        }
    }
    $registry = @($lines | Where-Object { $_ -match '^\| Source/Core/RimWorld17Synthetic\.cs:\d+ \|' }).Count
    $caseMissing = 0; $caseExtra = 0
    foreach ($id in $expected.Keys) { $n = if ($actual.ContainsKey($id)) { $actual[$id] } else { 0 }; if ($n -lt $expected[$id]) { $caseMissing += $expected[$id] - $n } }
    foreach ($id in $actual.Keys) { $n = if ($expected.ContainsKey($id)) { $expected[$id] } else { 0 }; if ($actual[$id] -gt $n) { $caseExtra += $actual[$id] - $n } }
    $script:missing += $caseMissing; $script:extra += $caseExtra
    if ($caseMissing -eq 0 -and $caseExtra -eq 0 -and $registry -eq $calls) { $script:passed++; Write-Host "PASS $name calls=$registry" }
    else { $script:failed++; Write-Host "FAIL $name calls=$registry expectedCalls=$calls missing=$caseMissing extra=$caseExtra"; Write-Host ('  expected: ' + (($expected.GetEnumerator() | ForEach-Object { $_.Key + '=' + $_.Value }) -join ', ')); Write-Host ('  actual: ' + (($actual.GetEnumerator() | ForEach-Object { $_.Key + '=' + $_.Value }) -join ', ')) }
}
Test-Case 'clean' @'
class A {
 void Expose() {
  // Scribe_Values.Look(ref x, "bad");
  string text = "Scribe_Values.Look(ref x, bad)";
  Scribe_Values.Look(ref value, "INH_value", 0);
  Scribe_Collections.Look(ref items, "INH_items", LookMode.Deep);
  if (items == null) { items = new List<int>(); }
  Scribe_Deep.Look(ref deep, "INH_deep");
 }
 void Other() { Scribe_Values.Look(ref value, "INH_value", 0); }
}
'@ @{} 4
$e = @{}; $e[($duplicate + ':3')] = 1; $e[($duplicate + ':4')] = 1; $e[($prefix + ':5')] = 1; $e[($dynamic + ':6')] = 1; $e[($default + ':7')] = 1; $e[($restore + ':8')] = 1
Test-Case 'violations' @'
class A {
 void Expose() {
  Scribe_Values.Look(ref a, "INH_duplicate", 0);
  Scribe_Values.Look(ref b, "INH_duplicate", 0);
  Scribe_Values.Look(ref c, "legacy", 0);
  Scribe_Values.Look(ref d, key, 0);
  Scribe_Values.Look(ref e, "INH_default");
  Scribe_Collections.Look(ref items, "INH_items", LookMode.Deep);
 }
}
'@ $e 6
$e = @{}; $e[($restore + ':3')] = 1
Test-Case 'comment-is-not-repair' @'
class A {
 void Expose() {
  Scribe_Collections.Look(ref items, "INH_items", LookMode.Deep);
  // if (items == null) items = new List<int>();
 }
}
'@ $e 1
Test-Case 'string-is-not-repair' @'
class A {
 void Expose() {
  Scribe_Collections.Look(ref items, "INH_items", LookMode.Deep);
  string text = "if (items == null) items = new List<int>();";
 }
}
'@ $e 1
$e = @{}; $e[($duplicate + ':3')] = 1; $e[($duplicate + ':4')] = 1
Test-Case 'escaped-identical-key' @'
class A {
 void Expose() {
  Scribe_Values.Look(ref a, "INH_foo", 0);
  Scribe_Values.Look(ref b, "INH_\u0066oo", 0);
 }
}
'@ $e 2
Test-Case 'unsupported-api' 'class A { void M() { Scribe_Values.Other(); } }' @{} 0 $true
Test-Case 'unbalanced-braces' 'class A { void M() { Scribe_Values.Look(ref x, "INH_x", 0); }' @{} 0 $true
Write-Host "RESULT passed=$passed failed=$failed missedCandidates=$missing extraCandidates=$extra work=$run"
if ($failed -ne 0) { exit 1 }
