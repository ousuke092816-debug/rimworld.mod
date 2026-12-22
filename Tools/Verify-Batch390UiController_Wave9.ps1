param([string]$Root = 'C:\Inheritance')
$ErrorActionPreference = 'Stop'
$source = Join-Path $Root 'Source\World\RimWorld17OrbitalRelayAndRuinsController.cs'
$report = Join-Path $Root 'work\codex-sprint-20261218-wave9\390b-Verification.md'
$dll = Join-Path $Root 'work\build-codex-w9\b-390b\Inheritance.World.dll'
$s = [IO.File]::ReadAllText($source)
$results = New-Object 'System.Collections.Generic.List[string]'
$failed = 0
function Check($name, $ok, $detail) {
    if ($ok) { $state = 'PASS' } else { $state = 'FAIL'; $script:failed++ }
    $script:results.Add("- ${state}: ${name} — ${detail}")
}
$patterns = '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\bValueTuple\b'
Check 'Forbidden syntax patterns' (-not [regex]::IsMatch($s, $patterns)) 'Lexical check; C# 5 build is also required.'
Check 'System.Xml.Linq' (-not $s.Contains('System.Xml.Linq')) 'Target source.'
$scrub = [regex]::Replace($s, '"(?:\\.|[^"\\])*"', '""')
Check 'Anomaly API references' (-not [regex]::IsMatch($scrub, '(?i)anomaly')) 'String literals excluded: ValidateDlc explicitly rejects Anomaly.'
$simple = '汉语国们发这为与进遗产录术历体现调查资档'; $hits = @($simple.ToCharArray() | Where-Object { $s.Contains([string]$_) })
Check 'Simplified Chinese sentinel characters' ($hits.Count -eq 0) ('Hits: ' + ($hits -join ''))
$violations = @()
foreach ($rule in @(@('Core','Inheritance\.(World|Colony)\b'),@('Colony','Inheritance\.World\b'),@('World','Inheritance\.Colony\b'))) {
  Get-ChildItem (Join-Path $Root ('Source\' + $rule[0])) -Filter '*.cs' -Recurse | ForEach-Object {
    $code = [IO.File]::ReadAllText($_.FullName)
    $code = [regex]::Replace($code, '(?s)/\*.*?\*/|//[^\r\n]*|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"', '')
    if ([regex]::IsMatch($code, $rule[1])) { $violations += $_.FullName }
  }
}
Check 'Source dependency direction' ($violations.Count -eq 0) ("Matches: $($violations.Count) " + ($violations -join ', '))
foreach ($rule in @(@('Core','Inheritance.World','Inheritance.Colony'),@('Colony','Inheritance.World'),@('World','Inheritance.Colony'))) {
  $assemblyPath = Join-Path $Root ('work\build-codex-w9\b-390b\Inheritance.' + $rule[0] + '.dll')
  $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($assemblyPath)
  $refs = @($assembly.GetReferencedAssemblies() | ForEach-Object { $_.Name })
  $badRefs = @($rule | Select-Object -Skip 1 | Where-Object { $refs -contains $_ })
  Check ("DLL references " + $rule[0]) ($badRefs.Count -eq 0) ('Forbidden: ' + ($badRefs -join ', '))
}
$calls = [regex]::Matches($s, 'Scribe_\w+\.Look\s*\([^;]+;')
$keys = @($calls | ForEach-Object { if ($_.Value -match '"([^"]+)"') { $Matches[1] } })
$bad = @($keys | Where-Object { -not $_.StartsWith('INH_Orbital_') })
Check 'Scribe prefix' ($calls.Count -gt 0 -and $keys.Count -eq $calls.Count -and $bad.Count -eq 0) ("Calls=$($calls.Count), keys=$($keys.Count), bad=$($bad.Count)")
$collisions = @()
Get-ChildItem (Join-Path $Root 'Source') -Filter 'RimWorld17*.cs' -Recurse | Where-Object { $_.FullName -ne $source } | ForEach-Object {
  $other = [IO.File]::ReadAllText($_.FullName)
  foreach ($key in $keys) { if ($other.Contains('"' + $key + '"')) { $collisions += "$($_.FullName):$key" } }
}
Check 'Scribe key collisions' ($collisions.Count -eq 0) ("Count=$($collisions.Count) " + ($collisions -join ', '))
Check 'Window dimensions' ($s -match 'new\s+Vector2\s*\(\s*1060f\s*,\s*680f\s*\)') '1060 x 680.'
$begin = [regex]::Matches($s,'Widgets\.BeginScrollView\s*\(').Count; $end = [regex]::Matches($s,'Widgets\.EndScrollView\s*\(').Count
Check 'Scroll symmetry and cleanup' ($begin -gt 0 -and $begin -eq $end -and $s -match 'finally\s*\{\s*Widgets\.EndScrollView') "Begin=$begin End=$end; checks finally pattern."
Check 'GUI cleanup' ($s -match 'finally\s*\{\s*GUI\.color\s*=\s*Color\.white\s*;\s*Text\.Font\s*=\s*GameFont\.Small') 'Checks finally pattern.'
Check 'AllPawnsDead use' (-not $s.Contains('AllPawnsDead')) 'No use in target source.'
if (Test-Path $dll) {
 $bytes = [IO.File]::ReadAllBytes($dll); $binary = [Text.Encoding]::UTF8.GetString($bytes)
 $names = @('AncientSiteSurveyRecord','RimWorld17OrbitalRelayAndRuinsController','RimWorld17OrbitalRelayAndRuinsWindow','ExposeData','AdvanceProgress','DropBatchSize','ValidateDlc','CultureName','GetSite','Scan','Survey','ClaimReward','DoWindowContents','get_Current','get_DiscoveryCount','get_InitialSize')
 $missing = @($names | Where-Object { -not $binary.Contains($_) })
 Check 'DLL symbol names' ($missing.Count -eq 0) ('Missing: ' + ($missing -join ', ') + '; byte-string presence only, does not establish visibility or declaring type.')
} else { Check 'DLL symbol names' $false 'Built DLL missing.' }
$lines = @('# Batch 390b verification', '', 'Scope: static inspection of the target and source dependency patterns.', '') + $results.ToArray() + @('', "Static failures: $failed", '', 'Limitations: simplified-character sentinel is not comprehensive; binary byte-string matching is not metadata reflection and does not verify method visibility or ownership. Pure helper execution, build diagnostics, runtime, save/load, 0-DLC and 1.7.5037 compatibility are not established by this script. Static regex is not a C# parser. Anomaly rejection literals are allowed and not counted as API references.')
[IO.File]::WriteAllLines($report, $lines, (New-Object Text.UTF8Encoding $false))
$results | ForEach-Object { Write-Output $_ }
if ($failed -gt 0) { exit 1 }
