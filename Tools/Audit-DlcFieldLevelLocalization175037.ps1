param(
    [string]$StageRoot = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\staging-mods-175036'),
    [string]$ReportPath = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261214-wave2\DlcFieldLevelLocalization_Report.md'),
    [string[]]$ActiveMod = @()
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2

# This is a static inventory, not a reimplementation of the game loader.
$allowed = @('ludeon.rimworld.royalty', 'ludeon.rimworld.ideology', 'ludeon.rimworld.biotech', 'ludeon.rimworld.odyssey')
$optional = 'erdelf.humanoidalienraces'
foreach ($id in $ActiveMod) {
    if ($allowed -notcontains $id.ToLowerInvariant()) { throw "Unsupported active package: $id" }
}
if ($ActiveMod.Count -ne 0) { throw 'The standard report uses its own six fixed configurations; ActiveMod is only validated.' }

function Read-SafeXml([string]$Path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($Path, $settings)
    try {
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        $doc.Load($reader)
        return ,$doc
    } finally { $reader.Dispose() }
}
function Is-Active([string]$Id, [string[]]$Active) {
    $key = $Id.Trim().ToLowerInvariant()
    if (($allowed -notcontains $key) -and ($key -ne $optional)) { throw "Unsupported condition: $Id" }
    return ($Active -contains $key)
}
function Node-Enabled([System.Xml.XmlElement]$Node, [string[]]$Active) {
    foreach ($attribute in @('MayRequire', 'MayRequireAnyOf')) {
        if ($Node.HasAttribute($attribute)) {
            $items = @($Node.GetAttribute($attribute) -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
            if ($items.Count -eq 0) { throw "Empty $attribute" }
            $matched = 0
            foreach ($item in $items) { if (Is-Active $item $Active) { $matched++ } }
            if (($attribute -eq 'MayRequire' -and $matched -ne $items.Count) -or ($attribute -eq 'MayRequireAnyOf' -and $matched -eq 0)) { return $false }
        }
    }
    return $true
}
function Get-Folders([string]$ModRoot, [string[]]$Active) {
    $load = Join-Path $ModRoot 'LoadFolders.xml'
    if (-not (Test-Path -LiteralPath $load)) { return ,@($ModRoot) }
    $doc = Read-SafeXml $load
    $version = $doc.SelectSingleNode('/loadFolders/v1.7')
    if ($null -eq $version) { throw "No v1.7 load folder: $load" }
    $roots = New-Object 'System.Collections.Generic.List[string]'
    foreach ($li in $version.ChildNodes) {
        if ($li.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        if ($li.LocalName -ne 'li') { throw "Unsupported loadFolders element: $($li.LocalName)" }
        foreach ($attr in $li.Attributes) { if ($attr.Name -ne 'IfModActive') { throw "Unsupported loadFolders attribute: $($attr.Name)" } }
        if ($li.HasAttribute('IfModActive') -and -not (Is-Active $li.GetAttribute('IfModActive') $Active)) { continue }
        $relative = $li.InnerText.Trim()
        if ($relative -eq '/') { $path = $ModRoot } else {
            if ([IO.Path]::IsPathRooted($relative) -or $relative -match '(^|[/\\])\.\.([/\\]|$)') { throw "Unsafe folder: $relative" }
            $path = Join-Path $ModRoot $relative
        }
        if (-not (Test-Path -LiteralPath $path -PathType Container)) { throw "Missing load folder: $path" }
        $roots.Add($path)
    }
    return ,$roots.ToArray()
}
function Get-XmlFiles([string]$Dir) {
    if (Test-Path -LiteralPath $Dir -PathType Container) { return @(Get-ChildItem -LiteralPath $Dir -Filter '*.xml' -File -Recurse | Sort-Object FullName) }
    return @()
}
function Collect-Fields([System.Xml.XmlElement]$Node, [string]$Prefix, [string[]]$Active, $Fields) {
    if (-not (Node-Enabled $Node $Active)) { return }
    $elements = @($Node.ChildNodes | Where-Object { $_.NodeType -eq [System.Xml.XmlNodeType]::Element })
    if ($elements.Count -eq 0) {
        $name = $Node.LocalName
        if ($name -match '(?i)^(label|labelfemale|description|title|titleshort|lettertext|letterlabel|jobstring|gerund|reportstring|flavor|flavour|summary|narrative|shortdesc|adjective|noun|name)$' -and -not [string]::IsNullOrWhiteSpace($Node.InnerText)) {
            $Fields[$Prefix] = $Node.InnerText.Trim()
        }
        return
    }
    $index = 0
    foreach ($child in $elements) {
        if ($child.LocalName -eq 'li') { $part = [string]$index; $index++ } else { $part = $child.LocalName }
        $next = if ($Prefix) { "$Prefix.$part" } else { $part }
        Collect-Fields $child $next $Active $Fields
    }
}
function Escape-Markdown([string]$s) { return $s.Replace('|', '\|').Replace("`r", ' ').Replace("`n", ' ') }

$StageRoot = [IO.Path]::GetFullPath($StageRoot)
$reportFull = [IO.Path]::GetFullPath($ReportPath)
$stagePrefix = $StageRoot.TrimEnd([char[]]'\/') + [IO.Path]::DirectorySeparatorChar
if ($reportFull.StartsWith($stagePrefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Report path must be outside the staged input tree.' }
$reportDir = Split-Path -Parent $ReportPath
New-Item -ItemType Directory -Path $reportDir -Force | Out-Null
$configs = @(
    @{Name='Base'; Active=@()},
    @{Name='Biotech'; Active=@('ludeon.rimworld.biotech')},
    @{Name='Royalty'; Active=@('ludeon.rimworld.royalty')},
    @{Name='Ideology'; Active=@('ludeon.rimworld.ideology')},
    @{Name='Odyssey'; Active=@('ludeon.rimworld.odyssey')},
    @{Name='All-4-DLC'; Active=$allowed}
)
$mods = @('Inheritance.Core', 'Inheritance.World', 'Inheritance.Colony')
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# DLC field-level Japanese localization audit (static)')
$lines.Add('')
$lines.Add('Scope: the three staged mods, RimWorld v1.7 load folders, the six configurations below; other optional packages are inactive. XML parsing prohibits DTD and external resolution.')
$lines.Add('Counts are source XML field coverage, not verified in-game results. A field is counted translated when a matching loaded Japanese DefInjected entry has nonempty Japanese script; duplicate entries are reported as ambiguous. Japanese-script detection is not a translation-quality or terminology check.')
$lines.Add('The denominator includes nonempty, explicitly written text-like leaves named label, labelFemale, description, title, titleShort, letterText, letterLabel, jobString, gerund, reportString, flavor/flavour, summary, narrative, shortDesc, adjective, noun or name (including nested list indices); fields with other names and list-valued translation entries such as rulesStrings are outside this heuristic. Abstract defs are excluded. Each CSV includes every selected Def, including those without selected fields.')
$lines.Add('Limitations: game/base inheritance, runtime type resolution, patch operations, generated/default text, language fallback, cross-mod load order and actual localization application are not simulated. ParentName and patches can change the effective field set; therefore these numbers do not establish complete effective-load coverage or a native PASS. No semantic quality or canonical-name review was performed.')
$lines.Add('')
$lines.Add('| Configuration | Loaded XML defs | Selected fields | Japanese fields | Coverage | Ambiguous fields | Detail |')
$lines.Add('|---|---:|---:|---:|---:|---:|---|')
$sections = New-Object 'System.Collections.Generic.List[string]'
foreach ($config in $configs) {
    [string[]]$active = $config.Active
    $roots = New-Object 'System.Collections.Generic.List[object]'
    foreach ($mod in $mods) {
        $modRoot = Join-Path $StageRoot $mod
        if (-not (Test-Path -LiteralPath $modRoot -PathType Container)) { throw "Missing mod: $modRoot" }
        foreach ($folder in (Get-Folders $modRoot $active)) { $roots.Add([pscustomobject]@{Mod=$mod; Path=$folder}) }
    }
    $translations = @{}
    foreach ($root in $roots) {
        $base = Join-Path $root.Path 'Languages\Japanese\DefInjected'
        foreach ($file in (Get-XmlFiles $base)) {
            $relative = $file.FullName.Substring($base.Length).TrimStart('\','/')
            $type = ($relative -split '[/\\]')[0]
            $doc = Read-SafeXml $file.FullName
            if ($doc.DocumentElement.LocalName -ne 'LanguageData') { throw "Unexpected language root: $($file.FullName)" }
            foreach ($entry in $doc.DocumentElement.ChildNodes) {
                if ($entry.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
                $key = $type + '|' + $entry.LocalName
                if (-not $translations.ContainsKey($key)) { $translations[$key] = New-Object 'System.Collections.Generic.List[object]' }
                $translations[$key].Add([pscustomobject]@{Value=$entry.InnerText.Trim(); File=$file.FullName})
            }
        }
    }
    $rows = New-Object 'System.Collections.Generic.List[object]'
    $defs = 0
    foreach ($root in $roots) {
        foreach ($file in (Get-XmlFiles (Join-Path $root.Path 'Defs'))) {
            $doc = Read-SafeXml $file.FullName
            if ($doc.DocumentElement.LocalName -ne 'Defs') { throw "Unexpected defs root: $($file.FullName)" }
            foreach ($def in $doc.DocumentElement.ChildNodes) {
                if ($def.NodeType -ne [System.Xml.XmlNodeType]::Element -or -not (Node-Enabled $def $active)) { continue }
                if ($def.GetAttribute('Abstract') -ieq 'true') { continue }
                $defName = $def.SelectSingleNode('defName')
                if ($null -eq $defName -or [string]::IsNullOrWhiteSpace($defName.InnerText)) { throw "Def without defName: $($file.FullName)" }
                $defs++
                $fields = @{}
                Collect-Fields $def '' $active $fields
                if ($fields.Count -eq 0) {
                    $rows.Add([pscustomobject]@{Mod=$root.Mod; Type=$def.LocalName; DefName=$defName.InnerText.Trim(); Field=''; Source=''; Status='no-selected-fields'; Translation=''; DefFile=$file.FullName; TranslationFiles=''})
                }
                foreach ($field in ($fields.Keys | Sort-Object)) {
                    $key = $def.LocalName + '|' + $defName.InnerText.Trim() + '.' + $field
                    $status = 'missing'; $value = ''; $files = ''
                    if ($translations.ContainsKey($key)) {
                        $entries = $translations[$key]
                        $value = ($entries | ForEach-Object { $_.Value }) -join ' || '
                        $files = ($entries | ForEach-Object { $_.File }) -join ' || '
                        if ($entries.Count -gt 1) { $status = 'ambiguous-duplicate' }
                        elseif ($value -match '[\u3040-\u30ff\u3400-\u9fff]') { $status = 'japanese-script' }
                        else { $status = 'empty-or-non-japanese-script' }
                    }
                    $rows.Add([pscustomobject]@{Mod=$root.Mod; Type=$def.LocalName; DefName=$defName.InnerText.Trim(); Field=$field; Source=$fields[$field]; Status=$status; Translation=$value; DefFile=$file.FullName; TranslationFiles=$files})
                }
            }
        }
    }
    $selected = @($rows | Where-Object { $_.Field -ne '' })
    $translated = @($selected | Where-Object { $_.Status -eq 'japanese-script' }).Count
    $ambiguous = @($selected | Where-Object { $_.Status -eq 'ambiguous-duplicate' }).Count
    $rate = if ($selected.Count) { '{0:F2}%' -f (100.0 * $translated / $selected.Count) } else { 'N/A' }
    $csvName = 'DlcFieldLevelLocalization_' + $config.Name + '.csv'
    $rows | Export-Csv -LiteralPath (Join-Path $reportDir $csvName) -NoTypeInformation -Encoding UTF8
    $lines.Add(('| {0} | {1} | {2} | {3} | {4} | {5} | [{6}]({6}) |' -f $config.Name,$defs,$selected.Count,$translated,$rate,$ambiguous,$csvName))
    $sections.Add('')
    $sections.Add(('## {0}: loaded folders and field categories' -f $config.Name))
    foreach ($root in $roots) { $sections.Add(('- `{0}`: `{1}`' -f $root.Mod, $root.Path)) }
    $sections.Add('')
    $sections.Add('| Field path | Fields | Japanese | Coverage |')
    $sections.Add('|---|---:|---:|---:|')
    foreach ($group in ($selected | Group-Object Field | Sort-Object Name)) {
        $ok = @($group.Group | Where-Object { $_.Status -eq 'japanese-script' }).Count
        $sections.Add(('| {0} | {1} | {2} | {3:F2}% |' -f (Escape-Markdown $group.Name),$group.Count,$ok,(100.0*$ok/$group.Count)))
    }
}
$lines.AddRange($sections)
[IO.File]::WriteAllLines([IO.Path]::GetFullPath($ReportPath), $lines, (New-Object System.Text.UTF8Encoding($true)))
Write-Output "Wrote $ReportPath"
