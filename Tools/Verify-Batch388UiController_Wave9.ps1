$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$src = Join-Path $root 'Source\Colony\RimWorld17DelegatedFacilityUpgradeController.cs'
$out = Join-Path $root 'work\codex-sprint-20261218-wave9\388b-Verification.md'
$s = [IO.File]::ReadAllText($src)
$rows = New-Object 'System.Collections.Generic.List[string]'
function Check([string]$name, [bool]$ok, [string]$detail) {
    $status = if ($ok) {'PASS'} else {'FAIL'}
    $rows.Add("- **${status}** ${name}: $detail")
}
$patterns = '\$"','\?\.','\?\?','\bnameof\s*\(','=>','\bout\s+var\b','\b(?:ValueTuple|Tuple)\s*[<(]'
$hits = @($patterns | Where-Object { $s -match $_ })
Check 'C# 5 prohibited patterns' ($hits.Count -eq 0) ("matches: $($hits.Count); compiler build is separately recorded")
Check 'System.Xml.Linq' ($s -notmatch 'System\s*\.\s*Xml\s*\.\s*Linq') 'target source text scan'
Check 'Anomaly' ($s -notmatch '(?i)anomaly') 'target source text scan'
# Han characters shared with Japanese make a character blacklist unreliable; report for manual language review.
$han = @([regex]::Matches($s, '[\u4e00-\u9fff]') | ForEach-Object Value | Sort-Object -Unique)
$rows.Add(('- **INCOMPLETE** Japanese text classification requires manual review; unique Han: ' + ($han -join '')))
$violations = @()
foreach ($pair in @(@('Core',@('Inheritance.World','Inheritance.Colony')),@('Colony',@('Inheritance.World')),@('World',@('Inheritance.Colony')))) {
    $dll = Join-Path $root ('work\build-codex-w9\b-388b\Inheritance.' + $pair[0] + '.dll')
    $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($dll)
    foreach ($reference in $assembly.GetReferencedAssemblies()) {
        if ($reference.Name -in $pair[1]) { $violations += ($pair[0] + ' -> ' + $reference.Name) }
    }
}
Check 'DLL direction assembly references' ($violations.Count -eq 0) ("violations: $($violations.Count)")
$look = @([regex]::Matches($s,'Scribe_\w+\.Look(?:<[^>]+>)?\s*\([^;]+?;','Singleline'))
$keys = @($look | ForEach-Object { $m=[regex]::Match($_.Value,'"([^"]+)"'); if ($m.Success) {$m.Groups[1].Value} })
Check 'Scribe prefix' ($look.Count -gt 0 -and $look.Count -eq $keys.Count -and @($keys | Where-Object { -not $_.StartsWith('INH_DelUpgr_') }).Count -eq 0) ("calls: $($look.Count), keys: $($keys -join ', ')")
$collisions = @()
foreach ($f in Get-ChildItem (Join-Path $root 'Source') -Recurse -Filter 'RimWorld17*.cs' | Where-Object FullName -ne $src) {
    $other = [IO.File]::ReadAllText($f.FullName)
    foreach ($k in $keys) { if ($other.Contains('"' + $k + '"')) { $collisions += "$($f.FullName):$k" } }
}
Check 'Scribe key collisions' ($collisions.Count -eq 0) ("matches: $($collisions.Count)")
Check 'Window size' ($s -match 'new\s+Vector2\s*\(\s*1040f\s*,\s*680f\s*\)') '1040 x 680'
$b = ([regex]::Matches($s,'Widgets\.BeginScrollView\s*\(')).Count
$e = ([regex]::Matches($s,'Widgets\.EndScrollView\s*\(')).Count
Check 'Scroll view' ($b -eq 1 -and $e -eq 1 -and $s -match 'finally\s*\{\s*Widgets\.EndScrollView') "begin=$b end=$e; finally"
Check 'GUI cleanup' ($s -match 'finally\s*\{\s*GUI\.color\s*=\s*Color\.white;\s*Text\.Font\s*=\s*GameFont\.Small;') 'finally restores white and Small'
Check 'AllPawnsDead' ($s -notmatch 'AllPawnsDead') 'no use in target'
$rows.Add('- **INCOMPLETE**: compiled DLL public type and method metadata, pure logic execution and exhaustive simplified Chinese classification have not been verified by this script.')
$rows.Add('- Text scans can miss aliases and dynamically constructed Scribe keys. DLL reference inspection does not rule out reflection-based dependencies. Runtime UI, save/load and DLC behavior are outside this static check.')
$rows.Add('- Dedicated build was run separately against RimWorld 1.7.5041 rev1065: exit 0, compiler diagnostic lines 0; Build-1.7.ps1 does not set /warnaserror+.')
$rows.Add('- Usage-limit tool unavailable; no raw usage record was obtainable.')
$header = @('# Batch 388b verification — INCOMPLETE','',('Source SHA256: ' + (Get-FileHash $src -Algorithm SHA256).Hash), '')
[IO.File]::WriteAllLines($out, [string[]]($header + $rows), (New-Object Text.UTF8Encoding($false)))
$rows | ForEach-Object { Write-Output $_ }
if (@($rows | Where-Object { $_ -match '\*\*FAIL\*\*|\*\*INCOMPLETE\*\*' }).Count -gt 0) { exit 1 }
