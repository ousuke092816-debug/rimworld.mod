$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$work = Join-Path $root 'work\codex-terra-wave15'
$summary = Join-Path $work '694a-Wave15ContentMasterSummary.md'
$errors = New-Object 'System.Collections.Generic.List[string]'
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 15 content master verification')
$lines.Add('')
function Read-ContentXml([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $doc = New-Object System.Xml.XmlDocument
    $doc.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc.Load($reader) } finally { $reader.Dispose() }
    if ($doc.DocumentElement.Name -cne 'LanguageData') { throw 'Unexpected root' }
    $entries = @{}
    foreach ($node in $doc.DocumentElement.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        if ($entries.ContainsKey($node.Name)) { throw "Duplicate key: $($node.Name)" }
        if ($node.HasAttributes -or $node.SelectSingleNode('*') -or [string]::IsNullOrWhiteSpace($node.InnerText)) { throw "Invalid entry: $($node.Name)" }
        $entries[$node.Name] = $node.InnerText
    }
    $text = [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8)
    if ($text -match 'Anomaly|アノマリー') { throw 'Excluded content found' }
    return ,$entries
}
function Compare-Entries($a, $b, [string]$label) {
    if ($a.Count -ne $b.Count) { $errors.Add("${label}: key count differs") }
    foreach ($key in $a.Keys) {
        if (-not $b.ContainsKey($key)) { $errors.Add("${label}: missing key $key"); continue }
        $pa = @([regex]::Matches($a[$key], '\{[0-9]+(?:[^}]*)\}') | ForEach-Object { $_.Value } | Sort-Object)
        $pb = @([regex]::Matches($b[$key], '\{[0-9]+(?:[^}]*)\}') | ForEach-Object { $_.Value } | Sort-Object)
        if (($pa -join '|') -cne ($pb -join '|')) { $errors.Add("${label}: placeholder mismatch $key") }
    }
}
$specs = @(@('666',60),@('667',36),@('668',36),@('669',40),@('670',36),@('671',48),@('672',36),@('673',36))
$files = @(Get-ChildItem (Join-Path $work 'xml-packs\*.xml') -File)
if ($files.Count -ne 16) { $errors.Add("Expected 16 pack files, found $($files.Count)") }
foreach ($spec in $specs) {
    $maps = @{}
    foreach ($lang in @('EN','JA')) {
        $matches = @($files | Where-Object { $_.Name -like "$($spec[0])a-*_${lang}.xml" })
        if ($matches.Count -ne 1) { $errors.Add("$($spec[0]) $lang`: expected one file, found $($matches.Count)"); continue }
        try {
            $maps[$lang] = Read-ContentXml $matches[0].FullName
            if ($maps[$lang].Count -ne $spec[1]) { $errors.Add("$($matches[0].Name): expected $($spec[1]) entries, found $($maps[$lang].Count)") }
            $lines.Add(('- `{0}`: {1} entries; SHA-256 `{2}`' -f $matches[0].Name,$maps[$lang].Count,(Get-FileHash -LiteralPath $matches[0].FullName -Algorithm SHA256).Hash))
        } catch { $errors.Add("$($matches[0].Name): $($_.Exception.Message)") }
    }
    if ($maps.ContainsKey('EN') -and $maps.ContainsKey('JA')) { Compare-Entries $maps.EN $maps.JA $spec[0] }
}
$localeDir = Join-Path $root 'Docs\CommunityKit\Locales'
$localeFiles = @(Get-ChildItem (Join-Path $localeDir '*.xml') -File)
if ($localeFiles.Count -ne 4) { $errors.Add("Expected 4 locale files, found $($localeFiles.Count)") }
$localeMaps = @{}
foreach ($name in @('ChineseTraditional_Core100.xml','Korean_Core100.xml','German_Core100.xml','French_Core100.xml')) {
    $path = Join-Path $localeDir $name
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { $errors.Add("Missing locale: $name"); continue }
    try {
        $localeMaps[$name] = Read-ContentXml $path
        if ($localeMaps[$name].Count -ne 100) { $errors.Add("${name}: expected 100 entries, found $($localeMaps[$name].Count)") }
        $lines.Add(('- `{0}`: {1} entries; SHA-256 `{2}`' -f $name,$localeMaps[$name].Count,(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash))
    } catch { $errors.Add("${name}: $($_.Exception.Message)") }
}
$base = 'ChineseTraditional_Core100.xml'
if ($localeMaps.ContainsKey($base)) { foreach ($name in $localeMaps.Keys) { if ($name -ne $base) { Compare-Entries $localeMaps[$base] $localeMaps[$name] $name } } }
try {
    $env:W15_ROOT = $root
    $env:W15_REPORT = Join-Path $work ('694a-releasehub-' + [guid]::NewGuid().ToString('N') + '.md')
    $js = 'const fs=require("fs"),Module=require("module"),path=require("path");const f=path.join(process.env.W15_ROOT,"Tools/ReleaseHub/test-releasehub.js");let s=fs.readFileSync(f,"utf8");const old="path.join(root, ''work/codex-terra-wave15/688b-Verification.md'')";if(!s.includes(old))throw Error("report redirect anchor missing");s=s.replace(old,"process.env.W15_REPORT");const m=new Module(f);m.filename=f;m.paths=Module._nodeModulePaths(path.dirname(f));m._compile(s,f);'
    $runner = Join-Path $work ('694a-releasehub-runner-' + [guid]::NewGuid().ToString('N') + '.js')
    [IO.File]::WriteAllText($runner, $js, (New-Object Text.UTF8Encoding($false)))
    $result = & node $runner 2>&1
    $lines.Add('- ReleaseHub: ' + (($result | Out-String).Trim() -replace '[\r\n]+',' '))
    if ($LASTEXITCODE -ne 0) { $errors.Add("ReleaseHub exited $LASTEXITCODE") }
    $lines.Add(('- ReleaseHub isolated report: `{0}`' -f $env:W15_REPORT))
} catch { $errors.Add("ReleaseHub: $($_.Exception.Message)") }
$lines.Add('')
$lines.Add('Scope: secure System.Xml parsing, entry counts, duplicate keys, pairwise keys and numbered placeholders, excluded-content screening, and the existing ReleaseHub test. Translation quality, complete terminology and comprehensive character classification are not established by these checks.')
$lines.Add('Usage observations: unavailable; get_usage_limits tool not provided.')
$lines.Add('')
if ($errors.Count -eq 0) { $lines.Insert(2, '**PASS**') } else { $lines.Insert(2, '**FAIL**'); $lines.Add('## Failures'); foreach ($item in $errors) { $lines.Add('- ' + $item) } }
[IO.File]::WriteAllLines($summary, $lines, (New-Object Text.UTF8Encoding($false)))
if ($errors.Count -gt 0) { Write-Host "FAIL: $($errors.Count) failures; $summary"; exit 1 }
Write-Host "PASS: $summary"
