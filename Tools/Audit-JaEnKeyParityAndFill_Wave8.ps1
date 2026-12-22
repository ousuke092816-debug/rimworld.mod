param([string[]]$Dlc = @('Royalty','Ideology','Biotech','Odyssey'))
$ErrorActionPreference = 'Stop'
foreach ($d in $Dlc) { if ($d -notin @('Royalty','Ideology','Biotech','Odyssey')) { throw "Unsupported DLC: $d" } }
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261218-wave8\patches'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$records = @{}
$sources = @{}
$dynamic = New-Object System.Collections.Generic.List[string]
$xmlCount = 0
foreach ($tree in @('Mods','work\staging-mods-175036')) {
    $base = Join-Path $root $tree
    foreach ($file in Get-ChildItem -LiteralPath $base -Recurse -File -Filter '*.xml') {
        $rel = $file.FullName.Substring($base.Length + 1)
        if ($rel -notmatch '^(.*?)\\Languages\\(Japanese|English)\\(Keyed|DefInjected)\\(.+)\.xml$') { continue }
        $scope = $Matches[1]; $lang = $Matches[2]; $kind = $Matches[3]; $tail = $Matches[4]
        if ($scope -match '(?i)(^|\\)Anomaly(\\|$)') { throw "Excluded DLC input: $($file.FullName)" }
        $type = if ($kind -eq 'DefInjected') { ($tail -split '\\')[0] } else { 'Keyed' }
        $settings = New-Object System.Xml.XmlReaderSettings
        $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
        $settings.XmlResolver = $null
        $reader = [System.Xml.XmlReader]::Create($file.FullName, $settings)
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        try { $doc.Load($reader) } finally { $reader.Dispose() }
        $xmlCount++
        foreach ($node in $doc.DocumentElement.ChildNodes) {
            if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            $id = "$tree|$scope|$type|$($node.Name)"
            if (-not $records.ContainsKey($id)) { $records[$id] = @{ English = @(); Japanese = @() } }
            $records[$id][$lang] += [pscustomobject]@{ Value=$node.InnerText; Path=$rel }
        }
    }
}
foreach ($file in Get-ChildItem (Join-Path $root 'Source') -Recurse -File -Filter 'RimWorld17*.cs') {
    $lineNo = 0
    foreach ($line in [System.IO.File]::ReadLines($file.FullName)) {
        $lineNo++
        if ($line -notmatch '\.Translate\s*\(') { continue }
        $found = [regex]::Matches($line, '"([^"\\]*(?:\\.[^"\\]*)*)"\s*\.Translate\s*\(')
        foreach ($m in $found) { $sources[$m.Groups[1].Value] = $true }
        if ($found.Count -eq 0) { $dynamic.Add("$($file.FullName):${lineNo}: $($line.Trim())") }
    }
}
$report = New-Object System.Collections.Generic.List[string]
$report.Add('# JA/EN parity audit — 375a')
$report.Add('')
$report.Add("XML files: $xmlCount; distinct literal Translate keys: $($sources.Count); nonliteral or unresolved call lines: $($dynamic.Count).")
$report.Add('Scopes are tree, mod/compat folder, and DefInjected type. English DefInjected absence can be normal because English may come from Def XML; it is not proof of a runtime defect. Identical ASCII text is a review heuristic, not proof of untranslated prose. C# extraction is line based; comments, multiline calls and computed keys require manual review.')
$report.Add('')
$report.Add('## One-sided keys and identical ASCII values')
$missing = 0; $same = 0
foreach ($id in ($records.Keys | Sort-Object)) {
    $r = $records[$id]; $en = $r.English; $ja = $r.Japanese
    if ($en.Count -eq 0 -or $ja.Count -eq 0) {
        $missing++; $present = if ($en.Count) { 'English' } else { 'Japanese' }; $items = $r[$present]
        $report.Add("- $id | present: $present | $((($items | ForEach-Object { $_.Path }) -join ', '))")
    } elseif (($en | Where-Object { $_.Value -match '[A-Za-z]{3}' -and $_.Value -notmatch '[^\x00-\x7F]' -and $ja.Value -ccontains $_.Value }).Count -gt 0) {
        $same++; $report.Add("- IDENTICAL_ASCII $id | $($en[0].Path) | $($ja[0].Path)")
    }
}
$report.Add('')
$report.Add('## Japanese entries with ASCII-only English-like text (manual review)')
foreach ($id in ($records.Keys | Sort-Object)) {
    foreach ($entry in $records[$id].Japanese) {
        if ($entry.Value -match '[A-Za-z]{3}' -and $entry.Value -notmatch '[^\x00-\x7F]') {
            $report.Add("- $id | $($entry.Path) | $($entry.Value -replace '[\r\n]+', ' ')")
        }
    }
}
$report.Add('')
$report.Add('## Literal Translate keys absent from each tree (Keyed only)')
$keyIndex = @{}
$valueIndex = @{}
foreach ($id in $records.Keys) {
    $parts = $id.Split('|')
    foreach ($lang in @('English','Japanese')) {
        if ($records[$id][$lang].Count -eq 0) { continue }
        if ($parts[2] -eq 'Keyed') { $keyIndex["$($parts[0])|$lang|$($parts[3])"] = $true }
        $indexKey = "$($parts[2])|$($parts[3])|$lang"
        if (-not $valueIndex.ContainsKey($indexKey)) { $valueIndex[$indexKey] = @{} }
        foreach ($entry in $records[$id][$lang]) { if (-not [string]::IsNullOrWhiteSpace($entry.Value)) { $valueIndex[$indexKey][$entry.Value] = $true } }
    }
}
foreach ($tree in @('Mods','work\staging-mods-175036')) {
    foreach ($key in ($sources.Keys | Sort-Object)) {
        foreach ($lang in @('English','Japanese')) {
            if (-not $keyIndex.ContainsKey("$tree|$lang|$key")) { $report.Add("- $tree | $lang | $key") }
        }
    }
}
$report.Add('')
$report.Add('## Nonliteral or unresolved Translate call lines')
foreach ($entry in $dynamic) { $report.Add('- ' + $entry) }
$report.Add('')
$report.Add("One-sided records: $missing; identical ASCII candidates: $same. Candidate XML contains only translations reused from an unambiguous existing counterpart; it is an inventory requiring destination and human review.")
[System.IO.File]::WriteAllLines((Join-Path $out '375a-JaEnParityReport.md'), $report, (New-Object System.Text.UTF8Encoding($false)))
$writerSettings = New-Object System.Xml.XmlWriterSettings
$writerSettings.Indent = $true; $writerSettings.Encoding = New-Object System.Text.UTF8Encoding($false)
$writer = [System.Xml.XmlWriter]::Create((Join-Path $out '375a-MissingJaEnKeys_Candidate.xml'), $writerSettings)
try {
    $writer.WriteStartDocument(); $writer.WriteStartElement('Candidates')
    foreach ($id in ($records.Keys | Sort-Object)) {
        $r = $records[$id]
        if (($r.English.Count -eq 0) -eq ($r.Japanese.Count -eq 0)) { continue }
        $lang = if ($r.English.Count -eq 0) { 'English' } else { 'Japanese' }
        $parts = $id.Split('|'); $indexKey = "$($parts[2])|$($parts[3])|$lang"
        if (-not $valueIndex.ContainsKey($indexKey)) { continue }
        $values = @($valueIndex[$indexKey].Keys)
        if ($values.Count -ne 1 -or [string]::IsNullOrWhiteSpace($values[0])) { continue }
        $writer.WriteStartElement('Candidate'); $writer.WriteAttributeString('scope', $id); $writer.WriteAttributeString('language', $lang); $writer.WriteString($values[0]); $writer.WriteEndElement()
    }
    $writer.WriteEndElement(); $writer.WriteEndDocument()
} finally { $writer.Dispose() }
Write-Output "XML=$xmlCount one-sided=$missing identical-ascii=$same dynamic-lines=$($dynamic.Count)"
