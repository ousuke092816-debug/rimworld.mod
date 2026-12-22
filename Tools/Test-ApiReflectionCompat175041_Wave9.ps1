param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$audit = Join-Path $PSScriptRoot 'Audit-ApiReflectionCompat175041_Wave9.ps1'
$run = Join-Path $root ('work\codex-sprint-20261218-wave9\431b-test-' + [guid]::NewGuid().ToString('N'))
$toolDir = Join-Path $run 'Tools'
$sourceDir = Join-Path $run 'Source'
$badDir = Join-Path $run 'invalid-dlls'
New-Item -ItemType Directory -Path $toolDir, $sourceDir, $badDir -Force | Out-Null
Copy-Item -LiteralPath $audit -Destination $toolDir
$copy = Join-Path $toolDir (Split-Path $audit -Leaf)
$baseline = Join-Path $root 'work\native-smoke-175036\runtime'
$current = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$fixture = Join-Path $sourceDir 'RimWorld17Fixture.cs'
@'
class Fixture {
  void Check(System.Type t) {
    t.GetMethod("DefinitelyMissing_431b");
    t.GetMethod("ToString", new System.Type[] { typeof(int) });
    t.GetMethod("ToString", System.Type.EmptyTypes);
  }
}
'@ | Set-Content -LiteralPath $fixture -Encoding ASCII
foreach ($name in @('Assembly-CSharp.dll', 'UnityStubs.dll')) {
    [IO.File]::WriteAllText((Join-Path $badDir $name), 'not a DLL')
}
$report = Join-Path $run 'work\codex-sprint-20261218-wave9\431a-ApiCompat175041Proof.md'
$results = New-Object 'System.Collections.Generic.List[string]'
function Check([bool]$ok, [string]$description) {
    $script:results.Add(('{0}: {1}' -f $(if ($ok) { 'PASS' } else { 'FAIL' }), $description))
}
& $copy -BaselinePath $baseline -CurrentPath $current -Dlc @() | Out-Null
$body = Get-Content -LiteralPath $report -Raw
Check ($body -match 'INCOMPLETE' -and $body -match 'DefinitelyMissing_431b') 'Real input: incomplete report contains unclassified reflection candidates'
$rejected = $false
try { & $copy -BaselinePath $baseline -CurrentPath $current -Dlc @('Anomaly') | Out-Null } catch { $rejected = $_.Exception.Message -match 'Unsupported DLC' }
Check $rejected 'Anomaly rejected'
$missingRejected = $false
try { & $copy -BaselinePath (Join-Path $run 'absent') -CurrentPath $current | Out-Null } catch { $missingRejected = $_.Exception.Message -match 'Missing input' }
Check $missingRejected 'Missing DLL path rejected'
$invalidRejected = $false
try { & $copy -BaselinePath $badDir -CurrentPath $badDir | Out-Null } catch { $invalidRejected = $true }
Check $invalidRejected 'Invalid DLL contents rejected'
Check ($body -match '(?i)(DefinitelyMissing_431b).*(missing|mismatch)' -and $body -notmatch 'no signatures or runtime targets are resolved') 'Missing and mismatched APIs classified'
$results | ForEach-Object { Write-Output $_ }
Write-Output ('Evidence directory: ' + $run)
if (@($results | Where-Object { $_ -like 'FAIL:*' }).Count -gt 0) { exit 1 }
