param(
    [string[]]$Dlc = @('Royalty', 'Ideology', 'Biotech', 'Odyssey')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$allowed = @('Royalty', 'Ideology', 'Biotech', 'Odyssey')
foreach ($item in $Dlc) { if ($allowed -cnotcontains $item) { throw 'Unsupported DLC.' } }
if ($Dlc -cnotcontains 'Biotech') { throw 'Biotech is required.' }
$root = 'C:\Inheritance'
$game = 'C:\Inheritance\work\native-smoke-175036\runtime'
$geneDir = Join-Path $game 'Data\Biotech\Defs\GeneDefs'
$stage = Join-Path $root 'work\staging-mods-175036\Inheritance.Core\Defs\Inheritance_17'
$report = Join-Path $root 'work\codex-sprint-20261215-wave3\XenotypeRebalance_ActionPlan.md'
$inputs = @((Get-ChildItem -LiteralPath $geneDir -Filter '*.xml' -File | Sort-Object Name | ForEach-Object { $_.FullName }))
$inputs += @((Get-ChildItem -LiteralPath (Join-Path $game 'Data\Core\Defs\GeneDefs') -Filter '*.xml' -File | Sort-Object Name | ForEach-Object { $_.FullName }))
$inputs += @((Join-Path $stage 'Genes_300.xml'), (Join-Path $stage 'SpeciesBiotechVisuals.xml'), (Join-Path $stage 'Xenotypes_16.xml'), (Join-Path $game 'Data\Core\Defs\SkillDefs\Skills.xml'))
$version = (Get-Content -LiteralPath (Join-Path $game 'Version.txt') -Raw).Trim()
if ($version -cne '1.7.5037 rev1386') { throw "Unexpected game version: $version" }
$inputHashes = @{}
foreach ($path in $inputs) { $inputHashes[$path] = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash }
$baseline = @{}
$baseline[(Join-Path $stage 'Xenotypes_16.xml')] = 'D2F43D053B6D0EBD87814A07BF9E23B49C5F8CA238BA1EAB5997AA4808BA74C3'
$baseline[(Join-Path $stage 'Genes_300.xml')] = 'B77F19DF1563A446F36671FDAC733A6AB6DFD2C84B7E229D3385BA9C46EFCDAD'
$baseline[(Join-Path $stage 'SpeciesBiotechVisuals.xml')] = '666CF9296442C72547FDFB87928721561370F148C9E336AC6B7B27332AAD861E'
$baseline[(Join-Path $geneDir 'GeneDefs_Spectrum.xml')] = '18352D2D322EAE92B0CFAB09152CE3FB213967FE0080B8781D62154F99B4822C'
foreach ($path in $baseline.Keys) { if ($inputHashes[$path] -cne $baseline[$path]) { throw "Proposal baseline changed: $path" } }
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
                    if (-not $matchesAllowed) { throw 'Unsupported or unavailable requirement.' }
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
function Get-GeneSource([string]$Name) {
    if ($genes.ContainsKey($Name)) { return ([Uri]$genes[$Name].OwnerDocument.BaseURI).LocalPath }
    foreach ($templateName in $templates.Keys) {
        if ($Name.StartsWith($templateName + '_', [System.StringComparison]::Ordinal)) {
            return ([Uri]$templates[$templateName].OwnerDocument.BaseURI).LocalPath
        }
    }
    throw "Missing source: $Name"
}
function Inspect-Set([string[]]$GeneNames) {
    $sum = 0; $owners = @{}; $seen = @{}; $collisions = New-Object 'System.Collections.Generic.List[string]'
    foreach ($gene in $GeneNames) {
        if ($seen.ContainsKey($gene)) { throw "Duplicate gene: $gene" }
        $seen[$gene] = $true
        $resolved = Resolve-Gene $gene
        $sum += $resolved.Met
        foreach ($tag in @($resolved.Tags | Select-Object -Unique)) {
            if ($owners.ContainsKey($tag)) { $collisions.Add(('{0}: {1} / {2}' -f $tag, $owners[$tag], $gene)) }
            else { $owners[$tag] = $gene }
        }
    }
    return @{ Met = $sum; Collisions = @($collisions.ToArray()) }
}
if ($xenos.Count -ne 16) { throw "Expected 16 xenotypes, got $($xenos.Count)" }
$plans = @{
 'INH_Xeno_BioPurifier' = @('VerySleepy')
 'INH_Xeno_FrontierExplorer' = @('Mood_Pessimist')
 'INH_Xeno_HorizonPathfinder' = @('Mood_Pessimist')
 'INH_Xeno_CataclysmVanguard' = @('AptitudePoor_Intellectual')
 'INH_Xeno_DeepArchiveSage' = @('AptitudeTerrible_Artistic')
 'INH_Xeno_FortressArtificer' = @('AptitudePoor_Social')
 'INH_Xeno_HeavyArtificer' = @('AptitudeTerrible_Animals')
 'INH_Xeno_SphereArbiter' = @('AptitudePoor_Crafting')
 'INH_Xeno_ThermalColossus' = @('AptitudeTerrible_Animals')
 'INH_Xeno_TideStrider' = @('AptitudeTerrible_Artistic')
}
$expected = @{
 'INH_Xeno_BioPurifier' = -5; 'INH_Xeno_CataclysmVanguard' = -2
 'INH_Xeno_DeepArchiveSage' = -3; 'INH_Xeno_Forge' = -1
 'INH_Xeno_FortressArtificer' = -2; 'INH_Xeno_FrontierExplorer' = -4
 'INH_Xeno_HeavyArtificer' = -3; 'INH_Xeno_HorizonPathfinder' = -4
 'INH_Xeno_Irontree' = 0; 'INH_Xeno_Skymark' = 0
 'INH_Xeno_SphereArbiter' = -2; 'INH_Xeno_Starmound' = 0
 'INH_Xeno_ThermalColossus' = -3; 'INH_Xeno_TideStrider' = -3
 'INH_Xeno_Tidering' = -1; 'INH_Xeno_Whitecrown' = 0
}
$seenXenos = @{}; $totalGenes = 0; $totalCollisions = 0; $changed = 0
foreach ($x in $xenos) {
 $def = $x.SelectSingleNode('defName')
 if (-not $def) { throw 'Xenotype has no defName' }
 $name = $def.InnerText.Trim()
 if (-not $expected.ContainsKey($name) -or $seenXenos.ContainsKey($name)) { throw "Unexpected or duplicate xenotype: $name" }
 $seenXenos[$name] = $true
 Check-Requirements $x
 $existing = @($x.SelectNodes('genes/li') | ForEach-Object { $_.InnerText.Trim() })
 if ($existing.Count -eq 0) { throw "No genes: $name" }
 $add = @(); if ($plans.ContainsKey($name)) { $add = @($plans[$name]); $changed++ }
 $before = Inspect-Set $existing
 $after = Inspect-Set ($existing + $add)
 $expectedAfter = if ($expected[$name] -eq 0) { 0 } else { -1 }
 if ($before.Met -ne $expected[$name] -or $after.Met -ne $expectedAfter -or $after.Met -lt -2 -or $after.Met -gt 0 -or $before.Collisions.Count -ne 0 -or $after.Collisions.Count -ne 0) { throw "Unexpected result: $name before=$($before.Met), after=$($after.Met), collisions=$($after.Collisions -join ',')" }
 $totalGenes += $existing.Count + $add.Count
 $totalCollisions += $after.Collisions.Count
 Write-Output ('{0}|before={1}|after={2}|added={3}|genes={4}|unresolved=0|collisions={5}' -f $name,$before.Met,$after.Met,($add -join ','),($existing.Count + $add.Count),$after.Collisions.Count)
}
if ($seenXenos.Count -ne 16 -or $changed -ne 10) { throw 'Missing xenotypes or proposal entries.' }
foreach ($path in $inputs) { if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $inputHashes[$path]) { throw "Input changed: $path" } }
Write-Output ('PASS xenotypes={0} changed={1} gene_references={2} unresolved=0 collisions={3} range=-1..0 inputs={4} version={5}' -f $seenXenos.Count,$changed,$totalGenes,$totalCollisions,$inputs.Count,$version)