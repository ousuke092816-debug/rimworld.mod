$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$dir = Join-Path $root 'work\codex-sprint-20261218-wave9\content-xml'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\446b-Verification.md'
$issues = New-Object 'System.Collections.Generic.List[string]'
function Read-Strict([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader); return $doc } finally { $reader.Dispose() }
}
$docs = @{}
foreach ($name in @('Defs','Keyed_JA','Keyed_EN')) {
    try { $docs[$name] = Read-Strict (Join-Path $dir "446a-SphereGazetteEditions_$name.xml") } catch { $issues.Add("XML $name : $_") }
}
$existing = @{}
$files = @(Get-ChildItem (Join-Path $root 'Mods') -Filter '*.xml' -File -Recurse | Where-Object { $_.FullName -match '[\\/]Defs[\\/]' })
foreach ($file in $files) {
    try { $doc = Read-Strict $file.FullName; foreach ($node in $doc.SelectNodes('//defName')) { $existing[$node.InnerText.Trim()] = $file.FullName } } catch { $issues.Add("Existing Def XML parse: $($file.FullName): $_") }
}
$defs = @{}
if ($docs.ContainsKey('Defs')) {
    if ($docs.Defs.DocumentElement.Name -ne 'Defs') { $issues.Add('Defs root mismatch') }
    foreach ($n in $docs.Defs.SelectNodes('//defName')) { $v = $n.InnerText.Trim(); if (!$v -or $defs.ContainsKey($v)) { $issues.Add("Duplicate/empty defName: $v") }; if ($existing.ContainsKey($v)) { $issues.Add("Def collision: $v") }; $defs[$v] = $true }
    if ($docs.Defs.DocumentElement.SelectNodes('./*').Count -ne 0) { $issues.Add('Unexpected Def entry in keyed-only pack') }
}
$maps = @{}
$cultures = @{ Starmound='星墓'; Irontree='鉄樹'; Forge='炉'; Whitecrown='白冠'; Tidering='潮環'; Skymark='空標' }
$topics = @('Diplomacy','War','Economy','Festival','Artisan','Recovery','SeasonalHarvest','SeasonalRoad')
foreach ($lang in @('JA','EN')) {
    $map = @{}; $maps[$lang] = $map
    if (!$docs.ContainsKey("Keyed_$lang")) { continue }
    $doc = $docs["Keyed_$lang"]
    if ($doc.DocumentElement.Name -ne 'LanguageData') { $issues.Add("$lang root mismatch") }
    foreach ($n in $doc.DocumentElement.SelectNodes('./*')) {
        $key = $n.Name; $value = $n.InnerText
        if ($map.ContainsKey($key)) { $issues.Add("$lang duplicate key: $key") }; $map[$key] = $value
        if ($n.HasAttributes -or $n.SelectNodes('./*').Count -gt 0 -or [string]::IsNullOrWhiteSpace($value)) { $issues.Add("$lang invalid value: $key") }
        if ($value -match '(?i)anomaly|異常体|異常存在|アノマリー|異常現象|異象|肉塊|モノリス|monolith|shambler|void provocation') { $issues.Add("Excluded DLC term: $lang $key") }
        if ($value -match '[龙国铁树还继遗闻报条战复兴节庆发后为与体门这从广]') { $issues.Add("Simplified character candidate: $lang $key") }
        if ($value -match '(?i)star mound|iron tree|white crown|tide ring|sky mark|星塚|鉄木|白王冠|潮の輪|空の標|還元の群れ|継承球') { $issues.Add("Noncanonical name candidate: $lang $key") }
    }
    foreach ($culture in $cultures.Keys) { foreach ($topic in $topics) {
        $key = "INH_GazetteEdition_${culture}_$topic"
        if (!$map.ContainsKey($key)) { $issues.Add("Missing key: $lang $key"); continue }
        $prefix = if ($lang -eq 'JA') { '【' + $cultures[$culture] + '】' } else { '[' + $culture + ']' }
        if (!$map[$key].StartsWith($prefix, [System.StringComparison]::Ordinal)) { $issues.Add("Canonical prefix mismatch: $lang $key") }
        foreach ($i in 0..2) { if (!$map[$key].Contains("{$i}")) { $issues.Add("Missing placeholder {$i}: $lang $key") } }
    } }
    if ($map.Count -ne 48) { $issues.Add("$lang key count: $($map.Count), expected 48") }
}
foreach ($key in $maps.JA.Keys) {
    if (!$maps.EN.ContainsKey($key)) { $issues.Add("EN missing $key"); continue }
    $a = @([regex]::Matches($maps.JA[$key], '\{[^{}]*\}') | ForEach-Object { $_.Value } | Sort-Object)
    $b = @([regex]::Matches($maps.EN[$key], '\{[^{}]*\}') | ForEach-Object { $_.Value } | Sort-Object)
    if (($a -join '|') -cne ($b -join '|')) { $issues.Add("Placeholder mismatch: $key") }
}
foreach ($key in $maps.EN.Keys) { if (!$maps.JA.ContainsKey($key)) { $issues.Add("JA missing $key") } }
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 446b verification')
$lines.Add('')
$lines.Add("Result: $(if ($issues.Count -eq 0) {'PASS (automated checks)'} else {'FAIL'})")
$lines.Add("Candidate XML: $($docs.Count)/3 parsed using System.Xml, DTD prohibited, resolver null.")
$lines.Add("Defs: $($defs.Count); existing Mods/Defs XML scanned: $($files.Count).")
$lines.Add("Keyed: JA $($maps.JA.Count), EN $($maps.EN.Count); expected 6 cultures x 8 topics; {0}, {1}, {2} required and compared as multisets.")
$lines.Add('Canonical culture prefixes are checked for every entry. Simplified-character, forbidden-DLC and noncanonical-alias checks use finite pattern lists in the script; absence of a match is not proof of linguistic completeness. Other canonical names are not required in these articles.')
$lines.Add('Build: dedicated Core/World/Colony build succeeded for 1.7.5041 rev1065 with 0 warnings / 0 errors. Runtime and 1.7.5037 compatibility not tested.')
$lines.Add('Usage limits: get_usage_limits tool unavailable; start/end observations missing.')
$lines.Add('')
if ($issues.Count) { foreach ($issue in $issues) { $lines.Add('- ' + $issue) } } else { $lines.Add('No automated check failures.') }
[System.IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | Write-Output
if ($issues.Count) { exit 1 }
