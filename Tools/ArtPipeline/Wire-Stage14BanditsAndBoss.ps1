param(
    [Parameter(Mandatory=$true)][string]$CoreDir,
    [Parameter(Mandatory=$true)][string]$WorldDir
)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Write-XmlFile([string]$relative, [string]$content) {
    $path = Join-Path $WorldDir $relative
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path)) | Out-Null
    [IO.File]::WriteAllText($path, $content, $utf8)
}

$texture = 'Inheritance/Swarm/INH_Swarm_GreatReductionBed'
$size = '(3.6, 3.6)'
if (Test-Path -LiteralPath (Join-Path $CoreDir 'Textures\Inheritance\Swarm\INH_Swarm_Overmind_south.png') -PathType Leaf) {
    $texture = 'Inheritance/Swarm/INH_Swarm_Overmind'
    $size = '(3.8, 3.8)'
}

$heartTex = 'Inheritance/MaterialExpansion/INH_Swarm_BroodCore'
if (Test-Path -LiteralPath (Join-Path $CoreDir 'Textures\Inheritance\OvermindRelics\INH_Swarm_OvermindHeart.png') -PathType Leaf) {
    $heartTex = 'Inheritance/OvermindRelics/INH_Swarm_OvermindHeart'
}
$wepTex = 'Inheritance/WeaponExpansion/INH_WepT3_SkymarkBeamRifle'
if (Test-Path -LiteralPath (Join-Path $CoreDir 'Textures\Inheritance\OvermindRelics\INH_Wep_OvermindApexCannon.png') -PathType Leaf) {
    $wepTex = 'Inheritance/OvermindRelics/INH_Wep_OvermindApexCannon'
}
$meleeTex = 'Inheritance/CultureExpansion/INH_Wep_StarmoundBlade'
if (Test-Path -LiteralPath (Join-Path $CoreDir 'Textures\Inheritance\OvermindRelics\INH_Wep_OvermindApexBlade.png') -PathType Leaf) {
    $meleeTex = 'Inheritance/OvermindRelics/INH_Wep_OvermindApexBlade'
}
$projTex = 'Inheritance/SwarmVfx/INH_Proj_ResonancePulse'
if (Test-Path -LiteralPath (Join-Path $CoreDir 'Textures\Inheritance\OvermindRelics\INH_Proj_OvermindApexBeam.png') -PathType Leaf) {
    $projTex = 'Inheritance/OvermindRelics/INH_Proj_OvermindApexBeam'
}
$armorIconTex = 'Inheritance/ArmorExpansion/INH_AppApexArmor_Starmound'
$armorWornTex = 'Inheritance/WornApparel/INH_AppApexArmor_Starmound/INH_AppApexArmor_Starmound'
if (Test-Path -LiteralPath (Join-Path $CoreDir 'Textures\Inheritance\OvermindRelics\INH_App_OvermindApexAegis.png') -PathType Leaf) {
    $armorIconTex = 'Inheritance/OvermindRelics/INH_App_OvermindApexAegis'
}
if (Test-Path -LiteralPath (Join-Path $CoreDir 'Textures\Inheritance\WornApparel\INH_App_OvermindApexAegis\INH_App_OvermindApexAegis_Male_south.png') -PathType Leaf) {
    $armorWornTex = 'Inheritance/WornApparel/INH_App_OvermindApexAegis/INH_App_OvermindApexAegis'
}

$defs = @'
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <FactionDef ParentName="OutlanderFactionBase">
    <defName>INH_Faction_MixedBandits</defName>
    <label>mixed-species raiders</label>
    <description>Stateless multi-species bandit clans who roam frontier roads without fixed settlements, raiding colonies and caravans across the Inheritance Sphere.</description>
    <pawnSingular>raider</pawnSingular>
    <pawnsPlural>raiders</pawnsPlural>
    <leaderTitle>warlord</leaderTitle>
    <fixedLeaderKinds>
      <li>INH_Bandit_Boss</li>
    </fixedLeaderKinds>
    <settlementGenerationWeight>0</settlementGenerationWeight>
    <requiredCountAtGameStart>1</requiredCountAtGameStart>
    <maxCountAtGameStart>1</maxCountAtGameStart>
    <maxConfigurableAtWorldCreation>1</maxConfigurableAtWorldCreation>
    <permanentEnemy>true</permanentEnemy>
    <naturalEnemy>true</naturalEnemy>
    <hidden>false</hidden>
    <canSiege>true</canSiege>
    <canStageAttacks>true</canStageAttacks>
    <autoFlee>true</autoFlee>
    <techLevel>Industrial</techLevel>
    <humanlikeFaction>true</humanlikeFaction>
    <factionIconPath>World/WorldObjects/Expanding/PirateOutpost</factionIconPath>
    <settlementNameMaker>NamerSettlementOutlander</settlementNameMaker>
    <raidLootMaker>PirateRaidLootMaker</raidLootMaker>
    <colorSpectrum>
      <li>(0.52, 0.28, 0.22)</li>
    </colorSpectrum>
    <xenotypeSet Inherit="False" MayRequire="Ludeon.RimWorld.Biotech">
      <xenotypeChances>
        <INH_Xeno_Starmound MayRequire="Ludeon.RimWorld.Biotech">0.16</INH_Xeno_Starmound>
        <INH_Xeno_Irontree MayRequire="Ludeon.RimWorld.Biotech">0.17</INH_Xeno_Irontree>
        <INH_Xeno_Forge MayRequire="Ludeon.RimWorld.Biotech">0.17</INH_Xeno_Forge>
        <INH_Xeno_Whitecrown MayRequire="Ludeon.RimWorld.Biotech">0.16</INH_Xeno_Whitecrown>
        <INH_Xeno_Tidering MayRequire="Ludeon.RimWorld.Biotech">0.17</INH_Xeno_Tidering>
        <INH_Xeno_Skymark MayRequire="Ludeon.RimWorld.Biotech">0.17</INH_Xeno_Skymark>
      </xenotypeChances>
    </xenotypeSet>
    <pawnGroupMakers Inherit="False">
      <li>
        <kindDef>Combat</kindDef>
        <commonality>100</commonality>
        <options>
          <INH_Bandit_Raider>10</INH_Bandit_Raider>
          <INH_Bandit_Gunner>10</INH_Bandit_Gunner>
          <INH_Bandit_Heavy>5</INH_Bandit_Heavy>
          <INH_Bandit_Boss>1.5</INH_Bandit_Boss>
        </options>
      </li>
      <li>
        <kindDef>Peaceful</kindDef>
        <options>
          <INH_Bandit_Raider>10</INH_Bandit_Raider>
          <INH_Bandit_Gunner>6</INH_Bandit_Gunner>
        </options>
      </li>
    </pawnGroupMakers>
  </FactionDef>

  <PawnKindDef ParentName="PirateBase">
    <defName>INH_Bandit_Raider</defName>
    <label>mixed raider</label>
    <defaultFactionDef>INH_Faction_MixedBandits</defaultFactionDef>
    <combatPower>50</combatPower>
    <gearHealthRange>0.5~1.2</gearHealthRange>
    <itemQuality>Normal</itemQuality>
    <apparelMoney>260~520</apparelMoney>
    <apparelAllowHeadgearChance>0.35</apparelAllowHeadgearChance>
    <apparelTags>
      <li>IndustrialBasic</li>
    </apparelTags>
    <weaponMoney>180~340</weaponMoney>
    <weaponTags>
      <li>SimpleGun</li>
      <li>MedievalMeleeBasic</li>
    </weaponTags>
    <initialWillRange>1~3</initialWillRange>
    <initialResistanceRange>10~18</initialResistanceRange>
  </PawnKindDef>

  <PawnKindDef ParentName="PirateBase">
    <defName>INH_Bandit_Gunner</defName>
    <label>mixed gunner</label>
    <defaultFactionDef>INH_Faction_MixedBandits</defaultFactionDef>
    <combatPower>85</combatPower>
    <gearHealthRange>0.6~1.3</gearHealthRange>
    <itemQuality>Normal</itemQuality>
    <apparelMoney>450~850</apparelMoney>
    <apparelAllowHeadgearChance>0.5</apparelAllowHeadgearChance>
    <apparelTags>
      <li>IndustrialBasic</li>
      <li>IndustrialMilitaryBasic</li>
    </apparelTags>
    <weaponMoney>320~620</weaponMoney>
    <weaponTags>
      <li>Gun</li>
    </weaponTags>
    <initialWillRange>2~4</initialWillRange>
    <initialResistanceRange>14~22</initialResistanceRange>
  </PawnKindDef>

  <PawnKindDef ParentName="PirateBase">
    <defName>INH_Bandit_Heavy</defName>
    <label>mixed heavy</label>
    <defaultFactionDef>INH_Faction_MixedBandits</defaultFactionDef>
    <combatPower>135</combatPower>
    <gearHealthRange>0.7~1.4</gearHealthRange>
    <itemQuality>Normal</itemQuality>
    <apparelMoney>750~1400</apparelMoney>
    <apparelAllowHeadgearChance>0.65</apparelAllowHeadgearChance>
    <apparelTags>
      <li>IndustrialMilitaryBasic</li>
      <li>IndustrialMilitaryAdvanced</li>
    </apparelTags>
    <weaponMoney>550~980</weaponMoney>
    <weaponTags>
      <li>IndustrialGunAdvanced</li>
      <li>Gun</li>
    </weaponTags>
    <initialWillRange>3~5</initialWillRange>
    <initialResistanceRange>18~28</initialResistanceRange>
  </PawnKindDef>

  <PawnKindDef ParentName="PirateBase">
    <defName>INH_Bandit_Boss</defName>
    <label>mixed bandit boss</label>
    <defaultFactionDef>INH_Faction_MixedBandits</defaultFactionDef>
    <factionLeader>true</factionLeader>
    <combatPower>190</combatPower>
    <gearHealthRange>0.8~1.5</gearHealthRange>
    <itemQuality>Good</itemQuality>
    <apparelMoney>1100~2000</apparelMoney>
    <apparelAllowHeadgearChance>0.8</apparelAllowHeadgearChance>
    <apparelTags>
      <li>IndustrialMilitaryBasic</li>
      <li>IndustrialMilitaryAdvanced</li>
    </apparelTags>
    <weaponMoney>750~1350</weaponMoney>
    <weaponTags>
      <li>IndustrialGunAdvanced</li>
    </weaponTags>
    <initialWillRange>4~6</initialWillRange>
    <initialResistanceRange>22~34</initialResistanceRange>
  </PawnKindDef>

  <ThingDef ParentName="BaseInsect">
    <defName>INH_Race_Swarm_Overmind</defName>
    <label>reduction overmind sovereign</label>
    <description>A colossal sovereign bio-mineral organism at the heart of a Radius-3 Reduction Swarm Hive Cluster. Protected by outer carapace resonance rings, unleashes shockwaves and summons elite escorts.</description>
    <statBases>
      <MoveSpeed>2.6</MoveSpeed>
      <ComfyTemperatureMin>-60</ComfyTemperatureMin>
      <ComfyTemperatureMax>75</ComfyTemperatureMax>
      <ArmorRating_Sharp>0.78</ArmorRating_Sharp>
      <ArmorRating_Blunt>0.55</ArmorRating_Blunt>
      <ArmorRating_Heat>0.80</ArmorRating_Heat>
      <MarketValue>1500</MarketValue>
    </statBases>
    <butcherProducts>
      <INH_Swarm_OvermindHeart>1</INH_Swarm_OvermindHeart>
      <INH_Swarm_BroodCore>3</INH_Swarm_BroodCore>
      <INH_Swarm_ResonanceCore>5</INH_Swarm_ResonanceCore>
      <INH_Swarm_HardShellPlate>10</INH_Swarm_HardShellPlate>
      <INH_Swarm_BioMembrane>8</INH_Swarm_BioMembrane>
      <INH_Swarm_HealingGland>6</INH_Swarm_HealingGland>
      <INH_Swarm_CrystalShard>12</INH_Swarm_CrystalShard>
    </butcherProducts>
    <tools>
      <li>
        <label>crystalline crown-lance</label>
        <capacities><li>Cut</li></capacities>
        <power>28</power>
        <cooldownTime>2.6</cooldownTime>
        <linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup>
      </li>
      <li>
        <label>resonance tendril</label>
        <capacities><li>Blunt</li></capacities>
        <power>24</power>
        <cooldownTime>2.4</cooldownTime>
        <linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup>
      </li>
    </tools>
    <race>
      <body>BeetleLike</body>
      <baseBodySize>4.2</baseBodySize>
      <baseHungerRate>0.25</baseHungerRate>
      <baseHealthScale>9.5</baseHealthScale>
      <useMeatFrom>Megaspider</useMeatFrom>
      <lifeExpectancy>30</lifeExpectancy>
      <lifeStageAges>
        <li><def>EusocialInsectLarva</def><minAge>0</minAge></li>
        <li><def>EusocialInsectJuvenile</def><minAge>0.03</minAge></li>
        <li><def>EusocialInsectAdult</def><minAge>0.2</minAge></li>
      </lifeStageAges>
      <soundMeleeHitPawn>INH_Sound_Swarm_Impact</soundMeleeHitPawn>
      <soundMeleeHitBuilding>INH_Sound_Swarm_Impact</soundMeleeHitBuilding>
      <soundMeleeMiss>Pawn_Melee_BigBash_Miss</soundMeleeMiss>
    </race>
    <comps>
      <li Class="Inheritance.World.CompProperties_SwarmOvermindBoss" />
      <li Class="Inheritance.World.CompProperties_SwarmUnitBehavior">
        <role>NodeCommander</role>
        <projectileDefName>INH_Proj_SwarmMineralShard</projectileDefName>
        <rangedRange>26</rangedRange>
        <abilityIntervalTicks>95</abilityIntervalTicks>
        <auraRadius>10</auraRadius>
        <healAmount>0</healAmount>
        <maxSpawns>0</maxSpawns>
      </li>
    </comps>
  </ThingDef>

  <ThingDef ParentName="ResourceBase">
    <defName>INH_Swarm_OvermindHeart</defName>
    <label>sovereign overmind heart</label>
    <description>An iridescent crimson-cyan sovereign crystal core harvested exclusively from the Reduction Overmind Sovereign at the center of a Radius-3 Hive Cluster. Required to forge the ultimate Inheritance Sphere weapon and armor.</description>
    <graphicData>
      <texPath>HEART_TEX</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <MarketValue>2500</MarketValue>
      <Mass>1.8</Mass>
      <MaxHitPoints>220</MaxHitPoints>
      <Flammability>0</Flammability>
      <DeteriorationRate>0</DeteriorationRate>
      <Beauty>24</Beauty>
    </statBases>
    <stackLimit>10</stackLimit>
    <thingCategories>
      <li>ResourcesRaw</li>
    </thingCategories>
    <tradeTags>
      <li>ExoticMisc</li>
    </tradeTags>
  </ThingDef>

  <ThingDef ParentName="BaseBullet">
    <defName>INH_Proj_OvermindApexBeam</defName>
    <label>sovereign resonance lance</label>
    <graphicData>
      <texPath>PROJ_TEX</texPath>
      <graphicClass>Graphic_Single</graphicClass>
      <shaderType>TransparentPostLight</shaderType>
      <drawSize>(1.55, 1.55)</drawSize>
    </graphicData>
    <projectile>
      <damageDef>Bullet</damageDef>
      <damageAmountBase>32</damageAmountBase>
      <armorPenetrationBase>0.78</armorPenetrationBase>
      <stoppingPower>3.0</stoppingPower>
      <speed>95</speed>
    </projectile>
  </ThingDef>

  <ThingDef ParentName="BaseHumanMakeableGun">
    <defName>INH_Wep_OvermindApexCannon</defName>
    <label>sovereign resonance cannon</label>
    <description>The pinnacle weapon of the Inheritance Sphere, forged around a Sovereign Overmind Heart. Fires hyper-penetrating three-round crimson-cyan resonance lances across extreme range, shattering even Reduction Swarm heavy carapaces.</description>
    <graphicData>
      <texPath>WEP_TEX</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <soundInteract>Interact_ChargeRifle</soundInteract>
    <statBases>
      <WorkToMake>95000</WorkToMake>
      <Mass>4.2</Mass>
      <MarketValue>6500</MarketValue>
      <AccuracyTouch>0.84</AccuracyTouch>
      <AccuracyShort>0.92</AccuracyShort>
      <AccuracyMedium>0.92</AccuracyMedium>
      <AccuracyLong>0.86</AccuracyLong>
      <RangedWeapon_Cooldown>1.40</RangedWeapon_Cooldown>
    </statBases>
    <recipeMaker>
      <researchPrerequisite>ChargedShot</researchPrerequisite>
      <skillRequirements>
        <Crafting>12</Crafting>
      </skillRequirements>
      <recipeUsers>
        <li>FabricationBench</li>
      </recipeUsers>
    </recipeMaker>
    <costList>
      <INH_Swarm_OvermindHeart>1</INH_Swarm_OvermindHeart>
      <INH_Swarm_RefinedAlloy>12</INH_Swarm_RefinedAlloy>
      <INH_Swarm_ResonanceCore>3</INH_Swarm_ResonanceCore>
      <Plasteel>120</Plasteel>
      <ComponentSpacer>6</ComponentSpacer>
    </costList>
    <weaponTags>
      <li>SpacerGun</li>
    </weaponTags>
    <verbs>
      <li>
        <verbClass>Verb_Shoot</verbClass>
        <hasStandardCommand>true</hasStandardCommand>
        <defaultProjectile>INH_Proj_OvermindApexBeam</defaultProjectile>
        <warmupTime>1.00</warmupTime>
        <range>44</range>
        <ticksBetweenBurstShots>7</ticksBetweenBurstShots>
        <burstShotCount>3</burstShotCount>
        <soundCast>Shot_ChargeRifle</soundCast>
        <soundCastTail>GunTail_Heavy</soundCastTail>
        <muzzleFlashScale>13</muzzleFlashScale>
      </li>
    </verbs>
    <tools>
      <li>
        <label>resonance barrel</label>
        <capacities><li>Blunt</li></capacities>
        <power>15</power>
        <cooldownTime>1.9</cooldownTime>
      </li>
    </tools>
  </ThingDef>

  <ThingDef ParentName="BaseMeleeWeapon_Sharp_Quality">
    <defName>INH_Wep_OvermindApexBlade</defName>
    <label>sovereign eclipse greatsword</label>
    <description>The ultimate melee weapon of the Inheritance Sphere, forged from a Sovereign Overmind Heart and bio-mineral alloy. Its resonant crystalline edge cleaves through the thickest Reduction Swarm armor with terrifying speed.</description>
    <techLevel>Spacer</techLevel>
    <graphicData>
      <texPath>MELEE_TEX</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <WorkToMake>90000</WorkToMake>
      <Mass>2.8</Mass>
      <MarketValue>6400</MarketValue>
    </statBases>
    <equippedStatOffsets>
      <MeleeHitChance>4.0</MeleeHitChance>
      <MeleeDodgeChance>4.0</MeleeDodgeChance>
      <MoveSpeed>0.20</MoveSpeed>
    </equippedStatOffsets>
    <recipeMaker>
      <researchPrerequisite>ChargedShot</researchPrerequisite>
      <skillRequirements>
        <Crafting>12</Crafting>
      </skillRequirements>
      <recipeUsers>
        <li>FabricationBench</li>
      </recipeUsers>
    </recipeMaker>
    <costList>
      <INH_Swarm_OvermindHeart>1</INH_Swarm_OvermindHeart>
      <INH_Swarm_RefinedAlloy>12</INH_Swarm_RefinedAlloy>
      <INH_Swarm_CrystalShard>12</INH_Swarm_CrystalShard>
      <Plasteel>110</Plasteel>
      <ComponentSpacer>5</ComponentSpacer>
    </costList>
    <weaponTags>
      <li>UltratechMelee</li>
    </weaponTags>
    <tools>
      <li>
        <label>resonant edge</label>
        <capacities><li>Cut</li></capacities>
        <power>42</power>
        <armorPenetration>0.90</armorPenetration>
        <cooldownTime>1.55</cooldownTime>
      </li>
      <li>
        <label>sovereign point</label>
        <capacities><li>Stab</li></capacities>
        <power>38</power>
        <armorPenetration>0.95</armorPenetration>
        <cooldownTime>1.60</cooldownTime>
      </li>
      <li>
        <label>pommel</label>
        <capacities><li>Blunt</li></capacities>
        <power>16</power>
        <cooldownTime>1.50</cooldownTime>
      </li>
    </tools>
  </ThingDef>

  <ThingDef ParentName="ArmorMachineableBase">
    <defName>INH_App_OvermindApexAegis</defName>
    <label>sovereign crown aegis</label>
    <description>The ultimate power armor of the Inheritance Sphere, crafted from a Sovereign Overmind Heart and refined bio-mineral plates. Exceeds Cataphract protection with zero movement penalty, kinetic stride assist, and near-total environmental shielding.</description>
    <techLevel>Spacer</techLevel>
    <recipeMaker>
      <unfinishedThingDef>UnfinishedTechArmor</unfinishedThingDef>
      <researchPrerequisite>PoweredArmor</researchPrerequisite>
      <skillRequirements>
        <Crafting>12</Crafting>
      </skillRequirements>
      <recipeUsers>
        <li>FabricationBench</li>
      </recipeUsers>
    </recipeMaker>
    <graphicData>
      <texPath>ARMOR_ICON_TEX</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <statBases>
      <WorkToMake>110000</WorkToMake>
      <MaxHitPoints>560</MaxHitPoints>
      <Mass>10.5</Mass>
      <MarketValue>7200</MarketValue>
      <Flammability>0.05</Flammability>
      <ArmorRating_Sharp>1.45</ArmorRating_Sharp>
      <ArmorRating_Blunt>0.75</ArmorRating_Blunt>
      <ArmorRating_Heat>1.20</ArmorRating_Heat>
      <Insulation_Cold>50</Insulation_Cold>
      <Insulation_Heat>30</Insulation_Heat>
      <EquipDelay>10</EquipDelay>
    </statBases>
    <equippedStatOffsets>
      <MoveSpeed>0.35</MoveSpeed>
      <ShootingAccuracyPawn>0.15</ShootingAccuracyPawn>
      <MeleeDodgeChance>4.0</MeleeDodgeChance>
      <ToxicResistance>0.85</ToxicResistance>
    </equippedStatOffsets>
    <costList>
      <INH_Swarm_OvermindHeart>1</INH_Swarm_OvermindHeart>
      <INH_Swarm_RefinedAlloy>14</INH_Swarm_RefinedAlloy>
      <INH_Swarm_BioMembrane>10</INH_Swarm_BioMembrane>
      <Plasteel>150</Plasteel>
      <ComponentSpacer>6</ComponentSpacer>
    </costList>
    <thingCategories>
      <li>ApparelArmor</li>
    </thingCategories>
    <apparel>
      <bodyPartGroups>
        <li>Torso</li>
        <li>Neck</li>
        <li>Shoulders</li>
        <li>Arms</li>
        <li>Legs</li>
      </bodyPartGroups>
      <wornGraphicPath>ARMOR_WORN_TEX</wornGraphicPath>
      <layers>
        <li>Middle</li>
        <li>Shell</li>
      </layers>
      <tags>
        <li>SpacerMilitary</li>
      </tags>
      <useDeflectMetalEffect>true</useDeflectMetalEffect>
    </apparel>
  </ThingDef>

  <TerrainDef ParentName="NaturalTerrainBase">
    <defName>INH_Terrain_HiveMembrane</defName>
    <label>bleached reduction membrane</label>
    <texturePath>Terrain/Surfaces/INH_HiveMembrane</texturePath>
    <edgeType>FadeRough</edgeType>
    <categoryType>Soil</categoryType>
    <renderPrecedence>345</renderPrecedence>
    <pathCost>3</pathCost>
    <statBases>
      <Beauty>-3</Beauty>
      <BeautyOutdoors>-2</BeautyOutdoors>
      <Cleanliness>-1</Cleanliness>
    </statBases>
    <scatterType>Rocky</scatterType>
    <affordances>
      <li>Light</li>
      <li>Medium</li>
      <li>Heavy</li>
      <li>Diggable</li>
    </affordances>
    <generatedFilth>Filth_Dirt</generatedFilth>
    <fertility>0.25</fertility>
    <takeFootprints>True</takeFootprints>
  </TerrainDef>

  <TerrainDef ParentName="NaturalTerrainBase">
    <defName>INH_Terrain_HiveMineralCrust</defName>
    <label>calcified mineral crust</label>
    <texturePath>Terrain/Surfaces/INH_HiveMineralCrust</texturePath>
    <edgeType>FadeRough</edgeType>
    <categoryType>Soil</categoryType>
    <renderPrecedence>342</renderPrecedence>
    <pathCost>4</pathCost>
    <statBases>
      <Beauty>-4</Beauty>
      <BeautyOutdoors>-3</BeautyOutdoors>
      <Cleanliness>-1</Cleanliness>
    </statBases>
    <scatterType>Rocky</scatterType>
    <affordances>
      <li>Light</li>
      <li>Medium</li>
      <li>Heavy</li>
    </affordances>
    <generatedFilth>Filth_RubbleRock</generatedFilth>
    <fertility>0.05</fertility>
    <takeFootprints>False</takeFootprints>
  </TerrainDef>

  <ThingDef ParentName="RockBase">
    <defName>INH_Rock_HiveCarapace</defName>
    <label>reduction carapace wall</label>
    <description>Dense layered obsidian-slate mineral carapace extruded by a Reduction Swarm Hive Cluster. Glowing cyan nutrient veins pulse across its crystalline facets.</description>
    <graphicData>
      <texPath>Things/Building/Linked/INH_HiveWall_Atlas</texPath>
      <graphicClass>Graphic_Single</graphicClass>
      <linkType>CornerFiller</linkType>
      <linkFlags>
        <li>Rock</li>
        <li>MapEdge</li>
      </linkFlags>
    </graphicData>
    <statBases>
      <MaxHitPoints>1100</MaxHitPoints>
    </statBases>
    <building>
      <isNaturalRock>false</isNaturalRock>
      <isResourceRock>false</isResourceRock>
      <claimable>false</claimable>
      <mineableThing>INH_Swarm_CrystalShard</mineableThing>
      <mineableYield>3</mineableYield>
      <mineableScatterCommonality>0</mineableScatterCommonality>
      <mineablePreventMeteorite>true</mineablePreventMeteorite>
    </building>
  </ThingDef>

  <ThingDef ParentName="PlantBase">
    <defName>INH_Plant_HiveCrystalSpire</defName>
    <label>reduction crystal spire</label>
    <description>Translucent bio-mineral crystal spires growing out of bleached Reduction Swarm ground, resonating faintly with the Overmind.</description>
    <statBases>
      <MaxHitPoints>120</MaxHitPoints>
      <Beauty>2</Beauty>
      <Nutrition>0.05</Nutrition>
    </statBases>
    <graphicData>
      <texPath>Things/Plant/INH_HiveCrystalSpire</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <selectable>true</selectable>
    <fillPercent>0.22</fillPercent>
    <pathCost>14</pathCost>
    <ingestible>
      <foodType>Plant</foodType>
    </ingestible>
    <plant>
      <dieIfLeafless>false</dieIfLeafless>
      <growDays>15</growDays>
      <lifespanDaysPerGrowDays>25</lifespanDaysPerGrowDays>
      <fertilityMin>0.01</fertilityMin>
      <fertilitySensitivity>0.0</fertilitySensitivity>
      <visualSizeRange>0.65~1.25</visualSizeRange>
      <topWindExposure>0.0</topWindExposure>
      <wildClusterRadius>3</wildClusterRadius>
      <wildClusterWeight>10</wildClusterWeight>
      <wildOrder>2</wildOrder>
    </plant>
  </ThingDef>

  <BiomeDef>
    <defName>INH_Biome_ReductionHive</defName>
    <label>reduction hive expanse</label>
    <description>A silent, bleached bio-mineral expanse reclaimed by the Reduction Swarm. Pearlescent membrane crusts and luminous cyan nutrient veins choke out natural soil while resonating with the Overmind at the center.</description>
    <generatesNaturally>false</generatesNaturally>
    <canBuildBase>true</canBuildBase>
    <canAutoChoose>false</canAutoChoose>
    <allowFarmingCamps>false</allowFarmingCamps>
    <animalDensity>0.05</animalDensity>
    <plantDensity>0.04</plantDensity>
    <settlementSelectionWeight>0</settlementSelectionWeight>
    <movementDifficulty>1.8</movementDifficulty>
    <texture>World/Biomes/INH_Biome_ReductionHive</texture>
    <forageability>0</forageability>
    <wildPlantRegrowDays>45</wildPlantRegrowDays>
    <wildAnimalsCanWanderInto>false</wildAnimalsCanWanderInto>
    <soundsAmbient>
      <li>Ambient_NightInsects_Standard</li>
    </soundsAmbient>
    <diseaseMtbDays>90</diseaseMtbDays>
    <diseases>
      <li><diseaseInc>Disease_Flu</diseaseInc><commonality>80</commonality></li>
      <li><diseaseInc>Disease_Plague</diseaseInc><commonality>60</commonality></li>
      <li><diseaseInc>Disease_FibrousMechanites</diseaseInc><commonality>60</commonality></li>
      <li><diseaseInc>Disease_SensoryMechanites</diseaseInc><commonality>60</commonality></li>
    </diseases>
    <terrainsByFertility>
      <li>
        <terrain>INH_Terrain_HiveMineralCrust</terrain>
        <min>-999</min>
        <max>0.55</max>
      </li>
      <li>
        <terrain>INH_Terrain_HiveMembrane</terrain>
        <min>0.55</min>
        <max>999</max>
      </li>
    </terrainsByFertility>
    <baseWeatherCommonalities>
      <Clear>12</Clear>
      <Fog>20</Fog>
      <Rain>4</Rain>
      <DryThunderstorm>8</DryThunderstorm>
    </baseWeatherCommonalities>
    <wildPlants>
      <INH_Plant_HiveCrystalSpire>0.9</INH_Plant_HiveCrystalSpire>
    </wildPlants>
  </BiomeDef>

  <PawnKindDef ParentName="InsectKindBase">
    <defName>INH_Swarm_OvermindBoss</defName>
    <label>reduction overmind sovereign</label>
    <race>INH_Race_Swarm_Overmind</race>
    <defaultFactionDef>INH_ReductionSwarm</defaultFactionDef>
    <combatPower>900</combatPower>
    <canArriveManhunter>false</canArriveManhunter>
    <lifeStages>
      <li><bodyGraphicData><texPath>TEXTURE_PATH</texPath><drawSize>DRAW_SIZE</drawSize></bodyGraphicData></li>
      <li><bodyGraphicData><texPath>TEXTURE_PATH</texPath><drawSize>DRAW_SIZE</drawSize></bodyGraphicData></li>
      <li><bodyGraphicData><texPath>TEXTURE_PATH</texPath><drawSize>DRAW_SIZE</drawSize></bodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>
</Defs>
'@

$resolvedDefs = $defs.Replace('TEXTURE_PATH', $texture).Replace('DRAW_SIZE', $size).Replace('HEART_TEX', $heartTex).Replace('WEP_TEX', $wepTex).Replace('MELEE_TEX', $meleeTex).Replace('PROJ_TEX', $projTex).Replace('ARMOR_ICON_TEX', $armorIconTex).Replace('ARMOR_WORN_TEX', $armorWornTex)
Write-XmlFile 'Defs\Inheritance_17\Stage14_MixedBanditsAndBoss.xml' $resolvedDefs

Write-XmlFile 'Languages\Japanese\DefInjected\FactionDef\INH_Stage14_Factions_JA.xml' @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Faction_MixedBandits.label>無籍の混成略奪団</INH_Faction_MixedBandits.label>
  <INH_Faction_MixedBandits.description>定住地を持たず辺境の街道を渡り歩き、六国家の枠を越えて集まった混成種族で入植地や商隊を襲う略奪集団。</INH_Faction_MixedBandits.description>
  <INH_Faction_MixedBandits.pawnSingular>略奪者</INH_Faction_MixedBandits.pawnSingular>
  <INH_Faction_MixedBandits.pawnsPlural>略奪団員</INH_Faction_MixedBandits.pawnsPlural>
  <INH_Faction_MixedBandits.leaderTitle>略奪団長</INH_Faction_MixedBandits.leaderTitle>
</LanguageData>
'@

Write-XmlFile 'Languages\Japanese\DefInjected\PawnKindDef\INH_Stage14_PawnKinds_JA.xml' @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Bandit_Raider.label>混成略奪者</INH_Bandit_Raider.label>
  <INH_Bandit_Gunner.label>混成銃手</INH_Bandit_Gunner.label>
  <INH_Bandit_Heavy.label>混成重装兵</INH_Bandit_Heavy.label>
  <INH_Bandit_Boss.label>混成略奪団長</INH_Bandit_Boss.label>
  <INH_Swarm_OvermindBoss.label>原初還元王</INH_Swarm_OvermindBoss.label>
</LanguageData>
'@

Write-XmlFile 'Languages\Japanese\DefInjected\ThingDef\INH_Stage14_BossRace_JA.xml' @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Race_Swarm_Overmind.label>原初還元王</INH_Race_Swarm_Overmind.label>
  <INH_Race_Swarm_Overmind.description>半径3タイルの巨大な還元群の大巣域を統べる超大型の生物鉱物ボス。周囲の巣が残るほど強固な外殻連帯障壁を纏い、共鳴衝撃波と精鋭護衛召喚で侵攻者を圧倒する。</INH_Race_Swarm_Overmind.description>
  <INH_Swarm_OvermindHeart.label>原初還元心核</INH_Swarm_OvermindHeart.label>
  <INH_Swarm_OvermindHeart.description>半径3タイルの大巣域を統べる最終ボス《原初還元王》からのみ得られる唯一無二の結晶心核。継承圏最強の武器と防具を鍛造するための至高素材。</INH_Swarm_OvermindHeart.description>
  <INH_Proj_OvermindApexBeam.label>原初共鳴槍</INH_Proj_OvermindApexBeam.label>
  <INH_Wep_OvermindApexCannon.label>原初共鳴覇砲《ソヴリン》</INH_Wep_OvermindApexCannon.label>
  <INH_Wep_OvermindApexCannon.description>原初還元王の心核を核に鍛造された継承圏最強の最終決戦兵器。射程44から装甲貫通78%・単発32ダメージの3連共鳴槍を放ち、あらゆる重装甲を撃ち抜く。</INH_Wep_OvermindApexCannon.description>
  <INH_Wep_OvermindApexBlade.label>原初還元断剣《エクリプス》</INH_Wep_OvermindApexBlade.label>
  <INH_Wep_OvermindApexBlade.description>原初還元王の心核と精製還元合金で鍛え上げられた継承圏最強の近接大剣。斬撃威力42・装甲貫通90%（刺突38・貫通95%）に加え、装備者の近接命中・回避・移動速度を引き上げる。</INH_Wep_OvermindApexBlade.description>
  <INH_App_OvermindApexAegis.label>原初王冠神装《イージス》</INH_App_OvermindApexAegis.label>
  <INH_App_OvermindApexAegis.description>原初還元王の心核と精製還元合金で鋳造された継承圏最強の至高パワーアーマー。斬撃145%・打撃75%・耐熱120%の圧倒的防御力を誇りながら移動ペナルティ無し（機動補助+0.35）と全環境耐性を兼ね備える。</INH_App_OvermindApexAegis.description>
</LanguageData>
'@

Write-XmlFile 'Languages\Japanese\DefInjected\BiomeDef\INH_Stage14_Biome_JA.xml' @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Biome_ReductionHive.label>白化還元巣域</INH_Biome_ReductionHive.label>
  <INH_Biome_ReductionHive.description>還元群によって白化膜と層状鉱物殻に覆い尽くされた静謐な異界。蒼白の養分脈が地表を這い、中心に鎮座する原初還元王へと共鳴エネルギーを送り続けている。</INH_Biome_ReductionHive.description>
</LanguageData>
'@

Write-XmlFile 'Languages\Japanese\DefInjected\TerrainDef\INH_Stage14_Terrain_JA.xml' @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Terrain_HiveMembrane.label>白化還元膜</INH_Terrain_HiveMembrane.label>
  <INH_Terrain_HiveMineralCrust.label>硬化還元鉱殻</INH_Terrain_HiveMineralCrust.label>
</LanguageData>
'@

Write-XmlFile 'Languages\Japanese\DefInjected\ThingDef\INH_Stage14_HiveProps_JA.xml' @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Rock_HiveCarapace.label>還元鉱殻岩壁</INH_Rock_HiveCarapace.label>
  <INH_Rock_HiveCarapace.description>還元群の大巣域が地表へ押し上げた多層黒曜鉱物の結晶岩壁。亀裂の奥に蒼白の養分脈が脈動している。</INH_Rock_HiveCarapace.description>
  <INH_Plant_HiveCrystalSpire.label>還元結晶晶芽</INH_Plant_HiveCrystalSpire.label>
  <INH_Plant_HiveCrystalSpire.description>白化還元膜の地面から芽吹く半透明の生物鉱物結晶。大巣域の共鳴を静かに響かせている。</INH_Plant_HiveCrystalSpire.description>
</LanguageData>
'@

Write-Host "[4j/5] Wired Stage 14 Mixed-Species Bandits (stateless, 6-species mix), Reduction Hive Biome, and Center Overmind Boss (tex=$texture)."
