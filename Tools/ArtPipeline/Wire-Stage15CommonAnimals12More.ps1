param(
    [Parameter(Mandatory=$true)][string]$CoreDir
)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Write-Utf8File([string]$fullPath, [string]$content) {
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($fullPath)) | Out-Null
    [IO.File]::WriteAllText($fullPath, $content, $utf8)
}

$xml = @'
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <!-- 4 New Shared Animal Products -->
  <ThingDef ParentName="WoolBase">
    <defName>INH_Prod_LuminousSilk</defName>
    <label>luminous moth silk</label>
    <description>Gossamer pale-cyan silk spun by luminous silk-moths. Featherlight, luxurious, and valued across all Six Nations.</description>
    <possessionCount>25</possessionCount>
    <statBases>
      <MarketValue>5.8</MarketValue>
      <StuffPower_Armor_Sharp>0.95</StuffPower_Armor_Sharp>
      <StuffPower_Insulation_Cold>26</StuffPower_Insulation_Cold>
      <StuffPower_Insulation_Heat>26</StuffPower_Insulation_Heat>
    </statBases>
    <stuffProps><color>(184,236,232)</color><commonality>0.09</commonality></stuffProps>
    <graphicData><color>(184,236,232)</color></graphicData>
  </ThingDef>

  <ThingDef ParentName="WoolBase">
    <defName>INH_Prod_GlacierWool</defName>
    <label>glacier yak wool</label>
    <description>Dense arctic undercoat sheared from glacier behemoth yaks. Unrivaled cold insulation for deep-winter expeditions.</description>
    <possessionCount>30</possessionCount>
    <statBases>
      <MarketValue>4.5</MarketValue>
      <StuffPower_Insulation_Cold>38</StuffPower_Insulation_Cold>
      <StuffPower_Insulation_Heat>8</StuffPower_Insulation_Heat>
    </statBases>
    <stuffProps><color>(224,234,244)</color><commonality>0.12</commonality></stuffProps>
    <graphicData><color>(224,234,244)</color></graphicData>
  </ThingDef>

  <ThingDef ParentName="ResourceBase">
    <defName>INH_Prod_CoralChitin</defName>
    <label>coral kingcrab chitin</label>
    <description>Calcified coral-pink carapace plates shed by shoreline kingcrabs. Prized by artisans and merchants.</description>
    <graphicData><texPath>Inheritance/Stage15/Products/INH_Prod_CoralChitin</texPath><graphicClass>Graphic_Single</graphicClass></graphicData>
    <statBases><MarketValue>17</MarketValue><Mass>0.35</Mass><Flammability>0.05</Flammability></statBases>
    <thingCategories><li>ResourcesRaw</li></thingCategories>
  </ThingDef>

  <ThingDef ParentName="WoolBase">
    <defName>INH_Prod_StarlightFur</defName>
    <label>starlight bear fur</label>
    <description>Legendary midnight-blue fur speckled with metallic starlight strands. Combines extraordinary armor protection with extreme weather insulation.</description>
    <possessionCount>15</possessionCount>
    <statBases>
      <MarketValue>11.5</MarketValue>
      <StuffPower_Armor_Sharp>1.85</StuffPower_Armor_Sharp>
      <StuffPower_Armor_Blunt>1.15</StuffPower_Armor_Blunt>
      <StuffPower_Armor_Heat>1.20</StuffPower_Armor_Heat>
      <StuffPower_Insulation_Cold>38</StuffPower_Insulation_Cold>
      <StuffPower_Insulation_Heat>24</StuffPower_Insulation_Heat>
    </statBases>
    <stuffProps><color>(62,76,128)</color><commonality>0.03</commonality></stuffProps>
    <graphicData><color>(62,76,128)</color></graphicData>
  </ThingDef>

  <!-- 1. Amber-Tusk Boar -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_AmberBoar</defName>
    <label>amber-tusk boar</label>
    <description>Sturdy omnivorous wild boar distinguished by translucent amber tusks. Hardy, easy to feed, and reliable in close-quarters colony defense.</description>
    <statBases><MoveSpeed>4.9</MoveSpeed><MarketValue>240</MarketValue><ComfyTemperatureMin>-20</ComfyTemperatureMin><ComfyTemperatureMax>48</ComfyTemperatureMax><FilthRate>4</FilthRate><Wildness>0.35</Wildness></statBases>
    <tools>
      <li><label>amber tusks</label><capacities><li>Scratch</li><li>Stab</li></capacities><power>12</power><cooldownTime>1.9</cooldownTime><linkedBodyPartsGroup>TuskAttackTool</linkedBodyPartsGroup></li>
      <li><label>head</label><capacities><li>Blunt</li></capacities><power>8</power><cooldownTime>2.0</cooldownTime><linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>QuadrupedAnimalWithHoovesAndTusks</body><herdAnimal>true</herdAnimal>
      <baseBodySize>0.95</baseBodySize><baseHungerRate>0.35</baseHungerRate><baseHealthScale>1.15</baseHealthScale>
      <foodType>OmnivoreRoughAnimal</foodType><leatherDef>Leather_Pig</leatherDef><trainability>Intermediate</trainability><lifeExpectancy>14</lifeExpectancy>
      <lifeStageAges><li><def>AnimalBaby</def><minAge>0</minAge></li><li><def>AnimalJuvenile</def><minAge>0.18</minAge></li><li><def>AnimalAdult</def><minAge>0.4</minAge></li></lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_SmallScratch_HitPawn</soundMeleeHitPawn><soundMeleeHitBuilding>Pawn_Melee_SmallScratch_HitBuilding</soundMeleeHitBuilding><soundMeleeMiss>Pawn_Melee_SmallScratch_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalCommon</li><li>AnimalFarm</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_AmberBoar</defName><label>amber-tusk boar</label><race>INH_Animal_AmberBoar</race><combatPower>68</combatPower><ecoSystemWeight>0.45</ecoSystemWeight><wildGroupSize>2~5</wildGroupSize>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_AmberBoar</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>0.95</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/WildBoar/Dessicated_WildBoar</texPath><drawSize>0.95</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_AmberBoar</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.3</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/WildBoar/Dessicated_WildBoar</texPath><drawSize>1.3</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_AmberBoar</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.6</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/WildBoar/Dessicated_WildBoar</texPath><drawSize>1.6</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 2. Luminous Silk-Moth -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_GlowMoth</defName>
    <label>luminous silk-moth</label>
    <description>Gentle giant nocturnal moth with glowing pale-cyan wings. Spins lustrous luminous silk prized by tailors across the Sphere.</description>
    <statBases><MoveSpeed>4.6</MoveSpeed><MarketValue>380</MarketValue><ComfyTemperatureMin>-10</ComfyTemperatureMin><ComfyTemperatureMax>50</ComfyTemperatureMax><FilthRate>1</FilthRate><Wildness>0.22</Wildness></statBases>
    <comps><li Class="CompProperties_Shearable"><woolDef>INH_Prod_LuminousSilk</woolDef><shearIntervalDays>8</shearIntervalDays><woolAmount>36</woolAmount></li></comps>
    <tools><li><label>mandibles</label><capacities><li>Bite</li></capacities><power>5</power><cooldownTime>2.0</cooldownTime><linkedBodyPartsGroup>Mouth</linkedBodyPartsGroup></li></tools>
    <race>
      <body>BeetleLike</body><baseBodySize>0.75</baseBodySize><baseHungerRate>0.20</baseHungerRate><baseHealthScale>0.75</baseHealthScale>
      <foodType>VegetarianRoughAnimal</foodType><leatherDef>Leather_Light</leatherDef><trainability>None</trainability><roamMtbDays>3</roamMtbDays><lifeExpectancy>10</lifeExpectancy>
      <lifeStageAges><li><def>AnimalBaby</def><minAge>0</minAge></li><li><def>AnimalJuvenile</def><minAge>0.12</minAge></li><li><def>AnimalAdult</def><minAge>0.3</minAge></li></lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_SmallScratch_HitPawn</soundMeleeHitPawn><soundMeleeHitBuilding>Pawn_Melee_SmallScratch_HitBuilding</soundMeleeHitBuilding><soundMeleeMiss>Pawn_Melee_SmallScratch_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalUncommon</li><li>AnimalFarm</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_GlowMoth</defName><label>luminous silk-moth</label><race>INH_Animal_GlowMoth</race><combatPower>35</combatPower><ecoSystemWeight>0.3</ecoSystemWeight><wildGroupSize>2~4</wildGroupSize>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_GlowMoth</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>0.9</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Megascarab/Dessicated_Megascarab</texPath><drawSize>0.9</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_GlowMoth</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.25</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Megascarab/Dessicated_Megascarab</texPath><drawSize>1.25</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_GlowMoth</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.6</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Megascarab/Dessicated_Megascarab</texPath><drawSize>1.6</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 3. Glacier Behemoth Yak -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_GlacierYak</defName>
    <label>glacier yak</label>
    <description>Colossal polar pack yak adapted to -70C blizzards. Carries massive caravan loads and yields thick insulating glacier wool.</description>
    <statBases><MoveSpeed>4.0</MoveSpeed><MarketValue>560</MarketValue><ComfyTemperatureMin>-70</ComfyTemperatureMin><ComfyTemperatureMax>30</ComfyTemperatureMax><FilthRate>3</FilthRate><Wildness>0.28</Wildness></statBases>
    <comps><li Class="CompProperties_Shearable"><woolDef>INH_Prod_GlacierWool</woolDef><shearIntervalDays>12</shearIntervalDays><woolAmount>65</woolAmount></li></comps>
    <tools>
      <li><label>glacier horns</label><capacities><li>Blunt</li><li>Stab</li></capacities><power>17</power><cooldownTime>2.3</cooldownTime><linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup></li>
      <li><label>hooves</label><capacities><li>Blunt</li></capacities><power>12</power><cooldownTime>2.0</cooldownTime><linkedBodyPartsGroup>FrontLeftLeg</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>QuadrupedAnimalWithHooves</body><packAnimal>true</packAnimal><herdAnimal>true</herdAnimal>
      <baseBodySize>2.4</baseBodySize><baseHungerRate>0.52</baseHungerRate><baseHealthScale>2.15</baseHealthScale>
      <foodType>VegetarianRoughAnimal</foodType><leatherDef>Leather_Heavy</leatherDef><trainability>Intermediate</trainability><roamMtbDays>4</roamMtbDays><lifeExpectancy>24</lifeExpectancy>
      <lifeStageAges><li><def>AnimalBaby</def><minAge>0</minAge></li><li><def>AnimalJuvenile</def><minAge>0.2</minAge></li><li><def>AnimalAdult</def><minAge>0.5</minAge></li></lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_BigBash_HitPawn</soundMeleeHitPawn><soundMeleeHitBuilding>Pawn_Melee_BigBash_HitBuilding</soundMeleeHitBuilding><soundMeleeMiss>Pawn_Melee_BigBash_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalCommon</li><li>AnimalFarm</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_GlacierYak</defName><label>glacier yak</label><race>INH_Animal_GlacierYak</race><combatPower>115</combatPower><ecoSystemWeight>0.85</ecoSystemWeight><wildGroupSize>2~4</wildGroupSize>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_GlacierYak</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.4</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Muffalo/Dessicated_Muffalo</texPath><drawSize>1.4</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_GlacierYak</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.9</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Muffalo/Dessicated_Muffalo</texPath><drawSize>1.9</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_GlacierYak</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>2.45</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Muffalo/Dessicated_Muffalo</texPath><drawSize>2.45</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 4. Mire-Plate Hippo -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_MireHippo</defName>
    <label>mire-plate hippo</label>
    <description>Massive amphibious swamp grazer armored with thick leathery hide plates. Tremendous health pool, crushing jaws, and heavy hauling strength.</description>
    <statBases><MoveSpeed>3.8</MoveSpeed><MarketValue>680</MarketValue><ComfyTemperatureMin>-10</ComfyTemperatureMin><ComfyTemperatureMax>55</ComfyTemperatureMax><ArmorRating_Sharp>0.35</ArmorRating_Sharp><ArmorRating_Blunt>0.35</ArmorRating_Blunt><FilthRate>4</FilthRate><Wildness>0.50</Wildness></statBases>
    <tools>
      <li><label>crushing jaws</label><capacities><li>Bite</li></capacities><power>24</power><cooldownTime>2.5</cooldownTime><linkedBodyPartsGroup>Teeth</linkedBodyPartsGroup></li>
      <li><label>head</label><capacities><li>Blunt</li></capacities><power>16</power><cooldownTime>2.2</cooldownTime><linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>QuadrupedAnimalWithPaws</body><packAnimal>true</packAnimal><herdAnimal>true</herdAnimal>
      <baseBodySize>2.5</baseBodySize><baseHungerRate>0.55</baseHungerRate><baseHealthScale>2.6</baseHealthScale>
      <foodType>VegetarianRoughAnimal</foodType><leatherDef>Leather_Heavy</leatherDef><trainability>Intermediate</trainability><lifeExpectancy>32</lifeExpectancy>
      <lifeStageAges><li><def>AnimalBaby</def><minAge>0</minAge></li><li><def>AnimalJuvenile</def><minAge>0.25</minAge></li><li><def>AnimalAdult</def><minAge>0.6</minAge></li></lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_BigBash_HitPawn</soundMeleeHitPawn><soundMeleeHitBuilding>Pawn_Melee_BigBash_HitBuilding</soundMeleeHitBuilding><soundMeleeMiss>Pawn_Melee_BigBash_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalUncommon</li><li>AnimalFighter</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_MireHippo</defName><label>mire-plate hippo</label><race>INH_Animal_MireHippo</race><combatPower>160</combatPower><ecoSystemWeight>0.9</ecoSystemWeight><wildGroupSize>2~3</wildGroupSize>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_MireHippo</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.4</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Rhinoceros/Dessicated_Rhinoceros</texPath><drawSize>1.4</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_MireHippo</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.95</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Rhinoceros/Dessicated_Rhinoceros</texPath><drawSize>1.95</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_MireHippo</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>2.5</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Rhinoceros/Dessicated_Rhinoceros</texPath><drawSize>2.5</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 5. Pebble-Ear Hare -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_PebbleRabbit</defName>
    <label>pebble-ear hare</label>
    <description>Quick, mottled small herbivore common across meadows and hills. Gentle nuzzling pet and reliable early-colony game.</description>
    <statBases><MoveSpeed>5.8</MoveSpeed><MarketValue>75</MarketValue><ComfyTemperatureMin>-30</ComfyTemperatureMin><ComfyTemperatureMax>45</ComfyTemperatureMax><FilthRate>1</FilthRate><Wildness>0.20</Wildness></statBases>
    <tools><li><label>teeth</label><capacities><li>Bite</li></capacities><power>4</power><cooldownTime>1.6</cooldownTime><linkedBodyPartsGroup>Teeth</linkedBodyPartsGroup></li></tools>
    <race>
      <body>QuadrupedAnimalWithPawsAndTail</body><petness>0.55</petness><nuzzleMtbHours>24</nuzzleMtbHours>
      <baseBodySize>0.28</baseBodySize><baseHungerRate>0.14</baseHungerRate><baseHealthScale>0.4</baseHealthScale>
      <foodType>VegetarianRoughAnimal</foodType><leatherDef>Leather_Light</leatherDef><trainability>None</trainability><lifeExpectancy>9</lifeExpectancy>
      <lifeStageAges><li><def>AnimalBaby</def><minAge>0</minAge></li><li><def>AnimalJuvenile</def><minAge>0.08</minAge></li><li><def>AnimalAdult</def><minAge>0.2</minAge></li></lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_SmallScratch_HitPawn</soundMeleeHitPawn><soundMeleeHitBuilding>Pawn_Melee_SmallScratch_HitBuilding</soundMeleeHitBuilding><soundMeleeMiss>Pawn_Melee_SmallScratch_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalCommon</li><li>AnimalPet</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_PebbleRabbit</defName><label>pebble-ear hare</label><race>INH_Animal_PebbleRabbit</race><combatPower>20</combatPower><ecoSystemWeight>0.2</ecoSystemWeight><wildGroupSize>2~5</wildGroupSize>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_PebbleRabbit</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>0.65</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Hare/Dessicated_Hare</texPath><drawSize>0.65</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_PebbleRabbit</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>0.85</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Hare/Dessicated_Hare</texPath><drawSize>0.85</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_PebbleRabbit</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.05</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Hare/Dessicated_Hare</texPath><drawSize>1.05</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 6. Spire-Horn Ibex -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_SpireGoat</defName>
    <label>spire-horn ibex</label>
    <description>Nimble highland mountain goat with swept twin horns. Supplies steady milk and serves as a fast light pack animal.</description>
    <statBases><MoveSpeed>5.4</MoveSpeed><MarketValue>310</MarketValue><ComfyTemperatureMin>-35</ComfyTemperatureMin><ComfyTemperatureMax>45</ComfyTemperatureMax><FilthRate>2</FilthRate><Wildness>0.22</Wildness></statBases>
    <comps><li Class="CompProperties_Milkable"><milkDef>Milk</milkDef><milkIntervalDays>2</milkIntervalDays><milkAmount>12</milkAmount></li></comps>
    <tools><li><label>horns</label><capacities><li>Blunt</li></capacities><power>11</power><cooldownTime>1.8</cooldownTime><linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup></li></tools>
    <race>
      <body>QuadrupedAnimalWithHooves</body><packAnimal>true</packAnimal><herdAnimal>true</herdAnimal>
      <baseBodySize>0.95</baseBodySize><baseHungerRate>0.28</baseHungerRate><baseHealthScale>1.05</baseHealthScale>
      <foodType>VegetarianRoughAnimal</foodType><leatherDef>Leather_Plain</leatherDef><trainability>None</trainability><roamMtbDays>3</roamMtbDays><lifeExpectancy>16</lifeExpectancy>
      <lifeStageAges><li><def>AnimalBaby</def><minAge>0</minAge></li><li><def>AnimalJuvenile</def><minAge>0.16</minAge></li><li><def>AnimalAdult</def><minAge>0.38</minAge></li></lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_BigBash_HitPawn</soundMeleeHitPawn><soundMeleeHitBuilding>Pawn_Melee_BigBash_HitBuilding</soundMeleeHitBuilding><soundMeleeMiss>Pawn_Melee_BigBash_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalCommon</li><li>AnimalFarm</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_SpireGoat</defName><label>spire-horn ibex</label><race>INH_Animal_SpireGoat</race><combatPower>60</combatPower><ecoSystemWeight>0.45</ecoSystemWeight><wildGroupSize>2~5</wildGroupSize>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_SpireGoat</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.0</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Goat/Dessicated_Goat</texPath><drawSize>1.0</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_SpireGoat</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.35</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Goat/Dessicated_Goat</texPath><drawSize>1.35</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_SpireGoat</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.65</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Goat/Dessicated_Goat</texPath><drawSize>1.65</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 7. Coral-Shell Kingcrab -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_CoralCrab</defName>
    <label>coral kingcrab</label>
    <description>Heavily armored amphibious shoreline crustacean with vibrant coral plates and vice-like pincers. Sheds valuable coral chitin.</description>
    <statBases><MoveSpeed>3.4</MoveSpeed><MarketValue>420</MarketValue><ComfyTemperatureMin>-15</ComfyTemperatureMin><ComfyTemperatureMax>50</ComfyTemperatureMax><ArmorRating_Sharp>0.70</ArmorRating_Sharp><ArmorRating_Blunt>0.55</ArmorRating_Blunt><FilthRate>1</FilthRate><Wildness>0.40</Wildness></statBases>
    <comps><li Class="CompProperties_Shearable"><woolDef>INH_Prod_CoralChitin</woolDef><shearIntervalDays>10</shearIntervalDays><woolAmount>16</woolAmount></li></comps>
    <tools>
      <li><label>pincers</label><capacities><li>Cut</li><li>Blunt</li></capacities><power>16</power><cooldownTime>2.0</cooldownTime><linkedBodyPartsGroup>HeadClaw</linkedBodyPartsGroup></li>
      <li><label>shell</label><capacities><li>Blunt</li></capacities><power>10</power><cooldownTime>2.2</cooldownTime><linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>BeetleLikeWithClaw</body><baseBodySize>1.1</baseBodySize><baseHungerRate>0.26</baseHungerRate><baseHealthScale>1.65</baseHealthScale>
      <foodType>OmnivoreRoughAnimal</foodType><leatherDef>Leather_Lizard</leatherDef><trainability>Intermediate</trainability><lifeExpectancy>30</lifeExpectancy>
      <lifeStageAges><li><def>AnimalBaby</def><minAge>0</minAge></li><li><def>AnimalJuvenile</def><minAge>0.2</minAge></li><li><def>AnimalAdult</def><minAge>0.45</minAge></li></lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_SmallScratch_HitPawn</soundMeleeHitPawn><soundMeleeHitBuilding>Pawn_Melee_SmallScratch_HitBuilding</soundMeleeHitBuilding><soundMeleeMiss>Pawn_Melee_SmallScratch_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalUncommon</li><li>AnimalFighter</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_CoralCrab</defName><label>coral kingcrab</label><race>INH_Animal_CoralCrab</race><combatPower>105</combatPower><ecoSystemWeight>0.45</ecoSystemWeight><wildGroupSize>1~3</wildGroupSize>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CoralCrab</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.0</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Spelopede/Dessicated_Spelopede</texPath><drawSize>1.0</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CoralCrab</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.35</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Spelopede/Dessicated_Spelopede</texPath><drawSize>1.35</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CoralCrab</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.7</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Spelopede/Dessicated_Spelopede</texPath><drawSize>1.7</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 8. Sable Great-Owl -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_SableOwl</defName>
    <label>sable great-owl</label>
    <description>Silent nocturnal raptor with dark sable plumage and golden eyes. Highly intelligent nuzzling companion and nimble hauler.</description>
    <statBases><MoveSpeed>6.0</MoveSpeed><MarketValue>340</MarketValue><ComfyTemperatureMin>-45</ComfyTemperatureMin><ComfyTemperatureMax>45</ComfyTemperatureMax><FilthRate>1</FilthRate><Wildness>0.30</Wildness></statBases>
    <tools>
      <li><label>talons</label><capacities><li>Scratch</li></capacities><power>12</power><cooldownTime>1.5</cooldownTime><linkedBodyPartsGroup>Feet</linkedBodyPartsGroup></li>
      <li><label>beak</label><capacities><li>Bite</li></capacities><power>10</power><cooldownTime>1.7</cooldownTime><linkedBodyPartsGroup>Beak</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>Bird</body><petness>0.65</petness><nuzzleMtbHours>20</nuzzleMtbHours>
      <baseBodySize>0.6</baseBodySize><baseHungerRate>0.22</baseHungerRate><baseHealthScale>0.8</baseHealthScale>
      <foodType>CarnivoreAnimal</foodType><leatherDef>Leather_Bird</leatherDef><trainability>Advanced</trainability><lifeExpectancy>18</lifeExpectancy>
      <lifeStageAges><li><def>AnimalBaby</def><minAge>0</minAge></li><li><def>AnimalJuvenile</def><minAge>0.12</minAge></li><li><def>AnimalAdult</def><minAge>0.3</minAge></li></lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_SmallScratch_HitPawn</soundMeleeHitPawn><soundMeleeHitBuilding>Pawn_Melee_SmallScratch_HitBuilding</soundMeleeHitBuilding><soundMeleeMiss>Pawn_Melee_SmallScratch_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalCommon</li><li>AnimalPet</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_SableOwl</defName><label>sable great-owl</label><race>INH_Animal_SableOwl</race><combatPower>65</combatPower><ecoSystemWeight>0.3</ecoSystemWeight>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_SableOwl</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>0.85</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Cassowary/Dessicated_Cassowary</texPath><drawSize>0.85</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_SableOwl</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.1</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Cassowary/Dessicated_Cassowary</texPath><drawSize>1.1</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_SableOwl</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.35</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Cassowary/Dessicated_Cassowary</texPath><drawSize>1.35</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 9. Cinder-Tail Scorpion -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_CinderScorpion</defName>
    <label>cinder-tail scorpion</label>
    <description>Armored desert predator with a glowing ember-tipped stinger. Thrives in scorching dunes and makes a lethal arid-colony guardian.</description>
    <statBases><MoveSpeed>4.8</MoveSpeed><MarketValue>490</MarketValue><ComfyTemperatureMin>0</ComfyTemperatureMin><ComfyTemperatureMax>90</ComfyTemperatureMax><ArmorRating_Sharp>0.48</ArmorRating_Sharp><ArmorRating_Heat>0.80</ArmorRating_Heat><FilthRate>1</FilthRate><Wildness>0.55</Wildness></statBases>
    <tools>
      <li><label>cinder stinger</label><capacities><li>Stab</li></capacities><power>18</power><cooldownTime>1.8</cooldownTime><linkedBodyPartsGroup>HeadClaw</linkedBodyPartsGroup><surpriseAttack><extraMeleeDamages><li><def>Flame</def><amount>6</amount></li></extraMeleeDamages></surpriseAttack></li>
      <li><label>pincers</label><capacities><li>Cut</li></capacities><power>12</power><cooldownTime>1.9</cooldownTime><linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>BeetleLikeWithClaw</body><predator>true</predator><maxPreyBodySize>1.3</maxPreyBodySize>
      <baseBodySize>0.95</baseBodySize><baseHungerRate>0.26</baseHungerRate><baseHealthScale>1.35</baseHealthScale>
      <foodType>CarnivoreAnimal</foodType><leatherDef>Leather_Lizard</leatherDef><trainability>Advanced</trainability><lifeExpectancy>16</lifeExpectancy>
      <lifeStageAges><li><def>AnimalBaby</def><minAge>0</minAge></li><li><def>AnimalJuvenile</def><minAge>0.18</minAge></li><li><def>AnimalAdult</def><minAge>0.4</minAge></li></lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_SmallScratch_HitPawn</soundMeleeHitPawn><soundMeleeHitBuilding>Pawn_Melee_SmallScratch_HitBuilding</soundMeleeHitBuilding><soundMeleeMiss>Pawn_Melee_SmallScratch_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalUncommon</li><li>AnimalFighter</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_CinderScorpion</defName><label>cinder-tail scorpion</label><race>INH_Animal_CinderScorpion</race><combatPower>120</combatPower><ecoSystemWeight>0.4</ecoSystemWeight>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CinderScorpion</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>0.95</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Spelopede/Dessicated_Spelopede</texPath><drawSize>0.95</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CinderScorpion</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.3</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Spelopede/Dessicated_Spelopede</texPath><drawSize>1.3</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CinderScorpion</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.65</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Spelopede/Dessicated_Spelopede</texPath><drawSize>1.65</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 10. Canopy Silver-Ape -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_CanopyApe</defName>
    <label>canopy silver-ape</label>
    <description>Intelligent silver-maned rainforest primate capable of tireless hauling, rescue, and heavy brawling.</description>
    <statBases><MoveSpeed>5.1</MoveSpeed><MarketValue>450</MarketValue><ComfyTemperatureMin>-10</ComfyTemperatureMin><ComfyTemperatureMax>50</ComfyTemperatureMax><FilthRate>2</FilthRate><Wildness>0.38</Wildness></statBases>
    <tools>
      <li><label>left fist</label><capacities><li>Blunt</li></capacities><power>14</power><cooldownTime>1.7</cooldownTime><linkedBodyPartsGroup>LeftHand</linkedBodyPartsGroup></li>
      <li><label>right fist</label><capacities><li>Blunt</li></capacities><power>14</power><cooldownTime>1.7</cooldownTime><linkedBodyPartsGroup>RightHand</linkedBodyPartsGroup></li>
      <li><label>teeth</label><capacities><li>Bite</li></capacities><power>12</power><cooldownTime>1.9</cooldownTime><linkedBodyPartsGroup>Teeth</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>Monkey</body><herdAnimal>true</herdAnimal>
      <baseBodySize>1.25</baseBodySize><baseHungerRate>0.34</baseHungerRate><baseHealthScale>1.45</baseHealthScale>
      <foodType>OmnivoreRoughAnimal</foodType><leatherDef>Leather_Plain</leatherDef><trainability>Advanced</trainability><lifeExpectancy>26</lifeExpectancy>
      <lifeStageAges><li><def>AnimalBaby</def><minAge>0</minAge></li><li><def>AnimalJuvenile</def><minAge>0.2</minAge></li><li><def>AnimalAdult</def><minAge>0.5</minAge></li></lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_BigBash_HitPawn</soundMeleeHitPawn><soundMeleeHitBuilding>Pawn_Melee_BigBash_HitBuilding</soundMeleeHitBuilding><soundMeleeMiss>Pawn_Melee_BigBash_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalUncommon</li><li>AnimalFighter</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_CanopyApe</defName><label>canopy silver-ape</label><race>INH_Animal_CanopyApe</race><combatPower>110</combatPower><ecoSystemWeight>0.55</ecoSystemWeight><wildGroupSize>2~4</wildGroupSize>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CanopyApe</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.05</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Monkey/Dessicated_Monkey</texPath><drawSize>1.05</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CanopyApe</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.4</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Monkey/Dessicated_Monkey</texPath><drawSize>1.4</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_CanopyApe</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.8</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Monkey/Dessicated_Monkey</texPath><drawSize>1.8</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 11. Boreal Crown-Elk -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_BorealElk</defName>
    <label>boreal crown-elk</label>
    <description>Majestic northern conifer monarch with sweeping crown antlers. Swift winter pack animal with formidable charging strength.</description>
    <statBases><MoveSpeed>5.0</MoveSpeed><MarketValue>520</MarketValue><ComfyTemperatureMin>-55</ComfyTemperatureMin><ComfyTemperatureMax>35</ComfyTemperatureMax><FilthRate>2</FilthRate><Wildness>0.38</Wildness></statBases>
    <tools>
      <li><label>crown antlers</label><capacities><li>Stab</li><li>Blunt</li></capacities><power>18</power><cooldownTime>2.1</cooldownTime><linkedBodyPartsGroup>HeadAttackTool</linkedBodyPartsGroup></li>
      <li><label>hooves</label><capacities><li>Blunt</li></capacities><power>13</power><cooldownTime>1.9</cooldownTime><linkedBodyPartsGroup>FrontLeftLeg</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>QuadrupedAnimalWithHooves</body><packAnimal>true</packAnimal><herdAnimal>true</herdAnimal>
      <baseBodySize>2.2</baseBodySize><baseHungerRate>0.46</baseHungerRate><baseHealthScale>1.95</baseHealthScale>
      <foodType>VegetarianRoughAnimal</foodType><leatherDef>Leather_Plain</leatherDef><trainability>Intermediate</trainability><roamMtbDays>4</roamMtbDays><lifeExpectancy>22</lifeExpectancy>
      <lifeStageAges><li><def>AnimalBaby</def><minAge>0</minAge></li><li><def>AnimalJuvenile</def><minAge>0.2</minAge></li><li><def>AnimalAdult</def><minAge>0.5</minAge></li></lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_BigBash_HitPawn</soundMeleeHitPawn><soundMeleeHitBuilding>Pawn_Melee_BigBash_HitBuilding</soundMeleeHitBuilding><soundMeleeMiss>Pawn_Melee_BigBash_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalCommon</li><li>AnimalFarm</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_BorealElk</defName><label>boreal crown-elk</label><race>INH_Animal_BorealElk</race><combatPower>115</combatPower><ecoSystemWeight>0.75</ecoSystemWeight><wildGroupSize>2~4</wildGroupSize>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_BorealElk</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.35</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Elk/Dessicated_ElkMale</texPath><drawSize>1.35</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_BorealElk</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.85</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Elk/Dessicated_ElkMale</texPath><drawSize>1.85</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_BorealElk</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>2.35</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Elk/Dessicated_ElkMale</texPath><drawSize>2.35</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>

  <!-- 12. Starlight Great-Bear (Thrumbo-tier Legendary Apex Beast!) -->
  <ThingDef ParentName="AnimalThingBase">
    <defName>INH_Animal_StarlightBear</defName>
    <label>starlight great-bear</label>
    <description>A mythic colossal midnight-blue bear dusted with shimmering gold-silver starlight strands. Rivaling thrumbos in might and yielding priceless starlight fur.</description>
    <statBases>
      <MoveSpeed>5.2</MoveSpeed><MarketValue>2800</MarketValue>
      <ComfyTemperatureMin>-65</ComfyTemperatureMin><ComfyTemperatureMax>50</ComfyTemperatureMax>
      <ArmorRating_Sharp>0.55</ArmorRating_Sharp><ArmorRating_Blunt>0.40</ArmorRating_Blunt><ArmorRating_Heat>0.35</ArmorRating_Heat>
      <FilthRate>2</FilthRate><Wildness>0.92</Wildness>
    </statBases>
    <comps><li Class="CompProperties_Shearable"><woolDef>INH_Prod_StarlightFur</woolDef><shearIntervalDays>15</shearIntervalDays><woolAmount>45</woolAmount></li></comps>
    <tools>
      <li><label>starlight claws</label><capacities><li>Scratch</li></capacities><power>28</power><cooldownTime>1.9</cooldownTime><linkedBodyPartsGroup>FrontLeftPaw</linkedBodyPartsGroup></li>
      <li><label>right claw</label><capacities><li>Scratch</li></capacities><power>28</power><cooldownTime>1.9</cooldownTime><linkedBodyPartsGroup>FrontRightPaw</linkedBodyPartsGroup></li>
      <li><label>crushing jaws</label><capacities><li>Bite</li></capacities><power>32</power><cooldownTime>2.3</cooldownTime><linkedBodyPartsGroup>Teeth</linkedBodyPartsGroup></li>
    </tools>
    <race>
      <body>QuadrupedAnimalWithPaws</body><packAnimal>true</packAnimal>
      <baseBodySize>3.2</baseBodySize><baseHungerRate>0.85</baseHungerRate><baseHealthScale>4.2</baseHealthScale>
      <foodType>OmnivoreRoughAnimal</foodType><leatherDef>Leather_Heavy</leatherDef><trainability>Advanced</trainability><lifeExpectancy>120</lifeExpectancy>
      <lifeStageAges><li><def>AnimalBaby</def><minAge>0</minAge></li><li><def>AnimalJuvenile</def><minAge>0.5</minAge></li><li><def>AnimalAdult</def><minAge>1.2</minAge></li></lifeStageAges>
      <soundMeleeHitPawn>Pawn_Melee_BigBash_HitPawn</soundMeleeHitPawn><soundMeleeHitBuilding>Pawn_Melee_BigBash_HitBuilding</soundMeleeHitBuilding><soundMeleeMiss>Pawn_Melee_BigBash_Miss</soundMeleeMiss>
    </race>
    <tradeTags><li>AnimalExotic</li></tradeTags>
  </ThingDef>
  <PawnKindDef ParentName="AnimalKindBase">
    <defName>INH_Animal_StarlightBear</defName><label>starlight great-bear</label><race>INH_Animal_StarlightBear</race><combatPower>360</combatPower><ecoSystemWeight>0.3</ecoSystemWeight>
    <lifeStages>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_StarlightBear</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>1.6</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Bear/Dessicated_Bear</texPath><drawSize>1.6</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_StarlightBear</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>2.2</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Bear/Dessicated_Bear</texPath><drawSize>2.2</drawSize></dessicatedBodyGraphicData></li>
      <li><bodyGraphicData><texPath>Inheritance/Stage15/Animals/INH_Animal_StarlightBear</texPath><graphicClass>Graphic_Multi</graphicClass><drawSize>2.85</drawSize></bodyGraphicData><dessicatedBodyGraphicData><texPath>Things/Pawn/Animal/Bear/Dessicated_Bear</texPath><drawSize>2.85</drawSize></dessicatedBodyGraphicData></li>
    </lifeStages>
  </PawnKindDef>
</Defs>
'@
Write-Utf8File (Join-Path $CoreDir 'Defs\Inheritance_17\Stage15_CommonAnimals12More.xml') $xml

$patchXml = @'
<?xml version="1.0" encoding="utf-8"?>
<Patch>
  <Operation Class="PatchOperationAdd">
    <success>Always</success>
    <xpath>Defs/BiomeDef[defName="TemperateForest" or defName="TemperateSwamp"]/wildAnimals</xpath>
    <value>
      <INH_Animal_AmberBoar>0.26</INH_Animal_AmberBoar>
      <INH_Animal_GlowMoth>0.14</INH_Animal_GlowMoth>
      <INH_Animal_PebbleRabbit>0.42</INH_Animal_PebbleRabbit>
      <INH_Animal_SpireGoat>0.18</INH_Animal_SpireGoat>
      <INH_Animal_SableOwl>0.18</INH_Animal_SableOwl>
      <INH_Animal_MireHippo>0.09</INH_Animal_MireHippo>
      <INH_Animal_StarlightBear>0.015</INH_Animal_StarlightBear>
    </value>
  </Operation>
  <Operation Class="PatchOperationAdd">
    <success>Always</success>
    <xpath>Defs/BiomeDef[defName="BorealForest" or defName="Tundra"]/wildAnimals</xpath>
    <value>
      <INH_Animal_GlacierYak>0.24</INH_Animal_GlacierYak>
      <INH_Animal_BorealElk>0.24</INH_Animal_BorealElk>
      <INH_Animal_SpireGoat>0.16</INH_Animal_SpireGoat>
      <INH_Animal_PebbleRabbit>0.32</INH_Animal_PebbleRabbit>
      <INH_Animal_SableOwl>0.22</INH_Animal_SableOwl>
      <INH_Animal_StarlightBear>0.02</INH_Animal_StarlightBear>
    </value>
  </Operation>
  <Operation Class="PatchOperationAdd">
    <success>Always</success>
    <xpath>Defs/BiomeDef[defName="IceSheet"]/wildAnimals</xpath>
    <value>
      <INH_Animal_GlacierYak>0.14</INH_Animal_GlacierYak>
      <INH_Animal_StarlightBear>0.015</INH_Animal_StarlightBear>
    </value>
  </Operation>
  <Operation Class="PatchOperationAdd">
    <success>Always</success>
    <xpath>Defs/BiomeDef[defName="AridShrubland" or defName="Desert"]/wildAnimals</xpath>
    <value>
      <INH_Animal_CinderScorpion>0.22</INH_Animal_CinderScorpion>
      <INH_Animal_SpireGoat>0.22</INH_Animal_SpireGoat>
      <INH_Animal_PebbleRabbit>0.26</INH_Animal_PebbleRabbit>
      <INH_Animal_StarlightBear>0.01</INH_Animal_StarlightBear>
    </value>
  </Operation>
  <Operation Class="PatchOperationAdd">
    <success>Always</success>
    <xpath>Defs/BiomeDef[defName="TropicalRainforest" or defName="TropicalSwamp"]/wildAnimals</xpath>
    <value>
      <INH_Animal_AmberBoar>0.24</INH_Animal_AmberBoar>
      <INH_Animal_GlowMoth>0.22</INH_Animal_GlowMoth>
      <INH_Animal_MireHippo>0.18</INH_Animal_MireHippo>
      <INH_Animal_CoralCrab>0.20</INH_Animal_CoralCrab>
      <INH_Animal_CanopyApe>0.26</INH_Animal_CanopyApe>
      <INH_Animal_StarlightBear>0.012</INH_Animal_StarlightBear>
    </value>
  </Operation>
</Patch>
'@
Write-Utf8File (Join-Path $CoreDir 'Patches\Stage15_CommonAnimals12MoreWildBiomes.xml') $patchXml

$jaThings = @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Prod_LuminousSilk.label>燐光絹糸</INH_Prod_LuminousSilk.label>
  <INH_Prod_LuminousSilk.description>燐光巨蛾が紡ぐ淡い蒼光沢の高級絹糸。軽やかで断熱性と美観に優れる。</INH_Prod_LuminousSilk.description>
  <INH_Prod_GlacierWool.label>氷河絨毛</INH_Prod_GlacierWool.label>
  <INH_Prod_GlacierWool.description>氷河巨ヤクから刈り取る極寒対応の分厚い絨毛。厳冬期の防寒衣類に最適。</INH_Prod_GlacierWool.description>
  <INH_Prod_CoralChitin.label>珊瑚殻片</INH_Prod_CoralChitin.label>
  <INH_Prod_CoralChitin.description>珊瑚大ガニが脱皮で落とす美しい珊瑚色の硬殻片。工芸品・交易品として人気が高い。</INH_Prod_CoralChitin.description>
  <INH_Prod_StarlightFur.label>星光剛毛</INH_Prod_StarlightFur.label>
  <INH_Prod_StarlightFur.description>星光グマから稀に刈り取れる濃紺と金銀の伝説級毛皮。圧倒的な防護力と全天候断熱を兼ね備える。</INH_Prod_StarlightFur.description>
  <INH_Animal_AmberBoar.label>琥珀イノシシ</INH_Animal_AmberBoar.label>
  <INH_Animal_AmberBoar.description>琥珀色の牙を持つ頑健な大型イノシシ。雑食で育てやすく、運搬や拠点防衛の頼れる相棒になる。</INH_Animal_AmberBoar.description>
  <INH_Animal_GlowMoth.label>燐光巨蛾</INH_Animal_GlowMoth.label>
  <INH_Animal_GlowMoth.description>淡い蒼色に輝く羽を持つ温厚な巨大蛾。定期的に高級布素材《燐光絹糸》を産出する。</INH_Animal_GlowMoth.description>
  <INH_Animal_GlacierYak.label>氷河巨ヤク</INH_Animal_GlacierYak.label>
  <INH_Animal_GlacierYak.description>-70℃の猛吹雪にも耐える超重量パック獣。大量積載と極寒最強素材《氷河絨毛》をもたらす。</INH_Animal_GlacierYak.description>
  <INH_Animal_MireHippo.label>泥甲カバ</INH_Animal_MireHippo.label>
  <INH_Animal_MireHippo.description>湿原や沼地に棲む分厚い皮膚甲板の巨獣。圧倒的な耐久力と強靭な顎、高い運搬力を併せ持つ。</INH_Animal_MireHippo.description>
  <INH_Animal_PebbleRabbit.label>小石ウサギ</INH_Animal_PebbleRabbit.label>
  <INH_Animal_PebbleRabbit.description>斑模様の丸耳が愛らしい小型草食獣。穏やかな愛玩ペットにも序盤の狩猟対象にもなる。</INH_Animal_PebbleRabbit.description>
  <INH_Animal_SpireGoat.label>尖峰ヤギ</INH_Animal_SpireGoat.label>
  <INH_Animal_SpireGoat.description>急峻な岩場も自在に駆ける高速山岳ヤギ。2日ごとにミルクを産出し軽荷運びもこなす。</INH_Animal_SpireGoat.description>
  <INH_Animal_CoralCrab.label>珊瑚大ガニ</INH_Animal_CoralCrab.label>
  <INH_Animal_CoralCrab.description>珊瑚色の重装甲殻と巨大なハサミを備えた水辺の大型甲殻類。定期的に《珊瑚殻片》を産出する。</INH_Animal_CoralCrab.description>
  <INH_Animal_SableOwl.label>黒貂フクロウ</INH_Animal_SableOwl.label>
  <INH_Animal_SableOwl.description>黒褐色の羽と金色の瞳を持つ知的な大型フクロウ。運搬・救助・癒やしをこなす優秀な愛玩猛禽。</INH_Animal_SableOwl.description>
  <INH_Animal_CinderScorpion.label>熾砂サソリ</INH_Animal_CinderScorpion.label>
  <INH_Animal_CinderScorpion.description>灼熱の尾針を持つ砂漠の甲殻捕食者。90℃の炎天下でも活動し砂漠拠点の強力な守護獣になる。</INH_Animal_CinderScorpion.description>
  <INH_Animal_CanopyApe.label>樹冠サル</INH_Animal_CanopyApe.label>
  <INH_Animal_CanopyApe.description>銀色の鬣を持つ知能の高い熱帯大型霊長類。運搬・救助・格闘すべてに優れる万能伴侶獣。</INH_Animal_CanopyApe.description>
  <INH_Animal_BorealElk.label>北森大ヘラジカ</INH_Animal_BorealElk.label>
  <INH_Animal_BorealElk.description>王冠のような大角を戴く北方針葉樹林の主。厳冬でも高速で荷を運べる大型キャラバン獣。</INH_Animal_BorealElk.description>
  <INH_Animal_StarlightBear.label>星光グマ</INH_Animal_StarlightBear.label>
  <INH_Animal_StarlightBear.description>濃紺の毛並みに金銀の星屑模様が浮かぶ継承圏の伝説級巨獣。スランボ級の戦闘力と最高級素材《星光剛毛》をもたらす。</INH_Animal_StarlightBear.description>
</LanguageData>
'@
Write-Utf8File (Join-Path $CoreDir 'Languages\Japanese\DefInjected\ThingDef\Stage15_CommonAnimals12More_JA.xml') $jaThings

$jaKinds = @'
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <INH_Animal_AmberBoar.label>琥珀イノシシ</INH_Animal_AmberBoar.label>
  <INH_Animal_GlowMoth.label>燐光巨蛾</INH_Animal_GlowMoth.label>
  <INH_Animal_GlacierYak.label>氷河巨ヤク</INH_Animal_GlacierYak.label>
  <INH_Animal_MireHippo.label>泥甲カバ</INH_Animal_MireHippo.label>
  <INH_Animal_PebbleRabbit.label>小石ウサギ</INH_Animal_PebbleRabbit.label>
  <INH_Animal_SpireGoat.label>尖峰ヤギ</INH_Animal_SpireGoat.label>
  <INH_Animal_CoralCrab.label>珊瑚大ガニ</INH_Animal_CoralCrab.label>
  <INH_Animal_SableOwl.label>黒貂フクロウ</INH_Animal_SableOwl.label>
  <INH_Animal_CinderScorpion.label>熾砂サソリ</INH_Animal_CinderScorpion.label>
  <INH_Animal_CanopyApe.label>樹冠サル</INH_Animal_CanopyApe.label>
  <INH_Animal_BorealElk.label>北森大ヘラジカ</INH_Animal_BorealElk.label>
  <INH_Animal_StarlightBear.label>星光グマ</INH_Animal_StarlightBear.label>
</LanguageData>
'@
Write-Utf8File (Join-Path $CoreDir 'Languages\Japanese\DefInjected\PawnKindDef\Stage15_CommonAnimals12More_JA.xml') $jaKinds

Write-Host "[4l-2/5] Wired 12 MORE Common Shared Animals (total 24 custom animals) + 4 new luxury materials + all-biome spawns."
