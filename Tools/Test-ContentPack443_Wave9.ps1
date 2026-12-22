$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$dir = Join-Path $root 'work\codex-sprint-20261218-wave9\content-xml'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\443b-Verification.md'
$issues = New-Object 'System.Collections.Generic.List[string]'
function Read-SafeXml([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $doc = New-Object System.Xml.XmlDocument
    $doc.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc.Load($reader) } finally { $reader.Dispose() }
    return ,$doc
}
$files = @(Get-ChildItem -LiteralPath $dir -Filter '443a-ReductionSwarmUnits_*.xml' -File)
$docs = @{}
foreach ($f in $files) {
    try { $docs[$f.Name] = Read-SafeXml $f.FullName } catch { $issues.Add('XML parse failed: ' + $f.Name + ': ' + $_.Exception.Message) }
}
$prefix = '443a-ReductionSwarmUnits_'
foreach ($n in @('Defs.xml','Keyed_EN.xml','Keyed_JA.xml')) { if (-not $docs.ContainsKey($prefix + $n)) { $issues.Add('Missing or invalid: ' + $n) } }
if ($files.Count -ne 3) { $issues.Add('Expected 3 XML files, found ' + $files.Count) }
$defs = @{}; $pawns = 0; $hediffs = 0; $weapons = 0
if ($docs.ContainsKey($prefix + 'Defs.xml')) {
    $doc = $docs[$prefix + 'Defs.xml']
    if ($doc.DocumentElement.Name -ne 'Defs') { $issues.Add('Invalid Defs root') }
    foreach ($node in $doc.SelectNodes('/Defs/*')) {
        $id = $node.SelectSingleNode('defName')
        if ($null -eq $id -or [string]::IsNullOrWhiteSpace($id.InnerText)) { $issues.Add('Missing defName in ' + $node.Name); continue }
        $key = $id.InnerText.Trim()
        if ($defs.ContainsKey($key)) { $issues.Add('Duplicate defName: ' + $key) } else { $defs[$key] = $true }
        foreach ($tag in @('label','description')) { $v = $node.SelectSingleNode($tag); if ($null -eq $v -or [string]::IsNullOrWhiteSpace($v.InnerText)) { $issues.Add('Missing ' + $tag + ': ' + $key) } }
    }
    $pawns = @($doc.SelectNodes('/Defs/PawnKindDef')).Count
    $hediffs = @($doc.SelectNodes('/Defs/HediffDef')).Count
    $weapons = @($doc.SelectNodes('/Defs/ThingDef[weaponClasses or verbs]')).Count
}
if ($pawns -lt 8) { $issues.Add('Incomplete pack: expected 8 PawnKindDef, found ' + $pawns) }
if ($hediffs -eq 0) { $issues.Add('Incomplete pack: no HediffDef') }
if ($weapons -eq 0) { $issues.Add('Incomplete pack: no weapon ThingDef') }
$existingCount = 0; $collisions = 0
foreach ($f in @(Get-ChildItem -LiteralPath (Join-Path $root 'Mods') -Filter '*.xml' -File -Recurse)) {
    try { $doc = Read-SafeXml $f.FullName; $existingCount++ } catch { $issues.Add('Existing XML parse failed: ' + $f.FullName); continue }
    foreach ($node in $doc.SelectNodes('/Defs/*/defName')) { if ($defs.ContainsKey($node.InnerText.Trim())) { $collisions++; $issues.Add('Existing Def collision: ' + $node.InnerText + ' in ' + $f.FullName) } }
}
$maps = @{}
foreach ($lang in @('EN','JA')) {
    $map = @{}; $name = $prefix + 'Keyed_' + $lang + '.xml'
    if ($docs.ContainsKey($name)) {
        $doc = $docs[$name]
        if ($doc.DocumentElement.Name -ne 'LanguageData') { $issues.Add('Invalid LanguageData root: ' + $lang) }
        foreach ($node in $doc.DocumentElement.ChildNodes) {
            if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            if ($map.ContainsKey($node.Name)) { $issues.Add('Duplicate key: ' + $lang + ' ' + $node.Name) } else { $map[$node.Name] = $node.InnerText }
        }
    }
    $maps[$lang] = $map
}
foreach ($key in $maps.EN.Keys) {
    if (-not $maps.JA.ContainsKey($key)) { $issues.Add('Missing JA key: ' + $key); continue }
    $en = @([regex]::Matches($maps.EN[$key], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
    $ja = @([regex]::Matches($maps.JA[$key], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
    if (($en -join ',') -cne ($ja -join ',')) { $issues.Add('Placeholder mismatch: ' + $key) }
}
foreach ($key in $maps.JA.Keys) { if (-not $maps.EN.ContainsKey($key)) { $issues.Add('Missing EN key: ' + $key) } }
foreach ($f in $files) {
    $raw = [System.IO.File]::ReadAllText($f.FullName)
    if ($raw -match '(?i)anomaly') { $issues.Add('Excluded DLC term: ' + $f.Name) }
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 443b verification')
$lines.Add('')
$lines.Add(('XML: {0} files, {1} parsed with DTD prohibited and resolver null.' -f $files.Count,$docs.Count))
$lines.Add(('Candidate defNames: {0}; Mods XML parsed: {1}; collisions: {2}.' -f $defs.Count,$existingCount,$collisions))
$lines.Add(('PawnKindDef: {0}; HediffDef: {1}; weapon ThingDef: {2}; EN keys: {3}; JA keys: {4}.' -f $pawns,$hediffs,$weapons,$maps.EN.Count,$maps.JA.Count))
$lines.Add('Checks cover defName, label and description, expected categories, matching numbered placeholders, and the literal excluded DLC name. Simplified Chinese, all excluded DLC terms, canonical naming, complete schema and reference validity require further review; these are not established by this script.')
$lines.Add('Runtime and 1.7.5037 compatibility were not exercised.')
if ($issues.Count -eq 0) { $lines.Add('Result: INDETERMINATE: further review required.') } else { $lines.Add(('Result: FAIL ({0} findings).' -f $issues.Count)); foreach ($i in $issues) { $lines.Add('- ' + $i) } }
[System.IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($issues.Count -gt 0) { exit 1 }; exit 2
