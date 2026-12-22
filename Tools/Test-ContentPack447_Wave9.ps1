Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dir = Join-Path $root 'work\codex-sprint-20261218-wave9\content-xml'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\447b-Verification.md'
$errors = New-Object 'System.Collections.Generic.List[string]'
$lines = New-Object 'System.Collections.Generic.List[string]'
function Read-StrictXml([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader); return $doc } finally { $reader.Dispose() }
}
try {
    $files = @(Get-ChildItem $dir -Filter '447a-EightScenarioStories_*.xml' -File)
    if ($files.Count -ne 3) { $errors.Add('Expected exactly three candidate XML files.') }
    $docs = @{}
    foreach ($kind in @('Defs','Keyed_JA','Keyed_EN')) {
        $path = Join-Path $dir ('447a-EightScenarioStories_' + $kind + '.xml')
        $docs[$kind] = Read-StrictXml $path
        $lines.Add(('- Parsed {0}; SHA256 {1}' -f (Split-Path $path -Leaf), (Get-FileHash $path -Algorithm SHA256).Hash))
        if ([System.IO.File]::ReadAllText($path) -match '(?i)anomaly') { $errors.Add('Excluded DLC term: ' + $kind) }
    }
    if ($docs.Defs.DocumentElement.Name -ne 'Defs') { $errors.Add('Invalid Defs root') }
    $names = @{}
    foreach ($n in $docs.Defs.SelectNodes('//defName')) { $name = $n.InnerText.Trim(); if (!$name -or $names.ContainsKey($name)) { $errors.Add('Empty or duplicate defName: ' + $name) } else { $names[$name] = $true } }
    $count = 0
    foreach ($f in @(Get-ChildItem (Join-Path $root 'Mods') -Recurse -File -Filter '*.xml' | Where-Object { $_.FullName -match '[\\/]Defs[\\/]' })) {
        $doc = Read-StrictXml $f.FullName; $count++
        foreach ($n in $doc.SelectNodes('//defName')) { if ($names.ContainsKey($n.InnerText.Trim())) { $errors.Add('Existing Def collision: ' + $n.InnerText + ' in ' + $f.FullName) } }
    }
    $lines.Add(('- Candidate defNames: {0}; existing Def XML files scanned: {1}' -f $names.Count, $count))
    $maps = @{}
    foreach ($lang in @('JA','EN')) {
        $doc = $docs['Keyed_' + $lang]; $map = @{}
        if ($doc.DocumentElement.Name -ne 'LanguageData') { $errors.Add('Invalid LanguageData root: ' + $lang) }
        foreach ($node in $doc.DocumentElement.ChildNodes) {
            if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            if ($map.ContainsKey($node.Name)) { $errors.Add('Duplicate key: ' + $lang + ' ' + $node.Name) } else { $map[$node.Name] = $node.InnerText }
            if ([string]::IsNullOrWhiteSpace($node.InnerText) -or $node.SelectSingleNode('*')) { $errors.Add('Empty or nested key: ' + $node.Name) }
        }
        $maps[$lang] = $map; $lines.Add(('- {0} keys: {1}' -f $lang, $map.Count))
    }
    foreach ($route in @('starmound','irontree','forge','whitecrown','tidering','skymark','four_fires_one_home','six_hands_home')) {
        foreach ($part in @('PrologueTitle','PrologueBody','TurningTitle','TurningBody','EndingTitle','EndingBody')) {
            $key = 'INH_Story_' + $route + '_' + $part
            foreach ($lang in @('JA','EN')) { if (!$maps[$lang].ContainsKey($key)) { $errors.Add('Missing key: ' + $lang + ' ' + $key) } }
        }
    }
    foreach ($key in $maps.JA.Keys) {
        if (!$maps.EN.ContainsKey($key)) { $errors.Add('EN missing: ' + $key); continue }
        $ja = @([regex]::Matches($maps.JA[$key], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
        $en = @([regex]::Matches($maps.EN[$key], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
        if (($ja -join '|') -cne ($en -join '|')) { $errors.Add('Placeholder mismatch: ' + $key) }
    }
    foreach ($key in $maps.EN.Keys) { if (!$maps.JA.ContainsKey($key)) { $errors.Add('JA missing: ' + $key) } }
    $lines.Add('- Required 8 x 6 keys, JA/EN key parity and numeric placeholder multisets checked.')
} catch { $errors.Add('Validation interrupted: ' + $_.Exception.Message) }
$status = if ($errors.Count) { 'FAIL' } else { 'INCOMPLETE: automated checks passed; language review outstanding' }
$output = @('# Batch 447b verification', '', ('Status: ' + $status), '') + @($lines) + @('', '## Findings', '')
if ($errors.Count) { $output += @($errors | ForEach-Object { '- ' + $_ }) } else { $output += '- No implemented check reported a failure.' }
$output += @('', '## Unverified', '', '- Simplified Chinese, complete excluded DLC vocabulary, and canonical names require contextual review; the Anomaly Latin spelling alone was checked.', '- Runtime integration, 0-DLC, 1.7.5037 and save compatibility were not tested.', '- Dedicated build: RimWorld 1.7.5041 rev1065, Core / World / Colony succeeded with no warning or error output.', '- Usage limits tool unavailable; usage observation missing.')
[System.IO.File]::WriteAllLines($report, $output, (New-Object System.Text.UTF8Encoding($false)))
if ($errors.Count) { throw ('Validation failed; see ' + $report) }
Write-Error ('Validation incomplete; language review outstanding: ' + $report)
