$ErrorActionPreference = 'Stop'
$repo = 'C:\Inheritance'
$work = Join-Path $repo 'work\codex-sprint-20261218-wave8'
$run = Join-Path $work ('373b-fixtures-' + [guid]::NewGuid().ToString('N'))
$audit = Join-Path $repo 'Tools\Audit-DefCountAndCrossRef_Wave8.ps1'
$source = [IO.File]::ReadAllText($audit)
$results = New-Object System.Collections.Generic.List[string]
$failures = 0
function Test-Case($name, $xml, $expect) {
    $case = Join-Path $run $name
    $mods = Join-Path $case 'Mods'
    $stage = Join-Path $case 'work\staging-mods-175036'
    [IO.Directory]::CreateDirectory($mods) | Out-Null
    [IO.Directory]::CreateDirectory($stage) | Out-Null
    [IO.File]::WriteAllText((Join-Path $mods 'fixture.xml'), $xml, (New-Object System.Text.UTF8Encoding($false)))
    $copy = $source.Replace("`$root = 'C:\Inheritance'", ("`$root = '" + $case.Replace("'", "''") + "'"))
    if ($copy -ceq $source) { throw 'Audit root substitution failed' }
    $copyPath = Join-Path $case 'audit-copy.ps1'
    [IO.File]::WriteAllText($copyPath, $copy, (New-Object System.Text.UTF8Encoding($false)))
    $errorText = ''
    try { & $copyPath | Out-Null } catch { $errorText = $_.Exception.Message }
    $report = Join-Path $case 'work\codex-sprint-20261218-wave8\373a-DefCountAndCrossRefAudit.md'
    $body = if (Test-Path -LiteralPath $report) { [IO.File]::ReadAllText($report) } else { '' }
    $ok = switch ($expect) {
        'clean' { $errorText -eq '' -and $body -match 'Mods : 1 XML files, 2 Def elements, 2 named' -and $body -match 'Candidate unresolved INH_ leaf values: 0' }
        'missing' { $errorText -eq '' -and $body -match 'Candidate unresolved INH_ leaf values: 1' -and $body -match 'target = INH_Missing' }
        'duplicate' { $errorText -ne '' -or $body -match '(?i)duplicate.*INH_Duplicate' }
        'reject' { $errorText -ne '' }
    }
    $status = if ($ok) { 'PASS' } else { $script:failures++; 'FAIL' }
    $script:results.Add(('- {0}: {1}; error={2}; report={3}' -f $name, $status, $errorText, $report))
}
Test-Case 'valid' '<Defs><ThingDef><defName>INH_A</defName><target>INH_B</target></ThingDef><ThingDef><defName>INH_B</defName></ThingDef></Defs>' 'clean'
Test-Case 'missing' '<Defs><ThingDef><defName>INH_A</defName><target>INH_Missing</target></ThingDef></Defs>' 'missing'
Test-Case 'duplicate' '<Defs><ThingDef><defName>INH_Duplicate</defName></ThingDef><ThingDef><defName>INH_Duplicate</defName></ThingDef></Defs>' 'duplicate'
Test-Case 'dtd' '<!DOCTYPE Defs [<!ENTITY x "bad">]><Defs><ThingDef><defName>&x;</defName></ThingDef></Defs>' 'reject'
Test-Case 'anomaly' '<Defs><ThingDef MayRequire="Ludeon.RimWorld.Anomaly"><defName>INH_A</defName></ThingDef></Defs>' 'reject'
$output = Join-Path $work '373b-selftest-results.txt'
[IO.File]::WriteAllLines($output, $results, (New-Object System.Text.UTF8Encoding($false)))
$results | ForEach-Object { Write-Output $_ }
Write-Output ("Failures: {0}; fixtures: {1}" -f $failures, $run)
if ($failures -ne 0) { exit 1 }
