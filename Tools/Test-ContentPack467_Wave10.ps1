param([string]$InputDir = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261219-wave10\content-xml'))
$ErrorActionPreference = 'Stop'
function Read-Xml([string]$path, [string]$root) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader) } finally { $reader.Dispose() }
    if ($doc.DocumentElement.Name -cne $root) { throw "Unexpected root: $path" }
    if ($doc.OuterXml -match '(?i)anomaly|ludeon\.rimworld\.anomaly') { throw "Anomaly rejected: $path" }
    # Diagnostic subset of Chinese-specific characters, not a linguistic classifier.
    if ($doc.OuterXml -match '[\u4e2a\u4e3a\u4eec\u8fd9\u4eec\u8bf4\u8fd8\u8fdb\u8fc7\u53d1\u56fd\u4e1c\u4e66\u4e70\u4e91\u95e8\u9f99\u9a6c\u9e1f\u9c7c\u89c1\u8bf7\u8c22\u8ba9\u8fdc\u8f66\u98ce\u7535\u5382\u5385\u5386\u5f00\u5e7f\u65e0\u65f6\u6c49\u7b80\u4f53\u4f1a\u5bf9\u5b66\u5b9e\u5b9d\u5e94\u5e26\u4e13\u4e1a]') { throw "Simplified-only character detected: $path" }
    return $doc
}
$cultures = @('starmound','irontree','forge','whitecrown','tidering','skymark')
$docs = @{}
foreach ($kind in @('Defs','Keyed_JA','Keyed_EN')) {
    $root = if ($kind -eq 'Defs') { 'Defs' } else { 'LanguageData' }
    $docs[$kind] = Read-Xml (Join-Path $InputDir ("467a-TwentyFourLandmarks_$kind.xml")) $root
}
$expected = @{}; $cities = @{}
foreach ($c in $cultures) { foreach ($l in 1..4) { $cities["$c/$l"] = $false; foreach ($s in @('Landmark','Specialty','Lore')) { $expected["INH_445a_${c}_L${l}_$s"] = $true } } }
foreach ($lang in @('Keyed_JA','Keyed_EN')) {
    $seen = @{}
    foreach ($node in $docs[$lang].DocumentElement.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        if ($seen.ContainsKey($node.Name) -or -not $expected.ContainsKey($node.Name) -or $node.HasAttributes -or $node.ChildNodes.Count -ne 1 -or $node.FirstChild.NodeType -ne [System.Xml.XmlNodeType]::Text -or [string]::IsNullOrWhiteSpace($node.InnerText)) { throw "Invalid or duplicate $lang key: $($node.Name)" }
        $seen[$node.Name] = $true
    }
    if ($seen.Count -ne 72) { throw "$lang count $($seen.Count), expected 72" }
}
$names = @{}; $generation = @{}; $count = 0
foreach ($node in $docs.Defs.DocumentElement.ChildNodes) {
    if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
    if ($node.Name -cne 'Inheritance.World.CityLandmarkDef' -or $node.HasAttributes) { throw 'Unexpected Def type or attributes' }
    $fields = @{}; foreach ($field in $node.ChildNodes) { if ($field.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }; if ($fields.ContainsKey($field.Name) -or $field.HasAttributes -or $field.ChildNodes.Count -ne 1 -or $field.FirstChild.NodeType -ne [System.Xml.XmlNodeType]::Text -or [string]::IsNullOrWhiteSpace($field.InnerText)) { throw "Invalid field $($field.Name)" }; $fields[$field.Name] = $field.InnerText }
    $required = @('defName','label','description','cityGenerationKey','culture','initialLevel','landmarkKey','specialtyKey','loreKey')
    if ($fields.Count -ne $required.Count) { throw 'Unexpected field count' }; foreach ($f in $required) { if (-not $fields.ContainsKey($f)) { throw "Missing field $f" } }
    $c = $fields.culture; $l = $fields.initialLevel; $city = "$c/$l"
    if (-not $cities.ContainsKey($city) -or $cities[$city]) { throw "Invalid or duplicate city $city" }; $cities[$city] = $true
    if ($fields.defName -cne "INH_CityLandmark_${c}_L$l" -or $fields.cityGenerationKey -cne "p03:v1:city:${c}:l$l") { throw "Invalid city mapping $city" }
    if ($names.ContainsKey($fields.defName) -or $generation.ContainsKey($fields.cityGenerationKey)) { throw 'Duplicate Def or generation key' }; $names[$fields.defName] = $true; $generation[$fields.cityGenerationKey] = $true
    foreach ($pair in @(@('landmarkKey','Landmark'),@('specialtyKey','Specialty'),@('loreKey','Lore'))) { if ($fields[$pair[0]] -cne "INH_445a_${c}_L${l}_$($pair[1])") { throw "Invalid translation key $city" } }
    if ($fields.label -cne $docs.Keyed_EN.DocumentElement.SelectSingleNode($fields.landmarkKey).InnerText -or $fields.description -cne $docs.Keyed_EN.DocumentElement.SelectSingleNode($fields.loreKey).InnerText) { throw "English fallback mismatch $city" }
    $count++
}
if ($count -ne 24) { throw "Def count $count, expected 24" }
Write-Output 'PASS: 24 cities; 24 Defs; 72 JA keys; 72 EN keys; no duplicate identifiers; DTD prohibited; Anomaly rejected.'
