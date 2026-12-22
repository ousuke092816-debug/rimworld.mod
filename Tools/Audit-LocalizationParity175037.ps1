[CmdletBinding()]
param(
    [string]$StageRoot,
    [string]$ReportPath
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
if (-not $StageRoot) { $StageRoot = Join-Path (Split-Path $PSScriptRoot -Parent) 'work\staging-mods-175036' }
if (-not $ReportPath) { $ReportPath = Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261214\LocalizationParity175037_AuditReport.md' }
$StageRoot = [IO.Path]::GetFullPath($StageRoot).TrimEnd('\','/')
if (-not (Test-Path -LiteralPath $StageRoot -PathType Container)) { throw "Stage directory does not exist: $StageRoot" }
$files = @(Get-ChildItem -LiteralPath $StageRoot -Recurse -File -Filter '*.xml' | Sort-Object FullName)
$defFiles = @($files | Where-Object { $_.FullName.Substring($StageRoot.Length) -match '[\\/]Defs[\\/]' })
$langFiles = @($files | Where-Object { $_.FullName.Substring($StageRoot.Length) -match '[\\/]Languages[\\/](Japanese|English)[\\/]' })
if ($defFiles.Count -eq 0 -or $langFiles.Count -eq 0) { throw 'No Defs or Japanese/English XML files found; refusing an empty audit.' }

function Relative([string]$path) { return $path.Substring($StageRoot.Length).TrimStart('\','/').Replace('\','/') }
function Cell([string]$s) { return $s.Replace('|','\|').Replace("`r",' ').Replace("`n",' ').Replace('`','\`') }
function Read-XmlFile([string]$path) {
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
function DefType([string]$name) {
    if ($name -eq 'AlienRace.ThingDef_AlienRace') { return 'ThingDef' }
    return $name
}
function Add-Line($builder, [string]$line) { [void]$builder.AppendLine($line) }
function Add-Table($builder, [string[]]$headers, $rows) {
    Add-Line $builder ('| ' + ($headers -join ' | ') + ' |')
    Add-Line $builder ('| ' + ((@($headers | ForEach-Object { '---' })) -join ' | ') + ' |')
    foreach ($row in $rows) { Add-Line $builder ('| ' + ((@($row | ForEach-Object { Cell ([string]$_) })) -join ' | ') + ' |') }
    Add-Line $builder ''
}

$defs = New-Object System.Collections.Hashtable ([StringComparer]::Ordinal)
$allDefs = New-Object System.Collections.Hashtable ([StringComparer]::Ordinal)
$defsByName = New-Object System.Collections.Hashtable ([StringComparer]::Ordinal)
$errors = New-Object 'System.Collections.Generic.List[object]'
$defsRows = New-Object 'System.Collections.Generic.List[object]'
foreach ($file in $defFiles) {
    try { $doc = Read-XmlFile $file.FullName } catch { $errors.Add(@((Relative $file.FullName), $_.Exception.Message)); continue }
    if ($null -eq $doc.DocumentElement -or $doc.DocumentElement.get_Name() -cne 'Defs') { $errors.Add(@((Relative $file.FullName), 'Expected Defs root')); continue }
    foreach ($node in $doc.DocumentElement.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        $nameNode = $node.SelectSingleNode('./defName')
        if ($null -eq $nameNode) { continue }
        $name = $nameNode.InnerText.Trim()
        $type = DefType $node.get_Name()
        $id = $type + '|' + $name
        $allDefs[$id] = $true
        if (-not $defsByName.ContainsKey($name)) { $defsByName[$name] = New-Object 'System.Collections.Generic.List[string]' }
        if (-not $defsByName[$name].Contains($type)) { $defsByName[$name].Add($type) }
        if (-not $name.StartsWith('INH_', [StringComparison]::Ordinal)) { continue }
        if (-not $defs.ContainsKey($id)) { $defs[$id] = New-Object 'System.Collections.Generic.List[string]' }
        $defs[$id].Add((Relative $file.FullName))
    }
}

$keys = @{ Japanese = (New-Object System.Collections.Hashtable ([StringComparer]::Ordinal)); English = (New-Object System.Collections.Hashtable ([StringComparer]::Ordinal)) }
$coverage = New-Object System.Collections.Hashtable ([StringComparer]::Ordinal)
$orphans = New-Object 'System.Collections.Generic.List[object]'
$typeMismatch = New-Object 'System.Collections.Generic.List[object]'; $external = New-Object 'System.Collections.Generic.List[object]'
$odd = New-Object 'System.Collections.Generic.List[object]'; $malformedKeys = New-Object 'System.Collections.Generic.List[object]'
$jaCount = 0; $enCount = 0; $injectedCount = 0
# This is deliberately a small set of simplified-only candidate characters, not a language classifier.
$simplifiedChars = -join @([char]0x4e1a,[char]0x4e1c,[char]0x4e24,[char]0x4e3a,[char]0x4e3d,[char]0x4e60,[char]0x4e66,[char]0x4e70,[char]0x4e91,[char]0x4ea7,[char]0x4eb2,[char]0x4ebf,[char]0x4ec5,[char]0x4ece,[char]0x4ed3,[char]0x4eea,[char]0x4ef7,[char]0x4f17,[char]0x4f18,[char]0x4f1a,[char]0x4f20,[char]0x4f24,[char]0x4f53,[char]0x4fa0,[char]0x4fa6,[char]0x4fa7,[char]0x4fe1,[char]0x4fdd,[char]0x4fee,[char]0x4e2a,[char]0x56fd,[char]0x5b66,[char]0x65e0,[char]0x65f6,[char]0x673a,[char]0x6765,[char]0x6c49,[char]0x6c49,[char]0x6c14,[char]0x7684,[char]0x7ecf,[char]0x7edf,[char]0x7f51,[char]0x8fd9,[char]0x8fdb,[char]0x8fd0,[char]0x8fde,[char]0x9009,[char]0x8f66,[char]0x8bed,[char]0x8bf4,[char]0x8bbe,[char]0x8bc1,[char]0x8d44,[char]0x8d44,[char]0x8d28,[char]0x8d2d,[char]0x95e8,[char]0x95ee,[char]0x95f4,[char]0x961f,[char]0x9645,[char]0x9646,[char]0x9879,[char]0x98ce,[char]0x9a6c,[char]0x9c7c,[char]0x9e1f)
# Exclude ordinary Japanese characters included in common Chinese; suspicious hits are candidates only.
foreach ($shared in @(0x4fe1,0x4fdd,0x4fee,0x7684,0x4f1a,0x4f53,0x4fa0,0x56fd,0x5b66,0x6765,0x673a)) {
    $simplifiedChars = $simplifiedChars.Replace([string][char]$shared,'')
}
$mojiPattern = ([string][char]0xfffd) + '|(?:' + ([string][char]0x7e3a) + '|' + ([string][char]0x7e5d) + '|' + ([string][char]0x8b4e) + '){2,}|(?:' + ([string][char]0x00c3) + '|' + ([string][char]0x00c2) + ')[\u0080-\u00bf]'
foreach ($file in $langFiles) {
    $rel = Relative $file.FullName
    [void]($rel -match '(?:^|/)Languages/(Japanese|English)/(.+)$'); $lang = $Matches[1]; $subpath = $Matches[2]
    if ($lang -eq 'Japanese') { $jaCount++ } else { $enCount++ }
    try { $doc = Read-XmlFile $file.FullName } catch { $errors.Add(@($rel, $_.Exception.Message)); continue }
    if ($null -eq $doc.DocumentElement -or $doc.DocumentElement.get_Name() -cne 'LanguageData') { $errors.Add(@($rel, 'Expected LanguageData root')); continue }
    $isInjected = $subpath -match '^DefInjected/([^/]+)/'
    $type = if ($isInjected) { $Matches[1] } else { '' }
    $kind = if ($isInjected) { 'DefInjected/' + $type } else { ($subpath -split '/')[0] }
    foreach ($node in $doc.DocumentElement.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        $key = $node.get_Name(); $keyId = $kind + '|' + $key
        if (-not $keys[$lang].ContainsKey($keyId)) { $keys[$lang][$keyId] = New-Object 'System.Collections.Generic.List[string]' }
        $keys[$lang][$keyId].Add($rel)
        $value = $node.InnerText
        $reasons = New-Object 'System.Collections.Generic.List[string]'
        if ($lang -eq 'Japanese') {
            $hits = @($value.ToCharArray() | Where-Object { $simplifiedChars.Contains([string]$_) } | Select-Object -Unique)
            if ($hits.Count -gt 0) { $reasons.Add('simplified candidates: ' + (-join $hits)) }
        }
        if ($value -match $mojiPattern) { $reasons.Add('mojibake candidate') }
        if ($reasons.Count -gt 0) {
            $excerpt = $value -replace '\s+', ' '
            if ($excerpt.Length -gt 140) { $excerpt = $excerpt.Substring(0,140) + '...' }
            $odd.Add(@($lang, $rel, $key, ($reasons -join '; '), $excerpt))
        }
        if (-not $isInjected) { continue }
        $injectedCount++
        $dot = $key.IndexOf('.')
        if ($dot -le 0 -or $dot -eq $key.Length - 1) { $malformedKeys.Add(@($lang,$rel,$type,$key)); continue }
        $name = $key.Substring(0,$dot); $id = $type + '|' + $name
        if ($allDefs.ContainsKey($id)) {
            if ($lang -eq 'Japanese' -and $defs.ContainsKey($id)) { $coverage[$id] = $true }
        } elseif ($defsByName.ContainsKey($name)) {
            $typeMismatch.Add(@($lang,$rel,$type,$key,($defsByName[$name] -join ', ')))
        } elseif ($name.StartsWith('INH_', [StringComparison]::Ordinal)) {
            $orphans.Add(@($lang,$rel,$type,$key))
        } else { $external.Add(@($lang,$rel,$type,$key)) }
    }
}
$uncovered = New-Object 'System.Collections.Generic.List[object]'; $covered = 0
foreach ($id in @($defs.Keys | Sort-Object)) {
    $parts = $id.Split('|'); $has = $coverage.ContainsKey($id)
    if ($has) { $covered++ } else { $uncovered.Add(@($parts[0],$parts[1],($defs[$id] -join '; '))) }
    $defsRows.Add(@($parts[0],$parts[1], $(if ($has) { 'yes' } else { 'no' }), ($defs[$id] -join '; ')))
}
$onlyJa = New-Object 'System.Collections.Generic.List[object]'; $onlyEn = New-Object 'System.Collections.Generic.List[object]'
foreach ($key in @($keys.Japanese.Keys | Sort-Object)) { if (-not $keys.English.ContainsKey($key)) { $onlyJa.Add(@($key,($keys.Japanese[$key] -join '; '))) } }
foreach ($key in @($keys.English.Keys | Sort-Object)) { if (-not $keys.Japanese.ContainsKey($key)) { $onlyEn.Add(@($key,($keys.English[$key] -join '; '))) } }
$duplicates = New-Object 'System.Collections.Generic.List[object]'
foreach ($lang in @('Japanese','English')) { foreach ($key in @($keys[$lang].Keys | Sort-Object)) { if ($keys[$lang][$key].Count -gt 1) { $duplicates.Add(@($lang,$key,($keys[$lang][$key] -join '; '))) } } }
$ratio = if ($defs.Count -eq 0) { 'N/A' } else { '{0:N2}%' -f (100.0 * $covered / $defs.Count) }
$report = New-Object System.Text.StringBuilder
Add-Line $report '# Localization parity audit 175037'
Add-Line $report ''
Add-Line $report ('Generated UTC: ' + [DateTime]::UtcNow.ToString('yyyy-MM-dd HH:mm:ss') + 'Z')
Add-Line $report ('Stage: `' + $StageRoot + '`')
Add-Line $report ''
Add-Line $report '## Scope and interpretation'
Add-Line $report ''
Add-Line $report 'All XML under any Defs directory and any Languages/Japanese or Languages/English directory, including Compat, is scanned recursively. XML is parsed with System.Xml and DTDs are prohibited. This is a static inventory across all modules and optional content, not a runtime load-order or DLC configuration test.'
Add-Line $report 'Coverage counts unique (Def type, INH_ defName) pairs, including optional and custom types; at least one matching Japanese DefInjected key counts as covered. It does not establish that all fields are translated or that a key targets a valid field. Repeated definitions of the same pair count once. AlienRace.ThingDef_AlienRace is mapped to ThingDef; other types retain their XML names. Unusual type names are included as written and require manual verification.'
Add-Line $report 'The first segment of a DefInjected key is its defName. An INH_ name absent from every scanned Def is listed as a stage orphan candidate; a known name under another type is a type mismatch. Non-INH_ names absent from the stage are unresolved external references, not proven orphans. External game/mod Defs, generated Defs, patches, inheritance, field paths and actual activation are not resolved.'
Add-Line $report 'Language parity compares exact category/type and key names globally, without matching file names or load conditions. Missing or extra keys are review leads, not necessarily defects. Character and mojibake detection uses a limited heuristic; all hits require review, and clean output does not prove clean text.'
Add-Line $report ''
Add-Line $report '## Summary'
Add-Line $report ''
Add-Table $report @('Metric','Value') @(@('Defs XML files',$defFiles.Count),@('Japanese XML files',$jaCount),@('English XML files',$enCount),@('Unique INH_ type/name pairs',$defs.Count),@('Japanese DefInjected coverage',("$covered / $($defs.Count) ($ratio)")),@('Uncovered Def pairs',$uncovered.Count),@('DefInjected entries scanned',$injectedCount),@('Stage orphan candidate entries',$orphans.Count),@('Type mismatch entries',$typeMismatch.Count),@('Unresolved external reference entries',$external.Count),@('Malformed DefInjected keys',$malformedKeys.Count),@('Japanese-only unique keys',$onlyJa.Count),@('English-only unique keys',$onlyEn.Count),@('Duplicate language/category/key groups',$duplicates.Count),@('Text candidate entries',$odd.Count),@('XML/root errors',$errors.Count))
if ($errors.Count -gt 0) { Add-Line $report '**INCOMPLETE: XML or root errors occurred; coverage and reference results are not complete.**'; Add-Line $report '' }
foreach ($section in @(
    @('Uncovered INH_ Def pairs',@('Type','defName','Source files'),$uncovered),
    @('Stage orphan candidate DefInjected entries',@('Language','Source file','Type','Key'),$orphans),
    @('DefInjected type mismatch entries',@('Language','Source file','Translation type','Key','Defined type(s)'),$typeMismatch),
    @('Unresolved external DefInjected references',@('Language','Source file','Type','Key'),$external),
    @('Malformed DefInjected keys',@('Language','Source file','Type','Key'),$malformedKeys),
    @('Japanese-only keys',@('Category and key','Source files'),$onlyJa),
    @('English-only keys',@('Category and key','Source files'),$onlyEn),
    @('Duplicate language keys',@('Language','Category and key','Source files'),$duplicates),
    @('Simplified character and mojibake candidates',@('Language','Source file','Key','Reason','Excerpt'),$odd),
    @('XML and root errors',@('Source file','Error'),$errors),
    @('Complete INH_ Def coverage inventory',@('Type','defName','Japanese key present','Source files'),$defsRows)
)) {
    Add-Line $report ('## ' + $section[0]); Add-Line $report ''
    if ($section[2].Count -eq 0) { Add-Line $report 'None.'; Add-Line $report '' } else { Add-Table $report $section[1] $section[2] }
}
$outDir = Split-Path -Parent ([IO.Path]::GetFullPath($ReportPath))
[void][IO.Directory]::CreateDirectory($outDir)
[IO.File]::WriteAllText([IO.Path]::GetFullPath($ReportPath), $report.ToString(), (New-Object System.Text.UTF8Encoding($false)))
Write-Output ("Report: {0}; coverage {1}/{2} ({3}); orphan candidates {4}; type mismatches {5}; text candidates {6}; XML errors {7}" -f $ReportPath,$covered,$defs.Count,$ratio,$orphans.Count,$typeMismatch.Count,$odd.Count,$errors.Count)
if ($errors.Count -gt 0 -or $defs.Count -eq 0) { exit 1 }
