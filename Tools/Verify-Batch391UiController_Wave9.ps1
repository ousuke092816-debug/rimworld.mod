param([string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-391b')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$target = Join-Path $root 'Source\Core\RimWorld17SphereAchievementsController.cs'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\391b-Verification.md'
$source = [IO.File]::ReadAllText($target, [Text.Encoding]::UTF8)
$results = New-Object 'System.Collections.Generic.List[string]'
$failed = $false
function Check([string]$Name, [bool]$Ok, [string]$Detail) {
    if ($Ok) { $state = 'PASS' } else { $state = 'FAIL'; $script:failed = $true }
    $script:results.Add("- **$state** $Name`: $Detail")
}
$patterns = @('\$"','\?\.', '\?\?', '\bnameof\s*\(', '=>', '\bout\s+var\b')
$hits = @($patterns | ForEach-Object { [regex]::Matches($source, $_).Count } | Measure-Object -Sum).Sum
Check 'C# 5 banned syntax scan' ($hits -eq 0) "regex matches=$hits; compiler provides additional language validation"
foreach ($pattern in @('System\.Xml\.Linq','\bAnomaly\b')) {
    $n = [regex]::Matches($source,$pattern,'IgnoreCase').Count
    Check $pattern ($n -eq 0) "matches=$n"
}
$keys = @([regex]::Matches($source, 'Scribe_\w+\.Look\s*\(\s*ref\s+\w+\s*,\s*"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
$calls = [regex]::Matches($source, 'Scribe_\w+\.Look\s*\(').Count
Check 'Scribe prefix' ($keys.Count -eq $calls -and $calls -gt 0 -and @($keys | Where-Object { -not $_.StartsWith('INH_Achieve_') }).Count -eq 0) "literal keys=$($keys.Count); calls=$calls"
$collisions = @()
Get-ChildItem (Join-Path $root 'Source') -Filter 'RimWorld17*.cs' -Recurse -File | Where-Object FullName -ne $target | ForEach-Object {
    $other = [IO.File]::ReadAllText($_.FullName, [Text.Encoding]::UTF8)
    foreach ($key in $keys) { if ($other.Contains('"' + $key + '"')) { $collisions += "$($_.FullName): $key" } }
}
Check 'Scribe literal collisions' ($collisions.Count -eq 0) "count=$($collisions.Count) $($collisions -join '; ')"
$deps = @(@('Core','Inheritance\.(World|Colony)\b'),@('World','Inheritance\.Colony\b'),@('Colony','Inheritance\.World\b'))
$violations = @()
foreach ($d in $deps) { Get-ChildItem (Join-Path $root ('Source\' + $d[0])) -Filter '*.cs' -Recurse -File | ForEach-Object { $code = [IO.File]::ReadAllText($_.FullName); $code = [regex]::Replace($code, '(?s)/\*.*?\*/|//[^\r\n]*|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"', ' '); if ($code -match $d[1]) { $violations += $_.FullName } } }
Check 'source dependency scan' ($violations.Count -eq 0) "files=$($violations.Count) $($violations -join '; ')"
Check 'window size' ($source -match 'new\s+Vector2\s*\(\s*1060f\s*,\s*680f\s*\)') '1060 x 680 literal'
$begin = [regex]::Matches($source,'Widgets\.BeginScrollView\s*\(').Count
$end = [regex]::Matches($source,'Widgets\.EndScrollView\s*\(').Count
Check 'scroll and cleanup structure' ($begin -eq 1 -and $end -eq 1 -and $source -match 'finally\s*\{\s*Widgets\.EndScrollView\s*\(' -and $source -match 'finally\s*\{\s*GUI\.color\s*=\s*Color\.white\s*;\s*Text\.Font\s*=\s*GameFont\.Small') "begin=$begin end=$end; finally patterns"
Check 'AllPawnsDead usage' ($source -notmatch '\bAllPawnsDead\b') 'no use in target'
$dll = Join-Path $OutputDir 'Inheritance.Core.dll'
Check 'built Core DLL' (Test-Path -LiteralPath $dll -PathType Leaf) $dll
$results.Add('- **UNVERIFIED** DLL public type and method metadata: .NET 10 assembly cannot be reflected by Windows PowerShell .NET Framework without a compatible metadata reader.')
$results.Add('- **UNVERIFIED** simplified Chinese: no reliable language-aware classifier available; Japanese and Chinese share Han characters.')
$results.Add('- **UNVERIFIED** pure helper execution, DLC rejection, save/load, exception paths, actual game UI and DLC runtime. Regex scans do not prove semantic correctness.')
$script:failed = $true
$body = @('# Batch 391b verification', '', ('Generated UTC: ' + [DateTime]::UtcNow.ToString('u')), '', 'Scope: target source and source-tree dependency scan. Results are not a formal game or Tier 1 acceptance.', '') + $results
[IO.File]::WriteAllLines($report, [string[]]$body, (New-Object Text.UTF8Encoding($false)))
$results | ForEach-Object { Write-Output $_ }
if ($failed) { exit 1 }
