param(
    [Parameter(Mandatory=$true)][string]$CoreDir
)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Write-Utf8File([string]$fullPath, [string]$content) {
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($fullPath)) | Out-Null
    [IO.File]::WriteAllText($fullPath, $content, $utf8)
}

# 1. Core Species Abilities + Temporary Frost Wall + All Stage 15 Core Buff/Debuff Hediffs
$abilitiesXml = @'
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <ThingDef ParentName="BuildingBase">
    <defName>INH_Building_FrostWallTemp</defName>
    <label>frost bastion barrier</label>
    <description>A temporary wall of crystalline frost raised by Whitecrown resonance. Provides hard cover before sublimating.</description>
    <graphicData>
      <texPath>Inheritance/Stage15/INH_FrostWallTemp</texPath>
      <graphicClass>Graphic_Single</graphicClass>
      <drawSize>(1.15, 1.15)</drawSize>
    </graphicData>
    <altitudeLayer>Building</altitudeLayer>
    <passability>Impassable</passability>
    <blockWind>true</blockWind>
    <castEdgeShadows>true</castEdgeShadows>
    <fillPercent>1.0</fillPercent>
    <selectable>true</selectable>
    <neverMultiSelect>false</neverMultiSelect>
    <rotatable>false</rotatable>
    <useHitPoints>true</useHitPoints>
    <statBases>
      <MaxHitPoints>220</MaxHitPoints>
      <Flammability>0</Flammability>
      <Beauty>8</Beauty>
    </statBases>
    <comps>
      <li Class="Inheritance.Core.CompProperties_TimedDespawn">
        <lifespanTicks>1200</lifespanTicks>
      </li>
    </comps>
  </ThingDef>

  <HediffDef>
    <defName>INH_Hediff_MemoryWeightDebuff</defName>
    <label>memory weight</label>
    <description>Crushed by ancestral acoustic resonance, slowing movement and aiming.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>true</isBad>
    <comps>
      <li Class="HediffCompProperties_Disappears">
        <disappearsAfterTicks>600</disappearsAfterTicks>
        <showRemainingTime>true</showRemainingTime>
      </li>
    </comps>
    <stages>
      <li>
        <statFactors>
          <MoveSpeed>0.55</MoveSpeed>
        </statFactors>
        <statOffsets>
          <AimingDelayFactor>0.35</AimingDelayFactor>
        </statOffsets>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_MemoryWeightBuff</defName>
    <label>memory ward</label>
    <description>Hardened by Starmound resonance, reducing incoming combat damage.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <comps>
      <li Class="HediffCompProperties_Disappears">
        <disappearsAfterTicks>720</disappearsAfterTicks>
        <showRemainingTime>true</showRemainingTime>
      </li>
    </comps>
    <stages>
      <li>
        <statFactors>
          <IncomingDamageFactor>0.75</IncomingDamageFactor>
        </statFactors>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_RootMendBuff</defName>
    <label>root-vein mend</label>
    <description>Irontree symbiotic sap seals wounds and accelerates natural healing.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <comps>
      <li Class="HediffCompProperties_Disappears">
        <disappearsAfterTicks>900</disappearsAfterTicks>
        <showRemainingTime>true</showRemainingTime>
      </li>
    </comps>
    <stages>
      <li>
        <painFactor>0.80</painFactor>
        <statOffsets>
          <InjuryHealingFactor>2.5</InjuryHealingFactor>
        </statOffsets>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_ForgeOverdrive</defName>
    <label>forge overdrive</label>
    <description>Superheated arterial pressure boosts attack tempo, movement, and thermal immunity.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <comps>
      <li Class="HediffCompProperties_Disappears">
        <disappearsAfterTicks>720</disappearsAfterTicks>
        <showRemainingTime>true</showRemainingTime>
      </li>
    </comps>
    <stages>
      <li>
        <statFactors>
          <MeleeCooldownFactor>0.65</MeleeCooldownFactor>
        </statFactors>
        <statOffsets>
          <AimingDelayFactor>-0.35</AimingDelayFactor>
          <MoveSpeed>0.45</MoveSpeed>
          <Flammability>-1.0</Flammability>
        </statOffsets>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_FrostSlow</defName>
    <label>frost chill</label>
    <description>Numbed by Whitecrown crystalline frost, slowing movement and evasion.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>true</isBad>
    <comps>
      <li Class="HediffCompProperties_Disappears">
        <disappearsAfterTicks>540</disappearsAfterTicks>
        <showRemainingTime>true</showRemainingTime>
      </li>
    </comps>
    <stages>
      <li>
        <statFactors>
          <MoveSpeed>0.60</MoveSpeed>
        </statFactors>
        <statOffsets>
          <MeleeDodgeChance>-10</MeleeDodgeChance>
        </statOffsets>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_TideBlinkBuff</defName>
    <label>tidal slipstream</label>
    <description>Hydrodynamic afterimage grants heightened evasion and speed.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <comps>
      <li Class="HediffCompProperties_Disappears">
        <disappearsAfterTicks>360</disappearsAfterTicks>
        <showRemainingTime>true</showRemainingTime>
      </li>
    </comps>
    <stages>
      <li>
        <statOffsets>
          <MeleeDodgeChance>25</MeleeDodgeChance>
          <MoveSpeed>0.65</MoveSpeed>
        </statOffsets>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_SkyMarkFocus</defName>
    <label>high-altitude sight</label>
    <description>Precision Skymark optics sharpen ranged accuracy and aiming speed.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <comps>
      <li Class="HediffCompProperties_Disappears">
        <disappearsAfterTicks>900</disappearsAfterTicks>
        <showRemainingTime>true</showRemainingTime>
      </li>
    </comps>
    <stages>
      <li>
        <statOffsets>
          <ShootingAccuracyPawn>8</ShootingAccuracyPawn>
          <AimingDelayFactor>-0.30</AimingDelayFactor>
        </statOffsets>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_SkyMarkLock</defName>
    <label>skymark target lock</label>
    <description>Marked by a Skymark beacon, increasing all incoming damage by 30%.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>true</isBad>
    <comps>
      <li Class="HediffCompProperties_Disappears">
        <disappearsAfterTicks>900</disappearsAfterTicks>
        <showRemainingTime>true</showRemainingTime>
      </li>
    </comps>
    <stages>
      <li>
        <statFactors>
          <IncomingDamageFactor>1.30</IncomingDamageFactor>
        </statFactors>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_FeatherGlideBuff</defName>
    <label>feather tailwind</label>
    <description>Buoyant updraft momentum increases movement speed briefly.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <comps>
      <li Class="HediffCompProperties_Disappears">
        <disappearsAfterTicks>240</disappearsAfterTicks>
      </li>
    </comps>
    <stages>
      <li>
        <statOffsets>
          <MoveSpeed>0.40</MoveSpeed>
        </statOffsets>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_PhotosynthesisGlow</defName>
    <label>photosynthetic vitality</label>
    <description>Absorbing direct sunlight sustains nutrition and focus.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <comps>
      <li Class="HediffCompProperties_Disappears">
        <disappearsAfterTicks>450</disappearsAfterTicks>
      </li>
    </comps>
    <stages>
      <li>
        <statOffsets>
          <GlobalLearningFactor>0.05</GlobalLearningFactor>
        </statOffsets>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_BattleAdrenaline</defName>
    <label>battle adrenaline</label>
    <description>Heightened combat endorphins suppress pain and boost movement and strike precision.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <comps>
      <li Class="HediffCompProperties_Disappears">
        <disappearsAfterTicks>300</disappearsAfterTicks>
      </li>
    </comps>
    <stages>
      <li>
        <painFactor>0.75</painFactor>
        <statOffsets>
          <MoveSpeed>0.35</MoveSpeed>
          <MeleeHitChance>3</MeleeHitChance>
        </statOffsets>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_HaloAura</defName>
    <label>halo resonance</label>
    <description>Radiant proximity from a halo-resonant ally steadies nerves and work tempo.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <comps>
      <li Class="HediffCompProperties_Disappears">
        <disappearsAfterTicks>450</disappearsAfterTicks>
      </li>
    </comps>
    <stages>
      <li>
        <statOffsets>
          <WorkSpeedGlobal>0.10</WorkSpeedGlobal>
          <MentalBreakThreshold>-0.05</MentalBreakThreshold>
        </statOffsets>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_Adapt_Fury</defName>
    <label>daily adaptation: fury</label>
    <description>Today's cellular shift emphasizes combat ferocity and targeting.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <stages>
      <li>
        <statFactors><MeleeDamageFactor>1.20</MeleeDamageFactor></statFactors>
        <statOffsets><ShootingAccuracyPawn>3</ShootingAccuracyPawn></statOffsets>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_Adapt_Swift</defName>
    <label>daily adaptation: swiftness</label>
    <description>Today's cellular shift emphasizes agility and reflexive dodging.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <stages>
      <li>
        <statOffsets>
          <MoveSpeed>0.55</MoveSpeed>
          <MeleeDodgeChance>8</MeleeDodgeChance>
        </statOffsets>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_Adapt_Craft</defName>
    <label>daily adaptation: craft</label>
    <description>Today's cellular shift emphasizes fine dexterity and labor throughput.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <stages>
      <li>
        <statOffsets><WorkSpeedGlobal>0.25</WorkSpeedGlobal></statOffsets>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_Adapt_Mend</defName>
    <label>daily adaptation: mending</label>
    <description>Today's cellular shift emphasizes tissue regeneration and immunity.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <stages>
      <li>
        <statOffsets>
          <InjuryHealingFactor>1.5</InjuryHealingFactor>
          <ImmunityGainSpeed>0.20</ImmunityGainSpeed>
        </statOffsets>
      </li>
    </stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_CryoSurge</defName>
    <label>cryo vitality</label>
    <description>Sub-zero cold invigorates Whitecrown-adapted physiology.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statOffsets><MoveSpeed>0.50</MoveSpeed><WorkSpeedGlobal>0.20</WorkSpeedGlobal></statOffsets></li></stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_ThermalSurge</defName>
    <label>thermal surge</label>
    <description>High ambient heat accelerates Forge-adapted muscle and crafting output.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statFactors><MeleeDamageFactor>1.15</MeleeDamageFactor></statFactors><statOffsets><WorkSpeedGlobal>0.25</WorkSpeedGlobal></statOffsets></li></stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_HydroGlide</defName>
    <label>hydro glide</label>
    <description>Rain and waterways accelerate Tidering-adapted locomotion and reflexes.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statOffsets><MoveSpeed>0.60</MoveSpeed><MeleeDodgeChance>10</MeleeDodgeChance></statOffsets></li></stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_SubterraneanFocus</defName>
    <label>subterranean focus</label>
    <description>Sheltered darkness sharpens Starmound excavation and craftsmanship.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statOffsets><MiningSpeed>0.30</MiningSpeed><WorkSpeedGlobal>0.15</WorkSpeedGlobal></statOffsets></li></stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_HighAltitudePoise</defName>
    <label>high-altitude poise</label>
    <description>Clear open skies sharpen Skymark ranged targeting and analytical study.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statOffsets><ShootingAccuracyPawn>5</ShootingAccuracyPawn><ResearchSpeed>0.20</ResearchSpeed></statOffsets></li></stages>
  </HediffDef>

  <HediffDef>
    <defName>INH_Hediff_NationalHeroAura</defName>
    <label>national champion's resolve</label>
    <description>Legendary poise and combat mastery worthy of a Six-Nation champion.</description>
    <hediffClass>HediffWithComps</hediffClass>
    <isBad>false</isBad>
    <stages>
      <li>
        <statFactors><IncomingDamageFactor>0.85</IncomingDamageFactor></statFactors>
        <statOffsets>
          <MeleeHitChance>4</MeleeHitChance>
          <ShootingAccuracyPawn>4</ShootingAccuracyPawn>
          <MentalBreakThreshold>-0.15</MentalBreakThreshold>
        </statOffsets>
      </li>
    </stages>
  </HediffDef>

  <AbilityDef>
    <defName>INH_Ability_MemoryWeight</defName>
    <label>memory weight</label>
    <description>Release an ancestral gravitic pulse at the target area, heavily slowing hostiles while shielding nearby allies.</description>
    <iconPath>Inheritance/GeneIcons/INH_Ability_MemoryWeight</iconPath>
    <cooldownTicksRange>3600</cooldownTicksRange>
    <displayGizmoWhileUndrafted>true</displayGizmoWhileUndrafted>
    <disableGizmoWhileUndrafted>false</disableGizmoWhileUndrafted>
    <hostile>true</hostile>
    <verbProperties>
      <verbClass>Verb_CastAbility</verbClass>
      <range>18</range>
      <warmupTime>0.35</warmupTime>
      <targetParams>
        <canTargetLocations>true</canTargetLocations>
        <canTargetPawns>true</canTargetPawns>
      </targetParams>
    </verbProperties>
    <comps>
      <li Class="Inheritance.Core.CompProperties_AbilityMemoryWeight" />
    </comps>
  </AbilityDef>

  <AbilityDef>
    <defName>INH_Ability_RootMend</defName>
    <label>root-vein mend</label>
    <description>Channel Irontree bio-resonance around yourself, instantly stanching bleeding and accelerating healing for all nearby allies.</description>
    <iconPath>Inheritance/GeneIcons/INH_Ability_RootMend</iconPath>
    <cooldownTicksRange>4200</cooldownTicksRange>
    <targetRequired>false</targetRequired>
    <displayGizmoWhileUndrafted>true</displayGizmoWhileUndrafted>
    <disableGizmoWhileUndrafted>false</disableGizmoWhileUndrafted>
    <hostile>false</hostile>
    <casterMustBeCapableOfViolence>false</casterMustBeCapableOfViolence>
    <verbProperties>
      <verbClass>Verb_CastAbility</verbClass>
      <warmupTime>0.30</warmupTime>
      <requireLineOfSight>false</requireLineOfSight>
      <nonInterruptingSelfCast>true</nonInterruptingSelfCast>
      <targetParams>
        <canTargetSelf>true</canTargetSelf>
      </targetParams>
    </verbProperties>
    <comps>
      <li Class="Inheritance.Core.CompProperties_AbilityRootMend" />
    </comps>
  </AbilityDef>

  <AbilityDef>
    <defName>INH_Ability_ForgeOverdrive</defName>
    <label>forge overdrive</label>
    <description>Vent superheated Forge pressure, scorching nearby enemies while boosting attack tempo, movement, and fire immunity.</description>
    <iconPath>Inheritance/GeneIcons/INH_Ability_ForgeOverdrive</iconPath>
    <cooldownTicksRange>3600</cooldownTicksRange>
    <targetRequired>false</targetRequired>
    <displayGizmoWhileUndrafted>true</displayGizmoWhileUndrafted>
    <disableGizmoWhileUndrafted>false</disableGizmoWhileUndrafted>
    <hostile>false</hostile>
    <verbProperties>
      <verbClass>Verb_CastAbility</verbClass>
      <warmupTime>0.25</warmupTime>
      <requireLineOfSight>false</requireLineOfSight>
      <nonInterruptingSelfCast>true</nonInterruptingSelfCast>
      <targetParams>
        <canTargetSelf>true</canTargetSelf>
      </targetParams>
    </verbProperties>
    <comps>
      <li Class="Inheritance.Core.CompProperties_AbilityForgeOverdrive" />
    </comps>
  </AbilityDef>

  <AbilityDef>
    <defName>INH_Ability_FrostBastion</defName>
    <label>frost bastion</label>
    <description>Condense up to three crystalline frost barriers at the target point for instant cover while chilling nearby hostiles.</description>
    <iconPath>Inheritance/GeneIcons/INH_Ability_FrostBastion</iconPath>
    <cooldownTicksRange>3600</cooldownTicksRange>
    <displayGizmoWhileUndrafted>true</displayGizmoWhileUndrafted>
    <disableGizmoWhileUndrafted>false</disableGizmoWhileUndrafted>
    <hostile>false</hostile>
    <verbProperties>
      <verbClass>Verb_CastAbility</verbClass>
      <range>16</range>
      <warmupTime>0.35</warmupTime>
      <targetParams>
        <canTargetLocations>true</canTargetLocations>
        <canTargetPawns>true</canTargetPawns>
      </targetParams>
    </verbProperties>
    <comps>
      <li Class="Inheritance.Core.CompProperties_AbilityFrostBastion" />
    </comps>
  </AbilityDef>

  <AbilityDef>
    <defName>INH_Ability_TideBlink</defName>
    <label>tidal blink</label>
    <description>Surge instantaneously to a visible point up to 14 cells away, gaining a burst of evasion and movement speed on arrival.</description>
    <iconPath>Inheritance/GeneIcons/INH_Ability_TideBlink</iconPath>
    <cooldownTicksRange>2400</cooldownTicksRange>
    <displayGizmoWhileUndrafted>true</displayGizmoWhileUndrafted>
    <disableGizmoWhileUndrafted>false</disableGizmoWhileUndrafted>
    <hostile>false</hostile>
    <casterMustBeCapableOfViolence>false</casterMustBeCapableOfViolence>
    <verbProperties>
      <verbClass>Verb_CastAbility</verbClass>
      <range>14</range>
      <warmupTime>0.15</warmupTime>
      <targetParams>
        <canTargetLocations>true</canTargetLocations>
      </targetParams>
    </verbProperties>
    <comps>
      <li Class="Inheritance.Core.CompProperties_AbilityTideBlink" />
    </comps>
  </AbilityDef>

  <AbilityDef>
    <defName>INH_Ability_SkyMark</defName>
    <label>high-altitude mark</label>
    <description>Lock Skymark astrolabe optics onto an enemy, amplifying incoming damage on them by 30% while sharpening your own aim.</description>
    <iconPath>Inheritance/GeneIcons/INH_Ability_SkyMark</iconPath>
    <cooldownTicksRange>3000</cooldownTicksRange>
    <displayGizmoWhileUndrafted>true</displayGizmoWhileUndrafted>
    <disableGizmoWhileUndrafted>false</disableGizmoWhileUndrafted>
    <hostile>true</hostile>
    <verbProperties>
      <verbClass>Verb_CastAbility</verbClass>
      <range>28</range>
      <warmupTime>0.25</warmupTime>
      <targetParams>
        <canTargetLocations>true</canTargetLocations>
        <canTargetPawns>true</canTargetPawns>
      </targetParams>
    </verbProperties>
    <comps>
      <li Class="Inheritance.Core.CompProperties_AbilitySkyMark" />
    </comps>
  </AbilityDef>

  <AbilityDef>
    <defName>INH_Ability_FeatherGlide</defName>
    <label>feather glide</label>
    <description>Spread buoyant resonance pinions to glide rapidly across obstacles up to 12 cells away.</description>
    <iconPath>Inheritance/GeneIcons/INH_Ability_FeatherGlide</iconPath>
    <cooldownTicksRange>2400</cooldownTicksRange>
    <displayGizmoWhileUndrafted>true</displayGizmoWhileUndrafted>
    <disableGizmoWhileUndrafted>false</disableGizmoWhileUndrafted>
    <hostile>false</hostile>
    <casterMustBeCapableOfViolence>false</casterMustBeCapableOfViolence>
    <verbProperties>
      <verbClass>Verb_CastAbility</verbClass>
      <range>12</range>
      <warmupTime>0.20</warmupTime>
      <targetParams>
        <canTargetLocations>true</canTargetLocations>
      </targetParams>
    </verbProperties>
    <comps>
      <li Class="Inheritance.Core.CompProperties_AbilityFeatherGlide" />
    </comps>
  </AbilityDef>
</Defs>
'@
Write-Utf8File (Join-Path $CoreDir 'Defs\Inheritance_17\Stage15_SpeciesAbilities.xml') $abilitiesXml

# 2. Expanded 36 Functional Biotech Genes + 6 Racial Ability Genes (ALL gated MayRequire="Ludeon.RimWorld.Biotech")
$genesXml = @'
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <GeneCategoryDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_RacialAbilities</defName>
    <label>racial abilities</label>
    <displayPriorityInXenotype>548</displayPriorityInXenotype>
  </GeneCategoryDef>
  <GeneCategoryDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_ExpandedTraits</defName>
    <label>inheritance genetics</label>
    <displayPriorityInXenotype>549</displayPriorityInXenotype>
  </GeneCategoryDef>

  <!-- 6 Racial Active Ability Genes -->
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_Ability_MemoryWeight</defName>
    <label>memory weight resonance</label>
    <description>Grants the Starmound active ability Memory Weight, slowing hostiles and shielding allies.</description>
    <iconPath>Inheritance/GeneIcons/INH_Ability_MemoryWeight</iconPath>
    <displayCategory>INH_RacialAbilities</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <abilities><li>INH_Ability_MemoryWeight</li></abilities>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_Ability_RootMend</defName>
    <label>root-vein mending</label>
    <description>Grants the Irontree active ability Root-Vein Mend, stopping bleeding and healing nearby allies.</description>
    <iconPath>Inheritance/GeneIcons/INH_Ability_RootMend</iconPath>
    <displayCategory>INH_RacialAbilities</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <abilities><li>INH_Ability_RootMend</li></abilities>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_Ability_ForgeOverdrive</defName>
    <label>forge overdrive gland</label>
    <description>Grants the Forge active ability Forge Overdrive, unleashing a thermal pulse and attack tempo surge.</description>
    <iconPath>Inheritance/GeneIcons/INH_Ability_ForgeOverdrive</iconPath>
    <displayCategory>INH_RacialAbilities</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <abilities><li>INH_Ability_ForgeOverdrive</li></abilities>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_Ability_FrostBastion</defName>
    <label>frost bastion spire</label>
    <description>Grants the Whitecrown active ability Frost Bastion, raising temporary crystalline ice cover.</description>
    <iconPath>Inheritance/GeneIcons/INH_Ability_FrostBastion</iconPath>
    <displayCategory>INH_RacialAbilities</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <abilities><li>INH_Ability_FrostBastion</li></abilities>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_Ability_TideBlink</defName>
    <label>tidal blink stride</label>
    <description>Grants the Tidering active ability Tidal Blink, flashing instantaneously up to 14 cells with evasion boost.</description>
    <iconPath>Inheritance/GeneIcons/INH_Ability_TideBlink</iconPath>
    <displayCategory>INH_RacialAbilities</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <abilities><li>INH_Ability_TideBlink</li></abilities>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_Ability_SkyMark</defName>
    <label>high-altitude targeting</label>
    <description>Grants the Skymark active ability High-Altitude Mark, exposing a target to 30% extra damage while boosting accuracy.</description>
    <iconPath>Inheritance/GeneIcons/INH_Ability_SkyMark</iconPath>
    <displayCategory>INH_RacialAbilities</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <abilities><li>INH_Ability_SkyMark</li></abilities>
  </GeneDef>

  <!-- Group 1: Environmental Scaling & Photosynthesis (6) -->
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_Photosynthesis</defName>
    <label>photosynthetic skin</label>
    <description>Chlorophyll-rich dermis converts outdoor sunlight directly into nutrition, reducing food dependency.</description>
    <geneClass>Inheritance.Core.Gene_Photosynthesis</geneClass>
    <iconPath>Inheritance/GeneIcons/INH_Gene_Photosynthesis</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_CryoVitality</defName>
    <label>cryo vitality</label>
    <description>Sub-zero temperatures accelerate nerve conduction, boosting movement and work speed whenever ambient temperature is 0C or colder.</description>
    <geneClass>Inheritance.Core.Gene_EnvironmentScaling</geneClass>
    <iconPath>Inheritance/GeneIcons/INH_Gene_CryoVitality</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><ComfyTemperatureMin>-15</ComfyTemperatureMin></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_ThermalSurge</defName>
    <label>thermal surge</label>
    <description>High ambient temperatures supercharge Forge-derived metabolism, boosting work speed and melee strength at 28C or warmer.</description>
    <geneClass>Inheritance.Core.Gene_EnvironmentScaling</geneClass>
    <iconPath>Inheritance/GeneIcons/INH_Gene_ThermalSurge</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><ComfyTemperatureMax>15</ComfyTemperatureMax></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_HydroGlide</defName>
    <label>hydro glide</label>
    <description>Hydrophobic dermal micro-scales grant rapid movement and evasion in rain, marshes, mud, and water.</description>
    <geneClass>Inheritance.Core.Gene_EnvironmentScaling</geneClass>
    <iconPath>Inheritance/GeneIcons/INH_Gene_HydroGlide</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_SubterraneanFocus</defName>
    <label>subterranean focus</label>
    <description>Excels beneath stone roofs and dim light, accelerating mining and crafting while indoors or underground.</description>
    <geneClass>Inheritance.Core.Gene_EnvironmentScaling</geneClass>
    <iconPath>Inheritance/GeneIcons/INH_Gene_SubterraneanFocus</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_HighAltitudePoise</defName>
    <label>high-altitude poise</label>
    <description>Thrives beneath clear open skies, boosting ranged accuracy and research output outdoors in dry weather.</description>
    <geneClass>Inheritance.Core.Gene_EnvironmentScaling</geneClass>
    <iconPath>Inheritance/GeneIcons/INH_Gene_HighAltitudePoise</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
  </GeneDef>

  <!-- Group 2: Body Frame & Combat Archetypes (6) -->
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_TitanFrame</defName>
    <label>titan frame</label>
    <description>Dense bone structure grants tremendous melee power, carrying capacity, and 20% damage mitigation at higher caloric cost.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_TitanFrame</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>3</biostatCpx><biostatMet>-3</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <exclusionTags><li>INH_FrameArchetype</li></exclusionTags>
    <statFactors><IncomingDamageFactor>0.80</IncomingDamageFactor><MeleeDamageFactor>1.35</MeleeDamageFactor></statFactors>
    <statOffsets><CarryingCapacity>60</CarryingCapacity></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_NimbleFrame</defName>
    <label>nimble frame</label>
    <description>Feather-light skeletal build increases sprint speed and melee evasion at the cost of carrying weight.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_NimbleFrame</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <exclusionTags><li>INH_FrameArchetype</li></exclusionTags>
    <statOffsets><MoveSpeed>0.55</MoveSpeed><MeleeDodgeChance>12</MeleeDodgeChance><CarryingCapacity>-15</CarryingCapacity></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_StoneCarapace</defName>
    <label>mineral carapace</label>
    <description>Calcified sub-dermal plates provide built-in sharp, blunt, and heat armor at a slight mobility penalty.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_StoneCarapace</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>3</biostatCpx><biostatMet>-3</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><ArmorRating_Sharp>0.28</ArmorRating_Sharp><ArmorRating_Blunt>0.18</ArmorRating_Blunt><ArmorRating_Heat>0.20</ArmorRating_Heat><MoveSpeed>-0.15</MoveSpeed></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_UnstoppableCharge</defName>
    <label>unstoppable charge</label>
    <description>Eliminates hit-stagger slowdown and raises pain shock threshold by 20%.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_UnstoppableCharge</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statFactors><StaggerDurationFactor>0</StaggerDurationFactor></statFactors>
    <statOffsets><PainShockThreshold>0.20</PainShockThreshold></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_BattleAdrenaline</defName>
    <label>battle adrenaline</label>
    <description>Automatically floods the bloodstream with combat adrenaline when drafted or injured, raising speed, strike accuracy, and pain tolerance.</description>
    <geneClass>Inheritance.Core.Gene_BattleAdrenaline</geneClass>
    <iconPath>Inheritance/GeneIcons/INH_Gene_BattleAdrenaline</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_RegenMarrow</defName>
    <label>regenerative marrow</label>
    <description>Stem-rich marrow rapidly knits fresh wounds and slowly repairs permanent scars while out of combat.</description>
    <geneClass>Inheritance.Core.Gene_RegenMarrow</geneClass>
    <iconPath>Inheritance/GeneIcons/INH_Gene_RegenMarrow</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>3</biostatCpx><biostatMet>-3</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><InjuryHealingFactor>1.0</InjuryHealingFactor></statOffsets>
  </GeneDef>

  <!-- Group 3: Radiant, Winged, Mind & Charisma (6) -->
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_HaloResonance</defName>
    <label>halo resonance</label>
    <description>Projects a calm bio-psychic halo that improves work speed and mental resilience for nearby allies.</description>
    <geneClass>Inheritance.Core.Gene_HaloResonance</geneClass>
    <iconPath>Inheritance/GeneIcons/INH_Gene_HaloResonance</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>3</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_FeatherGlide</defName>
    <label>feather glide</label>
    <description>Grants the Feather Glide tactical leap ability and lightweight stride speed.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_FeatherGlide</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <abilities><li>INH_Ability_FeatherGlide</li></abilities>
    <statOffsets><MoveSpeed>0.20</MoveSpeed></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_HarmonicCharm</defName>
    <label>harmonic charm</label>
    <description>Warm voice harmonics enhance social impact, trade prices, and animal taming.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_HarmonicCharm</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><SocialImpact>0.40</SocialImpact><TradePriceImprovement>0.15</TradePriceImprovement><TameAnimalChance>0.30</TameAnimalChance></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_ArchivalMind</defName>
    <label>archival cognition</label>
    <description>Eidetic neural architecture dramatically accelerates research and global skill learning.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_ArchivalMind</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>3</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><ResearchSpeed>0.45</ResearchSpeed><GlobalLearningFactor>0.35</GlobalLearningFactor></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_PsychicBastion</defName>
    <label>psychic bastion</label>
    <description>Amplifies psychic sensitivity while reinforcing mental break resistance.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_PsychicBastion</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><PsychicSensitivity>0.50</PsychicSensitivity><MentalBreakThreshold>-0.15</MentalBreakThreshold></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_ArtisanHands</defName>
    <label>artisan hands</label>
    <description>Ultra-steady motor nerves accelerate general crafting, smithing, and construction speed.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_ArtisanHands</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><GeneralLaborSpeed>0.35</GeneralLaborSpeed><ConstructionSpeed>0.30</ConstructionSpeed></statOffsets>
  </GeneDef>

  <!-- Group 4: Swarm-Hybrid & Adaptive Mutation (6) -->
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_MineralDigestion</defName>
    <label>mineral digestion</label>
    <description>Bio-mineral gut flora neutralizes food poisoning, resists toxins, and slows hunger.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_MineralDigestion</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <foodPoisoningChanceFactor>0</foodPoisoningChanceFactor>
    <statOffsets><ToxicResistance>0.85</ToxicResistance></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_SwarmChitin</defName>
    <label>reduction chitin fusion</label>
    <description>Bio-mineral Reduction Swarm chitin plates reinforce skin with heavy armor and toxin immunity at a beauty cost.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_SwarmChitin</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>3</biostatCpx><biostatMet>-3</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><ArmorRating_Sharp>0.35</ArmorRating_Sharp><ArmorRating_Blunt>0.25</ArmorRating_Blunt><ToxicResistance>1.0</ToxicResistance><PawnBeauty>-1</PawnBeauty></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_ResonancePulse</defName>
    <label>reduction resonance vein</label>
    <description>Attunes neural pathways to Reduction Swarm harmonics, raising accuracy, reflexes, and mental stability.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_ResonancePulse</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><ShootingAccuracyPawn>4</ShootingAccuracyPawn><MeleeHitChance>4</MeleeHitChance><MentalBreakThreshold>-0.08</MentalBreakThreshold></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_UnstableAdaptation</defName>
    <label>unstable daily adaptation</label>
    <description>Mutable bio-mineral DNA shifts once per day between Fury, Swiftness, Craft, and Mending enhancements.</description>
    <geneClass>Inheritance.Core.Gene_UnstableAdaptation</geneClass>
    <iconPath>Inheritance/GeneIcons/INH_Gene_UnstableAdaptation</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_BioluminescentBlood</defName>
    <label>bioluminescent blood</label>
    <description>Phosphorescent clotting plasma accelerates natural healing and immune response.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_BioluminescentBlood</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><InjuryHealingFactor>0.75</InjuryHealingFactor><ImmunityGainSpeed>0.25</ImmunityGainSpeed></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_OvermindSpark</defName>
    <label>overmind spark</label>
    <description>Rare apex resonance strand elevating combat mitigation, psychic sensitivity, learning, and healing.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_OvermindSpark</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>4</biostatCpx><biostatMet>-4</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statFactors><IncomingDamageFactor>0.85</IncomingDamageFactor></statFactors>
    <statOffsets><PsychicSensitivity>0.40</PsychicSensitivity><GlobalLearningFactor>0.30</GlobalLearningFactor><InjuryHealingFactor>1.0</InjuryHealingFactor></statOffsets>
  </GeneDef>

  <!-- Group 5: Colony Specialists (6) -->
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_TirelessCraft</defName>
    <label>tireless rhythm</label>
    <description>Deep micro-rest cycles reduce sleep fall rate by 40%.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_TirelessCraft</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statFactors><RestFallRateFactor>0.60</RestFallRateFactor></statFactors>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_MasterChef</defName>
    <label>inherited palate</label>
    <description>Refined olfactory nerves boost cooking speed by 50% and sharply reduce food poisoning risk.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_MasterChef</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>1</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><CookSpeed>0.50</CookSpeed></statOffsets>
    <statFactors><FoodPoisonChance>0.25</FoodPoisonChance></statFactors>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_GreenThumb</defName>
    <label>verdant touch</label>
    <description>Intuitive botanical sympathy increases plant work speed and harvest yield.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_GreenThumb</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><PlantWorkSpeed>0.40</PlantWorkSpeed><PlantHarvestYield>0.25</PlantHarvestYield></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_FieldSurgeon</defName>
    <label>field surgeon reflexes</label>
    <description>Micro-tremor suppression boosts medical tend quality and surgical success.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_FieldSurgeon</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><MedicalTendQuality>0.25</MedicalTendQuality><MedicalSurgerySuccessChance>0.15</MedicalSurgerySuccessChance></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_CaravanStrider</defName>
    <label>road strider</label>
    <description>Long-distance endurance raises carrying capacity and overland movement speed.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_CaravanStrider</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><CarryingCapacity>40</CarryingCapacity><MoveSpeed>0.35</MoveSpeed></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_NobleBearing</defName>
    <label>noble bearing</label>
    <description>Regal posture and clear diction raise personal beauty and diplomatic negotiation ability.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_NobleBearing</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>2</biostatCpx><biostatMet>-1</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><PawnBeauty>2</PawnBeauty><NegotiationAbility>0.25</NegotiationAbility></statOffsets>
  </GeneDef>

  <!-- Group 6: Metabolic Tradeoffs (+2 / +3 Metabolism for Gene-Modding Builds, 6) -->
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_SunlightSensitivity</defName>
    <label>photophobia</label>
    <description>Light-sensitive retinas reduce aiming speed slightly in exchange for +2 metabolic efficiency.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_SunlightSensitivity</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>1</biostatCpx><biostatMet>2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><AimingDelayFactor>0.15</AimingDelayFactor><ShootingAccuracyPawn>-2</ShootingAccuracyPawn></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_BrittleBones</defName>
    <label>fragile bones</label>
    <description>Hollow low-density bones increase incoming damage by 20% in exchange for +3 metabolic efficiency.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_BrittleBones</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>1</biostatCpx><biostatMet>3</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statFactors><IncomingDamageFactor>1.20</IncomingDamageFactor></statFactors>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_HeavySlumber</defName>
    <label>heavy slumber</label>
    <description>Deep restorative cycles require 35% more sleep in exchange for +2 metabolic efficiency.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_HeavySlumber</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>1</biostatCpx><biostatMet>2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statFactors><RestFallRateFactor>1.35</RestFallRateFactor></statFactors>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_ColdBlooded</defName>
    <label>ectothermic chill</label>
    <description>Narrow comfortable temperature band in exchange for +2 metabolic efficiency.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_ColdBlooded</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>1</biostatCpx><biostatMet>2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><ComfyTemperatureMin>10</ComfyTemperatureMin><ComfyTemperatureMax>-6</ComfyTemperatureMax></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_ClumsyFingers</defName>
    <label>clumsy fingers</label>
    <description>Stiff finger joints slow fine work by 20% in exchange for +2 metabolic efficiency.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_ClumsyFingers</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>1</biostatCpx><biostatMet>2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><WorkSpeedGlobal>-0.20</WorkSpeedGlobal></statOffsets>
  </GeneDef>
  <GeneDef MayRequire="Ludeon.RimWorld.Biotech">
    <defName>INH_Gene_SolitarySoul</defName>
    <label>solitary temperament</label>
    <description>Reserved demeanor lowers social impact and negotiation in exchange for +2 metabolic efficiency.</description>
    <iconPath>Inheritance/GeneIcons/INH_Gene_SolitarySoul</iconPath>
    <displayCategory>INH_ExpandedTraits</displayCategory>
    <biostatCpx>1</biostatCpx><biostatMet>2</biostatMet>
    <canGenerateInGeneSet>true</canGenerateInGeneSet><passOnDirectly>true</passOnDirectly>
    <statOffsets><SocialImpact>-0.35</SocialImpact><NegotiationAbility>-0.20</NegotiationAbility></statOffsets>
  </GeneDef>
</Defs>
'@
Write-Utf8File (Join-Path $CoreDir 'Defs\Inheritance_17\Stage15_ExpandedGenes36.xml') $genesXml

# 3. Auto-wire 6 Racial Ability Genes + 1 Signature Environmental Gene into the 6 Canonical Xenotypes
$xenoPath = Join-Path $CoreDir 'Defs\Inheritance_17\Xenotypes_16.xml'
if (Test-Path -LiteralPath $xenoPath) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $doc = New-Object System.Xml.XmlDocument
    $doc.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($xenoPath, $settings)
    try { $doc.Load($reader) } finally { $reader.Close() }

    $xenoExtras = @{
        'INH_Xeno_Starmound'  = @('INH_Gene_Ability_MemoryWeight', 'INH_Gene_SubterraneanFocus')
        'INH_Xeno_Irontree'   = @('INH_Gene_Ability_RootMend', 'INH_Gene_Photosynthesis')
        'INH_Xeno_Forge'      = @('INH_Gene_Ability_ForgeOverdrive', 'INH_Gene_ThermalSurge')
        'INH_Xeno_Whitecrown' = @('INH_Gene_Ability_FrostBastion', 'INH_Gene_CryoVitality')
        'INH_Xeno_Tidering'   = @('INH_Gene_Ability_TideBlink', 'INH_Gene_HydroGlide')
        'INH_Xeno_Skymark'    = @('INH_Gene_Ability_SkyMark', 'INH_Gene_HighAltitudePoise')
    }
    $xChanged = $false
    foreach ($xn in $doc.SelectNodes('/Defs/XenotypeDef')) {
        $dn = [string]$xn.defName
        if (-not $xenoExtras.ContainsKey($dn)) { continue }
        $genesNode = $xn.SelectSingleNode('genes')
        if ($null -eq $genesNode) { continue }
        $existing = @()
        foreach ($li in $genesNode.SelectNodes('li')) { $existing += $li.InnerText.Trim() }
        foreach ($g in $xenoExtras[$dn]) {
            if ($existing -notcontains $g) {
                $el = $doc.CreateElement('li')
                $el.InnerText = $g
                [void]$genesNode.AppendChild($el)
                $xChanged = $true
            }
        }
    }
    if ($xChanged) {
        $ws = New-Object System.Xml.XmlWriterSettings
        $ws.Indent = $true; $ws.Encoding = $utf8
        $wr = [System.Xml.XmlWriter]::Create($xenoPath, $ws)
        try { $doc.Save($wr) } finally { $wr.Close() }
    }
}

# 4. Japanese DefInjected (Core-safe for Ability/Hediff/Thing; Compat\Biotech for Gene/GeneCategory)
$jaAbilities = @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Ability_MemoryWeight.label>記憶の重圧</INH_Ability_MemoryWeight.label>
  <INH_Ability_MemoryWeight.description>星墓の共鳴波を放ち、範囲内の敵を強く減速させつつ周囲の味方に硬質防御障壁を張る。</INH_Ability_MemoryWeight.description>
  <INH_Ability_RootMend.label>根脈の癒し</INH_Ability_RootMend.label>
  <INH_Ability_RootMend.description>鉄樹の共生樹液を広げ、周囲の味方全員の出血を即座に止血し自然治癒を大きく高める。</INH_Ability_RootMend.description>
  <INH_Ability_ForgeOverdrive.label>過熱噴射</INH_Ability_ForgeOverdrive.label>
  <INH_Ability_ForgeOverdrive.description>炉の超高熱圧を解放し、周囲の敵を焼き払いながら自身の攻撃速度・移動・耐熱を大きく引き上げる。</INH_Ability_ForgeOverdrive.description>
  <INH_Ability_FrostBastion.label>霜壁展開</INH_Ability_FrostBastion.label>
  <INH_Ability_FrostBastion.description>指定地点に最大3枚の一時的な氷晶障壁を立ち上げ、付近の敵に凍傷スロウを与える。</INH_Ability_FrostBastion.description>
  <INH_Ability_TideBlink.label>潮流跳躍</INH_Ability_TideBlink.label>
  <INH_Ability_TideBlink.description>視界内の最大14マス先へ瞬時に跳躍し、着地直後の回避率と移動速度を大きく高める。</INH_Ability_TideBlink.description>
  <INH_Ability_SkyMark.label>高空照準</INH_Ability_SkyMark.label>
  <INH_Ability_SkyMark.description>空標の天測光学で敵1体を捕捉し、被ダメージを30%増やしつつ自身の射撃精度を高める。</INH_Ability_SkyMark.description>
  <INH_Ability_FeatherGlide.label>翼翔滑空</INH_Ability_FeatherGlide.label>
  <INH_Ability_FeatherGlide.description>気流を掴んで最大12マス先へ軽やかに跳躍滑空する。</INH_Ability_FeatherGlide.description>
</LanguageData>
'@
Write-Utf8File (Join-Path $CoreDir 'Languages\Japanese\DefInjected\AbilityDef\Stage15_SpeciesAbilities_JA.xml') $jaAbilities

$jaFrostThing = @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Building_FrostWallTemp.label>氷晶障壁</INH_Building_FrostWallTemp.label>
  <INH_Building_FrostWallTemp.description>白冠の種族技で一時的に立ち上げられた結晶氷の遮蔽壁。時間経過で自然に昇華する。</INH_Building_FrostWallTemp.description>
</LanguageData>
'@
Write-Utf8File (Join-Path $CoreDir 'Languages\Japanese\DefInjected\ThingDef\Stage15_SpeciesAbilities_JA.xml') $jaFrostThing

$jaHediffs = @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Hediff_MemoryWeightDebuff.label>記憶の重圧</INH_Hediff_MemoryWeightDebuff.label>
  <INH_Hediff_MemoryWeightDebuff.description>星墓の重力共鳴により移動と照準が大きく鈍っている。</INH_Hediff_MemoryWeightDebuff.description>
  <INH_Hediff_MemoryWeightBuff.label>記憶障壁</INH_Hediff_MemoryWeightBuff.label>
  <INH_Hediff_MemoryWeightBuff.description>星墓の共鳴守護により被ダメージが軽減されている。</INH_Hediff_MemoryWeightBuff.description>
  <INH_Hediff_RootMendBuff.label>根脈再生</INH_Hediff_RootMendBuff.label>
  <INH_Hediff_RootMendBuff.description>鉄樹の癒しにより痛みが和らぎ、負傷の回復が大幅に加速している。</INH_Hediff_RootMendBuff.description>
  <INH_Hediff_ForgeOverdrive.label>過熱噴射</INH_Hediff_ForgeOverdrive.label>
  <INH_Hediff_ForgeOverdrive.description>超高熱活性により射撃・近接テンポと移動速度が大きく上昇し炎を弾く。</INH_Hediff_ForgeOverdrive.description>
  <INH_Hediff_FrostSlow.label>氷晶凍傷</INH_Hediff_FrostSlow.label>
  <INH_Hediff_FrostSlow.description>白冠の冷気により移動速度と回避が低下している。</INH_Hediff_FrostSlow.description>
  <INH_Hediff_TideBlinkBuff.label>潮流残像</INH_Hediff_TideBlinkBuff.label>
  <INH_Hediff_TideBlinkBuff.description>水流の残像を纏い、回避率と移動速度が大きく上昇している。</INH_Hediff_TideBlinkBuff.description>
  <INH_Hediff_SkyMarkFocus.label>高空精密照準</INH_Hediff_SkyMarkFocus.label>
  <INH_Hediff_SkyMarkFocus.description>空標の光学同期により射撃精度と照準速度が大きく上昇している。</INH_Hediff_SkyMarkFocus.description>
  <INH_Hediff_SkyMarkLock.label>空標ロック</INH_Hediff_SkyMarkLock.label>
  <INH_Hediff_SkyMarkLock.description>弱点捕捉されており、受けるすべてのダメージが30%増加する。</INH_Hediff_SkyMarkLock.description>
  <INH_Hediff_FeatherGlideBuff.label>滑空追い風</INH_Hediff_FeatherGlideBuff.label>
  <INH_Hediff_FeatherGlideBuff.description>滑空直後の気流に乗り移動速度が上昇している。</INH_Hediff_FeatherGlideBuff.description>
  <INH_Hediff_PhotosynthesisGlow.label>光合成活性</INH_Hediff_PhotosynthesisGlow.label>
  <INH_Hediff_PhotosynthesisGlow.description>日光を浴びて栄養と集中力が保たれている。</INH_Hediff_PhotosynthesisGlow.description>
  <INH_Hediff_BattleAdrenaline.label>戦闘高揚</INH_Hediff_BattleAdrenaline.label>
  <INH_Hediff_BattleAdrenaline.description>戦闘アドレナリンにより痛み耐性・移動・命中が向上している。</INH_Hediff_BattleAdrenaline.description>
  <INH_Hediff_HaloAura.label>光輪共鳴</INH_Hediff_HaloAura.label>
  <INH_Hediff_HaloAura.description>穏やかな光輪の共鳴により作業速度と精神の安定が高まっている。</INH_Hediff_HaloAura.description>
  <INH_Hediff_Adapt_Fury.label>日替わり適応：戦意</INH_Hediff_Adapt_Fury.label>
  <INH_Hediff_Adapt_Fury.description>本日の細胞変異は近接火力と射撃精度を強化している。</INH_Hediff_Adapt_Fury.description>
  <INH_Hediff_Adapt_Swift.label>日替わり適応：迅速</INH_Hediff_Adapt_Swift.label>
  <INH_Hediff_Adapt_Swift.description>本日の細胞変異は移動速度と回避を強化している。</INH_Hediff_Adapt_Swift.description>
  <INH_Hediff_Adapt_Craft.label>日替わり適応：匠技</INH_Hediff_Adapt_Craft.label>
  <INH_Hediff_Adapt_Craft.description>本日の細胞変異は全般的な作業速度を強化している。</INH_Hediff_Adapt_Craft.description>
  <INH_Hediff_Adapt_Mend.label>日替わり適応：治癒</INH_Hediff_Adapt_Mend.label>
  <INH_Hediff_Adapt_Mend.description>本日の細胞変異は自然治癒と免疫力を強化している。</INH_Hediff_Adapt_Mend.description>
  <INH_Hediff_CryoSurge.label>極寒活性</INH_Hediff_CryoSurge.label>
  <INH_Hediff_CryoSurge.description>氷点下の冷気により移動速度と作業効率が大きく向上している。</INH_Hediff_CryoSurge.description>
  <INH_Hediff_ThermalSurge.label>灼熱活性</INH_Hediff_ThermalSurge.label>
  <INH_Hediff_ThermalSurge.description>高温環境により作業速度と近接威力が大きく向上している。</INH_Hediff_ThermalSurge.description>
  <INH_Hediff_HydroGlide.label>水陸滑走</INH_Hediff_HydroGlide.label>
  <INH_Hediff_HydroGlide.description>雨天・水辺の潤いにより移動速度と回避が大きく向上している。</INH_Hediff_HydroGlide.description>
  <INH_Hediff_SubterraneanFocus.label>地中集中</INH_Hediff_SubterraneanFocus.label>
  <INH_Hediff_SubterraneanFocus.description>屋根下・暗所で採掘速度と作業効率が向上している。</INH_Hediff_SubterraneanFocus.description>
  <INH_Hediff_HighAltitudePoise.label>高空順応</INH_Hediff_HighAltitudePoise.label>
  <INH_Hediff_HighAltitudePoise.description>晴天の屋外で射撃精度と研究速度が向上している。</INH_Hediff_HighAltitudePoise.description>
  <INH_Hediff_NationalHeroAura.label>六国英雄の矜持</INH_Hediff_NationalHeroAura.label>
  <INH_Hediff_NationalHeroAura.description>各国を代表する英雄ならではの不屈の戦闘感覚と精神力。</INH_Hediff_NationalHeroAura.description>
</LanguageData>
'@
Write-Utf8File (Join-Path $CoreDir 'Languages\Japanese\DefInjected\HediffDef\Stage15_SpeciesAbilities_JA.xml') $jaHediffs

$jaGeneCats = @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_RacialAbilities.label>種族固有技</INH_RacialAbilities.label>
  <INH_ExpandedTraits.label>継承拡張遺伝子</INH_ExpandedTraits.label>
</LanguageData>
'@
Write-Utf8File (Join-Path $CoreDir 'Compat\Biotech\Languages\Japanese\DefInjected\GeneCategoryDef\Stage15_ExpandedGenes36_JA.xml') $jaGeneCats

$jaGenes = @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Gene_Ability_MemoryWeight.label>種族技：記憶の重圧</INH_Gene_Ability_MemoryWeight.label>
  <INH_Gene_Ability_MemoryWeight.description>星墓の民の固有アクティブ技《記憶の重圧》を使用できる。</INH_Gene_Ability_MemoryWeight.description>
  <INH_Gene_Ability_RootMend.label>種族技：根脈の癒し</INH_Gene_Ability_RootMend.label>
  <INH_Gene_Ability_RootMend.description>鉄樹の民の固有アクティブ技《根脈の癒し》を使用できる。</INH_Gene_Ability_RootMend.description>
  <INH_Gene_Ability_ForgeOverdrive.label>種族技：過熱噴射</INH_Gene_Ability_ForgeOverdrive.label>
  <INH_Gene_Ability_ForgeOverdrive.description>炉の民の固有アクティブ技《過熱噴射》を使用できる。</INH_Gene_Ability_ForgeOverdrive.description>
  <INH_Gene_Ability_FrostBastion.label>種族技：霜壁展開</INH_Gene_Ability_FrostBastion.label>
  <INH_Gene_Ability_FrostBastion.description>白冠の民の固有アクティブ技《霜壁展開》を使用できる。</INH_Gene_Ability_FrostBastion.description>
  <INH_Gene_Ability_TideBlink.label>種族技：潮流跳躍</INH_Gene_Ability_TideBlink.label>
  <INH_Gene_Ability_TideBlink.description>潮環の民の固有アクティブ技《潮流跳躍》を使用できる。</INH_Gene_Ability_TideBlink.description>
  <INH_Gene_Ability_SkyMark.label>種族技：高空照準</INH_Gene_Ability_SkyMark.label>
  <INH_Gene_Ability_SkyMark.description>空標の民の固有アクティブ技《高空照準》を使用できる。</INH_Gene_Ability_SkyMark.description>
  <INH_Gene_Photosynthesis.label>光合成代謝</INH_Gene_Photosynthesis.label>
  <INH_Gene_Photosynthesis.description>屋外の日光を浴びている間、飢餓が自然に回復する植物共鳴遺伝子。</INH_Gene_Photosynthesis.description>
  <INH_Gene_CryoVitality.label>極寒活性</INH_Gene_CryoVitality.label>
  <INH_Gene_CryoVitality.description>気温0℃以下の極寒環境で移動速度と作業速度が大きく上昇する。</INH_Gene_CryoVitality.description>
  <INH_Gene_ThermalSurge.label>灼熱活性</INH_Gene_ThermalSurge.label>
  <INH_Gene_ThermalSurge.description>気温28℃以上の高温環境で作業速度と近接威力が大きく上昇する。</INH_Gene_ThermalSurge.description>
  <INH_Gene_HydroGlide.label>水陸自在</INH_Gene_HydroGlide.label>
  <INH_Gene_HydroGlide.description>雨天や水辺・湿地で移動速度と回避が大きく加速する。</INH_Gene_HydroGlide.description>
  <INH_Gene_SubterraneanFocus.label>地中順応</INH_Gene_SubterraneanFocus.label>
  <INH_Gene_SubterraneanFocus.description>屋根の下や暗所で採掘・作業速度が大きく向上する。</INH_Gene_SubterraneanFocus.description>
  <INH_Gene_HighAltitudePoise.label>高空順応</INH_Gene_HighAltitudePoise.label>
  <INH_Gene_HighAltitudePoise.description>晴れた屋外で射撃精度と研究速度が向上する。</INH_Gene_HighAltitudePoise.description>
  <INH_Gene_TitanFrame.label>巨躯骨格</INH_Gene_TitanFrame.label>
  <INH_Gene_TitanFrame.description>被ダメージ-20%・近接威力1.35倍・運搬+60を得る重装骨格遺伝子。</INH_Gene_TitanFrame.description>
  <INH_Gene_NimbleFrame.label>軽捷骨格</INH_Gene_NimbleFrame.label>
  <INH_Gene_NimbleFrame.description>移動速度+0.55・回避+12を得る高機動骨格遺伝子（運搬-15）。</INH_Gene_NimbleFrame.description>
  <INH_Gene_StoneCarapace.label>鉱殻皮膚</INH_Gene_StoneCarapace.label>
  <INH_Gene_StoneCarapace.description>皮膚下の鉱物層により自然装甲（斬28%/打18%/熱20%）を得る。</INH_Gene_StoneCarapace.description>
  <INH_Gene_UnstoppableCharge.label>不屈の突貫</INH_Gene_UnstoppableCharge.label>
  <INH_Gene_UnstoppableCharge.description>被弾時の足止め減速を完全無効化し、痛み耐性を+20%高める。</INH_Gene_UnstoppableCharge.description>
  <INH_Gene_BattleAdrenaline.label>戦闘高揚</INH_Gene_BattleAdrenaline.label>
  <INH_Gene_BattleAdrenaline.description>徴兵中または負傷時に自動でアドレナリン強化が発動する。</INH_Gene_BattleAdrenaline.description>
  <INH_Gene_RegenMarrow.label>再生骨髄</INH_Gene_RegenMarrow.label>
  <INH_Gene_RegenMarrow.description>戦闘外で負傷を高速自動治癒し、古傷も徐々に修復する。</INH_Gene_RegenMarrow.description>
  <INH_Gene_HaloResonance.label>光輪共鳴</INH_Gene_HaloResonance.label>
  <INH_Gene_HaloResonance.description>周囲の味方に作業速度+10%・精神安定の穏やかな光輪オーラを広げる。</INH_Gene_HaloResonance.description>
  <INH_Gene_FeatherGlide.label>翼翔滑空</INH_Gene_FeatherGlide.label>
  <INH_Gene_FeatherGlide.description>軽快な移動速度に加え、障害物を飛び越える《翼翔滑空》技を得る。</INH_Gene_FeatherGlide.description>
  <INH_Gene_HarmonicCharm.label>調和の愛嬌</INH_Gene_HarmonicCharm.label>
  <INH_Gene_HarmonicCharm.description>社交影響+40%・交易価格+15%・動物調教+30%をもたらす調和気質。</INH_Gene_HarmonicCharm.description>
  <INH_Gene_ArchivalMind.label>継承記憶脳</INH_Gene_ArchivalMind.label>
  <INH_Gene_ArchivalMind.description>研究速度+45%・学習速度+35%をもたらす高精度記憶神経。</INH_Gene_ArchivalMind.description>
  <INH_Gene_PsychicBastion.label>精神防壁</INH_Gene_PsychicBastion.label>
  <INH_Gene_PsychicBastion.description>精神感応+50%を得つつ精神崩壊の限界を-15%引き下げる。</INH_Gene_PsychicBastion.description>
  <INH_Gene_ArtisanHands.label>匠の指先</INH_Gene_ArtisanHands.label>
  <INH_Gene_ArtisanHands.description>一般工作+35%・建築速度+30%をもたらす精密な手先。</INH_Gene_ArtisanHands.description>
  <INH_Gene_MineralDigestion.label>鉱物代謝</INH_Gene_MineralDigestion.label>
  <INH_Gene_MineralDigestion.description>食中毒を完全無効化し、毒耐性+85%を得る生物鉱物胃腸。</INH_Gene_MineralDigestion.description>
  <INH_Gene_SwarmChitin.label>還元甲殻融合</INH_Gene_SwarmChitin.label>
  <INH_Gene_SwarmChitin.description>還元群の硬殻を融合し、高い自然装甲と完全毒耐性を得る（美観-1）。</INH_Gene_SwarmChitin.description>
  <INH_Gene_ResonancePulse.label>還元共鳴脈</INH_Gene_ResonancePulse.label>
  <INH_Gene_ResonancePulse.description>還元群の共鳴波形を取り込み、射撃・近接命中と精神安定を高める。</INH_Gene_ResonancePulse.description>
  <INH_Gene_UnstableAdaptation.label>不安定日替わり適応</INH_Gene_UnstableAdaptation.label>
  <INH_Gene_UnstableAdaptation.description>1日ごとにランダムな細胞強化（戦意・迅速・匠技・治癒）へ切り替わる変異遺伝子。</INH_Gene_UnstableAdaptation.description>
  <INH_Gene_BioluminescentBlood.label>発光体液</INH_Gene_BioluminescentBlood.label>
  <INH_Gene_BioluminescentBlood.description>燐光を帯びた体液により自然治癒+75%・免疫獲得+25%を得る。</INH_Gene_BioluminescentBlood.description>
  <INH_Gene_OvermindSpark.label>原初共鳴因子</INH_Gene_OvermindSpark.label>
  <INH_Gene_OvermindSpark.description>極めて希少な最上位遺伝子。被ダメ軽減・精神感応・学習・再生を総底上げする。</INH_Gene_OvermindSpark.description>
  <INH_Gene_TirelessCraft.label>不眠の職人気質</INH_Gene_TirelessCraft.label>
  <INH_Gene_TirelessCraft.description>効率的な浅眠周期により睡眠欲求の減少を40%抑える。</INH_Gene_TirelessCraft.description>
  <INH_Gene_MasterChef.label>継承味覚</INH_Gene_MasterChef.label>
  <INH_Gene_MasterChef.description>調理速度+50%、食中毒発生率を4分の1まで抑える。</INH_Gene_MasterChef.description>
  <INH_Gene_GreenThumb.label>豊穣の指</INH_Gene_GreenThumb.label>
  <INH_Gene_GreenThumb.description>農作業速度+40%・収穫量+25%をもたらす栽培特化遺伝子。</INH_Gene_GreenThumb.description>
  <INH_Gene_FieldSurgeon.label>戦場医術</INH_Gene_FieldSurgeon.label>
  <INH_Gene_FieldSurgeon.description>治療品質+25%・手術成功率+15%をもたらす精密医療遺伝子。</INH_Gene_FieldSurgeon.description>
  <INH_Gene_CaravanStrider.label>街道踏破</INH_Gene_CaravanStrider.label>
  <INH_Gene_CaravanStrider.description>運搬+40・移動速度+0.35をもたらす長距離行軍遺伝子。</INH_Gene_CaravanStrider.description>
  <INH_Gene_NobleBearing.label>貴族の佇まい</INH_Gene_NobleBearing.label>
  <INH_Gene_NobleBearing.description>美観+2・外交交渉力+25%をもたらす気品ある所作。</INH_Gene_NobleBearing.description>
  <INH_Gene_SunlightSensitivity.label>羞明体質</INH_Gene_SunlightSensitivity.label>
  <INH_Gene_SunlightSensitivity.description>強い光に弱く照準がやや鈍る代わりに、代謝効率+2を得る。</INH_Gene_SunlightSensitivity.description>
  <INH_Gene_BrittleBones.label>脆骨体質</INH_Gene_BrittleBones.label>
  <INH_Gene_BrittleBones.description>被ダメージが20%増える代わりに、代謝効率+3を得る。</INH_Gene_BrittleBones.description>
  <INH_Gene_HeavySlumber.label>深眠体質</INH_Gene_HeavySlumber.label>
  <INH_Gene_HeavySlumber.description>必要な睡眠時間が増える代わりに、代謝効率+2を得る。</INH_Gene_HeavySlumber.description>
  <INH_Gene_ColdBlooded.label>変温代謝</INH_Gene_ColdBlooded.label>
  <INH_Gene_ColdBlooded.description>快適温度帯が狭まる代わりに、代謝効率+2を得る。</INH_Gene_ColdBlooded.description>
  <INH_Gene_ClumsyFingers.label>不器用な指先</INH_Gene_ClumsyFingers.label>
  <INH_Gene_ClumsyFingers.description>作業速度が20%下がる代わりに、代謝効率+2を得る。</INH_Gene_ClumsyFingers.description>
  <INH_Gene_SolitarySoul.label>孤高気質</INH_Gene_SolitarySoul.label>
  <INH_Gene_SolitarySoul.description>社交と交渉力が下がる代わりに、代謝効率+2を得る。</INH_Gene_SolitarySoul.description>
</LanguageData>
'@
Write-Utf8File (Join-Path $CoreDir 'Compat\Biotech\Languages\Japanese\DefInjected\GeneDef\Stage15_ExpandedGenes36_JA.xml') $jaGenes

Write-Host "[4k/5] Wired Stage 15 Species Abilities (7), Expanded Genes (6+36), Xenotypes, and JA DefInjected."
