param(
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
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\425a-MetabolismDiagnostic.md'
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
if ($xenos.Count -ne 16) { throw "Expected 16 xenotypes, got $($xenos.Count)" }
$outDir = Join-Path $root 'work\codex-sprint-20261219-wave10'
$patchDir = Join-Path $outDir 'patches'
[void][IO.Directory]::CreateDirectory($patchDir)
$patchPath = Join-Path $patchDir '471a-XenotypeMetabolismPatch_Candidate.xml'
$report = Join-Path $outDir '471a-MetabolismExactProof.md'
$proof = New-Object 'System.Collections.Generic.List[string]'
$proof.Add('# 471a metabolism calculation')
$proof.Add('')
$proof.Add('Static sum of listed genes; inheritance and skill templates resolved from the inputs below. Added poor aptitude genes change gameplay. Exclusion tag collisions and missing definitions cause failure. Native application and pawn activation are not verified.')
$proof.Add('')
$proof.Add('| Xenotype | Before | Added genes (metabolism) | After |')
$proof.Add('|---|---:|---|---:|')
$doc = New-Object System.Xml.XmlDocument
$doc.XmlResolver = $null
$rootNode = $doc.CreateElement('Patch'); [void]$doc.AppendChild($rootNode)
$op = $doc.CreateElement('Operation'); $op.SetAttribute('Class','PatchOperationFindMod'); [void]$rootNode.AppendChild($op)
$mods = $doc.CreateElement('mods'); [void]$op.AppendChild($mods); $li = $doc.CreateElement('li'); $li.InnerText = 'Biotech'; [void]$mods.AppendChild($li)
$match = $doc.CreateElement('match'); $match.SetAttribute('Class','PatchOperationSequence'); [void]$op.AppendChild($match)
$operations = $doc.CreateElement('operations'); [void]$match.AppendChild($operations)
$detail = New-Object 'System.Collections.Generic.List[string]'
$seenX = @{}
foreach ($xeno in $xenos) {
    Check-Requirements $xeno
    $name = $xeno.SelectSingleNode('defName').InnerText.Trim()
    if ($seenX.ContainsKey($name)) { throw "Duplicate xenotype: $name" }; $seenX[$name] = $true
    $sum = 0; $seen = @{}; $tags = @{}; $entries = @()
    foreach ($geneNode in $xeno.SelectNodes('genes/li')) {
        $gene = $geneNode.InnerText.Trim()
        if ($seen.ContainsKey($gene)) { throw "Duplicate gene $name $gene" }; $seen[$gene] = $true
        $g = Resolve-Gene $gene; $sum += $g.Met
        foreach ($tag in @($g.Tags | Select-Object -Unique)) { if ($tags.ContainsKey($tag)) { throw "Conflict $name $tag" }; $tags[$tag] = $gene }
        $entries += ('{0} ({1}; {2})' -f $gene, $g.Met, ($g.Origin -join ' -> '))
    }
    $before = $sum; $added = @()
    if ($sum -gt 0) { throw "Unexpected positive metabolism: $name $sum" }
    foreach ($skill in @('Artistic','Social','Cooking','Animals','Mining','Plants','Crafting','Construction','Shooting','Melee','Intellectual','Medicine')) {
        if ($sum -ge -2) { break }
        $gene = 'AptitudePoor_' + $skill
        $g = Resolve-Gene $gene
        if ($g.Met -ne 1 -or $seen.ContainsKey($gene)) { continue }
        $conflict = $false
        foreach ($tag in $g.Tags) { if ($tags.ContainsKey($tag)) { $conflict = $true } }
        if ($conflict) { continue }
        $sum += $g.Met; $seen[$gene] = $true
        foreach ($tag in $g.Tags) { $tags[$tag] = $gene }
        $added += $gene; $entries += ('{0} ({1}; {2}) [added]' -f $gene, $g.Met, ($g.Origin -join ' -> '))
        $item = $doc.CreateElement('li'); $item.SetAttribute('Class','PatchOperationAdd'); [void]$operations.AppendChild($item)
        $xpath = $doc.CreateElement('xpath'); $xpath.InnerText = '/Defs/XenotypeDef[defName="' + $name + '"]/genes'; [void]$item.AppendChild($xpath)
        $value = $doc.CreateElement('value'); [void]$item.AppendChild($value); $geneLi = $doc.CreateElement('li'); $geneLi.InnerText = $gene; [void]$value.AppendChild($geneLi)
    }
    if ($sum -lt -2 -or $sum -gt 0) { throw "Cannot rebalance $name : $sum" }
    $proof.Add(('| `{0}` | {1} | {2} | {3} |' -f $name, $before, (($added | ForEach-Object { $_ + ' (+1)' }) -join ', '), $sum))
    $detail.Add(''); $detail.Add('### ' + $name); $detail.Add(''); foreach ($entry in $entries) { $detail.Add('- ' + $entry) }
}
if ($operations.ChildNodes.Count -eq 0) { throw 'No operations generated' }
$proof.Add(''); $proof.Add('## Inputs (SHA-256)'); $proof.Add('')
foreach ($path in $inputs) { $proof.Add(('- `{0}`: `{1}`' -f $path, (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash)) }
$proof.Add(''); $proof.Add('## Gene resolution'); foreach ($line in $detail) { $proof.Add($line) }
$settings = New-Object System.Xml.XmlWriterSettings; $settings.Indent = $true; $settings.Encoding = New-Object System.Text.UTF8Encoding($false)
$writer = [System.Xml.XmlWriter]::Create($patchPath, $settings)
try { $doc.Save($writer) } finally { $writer.Dispose() }
[IO.File]::WriteAllLines($report, $proof, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ('Generated {0} operations for {1} xenotypes' -f $operations.ChildNodes.Count, $xenos.Count)
