param([string]$InputDir = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261218-wave9\content-xml'), [string]$Report = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261218-wave9\448b-Verification.md'))
$ErrorActionPreference = 'Stop'
$issues = New-Object 'System.Collections.Generic.List[string]'
$lines = New-Object 'System.Collections.Generic.List[string]'
$docs = @{}
function Read-SafeXml([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader); return $doc } finally { $reader.Dispose() }
}
function Problem([string]$s) { $issues.Add($s) }
$names = @('Defs','DefInjected_EN','DefInjected_JA','Keyed_EN','Keyed_JA')
foreach ($name in $names) {
    $path = Join-Path $InputDir ('448a-SixSpecies16HairDefs_' + $name + '.xml')
    try { $docs[$name] = Read-SafeXml $path } catch { Problem ("XML $name : " + $_.Exception.Message) }
}
$found = @(Get-ChildItem -LiteralPath $InputDir -Filter '448a-SixSpecies16HairDefs_*.xml' -File)
if ($found.Count -ne 5) { Problem "Expected exactly five files; found $($found.Count)" }
foreach ($f in $found) { if ($f.Name -notin @($names | ForEach-Object { '448a-SixSpecies16HairDefs_' + $_ + '.xml' })) { try { $null = Read-SafeXml $f.FullName } catch { Problem "Unexpected XML invalid: $($f.Name)" }; Problem "Unexpected file: $($f.Name)" } }
$ids = @{}
if ($docs.ContainsKey('Defs')) {
    $d = $docs['Defs']; if ($d.DocumentElement.Name -ne 'Defs') { Problem 'Invalid Defs root' }
    $nodes = @($d.SelectNodes('/Defs/HairDef'))
    if ($nodes.Count -ne 16 -or $d.DocumentElement.ChildNodes.Count -ne 16) { Problem "Expected 16 HairDef elements; found $($nodes.Count)" }
    foreach ($node in $nodes) {
        foreach ($tag in @('defName','label','styleGender','texPath','styleTags')) { $elements = @($node.SelectNodes($tag)); if ($elements.Count -ne 1 -or [string]::IsNullOrWhiteSpace($elements[0].InnerText)) { Problem "Missing or repeated $tag in $($node.OuterXml)" } }
        $id = [string]$node.defName
        if ($ids.ContainsKey($id)) { Problem "Duplicate defName $id" }; $ids[$id] = $true
        if ($node.texPath -ne "Things/Pawn/Humanlike/Hairs/$id") { Problem "Incorrect texPath $id" }
        if (@($node.SelectNodes('styleTags/li')).Count -eq 0) { Problem "Empty styleTags $id" }
    }
    1..16 | ForEach-Object { $id = 'INH_Hair_H{0:D2}' -f $_; if (-not $ids.ContainsKey($id)) { Problem "Missing $id" } }
}
$maps = @{}
foreach ($name in @('DefInjected_EN','DefInjected_JA','Keyed_EN','Keyed_JA')) {
    $map = @{}; $maps[$name] = $map
    if (-not $docs.ContainsKey($name)) { continue }
    $root = $docs[$name].DocumentElement
    if ($root.Name -ne 'LanguageData') { Problem "Invalid root $name" }
    foreach ($element in $root.ChildNodes) { if ($element.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }; if ($map.ContainsKey($element.Name)) { Problem "Duplicate key $name $($element.Name)" }; $map[$element.Name] = $element.InnerText; if ([string]::IsNullOrWhiteSpace($element.InnerText)) { Problem "Empty key $name $($element.Name)" } }
    foreach ($id in $ids.Keys) { $key = if ($name.StartsWith('Keyed')) { $id + '_Label' } else { $id + '.label' }; if (-not $map.ContainsKey($key)) { Problem "Missing key $name $key" } }
    if ($map.Count -ne 16) { Problem "Expected 16 keys in $name; found $($map.Count)" }
}
foreach ($kind in @('DefInjected','Keyed')) {
    $en = $maps[$kind + '_EN']; $ja = $maps[$kind + '_JA']
    foreach ($key in $en.Keys) { if (-not $ja.ContainsKey($key)) { Problem "JA missing $kind $key"; continue }; $a = @([regex]::Matches($en[$key], '\{\d+\}') | ForEach-Object Value | Sort-Object); $b = @([regex]::Matches($ja[$key], '\{\d+\}') | ForEach-Object Value | Sort-Object); if (($a -join ',') -ne ($b -join ',')) { Problem "Placeholder mismatch $kind $key" } }
    foreach ($key in $ja.Keys) { if (-not $en.ContainsKey($key)) { Problem "EN missing $kind $key" } }
}
$modRoot = Join-Path $PSScriptRoot '..\Mods'
$existingCount = 0
foreach ($f in Get-ChildItem -LiteralPath $modRoot -Recurse -File -Filter '*.xml' | Where-Object { $_.FullName -match '[\\/]Defs[\\/]' }) {
    try { $doc = Read-SafeXml $f.FullName; $existingCount++; foreach ($n in $doc.SelectNodes('//defName')) { if ($ids.ContainsKey($n.InnerText)) { Problem "Existing Def collision $($n.InnerText): $($f.FullName)" } } } catch { Problem "Existing Def XML unreadable $($f.FullName): $($_.Exception.Message)" }
}
$patterns = @('Anomaly','異常体','異常現象','异常','异常体','星冢','铁树','白冠国','潮环','空标','继承圈','还原群')
foreach ($f in $found) { $text = [System.IO.File]::ReadAllText($f.FullName); foreach ($p in $patterns) { if ($text.IndexOf($p, [StringComparison]::OrdinalIgnoreCase) -ge 0) { Problem "Forbidden term '$p' in $($f.Name)" } } }
$jp = @('星墓','星墓','鉄樹','鉄樹','炉','炉','白冠','白冠','潮環','潮環','空標','空標','継承圏','継承圏','継承圏','継承圏')
$english = @('Starmound','Starmound','Irontree','Irontree','Forge','Forge','Whitecrown','Whitecrown','Tidering','Tidering','Skymark','Skymark','Inheritance Sphere','Inheritance Sphere','Inheritance Sphere','Inheritance Sphere')
1..16 | ForEach-Object { $i = $_ - 1; $id = 'INH_Hair_H{0:D2}' -f $_; foreach ($kind in @('DefInjected','Keyed')) { $key = if ($kind -eq 'Keyed') { $id + '_Label' } else { $id + '.label' }; if ($maps[$kind+'_JA'].ContainsKey($key) -and -not $maps[$kind+'_JA'][$key].StartsWith($jp[$i])) { Problem "Canonical JA mismatch $key" }; if ($maps[$kind+'_EN'].ContainsKey($key) -and -not $maps[$kind+'_EN'][$key].StartsWith($english[$i])) { Problem "Canonical EN mismatch $key" } } }
$lines.Add('# Batch 448b verification')
$lines.Add('')
$lines.Add("Candidate files: $($found.Count); HairDef: $($ids.Count); existing Mods Def XML scanned: $existingCount.")
$lines.Add('Parser: System.Xml, DTD prohibited, XmlResolver null. JA/EN keys and numbered placeholder multisets compared; expected 16 IDs and localization keys checked.')
$lines.Add('Simplified Chinese and excluded-DLC checks use a finite prohibited-term list; they cannot prove absence of every possible Chinese expression or DLC synonym. Canonical prefix checks cover the 16 expected hair names. Runtime loading and texture availability are not tested.')
foreach ($f in $found) { $lines.Add(('- SHA256 {0} {1}' -f (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash, $f.Name)) }
if ($issues.Count -eq 0) { $lines.Add('Result: automated checks PASS; language coverage limitations above remain.') } else { $lines.Add("Result: FAIL ($($issues.Count) findings)"); foreach ($issue in $issues) { $lines.Add('- ' + $issue) } }
[System.IO.File]::WriteAllLines([System.IO.Path]::GetFullPath($Report), $lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($issues.Count -gt 0) { exit 1 }
