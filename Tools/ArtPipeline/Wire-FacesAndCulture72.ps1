[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$OutputRoot
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$coreDefsDir    = Join-Path $OutputRoot "Inheritance.Core\Defs\Inheritance_17"
$corePatchesDir = Join-Path $OutputRoot "Inheritance.Core\Patches"
$coreJaTdDir    = Join-Path $OutputRoot "Inheritance.Core\Languages\Japanese\DefInjected\ThingDef"
$coreJaRdDir    = Join-Path $OutputRoot "Inheritance.Core\Languages\Japanese\DefInjected\RecipeDef"
$coreJaHdDir    = Join-Path $OutputRoot "Inheritance.Core\Languages\Japanese\DefInjected\HediffDef"
$coreJaThDir    = Join-Path $OutputRoot "Inheritance.Core\Languages\Japanese\DefInjected\ThoughtDef"
New-Item -ItemType Directory -Force -Path $coreDefsDir, $corePatchesDir, $coreJaTdDir, $coreJaRdDir, $coreJaHdDir, $coreJaThDir | Out-Null

function Read-XmlSafe([string]$Path) {
    $s = New-Object System.Xml.XmlReaderSettings
    $s.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $s.XmlResolver = $null
    $d = New-Object System.Xml.XmlDocument
    $d.XmlResolver = $null
    $r = [System.Xml.XmlReader]::Create($Path, $s)
    try { $d.Load($r) } finally { $r.Close() }
    return $d
}

function Save-XmlSafe([System.Xml.XmlDocument]$Doc, [string]$Path) {
    $ws = New-Object System.Xml.XmlWriterSettings
    $ws.Indent = $true
    $ws.Encoding = $utf8NoBom
    $w = [System.Xml.XmlWriter]::Create($Path, $ws)
    try { $Doc.Save($w) } finally { $w.Close() }
}

# ==============================================================================
# PART 1: Wire 24 New Type2/Type3 HeadTypeDefs (Total 36 Faces across 6 Species)
# ==============================================================================
$visPath = Join-Path $coreDefsDir "SpeciesBiotechVisuals.xml"
$addedHeads = 0
if (Test-Path -LiteralPath $visPath) {
    $vDoc = Read-XmlSafe $visPath
    $defsNode = $vDoc.DocumentElement
    $speciesList = @(
        @{ Cap='Starmound';  Low='starmound'  },
        @{ Cap='Irontree';   Low='irontree'   },
        @{ Cap='Forge';      Low='forge'      },
        @{ Cap='Whitecrown'; Low='whitecrown' },
        @{ Cap='Tidering';   Low='tidering'   },
        @{ Cap='Skymark';    Low='skymark'    }
    )
    foreach ($sp in $speciesList) {
        $cap = $sp.Cap; $low = $sp.Low
        $headDir = Join-Path $OutputRoot "Inheritance.Core\Textures\Inheritance\Species\$low\Head"
        $geneNode = $vDoc.SelectSingleNode("/Defs/GeneDef[defName='INH_Appearance_$cap']")
        $fhtNode = if ($geneNode) { $geneNode.SelectSingleNode("forcedHeadTypes") } else { $null }

        foreach ($g in @('Male', 'Female')) {
            foreach ($t in @('Type2', 'Type3')) {
                $pngTest = Join-Path $headDir "${g}_${t}_south.png"
                if (!(Test-Path -LiteralPath $pngTest)) { continue }
                $dn = "INH_Head_${cap}_${g}_${t}"
                if ($null -eq $vDoc.SelectSingleNode("/Defs/HeadTypeDef[defName='$dn']")) {
                    $ht = $vDoc.CreateElement("HeadTypeDef")
                    $ht.SetAttribute("ParentName", "AverageBase")
                    $ht.SetAttribute("MayRequire", "Ludeon.RimWorld.Biotech")

                    $eDn = $vDoc.CreateElement("defName"); $eDn.InnerText = $dn; [void]$ht.AppendChild($eDn)
                    $eGp = $vDoc.CreateElement("graphicPath"); $eGp.InnerText = "Inheritance/Species/$low/Head/${g}_${t}"; [void]$ht.AppendChild($eGp)
                    $eGn = $vDoc.CreateElement("gender"); $eGn.InnerText = $g; [void]$ht.AppendChild($eGn)
                    $eRc = $vDoc.CreateElement("randomChosen"); $eRc.InnerText = "false"; [void]$ht.AppendChild($eRc)
                    $eRg = $vDoc.CreateElement("requiredGenes")
                    $eLi = $vDoc.CreateElement("li"); $eLi.InnerText = "INH_Appearance_$cap"; [void]$eRg.AppendChild($eLi)
                    [void]$ht.AppendChild($eRg)
                    [void]$defsNode.AppendChild($ht)
                    $addedHeads++
                }
                if ($null -ne $fhtNode) {
                    $exists = $false
                    foreach ($c in $fhtNode.ChildNodes) { if ($c.InnerText -eq $dn) { $exists = $true; break } }
                    if (-not $exists) {
                        $li = $vDoc.CreateElement("li"); $li.InnerText = $dn; [void]$fhtNode.AppendChild($li)
                    }
                }
            }
        }
    }
    Save-XmlSafe $vDoc $visPath
}

# ==============================================================================
# PART 2: Wire Swarm Drops (8) + 6 Cultural Farm Crops/Harvests/Processed (18)
#         + 12 Self-Crafting Recipes for Existing Cultural Goods (INH_Good_*)
# ==============================================================================
$matTexDir = Join-Path $OutputRoot "Inheritance.Core\Textures\Inheritance\MaterialExpansion"
$wiredMatDefs = 0
if (Test-Path -LiteralPath $matTexDir) {
    $ms = New-Object System.Text.StringBuilder
    $mJaTd = New-Object System.Text.StringBuilder
    $mJaRd = New-Object System.Text.StringBuilder
    [void]$ms.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$ms.AppendLine('<Defs>')
    [void]$mJaTd.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$mJaTd.AppendLine('<LanguageData>')
    [void]$mJaRd.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$mJaRd.AppendLine('<LanguageData>')

    function Add-MatJa([string]$dn, [string]$label, [string]$desc) {
        [void]$mJaTd.AppendLine("  <${dn}.label>$label</${dn}.label>")
        [void]$mJaTd.AppendLine("  <${dn}.description>$desc</${dn}.description>")
    }

    # --- 2A. 6 Swarm Corpse Butcher Drops + 2 Refined Swarm Materials ---
    $swarmDrops = @(
        @{ Dn='INH_Swarm_CrystalShard';   En='reduction crystal shard';    Ja='還元結晶片';     Val='16'; Stack='75'; Mass='0.25'; Desc='Razor-sharp turquoise bio-mineral crystal shard extracted from Reduction Swarm corpses.'; JaDesc='還元群の死体解体から抽出される高硬度の青緑結晶片。高貫通武器や光学設備の素材。' },
        @{ Dn='INH_Swarm_BioMembrane';    En='bio-mineral membrane';       Ja='生体多層膜';     Val='14'; Stack='75'; Mass='0.20'; Desc='Flexible layered bio-mineral tissue recovered from Reduction Swarm organisms.'; JaDesc='還元群の体内から採取される強靭な生体多層膜。装身具や高機能医療材の素材。' },
        @{ Dn='INH_Swarm_HardShellPlate'; En='hardened carapace plate';    Ja='硬化鉱殻板';     Val='18'; Stack='75'; Mass='0.45'; Desc='Dense calcified mineral armor plating stripped from heavy Reduction Swarm units.'; JaDesc='重装甲の還元群から剥ぎ取った高密度の鉱物装甲板。重近接武器や自動タレットの素材。' },
        @{ Dn='INH_Swarm_HealingGland';   En='healing spore gland';        Ja='治癒胞子嚢';     Val='28'; Stack='50'; Mass='0.20'; Desc='Bioluminescent restorative bio-sac harvested from Swarm Carriers and Reduction Beds.'; JaDesc='運搬体や大還元床から抽出される治癒液嚢。最上位医療品『還元生体再生薬』の原料。' },
        @{ Dn='INH_Swarm_ResonanceCore';  En='resonance command core';     Ja='共鳴中枢核';     Val='240'; Stack='15'; Mass='0.60'; Desc='Rare resonant crystal core salvaged from Reduction Swarm Node Commanders and Great Reduction Beds.'; JaDesc='中枢指揮体・大還元床から得られる希少な共鳴結晶核。自動防衛タレットや決戦兵器の中核部品。' },
        @{ Dn='INH_Swarm_BroodCore';      En='great brood crystal embryo'; Ja='母巣結晶胚';     Val='480'; Stack='10'; Mass='0.90'; Desc='Majestic dormant mineral crystal embryo extracted from a Great Reduction Bed.'; JaDesc='大還元床の核から摘出される極希少の結晶胚。文化記念碑の中核や高額交易品として重宝される。' }
    )
    foreach ($sd in $swarmDrops) {
        [void]$ms.AppendLine(@"
  <ThingDef ParentName="ResourceBase">
    <defName>$($sd.Dn)</defName>
    <label>$($sd.En)</label>
    <description>$($sd.Desc)</description>
    <graphicData>
      <texPath>Inheritance/MaterialExpansion/$($sd.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <MarketValue>$($sd.Val)</MarketValue>
      <Mass>$($sd.Mass)</Mass>
      <Flammability>0.1</Flammability>
      <DeteriorationRate>0.5</DeteriorationRate>
    </statBases>
    <stackLimit>$($sd.Stack)</stackLimit>
    <thingCategories><li>Manufactured</li></thingCategories>
    <tradeTags><li>ExoticMisc</li></tradeTags>
  </ThingDef>
"@)
        Add-MatJa $sd.Dn $sd.Ja $sd.JaDesc
        $wiredMatDefs++
    }

    # Refined Swarm Alloy & Concentrated Swarm Gel (craftable from Swarm drops)
    [void]$ms.AppendLine(@'
  <ThingDef ParentName="ResourceBase">
    <defName>INH_Swarm_RefinedAlloy</defName>
    <label>refined bio-mineral alloy</label>
    <description>Forged alloy fusing steel with Reduction Swarm carapace plates and crystal shards for apex weaponry.</description>
    <graphicData>
      <texPath>Inheritance/MaterialExpansion/INH_Swarm_RefinedAlloy</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <MarketValue>95</MarketValue>
      <Mass>0.70</Mass>
      <Flammability>0</Flammability>
      <WorkToMake>950</WorkToMake>
    </statBases>
    <stackLimit>50</stackLimit>
    <thingCategories><li>Manufactured</li></thingCategories>
    <tradeTags><li>ExoticMisc</li></tradeTags>
    <recipeMaker>
      <workSpeedStat>SmeltingSpeed</workSpeedStat>
      <workSkill>Crafting</workSkill>
      <recipeUsers><li>ElectricSmelter</li><li>TableMachining</li><li>ElectricSmithy</li><li>FueledSmithy</li></recipeUsers>
    </recipeMaker>
    <costList>
      <INH_Swarm_HardShellPlate>4</INH_Swarm_HardShellPlate>
      <INH_Swarm_CrystalShard>3</INH_Swarm_CrystalShard>
      <Steel>10</Steel>
    </costList>
  </ThingDef>
  <ThingDef ParentName="ResourceBase">
    <defName>INH_Swarm_RefinedGel</defName>
    <label>concentrated reduction gel</label>
    <description>Purified bio-mineral regenerative catalyst synthesized from Swarm healing glands and membranes.</description>
    <graphicData>
      <texPath>Inheritance/MaterialExpansion/INH_Swarm_RefinedGel</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <MarketValue>72</MarketValue>
      <Mass>0.35</Mass>
      <Flammability>0.2</Flammability>
      <WorkToMake>850</WorkToMake>
    </statBases>
    <stackLimit>25</stackLimit>
    <thingCategories><li>Manufactured</li></thingCategories>
    <tradeTags><li>ExoticMisc</li></tradeTags>
    <recipeMaker>
      <workSpeedStat>DrugSynthesisSpeed</workSpeedStat>
      <workSkill>Intellectual</workSkill>
      <recipeUsers><li>DrugLab</li><li>TableMachining</li></recipeUsers>
    </recipeMaker>
    <costList>
      <INH_Swarm_HealingGland>2</INH_Swarm_HealingGland>
      <INH_Swarm_BioMembrane>2</INH_Swarm_BioMembrane>
      <MedicineHerbal>2</MedicineHerbal>
    </costList>
  </ThingDef>
'@)
    Add-MatJa 'INH_Swarm_RefinedAlloy' '精製還元合金' '硬化鉱殻板と還元結晶片を精錬した超高強度合金。決戦兵器や重装備の主要素材。'
    Add-MatJa 'INH_Swarm_RefinedGel' '濃縮還元ジェル' '治癒胞子嚢と生体多層膜から精製した再生触媒ジェル。最上位医薬品『還元生体再生薬』の原料。'
    $wiredMatDefs += 2

    # --- 2B. 6 Cultural Farm Crops + Raw Harvests + Processed Goods ---
    $crops = @(
        @{ Plant='INH_Plant_Stargrain';  Crop='INH_Crop_Stargrain';  Proc='INH_Proc_StargrainFlour';
           PlantEn='stargrain plant';    PlantJa='星穀草';           PlantDesc='Hardy mineral-stalked grain crop that thrives even in poor soil.'; PlantJaDesc='痩せた土でも育つ星墓の堅牢な穀物。黄金色の星形穂を実らせる。';
           CropEn='stargrain ears';      CropJa='星穀の穂';          CropDesc='Harvested golden-amber stargrain ears.'; CropJaDesc='収穫された星墓の黄金穀物。製粉して星穀金粉に加工する。';
           ProcEn='stargrain gold-flour';ProcJa='星穀金粉';          ProcDesc='Finely milled golden stargrain flour used in Starmound cuisine and apothecary.'; ProcJaDesc='星穀の穂を挽いた香り高い黄金粉。星墓の食料・茶・医療品の原料。';
           Grow='4.5'; Yield='11'; FertMin='0.40'; FertSens='0.45'; Flamm='0.3'; MinTemp='0'; Bench='ElectricStove'; Bench2='FueledStove' },
        @{ Plant='INH_Plant_SapBerry';   Crop='INH_Crop_SapBerry';   Proc='INH_Proc_EmeraldSyrup';
           PlantEn='emerald sap-berry';  PlantJa='翠蜜実樹';         PlantDesc='Lush living-ironwood orchard shrub producing sweet jade medicinal berries.'; PlantJaDesc='肥沃な土壌で豊かに実る鉄樹の果樹。甘く薬効豊かな翠色の実をつける。';
           CropEn='emerald sap-berries'; CropJa='翠蜜の実';          CropDesc='Fresh translucent jade-emerald berries dripping sweet honey sap.'; CropJaDesc='採れたての翠蜜の実。そのまま食べても甘く、シロップに加工できる。';
           ProcEn='concentrated emerald syrup'; ProcJa='濃縮翠蜜シロップ'; ProcDesc='Thick glowing emerald tree-sap syrup prized in Irontree cooking and medicine.'; ProcJaDesc='翠蜜の実を煮詰めた濃厚な樹液蜜。鉄樹のパン・エール・医療包の原料。';
           Grow='5.2'; Yield='14'; FertMin='0.70'; FertSens='1.00'; Flamm='0.8'; MinTemp='0'; Bench='ElectricStove'; Bench2='DrugLab' },
        @{ Plant='INH_Plant_EmberRoot';  Crop='INH_Crop_EmberRoot';  Proc='INH_Proc_EmberSpice';
           PlantEn='ember-root plant';   PlantJa='熾火根';           PlantDesc='Fire-resistant volcanic root crop producing spicy warming tubers.'; PlantJaDesc='高温・乾燥に極めて強く燃えにくい炉の根菜。辛味と温熱成分を蓄える。';
           CropEn='raw ember-root';      CropJa='熾火根塊';          CropDesc='Plump orange-skinned spicy tubers radiating mild warmth.'; CropJaDesc='掘り出した熾火根の塊茎。焙煎すると香り高いスパイスになる。';
           ProcEn='roasted ember spice'; ProcJa='焙煎熾火スパイス';  ProcDesc='Fiery roasted ember-root spice powder used in Forge meals and tonics.'; ProcJaDesc='熾火根をじっくり焙煎し挽いた辛味香辛料。炉のシチュー・トニック・医療箱の原料。';
           Grow='4.8'; Yield='11'; FertMin='0.55'; FertSens='0.60'; Flamm='0.05'; MinTemp='0'; Bench='ElectricStove'; Bench2='FueledStove' },
        @{ Plant='INH_Plant_FrostBerry'; Crop='INH_Crop_FrostBerry'; Proc='INH_Proc_FrostExtract';
           PlantEn='frost-berry shrub';  PlantJa='霜実低木';         PlantDesc='Sub-zero hardy winter shrub that grows and bears ruby berries even in freezing cold.'; PlantJaDesc='氷点下（-15℃）でも枯れずに育つ白冠の耐寒果樹。真紅の霜実を実らせる。';
           CropEn='crimson frost-berries'; CropJa='真紅の霜実';      CropDesc='Crisp ruby-red winter berries dusted with natural frost.'; CropJaDesc='厳寒の中で甘みを増す真紅の霜実。発酵エキスに加工する。';
           ProcEn='fermented frost extract'; ProcJa='霜実発酵エキス'; ProcDesc='Rich ruby berry concentrate used in Whitecrown roasts, spiced wine, and warming balms.'; ProcJaDesc='真紅の霜実を発酵濃縮した芳醇な赤エキス。白冠の祝宴料理・酒・温熱膏の原料。';
           Grow='5.5'; Yield='11'; FertMin='0.50'; FertSens='0.65'; Flamm='0.6'; MinTemp='-15'; Bench='ElectricStove'; Bench2='DrugLab' },
        @{ Plant='INH_Plant_PearlKelp';  Crop='INH_Crop_PearlKelp';  Proc='INH_Proc_KelpFiber';
           PlantEn='pearl-kelp crop';    PlantJa='真珠海藻';         PlantDesc='Fast-growing coastal kelp crop producing nutrient-rich pearl fronds.'; PlantJaDesc='生育が極めて速く湿潤な土地に適した潮環の海藻作物。';
           CropEn='raw pearl-kelp';      CropJa='生真珠海藻';        CropDesc='Fresh sea-teal kelp fronds dotted with crisp pearl-white nutrient nodes.'; CropJaDesc='瑞々しい潮環の真珠海藻。食用だけでなく防水繊維の原料にもなる。';
           ProcEn='refined kelp fiber';  ProcJa='精製海藻繊維';      ProcDesc='Processed marine kelp agar and waterproof fiber used across Tidering crafts.'; ProcJaDesc='真珠海藻から抽出した精製寒天と防水繊維の束。潮環の弁当・冷茶・消毒嚢の原料。';
           Grow='3.2'; Yield='9';  FertMin='0.60'; FertSens='0.85'; Flamm='0.2'; MinTemp='0'; Bench='ElectricStove'; Bench2='HandTailoringBench' },
        @{ Plant='INH_Plant_WindMint';   Crop='INH_Crop_WindMint';   Proc='INH_Proc_WindEssence';
           PlantEn='wind-mint herb';     PlantJa='風荷草';           PlantDesc='Featherlight alpine mint herb thriving in brisk highland air.'; PlantJaDesc='寒暖差の激しい高地でも軽やかに育つ空標の香草。清涼な香気を持つ。';
           CropEn='wind-mint leaves';    CropJa='風荷の葉';          CropDesc='Aromatic silvery-green alpine mint leaves with pale cyan blossoms.'; CropJaDesc='爽やかな香りの風荷の葉。蒸留すると集中力を高めるエッセンスが取れる。';
           ProcEn='wind-mint essence';   ProcJa='濃縮風荷エッセンス'; ProcDesc='Crisp distilled alpine mint concentrate used in Skymark rations, teas, and medkits.'; ProcJaDesc='風荷の葉を蒸留した清澄な濃縮液。空標の糧食・清澄茶・応急医療包の原料。';
           Grow='4.0'; Yield='10'; FertMin='0.50'; FertSens='0.65'; Flamm='0.5'; MinTemp='-5'; Bench='DrugLab'; Bench2='ElectricStove' }
    )
    foreach ($cp in $crops) {
        [void]$ms.AppendLine(@"
  <ThingDef ParentName="PlantBase">
    <defName>$($cp.Plant)</defName>
    <label>$($cp.PlantEn)</label>
    <description>$($cp.PlantDesc)</description>
    <statBases>
      <MaxHitPoints>90</MaxHitPoints>
      <Nutrition>0.22</Nutrition>
      <Flammability>$($cp.Flamm)</Flammability>
    </statBases>
    <graphicData>
      <texPath>Inheritance/MaterialExpansion/$($cp.Plant)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <selectable>true</selectable>
    <pathCost>14</pathCost>
    <ingestible />
    <plant>
      <immatureGraphicPath>Inheritance/MaterialExpansion/$($cp.Plant)_Immature</immatureGraphicPath>
      <dieIfLeafless>true</dieIfLeafless>
      <maxMeshCount>4</maxMeshCount>
      <harvestTag>Standard</harvestTag>
      <harvestedThingDef>$($cp.Crop)</harvestedThingDef>
      <harvestYield>$($cp.Yield)</harvestYield>
      <fertilityMin>$($cp.FertMin)</fertilityMin>
      <fertilitySensitivity>$($cp.FertSens)</fertilitySensitivity>
      <sowTags><li>Ground</li><li>Hydroponic</li></sowTags>
      <topWindExposure>0.12</topWindExposure>
      <growDays>$($cp.Grow)</growDays>
      <visualSizeRange>0.55~0.95</visualSizeRange>
      <wildOrder>2</wildOrder>
      <purpose>Food</purpose>
      <humanFoodPlant>true</humanFoodPlant>
      <neverBlightable>false</neverBlightable>
    </plant>
  </ThingDef>
  <ThingDef ParentName="PlantFoodRawBase">
    <defName>$($cp.Crop)</defName>
    <label>$($cp.CropEn)</label>
    <description>$($cp.CropDesc)</description>
    <graphicData>
      <texPath>Inheritance/MaterialExpansion/$($cp.Crop)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <MarketValue>2.2</MarketValue>
      <Nutrition>0.05</Nutrition>
      <Mass>0.03</Mass>
    </statBases>
    <ingestible>
      <foodType>VegetableOrFruit</foodType>
    </ingestible>
    <comps>
      <li Class="CompProperties_Rottable">
        <daysToRotStart>45</daysToRotStart>
        <rotDestroys>true</rotDestroys>
      </li>
    </comps>
  </ThingDef>
  <ThingDef ParentName="ResourceBase">
    <defName>$($cp.Proc)</defName>
    <label>$($cp.ProcEn)</label>
    <description>$($cp.ProcDesc)</description>
    <graphicData>
      <texPath>Inheritance/MaterialExpansion/$($cp.Proc)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <MarketValue>9</MarketValue>
      <Mass>0.15</Mass>
      <Flammability>0.5</Flammability>
      <WorkToMake>240</WorkToMake>
    </statBases>
    <stackLimit>75</stackLimit>
    <thingCategories><li>Manufactured</li></thingCategories>
    <recipeMaker>
      <workSpeedStat>CookSpeed</workSpeedStat>
      <workSkill>Cooking</workSkill>
      <recipeUsers><li>$($cp.Bench)</li><li>$($cp.Bench2)</li><li>CraftingSpot</li></recipeUsers>
    </recipeMaker>
    <costList><$($cp.Crop)>8</$($cp.Crop)></costList>
  </ThingDef>
"@)
        Add-MatJa $cp.Plant $cp.PlantJa $cp.PlantJaDesc
        Add-MatJa $cp.Crop  $cp.CropJa  $cp.CropJaDesc
        Add-MatJa $cp.Proc  $cp.ProcJa  $cp.ProcJaDesc
        $wiredMatDefs += 3
    }

    # --- 2C. 12 Self-Crafting Recipes for Existing Base Cultural Goods (INH_Good_*) ---
    $goodRecipes = @(
        @{ Good='INH_Good_StarmoundSalt';     Ja='保存用鉱塩を精製';     Ing='<INH_Proc_StargrainFlour>2</INH_Proc_StargrainFlour><Steel>4</Steel>'; Bench='ElectricStove'; Bench2='DrugLab' },
        @{ Good='INH_Good_StarmoundTablet';   Ja='積層石板を加工';       Ing='<BlocksGranite>6</BlocksGranite><Steel>4</Steel>'; Bench='TableStonecutter'; Bench2='TableMachining' },
        @{ Good='INH_Good_IrontreeFungus';    Ja='乾燥共生菌塊を培養';   Ing='<INH_Proc_EmeraldSyrup>2</INH_Proc_EmeraldSyrup><WoodLog>6</WoodLog>'; Bench='DrugLab'; Bench2='ElectricStove' },
        @{ Good='INH_Good_IrontreeSap';       Ja='精製樹液を抽出';       Ing='<INH_Proc_EmeraldSyrup>3</INH_Proc_EmeraldSyrup><WoodLog>4</WoodLog>'; Bench='DrugLab'; Bench2='CraftingSpot' },
        @{ Good='INH_Good_ForgeCeramic';      Ja='耐熱セラミック板を焼成';Ing='<Steel>8</Steel><INH_Proc_EmberSpice>2</INH_Proc_EmberSpice>'; Bench='ElectricSmelter'; Bench2='FueledSmithy' },
        @{ Good='INH_Good_ForgeIron';         Ja='高純度鍛鉄塊を鍛造';   Ing='<Steel>12</Steel>'; Bench='ElectricSmithy'; Bench2='FueledSmithy' },
        @{ Good='INH_Good_WhitecrownMeat';    Ja='保存燻製肉包を仕込む'; Ing='<INH_Proc_FrostExtract>2</INH_Proc_FrostExtract><RawPotatoes>6</RawPotatoes>'; Bench='ElectricStove'; Bench2='FueledStove' },
        @{ Good='INH_Good_WhitecrownTextile'; Ja='上質獣毛織物を織る';   Ing='<Cloth>12</Cloth><INH_Proc_FrostExtract>1</INH_Proc_FrostExtract>'; Bench='ElectricTailoringBench'; Bench2='HandTailoringBench' },
        @{ Good='INH_Good_TideringMembrane';  Ja='防水膜布を織る';       Ing='<INH_Proc_KelpFiber>3</INH_Proc_KelpFiber><Cloth>8</Cloth>'; Bench='ElectricTailoringBench'; Bench2='HandTailoringBench' },
        @{ Good='INH_Good_TideringSalt';      Ja='精製海塩結晶を精製';   Ing='<INH_Proc_KelpFiber>2</INH_Proc_KelpFiber>'; Bench='ElectricStove'; Bench2='DrugLab' },
        @{ Good='INH_Good_SkymarkFrameGood';  Ja='軽量合金フレームを組立';Ing='<Steel>10</Steel><ComponentIndustrial>1</ComponentIndustrial>'; Bench='TableMachining'; Bench2='ElectricSmithy' },
        @{ Good='INH_Good_SkymarkLens';       Ja='精密光学レンズを研磨'; Ing='<Steel>6</Steel><INH_Proc_WindEssence>2</INH_Proc_WindEssence>'; Bench='TableMachining'; Bench2='DrugLab' }
    )
    foreach ($gr in $goodRecipes) {
        $rdn = "INH_Recipe_Craft_$($gr.Good)"
        [void]$ms.AppendLine(@"
  <RecipeDef>
    <defName>$rdn</defName>
    <label>craft $($gr.Good)</label>
    <description>Produce cultural material in your own colony.</description>
    <jobString>Crafting cultural material.</jobString>
    <workAmount>450</workAmount>
    <workSpeedStat>GeneralLaborSpeed</workSpeedStat>
    <effectWorking>Smith</effectWorking>
    <soundWorking>Recipe_Smith</soundWorking>
    <recipeUsers><li>$($gr.Bench)</li><li>$($gr.Bench2)</li></recipeUsers>
    <fixedIngredientFilter><allowAllWhoCanMake>$($gr.Good)</allowAllWhoCanMake></fixedIngredientFilter>
    <products><$($gr.Good)>2</$($gr.Good)></products>
    <ingredients>
      <li><filter><thingDefs><li>Steel</li><li>WoodLog</li><li>Cloth</li><li>BlocksGranite</li><li>ComponentIndustrial</li><li>RawPotatoes</li><li>INH_Proc_StargrainFlour</li><li>INH_Proc_EmeraldSyrup</li><li>INH_Proc_EmberSpice</li><li>INH_Proc_FrostExtract</li><li>INH_Proc_KelpFiber</li><li>INH_Proc_WindEssence</li></thingDefs></filter><count>8</count></li>
    </ingredients>
  </RecipeDef>
"@)
        [void]$mJaRd.AppendLine("  <${rdn}.label>$($gr.Ja)（×2）</${rdn}.label>")
        [void]$mJaRd.AppendLine("  <${rdn}.jobString>$($gr.Ja)中。</${rdn}.jobString>")
    }

    [void]$ms.AppendLine('</Defs>')
    [void]$mJaTd.AppendLine('</LanguageData>')
    [void]$mJaRd.AppendLine('</LanguageData>')
    [IO.File]::WriteAllText((Join-Path $coreDefsDir "MaterialsAndCrops_32.xml"), $ms.ToString(), $utf8NoBom)
    [IO.File]::WriteAllText((Join-Path $coreJaTdDir "INH_MaterialsAndCrops_JA.xml"), $mJaTd.ToString(), $utf8NoBom)
    [IO.File]::WriteAllText((Join-Path $coreJaRdDir "INH_MaterialsAndCrops_Recipes_JA.xml"), $mJaRd.ToString(), $utf8NoBom)
}

# Fix: Replace the generic ingredients block above cleanly with exact specific ThingDef ingredients per recipe
$matXmlFile = Join-Path $coreDefsDir "MaterialsAndCrops_32.xml"
if (Test-Path -LiteralPath $matXmlFile) {
    $mDoc = Read-XmlSafe $matXmlFile
    $exactMap = @{
        'INH_Recipe_Craft_INH_Good_StarmoundSalt'     = @(@('INH_Proc_StargrainFlour', 2), @('Steel', 4))
        'INH_Recipe_Craft_INH_Good_StarmoundTablet'   = @(@('Steel', 6), @('INH_Proc_StargrainFlour', 1))
        'INH_Recipe_Craft_INH_Good_IrontreeFungus'    = @(@('INH_Proc_EmeraldSyrup', 2), @('WoodLog', 6))
        'INH_Recipe_Craft_INH_Good_IrontreeSap'       = @(@('INH_Proc_EmeraldSyrup', 3), @('WoodLog', 4))
        'INH_Recipe_Craft_INH_Good_ForgeCeramic'      = @(@('Steel', 8), @('INH_Proc_EmberSpice', 2))
        'INH_Recipe_Craft_INH_Good_ForgeIron'         = @(,@('Steel', 12))
        'INH_Recipe_Craft_INH_Good_WhitecrownMeat'    = @(@('INH_Proc_FrostExtract', 2), @('INH_Crop_FrostBerry', 6))
        'INH_Recipe_Craft_INH_Good_WhitecrownTextile' = @(@('Cloth', 12), @('INH_Proc_FrostExtract', 1))
        'INH_Recipe_Craft_INH_Good_TideringMembrane'  = @(@('INH_Proc_KelpFiber', 3), @('Cloth', 8))
        'INH_Recipe_Craft_INH_Good_TideringSalt'      = @(@('INH_Proc_KelpFiber', 2), @('INH_Crop_PearlKelp', 4))
        'INH_Recipe_Craft_INH_Good_SkymarkFrameGood'  = @(@('Steel', 10), @('INH_Proc_WindEssence', 1))
        'INH_Recipe_Craft_INH_Good_SkymarkLens'       = @(@('Steel', 6), @('INH_Proc_WindEssence', 2))
    }
    foreach ($rn in @($mDoc.SelectNodes('/Defs/RecipeDef'))) {
        $rdn = [string]$rn.defName
        if (!$exactMap.ContainsKey($rdn)) { continue }
        $fif = $rn.SelectSingleNode('fixedIngredientFilter')
        if ($null -ne $fif) { [void]$rn.RemoveChild($fif) }
        $ings = $rn.SelectSingleNode('ingredients')
        $ings.RemoveAll()
        foreach ($pair in $exactMap[$rdn]) {
            $li = $mDoc.CreateElement('li')
            $fl = $mDoc.CreateElement('filter')
            $tds = $mDoc.CreateElement('thingDefs')
            $tli = $mDoc.CreateElement('li'); $tli.InnerText = $pair[0]; [void]$tds.AppendChild($tli)
            [void]$fl.AppendChild($tds)
            $cnt = $mDoc.CreateElement('count'); $cnt.InnerText = [string]$pair[1]
            [void]$li.AppendChild($fl); [void]$li.AppendChild($cnt)
            [void]$ings.AppendChild($li)
        }
    }
    Save-XmlSafe $mDoc $matXmlFile
}

# ==============================================================================
# PART 3: Wire Balanced A-F 72 Cultural Items + Endgame SwarmRegenKit + Buffs
# ==============================================================================
$texDir = Join-Path $OutputRoot "Inheritance.Core\Textures\Inheritance\CultureExpansion"
$wiredItems = 0
if (Test-Path -LiteralPath $texDir) {
    $sb   = New-Object System.Text.StringBuilder
    $jaTd = New-Object System.Text.StringBuilder
    $jaHd = New-Object System.Text.StringBuilder
    $jaTh = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$sb.AppendLine('<Defs>')
    [void]$jaTd.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$jaTd.AppendLine('<LanguageData>')
    [void]$jaHd.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$jaHd.AppendLine('<LanguageData>')
    [void]$jaTh.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$jaTh.AppendLine('<LanguageData>')

    function Add-Ja([string]$dn, [string]$label, [string]$desc) {
        [void]$jaTd.AppendLine("  <${dn}.label>$label</${dn}.label>")
        [void]$jaTd.AppendLine("  <${dn}.description>$desc</${dn}.description>")
    }
    function Add-BuffHediffAndMood([string]$hDn, [string]$enLabel, [string]$jaLabel, [string]$sevPerDay, [string]$stageXml, [int]$mood) {
        [void]$sb.AppendLine(@"
  <HediffDef>
    <defName>$hDn</defName>
    <hediffClass>HediffWithComps</hediffClass>
    <label>$enLabel</label>
    <description>Cultural nourishment or medical effect.</description>
    <isBad>false</isBad>
    <initialSeverity>1.0</initialSeverity>
    <comps><li Class="HediffCompProperties_SeverityPerDay"><severityPerDay>$sevPerDay</severityPerDay></li></comps>
    <stages><li>$stageXml</li></stages>
  </HediffDef>
"@)
        [void]$jaHd.AppendLine("  <${hDn}.label>$jaLabel</${hDn}.label>")
        if ($mood -gt 0) {
            $tDn = "INH_Thought_$hDn"
            [void]$sb.AppendLine(@"
  <ThoughtDef>
    <defName>$tDn</defName>
    <workerClass>ThoughtWorker_Hediff</workerClass>
    <hediff>$hDn</hediff>
    <validWhileDespawned>true</validWhileDespawned>
    <stages>
      <li>
        <label>$enLabel</label>
        <description>I feel uplifted by cultural nourishment.</description>
        <baseMoodEffect>$mood</baseMoodEffect>
      </li>
    </stages>
  </ThoughtDef>
"@)
            [void]$jaTh.AppendLine("  <${tDn}.stages.0.label>$jaLabel</${tDn}.stages.0.label>")
            [void]$jaTh.AppendLine("  <${tDn}.stages.0.description>文化の恵みで心身が満たされている。</${tDn}.stages.0.description>")
        }
    }

    # --- A1. 6 Balanced Cultural Foods (Equal Cost & Nutrition 0.95 + 8h Buff + Mood +5) ---
    $foods = @(
        @{ Dn='INH_Food_StarmoundRation'; Proc='INH_Proc_StargrainFlour'; Crop='INH_Crop_Stargrain'; En='stargrain ration cake';       Ja='星墓の星穀保存餅';       Desc='Dense golden-mineral travel ration granting lasting fullness.'; JaDesc='星穀金粉で焼いた高栄養保存餅。食後8時間、満腹が長持ちし心情+5。'; HD='INH_Hediff_Food_Starmound'; HJa='星穀の満腹感'; Stage='<hungerRateFactorOffset>-0.15</hungerRateFactorOffset>'; Mass='0.35' },
        @{ Dn='INH_Food_IrontreeLoaf';    Proc='INH_Proc_EmeraldSyrup';   Crop='INH_Crop_SapBerry';  En='canopy honey-nut loaf';       Ja='鉄樹の樹冠蜜ナッツパン'; Desc='Fragrant leaf-wrapped loaf glazed with emerald syrup boosting immunity.'; JaDesc='濃縮翠蜜シロップを練り込んだ森の携帯パン。食後8時間、免疫獲得+12%・心情+5。'; HD='INH_Hediff_Food_Irontree'; HJa='翠蜜の活力'; Stage='<statOffsets><ImmunityGainSpeed>0.12</ImmunityGainSpeed></statOffsets>'; Mass='0.35' },
        @{ Dn='INH_Food_ForgeStew';       Proc='INH_Proc_EmberSpice';     Crop='INH_Crop_EmberRoot'; En='hearth-baked ironpan stew';   Ja='炉の鉄鍋ローストシチュー'; Desc='Hearty cast-iron stew spiced with roasted ember-root boosting work speed.'; JaDesc='焙煎熾火スパイスが効いた濃厚鉄鍋シチュー。食後8時間、全体作業速度+8%・心情+5。'; HD='INH_Hediff_Food_Forge'; HJa='熾火の気力'; Stage='<statOffsets><WorkSpeedGlobal>0.08</WorkSpeedGlobal></statOffsets>'; Mass='0.44' },
        @{ Dn='INH_Food_WhitecrownRoast'; Proc='INH_Proc_FrostExtract';   Crop='INH_Crop_FrostBerry';En='snow-hunt roast platter';     Ja='白冠の雪猟ロースト盛り'; Desc='Crimson frost-berry roast sharpening melee prowess and winter resilience.'; JaDesc='霜実発酵エキス掛けの祝宴ロースト。食後8時間、近接命中+2・耐寒-4℃・心情+5。'; HD='INH_Hediff_Food_Whitecrown'; HJa='雪猟の闘志'; Stage='<statOffsets><MeleeHitChance>2.0</MeleeHitChance><ComfyTemperatureMin>-4</ComfyTemperatureMin></statOffsets>'; Mass='0.42' },
        @{ Dn='INH_Food_TideringMeal';    Proc='INH_Proc_KelpFiber';      Crop='INH_Crop_PearlKelp'; En='harbor kelp-seafood bento';   Ja='潮環の海藻海鮮弁当';     Desc='Balanced coastal bento granting nimble footing.'; JaDesc='真珠海藻の旨味が詰まった港町弁当。食後8時間、移動速度+0.20・心情+5。'; HD='INH_Hediff_Food_Tidering'; HJa='潮風の軽足'; Stage='<statOffsets><MoveSpeed>0.20</MoveSpeed></statOffsets>'; Mass='0.38' },
        @{ Dn='INH_Food_SkymarkRation';   Proc='INH_Proc_WindEssence';    Crop='INH_Crop_WindMint';  En='highland aviator ration';     Ja='空標の高地飛行糧食';     Desc='Ultralight expedition energy pack slowing fatigue.'; JaDesc='風荷エッセンス配合の超軽量糧食（0.20kg）。食後8時間、疲労軽減・心情+5。'; HD='INH_Hediff_Food_Skymark'; HJa='高地踏破の持久'; Stage='<restFallFactorOffset>-0.15</restFallFactorOffset>'; Mass='0.20' }
    )
    foreach ($f in $foods) {
        Add-BuffHediffAndMood $f.HD "$($f.En) vigor" $f.HJa '-3.0' $f.Stage 5
        [void]$sb.AppendLine(@"
  <ThingDef ParentName="MealBaseIngredientless">
    <defName>$($f.Dn)</defName>
    <label>$($f.En)</label>
    <description>$($f.Desc)</description>
    <graphicData>
      <texPath>Inheritance/CultureExpansion/$($f.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <MarketValue>30</MarketValue>
      <Mass>$($f.Mass)</Mass>
      <WorkToMake>420</WorkToMake>
      <Nutrition>0.95</Nutrition>
    </statBases>
    <ingestible>
      <preferability>MealFine</preferability>
      <joy>0.08</joy>
      <joyKind>Gluttonous</joyKind>
      <ingestEffect>EatVegetarian</ingestEffect>
      <ingestSound>Meal_Eat</ingestSound>
      <outcomeDoers>
        <li Class="IngestionOutcomeDoer_GiveHediff"><hediffDef>$($f.HD)</hediffDef><severity>1.0</severity></li>
      </outcomeDoers>
    </ingestible>
    <recipeMaker>
      <workSpeedStat>CookSpeed</workSpeedStat>
      <workSkill>Cooking</workSkill>
      <recipeUsers><li>ElectricStove</li><li>FueledStove</li><li>Campfire</li></recipeUsers>
    </recipeMaker>
    <costList><$($f.Proc)>2</$($f.Proc)><$($f.Crop)>6</$($f.Crop)></costList>
  </ThingDef>
"@)
        Add-Ja $f.Dn $f.Ja $f.JaDesc
        $wiredItems++
    }

    # --- A2. 6 Balanced Cultural Drinks (Equal Cost Proc x3 + Joy 0.26 + 12h Buff + Mood +4) ---
    $drinks = @(
        @{ Dn='INH_Drug_StarmoundTea';   Proc='INH_Proc_StargrainFlour'; En='amber mineral tea';        Ja='星墓の琥珀鉱茶';       Desc='Warm amber tea boosting research speed and mental composure for 12 hours.'; JaDesc='星穀金粉を煎じた琥珀鉱茶。12時間、研究速度+15%・精神安定・心情+4（中毒なし）。'; HD='INH_Hediff_Drink_Starmound'; HJa='琥珀鉱茶の明晰'; Stage='<statOffsets><ResearchSpeed>0.15</ResearchSpeed><MentalBreakThreshold>-0.04</MentalBreakThreshold></statOffsets>' },
        @{ Dn='INH_Drug_IrontreeBrew';   Proc='INH_Proc_EmeraldSyrup';   En='emerald sap brew';         Ja='鉄樹の翠樹液エール';   Desc='Sparkling herbal sap brew accelerating natural healing and immunity for 12 hours.'; JaDesc='濃縮翠蜜シロップの爽快エール。12時間、自然治癒+25%・免疫+15%・心情+4（中毒なし）。'; HD='INH_Hediff_Drink_Irontree'; HJa='翠樹液の癒し'; Stage='<naturalHealingFactor>1.25</naturalHealingFactor><statOffsets><ImmunityGainSpeed>0.15</ImmunityGainSpeed></statOffsets>' },
        @{ Dn='INH_Drug_ForgeTonic';     Proc='INH_Proc_EmberSpice';     En='ember-spiced tonic';       Ja='炉の熾火スパイストニック'; Desc='Fiery spiced tonic boosting global work speed and cold comfort for 12 hours.'; JaDesc='焙煎熾火スパイスの特製トニック。12時間、作業速度+15%・耐寒-6℃・心情+4（中毒なし）。'; HD='INH_Hediff_Drink_Forge'; HJa='熾火の昂揚'; Stage='<statOffsets><WorkSpeedGlobal>0.15</WorkSpeedGlobal><ComfyTemperatureMin>-6</ComfyTemperatureMin></statOffsets>' },
        @{ Dn='INH_Drug_WhitecrownWine'; Proc='INH_Proc_FrostExtract';   En='frost-berry spiced wine';  Ja='白冠の霜実スパイス酒'; Desc='Rich ruby spiced winter drink boosting social impact and melee vigor for 12 hours.'; JaDesc='霜実発酵エキスの芳醇飲料。12時間、社交力+15%・近接威力1.12倍・心情+4（中毒なし）。'; HD='INH_Hediff_Drink_Whitecrown'; HJa='霜実の誇り'; Stage='<statOffsets><SocialImpact>0.15</SocialImpact></statOffsets><statFactors><MeleeDamageFactor>1.12</MeleeDamageFactor></statFactors>' },
        @{ Dn='INH_Drug_TideringTea';    Proc='INH_Proc_KelpFiber';      En='pearl-kelp sparkling tea'; Ja='潮環の真珠昆布冷茶';   Desc='Crisp turquoise sea-mint tea boosting movement speed and heat comfort for 12 hours.'; JaDesc='精製海藻とミントの涼茶。12時間、移動速度+0.30・耐暑+6℃・心情+4（中毒なし）。'; HD='INH_Hediff_Drink_Tidering'; HJa='真珠海茶の疾風'; Stage='<statOffsets><MoveSpeed>0.30</MoveSpeed><ComfyTemperatureMax>6</ComfyTemperatureMax></statOffsets>' },
        @{ Dn='INH_Drug_SkymarkTea';     Proc='INH_Proc_WindEssence';    En='wind-mint focus infusion'; Ja='空標の風荷清澄茶';     Desc='Highland wind-mint infusion sharpening consciousness and aiming speed for 12 hours.'; JaDesc='濃縮風荷エッセンスの清澄茶。12時間、意識+5%・照準速度+12%・心情+4（中毒なし）。'; HD='INH_Hediff_Drink_Skymark'; HJa='風荷の鋭視'; Stage='<capMods><li><capacity>Consciousness</capacity><offset>0.05</offset></li></capMods><statOffsets><AimingDelayFactor>-0.12</AimingDelayFactor></statOffsets>' }
    )
    foreach ($d in $drinks) {
        Add-BuffHediffAndMood $d.HD "$($d.En) focus" $d.HJa '-2.0' $d.Stage 4
        [void]$sb.AppendLine(@"
  <ThingDef ParentName="MealBaseIngredientless">
    <defName>$($d.Dn)</defName>
    <label>$($d.En)</label>
    <description>$($d.Desc)</description>
    <graphicData>
      <texPath>Inheritance/CultureExpansion/$($d.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <MarketValue>22</MarketValue>
      <WorkToMake>340</WorkToMake>
      <Nutrition>0.12</Nutrition>
    </statBases>
    <ingestible>
      <foodType>Fluid</foodType>
      <preferability>NeverForNutrition</preferability>
      <joy>0.26</joy>
      <joyKind>Gluttonous</joyKind>
      <ingestSound>Ingest_Beer</ingestSound>
      <outcomeDoers>
        <li Class="IngestionOutcomeDoer_GiveHediff"><hediffDef>$($d.HD)</hediffDef><severity>1.0</severity></li>
      </outcomeDoers>
    </ingestible>
    <recipeMaker>
      <workSpeedStat>CookSpeed</workSpeedStat>
      <workSkill>Cooking</workSkill>
      <recipeUsers><li>ElectricStove</li><li>FueledStove</li><li>DrugLab</li></recipeUsers>
    </recipeMaker>
    <costList><$($d.Proc)>3</$($d.Proc)></costList>
  </ThingDef>
"@)
        Add-Ja $d.Dn $d.Ja $d.JaDesc
        $wiredItems++
    }

    # --- B1. 6 Cultural Medicines (Equal Cost Herbal 4 + Proc 2 + Cloth 2; Potency 1.20 + Unique Individual Use-Effect!) ---
    $meds = @(
        @{ Dn='INH_Med_StarmoundSalve';   Proc='INH_Proc_StargrainFlour'; En='strata mineral salve';    Ja='星墓の地層鉱物軟膏'; Desc='Non-deteriorating fireproof salve (1.20 potency). Right-click use grants 12h mental calm and +4 mood.'; JaDesc='医療効能1.20・劣化0・耐火の鉱物軟膏。右クリック応急投与で12時間、精神安定（崩壊閾値-8%・心情+4）。'; Mass='0.35'; Flamm='0.0'; Det='0.0'; HD='INH_Hediff_Med_Starmound'; HJa='鉱物軟膏の鎮静'; Sev='-2.0'; Mood=4; Stage='<statOffsets><MentalBreakThreshold>-0.08</MentalBreakThreshold></statOffsets>'; Msg='鉱物軟膏を応急投与（精神安定）' },
        @{ Dn='INH_Med_IrontreePoultice'; Proc='INH_Proc_EmeraldSyrup';   En='symbiotic mycelium kit';  Ja='鉄樹の共生菌糸医療包'; Desc='Symbiotic fungal medical kit (1.20 potency). Right-click use grants 12h +25% immunity and +30% healing.'; JaDesc='医療効能1.20の自然医療包。右クリック応急投与で12時間、免疫獲得+25%・自然治癒+30%。'; Mass='0.35'; Flamm='0.7'; Det='2.0'; HD='INH_Hediff_Med_Irontree'; HJa='共生菌糸の再生'; Sev='-2.0'; Mood=0; Stage='<naturalHealingFactor>1.30</naturalHealingFactor><statOffsets><ImmunityGainSpeed>0.25</ImmunityGainSpeed></statOffsets>'; Msg='共生菌糸医療包を応急投与（免疫＋治癒強化）' },
        @{ Dn='INH_Med_ForgeMedkit';      Proc='INH_Proc_EmberSpice';     En='thermal cautery med-kit'; Ja='炉の熱止血応急箱';   Desc='Fireproof industrial trauma case (1.20 potency). Right-click use cuts pain by 30% for 8h.'; JaDesc='医療効能1.20・耐火の工業医療箱。右クリック応急投与で8時間、痛み-30%・戦線即復帰。'; Mass='0.40'; Flamm='0.0'; Det='1.0'; HD='INH_Hediff_Med_Forge'; HJa='熱止血の鎮痛'; Sev='-3.0'; Mood=0; Stage='<painFactor>0.70</painFactor>'; Msg='熱止血応急箱を応急投与（痛み軽減）' },
        @{ Dn='INH_Med_WhitecrownBalm';   Proc='INH_Proc_FrostExtract';   En='snow-lodge warming balm'; Ja='白冠の雪宿温熱膏';   Desc='Warming winter medical balm (1.20 potency). Right-click use grants -18C cold insulation and +4 mood for 12h.'; JaDesc='医療効能1.20の温熱薬膏。右クリック応急投与で12時間、耐寒-18℃・心情+4。'; Mass='0.35'; Flamm='0.5'; Det='1.5'; HD='INH_Hediff_Med_Whitecrown'; HJa='雪宿の温熱護'; Sev='-2.0'; Mood=4; Stage='<statOffsets><ComfyTemperatureMin>-18</ComfyTemperatureMin></statOffsets>'; Msg='雪宿温熱膏を応急投与（極寒耐性）' },
        @{ Dn='INH_Med_TideringMedkit';   Proc='INH_Proc_KelpFiber';      En='brine-pearl antiseptic';  Ja='潮環の塩真珠消毒嚢'; Desc='Waterproof marine medical kit (1.20 potency). Right-click use grants +0.35 move speed and fatigue relief for 10h.'; JaDesc='医療効能1.20の防水医療嚢。右クリック応急投与で10時間、移動速度+0.35・疲労軽減。'; Mass='0.30'; Flamm='0.3'; Det='0.5'; HD='INH_Hediff_Med_Tidering'; HJa='塩真珠の躍動'; Sev='-2.4'; Mood=0; Stage='<restFallFactorOffset>-0.20</restFallFactorOffset><statOffsets><MoveSpeed>0.35</MoveSpeed></statOffsets>'; Msg='塩真珠消毒嚢を応急投与（機動＋持久強化）' },
        @{ Dn='INH_Med_SkymarkMedkit';    Proc='INH_Proc_WindEssence';    En='altitude trauma medkit';  Ja='空標の高地応急医療包'; Desc='Ultralight 0.10kg field medkit (1.20 potency). Right-click use grants +8% consciousness and +10% sight/manipulation for 10h.'; JaDesc='医療効能1.20・超軽量0.10kgの遠征医療包。右クリック応急投与で10時間、意識+8%・視力/操作+10%。'; Mass='0.10'; Flamm='0.4'; Det='1.0'; HD='INH_Hediff_Med_Skymark'; HJa='高地応急の覚醒'; Sev='-2.4'; Mood=0; Stage='<capMods><li><capacity>Consciousness</capacity><offset>0.08</offset></li><li><capacity>Sight</capacity><offset>0.10</offset></li><li><capacity>Manipulation</capacity><offset>0.10</offset></li></capMods>'; Msg='高地応急医療包を応急投与（意識＋視力強化）' }
    )
    foreach ($m in $meds) {
        Add-BuffHediffAndMood $m.HD "$($m.En) effect" $m.HJa $m.Sev $m.Stage $m.Mood
        [void]$sb.AppendLine(@"
  <ThingDef ParentName="MedicineBase">
    <defName>$($m.Dn)</defName>
    <label>$($m.En)</label>
    <description>$($m.Desc)</description>
    <graphicData>
      <texPath>Inheritance/CultureExpansion/$($m.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <techLevel>Industrial</techLevel>
    <statBases>
      <MarketValue>36</MarketValue>
      <Mass>$($m.Mass)</Mass>
      <Flammability>$($m.Flamm)</Flammability>
      <MedicalPotency>1.20</MedicalPotency>
      <MedicalQualityMax>1.25</MedicalQualityMax>
      <DeteriorationRate>$($m.Det)</DeteriorationRate>
      <WorkToMake>650</WorkToMake>
    </statBases>
    <comps>
      <li Class="CompProperties_Usable">
        <useJob>UseItem</useJob>
        <useLabel>応急投与する ({0_label})</useLabel>
        <useDuration>90</useDuration>
      </li>
      <li Class="Inheritance.Core.CompProperties_CultureMedicineUse">
        <hediffDefName>$($m.HD)</hediffDefName>
        <messageText>$($m.Msg)</messageText>
      </li>
      <li Class="CompProperties_UseEffectDestroySelf" />
    </comps>
    <recipeMaker>
      <workSpeedStat>DrugSynthesisSpeed</workSpeedStat>
      <workSkill>Intellectual</workSkill>
      <recipeUsers><li>DrugLab</li><li>CraftingSpot</li></recipeUsers>
    </recipeMaker>
    <costList><MedicineHerbal>4</MedicineHerbal><$($m.Proc)>2</$($m.Proc)><Cloth>2</Cloth></costList>
  </ThingDef>
"@)
        Add-Ja $m.Dn $m.Ja $m.JaDesc
        $wiredItems++
    }

    # --- B2. SEPARATE ENDGAME SWARM-DROP MEDICINE (High Cost, Potency 1.80 / MaxQ 1.50!) ---
    if (Test-Path -LiteralPath (Join-Path $matTexDir "INH_Swarm_RefinedGel.png")) {
        [void]$sb.AppendLine(@'
  <ThingDef ParentName="MedicineBase">
    <defName>INH_Med_SwarmRegenKit</defName>
    <label>reduction bio-regeneration kit</label>
    <description>Apex medical treatment synthesized from Reduction Swarm healing glands and membranes. Exceeds glitterworld medicine potency (1.80) for saving critically wounded colonists.</description>
    <graphicData>
      <texPath>Inheritance/MaterialExpansion/INH_Swarm_RefinedGel</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <techLevel>Spacer</techLevel>
    <statBases>
      <MarketValue>90</MarketValue>
      <Mass>0.45</Mass>
      <Flammability>0.1</Flammability>
      <MedicalPotency>1.80</MedicalPotency>
      <MedicalQualityMax>1.50</MedicalQualityMax>
      <DeteriorationRate>0.5</DeteriorationRate>
      <WorkToMake>1800</WorkToMake>
    </statBases>
    <recipeMaker>
      <workSpeedStat>DrugSynthesisSpeed</workSpeedStat>
      <workSkill>Intellectual</workSkill>
      <skillRequirements><Intellectual>6</Intellectual></skillRequirements>
      <recipeUsers><li>DrugLab</li></recipeUsers>
    </recipeMaker>
    <costList>
      <INH_Swarm_RefinedGel>1</INH_Swarm_RefinedGel>
      <INH_Swarm_CrystalShard>2</INH_Swarm_CrystalShard>
      <MedicineIndustrial>1</MedicineIndustrial>
    </costList>
  </ThingDef>
'@)
        Add-Ja 'INH_Med_SwarmRegenKit' '還元生体再生薬' '還元群の濃縮還元ジェルと還元結晶片から精製する最上位の決戦医療品。医療効能1.80・最大治療品質1.50と先進医薬品を上回る。'
    }

    # --- 4. 6 Rare Cultural Crafts/Materials (Craftable from Cultural Goods + Swarm Drops!) ---
    $mats = @(
        @{ Dn='INH_Mat_StarmoundCore';     Good='INH_Good_StarmoundTablet';   En='resonant star-crystal core'; Ja='星墓の共鳴星晶核';   Desc='Precision dark-basalt gyroscope housing a glowing resonant amber crystal.'; JaDesc='星墓の精密な玄武岩環に収められた共鳴琥珀結晶。上位武器・タレット・記念碑の中核材。'; Val='95'; Beauty='14' },
        @{ Dn='INH_Mat_IrontreeHeartwood'; Good='INH_Good_IrontreeSap';       En='living ironwood heart-log';  Ja='鉄樹の生心鉄木材';   Desc='Dense living ironwood timber humming softly with luminous green sap.'; JaDesc='淡い翠の樹液を宿す最高級の生きた鉄木心材。上位武器・生体タレット・祠の中核材。'; Val='95'; Beauty='14' },
        @{ Dn='INH_Mat_ForgeAlloyCore';    Good='INH_Good_ForgeIron';         En='crucible alloy gear-core';   Ja='炉の坩堝合金歯車核'; Desc='Master-machined blackened steel and brass turbine gear assembly.'; JaDesc='炉の熟練鍛冶師が削り出した黒鋼と真鍮の精密歯車機構。重機関砲や決戦兵器の中核材。'; Val='95'; Beauty='14' },
        @{ Dn='INH_Mat_WhitecrownIvory';   Good='INH_Good_WhitecrownTextile'; En='carved frost-horn ivory';    Ja='白冠の彫紋霜角象牙'; Desc='Pair of intricately etched pale winter-beast horns banded with silver.'; JaDesc='白冠の銀細工と細密彫刻が施された対の霜角。上位武器・連弩・玉座の中核材。'; Val='95'; Beauty='16' },
        @{ Dn='INH_Mat_TideringPearl';     Good='INH_Good_TideringMembrane';  En='luminous sea-pearl cluster'; Ja='潮環の夜光海真珠房'; Desc='Iridescent sea-pearl cluster cradled in delicate teal coral filigree.'; JaDesc='青緑の珊瑚細工に抱かれた虹色の大粒海真珠。上位武器・水圧砲・噴水壇の中核材。'; Val='95'; Beauty='18' },
        @{ Dn='INH_Mat_SkymarkGyro';       Good='INH_Good_SkymarkLens';       En='gyro-prism nav module';      Ja='空標の羅針プリズム核'; Desc='Ultralight brass-and-cyan-crystal optical gyroscope navigation core.'; JaDesc='極薄合金と青結晶で組み上げた精密光学ジャイロ装置。光学兵器・狙撃タレット・天球儀の中核材。'; Val='95'; Beauty='14' }
    )
    foreach ($mt in $mats) {
        [void]$sb.AppendLine(@"
  <ThingDef ParentName="ResourceBase">
    <defName>$($mt.Dn)</defName>
    <label>$($mt.En)</label>
    <description>$($mt.Desc)</description>
    <graphicData>
      <texPath>Inheritance/CultureExpansion/$($mt.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <MarketValue>$($mt.Val)</MarketValue>
      <Mass>0.8</Mass>
      <Beauty>$($mt.Beauty)</Beauty>
      <WorkToMake>900</WorkToMake>
    </statBases>
    <stackLimit>25</stackLimit>
    <thingCategories><li>Manufactured</li></thingCategories>
    <tradeTags><li>ExoticMisc</li></tradeTags>
    <recipeMaker>
      <workSpeedStat>GeneralLaborSpeed</workSpeedStat>
      <workSkill>Crafting</workSkill>
      <recipeUsers><li>TableMachining</li><li>FueledSmithy</li><li>ElectricSmithy</li></recipeUsers>
    </recipeMaker>
    <costList><$($mt.Good)>3</$($mt.Good)><Steel>12</Steel><ComponentIndustrial>1</ComponentIndustrial></costList>
  </ThingDef>
"@)
        Add-Ja $mt.Dn $mt.Ja $mt.JaDesc
        $wiredItems++
    }

    # --- C1. 6 Balanced Tier-2 Ranged Weapons (Equal Cost + Custom Projectiles + ~10.5 DPS / High AP) ---
    $rangedWeps = @(
        @{ Dn='INH_Wep_StarmoundCannon';  Good='INH_Good_StarmoundTablet';   En='seismic mortar cannon';     Ja='星墓の震響重砲';     Desc='Heavy basalt shoulder cannon firing high-stopping-power seismic charges.'; JaDesc='玄武岩と黄金環の肩撃ち重砲。単発26・AP40%・強い阻止力で突撃を止める。'; Proj='INH_Proj_Wep_StarmoundCannon'; Dmg='26'; Ap='0.40'; Stop='2.5'; Spd='65'; Range='31'; Warmup='1.25'; Cd='1.75'; Burst='1'; AccS='0.72'; AccM='0.84'; AccL='0.80'; Sound='Shot_SniperRifle'; Color='(245,205,110)' },
        @{ Dn='INH_Wep_IrontreeGreatbow'; Good='INH_Good_IrontreeSap';       En='thorn-whip greatbow';       Ja='鉄樹の棘蔓大弓';     Desc='Silent recurve ironwood longbow firing armor-piercing thorn arrows.'; JaDesc='生きた鉄木と棘蔓の静音大弓。単発22・AP38%・素早い連射回転を誇る。'; Proj='INH_Proj_Wep_IrontreeGreatbow'; Dmg='22'; Ap='0.38'; Stop='1.2'; Spd='60'; Range='30'; Warmup='1.05'; Cd='1.35'; Burst='1'; AccS='0.78'; AccM='0.86'; AccL='0.78'; Sound='Bow_Large'; Color='(120,235,145)' },
        @{ Dn='INH_Wep_ForgeRepeater';    Good='INH_Good_ForgeIron';         En='rivet-driver repeater';     Ja='炉の鋲打ち連発銃';   Desc='Rapid-fire blackened-steel carbine unleashing 4-round superheated rivet bursts.'; JaDesc='高熱鋼鋲を4点バーストで撃ち出す近中距離制圧銃。9×4連・AP30%。'; Proj='INH_Proj_Wep_ForgeRepeater'; Dmg='9'; Ap='0.30'; Stop='1.0'; Spd='68'; Range='25'; Warmup='0.95'; Cd='1.50'; Burst='4'; AccS='0.80'; AccM='0.80'; AccL='0.62'; Sound='Shot_AssaultRifle'; Color='(255,155,85)' },
        @{ Dn='INH_Wep_WhitecrownRifle';  Good='INH_Good_WhitecrownTextile'; En='snow-stalker bolt rifle';   Ja='白冠の雪猟狙撃銃';   Desc='Refined winter precision rifle built for long-range lethal accuracy.'; JaDesc='白木と霜銀の精緻な長距離狙撃銃。射程36・単発27・AP38%・高精度。'; Proj='INH_Proj_Wep_WhitecrownRifle'; Dmg='27'; Ap='0.38'; Stop='1.6'; Spd='88'; Range='36'; Warmup='1.55'; Cd='1.85'; Burst='1'; AccS='0.68'; AccM='0.88'; AccL='0.92'; Sound='Shot_BoltActionRifle'; Color='(220,238,255)' },
        @{ Dn='INH_Wep_TideringCarbine';  Good='INH_Good_TideringMembrane';  En='pneumatic harpoon carbine'; Ja='潮環の圧気銛カービン'; Desc='Compact pressurized launcher firing crisp twin-harpoon volleys.'; JaDesc='圧縮空気で二連の細銛を放つ万能カービン。14×2連・AP32%・扱いやすい。'; Proj='INH_Proj_Wep_TideringCarbine'; Dmg='14'; Ap='0.32'; Stop='1.4'; Spd='72'; Range='26'; Warmup='0.85'; Cd='1.35'; Burst='2'; AccS='0.84'; AccM='0.82'; AccL='0.66'; Sound='Shot_Autopistol'; Color='(125,235,235)' },
        @{ Dn='INH_Wep_SkymarkPistol';    Good='INH_Good_SkymarkFrameGood';  En='wind-shear burst pistol';   Ja='空標の風斬連射拳銃'; Desc='Ultralight aviator sidearm with blazing 0.40s warmup 3-round burst.'; JaDesc='構え0.40秒の超速3点バースト拳銃。10×3連・AP28%・引き撃ち最適。'; Proj='INH_Proj_Wep_SkymarkPistol'; Dmg='10'; Ap='0.28'; Stop='0.9'; Spd='74'; Range='23'; Warmup='0.40'; Cd='1.05'; Burst='3'; AccS='0.88'; AccM='0.78'; AccL='0.55'; Sound='Shot_Autopistol'; Color='(175,245,255)' }
    )
    foreach ($rw in $rangedWeps) {
        [void]$sb.AppendLine(@"
  <ThingDef ParentName="BaseBullet">
    <defName>$($rw.Proj)</defName>
    <label>$($rw.En) shot</label>
    <graphicData>
      <texPath>Things/Projectile/Bullet_Small</texPath>
      <graphicClass>Graphic_Single</graphicClass>
      <color>$($rw.Color)</color>
    </graphicData>
    <projectile>
      <damageDef>Bullet</damageDef>
      <damageAmountBase>$($rw.Dmg)</damageAmountBase>
      <armorPenetrationBase>$($rw.Ap)</armorPenetrationBase>
      <stoppingPower>$($rw.Stop)</stoppingPower>
      <speed>$($rw.Spd)</speed>
    </projectile>
  </ThingDef>
  <ThingDef ParentName="BaseHumanMakeableGun">
    <defName>$($rw.Dn)</defName>
    <label>$($rw.En)</label>
    <description>$($rw.Desc)</description>
    <graphicData>
      <texPath>Inheritance/CultureExpansion/$($rw.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <WorkToMake>18000</WorkToMake>
      <Mass>3.0</Mass>
      <AccuracyTouch>$($rw.AccS)</AccuracyTouch>
      <AccuracyShort>$($rw.AccS)</AccuracyShort>
      <AccuracyMedium>$($rw.AccM)</AccuracyMedium>
      <AccuracyLong>$($rw.AccL)</AccuracyLong>
      <RangedWeapon_Cooldown>$($rw.Cd)</RangedWeapon_Cooldown>
      <MarketValue>380</MarketValue>
    </statBases>
    <costList><$($rw.Good)>4</$($rw.Good)><Steel>45</Steel><ComponentIndustrial>3</ComponentIndustrial><INH_Swarm_CrystalShard>4</INH_Swarm_CrystalShard></costList>
    <recipeMaker>
      <skillRequirements><Crafting>5</Crafting></skillRequirements>
      <recipeUsers><li>TableMachining</li><li>FueledSmithy</li><li>ElectricSmithy</li></recipeUsers>
    </recipeMaker>
    <verbs>
      <li>
        <verbClass>Verb_Shoot</verbClass>
        <hasStandardCommand>true</hasStandardCommand>
        <defaultProjectile>$($rw.Proj)</defaultProjectile>
        <warmupTime>$($rw.Warmup)</warmupTime>
        <range>$($rw.Range)</range>
        <burstShotCount>$($rw.Burst)</burstShotCount>
        <ticksBetweenBurstShots>7</ticksBetweenBurstShots>
        <soundCast>$($rw.Sound)</soundCast>
        <soundCastTail>GunTail_Medium</soundCastTail>
        <muzzleFlashScale>9</muzzleFlashScale>
      </li>
    </verbs>
    <tools>
      <li><label>stock</label><capacities><li>Blunt</li></capacities><power>9</power><cooldownTime>2</cooldownTime></li>
    </tools>
  </ThingDef>
"@)
        Add-Ja $rw.Dn $rw.Ja $rw.JaDesc
        $wiredItems++
    }

    # --- C2. 6 Balanced Tier-2 Melee Weapons (Equal Cost + ~12.3 DPS across all 6!) ---
    $meleeWeps = @(
        @{ Dn='INH_Wep_StarmoundBlade';  Good='INH_Good_StarmoundTablet';   En='resonance chisel-blade';  Ja='星墓の共鳴石剣';   Desc='Balanced basalt ceremonial short-sword with golden acoustic spine.'; JaDesc='攻守に優れた星墓の共鳴石剣。威力22・間隔1.80秒・AP36%。'; Power='22'; Cd='1.80'; Ap='0.36' },
        @{ Dn='INH_Wep_IrontreeHatchet'; Good='INH_Good_IrontreeSap';       En='root-cleaver hatchet';    Ja='鉄樹の根割り手斧'; Desc='Ultra-swift jade-and-ironwood tomahawk built for rapid strikes.'; JaDesc='最速連撃を誇る鉄樹の手斧。威力17・間隔1.38秒・AP28%。'; Power='17'; Cd='1.38'; Ap='0.28' },
        @{ Dn='INH_Wep_ForgeCleaver';    Good='INH_Good_ForgeIron';         En='thermal cleaver-sword';   Ja='炉の熱刃大鉈剣';   Desc='Heavy heated cleaver greatsword built to split dense armor plates.'; JaDesc='重装甲を叩き割る炉の熱刃大鉈剣。威力29・間隔2.35秒・AP44%。'; Power='29'; Cd='2.35'; Ap='0.44' },
        @{ Dn='INH_Wep_WhitecrownSword'; Good='INH_Good_WhitecrownTextile'; En='frost-fang greatsword';   Ja='白冠の霜牙大剣';   Desc='Regal pale frost-steel broadsword crowned with an ivory horn guard.'; JaDesc='重厚な斬撃を放つ白冠の霜牙大剣。威力26・間隔2.10秒・AP38%。'; Power='26'; Cd='2.10'; Ap='0.38' },
        @{ Dn='INH_Wep_TideringCutlass'; Good='INH_Good_TideringMembrane';  En='coral-edge cutlass';      Ja='潮環の珊瑚刃曲刀'; Desc='Agile curved maritime steel saber with pearl-shell guard.'; JaDesc='高速斬り返しが光る潮環の珊瑚刃曲刀。威力19・間隔1.52秒・AP32%。'; Power='19'; Cd='1.52'; Ap='0.32' },
        @{ Dn='INH_Wep_SkymarkHalberd';  Good='INH_Good_SkymarkFrameGood';  En='highland halberd-spear';  Ja='空標の高地長戟';   Desc='Featherweight alloy polearm with high armor penetration.'; JaDesc='高貫通と取り回しを両立した空標の長戟。威力24・間隔1.95秒・AP42%。'; Power='24'; Cd='1.95'; Ap='0.42' }
    )
    foreach ($mw in $meleeWeps) {
        [void]$sb.AppendLine(@"
  <ThingDef ParentName="BaseMeleeWeapon_Sharp_Quality">
    <defName>$($mw.Dn)</defName>
    <label>$($mw.En)</label>
    <description>$($mw.Desc)</description>
    <graphicData>
      <texPath>Inheritance/CultureExpansion/$($mw.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <WorkToMake>14000</WorkToMake>
      <Mass>1.8</Mass>
      <MarketValue>320</MarketValue>
    </statBases>
    <costList><$($mw.Good)>4</$($mw.Good)><Steel>40</Steel><INH_Swarm_HardShellPlate>3</INH_Swarm_HardShellPlate></costList>
    <recipeMaker>
      <skillRequirements><Crafting>4</Crafting></skillRequirements>
      <recipeUsers><li>FueledSmithy</li><li>ElectricSmithy</li></recipeUsers>
    </recipeMaker>
    <tools>
      <li>
        <label>edge</label>
        <capacities><li>Cut</li><li>Stab</li></capacities>
        <power>$($mw.Power)</power>
        <cooldownTime>$($mw.Cd)</cooldownTime>
        <armorPenetration>$($mw.Ap)</armorPenetration>
      </li>
    </tools>
  </ThingDef>
"@)
        Add-Ja $mw.Dn $mw.Ja $mw.JaDesc
        $wiredItems++
    }

    # --- D. 12 Balanced Cultural Accessories (6 Belts on Waist/Belt + 6 Ornaments on Neck/Middle -> SIMULTANEOUS EQUIP!) ---
    $accs = @(
        @{ Dn='INH_App_StarmoundCirclet'; Good='INH_Good_StarmoundSalt';     Slot='Neck';  Layer='Middle'; En='archivist starlight diadem'; Ja='星墓の書庫星冠';     Desc='Scholarly diadem (equipable alongside a belt). Research +15%, Social +10%.'; JaDesc='ベルトと同時装備できる星墓の装飾冠。研究速度+15%・社交力+10%。'; Stats='<ResearchSpeed>0.15</ResearchSpeed><SocialImpact>0.10</SocialImpact>' },
        @{ Dn='INH_App_StarmoundBelt';    Good='INH_Good_StarmoundTablet';   Slot='Waist'; Layer='Belt';   En='strata buckle utility belt'; Ja='星墓の測量工具帯';   Desc='Survey utility belt boosting Mining +15% and Construction +15%.'; JaDesc='採掘速度+15%・建築速度+15%を高める星墓の実用ベルト。'; Stats='<MiningSpeed>0.15</MiningSpeed><ConstructionSpeed>0.15</ConstructionSpeed>' },
        @{ Dn='INH_App_IrontreeScarf';    Good='INH_Good_IrontreeFungus';    Slot='Neck';  Layer='Middle'; En='canopy vine cloak-scarf';    Ja='鉄樹の樹冠蔓襟巻';   Desc='Woodland scarf (equipable alongside a belt). Plant Work +15%, Cold -8C.'; JaDesc='ベルトと同時装備できる鉄樹の織り襟巻。栽培速度+15%・耐寒-8℃。'; Stats='<PlantWorkSpeed>0.15</PlantWorkSpeed><ComfyTemperatureMin>-8</ComfyTemperatureMin>' },
        @{ Dn='INH_App_IrontreeBelt';     Good='INH_Good_IrontreeSap';       Slot='Waist'; Layer='Belt';   En='herbalist seed satchel belt';Ja='鉄樹の薬草種子嚢帯'; Desc='Herbalist utility belt boosting Medical Tend +15% and Harvest Yield +15%.'; JaDesc='治療速度+15%・収穫量+15%を高める鉄樹の薬草師ベルト。'; Stats='<MedicalTendSpeed>0.15</MedicalTendSpeed><PlantHarvestYield>0.15</PlantHarvestYield>' },
        @{ Dn='INH_App_ForgeGloves';      Good='INH_Good_ForgeCeramic';      Slot='Neck';  Layer='Middle'; En='smith reinforced gauntlets'; Ja='炉の耐熱鍛冶籠手';   Desc='Heatproof smith gauntlets (equipable alongside a belt). Work Speed +10%, Heat +10C.'; JaDesc='ベルトと同時装備できる炉の耐熱籠手。全体作業速度+10%・耐暑+10℃。'; Stats='<WorkSpeedGlobal>0.10</WorkSpeedGlobal><ComfyTemperatureMax>10</ComfyTemperatureMax>' },
        @{ Dn='INH_App_ForgeBelt';        Good='INH_Good_ForgeIron';         Slot='Waist'; Layer='Belt';   En='foundry tool-rig harness';   Ja='炉の鍛造工具帯';     Desc='Heavy smith belt boosting General Labor +15% and Carrying Capacity +20.'; JaDesc='一般作業速度+15%・運搬量+20を高める炉の重作業ベルト。'; Stats='<GeneralLaborSpeed>0.15</GeneralLaborSpeed><CarryingCapacity>20</CarryingCapacity>' },
        @{ Dn='INH_App_WhitecrownShawl';  Good='INH_Good_WhitecrownTextile'; Slot='Neck';  Layer='Middle'; En='whitecrown fur shawl';       Ja='白冠の雪毛肩掛け';   Desc='Plush winter fur shawl (equipable alongside a belt). Cold -16C, Social +15%.'; JaDesc='ベルトと同時装備できる白冠の白毛肩掛け。耐寒-16℃・社交力+15%。'; Stats='<ComfyTemperatureMin>-16</ComfyTemperatureMin><SocialImpact>0.15</SocialImpact>' },
        @{ Dn='INH_App_WhitecrownBelt';   Good='INH_Good_WhitecrownMeat';    Slot='Waist'; Layer='Belt';   En='beastlord honor sash-belt';  Ja='白冠の獣王栄誉帯';   Desc='Honor sash-belt boosting Melee Hit +3 and Move Speed +0.15.'; JaDesc='近接命中+3・移動速度+0.15を高める白冠の栄誉ベルト。'; Stats='<MeleeHitChance>3.0</MeleeHitChance><MoveSpeed>0.15</MoveSpeed>' },
        @{ Dn='INH_App_TideringHat';      Good='INH_Good_TideringSalt';      Slot='Neck';  Layer='Middle'; En='navigator weather hat';      Ja='潮環の航海士防水帽'; Desc='Weatherproof mariner hat-ornament (equipable alongside a belt). Aiming -10%, Heat +8C.'; JaDesc='ベルトと同時装備できる潮環の防水帽飾り。照準速度+10%・耐暑+8℃。'; Stats='<AimingDelayFactor>-0.10</AimingDelayFactor><ComfyTemperatureMax>8</ComfyTemperatureMax>' },
        @{ Dn='INH_App_TideringBelt';     Good='INH_Good_TideringMembrane';  Slot='Waist'; Layer='Belt';   En='harbor diver utility belt';  Ja='潮環の港湾潜水帯';   Desc='Diver utility belt boosting Move Speed +0.25 and Carrying Capacity +20.'; JaDesc='移動速度+0.25・運搬量+20を高める潮環の実用ベルト。'; Stats='<MoveSpeed>0.25</MoveSpeed><CarryingCapacity>20</CarryingCapacity>' },
        @{ Dn='INH_App_SkymarkScarf';     Good='INH_Good_SkymarkLens';       Slot='Neck';  Layer='Middle'; En='aviator wind scarf';         Ja='空標の飛行士風襟巻'; Desc='Flowing flight scarf (equipable alongside a belt). Move Speed +0.20, Cold -8C.'; JaDesc='ベルトと同時装備できる空標の飛行襟巻。移動速度+0.20・耐寒-8℃。'; Stats='<MoveSpeed>0.20</MoveSpeed><ComfyTemperatureMin>-8</ComfyTemperatureMin>' },
        @{ Dn='INH_App_SkymarkBelt';      Good='INH_Good_SkymarkFrameGood';  Slot='Waist'; Layer='Belt';   En='skywatcher harness belt';    Ja='空標の観測帯具';     Desc='Optical harness belt boosting Shooting Accuracy +3 and Aiming -12%.'; JaDesc='射撃精度+3・照準速度+12%を高める空標の観測ベルト。'; Stats='<ShootingAccuracyPawn>3.0</ShootingAccuracyPawn><AimingDelayFactor>-0.12</AimingDelayFactor>' }
    )
    foreach ($ac in $accs) {
        [void]$sb.AppendLine(@"
  <ThingDef ParentName="ApparelMakeableBase">
    <defName>$($ac.Dn)</defName>
    <label>$($ac.En)</label>
    <description>$($ac.Desc)</description>
    <graphicData>
      <texPath>Inheritance/CultureExpansion/$($ac.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <MaxHitPoints>160</MaxHitPoints>
      <WorkToMake>5800</WorkToMake>
      <Mass>0.5</Mass>
      <EquipDelay>0.8</EquipDelay>
      <MarketValue>190</MarketValue>
    </statBases>
    <equippedStatOffsets>$($ac.Stats)</equippedStatOffsets>
    <costList><$($ac.Good)>2</$($ac.Good)><Cloth>25</Cloth><INH_Swarm_BioMembrane>2</INH_Swarm_BioMembrane></costList>
    <apparel>
      <careIfWornByCorpse>false</careIfWornByCorpse>
      <bodyPartGroups><li>$($ac.Slot)</li></bodyPartGroups>
      <layers><li>$($ac.Layer)</li></layers>
      <tags><li>BeltDefensePop</li></tags>
    </apparel>
    <thingCategories><li>ApparelUtility</li></thingCategories>
    <recipeMaker>
      <recipeUsers><li>ElectricTailoringBench</li><li>HandTailoringBench</li><li>TableMachining</li></recipeUsers>
    </recipeMaker>
  </ThingDef>
"@)
        Add-Ja $ac.Dn $ac.Ja $ac.JaDesc
        $wiredItems++
    }

    # --- E. 6 Balanced Automated Defense Turrets (Equal Cost + Custom High-AP Projectiles + 0W No-Power on Irontree & Whitecrown!) ---
    $turrets = @(
        @{ Dn='INH_Arch_StarmoundTurret';  Mat='INH_Mat_StarmoundCore';     Gun='INH_Gun_Turret_Starmound';  Proj='INH_Proj_Tur_Starmound';  En='acoustic resonance turret'; Ja='星墓の共鳴石タレット';   Desc='Automated basalt turret firing 2-round high-stopping-power acoustic pulses (AP 38%, 80W).'; JaDesc='強い阻止力で敵を足止めする星墓の2連共鳴タレット（16×2・AP38%・80W）。'; Dmg='16'; Ap='0.38'; Stop='2.4'; Range='29'; Burst='2'; Cd='3.6'; Hp='220'; Power='80'; Sound='GunShotA'; Color='(245,205,110)' },
        @{ Dn='INH_Arch_IrontreeTurret';   Mat='INH_Mat_IrontreeHeartwood'; Gun='INH_Gun_Turret_Irontree';   Proj='INH_Proj_Tur_Irontree';   En='spore-dart defense pod';    Ja='鉄樹の胞子針防衛球';     Desc='Zero-power living bio-turret launching 3-round piercing spore darts even during blackouts (AP 34%, 0W).'; JaDesc='停電でも動く無電力(0W)の生体タレット。3連棘針（12×3・AP34%）。'; Dmg='12'; Ap='0.34'; Stop='1.2'; Range='28'; Burst='3'; Cd='3.4'; Hp='180'; Power='0';  Sound='Bow_Recurve'; Color='(120,235,145)' },
        @{ Dn='INH_Arch_ForgeTurret';      Mat='INH_Mat_ForgeAlloyCore';    Gun='INH_Gun_Turret_Forge';      Proj='INH_Proj_Tur_Forge';      En='slag-bolt autocannon';      Ja='炉の双連自動機関砲';     Desc='Heavy armored industrial turret (HP 260) firing 3-round high-AP slag bolts (AP 40%, 120W).'; JaDesc='高耐久(HP260)の重自動機関砲。15×3連・AP40%・120W。'; Dmg='15'; Ap='0.40'; Stop='1.6'; Range='30'; Burst='3'; Cd='3.9'; Hp='260'; Power='120'; Sound='Shot_Autocannon'; Color='(255,155,85)' },
        @{ Dn='INH_Arch_WhitecrownTurret'; Mat='INH_Mat_WhitecrownIvory';   Gun='INH_Gun_Turret_Whitecrown'; Proj='INH_Proj_Tur_Whitecrown'; En='frost-bolt ballista turret';Ja='白冠の霜矢連弩砲台';     Desc='Zero-power long-range repeating ballista firing high-AP frost bolts (AP 42%, Range 34, 0W).'; JaDesc='無電力(0W)で稼働する長射程34の高貫通自動連弩（単発28・AP42%）。'; Dmg='28'; Ap='0.42'; Stop='1.8'; Range='34'; Burst='1'; Cd='3.4'; Hp='180'; Power='0';  Sound='Bow_Large'; Color='(220,238,255)' },
        @{ Dn='INH_Arch_TideringTurret';   Mat='INH_Mat_TideringPearl';     Gun='INH_Gun_Turret_Tidering';   Proj='INH_Proj_Tur_Tidering';   En='hydro-pulse defense turret';Ja='潮環の水圧パルス砲台';   Desc='Pressurized 3-round hydro-pulse turret disrupting enemy charges (AP 35%, 80W).'; JaDesc='高阻止力の3連水流弾で突撃を崩す潮環の港湾防衛タレット（13×3・AP35%・80W）。'; Dmg='13'; Ap='0.35'; Stop='2.0'; Range='28'; Burst='3'; Cd='3.5'; Hp='220'; Power='80'; Sound='GunShotA'; Color='(125,235,235)' },
        @{ Dn='INH_Arch_SkymarkTurret';    Mat='INH_Mat_SkymarkGyro';       Gun='INH_Gun_Turret_Skymark';    Proj='INH_Proj_Tur_Skymark';    En='optical precision sentry';  Ja='空標の光学狙撃タレット'; Desc='Ultra-long-range (38) precision optical sniper sentry piercing heavy armor (AP 45%, 100W).'; JaDesc='最長射程38・AP45%で遠距離から敵指揮官を狙い撃つ光学狙撃タレット（単発26・100W）。'; Dmg='26'; Ap='0.45'; Stop='1.5'; Range='38'; Burst='1'; Cd='3.6'; Hp='220'; Power='100'; Sound='Shot_SniperRifle'; Color='(175,245,255)' }
    )
    foreach ($t in $turrets) {
        $powerComp = if ([int]$t.Power -gt 0) {
            "<li Class=`"CompProperties_Power`"><compClass>CompPowerTrader</compClass><basePowerConsumption>$($t.Power)</basePowerConsumption></li><li Class=`"CompProperties_Flickable`" />"
        } else { "" }
        [void]$sb.AppendLine(@"
  <ThingDef ParentName="BaseBullet">
    <defName>$($t.Proj)</defName>
    <label>$($t.En) shot</label>
    <graphicData>
      <texPath>Things/Projectile/Bullet_Small</texPath>
      <graphicClass>Graphic_Single</graphicClass>
      <color>$($t.Color)</color>
    </graphicData>
    <projectile>
      <damageDef>Bullet</damageDef>
      <damageAmountBase>$($t.Dmg)</damageAmountBase>
      <armorPenetrationBase>$($t.Ap)</armorPenetrationBase>
      <stoppingPower>$($t.Stop)</stoppingPower>
      <speed>74</speed>
    </projectile>
  </ThingDef>
  <ThingDef ParentName="BaseWeaponTurret">
    <defName>$($t.Gun)</defName>
    <label>$($t.En) gun</label>
    <description>Mounted weapon for $($t.En).</description>
    <graphicData>
      <texPath>Inheritance/CultureExpansion/$($t.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <AccuracyTouch>0.78</AccuracyTouch>
      <AccuracyShort>0.85</AccuracyShort>
      <AccuracyMedium>0.82</AccuracyMedium>
      <AccuracyLong>0.74</AccuracyLong>
      <RangedWeapon_Cooldown>$($t.Cd)</RangedWeapon_Cooldown>
      <DeteriorationRate>0</DeteriorationRate>
      <Mass>5</Mass>
      <Flammability>0</Flammability>
    </statBases>
    <verbs>
      <li>
        <verbClass>Verb_Shoot</verbClass>
        <defaultProjectile>$($t.Proj)</defaultProjectile>
        <warmupTime>0.55</warmupTime>
        <range>$($t.Range)</range>
        <ticksBetweenBurstShots>8</ticksBetweenBurstShots>
        <burstShotCount>$($t.Burst)</burstShotCount>
        <soundCast>$($t.Sound)</soundCast>
        <soundCastTail>GunTail_Light</soundCastTail>
        <muzzleFlashScale>9</muzzleFlashScale>
        <consumeFuelPerShot>1</consumeFuelPerShot>
      </li>
    </verbs>
  </ThingDef>
  <ThingDef ParentName="BuildingBase">
    <defName>$($t.Dn)</defName>
    <label>$($t.En)</label>
    <description>$($t.Desc)</description>
    <thingClass>Building_TurretGun</thingClass>
    <drawerType>MapMeshAndRealTime</drawerType>
    <graphicData>
      <texPath>Things/Building/Security/TurretMini_Base</texPath>
      <graphicClass>Graphic_Single</graphicClass>
      <drawSize>(1.2,1.2)</drawSize>
    </graphicData>
    <uiIconPath>Inheritance/CultureExpansion/$($t.Dn)</uiIconPath>
    <altitudeLayer>Building</altitudeLayer>
    <stealable>false</stealable>
    <rotatable>false</rotatable>
    <statBases>
      <MaxHitPoints>$($t.Hp)</MaxHitPoints>
      <Flammability>0.3</Flammability>
      <WorkToBuild>2600</WorkToBuild>
      <Mass>14</Mass>
      <Beauty>-6</Beauty>
      <MarketValue>480</MarketValue>
      <ShootingAccuracyTurret>0.97</ShootingAccuracyTurret>
    </statBases>
    <tickerType>Normal</tickerType>
    <comps>
      <li Class="CompProperties_Forbiddable" />
      $powerComp
      <li Class="CompProperties_Breakdownable" />
      <li Class="CompProperties_Refuelable">
        <fuelLabel>Shots until barrel change</fuelLabel>
        <fuelGizmoLabel>Barrel durability</fuelGizmoLabel>
        <outOfFuelMessage>Needs new barrel</outOfFuelMessage>
        <fuelFilter><thingDefs><li>Steel</li></thingDefs></fuelFilter>
        <fuelCapacity>75</fuelCapacity>
        <fuelMultiplier>0.75</fuelMultiplier>
        <initialFuelPercent>1</initialFuelPercent>
        <autoRefuelPercent>0.5</autoRefuelPercent>
        <showFuelGizmo>true</showFuelGizmo>
        <minimumFueledThreshold>1</minimumFueledThreshold>
        <factorByDifficulty>true</factorByDifficulty>
        <consumeFuelOnlyWhenUsed>true</consumeFuelOnlyWhenUsed>
        <fuelIconPath>UI/Overlays/Barrel</fuelIconPath>
      </li>
    </comps>
    <passability>PassThroughOnly</passability>
    <pathCost>50</pathCost>
    <fillPercent>0.4</fillPercent>
    <hasTooltip>true</hasTooltip>
    <costList><$($t.Mat)>1</$($t.Mat)><INH_Swarm_HardShellPlate>4</INH_Swarm_HardShellPlate><INH_Swarm_ResonanceCore>1</INH_Swarm_ResonanceCore><Steel>90</Steel><ComponentIndustrial>3</ComponentIndustrial></costList>
    <terrainAffordanceNeeded>Light</terrainAffordanceNeeded>
    <designationCategory>Security</designationCategory>
    <building>
      <combatPower>75</combatPower>
      <ai_combatDangerous>true</ai_combatDangerous>
      <turretGunDef>$($t.Gun)</turretGunDef>
      <turretBurstCooldownTime>$($t.Cd)</turretBurstCooldownTime>
      <turretTopDrawSize>1.35</turretTopDrawSize>
    </building>
    <placeWorkers><li>PlaceWorker_TurretTop</li><li>PlaceWorker_ShowTurretRadius</li></placeWorkers>
    <minifiedDef>MinifiedThing</minifiedDef>
    <thingCategories><li>BuildingsSecurity</li></thingCategories>
  </ThingDef>
"@)
        Add-Ja $t.Dn $t.Ja $t.JaDesc
        $wiredItems++
    }

    # --- F1. 5 Cultural Beds ---
    $beds = @(
        @{ Dn='INH_Arch_StarmoundBed';  Good='INH_Good_StarmoundTablet';   En='heir stone bed';          Ja='星墓の玄武石寝台';   Desc='Dignified dark-basalt bed draped with ochre-gold woven blankets.'; JaDesc='重厚な玄武岩枠に黄金織りの毛布を掛けた星墓の上質な寝台。休息112%。'; Rest='1.12'; Comf='0.85'; Bty='12' },
        @{ Dn='INH_Arch_ForgeBed';      Good='INH_Good_ForgeIron';         En='hearth-iron warm bed';    Ja='炉の温銅鉄寝台';     Desc='Riveted dark-iron bed with warm copper footboard heating pipe.'; JaDesc='銅管の余熱で温かく保たれる炉の頑丈な鍛鉄寝台。休息112%。'; Rest='1.12'; Comf='0.85'; Bty='10' },
        @{ Dn='INH_Arch_WhitecrownBed'; Good='INH_Good_WhitecrownTextile'; En='white-fur canopy bed';    Ja='白冠の雪毛王寝台';   Desc='Luxurious pale-timber bed piled with thick snow-white winter pelts.'; JaDesc='ふかふかの白獣毛皮と真紅の掛け布を重ねた白冠の贅沢な寝台。休息114%。'; Rest='1.14'; Comf='0.90'; Bty='16' },
        @{ Dn='INH_Arch_TideringBed';   Good='INH_Good_TideringMembrane';  En='tide-hammock cabin bed';  Ja='潮環の船室寝台';     Desc='Cozy driftwood-and-teal-canvas maritime cabin bed with pearl pillow.'; JaDesc='波のように心地よく眠れる潮環の船室風寝台。休息112%。'; Rest='1.12'; Comf='0.85'; Bty='12' },
        @{ Dn='INH_Arch_SkymarkBed';    Good='INH_Good_SkymarkFrameGood';  En='aviator field cot';       Ja='空標の軽量野戦寝台'; Desc='Collapsible brushed-aluminum camp cot topped with soft ivory wool.'; JaDesc='軽量アルミ枠に柔らかな象牙羊毛を敷いた空標の快適な野戦寝台。休息112%。'; Rest='1.12'; Comf='0.85'; Bty='10' }
    )
    foreach ($b in $beds) {
        [void]$sb.AppendLine(@"
  <ThingDef ParentName="BasicBedBase">
    <defName>$($b.Dn)</defName>
    <label>$($b.En)</label>
    <description>$($b.Desc)</description>
    <graphicData>
      <texPath>Inheritance/CultureExpansion/$($b.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
      <drawSize>(1.6,2.1)</drawSize>
    </graphicData>
    <uiIconPath>Inheritance/CultureExpansion/$($b.Dn)</uiIconPath>
    <statBases>
      <MaxHitPoints>170</MaxHitPoints>
      <Flammability>0.5</Flammability>
      <Beauty>$($b.Bty)</Beauty>
      <WorkToBuild>1200</WorkToBuild>
      <Mass>28</Mass>
      <BedRestEffectiveness>$($b.Rest)</BedRestEffectiveness>
      <Comfort>$($b.Comf)</Comfort>
      <ImmunityGainSpeedFactor>1.10</ImmunityGainSpeedFactor>
    </statBases>
    <size>(1,2)</size>
    <costList><$($b.Good)>2</$($b.Good)><WoodLog>30</WoodLog><Cloth>25</Cloth></costList>
    <building>
      <bed_showSleeperBody>False</bed_showSleeperBody>
      <bed_healPerDay>6</bed_healPerDay>
    </building>
    <designationCategory>Furniture</designationCategory>
  </ThingDef>
"@)
        Add-Ja $b.Dn $b.Ja $b.JaDesc
        $wiredItems++
    }

    # --- F2. 2 Cultural Tables/Desks ---
    $tables = @(
        @{ Dn='INH_Arch_StarmoundDesk'; Good='INH_Good_StarmoundTablet'; En='archivist reading desk'; Ja='星墓の書庫読書机'; Desc='Carved dark-stone scholarly desk with brass astrolabe and warm desk lamp.'; JaDesc='年代記と天球儀を載せた星墓の読書机。食事や団らんにも使える。'; Bty='16' },
        @{ Dn='INH_Arch_IrontreeTable'; Good='INH_Good_IrontreeSap';     En='root-weave dining table';Ja='鉄樹の根編み円卓'; Desc='Polished round living-ironwood dining table with intertwined root legs.'; JaDesc='生きた鉄木の根が絡み合って支える温かみのある丸テーブル。'; Bty='16' }
    )
    foreach ($tb in $tables) {
        [void]$sb.AppendLine(@"
  <ThingDef ParentName="FurnitureWithQualityBase">
    <defName>$($tb.Dn)</defName>
    <label>$($tb.En)</label>
    <description>$($tb.Desc)</description>
    <graphicData>
      <texPath>Inheritance/CultureExpansion/$($tb.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
      <drawSize>(2.1,2.1)</drawSize>
    </graphicData>
    <uiIconPath>Inheritance/CultureExpansion/$($tb.Dn)</uiIconPath>
    <altitudeLayer>Building</altitudeLayer>
    <fillPercent>0.4</fillPercent>
    <useHitPoints>true</useHitPoints>
    <statBases>
      <MaxHitPoints>130</MaxHitPoints>
      <WorkToBuild>1100</WorkToBuild>
      <Mass>18</Mass>
      <Flammability>0.6</Flammability>
      <Beauty>$($tb.Bty)</Beauty>
    </statBases>
    <size>(2,2)</size>
    <surfaceType>Eat</surfaceType>
    <passability>PassThroughOnly</passability>
    <pathCost>42</pathCost>
    <socialPropernessMatters>true</socialPropernessMatters>
    <building><isEdifice>true</isEdifice></building>
    <costList><$($tb.Good)>2</$($tb.Good)><WoodLog>25</WoodLog><Steel>15</Steel></costList>
    <designationCategory>Furniture</designationCategory>
    <comps>
      <li><compClass>CompGatherSpot</compClass></li>
    </comps>
  </ThingDef>
"@)
        Add-Ja $tb.Dn $tb.Ja $tb.JaDesc
        $wiredItems++
    }

    # --- F3. 5 Cultural Crystal/Hearth Lamps (Real CompHeatPusher on ForgeLamp & WhitecrownHearth!) ---
    $lamps = @(
        @{ Dn='INH_Arch_IrontreeLantern'; Good='INH_Good_IrontreeSap';      En='bioluminescent moss lantern'; Ja='鉄樹の翠苔街灯';   Desc='Zero-power arched ironwood lamp glowing softly with jade moss.'; JaDesc='生きた翡翠苔が電力不要で優しく周囲を照らす鉄樹の庭園灯。'; Color='(145,245,175,0)'; Radius='12'; Bty='12'; Heat='0' },
        @{ Dn='INH_Arch_ForgeLamp';       Good='INH_Good_ForgeCeramic';     En='foundry brazier lamp';        Ja='炉の熾火籠灯';     Desc='Cast-iron caged ember brazier emitting warm orange light AND steady room heat.'; JaDesc='黒鋼と銅の籠から熾火色の光と暖房熱を放つ炉の無電力工房照明。'; Color='(255,180,105,0)'; Radius='12'; Bty='10'; Heat='8' },
        @{ Dn='INH_Arch_WhitecrownHearth';Good='INH_Good_WhitecrownTextile';En='winter hearth brazier';       Ja='白冠の冬暖炉鉢';   Desc='Frost-silver fire bowl radiating bright cozy light AND strong winter room heat.'; JaDesc='厳寒の室内を力強く温め明るく照らす白冠の銀飾り暖炉鉢（発熱付き）。'; Color='(255,205,145,0)'; Radius='13'; Bty='14'; Heat='14' },
        @{ Dn='INH_Arch_TideringLamp';    Good='INH_Good_TideringSalt';     En='pearl-globe harbor lamp';     Ja='潮環の真珠球港灯'; Desc='Zero-power curved harbor lantern glowing with pearl-turquoise light.'; JaDesc='夜光真珠の穏やかな水色の光で港と通路を照らす潮環の街灯。'; Color='(135,235,245,0)'; Radius='13'; Bty='12'; Heat='0' },
        @{ Dn='INH_Arch_SkymarkLamp';     Good='INH_Good_SkymarkLens';      En='beacon-lens floodlight';      Ja='空標の標灯投光器'; Desc='Zero-power optical prism lantern illuminating a wide 16-tile radius.'; JaDesc='光学プリズムで広範囲（半径16）を鮮明に照らし出す空標の三脚標灯。'; Color='(185,245,255,0)'; Radius='16'; Bty='10'; Heat='0' }
    )
    foreach ($lm in $lamps) {
        $heatComp = if ([int]$lm.Heat -gt 0) {
            "<li Class=`"CompProperties_HeatPusher`"><compClass>CompHeatPusher</compClass><heatPerSecond>$($lm.Heat)</heatPerSecond><heatPushMaxTemperature>25</heatPushMaxTemperature></li>"
        } else { "" }
        [void]$sb.AppendLine(@"
  <ThingDef ParentName="BuildingBase">
    <defName>$($lm.Dn)</defName>
    <label>$($lm.En)</label>
    <description>$($lm.Desc)</description>
    <graphicData>
      <texPath>Inheritance/CultureExpansion/$($lm.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
      <drawSize>(1.25,1.25)</drawSize>
    </graphicData>
    <uiIconPath>Inheritance/CultureExpansion/$($lm.Dn)</uiIconPath>
    <altitudeLayer>Building</altitudeLayer>
    <passability>PassThroughOnly</passability>
    <pathCost>14</pathCost>
    <fillPercent>0.2</fillPercent>
    <rotatable>false</rotatable>
    <minifiedDef>MinifiedThing</minifiedDef>
    <thingCategories><li>BuildingsFurniture</li></thingCategories>
    <statBases>
      <MaxHitPoints>90</MaxHitPoints>
      <WorkToBuild>550</WorkToBuild>
      <Mass>6</Mass>
      <Flammability>0.2</Flammability>
      <Beauty>$($lm.Bty)</Beauty>
    </statBases>
    <costList><$($lm.Good)>1</$($lm.Good)><Steel>15</Steel><INH_Swarm_CrystalShard>1</INH_Swarm_CrystalShard></costList>
    <designationCategory>Furniture</designationCategory>
    <comps>
      <li Class="CompProperties_Glower">
        <glowRadius>$($lm.Radius)</glowRadius>
        <glowColor>$($lm.Color)</glowColor>
      </li>
      $heatComp
    </comps>
  </ThingDef>
"@)
        Add-Ja $lm.Dn $lm.Ja $lm.JaDesc
        $wiredItems++
    }

    # --- F4. 6 Functional Cultural Monuments (Meditation / Facility Links +8% Craft & +10% Research / High Beauty) ---
    $monuments = @(
        @{ Dn='INH_Arch_StarmoundObelisk'; Mat='INH_Mat_StarmoundCore';     En='memorial star obelisk';      Ja='星墓の星紋記念碑';   Desc='Carved basalt obelisk etched with golden constellations (Beauty 70, artistic meditation focus).'; JaDesc='金色の星図を刻んだ星墓の記念碑。美しさ70＋瞑想焦点（芸術・静謐）。'; Bty='70'; Val='520'; ExtraComps='<li Class="CompProperties_MeditationFocus"><statDef>MeditationFocusStrength</statDef><focusTypes><li>Artistic</li></focusTypes></li>'; ExtraStats='<MeditationFocusStrength>0.22</MeditationFocusStrength>'; Place='' },
        @{ Dn='INH_Arch_IrontreeShrine';   Mat='INH_Mat_IrontreeHeartwood'; En='ancestral sap shrine';       Ja='鉄樹の古木樹液祠';   Desc='Living-ironwood shrine cradling an emerald crystal sprout (Beauty 72, natural meditation focus).'; JaDesc='翡翠の芽を祀る静謐な鉄樹の祠。美しさ72＋瞑想焦点（自然）。'; Bty='72'; Val='520'; ExtraComps='<li Class="CompProperties_MeditationFocus"><statDef>MeditationFocusStrength</statDef><focusTypes><li>Natural</li></focusTypes></li>'; ExtraStats='<MeditationFocusStrength>0.24</MeditationFocusStrength>'; Place='' },
        @{ Dn='INH_Arch_ForgeSculpture';   Mat='INH_Mat_ForgeAlloyCore';    En='masterwork gear sculpture';  Ja='炉の巨匠歯車彫刻';   Desc='Interlocking brass-and-steel gear monument linking to smithies and machining tables (+8% work speed, Beauty 68).'; JaDesc='鍛冶台・工作台に自動リンクし製作速度+8%を付与する炉の巨匠歯車彫刻（美しさ68）。'; Bty='68'; Val='540'; ExtraComps='<li Class="CompProperties_Facility"><statOffsets><WorkTableWorkSpeedFactor>0.08</WorkTableWorkSpeedFactor></statOffsets><maxSimultaneous>1</maxSimultaneous></li>'; ExtraStats=''; Place='<placeWorkers><li>PlaceWorker_ShowFacilitiesConnections</li></placeWorkers>' },
        @{ Dn='INH_Arch_WhitecrownThrone'; Mat='INH_Mat_WhitecrownIvory';   En='beastlord horn throne';      Ja='白冠の獣王角玉座';   Desc='Majestic ivory-horn and crimson-velvet throne radiating prestige (Beauty 85, dignified meditation focus).'; JaDesc='大角と深紅のビロードが映える白冠の荘厳な玉座。美しさ85＋威厳瞑想焦点。'; Bty='85'; Val='620'; ExtraComps='<li Class="CompProperties_MeditationFocus"><statDef>MeditationFocusStrength</statDef><focusTypes><li>Dignified</li></focusTypes></li>'; ExtraStats='<MeditationFocusStrength>0.26</MeditationFocusStrength>'; Place='' },
        @{ Dn='INH_Arch_TideringFountain'; Mat='INH_Mat_TideringPearl';     En='tide-coral fountain shrine'; Ja='潮環の珊瑚泉壇';     Desc='Sculpted pearl-stone fountain bubbling luminous turquoise water (Beauty 80, gentle glow).'; JaDesc='澄んだ青緑の湧水と淡い光が空間を彩る潮環の噴水壇（美しさ80）。'; Bty='80'; Val='560'; ExtraComps='<li Class="CompProperties_Glower"><glowRadius>8</glowRadius><glowColor>(130,235,245,0)</glowColor></li>'; ExtraStats=''; Place='' },
        @{ Dn='INH_Arch_SkymarkOrrery';    Mat='INH_Mat_SkymarkGyro';       En='brass astrolabe orrery';     Ja='空標の真鍮天球儀';   Desc='Precision brass celestial astrolabe linking to Hi-Tech Research Benches (+10% research speed, Beauty 75).'; JaDesc='ハイテク研究台に自動リンクし研究速度+10%を付与する空標の真鍮天球儀（美しさ75）。'; Bty='75'; Val='580'; ExtraComps='<li Class="CompProperties_Facility"><statOffsets><ResearchSpeedFactor>0.10</ResearchSpeedFactor></statOffsets><maxSimultaneous>1</maxSimultaneous></li>'; ExtraStats=''; Place='<placeWorkers><li>PlaceWorker_ShowFacilitiesConnections</li></placeWorkers>' }
    )
    foreach ($mn in $monuments) {
        [void]$sb.AppendLine(@"
  <ThingDef ParentName="BuildingBase">
    <defName>$($mn.Dn)</defName>
    <label>$($mn.En)</label>
    <description>$($mn.Desc)</description>
    <graphicData>
      <texPath>Inheritance/CultureExpansion/$($mn.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
      <drawSize>(1.65,1.65)</drawSize>
    </graphicData>
    <uiIconPath>Inheritance/CultureExpansion/$($mn.Dn)</uiIconPath>
    <altitudeLayer>Building</altitudeLayer>
    <passability>PassThroughOnly</passability>
    <pathCost>50</pathCost>
    <fillPercent>0.45</fillPercent>
    <rotatable>false</rotatable>
    <minifiedDef>MinifiedThing</minifiedDef>
    <thingCategories><li>BuildingsArt</li></thingCategories>
    <statBases>
      <MaxHitPoints>200</MaxHitPoints>
      <WorkToBuild>2800</WorkToBuild>
      <Mass>18</Mass>
      <Flammability>0.2</Flammability>
      <Beauty>$($mn.Bty)</Beauty>
      <MarketValue>$($mn.Val)</MarketValue>
      $($mn.ExtraStats)
    </statBases>
    <costList><$($mn.Mat)>2</$($mn.Mat)><INH_Swarm_BroodCore>1</INH_Swarm_BroodCore><Steel>40</Steel></costList>
    <designationCategory>Misc</designationCategory>
    <comps>$($mn.ExtraComps)</comps>
    $($mn.Place)
  </ThingDef>
"@)
        Add-Ja $mn.Dn $mn.Ja $mn.JaDesc
        $wiredItems++
    }

    [void]$sb.AppendLine('</Defs>')
    [void]$jaTd.AppendLine('</LanguageData>')
    [void]$jaHd.AppendLine('</LanguageData>')
    [void]$jaTh.AppendLine('</LanguageData>')

    [IO.File]::WriteAllText((Join-Path $coreDefsDir "CultureExpansion_72.xml"), $sb.ToString(), $utf8NoBom)
    [IO.File]::WriteAllText((Join-Path $coreJaTdDir "INH_CultureExpansion72_JA.xml"), $jaTd.ToString(), $utf8NoBom)
    [IO.File]::WriteAllText((Join-Path $coreJaHdDir "INH_CultureExpansion72_Hediffs_JA.xml"), $jaHd.ToString(), $utf8NoBom)
    [IO.File]::WriteAllText((Join-Path $coreJaThDir "INH_CultureExpansion72_Thoughts_JA.xml"), $jaTh.ToString(), $utf8NoBom)

    # Facility link patch for Skymark Orrery (+10% Research) & Forge Sculpture (+8% Craft)
    $facPatch = @'
<?xml version="1.0" encoding="utf-8"?>
<Patch>
  <Operation Class="PatchOperationAdd">
    <xpath>Defs/ThingDef[defName="HiTechResearchBench"]/comps/li[@Class="CompProperties_AffectedByFacilities"]/linkableFacilities</xpath>
    <value><li>INH_Arch_SkymarkOrrery</li></value>
  </Operation>
  <Operation Class="PatchOperationAdd">
    <xpath>Defs/ThingDef[defName="FueledSmithy" or defName="ElectricSmithy" or defName="TableMachining"]/comps/li[@Class="CompProperties_AffectedByFacilities"]/linkableFacilities</xpath>
    <value><li>INH_Arch_ForgeSculpture</li></value>
  </Operation>
</Patch>
'@
    [IO.File]::WriteAllText((Join-Path $corePatchesDir "CultureFacilityLinks.xml"), $facPatch, $utf8NoBom)
}

# ==============================================================================
# PART 4: Auto-Wire 12 New Tier-1 (Early) & Tier-3 (Endgame Apex) Weapons when Art Exists
# ==============================================================================
$wepTexDir = Join-Path $OutputRoot "Inheritance.Core\Textures\Inheritance\WeaponExpansion"
$wiredExtraWeps = 0
if (Test-Path -LiteralPath (Join-Path $wepTexDir "INH_WepT1_StarmoundSling.png")) {
    $wsb = New-Object System.Text.StringBuilder
    $wJa = New-Object System.Text.StringBuilder
    [void]$wsb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$wsb.AppendLine('<Defs>')
    [void]$wJa.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$wJa.AppendLine('<LanguageData>')

    $t1Weps = @(
        @{ Dn='INH_WepT1_StarmoundSling';    Good='INH_Good_StarmoundTablet';   En='gravel sling-carbine';     Ja='星墓の石礫スリング銃';   Desc='Simple low-cost mechanical sling-rifle for early colony defense.'; JaDesc='還元群素材不要で序盤から量産できる星墓の投石軽銃（単発13・射程24・AP18%）。'; Dmg='13'; Ap='0.18'; Stop='1.2'; Range='24'; Warmup='0.9'; Cd='1.15'; Burst='1'; Sound='Bow_Small'; Color='(215,195,150)' },
        @{ Dn='INH_WepT1_IrontreeShortbow';  Good='INH_Good_IrontreeSap';       En='sapling hunter shortbow';  Ja='鉄樹の若枝短弓';         Desc='Compact nimble forest shortbow crafted cheaply from young ironwood.'; JaDesc='軽量・速射が光る鉄樹の序盤狩猟短弓（単発11・射程23・AP16%）。'; Dmg='11'; Ap='0.16'; Stop='0.8'; Range='23'; Warmup='0.75'; Cd='1.05'; Burst='1'; Sound='Bow_Small'; Color='(145,215,130)' },
        @{ Dn='INH_WepT1_ForgePistol';       Good='INH_Good_ForgeIron';         En='forged single-shot pistol';Ja='炉の単発鍛造ピストル';   Desc='Rugged break-action forged-iron sidearm for close defense.'; JaDesc='頑丈で安価に作れる炉の序盤用単発拳銃（単発12・射程21・AP18%）。'; Dmg='12'; Ap='0.18'; Stop='1.0'; Range='21'; Warmup='0.55'; Cd='1.05'; Burst='1'; Sound='Shot_Autopistol'; Color='(245,180,120)' },
        @{ Dn='INH_WepT1_WhitecrownCarbine'; Good='INH_Good_WhitecrownTextile'; En='snow hunting carbine';     Ja='白冠の雪原狩猟カービン'; Desc='Plain bolt-action frontier carbine reliable in harsh winters.'; JaDesc='素直な弾道で序盤から扱いやすい白冠の軽量猟銃（単発15・射程29・AP22%）。'; Dmg='15'; Ap='0.22'; Stop='1.1'; Range='29'; Warmup='1.25'; Cd='1.30'; Burst='1'; Sound='Shot_BoltActionRifle'; Color='(225,235,245)' },
        @{ Dn='INH_WepT1_TideringHarpoon';   Good='INH_Good_TideringMembrane';  En='hand-thrown coastal harpoon';Ja='潮環の手投げ漁銛';     Desc='Lightweight barbed throwing harpoon for swift coastal skirmishes.'; JaDesc='序盤から軽快に投げられる潮環の軽量漁銛（単発14・射程21・AP20%）。'; Dmg='14'; Ap='0.20'; Stop='1.3'; Range='21'; Warmup='0.85'; Cd='1.20'; Burst='1'; Sound='Interact_BeatFire'; Color='(140,220,225)' },
        @{ Dn='INH_WepT1_SkymarkCarbine';    Good='INH_Good_SkymarkFrameGood';  En='light signal carbine';     Ja='空標の軽信号単発銃';     Desc='Ultralight scout single-shot carbine with crisp iron sights.'; JaDesc='軽量で素早く構えられる空標の入門偵察銃（単発13・射程27・AP20%）。'; Dmg='13'; Ap='0.20'; Stop='0.9'; Range='27'; Warmup='0.90'; Cd='1.15'; Burst='1'; Sound='Shot_BoltActionRifle'; Color='(195,235,245)' }
    )
    foreach ($w in $t1Weps) {
        $pDn = "INH_Proj_$($w.Dn)"
        [void]$wsb.AppendLine(@"
  <ThingDef ParentName="BaseBullet">
    <defName>$pDn</defName>
    <label>$($w.En) shot</label>
    <graphicData><texPath>Things/Projectile/Bullet_Small</texPath><graphicClass>Graphic_Single</graphicClass><color>$($w.Color)</color></graphicData>
    <projectile><damageDef>Bullet</damageDef><damageAmountBase>$($w.Dmg)</damageAmountBase><armorPenetrationBase>$($w.Ap)</armorPenetrationBase><stoppingPower>$($w.Stop)</stoppingPower><speed>62</speed></projectile>
  </ThingDef>
  <ThingDef ParentName="BaseHumanMakeableGun">
    <defName>$($w.Dn)</defName>
    <label>$($w.En)</label>
    <description>$($w.Desc)</description>
    <graphicData><texPath>Inheritance/WeaponExpansion/$($w.Dn)</texPath><graphicClass>Graphic_Single</graphicClass></graphicData>
    <statBases>
      <WorkToMake>6500</WorkToMake><Mass>2.2</Mass>
      <AccuracyTouch>0.72</AccuracyTouch><AccuracyShort>0.76</AccuracyShort><AccuracyMedium>0.70</AccuracyMedium><AccuracyLong>0.58</AccuracyLong>
      <RangedWeapon_Cooldown>$($w.Cd)</RangedWeapon_Cooldown><MarketValue>140</MarketValue>
    </statBases>
    <costList><$($w.Good)>2</$($w.Good)><Steel>25</Steel></costList>
    <recipeMaker><recipeUsers><li>CraftingSpot</li><li>FueledSmithy</li><li>ElectricSmithy</li><li>TableMachining</li></recipeUsers></recipeMaker>
    <verbs>
      <li>
        <verbClass>Verb_Shoot</verbClass><hasStandardCommand>true</hasStandardCommand>
        <defaultProjectile>$pDn</defaultProjectile><warmupTime>$($w.Warmup)</warmupTime><range>$($w.Range)</range>
        <burstShotCount>$($w.Burst)</burstShotCount><soundCast>$($w.Sound)</soundCast><muzzleFlashScale>6</muzzleFlashScale>
      </li>
    </verbs>
    <tools><li><label>stock</label><capacities><li>Blunt</li></capacities><power>8</power><cooldownTime>2</cooldownTime></li></tools>
  </ThingDef>
"@)
        [void]$wJa.AppendLine("  <$($w.Dn).label>$($w.Ja)</$($w.Dn).label>")
        [void]$wJa.AppendLine("  <$($w.Dn).description>$($w.JaDesc)</$($w.Dn).description>")
        $wiredExtraWeps++
    }

    $t3Weps = @(
        @{ Dn='INH_WepT3_StarmoundLauncher';  Mat='INH_Mat_StarmoundCore';     En='starquake resonance launcher'; Ja='星墓の星震共鳴ランチャー'; Desc='Apex anti-armor resonance cannon exceeding charge rifles (34x2, AP 55%, Range 34).'; JaDesc='還元群結晶核を組み込んだ星墓の決戦重砲。チャージライフル超え（34×2連・AP55%・射程34・強阻止力）。'; Dmg='34'; Ap='0.55'; Stop='3.0'; Range='34'; Warmup='1.20'; Cd='1.95'; Burst='2'; Sound='Shot_ChargeRifle'; Color='(255,220,120)' },
        @{ Dn='INH_WepT3_IrontreePulseBow';   Mat='INH_Mat_IrontreeHeartwood'; En='emerald crystal pulse-bow';    Ja='鉄樹の翠晶生体パルス弓';   Desc='Apex bio-mineral compound bow firing 3-round piercing crystal arrows (19x3, AP 50%, Range 33).'; JaDesc='生体結晶を融合した鉄樹の決戦パルス弓（19×3連・AP50%・射程33・高回転）。'; Dmg='19'; Ap='0.50'; Stop='1.5'; Range='33'; Warmup='0.85'; Cd='1.55'; Burst='3'; Sound='Shot_ChargeRifle'; Color='(120,255,190)' },
        @{ Dn='INH_WepT3_ForgePlasmaMG';      Mat='INH_Mat_ForgeAlloyCore';    En='crucible plasma heavy MG';     Ja='炉の坩堝プラズマ重機関銃'; Desc='Apex rotary plasma heavy MG unleashing devastating 5-round armor-melting bursts (14x5, AP 48%, Range 28).'; JaDesc='超高熱プラズマ弾を5連射する炉の決戦重機関銃（14×5連・AP48%・射程28）。'; Dmg='14'; Ap='0.48'; Stop='1.6'; Range='28'; Warmup='1.05'; Cd='1.85'; Burst='5'; Sound='Shot_ChargeRifle'; Color='(255,165,90)' },
        @{ Dn='INH_WepT3_WhitecrownRailRifle';Mat='INH_Mat_WhitecrownIvory';   En='silver piercing rail-rifle';   Ja='白冠の白銀貫通レールライフル'; Desc='Apex electromagnetic railgun piercing even Hardened Shell armor from extreme range (52x1, AP 62%, Range 44).'; JaDesc='硬化殻体の重装甲すら一撃で貫く白冠の決戦レール砲（単発52・AP62%・射程44）。'; Dmg='52'; Ap='0.62'; Stop='2.5'; Range='44'; Warmup='1.45'; Cd='1.70'; Burst='1'; Sound='Shot_ChargeRifle'; Color='(165,240,255)' },
        @{ Dn='INH_WepT3_TideringHydroCannon';Mat='INH_Mat_TideringPearl';     En='abyssal hydro-cutter cannon';  Ja='潮環の深海超高圧カッター砲'; Desc='Apex hydro-plasma cutter firing 3-round armor-shearing jets (20x3, AP 55%, Range 30).'; JaDesc='超高圧水刃プラズマで重甲を切り裂く潮環の決戦砲（20×3連・AP55%・射程30）。'; Dmg='20'; Ap='0.55'; Stop='2.2'; Range='30'; Warmup='0.90'; Cd='1.65'; Burst='3'; Sound='Shot_ChargeRifle'; Color='(110,248,245)' },
        @{ Dn='INH_WepT3_SkymarkBeamRifle';   Mat='INH_Mat_SkymarkGyro';       En='astrolabe optical beam rifle'; Ja='空標の天球光学ビームライフル'; Desc='Apex precision collimator laser rifle with blazing warmup and 3-round pinpoint beams (19x3, AP 52%, Range 36).'; JaDesc='精密光学照準と極短構えで狙い撃つ空標の決戦ビーム銃（19×3連・AP52%・射程36）。'; Dmg='19'; Ap='0.52'; Stop='1.4'; Range='36'; Warmup='0.65'; Cd='1.65'; Burst='3'; Sound='Shot_ChargeRifle'; Color='(170,250,255)' }
    )
    foreach ($w in $t3Weps) {
        $pDn = "INH_Proj_$($w.Dn)"
        [void]$wsb.AppendLine(@"
  <ThingDef ParentName="BaseBullet">
    <defName>$pDn</defName>
    <label>$($w.En) beam</label>
    <graphicData><texPath>Inheritance/SwarmVfx/INH_Proj_MineralShard</texPath><graphicClass>Graphic_Single</graphicClass><shaderType>MoteGlow</shaderType><drawSize>1.35</drawSize><color>$($w.Color)</color></graphicData>
    <projectile><damageDef>Bullet</damageDef><damageAmountBase>$($w.Dmg)</damageAmountBase><armorPenetrationBase>$($w.Ap)</armorPenetrationBase><stoppingPower>$($w.Stop)</stoppingPower><speed>92</speed></projectile>
  </ThingDef>
  <ThingDef ParentName="BaseHumanMakeableGun">
    <defName>$($w.Dn)</defName>
    <label>$($w.En)</label>
    <description>$($w.Desc)</description>
    <techLevel>Spacer</techLevel>
    <graphicData><texPath>Inheritance/WeaponExpansion/$($w.Dn)</texPath><graphicClass>Graphic_Single</graphicClass></graphicData>
    <statBases>
      <WorkToMake>42000</WorkToMake><Mass>3.8</Mass>
      <AccuracyTouch>0.78</AccuracyTouch><AccuracyShort>0.88</AccuracyShort><AccuracyMedium>0.90</AccuracyMedium><AccuracyLong>0.86</AccuracyLong>
      <RangedWeapon_Cooldown>$($w.Cd)</RangedWeapon_Cooldown><MarketValue>1150</MarketValue>
    </statBases>
    <costList><$($w.Mat)>2</$($w.Mat)><INH_Swarm_RefinedAlloy>6</INH_Swarm_RefinedAlloy><INH_Swarm_ResonanceCore>1</INH_Swarm_ResonanceCore><Plasteel>45</Plasteel><ComponentSpacer>2</ComponentSpacer></costList>
    <recipeMaker><skillRequirements><Crafting>8</Crafting></skillRequirements><recipeUsers><li>FabricationBench</li><li>TableMachining</li></recipeUsers></recipeMaker>
    <verbs>
      <li>
        <verbClass>Verb_Shoot</verbClass><hasStandardCommand>true</hasStandardCommand>
        <defaultProjectile>$pDn</defaultProjectile><warmupTime>$($w.Warmup)</warmupTime><range>$($w.Range)</range>
        <burstShotCount>$($w.Burst)</burstShotCount><ticksBetweenBurstShots>7</ticksBetweenBurstShots>
        <soundCast>$($w.Sound)</soundCast><soundCastTail>GunTail_Heavy</soundCastTail><muzzleFlashScale>12</muzzleFlashScale>
      </li>
    </verbs>
    <tools><li><label>barrel</label><capacities><li>Blunt</li></capacities><power>12</power><cooldownTime>2</cooldownTime></li></tools>
  </ThingDef>
"@)
        [void]$wJa.AppendLine("  <$($w.Dn).label>$($w.Ja)</$($w.Dn).label>")
        [void]$wJa.AppendLine("  <$($w.Dn).description>$($w.JaDesc)</$($w.Dn).description>")
        $wiredExtraWeps++
    }

    [void]$wsb.AppendLine('</Defs>')
    [void]$wJa.AppendLine('</LanguageData>')
    [IO.File]::WriteAllText((Join-Path $coreDefsDir "WeaponsExpansion_12.xml"), $wsb.ToString(), $utf8NoBom)
    [IO.File]::WriteAllText((Join-Path $coreJaTdDir "INH_WeaponsExpansion12_JA.xml"), $wJa.ToString(), $utf8NoBom)
}

# ==============================================================================
# PART 5: Wire 18 Brand-New Armors (6 Daily OnSkin Tunics + 6 Apex Power Armors + 6 Apex Helmets)
# ==============================================================================
$armorIconDir = Join-Path $OutputRoot "Inheritance.Core\Textures\Inheritance\ArmorExpansion"
$wiredArmors18 = 0
if (Test-Path -LiteralPath (Join-Path $armorIconDir "INH_AppDaily_Starmound.png")) {
    $asb = New-Object System.Text.StringBuilder
    $aJa = New-Object System.Text.StringBuilder
    [void]$asb.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$asb.AppendLine('<Defs>')
    [void]$aJa.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$aJa.AppendLine('<LanguageData>')

    # 5A. 6 Daily Tunics (OnSkin, layerable under coats/armors, early craftable!)
    $dailyList = @(
        @{ Dn='INH_AppDaily_Starmound';  Proc='INH_Proc_StargrainFlour'; En='starmound basalt tunic';    Ja='星墓の玄武作業チュニック'; Desc='Practical charcoal-and-gold inner tunic worn under coats or armor. Mining and Construction +5%.'; JaDesc='コートや鎧の下に着込める星墓の普段着。採掘・建築速度+5%・軽防御。'; Cold='8'; Heat='8'; Off='<MiningSpeed>0.05</MiningSpeed><ConstructionSpeed>0.05</ConstructionSpeed>' },
        @{ Dn='INH_AppDaily_Irontree';   Proc='INH_Proc_EmeraldSyrup';   En='irontree leaf-weave shirt'; Ja='鉄樹の葉織りシャツ';       Desc='Breathable woodland inner shirt worn under coats or armor. Plant Work and Medical Tend +5%.'; JaDesc='コートや鎧の下に着込める鉄樹の普段着。栽培・治療速度+5%・軽防御。'; Cold='8'; Heat='10'; Off='<PlantWorkSpeed>0.05</PlantWorkSpeed><MedicalTendSpeed>0.05</MedicalTendSpeed>' },
        @{ Dn='INH_AppDaily_Forge';      Proc='INH_Proc_EmberSpice';     En='forge heatproof workshirt'; Ja='炉の耐熱作業シャツ';       Desc='Sturdy riveted canvas forge inner shirt. General Labor +6% and heat comfort.'; JaDesc='コートや鎧の下に着込める炉の作業シャツ。製作作業速度+6%・耐暑+12℃。'; Cold='6'; Heat='12'; Off='<GeneralLaborSpeed>0.06</GeneralLaborSpeed>' },
        @{ Dn='INH_AppDaily_Whitecrown'; Proc='INH_Proc_FrostExtract';   En='whitecrown winter tunic';   Ja='白冠の冬羊毛チュニック';   Desc='Warm knitted snow-white inner tunic with crimson trim. Social +6% and cold insulation.'; JaDesc='コートや鎧の下に着込める白冠の冬服。社交力+6%・耐寒-14℃。'; Cold='14'; Heat='4'; Off='<SocialImpact>0.06</SocialImpact>' },
        @{ Dn='INH_AppDaily_Tidering';   Proc='INH_Proc_KelpFiber';      En='tidering mariner shirt';    Ja='潮環の海員シャツ';         Desc='Crisp sea-teal mariner inner shirt for swift movement. Move Speed +0.12.'; JaDesc='コートや鎧の下に着込める潮環の普段着。移動速度+0.12・耐暑+10℃。'; Cold='6'; Heat='10'; Off='<MoveSpeed>0.12</MoveSpeed>' },
        @{ Dn='INH_AppDaily_Skymark';    Proc='INH_Proc_WindEssence';    En='skymark flight undersuit';  Ja='空標の軽量飛行インナー';   Desc='Sleek fitted aviator inner suit. Research Speed +6% and Move Speed +0.08.'; JaDesc='コートや鎧の下に着込める空標の軽量インナー。研究速度+6%・移動+0.08。'; Cold='9'; Heat='9'; Off='<ResearchSpeed>0.06</ResearchSpeed><MoveSpeed>0.08</MoveSpeed>' }
    )
    foreach ($dl in $dailyList) {
        [void]$asb.AppendLine(@"
  <ThingDef ParentName="ApparelMakeableBase">
    <defName>$($dl.Dn)</defName>
    <label>$($dl.En)</label>
    <description>$($dl.Desc)</description>
    <graphicData>
      <texPath>Inheritance/ArmorExpansion/$($dl.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <MaxHitPoints>140</MaxHitPoints>
      <WorkToMake>2200</WorkToMake>
      <Mass>0.4</Mass>
      <ArmorRating_Sharp>0.18</ArmorRating_Sharp>
      <ArmorRating_Blunt>0.12</ArmorRating_Blunt>
      <ArmorRating_Heat>0.15</ArmorRating_Heat>
      <Insulation_Cold>$($dl.Cold)</Insulation_Cold>
      <Insulation_Heat>$($dl.Heat)</Insulation_Heat>
      <EquipDelay>1.2</EquipDelay>
      <MarketValue>120</MarketValue>
    </statBases>
    <equippedStatOffsets>$($dl.Off)</equippedStatOffsets>
    <costList><Cloth>40</Cloth><$($dl.Proc)>2</$($dl.Proc)></costList>
    <apparel>
      <bodyPartGroups><li>Torso</li><li>Neck</li><li>Shoulders</li><li>Arms</li></bodyPartGroups>
      <wornGraphicPath>Inheritance/WornApparel/$($dl.Dn)/$($dl.Dn)</wornGraphicPath>
      <layers><li>OnSkin</li></layers>
      <tags><li>IndustrialBasic</li></tags>
      <developmentalStageFilter>Child, Adult</developmentalStageFilter>
    </apparel>
    <thingCategories><li>ApparelMisc</li></thingCategories>
    <recipeMaker>
      <recipeUsers><li>HandTailoringBench</li><li>ElectricTailoringBench</li><li>CraftingSpot</li></recipeUsers>
    </recipeMaker>
  </ThingDef>
"@)
        [void]$aJa.AppendLine("  <$($dl.Dn).label>$($dl.Ja)</$($dl.Dn).label>")
        [void]$aJa.AppendLine("  <$($dl.Dn).description>$($dl.JaDesc)</$($dl.Dn).description>")
        $wiredArmors18++
    }

    # 5B. 6 Endgame Apex Power Armors (Middle + Shell, Marine to Cataphract Tier!)
    $apexArmors = @(
        @{ Dn='INH_AppApexArmor_Starmound';  Mat='INH_Mat_StarmoundCore';     En='starmound starquake power-armor'; Ja='星墓の星震重装アーマー';   Desc='Heavy basalt-and-crystal endgame power armor rivaling cataphract suits (Sharp 120%, Blunt 56%).'; JaDesc='カタフラクト級に匹敵する星墓の終盤重装パワーアーマー（斬120%・打56%・熱70%・移動-0.35）。'; Sharp='1.20'; Blunt='0.56'; Heat='0.70'; Cold='36'; HIns='22'; Off='<MoveSpeed>-0.35</MoveSpeed><MentalBreakThreshold>-0.06</MentalBreakThreshold>' },
        @{ Dn='INH_AppApexArmor_Irontree';   Mat='INH_Mat_IrontreeHeartwood'; En='irontree emerald bio-armor';      Ja='鉄樹の翠晶生体アーマー';   Desc='Living-ironwood and crystal symbiotic power armor granting immunity and toxic resistance (Sharp 114%, Blunt 52%).'; JaDesc='高い防御と免疫・耐毒を兼ね備える鉄樹の終盤生体アーマー（斬114%・打52%・移動-0.18・毒耐性50%）。'; Sharp='1.14'; Blunt='0.52'; Heat='0.60'; Cold='34'; HIns='24'; Off='<MoveSpeed>-0.18</MoveSpeed><ToxicResistance>0.50</ToxicResistance><ImmunityGainSpeed>0.12</ImmunityGainSpeed>' },
        @{ Dn='INH_AppApexArmor_Forge';      Mat='INH_Mat_ForgeAlloyCore';    En='forge crucible cataphract armor'; Ja='炉の坩堝カタフラクト鎧';   Desc='Ultra-heavy blackened-steel fortress armor with superior heat protection (Sharp 120%, Blunt 56%, Heat 85%).'; JaDesc='超高耐熱と最高水準の重装甲を誇る炉のカタフラクト鎧（斬120%・打56%・熱85%・移動-0.35）。'; Sharp='1.20'; Blunt='0.56'; Heat='0.85'; Cold='32'; HIns='42'; Off='<MoveSpeed>-0.35</MoveSpeed><WorkSpeedGlobal>0.08</WorkSpeedGlobal>' },
        @{ Dn='INH_AppApexArmor_Whitecrown'; Mat='INH_Mat_WhitecrownIvory';   En='whitecrown sovereign power-armor';Ja='白冠の白銀王装アーマー';   Desc='Regal winter battle power armor with extreme -55C cold insulation and melee boost (Sharp 114%, Blunt 52%).'; JaDesc='極寒-55℃耐性と近接強化を備えた白冠の王装パワーアーマー（斬114%・打52%・近接命中+3・移動-0.18）。'; Sharp='1.14'; Blunt='0.52'; Heat='0.60'; Cold='55'; HIns='16'; Off='<MoveSpeed>-0.18</MoveSpeed><MeleeHitChance>3.0</MeleeHitChance><SocialImpact>0.15</SocialImpact>' },
        @{ Dn='INH_AppApexArmor_Tidering';   Mat='INH_Mat_TideringPearl';     En='tidering abyssal pressure-armor'; Ja='潮環の深海耐圧アーマー';   Desc='Zero-penalty hydrodynamic power armor engineered for rapid combat mobility (Sharp 108%, Blunt 48%, Move +0.15).'; JaDesc='移動ペナルティなし（むしろ+0.15加速！）の潮環機動パワーアーマー（斬108%・打48%・熱62%）。'; Sharp='1.08'; Blunt='0.48'; Heat='0.62'; Cold='34'; HIns='30'; Off='<MoveSpeed>0.15</MoveSpeed><CarryingCapacity>25</CarryingCapacity>' },
        @{ Dn='INH_AppApexArmor_Skymark';    Mat='INH_Mat_SkymarkGyro';       En='skymark astrolabe recon-armor';   Ja='空標の天球機動アーマー';   Desc='Zero-penalty ultralight recon power armor boosting aiming speed and accuracy (Sharp 108%, Blunt 48%).'; JaDesc='移動ペナルティゼロ＆射撃照準強化を備えた空標の機動パワーアーマー（斬108%・打48%・照準-10%）。'; Sharp='1.08'; Blunt='0.48'; Heat='0.60'; Cold='38'; HIns='24'; Off='<AimingDelayFactor>-0.10</AimingDelayFactor><ShootingAccuracyPawn>2.0</ShootingAccuracyPawn>' }
    )
    foreach ($aa in $apexArmors) {
        [void]$asb.AppendLine(@"
  <ThingDef ParentName="ApparelMakeableBase">
    <defName>$($aa.Dn)</defName>
    <label>$($aa.En)</label>
    <description>$($aa.Desc)</description>
    <techLevel>Spacer</techLevel>
    <graphicData>
      <texPath>Inheritance/ArmorExpansion/$($aa.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <MaxHitPoints>460</MaxHitPoints>
      <WorkToMake>58000</WorkToMake>
      <Mass>12</Mass>
      <Flammability>0.0</Flammability>
      <ArmorRating_Sharp>$($aa.Sharp)</ArmorRating_Sharp>
      <ArmorRating_Blunt>$($aa.Blunt)</ArmorRating_Blunt>
      <ArmorRating_Heat>$($aa.Heat)</ArmorRating_Heat>
      <Insulation_Cold>$($aa.Cold)</Insulation_Cold>
      <Insulation_Heat>$($aa.HIns)</Insulation_Heat>
      <EquipDelay>10</EquipDelay>
      <MarketValue>2600</MarketValue>
    </statBases>
    <equippedStatOffsets>$($aa.Off)</equippedStatOffsets>
    <costList><$($aa.Mat)>2</$($aa.Mat)><INH_Swarm_RefinedAlloy>6</INH_Swarm_RefinedAlloy><INH_Swarm_BioMembrane>6</INH_Swarm_BioMembrane><INH_Swarm_ResonanceCore>1</INH_Swarm_ResonanceCore><Plasteel>80</Plasteel><ComponentSpacer>3</ComponentSpacer></costList>
    <apparel>
      <bodyPartGroups><li>Torso</li><li>Neck</li><li>Shoulders</li><li>Arms</li><li>Legs</li></bodyPartGroups>
      <wornGraphicPath>Inheritance/WornApparel/$($aa.Dn)/$($aa.Dn)</wornGraphicPath>
      <layers><li>Middle</li><li>Shell</li></layers>
      <tags><li>SpacerMilitary</li></tags>
      <useDeflectMetalEffect>true</useDeflectMetalEffect>
    </apparel>
    <thingCategories><li>ApparelArmor</li></thingCategories>
    <recipeMaker>
      <skillRequirements><Crafting>8</Crafting></skillRequirements>
      <recipeUsers><li>FabricationBench</li><li>TableMachining</li></recipeUsers>
    </recipeMaker>
  </ThingDef>
"@)
        [void]$aJa.AppendLine("  <$($aa.Dn).label>$($aa.Ja)</$($aa.Dn).label>")
        [void]$aJa.AppendLine("  <$($aa.Dn).description>$($aa.JaDesc)</$($aa.Dn).description>")
        $wiredArmors18++
    }

    # 5C. 6 Endgame Apex Power-Armor Helmets (Overhead, Open-Face + renderSkipFlags=None so faces/hair/horns stay visible!)
    $apexHelms = @(
        @{ Dn='INH_AppApexHelm_Starmound';  Mat='INH_Mat_StarmoundCore';     En='starmound starquake helm';     Ja='星墓の星震重装兜';   Desc='Open-face basalt-and-crystal power helmet (Sharp 108%, Blunt 48%). Research +10% and mental composure.'; JaDesc='顔と髪を隠さない星墓の終盤重装兜（斬108%・打48%・研究+10%・精神安定）。'; Off='<ResearchSpeed>0.10</ResearchSpeed><MentalBreakThreshold>-0.05</MentalBreakThreshold>' },
        @{ Dn='INH_AppApexHelm_Irontree';   Mat='INH_Mat_IrontreeHeartwood'; En='irontree emerald bio-helm';    Ja='鉄樹の翠晶生体兜';   Desc='Open-face symbiotic bio-armor helmet (Sharp 108%, Blunt 48%). Toxic Resistance +50%, Immunity +10%.'; JaDesc='顔と髪を隠さない鉄樹の終盤生体兜（斬108%・打48%・毒耐性50%・免疫+10%）。'; Off='<ToxicResistance>0.50</ToxicResistance><ImmunityGainSpeed>0.10</ImmunityGainSpeed>' },
        @{ Dn='INH_AppApexHelm_Forge';      Mat='INH_Mat_ForgeAlloyCore';    En='forge crucible power-helm';    Ja='炉の坩堝重装ヘルム'; Desc='Open-face blackened-steel industrial power helmet (Sharp 108%, Blunt 48%). Work Speed +8% and heat resistance.'; JaDesc='顔と髪を隠さない炉の終盤重装兜（斬108%・打48%・作業速度+8%・耐熱+14℃）。'; Off='<WorkSpeedGlobal>0.08</WorkSpeedGlobal><ComfyTemperatureMax>14</ComfyTemperatureMax>' },
        @{ Dn='INH_AppApexHelm_Whitecrown'; Mat='INH_Mat_WhitecrownIvory';   En='whitecrown sovereign helm';    Ja='白冠の白銀王冠兜';   Desc='Open-face silver-and-crimson royal power helmet with horn cutouts (Sharp 108%, Blunt 48%). Melee +2.5 and cold comfort.'; JaDesc='角抜き窓つきの白冠終盤王冠兜（斬108%・打48%・近接命中+2.5・耐寒-14℃）。'; Off='<MeleeHitChance>2.5</MeleeHitChance><ComfyTemperatureMin>-14</ComfyTemperatureMin>' },
        @{ Dn='INH_AppApexHelm_Tidering';   Mat='INH_Mat_TideringPearl';     En='tidering abyssal pressure-helm';Ja='潮環の深海耐圧ヘルム'; Desc='Open-face hydrodynamic dive-armor helmet (Sharp 108%, Blunt 48%). Move +0.12 and Aiming -8%.'; JaDesc='顔とヒレ耳を活かした潮環の終盤耐圧兜（斬108%・打48%・移動+0.12・照準-8%）。'; Off='<MoveSpeed>0.12</MoveSpeed><AimingDelayFactor>-0.08</AimingDelayFactor>' },
        @{ Dn='INH_AppApexHelm_Skymark';    Mat='INH_Mat_SkymarkGyro';       En='skymark astrolabe optic-helm'; Ja='空標の天球光学ヘルム'; Desc='Open-face aerospace HUD power helmet (Sharp 108%, Blunt 48%). Shooting Accuracy +3 and Aiming -10%.'; JaDesc='光学HUDを備えた空標の終盤パワー兜（斬108%・打48%・射撃精度+3・照準-10%）。'; Off='<ShootingAccuracyPawn>3.0</ShootingAccuracyPawn><AimingDelayFactor>-0.10</AimingDelayFactor>' }
    )
    foreach ($ah in $apexHelms) {
        [void]$asb.AppendLine(@"
  <ThingDef ParentName="ArmorHelmetMakeableBase">
    <defName>$($ah.Dn)</defName>
    <label>$($ah.En)</label>
    <description>$($ah.Desc)</description>
    <techLevel>Spacer</techLevel>
    <graphicData>
      <texPath>Inheritance/ArmorExpansion/$($ah.Dn)</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <MaxHitPoints>220</MaxHitPoints>
      <WorkToMake>24000</WorkToMake>
      <Mass>1.6</Mass>
      <Flammability>0.0</Flammability>
      <ArmorRating_Sharp>1.08</ArmorRating_Sharp>
      <ArmorRating_Blunt>0.48</ArmorRating_Blunt>
      <ArmorRating_Heat>0.55</ArmorRating_Heat>
      <Insulation_Cold>10</Insulation_Cold>
      <Insulation_Heat>6</Insulation_Heat>
      <EquipDelay>2.0</EquipDelay>
      <MarketValue>950</MarketValue>
    </statBases>
    <equippedStatOffsets>$($ah.Off)</equippedStatOffsets>
    <costList><$($ah.Mat)>1</$($ah.Mat)><INH_Swarm_RefinedAlloy>3</INH_Swarm_RefinedAlloy><INH_Swarm_CrystalShard>4</INH_Swarm_CrystalShard><Plasteel>35</Plasteel><ComponentSpacer>1</ComponentSpacer></costList>
    <apparel>
      <bodyPartGroups><li>FullHead</li></bodyPartGroups>
      <wornGraphicPath>Inheritance/WornApparel/$($ah.Dn)/$($ah.Dn)</wornGraphicPath>
      <layers><li>Overhead</li></layers>
      <tags><li>SpacerMilitary</li></tags>
      <renderSkipFlags><li>None</li></renderSkipFlags>
      <useDeflectMetalEffect>true</useDeflectMetalEffect>
    </apparel>
    <thingCategories><li>ApparelArmor</li></thingCategories>
    <recipeMaker>
      <skillRequirements><Crafting>8</Crafting></skillRequirements>
      <recipeUsers><li>FabricationBench</li><li>TableMachining</li></recipeUsers>
    </recipeMaker>
  </ThingDef>
"@)
        [void]$aJa.AppendLine("  <$($ah.Dn).label>$($ah.Ja)</$($ah.Dn).label>")
        [void]$aJa.AppendLine("  <$($ah.Dn).description>$($ah.JaDesc)</$($ah.Dn).description>")
        $wiredArmors18++
    }

    [void]$asb.AppendLine('</Defs>')
    [void]$aJa.AppendLine('</LanguageData>')
    [IO.File]::WriteAllText((Join-Path $coreDefsDir "ArmorExpansion_18.xml"), $asb.ToString(), $utf8NoBom)
    [IO.File]::WriteAllText((Join-Path $coreJaTdDir "INH_ArmorExpansion18_JA.xml"), $aJa.ToString(), $utf8NoBom)
}

Write-Host "[4i/5] Wired $addedHeads Faces (total 36), $wiredMatDefs SwarmDrops/Crops/Proc + 12 Good recipes, $wiredItems balanced A-F Cultural items (+SwarmRegenKit), $wiredExtraWeps Tier1/Tier3 weapons, and $wiredArmors18 new Armors."
