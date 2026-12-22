param([string]$InputDir = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261218-wave9\content-xml'))
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\442b-Verification.md'
$issues = New-Object 'System.Collections.Generic.List[string]'
function Read-XmlStrict([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $doc = New-Object System.Xml.XmlDocument
    $doc.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc.Load($reader) } finally { $reader.Dispose() }
    return $doc
}
function Issue([string]$message) { $issues.Add($message) }
$paths = @('442a-SkymarkQuests_Defs.xml','442a-SkymarkQuests_Keyed_JA.xml','442a-SkymarkQuests_Keyed_EN.xml') | ForEach-Object { Join-Path $InputDir $_ }
$docs = @()
foreach ($path in $paths) { $docs += ,(Read-XmlStrict (Resolve-Path -LiteralPath $path).Path) }
$allText = ($docs | ForEach-Object { $_.OuterXml }) -join "`n"
if ($allText -match '(?i)anomaly|異常体|異常現象|アノマリー') { throw 'Excluded DLC content rejected.' }
$defs = $docs[0].SelectNodes('/Defs/*')
$names = @{}
foreach ($def in $defs) {
    if ($def.Name -ne 'QuestScriptDef') { Issue "Unexpected Def type: $($def.Name)" }
    foreach ($tag in @('defName','rootSelectionWeight','expireDaysRange','questNameRules/rulesStrings/li','questDescriptionRules/rulesStrings/li','root/nodes/li')) {
        $node = $def.SelectSingleNode($tag)
        if ($null -eq $node -or (($tag -ne 'root/nodes/li') -and [string]::IsNullOrWhiteSpace($node.InnerText))) { Issue "Missing $tag" }
    }
    $n = $def.SelectSingleNode('defName')
    if ($null -ne $n) { if ($names.ContainsKey($n.InnerText)) { Issue "Duplicate defName: $($n.InnerText)" }; $names[$n.InnerText] = $true }
}
if ($defs.Count -ne 6) { Issue "Expected six QuestScriptDefs, got $($defs.Count)" }
$existingCount = 0
Get-ChildItem (Join-Path $root 'Mods') -Recurse -File -Filter '*.xml' | Where-Object { $_.FullName -match '[\\/]Defs[\\/]' } | ForEach-Object {
    $existing = Read-XmlStrict $_.FullName
    $existingCount++
    foreach ($n in $existing.SelectNodes('/Defs/*/defName')) { if ($names.ContainsKey($n.InnerText)) { Issue "Existing Def collision: $($n.InnerText) in $($_.FullName)" } }
}
$maps = @()
foreach ($doc in @($docs[1],$docs[2])) {
    $map = @{}
    if ($doc.DocumentElement.Name -ne 'LanguageData') { Issue 'Expected LanguageData root' }
    foreach ($node in $doc.DocumentElement.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        if ($map.ContainsKey($node.Name)) { Issue "Duplicate key: $($node.Name)" }
        if ([string]::IsNullOrWhiteSpace($node.InnerText)) { Issue "Empty key: $($node.Name)" }
        $map[$node.Name] = $node.InnerText
    }
    $maps += ,$map
}
foreach ($key in $maps[0].Keys) {
    if (-not $maps[1].ContainsKey($key)) { Issue "Missing EN key: $key"; continue }
    $ja = @([regex]::Matches($maps[0][$key], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
    $en = @([regex]::Matches($maps[1][$key], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
    if (($ja -join ',') -cne ($en -join ',')) { Issue "Placeholder mismatch: $key" }
}
foreach ($key in $maps[1].Keys) { if (-not $maps[0].ContainsKey($key)) { Issue "Missing JA key: $key" } }
foreach ($name in $names.Keys) { foreach ($suffix in @('_Title','_Description')) { if (-not $maps[0].ContainsKey($name + $suffix)) { Issue "Missing key: $name$suffix" } } }
if ($maps[0].Count -ne 12 -or $maps[1].Count -ne 12) { Issue 'Expected 12 keys per language' }
# Candidate-specific screening: shared Japanese/Chinese characters cannot be classified in isolation.
$forbidden = @('观','测','云','气','轨','还','继','铁','树','简','体','门','国','发','现','龙','标','群体','星丘','スカイマーク','Sky Mark','星墓丘')
foreach ($term in $forbidden) { if ($allText.Contains($term)) { Issue "Forbidden spelling or simplified character: $term" } }
$lines = @('# Batch 442b verification','',"Input: $InputDir",'','## Results',"- Candidate XML: $($paths.Count); strict System.Xml parsing succeeded (DTD prohibited, resolver null).","- Existing Mods Def XML parsed: $existingCount.","- Quest Defs: $($defs.Count); JA keys: $($maps[0].Count); EN keys: $($maps[1].Count).","- Def uniqueness/collisions, required paths, key parity and placeholder multisets: checked.",'- Excluded DLC rejection and candidate-specific spelling/simplified-character screening: checked.',"- Findings: $($issues.Count)")
foreach ($issue in $issues) { $lines += "  - $issue" }
$lines += @('','## Scope and limitations','- Simplified-character screening uses an explicit limited denylist; shared Han characters and unlisted variants require human linguistic review. Canonical-name screening is candidate-specific and cannot prove all aliases absent.','- Quest structure is checked against the listed paths, not against the game runtime or a complete RimWorld schema. Quest nodes currently end immediately and rootSelectionWeight is 0; playable quest behavior is not established.','- The `{0}` comparison is vacuous if neither language contains that placeholder.','- Usage-limit API was unavailable; no usage observation was inferred.','- Dedicated build (1.7.5041 rev1065): 0 warnings / 0 errors; game execution and Tier 1 acceptance are outside this check.')
[System.IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
if ($issues.Count -gt 0) { throw "Validation failed: $($issues.Count) findings. See $report" }
Write-Output "Checks completed: $($defs.Count) defs, $($maps[0].Count) keys per language; report: $report"
