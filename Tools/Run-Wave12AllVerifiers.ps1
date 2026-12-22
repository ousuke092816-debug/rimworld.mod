[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root 'work/codex-terra-wave12'
$run = Join-Path $work ('538a-run-' + [guid]::NewGuid().ToString('N'))
$isolatedWork = Join-Path $run 'work/codex-terra-wave12'
New-Item -ItemType Directory -Force -Path $isolatedWork, (Join-Path $run 'Tools') | Out-Null
Copy-Item -Recurse -LiteralPath (Join-Path $root 'Tools/WikiSite') -Destination (Join-Path $run 'Tools/WikiSite')
Copy-Item -Recurse -LiteralPath (Join-Path $root 'Tools/ArtPipeline') -Destination (Join-Path $run 'Tools/ArtPipeline')
Copy-Item -LiteralPath (Join-Path $root 'Tools/Audit-GlobalCodebaseInventory_Wave12.ps1') -Destination (Join-Path $run 'Tools')
Copy-Item -LiteralPath (Join-Path $root 'Tools/Audit-CompleteScribeRegistry_Wave12.ps1') -Destination (Join-Path $run 'Tools')
Copy-Item -LiteralPath (Join-Path $root 'Tools/Audit-XmlSecurityHardening_Wave12.ps1') -Destination (Join-Path $run 'Tools')
foreach ($name in @('528b-run.ps1','532b-verify.ps1','535b-selftest.js','536b-run.ps1','537b-selftest.ps1','532a-CompatPatchTemplates.xml')) { Copy-Item -LiteralPath (Join-Path $work $name) -Destination $isolatedWork }
$rows = New-Object System.Collections.ArrayList
function Invoke-Check($id, $exe, [string[]]$arguments, $caveat) {
    $log = Join-Path $run ($id + '.log')
    $old = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { & $exe @arguments *> $log; $code = $LASTEXITCODE } catch { $_ | Out-File -LiteralPath $log -Append; $code = -1 } finally { $ErrorActionPreference = $old }
    $status = if ($code -eq 0) { 'PASS' } else { 'FAIL' }
    if ($id -eq '528b' -and (Select-String -LiteralPath $log -Pattern 'match=False' -Quiet)) { $status = 'FAIL' }
    if ($id -eq '535b') { $status = 'FAIL'; $caveat = 'Fixture expectations accept known missed collisions; coverage requirement unmet.' }
    if ($id -eq '536b') { $status = 'FAIL'; $caveat = 'Fixture does not establish full detection; inspect generated reports.' }
    [void]$rows.Add([pscustomobject]@{ Id=$id; Status=$status; Exit=$code; Detail=$caveat; Log=(Split-Path $run -Leaf) + '/' + $id + '.log' })
}
function Missing($id, $reason) { [void]$rows.Add([pscustomobject]@{ Id=$id; Status='NOT RUN'; Exit='-'; Detail=$reason; Log='-' }) }
$ps = (Get-Process -Id $PID).Path
Push-Location $run
try {
    Invoke-Check '519b' 'node' @('Tools/WikiSite/test-519.js') 'Static data only.'
    Missing '520b' 'Verifier missing.'
    Invoke-Check '521b' 'node' @('Tools/WikiSite/test-521.js') 'Character filter has known false positives; inspect log.'
    Missing '522b' 'Verifier missing.'
    Missing '523b' 'Verifier missing.'
    Invoke-Check '524b' 'node' @('Tools/WikiSite/test-wiki-portal.js') 'Portal interaction test incomplete.'
    foreach ($entry in @(@('525b','Test-SixSpeciesHairPack.ps1'),@('526b','Test-ReductionSwarmArtPack.ps1'),@('527b','Test-BodyApparelFitAndScale.ps1'))) {
        Invoke-Check $entry[0] $ps @('-NoProfile','-ExecutionPolicy','Bypass','-File',('Tools/ArtPipeline/' + $entry[1])) 'Synthetic fixtures only.'
    }
    Invoke-Check '528b' $ps @('-NoProfile','-ExecutionPolicy','Bypass','-File','work/codex-terra-wave12/528b-run.ps1') 'Mismatch in any case is a failure.'
    Missing '529b' 'Verifier missing.'
    Missing '530b' 'Verifier missing.'
    Missing '531b' 'No reproducible verifier; prior fixture reported missed bounds.'
    Invoke-Check '532b' $ps @('-NoProfile','-ExecutionPolicy','Bypass','-File','work/codex-terra-wave12/532b-verify.ps1') 'Template validation only.'
    Missing '533b' 'Verifier missing; prior analysis found coverage gaps.'
    Missing '534b' 'Verifier missing.'
    Invoke-Check '535b' 'node' @('work/codex-terra-wave12/535b-selftest.js') 'Collision fixture.'
    Invoke-Check '536b' $ps @('-NoProfile','-ExecutionPolicy','Bypass','-File','work/codex-terra-wave12/536b-run.ps1') 'Synthetic fixtures.'
    Invoke-Check '537b' $ps @('-NoProfile','-ExecutionPolicy','Bypass','-File','work/codex-terra-wave12/537b-selftest.ps1') 'Lexical fixture only.'
} finally { Pop-Location }
$lines = @('# Wave 12 verifier summary', '', ('Run: ' + (Split-Path $run -Leaf)), '', '| Batch | Result | Exit | Evidence | Scope |', '| --- | --- | --- | --- | --- |')
foreach ($row in $rows) { $lines += ('| {0} | {1} | {2} | {3} | {4} |' -f $row.Id,$row.Status,$row.Exit,$row.Log,$row.Detail) }
$lines += @('', ('PASS: {0}; FAIL: {1}; NOT RUN: {2}.' -f @($rows | Where-Object Status -eq 'PASS').Count,@($rows | Where-Object Status -eq 'FAIL').Count,@($rows | Where-Object Status -eq 'NOT RUN').Count), '', 'Exit codes and fixture checks cover only the stated scopes. No game execution or save compatibility assessment. Existing scripts and prior evidence are preserved. Usage API unavailable.', '')
[IO.File]::WriteAllLines((Join-Path $work '538a-Wave12MasterSummary.md'), $lines, (New-Object Text.UTF8Encoding($false)))
$lines | Write-Output
if (@($rows | Where-Object Status -ne 'PASS').Count -gt 0) { exit 1 }
