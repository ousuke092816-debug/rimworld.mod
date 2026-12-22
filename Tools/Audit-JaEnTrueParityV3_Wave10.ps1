param([string[]]$Dlc = @('Royalty','Ideology','Biotech','Odyssey'))
$ErrorActionPreference = 'Stop'
foreach ($d in $Dlc) { if ($d -notin @('Royalty','Ideology','Biotech','Odyssey')) { throw "Unsupported DLC: $d" } }
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261219-wave10\patches'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$records = @{}
$count = 0
foreach ($tree in @('Mods','work\staging-mods-175036')) {
    $base = Join-Path $root $tree
    foreach ($file in Get-ChildItem -LiteralPath $base -Recurse -File -Filter '*.xml') {
        $rel = $file.FullName.Substring($base.Length + 1)
        if ($rel -notmatch '^(.*?)\\Languages\\(Japanese|English)\\Keyed\\.+\.xml$') { continue }
        $scope = $Matches[1]; $lang = $Matches[2]
        if ($scope -match '(?i)(^|\\)Anomaly(\\|$)') { throw "Excluded DLC input: $($file.FullName)" }
        $settings = New-Object System.Xml.XmlReaderSettings
        $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
        $settings.XmlResolver = $null
        $reader = [System.Xml.XmlReader]::Create($file.FullName, $settings)
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        try { $doc.Load($reader) } finally { $reader.Dispose() }
        if ($doc.DocumentElement.Name -ne 'LanguageData') { throw "Unexpected root: $($file.FullName)" }
        $count++
        foreach ($node in $doc.DocumentElement.ChildNodes) {
            if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            $id = "$tree|$scope|$($node.Name)"
            if (-not $records.ContainsKey($id)) { $records[$id] = @{ English = @(); Japanese = @() } }
            $records[$id][$lang] += [pscustomobject]@{ Value=$node.InnerText; Path=$rel }
        }
    }
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# JA/EN Keyed parity v3 — 472a')
$lines.Add('')
$lines.Add("Keyed XML files: $count. Scope: each tree and mod separately. Def and DefInjected are excluded; normal Def fields are not Keyed keys.")
$lines.Add('')
$lines.Add('## One-sided Keyed entries')
$missing = 0
foreach ($id in ($records.Keys | Sort-Object)) {
    $r = $records[$id]
    if (($r.English.Count -eq 0) -eq ($r.Japanese.Count -eq 0)) { continue }
    $missing++
    $present = if ($r.English.Count) { 'English' } else { 'Japanese' }
    foreach ($entry in $r[$present]) { $lines.Add("- $id | present=$present | $($entry.Path) | $($entry.Value -replace '[\r\n]+',' ')") }
}
$lines.Add('')
$lines.Add("One-sided entries: $missing. Values require translation and destination-specific review; the audit does not invent translations.")
$lines.Add('Source Translate calls and dynamic keys are not resolved by this scan; this is an XML parity inventory only.')
[System.IO.File]::WriteAllLines((Join-Path $out '472a-JaEnParityV3Report.md'), $lines, (New-Object System.Text.UTF8Encoding($false)))
Write-Output "Keyed XML=$count one-sided=$missing"
