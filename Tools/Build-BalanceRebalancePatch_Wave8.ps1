$ErrorActionPreference = 'Stop'
$root = 'C:\Inheritance'
$stage = Join-Path $root 'work\staging-mods-175036\Inheritance.Core\Defs\Inheritance_17'
$vanilla = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Data\Biotech\Defs\GeneDefs'
$out = Join-Path $root 'work\codex-sprint-20261218-wave8'
$patchDir = Join-Path $out 'patches'
New-Item -ItemType Directory -Force -Path $patchDir | Out-Null
function Read-SafeXml([string]$path) {
    if ($path -match '(?i)anomaly') { throw 'Excluded DLC input.' }
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $doc = New-Object System.Xml.XmlDocument
    $doc.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc.Load($reader) } finally { $reader.Dispose() }
    return ,$doc
}
$audit = Join-Path $root 'work\codex-sprint-20261218-wave7\316a-BalanceOutliersAudit.md'
if (-not (Select-String -LiteralPath $audit -SimpleMatch 'INH_Exch_CoastalScoutGear' -Quiet)) { throw 'Audit target missing.' }
$genes = @{}
$templates = @{}
$paths = @((Get-ChildItem -LiteralPath $vanilla -Filter '*.xml').FullName) + @((Join-Path $stage 'Genes_300.xml'), (Join-Path $stage 'SpeciesBiotechVisuals.xml'))
foreach ($path in $paths) {
    $doc = Read-SafeXml $path
    foreach ($node in $doc.SelectNodes('/Defs/GeneDef')) {
        if ($node.HasAttribute('Name')) { $templates[$node.GetAttribute('Name')] = $node }
        $name = $node.SelectSingleNode('defName')
        if ($null -ne $name) {
            if ($genes.ContainsKey($name.InnerText)) { throw ('Duplicate gene: ' + $name.InnerText) }
            $genes[$name.InnerText] = $node
        }
    }
}
function Metabolism($node) {
    $seen = @{}
    while ($null -ne $node) {
        $value = $node.SelectSingleNode('biostatMet')
        if ($null -ne $value) { return [int]$value.InnerText }
        $parent = $node.GetAttribute('ParentName')
        if (-not $parent) { return 0 }
        if ($seen.ContainsKey($parent) -or -not $templates.ContainsKey($parent)) { throw ('Unresolved gene parent: ' + $parent) }
        $seen[$parent] = $true
        $node = $templates[$parent]
    }
}
$xenos = Read-SafeXml (Join-Path $stage 'Xenotypes_16.xml')
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 8 374a — balance candidate')
$lines.Add('')
$lines.Add('Static candidate; game loading, gene overrides, DLC combinations, save compatibility and Tier 1 review are not verified. Metabolism includes explicit and inherited gene biostatMet; absent values default to zero.')
$lines.Add('')
$lines.Add('| Xenotype | Explicit gene sum | Missing genes |')
$lines.Add('|---|---:|---|')
foreach ($x in $xenos.SelectNodes('/Defs/XenotypeDef[inheritable="false"]')) {
    $sum = 0; $missing = New-Object 'System.Collections.Generic.List[string]'
    foreach ($g in $x.SelectNodes('genes/li')) {
        if ($genes.ContainsKey($g.InnerText)) { $sum += Metabolism $genes[$g.InnerText] } else { $missing.Add($g.InnerText) }
    }
    $lines.Add(('| {0} | {1} | {2} |' -f $x.defName, $sum, ($missing -join ', ')))
}
$itemDoc = Read-SafeXml (Join-Path $stage 'CultureExchangeItems.xml')
$value = $itemDoc.SelectSingleNode('/Defs/ThingDef[defName="INH_Exch_CoastalScoutGear"]/statBases/WorkToMake')
if ($null -eq $value -or $value.InnerText -ne '4200') { throw 'Unexpected equipment source value.' }
$xml = @'
<?xml version="1.0" encoding="utf-8"?>
<Patch>
  <Operation Class="PatchOperationReplace">
    <xpath>Defs/ThingDef[defName="INH_Exch_CoastalScoutGear"]/statBases/WorkToMake</xpath>
    <value><WorkToMake>1820</WorkToMake></value>
  </Operation>
</Patch>
'@
$lines.Add('')
$lines.Add('Equipment candidate: INH_Exch_CoastalScoutGear WorkToMake 4200 -> 1820, matching the upper edge observed in the audit. Armor outliers retained pending role-specific review; IQR=0 is not evidence of imbalance.')
$lines.Add('')
$lines.Add('Metabolism adjustment is withheld until all missing genes, inheritance and gene override interactions are resolved; the sums above must not be treated as final balance.')
$lines.Add('Sources: staging Genes_300.xml, SpeciesBiotechVisuals.xml, Xenotypes_16.xml, CultureExchangeItems.xml; installed Biotech GeneDefs; wave 7 audit. Mods source and stage comparison is not yet completed.')
[System.IO.File]::WriteAllText((Join-Path $patchDir '374a-BalanceRebalanceCandidate.xml'), $xml, (New-Object System.Text.UTF8Encoding($false)))
[System.IO.File]::WriteAllLines((Join-Path $out '374a-BalanceRebalanceReport.md'), $lines, (New-Object System.Text.UTF8Encoding($false)))
