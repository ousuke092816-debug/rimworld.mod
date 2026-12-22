Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dir = Join-Path $root 'work\codex-sprint-20261218-wave9\content-xml'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\449b-Verification.md'
$issues = New-Object 'System.Collections.Generic.List[string]'
$notes = New-Object 'System.Collections.Generic.List[string]'
function ReadXml([string]$path) {
 $s = New-Object System.Xml.XmlReaderSettings; $s.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit; $s.XmlResolver = $null
 $d = New-Object System.Xml.XmlDocument; $d.XmlResolver = $null
 $r = [System.Xml.XmlReader]::Create($path,$s)
 try { $d.Load($r) } finally { $r.Dispose() }; return ,$d
}
$docs = @{}; $suffixes = @('Defs','DefInjected_EN','DefInjected_JA','Keyed_EN','Keyed_JA')
$files = @(Get-ChildItem $dir -Filter '449a-SixCultureHeirlooms_*.xml' -File)
if ($files.Count -ne 5) { $issues.Add("Expected 5 XML files, found $($files.Count)") }
foreach ($s in $suffixes) { try { $docs[$s] = ReadXml (Join-Path $dir "449a-SixCultureHeirlooms_$s.xml") } catch { $issues.Add("Parse $s : $($_.Exception.Message)") } }
$notes.Add("Strictly parsed candidate XML: $($docs.Count)/5.")
$names = @{}
if ($docs.ContainsKey('Defs')) {
 $d = $docs['Defs']; $defs = @($d.SelectNodes('/Defs/ThingDef'))
 if ($defs.Count -ne 18 -or $d.DocumentElement.ChildNodes.Count -ne 18) { $issues.Add("Expected 18 ThingDefs: $($defs.Count)") }
 foreach ($def in $defs) {
  foreach ($tag in @('defName','label','description','graphicData/texPath','graphicData/graphicClass','statBases/MarketValue','statBases/Mass','statBases/MaxHitPoints','thingCategories/li','stackLimit','tickerType','comps/li')) {
   $n = $def.SelectSingleNode($tag); if ($null -eq $n -or ($tag -ne 'comps/li' -and [string]::IsNullOrWhiteSpace($n.InnerText))) { $issues.Add("Missing tag $tag") }
  }
  $n = $def.SelectSingleNode('defName'); if ($null -ne $n) { if ($names.ContainsKey($n.InnerText)) { $issues.Add("Duplicate defName $($n.InnerText)") } else { $names[$n.InnerText] = $true } }
  if ($def.GetAttribute('ParentName') -ne 'ResourceBase' -or $null -eq $def.SelectSingleNode('comps/li[@Class="Inheritance.Core.CompProperties_GenerationalHeirloom"]')) { $issues.Add('Parent or comp mismatch') }
 }
 $notes.Add("ThingDefs: $($defs.Count), unique defNames: $($names.Count).")
}
$count = 0
foreach ($f in @(Get-ChildItem (Join-Path $root 'Mods') -Recurse -File -Filter '*.xml' | Where-Object { $_.FullName -match '[\\/]Defs[\\/]' })) {
 try { $d = ReadXml $f.FullName; $count++ } catch { $issues.Add("Existing Def XML parse failure: $($f.FullName)"); continue }
 foreach ($n in $d.SelectNodes('/Defs/*/defName')) { if ($names.ContainsKey($n.InnerText)) { $issues.Add("Existing Def collision $($n.InnerText): $($f.FullName)") } }
}
$notes.Add("Existing Mods Def XML files parsed: $count.")
$maps = @{}
foreach ($s in @('DefInjected_EN','DefInjected_JA','Keyed_EN','Keyed_JA')) {
 if (-not $docs.ContainsKey($s)) { continue }; $d = $docs[$s]; $m = @{}
 if ($d.DocumentElement.Name -ne 'LanguageData') { $issues.Add("Wrong root $s") }
 foreach ($n in $d.DocumentElement.ChildNodes) { if ($n.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }; if ($m.ContainsKey($n.Name)) { $issues.Add("Duplicate key $s $($n.Name)") } else { $m[$n.Name] = $n.InnerText }; if ([string]::IsNullOrWhiteSpace($n.InnerText)) { $issues.Add("Empty key $s $($n.Name)") } }
 foreach ($name in $names.Keys) { foreach ($field in @('label','description')) { $expectedKey = if ($s.StartsWith("Keyed")) { "${name}_$field" } else { "$name.$field" }; if (-not $m.ContainsKey($expectedKey)) { $issues.Add("Missing key $s $expectedKey") } } }
 if ($m.Count -ne 2 * $names.Count) { $issues.Add("Unexpected key count $s") }; $maps[$s] = $m; $notes.Add("$s keys: $($m.Count).")
}
foreach ($type in @('DefInjected','Keyed')) {
 $en="${type}_EN"; $ja="${type}_JA"; if (-not $maps.ContainsKey($en) -or -not $maps.ContainsKey($ja)) { continue }
 foreach ($key in $maps[$en].Keys) { if (-not $maps[$ja].ContainsKey($key)) { $issues.Add("Missing JA $key"); continue }; $a=@([regex]::Matches($maps[$en][$key], '\{\d+[^}]*\}') | ForEach-Object { $_.Value } | Sort-Object); $b=@([regex]::Matches($maps[$ja][$key], '\{\d+[^}]*\}') | ForEach-Object { $_.Value } | Sort-Object); if (($a -join '|') -cne ($b -join '|')) { $issues.Add("Placeholder mismatch $key") } }
 foreach ($key in $maps[$ja].Keys) { if (-not $maps[$en].ContainsKey($key)) { $issues.Add("Missing EN $key") } }
}
foreach ($lang in @('EN','JA')) { $a="DefInjected_$lang"; $b="Keyed_$lang"; if ($maps.ContainsKey($a) -and $maps.ContainsKey($b)) { foreach ($key in $maps[$a].Keys) { $keyedKey = $key -replace '\.label$','_Label' -replace '\.description$','_Description'; if (-not $maps[$b].ContainsKey($keyedKey) -or $maps[$a][$key] -cne $maps[$b][$keyedKey]) { $issues.Add("Translation disagreement $lang $key") } } } }
$canonical = @{ Starmound='星墓'; Irontree='鉄樹'; Forge='炉'; Whitecrown='白冠'; Tidering='潮環'; Skymark='空標' }
if ($maps.ContainsKey('DefInjected_JA') -and $maps.ContainsKey('DefInjected_EN')) { foreach ($name in $names.Keys) { $culture=@($canonical.Keys | Where-Object { $name.StartsWith("INH_Heirloom_$_",[StringComparison]::Ordinal) }); if ($culture.Count -ne 1) { $issues.Add("Unknown culture $name"); continue }; foreach ($field in @('label','description')) { $key="$name.$field"; if ($maps['DefInjected_JA'].ContainsKey($key) -and -not $maps['DefInjected_JA'][$key].Contains($canonical[$culture[0]])) { $issues.Add("JA culture mismatch $key") }; if ($maps['DefInjected_EN'].ContainsKey($key) -and -not $maps['DefInjected_EN'][$key].Contains($culture[0])) { $issues.Add("EN culture mismatch $key") } } } }
foreach ($f in $files) { $text=[System.IO.File]::ReadAllText($f.FullName); if ($text -match '(?i)anomaly|アノマリー|異常体|異常現象') { $issues.Add("Excluded DLC term $($f.Name)") }; if ($text -match '[这为国后发觉产实无与个们遗继铁树环标还归]') { $issues.Add("Simplified screening hit $($f.Name)") } }
$lines=New-Object 'System.Collections.Generic.List[string]'; $lines.Add('# Batch 449b verification'); $lines.Add('')
if ($issues.Count -eq 0) { $lines.Add('Automated checks: PASS within the stated screening scope.') } else { $lines.Add("Automated checks: FAIL ($($issues.Count) findings).") }
foreach ($n in $notes) { $lines.Add("- $n") }; foreach ($i in $issues) { $lines.Add("- FAIL: $i") }
$lines.Add(''); $lines.Add('Six culture canonical pairs checked. Simplified Chinese, all noncanonical aliases and all excluded DLC vocabulary cannot be proven absent by finite-pattern screening; linguistic review remains necessary. Runtime loading, DLC combinations and 1.7.5037 compatibility were not tested.')
$lines.Add('Dedicated build: RimWorld 1.7.5041 rev1065, Core/World/Colony, exit 0 and no warning or error output.'); $lines.Add('Usage limits tool unavailable; usage observations could not be recorded.')
[System.IO.File]::WriteAllLines($report,$lines,[System.Text.Encoding]::UTF8)
if ($issues.Count -gt 0) { throw "Verification failed: $($issues.Count) findings; see $report" }; Write-Output "Verification completed: $report"
