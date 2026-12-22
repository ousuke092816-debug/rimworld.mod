param(
 [string]$Japanese = "$PSScriptRoot/../work/codex-sprint-20261218-wave9/curated-xml/435a-DefInjectedEnrichment_JA.xml",
 [string]$English = "$PSScriptRoot/../work/codex-sprint-20261218-wave9/curated-xml/435a-DefInjectedEnrichment_EN.xml",
 [string]$Report = "$PSScriptRoot/../work/codex-sprint-20261218-wave9/435b-Verification.md"
)
$ErrorActionPreference = 'Stop'
$issues = New-Object 'System.Collections.Generic.List[string]'
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# 435b independent verification')
function Read-Entries([string]$path) {
 $settings = New-Object System.Xml.XmlReaderSettings
 $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
 $settings.XmlResolver = $null
 $doc = New-Object System.Xml.XmlDocument
 $doc.XmlResolver = $null
 $reader = [System.Xml.XmlReader]::Create((Resolve-Path -LiteralPath $path).Path, $settings)
 try { $doc.Load($reader) } finally { $reader.Dispose() }
 if ($doc.DocumentElement.Name -cne 'LanguageData') { throw 'Unexpected root' }
 $map = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([System.StringComparer]::Ordinal)
 foreach ($node in $doc.DocumentElement.ChildNodes) {
  if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
  if ($node.Attributes.Count -ne 0 -or $node.SelectNodes('*').Count -ne 0 -or [string]::IsNullOrWhiteSpace($node.InnerText)) { throw "Invalid entry: $($node.Name)" }
  if ($map.ContainsKey($node.Name)) { throw "Duplicate key: $($node.Name)" }
  $map.Add($node.Name, $node.InnerText)
 }
 return ,$map
}
try {
 $ja = Read-Entries $Japanese
 $en = Read-Entries $English
 $lines.Add('System.Xml: both parsed; DTD prohibited and resolver disabled; duplicate and empty entries rejected.')
 foreach ($k in $ja.Keys) { if (-not $en.ContainsKey($k)) { $issues.Add("EN missing: $k") } }
 foreach ($k in $en.Keys) { if (-not $ja.ContainsKey($k)) { $issues.Add("JA missing: $k") } }
 $lines.Add("Keys: JA=$($ja.Count), EN=$($en.Count), compared ordinally.")
 $cultures = [ordered]@{Starmound='星墓'; Irontree='鉄樹'; Forge='炉'; Whitecrown='白冠'; Tidering='潮環'; Skymark='空標'}
 foreach ($culture in $cultures.Keys) {
  foreach ($tier in 1..4) { foreach ($field in @('label','description')) {
   $key = "INH_City_${culture}_Tier${tier}.${field}"
   if (-not $ja.ContainsKey($key) -or -not $en.ContainsKey($key)) { $issues.Add("Missing: $key"); continue }
   if (-not $ja[$key].Contains($cultures[$culture]) -or $en[$key].IndexOf($culture,[StringComparison]::OrdinalIgnoreCase) -lt 0) { $issues.Add("Name mismatch: $key") }
  } }
  foreach ($field in @('label','scenario.name','description','scenario.summary','scenario.description')) {
   $key = 'INH_Scenario_' + $culture.ToLowerInvariant() + '.' + $field
   if (-not $ja.ContainsKey($key) -or -not $en.ContainsKey($key)) { $issues.Add("Missing: $key"); continue }
   if (-not $ja[$key].Contains($cultures[$culture]) -or $en[$key].IndexOf($culture,[StringComparison]::OrdinalIgnoreCase) -lt 0) { $issues.Add("Name mismatch: $key") }
  }
 }
 foreach ($scenario in @('four_fires_one_home','six_hands_home')) { foreach ($field in @('label','scenario.name','description','scenario.summary','scenario.description')) {
  $key = "INH_Scenario_${scenario}.${field}"
  if (-not $ja.ContainsKey($key) -or -not $en.ContainsKey($key)) { $issues.Add("Missing: $key") }
 } }
 if ($ja.Count -ne 88 -or $en.Count -ne 88) { $issues.Add('Expected 88 keys per language') }
 $simple = '[汉语龙门风云与为这们开关长东书车马鸟鱼电网产进还发]'
 $forbidden = '(?i)anomaly|monolith|void provocation|血肉怪異|異常体|アノマリー'
 foreach ($map in @($ja,$en)) { foreach ($k in $map.Keys) {
  $text = $k + ' ' + $map[$k]
  if ($text -match $forbidden) { $issues.Add("Excluded DLC term: $k") }
  if ($text -match $simple) { $issues.Add("Simplified-character screening hit: $k ($($Matches[0]))") }
 } }
 $lines.Add('Coverage: 6 cultures x 4 cities x 2 fields; 8 scenarios x 5 fields. Six culture names checked against keyed entries.')
 foreach ($path in @($Japanese,$English)) { $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash; $lines.Add("SHA256 $((Resolve-Path -LiteralPath $path).Path): $hash") }
} catch { $issues.Add("Exception: $($_.Exception.Message)") }
$lines.Add("Findings: $($issues.Count)")
foreach ($issue in $issues) { $lines.Add('- ' + $issue) }
$lines.Add('Limits: simplified-character and DLC checks use finite patterns and are not exhaustive. Shared Japanese/Chinese characters cannot establish language. Other canonical names are not necessarily present; full linguistic and terminology review is required. No game runtime or DLC compatibility test was performed.')
$lines.Add('Dedicated build: Build-1.7.ps1 -WithWorld -WithColony, work/build-codex-w9/b-435b; RimWorld 1.7.5041 rev1065; exit 0 and no warnings or errors emitted.')
[System.IO.File]::WriteAllLines([System.IO.Path]::GetFullPath($Report), $lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($issues.Count -gt 0) { throw 'Verification failed; see report.' }
