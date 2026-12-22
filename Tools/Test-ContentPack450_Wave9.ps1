param([string]$Dlc = 'Base')
$ErrorActionPreference = 'Stop'
if ($Dlc -notin @('Base','Royalty','Ideology','Biotech','Odyssey')) { throw "Unsupported DLC: $Dlc" }
$root = Split-Path $PSScriptRoot -Parent
$dir = Join-Path $root 'work\codex-sprint-20261218-wave9\content-xml'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\450b-Verification.md'
$issues = New-Object System.Collections.Generic.List[string]
$notes = New-Object System.Collections.Generic.List[string]
function Load-Strict([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader); return $doc } finally { $reader.Dispose() }
}
function Fail([string]$message) { $issues.Add($message) }
$suffixes = @('Defs','Keyed_EN','Keyed_JA','DefInjected_ThoughtDef_JA','DefInjected_TaleDef_JA')
$docs = @{}
foreach ($suffix in $suffixes) {
    $path = Join-Path $dir "450a-FourSeasonFestivals_$suffix.xml"
    try { $docs[$suffix] = Load-Strict $path } catch { Fail "XML $suffix : $($_.Exception.Message)" }
}
$extra = @(Get-ChildItem -LiteralPath $dir -Filter '450a-FourSeasonFestivals_*.xml' | Where-Object { $_.BaseName.Substring('450a-FourSeasonFestivals_'.Length) -notin $suffixes })
if ($extra.Count) { Fail "Unexpected XML files: $($extra.Name -join ', ')" }
$names = @{}; $existing = @{}; $maps = @{}
if ($docs.ContainsKey('Defs')) {
    if ($docs.Defs.DocumentElement.Name -ne 'Defs') { Fail 'Defs root invalid' }
    foreach ($node in $docs.Defs.DocumentElement.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        $id = $node.SelectSingleNode('defName')
        if ($null -eq $id -or [string]::IsNullOrWhiteSpace($id.InnerText)) { Fail 'Missing defName'; continue }
        $name = $id.InnerText
        if ($names.ContainsKey($name)) { Fail "Duplicate defName: $name" } else { $names[$name] = $node.Name }
        $paths = if ($node.Name -eq 'ThoughtDef') { @('defName','durationDays','stackLimit','stages/li/label','stages/li/description','stages/li/baseMoodEffect') } elseif ($node.Name -eq 'TaleDef') { @('defName','label','taleClass','type','baseInterest','rulePack/rulesStrings/li') } else { Fail "Unexpected Def type: $($node.Name)"; @() }
        foreach ($p in $paths) { $n = $node.SelectSingleNode($p); if ($null -eq $n -or [string]::IsNullOrWhiteSpace($n.InnerText)) { Fail "Missing $name / $p" } }
        if ($node.Name -eq 'TaleDef' -and @($node.SelectNodes('rulePack/rulesStrings/li')).Count -ne 3) { Fail "Expected three tale rules: $name" }
    }
}
foreach ($culture in @('Starmound','Irontree','Forge','Whitecrown','Tidering','Skymark')) { foreach ($season in @('Spring','Summer','Autumn','Winter')) { foreach ($type in @('Thought','Tale')) { $id = "INH_FourSeasonFestival_${culture}_${season}_${type}"; if (-not $names.ContainsKey($id) -or $names[$id] -ne "${type}Def") { Fail "Missing expected Def: $id" } } } }
if ($names.Count -ne 48) { Fail "Expected 48 defs, found $($names.Count)" }
foreach ($file in Get-ChildItem (Join-Path $root 'Mods') -Filter '*.xml' -Recurse -File) {
    if ($file.FullName -notmatch '[\\/]Defs[\\/]') { continue }
    try { $d = Load-Strict $file.FullName; foreach ($n in $d.SelectNodes('/Defs/*/defName')) { if ($names.ContainsKey($n.InnerText)) { Fail "Existing Def collision: $($n.InnerText) in $($file.FullName)" }; $existing[$n.InnerText] = $true } } catch { Fail "Existing Def XML unreadable: $($file.FullName): $($_.Exception.Message)" }
}
foreach ($suffix in $suffixes | Where-Object { $_ -ne 'Defs' }) {
    if (-not $docs.ContainsKey($suffix)) { continue }
    $map = @{}; $maps[$suffix] = $map
    if ($docs[$suffix].DocumentElement.Name -ne 'LanguageData') { Fail "Invalid root: $suffix" }
    foreach ($n in $docs[$suffix].DocumentElement.ChildNodes) {
        if ($n.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        if ($map.ContainsKey($n.Name)) { Fail "Duplicate key $suffix / $($n.Name)" } else { $map[$n.Name] = $n.InnerText }
        if ([string]::IsNullOrWhiteSpace($n.InnerText)) { Fail "Empty key $suffix / $($n.Name)" }
    }
}
if ($maps.ContainsKey('Keyed_JA') -and $maps.ContainsKey('Keyed_EN')) {
    $ja = $maps.Keyed_JA; $en = $maps.Keyed_EN
    foreach ($key in @($ja.Keys) + @($en.Keys) | Sort-Object -Unique) {
        if (-not $ja.ContainsKey($key) -or -not $en.ContainsKey($key)) { Fail "Unpaired key: $key"; continue }
        $a = @([regex]::Matches($ja[$key], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
        $b = @([regex]::Matches($en[$key], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
        if (($a -join ',') -ne ($b -join ',')) { Fail "Placeholder mismatch: $key" }
    }
    foreach ($culture in @('Starmound','Irontree','Forge','Whitecrown','Tidering','Skymark')) { foreach ($season in @('Spring','Summer','Autumn','Winter')) { foreach ($kind in @('LetterLabel','LetterText')) { $key = "INH_FourSeasonFestival_${culture}_${season}_${kind}"; if (-not $ja.ContainsKey($key) -or -not $en.ContainsKey($key)) { Fail "Missing expected key: $key" } } } }
    $canonical = @{ Starmound='星墓'; Irontree='鉄樹'; Forge='炉'; Whitecrown='白冠'; Tidering='潮環'; Skymark='空標' }
    foreach ($culture in $canonical.Keys) { foreach ($season in @('Spring','Summer','Autumn','Winter')) { $key = "INH_FourSeasonFestival_${culture}_${season}_LetterLabel"; if ($ja.ContainsKey($key) -and -not $ja[$key].Contains($canonical[$culture])) { Fail "Canonical name missing: $key" } } }
}
foreach ($type in @('Thought','Tale')) {
    $suffix = "DefInjected_${type}Def_JA"
    if (-not $maps.ContainsKey($suffix)) { continue }
    $fields = if ($type -eq 'Thought') { @('stages.0.label','stages.0.description') } else { @('label','rulePack.rulesStrings.0','rulePack.rulesStrings.1','rulePack.rulesStrings.2') }
    foreach ($id in $names.Keys | Where-Object { $names[$_] -eq "${type}Def" }) { foreach ($field in $fields) { if (-not $maps[$suffix].ContainsKey("$id.$field")) { Fail "Missing translation: $id.$field" } } }
    if ($maps[$suffix].Count -ne (24 * $fields.Count)) { Fail "Unexpected translation count in $suffix : $($maps[$suffix].Count)" }
}
$aliases = @('星塚','鉄木','白王冠','潮の輪','空印','还原群','继承圈','异常体','異常体','Anomaly','Anomalies')
$simplified = '[这为与国华传统节庆记忆铁树还继承圆环标]' # Conservative indicators, not a full language classifier.
foreach ($suffix in $docs.Keys) {
    $text = $docs[$suffix].DocumentElement.InnerText
    foreach ($word in $aliases) { if ($text.IndexOf($word, [StringComparison]::OrdinalIgnoreCase) -ge 0) { Fail "Forbidden term in ${suffix}: $word" } }
    if ($suffix -match '_JA$' -and $text -match $simplified) { Fail "Simplified-character indicator in $suffix : $($Matches[0])" }
}
$notes.Add("Parsed candidate files: $($docs.Count)/5; candidate defs: $($names.Count); existing Mods/Defs unique names scanned: $($existing.Count).")
foreach ($k in $maps.Keys | Sort-Object) { $notes.Add("${k}: $($maps[$k].Count) keys.") }
$notes.Add('Simplified Chinese and canonical-name checks use explicit indicators and alias lists; they cannot establish exhaustive linguistic absence. Manual linguistic review remains necessary.')
$status = if ($issues.Count) { 'FAIL' } else { 'PASS (automated checks only; linguistic review required)' }
$lines = @('# Batch 450b verification', '', "Result: $status", '', '## Scope and results', '') + @($notes | ForEach-Object { "- $_" }) + @('', '## Findings', '')
if ($issues.Count) { $lines += @($issues | ForEach-Object { "- $_" }) } else { $lines += '- No automated findings.' }
$lines += @('', 'Build: dedicated Core/World/Colony build is recorded separately by the operator.', 'Usage limits: tool unavailable; observations missing.', '')
[System.IO.File]::WriteAllLines($report, [string[]]$lines, (New-Object System.Text.UTF8Encoding($false)))
Write-Output "Result: $status; findings=$($issues.Count); report=$report"
if ($issues.Count) { exit 1 }
