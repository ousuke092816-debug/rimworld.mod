param(
    [string]$StagedRoot,
    [string[]]$Dlc = @('Royalty', 'Ideology', 'Biotech', 'Odyssey')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$allowed = @('Royalty', 'Ideology', 'Biotech', 'Odyssey')
foreach ($item in $Dlc) { if ($allowed -cnotcontains $item) { throw "Unsupported DLC: $item" } }
if ($Dlc -cnotcontains 'Biotech') { Write-Output 'No Biotech: no xenotypes to audit.'; return }
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$geneDir = Join-Path $game 'Data\Biotech\Defs\GeneDefs'
$stage = Join-Path $root 'work\staging-mods-175036\Inheritance.Core\Defs\Inheritance_17'
if ($StagedRoot) { $stage = Join-Path $StagedRoot 'Inheritance.Core\Defs\Inheritance_17' }
$inputs = @((Get-ChildItem -LiteralPath $geneDir -Filter '*.xml' -File | Sort-Object Name | ForEach-Object { $_.FullName }))
$inputs += @((Get-ChildItem -LiteralPath (Join-Path $game 'Data\Core\Defs\GeneDefs') -Filter '*.xml' -File | Sort-Object Name | ForEach-Object { $_.FullName }))
$inputs += @((Join-Path $stage 'Genes_300.xml'), (Join-Path $stage 'SpeciesBiotechVisuals.xml'), (Join-Path $stage 'Xenotypes_16.xml'), (Join-Path $game 'Data\Core\Defs\SkillDefs\Skills.xml'))
function Read-SafeXml([string]$Path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $doc = New-Object System.Xml.XmlDocument
    $doc.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($Path, $settings)
    try { $doc.Load($reader) } finally { $reader.Dispose() }
    return ,$doc
}
function Check-Requirements($Node) {
    foreach ($element in @($Node.SelectNodes('.//*[@MayRequire or @MayRequireAnyOf]')) + @($Node)) {
        foreach ($attribute in @('MayRequire','MayRequireAnyOf')) {
            $text = $element.GetAttribute($attribute)
            if ($text) {
                foreach ($package in ($text -split '[,;\s]+' | Where-Object { $_ })) {
                    $matchesAllowed = $false
                    foreach ($pack in $Dlc) { if ($package -ieq ('Ludeon.RimWorld.' + $pack)) { $matchesAllowed = $true } }
                    if (-not $matchesAllowed) { throw "Unsupported or unavailable requirement: $package" }
                }
            }
        }
    }
}
$named = @{}; $genes = @{}; $templates = @{}; $xenos = @(); $skills = @{}
foreach ($path in $inputs) {
    $doc = Read-SafeXml $path
    if ($doc.DocumentElement.Name -cne 'Defs') { throw "Unexpected root: $path" }
    foreach ($node in $doc.DocumentElement.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        if ($node.LocalName -ceq 'SkillDef') { $n = $node.SelectSingleNode('defName'); if ($n) { $skills[$n.InnerText.Trim()] = $true }; continue }
        if ($node.LocalName -ceq 'XenotypeDef' -and $path -eq (Join-Path $stage 'Xenotypes_16.xml')) { $xenos += $node; continue }
        if ($node.LocalName -cne 'GeneDef' -and $node.LocalName -cne 'GeneTemplateDef') { continue }
        $name = $node.GetAttribute('Name')
        if ($name) { $key = $node.LocalName + ':' + $name; if ($named.ContainsKey($key)) { throw "Duplicate parent $key" }; $named[$key] = $node }
        $def = $node.SelectSingleNode('defName')
        if ($def -and $node.GetAttribute('Abstract') -ine 'true') {
            $key = $def.InnerText.Trim()
            $map = if ($node.LocalName -ceq 'GeneDef') { $genes } else { $templates }
            if ($map.ContainsKey($key)) { throw "Duplicate defName $key" }; $map[$key] = $node
        }
    }
}
function Resolve-Fields($Node, [string[]]$Chain) {
    Check-Requirements $Node
    $met = 0; $tags = @(); $prefix = ''; $type = ''; $origin = @()
    $parent = $Node.GetAttribute('ParentName')
    if ($parent) {
        $key = $Node.LocalName + ':' + $parent
        if ($Chain -ccontains $key) { throw "Parent cycle: $key" }
        if (-not $named.ContainsKey($key)) { throw "Missing parent: $key" }
        $base = Resolve-Fields $named[$key] ($Chain + $key)
        $met = $base.Met; $tags = @($base.Tags); $prefix = $base.Prefix; $type = $base.Type; $origin = @($base.Origin)
    }
    $field = $Node.SelectSingleNode('biostatMet')
    if ($field) { $met = [int]::Parse($field.InnerText.Trim(), [System.Globalization.CultureInfo]::InvariantCulture) }
    $field = $Node.SelectSingleNode('exclusionTags')
    if ($field) {
        if ($field.GetAttribute('Inherit') -ieq 'false') { $tags = @() }
        foreach ($li in $field.SelectNodes('li')) { $tags += $li.InnerText.Trim() }
    }
    $field = $Node.SelectSingleNode('exclusionTagPrefix'); if ($field) { $prefix = $field.InnerText.Trim() }
    $field = $Node.SelectSingleNode('geneTemplateType'); if ($field) { $type = $field.InnerText.Trim() }
    $nodeDef = $Node.SelectSingleNode('defName')
    if ($nodeDef) { $origin += $nodeDef.InnerText.Trim() } elseif ($Node.GetAttribute('Name')) { $origin += $Node.GetAttribute('Name') }
    return @{ Met = $met; Tags = $tags; Prefix = $prefix; Type = $type; Origin = $origin }
}
function Resolve-Gene([string]$Name) {
    if ($genes.ContainsKey($Name)) { return Resolve-Fields $genes[$Name] @() }
    foreach ($templateName in $templates.Keys) {
        $prefix = $templateName + '_'
        if (-not $Name.StartsWith($prefix, [System.StringComparison]::Ordinal)) { continue }
        $suffix = $Name.Substring($prefix.Length)
        $result = Resolve-Fields $templates[$templateName] @()
        if ($result.Type -cne 'Skill') { throw "Unsupported referenced template type: $Name" }
        if (-not $skills.ContainsKey($suffix)) { throw "Unknown skill: $Name" }
        if (-not $result.Prefix) { throw "Missing template exclusion prefix: $Name" }
        $result.Tags = @($result.Tags) + @($result.Prefix + '_' + $suffix)
        $result.Origin = @($result.Origin) + @('generated:' + $suffix)
        return $result
    }
    throw "Unresolved gene: $Name"
}
if ($xenos.Count -ne 16) { throw "Expected 16 xenotypes: $($xenos.Count)" }
if (-not $StagedRoot) {
    $patchPath = Join-Path $root 'work\codex-sprint-20261219-wave10\patches\471a-XenotypeMetabolismPatch_Candidate.xml'
    $patch = Read-SafeXml $patchPath
    if ($patch.DocumentElement.Name -cne 'Patch') { throw 'Unexpected patch root' }
    Check-Requirements $patch.DocumentElement
    $ops = @($patch.SelectNodes('/Patch/Operation'))
    if ($ops.Count -ne 1 -or $ops[0].GetAttribute('Class') -cne 'PatchOperationFindMod' -or $ops[0].SelectSingleNode('mods').InnerText.Trim() -cne 'Biotech' -or $ops[0].SelectSingleNode('match').GetAttribute('Class') -cne 'PatchOperationSequence') { throw 'Unsupported patch wrapper' }
    $adds = @($patch.SelectNodes('/Patch/Operation/match/operations/li'))
    if ($adds.Count -eq 0) { throw 'Empty patch' }
    $targetDoc = $xenos[0].OwnerDocument
    foreach ($op in $adds) {
        if ($op.GetAttribute('Class') -cne 'PatchOperationAdd') { throw 'Unsupported operation' }
        $xpath = $op.SelectSingleNode('xpath').InnerText.Trim()
        if ($xpath -cnotmatch '^/Defs/XenotypeDef\[defName="INH_Xeno_[A-Za-z0-9_]+"\]/genes$') { throw "Unsupported xpath: $xpath" }
        $targets = @($targetDoc.SelectNodes($xpath))
        if ($targets.Count -ne 1) { throw "XPath matched $($targets.Count): $xpath" }
        $values = @($op.SelectNodes('value/li'))
        if ($values.Count -ne 1 -or $op.SelectSingleNode('value').ChildNodes.Count -ne 1) { throw 'Unsupported value' }
        $gene = $values[0].InnerText.Trim()
        if (-not $gene) { throw 'Empty gene' }
        $node = $targetDoc.CreateElement('li'); $node.InnerText = $gene; [void]$targets[0].AppendChild($node)
    }
} else {
    foreach ($x in $xenos) {
        if ($x.GetAttribute('MayRequire') -cne 'Ludeon.RimWorld.Biotech') { throw 'Unguarded XenotypeDef' }
    }
}
$lines = New-Object 'System.Collections.Generic.List[string]'
if ($StagedRoot) {
    $lines.Add('# Staged GeneDef metabolism (no virtual patch)')
} else {
    $lines.Add('# 471b virtual patch verification')
    $lines.Add('')
    $lines.Add('PASS: virtual application and static GeneDef metabolism sum; missing genes 0; Anomaly inputs 0.')
    $lines.Add('')
    $lines.Add(('Patch SHA-256: `{0}`; operations: {1}; target xenotypes: {2}.' -f (Get-FileHash -LiteralPath $patchPath -Algorithm SHA256).Hash, $adds.Count, $xenos.Count))
    $lines.Add('')
}
$lines.Add('| Xenotype | Metabolism | Genes |')
$lines.Add('|---|---:|---:|')
$seenX = @{}
foreach ($xeno in $xenos) {
    Check-Requirements $xeno
    $name = $xeno.SelectSingleNode('defName').InnerText.Trim()
    if ($seenX.ContainsKey($name)) { throw "Duplicate xenotype: $name" }; $seenX[$name] = $true
    $sum = 0; $seen = @{}; $tags = @{}; $count = 0
    foreach ($geneNode in $xeno.SelectNodes('genes/li')) {
        $gene = $geneNode.InnerText.Trim()
        if ($seen.ContainsKey($gene)) { throw "Duplicate gene: $name $gene" }; $seen[$gene] = $true
        $g = Resolve-Gene $gene; $sum += $g.Met; $count++
        foreach ($tag in @($g.Tags | Select-Object -Unique)) { if ($tags.ContainsKey($tag)) { throw "Conflict: $name $tag" }; $tags[$tag] = $gene }
    }
    if ($sum -lt -2 -or $sum -gt 0) { throw "Out of range: $name $sum" }
    $lines.Add(('| `{0}` | {1} | {2} |' -f $name, $sum, $count))
}
$lines.Add('')
$lines.Add('Inputs: Steam Core and Biotech GeneDefs and Skills, staged Genes_300.xml, SpeciesBiotechVisuals.xml and Xenotypes_16.xml. Gene inheritance and skill templates use the 471a resolver. No other mods or patches are simulated; native patch execution and pawn activation are not verified.')
$lines.Add('')
$lines.Add('## Input SHA-256')
foreach ($path in $inputs) { $lines.Add(('- `{0}`: `{1}`' -f $path, (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash)) }
$reportPath = Join-Path $root 'work\codex-sprint-20261219-wave10\471b-Verification.md'
if ($StagedRoot) { $reportPath = Join-Path $StagedRoot 'Metabolism.md' }
[IO.File]::WriteAllLines($reportPath, $lines, (New-Object System.Text.UTF8Encoding($false)))
if ($StagedRoot) { Write-Output "STAGED_METABOLISM_OK count=16 range=-2..0 unresolved=0 conflicts=0"; return }
Write-Output "PASS: $($xenos.Count) xenotypes; $($adds.Count) operations; unresolved 0; Anomaly 0. $reportPath"