$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$dir = Join-Path $root 'work\codex-sprint-20261218-wave9\content-xml'
$output = Join-Path $root 'work\codex-sprint-20261218-wave9\444b-Verification.md'
$issues = New-Object 'System.Collections.Generic.List[string]'
$details = New-Object 'System.Collections.Generic.List[string]'
function Read-Strict([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader); return ,$doc } finally { $reader.Dispose() }
}
function Add-Issue([string]$message) { $script:issues.Add($message) }
function Get-Keys($doc, $language) {
    $map = @{}
    if ($doc.DocumentElement.Name -cne 'LanguageData') { Add-Issue "$language invalid root" }
    foreach ($node in $doc.DocumentElement.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        if ($map.ContainsKey($node.Name)) { Add-Issue "$language duplicate key $($node.Name)" }
        if ([string]::IsNullOrWhiteSpace($node.InnerText) -or $node.SelectNodes('./*').Count -gt 0) { Add-Issue "$language empty or nested key $($node.Name)" }
        $map[$node.Name] = $node.InnerText
    }
    return ,$map
}
try {
    $files = @('Defs','Keyed_JA','Keyed_EN') | ForEach-Object { Join-Path $dir "444a-ReductionSwarmEvents_$_.xml" }
    $docs = @(); foreach ($f in $files) { $docs += Read-Strict $f }
    $details.Add('System.Xml: 3 candidate files parsed; DTD prohibited and resolver null.')
    $def = $docs[0]; if ($def.DocumentElement.Name -cne 'Defs') { Add-Issue 'Invalid Defs root' }
    $names = @{}; $expected = @{'INH_ReductionCampaignThreatLetter'='ThreatBig'; 'INH_ReductionCampaignLiberationLetter'='PositiveEvent'}
    foreach ($n in $def.DocumentElement.ChildNodes) {
        if ($n.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        $dn = @($n.SelectNodes('./defName'))
        if ($n.Name -cne 'LetterDef' -or $dn.Count -ne 1 -or [string]::IsNullOrWhiteSpace($dn[0].InnerText)) { Add-Issue 'Invalid LetterDef or missing defName'; continue }
        $name = $dn[0].InnerText
        if ($names.ContainsKey($name)) { Add-Issue "Duplicate defName: $name" }
        $names[$name] = $true
        if (!$expected.ContainsKey($name) -or $n.GetAttribute('ParentName') -cne $expected[$name]) { Add-Issue "Unexpected def or parent: $name" }
    }
    foreach ($name in $expected.Keys) { if (!$names.ContainsKey($name)) { Add-Issue "Missing defName: $name" } }
    $scanned = 0
    foreach ($f in Get-ChildItem (Join-Path $root 'Mods') -Recurse -File -Filter '*.xml') {
        if ($f.FullName -notmatch '[\\/]Defs[\\/]') { continue }
        try { $d = Read-Strict $f.FullName } catch { Add-Issue "Existing XML parse failed: $($f.FullName): $_"; continue }
        $scanned++
        foreach ($n in $d.SelectNodes('/Defs/*/defName')) { if ($names.ContainsKey($n.InnerText)) { Add-Issue "Def collision: $($n.InnerText), $($f.FullName)" } }
    }
    $ja = Get-Keys $docs[1] 'JA'; $en = Get-Keys $docs[2] 'EN'
    foreach ($k in $ja.Keys) {
        if (!$en.ContainsKey($k)) { Add-Issue "EN missing: $k"; continue }
        $a = @([regex]::Matches($ja[$k], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
        $b = @([regex]::Matches($en[$k], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
        if (($a -join ',') -cne ($b -join ',')) { Add-Issue "Placeholder mismatch: $k" }
    }
    foreach ($k in $en.Keys) { if (!$ja.ContainsKey($k)) { Add-Issue "JA missing: $k" } }
    if ($ja.Count -ne 60 -or $en.Count -ne 60) { Add-Issue 'Expected 60 keys per language' }
    foreach ($f in $files) {
        $raw = [IO.File]::ReadAllText($f)
        if ($raw -match '(?i)anomaly|異常体|異常存在|アノマリー') { Add-Issue "Excluded DLC marker: $f" }
        if ($raw -match '[还团战线号庆敌围压进击卫队现险报]') { Add-Issue "Simplified Chinese marker: $f" }
        if ($raw -match '還元スウォーム|還元群れ|継承球|星塚|鉄木|白い冠|潮の輪|空の標') { Add-Issue "Noncanonical name marker: $f" }
        $details.Add("SHA256 $((Get-FileHash -Algorithm SHA256 $f).Hash) $([IO.Path]::GetFileName($f))")
    }
    $details.Add("Candidate defs: $($names.Count); existing Mods/Defs XML scanned: $scanned; JA keys: $($ja.Count); EN keys: $($en.Count).")
    $details.Add('Placeholder comparison uses sorted occurrence multisets.')
} catch { Add-Issue "Validation aborted: $_" }
$report = @('# Batch 444b verification', '', "Result: $(if ($issues.Count -eq 0) { 'Automated checks pass; linguistic review pending' } else { 'FAIL' })", '') + @($details) + @('', 'Findings:')
if ($issues.Count -eq 0) { $report += '- No automated findings.' } else { $report += @($issues | ForEach-Object { "- $_" }) }
$report += @('', 'Simplified Chinese, excluded DLC and noncanonical-name checks use explicit marker lists, which are not exhaustive. Manual linguistic and semantic review is required.', 'Runtime loading, zero-DLC execution, version compatibility and Tier 1 review were not tested.', 'Usage limits tool unavailable; start/end measurements missing.')
[IO.File]::WriteAllLines($output, $report, (New-Object System.Text.UTF8Encoding($false)))
$report | Write-Output
if ($issues.Count -ne 0) { exit 1 }
