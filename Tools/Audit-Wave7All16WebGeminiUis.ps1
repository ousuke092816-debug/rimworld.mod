param([string[]]$Dlc = @('Royalty','Ideology','Biotech','Odyssey'))
$ErrorActionPreference = 'Stop'
foreach ($d in $Dlc) { if (@('Royalty','Ideology','Biotech','Odyssey') -cnotcontains $d) { throw "Unsupported DLC: $d" } }
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261218-wave7\313a-All16WebGeminiUiAudit.md'
$dir = Split-Path $out -Parent
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$files = @(Get-ChildItem (Join-Path $root 'Source') -Recurse -File -Filter 'RimWorld17*.cs' | Sort-Object FullName)
if (!$files.Count) { throw 'No source files found' }
$rows = New-Object 'System.Collections.Generic.List[string]'
$inventory = New-Object 'System.Collections.Generic.List[string]'
$patterns = [ordered]@{
 'Scribe calls (scope and dynamic keys require review)' = '\bScribe_\w+\s*\.\s*\w+'
 'DLC guards and def lookups' = '\bModsConfig\s*\.|\bGetNamed(?:SilentFail)?\s*\('
 'Stack and delivery' = '\bstackLimit\b|\bstackCount\b|\bSplitOff\s*\(|\bDropThingsNear\s*\('
 'Scroll and GUI state' = '\b(?:BeginScrollView|EndScrollView)\s*\(|\b(?:GUI\s*\.\s*(?:color|backgroundColor|contentColor|enabled|matrix)|Text\s*\.\s*(?:Font|Anchor|WordWrap))\s*='
 'Anomaly references' = '(?i)\bAnomaly\b|AnomalyActive'
}
$counts = @{}; foreach ($k in $patterns.Keys) { $counts[$k] = 0 }
$total = 0
foreach ($f in $files) {
 $rel = $f.FullName.Substring($root.Length+1).Replace('\','/')
 $lines = [IO.File]::ReadAllLines($f.FullName); $total += $lines.Length
 $inventory.Add(('| `{0}` | {1} | `{2}` |' -f $rel,$lines.Length,(Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash))
 for ($i=0; $i -lt $lines.Length; $i++) {
  foreach ($k in $patterns.Keys) { if ($lines[$i] -match $patterns[$k]) {
   $counts[$k]++; $code = $lines[$i].Trim().Replace('|','&#124;').Replace('`',"'")
   $rows.Add(('| {0} | `{1}:{2}` | `{3}` |' -f $k,$rel,($i+1),$code))
  } }
 }
}
$scribe = Join-Path $dir '313a-Scribe-detail.md'
& (Join-Path $PSScriptRoot 'Audit-Wave5ScribeKeyRegistry.ps1') -ReportPath $scribe
$report = New-Object 'System.Collections.Generic.List[string]'
$report.Add('# Batch 313a static integration audit')
$report.Add('')
$report.Add(('Scope: {0} files, {1} lines. SHA-256 inventory and matching lines follow. Source files are read only.' -f $files.Count,$total))
$report.Add('This is a lexical inventory, not a proof of control flow, save-node identity, transaction correctness, or native behavior. Comments and strings may match; multiline and indirect calls may be missed. Absence of hits is not a PASS.')
$report.Add('')
$report.Add('## Findings and review status')
$report.Add('- Scribe collision zero: not established. The separate lexical registry groups by file/type/method and cannot prove actual save-node scope or dynamic keys. See [registry](313a-Scribe-detail.md).')
$report.Add('- Zero-DLC safety: not established. Review each lookup and all control paths with DLC disabled; native execution was not performed.')
$report.Add('- 500 stack splitting: not established for all delivery paths. SixNationTreatyController.cs:254-260 caps silver by its Def limit only; if that limit exceeds 500, a chunk can exceed 500. Actual Def value and reachability require confirmation.')
$report.Add('- ScrollView try/finally and GUI restoration: not established by line matches. Review nested scopes, exception paths, helper methods and every changed GUI property.')
$report.Add('- Fictional nation names zero: not established. An exhaustive semantic name inventory and comparison with the canonical six names is required.')
$report.Add('- Build (2026-12-18): requested isolated output, Core/World/Colony succeeded with no warnings or errors. Actual reference is RimWorld 1.7.5041 rev1065, not requested 1.7.5037 rev1386; this does not verify the requested reference version.')
$report.Add('- Usage limits tool unavailable; start/end observations missing. No formal acceptance or save compatibility conclusion.')
$report.Add('')
$report.Add('## Lexical match counts')
foreach ($k in $patterns.Keys) { $report.Add(('- {0}: {1}' -f $k,$counts[$k])) }
$report.Add(''); $report.Add('## File inventory'); $report.Add('| Path | Lines | SHA-256 |'); $report.Add('| --- | ---: | --- |')
$report.AddRange($inventory)
$report.Add(''); $report.Add('## Matching lines for follow-up'); $report.Add('| Category | Location | Text |'); $report.Add('| --- | --- | --- |')
$report.AddRange($rows)
[IO.File]::WriteAllLines($out, $report, (New-Object System.Text.UTF8Encoding($false)))
Write-Output "Report: $out"
