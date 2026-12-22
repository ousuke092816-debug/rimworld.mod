param(
    [string]$Stage = 'C:\Inheritance\work\staging-mods-175036',
    [string]$Data = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Data',
    [string]$Report = 'C:\Inheritance\work\codex-sprint-20261214-wave2\Vanilla175037DeepSchema_AuditReport.md',
    [string[]]$Packages = @('Core','Royalty','Ideology','Biotech','Odyssey')
)
Set-StrictMode -Version 2
$ErrorActionPreference = 'Stop'
$started = [DateTimeOffset]::Now
$allowed = @('Core','Royalty','Ideology','Biotech','Odyssey')
if ($Packages.Count -ne $allowed.Count -or @($Packages | Sort-Object -Unique).Count -ne $allowed.Count) { throw 'Exactly the five supported packages are required.' }
foreach ($package in $Packages) { if ($allowed -cnotcontains $package) { throw ('Unsupported package: ' + $package) } }
foreach ($inputPath in @($Stage,$Data,$Report)) { if ($inputPath -match '(?i)(^|[\\/])anomaly([\\/]|$)') { throw 'Unsupported package path.' } }
$stageRoot = (Resolve-Path -LiteralPath $Stage).Path.TrimEnd('\')
$dataRoot = (Resolve-Path -LiteralPath $Data).Path.TrimEnd('\')
$reportPath = [IO.Path]::GetFullPath($Report)
foreach ($root in @($stageRoot,$dataRoot)) { if ($reportPath.StartsWith($root + '\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Report must be outside input directories.' } }
$manifestPath = Join-Path $stageRoot 'StagingManifest.json'
$manifestHash = (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash
$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
function Read-SafeXml([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path,$settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader); return ,$doc } finally { $reader.Dispose() }
}
function Test-UnsupportedGate($node) {
    while ($null -ne $node -and $node.NodeType -eq [System.Xml.XmlNodeType]::Element) {
        foreach ($attr in @($node.Attributes)) {
            if ($attr.Name -match '^(?i:MayRequire|MayRequireAnyOf)$' -and $attr.Value -match '(?i)(^|[^a-z0-9])ludeon\.rimworld\.anomaly($|[^a-z0-9])') { return $true }
        }
        $node = $node.ParentNode
    }
    return $false
}
function Add-Index($index,[string]$key,[string]$location) {
    if ([string]::IsNullOrWhiteSpace($key)) { return }
    if (-not $index.ContainsKey($key)) { $index[$key] = New-Object 'System.Collections.Generic.List[string]' }
    $index[$key].Add($location)
}
function Format-MarkdownCell([string]$s) { return ($s -replace '\|','\|' -replace "`r|`n",' ') }
$parents = New-Object 'System.Collections.Generic.Dictionary[string,object]' ([StringComparer]::Ordinal)
$defs = New-Object 'System.Collections.Generic.Dictionary[string,object]' ([StringComparer]::Ordinal)
$tags = New-Object 'System.Collections.Generic.Dictionary[string,object]' ([StringComparer]::Ordinal)
$gameCount = 0
foreach ($package in $allowed) {
    $dir = Join-Path (Join-Path $dataRoot $package) 'Defs'
    if (-not (Test-Path -LiteralPath $dir -PathType Container)) { throw ('Missing data directory: ' + $dir) }
    foreach ($file in @(Get-ChildItem -LiteralPath $dir -Filter '*.xml' -File -Recurse | Sort-Object FullName)) {
        $doc = Read-SafeXml $file.FullName; $gameCount++
        foreach ($node in $doc.SelectNodes('/Defs/*')) {
            if (Test-UnsupportedGate $node) { continue }
            $loc = $package + '/' + $file.FullName.Substring($dir.Length + 1).Replace('\','/')
            if ($node.HasAttribute('Name')) { Add-Index $parents $node.GetAttribute('Name') ($node.Name + ':' + $loc) }
            $nameNode = $node.SelectSingleNode('defName')
            if ($null -ne $nameNode) { Add-Index $defs ($node.Name + ':' + $nameNode.InnerText.Trim()) $loc }
            foreach ($tag in $node.SelectNodes('.//exclusionTags/li')) { if (-not (Test-UnsupportedGate $tag)) { Add-Index $tags $tag.InnerText.Trim() $loc } }
        }
    }
}
$stageFiles = @(Get-ChildItem -LiteralPath $stageRoot -Filter '*.xml' -File -Recurse | Sort-Object FullName)
if ($stageFiles.Count -eq 0) { throw 'No staged XML files.' }
$documents = New-Object 'System.Collections.Generic.List[object]'
foreach ($file in $stageFiles) {
    $doc = Read-SafeXml $file.FullName
    foreach ($node in $doc.SelectNodes('//*[@MayRequire or @MayRequireAnyOf]')) { if (Test-UnsupportedGate $node) { throw ('Unsupported package gate in staged XML: ' + $file.FullName) } }
    $rel = $file.FullName.Substring($stageRoot.Length + 1).Replace('\','/')
    $documents.Add([pscustomobject]@{ File=$file.FullName; Rel=$rel; Doc=$doc; Hash=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash })
    foreach ($node in $doc.SelectNodes('/Defs/*')) {
        if ($node.HasAttribute('Name')) { Add-Index $parents $node.GetAttribute('Name') ($node.Name + ':stage/' + $rel) }
        $nameNode = $node.SelectSingleNode('defName')
        if ($null -ne $nameNode) { Add-Index $defs ($node.Name + ':' + $nameNode.InnerText.Trim()) ('stage/' + $rel) }
        foreach ($tag in $node.SelectNodes('.//exclusionTags/li')) { Add-Index $tags $tag.InnerText.Trim() ('stage/' + $rel) }
    }
}
$textures = New-Object 'System.Collections.Generic.Dictionary[string,object]' ([StringComparer]::Ordinal)
foreach ($file in @(Get-ChildItem -LiteralPath $stageRoot -File -Recurse | Where-Object { $_.Extension -match '^\.(png|jpg|jpeg|tga)$' -and $_.FullName -match '[\\/]Textures[\\/]' })) {
    $p = $file.FullName -replace '^.*?[\\/]Textures[\\/]',''
    $p = $p.Substring(0,$p.Length - $file.Extension.Length).Replace('\','/')
    Add-Index $textures $p ($file.FullName.Substring($stageRoot.Length+1).Replace('\','/'))
}
$results = New-Object 'System.Collections.Generic.List[object]'
function Add-Result([string]$kind,[string]$value,[string]$status,[string]$where,[string]$evidence) {
    $results.Add([pscustomobject]@{Kind=$kind;Value=$value;Status=$status;Where=$where;Evidence=$evidence})
}
foreach ($item in $documents) {
    foreach ($node in $item.Doc.SelectNodes('/Defs//*[@ParentName] | /Defs/*[@ParentName]')) {
        $value = $node.GetAttribute('ParentName').Trim(); $loc = $item.Rel + ' / ' + $node.Name
        if ($parents.ContainsKey($value)) { Add-Result 'ParentName' $value 'found' $loc ($parents[$value] -join '; ') } else { Add-Result 'ParentName' $value 'missing' $loc '' }
    }
    foreach ($node in $item.Doc.SelectNodes('/Defs//*[self::defaultProjectile or self::soundCast or self::prerequisites or self::researchPrerequisites or self::exclusionTags or self::texPath or self::iconPath]')) {
        $kind = $node.Name; $owner = $node
        while ($null -ne $owner.ParentNode -and $owner.ParentNode.Name -ne 'Defs') { $owner = $owner.ParentNode }
        $defNode = $owner.SelectSingleNode('defName'); $ownerName = $owner.Name
        if ($null -ne $defNode) { $ownerName += ':' + $defNode.InnerText.Trim() }
        $loc = $item.Rel + ' / ' + $ownerName
        $values = @($node); if ($kind -in @('prerequisites','researchPrerequisites','exclusionTags')) { $values = @($node.SelectNodes('li')); if ($values.Count -eq 0 -and -not [string]::IsNullOrWhiteSpace($node.InnerText)) { Add-Result $kind $node.InnerText.Trim() 'unrecognized structure' $loc '' } }
        foreach ($entry in $values) {
            $value = $entry.InnerText.Trim()
            if ([string]::IsNullOrWhiteSpace($value)) { Add-Result $kind $value 'empty' $loc ''; continue }
            if ($kind -eq 'exclusionTags') {
                $vanilla = @(); if ($tags.ContainsKey($value)) { $vanilla = @($tags[$value] | Where-Object { $_ -notlike 'stage/*' } | Select-Object -Unique) }
                if ($vanilla.Count -gt 0) { Add-Result $kind $value 'shared with vanilla' $loc ($vanilla -join '; ') } else { Add-Result $kind $value 'custom tag' $loc 'Free-form tag; not a Def reference.' }
            } elseif ($kind -in @('texPath','iconPath')) {
                if ($value -notlike 'Inheritance/*') { Add-Result $kind $value 'non-custom texture not checked' $loc 'Game textures may be bundled.'; continue }
                $matches = New-Object 'System.Collections.Generic.List[string]'
                foreach ($suffix in @('','_north','_south','_east','_west')) { if ($textures.ContainsKey($value + $suffix)) { foreach ($p in $textures[$value + $suffix]) { $matches.Add($p) } } }
                if ($matches.Count -gt 0) { Add-Result $kind $value 'found' $loc ($matches -join '; ') } else { Add-Result $kind $value 'missing' $loc '' }
            } else {
                $type = switch ($kind) { 'defaultProjectile' { 'ThingDef' } 'soundCast' { 'SoundDef' } 'researchPrerequisites' { 'ResearchProjectDef' } 'prerequisites' { if ($owner.Name -eq 'ResearchProjectDef') { 'ResearchProjectDef' } else { '' } } }
                if (-not $type) { Add-Result $kind $value 'unknown reference type' $loc ''; continue }
                $key = $type + ':' + $value
                if ($defs.ContainsKey($key)) { Add-Result $kind $value 'found' $loc ($defs[$key] -join '; ') } else { Add-Result $kind $value 'missing' $loc ($type + ' not found') }
            }
        }
    }
}
$manifestIssues = New-Object 'System.Collections.Generic.List[string]'
foreach ($entry in $manifest.Files) {
    $relative = [string]$entry.RelativePath
    $path = [IO.Path]::GetFullPath((Join-Path $stageRoot $relative.Replace('/','\')))
    if (-not $path.StartsWith($stageRoot + '\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Invalid manifest path.' }
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { $manifestIssues.Add('missing: ' + $relative); continue }
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $entry.Sha256) { $manifestIssues.Add('hash mismatch: ' + $relative) }
}
foreach ($item in $documents) { if ((Get-FileHash -LiteralPath $item.File -Algorithm SHA256).Hash -ne $item.Hash) { $manifestIssues.Add('changed during audit: ' + $item.Rel) } }
if ((Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash -ne $manifestHash) { $manifestIssues.Add('manifest changed during audit') }
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Vanilla 1.7.5037 deep schema audit')
$lines.Add('')
$lines.Add('- Started: ' + $started.ToString('o'))
$lines.Add('- Finished: ' + [DateTimeOffset]::Now.ToString('o'))
$lines.Add('- Stage: `' + $stageRoot + '`')
$lines.Add('- Data: `' + $dataRoot + '`; packages: ' + ($allowed -join ', '))
$lines.Add('- StagingManifest.json SHA-256: `' + $manifestHash + '`')
$lines.Add('- Staged XML parsed: ' + $stageFiles.Count + '; game Def XML parsed: ' + $gameCount + '; manifest entries: ' + @($manifest.Files).Count + '; manifest mismatches: ' + $manifestIssues.Count)
$lines.Add('- Scope: all staged XML is parsed; references are collected inside /Defs. Exact name existence is static evidence only. Inheritance, patch operations, load order, DLC gates, type compatibility of parents, projectile behavior and native rendering are not proven.')
$lines.Add('- Texture checks cover custom `Inheritance/` paths and exact or directional image filenames. A directional match does not establish complete directions or graphic-class suitability. Other texture paths are listed as unchecked because game assets can be bundled.')
$lines.Add('- Exclusion tags are free-form strings; custom tags are not missing definitions. Shared means at least one vanilla XML tag has the same spelling.')
$lines.Add('')
$lines.Add('## Counts')
$lines.Add('')
$lines.Add('| Field | Result | Count |')
$lines.Add('| --- | --- | ---: |')
foreach ($group in @($results | Group-Object Kind,Status | Sort-Object Name)) { $first = $group.Group[0]; $lines.Add('| ' + (Format-MarkdownCell $first.Kind) + ' | ' + (Format-MarkdownCell $first.Status) + ' | ' + $group.Count + ' |') }
$lines.Add('')
$lines.Add('## Manifest integrity differences')
$lines.Add('')
if ($manifestIssues.Count -eq 0) { $lines.Add('None among listed entries and rechecked XML files. Unlisted files are not checked by this comparison.') } else { foreach ($issue in $manifestIssues) { $lines.Add('- ' + (Format-MarkdownCell $issue)) } }
$lines.Add('')
$lines.Add('## All reference observations')
$lines.Add('')
$lines.Add('| Field | Value | Result | Staged source | Evidence |')
$lines.Add('| --- | --- | --- | --- | --- |')
foreach ($r in $results) { $lines.Add('| ' + (Format-MarkdownCell $r.Kind) + ' | ' + (Format-MarkdownCell $r.Value) + ' | ' + (Format-MarkdownCell $r.Status) + ' | ' + (Format-MarkdownCell $r.Where) + ' | ' + (Format-MarkdownCell $r.Evidence) + ' |') }
$reportDir = Split-Path -Parent $reportPath
if (-not (Test-Path -LiteralPath $reportDir -PathType Container)) { throw 'Report directory does not exist.' }
[IO.File]::WriteAllLines($reportPath,$lines,(New-Object System.Text.UTF8Encoding($false)))
Write-Output ('Report: ' + $reportPath)
Write-Output ('XML: staged=' + $stageFiles.Count + ' game=' + $gameCount + '; observations=' + $results.Count + '; manifest issues=' + $manifestIssues.Count)
$results | Group-Object Kind,Status | Sort-Object Name | ForEach-Object { Write-Output ($_.Name + ': ' + $_.Count) }
