$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$dir = Join-Path $root 'work\codex-sprint-20261218-wave9\content-xml'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\445b-Verification.md'
$issues = New-Object System.Collections.Generic.List[string]
$lines = New-Object System.Collections.Generic.List[string]
function Read-SafeXml([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader); return $doc } finally { $reader.Dispose() }
}
function Add-Issue([string]$message) { $script:issues.Add($message) }
$files = @(Get-ChildItem -LiteralPath $dir -Filter '445a-TwentyFourLandmarks_*.xml' -File)
$docs = @{}
foreach ($file in $files) {
    try { $docs[$file.Name] = Read-SafeXml $file.FullName } catch { Add-Issue ("XML parse: " + $file.Name + ': ' + $_.Exception.Message) }
}
$lines.Add("Candidate XML files: $($files.Count); parsed: $($docs.Count). DTD prohibited; XmlResolver null.")
$expectedFiles = @('445a-TwentyFourLandmarks_Keyed_JA.xml','445a-TwentyFourLandmarks_Keyed_EN.xml')
foreach ($name in $expectedFiles) { if (-not $docs.ContainsKey($name)) { Add-Issue "Missing or invalid: $name" } }
$defDocs = @($docs.Keys | Where-Object { $docs[$_].DocumentElement.Name -eq 'Defs' })
if ($defDocs.Count -eq 0) { Add-Issue 'Required Def XML missing; defName uniqueness, existing Def collision, and Def required tags cannot be verified.' }
$maps = @{}
foreach ($lang in @('JA','EN')) {
    $name = "445a-TwentyFourLandmarks_Keyed_$lang.xml"
    $map = @{}
    if ($docs.ContainsKey($name)) {
        $doc = $docs[$name]
        if ($doc.DocumentElement.Name -ne 'LanguageData') { Add-Issue "$name root is not LanguageData" }
        foreach ($node in $doc.DocumentElement.ChildNodes) {
            if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            if ($map.ContainsKey($node.Name)) { Add-Issue "$name duplicate key: $($node.Name)" }
            $map[$node.Name] = $node.InnerText
            if ([string]::IsNullOrWhiteSpace($node.InnerText)) { Add-Issue "$name empty key: $($node.Name)" }
            if ($node.SelectNodes('*').Count -gt 0) { Add-Issue "$name nested key: $($node.Name)" }
        }
    }
    $maps[$lang] = $map
    $lines.Add("$lang keys: $($map.Count).")
}
foreach ($culture in @('starmound','irontree','forge','whitecrown','tidering','skymark')) {
    foreach ($level in 1..4) { foreach ($kind in @('Landmark','Specialty','Lore')) {
        $key = "INH_445a_${culture}_L${level}_$kind"
        foreach ($lang in @('JA','EN')) { if (-not $maps[$lang].ContainsKey($key)) { Add-Issue "Missing $lang key: $key" } }
    } }
}
foreach ($key in $maps.JA.Keys) {
    if (-not $maps.EN.ContainsKey($key)) { Add-Issue "EN missing key: $key"; continue }
    $ja = @([regex]::Matches($maps.JA[$key], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
    $en = @([regex]::Matches($maps.EN[$key], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object)
    if (($ja -join '|') -cne ($en -join '|')) { Add-Issue "Placeholder mismatch: $key" }
}
foreach ($key in $maps.EN.Keys) { if (-not $maps.JA.ContainsKey($key)) { Add-Issue "JA missing key: $key" } }
foreach ($file in $files) {
    $content = [System.IO.File]::ReadAllText($file.FullName)
    if ($content -match '(?i)anomaly|アノマリー|異常体') { Add-Issue "Excluded DLC term: $($file.Name)" }
    if ($content -match '[这们国门风云龙简体传说产艺记录]') { Add-Issue "Simplified-character screening hit: $($file.Name)" }
}
$lines.Add('Screening is limited to an explicit sample of simplified characters and excluded DLC terms; absence is not proof of complete language or terminology compliance.')
$lines.Add('Canonical names and translation quality require source-based human review; not certified by this script.')
$lines.Add('Build: separately run Build-1.7.ps1 -WithWorld -WithColony, output work/build-codex-w9/b-445b: exit 0, no warning or error output, RimWorld 1.7.5041 rev1065.')
$lines.Add('Base-game execution, 1.7.5037 compatibility, and in-game display were not tested.')
$lines.Insert(0, '# Batch 445b verification')
$lines.Add('')
$lines.Add("Overall: $(if ($issues.Count -eq 0) { 'INCOMPLETE (manual checks pending)' } else { 'FAIL / INCOMPLETE' }); findings: $($issues.Count).")
foreach ($item in $issues) { $lines.Add("- $item") }
[System.IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($issues.Count -gt 0) { exit 1 }
exit 2
