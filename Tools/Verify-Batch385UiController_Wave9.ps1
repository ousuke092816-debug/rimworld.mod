param([string]$Root = 'C:\Inheritance')
$ErrorActionPreference = 'Stop'
$src = Join-Path $Root 'Source\World\RimWorld17ApprenticeshipAndBondsController.cs'
$out = Join-Path $Root 'work\codex-sprint-20261218-wave9\385b-Verification.md'
$dll = Join-Path $Root 'work\build-codex-w9\b-385b\Inheritance.World.dll'
$s = [IO.File]::ReadAllText($src)
$results = New-Object System.Collections.Generic.List[string]
$failed = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:failed++ }
    $script:results.Add(('- **{0}** {1}: {2}' -f $status, $name, $detail))
}
$patterns = @('\$"', '\?\.', '\?\?', '\bnameof\s*\(', '=>', '\bout\s+var\b', '\([^()\r\n]+\s+[A-Za-z_]\w*\s*,\s*[^()\r\n]+\s+[A-Za-z_]\w*\s*\)\s*\w+\s*[;=]')
$hits = @($patterns | ForEach-Object { [regex]::Matches($s, $_) } | Where-Object { $_ })
Check 'C# 5 forbidden syntax (pattern scan)' ($hits.Count -eq 0) ("matches=$($hits.Count); compilation uses /langversion:5")
foreach ($term in @('System.Xml.Linq', 'Anomaly')) { $n = [regex]::Matches($s, [regex]::Escape($term), 'IgnoreCase').Count; Check $term ($n -eq 0) "matches=$n" }
# Only characters exclusive to the selected simplified-character sample are checked.
$simplified = '[\u4e07\u4e0e\u4e13\u4e1a\u4e1c\u4e24\u4e3a\u4e49\u4e60\u4e66\u4e70\u4e91\u4ea7\u4eb2\u4ece\u4ed3\u4eea\u4efb\u4f18\u4f1a\u4f20\u4f53\u4fa6]'
$n = [regex]::Matches($s, $simplified).Count
Check 'Simplified Chinese sample' ($n -eq 0) "matches=$n; sample only, not a complete linguistic analysis"
$violations = @()
foreach ($entry in @(@('Core','Inheritance\.(World|Colony)'), @('Colony','Inheritance\.World'), @('World','Inheritance\.Colony'))) {
    foreach ($f in Get-ChildItem (Join-Path $Root ('Source\' + $entry[0])) -Filter '*.cs' -Recurse) {
        $m = [regex]::Matches([IO.File]::ReadAllText($f.FullName), $entry[1]); if ($m.Count) { $violations += "$($f.FullName): $($m.Count)" }
    }
}
Check 'Source dependency direction (conservative text scan)' ($violations.Count -eq 0) ("files=$($violations.Count); includes comments and string literals, so requires DLL metadata review: " + ($violations -join '; '))
$calls = [regex]::Matches($s, 'Scribe_\w+\.Look\s*\([^;]+;', 'Singleline')
$keys = @($calls | ForEach-Object { $m = [regex]::Match($_.Value, '"(INH_Apprentice_[^"]+)"'); if ($m.Success) { $m.Groups[1].Value } })
Check 'Scribe prefix' ($calls.Count -gt 0 -and $keys.Count -eq $calls.Count -and @($keys | Select-Object -Unique).Count -eq $keys.Count) "calls=$($calls.Count), unique prefixed keys=$(@($keys | Select-Object -Unique).Count)"
$collisions = @()
foreach ($f in Get-ChildItem (Join-Path $Root 'Source') -Filter 'RimWorld17*.cs' -Recurse | Where-Object { $_.FullName -ne $src }) {
    $other = [IO.File]::ReadAllText($f.FullName)
    foreach ($key in $keys) { if ($other.Contains('"' + $key + '"')) { $collisions += "$($f.FullName): $key" } }
}
Check 'Scribe collisions' ($collisions.Count -eq 0) ("matches=$($collisions.Count) " + ($collisions -join '; '))
Check 'Window size' ($s -match 'new\s+Vector2\s*\(\s*1040f?\s*,\s*680f?\s*\)') '1040 x 680 source check'
$begin = [regex]::Matches($s, 'Widgets\.BeginScrollView\s*\(').Count; $end = [regex]::Matches($s, 'Widgets\.EndScrollView\s*\(').Count
Check 'Scroll and cleanup' ($begin -eq 1 -and $end -eq 1 -and $s -match 'finally\s*\{\s*Widgets\.EndScrollView\(\)' -and $s -match 'finally\s*\{\s*GUI\.color\s*=\s*Color\.white;\s*Text\.Font\s*=\s*GameFont\.Small;') "begin=$begin end=$end; finally cleanup checked"
Check 'AllPawnsDead List misuse' ($s -notmatch 'AllPawnsDead') 'No AllPawnsDead usage in target'
Check 'DLL exists' (Test-Path -LiteralPath $dll -PathType Leaf) $dll
$results.Add('- **UNVERIFIED** DLL public type/method metadata and execution of pure helper boundary cases: no compatible reflection host was available to this script.')
$results.Add('- **UNVERIFIED** Complete simplified-Chinese exclusion, runtime UI, save/load, 0-DLC and 1.7.5037 compatibility require additional verification.')
$results.Add('- Build: see separately recorded dedicated build output; this script does not build or prove warning-free compilation.')
$results.Add('- Usage limits: get_usage_limits tool unavailable.')
$header = @('# Batch 385b verification', '', ('Target SHA256: ' + (Get-FileHash $src -Algorithm SHA256).Hash), ('World DLL SHA256: ' + $(if (Test-Path $dll) { (Get-FileHash $dll -Algorithm SHA256).Hash } else { 'missing' })), '')
[IO.File]::WriteAllLines($out, [string[]]($header + $results), (New-Object Text.UTF8Encoding($false)))
Write-Output ($results -join "`n")
if ($failed -gt 0) { exit 1 }
exit 2
