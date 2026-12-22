param(
    [Parameter(Mandatory=$true)][string]$CoreDir,
    [Parameter(Mandatory=$true)][string]$WorldDir
)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Write-Utf8File([string]$fullPath, [string]$content) {
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($fullPath)) | Out-Null
    [IO.File]::WriteAllText($fullPath, $content, $utf8)
}

# 1. Six Cultural Animals + 6 Unique Animal Products
$animalsXml = @'
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <!-- 6 Unique Animal Products -->
  <ThingDef ParentName="ResourceBase">
    <defName>INH_Prod_StoneScale</defName>
    <label>stone-tortoise scale</label>
    <description>Layered mineral scales shed by Starmound stone tortoises. Prized for armor reinforcement and high-value trade.</description>
    <graphicData><texPath>Inheritance/Stage15/Products/INH_Prod_StoneScale</texPath><graphicClass>Graphic_Single</graphicClass></graphicData>
    <statBases><MarketValue>18</MarketValue><Mass>0.4</Mass><Flammability>0.1</Flammability></statBases>
    <thingCategories><li>ResourcesRaw</li></thingCategories>
  </ThingDef>
  <ThingDef ParentName="ResourceBase">
    <defName>INH_Prod_BarkTruffle</defName>
    <label>bark-stag truffle</label>
    <description>Fragrant medicinal fungi harvested from the antlers of Irontree bark stags.</description>
    <graphicData><texPath>Inheritance/Stage15/Products/INH_Prod_BarkTruffle</texPath><graphicClass>Graphic_Single</graphicClass></graphicData>
    <statBases><MarketValue>16</MarketValue><Mass>0.2</Mass><Flammability>0.6</Flammability></statBases>
    <thingCategories><li>ResourcesRaw</li></thingCategories>
  </ThingDef>
  <ThingDef ParentName="ResourceBase">
    <defName>INH_Prod_EmberPelt</defName>
    <label>ember-hound pelt</label>
    <description>Heat-resistant metallic bristle pelt brushed from Forge ember hounds.</description>
    <graphicData><texPath>Inheritance/Stage15/Products/INH_Prod_EmberPelt</texPath><graphicClass>Graphic_Single</graphicClass></graphicData>
    <statBases><MarketValue>20</MarketValue><Mass>0.35</Mass><Flammability>0.05</Flammability></statBases>
    <thingCategories><li>ResourcesRaw</li></thingCategories>
  </ThingDef>
  <ThingDef ParentName="ResourceBase">
    <defName>INH_Prod_FrostFleece</defName>
    <label>frost-wolf fleece</label>
    <description>Lustrous snow-white winter coat sheared from Whitecrown frost wolves.</description>
    <graphicData><texPath>Inheritance/Stage15/Products/INH_Prod_FrostFleece</texPath><graphicClass>Graphic_Single</graphicClass></graphicData>
    <statBases><MarketValue>20</MarketValue><Mass>0.3</Mass><Flammability>0.5</Flammability></statBases>
    <thingCategories><li>ResourcesRaw</li></thingCategories>
  </ThingDef>
  <ThingDef ParentName="ResourceBase">
    <defName>INH_Prod_TideEgg</defName>
    <label>tide-drake pearl egg</label>
    <description>Opalescent culinary delicacy laid by Tidering amphibious drakes.</description>
    <graphicData><texPath>Inheritance/Stage15/Products/INH_Prod_TideEgg</texPath><graphicClass>Graphic_Single</graphicClass></graphicData>
    <statBases><MarketValue>15</MarketValue><Mass>0.4</Mass><Flammability>0.2</Flammability></statBases>
    <thingCategories><li>ResourcesRaw</li></thingCategories>
  </ThingDef>
  <ThingDef ParentName="ResourceBase">
    <defName>INH_Prod_SkyPlume</defName>
    <label>skymark roc plume</label>
    <description>Ultralight iridescent flight feathers molted by Skymark wind rocs.</description>
    <graphicData><texPath>Inheritance/Stage15/Products/INH_Prod_SkyPlume</texPath><graphicClass>Graphic_Single</graphicClass></graphicData>
    <statBases><MarketValue>22</MarketValue><Mass>0.12</Mass><Flammability>0.6</Flammability></statBases>
    <thingCategories><li>ResourcesRaw</li></thingCategories>
  </ThingDef>

  <!-- 1. Starmound Stone Tortoise -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_StoneTortoise</defName>
    <label>stone tortoise</label>
    <description>Armored Starmound pack reptile with dense mineral plates. Slow but nearly impervious to small arms and capable of hauling heavy caravan loads.</description>
    <statBases>
      <MoveSpeed>3.0</MoveSpeed>
      <MarketValue>620</MarketValue>
      <ComfyTemperatureMin>-20</ComfyTemperatureMin>
      <ComfyTemperatureMax>55</ComfyTemperatureMax>
      <ArmorRating_Sharp>0.65</ArmorRating_Sharp>
      <ArmorRating_Blunt>0.50</ArmorRating_Blunt>
      <FilthRate>2</FilthRate>
      <Wildness>0.35</Wildness>
    </statBases>
    <comps>
      <li Class="CompProperties_Shearable">
        <woolDef>INH_Prod_StoneScale</woolDef>
        <shearIntervalDays>10</shearIntervalDays>
        <woolAmount>22</woolAmount>
      </li>
    </comps>
    <tools>
      <li><label>beak</label><capacities><li>Bite</li></capacities><power>14</power><cooldownTime>2.2</cooldownTime><linkedBodyPartsGroup>TurtleBeakAttackTool</linkedBodyPartsGroup></li>
      <li><label>head</label><capacities><li>Blunt</li></capacities><power>10</power><cooldownTime>2.0</cooldownTime><linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup><chanceFactor>0.2</chanceFactor></li>
    </tools>
    <race>
      <body>TurtleLike</body>
      <packAnimal>true</packAnimal>
      <herdAnimal>true</herdAnimal>
      <baseBodySize>1.6</baseBodySize>
      <baseHungerRate>0.35</baseHungerRate>
      <baseHealthScale>2.2</baseHealthScale>
      <foodType>VegetarianRoughAnimal</foodType>
      <leatherDef>Leather_Lizard</leatherDef>
      <trainability>Intermediate</trainability>
      <lifeExpectancy>90</lifeExpectancy>
      <lifeStageAges>
        <li><def>AnimalBaby</def><minAge>0</minAge></li>
        <li><def>AnimalJuvenile</def><minAge>0.2</minAge></li>
        <li><def>AnimalAdult</def><minAge>0.5</minAge></li>
      </lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_SmallScratch_HitPawn</soundMeleeHitPawn>
      <soundMeleeHitBuilding>Pawn_Melee_SmallScratch_HitBuilding</soundMeleeHitBuilding>
      <soundMeleeMiss>Pawn_Melee_SmallScratch_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalUncommon</li><li>AnimalFarm</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_StoneTortoise</defName>
    <label>stone tortoise</label>
    <race>INH_Animal_StoneTortoise</race>
    <combatPower>110</combatPower>
    <ecoSystemWeight>0.5</ecoSystemWeight>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_StoneTortoise</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.1</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Tortoise/Dessicated_Tortoise</texPath><drawSize>1.1</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_StoneTortoise</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.5</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Tortoise/Dessicated_Tortoise</texPath><drawSize>1.5</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_StoneTortoise</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.9</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Tortoise/Dessicated_Tortoise</texPath><drawSize>1.9</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 2. Irontree Bark Stag -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_BarkStag</defName>
    <label>bark stag</label>
    <description>Graceful Irontree forest steed whose living wooden antlers cultivate prized medicinal truffles.</description>
    <statBases>
      <MoveSpeed>5.2</MoveSpeed>
      <MarketValue>580</MarketValue>
      <ComfyTemperatureMin>-25</ComfyTemperatureMin>
      <ComfyTemperatureMax>45</ComfyTemperatureMax>
      <FilthRate>2</FilthRate>
      <Wildness>0.30</Wildness>
    </statBases>
    <comps>
      <li Class="CompProperties_Shearable">
        <woolDef>INH_Prod_BarkTruffle</woolDef>
        <shearIntervalDays>8</shearIntervalDays>
        <woolAmount>20</woolAmount>
      </li>
    </comps>
    <tools>
      <li><label>antlers</label><capacities><li>Stab</li><li>Blunt</li></capacities><power>15</power><cooldownTime>2.0</cooldownTime><linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup></li>
      <li><label>hooves</label><capacities><li>Blunt</li></capacities><power>11</power><cooldownTime>1.8</cooldownTime><linkedBodyPartsGroup>FrontLeftLeg</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>QuadrupedAnimalWithHooves</body>
      <packAnimal>true</packAnimal>
      <herdAnimal>true</herdAnimal>
      <baseBodySize>1.3</baseBodySize>
      <baseHungerRate>0.38</baseHungerRate>
      <baseHealthScale>1.35</baseHealthScale>
      <foodType>VegetarianRoughAnimal</foodType>
      <leatherDef>Leather_Plain</leatherDef>
      <trainability>Advanced</trainability>
      <lifeExpectancy>24</lifeExpectancy>
      <lifeStageAges>
        <li><def>AnimalBaby</def><minAge>0</minAge></li>
        <li><def>AnimalJuvenile</def><minAge>0.2</minAge></li>
        <li><def>AnimalAdult</def><minAge>0.5</minAge></li>
      </lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_BigBash_HitPawn</soundMeleeHitPawn>
      <soundMeleeHitBuilding>Pawn_Melee_BigBash_HitBuilding</soundMeleeHitBuilding>
      <soundMeleeMiss>Pawn_Melee_BigBash_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalUncommon</li><li>AnimalFarm</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_BarkStag</defName>
    <label>bark stag</label>
    <race>INH_Animal_BarkStag</race>
    <combatPower>95</combatPower>
    <ecoSystemWeight>0.6</ecoSystemWeight>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_BarkStag</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.2</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Deer/Dessicated_DeerMale</texPath><drawSize>1.2</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_BarkStag</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.6</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Deer/Dessicated_DeerMale</texPath><drawSize>1.6</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_BarkStag</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>2.0</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Deer/Dessicated_DeerMale</texPath><drawSize>2.0</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 3. Forge Ember Hound -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_EmberHound</defName>
    <label>ember hound</label>
    <description>Fierce heat-forged Forge guard canine that shrugs off extreme temperatures and delivers searing bites.</description>
    <statBases>
      <MoveSpeed>5.4</MoveSpeed>
      <MarketValue>640</MarketValue>
      <ComfyTemperatureMin>-10</ComfyTemperatureMin>
      <ComfyTemperatureMax>120</ComfyTemperatureMax>
      <Flammability>0</Flammability>
      <ArmorRating_Heat>0.85</ArmorRating_Heat>
      <ArmorRating_Sharp>0.25</ArmorRating_Sharp>
      <FilthRate>2</FilthRate>
      <Wildness>0.35</Wildness>
    </statBases>
    <comps>
      <li Class="CompProperties_Shearable">
        <woolDef>INH_Prod_EmberPelt</woolDef>
        <shearIntervalDays>10</shearIntervalDays>
        <woolAmount>18</woolAmount>
      </li>
    </comps>
    <tools>
      <li><label>searing fangs</label><capacities><li>Bite</li></capacities><power>18</power><cooldownTime>1.8</cooldownTime><linkedBodyPartsGroup>Teeth</linkedBodyPartsGroup><surpriseAttack><extraMeleeDamages><li><def>Flame</def><amount>6</amount></li></extraMeleeDamages></surpriseAttack></li>
      <li><label>claws</label><capacities><li>Scratch</li></capacities><power>13</power><cooldownTime>1.6</cooldownTime><linkedBodyPartsGroup>FrontLeftPaw</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>QuadrupedAnimalWithPawsAndTail</body>
      <predator>true</predator>
      <maxPreyBodySize>1.5</maxPreyBodySize>
      <baseBodySize>1.05</baseBodySize>
      <baseHungerRate>0.35</baseHungerRate>
      <baseHealthScale>1.45</baseHealthScale>
      <foodType>CarnivoreAnimal, OvivoreAnimal</foodType>
      <leatherDef>Leather_Wolf</leatherDef>
      <trainability>Advanced</trainability>
      <lifeExpectancy>18</lifeExpectancy>
      <lifeStageAges>
        <li><def>AnimalBaby</def><minAge>0</minAge></li>
        <li><def>AnimalJuvenile</def><minAge>0.2</minAge></li>
        <li><def>AnimalAdult</def><minAge>0.4</minAge></li>
      </lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_SmallScratch_HitPawn</soundMeleeHitPawn>
      <soundMeleeHitBuilding>Pawn_Melee_SmallScratch_HitBuilding</soundMeleeHitBuilding>
      <soundMeleeMiss>Pawn_Melee_SmallScratch_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalUncommon</li><li>AnimalFighter</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_EmberHound</defName>
    <label>ember hound</label>
    <race>INH_Animal_EmberHound</race>
    <combatPower>135</combatPower>
    <ecoSystemWeight>0.5</ecoSystemWeight>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_EmberHound</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.1</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Wolf_Timber/Dessicated_Wolf_Timber</texPath><drawSize>1.1</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_EmberHound</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.45</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Wolf_Timber/Dessicated_Wolf_Timber</texPath><drawSize>1.45</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_EmberHound</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.8</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Wolf_Timber/Dessicated_Wolf_Timber</texPath><drawSize>1.8</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 4. Whitecrown Frost Wolf -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_FrostWolf</defName>
    <label>frost wolf</label>
    <description>Swift silver-white Whitecrown hunter adapted to extreme blizzards. Devastating skirmish companion and source of insulating frost fleece.</description>
    <statBases>
      <MoveSpeed>6.0</MoveSpeed>
      <MarketValue>680</MarketValue>
      <ComfyTemperatureMin>-65</ComfyTemperatureMin>
      <ComfyTemperatureMax>35</ComfyTemperatureMax>
      <ArmorRating_Sharp>0.22</ArmorRating_Sharp>
      <FilthRate>1</FilthRate>
      <Wildness>0.40</Wildness>
    </statBases>
    <comps>
      <li Class="CompProperties_Shearable">
        <woolDef>INH_Prod_FrostFleece</woolDef>
        <shearIntervalDays>9</shearIntervalDays>
        <woolAmount>20</woolAmount>
      </li>
    </comps>
    <tools>
      <li><label>frost fangs</label><capacities><li>Bite</li></capacities><power>20</power><cooldownTime>1.7</cooldownTime><linkedBodyPartsGroup>Teeth</linkedBodyPartsGroup></li>
      <li><label>claws</label><capacities><li>Scratch</li></capacities><power>14</power><cooldownTime>1.5</cooldownTime><linkedBodyPartsGroup>FrontLeftPaw</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>QuadrupedAnimalWithPawsAndTail</body>
      <predator>true</predator>
      <maxPreyBodySize>1.8</maxPreyBodySize>
      <baseBodySize>1.1</baseBodySize>
      <baseHungerRate>0.34</baseHungerRate>
      <baseHealthScale>1.5</baseHealthScale>
      <foodType>CarnivoreAnimal</foodType>
      <leatherDef>Leather_Wolf</leatherDef>
      <trainability>Advanced</trainability>
      <lifeExpectancy>20</lifeExpectancy>
      <lifeStageAges>
        <li><def>AnimalBaby</def><minAge>0</minAge></li>
        <li><def>AnimalJuvenile</def><minAge>0.2</minAge></li>
        <li><def>AnimalAdult</def><minAge>0.45</minAge></li>
      </lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_SmallScratch_HitPawn</soundMeleeHitPawn>
      <soundMeleeHitBuilding>Pawn_Melee_SmallScratch_HitBuilding</soundMeleeHitBuilding>
      <soundMeleeMiss>Pawn_Melee_SmallScratch_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalUncommon</li><li>AnimalFighter</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_FrostWolf</defName>
    <label>frost wolf</label>
    <race>INH_Animal_FrostWolf</race>
    <combatPower>145</combatPower>
    <ecoSystemWeight>0.5</ecoSystemWeight>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_FrostWolf</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.15</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Wolf_Arctic/Dessicated_Wolf_Arctic</texPath><drawSize>1.15</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_FrostWolf</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.5</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Wolf_Arctic/Dessicated_Wolf_Arctic</texPath><drawSize>1.5</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_FrostWolf</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.9</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Wolf_Arctic/Dessicated_Wolf_Arctic</texPath><drawSize>1.9</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 5. Tidering Tide Drake -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_TideDrake</defName>
    <label>tide drake</label>
    <description>Amphibious Tidering pack reptile prized for coastal caravan hauling, crushing jaws, and pearl eggs.</description>
    <statBases>
      <MoveSpeed>4.6</MoveSpeed>
      <MarketValue>610</MarketValue>
      <ComfyTemperatureMin>-15</ComfyTemperatureMin>
      <ComfyTemperatureMax>50</ComfyTemperatureMax>
      <ArmorRating_Sharp>0.38</ArmorRating_Sharp>
      <ArmorRating_Blunt>0.28</ArmorRating_Blunt>
      <FilthRate>2</FilthRate>
      <Wildness>0.35</Wildness>
    </statBases>
    <comps>
      <li Class="CompProperties_Shearable">
        <woolDef>INH_Prod_TideEgg</woolDef>
        <shearIntervalDays>8</shearIntervalDays>
        <woolAmount>18</woolAmount>
      </li>
    </comps>
    <tools>
      <li><label>crushing jaws</label><capacities><li>Bite</li></capacities><power>19</power><cooldownTime>2.1</cooldownTime><linkedBodyPartsGroup>Teeth</linkedBodyPartsGroup></li>
      <li><label>tail sweep</label><capacities><li>Blunt</li></capacities><power>13</power><cooldownTime>2.0</cooldownTime><linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>QuadrupedAnimalWithPawsAndTail</body>
      <packAnimal>true</packAnimal>
      <baseBodySize>1.5</baseBodySize>
      <baseHungerRate>0.36</baseHungerRate>
      <baseHealthScale>1.75</baseHealthScale>
      <foodType>OmnivoreRoughAnimal</foodType>
      <leatherDef>Leather_Lizard</leatherDef>
      <trainability>Advanced</trainability>
      <lifeExpectancy>35</lifeExpectancy>
      <lifeStageAges>
        <li><def>AnimalBaby</def><minAge>0</minAge></li>
        <li><def>AnimalJuvenile</def><minAge>0.2</minAge></li>
        <li><def>AnimalAdult</def><minAge>0.5</minAge></li>
      </lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_BigBash_HitPawn</soundMeleeHitPawn>
      <soundMeleeHitBuilding>Pawn_Melee_BigBash_HitBuilding</soundMeleeHitBuilding>
      <soundMeleeMiss>Pawn_Melee_BigBash_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalUncommon</li><li>AnimalFarm</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_TideDrake</defName>
    <label>tide drake</label>
    <race>INH_Animal_TideDrake</race>
    <combatPower>130</combatPower>
    <ecoSystemWeight>0.6</ecoSystemWeight>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_TideDrake</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.2</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Iguana/Dessicated_Iguana</texPath><drawSize>1.2</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_TideDrake</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.6</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Iguana/Dessicated_Iguana</texPath><drawSize>1.6</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_TideDrake</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>2.0</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Iguana/Dessicated_Iguana</texPath><drawSize>2.0</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 6. Skymark Wind Roc -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_SkymarkRoc</defName>
    <label>skymark wind roc</label>
    <description>Swift highland avian bred by Skymark couriers for rapid scouting, light hauling, and luminescent flight plumes.</description>
    <statBases>
      <MoveSpeed>6.8</MoveSpeed>
      <MarketValue>660</MarketValue>
      <ComfyTemperatureMin>-35</ComfyTemperatureMin>
      <ComfyTemperatureMax>45</ComfyTemperatureMax>
      <FilthRate>1</FilthRate>
      <Wildness>0.35</Wildness>
    </statBases>
    <comps>
      <li Class="CompProperties_Shearable">
        <woolDef>INH_Prod_SkyPlume</woolDef>
        <shearIntervalDays>9</shearIntervalDays>
        <woolAmount>18</woolAmount>
      </li>
    </comps>
    <tools>
      <li><label>talons</label><capacities><li>Scratch</li></capacities><power>15</power><cooldownTime>1.5</cooldownTime><linkedBodyPartsGroup>Feet</linkedBodyPartsGroup></li>
      <li><label>beak</label><capacities><li>Bite</li></capacities><power>14</power><cooldownTime>1.7</cooldownTime><linkedBodyPartsGroup>Beak</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>Bird</body>
      <packAnimal>true</packAnimal>
      <baseBodySize>1.1</baseBodySize>
      <baseHungerRate>0.30</baseHungerRate>
      <baseHealthScale>1.25</baseHealthScale>
      <foodType>OmnivoreAnimal</foodType>
      <leatherDef>Leather_Bird</leatherDef>
      <trainability>Advanced</trainability>
      <lifeExpectancy>28</lifeExpectancy>
      <lifeStageAges>
        <li><def>AnimalBaby</def><minAge>0</minAge></li>
        <li><def>AnimalJuvenile</def><minAge>0.18</minAge></li>
        <li><def>AnimalAdult</def><minAge>0.4</minAge></li>
      </lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_SmallScratch_HitPawn</soundMeleeHitPawn>
      <soundMeleeHitBuilding>Pawn_Melee_SmallScratch_HitBuilding</soundMeleeHitBuilding>
      <soundMeleeMiss>Pawn_Melee_SmallScratch_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalUncommon</li><li>AnimalFarm</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_SkymarkRoc</defName>
    <label>skymark wind roc</label>
    <race>INH_Animal_SkymarkRoc</race>
    <combatPower>115</combatPower>
    <ecoSystemWeight>0.45</ecoSystemWeight>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_SkymarkRoc</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.15</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Cassowary/Dessicated_Cassowary</texPath><drawSize>1.15</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_SkymarkRoc</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.55</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Cassowary/Dessicated_Cassowary</texPath><drawSize>1.55</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_SkymarkRoc</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.95</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Cassowary/Dessicated_Cassowary</texPath><drawSize>1.95</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>
</Defs>
'@
Write-Utf8File (Join-Path $CoreDir 'Defs\Inheritance_17\Stage15_Animals6.xml') $animalsXml

# 1b. Six Common / Shared Planetary Animals (roaming wild across biomes & kept by all 6 nations)
$commonAnimalsXml = @'
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <!-- Shared Animal Products (WoolBase usable for apparel + CrestFowl Eggs) -->
  <ThingDef ParentName="WoolBase">
    <defName>INH_Prod_MossWool</defName>
    <label>moss-sheep wool</label>
    <description>Soft, breathable sage-cream wool sheared from Inheritance Sphere moss sheep. Offers balanced cold and heat insulation.</description>
    <possessionCount>30</possessionCount>
    <statBases>
      <MarketValue>3.4</MarketValue>
      <StuffPower_Insulation_Cold>30</StuffPower_Insulation_Cold>
      <StuffPower_Insulation_Heat>14</StuffPower_Insulation_Heat>
    </statBases>
    <stuffProps>
      <color>(192,212,182)</color>
      <commonality>0.18</commonality>
    </stuffProps>
    <graphicData>
      <color>(192,212,182)</color>
    </graphicData>
  </ThingDef>

  <ThingDef ParentName="WoolBase">
    <defName>INH_Prod_CrystalFur</defName>
    <label>crystal-stalker fur</label>
    <description>Shimmering mineral-laced pelt fibers shed by crystal-back lynxes. Exceptionally resilient and prized across all Six Nations.</description>
    <possessionCount>20</possessionCount>
    <statBases>
      <MarketValue>6.5</MarketValue>
      <StuffPower_Armor_Sharp>1.35</StuffPower_Armor_Sharp>
      <StuffPower_Armor_Blunt>0.80</StuffPower_Armor_Blunt>
      <StuffPower_Insulation_Cold>32</StuffPower_Insulation_Cold>
      <StuffPower_Insulation_Heat>18</StuffPower_Insulation_Heat>
    </statBases>
    <stuffProps>
      <color>(132,218,228)</color>
      <commonality>0.06</commonality>
    </stuffProps>
    <graphicData>
      <color>(132,218,228)</color>
    </graphicData>
  </ThingDef>

  <ThingDef ParentName="EggUnfertBase">
    <defName>INH_Egg_CrestFowlUnfert</defName>
    <label>crested spherefowl egg (unfert.)</label>
    <description>A nutritious speckled egg laid by a crested spherefowl. Tasty when cooked into meals.</description>
    <graphicData><color>(238,214,176)</color></graphicData>
    <statBases><MarketValue>8.0</MarketValue></statBases>
  </ThingDef>

  <ThingDef ParentName="EggFertBase">
    <defName>INH_Egg_CrestFowlFert</defName>
    <label>crested spherefowl egg (fert.)</label>
    <description>A fertilized crested spherefowl egg that will hatch into a chick if kept warm.</description>
    <possessionCount>1</possessionCount>
    <graphicData><color>(246,232,208)</color></graphicData>
    <statBases><MarketValue>8.5</MarketValue></statBases>
    <comps>
      <li Class="CompProperties_Hatcher">
        <hatcherDaystoHatch>3.5</hatcherDaystoHatch>
        <hatcherPawn>INH_Animal_CrestFowl</hatcherPawn>
      </li>
    </comps>
  </ThingDef>

  <!-- Common 1: Sphere Longhorn Ox (Milk + Heavy Caravan Pack) -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_SphereOx</defName>
    <label>sphere longhorn</label>
    <description>Docile, broad-shouldered domestic cattle raised across all Six Nations for rich milk and heavy caravan hauling.</description>
    <statBases>
      <MoveSpeed>4.1</MoveSpeed>
      <MarketValue>460</MarketValue>
      <ComfyTemperatureMin>-25</ComfyTemperatureMin>
      <ComfyTemperatureMax>45</ComfyTemperatureMax>
      <FilthRate>3</FilthRate>
      <Wildness>0.18</Wildness>
    </statBases>
    <comps>
      <li Class="CompProperties_Milkable">
        <milkDef>Milk</milkDef>
        <milkIntervalDays>2</milkIntervalDays>
        <milkAmount>16</milkAmount>
      </li>
    </comps>
    <tools>
      <li><label>horns</label><capacities><li>Blunt</li><li>Stab</li></capacities><power>14</power><cooldownTime>2.2</cooldownTime><linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup></li>
      <li><label>hooves</label><capacities><li>Blunt</li></capacities><power>10</power><cooldownTime>2.0</cooldownTime><linkedBodyPartsGroup>FrontLeftLeg</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>QuadrupedAnimalWithHooves</body>
      <packAnimal>true</packAnimal>
      <herdAnimal>true</herdAnimal>
      <baseBodySize>2.1</baseBodySize>
      <baseHungerRate>0.48</baseHungerRate>
      <baseHealthScale>1.75</baseHealthScale>
      <foodType>VegetarianRoughAnimal</foodType>
      <leatherDef>Leather_Plain</leatherDef>
      <trainability>None</trainability>
      <roamMtbDays>3</roamMtbDays>
      <lifeExpectancy>22</lifeExpectancy>
      <lifeStageAges>
        <li><def>AnimalBaby</def><minAge>0</minAge></li>
        <li><def>AnimalJuvenile</def><minAge>0.2</minAge></li>
        <li><def>AnimalAdult</def><minAge>0.45</minAge></li>
      </lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_BigBash_HitPawn</soundMeleeHitPawn>
      <soundMeleeHitBuilding>Pawn_Melee_BigBash_HitBuilding</soundMeleeHitBuilding>
      <soundMeleeMiss>Pawn_Melee_BigBash_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalCommon</li><li>AnimalFarm</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_SphereOx</defName>
    <label>sphere longhorn</label>
    <race>INH_Animal_SphereOx</race>
    <combatPower>90</combatPower>
    <ecoSystemWeight>0.8</ecoSystemWeight>
    <wildGroupSize>2~5</wildGroupSize>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_SphereOx</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.3</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Cow/Dessicated_Cow</texPath><drawSize>1.3</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_SphereOx</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.75</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Cow/Dessicated_Cow</texPath><drawSize>1.75</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_SphereOx</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>2.2</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Cow/Dessicated_Cow</texPath><drawSize>2.2</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- Common 2: Moss-Wool Sheep (All-Climate Wool Livestock) -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_MossSheep</defName>
    <label>moss-wool sheep</label>
    <description>Hardy pasture grazer covered in lush sage-tinted fleece prized for all-season apparel across the Inheritance Sphere.</description>
    <statBases>
      <MoveSpeed>4.2</MoveSpeed>
      <MarketValue>280</MarketValue>
      <ComfyTemperatureMin>-30</ComfyTemperatureMin>
      <ComfyTemperatureMax>45</ComfyTemperatureMax>
      <FilthRate>2</FilthRate>
      <Wildness>0.12</Wildness>
    </statBases>
    <comps>
      <li Class="CompProperties_Shearable">
        <woolDef>INH_Prod_MossWool</woolDef>
        <shearIntervalDays>9</shearIntervalDays>
        <woolAmount>50</woolAmount>
      </li>
    </comps>
    <tools>
      <li><label>head</label><capacities><li>Blunt</li></capacities><power>7</power><cooldownTime>2.0</cooldownTime><linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>QuadrupedAnimalWithHooves</body>
      <herdAnimal>true</herdAnimal>
      <baseBodySize>0.85</baseBodySize>
      <baseHungerRate>0.26</baseHungerRate>
      <baseHealthScale>0.85</baseHealthScale>
      <foodType>VegetarianRoughAnimal</foodType>
      <leatherDef>Leather_Plain</leatherDef>
      <trainability>None</trainability>
      <roamMtbDays>3</roamMtbDays>
      <lifeExpectancy>16</lifeExpectancy>
      <lifeStageAges>
        <li><def>AnimalBaby</def><minAge>0</minAge></li>
        <li><def>AnimalJuvenile</def><minAge>0.15</minAge></li>
        <li><def>AnimalAdult</def><minAge>0.35</minAge></li>
      </lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_BigBash_HitPawn</soundMeleeHitPawn>
      <soundMeleeHitBuilding>Pawn_Melee_BigBash_HitBuilding</soundMeleeHitBuilding>
      <soundMeleeMiss>Pawn_Melee_BigBash_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalCommon</li><li>AnimalFarm</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_MossSheep</defName>
    <label>moss-wool sheep</label>
    <race>INH_Animal_MossSheep</race>
    <combatPower>45</combatPower>
    <ecoSystemWeight>0.45</ecoSystemWeight>
    <wildGroupSize>3~6</wildGroupSize>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_MossSheep</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>0.95</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Sheep/Dessicated_Sheep</texPath><drawSize>0.95</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_MossSheep</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.25</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Sheep/Dessicated_Sheep</texPath><drawSize>1.25</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_MossSheep</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.5</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Sheep/Dessicated_Sheep</texPath><drawSize>1.5</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- Common 3: Lantern-Tail Fox (Affectionate Nuzzle & Hauler Pet) -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_LanternFox</defName>
    <label>lantern-tail fox</label>
    <description>Clever, affectionate fox whose bushy tail-tip emits a warm golden glow. Beloved companion and agile hauler across all Six Nations.</description>
    <statBases>
      <MoveSpeed>5.6</MoveSpeed>
      <MarketValue>320</MarketValue>
      <ComfyTemperatureMin>-40</ComfyTemperatureMin>
      <ComfyTemperatureMax>45</ComfyTemperatureMax>
      <FilthRate>1</FilthRate>
      <Wildness>0.25</Wildness>
    </statBases>
    <tools>
      <li><label>teeth</label><capacities><li>Bite</li></capacities><power>10</power><cooldownTime>1.6</cooldownTime><linkedBodyPartsGroup>Teeth</linkedBodyPartsGroup></li>
      <li><label>claws</label><capacities><li>Scratch</li></capacities><power>8</power><cooldownTime>1.5</cooldownTime><linkedBodyPartsGroup>FrontLeftPaw</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>QuadrupedAnimalWithPawsAndTail</body>
      <petness>0.75</petness>
      <nuzzleMtbHours>18</nuzzleMtbHours>
      <baseBodySize>0.65</baseBodySize>
      <baseHungerRate>0.22</baseHungerRate>
      <baseHealthScale>0.85</baseHealthScale>
      <foodType>OmnivoreAnimal</foodType>
      <leatherDef>Leather_Fox</leatherDef>
      <trainability>Advanced</trainability>
      <lifeExpectancy>16</lifeExpectancy>
      <lifeStageAges>
        <li><def>AnimalBaby</def><minAge>0</minAge></li>
        <li><def>AnimalJuvenile</def><minAge>0.15</minAge></li>
        <li><def>AnimalAdult</def><minAge>0.35</minAge></li>
      </lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_SmallScratch_HitPawn</soundMeleeHitPawn>
      <soundMeleeHitBuilding>Pawn_Melee_SmallScratch_HitBuilding</soundMeleeHitBuilding>
      <soundMeleeMiss>Pawn_Melee_SmallScratch_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalCommon</li><li>AnimalPet</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_LanternFox</defName>
    <label>lantern-tail fox</label>
    <race>INH_Animal_LanternFox</race>
    <combatPower>55</combatPower>
    <ecoSystemWeight>0.3</ecoSystemWeight>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_LanternFox</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>0.9</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Fox_Red/Dessicated_Fox_Red</texPath><drawSize>0.9</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_LanternFox</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.15</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Fox_Red/Dessicated_Fox_Red</texPath><drawSize>1.15</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_LanternFox</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.4</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Fox_Red/Dessicated_Fox_Red</texPath><drawSize>1.4</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- Common 4: Crested Spherefowl (Fast Egg-Laying Poultry) -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_CrestFowl</defName>
    <label>crested spherefowl</label>
    <description>Plump crimson-crested domestic bird prized by settlers for rapid egg production and gentle temperament.</description>
    <statBases>
      <MoveSpeed>3.8</MoveSpeed>
      <MarketValue>95</MarketValue>
      <ComfyTemperatureMin>-15</ComfyTemperatureMin>
      <ComfyTemperatureMax>45</ComfyTemperatureMax>
      <FilthRate>1</FilthRate>
      <Wildness>0.08</Wildness>
    </statBases>
    <comps>
      <li Class="CompProperties_EggLayer">
        <eggUnfertilizedDef>INH_Egg_CrestFowlUnfert</eggUnfertilizedDef>
        <eggFertilizedDef>INH_Egg_CrestFowlFert</eggFertilizedDef>
        <eggFertilizationCountMax>1</eggFertilizationCountMax>
        <eggLayIntervalDays>1.2</eggLayIntervalDays>
        <eggProgressUnfertilizedMax>0.5</eggProgressUnfertilizedMax>
        <eggCountRange>1</eggCountRange>
      </li>
    </comps>
    <tools>
      <li><label>beak</label><capacities><li>Bite</li></capacities><power>5</power><cooldownTime>1.8</cooldownTime><linkedBodyPartsGroup>Beak</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>Bird</body>
      <baseBodySize>0.32</baseBodySize>
      <baseHungerRate>0.16</baseHungerRate>
      <baseHealthScale>0.45</baseHealthScale>
      <foodType>VegetarianRoughAnimal</foodType>
      <leatherDef>Leather_Bird</leatherDef>
      <trainability>None</trainability>
      <roamMtbDays>3</roamMtbDays>
      <lifeExpectancy>9</lifeExpectancy>
      <lifeStageAges>
        <li><def>AnimalBaby</def><minAge>0</minAge></li>
        <li><def>AnimalJuvenile</def><minAge>0.08</minAge></li>
        <li><def>AnimalAdult</def><minAge>0.2</minAge></li>
      </lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_SmallScratch_HitPawn</soundMeleeHitPawn>
      <soundMeleeHitBuilding>Pawn_Melee_SmallScratch_HitBuilding</soundMeleeHitBuilding>
      <soundMeleeMiss>Pawn_Melee_SmallScratch_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalCommon</li><li>AnimalFarm</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_CrestFowl</defName>
    <label>crested spherefowl</label>
    <race>INH_Animal_CrestFowl</race>
    <combatPower>25</combatPower>
    <ecoSystemWeight>0.2</ecoSystemWeight>
    <wildGroupSize>3~7</wildGroupSize>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CrestFowl</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>0.65</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Chicken/Dessicated_Chicken</texPath><drawSize>0.65</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CrestFowl</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>0.85</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Chicken/Dessicated_Chicken</texPath><drawSize>0.85</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CrestFowl</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.05</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Chicken/Dessicated_Chicken</texPath><drawSize>1.05</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- Common 5: Dune Strider (Fast Desert & Steppe Pack Runner) -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_DuneStrider</defName>
    <label>dune strider</label>
    <description>Long-legged arid-land herbivore famed for blistering overland speed and desert heat endurance. Ideal for fast trade caravans.</description>
    <statBases>
      <MoveSpeed>6.2</MoveSpeed>
      <MarketValue>440</MarketValue>
      <ComfyTemperatureMin>-15</ComfyTemperatureMin>
      <ComfyTemperatureMax>60</ComfyTemperatureMax>
      <FilthRate>2</FilthRate>
      <Wildness>0.32</Wildness>
    </statBases>
    <tools>
      <li><label>kick</label><capacities><li>Blunt</li></capacities><power>13</power><cooldownTime>1.8</cooldownTime><linkedBodyPartsGroup>FrontLeftLeg</linkedBodyPartsGroup></li>
      <li><label>head</label><capacities><li>Blunt</li></capacities><power>9</power><cooldownTime>2.0</cooldownTime><linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>QuadrupedAnimalWithHooves</body>
      <packAnimal>true</packAnimal>
      <herdAnimal>true</herdAnimal>
      <baseBodySize>1.45</baseBodySize>
      <baseHungerRate>0.32</baseHungerRate>
      <baseHealthScale>1.3</baseHealthScale>
      <foodType>VegetarianRoughAnimal</foodType>
      <leatherDef>Leather_Camel</leatherDef>
      <trainability>Intermediate</trainability>
      <roamMtbDays>4</roamMtbDays>
      <lifeExpectancy>20</lifeExpectancy>
      <lifeStageAges>
        <li><def>AnimalBaby</def><minAge>0</minAge></li>
        <li><def>AnimalJuvenile</def><minAge>0.2</minAge></li>
        <li><def>AnimalAdult</def><minAge>0.45</minAge></li>
      </lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_BigBash_HitPawn</soundMeleeHitPawn>
      <soundMeleeHitBuilding>Pawn_Melee_BigBash_HitBuilding</soundMeleeHitBuilding>
      <soundMeleeMiss>Pawn_Melee_BigBash_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalCommon</li><li>AnimalFarm</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_DuneStrider</defName>
    <label>dune strider</label>
    <race>INH_Animal_DuneStrider</race>
    <combatPower>85</combatPower>
    <ecoSystemWeight>0.65</ecoSystemWeight>
    <wildGroupSize>2~5</wildGroupSize>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_DuneStrider</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.2</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Dromedary/Dessicated_Dromedary</texPath><drawSize>1.2</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_DuneStrider</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.6</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Dromedary/Dessicated_Dromedary</texPath><drawSize>1.6</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_DuneStrider</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>2.0</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Dromedary/Dessicated_Dromedary</texPath><drawSize>2.0</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- Common 6: Crystal-Back Lynx (Wild Apex Predator & Rare Combat Pet) -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_CrystalStalker</defName>
    <label>crystal-back lynx</label>
    <description>Apex feline predator that adapted to trace Reduction spores by growing a luminous crystalline dorsal ridge. Formidable in battle and sheds rare crystal fur.</description>
    <statBases>
      <MoveSpeed>6.1</MoveSpeed>
      <MarketValue>850</MarketValue>
      <ComfyTemperatureMin>-45</ComfyTemperatureMin>
      <ComfyTemperatureMax>50</ComfyTemperatureMax>
      <ArmorRating_Sharp>0.36</ArmorRating_Sharp>
      <ArmorRating_Blunt>0.22</ArmorRating_Blunt>
      <FilthRate>1</FilthRate>
      <Wildness>0.65</Wildness>
    </statBases>
    <comps>
      <li Class="CompProperties_Shearable">
        <woolDef>INH_Prod_CrystalFur</woolDef>
        <shearIntervalDays>12</shearIntervalDays>
        <woolAmount>24</woolAmount>
      </li>
    </comps>
    <tools>
      <li><label>crystal claws</label><capacities><li>Scratch</li></capacities><power>19</power><cooldownTime>1.5</cooldownTime><linkedBodyPartsGroup>FrontLeftPaw</linkedBodyPartsGroup></li>
      <li><label>fangs</label><capacities><li>Bite</li></capacities><power>22</power><cooldownTime>1.8</cooldownTime><linkedBodyPartsGroup>Teeth</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>QuadrupedAnimalWithPawsAndTail</body>
      <predator>true</predator>
      <maxPreyBodySize>2.0</maxPreyBodySize>
      <baseBodySize>1.35</baseBodySize>
      <baseHungerRate>0.36</baseHungerRate>
      <baseHealthScale>1.85</baseHealthScale>
      <foodType>CarnivoreAnimal</foodType>
      <leatherDef>Leather_Panthera</leatherDef>
      <trainability>Advanced</trainability>
      <lifeExpectancy>24</lifeExpectancy>
      <lifeStageAges>
        <li><def>AnimalBaby</def><minAge>0</minAge></li>
        <li><def>AnimalJuvenile</def><minAge>0.2</minAge></li>
        <li><def>AnimalAdult</def><minAge>0.5</minAge></li>
      </lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_SmallScratch_HitPawn</soundMeleeHitPawn>
      <soundMeleeHitBuilding>Pawn_Melee_SmallScratch_HitBuilding</soundMeleeHitBuilding>
      <soundMeleeMiss>Pawn_Melee_SmallScratch_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalExotic</li><li>AnimalFighter</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_CrystalStalker</defName>
    <label>crystal-back lynx</label>
    <race>INH_Animal_CrystalStalker</race>
    <combatPower>175</combatPower>
    <ecoSystemWeight>0.4</ecoSystemWeight>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CrystalStalker</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.2</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Cougar/Dessicated_Cougar</texPath><drawSize>1.2</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CrystalStalker</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.6</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Cougar/Dessicated_Cougar</texPath><drawSize>1.6</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CrystalStalker</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>2.05</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Cougar/Dessicated_Cougar</texPath><drawSize>2.05</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>
</Defs>
'@
Write-Utf8File (Join-Path $CoreDir 'Defs\Inheritance_17\Stage15_CommonAnimals6.xml') $commonAnimalsXml

# 1c. Wild Biome Spawns Patch for all 6 Common Shared Animals
$wildBiomesPatch = @'
<?xml version="1.0" encoding="utf-8"?>
<Patch>
  <Operation Class="PatchOperationAdd">
    <success>Always</success>
    <xpath>Defs/BiomeDef[defName="TemperateForest" or defName="TemperateSwamp"]/wildAnimals</xpath>
    <value>
      <INH_Animal_SphereOx>0.18</INH_Animal_SphereOx>
      <INH_Animal_MossSheep>0.28</INH_Animal_MossSheep>
      <INH_Animal_LanternFox>0.24</INH_Animal_LanternFox>
      <INH_Animal_CrestFowl>0.32</INH_Animal_CrestFowl>
      <INH_Animal_CrystalStalker>0.06</INH_Animal_CrystalStalker>
    </value>
  </Operation>
  <Operation Class="PatchOperationAdd">
    <success>Always</success>
    <xpath>Defs/BiomeDef[defName="BorealForest" or defName="Tundra"]/wildAnimals</xpath>
    <value>
      <INH_Animal_SphereOx>0.14</INH_Animal_SphereOx>
      <INH_Animal_MossSheep>0.22</INH_Animal_MossSheep>
      <INH_Animal_LanternFox>0.26</INH_Animal_LanternFox>
      <INH_Animal_CrystalStalker>0.09</INH_Animal_CrystalStalker>
    </value>
  </Operation>
  <Operation Class="PatchOperationAdd">
    <success>Always</success>
    <xpath>Defs/BiomeDef[defName="AridShrubland" or defName="Desert"]/wildAnimals</xpath>
    <value>
      <INH_Animal_DuneStrider>0.34</INH_Animal_DuneStrider>
      <INH_Animal_MossSheep>0.14</INH_Animal_MossSheep>
      <INH_Animal_CrestFowl>0.18</INH_Animal_CrestFowl>
      <INH_Animal_CrystalStalker>0.05</INH_Animal_CrystalStalker>
    </value>
  </Operation>
  <Operation Class="PatchOperationAdd">
    <success>Always</success>
    <xpath>Defs/BiomeDef[defName="TropicalRainforest" or defName="TropicalSwamp"]/wildAnimals</xpath>
    <value>
      <INH_Animal_CrestFowl>0.30</INH_Animal_CrestFowl>
      <INH_Animal_LanternFox>0.18</INH_Animal_LanternFox>
      <INH_Animal_CrystalStalker>0.08</INH_Animal_CrystalStalker>
    </value>
  </Operation>
</Patch>
'@
Write-Utf8File (Join-Path $CoreDir 'Patches\Stage15_CommonAnimalsWildBiomes.xml') $wildBiomesPatch

# 2. Six Cultural Mega-Wonders + 6 Wonder Aura Hediffs + 4 National Doctrine Hediffs
$wondersXml = @'
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <!-- 6 Map-Wide Mega-Wonder Aura Hediffs -->
  <HediffDef>
    <defName>INH_Hediff_Wonder_MemorySpire</defName>
    <label>memory spire ward</label>
    <description>Colony-wide Starmound resonance reduces incoming damage by 10% and calms mental stress.</description>
    <hediffClass>HediffWithComps</hediffClass><isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statFactors><IncomingDamageFactor>0.90</IncomingDamageFactor></statFactors><statOffsets><MentalBreakThreshold>-0.08</MentalBreakThreshold></statOffsets></li></stages>
  </HediffDef>
  <HediffDef>
    <defName>INH_Hediff_Wonder_GrandMotherTree</defName>
    <label>grand mother-tree vitality</label>
    <description>Colony-wide Irontree pollen accelerates injury healing and disease immunity.</description>
    <hediffClass>HediffWithComps</hediffClass><isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statOffsets><InjuryHealingFactor>0.50</InjuryHealingFactor><ImmunityGainSpeed>0.15</ImmunityGainSpeed></statOffsets></li></stages>
  </HediffDef>
  <HediffDef>
    <defName>INH_Hediff_Wonder_DeepForgeCore</defName>
    <label>deep forge pulse</label>
    <description>Colony-wide Forge harmonics boost global work and construction speed.</description>
    <hediffClass>HediffWithComps</hediffClass><isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statOffsets><WorkSpeedGlobal>0.25</WorkSpeedGlobal><ConstructionSpeed>0.20</ConstructionSpeed></statOffsets></li></stages>
  </HediffDef>
  <HediffDef>
    <defName>INH_Hediff_Wonder_FrostCathedral</defName>
    <label>frost cathedral majesty</label>
    <description>Colony-wide Whitecrown crystalline grace elevates melee vigor and stride speed.</description>
    <hediffClass>HediffWithComps</hediffClass><isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statFactors><MeleeDamageFactor>1.15</MeleeDamageFactor></statFactors><statOffsets><MoveSpeed>0.25</MoveSpeed></statOffsets></li></stages>
  </HediffDef>
  <HediffDef>
    <defName>INH_Hediff_Wonder_TidalLighthouse</defName>
    <label>tidal lighthouse guidance</label>
    <description>Colony-wide Tidering beacon boosts overland movement and trade price margins.</description>
    <hediffClass>HediffWithComps</hediffClass><isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statOffsets><MoveSpeed>0.35</MoveSpeed><TradePriceImprovement>0.15</TradePriceImprovement></statOffsets></li></stages>
  </HediffDef>
  <HediffDef>
    <defName>INH_Hediff_Wonder_StarObservatory</defName>
    <label>star observatory insight</label>
    <description>Colony-wide Skymark astrolabe link accelerates research and sharpens ranged aim.</description>
    <hediffClass>HediffWithComps</hediffClass><isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statOffsets><ResearchSpeed>0.35</ResearchSpeed><ShootingAccuracyPawn>4</ShootingAccuracyPawn></statOffsets></li></stages>
  </HediffDef>

  <!-- 4 National Doctrine Hediffs -->
  <HediffDef>
    <defName>INH_Hediff_Doctrine_Commerce</defName>
    <label>doctrine: frontier commerce</label>
    <description>Active national policy prioritizing trade prices, negotiation, and caravan speed.</description>
    <hediffClass>HediffWithComps</hediffClass><isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statOffsets><TradePriceImprovement>0.15</TradePriceImprovement><MoveSpeed>0.25</MoveSpeed><NegotiationAbility>0.20</NegotiationAbility></statOffsets></li></stages>
  </HediffDef>
  <HediffDef>
    <defName>INH_Hediff_Doctrine_Bastion</defName>
    <label>doctrine: iron bastion</label>
    <description>Active national policy fortifying colonists with damage reduction and combat accuracy.</description>
    <hediffClass>HediffWithComps</hediffClass><isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statFactors><IncomingDamageFactor>0.90</IncomingDamageFactor></statFactors><statOffsets><ShootingAccuracyPawn>3</ShootingAccuracyPawn><MeleeHitChance>3</MeleeHitChance></statOffsets></li></stages>
  </HediffDef>
  <HediffDef>
    <defName>INH_Hediff_Doctrine_Academy</defName>
    <label>doctrine: archival academy</label>
    <description>Active national policy accelerating research, learning, and psychic sensitivity.</description>
    <hediffClass>HediffWithComps</hediffClass><isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statOffsets><ResearchSpeed>0.30</ResearchSpeed><GlobalLearningFactor>0.25</GlobalLearningFactor><PsychicSensitivity>0.15</PsychicSensitivity></statOffsets></li></stages>
  </HediffDef>
  <HediffDef>
    <defName>INH_Hediff_Doctrine_Harmony</defName>
    <label>doctrine: six-nation harmony</label>
    <description>Active national policy cultivating diplomacy, calm morale, and cooperative work speed.</description>
    <hediffClass>HediffWithComps</hediffClass><isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statOffsets><SocialImpact>0.25</SocialImpact><MentalBreakThreshold>-0.06</MentalBreakThreshold><WorkSpeedGlobal>0.08</WorkSpeedGlobal></statOffsets></li></stages>
  </HediffDef>

  <!-- 6 Cultural Mega-Wonder Buildings -->
  <ThingDef ParentName="BuildingBase">
    <defName>INH_Wonder_MemorySpire</defName>
    <label>starmound memory spire</label>
    <description>A monumental Starmound resonator spire. Grants all colonists on the map -10% incoming damage and heightened mental resilience.</description>
    <graphicData><texPath>Inheritance/Stage15/Wonders/INH_Wonder_MemorySpire</texPath><graphicClass>Graphic_Single</graphicClass><drawSize>(3.8, 3.8)</drawSize></graphicData>
    <size>(3,3)</size><altitudeLayer>Building</altitudeLayer><passability>PassThroughOnly</passability><fillPercent>0.65</fillPercent><rotatable>false</rotatable>
    <designationCategory>Misc</designationCategory>
    <statBases><MaxHitPoints>1800</MaxHitPoints><WorkToBuild>18000</WorkToBuild><Beauty>50</Beauty><Flammability>0.05</Flammability></statBases>
    <costList><Steel>400</Steel><Gold>40</Gold><Plasteel>80</Plasteel></costList>
    <comps>
      <li Class="Inheritance.Core.CompProperties_WonderAura"><hediffDefName>INH_Hediff_Wonder_MemorySpire</hediffDefName></li>
      <li Class="CompProperties_Glower"><glowRadius>9</glowRadius><glowColor>(235, 200, 125, 0)</glowColor></li>
    </comps>
  </ThingDef>

  <ThingDef ParentName="BuildingBase">
    <defName>INH_Wonder_GrandMotherTree</defName>
    <label>irontree grand mother-tree sanctuary</label>
    <description>A colossal living Irontree canopy shrine. Grants all colonists on the map +50% natural healing and +15% immunity gain.</description>
    <graphicData><texPath>Inheritance/Stage15/Wonders/INH_Wonder_GrandMotherTree</texPath><graphicClass>Graphic_Single</graphicClass><drawSize>(3.8, 3.8)</drawSize></graphicData>
    <size>(3,3)</size><altitudeLayer>Building</altitudeLayer><passability>PassThroughOnly</passability><fillPercent>0.65</fillPercent><rotatable>false</rotatable>
    <designationCategory>Misc</designationCategory>
    <statBases><MaxHitPoints>1700</MaxHitPoints><WorkToBuild>18000</WorkToBuild><Beauty>55</Beauty><Flammability>0.3</Flammability></statBases>
    <costList><WoodLog>500</WoodLog><Steel>200</Steel><Gold>30</Gold></costList>
    <comps>
      <li Class="Inheritance.Core.CompProperties_WonderAura"><hediffDefName>INH_Hediff_Wonder_GrandMotherTree</hediffDefName></li>
      <li Class="CompProperties_Glower"><glowRadius>9</glowRadius><glowColor>(135, 225, 140, 0)</glowColor></li>
    </comps>
  </ThingDef>

  <ThingDef ParentName="BuildingBase">
    <defName>INH_Wonder_DeepForgeCore</defName>
    <label>deep forge core</label>
    <description>A geothermal Forge monolith generating 3200W of continuous power while boosting colony-wide work and construction speed.</description>
    <graphicData><texPath>Inheritance/Stage15/Wonders/INH_Wonder_DeepForgeCore</texPath><graphicClass>Graphic_Single</graphicClass><drawSize>(3.8, 3.8)</drawSize></graphicData>
    <size>(3,3)</size><altitudeLayer>Building</altitudeLayer><passability>PassThroughOnly</passability><fillPercent>0.75</fillPercent><rotatable>false</rotatable>
    <designationCategory>Misc</designationCategory>
    <statBases><MaxHitPoints>2200</MaxHitPoints><WorkToBuild>20000</WorkToBuild><Beauty>35</Beauty><Flammability>0</Flammability></statBases>
    <costList><Steel>550</Steel><Plasteel>100</Plasteel><ComponentIndustrial>12</ComponentIndustrial></costList>
    <comps>
      <li Class="Inheritance.Core.CompProperties_WonderAura"><hediffDefName>INH_Hediff_Wonder_DeepForgeCore</hediffDefName></li>
      <li Class="CompProperties_Power"><compClass>CompPowerPlant</compClass><basePowerConsumption>-3200</basePowerConsumption><transmitsPower>true</transmitsPower></li>
      <li Class="CompProperties_Glower"><glowRadius>10</glowRadius><glowColor>(255, 145, 75, 0)</glowColor></li>
    </comps>
  </ThingDef>

  <ThingDef ParentName="BuildingBase">
    <defName>INH_Wonder_FrostCathedral</defName>
    <label>whitecrown frost cathedral</label>
    <description>A crystalline Whitecrown bastion shrine. Grants all colonists on the map +15% melee vigor and faster movement.</description>
    <graphicData><texPath>Inheritance/Stage15/Wonders/INH_Wonder_FrostCathedral</texPath><graphicClass>Graphic_Single</graphicClass><drawSize>(3.8, 3.8)</drawSize></graphicData>
    <size>(3,3)</size><altitudeLayer>Building</altitudeLayer><passability>PassThroughOnly</passability><fillPercent>0.65</fillPercent><rotatable>false</rotatable>
    <designationCategory>Misc</designationCategory>
    <statBases><MaxHitPoints>1900</MaxHitPoints><WorkToBuild>18000</WorkToBuild><Beauty>60</Beauty><Flammability>0</Flammability></statBases>
    <costList><Steel>350</Steel><Plasteel>80</Plasteel><Silver>600</Silver></costList>
    <comps>
      <li Class="Inheritance.Core.CompProperties_WonderAura"><hediffDefName>INH_Hediff_Wonder_FrostCathedral</hediffDefName></li>
      <li Class="CompProperties_Glower"><glowRadius>9</glowRadius><glowColor>(185, 225, 255, 0)</glowColor></li>
    </comps>
  </ThingDef>

  <ThingDef ParentName="BuildingBase">
    <defName>INH_Wonder_TidalLighthouse</defName>
    <label>tidering tidal lighthouse</label>
    <description>A gleaming Tidering beacon tower. Grants all colonists on the map +0.35 movement speed and +15% trade price improvement.</description>
    <graphicData><texPath>Inheritance/Stage15/Wonders/INH_Wonder_TidalLighthouse</texPath><graphicClass>Graphic_Single</graphicClass><drawSize>(3.8, 3.8)</drawSize></graphicData>
    <size>(3,3)</size><altitudeLayer>Building</altitudeLayer><passability>PassThroughOnly</passability><fillPercent>0.65</fillPercent><rotatable>false</rotatable>
    <designationCategory>Misc</designationCategory>
    <statBases><MaxHitPoints>1750</MaxHitPoints><WorkToBuild>18000</WorkToBuild><Beauty>50</Beauty><Flammability>0.1</Flammability></statBases>
    <costList><Steel>380</Steel><Silver>800</Silver><ComponentIndustrial>8</ComponentIndustrial></costList>
    <comps>
      <li Class="Inheritance.Core.CompProperties_WonderAura"><hediffDefName>INH_Hediff_Wonder_TidalLighthouse</hediffDefName></li>
      <li Class="CompProperties_Glower"><glowRadius>12</glowRadius><glowColor>(110, 235, 235, 0)</glowColor></li>
    </comps>
  </ThingDef>

  <ThingDef ParentName="BuildingBase">
    <defName>INH_Wonder_StarObservatory</defName>
    <label>skymark star observatory</label>
    <description>An elevated Skymark astrolabe dome. Grants all colonists on the map +35% research speed and +4 shooting accuracy.</description>
    <graphicData><texPath>Inheritance/Stage15/Wonders/INH_Wonder_StarObservatory</texPath><graphicClass>Graphic_Single</graphicClass><drawSize>(3.8, 3.8)</drawSize></graphicData>
    <size>(3,3)</size><altitudeLayer>Building</altitudeLayer><passability>PassThroughOnly</passability><fillPercent>0.65</fillPercent><rotatable>false</rotatable>
    <designationCategory>Misc</designationCategory>
    <statBases><MaxHitPoints>1750</MaxHitPoints><WorkToBuild>19000</WorkToBuild><Beauty>55</Beauty><Flammability>0.1</Flammability></statBases>
    <costList><Steel>360</Steel><Plasteel>70</Plasteel><Gold>35</Gold><ComponentIndustrial>10</ComponentIndustrial></costList>
    <comps>
      <li Class="Inheritance.Core.CompProperties_WonderAura"><hediffDefName>INH_Hediff_Wonder_StarObservatory</hediffDefName></li>
      <li Class="CompProperties_Glower"><glowRadius>10</glowRadius><glowColor>(245, 235, 195, 0)</glowColor></li>
    </comps>
  </ThingDef>
</Defs>
'@
Write-Utf8File (Join-Path $CoreDir 'Defs\Inheritance_17\Stage15_MegaWonders6.xml') $wondersXml

# 3. Custom Weather GameConditions + Incidents + 2 Dedicated BGM SongDefs + 6 Ability SoundDefs
$weatherAudioXml = @'
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <HediffDef>
    <defName>INH_Hediff_MemoryMistBuff</defName>
    <label>memory mist inspiration</label>
    <description>Golden ancestral mist sharpens research speed, skill learning, and psychic resonance.</description>
    <hediffClass>HediffWithComps</hediffClass><isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statOffsets><ResearchSpeed>0.40</ResearchSpeed><GlobalLearningFactor>0.30</GlobalLearningFactor><PsychicSensitivity>0.25</PsychicSensitivity></statOffsets></li></stages>
  </HediffDef>
  <HediffDef>
    <defName>INH_Hediff_ForgeHeatwaveBuff</defName>
    <label>forge heatwave tempo</label>
    <description>Superheated currents accelerate crafting, smithing, and smelting work across the map.</description>
    <hediffClass>HediffWithComps</hediffClass><isBad>false</isBad>
    <comps><li Class="HediffCompProperties_Disappears"><disappearsAfterTicks>450</disappearsAfterTicks></li></comps>
    <stages><li><statOffsets><WorkSpeedGlobal>0.35</WorkSpeedGlobal></statOffsets></li></stages>
  </HediffDef>

  <GameConditionDef>
    <defName>INH_Cond_BleachedSporeStorm</defName>
    <conditionClass>Inheritance.Core.GameCondition_BleachedSporeStorm</conditionClass>
    <label>bleached spore storm</label>
    <description>Luminous Reduction spores drift across the sky, tinting the atmosphere pale cyan while raining crystallized mineral shards onto the outskirts.</description>
    <endMessage>The bleached spore storm is clearing.</endMessage>
    <letterText>A bleached spore storm has swept over the region. Eerie cyan spores shimmer overhead, periodically precipitating valuable reduction crystal shards onto open ground.</letterText>
    <letterDef>NeutralEvent</letterDef>
    <canBePermanent>false</canBePermanent>
  </GameConditionDef>

  <GameConditionDef>
    <defName>INH_Cond_MemoryMist</defName>
    <conditionClass>Inheritance.Core.GameCondition_MemoryMist</conditionClass>
    <label>starmound memory mist</label>
    <description>Warm golden acoustic mist blankets the valley, accelerating research, learning, and psychic sensitivity.</description>
    <endMessage>The Starmound memory mist is dissipating.</endMessage>
    <letterText>A warm golden Starmound memory mist has settled over your colony. Colonists enjoy heightened research speed, learning, and psychic attunement while it lasts.</letterText>
    <letterDef>PositiveEvent</letterDef>
    <canBePermanent>false</canBePermanent>
  </GameConditionDef>

  <GameConditionDef>
    <defName>INH_Cond_ForgeHeatwave</defName>
    <conditionClass>Inheritance.Core.GameCondition_ForgeHeatwave</conditionClass>
    <label>forge thermal wave</label>
    <description>Intense geothermal winds raise temperatures by +14C while supercharging all colony crafting and labor by +35%.</description>
    <endMessage>The Forge thermal wave is subsiding.</endMessage>
    <letterText>A searing Forge thermal wave has rolled across the land (+14C). Mind heatstroke, but take advantage of the +35% global work speed surge!</letterText>
    <letterDef>NeutralEvent</letterDef>
    <canBePermanent>false</canBePermanent>
  </GameConditionDef>

  <IncidentDef>
    <defName>INH_Incident_BleachedSporeStorm</defName>
    <label>bleached spore storm</label>
    <category>Misc</category>
    <targetTags><li>Map_PlayerHome</li></targetTags>
    <workerClass>IncidentWorker_MakeGameCondition</workerClass>
    <gameCondition>INH_Cond_BleachedSporeStorm</gameCondition>
    <letterLabel>Bleached spore storm</letterLabel>
    <letterDef>NeutralEvent</letterDef>
    <baseChance>1.0</baseChance>
    <minRefireDays>18</minRefireDays>
    <durationDays>1.5~2.5</durationDays>
  </IncidentDef>

  <IncidentDef>
    <defName>INH_Incident_MemoryMist</defName>
    <label>starmound memory mist</label>
    <category>Misc</category>
    <targetTags><li>Map_PlayerHome</li></targetTags>
    <workerClass>IncidentWorker_MakeGameCondition</workerClass>
    <gameCondition>INH_Cond_MemoryMist</gameCondition>
    <letterLabel>Starmound memory mist</letterLabel>
    <letterDef>PositiveEvent</letterDef>
    <baseChance>1.2</baseChance>
    <minRefireDays>15</minRefireDays>
    <durationDays>1.5~2.5</durationDays>
  </IncidentDef>

  <IncidentDef>
    <defName>INH_Incident_ForgeHeatwave</defName>
    <label>forge thermal wave</label>
    <category>Misc</category>
    <targetTags><li>Map_PlayerHome</li></targetTags>
    <workerClass>IncidentWorker_MakeGameCondition</workerClass>
    <gameCondition>INH_Cond_ForgeHeatwave</gameCondition>
    <letterLabel>Forge thermal wave</letterLabel>
    <letterDef>NeutralEvent</letterDef>
    <baseChance>1.0</baseChance>
    <minRefireDays>18</minRefireDays>
    <durationDays>1.5~2.5</durationDays>
  </IncidentDef>

  <!-- Dedicated Hive Biome & Overmind Boss Loop BGM -->
  <SongDef>
    <defName>INH_Music_HiveDomain</defName>
    <playOnMap>false</playOnMap>
    <clipPath>Inheritance/Stage15/Music/INH_Music_HiveDomain</clipPath>
    <volume>0.80</volume>
    <tense>true</tense>
  </SongDef>
  <SongDef>
    <defName>INH_Music_OvermindBoss</defName>
    <playOnMap>false</playOnMap>
    <clipPath>Inheritance/Stage15/Music/INH_Music_OvermindBoss</clipPath>
    <volume>0.92</volume>
    <tense>true</tense>
  </SongDef>

  <!-- 6 Racial Ability SFX -->
  <SoundDef>
    <defName>INH_Sfx_Ability_MemoryWeight</defName><context>MapOnly</context><maxSimultaneous>3</maxSimultaneous>
    <subSounds><li><grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Stage15/Sfx/INH_Sfx_Ability_MemoryWeight</clipPath></li></grains><volumeRange>42~48</volumeRange></li></subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sfx_Ability_RootMend</defName><context>MapOnly</context><maxSimultaneous>3</maxSimultaneous>
    <subSounds><li><grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Stage15/Sfx/INH_Sfx_Ability_RootMend</clipPath></li></grains><volumeRange>42~48</volumeRange></li></subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sfx_Ability_ForgeOverdrive</defName><context>MapOnly</context><maxSimultaneous>3</maxSimultaneous>
    <subSounds><li><grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Stage15/Sfx/INH_Sfx_Ability_ForgeOverdrive</clipPath></li></grains><volumeRange>44~50</volumeRange></li></subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sfx_Ability_FrostBastion</defName><context>MapOnly</context><maxSimultaneous>3</maxSimultaneous>
    <subSounds><li><grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Stage15/Sfx/INH_Sfx_Ability_FrostBastion</clipPath></li></grains><volumeRange>42~48</volumeRange></li></subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sfx_Ability_TideBlink</defName><context>MapOnly</context><maxSimultaneous>3</maxSimultaneous>
    <subSounds><li><grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Stage15/Sfx/INH_Sfx_Ability_TideBlink</clipPath></li></grains><volumeRange>42~48</volumeRange></li></subSounds>
  </SoundDef>
  <SoundDef>
    <defName>INH_Sfx_Ability_SkyMark</defName><context>MapOnly</context><maxSimultaneous>3</maxSimultaneous>
    <subSounds><li><grains><li Class="AudioGrain_Clip"><clipPath>Inheritance/Stage15/Sfx/INH_Sfx_Ability_SkyMark</clipPath></li></grains><volumeRange>42~48</volumeRange></li></subSounds>
  </SoundDef>
</Defs>
'@
Write-Utf8File (Join-Path $CoreDir 'Defs\Inheritance_17\Stage15_WeatherAndAudio.xml') $weatherAudioXml

# 4. Ancient Vault WorldObject & Sealed Reliquary Chest (in World)
$vaultXml = @'
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <WorldObjectDef>
    <defName>INH_WorldObject_AncientVault</defName>
    <label>ancient inheritance vault</label>
    <description>A sealed pre-collapse repository built by the Six Nations. Guarded by automated turrets and hostiles, containing priceless relics, alloys, and genetic caches.</description>
    <worldObjectClass>Inheritance.World.WorldObject_AncientInheritanceVault</worldObjectClass>
    <texture>Inheritance/Stage15/INH_Vault_WorldIcon</texture>
    <expandingIcon>true</expandingIcon>
    <expandingIconTexture>Inheritance/Stage15/INH_Vault_WorldIcon</expandingIconTexture>
    <expandingIconPriority>65</expandingIconPriority>
    <useDynamicDrawer>false</useDynamicDrawer>
    <canBePlayerHome>false</canBePlayerHome>
    <blockExitGridUntilBattleIsWon>false</blockExitGridUntilBattleIsWon>
  </WorldObjectDef>

  <ThingDef ParentName="BuildingBase">
    <defName>INH_Building_AncientVaultChest</defName>
    <label>sealed inheritance reliquary</label>
    <description>An armored ancient vault cache holding Six-Nation heirlooms, refined reduction alloy, and rare genetic packs. Clear nearby defenders to unseal, or force it open.</description>
    <graphicData>
      <texPath>Inheritance/Stage15/INH_Vault_Chest</texPath>
      <graphicClass>Graphic_Single</graphicClass>
      <drawSize>(1.6, 1.6)</drawSize>
    </graphicData>
    <size>(2,1)</size>
    <altitudeLayer>Building</altitudeLayer>
    <passability>PassThroughOnly</passability>
    <fillPercent>0.65</fillPercent>
    <selectable>true</selectable>
    <rotatable>false</rotatable>
    <useHitPoints>true</useHitPoints>
    <statBases>
      <MaxHitPoints>450</MaxHitPoints>
      <Flammability>0</Flammability>
      <Beauty>25</Beauty>
    </statBases>
    <comps>
      <li Class="Inheritance.World.CompProperties_VaultLootCache" />
      <li Class="CompProperties_Glower"><glowRadius>5</glowRadius><glowColor>(245, 210, 130, 0)</glowColor></li>
    </comps>
  </ThingDef>
</Defs>
'@
Write-Utf8File (Join-Path $WorldDir 'Defs\Inheritance_17\Stage15_AncientVault.xml') $vaultXml

# 5. Japanese DefInjected for Core & World
$jaCoreThings = @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Prod_StoneScale.label>石甲鱗</INH_Prod_StoneScale.label>
  <INH_Prod_StoneScale.description>星墓の石甲亀から採れる硬質な鉱物鱗。防具補強や高価な交易品となる。</INH_Prod_StoneScale.description>
  <INH_Prod_BarkTruffle.label>樹角茸</INH_Prod_BarkTruffle.label>
  <INH_Prod_BarkTruffle.description>鉄樹の樹角鹿の角に実る香り高い薬用茸。</INH_Prod_BarkTruffle.description>
  <INH_Prod_EmberPelt.label>熾鉄毛皮</INH_Prod_EmberPelt.label>
  <INH_Prod_EmberPelt.description>炉の溶岩犬から梳き採る耐熱性の高い金属質毛皮。</INH_Prod_EmberPelt.description>
  <INH_Prod_FrostFleece.label>雪嶺白毛</INH_Prod_FrostFleece.label>
  <INH_Prod_FrostFleece.description>白冠の雪嶺白狼から刈り取る極寒耐性に優れた白銀の柔毛。</INH_Prod_FrostFleece.description>
  <INH_Prod_TideEgg.label>潮歩の真珠卵</INH_Prod_TideEgg.label>
  <INH_Prod_TideEgg.description>潮環の潮歩ワニが産む真珠色の高級珍味卵。</INH_Prod_TideEgg.description>
  <INH_Prod_SkyPlume.label>風翼羽</INH_Prod_SkyPlume.label>
  <INH_Prod_SkyPlume.description>空標の風翼鳥が換羽で落とす超軽量の虹色風切羽。</INH_Prod_SkyPlume.description>
  <INH_Animal_StoneTortoise.label>石甲亀</INH_Animal_StoneTortoise.label>
  <INH_Animal_StoneTortoise.description>星墓の民が育てる鉱物甲羅の重装荷運び亀。高い防御力と積載量を誇り、定期的に石甲鱗を産出する。</INH_Animal_StoneTortoise.description>
  <INH_Animal_BarkStag.label>樹角鹿</INH_Animal_BarkStag.label>
  <INH_Animal_BarkStag.description>鉄樹の民の優雅な森の伴侶獣。運搬と戦闘に優れ、定期的に薬用の樹角茸を実らせる。</INH_Animal_BarkStag.description>
  <INH_Animal_EmberHound.label>溶岩犬</INH_Animal_EmberHound.label>
  <INH_Animal_EmberHound.description>炉の民の耐熱戦闘猟犬。炎を恐れず灼熱の噛みつきを放ち、熾鉄毛皮を産出する。</INH_Animal_EmberHound.description>
  <INH_Animal_FrostWolf.label>雪嶺白狼</INH_Animal_FrostWolf.label>
  <INH_Animal_FrostWolf.description>白冠の民の極寒高速狼。猛吹雪でも自在に駆け、雪嶺白毛を産出する。</INH_Animal_FrostWolf.description>
  <INH_Animal_TideDrake.label>潮歩ワニ</INH_Animal_TideDrake.label>
  <INH_Animal_TideDrake.description>潮環の民の水陸両用運搬爬虫類。強靭な顎と積載力を備え、潮歩の真珠卵を産む。</INH_Animal_TideDrake.description>
  <INH_Animal_SkymarkRoc.label>風翼鳥</INH_Animal_SkymarkRoc.label>
  <INH_Animal_SkymarkRoc.description>空標の民の高速偵察巨鳥。圧倒的な機動力で運び、風翼羽を産出する。</INH_Animal_SkymarkRoc.description>
  <INH_Prod_MossWool.label>苔羊毛</INH_Prod_MossWool.label>
  <INH_Prod_MossWool.description>苔毛羊から刈り取る淡い若草色の柔毛。防寒・耐熱ともに優れた衣類素材になる。</INH_Prod_MossWool.description>
  <INH_Prod_CrystalFur.label>晶毛</INH_Prod_CrystalFur.label>
  <INH_Prod_CrystalFur.description>晶背ヒョウから採れる微細な結晶繊維を含む高級毛皮。高い防御性能と断熱性を併せ持つ。</INH_Prod_CrystalFur.description>
  <INH_Egg_CrestFowlUnfert.label>冠羽鳥の卵（無精）</INH_Egg_CrestFowlUnfert.label>
  <INH_Egg_CrestFowlUnfert.description>冠羽鳥が産んだ栄養豊富な卵。料理の食材として重宝される。</INH_Egg_CrestFowlUnfert.description>
  <INH_Egg_CrestFowlFert.label>冠羽鳥の卵（有精）</INH_Egg_CrestFowlFert.label>
  <INH_Egg_CrestFowlFert.description>冠羽鳥の有精卵。温めるとヒナが孵る。</INH_Egg_CrestFowlFert.description>
  <INH_Animal_SphereOx.label>継承圏の大角牛</INH_Animal_SphereOx.label>
  <INH_Animal_SphereOx.description>六国全域で飼育される温厚な大型家畜。豊富なミルクと圧倒的なキャラバン積載量を誇る。</INH_Animal_SphereOx.description>
  <INH_Animal_MossSheep.label>苔毛羊</INH_Animal_MossSheep.label>
  <INH_Animal_MossSheep.description>若草色の柔毛を纏う全天候型の牧場羊。衣類素材になる《苔羊毛》を定期的に刈り取れる。</INH_Animal_MossSheep.description>
  <INH_Animal_LanternFox.label>灯尾キツネ</INH_Animal_LanternFox.label>
  <INH_Animal_LanternFox.description>尻尾の先が温かく光る賢く人懐っこいキツネ。六国共通の癒やし系マスコット＆運搬ペット。</INH_Animal_LanternFox.description>
  <INH_Animal_CrestFowl.label>冠羽鳥</INH_Animal_CrestFowl.label>
  <INH_Animal_CrestFowl.description>鮮やかな紅の冠羽を持つ惑星共通の家禽。繁殖が早く毎日卵を産む頼もしい食料源。</INH_Animal_CrestFowl.description>
  <INH_Animal_DuneStrider.label>砂丘疾走獣</INH_Animal_DuneStrider.label>
  <INH_Animal_DuneStrider.description>乾燥地帯や砂漠を猛スピードで駆ける長脚の荷運び獣。高速キャラバン遠征に最適。</INH_Animal_DuneStrider.description>
  <INH_Animal_CrystalStalker.label>晶背ヒョウ</INH_Animal_CrystalStalker.label>
  <INH_Animal_CrystalStalker.description>背中に蒼い結晶鬣を宿した惑星の頂点捕食者。手なずければ最強クラスの戦闘ペットになり希少な《晶毛》も産出する。</INH_Animal_CrystalStalker.description>
  <INH_Wonder_MemorySpire.label>星墓の記憶尖塔</INH_Wonder_MemorySpire.label>
  <INH_Wonder_MemorySpire.description>星墓文明の象徴建築（ワンダー）。マップ全体の入植者の被ダメージを10%軽減し精神を安定させる。</INH_Wonder_MemorySpire.description>
  <INH_Wonder_GrandMotherTree.label>鉄樹の大母樹殿</INH_Wonder_GrandMotherTree.label>
  <INH_Wonder_GrandMotherTree.description>鉄樹文明の象徴建築（ワンダー）。マップ全体の入植者の自然治癒+50%・免疫獲得+15%をもたらす。</INH_Wonder_GrandMotherTree.description>
  <INH_Wonder_DeepForgeCore.label>炉の深層溶鉱炉</INH_Wonder_DeepForgeCore.label>
  <INH_Wonder_DeepForgeCore.description>炉文明の象徴建築（ワンダー）。3200Wを発電しつつマップ全体の作業速度+25%・建築速度+20%をもたらす。</INH_Wonder_DeepForgeCore.description>
  <INH_Wonder_FrostCathedral.label>白冠の氷晶大聖堂</INH_Wonder_FrostCathedral.label>
  <INH_Wonder_FrostCathedral.description>白冠文明の象徴建築（ワンダー）。マップ全体の入植者の近接火力1.15倍・移動速度上昇をもたらす。</INH_Wonder_FrostCathedral.description>
  <INH_Wonder_TidalLighthouse.label>潮環の潮汐灯台</INH_Wonder_TidalLighthouse.label>
  <INH_Wonder_TidalLighthouse.description>潮環文明の象徴建築（ワンダー）。マップ全体の移動速度+0.35・交易価格+15%をもたらす。</INH_Wonder_TidalLighthouse.description>
  <INH_Wonder_StarObservatory.label>空標の星図天文台</INH_Wonder_StarObservatory.label>
  <INH_Wonder_StarObservatory.description>空標文明の象徴建築（ワンダー）。マップ全体の研究速度+35%・射撃精度+4をもたらす。</INH_Wonder_StarObservatory.description>
</LanguageData>
'@
Write-Utf8File (Join-Path $CoreDir 'Languages\Japanese\DefInjected\ThingDef\Stage15_WorldContent_JA.xml') $jaCoreThings

$jaCorePawnKinds = @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Animal_StoneTortoise.label>石甲亀</INH_Animal_StoneTortoise.label>
  <INH_Animal_BarkStag.label>樹角鹿</INH_Animal_BarkStag.label>
  <INH_Animal_EmberHound.label>溶岩犬</INH_Animal_EmberHound.label>
  <INH_Animal_FrostWolf.label>雪嶺白狼</INH_Animal_FrostWolf.label>
  <INH_Animal_TideDrake.label>潮歩ワニ</INH_Animal_TideDrake.label>
  <INH_Animal_SkymarkRoc.label>風翼鳥</INH_Animal_SkymarkRoc.label>
  <INH_Animal_SphereOx.label>継承圏の大角牛</INH_Animal_SphereOx.label>
  <INH_Animal_MossSheep.label>苔毛羊</INH_Animal_MossSheep.label>
  <INH_Animal_LanternFox.label>灯尾キツネ</INH_Animal_LanternFox.label>
  <INH_Animal_CrestFowl.label>冠羽鳥</INH_Animal_CrestFowl.label>
  <INH_Animal_DuneStrider.label>砂丘疾走獣</INH_Animal_DuneStrider.label>
  <INH_Animal_CrystalStalker.label>晶背ヒョウ</INH_Animal_CrystalStalker.label>
</LanguageData>
'@
Write-Utf8File (Join-Path $CoreDir 'Languages\Japanese\DefInjected\PawnKindDef\Stage15_WorldContent_JA.xml') $jaCorePawnKinds

$jaCoreHediffs = @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Hediff_Wonder_MemorySpire.label>記憶尖塔の加護</INH_Hediff_Wonder_MemorySpire.label>
  <INH_Hediff_Wonder_MemorySpire.description>記憶尖塔の共鳴により被ダメージ-10%・精神安定の恩恵を受けている。</INH_Hediff_Wonder_MemorySpire.description>
  <INH_Hediff_Wonder_GrandMotherTree.label>大母樹殿の恵み</INH_Hediff_Wonder_GrandMotherTree.label>
  <INH_Hediff_Wonder_GrandMotherTree.description>大母樹殿の芳香により自然治癒+50%・免疫獲得+15%の恩恵を受けている。</INH_Hediff_Wonder_GrandMotherTree.description>
  <INH_Hediff_Wonder_DeepForgeCore.label>深層溶鉱炉の鼓動</INH_Hediff_Wonder_DeepForgeCore.label>
  <INH_Hediff_Wonder_DeepForgeCore.description>深層溶鉱炉の熱波により作業速度+25%・建築速度+20%の恩恵を受けている。</INH_Hediff_Wonder_DeepForgeCore.description>
  <INH_Hediff_Wonder_FrostCathedral.label>氷晶大聖堂の威光</INH_Hediff_Wonder_FrostCathedral.label>
  <INH_Hediff_Wonder_FrostCathedral.description>氷晶大聖堂の加護により近接火力1.15倍・移動速度上昇の恩恵を受けている。</INH_Hediff_Wonder_FrostCathedral.description>
  <INH_Hediff_Wonder_TidalLighthouse.label>潮汐灯台の導き</INH_Hediff_Wonder_TidalLighthouse.label>
  <INH_Hediff_Wonder_TidalLighthouse.description>潮汐灯台の導きにより移動速度+0.35・交易価格+15%の恩恵を受けている。</INH_Hediff_Wonder_TidalLighthouse.description>
  <INH_Hediff_Wonder_StarObservatory.label>星図天文台の啓示</INH_Hediff_Wonder_StarObservatory.label>
  <INH_Hediff_Wonder_StarObservatory.description>星図天文台の同期により研究速度+35%・射撃精度+4の恩恵を受けている。</INH_Hediff_Wonder_StarObservatory.description>
  <INH_Hediff_Doctrine_Commerce.label>方針：開拓商業国家</INH_Hediff_Doctrine_Commerce.label>
  <INH_Hediff_Doctrine_Commerce.description>交易価格+15%・交渉力+20%・移動速度+0.25。</INH_Hediff_Doctrine_Commerce.description>
  <INH_Hediff_Doctrine_Bastion.label>方針：鉄壁防衛国家</INH_Hediff_Doctrine_Bastion.label>
  <INH_Hediff_Doctrine_Bastion.description>被ダメージ-10%・射撃精度+3・近接命中+3。</INH_Hediff_Doctrine_Bastion.description>
  <INH_Hediff_Doctrine_Academy.label>方針：継承学術国家</INH_Hediff_Doctrine_Academy.label>
  <INH_Hediff_Doctrine_Academy.description>研究速度+30%・学習速度+25%・精神感応+15%。</INH_Hediff_Doctrine_Academy.description>
  <INH_Hediff_Doctrine_Harmony.label>方針：六国融和国家</INH_Hediff_Doctrine_Harmony.label>
  <INH_Hediff_Doctrine_Harmony.description>社交影響+25%・精神崩壊限界-6%・作業速度+8%。</INH_Hediff_Doctrine_Harmony.description>
  <INH_Hediff_MemoryMistBuff.label>星墓の記憶霧</INH_Hediff_MemoryMistBuff.label>
  <INH_Hediff_MemoryMistBuff.description>黄金の霧により研究速度+40%・学習速度+30%・精神感応+25%。</INH_Hediff_MemoryMistBuff.description>
  <INH_Hediff_ForgeHeatwaveBuff.label>炉の熱風活性</INH_Hediff_ForgeHeatwaveBuff.label>
  <INH_Hediff_ForgeHeatwaveBuff.description>灼熱の風により全作業速度が+35%加速している。</INH_Hediff_ForgeHeatwaveBuff.description>
</LanguageData>
'@
Write-Utf8File (Join-Path $CoreDir 'Languages\Japanese\DefInjected\HediffDef\Stage15_WorldContent_JA.xml') $jaCoreHediffs

$jaCoreConds = @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Cond_BleachedSporeStorm.label>白化胞子嵐</INH_Cond_BleachedSporeStorm.label>
  <INH_Cond_BleachedSporeStorm.description>空が青白く発光し、辺境へ《還元結晶片》の結晶塊が降り注ぐ還元異常気象。</INH_Cond_BleachedSporeStorm.description>
  <INH_Cond_BleachedSporeStorm.endMessage>白化胞子嵐が収まりつつある。</INH_Cond_BleachedSporeStorm.endMessage>
  <INH_Cond_BleachedSporeStorm.letterText>《白化胞子嵐》が発生した。空が幻想的な蒼白に染まり、嵐の間マップ外周へ希少な《還元結晶片》の隕石塊が降り注ぐ。</INH_Cond_BleachedSporeStorm.letterText>
  <INH_Cond_MemoryMist.label>星墓の記憶霧</INH_Cond_MemoryMist.label>
  <INH_Cond_MemoryMist.description>黄金色の音響霧が漂い、全入植者の研究・学習・精神感応が大きく上昇する。</INH_Cond_MemoryMist.description>
  <INH_Cond_MemoryMist.endMessage>星墓の記憶霧が晴れていく。</INH_Cond_MemoryMist.endMessage>
  <INH_Cond_MemoryMist.letterText>温かな黄金色の《星墓の記憶霧》が拠点一帯を包んだ。継続中、入植者の研究・学習・精神感応が大きく向上する。</INH_Cond_MemoryMist.letterText>
  <INH_Cond_ForgeHeatwave.label>炉の熱風波</INH_Cond_ForgeHeatwave.label>
  <INH_Cond_ForgeHeatwave.description>気温が+14℃上昇する灼熱風だが、全作業速度が+35%加速する。</INH_Cond_ForgeHeatwave.description>
  <INH_Cond_ForgeHeatwave.endMessage>炉の熱風波が遠ざかっていく。</INH_Cond_ForgeHeatwave.endMessage>
  <INH_Cond_ForgeHeatwave.letterText>灼熱の《炉の熱風波》（+14℃）が到来した。熱中症に注意しつつ、全作業速度+35%の恩恵を活かそう。</INH_Cond_ForgeHeatwave.letterText>
</LanguageData>
'@
Write-Utf8File (Join-Path $CoreDir 'Languages\Japanese\DefInjected\GameConditionDef\Stage15_WorldContent_JA.xml') $jaCoreConds

$jaCoreIncidents = @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Incident_BleachedSporeStorm.label>白化胞子嵐</INH_Incident_BleachedSporeStorm.label>
  <INH_Incident_BleachedSporeStorm.letterLabel>白化胞子嵐</INH_Incident_BleachedSporeStorm.letterLabel>
  <INH_Incident_MemoryMist.label>星墓の記憶霧</INH_Incident_MemoryMist.label>
  <INH_Incident_MemoryMist.letterLabel>星墓の記憶霧</INH_Incident_MemoryMist.letterLabel>
  <INH_Incident_ForgeHeatwave.label>炉の熱風波</INH_Incident_ForgeHeatwave.label>
  <INH_Incident_ForgeHeatwave.letterLabel>炉の熱風波</INH_Incident_ForgeHeatwave.letterLabel>
</LanguageData>
'@
Write-Utf8File (Join-Path $CoreDir 'Languages\Japanese\DefInjected\IncidentDef\Stage15_WorldContent_JA.xml') $jaCoreIncidents

$jaWorldVault = @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_WorldObject_AncientVault.label>古代《継承庫》</INH_WorldObject_AncientVault.label>
  <INH_WorldObject_AncientVault.description>六文明が旧時代に封印した古代遺跡。防衛タレットと守備隊を突破すれば、継承遺物や精製還元合金、希少遺伝子パックが手に入る。</INH_WorldObject_AncientVault.description>
</LanguageData>
'@
Write-Utf8File (Join-Path $WorldDir 'Languages\Japanese\DefInjected\WorldObjectDef\Stage15_AncientVault_JA.xml') $jaWorldVault

$jaWorldChest = @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Building_AncientVaultChest.label>封印された古代継承宝物庫</INH_Building_AncientVaultChest.label>
  <INH_Building_AncientVaultChest.description>六国の継承遺物や精製還元合金、希少遺伝子パックが納められた封印金庫。周囲の敵を排除して開封するか破壊すると報酬が取り出せる。</INH_Building_AncientVaultChest.description>
</LanguageData>
'@
Write-Utf8File (Join-Path $WorldDir 'Languages\Japanese\DefInjected\ThingDef\Stage15_AncientVault_JA.xml') $jaWorldChest

Write-Host "[4l/5] Wired Stage 15 Animals (6+6 products), Mega-Wonders (6), Doctrines (4), Weather (3), Ancient Vault, Music (2), and Ability SFX (6)."

$wireMoreAnimals = Join-Path $PSScriptRoot 'Wire-Stage15CommonAnimals12More.ps1'
if (Test-Path -LiteralPath $wireMoreAnimals) {
    & $wireMoreAnimals -CoreDir $CoreDir
}

# Auto-wire dedicated Baby animal textures (*_Baby_{south,east,north}.png) into lifeStages[0] when present!
$babyTexDir = Join-Path $CoreDir 'Textures\Inheritance\Stage15\Animals'
$babyWired = 0
if (Test-Path -LiteralPath $babyTexDir) {
    $rs = New-Object System.Xml.XmlReaderSettings
    $rs.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $rs.XmlResolver = $null
    foreach ($af in @('Stage15_Animals6.xml', 'Stage15_CommonAnimals6.xml', 'Stage15_CommonAnimals12More.xml')) {
        $ap = Join-Path $CoreDir "Defs\Inheritance_17\$af"
        if (-not (Test-Path -LiteralPath $ap -PathType Leaf)) { continue }
        $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null
        $rd = [System.Xml.XmlReader]::Create($ap, $rs)
        try { $doc.Load($rd) } finally { $rd.Close() }
        $changed = $false
        foreach ($pk in $doc.SelectNodes('/Defs/PawnKindDef')) {
            $dn = [string]$pk.defName
            if ([string]::IsNullOrWhiteSpace($dn)) { continue }
            if (Test-Path -LiteralPath (Join-Path $babyTexDir ($dn + '_Baby_south.png')) -PathType Leaf) {
                $firstTex = $pk.SelectSingleNode('lifeStages/li[1]/bodyGraphicData/texPath')
                if ($null -ne $firstTex) {
                    $firstTex.InnerText = "Inheritance/Stage15/Animals/${dn}_Baby"
                    $changed = $true
                    $babyWired++
                }
            }
        }
        if ($changed) {
            $ws = New-Object System.Xml.XmlWriterSettings
            $ws.Indent = $true; $ws.Encoding = $utf8
            $wr = [System.Xml.XmlWriter]::Create($ap, $ws)
            try { $doc.Save($wr) } finally { $wr.Close() }
        }
    }
}
if ($babyWired -gt 0) { Write-Host "[4l-3/5] Auto-wired $babyWired dedicated Baby animal textures (*_Baby) into lifeStages[0]." }
