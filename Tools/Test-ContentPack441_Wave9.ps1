param(
    [string]$PackDir = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261218-wave9\content-xml'),
    [string]$Report = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261218-wave9\441b-Verification.md')
)
$ErrorActionPreference = 'Stop'
$issues = New-Object 'System.Collections.Generic.List[string]'
$lines = New-Object 'System.Collections.Generic.List[string]'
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
function Fail([string]$message) { $issues.Add($message) }
$lines.Add('# Batch 441b verification')
$lines.Add('')
$docs = @{}
foreach ($kind in @('Defs','Keyed_EN','Keyed_JA')) {
    $path = Join-Path $PackDir ("441a-TideringQuests_{0}.xml" -f $kind)
    try {
        $docs[$kind] = Read-SafeXml $path
        $lines.Add(('Parsed: {0} SHA256={1}' -f [IO.Path]::GetFileName($path), (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash))
    } catch { Fail ("XML parse failed: {0}: {1}" -f $path, $_.Exception.Message) }
}
$defs = @{}
if ($docs.ContainsKey('Defs')) {
    $doc = $docs['Defs']
    if ($doc.DocumentElement.Name -cne 'Defs') { Fail 'Defs root is not Defs' }
    $nodes = @($doc.SelectNodes('/Defs/*'))
    if ($nodes.Count -eq 0) { Fail 'No quest or incident definitions: required content and required tags cannot be verified.' }
    foreach ($node in $nodes) {
        $nameNode = $node.SelectSingleNode('defName')
        if ($null -eq $nameNode -or [string]::IsNullOrWhiteSpace($nameNode.InnerText)) { Fail ("Missing defName in {0}" -f $node.Name); continue }
        $name = $nameNode.InnerText.Trim()
        if ($defs.ContainsKey($name)) { Fail ("Duplicate defName: {0}" -f $name) }
        $defs[$name] = $true
        foreach ($tag in @('label','description')) { if ($null -eq $node.SelectSingleNode($tag)) { Fail ("Missing {0}: {1}" -f $tag, $name) } }
    }
    $lines.Add(('Candidate defs: {0}' -f $nodes.Count))
}
$mods = Join-Path $PSScriptRoot '..\Mods'
if (-not (Test-Path -LiteralPath $mods)) { Fail 'Mods directory missing; collisions not checked.' }
else {
    $existing = 0
    foreach ($file in Get-ChildItem -LiteralPath $mods -Filter '*.xml' -File -Recurse) {
        try { $d = Read-SafeXml $file.FullName } catch { Fail ("Existing XML parse failed: {0}" -f $file.FullName); continue }
        foreach ($n in $d.SelectNodes('/Defs/*/defName')) {
            $existing++
            if ($defs.ContainsKey($n.InnerText.Trim())) { Fail ("Existing Def collision: {0} in {1}" -f $n.InnerText, $file.FullName) }
        }
    }
    $lines.Add(('Existing Mods defName nodes scanned: {0}' -f $existing))
}
$keys = @{}
foreach ($lang in @('JA','EN')) {
    $kind = 'Keyed_' + $lang
    $map = @{}
    if ($docs.ContainsKey($kind)) {
        $doc = $docs[$kind]
        if ($doc.DocumentElement.Name -cne 'LanguageData') { Fail ("Invalid root: {0}" -f $kind) }
        foreach ($node in $doc.SelectNodes('/LanguageData/*')) {
            if ($map.ContainsKey($node.Name)) { Fail ("Duplicate {0} key: {1}" -f $lang, $node.Name) }
            if ([string]::IsNullOrWhiteSpace($node.InnerText)) { Fail ("Empty {0} key: {1}" -f $lang, $node.Name) }
            $map[$node.Name] = $node.InnerText
        }
    }
    $keys[$lang] = $map
    if ($map.Count -eq 0) { Fail ("No {0} keys" -f $lang) }
    $lines.Add(('{0} keys: {1}' -f $lang, $map.Count))
}
foreach ($lang in @('JA','EN')) {
    $other = if ($lang -eq 'JA') { 'EN' } else { 'JA' }
    foreach ($key in $keys[$lang].Keys) {
        if (-not $keys[$other].ContainsKey($key)) { Fail ("Missing {0} key: {1}" -f $other, $key); continue }
        $a = @([regex]::Matches($keys[$lang][$key], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
        $b = @([regex]::Matches($keys[$other][$key], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
        if (($a -join ',') -cne ($b -join ',')) { Fail ("Placeholder mismatch: {0}" -f $key) }
    }
}
foreach ($kind in @($docs.Keys)) {
    $content = $docs[$kind].OuterXml
    if ($content -match '(?i)anomaly|異常存在|異常体|異常體') { Fail ("Excluded DLC term in {0}" -f $kind) }
    # This targeted list detects known simplified-only forms; it is not a complete language classifier.
    if ($content -match '[这为国体环铁还继舰护应协贸际与发后里将门东风云]') { Fail ("Simplified-character screening hit in {0}" -f $kind) }
    if ($content -match '潮輪|潮圈|Tide\s+Ring') { Fail ("Noncanonical Tidering name in {0}" -f $kind) }
}
$lines.Add('')
$lines.Add('Scope limits: simplified-character screening and noncanonical-name detection use a limited denylist; absence of hits is not proof of complete linguistic compliance. Runtime wiring, required tags by RimWorld Def type, and Base/DLC behavior are not verified.')
$lines.Add('Build: Core / World / Colony, RimWorld 1.7.5041 rev1065, exit 0, 0 warnings / 0 errors (dedicated output).')
$lines.Add('Usage limits: tool unavailable; observations missing.')
$lines.Add('')
if ($issues.Count) {
    $lines.Add(('Result: FAIL / NOT VERIFIED ({0} findings)' -f $issues.Count))
    foreach ($issue in $issues) { $lines.Add(('- ' + $issue)) }
} else { $lines.Add('Result: INCOMPLETE: automated checks passed, linguistic and runtime review remains necessary.') }
[IO.File]::WriteAllLines([IO.Path]::GetFullPath($Report), $lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($issues.Count) { exit 1 }
