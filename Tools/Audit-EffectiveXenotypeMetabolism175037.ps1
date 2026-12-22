param(
    [string[]]$Dlc = @('Royalty', 'Ideology', 'Biotech', 'Odyssey')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$allowed = @('Royalty', 'Ideology', 'Biotech', 'Odyssey')
foreach ($item in $Dlc) { if ($allowed -cnotcontains $item) { throw "Unsupported DLC: $item" } }
if ($Dlc -cnotcontains 'Biotech') { throw 'Biotech is required.' }
$root = Split-Path $PSScriptRoot -Parent
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$geneDir = Join-Path $game 'Data\Biotech\Defs\GeneDefs'
$stage = Join-Path $root 'work\staging-mods-175036\Inheritance.Core\Defs\Inheritance_17'
$report = Join-Path $root 'work\codex-sprint-20261214-wave2\EffectiveXenotypeMetabolism_Report.md'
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
$lines = New-Object 'System.Collections.Generic.List[string]'
$details = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Effective xenotype metabolism audit - 1.7.5037')
$lines.Add('')
$lines.Add('Static audit of the listed xenotype genes. ParentName inheritance is resolved for metabolism and exclusion tags; skill templates are expanded against Core SkillDefs. Missing genes, unsupported templates, requirements and duplicate definitions stop the audit.')
$lines.Add('')
$lines.Add('Metabolism is the sum of all listed gene costs, including genes with shared exclusion tags; conflicts are reported as distinct tag/gene-pair combinations. Food factor is 100% + 25% per negative point or -10% per positive point, clamped to 50-225%. Other food-consumption modifiers are excluded. Conflicts identify possible suppression; this static audit does not simulate pawn gene activation or load order.')
$lines.Add('References for the factor and generated skill tag convention: https://rimworldwiki.com/wiki/Overeating and https://github.com/WVCSergkart/WVC_RacesBiotech/blob/main/Source/Resources_Utility/GeneratorUtility.cs . These are corroborating references, not a native execution of this installed build.')
$lines.Add('')
$lines.Add('| Xenotype | biostatMet | Food factor | Tag collisions |')
$lines.Add('|---|---:|---:|---:|')
$allCollisions = 0; $seenXenos = @{}
foreach ($xeno in $xenos) {
    Check-Requirements $xeno
    $name = $xeno.SelectSingleNode('defName').InnerText.Trim()
    if ($seenXenos.ContainsKey($name)) { throw "Duplicate xenotype: $name" }; $seenXenos[$name] = $true
    $sum = 0; $tagOwners = @{}; $collisions = @(); $seenGenes = @{}
    $details.Add('### ' + $name); $details.Add(''); $details.Add('| Gene | biostatMet | Effective exclusion tags | Resolution |'); $details.Add('|---|---:|---|---|')
    foreach ($li in $xeno.SelectNodes('genes/li')) {
        $gene = $li.InnerText.Trim()
        if ($seenGenes.ContainsKey($gene)) { throw "Duplicate gene $gene in $name" }; $seenGenes[$gene] = $true
        $g = Resolve-Gene $gene; $sum += $g.Met
        foreach ($tag in @($g.Tags | Select-Object -Unique)) {
            if (-not $tagOwners.ContainsKey($tag)) { $tagOwners[$tag] = @() }
            foreach ($owner in $tagOwners[$tag]) { $collisions += ('`{0}`: `{1}` / `{2}`' -f $tag, $owner, $gene) }
            $tagOwners[$tag] += $gene
        }
        $details.Add(('| `{0}` | {1} | {2} | {3} |' -f $gene, $g.Met, (($g.Tags | ForEach-Object { '`' + $_ + '`' }) -join ', '), (($g.Origin | ForEach-Object { '`' + $_ + '`' }) -join ' -> ')))
    }
    $factor = if ($sum -lt 0) { 100 - 25 * $sum } else { 100 - 10 * $sum }
    $factor = [Math]::Max(50, [Math]::Min(225, $factor))
    $lines.Add(('| `{0}` | {1} | {2}% | {3} |' -f $name, $sum, $factor, $collisions.Count))
    $allCollisions += $collisions.Count
    $details.Add(''); if ($collisions.Count) { foreach ($collision in $collisions) { $details.Add('- ' + $collision) } } else { $details.Add('No tag collisions.') }; $details.Add('')
}
$lines.Add(''); $lines.Add(('Total tag/gene-pair collisions: {0}.' -f $allCollisions)); $lines.Add(''); $lines.Add('## Input provenance'); $lines.Add('')
$version = (Get-Content -LiteralPath (Join-Path $game 'Version.txt') -Raw).Trim()
$lines.Add(('Installed version: `{0}`.' -f $version)); $lines.Add('')
foreach ($path in $inputs) { $lines.Add(('- `{0}` - SHA-256 `{1}`' -f $path, (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash)) }
$lines.Add(''); $lines.Add('## Per-gene evidence'); $lines.Add('')
foreach ($line in $details) { $lines.Add($line) }
[System.IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ("AUDIT_OK xenotypes={0} collisions={1} report={2}" -f $xenos.Count, $allCollisions, $report)
