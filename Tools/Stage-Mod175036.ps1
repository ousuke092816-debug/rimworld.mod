[CmdletBinding()]
param(
    [string]$OutputRoot = "C:\Inheritance\work\staging-mods-175036",
    [string]$GeneratedPacksDir = "C:\Inheritance\work\generated-packs-175033",
    [string]$ProcessedArtDir = "C:\Inheritance\Art\Processed\Textures",
    [switch]$IncludeGeneratedContent = $true,
    [switch]$SkipBuild,
    [switch]$SkipPackExport
)

$ErrorActionPreference = "Stop"
. "$PSScriptRoot\Read-StagedXml.ps1"
$projectRoot = Split-Path $PSScriptRoot -Parent
$buildScript = Join-Path $PSScriptRoot "Build-StagedAssemblies.ps1"
$exportScript = Join-Path $projectRoot "Build\Export-ContentPacks.ps1"
$sourceModsDir = Join-Path $projectRoot "Mods"

Write-Host "=== Inheritance Sphere 1.7.5041 Non-Destructive Staging Builder ==="
Write-Host "OutputRoot: $OutputRoot (source Mods/ is NEVER modified)"

# 1. Build 1.7 DLLs into isolated build output
$buildOut = Join-Path $OutputRoot "_build_dlls"
if (-not $SkipBuild) {
    Write-Host "[1/5] Building RimWorld 1.7 DLLs (Core, World, Colony)..."
    & powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -OutputDir $buildOut
    if ($LASTEXITCODE -ne 0) { throw "Build-1.7.ps1 failed with exit code $LASTEXITCODE" }
}

# 2. Content pack export (fail-closed)
if (-not $SkipPackExport -and (Test-Path -LiteralPath $exportScript)) {
    Write-Host "[2/5] Exporting generated XML packs to $GeneratedPacksDir..."
    & powershell -NoProfile -ExecutionPolicy Bypass -File $exportScript -OutputDir $GeneratedPacksDir
    if ($LASTEXITCODE -ne 0) {
        throw "Export-ContentPacks.ps1 failed with exit code $LASTEXITCODE"
    }
}

# 3. Prepare clean staging mod folders (copying read-only from Mods/ as base)
Write-Host "[3/5] Assembling staging Mods (Inheritance.Core, Inheritance.World, Inheritance.Colony)..."
$modNames = @("Inheritance.Core", "Inheritance.World", "Inheritance.Colony")
foreach ($mod in $modNames) {
    $srcMod = Join-Path $sourceModsDir $mod
    $dstMod = Join-Path $OutputRoot $mod
    if (Test-Path -LiteralPath $dstMod) { Remove-Item -LiteralPath $dstMod -Recurse -Force }
    Copy-Item -LiteralPath $srcMod -Destination $dstMod -Recurse -Force

    # Copy newly compiled 1.7 DLL into Assemblies/
    $asmDir = Join-Path $dstMod "Assemblies"
    New-Item -ItemType Directory -Force -Path $asmDir | Out-Null
    $dllPath = Join-Path $buildOut ($mod + ".dll")
    if (Test-Path -LiteralPath $dllPath) {
        Copy-Item -LiteralPath $dllPath -Destination (Join-Path $asmDir ($mod + ".dll")) -Force
    }

    # Upgrade staged About.xml ONLY (never source Mods/) to RimWorld 1.7 / 0.8.0-rc1
    $aboutPath = Join-Path $dstMod "About\About.xml"
    if (Test-Path -LiteralPath $aboutPath) {
        $aboutXml = Get-Content -LiteralPath $aboutPath -Raw -Encoding UTF8
        $aboutXml = $aboutXml -replace '<supportedVersions>\s*<li>1\.6</li>\s*</supportedVersions>', '<supportedVersions><li>1.7</li></supportedVersions>'
        $aboutXml = $aboutXml -replace '<modVersion>0\.4\.(16|17|18)</modVersion>', '<modVersion>0.8.0-rc1</modVersion>'
        $aboutXml = $aboutXml -replace '継承圏 — Core 0\.4\.13', '継承圏 — Core'
        Set-Content -LiteralPath $aboutPath -Value $aboutXml -Encoding UTF8
    }
}

# 3b. Optionally mount verified batch129b generated 688 Defs + 3 Patches + EN/JA Languages
if ($IncludeGeneratedContent) {
    Write-Host "[3b/5] Mounting verified 1.7.5041 generated content (688 Defs + 3 Patches + EN/JA)..."
    $batchDir = if (Test-Path -LiteralPath (Join-Path $GeneratedPacksDir "batch129b-verified")) { Join-Path $GeneratedPacksDir "batch129b-verified" } elseif (Test-Path -LiteralPath (Join-Path $GeneratedPacksDir "batch129b")) { Join-Path $GeneratedPacksDir "batch129b" } else { $GeneratedPacksDir }
    $coreDst = Join-Path $OutputRoot "Inheritance.Core"
    $worldDst = Join-Path $OutputRoot "Inheritance.World"
    function Copy-StagedPackFile([string]$src, [string]$dst) {
        if (-not (Test-Path -LiteralPath $src)) { throw "Missing generated content artifact: $src" }
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dst) | Out-Null
        Copy-Item -LiteralPath $src -Destination $dst -Force
    }
    $cultures = @("Forge", "Irontree", "Skymark", "Starmound", "Tidering", "Whitecrown")
    foreach ($c in $cultures) {
        Copy-StagedPackFile (Join-Path $batchDir "Inheritance.Architecture.$c\Defs\ThingDefs\Inheritance_Architecture_$c.xml") (Join-Path $coreDst "Defs\Inheritance_17\Architecture_$c.xml")
        Copy-StagedPackFile (Join-Path $batchDir "Inheritance.Arsenal.$c\Defs\ThingDefs\Inheritance_Arsenal_$c.xml") (Join-Path $coreDst "Defs\Inheritance_17\Arsenal_$c.xml")
        Copy-StagedPackFile (Join-Path $batchDir "Inheritance.Architecture.$c\Languages\English\Keyed\Inheritance_Content_${c}_Keys.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Arch_${c}_Keys.xml")
        Copy-StagedPackFile (Join-Path $batchDir "Inheritance.Architecture.$c\Languages\Japanese\Keyed\Inheritance_Content_${c}_Keys.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Arch_${c}_Keys.xml")
        Copy-StagedPackFile (Join-Path $batchDir "Inheritance.Arsenal.$c\Languages\English\Keyed\Inheritance_Content_${c}_Keys.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Arsenal_${c}_Keys.xml")
        Copy-StagedPackFile (Join-Path $batchDir "Inheritance.Arsenal.$c\Languages\Japanese\Keyed\Inheritance_Content_${c}_Keys.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Arsenal_${c}_Keys.xml")
        Copy-StagedPackFile (Join-Path $batchDir "Inheritance.Species.$c\Languages\English\Keyed\Inheritance_Species_${c}_Keys.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Species_${c}_Keys.xml")
        Copy-StagedPackFile (Join-Path $batchDir "Inheritance.Species.$c\Languages\Japanese\Keyed\Inheritance_Species_${c}_Keys.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Species_${c}_Keys.xml")
    }
    Copy-StagedPackFile (Join-Path $batchDir "Inheritance.Genes\Defs\GeneDefs\Inheritance_Genes_300.xml") (Join-Path $coreDst "Defs\Inheritance_17\Genes_300.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Inheritance.Genes\Defs\XenotypeDefs\Inheritance_Xenotypes_16.xml") (Join-Path $coreDst "Defs\Inheritance_17\Xenotypes_16.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Inheritance.Genes\Languages\English\Keyed\Inheritance_Genes_Keys.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Genes_Keys.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Inheritance.Genes\Languages\Japanese\Keyed\Inheritance_Genes_Keys.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Genes_Keys.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Inheritance.Genes\Languages\English\Keyed\Inheritance_Xenotypes_Keys.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Xenotypes_Keys.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Inheritance.Genes\Languages\Japanese\Keyed\Inheritance_Xenotypes_Keys.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Xenotypes_Keys.xml")
    Copy-StagedPackFile (Join-Path $batchDir "CultureCatalogue\Recipes.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureRecipes.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Research\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureResearch.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Research\Scenarios.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureScenarios.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Ideology\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureIdeology.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Style\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureStyles.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Royalty\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureTitles.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Thoughts\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureThoughts.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Hediffs\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureHediffs.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Backstories\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureBackstories.xml")
    Copy-StagedPackFile (Join-Path $batchDir "NeedAndJoy\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureNeedAndJoy.xml")
    Copy-StagedPackFile (Join-Path $batchDir "ArtTale\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureArtAndTales.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Appearance\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\SpeciesHarOptional.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Patches\IdeologyStyles.xml") (Join-Path $coreDst "Patches\IdeologyStyles.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Research\Languages\English.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Research.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Research\Languages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Research.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Research\ScenarioLanguages\English.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Scenarios.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Research\ScenarioLanguages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Scenarios.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Ideology\Keyed\English.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Ideology.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Ideology\Keyed\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Ideology.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Royalty\Languages\English.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Royalty.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Royalty\Languages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Royalty.xml")
    Copy-StagedPackFile (Join-Path $batchDir "ArtTale\Languages\English.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_ArtTale.xml")
    Copy-StagedPackFile (Join-Path $batchDir "ArtTale\Languages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_ArtTale.xml")
    Copy-StagedPackFile (Join-Path $batchDir "RichLore\Keyed\English.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_RichLore.xml")
    Copy-StagedPackFile (Join-Path $batchDir "RichLore\Keyed\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_RichLore.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Thoughts\Languages\English.xml") (Join-Path $coreDst "Languages\English\DefInjected\ThoughtDef\INH_Thoughts.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Thoughts\Languages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\DefInjected\ThoughtDef\INH_Thoughts.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Hediffs\Languages\English.xml") (Join-Path $coreDst "Languages\English\DefInjected\HediffDef\INH_Hediffs.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Hediffs\Languages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\DefInjected\HediffDef\INH_Hediffs.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Backstories\Languages\English.xml") (Join-Path $coreDst "Languages\English\DefInjected\BackstoryDef\INH_Backstories.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Backstories\Languages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\DefInjected\BackstoryDef\INH_Backstories.xml")
    Copy-StagedPackFile (Join-Path $batchDir "NeedAndJoy\JoyLanguages\English.xml") (Join-Path $coreDst "Languages\English\DefInjected\JoyKindDef\INH_JoyKinds.xml")
    Copy-StagedPackFile (Join-Path $batchDir "NeedAndJoy\JoyLanguages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\DefInjected\JoyKindDef\INH_JoyKinds.xml")
    Copy-StagedPackFile (Join-Path $batchDir "NeedAndJoy\RoomRoleLanguages\English.xml") (Join-Path $coreDst "Languages\English\DefInjected\RoomRoleDef\INH_RoomRoles.xml")
    Copy-StagedPackFile (Join-Path $batchDir "NeedAndJoy\RoomRoleLanguages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\DefInjected\RoomRoleDef\INH_RoomRoles.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Faction\Defs.xml") (Join-Path $worldDst "Defs\Inheritance_17\FactionsAndIncidents.xml")
    Copy-StagedPackFile (Join-Path $batchDir "WorldObjects\Defs.xml") (Join-Path $worldDst "Defs\Inheritance_17\WorldObjectsAndSites.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Traders\Defs.xml") (Join-Path $worldDst "Defs\Inheritance_17\CultureTraders.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Quests\Defs.xml") (Join-Path $worldDst "Defs\Inheritance_17\CulturalQuests.xml")
    Copy-StagedPackFile (Join-Path $batchDir "SwarmResearch\Defs.xml") (Join-Path $worldDst "Defs\Inheritance_17\SwarmResearch.xml")
    Copy-StagedPackFile (Join-Path $batchDir "OdysseyRelays\Defs.xml") (Join-Path $worldDst "Defs\Inheritance_17\OdysseyRelays.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Patches\MainTab.xml") (Join-Path $worldDst "Patches\MainTab.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Patches\CultureTraders.xml") (Join-Path $worldDst "Patches\CultureTraders.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Faction\Languages\English.xml") (Join-Path $worldDst "Languages\English\Keyed\INH_Factions.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Faction\Languages\Japanese.xml") (Join-Path $worldDst "Languages\Japanese\Keyed\INH_Factions.xml")
    Copy-StagedPackFile (Join-Path $batchDir "WorldObjects\Languages\English.xml") (Join-Path $worldDst "Languages\English\Keyed\INH_WorldObjects.xml")
    Copy-StagedPackFile (Join-Path $batchDir "WorldObjects\Languages\Japanese.xml") (Join-Path $worldDst "Languages\Japanese\Keyed\INH_WorldObjects.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Quests\Languages\English.xml") (Join-Path $worldDst "Languages\English\Keyed\INH_Quests.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Quests\Languages\Japanese.xml") (Join-Path $worldDst "Languages\Japanese\Keyed\INH_Quests.xml")
    Copy-StagedPackFile (Join-Path $batchDir "SwarmResearch\Languages\English.xml") (Join-Path $worldDst "Languages\English\Keyed\INH_SwarmResearch.xml")
    Copy-StagedPackFile (Join-Path $batchDir "SwarmResearch\Languages\Japanese.xml") (Join-Path $worldDst "Languages\Japanese\Keyed\INH_SwarmResearch.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Diplomacy\Keyed\English.xml") (Join-Path $worldDst "Languages\English\Keyed\INH_Diplomacy.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Diplomacy\Keyed\Japanese.xml") (Join-Path $worldDst "Languages\Japanese\Keyed\INH_Diplomacy.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Traders\Languages\English.xml") (Join-Path $worldDst "Languages\English\DefInjected\TraderKindDef\INH_Traders.xml")
    Copy-StagedPackFile (Join-Path $batchDir "Traders\Languages\Japanese.xml") (Join-Path $worldDst "Languages\Japanese\DefInjected\TraderKindDef\INH_Traders.xml")
}

# 4. Copy processed custom art PNGs (if any exist) into Inheritance.Core/Textures
Write-Host "[4/5] Copying processed art textures (if available)..."
$copiedArt = 0
if (Test-Path -LiteralPath $ProcessedArtDir) {
    $coreTexDst = Join-Path $OutputRoot "Inheritance.Core\Textures"
    $pngs = Get-ChildItem -LiteralPath $ProcessedArtDir -Recurse -Filter "*.png" -File -ErrorAction SilentlyContinue
    foreach ($p in $pngs) {
        $rel = $p.FullName.Substring($ProcessedArtDir.Length).TrimStart('\', '/')
        $target = Join-Path $coreTexDst $rel
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
        Copy-Item -LiteralPath $p.FullName -Destination $target -Force
        $copiedArt++
    }
}

# 4b. Auto-wire any custom item/building PNGs into staged ThingDefs (<texPath> switch from vanilla fallback)
$wiredCustomDefs = 0
if ($IncludeGeneratedContent -and $copiedArt -gt 0) {
    $coreTexRoot = Join-Path $OutputRoot "Inheritance.Core\Textures"
    $coreDefsDir = Join-Path $OutputRoot "Inheritance.Core\Defs\Inheritance_17"
    $thingXmlFiles = Get-ChildItem -LiteralPath $coreDefsDir -File -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -like "Architecture_*.xml" -or $_.Name -like "Arsenal_*.xml" }
    foreach ($xf in $thingXmlFiles) {
        $doc = Read-StagedXml $xf.FullName
        $changed = $false
        foreach ($td in $doc.Defs.ThingDef) {
            $dn = [string]$td.defName
            if ([string]::IsNullOrWhiteSpace($dn)) { continue }
            $matchPng = Get-ChildItem -LiteralPath (Join-Path $coreTexRoot "Inheritance\Things") -Recurse -Filter ($dn + ".png") -File -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($null -ne $matchPng -and $null -ne $td.graphicData) {
                $relNoExt = $matchPng.FullName.Substring($coreTexRoot.Length).TrimStart('\', '/') -replace '\\', '/'
                $relNoExt = [System.IO.Path]::ChangeExtension($relNoExt, $null).TrimEnd('.')
                $td.graphicData.texPath = $relNoExt
                if ($null -ne $td.graphicData.graphicClass) {
                    $td.graphicData.graphicClass = "Graphic_Single"
                }
                $wiredCustomDefs++
                $changed = $true
            }
            if ($null -ne $td.apparel) {
                $wornDir = Join-Path $coreTexRoot ("Inheritance\WornApparel\" + $dn)
                if (Test-Path -LiteralPath $wornDir -PathType Container) {
                    $wornPath = "Inheritance/WornApparel/$dn/$dn"
                    $existingWorn = $td.apparel.SelectSingleNode("wornGraphicPath")
                    if ($null -eq $existingWorn) {
                        $we = $doc.CreateElement("wornGraphicPath"); $we.InnerText = $wornPath; [void]$td.apparel.AppendChild($we)
                    } else { $existingWorn.InnerText = $wornPath }
                    # Keep anime hair & species horns/ears visible under open headgear (goggles/helm/hood)
                    if ($dn -in @('INH_App_SkymarkGoggles','INH_App_WhitecrownHelm','INH_App_IrontreeHood')) {
                        $existingFlags = $td.apparel.SelectSingleNode("renderSkipFlags")
                        if ($null -eq $existingFlags) {
                            $rse = $doc.CreateElement("renderSkipFlags")
                            $li = $doc.CreateElement("li"); $li.InnerText = "None"
                            [void]$rse.AppendChild($li)
                            [void]$td.apparel.AppendChild($rse)
                        }
                    }
                    $changed = $true
                }
            }
        }
        if ($changed) {
            $settings = New-Object System.Xml.XmlWriterSettings
            $settings.Indent = $true
            $settings.Encoding = New-Object System.Text.UTF8Encoding($false)
            $writer = [System.Xml.XmlWriter]::Create($xf.FullName, $settings)
            try { $doc.Save($writer) } finally { $writer.Close() }
        }
    }
    Write-Host "[4b/5] Auto-wired $wiredCustomDefs custom PNG textures into staged ThingDefs."
}

# 4c. Auto-wire all 72 custom anime species Head/Body PNGs + optional 36 custom anime Hair PNGs
#     into native Biotech HeadTypeDefs + FurDefs + HairDefs + Appearance/HairColor GeneDefs
#     + real stats on the 24 core racial genes + rich racial & personal genes for all 16 Xenotypes + custom Xenotype icons
$wiredSpeciesCount = 0
$wiredAnimeHairCount = 0
if ($IncludeGeneratedContent -and $copiedArt -gt 0) {
    Add-Type -AssemblyName System.Drawing
    $coreTexRoot = Join-Path $OutputRoot "Inheritance.Core\Textures"
    $coreDefsDir = Join-Path $OutputRoot "Inheritance.Core\Defs\Inheritance_17"
    $xenoIconOutDir = Join-Path $coreTexRoot "Inheritance\UI\Xenotypes"
    New-Item -ItemType Directory -Force -Path $xenoIconOutDir | Out-Null

    $speciesSpecs = @(
        @{
            Key="starmound"; Pascal="Starmound"; LabelJa="星墓の外観"; LabelEn="starmound appearance"
            HairColorGene="Hair_MidBlack"; CustomHairColor=$null; RingColor=@(218,185,110)
            HairTones=@("(65, 58, 73)", "(78, 69, 79)", "(88, 80, 96)", "(74, 67, 89)", "(58, 53, 65)")
            FemaleHairColorGene="Hair_SnowWhite"; FemaleHairTones=@("(245, 236, 238)", "(255, 244, 237)", "(224, 215, 226)", "(239, 236, 246)", "(235, 219, 219)")
            ExtraGenes=@("Body_Standard","Beard_NoBeardOnly","Robust","DarkVision","AptitudeStrong_Mining","AptitudeStrong_Construction","MoveSpeed_Slow","AptitudePoor_Plants","AptitudePoor_Animals")
        },
        @{
            Key="irontree"; Pascal="Irontree"; LabelJa="鉄樹の外観"; LabelEn="irontree appearance"
            HairColorGene="Hair_DarkBrown"; CustomHairColor=$null; RingColor=@(138,196,92)
            HairTones=@("(133, 85, 55)", "(115, 72, 48)", "(169, 112, 74)", "(152, 91, 57)", "(142, 98, 68)")
            ExtraGenes=@("Body_Standard","Beard_NoBeardOnly","Immunity_Strong","KindInstinct","AptitudeStrong_Plants","AptitudeStrong_Medicine","FireWeakness","AptitudePoor_Mining","AptitudePoor_Shooting")
        },
        @{
            Key="forge"; Pascal="Forge"; LabelJa="炉の外観"; LabelEn="forge appearance"
            HairColorGene="Hair_InkBlack"; CustomHairColor=$null; RingColor=@(242,146,72)
            HairTones=@("(46, 43, 50)", "(59, 54, 65)", "(51, 54, 66)", "(63, 48, 47)", "(39, 38, 43)")
            ExtraGenes=@("Body_Standard","Beard_NoBeardOnly","FireResistant","MaxTemp_SmallIncrease","AptitudeRemarkable_Crafting","MinTemp_SmallIncrease","Sleepy","AptitudePoor_Artistic","AptitudePoor_Social")
        },
        @{
            Key="whitecrown"; Pascal="Whitecrown"; LabelJa="白冠の外観"; LabelEn="whitecrown appearance"
            HairColorGene="Hair_SnowWhite"; CustomHairColor=$null; RingColor=@(224,234,248)
            HairTones=@("(255, 254, 252)", "(247, 249, 255)", "(242, 239, 251)", "(255, 243, 239)", "(231, 238, 250)")
            ExtraGenes=@("Body_Standard","Beard_NoBeardOnly","MinTemp_LargeDecrease","MeleeDamage_Strong","AptitudeStrong_Melee","AptitudeStrong_Social","Aggression_Aggressive","MaxTemp_SmallDecrease","AptitudeTerrible_Plants","AptitudePoor_Cooking","AptitudeStrong_Animals")
        },
        @{
            Key="tidering"; Pascal="Tidering"; LabelJa="潮環の外観"; LabelEn="tidering appearance"
            HairColorGene="INH_HairColor_Tidering"; CustomHairColor="(36, 108, 124)"; RingColor=@(84,210,218)
            HairTones=@("(36, 108, 124)", "(31, 84, 95)", "(52, 133, 140)", "(44, 102, 104)", "(61, 144, 150)")
            ExtraGenes=@("Body_Standard","Beard_NoBeardOnly","MoveSpeed_Quick","WebbedPhalanges","AptitudeStrong_Cooking","AptitudeStrong_Animals","Beauty_Pretty","Delicate","AptitudeTerrible_Mining","AptitudePoor_Construction")
        },
        @{
            Key="skymark"; Pascal="Skymark"; LabelJa="空標の外観"; LabelEn="skymark appearance"
            HairColorGene="INH_HairColor_Skymark"; CustomHairColor="(238, 232, 214)"; RingColor=@(244,234,196)
            HairTones=@("(249, 236, 205)", "(255, 242, 222)", "(244, 224, 187)", "(252, 235, 211)", "(238, 232, 214)")
            ExtraGenes=@("Body_Standard","Beard_NoBeardOnly","PsychicAbility_Enhanced","Learning_Fast","AptitudeStrong_Intellectual","AptitudeStrong_Shooting","Delicate","MeleeDamage_Weak","AptitudeTerrible_Melee","AptitudePoor_Mining")
        }
    )

    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$sb.AppendLine('<Defs>')
    $hairSb = New-Object System.Text.StringBuilder
    [void]$hairSb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$hairSb.AppendLine('<Defs>')
    $wiredByPascal = @{}
    $specByPascal = @{}
    $hasCustomHairByPascal = @{}

    foreach ($sp in $speciesSpecs) {
        $k = $sp.Key; $p = $sp.Pascal
        $mHead = Join-Path $coreTexRoot "Inheritance\Species\$k\Head\Male_AverageNormal_south.png"
        $fHead = Join-Path $coreTexRoot "Inheritance\Species\$k\Head\Female_AverageNormal_south.png"
        $mBody = Join-Path $coreTexRoot "Inheritance\Species\$k\Body\Male_south.png"
        $fBody = Join-Path $coreTexRoot "Inheritance\Species\$k\Body\Female_south.png"
        if (-not ((Test-Path -LiteralPath $mHead) -and (Test-Path -LiteralPath $fHead) -and (Test-Path -LiteralPath $mBody) -and (Test-Path -LiteralPath $fBody))) {
            continue
        }
        $wiredByPascal[$p] = "INH_Appearance_$p"
        $specByPascal[$p] = $sp
        $wiredSpeciesCount++

        # Generate crisp 128x128 circular anime portrait icon for XenotypeDef picker
        $iconFile = Join-Path $xenoIconOutDir ("INH_Xeno_$p.png")
        $headSrc = [System.Drawing.Bitmap]::new($fHead)
        try {
            $ico = New-Object System.Drawing.Bitmap(128, 128, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            $g = [System.Drawing.Graphics]::FromImage($ico)
            try {
                $g.Clear([System.Drawing.Color]::Transparent)
                $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
                $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $bgBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(220, 34, 40, 50))
                $g.FillEllipse($bgBrush, 6, 6, 116, 116)
                $bgBrush.Dispose()
                # Draw zoomed face centered inside emblem
                $path = New-Object System.Drawing.Drawing2D.GraphicsPath
                $path.AddEllipse(8, 8, 112, 112)
                $g.SetClip($path)
                $g.DrawImage($headSrc, (New-Object System.Drawing.Rectangle(-22, -18, 172, 172)))
                $g.ResetClip()
                $path.Dispose()
                $rc = $sp.RingColor
                $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(245, $rc[0], $rc[1], $rc[2]), 5.0)
                $g.DrawEllipse($pen, 6, 6, 116, 116)
                $pen.Dispose()
            } finally { $g.Dispose() }
            $ico.Save($iconFile, [System.Drawing.Imaging.ImageFormat]::Png)
            $ico.Dispose()
        } finally { $headSrc.Dispose() }

        # Detect whether custom anime hair PNGs exist (either legacy per-species OR new 16-style Catalog)
        $mHairPng = Join-Path $coreTexRoot "Inheritance\Hair\$k\Male_south.png"
        $fHairPng = Join-Path $coreTexRoot "Inheritance\Hair\$k\Female_south.png"
        $hasCatalogHair = Test-Path -LiteralPath (Join-Path $coreTexRoot "Inheritance\Hair\Catalog\INH_Hair_H01_Starmound_Female_south.png")
        $hasCustomHair = (Test-Path -LiteralPath $mHairPng) -and (Test-Path -LiteralPath $fHairPng)
        $hasCustomHairByPascal[$p] = ($hasCustomHair -or $hasCatalogHair)
        if ($hasCustomHair) {
            $wiredAnimeHairCount += 2
            [void]$hairSb.AppendLine("  <HairDef>")
            [void]$hairSb.AppendLine("    <defName>INH_Hair_${p}_Male</defName>")
            [void]$hairSb.AppendLine("    <label>$k anime style (male)</label>")
            [void]$hairSb.AppendLine("    <styleGender>Male</styleGender>")
            [void]$hairSb.AppendLine("    <texPath>Inheritance/Hair/$k/Male</texPath>")
            [void]$hairSb.AppendLine("    <styleTags>")
            [void]$hairSb.AppendLine("      <li>INH_Hair_$p</li>")
            [void]$hairSb.AppendLine("      <li>INH_AnimeHair</li>")
            [void]$hairSb.AppendLine("    </styleTags>")
            [void]$hairSb.AppendLine("  </HairDef>")
            [void]$hairSb.AppendLine("  <HairDef>")
            [void]$hairSb.AppendLine("    <defName>INH_Hair_${p}_Female</defName>")
            [void]$hairSb.AppendLine("    <label>$k anime style (female)</label>")
            [void]$hairSb.AppendLine("    <styleGender>Female</styleGender>")
            [void]$hairSb.AppendLine("    <texPath>Inheritance/Hair/$k/Female</texPath>")
            [void]$hairSb.AppendLine("    <styleTags>")
            [void]$hairSb.AppendLine("      <li>INH_Hair_$p</li>")
            [void]$hairSb.AppendLine("      <li>INH_AnimeHair</li>")
            [void]$hairSb.AppendLine("    </styleTags>")
            [void]$hairSb.AppendLine("  </HairDef>")
        }

        # Custom culture hair color gene if needed (e.g., Tidering sea-teal, Skymark ivory-gold)
        if ($null -ne $sp.CustomHairColor) {
            [void]$sb.AppendLine("  <GeneDef MayRequire=`"Ludeon.RimWorld.Biotech`">")
            [void]$sb.AppendLine("    <defName>$($sp.HairColorGene)</defName>")
            [void]$sb.AppendLine("    <label>$k hair color</label>")
            [void]$sb.AppendLine("    <description>Signature natural hair pigment of the $p lineage.</description>")
            [void]$sb.AppendLine("    <biostatCpx>0</biostatCpx>")
            [void]$sb.AppendLine("    <biostatMet>0</biostatMet>")
            [void]$sb.AppendLine("    <displayCategory>Cosmetic</displayCategory>")
            [void]$sb.AppendLine("    <displayOrderInCategory>460</displayOrderInCategory>")
            [void]$sb.AppendLine("    <iconPath>UI/Icons/Genes/Gene_HairColor</iconPath>")
            # A real hair-color slot prevents the generator from applying a second,
            # unrelated pigment. These two dyes are not global random hair colors.
            [void]$sb.AppendLine("    <endogeneCategory>HairColor</endogeneCategory>")
            [void]$sb.AppendLine("    <selectionWeight>0</selectionWeight>")
            [void]$sb.AppendLine("    <canGenerateInGeneSet>false</canGenerateInGeneSet>")
            [void]$sb.AppendLine("    <passOnDirectly>false</passOnDirectly>")
            [void]$sb.AppendLine("    <hairColorOverride>$($sp.CustomHairColor)</hairColorOverride>")
            [void]$sb.AppendLine("    <exclusionTags><li>HairColor</li></exclusionTags>")
            [void]$sb.AppendLine("  </GeneDef>")
        }

        [void]$sb.AppendLine("  <HeadTypeDef ParentName=`"AverageBase`" MayRequire=`"Ludeon.RimWorld.Biotech`">")
        [void]$sb.AppendLine("    <defName>INH_Head_${p}_Male</defName>")
        [void]$sb.AppendLine("    <graphicPath>Inheritance/Species/$k/Head/Male_AverageNormal</graphicPath>")
        [void]$sb.AppendLine("    <gender>Male</gender>")
        [void]$sb.AppendLine("    <randomChosen>false</randomChosen>")
        [void]$sb.AppendLine("    <requiredGenes><li>INH_Appearance_$p</li></requiredGenes>")
        [void]$sb.AppendLine("  </HeadTypeDef>")

        [void]$sb.AppendLine("  <HeadTypeDef ParentName=`"AverageBase`" MayRequire=`"Ludeon.RimWorld.Biotech`">")
        [void]$sb.AppendLine("    <defName>INH_Head_${p}_Female</defName>")
        [void]$sb.AppendLine("    <graphicPath>Inheritance/Species/$k/Head/Female_AverageNormal</graphicPath>")
        [void]$sb.AppendLine("    <gender>Female</gender>")
        [void]$sb.AppendLine("    <randomChosen>false</randomChosen>")
        [void]$sb.AppendLine("    <requiredGenes><li>INH_Appearance_$p</li></requiredGenes>")
        [void]$sb.AppendLine("  </HeadTypeDef>")

        [void]$sb.AppendLine("  <FurDef MayRequire=`"Ludeon.RimWorld.Biotech`">")
        [void]$sb.AppendLine("    <defName>INH_Fur_$p</defName>")
        [void]$sb.AppendLine("    <noGraphic>true</noGraphic>")
        [void]$sb.AppendLine("    <bodyTypeGraphicPaths>")
        [void]$sb.AppendLine("      <Male>Inheritance/Species/$k/Body/Male</Male>")
        [void]$sb.AppendLine("      <Female>Inheritance/Species/$k/Body/Female</Female>")
        [void]$sb.AppendLine("      <Hulk>Inheritance/Species/$k/Body/Male</Hulk>")
        [void]$sb.AppendLine("      <Fat>Inheritance/Species/$k/Body/Male</Fat>")
        [void]$sb.AppendLine("      <Thin>Inheritance/Species/$k/Body/Female</Thin>")
        if (Test-Path -LiteralPath (Join-Path $coreTexRoot "Inheritance\Species\$k\Body\Child_south.png")) {
            [void]$sb.AppendLine("      <Child>Inheritance/Species/$k/Body/Child</Child>")
        } else {
            [void]$sb.AppendLine("      <Child>Inheritance/Species/$k/Body/Female</Child>")
        }
        if (Test-Path -LiteralPath (Join-Path $coreTexRoot "Inheritance\Species\$k\Body\Baby_south.png")) {
            [void]$sb.AppendLine("      <Baby>Inheritance/Species/$k/Body/Baby</Baby>")
        } else {
            [void]$sb.AppendLine("      <Baby>Inheritance/Species/$k/Body/Female</Baby>")
        }
        [void]$sb.AppendLine("    </bodyTypeGraphicPaths>")
        [void]$sb.AppendLine("  </FurDef>")

        [void]$sb.AppendLine("  <GeneDef MayRequire=`"Ludeon.RimWorld.Biotech`">")
        [void]$sb.AppendLine("    <defName>INH_Appearance_$p</defName>")
        [void]$sb.AppendLine("    <label>$($sp.LabelEn)</label>")
        [void]$sb.AppendLine("    <description>Custom full-color anime species appearance for $p.</description>")
        [void]$sb.AppendLine("    <biostatCpx>0</biostatCpx>")
        [void]$sb.AppendLine("    <biostatMet>0</biostatMet>")
        [void]$sb.AppendLine("    <displayCategory>Cosmetic</displayCategory>")
        [void]$sb.AppendLine("    <displayOrderInCategory>450</displayOrderInCategory>")
        [void]$sb.AppendLine("    <iconPath>Inheritance/UI/Xenotypes/INH_Xeno_$p</iconPath>")
        [void]$sb.AppendLine("    <skinColorOverride>(255, 255, 255)</skinColorOverride>")
        if ($hasCatalogHair) {
            # The catalog is neutral. Use one shared, generation-only handler for
            # each appearance and all presets (including specialists) using it.
            [void]$sb.AppendLine("    <geneClass>Inheritance.Core.RimWorld17SpeciesAppearanceGene</geneClass>")
            [void]$sb.AppendLine("    <modExtensions>")
            [void]$sb.AppendLine('      <li Class="Inheritance.Core.SpeciesHairPalette">')
            [void]$sb.AppendLine("        <pigment>$($sp.HairColorGene)</pigment>")
            [void]$sb.AppendLine("        <tones><li>$($sp.HairTones -join '</li><li>')</li></tones>")
            if ($sp.FemaleHairColorGene) {
                [void]$sb.AppendLine("        <femalePigment>$($sp.FemaleHairColorGene)</femalePigment>")
                [void]$sb.AppendLine("        <femaleTones><li>$($sp.FemaleHairTones -join '</li><li>')</li></femaleTones>")
            }
            [void]$sb.AppendLine("      </li>")
            [void]$sb.AppendLine("    </modExtensions>")
            [void]$sb.AppendLine("    <hairTagFilter>")
            [void]$sb.AppendLine("      <whitelist>true</whitelist>")
            [void]$sb.AppendLine("      <tags><li>INH_Hair_$p</li><li>INH_Hair_Sphere</li></tags>")
            [void]$sb.AppendLine("    </hairTagFilter>")
            [void]$sb.AppendLine("    <exclusionTags><li>Fur</li><li>SkinColorOverride</li><li>HairStyle</li></exclusionTags>")
        } elseif ($hasCustomHair) {
            [void]$sb.AppendLine("    <hairColorOverride>(255, 255, 255)</hairColorOverride>")
            [void]$sb.AppendLine("    <hairTagFilter>")
            [void]$sb.AppendLine("      <whitelist>true</whitelist>")
            [void]$sb.AppendLine("      <tags><li>INH_Hair_$p</li></tags>")
            [void]$sb.AppendLine("    </hairTagFilter>")
            [void]$sb.AppendLine("    <exclusionTags><li>Fur</li><li>SkinColorOverride</li><li>HairStyle</li><li>HairColor</li></exclusionTags>")
        } else {
            [void]$sb.AppendLine("    <hairTagFilter>")
            [void]$sb.AppendLine("      <whitelist>true</whitelist>")
            [void]$sb.AppendLine("      <tags><li>HairLong</li></tags>")
            [void]$sb.AppendLine("    </hairTagFilter>")
            [void]$sb.AppendLine("    <exclusionTags><li>Fur</li><li>SkinColorOverride</li><li>HairStyle</li></exclusionTags>")
        }
        [void]$sb.AppendLine("    <forcedHeadTypes>")
        [void]$sb.AppendLine("      <li>INH_Head_${p}_Male</li>")
        [void]$sb.AppendLine("      <li>INH_Head_${p}_Female</li>")
        [void]$sb.AppendLine("    </forcedHeadTypes>")
        [void]$sb.AppendLine("    <fur>INH_Fur_$p</fur>")
        [void]$sb.AppendLine("    <tattoosVisible>false</tattoosVisible>")
        [void]$sb.AppendLine("    <renderNodeProperties>")
        [void]$sb.AppendLine("      <li>")
        [void]$sb.AppendLine("        <debugLabel>INH_Body_$p</debugLabel>")
        [void]$sb.AppendLine("        <nodeClass>Inheritance.Core.RimWorld17SpeciesBodyNode</nodeClass>")
        [void]$sb.AppendLine("        <workerClass>Inheritance.Core.RimWorld17SpeciesBodyWorker</workerClass>")
        [void]$sb.AppendLine("        <baseLayer>5</baseLayer>")
        [void]$sb.AppendLine("        <rotDrawMode>Fresh, Rotting</rotDrawMode>")
        [void]$sb.AppendLine("        <colorType>Skin</colorType>")
        [void]$sb.AppendLine("        <parentTagDef>Body</parentTagDef>")
        [void]$sb.AppendLine("      </li>")
        if (Test-Path -LiteralPath (Join-Path $coreTexRoot "Inheritance\Species\$k\Head\Child_south.png")) {
            [void]$sb.AppendLine(@"
      <li>
        <debugLabel>INH_ChildHead_$p</debugLabel>
        <nodeClass>Inheritance.Core.RimWorld17SpeciesChildHeadNode</nodeClass>
        <workerClass>Inheritance.Core.RimWorld17SpeciesChildHeadWorker</workerClass>
        <texPath>Inheritance/Species/$k/Head</texPath>
        <parentTagDef>Head</parentTagDef>
        <baseLayer>51</baseLayer>
        <rotDrawMode>Fresh, Rotting</rotDrawMode>
      </li>
"@)
        }
        if (Test-Path -LiteralPath (Join-Path $coreTexRoot "Inheritance\Features\$k\Male_south.png")) {
            foreach ($sex in 'Male','Female') {
                foreach ($face in 'south','east','north') {
                    if (!(Test-Path -LiteralPath (Join-Path $coreTexRoot "Inheritance\Features\$k\$($sex)_$face.png"))) { throw "Incomplete $k features" }
                }
            }
            [void]$sb.AppendLine(@"
      <li>
        <debugLabel>INH_Features_$p</debugLabel>
        <nodeClass>PawnRenderNode_AttachmentHead</nodeClass>
        <workerClass>PawnRenderNodeWorker_FlipWhenCrawling</workerClass>
        <texPath>Inheritance/Features/$k/Male</texPath>
        <texPathFemale>Inheritance/Features/$k/Female</texPathFemale>
        <parentTagDef>Head</parentTagDef>
        <baseLayer>63</baseLayer>
        <rotDrawMode>Fresh, Rotting</rotDrawMode>
      </li>
"@)
        }
        [void]$sb.AppendLine(@"
      <li MayRequire="Ludeon.RimWorld.Ideology">
        <debugLabel>INH_CoveredHead_$p</debugLabel>
        <workerClass>Inheritance.Core.RimWorld17CoveredHeadWorker</workerClass>
        <parentTagDef>Head</parentTagDef>
        <useGraphic>false</useGraphic>
        <rotDrawMode>Fresh, Rotting</rotDrawMode>
      </li>
"@)
        [void]$sb.AppendLine("    </renderNodeProperties>")
        [void]$sb.AppendLine("  </GeneDef>")
    }
    [void]$sb.AppendLine('</Defs>')
    [void]$hairSb.AppendLine('</Defs>')

    if ($wiredSpeciesCount -gt 0) {
        $visXmlPath = Join-Path $coreDefsDir "SpeciesBiotechVisuals.xml"
        [IO.File]::WriteAllText($visXmlPath, $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))

        # Register on the head parent, leaving the vanilla worker and any
        # subworkers supplied by other mods in place. Loaded only with Biotech.
        $headPatchDir = Join-Path $OutputRoot "Inheritance.Core\Compat\Biotech\Patches"
        New-Item -ItemType Directory -Force -Path $headPatchDir | Out-Null
        $headNode = 'Defs/PawnRenderTreeDef[defName="Humanlike"]/root/children/li[tagDef="Head"]'
        $headWorker = "Inheritance.Core.RimWorld17SpeciesHeadAlignment"
        $rootNode = 'Defs/PawnRenderTreeDef[defName="Humanlike"]/root'
        $scaleWorker = "Inheritance.Core.RimWorld17SpeciesPhysiqueScale"
        $headPatch = @"
<?xml version="1.0" encoding="utf-8"?>
<Patch>
  <Operation Class="PatchOperationConditional">
    <xpath>$headNode/subworkerClasses</xpath>
    <match Class="PatchOperationAdd">
      <xpath>$headNode/subworkerClasses</xpath>
      <value><li>$headWorker</li></value>
    </match>
    <nomatch Class="PatchOperationAdd">
      <xpath>$headNode</xpath>
      <value><subworkerClasses><li>$headWorker</li></subworkerClasses></value>
    </nomatch>
  </Operation>
  <Operation Class="PatchOperationConditional">
    <xpath>$rootNode/subworkerClasses</xpath>
    <match Class="PatchOperationAdd">
      <xpath>$rootNode/subworkerClasses</xpath>
      <value><li>$scaleWorker</li></value>
    </match>
    <nomatch Class="PatchOperationAdd">
      <xpath>$rootNode</xpath>
      <value><subworkerClasses><li>$scaleWorker</li></subworkerClasses></value>
    </nomatch>
  </Operation>
</Patch>
"@
        [IO.File]::WriteAllText((Join-Path $headPatchDir "SpeciesHeadAlignment.xml"), $headPatch, (New-Object System.Text.UTF8Encoding($false)))

        $hairXmlPath = Join-Path $coreDefsDir "SpeciesAnimeHairDefs.xml"
        if ($wiredAnimeHairCount -gt 0) {
            [IO.File]::WriteAllText($hairXmlPath, $hairSb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
        } elseif (Test-Path -LiteralPath $hairXmlPath) {
            Remove-Item -Force -LiteralPath $hairXmlPath
        }

        # Grant real mechanical statOffsets to the 24 core cultural racial genes in staged Genes_300.xml
        $coreGeneStats = @{
            "INH_Gene_Starmound_StrataFrame_Base"    = @{ ArmorRating_Sharp="0.08"; ArmorRating_Blunt="0.10" }
            "INH_Gene_Starmound_MineralReserve_Base" = @{ ComfyTemperatureMin="-5"; CarryingCapacity="15" }
            "INH_Gene_Starmound_FaultHearing_Base"   = @{ MiningSpeed="0.15"; MiningYield="0.10" }
            "INH_Gene_Starmound_MasonryGrip_Base"    = @{ ConstructionSpeed="0.15" }
            "INH_Gene_Irontree_BarkFrame_Base"       = @{ ImmunityGainSpeed="0.12" }
            "INH_Gene_Irontree_NutrientCycle_Base"   = @{ MedicalTendQuality="0.10" }
            "INH_Gene_Irontree_SporeSense_Base"      = @{ PlantHarvestYield="0.15" }
            "INH_Gene_Irontree_CultivatorGrip_Base"  = @{ PlantWorkSpeed="0.15" }
            "INH_Gene_Forge_FurnaceFrame_Base"       = @{ ComfyTemperatureMax="8"; ArmorRating_Heat="0.15" }
            "INH_Gene_Forge_ThermalReserve_Base"     = @{ GeneralLaborSpeed="0.12" }
            "INH_Gene_Forge_EmberVision_Base"        = @{ SmeltingSpeed="0.20" }
            "INH_Gene_Forge_SmithGrip_Base"          = @{ WorkSpeedGlobal="0.10" }
            "INH_Gene_Whitecrown_SnowFrame_Base"     = @{ ComfyTemperatureMin="-8" }
            "INH_Gene_Whitecrown_WinterReserve_Base" = @{ MeleeHitChance="0.12" }
            "INH_Gene_Whitecrown_DriftHearing_Base"  = @{ HuntingStealth="0.15" }
            "INH_Gene_Whitecrown_SentinelGrip_Base"  = @{ SocialImpact="0.12" }
            "INH_Gene_Tidering_TideFrame_Base"       = @{ TradePriceImprovement="0.10"; MoveSpeed="0.15" }
            "INH_Gene_Tidering_WaterReserve_Base"    = @{ CookSpeed="0.15" }
            "INH_Gene_Tidering_CurrentSense_Base"    = @{ NegotiationAbility="0.12" }
            "INH_Gene_Tidering_SailorGrip_Base"      = @{ AnimalGatherYield="0.15" }
            "INH_Gene_Skymark_GliderFrame_Base"      = @{ ResearchSpeed="0.15" }
            "INH_Gene_Skymark_OxygenReserve_Base"    = @{ PsychicSensitivity="0.15" }
            "INH_Gene_Skymark_HorizonVision_Base"    = @{ ShootingAccuracyPawn="0.15" }
            "INH_Gene_Skymark_ClimberGrip_Base"      = @{ GlobalLearningFactor="0.12" }
        }
        $genesPath = Join-Path $coreDefsDir "Genes_300.xml"
        if (Test-Path -LiteralPath $genesPath) {
            $gdoc = Read-StagedXml $genesPath
            foreach ($gd in $gdoc.Defs.GeneDef) {
                $gdn = [string]$gd.defName
                if ($coreGeneStats.ContainsKey($gdn) -and $null -eq $gd.statOffsets) {
                    $so = $gdoc.CreateElement("statOffsets")
                    foreach ($kv in $coreGeneStats[$gdn].GetEnumerator()) {
                        $se = $gdoc.CreateElement($kv.Key)
                        $se.InnerText = $kv.Value
                        [void]$so.AppendChild($se)
                    }
                    [void]$gd.AppendChild($so)
                }
            }
            $gset = New-Object System.Xml.XmlWriterSettings
            $gset.Indent = $true
            $gset.Encoding = New-Object System.Text.UTF8Encoding($false)
            $gw = [System.Xml.XmlWriter]::Create($genesPath, $gset)
            try { $gdoc.Save($gw) } finally { $gw.Close() }
        }

        # Specialist xenotype visual + racial/personal gene enrichments
        # 471a: include the skill costs in the Biotech-gated Def itself.
        $specialistEnrich = @{
            "INH_Xeno_BioPurifier"       = @{ Culture="Irontree";   Extra=@("Body_Standard","Beard_NoBeardOnly","Immunity_Strong","ToxResist_Partial","AptitudeStrong_Medicine","AptitudeStrong_Plants","FireWeakness","AptitudePoor_Mining","AptitudePoor_Artistic","AptitudePoor_Social","AptitudePoor_Cooking") }
            "INH_Xeno_CataclysmVanguard" = @{ Culture="Whitecrown"; Extra=@("Body_Standard","Beard_NoBeardOnly","Robust","Unstoppable","Pain_Reduced","AptitudeStrong_Melee","AptitudeStrong_Shooting","AptitudeTerrible_Animals","AptitudeTerrible_Artistic","AptitudePoor_Cooking","AptitudePoor_Plants","AptitudePoor_Social") }
            "INH_Xeno_DeepArchiveSage"   = @{ Culture="Skymark";    Extra=@("Body_Standard","Beard_NoBeardOnly","Learning_Fast","PsychicAbility_Enhanced","AptitudeRemarkable_Intellectual","Delicate","MeleeDamage_Weak","AptitudeTerrible_Melee","AptitudePoor_Mining","AptitudePoor_Artistic") }
            "INH_Xeno_FortressArtificer" = @{ Culture="Starmound";  Extra=@("Body_Standard","Beard_NoBeardOnly","Robust","AptitudeStrong_Construction","AptitudeStrong_Crafting","MoveSpeed_Slow","AptitudePoor_Animals") }
            "INH_Xeno_FrontierExplorer"  = @{ Culture="Tidering";   Extra=@("Body_Standard","Beard_NoBeardOnly","MoveSpeed_Quick","DarkVision","AptitudeStrong_Shooting","AptitudeStrong_Animals","Delicate","AptitudePoor_Crafting","AptitudePoor_Artistic","AptitudePoor_Cooking") }
            "INH_Xeno_HeavyArtificer"    = @{ Culture="Forge";      Extra=@("Body_Standard","Beard_NoBeardOnly","Robust","FireResistant","AptitudeStrong_Mining","AptitudeStrong_Crafting","MoveSpeed_Slow","AptitudePoor_Social","AptitudePoor_Artistic","AptitudePoor_Cooking") }
            "INH_Xeno_HorizonPathfinder" = @{ Culture="Skymark";    Extra=@("Body_Standard","Beard_NoBeardOnly","MoveSpeed_Quick","MinTemp_SmallDecrease","AptitudeStrong_Shooting","AptitudeStrong_Animals","Delicate","AptitudePoor_Cooking","AptitudePoor_Artistic","AptitudePoor_Social") }
            "INH_Xeno_SphereArbiter"     = @{ Culture="Starmound";  Extra=@("Body_Standard","Beard_NoBeardOnly","KindInstinct","Beauty_Pretty","AptitudeStrong_Social","AptitudeStrong_Intellectual","Sleepy","AptitudePoor_Mining") }
            "INH_Xeno_ThermalColossus"   = @{ Culture="Forge";      Extra=@("Body_Standard","Beard_NoBeardOnly","FireResistant","MaxTemp_LargeIncrease","Robust","AptitudeStrong_Crafting","MoveSpeed_Slow","MinTemp_SmallIncrease","AptitudePoor_Plants","AptitudePoor_Artistic","AptitudePoor_Social") }
            "INH_Xeno_TideStrider"       = @{ Culture="Tidering";   Extra=@("Body_Standard","Beard_NoBeardOnly","MoveSpeed_Quick","WebbedPhalanges","AptitudeStrong_Melee","AptitudeStrong_Cooking","Delicate","AptitudeTerrible_Mining","AptitudePoor_Artistic") }
        }

        function Add-GeneIfMissing([xml]$doc, $genesNode, [string]$geneName) {
            if ([string]::IsNullOrWhiteSpace($geneName)) { return }
            foreach ($li in $genesNode.li) { if ([string]$li -eq $geneName) { return } }
            $el = $doc.CreateElement("li")
            $el.InnerText = $geneName
            [void]$genesNode.AppendChild($el)
        }

        # Enrich all 16 XenotypeDefs in staged Xenotypes_16.xml with custom icons + racial & personal genes
        $xenoPath = Join-Path $coreDefsDir "Xenotypes_16.xml"
        if (Test-Path -LiteralPath $xenoPath) {
            $xdoc = Read-StagedXml $xenoPath
            foreach ($xd in $xdoc.Defs.XenotypeDef) {
                $xd.SetAttribute("MayRequire", "Ludeon.RimWorld.Biotech")
                $dn = [string]$xd.defName
                if ($null -eq $xd.genes) { continue }
                # Deduplicate lineage exclusion overlaps: if a Xenotype already holds *_Improved/*_Advanced/*_Specialized,
                # remove the superseded *_Base gene of the same lineage so Biotech never deactivates conflicting genes.
                $higherPrefixes = New-Object 'System.Collections.Generic.HashSet[string]'
                foreach ($liNode in @($xd.genes.SelectNodes("li"))) {
                    $gn = [string]$liNode.InnerText
                    if ($gn -match '^(INH_Gene_[A-Za-z]+_[A-Za-z0-9]+)_(Improved|Advanced|Specialized)$') {
                        [void]$higherPrefixes.Add($Matches[1])
                    }
                }
                foreach ($liNode in @($xd.genes.SelectNodes("li"))) {
                    $gn = [string]$liNode.InnerText
                    if ($gn -match '^(INH_Gene_[A-Za-z]+_[A-Za-z0-9]+)_Base$' -and $higherPrefixes.Contains($Matches[1])) {
                        [void]$xd.genes.RemoveChild($liNode)
                    }
                }
                $matchedCulture = $null
                $extraList = $null
                foreach ($p in $wiredByPascal.Keys) {
                    if ($dn -eq ("INH_Xeno_" + $p)) {
                        $matchedCulture = $p
                        $extraList = $specByPascal[$p].ExtraGenes
                        break
                    }
                }
                if ($null -eq $matchedCulture -and $specialistEnrich.ContainsKey($dn)) {
                    $matchedCulture = $specialistEnrich[$dn].Culture
                    $extraList = $specialistEnrich[$dn].Extra
                }
                if ($null -ne $matchedCulture -and $wiredByPascal.ContainsKey($matchedCulture)) {
                    $sp = $specByPascal[$matchedCulture]
                    $xd.iconPath = "Inheritance/UI/Xenotypes/INH_Xeno_$matchedCulture"
                    Add-GeneIfMissing $xdoc $xd.genes $wiredByPascal[$matchedCulture]
                    if (-not $hasCustomHairByPascal[$matchedCulture]) {
                        Add-GeneIfMissing $xdoc $xd.genes $sp.HairColorGene
                    }
                    foreach ($eg in $extraList) {
                        Add-GeneIfMissing $xdoc $xd.genes $eg
                    }
                }
            }
            $xset = New-Object System.Xml.XmlWriterSettings
            $xset.Indent = $true
            $xset.Encoding = New-Object System.Text.UTF8Encoding($false)
            $xw = [System.Xml.XmlWriter]::Create($xenoPath, $xset)
            try { $xdoc.Save($xw) } finally { $xw.Close() }
        }
        Write-Host "[4c/5] Auto-wired $wiredSpeciesCount anime species (icons + 24 core gene stats + 16 enriched Xenotypes + $wiredAnimeHairCount custom anime HairDefs)."
    }
}

# 4d. Original Design Doc alignment:
#     (1) 8 Scenarios with exact colonist counts (4/5/4/5/4/4/8/6) + starting supplies + Biotech xenotypeCounts patch
#     (2) StorytellerDef INH_Storyteller_Lira (Lira the Heir / リラ・継ぎ手) with custom anime portrait
#     (3) Canonical Japanese DefInjected labels for Scenarios, Storyteller, Factions, and WorldObjects
if ($IncludeGeneratedContent) {
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    $coreRoot = Join-Path $OutputRoot "Inheritance.Core"
    $worldRoot = Join-Path $OutputRoot "Inheritance.World"
    $coreDefsDir = Join-Path $coreRoot "Defs\Inheritance_17"
    $corePatchDir = Join-Path $coreRoot "Patches"
    $coreTexRoot = Join-Path $coreRoot "Textures"
    New-Item -ItemType Directory -Force -Path $corePatchDir | Out-Null

    # --- (1) Upgrade staged CultureScenarios.xml to exact Design Doc Sec. 4 rosters & supplies ---
    $scenSpecs = @(
        @{
            DefName="INH_Scenario_starmound"; LabelEn="Starmound: Last Record-Keepers"; LabelJa="星墓：最後の記録守"
            SummaryEn="Four Starmound record-keepers rebuilding a damaged archive and fortified settlement."
            SummaryJa="星墓の民4名で損傷した記録庫を修復し、遺跡と新市街を結ぶ定住地を築く。"
            Count=4; Xenos=@(@{X="INH_Xeno_Starmound"; C=4})
            Things=@(@{T="MealSurvivalPack";C=40},@{T="Steel";C=350},@{T="ComponentIndustrial";C=24},@{T="MedicineIndustrial";C=20})
        },
        @{
            DefName="INH_Scenario_irontree"; LabelEn="Irontree: New Roots"; LabelJa="鉄樹：新しい根"
            SummaryEn="Five Irontree cultivators raising a seedbed and adapting with the surrounding biome."
            SummaryJa="鉄樹の民5名で種子床を育て、定住先の生態系と折り合う森の集落を築く。"
            Count=5; Xenos=@(@{X="INH_Xeno_Irontree"; C=5})
            Things=@(@{T="MealSurvivalPack";C=50},@{T="WoodLog";C=400},@{T="MedicineHerbal";C=35},@{T="Steel";C=200})
        },
        @{
            DefName="INH_Scenario_forge"; LabelEn="Forge: Clan Off the Hull"; LabelJa="炉：船を降りた氏族"
            SummaryEn="Four Forge artisans establishing a surface foundry, mining base, and transport hub."
            SummaryJa="炉の氏族4名で地上工房と運搬の生活基盤を作り、採掘町・工業都市へ発展させる。"
            Count=4; Xenos=@(@{X="INH_Xeno_Forge"; C=4})
            Things=@(@{T="MealSurvivalPack";C=40},@{T="Steel";C=500},@{T="ComponentIndustrial";C=30},@{T="MedicineIndustrial";C=18})
        },
        @{
            DefName="INH_Scenario_whitecrown"; LabelEn="Whitecrown: Bannerless Hold"; LabelJa="白冠：旗のない領地"
            SummaryEn="Five Whitecrown wardens fortifying a frontier village and securing trade highways."
            SummaryJa="白冠の獣侯5名で村を防備し、周辺住民との護衛契約と街道都市を築く。"
            Count=5; Xenos=@(@{X="INH_Xeno_Whitecrown"; C=5})
            Things=@(@{T="MealSurvivalPack";C=50},@{T="WoodLog";C=300},@{T="Steel";C=250},@{T="MedicineIndustrial";C=20})
        },
        @{
            DefName="INH_Scenario_tidering"; LabelEn="Tidering: Dry Channels"; LabelJa="潮環：干上がった水路"
            SummaryEn="Four Tidering waterkeepers restoring channels, purification tanks, and civic supply."
            SummaryJa="潮環の民4名で配水拠点の傍らに定住し、水利協定と複数都市への供給網を再建する。"
            Count=4; Xenos=@(@{X="INH_Xeno_Tidering"; C=4})
            Things=@(@{T="MealSurvivalPack";C=40},@{T="Steel";C=320},@{T="ComponentIndustrial";C=24},@{T="MedicineIndustrial";C=24})
        },
        @{
            DefName="INH_Scenario_skymark"; LabelEn="Skymark: Silent Relay"; LabelJa="空標：途絶えた観測網"
            SummaryEn="Four Skymark observers restoring an old relay station and long-range communications."
            SummaryJa="空標の民4名で旧中継所の麓に住居を作り、観測網と航路情報・共同防衛を回復する。"
            Count=4; Xenos=@(@{X="INH_Xeno_Skymark"; C=4})
            Things=@(@{T="MealSurvivalPack";C=40},@{T="Steel";C=280},@{T="ComponentIndustrial";C=28},@{T="MedicineIndustrial";C=20})
        },
        @{
            DefName="INH_Scenario_four_fires_one_home"; LabelEn="Mixed: Four Fires, One Home"; LabelJa="混成：四つの火、ひとつの家"
            SummaryEn="Eight colonists (2 each of Starmound, Irontree, Forge, and Whitecrown) sharing hearth and charter."
            SummaryJa="星墓・鉄樹・炉・白冠の4種族各2名（計8名）が食事と寝床を共有し、共同都市を築く。"
            Count=8; Xenos=@(@{X="INH_Xeno_Starmound";C=2},@{X="INH_Xeno_Irontree";C=2},@{X="INH_Xeno_Forge";C=2},@{X="INH_Xeno_Whitecrown";C=2})
            Things=@(@{T="MealSurvivalPack";C=80},@{T="Steel";C=420},@{T="WoodLog";C=320},@{T="ComponentIndustrial";C=28},@{T="MedicineIndustrial";C=30})
        },
        @{
            DefName="INH_Scenario_six_hands_home"; LabelEn="Mixed: A Home Built by Six Hands"; LabelJa="混成：六つの手で築く家"
            SummaryEn="Six colonists—one from each of the six Inheritance Sphere cultures—founding a shared home."
            SummaryJa="六文化の民各1名（計6名）が集い、生活と共同憲章を整えて国家間を繋ぐ拠点を築く。"
            Count=6; Xenos=@(@{X="INH_Xeno_Starmound";C=1},@{X="INH_Xeno_Irontree";C=1},@{X="INH_Xeno_Forge";C=1},@{X="INH_Xeno_Whitecrown";C=1},@{X="INH_Xeno_Tidering";C=1},@{X="INH_Xeno_Skymark";C=1})
            Things=@(@{T="MealSurvivalPack";C=60},@{T="Steel";C=380},@{T="WoodLog";C=260},@{T="ComponentIndustrial";C=26},@{T="MedicineIndustrial";C=26})
        }
    )

    $scSb = New-Object System.Text.StringBuilder
    [void]$scSb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$scSb.AppendLine('<Defs>')
    $bpSb = New-Object System.Text.StringBuilder
    [void]$bpSb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$bpSb.AppendLine('<Patch>')
    [void]$bpSb.AppendLine('  <Operation Class="PatchOperationFindMod">')
    [void]$bpSb.AppendLine('    <mods><li>Biotech</li></mods>')
    [void]$bpSb.AppendLine('    <match Class="PatchOperationSequence">')
    [void]$bpSb.AppendLine('      <operations>')
    $scJaSb = New-Object System.Text.StringBuilder
    [void]$scJaSb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$scJaSb.AppendLine('<LanguageData>')

    foreach ($sc in $scenSpecs) {
        $choiceCnt = [Math]::Max(8, $sc.Count + 4)
        [void]$scSb.AppendLine('  <ScenarioDef ParentName="ScenarioBase">')
        [void]$scSb.AppendLine("    <defName>$($sc.DefName)</defName>")
        [void]$scSb.AppendLine("    <label>$($sc.LabelEn)</label>")
        [void]$scSb.AppendLine("    <description>$($sc.SummaryEn)</description>")
        [void]$scSb.AppendLine('    <scenario>')
        [void]$scSb.AppendLine("      <name>$($sc.LabelEn)</name>")
        [void]$scSb.AppendLine("      <summary>$($sc.SummaryEn)</summary>")
        [void]$scSb.AppendLine("      <description>$($sc.SummaryEn)</description>")
        [void]$scSb.AppendLine('      <playerFaction><def>PlayerFaction</def><factionDef>PlayerColony</factionDef></playerFaction>')
        [void]$scSb.AppendLine('      <parts>')
        [void]$scSb.AppendLine('        <li Class="ScenPart_ConfigPage_ConfigureStartingPawns">')
        [void]$scSb.AppendLine('          <def>ConfigPage_ConfigureStartingPawns</def>')
        [void]$scSb.AppendLine("          <pawnCount>$($sc.Count)</pawnCount>")
        [void]$scSb.AppendLine("          <pawnChoiceCount>$choiceCnt</pawnChoiceCount>")
        [void]$scSb.AppendLine('        </li>')
        [void]$scSb.AppendLine('        <li Class="ScenPart_PlayerPawnsArriveMethod"><def>PlayerPawnsArriveMethod</def><method>Standing</method></li>')
        foreach ($th in $sc.Things) {
            [void]$scSb.AppendLine("        <li Class=`"ScenPart_StartingThing_Defined`"><def>StartingThing_Defined</def><thingDef>$($th.T)</thingDef><count>$($th.C)</count></li>")
        }
        [void]$scSb.AppendLine('      </parts>')
        [void]$scSb.AppendLine('    </scenario>')
        [void]$scSb.AppendLine('  </ScenarioDef>')

        # Biotech patch: enforce exact anime xenotypeCounts on all 8 routes!
        [void]$bpSb.AppendLine('        <li Class="PatchOperationReplace">')
        [void]$bpSb.AppendLine("          <xpath>/Defs/ScenarioDef[defName=`"$($sc.DefName)`"]/scenario/parts/li[@Class=`"ScenPart_ConfigPage_ConfigureStartingPawns`"]</xpath>")
        [void]$bpSb.AppendLine('          <value>')
        [void]$bpSb.AppendLine('            <li Class="ScenPart_ConfigPage_ConfigureStartingPawns_Xenotypes">')
        [void]$bpSb.AppendLine('              <def>ConfigurePawnsXenotypes</def>')
        [void]$bpSb.AppendLine("              <pawnChoiceCount>$choiceCnt</pawnChoiceCount>")
        [void]$bpSb.AppendLine('              <xenotypeCounts>')
        foreach ($x in $sc.Xenos) {
            [void]$bpSb.AppendLine("                <li><xenotype>$($x.X)</xenotype><count>$($x.C)</count><requiredAtStart>true</requiredAtStart></li>")
        }
        [void]$bpSb.AppendLine('              </xenotypeCounts>')
        [void]$bpSb.AppendLine('            </li>')
        [void]$bpSb.AppendLine('          </value>')
        [void]$bpSb.AppendLine('        </li>')

        # Japanese DefInjected labels for ScenarioDef
        [void]$scJaSb.AppendLine("  <$($sc.DefName).label>$($sc.LabelJa)</$($sc.DefName).label>")
        [void]$scJaSb.AppendLine("  <$($sc.DefName).description>$($sc.SummaryJa)</$($sc.DefName).description>")
        [void]$scJaSb.AppendLine("  <$($sc.DefName).scenario.name>$($sc.LabelJa)</$($sc.DefName).scenario.name>")
        [void]$scJaSb.AppendLine("  <$($sc.DefName).scenario.summary>$($sc.SummaryJa)</$($sc.DefName).scenario.summary>")
        [void]$scJaSb.AppendLine("  <$($sc.DefName).scenario.description>$($sc.SummaryJa)</$($sc.DefName).scenario.description>")
    }
    [void]$scSb.AppendLine('</Defs>')
    [void]$bpSb.AppendLine('      </operations>')
    [void]$bpSb.AppendLine('    </match>')
    [void]$bpSb.AppendLine('  </Operation>')
    [void]$bpSb.AppendLine('</Patch>')
    [void]$scJaSb.AppendLine('</LanguageData>')

    [IO.File]::WriteAllText((Join-Path $coreDefsDir "CultureScenarios.xml"), $scSb.ToString(), $utf8NoBom)
    [IO.File]::WriteAllText((Join-Path $corePatchDir "BiotechScenarioXenotypes.xml"), $bpSb.ToString(), $utf8NoBom)
    $jaScenDir = Join-Path $coreRoot "Languages\Japanese\DefInjected\ScenarioDef"
    New-Item -ItemType Directory -Force -Path $jaScenDir | Out-Null
    [IO.File]::WriteAllText((Join-Path $jaScenDir "INH_Scenarios_JA.xml"), $scJaSb.ToString(), $utf8NoBom)

    # --- (2) StorytellerDef INH_Storyteller_Lira (Lira the Heir / リラ・継ぎ手) + custom anime portrait ---
    Add-Type -AssemblyName System.Drawing
    $stTexDir = Join-Path $coreTexRoot "Inheritance\UI\Storytellers"
    New-Item -ItemType Directory -Force -Path $stTexDir | Out-Null
    $liraConcept = "C:\Inheritance\Art\Concepts\Species-v11-anime\M6-Skymark-v11.png"
    $hasOriginalLira = (Test-Path -LiteralPath (Join-Path $stTexDir "LiraLarge.png")) -and (Test-Path -LiteralPath (Join-Path $stTexDir "LiraTiny.png"))
    if ((-not $hasOriginalLira) -and (Test-Path -LiteralPath $liraConcept)) {
        $srcImg = [System.Drawing.Bitmap]::new($liraConcept)
        try {
            # Crop top-right anime heroine bust cleanly (zero header text) for Storyteller Lira portrait
            $cropX = [int]($srcImg.Width * 0.765)
            $cropY = [int]($srcImg.Height * 0.085)
            $cropW = [int]($srcImg.Width * 0.228)
            $cropH = [int]($srcImg.Height * 0.420)
            $cropRect = New-Object System.Drawing.Rectangle($cropX, $cropY, $cropW, $cropH)
            foreach ($pSpec in @(@{ Name="LiraLarge.png"; W=512; H=512 }, @{ Name="LiraTiny.png"; W=128; H=128 })) {
                $dst = New-Object System.Drawing.Bitmap($pSpec.W, $pSpec.H, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
                $g = [System.Drawing.Graphics]::FromImage($dst)
                try {
                    $g.Clear([System.Drawing.Color]::Transparent)
                    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
                    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                    # The storyteller picker puts the right ends of its difficulty
                    # rows over the left side of the large portrait at 1365 logical px.
                    if ($pSpec.Name -eq 'LiraLarge.png') {
                        $g.TranslateTransform([single]61, [single]41)
                        $g.ScaleTransform([single]0.84, [single]0.84)
                    }
                    # Soft circular backdrop card
                    $bg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(225, 28, 36, 52))
                    $g.FillEllipse($bg, 8, 8, $pSpec.W - 16, $pSpec.H - 16)
                    $bg.Dispose()
                    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
                    $path.AddEllipse(10, 10, $pSpec.W - 20, $pSpec.H - 20)
                    $g.SetClip($path)
                    $scale = [Math]::Min(($pSpec.W - 24) / [double]$cropW, ($pSpec.H - 24) / [double]$cropH)
                    $dw = [int]($cropW * $scale); $dh = [int]($cropH * $scale)
                    $dx = [int](($pSpec.W - $dw) / 2); $dy = [int](($pSpec.H - $dh) / 2)
                    $g.DrawImage($srcImg, (New-Object System.Drawing.Rectangle($dx, $dy, $dw, $dh)), $cropRect, [System.Drawing.GraphicsUnit]::Pixel)
                    $g.ResetClip(); $path.Dispose()
                    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(240, 232, 212, 152), [float]([Math]::Max(3, $pSpec.W / 48)))
                    $g.DrawEllipse($pen, 8, 8, $pSpec.W - 16, $pSpec.H - 16)
                    $pen.Dispose()
                } finally { $g.Dispose() }
                $dst.Save((Join-Path $stTexDir $pSpec.Name), [System.Drawing.Imaging.ImageFormat]::Png)
                $dst.Dispose()
            }
        } finally { $srcImg.Dispose() }
    }
    $liraLargePath = if (Test-Path -LiteralPath (Join-Path $stTexDir "LiraLarge.png")) { "Inheritance/UI/Storytellers/LiraLarge" } else { "UI/HeroArt/Storytellers/PhoebeFriendly" }
    $liraTinyPath  = if (Test-Path -LiteralPath (Join-Path $stTexDir "LiraTiny.png"))  { "Inheritance/UI/Storytellers/LiraTiny"  } else { "UI/HeroArt/Storytellers/PhoebeFriendlyTiny" }

    $liraXml = @"
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <StorytellerDef>
    <defName>INH_Storyteller_Lira</defName>
    <label>Lira the Heir</label>
    <description>Lira records the lives of settlers who choose to stay and build a home on this world. She favors steady settlement growth, cultural exchange, trade, and recovery between major crises—without pushing planet-escape endings.</description>
    <portraitLarge>$liraLargePath</portraitLarge>
    <portraitTiny>$liraTinyPath</portraitTiny>
    <listOrder>15</listOrder>
    <populationIntentFactorFromPopCurve>
      <points>
        <li>0,  8.0</li>
        <li>4,  1.6</li>
        <li>10, 0.8</li>
        <li>18, 0.35</li>
        <li>28, 0.0</li>
        <li>40,-1.0</li>
      </points>
    </populationIntentFactorFromPopCurve>
    <populationIntentFactorFromPopAdaptDaysCurve>
      <points>
        <li>(0, 0)</li>
        <li>(8, 1)</li>
      </points>
    </populationIntentFactorFromPopAdaptDaysCurve>
    <pointsFactorFromDaysPassed>
      <points>
        <li>(10, 0.65)</li>
        <li>(50, 1.00)</li>
      </points>
    </pointsFactorFromDaysPassed>
    <adaptDaysMin>-60</adaptDaysMin>
    <adaptDaysMax>100</adaptDaysMax>
    <adaptDaysGameStartGraceDays>35</adaptDaysGameStartGraceDays>
    <adaptDaysLossFromColonistLostByPostPopulation>
      <points>
        <li>(0, 35)</li>
        <li>(12, 30)</li>
        <li>(24, 22)</li>
      </points>
    </adaptDaysLossFromColonistLostByPostPopulation>
    <adaptDaysLossFromColonistViolentlyDownedByPopulation>
      <points>
        <li>(1, 9)</li>
        <li>(3, 7)</li>
        <li>(12, 5)</li>
        <li>(24, 3.5)</li>
      </points>
    </adaptDaysLossFromColonistViolentlyDownedByPopulation>
    <adaptDaysGrowthRateCurve>
      <points>
        <li>(-30.01, 6)</li>
        <li>(-30, 3)</li>
        <li>(0, 1)</li>
        <li>(60, 0.5)</li>
        <li>(120, 0.25)</li>
      </points>
    </adaptDaysGrowthRateCurve>
    <pointsFactorFromAdaptDays>
      <points>
        <li>(-30, 0.40)</li>
        <li>(0, 0.78)</li>
        <li>(30, 1.00)</li>
        <li>(60, 1.15)</li>
        <li>(120, 1.45)</li>
        <li>(180, 1.80)</li>
      </points>
    </pointsFactorFromAdaptDays>
    <comps>
      <li Class="StorytellerCompProperties_ClassicIntro" />
      <li Class="StorytellerCompProperties_OnOffCycle">
        <category>ThreatBig</category>
        <minDaysPassed>14.0</minDaysPassed>
        <onDays>4.0</onDays>
        <offDays>9.0</offDays>
        <minSpacingDays>3.0</minSpacingDays>
        <numIncidentsRange>1~1</numIncidentsRange>
        <disallowedTargetTags>
          <li>Map_RaidBeacon</li>
        </disallowedTargetTags>
      </li>
      <li Class="StorytellerCompProperties_OnOffCycle">
        <category>ThreatSmall</category>
        <minDaysPassed>12.0</minDaysPassed>
        <onDays>4.5</onDays>
        <offDays>7.5</offDays>
        <numIncidentsRange>0.2~1</numIncidentsRange>
      </li>
      <li Class="StorytellerCompProperties_CategoryMTB">
        <category>Misc</category>
        <allowedTargetTags><li>Map_PlayerHome</li></allowedTargetTags>
        <minDaysPassed>4</minDaysPassed>
        <mtbDays>4.2</mtbDays>
      </li>
      <li Class="StorytellerCompProperties_ShipChunkDrop" />
      <li Class="StorytellerCompProperties_Disease">
        <category>DiseaseHuman</category>
        <minDaysPassed>12</minDaysPassed>
      </li>
      <li Class="StorytellerCompProperties_Disease">
        <category>DiseaseAnimal</category>
        <minDaysPassed>12</minDaysPassed>
      </li>
      <li Class="StorytellerCompProperties_FactionInteraction">
        <incident>RaidFriendly</incident>
        <baseIncidentsPerYear>18</baseIncidentsPerYear>
        <minSpacingDays>0.4</minSpacingDays>
        <fullAlliesOnly>true</fullAlliesOnly>
        <minDanger>High</minDanger>
      </li>
      <li Class="StorytellerCompProperties_FactionInteraction">
        <incident>TraderCaravanArrival</incident>
        <minDaysPassed>4</minDaysPassed>
        <baseIncidentsPerYear>7</baseIncidentsPerYear>
        <minSpacingDays>5</minSpacingDays>
        <allowedTargetTags><li>Map_PlayerHome</li></allowedTargetTags>
      </li>
      <li Class="StorytellerCompProperties_FactionInteraction">
        <incident>VisitorGroup</incident>
        <minDaysPassed>3</minDaysPassed>
        <baseIncidentsPerYear>6</baseIncidentsPerYear>
        <minSpacingDays>4</minSpacingDays>
        <allowedTargetTags><li>Map_PlayerHome</li></allowedTargetTags>
      </li>
      <li Class="StorytellerCompProperties_FactionInteraction">
        <incident>TravelerGroup</incident>
        <minDaysPassed>1</minDaysPassed>
        <baseIncidentsPerYear>6</baseIncidentsPerYear>
        <minSpacingDays>1</minSpacingDays>
        <allowedTargetTags><li>Map_PlayerHome</li></allowedTargetTags>
      </li>
      <li Class="StorytellerCompProperties_RandomQuest">
        <category>GiveQuest</category>
        <allowedTargetTags><li>World</li></allowedTargetTags>
        <onDays>10</onDays>
        <numIncidentsRange>1</numIncidentsRange>
        <acceptFractionByDaysPassedCurve>
          <points>
            <li>(6, 0)</li>
            <li>(14, 1)</li>
          </points>
        </acceptFractionByDaysPassedCurve>
        <minSpacingDays>3</minSpacingDays>
      </li>
    </comps>
  </StorytellerDef>
</Defs>
"@
    [IO.File]::WriteAllText((Join-Path $coreDefsDir "Storyteller_Lira.xml"), $liraXml, $utf8NoBom)

    $jaStDir = Join-Path $coreRoot "Languages\Japanese\DefInjected\StorytellerDef"
    New-Item -ItemType Directory -Force -Path $jaStDir | Out-Null
    $liraJaXml = @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Storyteller_Lira.label>リラ・継ぎ手</INH_Storyteller_Lira.label>
  <INH_Storyteller_Lira.description>古い開拓計画の記録に、現在の住民の暮らしを書き足す語り手。「作ったものが次の世代へ残るか」に注目し、開拓・発展・交易・危機・回復の波を定住向けのペースで紡ぎます。脱出型の終幕へは誘導しません。</INH_Storyteller_Lira.description>
</LanguageData>
"@
    [IO.File]::WriteAllText((Join-Path $jaStDir "INH_Storyteller_JA.xml"), $liraJaXml, $utf8NoBom)

    # --- (3) Canonical Japanese DefInjected labels for 6 Nations + Reduction Swarm + 24 Cities ---
    $jaFacDir = Join-Path $worldRoot "Languages\Japanese\DefInjected\FactionDef"
    $jaWoDir  = Join-Path $worldRoot "Languages\Japanese\DefInjected\WorldObjectDef"
    New-Item -ItemType Directory -Force -Path $jaFacDir, $jaWoDir | Out-Null
    $facJaXml = @"
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Faction_Starmound.label>碑原評議会（星墓）</INH_Faction_Starmound.label>
  <INH_Faction_Irontree.label>根海共同体（鉄樹）</INH_Faction_Irontree.label>
  <INH_Faction_Forge.label>炉路氏族連盟（炉）</INH_Faction_Forge.label>
  <INH_Faction_Whitecrown.label>白冠諸侯盟約（白冠）</INH_Faction_Whitecrown.label>
  <INH_Faction_Tidering.label>潮衡水務連邦（潮環）</INH_Faction_Tidering.label>
  <INH_Faction_Skymark.label>遠標観測同盟（空標）</INH_Faction_Skymark.label>
  <INH_ReductionSwarm.label>還元群</INH_ReductionSwarm.label>
</LanguageData>
"@
    [IO.File]::WriteAllText((Join-Path $jaFacDir "INH_Factions_JA.xml"), $facJaXml, $utf8NoBom)

    $woJaSb = New-Object System.Text.StringBuilder
    [void]$woJaSb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$woJaSb.AppendLine('<LanguageData>')
    $tierLabels = @{ 1="村"; 2="町"; 3="都市"; 4="大都市" }
    foreach ($np in @(
        @{ P="Starmound"; Ja="星墓" }, @{ P="Irontree"; Ja="鉄樹" }, @{ P="Forge"; Ja="炉" },
        @{ P="Whitecrown"; Ja="白冠" }, @{ P="Tidering"; Ja="潮環" }, @{ P="Skymark"; Ja="空標" }
    )) {
        for ($t = 1; $t -le 4; $t++) {
            $dn = "INH_City_$($np.P)_Tier$t"
            [void]$woJaSb.AppendLine("  <$dn.label>$($np.Ja)の$($tierLabels[$t])（L$t）</$dn.label>")
            [void]$woJaSb.AppendLine("  <$dn.description>$($np.Ja)文化圏に属する段階${t}の拠点。</$dn.description>")
        }
    }
    [void]$woJaSb.AppendLine('  <INH_Regional.label>地方都市</INH_Regional.label>')
    [void]$woJaSb.AppendLine('  <INH_Regional.description>周辺の村から品物が集まる地方都市。</INH_Regional.description>')
    [void]$woJaSb.AppendLine('  <INH_Frontier.label>辺境拠点</INH_Frontier.label>')
    [void]$woJaSb.AppendLine('  <INH_Frontier.description>旅の商人を迎える辺境の村。</INH_Frontier.description>')
    Copy-Item -LiteralPath "$PSScriptRoot\LocalSettlements11D.xml" -Destination "$worldRoot\Defs\Inheritance_17\LocalSettlements11D.xml" -Force
    [void]$woJaSb.AppendLine('</LanguageData>')
    [IO.File]::WriteAllText((Join-Path $jaWoDir "INH_WorldObjects_JA.xml"), $woJaSb.ToString(), $utf8NoBom)

    # --- (4) Register WorldDrawLayer_InheritanceTerritory on PlanetLayerDef Surface ---
    $worldPatchDir = Join-Path $worldRoot "Patches"
    New-Item -ItemType Directory -Force -Path $worldPatchDir | Out-Null
    $layerPatchXml = @"
<?xml version="1.0" encoding="utf-8"?>
<Patch>
  <Operation Class="PatchOperationAdd">
    <xpath>/Defs/PlanetLayerDef[defName="Surface"]/worldDrawLayers</xpath>
    <value>
      <li>Inheritance.World.WorldDrawLayer_InheritanceTerritory</li>
    </value>
  </Operation>
</Patch>
"@
    [IO.File]::WriteAllText((Join-Path $worldPatchDir "WorldTerritoryDrawLayer.xml"), $layerPatchXml, $utf8NoBom)
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot "Guard722.xml") -Destination (Join-Path $worldPatchDir "Guard722.xml") -Force

    Write-Host "[4d/5] Aligned 8 Scenarios (4/5/4/5/4/4/8/6 + Biotech xenotypes), Storyteller Lira, Territory WorldDrawLayer, and JA DefInjected labels."

    # 4e/4f. Enrich all 300 genes, 24 functional buildings + facility links, 6 Exchange items, and JA DefInjected
    $enrichScript = Join-Path $PSScriptRoot "Enrich-StagedContent175037.ps1"
    if (Test-Path -LiteralPath $enrichScript) {
        & powershell -NoProfile -ExecutionPolicy Bypass -File $enrichScript -OutputRoot $OutputRoot
        if ($LASTEXITCODE -ne 0) { throw "Enrich-StagedContent175037.ps1 failed ($LASTEXITCODE)" }
    }

    # 4g. Auto-wire custom Reduction Swarm 8-unit textures (single top-down OR full 3-view multi)
    #     and 16 custom anime HairDefs (when Inheritance/Hair/Catalog PNGs are present)
    $swarmTexDir = Join-Path $OutputRoot "Inheritance.Core\Textures\Inheritance\Swarm"
    if (Test-Path -LiteralPath $swarmTexDir) {
        $swarmMap = @{
            'INH_Swarm_Glider'            = @{ Unit='Glider';            Sizes=@('1.0','1.35','1.75') }
            'INH_Swarm_Scout'             = @{ Unit='Glider';            Sizes=@('1.0','1.35','1.75') }
            'INH_Swarm_Ingestor'          = @{ Unit='Ingestor';          Sizes=@('1.15','1.55','2.05') }
            'INH_Swarm_Sapper'            = @{ Unit='Ingestor';          Sizes=@('1.15','1.55','2.05') }
            'INH_Swarm_MembraneShield'    = @{ Unit='MembraneShield';    Sizes=@('1.3','1.8','2.35') }
            'INH_Swarm_PressureSpitter'   = @{ Unit='PressureSpitter';   Sizes=@('1.15','1.55','2.0') }
            'INH_Swarm_Striker'           = @{ Unit='PressureSpitter';   Sizes=@('1.15','1.55','2.0') }
            'INH_Swarm_HardenedShell'     = @{ Unit='HardenedShell';     Sizes=@('1.5','2.1','2.75') }
            'INH_Swarm_SiegeBreaker'      = @{ Unit='HardenedShell';     Sizes=@('1.5','2.1','2.75') }
            'INH_Swarm_Carrier'           = @{ Unit='Carrier';           Sizes=@('1.35','1.85','2.4') }
            'INH_Swarm_NodeCommander'     = @{ Unit='NodeCommander';     Sizes=@('1.6','2.25','3.0') }
            'INH_Swarm_GreatReductionBed' = @{ Unit='GreatReductionBed'; Sizes=@('2.0','2.8','3.6') }
        }
        # Generate 8 dedicated Reduction Swarm bio-mineral race ThingDefs + 2 ranged projectiles + Command Surge hediff
        $worldDefsDir = Join-Path $OutputRoot "Inheritance.World\Defs\Inheritance_17"
        $swarmRaceDefs = @(
            @{ Unit='Glider';            Ja='還元群・滑走体';   En='reduction glider';          Speed='6.8'; Sharp='0.15'; Blunt='0.10'; Body='0.65'; Health='0.65'; Power='9';  Cd='1.3'; Tool='mineral wing-blade'; ToolJa='鉱物翼刃';   Proj='';                             Range='0';  Interval='240'; Aura='0';  Heal='0';   MaxSpawns='0'; Drops='<INH_Swarm_CrystalShard>2</INH_Swarm_CrystalShard>' },
            @{ Unit='Ingestor';          Ja='還元群・摂取体';   En='reduction ingestor';        Speed='4.2'; Sharp='0.32'; Blunt='0.24'; Body='1.00'; Health='1.25'; Power='14'; Cd='1.8'; Tool='dissolving mandibles'; ToolJa='分解口器'; Proj='';                             Range='0';  Interval='240'; Aura='0';  Heal='0';   MaxSpawns='0'; Drops='<INH_Swarm_BioMembrane>4</INH_Swarm_BioMembrane><INH_Swarm_CrystalShard>1</INH_Swarm_CrystalShard>' },
            @{ Unit='MembraneShield';    Ja='還元群・膜盾体';   En='reduction membrane shield'; Speed='2.9'; Sharp='0.78'; Blunt='0.62'; Body='1.35'; Health='2.60'; Power='13'; Cd='2.1'; Tool='membrane shield';     ToolJa='多層膜盾';   Proj='';                             Range='0';  Interval='180'; Aura='0';  Heal='2.0'; MaxSpawns='0'; Drops='<INH_Swarm_BioMembrane>6</INH_Swarm_BioMembrane><INH_Swarm_HardShellPlate>4</INH_Swarm_HardShellPlate>' },
            @{ Unit='PressureSpitter';   Ja='還元群・圧射体';   En='reduction pressure spitter';Speed='3.8'; Sharp='0.28'; Blunt='0.20'; Body='1.00'; Health='1.20'; Power='10'; Cd='2.0'; Tool='calcified nozzle';    ToolJa='石灰射管';   Proj='INH_Proj_SwarmMineralShard';   Range='23'; Interval='105'; Aura='0';  Heal='0';   MaxSpawns='0'; Drops='<INH_Swarm_CrystalShard>5</INH_Swarm_CrystalShard><INH_Swarm_BioMembrane>2</INH_Swarm_BioMembrane>' },
            @{ Unit='HardenedShell';     Ja='還元群・凝殻体';   En='reduction hardened shell';  Speed='2.5'; Sharp='0.88'; Blunt='0.78'; Body='1.80'; Health='4.00'; Power='26'; Cd='2.6'; Tool='layered mineral ram'; ToolJa='積層破城殻'; Proj='';                             Range='0';  Interval='240'; Aura='0';  Heal='0';   MaxSpawns='0'; Drops='<INH_Swarm_HardShellPlate>10</INH_Swarm_HardShellPlate><INH_Swarm_CrystalShard>2</INH_Swarm_CrystalShard>' },
            @{ Unit='Carrier';           Ja='還元群・運搬体';   En='reduction carrier';         Speed='3.6'; Sharp='0.36'; Blunt='0.28'; Body='1.40'; Health='2.00'; Power='11'; Cd='2.1'; Tool='pressure cradle';     ToolJa='導圧殻';     Proj='';                             Range='0';  Interval='180'; Aura='7';  Heal='4.5'; MaxSpawns='0'; Drops='<INH_Swarm_HealingGland>4</INH_Swarm_HealingGland><INH_Swarm_BioMembrane>5</INH_Swarm_BioMembrane>' },
            @{ Unit='NodeCommander';     Ja='還元群・中枢指揮体';En='reduction node commander'; Speed='3.4'; Sharp='0.76'; Blunt='0.60'; Body='1.90'; Health='5.00'; Power='22'; Cd='2.2'; Tool='resonant spire';      ToolJa='共鳴結晶尖'; Proj='INH_Proj_SwarmResonancePulse'; Range='19'; Interval='210'; Aura='10'; Heal='0';   MaxSpawns='0'; Drops='<INH_Swarm_ResonanceCore>1</INH_Swarm_ResonanceCore><INH_Swarm_CrystalShard>4</INH_Swarm_CrystalShard><INH_Swarm_HardShellPlate>4</INH_Swarm_HardShellPlate>' },
            @{ Unit='GreatReductionBed'; Ja='還元群・大還元床'; En='great reduction bed';       Speed='0.05';Sharp='0.68'; Blunt='0.55'; Body='2.60'; Health='8.00'; Power='18'; Cd='2.8'; Tool='calcified root-vent'; ToolJa='母巣採取管'; Proj='';                             Range='0';  Interval='600'; Aura='0';  Heal='0';   MaxSpawns='4'; Drops='<INH_Swarm_BroodCore>2</INH_Swarm_BroodCore><INH_Swarm_ResonanceCore>1</INH_Swarm_ResonanceCore><INH_Swarm_HardShellPlate>8</INH_Swarm_HardShellPlate><INH_Swarm_BioMembrane>6</INH_Swarm_BioMembrane><INH_Swarm_HealingGland>4</INH_Swarm_HealingGland><INH_Swarm_CrystalShard>6</INH_Swarm_CrystalShard>' }
        )
        $srSb = New-Object System.Text.StringBuilder
        $srJaSb = New-Object System.Text.StringBuilder
        [void]$srSb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
        [void]$srSb.AppendLine('<Defs>')
        [void]$srJaSb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
        [void]$srJaSb.AppendLine('<LanguageData>')
        # Copy synthesized Reduction Swarm custom WAV sound effects into Inheritance.World\Sounds\Inheritance\Swarm
        $srcSwarmSounds = Join-Path $projectRoot "Art\Processed\Sounds\Inheritance\Swarm"
        if (Test-Path -LiteralPath $srcSwarmSounds) {
            $dstSwarmSounds = Join-Path $OutputRoot "Inheritance.World\Sounds\Inheritance\Swarm"
            New-Item -ItemType Directory -Force -Path $dstSwarmSounds | Out-Null
            Copy-Item -Path (Join-Path $srcSwarmSounds '*.wav') -Destination $dstSwarmSounds -Force
        }

        [void]$srSb.AppendLine(@'
  <SoundDef>
    <defName>INH_Sound_Swarm_Spit</defName>
    <context>MapOnly</context>
    <maxSimultaneous>3</maxSimultaneous>
    <subSounds>
      <li>
        <grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Swarm/Swarm_Spit</clipPath></li></grains>
        <volumeRange>38~46</volumeRange>
        <pitchRange>0.92~1.12</pitchRange>
      </li>
    </subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sound_Swarm_Resonance</defName>
    <context>MapOnly</context>
    <maxSimultaneous>2</maxSimultaneous>
    <subSounds>
      <li>
        <grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Swarm/Swarm_Resonance</clipPath></li></grains>
        <volumeRange>42~50</volumeRange>
        <pitchRange>0.94~1.08</pitchRange>
      </li>
    </subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sound_Swarm_CommandAura</defName>
    <context>MapOnly</context>
    <maxSimultaneous>2</maxSimultaneous>
    <subSounds>
      <li>
        <grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Swarm/Swarm_CommandAura</clipPath></li></grains>
        <volumeRange>44~52</volumeRange>
        <pitchRange>0.96~1.05</pitchRange>
      </li>
    </subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sound_Swarm_HealMist</defName>
    <context>MapOnly</context>
    <maxSimultaneous>2</maxSimultaneous>
    <subSounds>
      <li>
        <grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Swarm/Swarm_HealMist</clipPath></li></grains>
        <volumeRange>36~44</volumeRange>
        <pitchRange>0.95~1.08</pitchRange>
      </li>
    </subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sound_Swarm_Shield</defName>
    <context>MapOnly</context>
    <maxSimultaneous>2</maxSimultaneous>
    <subSounds>
      <li>
        <grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Swarm/Swarm_Shield</clipPath></li></grains>
        <volumeRange>36~44</volumeRange>
        <pitchRange>0.92~1.08</pitchRange>
      </li>
    </subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sound_Swarm_Spawn</defName>
    <context>MapOnly</context>
    <maxSimultaneous>2</maxSimultaneous>
    <subSounds>
      <li>
        <grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Swarm/Swarm_Spawn</clipPath></li></grains>
        <volumeRange>46~55</volumeRange>
        <pitchRange>0.90~1.05</pitchRange>
      </li>
    </subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sound_Swarm_GliderRush</defName>
    <context>MapOnly</context>
    <maxSimultaneous>3</maxSimultaneous>
    <subSounds>
      <li>
        <grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Swarm/Swarm_GliderRush</clipPath></li></grains>
        <volumeRange>30~38</volumeRange>
        <pitchRange>0.92~1.14</pitchRange>
      </li>
    </subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sound_Swarm_Impact</defName>
    <context>MapOnly</context>
    <maxSimultaneous>3</maxSimultaneous>
    <subSounds>
      <li>
        <grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Swarm/Swarm_Impact</clipPath></li></grains>
        <volumeRange>36~44</volumeRange>
        <pitchRange>0.90~1.12</pitchRange>
      </li>
    </subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sound_Overmind_Shockwave</defName>
    <context>MapOnly</context>
    <maxSimultaneous>2</maxSimultaneous>
    <subSounds>
      <li>
        <grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Swarm/Overmind_Shockwave</clipPath></li></grains>
        <volumeRange>58~68</volumeRange>
        <pitchRange>0.94~1.04</pitchRange>
      </li>
    </subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sound_Overmind_Summon</defName>
    <context>MapOnly</context>
    <maxSimultaneous>2</maxSimultaneous>
    <subSounds>
      <li>
        <grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Swarm/Overmind_Summon</clipPath></li></grains>
        <volumeRange>52~62</volumeRange>
        <pitchRange>0.95~1.06</pitchRange>
      </li>
    </subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sound_Overmind_Collapse</defName>
    <context>MapOnly</context>
    <maxSimultaneous>1</maxSimultaneous>
    <subSounds>
      <li>
        <grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Swarm/Overmind_Collapse</clipPath></li></grains>
        <volumeRange>68~76</volumeRange>
        <pitchRange>0.96~1.02</pitchRange>
      </li>
    </subSounds>
  </SoundDef>
  <FleckDef ParentName="FleckBase">
    <defName>INH_Fleck_OvermindShockwave</defName>
    <altitudeLayer>MoteOverhead</altitudeLayer>
    <fadeInTime>0.05</fadeInTime>
    <solidTime>0.22</solidTime>
    <fadeOutTime>0.75</fadeOutTime>
    <growthRate>15.0</growthRate>
    <graphicData>
      <texPath>Inheritance/SwarmVfx/INH_Vfx_OvermindShockwave</texPath>
      <shaderType>MoteGlow</shaderType>
      <color>(255, 255, 255, 245)</color>
    </graphicData>
  </FleckDef>
  <FleckDef ParentName="FleckBase">
    <defName>INH_Fleck_OvermindCrownShield</defName>
    <altitudeLayer>MoteOverhead</altitudeLayer>
    <fadeInTime>0.04</fadeInTime>
    <solidTime>0.24</solidTime>
    <fadeOutTime>0.55</fadeOutTime>
    <growthRate>1.2</growthRate>
    <graphicData>
      <texPath>Inheritance/SwarmVfx/INH_Vfx_OvermindCrownShield</texPath>
      <shaderType>MoteGlow</shaderType>
      <color>(255, 255, 255, 240)</color>
    </graphicData>
  </FleckDef>
  <FleckDef ParentName="FleckBase">
    <defName>INH_Fleck_OvermindSummonSigil</defName>
    <altitudeLayer>MoteOverhead</altitudeLayer>
    <fadeInTime>0.06</fadeInTime>
    <solidTime>0.30</solidTime>
    <fadeOutTime>0.70</fadeOutTime>
    <growthRate>2.2</growthRate>
    <graphicData>
      <texPath>Inheritance/SwarmVfx/INH_Vfx_OvermindSummonSigil</texPath>
      <shaderType>MoteGlow</shaderType>
      <color>(255, 255, 255, 245)</color>
    </graphicData>
  </FleckDef>
  <FleckDef ParentName="FleckBase">
    <defName>INH_Fleck_OvermindOverload</defName>
    <altitudeLayer>MoteOverhead</altitudeLayer>
    <fadeInTime>0.12</fadeInTime>
    <solidTime>0.28</solidTime>
    <fadeOutTime>0.75</fadeOutTime>
    <growthRate>3.5</growthRate>
    <graphicData>
      <texPath>Inheritance/SwarmVfx/INH_Vfx_OvermindOverload</texPath>
      <shaderType>MoteGlow</shaderType>
      <color>(255, 255, 255, 225)</color>
    </graphicData>
  </FleckDef>
  <FleckDef ParentName="FleckBase">
    <defName>INH_Fleck_SwarmCommandRing</defName>
    <altitudeLayer>MoteOverhead</altitudeLayer>
    <fadeInTime>0.06</fadeInTime>
    <solidTime>0.18</solidTime>
    <fadeOutTime>0.65</fadeOutTime>
    <growthRate>13.0</growthRate>
    <graphicData>
      <texPath>Inheritance/SwarmVfx/INH_Vfx_AuraRing</texPath>
      <shaderType>MoteGlow</shaderType>
      <color>(110, 245, 232, 235)</color>
    </graphicData>
  </FleckDef>
  <FleckDef ParentName="FleckBase">
    <defName>INH_Fleck_SwarmSpawnRing</defName>
    <altitudeLayer>MoteOverhead</altitudeLayer>
    <fadeInTime>0.06</fadeInTime>
    <solidTime>0.22</solidTime>
    <fadeOutTime>0.70</fadeOutTime>
    <growthRate>9.0</growthRate>
    <graphicData>
      <texPath>Inheritance/SwarmVfx/INH_Vfx_AuraRing</texPath>
      <shaderType>MoteGlow</shaderType>
      <color>(255, 168, 84, 240)</color>
    </graphicData>
  </FleckDef>
  <FleckDef ParentName="FleckBase">
    <defName>INH_Fleck_SwarmHealMist</defName>
    <altitudeLayer>MoteOverhead</altitudeLayer>
    <fadeInTime>0.10</fadeInTime>
    <solidTime>0.35</solidTime>
    <fadeOutTime>0.85</fadeOutTime>
    <growthRate>4.5</growthRate>
    <graphicData>
      <texPath>Inheritance/SwarmVfx/INH_Vfx_HealMist</texPath>
      <shaderType>MoteGlow</shaderType>
      <color>(125, 255, 185, 215)</color>
    </graphicData>
  </FleckDef>
  <FleckDef ParentName="FleckBase">
    <defName>INH_Fleck_SwarmShieldHex</defName>
    <altitudeLayer>MoteOverhead</altitudeLayer>
    <fadeInTime>0.04</fadeInTime>
    <solidTime>0.28</solidTime>
    <fadeOutTime>0.48</fadeOutTime>
    <growthRate>1.2</growthRate>
    <graphicData>
      <texPath>Inheritance/SwarmVfx/INH_Vfx_ShieldHex</texPath>
      <shaderType>MoteGlow</shaderType>
      <color>(125, 230, 255, 235)</color>
    </graphicData>
  </FleckDef>
  <FleckDef ParentName="FleckBase">
    <defName>INH_Fleck_SwarmMuzzleCyan</defName>
    <altitudeLayer>MoteOverhead</altitudeLayer>
    <fadeInTime>0.02</fadeInTime>
    <solidTime>0.10</solidTime>
    <fadeOutTime>0.24</fadeOutTime>
    <growthRate>2.0</growthRate>
    <graphicData>
      <texPath>Inheritance/SwarmVfx/INH_Vfx_MuzzleBurst</texPath>
      <shaderType>MoteGlow</shaderType>
      <color>(120, 245, 255, 255)</color>
    </graphicData>
  </FleckDef>
  <FleckDef ParentName="FleckBase">
    <defName>INH_Fleck_SwarmMuzzleGold</defName>
    <altitudeLayer>MoteOverhead</altitudeLayer>
    <fadeInTime>0.02</fadeInTime>
    <solidTime>0.14</solidTime>
    <fadeOutTime>0.30</fadeOutTime>
    <growthRate>2.4</growthRate>
    <graphicData>
      <texPath>Inheritance/SwarmVfx/INH_Vfx_MuzzleBurst</texPath>
      <shaderType>MoteGlow</shaderType>
      <color>(255, 224, 115, 255)</color>
    </graphicData>
  </FleckDef>
  <FleckDef ParentName="FleckBase">
    <defName>INH_Fleck_SwarmDashTrail</defName>
    <altitudeLayer>MoteOverhead</altitudeLayer>
    <fadeInTime>0.02</fadeInTime>
    <solidTime>0.12</solidTime>
    <fadeOutTime>0.30</fadeOutTime>
    <growthRate>-0.5</growthRate>
    <graphicData>
      <texPath>Inheritance/SwarmVfx/INH_Vfx_DashTrail</texPath>
      <shaderType>MoteGlow</shaderType>
      <color>(150, 245, 255, 210)</color>
    </graphicData>
  </FleckDef>
  <ThingDef ParentName="BaseBullet">
    <defName>INH_Proj_SwarmMineralShard</defName>
    <label>mineral pressure shard</label>
    <graphicData>
      <texPath>Inheritance/SwarmVfx/INH_Proj_MineralShard</texPath>
      <graphicClass>Graphic_Single</graphicClass>
      <shaderType>MoteGlow</shaderType>
      <drawSize>1.45</drawSize>
    </graphicData>
    <projectile>
      <damageDef>Bullet</damageDef>
      <damageAmountBase>14</damageAmountBase>
      <armorPenetrationBase>0.35</armorPenetrationBase>
      <stoppingPower>1.2</stoppingPower>
      <speed>44</speed>
    </projectile>
  </ThingDef>
  <ThingDef ParentName="BaseBullet">
    <defName>INH_Proj_SwarmResonancePulse</defName>
    <label>crystal resonance pulse</label>
    <graphicData>
      <texPath>Inheritance/SwarmVfx/INH_Proj_ResonancePulse</texPath>
      <graphicClass>Graphic_Single</graphicClass>
      <shaderType>MoteGlow</shaderType>
      <drawSize>1.65</drawSize>
    </graphicData>
    <projectile>
      <damageDef>Bullet</damageDef>
      <damageAmountBase>18</damageAmountBase>
      <armorPenetrationBase>0.45</armorPenetrationBase>
      <stoppingPower>1.8</stoppingPower>
      <speed>36</speed>
    </projectile>
  </ThingDef>
  <HediffDef>
    <defName>INH_Hediff_SwarmCommandSurge</defName>
    <hediffClass>HediffWithComps</hediffClass>
    <label>swarm command surge</label>
    <description>Coordinated resonance boost from a Reduction Swarm Node Commander.</description>
    <isBad>false</isBad>
    <initialSeverity>1.0</initialSeverity>
    <comps>
      <li Class="HediffCompProperties_SeverityPerDay">
        <severityPerDay>-12.0</severityPerDay>
      </li>
    </comps>
    <stages>
      <li>
        <capMods>
          <li>
            <capacity>Moving</capacity>
            <offset>0.25</offset>
          </li>
        </capMods>
      </li>
    </stages>
  </HediffDef>
'@)
        foreach ($sr in $swarmRaceDefs) {
            $u = $sr.Unit
            [void]$srSb.AppendLine("  <ThingDef ParentName=`"BaseInsect`">")
            [void]$srSb.AppendLine("    <defName>INH_Race_Swarm_$u</defName>")
            [void]$srSb.AppendLine("    <label>$($sr.En)</label>")
            [void]$srSb.AppendLine("    <description>Bio-mineral Reduction Swarm organism ($u).</description>")
            [void]$srSb.AppendLine("    <statBases>")
            [void]$srSb.AppendLine("      <MoveSpeed>$($sr.Speed)</MoveSpeed>")
            [void]$srSb.AppendLine("      <ComfyTemperatureMin>-40</ComfyTemperatureMin>")
            [void]$srSb.AppendLine("      <ComfyTemperatureMax>60</ComfyTemperatureMax>")
            [void]$srSb.AppendLine("      <ArmorRating_Sharp>$($sr.Sharp)</ArmorRating_Sharp>")
            [void]$srSb.AppendLine("      <ArmorRating_Blunt>$($sr.Blunt)</ArmorRating_Blunt>")
            [void]$srSb.AppendLine("      <MarketValue>300</MarketValue>")
            [void]$srSb.AppendLine("    </statBases>")
            if ($sr.Drops) {
                [void]$srSb.AppendLine("    <butcherProducts>$($sr.Drops)</butcherProducts>")
            }
            [void]$srSb.AppendLine("    <tools>")
            [void]$srSb.AppendLine("      <li>")
            [void]$srSb.AppendLine("        <label>$($sr.Tool)</label>")
            [void]$srSb.AppendLine("        <capacities><li>Cut</li><li>Blunt</li></capacities>")
            [void]$srSb.AppendLine("        <power>$($sr.Power)</power>")
            [void]$srSb.AppendLine("        <cooldownTime>$($sr.Cd)</cooldownTime>")
            [void]$srSb.AppendLine("        <linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup>")
            [void]$srSb.AppendLine("      </li>")
            [void]$srSb.AppendLine("    </tools>")
            [void]$srSb.AppendLine("    <race>")
            [void]$srSb.AppendLine("      <body>BeetleLike</body>")
            [void]$srSb.AppendLine("      <baseBodySize>$($sr.Body)</baseBodySize>")
            [void]$srSb.AppendLine("      <baseHungerRate>0.25</baseHungerRate>")
            [void]$srSb.AppendLine("      <baseHealthScale>$($sr.Health)</baseHealthScale>")
            [void]$srSb.AppendLine("      <useMeatFrom>Megaspider</useMeatFrom>")
            [void]$srSb.AppendLine("      <lifeExpectancy>12</lifeExpectancy>")
            [void]$srSb.AppendLine("      <lifeStageAges>")
            [void]$srSb.AppendLine("        <li><def>EusocialInsectLarva</def><minAge>0</minAge></li>")
            [void]$srSb.AppendLine("        <li><def>EusocialInsectJuvenile</def><minAge>0.03</minAge></li>")
            [void]$srSb.AppendLine("        <li><def>EusocialInsectAdult</def><minAge>0.2</minAge></li>")
            [void]$srSb.AppendLine("      </lifeStageAges>")
            [void]$srSb.AppendLine("      <soundMeleeHitPawn>INH_Sound_Swarm_Impact</soundMeleeHitPawn>")
            [void]$srSb.AppendLine("      <soundMeleeHitBuilding>INH_Sound_Swarm_Impact</soundMeleeHitBuilding>")
            [void]$srSb.AppendLine("      <soundMeleeMiss>Pawn_Melee_BigBash_Miss</soundMeleeMiss>")
            [void]$srSb.AppendLine("    </race>")
            [void]$srSb.AppendLine("    <comps>")
            [void]$srSb.AppendLine("      <li Class=`"Inheritance.World.CompProperties_SwarmUnitBehavior`">")
            [void]$srSb.AppendLine("        <role>$u</role>")
            if ($sr.Proj) { [void]$srSb.AppendLine("        <projectileDefName>$($sr.Proj)</projectileDefName>") }
            [void]$srSb.AppendLine("        <rangedRange>$($sr.Range)</rangedRange>")
            [void]$srSb.AppendLine("        <abilityIntervalTicks>$($sr.Interval)</abilityIntervalTicks>")
            [void]$srSb.AppendLine("        <auraRadius>$($sr.Aura)</auraRadius>")
            [void]$srSb.AppendLine("        <healAmount>$($sr.Heal)</healAmount>")
            [void]$srSb.AppendLine("        <maxSpawns>$($sr.MaxSpawns)</maxSpawns>")
            [void]$srSb.AppendLine("      </li>")
            [void]$srSb.AppendLine("    </comps>")
            [void]$srSb.AppendLine("  </ThingDef>")
            [void]$srJaSb.AppendLine("  <INH_Race_Swarm_${u}.label>$($sr.Ja)</INH_Race_Swarm_${u}.label>")
        }
        [void]$srSb.AppendLine('</Defs>')
        [void]$srJaSb.AppendLine('</LanguageData>')
        [IO.File]::WriteAllText((Join-Path $worldDefsDir "SwarmUnitRaces.xml"), $srSb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
        $worldJaTdDir = Join-Path $OutputRoot "Inheritance.World\Languages\Japanese\DefInjected\ThingDef"
        New-Item -ItemType Directory -Force -Path $worldJaTdDir | Out-Null
        [IO.File]::WriteAllText((Join-Path $worldJaTdDir "INH_SwarmRaces_JA.xml"), $srJaSb.ToString(), (New-Object System.Text.UTF8Encoding($false)))

        $wiredSwarmKinds = 0
        foreach ($xmlName in @('Stage1Swarm.xml', 'FactionsAndIncidents.xml')) {
            $xmlPath = Join-Path $worldDefsDir $xmlName
            if (!(Test-Path -LiteralPath $xmlPath)) { continue }
            $doc = Read-StagedXml $xmlPath
            $changed = $false
            foreach ($pk in $doc.Defs.PawnKindDef) {
                $dn = [string]$pk.defName
                if (!$swarmMap.ContainsKey($dn)) { continue }
                $info = $swarmMap[$dn]
                $u = $info.Unit
                $hasMulti = (Test-Path -LiteralPath (Join-Path $swarmTexDir "INH_Swarm_${u}_south.png")) -and
                            (Test-Path -LiteralPath (Join-Path $swarmTexDir "INH_Swarm_${u}_east.png")) -and
                            (Test-Path -LiteralPath (Join-Path $swarmTexDir "INH_Swarm_${u}_north.png"))
                $hasSingle = Test-Path -LiteralPath (Join-Path $swarmTexDir "INH_Swarm_${u}.png")
                if (-not $hasMulti -and -not $hasSingle) { continue }
                # Switch from shared Megaspider to dedicated bio-mineral unit race!
                if ($null -ne $pk.race) { $pk.race = "INH_Race_Swarm_$u" }
                $stageIdx = 0
                foreach ($ls in $pk.lifeStages.li) {
                    if ($null -ne $ls.bodyGraphicData) {
                        $ls.bodyGraphicData.texPath = "Inheritance/Swarm/INH_Swarm_$u"
                        if ($null -ne $ls.bodyGraphicData.drawSize) {
                            $ls.bodyGraphicData.drawSize = $info.Sizes[[Math]::Min($stageIdx, $info.Sizes.Count - 1)]
                        }
                        if ($null -ne $ls.bodyGraphicData.color) {
                            $ls.bodyGraphicData.color = "(255,255,255)"
                        } else {
                            $ce = $doc.CreateElement("color"); $ce.InnerText = "(255,255,255)"; [void]$ls.bodyGraphicData.AppendChild($ce)
                        }
                        $existingGc = $ls.bodyGraphicData.SelectSingleNode("graphicClass")
                        if ($hasMulti) {
                            if ($null -ne $existingGc) { [void]$ls.bodyGraphicData.RemoveChild($existingGc) }
                        } else {
                            if ($null -eq $existingGc) {
                                $ge = $doc.CreateElement("graphicClass"); $ge.InnerText = "Graphic_Single"; [void]$ls.bodyGraphicData.AppendChild($ge)
                            } else { $existingGc.InnerText = "Graphic_Single" }
                        }
                    }
                    $stageIdx++
                }
                $wiredSwarmKinds++
                $changed = $true
            }
            if ($changed) {
                $ws = New-Object System.Xml.XmlWriterSettings
                $ws.Indent = $true; $ws.Encoding = New-Object System.Text.UTF8Encoding($false)
                $wr = [System.Xml.XmlWriter]::Create($xmlPath, $ws)
                try { $doc.Save($wr) } finally { $wr.Close() }
            }
        }
        # Ensure INH_ReductionSwarm FactionDef NEVER auto-flees or panics when allies fall!
        $swarmFacXml = Join-Path $worldDefsDir "FactionsAndIncidents.xml"
        if (Test-Path -LiteralPath $swarmFacXml) {
            $sfDoc = Read-StagedXml $swarmFacXml
            $sfNode = $sfDoc.SelectSingleNode("/Defs/FactionDef[defName='INH_ReductionSwarm']")
            if ($null -ne $sfNode) {
                foreach ($tag in @('autoFlee', 'animalsFleeDanger')) {
                    $el = $sfNode.SelectSingleNode($tag)
                    if ($null -eq $el) {
                        $el = $sfDoc.CreateElement($tag)
                        [void]$sfNode.AppendChild($el)
                    }
                    $el.InnerText = 'false'
                }
                $wsSf = New-Object System.Xml.XmlWriterSettings
                $wsSf.Indent = $true; $wsSf.Encoding = New-Object System.Text.UTF8Encoding($false)
                $wrSf = [System.Xml.XmlWriter]::Create($swarmFacXml, $wsSf)
                try { $sfDoc.Save($wrSf) } finally { $wrSf.Close() }
            }
        }

        Write-Host "[4g/5] Auto-wired $wiredSwarmKinds Reduction Swarm PawnKindDefs to custom bio-mineral sprites."
    }

    $hairCatDir = Join-Path $OutputRoot "Inheritance.Core\Textures\Inheritance\Hair\Catalog"
    if (Test-Path -LiteralPath $hairCatDir) {
        $hairSpecs = @(
            @{ Id='H01_Starmound_Female';  Tag='INH_Hair_Starmound';  Gender='Female';    LabelEn='starmound starlight long';    LabelJa='星墓・星灯りの長髪' },
            @{ Id='H02_Starmound_Male';    Tag='INH_Hair_Starmound';  Gender='Male';      LabelEn='starmound archivist short';   LabelJa='星墓・観測士の整髪' },
            @{ Id='H03_Irontree_Female';   Tag='INH_Hair_Irontree';   Gender='Female';    LabelEn='irontree canopy braid';       LabelJa='鉄樹・森守りの編み団子' },
            @{ Id='H04_Irontree_Male';     Tag='INH_Hair_Irontree';   Gender='Male';      LabelEn='irontree wind wolf';          LabelJa='鉄樹・風林のウルフ' },
            @{ Id='H05_Forge_Female';      Tag='INH_Hair_Forge';      Gender='Female';    LabelEn='forge artisan ponytail';      LabelJa='炉・工匠の高ポニー' },
            @{ Id='H06_Forge_Male';        Tag='INH_Hair_Forge';      Gender='Male';      LabelEn='forge hearth spiky';          LabelJa='炉・炉心技師の短髪' },
            @{ Id='H07_Whitecrown_Female'; Tag='INH_Hair_Whitecrown'; Gender='Female';    LabelEn='whitecrown sanctum half-up';  LabelJa='白冠・聖堂のハーフアップ' },
            @{ Id='H08_Whitecrown_Male';   Tag='INH_Hair_Whitecrown'; Gender='Male';      LabelEn='whitecrown envoy part';       LabelJa='白冠・外交官のセンター分け' },
            @{ Id='H09_Tidering_Female';   Tag='INH_Hair_Tidering';   Gender='Female';    LabelEn='tidering navigator bob';      LabelJa='潮環・航海士の外ハネボブ' },
            @{ Id='H10_Tidering_Male';     Tag='INH_Hair_Tidering';   Gender='Male';      LabelEn='tidering breeze layer';       LabelJa='潮環・操舵手のレイヤー' },
            @{ Id='H11_Skymark_Female';    Tag='INH_Hair_Skymark';    Gender='Female';    LabelEn='skymark twin tails';          LabelJa='空標・風塔のツインテール' },
            @{ Id='H12_Skymark_Male';      Tag='INH_Hair_Skymark';    Gender='Male';      LabelEn='skymark asym streamline';     LabelJa='空標・飛空士のアシメ短髪' },
            @{ Id='H13_Sphere_BraidCrown'; Tag='INH_Hair_Sphere';     Gender='Female';    LabelEn='sphere braid crown';          LabelJa='継承圏・儀礼の編み冠' },
            @{ Id='H14_Sphere_ShortBob';   Tag='INH_Hair_Sphere';     Gender='Any';       LabelEn='sphere clean bob';            LabelJa='継承圏・汎用ショートボブ' },
            @{ Id='H15_Sphere_LongTied';   Tag='INH_Hair_Sphere';     Gender='Male';      LabelEn='sphere low tied long';        LabelJa='継承圏・長髪ひとつ結び' },
            @{ Id='H16_Sphere_FluffyCurls';Tag='INH_Hair_Sphere';     Gender='Any';       LabelEn='sphere fluffy curls';         LabelJa='継承圏・ふんわりカール' },
            @{ Id='H17_Starmound_SideBraid';    Tag='INH_Hair_Starmound';  Gender='Female'; LabelEn='starmound side braid';      LabelJa='星墓・片側お下げ編み' },
            @{ Id='H18_Starmound_SweptBack';    Tag='INH_Hair_Starmound';  Gender='Male';   LabelEn='starmound swept back';      LabelJa='星墓・オールバック短髪' },
            @{ Id='H19_Irontree_HimeWave';      Tag='INH_Hair_Irontree';   Gender='Female'; LabelEn='irontree hime wave';        LabelJa='鉄樹・森の姫カット長髪' },
            @{ Id='H20_Irontree_SoftMash';      Tag='INH_Hair_Irontree';   Gender='Male';   LabelEn='irontree soft mash';        LabelJa='鉄樹・ナチュラルマッシュ' },
            @{ Id='H21_Forge_SidePony';         Tag='INH_Hair_Forge';      Gender='Female'; LabelEn='forge side ponytail';       LabelJa='炉・活発なサイドポニー' },
            @{ Id='H22_Forge_UndercutCrop';     Tag='INH_Hair_Forge';      Gender='Male';   LabelEn='forge undercut crop';       LabelJa='炉・ツーブロック短髪' },
            @{ Id='H23_Whitecrown_NobleChignon';Tag='INH_Hair_Whitecrown'; Gender='Female'; LabelEn='whitecrown noble chignon';  LabelJa='白冠・高貴なシニヨン' },
            @{ Id='H24_Whitecrown_NobleSweep';  Tag='INH_Hair_Whitecrown'; Gender='Male';   LabelEn='whitecrown noble sweep';    LabelJa='白冠・貴族の流し長髪' },
            @{ Id='H25_Tidering_TwinBuns';      Tag='INH_Hair_Tidering';   Gender='Female'; LabelEn='tidering twin buns';        LabelJa='潮環・港市の双子団子' },
            @{ Id='H26_Tidering_TideWave';      Tag='INH_Hair_Tidering';   Gender='Male';   LabelEn='tidering tide wave';        LabelJa='潮環・潮風ウェーブ短髪' },
            @{ Id='H27_Skymark_AsymBob';        Tag='INH_Hair_Skymark';    Gender='Female'; LabelEn='skymark asymmetric bob';    LabelJa='空標・疾風のアシメボブ' },
            @{ Id='H28_Skymark_WindKnot';       Tag='INH_Hair_Skymark';    Gender='Male';   LabelEn='skymark wind topknot';      LabelJa='空標・風結びハーフアップ' },
            @{ Id='H29_Sphere_LongRinglets';    Tag='INH_Hair_Sphere';     Gender='Female'; LabelEn='sphere ceremonial ringlets';LabelJa='継承圏・儀礼の縦ロール' },
            @{ Id='H30_Sphere_CenterBob';       Tag='INH_Hair_Sphere';     Gender='Any';    LabelEn='sphere center bob';         LabelJa='継承圏・クラシカルボブ' },
            @{ Id='H31_Sphere_ElderLong';       Tag='INH_Hair_Sphere';     Gender='Male';   LabelEn='sphere elder straight';     LabelJa='継承圏・長老の直毛長髪' },
            @{ Id='H32_Sphere_AhogeShort';      Tag='INH_Hair_Sphere';     Gender='Any';    LabelEn='sphere lively ahoge short'; LabelJa='継承圏・跳ね毛ショート' }
        )
        $hDefSb = New-Object System.Text.StringBuilder
        $hJaSb = New-Object System.Text.StringBuilder
        [void]$hDefSb.AppendLine('<?xml version="1.0" encoding="utf-8"?>'); [void]$hDefSb.AppendLine('<Defs>')
        [void]$hJaSb.AppendLine('<?xml version="1.0" encoding="utf-8"?>'); [void]$hJaSb.AppendLine('<LanguageData>')
        $catHairCount = 0
        foreach ($hs in $hairSpecs) {
            $id = $hs.Id
            if ((Test-Path -LiteralPath (Join-Path $hairCatDir "INH_Hair_${id}_south.png")) -and
                (Test-Path -LiteralPath (Join-Path $hairCatDir "INH_Hair_${id}_east.png")) -and
                (Test-Path -LiteralPath (Join-Path $hairCatDir "INH_Hair_${id}_north.png"))) {
                $catHairCount++
                [void]$hDefSb.AppendLine("  <HairDef>")
                [void]$hDefSb.AppendLine("    <defName>INH_Hair_$id</defName>")
                [void]$hDefSb.AppendLine("    <label>$($hs.LabelEn)</label>")
                [void]$hDefSb.AppendLine("    <styleGender>$($hs.Gender)</styleGender>")
                [void]$hDefSb.AppendLine("    <texPath>Inheritance/Hair/Catalog/INH_Hair_$id</texPath>")
                # Vanilla cultures contribute base weight through style tags. The gene filter
                # restricts each species to its own set and the shared Sphere styles.
                $lengthTag = if ($id -match '^H(02|06|09|10|12|14)_') { 'HairShort' } else { 'HairLong' }
                [void]$hDefSb.AppendLine("    <category>Urban</category>")
                if ($hs.Tag -ne 'INH_Hair_Sphere') {
                    $required = $hs.Tag.Replace('INH_Hair_', 'INH_Appearance_')
                    [void]$hDefSb.AppendLine("    <requiredGene MayRequire=`"Ludeon.RimWorld.Biotech`">$required</requiredGene>")
                }
                [void]$hDefSb.AppendLine("    <styleTags><li>$($hs.Tag)</li><li>INH_AnimeHair</li><li>$lengthTag</li><li>Urban</li><li>Rural</li><li>Tribal</li><li>Punk</li><li>Soldier</li></styleTags>")
                [void]$hDefSb.AppendLine("  </HairDef>")
                [void]$hJaSb.AppendLine("  <INH_Hair_${id}.label>$($hs.LabelJa)</INH_Hair_${id}.label>")
            }
        }
        [void]$hDefSb.AppendLine('</Defs>')
        [void]$hJaSb.AppendLine('</LanguageData>')
        if ($catHairCount -gt 0) {
            $hDefPath = Join-Path $OutputRoot "Inheritance.Core\Defs\Inheritance_17\INH_AnimeHairCatalog_16.xml"
            $hJaDir = Join-Path $OutputRoot "Inheritance.Core\Languages\Japanese\DefInjected\HairDef"
            New-Item -ItemType Directory -Force -Path $hJaDir | Out-Null
            [IO.File]::WriteAllText($hDefPath, $hDefSb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
            [IO.File]::WriteAllText((Join-Path $hJaDir "INH_AnimeHairCatalog_16_JA.xml"), $hJaSb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
            Write-Host "[4g/5] Auto-wired $catHairCount custom anime HairDefs (+ JA DefInjected)."
        }
    }

    # Auto-wire 18 Heirlooms custom icons (replaces vanilla Gold fallback with dedicated relic PNGs!)
    $heirloomTexDir = Join-Path $OutputRoot "Inheritance.Core\Textures\Inheritance\Heirlooms"
    $heirloomXml = Join-Path $OutputRoot "Inheritance.Core\Defs\Inheritance_17\449a-SixCultureHeirlooms_Defs.xml"
    if ((Test-Path -LiteralPath $heirloomTexDir) -and (Test-Path -LiteralPath $heirloomXml)) {
        $hDoc = Read-StagedXml $heirloomXml
        $hWired = 0
        foreach ($td in $hDoc.Defs.ThingDef) {
            $dn = [string]$td.defName
            if ([string]::IsNullOrWhiteSpace($dn)) { continue }
            $png = Join-Path $heirloomTexDir "$dn.png"
            if ((Test-Path -LiteralPath $png) -and ($null -ne $td.graphicData)) {
                $td.graphicData.texPath = "Inheritance/Heirlooms/$dn"
                if ($null -ne $td.graphicData.graphicClass) { $td.graphicData.graphicClass = "Graphic_Single" }
                $hWired++
            }
        }
        if ($hWired -gt 0) {
            $ws = New-Object System.Xml.XmlWriterSettings
            $ws.Indent = $true; $ws.Encoding = New-Object System.Text.UTF8Encoding($false)
            $wr = [System.Xml.XmlWriter]::Create($heirloomXml, $ws)
            try { $hDoc.Save($wr) } finally { $wr.Close() }
            Write-Host "[4g/5] Auto-wired $hWired custom Heirloom relic PNGs (0 vanilla Gold fallbacks)."
        }
    }

    # [4h/5] Trim XenotypeDef catalog to the 6 canonical species ONLY (remove 10 extra specialist presets)
    $sixCanonicalXenos = @('INH_Xeno_Starmound','INH_Xeno_Irontree','INH_Xeno_Forge','INH_Xeno_Whitecrown','INH_Xeno_Tidering','INH_Xeno_Skymark')
    $xenoXmlPath = Join-Path $OutputRoot "Inheritance.Core\Defs\Inheritance_17\Xenotypes_16.xml"
    if (Test-Path -LiteralPath $xenoXmlPath) {
        $xDoc = Read-StagedXml $xenoXmlPath
        $removedXenos = 0
        foreach ($xn in @($xDoc.SelectNodes('/Defs/XenotypeDef'))) {
            $dn = [string]$xn.defName
            if ($sixCanonicalXenos -notcontains $dn) {
                [void]$xn.ParentNode.RemoveChild($xn)
                $removedXenos++
            }
        }
        $ws = New-Object System.Xml.XmlWriterSettings
        $ws.Indent = $true; $ws.Encoding = New-Object System.Text.UTF8Encoding($false)
        $wr = [System.Xml.XmlWriter]::Create($xenoXmlPath, $ws)
        try { $xDoc.Save($wr) } finally { $wr.Close() }

        # Clean matching specialist references from FactionsAndIncidents.xml xenotypeChances
        $facXmlPath = Join-Path $OutputRoot "Inheritance.World\Defs\Inheritance_17\FactionsAndIncidents.xml"
        if (Test-Path -LiteralPath $facXmlPath) {
            $fDoc = Read-StagedXml $facXmlPath
            $fChanged = $false
            foreach ($xc in @($fDoc.SelectNodes('//xenotypeChances/*'))) {
                if ($xc.LocalName.StartsWith('INH_Xeno_', [StringComparison]::Ordinal) -and ($sixCanonicalXenos -notcontains $xc.LocalName)) {
                    [void]$xc.ParentNode.RemoveChild($xc)
                    $fChanged = $true
                }
            }
            if ($fChanged) {
                $wr2 = [System.Xml.XmlWriter]::Create($facXmlPath, $ws)
                try { $fDoc.Save($wr2) } finally { $wr2.Close() }
            }
        }

        # Clean matching specialist keys from Japanese DefInjected/XenotypeDef (both base and Compat\Biotech)
        foreach ($jaXenoDir in @(
            (Join-Path $OutputRoot "Inheritance.Core\Languages\Japanese\DefInjected\XenotypeDef"),
            (Join-Path $OutputRoot "Inheritance.Core\Compat\Biotech\Languages\Japanese\DefInjected\XenotypeDef")
        )) {
            if (Test-Path -LiteralPath $jaXenoDir) {
                foreach ($jf in (Get-ChildItem -LiteralPath $jaXenoDir -Filter '*.xml' -File)) {
                    $jDoc = Read-StagedXml $jf.FullName
                    $jChanged = $false
                    foreach ($kn in @($jDoc.DocumentElement.ChildNodes)) {
                        if ($kn.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
                        $prefix = ($kn.LocalName -split '\.')[0]
                        if ($prefix.StartsWith('INH_Xeno_', [StringComparison]::Ordinal) -and ($sixCanonicalXenos -notcontains $prefix)) {
                            [void]$kn.ParentNode.RemoveChild($kn)
                            $jChanged = $true
                        }
                    }
                    if ($jChanged) {
                        $wr3 = [System.Xml.XmlWriter]::Create($jf.FullName, $ws)
                        try { $jDoc.Save($wr3) } finally { $wr3.Close() }
                    }
                }
            }
        }
        Write-Host "[4h/5] Trimmed Xenotypes to 6 canonical species (removed $removedXenos specialist presets)."
    }

    # [4i/5] Wire 24 new Type2/Type3 Face HeadTypeDefs (total 36 faces) & 72 brand-new Cultural Expansion items
    $wireFacesCultureScript = Join-Path $PSScriptRoot "ArtPipeline\Wire-FacesAndCulture72.ps1"
    if (Test-Path -LiteralPath $wireFacesCultureScript) {
        & $wireFacesCultureScript -OutputRoot $OutputRoot
    }

    # [4j/5] Wire Stage 14 Mixed-Species Bandits (stateless) & Center Overmind Boss
    $wireStage14Script = Join-Path $PSScriptRoot "ArtPipeline\Wire-Stage14BanditsAndBoss.ps1"
    if (Test-Path -LiteralPath $wireStage14Script) {
        & $wireStage14Script -CoreDir (Join-Path $OutputRoot "Inheritance.Core") -WorldDir (Join-Path $OutputRoot "Inheritance.World")
    }

    # [4k/5] Wire Stage 15 Racial Abilities (7) & Expanded Functional Genes (6+36)
    $wireStage15Genes = Join-Path $PSScriptRoot "ArtPipeline\Wire-Stage15GenesAndAbilities.ps1"
    if (Test-Path -LiteralPath $wireStage15Genes) {
        & $wireStage15Genes -CoreDir (Join-Path $OutputRoot "Inheritance.Core")
    }

    # [4l/5] Wire Stage 15 Animals (6), Mega-Wonders (6), Doctrines (4), Weather (3), Ancient Vault, BGM & Ability SFX
    $wireStage15World = Join-Path $PSScriptRoot "ArtPipeline\Wire-Stage15WorldContent.ps1"
    if (Test-Path -LiteralPath $wireStage15World) {
        & $wireStage15World -CoreDir (Join-Path $OutputRoot "Inheritance.Core") -WorldDir (Join-Path $OutputRoot "Inheritance.World")
    }

    # Copy Stage 15 BGM & Ability SFX WAVs into staged Inheritance.Core\Sounds
    $stage15SoundsSrc = Join-Path $projectRoot "Art\Processed\Sounds\Inheritance\Stage15"
    if (Test-Path -LiteralPath $stage15SoundsSrc) {
        $stage15SoundsDst = Join-Path $OutputRoot "Inheritance.Core\Sounds\Inheritance\Stage15"
        New-Item -ItemType Directory -Force -Path $stage15SoundsDst | Out-Null
        Copy-Item -Path (Join-Path $stage15SoundsSrc "*") -Destination $stage15SoundsDst -Recurse -Force
    }
}

if ($IncludeGeneratedContent) {
    foreach ($patch in 'INH_11B_Endings.xml','INH_PhysicalCityVisit11.xml') {
        $relative = "Inheritance.World\Patches\$patch"
        $sourcePatch = Join-Path "$PSScriptRoot\ReviewedContent" $relative
        $stagedPatch = Join-Path $OutputRoot $relative
        if ((Get-FileHash -LiteralPath $sourcePatch).Hash -cne (Get-FileHash -LiteralPath $stagedPatch).Hash) {
            throw "Stage 11B patch mismatch $relative"
        }
    }
    $iconDir = Join-Path $OutputRoot 'Inheritance.Core\Textures\World\Inheritance'
    $icons = @('Capital','Major','Regional','Frontier','Delegated','PlayerTier1','PlayerTier2','PlayerTier3','PlayerTier4','PlayerTier5')
    foreach ($icon in $icons) {
        $file = Join-Path $iconDir "CityIcon_$icon.png"
        if (!(Test-Path -LiteralPath $file -PathType Leaf) -or (Get-Item -LiteralPath $file).Length -eq 0) { throw "Missing city icon $file" }
    }
}

# 5. Compute SHA-256 staging manifest
Write-Host "[5/5] Writing SHA-256 staging manifest..."
$manifestEntries = @()
foreach ($mod in $modNames) {
    $modRoot = Join-Path $OutputRoot $mod
    Get-ChildItem -LiteralPath $modRoot -Recurse -File | Sort-Object FullName | ForEach-Object {
        $hash = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        $rel = $_.FullName.Substring($OutputRoot.Length).TrimStart('\', '/') -replace '\\', '/'
        $manifestEntries += [pscustomobject]@{
            RelativePath = $rel
            Bytes        = $_.Length
            Sha256       = $hash
        }
    }
}

$manifestObj = [pscustomobject]@{
    GeneratedAtUtc    = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    OutputRoot        = $OutputRoot
    StagedMods        = $modNames
    CopiedCustomPngs  = $copiedArt
    FullContent       = [bool]$IncludeGeneratedContent
    TotalStagedFiles  = $manifestEntries.Count
    NativeVerified    = $false
    Files             = $manifestEntries
}
$manifestPath = Join-Path $OutputRoot "StagingManifest.json"
$manifestObj | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $manifestPath -Encoding UTF8

Write-Output "STAGING_OK files=$($manifestEntries.Count) custom_pngs=$copiedArt manifest=$manifestPath"
