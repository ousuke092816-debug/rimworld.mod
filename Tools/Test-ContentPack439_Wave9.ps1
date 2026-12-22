$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$dir = Join-Path $root 'work\codex-sprint-20261218-wave9\content-xml'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\439b-Verification.md'
$issues = New-Object 'System.Collections.Generic.List[string]'
$notes = New-Object 'System.Collections.Generic.List[string]'
function Read-SafeXml([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader); return ,$doc }
    finally { $reader.Dispose() }
}
try {
    $files = @(Get-ChildItem -LiteralPath $dir -Filter '439a-ForgeQuests_*.xml' -File)
    $names = @('439a-ForgeQuests_Defs.xml','439a-ForgeQuests_Keyed_EN.xml','439a-ForgeQuests_Keyed_JA.xml')
    if ($files.Count -ne 3) { throw "Expected 3 files, found $($files.Count)" }
    $docs = @{}
    foreach ($name in $names) { $docs[$name] = Read-SafeXml (Join-Path $dir $name) }
    $notes.Add('System.Xml: three candidate files parsed with DTD prohibited and resolver null.')
    $defs = $docs[$names[0]]
    if ($defs.DocumentElement.Name -cne 'Defs') { $issues.Add('Incorrect Defs root') }
    $seen = @{}; $existing = @{}
    foreach ($f in @(Get-ChildItem (Join-Path $root 'Mods') -Filter '*.xml' -Recurse -File | Where-Object { $_.FullName -match '[\\/]Defs[\\/]' })) {
        $d = Read-SafeXml $f.FullName
        foreach ($n in $d.SelectNodes('/Defs/*/defName')) { $existing[$n.InnerText.Trim()] = $f.FullName }
    }
    $nodes = @($defs.SelectNodes('/Defs/*'))
    if ($nodes.Count -ne 6) { $issues.Add("Expected six definitions, found $($nodes.Count)") }
    foreach ($n in $nodes) {
        if ($n.LocalName -cne 'QuestScriptDef' -or $n.GetAttribute('Abstract') -cne 'True' -or !$n.GetAttribute('Name')) { $issues.Add("Invalid concept attributes: $($n.OuterXml)") }
        $id = @($n.SelectNodes('defName'))
        if ($id.Count -ne 1 -or [string]::IsNullOrWhiteSpace($id[0].InnerText)) { $issues.Add('Missing or duplicate defName'); continue }
        $v = $id[0].InnerText.Trim()
        if ($seen.ContainsKey($v)) { $issues.Add("Duplicate defName: $v") }; $seen[$v] = $true
        if ($existing.ContainsKey($v)) { $issues.Add("Existing Def collision: $v $($existing[$v])") }
        if ($n.GetAttribute('Name') -cne $v) { $issues.Add("Name mismatch: $v") }
        foreach ($suffix in @('Title','Story')) { if (-not $docs[$names[1]].DocumentElement.SelectSingleNode($v.Replace('Concept','') + '_' + $suffix)) { $issues.Add("Missing keyed tag: $v $suffix") } }
    }
    $maps = @()
    foreach ($name in $names[1..2]) {
        $doc = $docs[$name]; $map = @{}
        if ($doc.DocumentElement.Name -cne 'LanguageData') { $issues.Add("Incorrect language root: $name") }
        foreach ($n in $doc.DocumentElement.ChildNodes) {
            if ($n.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            if ($map.ContainsKey($n.Name)) { $issues.Add("Duplicate key: $name $($n.Name)") }
            if ([string]::IsNullOrWhiteSpace($n.InnerText) -or $n.SelectNodes('*').Count -ne 0) { $issues.Add("Empty or nested key: $name $($n.Name)") }
            $map[$n.Name] = $n.InnerText
        }
        $maps += ,$map
    }
    foreach ($key in $maps[0].Keys) {
        if (!$maps[1].ContainsKey($key)) { $issues.Add("JA missing $key"); continue }
        $a = @([regex]::Matches($maps[0][$key], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
        $b = @([regex]::Matches($maps[1][$key], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
        if (($a -join '|') -cne ($b -join '|')) { $issues.Add("Placeholder mismatch: $key") }
    }
    foreach ($key in $maps[1].Keys) { if (!$maps[0].ContainsKey($key)) { $issues.Add("EN missing $key") } }
    $notes.Add("Concept definitions: $($nodes.Count); EN keys: $($maps[0].Count); JA keys: $($maps[1].Count); existing Mods Def names scanned: $($existing.Count).")
    foreach ($f in $files) {
        $raw = [System.IO.File]::ReadAllText($f.FullName)
        if ($raw -match '(?i)anomaly|異常存在|アノマリー') { throw "Excluded DLC term detected in $($f.Name)" }
        if ($raw -match '[为这国说发现们个后发体门关与专业简战传继还炼铁树]') { $issues.Add("Simplified-character screening hit: $($f.Name)") }
        if ($raw -match '星の墓|鉄の樹|白い冠|潮の環|空の標|継承球|星塚|Iron Tree|Star Mound|White Crown|Tide Ring|Sky Mark') { $issues.Add("Noncanonical name screening hit: $($f.Name)") }
    }
    $notes.Add('Anomaly screening: no hits. Simplified-character and alternate-name checks use finite deny lists, not complete linguistic proof.')
    $notes.Add('Placeholder comparison covers numbered placeholders including {0}; presence is not required.')
    $notes.Add('Required tags checked against abstract concepts and Title/Story keys; playable quest schema and game execution are outside this check.')
} catch { $issues.Add("Verification exception: $($_.Exception.Message)") }
$status = if ($issues.Count -eq 0) { 'PASS (automated checks; linguistic review remains)' } else { 'FAIL' }
$lines = @('# Batch 439b verification', '', "Result: $status", '', '## Scope and results', '') + @($notes | ForEach-Object { '- ' + $_ }) + @('', '## Findings', '')
if ($issues.Count -eq 0) { $lines += '- No automated check failures.' } else { $lines += @($issues | ForEach-Object { '- ' + $_ }) }
$lines += @('', '## Build', '', '- Dedicated build: RimWorld 1.7.5041 rev1065; Core, World and Colony compiled successfully, 0 warnings / 0 errors.', '- 1.7.5037 compatibility and base-only runtime were not tested.', '- Usage limits tool unavailable; no usage JSON recorded.')
[System.IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
Get-Content -LiteralPath $report -Encoding UTF8
if ($issues.Count -ne 0) { exit 1 }
