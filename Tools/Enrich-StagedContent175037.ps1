[CmdletBinding()]
param(
    [string]$OutputRoot = "C:\Inheritance\work\staging-mods-175036"
)

$ErrorActionPreference = "Stop"
. "$PSScriptRoot\Read-StagedXml.ps1"
. "$PSScriptRoot\Set-StagedGenePresentation.ps1"
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$coreRoot  = Join-Path $OutputRoot "Inheritance.Core"
$coreDefs  = Join-Path $coreRoot "Defs\Inheritance_17"
$corePatch = Join-Path $coreRoot "Patches"
New-Item -ItemType Directory -Force -Path $corePatch | Out-Null

function Save-XmlClean([xml]$doc, [string]$path) {
    $settings = New-Object System.Xml.XmlWriterSettings
    $settings.Indent = $true
    $settings.Encoding = $utf8NoBom
    $w = [System.Xml.XmlWriter]::Create($path, $settings)
    try { $doc.Save($w) } finally { $w.Close() }
}

# ==============================================================================
# [4e-1] Grant REAL mechanical statOffsets + operational tradeoffs + exclusionTags
#        to ALL remaining 276 genes in staged Genes_300.xml (Design Doc Sec. 10)
# ==============================================================================
$genesPath = Join-Path $coreDefs "Genes_300.xml"
$genesEnriched = 0
if (Test-Path -LiteralPath $genesPath) {
    $gdoc = Read-StagedXml $genesPath
    $culturePrimary = @{
        "Starmound"  = @{ Body="ArmorRating_Sharp"; Meta="CarryingCapacity"; Sens="MiningSpeed";          Labor="ConstructionSpeed";    Tradeoff="MoveSpeed";          TOVal=-0.12 }
        "Irontree"   = @{ Body="ImmunityGainSpeed"; Meta="InjuryHealingFactor"; Sens="PlantHarvestYield"; Labor="PlantWorkSpeed";       Tradeoff="ArmorRating_Heat";   TOVal=-0.10 }
        "Forge"      = @{ Body="ComfyTemperatureMax";Meta="GeneralLaborSpeed"; Sens="SmeltingSpeed";      Labor="WorkSpeedGlobal";      Tradeoff="ComfyTemperatureMin";TOVal=4.0   }
        "Whitecrown" = @{ Body="ComfyTemperatureMin";Meta="PainShockThreshold";Sens="HuntingStealth";     Labor="MeleeHitChance";       Tradeoff="ComfyTemperatureMax";TOVal=-4.0  }
        "Tidering"   = @{ Body="MoveSpeed";         Meta="CookSpeed";        Sens="NegotiationAbility";   Labor="TradePriceImprovement";Tradeoff="ArmorRating_Blunt";  TOVal=-0.06 }
        "Skymark"    = @{ Body="ResearchSpeed";     Meta="PsychicSensitivity";Sens="ShootingAccuracyPawn";Labor="GlobalLearningFactor"; Tradeoff="MeleeDodgeChance";   TOVal=-0.06 }
    }

    foreach ($gd in $gdoc.Defs.GeneDef) {
        if ($null -ne $gd.statOffsets -or $null -ne $gd.statFactors) { continue }
        $dn = [string]$gd.defName
        $cat = [string]$gd.displayCategory
        $matchedCult = $null
        foreach ($ck in $culturePrimary.Keys) {
            if ($dn -like ("INH_Gene_" + $ck + "_*")) { $matchedCult = $ck; break }
        }
        if ($null -eq $matchedCult) { $matchedCult = "Starmound" }
        $cp = $culturePrimary[$matchedCult]

        # Tier scaling based on defName suffix / H7 specialist
        $mult = 1.0
        $applyTradeoff = $false
        if ($dn -like "*_Specialized" -or $dn -like "*_Advanced") { $mult = 1.8; $applyTradeoff = $true }
        elseif ($dn -like "*_Improved" -or $dn -like "*_H7_*")    { $mult = 1.35; $applyTradeoff = $true }

        $statKey = switch ($cat) {
            "INH_BodyFrame"      { $cp.Body }
            "INH_Metabolism"     { $cp.Meta }
            "INH_Sensory"        { $cp.Sens }
            "INH_LaborAndCombat" { $cp.Labor }
            default              { $cp.Labor }
        }

        # Calibrated vanilla-safe magnitude per stat type
        $baseVal = switch ($statKey) {
            "ComfyTemperatureMax" { 6.0 }
            "ComfyTemperatureMin" { -6.0 }
            "CarryingCapacity"    { 12.0 }
            "MoveSpeed"           { 0.14 }
            "ArmorRating_Sharp"   { 0.06 }
            "PainShockThreshold"  { 0.06 }
            default               { 0.10 }
        }
        $val = [Math]::Round($baseVal * $mult, 3)

        $so = $gdoc.CreateElement("statOffsets")
        $se = $gdoc.CreateElement($statKey)
        $se.InnerText = $val.ToString([System.Globalization.CultureInfo]::InvariantCulture)
        [void]$so.AppendChild($se)

        # Design Doc Sec. 10: higher-tier specializations carry a non-hunger operational tradeoff
        if ($applyTradeoff -and $cp.Tradeoff -ne $statKey) {
            $tv = [Math]::Round($cp.TOVal * ($mult / 1.35), 3)
            $te = $gdoc.CreateElement($cp.Tradeoff)
            $te.InnerText = $tv.ToString([System.Globalization.CultureInfo]::InvariantCulture)
            [void]$so.AppendChild($te)
        }
        [void]$gd.AppendChild($so)

        # Add clean lineage exclusionTag for tier families to prevent infinite same-family stacking
        if ($null -eq $gd.exclusionTags -and $dn -match '^(INH_Gene_[A-Za-z]+_[A-Za-z0-9]+)_(Base|Improved|Advanced|Specialized)$') {
            $lineageTag = $Matches[1]
            $et = $gdoc.CreateElement("exclusionTags")
            $li = $gdoc.CreateElement("li")
            $li.InnerText = $lineageTag
            [void]$et.AppendChild($li)
            [void]$gd.AppendChild($et)
        }
        $genesEnriched++
    }
    # D16. Resolve final exclusion tags before publishing the two catalogs.
    $presetPath = Join-Path $coreDefs "Xenotypes_16.xml"
    $presets = Read-StagedXml $presetPath
    $visuals = Read-StagedXml (Join-Path $coreDefs "SpeciesBiotechVisuals.xml")
    $genesById = [Collections.Generic.Dictionary[string,System.Xml.XmlElement]]::new([StringComparer]::Ordinal)
    foreach ($gene in (@($gdoc.SelectNodes('/Defs/GeneDef')) + @($visuals.SelectNodes('/Defs/GeneDef')))) {
        $genesById.Add([string]$gene.defName, $gene)
    }
    $tierSuffix = '_(Base|Improved|Advanced|Specialized)$'
    $relaxed = 0
    foreach ($gene in $gdoc.SelectNodes('/Defs/GeneDef[prerequisite]')) {
        $id = [string]$gene.defName
        $parentId = [string]$gene.prerequisite
        if (!$genesById.ContainsKey($parentId)) { throw "Unknown prerequisite $parentId" }
        if ($id -cnotmatch $tierSuffix -or $parentId -cnotmatch $tierSuffix -or $id -ceq $parentId) { continue }
        if (($id -creplace $tierSuffix,'') -cne ($parentId -creplace $tierSuffix,'')) { continue }
        $parent = $genesById[$parentId]
        foreach ($tag in $gene.SelectNodes('exclusionTags/li')) {
            if ($tag.InnerText -and @($parent.SelectNodes('exclusionTags/li') | ForEach-Object { $_.InnerText }) -ccontains $tag.InnerText) {
                [void]$gene.RemoveChild($gene.SelectSingleNode('prerequisite'))
                $relaxed++
                break
            }
        }
    }
    $restore = @{
        INH_Xeno_FrontierExplorer = @('INH_Gene_Skymark_OxygenReserve_Base','INH_Gene_Tidering_CurrentSense_Base')
        INH_Xeno_HeavyArtificer = @('INH_Gene_Starmound_MasonryGrip_Base','INH_Gene_Forge_SmithGrip_Base')
    }
    $seenPresets = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $restored = 0
    foreach ($preset in $presets.SelectNodes('/Defs/XenotypeDef')) {
        $key = [string]$preset.defName
        if (!$seenPresets.Add($key)) { throw "Duplicate preset $key" }
        $chosen = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($node in $preset.SelectNodes('genes/li')) {
            if (!$node.InnerText -or !$chosen.Add($node.InnerText)) { throw "Invalid gene list $key" }
        }
        if (!$chosen.Count) { throw "Empty preset $key" }
        foreach ($baseId in $restore[$key]) {
            if ($chosen.Add($baseId)) {
                $added = $presets.CreateElement('li')
                $added.InnerText = $baseId
                [void]$preset.SelectSingleNode('genes').AppendChild($added)
                $restored++
            }
        }
        $tags = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($id in $chosen) {
            if (!$genesById.ContainsKey($id)) {
                if ($id.StartsWith('INH_', [StringComparison]::Ordinal)) { throw "Unknown gene $id" }
                continue
            }
            $gene = $genesById[$id]
            $required = $gene.SelectSingleNode('prerequisite')
            if ($required -and !$chosen.Contains($required.InnerText)) { throw "Missing prerequisite for $id in $key" }
            foreach ($tag in $gene.SelectNodes('exclusionTags/li')) {
                if (!$tags.Add($tag.InnerText)) { throw "Conflicting gene $id in $key" }
            }
        }
    }
    if ($seenPresets.Count -ne 16 -or !$seenPresets.Contains('INH_Xeno_FrontierExplorer') -or
        !$seenPresets.Contains('INH_Xeno_HeavyArtificer') -or $genesById.Count -ne 308 -or
        $gdoc.SelectNodes('/Defs/GeneDef/prerequisite').Count -ne 120 -or
        $relaxed -notin @(0,72) -or $restored -notin @(0,4)) { throw "Unexpected gene catalog" }
    Set-GenePresentation $gdoc $coreRoot
    Save-XmlClean $gdoc $genesPath
    Save-XmlClean $presets $presetPath
}

# ==============================================================================
# [4e-2] Give ALL 24 Cultural Buildings real functional RimWorld 1.7 comps & stats
#        + linkableFacilities patch for vanilla workbenches / research / medical beds
# ==============================================================================
$buildingSpecs = @{
    "INH_Arch_ForgeAnvil"          = @{ Beauty="2";  Facility=@{ Stat="WorkTableWorkSpeedFactor"; Val="0.10"; Dist="5" } }
    "INH_Arch_ForgeFurnace"        = @{ Ticker="Normal"; Heat=@{ PerSec="22"; MaxTemp="38" }; Glow=@{ R="5"; Col="(255,155,70,0)" } }
    "INH_Arch_ForgeGenerator"      = @{ Ticker="Normal"; PowerPlant="-850"; Heat=@{ PerSec="12"; MaxTemp="34" } }
    "INH_Arch_ForgeShieldWall"     = @{ Fill="1"; PathCost="50"; Hp="480"; Flamm="0" }
    "INH_Arch_IrontreeBed"         = @{ Clean="1";   Facility=@{ Stat="MedicalTendQualityOffset"; Val="0.06"; Dist="4" } }
    "INH_Arch_IrontreeFence"       = @{ Fill="0.55"; Passability="PassThroughOnly"; PathCost="42"; Hp="260"; Beauty="4" }
    "INH_Arch_IrontreeGreenhouse"  = @{ Ticker="Normal"; Power="220"; Glow=@{ R="7"; Col="(220,255,200,0)"; Over="5.5" } }
    "INH_Arch_IrontreeVat"         = @{ Beauty="3";  Facility=@{ Stat="WorkTableWorkSpeedFactor"; Val="0.08"; Dist="5" } }
    "INH_Arch_SkymarkBench"        = @{ Beauty="3";  Facility=@{ Stat="WorkTableWorkSpeedFactor"; Val="0.10"; Dist="5" } }
    "INH_Arch_SkymarkFrame"        = @{ Beauty="8";  Hp="200" }
    "INH_Arch_SkymarkSignal"       = @{ Ticker="Normal"; Glow=@{ R="8"; Col="(180,235,255,0)" }; Beauty="5" }
    "INH_Arch_SkymarkTower"        = @{ Ticker="Normal"; Glow=@{ R="6"; Col="(210,235,255,0)" }; Facility=@{ Stat="ResearchSpeedFactor"; Val="0.10"; Dist="8" } }
    "INH_Arch_StarmoundAnchorLamp" = @{ Ticker="Normal"; Power="25"; Glow=@{ R="12"; Col="(255,228,160,0)" }; Beauty="8" }
    "INH_Arch_StarmoundArchive"    = @{ Beauty="10"; Facility=@{ Stat="ResearchSpeedFactor"; Val="0.12"; Dist="7" } }
    "INH_Arch_StarmoundRepairBench"= @{ Beauty="3";  Facility=@{ Stat="WorkTableWorkSpeedFactor"; Val="0.10"; Dist="5" } }
    "INH_Arch_StarmoundSteleWall"  = @{ Fill="1"; PathCost="50"; Hp="560"; Beauty="6"; Flamm="0" }
    "INH_Arch_TideringBasin"       = @{ Ticker="Normal"; Beauty="12"; Clean="2"; Heat=@{ PerSec="-10"; MinTemp="18" } }
    "INH_Arch_TideringPurifier"    = @{ Ticker="Normal"; Power="85"; Clean="2"; Facility=@{ Stat="MedicalTendQualityOffset"; Val="0.05"; Dist="6" } }
    "INH_Arch_TideringRack"        = @{ Beauty="3";  Facility=@{ Stat="WorkTableWorkSpeedFactor"; Val="0.08"; Dist="5" } }
    "INH_Arch_TideringSeawall"     = @{ Fill="1"; PathCost="50"; Hp="520"; Flamm="0" }
    "INH_Arch_WhitecrownFloor"     = @{ Ticker="Normal"; Beauty="8"; Clean="1"; Heat=@{ PerSec="14"; MaxTemp="24" } }
    "INH_Arch_WhitecrownRack"      = @{ Beauty="3";  Facility=@{ Stat="WorkTableWorkSpeedFactor"; Val="0.08"; Dist="5" } }
    "INH_Arch_WhitecrownTable"     = @{ Beauty="15"; Hp="320" }
    "INH_Arch_WhitecrownWatchtower"= @{ Ticker="Normal"; Fill="0.65"; PathCost="45"; Hp="460"; Glow=@{ R="9"; Col="(255,244,210,0)" } }
}

function Set-OrAddElem([xml]$doc, $parent, [string]$tag, [string]$val) {
    $node = $parent.SelectSingleNode($tag)
    if ($null -eq $node) { $node = $doc.CreateElement($tag); [void]$parent.AppendChild($node) }
    $node.InnerText = $val
}

$buildingsEnriched = 0
foreach ($af in Get-ChildItem -LiteralPath $coreDefs -Filter "Architecture_*.xml" -File) {
    $adoc = Read-StagedXml $af.FullName
    $modified = $false
    foreach ($td in $adoc.Defs.ThingDef) {
        $dn = [string]$td.defName
        if (-not $buildingSpecs.ContainsKey($dn)) { continue }
        $sp = $buildingSpecs[$dn]
        if ($sp.Ticker)   { Set-OrAddElem $adoc $td "tickerType" $sp.Ticker }
        if ($sp.Fill)     { Set-OrAddElem $adoc $td "fillPercent" $sp.Fill }
        if ($sp.Passability) { Set-OrAddElem $adoc $td "passability" $sp.Passability }
        if ($sp.PathCost) { Set-OrAddElem $adoc $td "pathCost" $sp.PathCost }
        if ($null -ne $td.statBases) {
            if ($sp.Hp)     { Set-OrAddElem $adoc $td.statBases "MaxHitPoints" $sp.Hp }
            if ($sp.Beauty) { Set-OrAddElem $adoc $td.statBases "Beauty" $sp.Beauty }
            if ($sp.Clean)  { Set-OrAddElem $adoc $td.statBases "Cleanliness" $sp.Clean }
            if ($sp.Flamm)  { Set-OrAddElem $adoc $td.statBases "Flammability" $sp.Flamm }
            # Ensure buildings declare WorkToBuild alongside WorkToMake for RimWorld construction pacing
            if ($null -eq $td.statBases.SelectSingleNode("WorkToBuild")) {
                $wtm = $td.statBases.SelectSingleNode("WorkToMake")
                $wbVal = if ($null -ne $wtm -and -not [string]::IsNullOrWhiteSpace($wtm.InnerText)) { $wtm.InnerText } else { "800" }
                Set-OrAddElem $adoc $td.statBases "WorkToBuild" $wbVal
            }
        }
        # [4e-2b] Fix extreme ComponentIndustrial-only building costs identified by GameBalance175037 audit
        $archCostOverrides = @{
            "INH_Arch_ForgeGenerator"      = @{ Steel="90"; ComponentIndustrial="3" }
            "INH_Arch_StarmoundAnchorLamp" = @{ Steel="25"; ComponentIndustrial="1" }
            "INH_Arch_SkymarkBench"        = @{ Steel="65"; ComponentIndustrial="2" }
        }
        if ($archCostOverrides.ContainsKey($dn)) {
            $cl = $td.SelectSingleNode("costList")
            if ($null -eq $cl) { $cl = $adoc.CreateElement("costList"); [void]$td.AppendChild($cl) }
            $cl.RemoveAll()
            foreach ($ck in ($archCostOverrides[$dn].Keys | Sort-Object)) {
                Set-OrAddElem $adoc $cl $ck $archCostOverrides[$dn][$ck]
            }
        }
        $comps = $td.SelectSingleNode("comps")
        if ($null -eq $comps -and ($sp.Power -or $sp.PowerPlant -or $sp.Glow -or $sp.Heat -or $sp.Facility)) {
            $comps = $adoc.CreateElement("comps")
            [void]$td.AppendChild($comps)
        }
        # The stage builder and standalone enrichment can run in sequence.
        # Replace only the component types owned by this building specification.
        $managed = @()
        if ($sp.PowerPlant -or $sp.Power) { $managed += 'CompProperties_Power' }
        if ($sp.Glow) { $managed += 'CompProperties_Glower' }
        if ($sp.Heat) { $managed += 'CompProperties_HeatPusher' }
        if ($sp.Facility) { $managed += 'CompProperties_Facility' }
        foreach ($class in $managed) {
            foreach ($old in @($comps.SelectNodes("li[@Class='$class']"))) { [void]$comps.RemoveChild($old) }
        }
        if ($sp.PowerPlant) {
            $li = $adoc.CreateElement("li"); $li.SetAttribute("Class", "CompProperties_Power")
            Set-OrAddElem $adoc $li "compClass" "CompPowerPlant"
            Set-OrAddElem $adoc $li "basePowerConsumption" $sp.PowerPlant
            Set-OrAddElem $adoc $li "transmitsPower" "true"
            [void]$comps.AppendChild($li)
        } elseif ($sp.Power) {
            $li = $adoc.CreateElement("li"); $li.SetAttribute("Class", "CompProperties_Power")
            Set-OrAddElem $adoc $li "compClass" "CompPowerTrader"
            Set-OrAddElem $adoc $li "basePowerConsumption" $sp.Power
            [void]$comps.AppendChild($li)
        }
        if ($sp.Glow) {
            $li = $adoc.CreateElement("li"); $li.SetAttribute("Class", "CompProperties_Glower")
            Set-OrAddElem $adoc $li "glowRadius" $sp.Glow.R
            Set-OrAddElem $adoc $li "glowColor" $sp.Glow.Col
            if ($sp.Glow.Over) { Set-OrAddElem $adoc $li "overlightRadius" $sp.Glow.Over }
            [void]$comps.AppendChild($li)
        }
        if ($sp.Heat) {
            $li = $adoc.CreateElement("li"); $li.SetAttribute("Class", "CompProperties_HeatPusher")
            Set-OrAddElem $adoc $li "compClass" "CompHeatPusher"
            Set-OrAddElem $adoc $li "heatPerSecond" $sp.Heat.PerSec
            if ($sp.Heat.MaxTemp) { Set-OrAddElem $adoc $li "heatPushMaxTemperature" $sp.Heat.MaxTemp }
            if ($sp.Heat.MinTemp) { Set-OrAddElem $adoc $li "heatPushMinTemperature" $sp.Heat.MinTemp }
            [void]$comps.AppendChild($li)
        }
        if ($sp.Facility) {
            $li = $adoc.CreateElement("li"); $li.SetAttribute("Class", "CompProperties_Facility")
            $so = $adoc.CreateElement("statOffsets")
            Set-OrAddElem $adoc $so $sp.Facility.Stat $sp.Facility.Val
            [void]$li.AppendChild($so)
            Set-OrAddElem $adoc $li "maxSimultaneous" "1"
            Set-OrAddElem $adoc $li "maxDistance" $sp.Facility.Dist
            [void]$comps.AppendChild($li)
        }
        $buildingsEnriched++
        $modified = $true
    }
    if ($modified) { Save-XmlClean $adoc $af.FullName }
}

# [4e-2c] Differentiate all 6 Cultural Ranged Weapons + fix INH_Wep_TideringWaterJet ComponentIndustrial:35 outlier
$rangedSpecs = @{
    "INH_Wep_ForgeShotgun"     = @{ Proj="Bullet_Shotgun";      Sound="Shot_Shotgun";      Warmup="0.9";  Range="16"; Burst="1"; Ticks="10"; Aim=@("0.80","0.87","0.77","0.64","1.3"); Cost=@{ Steel="55"; ComponentIndustrial="2" } }
    "INH_Wep_IrontreeBlowgun"  = @{ Proj="Arrow_Short";         Sound="Bow_Small";         Warmup="0.85"; Range="22"; Burst="1"; Ticks="10"; Aim=@("0.75","0.65","0.45","0.25","2.2"); Cost=@{ WoodLog="40" } }
    "INH_Wep_SkymarkRifle"     = @{ Proj="Bullet_SniperRifle";  Sound="Shot_SniperRifle";  Warmup="2.2";  Range="40"; Burst="1"; Ticks="10"; Aim=@("0.50","0.70","0.88","0.90","2.8"); Cost=@{ Steel="60"; ComponentIndustrial="4" } }
    "INH_Wep_StarmoundEchoGun" = @{ Proj="Bullet_AssaultRifle"; Sound="Shot_AssaultRifle"; Warmup="1.4";  Range="30"; Burst="3"; Ticks="10"; Aim=@("0.60","0.70","0.65","0.55","1.3"); Cost=@{ Steel="65"; ComponentIndustrial="3" } }
    "INH_Wep_TideringWaterJet" = @{ Proj="Bullet_HeavySMG";     Sound="Shot_HeavySMG";     Warmup="1.0";  Range="23"; Burst="3"; Ticks="10"; Aim=@("0.85","0.65","0.35","0.20","1.6"); Cost=@{ Steel="55"; ComponentIndustrial="4" } }
    "INH_Wep_WhitecrownBow"    = @{ Proj="Arrow_Great";         Sound="Bow_Large";         Warmup="1.6";  Range="31"; Burst="1"; Ticks="10"; Aim=@("0.65","0.85","0.75","0.50","1.9"); Cost=@{ WoodLog="45"; Steel="15" } }
}
$rangedTuned = 0
foreach ($arsFile in Get-ChildItem -LiteralPath $coreDefs -Filter "Arsenal_*.xml" -File) {
    $arsDoc = Read-StagedXml $arsFile.FullName
    $arsMod = $false
    foreach ($td in $arsDoc.Defs.ThingDef) {
        $dn = [string]$td.defName
        if (-not $rangedSpecs.ContainsKey($dn)) { continue }
        $rs = $rangedSpecs[$dn]
        $fields722 = @("AccuracyTouch","AccuracyShort","AccuracyMedium","AccuracyLong","RangedWeapon_Cooldown")
        for ($k722 = 0; $k722 -lt 5; $k722++) {
            Set-OrAddElem $arsDoc $td.statBases $fields722[$k722] $rs.Aim[$k722]
        }
        $verbLi = $td.SelectSingleNode("verbs/li")
        if ($null -ne $verbLi) {
            Set-OrAddElem $arsDoc $verbLi "defaultProjectile" $rs.Proj
            Set-OrAddElem $arsDoc $verbLi "soundCast" $rs.Sound
            Set-OrAddElem $arsDoc $verbLi "warmupTime" $rs.Warmup
            Set-OrAddElem $arsDoc $verbLi "range" $rs.Range
            Set-OrAddElem $arsDoc $verbLi "burstShotCount" $rs.Burst
            Set-OrAddElem $arsDoc $verbLi "ticksBetweenBurstShots" $rs.Ticks
        }
        if ($rs.Cost) {
            $cl = $td.SelectSingleNode("costList")
            if ($null -eq $cl) { $cl = $arsDoc.CreateElement("costList"); [void]$td.AppendChild($cl) }
            $cl.RemoveAll()
            foreach ($ck in ($rs.Cost.Keys | Sort-Object)) {
                Set-OrAddElem $arsDoc $cl $ck $rs.Cost[$ck]
            }
        }
        $rangedTuned++
        $arsMod = $true
    }
    if ($arsMod) { Save-XmlClean $arsDoc $arsFile.FullName }
}

# Link cultural facility buildings cleanly to vanilla research benches, workbenches, and medical beds
# Another mod can remove a particular comp or supply just one of its links.
# Check each facility on each surviving list, without rewriting other entries.
$facPatchXml = '<Patch>'
function New-FacilityLinks([string[]]$benches, [string[]]$facilities) {
    $predicate = ($benches | ForEach-Object { 'defName="' + $_ + '"' }) -join ' or '
    $parent = "/Defs/ThingDef[$predicate]/comps/li[@Class='CompProperties_AffectedByFacilities']/linkableFacilities"
    foreach ($name in $facilities) {
        $xpath = "$parent[not(li='$name') and /Defs/ThingDef[defName='$name']]"
        @"
  <Operation Class="PatchOperationConditional">
    <xpath>$xpath</xpath>
    <match Class="PatchOperationAdd">
      <xpath>$xpath</xpath>
      <value><li>$name</li></value>
    </match>
  </Operation>
"@
    }
}
$facPatchXml += (New-FacilityLinks @('SimpleResearchBench','HiTechResearchBench') @('INH_Arch_StarmoundArchive','INH_Arch_SkymarkTower')) -join [Environment]::NewLine
$facPatchXml += (New-FacilityLinks @('TableMachining','ElectricSmithy','FueledSmithy','HandTailoringBench','ElectricTailoringBench') @(
    'INH_Arch_ForgeAnvil','INH_Arch_StarmoundRepairBench','INH_Arch_SkymarkBench','INH_Arch_IrontreeVat','INH_Arch_TideringRack','INH_Arch_WhitecrownRack')) -join [Environment]::NewLine
$facPatchXml += (New-FacilityLinks @('HospitalBed','Bed') @('INH_Arch_IrontreeBed','INH_Arch_TideringPurifier')) -join [Environment]::NewLine
$facPatchXml += '</Patch>'
[IO.File]::WriteAllText((Join-Path $corePatch "CultureFacilityLinks.xml"), $facPatchXml, $utf8NoBom)

# ==============================================================================
# [4f-1] Create ALL 6 Cooperative Exchange Tech Items/Buildings (Design Doc Sec. 15)
#        unlocked by the 6 INH_ExchangeResearch_* projects!
# ==============================================================================
$exchangeXml = @"
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <ThingDef ParentName="BuildingBase">
    <defName>INH_Exch_RepairBarricade</defName>
    <label>self-mending stone barricade</label>
    <description>A cooperative Starmound-Irontree defensive wall combining heavy basalt masonry with symbiotic mineral-binding moss. Very tough cover, but slow and costly to erect.</description>
    <graphicData>
      <texPath>Inheritance/Things/starmound/Architecture/INH_Arch_StarmoundSteleWall</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <altitudeLayer>Building</altitudeLayer>
    <passability>PassThroughOnly</passability>
    <fillPercent>0.75</fillPercent>
    <pathCost>48</pathCost>
    <designationCategory>Security</designationCategory>
    <researchPrerequisites><li>INH_ExchangeResearch_repair_barricade</li></researchPrerequisites>
    <statBases>
      <MaxHitPoints>720</MaxHitPoints>
      <WorkToBuild>950</WorkToBuild>
      <Flammability>0.1</Flammability>
      <Beauty>4</Beauty>
    </statBases>
    <costList>
      <Steel>20</Steel>
      <WoodLog>25</WoodLog>
    </costList>
  </ThingDef>

  <ThingDef ParentName="BuildingBase">
    <defName>INH_Exch_FiringEmplacement</defName>
    <label>spotted firing emplacement</label>
    <description>A cooperative Forge-Skymark fortified firing shelter with rangefinder optics and glowing target markers. Grants heavy cover and clear illumination for marksmen.</description>
    <graphicData>
      <texPath>Inheritance/Things/forge/Architecture/INH_Arch_ForgeShieldWall</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <tickerType>Normal</tickerType>
    <altitudeLayer>Building</altitudeLayer>
    <passability>PassThroughOnly</passability>
    <fillPercent>0.70</fillPercent>
    <pathCost>45</pathCost>
    <designationCategory>Security</designationCategory>
    <researchPrerequisites><li>INH_ExchangeResearch_firing_emplacement</li></researchPrerequisites>
    <statBases>
      <MaxHitPoints>540</MaxHitPoints>
      <WorkToBuild>1100</WorkToBuild>
      <Flammability>0</Flammability>
    </statBases>
    <costList>
      <Steel>45</Steel>
      <ComponentIndustrial>2</ComponentIndustrial>
    </costList>
    <comps>
      <li Class="CompProperties_Power"><compClass>CompPowerTrader</compClass><basePowerConsumption>45</basePowerConsumption></li>
      <li Class="CompProperties_Glower"><glowRadius>11</glowRadius><glowColor>(255,214,150,0)</glowColor></li>
    </comps>
  </ThingDef>

  <ThingDef ParentName="DoorBase">
    <defName>INH_Exch_HeavyForgedFortressDoor</defName>
    <label>heavy forged fortress door</label>
    <description>A cooperative Starmound-Forge armored bulkhead door engineered to resist siege breakers. Extremely durable, though heavy and slower to cycle without power.</description>
    <graphicData>
      <texPath>Inheritance/Things/starmound/Architecture/INH_Arch_StarmoundSteleWall</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <researchPrerequisites><li>INH_ExchangeResearch_heavy_forged_fortress_door</li></researchPrerequisites>
    <statBases>
      <MaxHitPoints>900</MaxHitPoints>
      <WorkToBuild>1600</WorkToBuild>
      <Flammability>0</Flammability>
    </statBases>
    <costList>
      <Steel>85</Steel>
      <ComponentIndustrial>3</ComponentIndustrial>
    </costList>
    <comps>
      <li Class="CompProperties_Power"><compClass>CompPowerTrader</compClass><basePowerConsumption>65</basePowerConsumption></li>
    </comps>
  </ThingDef>

  <ThingDef ParentName="BuildingBase">
    <defName>INH_Exch_PurifyingCultivationTank</defName>
    <label>purifying cultivation tank</label>
    <description>A cooperative Irontree-Tidering glazed hydro-tank that radiates clean growth light and supports nearby medical care with filtered humidity.</description>
    <graphicData>
      <texPath>Inheritance/Things/tidering/Architecture/INH_Arch_TideringPurifier</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <tickerType>Normal</tickerType>
    <altitudeLayer>Building</altitudeLayer>
    <passability>PassThroughOnly</passability>
    <designationCategory>Production</designationCategory>
    <researchPrerequisites><li>INH_ExchangeResearch_purifying_cultivation_tank</li></researchPrerequisites>
    <statBases>
      <MaxHitPoints>260</MaxHitPoints>
      <WorkToBuild>1200</WorkToBuild>
      <Beauty>10</Beauty>
      <Cleanliness>3</Cleanliness>
    </statBases>
    <costList>
      <Steel>40</Steel>
      <WoodLog>30</WoodLog>
      <ComponentIndustrial>2</ComponentIndustrial>
    </costList>
    <comps>
      <li Class="CompProperties_Power"><compClass>CompPowerTrader</compClass><basePowerConsumption>180</basePowerConsumption></li>
      <li Class="CompProperties_Glower"><glowRadius>8</glowRadius><glowColor>(190,255,230,0)</glowColor><overlightRadius>6.0</overlightRadius></li>
    </comps>
  </ThingDef>

  <ThingDef ParentName="ApparelMakeableBase">
    <defName>INH_Exch_CoastalScoutGear</defName>
    <label>coastal scout cloak</label>
    <description>A cooperative Whitecrown-Tidering weatherproof scout coat combining wind-sealed fur lining with salt-resistant glazed fabric. Great mobility and weather protection, light armor.</description>
    <graphicData>
      <texPath>Inheritance/Things/tidering/Apparel/INH_App_TideringCoat</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <recipeMaker>
      <researchPrerequisite>INH_ExchangeResearch_coastal_scout_gear</researchPrerequisite>
      <unfinishedThingDef>UnfinishedApparel</unfinishedThingDef>
      <recipeUsers><li>ElectricTailoringBench</li><li>HandTailoringBench</li></recipeUsers>
    </recipeMaker>
    <costList>
      <Cloth>65</Cloth>
      <Steel>10</Steel>
    </costList>
    <statBases>
      <MaxHitPoints>180</MaxHitPoints>
      <WorkToMake>4200</WorkToMake>
      <Mass>1.6</Mass>
      <ArmorRating_Sharp>0.24</ArmorRating_Sharp>
      <ArmorRating_Blunt>0.14</ArmorRating_Blunt>
      <Insulation_Cold>18</Insulation_Cold>
      <Insulation_Heat>12</Insulation_Heat>
      <EquipDelay>1.5</EquipDelay>
    </statBases>
    <equippedStatOffsets>
      <MoveSpeed>0.15</MoveSpeed>
      <HuntingStealth>0.15</HuntingStealth>
    </equippedStatOffsets>
    <apparel>
      <bodyPartGroups><li>Torso</li><li>Neck</li><li>Shoulders</li><li>Arms</li></bodyPartGroups>
      <wornGraphicPath>Things/Pawn/Humanlike/Apparel/Duster/Duster</wornGraphicPath>
      <layers><li>Shell</li></layers>
      <defaultOutfitTags><li>Worker</li><li>Soldier</li></defaultOutfitTags>
    </apparel>
  </ThingDef>

  <ThingDef ParentName="BuildingBase">
    <defName>INH_Exch_ObservationPatrolTower</defName>
    <label>observation patrol tower</label>
    <description>A cooperative Whitecrown-Skymark high-visibility frontier tower that illuminates perimeter approaches and assists nearby research and cartography.</description>
    <graphicData>
      <texPath>Inheritance/Things/skymark/Architecture/INH_Arch_SkymarkTower</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <tickerType>Normal</tickerType>
    <altitudeLayer>Building</altitudeLayer>
    <passability>PassThroughOnly</passability>
    <fillPercent>0.65</fillPercent>
    <pathCost>45</pathCost>
    <designationCategory>Security</designationCategory>
    <researchPrerequisites><li>INH_ExchangeResearch_observation_patrol_tower</li></researchPrerequisites>
    <statBases>
      <MaxHitPoints>520</MaxHitPoints>
      <WorkToBuild>1400</WorkToBuild>
      <Beauty>8</Beauty>
    </statBases>
    <costList>
      <Steel>55</Steel>
      <WoodLog>35</WoodLog>
      <ComponentIndustrial>2</ComponentIndustrial>
    </costList>
    <comps>
      <li Class="CompProperties_Glower"><glowRadius>14</glowRadius><glowColor>(230,244,255,0)</glowColor></li>
    </comps>
  </ThingDef>
</Defs>
"@
[IO.File]::WriteAllText((Join-Path $coreDefs "CultureExchangeItems.xml"), $exchangeXml, $utf8NoBom)

# ==============================================================================
# [4f-2] Mirror canonical JA Keyed texts into real RimWorld DefInjected XMLs
#        (60 cultural items + 6 exchange items + 18 research projects + 36 recipes)
# ==============================================================================
$jaKeyedDir = Join-Path $coreRoot "Languages\Japanese\Keyed"
$jaThingDir = Join-Path $coreRoot "Languages\Japanese\DefInjected\ThingDef"
$jaResDir   = Join-Path $coreRoot "Languages\Japanese\DefInjected\ResearchProjectDef"
New-Item -ItemType Directory -Force -Path $jaThingDir, $jaResDir | Out-Null

# 1. All 60 cultural ThingDefs + 6 Exchange ThingDefs
$thingSb = New-Object System.Text.StringBuilder
[void]$thingSb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
[void]$thingSb.AppendLine('<LanguageData>')
$seenThingKeys = @{}
foreach ($kf in Get-ChildItem -LiteralPath $jaKeyedDir -File | Where-Object { $_.Name -like 'INH_Arch_*_Keys.xml' -or $_.Name -like 'INH_Arsenal_*_Keys.xml' }) {
    $kd = Read-StagedXml $kf.FullName
    foreach ($node in $kd.LanguageData.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        $kn = [string]$node.Name
        if ($kn -match '^INH_Item_(INH_[A-Za-z0-9_]+)_(Label|Description)$') {
            $dn = $Matches[1]; $field = $Matches[2].ToLowerInvariant()
            $outKey = "$dn.$field"
            if (-not $seenThingKeys.ContainsKey($outKey)) {
                $seenThingKeys[$outKey] = $true
                $val = [System.Security.SecurityElement]::Escape($node.InnerText)
                [void]$thingSb.AppendLine("  <$outKey>$val</$outKey>")
            }
        }
    }
}
# Add canonical JA for the 6 Cooperative Exchange items
$exchJa = @(
    @("INH_Exch_RepairBarricade",         "補修防壁（星墓×鉄樹）",     "星墓の石造外殻と鉄樹の生体補修技術を組み合わせた高耐久防壁。"),
    @("INH_Exch_FiringEmplacement",       "観測連動射撃陣地（炉×空標）","炉の装甲加工と空標の測距照準を融合した照明付き射撃陣地。"),
    @("INH_Exch_HeavyForgedFortressDoor", "重鍛造要塞扉（星墓×炉）",   "星墓の要塞構造と炉の重鍛造技術を結集した高耐久装甲扉。"),
    @("INH_Exch_PurifyingCultivationTank","浄水栽培槽（鉄樹×潮環）",   "鉄樹の共生栽培と潮環の浄水技術を統合した屋内栽培灯付き設備。"),
    @("INH_Exch_CoastalScoutGear",        "沿岸斥候装具（白冠×潮環）", "白冠の防寒毛皮と潮環の防滴布地を組み合わせた軽量機動外套。"),
    @("INH_Exch_ObservationPatrolTower",  "観測哨戒塔（白冠×空標）",   "白冠の街道防衛と空標の広域観測を融合した長距離照明哨戒塔。")
)
foreach ($ej in $exchJa) {
    [void]$thingSb.AppendLine("  <$($ej[0]).label>$($ej[1])</$($ej[0]).label>")
    [void]$thingSb.AppendLine("  <$($ej[0]).description>$($ej[2])</$($ej[0]).description>")
}
[void]$thingSb.AppendLine('</LanguageData>')
[IO.File]::WriteAllText((Join-Path $jaThingDir "INH_CultureItems_JA.xml"), $thingSb.ToString(), $utf8NoBom)

# 2. All 18 ResearchProjectDefs
$resKeyPath = Join-Path $jaKeyedDir "INH_Research.xml"
if (Test-Path -LiteralPath $resKeyPath) {
    $rkd = Read-StagedXml $resKeyPath
    $resSb = New-Object System.Text.StringBuilder
    [void]$resSb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$resSb.AppendLine('<LanguageData>')
    foreach ($node in $rkd.LanguageData.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        $kn = [string]$node.Name
        if ($kn -match '^INH_ResearchText_([A-Za-z0-9_]+)_(Label|Description)$') {
            $dn = $Matches[1]; $field = $Matches[2].ToLowerInvariant()
            $val = [System.Security.SecurityElement]::Escape($node.InnerText)
            [void]$resSb.AppendLine("  <$dn.$field>$val</$dn.$field>")
        }
    }
    [void]$resSb.AppendLine('</LanguageData>')
    [IO.File]::WriteAllText((Join-Path $jaResDir "INH_Research_JA.xml"), $resSb.ToString(), $utf8NoBom)
}

# ==============================================================================
# [4f-3] World Defs: Playable City District Map (INH_CityDistrictMap) +
#        Storyteller Lira 6 Signature Cultural Events (INH_Lira_*) + JA DefInjected
# ==============================================================================
$worldRoot = Join-Path $OutputRoot "Inheritance.World"
$worldDefs = Join-Path $worldRoot "Defs\Inheritance_17"
$jaWorldWoDir  = Join-Path $worldRoot "Languages\Japanese\DefInjected\WorldObjectDef"
$jaWorldIncDir = Join-Path $worldRoot "Languages\Japanese\DefInjected\IncidentDef"
New-Item -ItemType Directory -Force -Path $worldDefs, $jaWorldWoDir, $jaWorldIncDir | Out-Null

$districtDefXml = @"
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <WorldObjectDef ParentName="StaticWorldObjectBase">
    <defName>INH_CityDistrictMap</defName>
    <label>city market &amp; civic district</label>
    <description>An accessible market and civic quarter adjacent to one of the 24 Six-Nation cities, hosting cultural architecture, local anime-species citizens, and a live cultural merchant.</description>
    <worldObjectClass>Inheritance.World.RimWorld17CityDistrictSite</worldObjectClass>
    <texture>World/WorldObjects/TribalSettlement</texture>
    <fullyExpandedInSpace>true</fullyExpandedInSpace>
    <expandingIcon>true</expandingIcon>
    <expandingIconTexture>World/WorldObjects/Expanding/Town</expandingIconTexture>
    <expandingIconPriority>15</expandingIconPriority>
    <canHaveFaction>true</canHaveFaction>
    <canBePlayerHome>false</canBePlayerHome>
    <blockExitGridUntilBattleIsWon>false</blockExitGridUntilBattleIsWon>
  </WorldObjectDef>
</Defs>
"@
[IO.File]::WriteAllText((Join-Path $worldDefs "CityDistrictMapDef.xml"), $districtDefXml, $utf8NoBom)

$districtJaXml = @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_CityDistrictMap.label>都市地区（市場・行政区）</INH_CityDistrictMap.label>
  <INH_CityDistrictMap.description>六国家24都市のいずれかに隣接する市場・行政区マップ。文化建築と現地住民・文化商人が配置され、使節を派遣して実地交易ができます。</INH_CityDistrictMap.description>
</LanguageData>
"@
[IO.File]::WriteAllText((Join-Path $jaWorldWoDir "INH_CityDistrictMap_JA.xml"), $districtJaXml, $utf8NoBom)

$liraEvents = @(
    @("INH_Lira_ArchiveSurvey",      "Starmound archive survey reward",   "星墓・旧記録調査の謝礼",       "Starmound archivists cross-referenced your logs and sent silver and masonry supplies."),
    @("INH_Lira_SeedSupply",         "Irontree seed & medicine envoy",    "鉄樹・種子と医薬の供給便",     "Irontree botanical couriers delivered hardy herbal and industrial medicine."),
    @("INH_Lira_ForgeContract",      "Forge guild joint smelting",        "炉・共同製錬と工具支給",       "Master smiths of the Forge guild delivered alloy steel and components."),
    @("INH_Lira_WhitecrownTreaty",   "Whitecrown mediation charter",      "白冠・広域条約調停使節",       "Whitecrown coalition envoys mediated regional goodwill and gifted silver."),
    @("INH_Lira_TideringFloodRelief","Tidering canal relief shipment",    "潮環・運河水運の物資便",       "Tidering waterway engineers routed chemfuel and preserved rations."),
    @("INH_Lira_SkymarkSignal",      "Skymark relay signal restored",     "空標・長距離通信の中継復旧",   "Skymark beacon observers locked onto your relay and sent plasteel and components.")
)

$incSb = New-Object System.Text.StringBuilder
[void]$incSb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
[void]$incSb.AppendLine('<Defs>')
$incJaSb = New-Object System.Text.StringBuilder
[void]$incJaSb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
[void]$incJaSb.AppendLine('<LanguageData>')
foreach ($ev in $liraEvents) {
    $evLabel = [System.Security.SecurityElement]::Escape($ev[1])
    $evJa    = [System.Security.SecurityElement]::Escape($ev[2])
    $evText  = [System.Security.SecurityElement]::Escape($ev[3])
    [void]$incSb.AppendLine('  <IncidentDef>')
    [void]$incSb.AppendLine("    <defName>$($ev[0])</defName>")
    [void]$incSb.AppendLine("    <label>$evLabel</label>")
    [void]$incSb.AppendLine('    <category>Misc</category>')
    [void]$incSb.AppendLine('    <targetTags><li>Map_PlayerHome</li></targetTags>')
    [void]$incSb.AppendLine('    <workerClass>Inheritance.World.RimWorld17LiraEventWorker</workerClass>')
    [void]$incSb.AppendLine('    <baseChance>1.8</baseChance>')
    [void]$incSb.AppendLine('    <minRefireDays>8</minRefireDays>')
    [void]$incSb.AppendLine("    <letterLabel>$evLabel</letterLabel>")
    [void]$incSb.AppendLine("    <letterText>$evText</letterText>")
    [void]$incSb.AppendLine('    <letterDef>PositiveEvent</letterDef>')
    [void]$incSb.AppendLine('  </IncidentDef>')
    [void]$incJaSb.AppendLine("  <$($ev[0]).label>$evJa</$($ev[0]).label>")
    [void]$incJaSb.AppendLine("  <$($ev[0]).letterLabel>$evJa</$($ev[0]).letterLabel>")
}
[void]$incSb.AppendLine('</Defs>')
[void]$incJaSb.AppendLine('</LanguageData>')
[IO.File]::WriteAllText((Join-Path $worldDefs "LiraSignatureIncidents.xml"), $incSb.ToString(), $utf8NoBom)
[IO.File]::WriteAllText((Join-Path $jaWorldIncDir "INH_LiraIncidents_JA.xml"), $incJaSb.ToString(), $utf8NoBom)

$dipLetterXml = @"
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <LetterDef ParentName="CustomChoiceLetterBase">
    <defName>INH_DiplomacyChoiceLetter</defName>
    <letterClass>Inheritance.World.RimWorld17DiplomacyChoiceLetter</letterClass>
    <color>(122, 180, 228)</color>
    <flashColor>(136, 198, 248)</flashColor>
    <flashInterval>30</flashInterval>
  </LetterDef>
</Defs>
"@
[IO.File]::WriteAllText((Join-Path $worldDefs "DiplomacyLetterDef.xml"), $dipLetterXml, $utf8NoBom)

# ==============================================================================
# [4f-4] Full JA DefInjected Expansion + DLC-safe LoadFolders.xml
#        (36 Recipes, 18 Hediffs, 30 Thoughts always + Biotech 302 Genes/4 Cats/16 Xenos
#         + Royalty 18 RoyalTitles + Ideology 8 Memes/8 Precepts gated by IfModActive)
# ==============================================================================
$cultureJaMap = @{
    "Starmound"="星墓"; "Irontree"="鉄樹"; "Forge"="炉";
    "Whitecrown"="白冠"; "Tidering"="潮環"; "Skymark"="空標";
    "Coalition"="六国連合"; "Preservation"="継承保存"
}

# Build map of ThingDef -> JA label from already-parsed cultural keys
$thingLabelJa = @{}
foreach ($kf in Get-ChildItem -LiteralPath $jaKeyedDir -File | Where-Object { $_.Name -like 'INH_Arch_*_Keys.xml' -or $_.Name -like 'INH_Arsenal_*_Keys.xml' }) {
    $kd = Read-StagedXml $kf.FullName
    foreach ($node in $kd.LanguageData.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        if ([string]$node.Name -match '^INH_Item_(INH_[A-Za-z0-9_]+)_Label$') {
            $thingLabelJa[$Matches[1]] = $node.InnerText
        }
    }
}

# 1) 36 RecipeDefs (Base 0-DLC safe)
$recipesPath = Join-Path $coreDefs "CultureRecipes.xml"
$jaRecipeDir = Join-Path $coreRoot "Languages\Japanese\DefInjected\RecipeDef"
New-Item -ItemType Directory -Force -Path $jaRecipeDir | Out-Null
$recipeCount = 0
if (Test-Path -LiteralPath $recipesPath) {
    $rdoc = Read-StagedXml $recipesPath
    $rsb = New-Object System.Text.StringBuilder
    [void]$rsb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$rsb.AppendLine('<LanguageData>')
    foreach ($r in $rdoc.Defs.RecipeDef) {
        $rdn = [string]$r.defName
        if ([string]::IsNullOrWhiteSpace($rdn)) { continue }
        $itemName = $rdn -replace '^INH_Recipe_',''
        $jaItem = if ($thingLabelJa.ContainsKey($itemName)) { $thingLabelJa[$itemName] } else { [string]$r.label }
        $eName = [System.Security.SecurityElement]::Escape($jaItem)
        [void]$rsb.AppendLine("  <$rdn.label>${eName}を作る</$rdn.label>")
        [void]$rsb.AppendLine("  <$rdn.description>${eName}を製作する。</$rdn.description>")
        [void]$rsb.AppendLine("  <$rdn.jobString>${eName}を製作中。</$rdn.jobString>")
        $recipeCount++
    }
    [void]$rsb.AppendLine('</LanguageData>')
    [IO.File]::WriteAllText((Join-Path $jaRecipeDir "INH_Recipes_JA.xml"), $rsb.ToString(), $utf8NoBom)
}

# 2) 18 HediffDefs (Base 0-DLC safe)
$hediffsPath = Join-Path $coreDefs "CultureHediffs.xml"
$jaHediffDir = Join-Path $coreRoot "Languages\Japanese\DefInjected\HediffDef"
New-Item -ItemType Directory -Force -Path $jaHediffDir | Out-Null
$hediffSuffixJa = @{
    "MineralPlating"    = @("鉱石外皮適応",   "鉱物質による鍛錬が斬撃への防御力を高めている。")
    "StoneFrame"        = @("石造体格適応",   "重厚な骨格鍛錬により運搬力と衝撃耐性が向上している。")
    "ExcavatorGrip"     = @("採掘把持習熟",   "石材加工と掘削に特化した握力と作業感覚。")
    "SapImmunity"       = @("樹液共生免疫",   "鉄樹の共生樹液が免疫応答と回復速度を高めている。")
    "BarkSkin"          = @("樹皮繊維皮膚",   "強靭な表皮繊維が擦過傷や毒害から身を守っている。")
    "RootedBalance"     = @("根環平衡感覚",   "森林環境での安定した足取りと植物育成の習熟。")
    "ThermalCallus"     = @("炉熱耐熱皮膚",   "鍛冶炉の高温に鍛えられた耐熱性と火傷耐性。")
    "HammerHands"       = @("鍛冶槌の腕前",   "重鍛造の反復によって培われた精密な工作力。")
    "SmelterEndurance"  = @("熔鉱持久力",     "高温環境での長時間作業を支える心肺持久力。")
    "FrostCoat"         = @("耐寒毛皮適応",   "寒冷街道での哨戒に適応した高い耐寒体質。")
    "GuardPoise"        = @("護衛隊の構え",   "白冠の護衛訓練による的確な反応速度と戦闘姿勢。")
    "RoadMarch"         = @("街道行軍鍛錬",   "長距離移動と街道警備に適応した脚力と持久力。")
    "SaltTolerance"     = @("潮風塩分耐性",   "潮環の沿岸環境と塩水に順応した強健な体質。")
    "SluiceCraft"       = @("水門整備習熟",   "銅管と浄水設備の整備に長けた手先の器用さ。")
    "WaveStride"        = @("沿岸踏破歩法",   "湿地や浅瀬でも速度を落とさない巧みな歩法。")
    "HighAltitudeLung"  = @("高地適応肺活",   "高地観測所での希薄な空気に順応した呼吸機能。")
    "SignalFocus"       = @("観測照準集中",   "長距離測量と通信管制に特化した高い集中力。")
    "WindBalance"       = @("強風平衡感覚",   "高所や強風下での精密作業を支える平衡感覚。")
}
$hediffCount = 0
if (Test-Path -LiteralPath $hediffsPath) {
    $hdoc = Read-StagedXml $hediffsPath
    $hsb = New-Object System.Text.StringBuilder
    [void]$hsb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$hsb.AppendLine('<LanguageData>')
    foreach ($h in $hdoc.Defs.HediffDef) {
        $hdn = [string]$h.defName
        if ([string]::IsNullOrWhiteSpace($hdn)) { continue }
        if ($hdn -match '^INH_Hediff_([A-Za-z]+)_([A-Za-z0-9]+)$') {
            $ck = $Matches[1]; $sk = $Matches[2]
            $cJa = if ($cultureJaMap.ContainsKey($ck)) { $cultureJaMap[$ck] } else { $ck }
            $pair = if ($hediffSuffixJa.ContainsKey($sk)) { $hediffSuffixJa[$sk] } else { @($sk, "$($cJa)の文化適応によって得られた身体的特性。") }
            [void]$hsb.AppendLine("  <$hdn.label>${cJa}・$($pair[0])</$hdn.label>")
            [void]$hsb.AppendLine("  <$hdn.description>$($pair[1])</$hdn.description>")
            $hediffCount++
        }
    }
    [void]$hsb.AppendLine('</LanguageData>')
    # The exported pack already supplies the individual translations on full builds.
    if (!(Test-Path -LiteralPath (Join-Path $jaHediffDir "INH_Hediffs.xml"))) {
        [IO.File]::WriteAllText((Join-Path $jaHediffDir "INH_Hediffs_JA.xml"), $hsb.ToString(), $utf8NoBom)
    }
}

# 3) 30 ThoughtDefs (Base 0-DLC safe)
$thoughtsPath = Join-Path $coreDefs "CultureThoughts.xml"
$jaThoughtDir = Join-Path $coreRoot "Languages\Japanese\DefInjected\ThoughtDef"
New-Item -ItemType Directory -Force -Path $jaThoughtDir | Out-Null
$thoughtSuffixJa = @{
    "FestivalJoy"               = @("文化祭の喜び",   "仲間たちと共に伝統の祭典を祝い、心が満たされた。")
    "AncestralArchitecturePride"= @("継承建築の誇り", "先人から受け継いだ建築の姿が、私たちの誇りを呼び起こす。")
    "CulturalHospitality"       = @("文化交流の温もり","他国からの温かなもてなしと交流に心が和んだ。")
    "EvacuationResolve"         = @("避難と再起の決意","困難な状況でも仲間を守り抜き、必ず立て直してみせる。")
    "SwarmDread"                = @("還元群への警戒", "辺境に迫る還元群の気配に緊張が高まっている。")
    "TreatyHope"                = @("条約締結の希望", "六国家の協調が未来への確かな希望をもたらしている。")
}
$thoughtCount = 0
if (Test-Path -LiteralPath $thoughtsPath) {
    $tdoc = Read-StagedXml $thoughtsPath
    $tsb = New-Object System.Text.StringBuilder
    [void]$tsb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$tsb.AppendLine('<LanguageData>')
    foreach ($th in $tdoc.Defs.ThoughtDef) {
        $tdn = [string]$th.defName
        if ([string]::IsNullOrWhiteSpace($tdn)) { continue }
        $cJa = "継承圏"
        $pair = @("継承圏の記憶", "この土地で積み重ねた営みが心に残っている。")
        if ($tdn -match '^INH_Thought_([A-Za-z]+)_([A-Za-z0-9]+)$') {
            $ck = $Matches[1]; $sk = $Matches[2]
            if ($cultureJaMap.ContainsKey($ck)) { $cJa = $cultureJaMap[$ck] }
            if ($thoughtSuffixJa.ContainsKey($sk)) { $pair = $thoughtSuffixJa[$sk] }
            else { $pair = @("$($cJa)の心情", "$($cJa)での出来事が強く心に残っている。") }
        }
        [void]$tsb.AppendLine("  <$tdn.stages.0.label>${cJa}・$($pair[0])</$tdn.stages.0.label>")
        [void]$tsb.AppendLine("  <$tdn.stages.0.description>$($pair[1])</$tdn.stages.0.description>")
        $thoughtCount++
    }
    [void]$tsb.AppendLine('</LanguageData>')
    if (!(Test-Path -LiteralPath (Join-Path $jaThoughtDir "INH_Thoughts.xml"))) {
        [IO.File]::WriteAllText((Join-Path $jaThoughtDir "INH_Thoughts_JA.xml"), $tsb.ToString(), $utf8NoBom)
    }
}

# Load RichLore lookup for Biotech 300 genes & 16 xenotypes
$richLoreMap = @{}
$richLorePath = Join-Path $jaKeyedDir "INH_RichLore.xml"
if (Test-Path -LiteralPath $richLorePath) {
    $rld = Read-StagedXml $richLorePath
    foreach ($node in $rld.LanguageData.ChildNodes) {
        if ($node.NodeType -eq [System.Xml.XmlNodeType]::Element) {
            $richLoreMap[[string]$node.Name] = $node.InnerText
        }
    }
}

# 4) Biotech-gated JA DefInjected (Compat/Biotech -> 4 GeneCategories, 302 Genes, 16 Xenotypes)
$bioBase = Join-Path $coreRoot "Compat\Biotech\Languages\Japanese\DefInjected"
$bioCatDir  = Join-Path $bioBase "GeneCategoryDef"
$bioGeneDir = Join-Path $bioBase "GeneDef"
$bioXenoDir = Join-Path $bioBase "XenotypeDef"
New-Item -ItemType Directory -Force -Path $bioCatDir, $bioGeneDir, $bioXenoDir | Out-Null

$catJaXml = @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_BodyFrame.label>継承圏・体格</INH_BodyFrame.label>
  <INH_LaborAndCombat.label>継承圏・労働と戦闘</INH_LaborAndCombat.label>
  <INH_Metabolism.label>継承圏・代謝</INH_Metabolism.label>
  <INH_Sensory.label>継承圏・感覚</INH_Sensory.label>
</LanguageData>
"@
[IO.File]::WriteAllText((Join-Path $bioCatDir "INH_GeneCategories_JA.xml"), $catJaXml, $utf8NoBom)

$geneKeyMap = @{}
$geneKeysPath = Join-Path $jaKeyedDir "INH_Genes_Keys.xml"
if (Test-Path -LiteralPath $geneKeysPath) {
    $gkd = Read-StagedXml $geneKeysPath
    foreach ($node in $gkd.LanguageData.ChildNodes) {
        if ($node.NodeType -eq [System.Xml.XmlNodeType]::Element) {
            $geneKeyMap[[string]$node.Name] = $node.InnerText
        }
    }
}

$geneJaCount = 0
if (Test-Path -LiteralPath $genesPath) {
    $gdoc2 = Read-StagedXml $genesPath
    $gsb = New-Object System.Text.StringBuilder
    [void]$gsb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$gsb.AppendLine('<LanguageData>')
    foreach ($g in $gdoc2.Defs.GeneDef) {
        $gdn = [string]$g.defName
        if ([string]::IsNullOrWhiteSpace($gdn)) { continue }
        $gl = if ($geneKeyMap.ContainsKey("INH_GeneLabel_$gdn")) { $geneKeyMap["INH_GeneLabel_$gdn"] } elseif ($richLoreMap.ContainsKey("INH_GeneLabel_$gdn")) { $richLoreMap["INH_GeneLabel_$gdn"] } else { [string]$g.label }
        $gd = if ($richLoreMap.ContainsKey("INH_GeneDesc_$gdn")) { $richLoreMap["INH_GeneDesc_$gdn"] } elseif ($geneKeyMap.ContainsKey("INH_GeneDesc_$gdn")) { $geneKeyMap["INH_GeneDesc_$gdn"] } else { [string]$g.description }
        $gl = Get-CompactGeneLabelJa $gdn $gl
        [void]$gsb.AppendLine("  <$gdn.label>$([System.Security.SecurityElement]::Escape($gl))</$gdn.label>")
        [void]$gsb.AppendLine("  <$gdn.description>$([System.Security.SecurityElement]::Escape($gd))</$gdn.description>")
        $geneJaCount++
    }
    # Also localize custom hair-color & anime appearance genes if present in SpeciesBiotechVisuals.xml
    $visPath = Join-Path $coreDefs "SpeciesBiotechVisuals.xml"
    if (Test-Path -LiteralPath $visPath) {
        $visText = Get-Content -LiteralPath $visPath -Raw -Encoding UTF8
        if ($visText -match 'INH_HairColor_Tidering') {
            [void]$gsb.AppendLine('  <INH_HairColor_Tidering.label>潮環の青緑髪</INH_HairColor_Tidering.label>')
            [void]$gsb.AppendLine('  <INH_HairColor_Tidering.description>潮環の民に受け継がれる澄んだ青緑の髪色。</INH_HairColor_Tidering.description>')
            $geneJaCount++
        }
        if ($visText -match 'INH_HairColor_Skymark') {
            [void]$gsb.AppendLine('  <INH_HairColor_Skymark.label>空標の象牙色の髪</INH_HairColor_Skymark.label>')
            [void]$gsb.AppendLine('  <INH_HairColor_Skymark.description>空標の民に受け継がれる、淡い金色を帯びた象牙色の髪。</INH_HairColor_Skymark.description>')
            $geneJaCount++
        }
        $appSpecs = @(
            @("Starmound","星墓"), @("Irontree","鉄樹"), @("Forge","炉"),
            @("Whitecrown","白冠"), @("Tidering","潮環"), @("Skymark","空標")
        )
        $bioFurDir  = Join-Path $bioBase "FurDef"
        $bioHeadDir = Join-Path $bioBase "HeadTypeDef"
        New-Item -ItemType Directory -Force -Path $bioFurDir, $bioHeadDir | Out-Null
        $fsb = New-Object System.Text.StringBuilder
        $hdsb = New-Object System.Text.StringBuilder
        [void]$fsb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
        [void]$fsb.AppendLine('<LanguageData>')
        [void]$hdsb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
        [void]$hdsb.AppendLine('<LanguageData>')
        foreach ($as in $appSpecs) {
            $ck = $as[0]; $cj = $as[1]
            if ($visText -match ("INH_Appearance_" + $ck)) {
                [void]$gsb.AppendLine("  <INH_Appearance_$ck.label>${cj}の容姿</INH_Appearance_$ck.label>")
                [void]$gsb.AppendLine("  <INH_Appearance_$ck.description>${cj}の民に受け継がれる固有の容姿と体格特性。</INH_Appearance_$ck.description>")
                $geneJaCount++
            }
            if ($visText -match ("INH_Fur_" + $ck)) {
                [void]$fsb.AppendLine("  <INH_Fur_$ck.label>${cj}の体躯表現</INH_Fur_$ck.label>")
            }
            if ($visText -match ("INH_Head_${ck}_Male")) {
                [void]$hdsb.AppendLine("  <INH_Head_${ck}_Male.label>${cj}・男性頭部</INH_Head_${ck}_Male.label>")
            }
            if ($visText -match ("INH_Head_${ck}_Female")) {
                [void]$hdsb.AppendLine("  <INH_Head_${ck}_Female.label>${cj}・女性頭部</INH_Head_${ck}_Female.label>")
            }
        }
        [void]$fsb.AppendLine('</LanguageData>')
        [void]$hdsb.AppendLine('</LanguageData>')
        [IO.File]::WriteAllText((Join-Path $bioFurDir "INH_Furs_JA.xml"), $fsb.ToString(), $utf8NoBom)
        [IO.File]::WriteAllText((Join-Path $bioHeadDir "INH_HeadTypes_JA.xml"), $hdsb.ToString(), $utf8NoBom)
    }
    [void]$gsb.AppendLine('</LanguageData>')
    [IO.File]::WriteAllText((Join-Path $bioGeneDir "INH_Genes_JA.xml"), $gsb.ToString(), $utf8NoBom)
}

$xenoPath = Join-Path $coreDefs "Xenotypes_16.xml"
$xenoKeyMap = @{}
$xenoKeysPath = Join-Path $jaKeyedDir "INH_Xenotypes_Keys.xml"
if (Test-Path -LiteralPath $xenoKeysPath) {
    $xkd = Read-StagedXml $xenoKeysPath
    foreach ($node in $xkd.LanguageData.ChildNodes) {
        if ($node.NodeType -eq [System.Xml.XmlNodeType]::Element) { $xenoKeyMap[[string]$node.Name] = $node.InnerText }
    }
}
$xenoJaCount = 0
if (Test-Path -LiteralPath $xenoPath) {
    $xdoc2 = Read-StagedXml $xenoPath
    $xsb = New-Object System.Text.StringBuilder
    [void]$xsb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$xsb.AppendLine('<LanguageData>')
    foreach ($x in $xdoc2.Defs.XenotypeDef) {
        $xdn = [string]$x.defName
        if ([string]::IsNullOrWhiteSpace($xdn)) { continue }
        $xl = if ($richLoreMap.ContainsKey("INH_XenoLabel_$xdn")) { $richLoreMap["INH_XenoLabel_$xdn"] } elseif ($xenoKeyMap.ContainsKey("INH_XenotypeLabel_$xdn")) { $xenoKeyMap["INH_XenotypeLabel_$xdn"] } else { [string]$x.label }
        $xd = if ($richLoreMap.ContainsKey("INH_XenoDesc_$xdn")) { $richLoreMap["INH_XenoDesc_$xdn"] } elseif ($xenoKeyMap.ContainsKey("INH_XenotypeDesc_$xdn")) { $xenoKeyMap["INH_XenotypeDesc_$xdn"] } else { [string]$x.description }
        [void]$xsb.AppendLine("  <$xdn.label>$([System.Security.SecurityElement]::Escape($xl))</$xdn.label>")
        [void]$xsb.AppendLine("  <$xdn.description>$([System.Security.SecurityElement]::Escape($xd))</$xdn.description>")
        $xenoJaCount++
    }
    [void]$xsb.AppendLine('</LanguageData>')
    [IO.File]::WriteAllText((Join-Path $bioXenoDir "INH_Xenotypes_JA.xml"), $xsb.ToString(), $utf8NoBom)
}

# 5) Royalty-gated JA DefInjected (Compat/Royalty -> 18 RoyalTitleDefs)
$royDir = Join-Path $coreRoot "Compat\Royalty\Languages\Japanese\DefInjected\RoyalTitleDef"
New-Item -ItemType Directory -Force -Path $royDir | Out-Null
$royKeyPath = Join-Path $jaKeyedDir "INH_Royalty.xml"
$royCount = 0
if (Test-Path -LiteralPath $royKeyPath) {
    $royDoc = Read-StagedXml $royKeyPath
    $rsb2 = New-Object System.Text.StringBuilder
    [void]$rsb2.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$rsb2.AppendLine('<LanguageData>')
    foreach ($node in $royDoc.LanguageData.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        $kn = [string]$node.Name
        if ($kn -match '^INH_Title_[a-z]+_[1-3]$') {
            $v = [System.Security.SecurityElement]::Escape($node.InnerText)
            [void]$rsb2.AppendLine("  <$kn.label>$v</$kn.label>")
            [void]$rsb2.AppendLine("  <$kn.labelFemale>$v</$kn.labelFemale>")
            $royCount++
        }
    }
    [void]$rsb2.AppendLine('</LanguageData>')
    [IO.File]::WriteAllText((Join-Path $royDir "INH_RoyalTitles_JA.xml"), $rsb2.ToString(), $utf8NoBom)
}

# 6) Ideology-gated JA DefInjected (Compat/Ideology -> 8 MemeDefs, 8 PreceptDefs, IssueDef, MemeGroupDef, 6 StyleCategoryDefs)
$ideoBase = Join-Path $coreRoot "Compat\Ideology\Languages\Japanese\DefInjected"
$ideoMemeDir  = Join-Path $ideoBase "MemeDef"
$ideoPrecDir  = Join-Path $ideoBase "PreceptDef"
$ideoIssueDir = Join-Path $ideoBase "IssueDef"
$ideoGrpDir   = Join-Path $ideoBase "MemeGroupDef"
$ideoStyleDir = Join-Path $ideoBase "StyleCategoryDef"
New-Item -ItemType Directory -Force -Path $ideoMemeDir, $ideoPrecDir, $ideoIssueDir, $ideoGrpDir, $ideoStyleDir | Out-Null

[IO.File]::WriteAllText((Join-Path $ideoIssueDir "INH_Issues_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_FestivalIssue.label>継承圏の文化祭典</INH_FestivalIssue.label>
</LanguageData>
"@, $utf8NoBom)

[IO.File]::WriteAllText((Join-Path $ideoGrpDir "INH_MemeGroups_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_CultureMemes.label>継承圏の伝統思想</INH_CultureMemes.label>
</LanguageData>
"@, $utf8NoBom)

[IO.File]::WriteAllText((Join-Path $ideoStyleDir "INH_Styles_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Style_Starmound.label>星墓様式</INH_Style_Starmound.label>
  <INH_Style_Irontree.label>鉄樹様式</INH_Style_Irontree.label>
  <INH_Style_Forge.label>炉様式</INH_Style_Forge.label>
  <INH_Style_Whitecrown.label>白冠様式</INH_Style_Whitecrown.label>
  <INH_Style_Tidering.label>潮環様式</INH_Style_Tidering.label>
  <INH_Style_Skymark.label>空標様式</INH_Style_Skymark.label>
</LanguageData>
"@, $utf8NoBom)
$ideoKeyPath = Join-Path $jaKeyedDir "INH_Ideology.xml"
$ideoCount = 0
if (Test-Path -LiteralPath $ideoKeyPath) {
    $idkDoc = Read-StagedXml $ideoKeyPath
    $msb = New-Object System.Text.StringBuilder
    $psb = New-Object System.Text.StringBuilder
    [void]$msb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$msb.AppendLine('<LanguageData>')
    [void]$psb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$psb.AppendLine('<LanguageData>')
    foreach ($node in $idkDoc.LanguageData.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        $kn = [string]$node.Name
        $v = [System.Security.SecurityElement]::Escape($node.InnerText)
        if ($kn -match '^(INH_Meme_[A-Za-z]+)_(Label|Description)$') {
            [void]$msb.AppendLine("  <$($Matches[1]).$($Matches[2].ToLowerInvariant())>$v</$($Matches[1]).$($Matches[2].ToLowerInvariant())>")
            $ideoCount++
        } elseif ($kn -match '^(INH_Ritual_[A-Za-z]+)_(Label|Description)$') {
            [void]$psb.AppendLine("  <$($Matches[1]).$($Matches[2].ToLowerInvariant())>$v</$($Matches[1]).$($Matches[2].ToLowerInvariant())>")
            $ideoCount++
        }
    }
    [void]$msb.AppendLine('</LanguageData>')
    [void]$psb.AppendLine('</LanguageData>')
    [IO.File]::WriteAllText((Join-Path $ideoMemeDir "INH_Memes_JA.xml"), $msb.ToString(), $utf8NoBom)
    [IO.File]::WriteAllText((Join-Path $ideoPrecDir "INH_Precepts_JA.xml"), $psb.ToString(), $utf8NoBom)
}

# HAR-optional JA DefInjected (Compat/HAR -> 6 AlienRace species ThingDefs, gated by erdelf.HumanoidAlienRaces)
$harThingDir = Join-Path $coreRoot "Compat\HAR\Languages\Japanese\DefInjected\ThingDef"
New-Item -ItemType Directory -Force -Path $harThingDir | Out-Null
[IO.File]::WriteAllText((Join-Path $harThingDir "INH_HarSpecies_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Species_Starmound.label>星墓人</INH_Species_Starmound.label>
  <INH_Species_Irontree.label>鉄樹人</INH_Species_Irontree.label>
  <INH_Species_Forge.label>炉人</INH_Species_Forge.label>
  <INH_Species_Whitecrown.label>白冠人</INH_Species_Whitecrown.label>
  <INH_Species_Tidering.label>潮環人</INH_Species_Tidering.label>
  <INH_Species_Skymark.label>空標人</INH_Species_Skymark.label>
</LanguageData>
"@, $utf8NoBom)

# Write DLC-safe LoadFolders.xml into Inheritance.Core so 0-DLC never loads Biotech/Royalty/Ideology/HAR DefInjected!
$loadFoldersXml = @"
<?xml version="1.0" encoding="utf-8"?>
<loadFolders>
  <v1.7>
    <li>/</li>
    <li IfModActive="Ludeon.RimWorld.Biotech">Compat/Biotech</li>
    <li IfModActive="Ludeon.RimWorld.Royalty">Compat/Royalty</li>
    <li IfModActive="Ludeon.RimWorld.Ideology">Compat/Ideology</li>
    <li IfModActive="erdelf.HumanoidAlienRaces">Compat/HAR</li>
    <li IfModActive="CETeam.CombatExtended">Compat/CE</li>
    <li IfModActive="Dubwise.DubsBadHygiene">Compat/Hygiene</li>
  </v1.7>
</loadFolders>
"@
[IO.File]::WriteAllText((Join-Path $coreRoot "LoadFolders.xml"), $loadFoldersXml, $utf8NoBom)

# 6b) Core Base 0-DLC-safe TaleDefs (8) & Art RulePackDefs (6)
$jaCoreTaleDir = Join-Path $coreRoot "Languages\Japanese\DefInjected\TaleDef"
$jaCoreRuleDir = Join-Path $coreRoot "Languages\Japanese\DefInjected\RulePackDef"
New-Item -ItemType Directory -Force -Path $jaCoreTaleDir, $jaCoreRuleDir | Out-Null

[IO.File]::WriteAllText((Join-Path $jaCoreTaleDir "INH_Tales_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Tale_SettlementFounded.label>継承拠点の創設</INH_Tale_SettlementFounded.label>
  <INH_Tale_CityExpanded.label>都市圏の拡張</INH_Tale_CityExpanded.label>
  <INH_Tale_TreatySigned.label>六国家条約の締結</INH_Tale_TreatySigned.label>
  <INH_Tale_TradeEstablished.label>文化交易路の開通</INH_Tale_TradeEstablished.label>
  <INH_Tale_ReliefDelivered.label>救援物資の到達</INH_Tale_ReliefDelivered.label>
  <INH_Tale_SiegeSurvived.label>還元群包囲の突破</INH_Tale_SiegeSurvived.label>
  <INH_Tale_RelicRecovered.label>古代遺産の回収</INH_Tale_RelicRecovered.label>
  <INH_Tale_LegacyPassedOn.label>次世代への継承</INH_Tale_LegacyPassedOn.label>
</LanguageData>
"@, $utf8NoBom)

[IO.File]::WriteAllText((Join-Path $jaCoreRuleDir "INH_ArtRules_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Art_Starmound.rulePack.rulesStrings>
    <li>image-&gt;石碑の上に輝く星環の意匠</li>
    <li>desc_sentence-&gt;星墓の静謐な記憶と伝統を讃えている。</li>
  </INH_Art_Starmound.rulePack.rulesStrings>
  <INH_Art_Irontree.rulePack.rulesStrings>
    <li>image-&gt;深い根を張る鉄樹の大樹</li>
    <li>desc_sentence-&gt;鉄樹の豊かな共生と伝統を讃えている。</li>
  </INH_Art_Irontree.rulePack.rulesStrings>
  <INH_Art_Forge.rulePack.rulesStrings>
    <li>image-&gt;赤熱する炉と金床の情景</li>
    <li>desc_sentence-&gt;炉の堅実な鍛造技術と誇りを讃えている。</li>
  </INH_Art_Forge.rulePack.rulesStrings>
  <INH_Art_Whitecrown.rulePack.rulesStrings>
    <li>image-&gt;雪嶺の避難所を戴く白冠の紋章</li>
    <li>desc_sentence-&gt;白冠の不屈の秩序と伝統を讃えている。</li>
  </INH_Art_Whitecrown.rulePack.rulesStrings>
  <INH_Art_Tidering.rulePack.rulesStrings>
    <li>image-&gt;港湾を囲む幾重もの潮環の波紋</li>
    <li>desc_sentence-&gt;潮環の海運と交易の伝統を讃えている。</li>
  </INH_Art_Tidering.rulePack.rulesStrings>
  <INH_Art_Skymark.rulePack.rulesStrings>
    <li>image-&gt;雲海を見渡す空標の観測塔</li>
    <li>desc_sentence-&gt;空標の測量と観測の伝統を讃えている。</li>
  </INH_Art_Skymark.rulePack.rulesStrings>
</LanguageData>
"@, $utf8NoBom)

# 7) Remaining ResearchTabDef (Core & World), World Swarm Research (6), Swarm PawnKinds (5), Cultural Incidents (8)
$jaCoreResTabDir  = Join-Path $coreRoot "Languages\Japanese\DefInjected\ResearchTabDef"
$jaWorldResTabDir = Join-Path $worldRoot "Languages\Japanese\DefInjected\ResearchTabDef"
$jaWorldResDir    = Join-Path $worldRoot "Languages\Japanese\DefInjected\ResearchProjectDef"
$jaWorldPkDir     = Join-Path $worldRoot "Languages\Japanese\DefInjected\PawnKindDef"
New-Item -ItemType Directory -Force -Path $jaCoreResTabDir, $jaWorldResTabDir, $jaWorldResDir, $jaWorldPkDir | Out-Null

[IO.File]::WriteAllText((Join-Path $jaCoreResTabDir "INH_ResearchTab_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <InheritanceResearchTab.label>継承圏</InheritanceResearchTab.label>
</LanguageData>
"@, $utf8NoBom)

[IO.File]::WriteAllText((Join-Path $jaWorldResTabDir "INH_SwarmResearchTab_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_SwarmCountermeasureTab.label>還元群対策</INH_SwarmCountermeasureTab.label>
</LanguageData>
"@, $utf8NoBom)

[IO.File]::WriteAllText((Join-Path $jaWorldResDir "INH_SwarmResearch_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Swarm_SensorSweeps.label>センサー掃討</INH_Swarm_SensorSweeps.label>
  <INH_Swarm_SensorSweeps.description>還元群の接近を早期探知するための広域センサー掃討技術を研究する。</INH_Swarm_SensorSweeps.description>
  <INH_Swarm_HardenedBulkheads.label>強化隔壁</INH_Swarm_HardenedBulkheads.label>
  <INH_Swarm_HardenedBulkheads.description>還元群の侵食・突破攻撃に耐える強化隔壁構造を研究する。</INH_Swarm_HardenedBulkheads.description>
  <INH_Swarm_PurifierRelays.label>浄化中継器</INH_Swarm_PurifierRelays.label>
  <INH_Swarm_PurifierRelays.description>還元群の汚染領域を浄化するための中継器技術を研究する。</INH_Swarm_PurifierRelays.description>
  <INH_Swarm_CoalitionComms.label>連合通信網</INH_Swarm_CoalitionComms.label>
  <INH_Swarm_CoalitionComms.description>六国家間で還元群の脅威情報を即座に共有する連合通信技術を研究する。</INH_Swarm_CoalitionComms.description>
  <INH_Swarm_CarapaceDisruptors.label>甲殻撹乱装置</INH_Swarm_CarapaceDisruptors.label>
  <INH_Swarm_CarapaceDisruptors.description>還元群の硬質外殻を弱体化させる専用撹乱技術を研究する。</INH_Swarm_CarapaceDisruptors.description>
  <INH_Swarm_CoreNeutralizer.label>中枢無力化装置</INH_Swarm_CoreNeutralizer.label>
  <INH_Swarm_CoreNeutralizer.description>還元群の中枢神経網を無力化する最終対策技術を研究する。</INH_Swarm_CoreNeutralizer.description>
</LanguageData>
"@, $utf8NoBom)

[IO.File]::WriteAllText((Join-Path $jaWorldPkDir "INH_SwarmPawnKinds_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Swarm_Scout.label>還元群・偵察体</INH_Swarm_Scout.label>
  <INH_Swarm_Sapper.label>還元群・工兵体</INH_Swarm_Sapper.label>
  <INH_Swarm_Striker.label>還元群・突撃体</INH_Swarm_Striker.label>
  <INH_Swarm_NodeCommander.label>還元群・中枢指揮体</INH_Swarm_NodeCommander.label>
  <INH_Swarm_SiegeBreaker.label>還元群・攻城破砕体</INH_Swarm_SiegeBreaker.label>
</LanguageData>
"@, $utf8NoBom)

[IO.File]::WriteAllText((Join-Path $jaWorldIncDir "INH_CulturalEvents_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Event_SeasonalFestival.label>継承圏・季節の祭典</INH_Event_SeasonalFestival.label>
  <INH_Event_TechExchangeFair.label>継承圏・技術交流会</INH_Event_TechExchangeFair.label>
  <INH_Event_DiplomaticEnvoy.label>継承圏・外交使節来訪</INH_Event_DiplomaticEnvoy.label>
  <INH_Event_TradeCaravanBoom.label>継承圏・交易好況</INH_Event_TradeCaravanBoom.label>
  <INH_Event_SupplyDisruption.label>継承圏・補給路の混乱</INH_Event_SupplyDisruption.label>
  <INH_Event_SwarmOmen.label>還元群の兆候</INH_Event_SwarmOmen.label>
  <INH_Event_SwarmRaidPressure.label>還元群の襲撃圧力</INH_Event_SwarmRaidPressure.label>
  <INH_Event_RecoveryRelief.label>継承圏・復興救援便</INH_Event_RecoveryRelief.label>
</LanguageData>
"@, $utf8NoBom)

# 8) World Base 0-DLC-safe DefInjected: 12 QuestScripts, 3 SiteParts, 10 WorldObjects (4 hubs + 6 surface relays), Diplomacy LetterDef
$jaWorldQuestDir  = Join-Path $worldRoot "Languages\Japanese\DefInjected\QuestScriptDef"
$jaWorldSiteDir   = Join-Path $worldRoot "Languages\Japanese\DefInjected\SitePartDef"
$jaWorldWoDir     = Join-Path $worldRoot "Languages\Japanese\DefInjected\WorldObjectDef"
$jaWorldLetterDir = Join-Path $worldRoot "Languages\Japanese\DefInjected\LetterDef"
New-Item -ItemType Directory -Force -Path $jaWorldQuestDir, $jaWorldSiteDir, $jaWorldWoDir, $jaWorldLetterDir | Out-Null

[IO.File]::WriteAllText((Join-Path $jaWorldQuestDir "INH_CulturalQuests_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Quest_Starmound.questNameRules.rulesStrings><li>questName-&gt;星墓の継承集会</li></INH_Quest_Starmound.questNameRules.rulesStrings>
  <INH_Quest_Starmound.questDescriptionRules.rulesStrings><li>questDescription-&gt;星墓の記録と集会を支援する。</li></INH_Quest_Starmound.questDescriptionRules.rulesStrings>
  <INH_Quest_Irontree.questNameRules.rulesStrings><li>questName-&gt;鉄樹の物資補給</li></INH_Quest_Irontree.questNameRules.rulesStrings>
  <INH_Quest_Irontree.questDescriptionRules.rulesStrings><li>questDescription-&gt;鉄樹の集落へ必要物資を届ける。</li></INH_Quest_Irontree.questDescriptionRules.rulesStrings>
  <INH_Quest_Forge.questNameRules.rulesStrings><li>questName-&gt;炉の鍛造委託</li></INH_Quest_Forge.questNameRules.rulesStrings>
  <INH_Quest_Forge.questDescriptionRules.rulesStrings><li>questDescription-&gt;炉の工房からの鍛造委託を達成する。</li></INH_Quest_Forge.questDescriptionRules.rulesStrings>
  <INH_Quest_Whitecrown.questNameRules.rulesStrings><li>questName-&gt;白冠の特使護衛</li></INH_Quest_Whitecrown.questNameRules.rulesStrings>
  <INH_Quest_Whitecrown.questDescriptionRules.rulesStrings><li>questDescription-&gt;白冠から派遣された特使を支援する。</li></INH_Quest_Whitecrown.questDescriptionRules.rulesStrings>
  <INH_Quest_Tidering.questNameRules.rulesStrings><li>questName-&gt;潮環の港湾交易</li></INH_Quest_Tidering.questNameRules.rulesStrings>
  <INH_Quest_Tidering.questDescriptionRules.rulesStrings><li>questDescription-&gt;潮環の交易便交換を支援する。</li></INH_Quest_Tidering.questDescriptionRules.rulesStrings>
  <INH_Quest_Skymark.questNameRules.rulesStrings><li>questName-&gt;空標の観測調査</li></INH_Quest_Skymark.questNameRules.rulesStrings>
  <INH_Quest_Skymark.questDescriptionRules.rulesStrings><li>questDescription-&gt;空標の高地観測調査に協力する。</li></INH_Quest_Skymark.questDescriptionRules.rulesStrings>
  <INH_Quest_CoalitionCouncil.questNameRules.rulesStrings><li>questName-&gt;六国家連合会議</li></INH_Quest_CoalitionCouncil.questNameRules.rulesStrings>
  <INH_Quest_CoalitionCouncil.questDescriptionRules.rulesStrings><li>questDescription-&gt;六国家すべてが参加する連合会議を支援する。</li></INH_Quest_CoalitionCouncil.questDescriptionRules.rulesStrings>
  <INH_Quest_CoalitionRelief.questNameRules.rulesStrings><li>questName-&gt;六国家合同救援</li></INH_Quest_CoalitionRelief.questNameRules.rulesStrings>
  <INH_Quest_CoalitionRelief.questDescriptionRules.rulesStrings><li>questDescription-&gt;六国家間の合同救援活動を調整する。</li></INH_Quest_CoalitionRelief.questDescriptionRules.rulesStrings>
  <INH_Quest_CoalitionDefense.questNameRules.rulesStrings><li>questName-&gt;六国家合同防衛</li></INH_Quest_CoalitionDefense.questNameRules.rulesStrings>
  <INH_Quest_CoalitionDefense.questDescriptionRules.rulesStrings><li>questDescription-&gt;六国家の合同防衛戦を支援する。</li></INH_Quest_CoalitionDefense.questDescriptionRules.rulesStrings>
  <INH_Quest_SwarmSurvey.questNameRules.rulesStrings><li>questName-&gt;還元群拠点の事前調査</li></INH_Quest_SwarmSurvey.questNameRules.rulesStrings>
  <INH_Quest_SwarmSurvey.questDescriptionRules.rulesStrings><li>questDescription-&gt;浄化に向けて還元群の拠点を調査する。</li></INH_Quest_SwarmSurvey.questDescriptionRules.rulesStrings>
  <INH_Quest_SwarmPurification.questNameRules.rulesStrings><li>questName-&gt;還元群汚染地の浄化</li></INH_Quest_SwarmPurification.questNameRules.rulesStrings>
  <INH_Quest_SwarmPurification.questDescriptionRules.rulesStrings><li>questDescription-&gt;還元群に侵食された領域を浄化する。</li></INH_Quest_SwarmPurification.questDescriptionRules.rulesStrings>
  <INH_Quest_SwarmRecovery.questNameRules.rulesStrings><li>questName-&gt;浄化地帯の再建支援</li></INH_Quest_SwarmRecovery.questNameRules.rulesStrings>
  <INH_Quest_SwarmRecovery.questDescriptionRules.rulesStrings><li>questDescription-&gt;還元群から解放された土地の復興を支援する。</li></INH_Quest_SwarmRecovery.questDescriptionRules.rulesStrings>
</LanguageData>
"@, $utf8NoBom)

[IO.File]::WriteAllText((Join-Path $jaWorldSiteDir "INH_SiteParts_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_CityDistrictVisit.label>文化都市・市街区訪問</INH_CityDistrictVisit.label>
  <INH_CityDistrictVisit.description>六国家の文化都市市街区を訪れ、現地商人や代表使節と直接交流できる区画。</INH_CityDistrictVisit.description>
  <INH_RefugeeCamp.label>継承圏・避難民キャンプ</INH_RefugeeCamp.label>
  <INH_RefugeeCamp.description>包囲や災害から逃れた市民が一時的に身を寄せる避難所。</INH_RefugeeCamp.description>
  <INH_CulturalRelayBeacon.label>文化中継ビーコン</INH_CulturalRelayBeacon.label>
  <INH_CulturalRelayBeacon.description>六国家間の通信と測量信号を結ぶ地上中継設備。</INH_CulturalRelayBeacon.description>
</LanguageData>
"@, $utf8NoBom)

[IO.File]::WriteAllText((Join-Path $jaWorldWoDir "INH_WorldHubsAndRelays_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_AgriculturalVillage.label>継承圏・農村拠点</INH_AgriculturalVillage.label>
  <INH_AgriculturalVillage.description>食料と農産物を供給する継承圏の農村集落。</INH_AgriculturalVillage.description>
  <INH_MiningOutpost.label>継承圏・採掘前哨</INH_MiningOutpost.label>
  <INH_MiningOutpost.description>鉱石と石材を採掘する継承圏の前哨基地。</INH_MiningOutpost.description>
  <INH_TradingPost.label>継承圏・交易宿場</INH_TradingPost.label>
  <INH_TradingPost.description>各国の隊商が行き交う継承圏の交易中継地。</INH_TradingPost.description>
  <INH_Waystation.label>継承圏・中継駅</INH_Waystation.label>
  <INH_Waystation.description>長距離移動の補給と休息を支える中継拠点。</INH_Waystation.description>
  <INH_SurfaceRelay_starmound.label>星墓・高地地上リレー</INH_SurfaceRelay_starmound.label>
  <INH_SurfaceRelay_starmound.description>星墓勢力圏に設置された継承圏の高地通信リレー。</INH_SurfaceRelay_starmound.description>
  <INH_SurfaceRelay_irontree.label>鉄樹・高地地上リレー</INH_SurfaceRelay_irontree.label>
  <INH_SurfaceRelay_irontree.description>鉄樹勢力圏に設置された継承圏の高地通信リレー。</INH_SurfaceRelay_irontree.description>
  <INH_SurfaceRelay_forge.label>炉・高地地上リレー</INH_SurfaceRelay_forge.label>
  <INH_SurfaceRelay_forge.description>炉勢力圏に設置された継承圏の高地通信リレー。</INH_SurfaceRelay_forge.description>
  <INH_SurfaceRelay_whitecrown.label>白冠・高地地上リレー</INH_SurfaceRelay_whitecrown.label>
  <INH_SurfaceRelay_whitecrown.description>白冠勢力圏に設置された継承圏の高地通信リレー。</INH_SurfaceRelay_whitecrown.description>
  <INH_SurfaceRelay_tidering.label>潮環・高地地上リレー</INH_SurfaceRelay_tidering.label>
  <INH_SurfaceRelay_tidering.description>潮環勢力圏に設置された継承圏の高地通信リレー。</INH_SurfaceRelay_tidering.description>
  <INH_SurfaceRelay_skymark.label>空標・高地地上リレー</INH_SurfaceRelay_skymark.label>
  <INH_SurfaceRelay_skymark.description>空標勢力圏に設置された継承圏の高地通信リレー。</INH_SurfaceRelay_skymark.description>
</LanguageData>
"@, $utf8NoBom)

[IO.File]::WriteAllText((Join-Path $jaWorldLetterDir "INH_Letters_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_DiplomacyChoiceLetter.label>継承圏・外交選択書簡</INH_DiplomacyChoiceLetter.label>
</LanguageData>
"@, $utf8NoBom)

# 9) World Odyssey-gated JA DefInjected (Compat/Odyssey via Inheritance.World/LoadFolders.xml)
$odySiteDir = Join-Path $worldRoot "Compat\Odyssey\Languages\Japanese\DefInjected\SitePartDef"
$odyWoDir   = Join-Path $worldRoot "Compat\Odyssey\Languages\Japanese\DefInjected\WorldObjectDef"
New-Item -ItemType Directory -Force -Path $odySiteDir, $odyWoDir | Out-Null

[IO.File]::WriteAllText((Join-Path $odySiteDir "INH_OdysseySiteParts_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_AncientRelicSite.label>継承圏・古代遺跡地点</INH_AncientRelicSite.label>
  <INH_AncientRelicSite.description>軌道スキャンにより発見された継承圏時代の古代遺産地点。</INH_AncientRelicSite.description>
</LanguageData>
"@, $utf8NoBom)

[IO.File]::WriteAllText((Join-Path $odyWoDir "INH_OdysseyRelays_JA.xml"), @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_OrbitalRelay_starmound.label>星墓・軌道リレー</INH_OrbitalRelay_starmound.label>
  <INH_OrbitalRelay_starmound.description>星墓勢力圏の上空を周回する継承圏の軌道通信リレー。</INH_OrbitalRelay_starmound.description>
  <INH_OrbitalRelay_irontree.label>鉄樹・軌道リレー</INH_OrbitalRelay_irontree.label>
  <INH_OrbitalRelay_irontree.description>鉄樹勢力圏の上空を周回する継承圏の軌道通信リレー。</INH_OrbitalRelay_irontree.description>
  <INH_OrbitalRelay_forge.label>炉・軌道リレー</INH_OrbitalRelay_forge.label>
  <INH_OrbitalRelay_forge.description>炉勢力圏の上空を周回する継承圏の軌道通信リレー。</INH_OrbitalRelay_forge.description>
  <INH_OrbitalRelay_whitecrown.label>白冠・軌道リレー</INH_OrbitalRelay_whitecrown.label>
  <INH_OrbitalRelay_whitecrown.description>白冠勢力圏の上空を周回する継承圏の軌道通信リレー。</INH_OrbitalRelay_whitecrown.description>
  <INH_OrbitalRelay_tidering.label>潮環・軌道リレー</INH_OrbitalRelay_tidering.label>
  <INH_OrbitalRelay_tidering.description>潮環勢力圏の上空を周回する継承圏の軌道通信リレー。</INH_OrbitalRelay_tidering.description>
  <INH_OrbitalRelay_skymark.label>空標・軌道リレー</INH_OrbitalRelay_skymark.label>
  <INH_OrbitalRelay_skymark.description>空標勢力圏の上空を周回する継承圏の軌道通信リレー。</INH_OrbitalRelay_skymark.description>
</LanguageData>
"@, $utf8NoBom)

$worldLoadFoldersXml = @"
<?xml version="1.0" encoding="utf-8"?>
<loadFolders>
  <v1.7>
    <li>/</li>
    <li IfModActive="Ludeon.RimWorld.Odyssey">Compat/Odyssey</li>
    <li IfModActive="CETeam.CombatExtended">Compat/CE</li>
    <li IfModActive="Jaxe.RimHUD">Compat/RimHUD</li>
    <li IfModActive="OskarPotocki.VanillaFactionsExpanded.Core">Compat/VEF</li>
  </v1.7>
</loadFolders>
"@
[IO.File]::WriteAllText((Join-Path $worldRoot "LoadFolders.xml"), $worldLoadFoldersXml, $utf8NoBom)

Write-Host "[4e/5] Enriched $genesEnriched genes, $buildingsEnriched buildings (+WorkToBuild & fixed ComponentIndustrial costs), $rangedTuned differentiated ranged weapons, 6 Exchange items, CityDistrictMapDef, DiplomacyLetterDef, 6 Lira events, and NEAR-100% DLC-gated JA DefInjected (Core + World Odyssey gate)."

$previewScript = Join-Path $PSScriptRoot "Build-WorkshopPreviews.ps1"
if (Test-Path -LiteralPath $previewScript) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $previewScript -StagingRoot $OutputRoot
}

# The generator also exports item and gene keys in RichLore. Keep one owner
# per key, using the same gene description precedence as DefInjected above.
foreach ($lang in 'English','Japanese') {
    $keyDir = Join-Path $coreRoot "Languages\$lang\Keyed"
    $richPath = Join-Path $keyDir 'INH_RichLore.xml'
    if (!(Test-Path -LiteralPath $richPath)) { continue }
    $rich = Read-StagedXml $richPath
    $overlap = @{}
    foreach ($node in $rich.SelectNodes('/LanguageData/*')) {
        if ($node.Name -cmatch '^INH_(GeneLabel|GeneDesc|Item)_') { $overlap.Add($node.Name,$node) }
    }
    if (!$overlap.Count) { continue }
    $merged = 0
    foreach ($file in Get-ChildItem -LiteralPath $keyDir -Filter '*_Keys.xml' -File) {
        if ($file.Name -notmatch '^INH_(Genes_|Arch_|Arsenal_)') { continue }
        $pack = Read-StagedXml $file.FullName
        $changed = $false
        foreach ($node in $pack.SelectNodes('/LanguageData/*')) {
            $other = $overlap[$node.Name]
            if (!$other -or $node.Name -cne $other.Name) { continue }
            if ($node.Name -clike 'INH_GeneDesc_*') {
                $node.InnerText = $other.InnerText
                $changed = $true
            }
            [void]$rich.DocumentElement.RemoveChild($other)
            $merged++
        }
        if ($changed) { Save-XmlClean $pack $file.FullName }
    }
    if ($merged) { Save-XmlClean $rich $richPath }
    Write-Host "KEYED_MERGE $lang overlaps=$merged"
}
& "$PSScriptRoot\Install-ReviewedContent.ps1" -OutputRoot $OutputRoot
& "$PSScriptRoot\Test-ExactMetabolismRebalance_Wave10.ps1" -StagedRoot $OutputRoot
