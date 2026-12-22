param(
    [string]$InputDir = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261218-wave9\content-xml'),
    [string]$Report = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261218-wave9\438b-Verification.md')
)
$ErrorActionPreference = 'Stop'
$issues = New-Object 'System.Collections.Generic.List[string]'
$notes = New-Object 'System.Collections.Generic.List[string]'
function Read-SafeXml([string]$Path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($Path, $settings)
    try {
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        $doc.Load($reader)
        return ,$doc
    } finally { $reader.Dispose() }
}
function Fail([string]$Message) { $issues.Add($Message) }
$names = @('438a-IrontreeQuests_Defs.xml','438a-IrontreeQuests_Keyed_JA.xml','438a-IrontreeQuests_Keyed_EN.xml')
$docs = @{}
foreach ($name in $names) {
    $path = Join-Path $InputDir $name
    try { $docs[$name] = Read-SafeXml $path } catch { Fail ("XML parse $name : " + $_.Exception.Message) }
}
$extra = @(Get-ChildItem -LiteralPath $InputDir -Filter '438a-IrontreeQuests_*.xml' -File | Where-Object { $_.Name -notin $names })
foreach ($file in $extra) {
    Fail "Unexpected candidate XML: $($file.Name)"
    try { $null = Read-SafeXml $file.FullName } catch { Fail "XML parse $($file.Name): $($_.Exception.Message)" }
}
$defs = @{}
if ($docs.ContainsKey($names[0])) {
    $doc = $docs[$names[0]]
    if ($doc.DocumentElement.Name -cne 'Defs') { Fail 'Defs root missing' }
    foreach ($node in $doc.DocumentElement.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        if ($node.Name -cne 'QuestScriptDef') { Fail "Unexpected Def type: $($node.Name)"; continue }
        foreach ($tag in @('defName','rootSelectionWeight','rootMinProgressScore','defaultChallengeRating','expireDaysRange','questNameRules','questDescriptionRules','root')) {
            $matches = @($node.SelectNodes("./$tag"))
            if ($matches.Count -ne 1 -or [string]::IsNullOrWhiteSpace($matches[0].InnerText)) { Fail "Missing or duplicate $tag in $($node.defName)" }
        }
        $id = [string]$node.defName
        if ($defs.ContainsKey($id)) { Fail "Duplicate defName: $id" } else { $defs[$id] = $true }
    }
    if ($defs.Count -ne 6) { Fail "Expected 6 QuestScriptDefs, got $($defs.Count)" }
}
$maps = @{}
foreach ($name in $names[1..2]) {
    $map = @{}
    if ($docs.ContainsKey($name)) {
        $doc = $docs[$name]
        if ($doc.DocumentElement.Name -cne 'LanguageData') { Fail "LanguageData root missing: $name" }
        foreach ($node in $doc.DocumentElement.ChildNodes) {
            if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            if ($map.ContainsKey($node.Name)) { Fail "Duplicate key $($node.Name) in $name" } else { $map[$node.Name] = $node.InnerText }
            if ([string]::IsNullOrWhiteSpace($node.InnerText)) { Fail "Empty key $($node.Name) in $name" }
        }
    }
    $maps[$name] = $map
}
$ja = $maps[$names[1]]; $en = $maps[$names[2]]
foreach ($key in @($ja.Keys) + @($en.Keys) | Sort-Object -Unique) {
    if (-not $ja.ContainsKey($key) -or -not $en.ContainsKey($key)) { Fail "Unpaired key: $key"; continue }
    $jp = @([regex]::Matches($ja[$key], '\{[0-9]+(?:[^}]*)\}') | ForEach-Object Value | Sort-Object)
    $ep = @([regex]::Matches($en[$key], '\{[0-9]+(?:[^}]*)\}') | ForEach-Object Value | Sort-Object)
    if (($jp -join '|') -cne ($ep -join '|')) { Fail "Placeholder mismatch: $key" }
}
foreach ($id in $defs.Keys) { foreach ($suffix in @('_Title','_Story')) { if (-not $ja.ContainsKey($id + $suffix) -or -not $en.ContainsKey($id + $suffix)) { Fail "Missing story key: $id$suffix" } } }
$modRoot = Join-Path $PSScriptRoot '..\Mods'
$modFiles = @(Get-ChildItem -LiteralPath $modRoot -Filter '*.xml' -Recurse -File | Where-Object { $_.FullName -match '[\\/]Defs[\\/]' })
foreach ($file in $modFiles) {
    try { $existing = Read-SafeXml $file.FullName } catch { Fail "Existing Def XML parse: $($file.FullName): $($_.Exception.Message)"; continue }
    foreach ($idNode in $existing.SelectNodes('/Defs/*/defName')) { if ($defs.ContainsKey($idNode.InnerText)) { Fail "Existing defName collision: $($idNode.InnerText) in $($file.FullName)" } }
}
foreach ($name in $names) {
    if (-not $docs.ContainsKey($name)) { continue }
    $content = $docs[$name].OuterXml
    if ($content -match '(?i)anomaly|異常体|異常存在|アノマリー') { Fail "Excluded DLC term in $name" }
    if ($content -match '铁树|星坟|继承圈|还原群|白冠国|潮环|空标') { Fail "Noncanonical or simplified name in $name" }
}
$notes.Add("Parsed candidate files: $($docs.Count)/3; QuestScriptDef: $($defs.Count); JA keys: $($ja.Count); EN keys: $($en.Count); existing Mods Def XML files: $($modFiles.Count).")
$notes.Add('Scope: placeholder tokens of the form {number...}; known forbidden DLC/name spellings only. Automated matching cannot establish absence of all simplified Chinese or every noncanonical synonym; linguistic review is required.')
$notes.Add('Static XML checks do not verify RimWorld runtime loading, referenced Defs, quest behavior, or integration of Keyed strings.')
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 438b verification')
$lines.Add('')
if ($issues.Count -eq 0) { $lines.Add('Automated checks: PASS; linguistic review: NOT VERIFIED.') } else { $lines.Add("Automated checks: FAIL ($($issues.Count) findings); linguistic review: NOT VERIFIED.") }
$lines.Add('')
foreach ($note in $notes) { $lines.Add("- $note") }
foreach ($issue in $issues) { $lines.Add("- FAIL: $issue") }
[System.IO.File]::WriteAllLines([System.IO.Path]::GetFullPath($Report), $lines, (New-Object System.Text.UTF8Encoding($false)))
Get-Content -LiteralPath $Report -Encoding UTF8
if ($issues.Count -gt 0) { throw "Content pack validation failed: $($issues.Count) findings. See $Report" }
