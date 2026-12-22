$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'Source\World\RimWorld17SixNationOfficeAndHonorController.cs'
$out = Join-Path $root 'work\codex-sprint-20261218-wave9\386b-Verification.md'
$dllDir = Join-Path $root 'work\build-codex-w9\b-386b'
$s = [IO.File]::ReadAllText($source)
$results = New-Object 'System.Collections.Generic.List[string]'
$failed = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:failed++ }
    $script:results.Add("- ${status}: ${name} — ${detail}")
}
$patterns = '\$"','\?\.','\?\?','\bnameof\s*\(','=>','\bout\s+var\b','\([^()\r\n]+,[^()\r\n]+\)\s*\w+\s*[;=]'
$hits = @($patterns | Where-Object { $s -match $_ })
Check 'C# 5 prohibited syntax scan' ($hits.Count -eq 0) "matched patterns: $($hits -join ', ')"
Check 'System.Xml.Linq' ($s -notmatch 'System\.Xml\.Linq') 'source scan'
Check 'Anomaly references' ($s -notmatch '(?i)anomaly') 'source scan'
$han = @([regex]::Matches($s, '[\u4e00-\u9fff]') | ForEach-Object Value | Sort-Object -Unique)
$simplified = @($han | Where-Object { $_ -in @('国','体','还','职','请','发','资','药','这','无','时','间','级','据','获','现','东','为','与','进','择','统','计','术','权','应','战','区','门','开','关','医','务','员','种','药','后','复') })
Check 'Simplified Chinese screening' ($simplified.Count -eq 0) "limited character denylist: $($simplified -join '') (not a complete language classifier)"
$refs = @{ 'Core' = @('Inheritance.World','Inheritance.Colony'); 'Colony' = @('Inheritance.World'); 'World' = @('Inheritance.Colony') }
foreach ($part in $refs.Keys) {
    $asm = [Reflection.Assembly]::ReflectionOnlyLoadFrom((Join-Path $dllDir "Inheritance.$part.dll"))
    $names = @($asm.GetReferencedAssemblies() | ForEach-Object Name)
    $bad = @($refs[$part] | Where-Object { $_ -in $names })
    Check "$part assembly dependency direction" ($bad.Count -eq 0) "forbidden references: $($bad -join ', ')"
}
$keys = @([regex]::Matches($s, 'Scribe_\w+\.Look\s*\([^;]*?"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
Check 'Scribe prefix' ($keys.Count -gt 0 -and @($keys | Where-Object { -not $_.StartsWith('INH_Office_') }).Count -eq 0) "literal keys: $($keys -join ', ')"
$collisions = @()
Get-ChildItem (Join-Path $root 'Source') -Filter 'RimWorld17*.cs' -Recurse -File | Where-Object { $_.FullName -ne $source } | ForEach-Object {
    $other = [IO.File]::ReadAllText($_.FullName)
    foreach ($key in $keys) { if ($other.Contains('"' + $key + '"')) { $collisions += "$($_.FullName):$key" } }
}
Check 'Scribe literal key collisions' ($collisions.Count -eq 0) "collisions: $($collisions -join ', ')"
Check 'Window size' ($s -match 'new\s+Vector2\s*\(\s*1060f?\s*,\s*680f?\s*\)') '1060 x 680'
$begin = [regex]::Matches($s, 'Widgets\.BeginScrollView\s*\(').Count
$end = [regex]::Matches($s, 'Widgets\.EndScrollView\s*\(').Count
Check 'Scroll view cleanup' ($begin -eq 1 -and $end -eq 1 -and $s -match '(?s)finally\s*\{\s*Widgets\.EndScrollView\(\)') "begin=$begin end=$end; finally"
Check 'GUI cleanup' ($s -match '(?s)finally\s*\{[^}]*GUI\.color\s*=\s*Color\.white\s*;[^}]*Text\.Font\s*=\s*GameFont\.Small\s*;') 'white and Small in finally'
Check 'AllPawnsDead List misuse' ($s -notmatch '(?s)List\s*<\s*Pawn\s*>\s+\w+\s*=\s*Find\.WorldPawns\.AllPawnsDead') 'direct assignment scan'
$bytes = [IO.File]::ReadAllBytes((Join-Path $dllDir 'Inheritance.World.dll'))
$symbols = [Text.Encoding]::ASCII.GetString($bytes)
foreach ($symbol in @('NationOfficeStatusRecord','RimWorld17SixNationOfficeAndHonorController','RimWorld17SixNationOfficeAndHonorWindow','ExposeData','PromotionCost','CooldownRemaining','GetRecord','ReportMerit','Promote','CallCharter','DoWindowContents','get_InitialSize','get_Current')) {
    Check "DLL symbol $symbol" ($symbols.Contains($symbol + [char]0)) 'metadata string presence only'
}
Check 'Pure logic execution' $false 'Not run: Windows PowerShell cannot load the .NET 10 game assemblies; metadata strings do not establish method signatures or visibility.'
$header = @('# Batch 386b verification', '', 'Scope: controller source and dedicated build DLLs. Static patterns are screening, not a full C# parser or Chinese language classifier. DLL string checks do not establish ownership, visibility, signatures, or executable behavior.', '', 'Build: 1.7.5041 rev1065; dedicated build completed with no compiler diagnostics. Build script uses /langversion:5 but does not use /warnaserror+.', '')
$tail = @('', "Failures: $failed", '', 'Not verified: live RimWorld UI, save compatibility, Base/DLC runtime behavior, complete public API metadata and pure logic execution. Usage limits tool unavailable.')
[IO.File]::WriteAllLines($out, [string[]]($header + $results.ToArray() + $tail), (New-Object Text.UTF8Encoding($false)))
$results | ForEach-Object { Write-Output $_ }
Write-Output "Failures: $failed; report: $out"
if ($failed -gt 0) { exit 1 }

