[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$root = Split-Path $PSScriptRoot -Parent
$stage = Join-Path $root 'work\staging-mods-175036'
$output = Join-Path $root 'work\codex-terra-wave15\691a-DefTranslationCoverageReport.md'
function Read-XmlSafe([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try {
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        $doc.Load($reader)
        return ,$doc
    } finally { $reader.Dispose() }
}
function Relative([string]$path) { return $path.Substring($stage.Length).TrimStart([char[]]'\/').Replace('\','/') }
function Cell([string]$value) { return $value.Replace('|','\|').Replace('`','\`').Replace("`r",' ').Replace("`n",' ') }
$files = @(Get-ChildItem -LiteralPath $stage -File -Recurse -Filter '*.xml' | Sort-Object FullName)
$translations = New-Object System.Collections.Hashtable ([StringComparer]::Ordinal)
$definitions = New-Object 'System.Collections.Generic.List[object]'
$langCount = 0; $defFiles = 0
foreach ($file in $files) {
    $rel = Relative $file.FullName
    if ($rel -match '(?i)(^|[/\._-])anomaly([/\._-]|$)') { throw 'Unsupported input path.' }
    $doc = Read-XmlSafe $file.FullName
    if ($null -eq $doc.DocumentElement) { throw "Empty XML: $rel" }
    if ($doc.DocumentElement.LocalName -ceq 'Defs') {
        $defFiles++
        foreach ($node in $doc.DocumentElement.ChildNodes) {
            if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            $name = $node.SelectSingleNode('./defName')
            $definitions.Add([pscustomobject]@{ Node=$node; Type=$node.LocalName; Name=$(if ($null -ne $name) {$name.InnerText.Trim()} else {''}); File=$rel })
        }
    }
    if ($rel -match '(^|/)Languages/Japanese/DefInjected/([^/]+)/.+\.xml$') {
        $type = $Matches[2]; $langCount++
        if ($doc.DocumentElement.LocalName -cne 'LanguageData') { throw "Unexpected language root: $rel" }
        foreach ($node in $doc.DocumentElement.ChildNodes) {
            if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            $key = $type + '|' + $node.LocalName
            if (-not $translations.ContainsKey($key)) { $translations[$key] = New-Object 'System.Collections.Generic.List[object]' }
            $translations[$key].Add([pscustomobject]@{ Text=$node.InnerText; File=$rel })
        }
    }
}
if ($defFiles -eq 0 -or $langCount -eq 0) { throw 'Missing input files.' }
$rows = New-Object 'System.Collections.Generic.List[object]'
foreach ($def in $definitions) {
    $type = $def.Type
    if ($type -ceq 'AlienRace.ThingDef_AlienRace') { $type = 'ThingDef' }
    foreach ($field in @('label','description')) {
        foreach ($node in $def.Node.SelectNodes('./' + $field)) {
            if ([string]::IsNullOrWhiteSpace($node.InnerText)) { continue }
            $key = $def.Name + '.' + $field
            $id = $type + '|' + $key
            $entries = @(); if ($def.Name -and $translations.ContainsKey($id)) { $entries = @($translations[$id].ToArray()) }
            $nonempty = @($entries | Where-Object { -not [string]::IsNullOrWhiteSpace($_.Text) })
            $state = if (-not $def.Name) { 'unnamed' } elseif ($entries.Count -eq 0) { 'missing' } elseif ($nonempty.Count -eq 0) { 'empty' } elseif ($entries.Count -gt 1) { 'duplicate' } elseif ($nonempty[0].Text -notmatch '[\u3040-\u30ff\u3400-\u9fff]') { 'no Japanese characters' } else { 'present' }
            $english = $state -ne 'present' -or ($nonempty.Count -gt 0 -and $nonempty[0].Text -match '[A-Za-z]{3,}')
            $rows.Add([pscustomobject]@{ Type=$type; Key=$key; Field=$field; State=$state; English=$english; File=$def.File; TranslationFiles=(@($entries | ForEach-Object { $_.File }) -join '; ') })
        }
    }
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 15 691a: Def translation coverage')
$lines.Add('')
$lines.Add('Static union of staged XML: Defs direct children, including abstract and unnamed entries. Royalty / Ideology / Biotech / Odyssey conditional content is included without evaluating conditions. Japanese DefInjected keys are matched by type and defName.field across the tree; AlienRace.ThingDef_AlienRace maps to ThingDef.')
$lines.Add('Coverage denominator: each nonempty explicit direct label or description occurrence. Numerator: one nonempty matching translation containing kana or CJK characters and no duplicate key. English candidates include missing, empty, unnamed, duplicate, no Japanese characters, and translations containing three consecutive ASCII letters. This is a heuristic: names, markup and placeholders may be false positives; kanji-only text is not proof of Japanese. Inheritance, patches, load order, condition compatibility and runtime display are not evaluated.')
$lines.Add(('XML Defs files: {0}; Japanese DefInjected files: {1}; Def elements: {2}; field occurrences: {3}.' -f $defFiles,$langCount,$definitions.Count,$rows.Count))
if ($definitions.Count -ne 924) { $lines.Add(('Expected 924 Def elements; observed {0}. The requested baseline count is not verified for this snapshot.' -f $definitions.Count)) }
$lines.Add('')
$lines.Add('| Def type | Def elements | Fields | Covered | Coverage |')
$lines.Add('|---|---:|---:|---:|---:|')
foreach ($group in @($definitions | Group-Object { if ($_.Type -ceq 'AlienRace.ThingDef_AlienRace') {'ThingDef'} else {$_.Type} } | Sort-Object Name)) {
    $fields = @($rows | Where-Object { $_.Type -ceq $group.Name })
    $covered = @($fields | Where-Object { $_.State -eq 'present' }).Count
    $rate = if ($fields.Count) { '{0:F2}%' -f (100.0 * $covered / $fields.Count) } else { 'N/A' }
    $lines.Add(('| {0} | {1} | {2} | {3} | {4} |' -f (Cell $group.Name),$group.Count,$fields.Count,$covered,$rate))
}
$totalCovered = @($rows | Where-Object { $_.State -eq 'present' }).Count
$totalRate = if ($rows.Count) { '{0:F2}%' -f (100.0 * $totalCovered / $rows.Count) } else { 'N/A' }
$lines.Add(('| **Total** | **{0}** | **{1}** | **{2}** | **{3}** |' -f $definitions.Count,$rows.Count,$totalCovered,$totalRate))
$lines.Add('')
$candidates = @($rows | Where-Object { $_.English } | Sort-Object Type,Key,File)
$lines.Add(('## English or unresolved candidates: {0}' -f $candidates.Count))
$lines.Add('`present` here indicates a covered field with an ASCII word candidate. Paths identify source and translation files for review; text is not reproduced.')
$lines.Add('')
$lines.Add('| Type | Key | Status | Source XML | Translation XML |')
$lines.Add('|---|---|---|---|---|')
foreach ($row in $candidates) { $lines.Add(('| {0} | {1} | {2} | {3} | {4} |' -f (Cell $row.Type),(Cell $row.Key),$row.State,(Cell $row.File),(Cell $row.TranslationFiles))) }
[void][IO.Directory]::CreateDirectory((Split-Path $output -Parent))
[IO.File]::WriteAllLines($output,$lines,(New-Object System.Text.UTF8Encoding($true)))
Write-Output ("Audit completed: defs={0} fields={1} covered={2} candidates={3}; report={4}" -f $definitions.Count,$rows.Count,$totalCovered,$candidates.Count,$output)
if ($definitions.Count -ne 924) { Write-Warning 'Expected Def count 924 did not match the observed snapshot.' }
