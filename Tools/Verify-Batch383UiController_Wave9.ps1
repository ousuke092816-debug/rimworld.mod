$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'Source\World\RimWorld17FestivalCalendarAndPlannerController.cs'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\383b-Verification.md'
$results = New-Object System.Collections.Generic.List[string]
$script:failures = 0
function Check([string]$name, [bool]$pass, [string]$detail) {
    if ($pass) { $status = 'PASS' } else { $status = 'FAIL'; $script:failures++ }
    $script:results.Add("- **$status** ${name}: $detail")
}
$s = [IO.File]::ReadAllText($source)
$patterns = @('\$"','\?\.','\?\?','\bnameof\s*\(','=>','\bout\s+var\b','\([^()]*\b(?:int|string|bool|float|double|long)\s+\w+\s*,\s*(?:int|string|bool|float|double|long)\s+\w+\s*\)')
$n = 0
foreach ($p in $patterns) { $n += [regex]::Matches($s,$p).Count }
Check 'C# 5 forbidden syntax scan' ($n -eq 0) "$n matches; build also uses /langversion:5"
foreach ($p in @('System\.Xml\.Linq','(?i)\bAnomaly\b')) { $n = [regex]::Matches($s,$p).Count; Check "Forbidden $p" ($n -eq 0) "$n matches" }
$n = [regex]::Matches($s,'[国庆节举办简体后台历计画与为这们]').Count
Check 'Simplified Chinese indicator scan' ($n -eq 0) "$n selected character matches; limited heuristic"
foreach ($dir in @('Core','World','Colony')) {
    $pattern = if ($dir -eq 'Core') { 'Inheritance\.(World|Colony)\b' } elseif ($dir -eq 'World') { 'Inheritance\.Colony\b' } else { 'Inheritance\.World\b' }
    $m = @(Get-ChildItem (Join-Path $root "Source\$dir") -Filter '*.cs' -Recurse | Select-String -Pattern $pattern)
    Check "$dir dependency source scan" ($m.Count -eq 0) "$($m.Count) matching lines, including comments"
}
$keys = @([regex]::Matches($s,'Scribe_\w+\.Look\s*\(\s*ref\s+\w+\s*,\s*"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
$calls = [regex]::Matches($s,'Scribe_\w+\.Look\s*\(').Count
$bad = @($keys | Where-Object { -not $_.StartsWith('INH_FestivalPlan_') })
Check 'Scribe prefix' ($calls -gt 0 -and $keys.Count -eq $calls -and $bad.Count -eq 0) "$calls calls, $($keys.Count) extracted keys, $($bad.Count) invalid"
$collisions = @()
Get-ChildItem (Join-Path $root 'Source') -Recurse -Filter 'RimWorld17*.cs' | Where-Object { $_.FullName -ne $source } | ForEach-Object {
    $other = [IO.File]::ReadAllText($_.FullName)
    foreach ($key in $keys) { if ($other.Contains('"' + $key + '"')) { $collisions += "$($_.FullName):$key" } }
}
Check 'Scribe collisions' ($collisions.Count -eq 0) "$($collisions.Count) matching literals in other RimWorld17 files"
Check 'Window size' ($s -match 'new\s+Vector2\s*\(\s*1060f\s*,\s*680f\s*\)') '1060 x 680 source check'
$b = [regex]::Matches($s,'Widgets\.BeginScrollView\s*\(').Count; $e = [regex]::Matches($s,'Widgets\.EndScrollView\s*\(').Count
Check 'Scroll cleanup' ($b -eq 1 -and $e -eq 1 -and $s -match '(?s)finally\s*\{\s*Widgets\.EndScrollView\s*\(') "begin=$b end=$e; End in finally"
Check 'GUI cleanup' ($s -match '(?s)finally\s*\{[^}]*GUI\.color\s*=\s*Color\.white\s*;[^}]*Text\.Font\s*=\s*GameFont\.Small\s*;') 'white and Small in finally'
Check 'AllPawnsDead misuse' ($s -notmatch 'AllPawnsDead') 'target does not use AllPawnsDead'
$results.Add('- **NOT VERIFIED** DLL metadata: independent public type and method symbol inspection not implemented.')
$results.Add('- **NOT VERIFIED** Pure helper behavior and runtime UI, save/load, DLC coverage were not executed.')
$results.Add('- Build: dedicated 1.7.5041 rev1065 build completed with no warnings or errors reported. Build script does not pass /warnaserror+.')
$text = @('# Batch 383b verification', '', 'Scope: target source unless otherwise stated.', '') + $results + @('', "Static checks failed: $script:failures. NOT VERIFIED items prevent an overall PASS.", 'Usage limits tool was unavailable.')
[IO.File]::WriteAllLines($report, $text, (New-Object System.Text.UTF8Encoding($false)))
$text | Write-Output
if ($script:failures -gt 0) { exit 1 }
