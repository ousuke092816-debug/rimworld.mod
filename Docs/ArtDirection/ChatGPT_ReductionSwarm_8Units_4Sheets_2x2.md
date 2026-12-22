# 還元群（Reduction Swarm）7 ユニット＋大還元床 統一アートディレクション＆画像生成プロンプト集

- 対象：RimWorld 1.7 MOD「継承圏（Inheritance Sphere）」還元群（8 種＋白化膜床タイル）
- 生成ツール：ChatGPT 画像生成（4 枚の 2×2 スプライトシート＋背面個別プロンプト 7 本＋単体リファイン用テンプレート）
- 統一デザイン原則：**「無機物と有機物の中間の静謐な回収・還元生態系」**（真珠色乳白膜 `#F2EFE9`・層状鉱物殻 `#5A6D7E`/`#8E9BA6`・淡いシアン養分脈 `#6CD4CC`・濃スレート主線 `#1F2730`）。ホラー・流血・虫・ロボット要素は完全禁止。

---

## 1. 2×2 スプライトシート（全 4 枚・ChatGPT へそのまま貼り付け）

### Sheet A（正面 South 4 種：Glider / Ingestor / MembraneShield / PressureSpitter）

```text
Create a clean 2x2 grid sprite sheet (1:1 square canvas, divided into 4 equal invisible quadrants with generous white margin around each creature, NO drawn grid lines, NO borders, NO frames, NO text, NO numbers, NO labels) of four original bio-mineral swarm creatures for a RimWorld 1.7 mod, all viewed from a consistent top-down 3/4 front-facing (south-facing) game sprite angle.

UNIFIED ART DIRECTION:
Enhanced RimWorld 2D game sprite illustration style—more refined detail than vanilla yet clean and instantly readable when scaled down to 128x128 px. Medium-thick crisp closed dark slate-ink outer outlines (#1F2730), finer dark slate interior linework (#384552), clean anime-inspired cel shading with subtle soft translucency. Unified ecological palette: pearlescent milky ivory semi-translucent membranes and fluid sacs (#F2EFE9), layered matte slate-blue mineral carbonate shells (#5A6D7E) with calcified gray edges (#8E9BA6), and faint pale cyan-teal internal nutrient veins (#6CD4CC) glowing very gently beneath the membrane. Serene, clean, bio-mineral reclamation organisms (inspired by marine nautilus, diatoms, coral plates, and hydro-membranes).

QUADRANT LAYOUT (ALL FACING DIRECTLY DOWNWARD / TOWARD THE VIEWER):
- TOP-LEFT (Glider - Small fast scout): Sleek, low-profile aerodynamic bio-mineral glider. Smooth slate-blue mineral dorsal carapace tapering to a narrow front prow, flanked by wide swept-back pearlescent ivory translucent glide-membrane fins with delicate cyan nutrient veins, and compact tucked hydro-gliding runner limbs underneath. Agile, streamlined silhouette.
- TOP-RIGHT (Ingestor - Medium resource decomposer): Stocky, rounded utility organism with a symmetrical forward-facing mineral dismantling mouthpart made of four calcified slate-blue grinding plates opening like a clean geometric calyx, backed by a plump swollen pearlescent milky-white translucent fluid sac showing faint pale cyan digestion veins inside.
- BOTTOM-LEFT (MembraneShield - Medium-large vanguard defender): Broad, imposing defensive organism dominated by a wide fan-shaped forward shield built from thick overlapping pearlescent ivory multi-layered membranes braced by ribbed slate-blue mineral frame struts, forming a clean curved bastion in front with subtle cyan veins radiating from the center.
- BOTTOM-RIGHT (PressureSpitter - Medium ranged mineral mortar): Compact braced bio-mineral artillery unit featuring a prominent forward-pointing calcified slate-gray nozzle tube at the front, fed by a large pressurized bulbous pearlescent white fluid sac rising smoothly on its back with faint glowing cyan pressure channels and stabilizing mineral side plates.

STRICT NEGATIVE CONSTRAINTS:
Pure flat solid white background (#FFFFFF) everywhere. NO cast shadows, NO drop shadows, NO ground shadows, NO floor tiles. NO horror, NO gore, NO blood, NO slime, NO zombie decay, NO Eldritch/Lovecraftian tentacles or eyes, NO insects, NO spiders, NO beetles, NO metallic robots or mechanoid parts, NO neon bloom, NO text, NO letters, NO grid lines, NO borders, NO watermarks.
```

### Sheet B（正面 South 4 種：HardenedShell / Carrier / NodeCommander / GreatReductionBed）

```text
Create a clean 2x2 grid sprite sheet (1:1 square canvas, divided into 4 equal invisible quadrants with generous white margin around each subject, NO drawn grid lines, NO borders, NO frames, NO text, NO numbers, NO labels) of three large bio-mineral swarm units and one colossal stationary bio-structure for a RimWorld 1.7 mod, all viewed from a consistent top-down 3/4 front-facing (south-facing) game sprite angle.

UNIFIED ART DIRECTION:
Enhanced RimWorld 2D game sprite illustration style—refined yet clean and iconic at 128x128 to 256x256 px scale. Medium-thick crisp closed dark slate-ink outer outlines (#1F2730), finer dark slate interior linework (#384552), clean anime-inspired cel shading with subtle soft translucency. Unified ecological palette: pearlescent milky ivory semi-translucent membranes and fluid sacs (#F2EFE9), layered matte slate-blue mineral carbonate shells (#5A6D7E) with calcified gray edges (#8E9BA6), and faint pale cyan-teal internal nutrient veins (#6CD4CC) visible softly beneath the membrane. Serene, clean, bio-mineral reclamation organisms.

QUADRANT LAYOUT (ALL ORIENTED SOUTH-FACING / TOWARD THE VIEWER):
- TOP-LEFT (HardenedShell - Large heavy siege breacher): Massive, heavily armored bio-mineral siege organism. Multiple thick overlapping terraced plates of matte slate-blue mineral armor layered like geological strata across its broad body, converging forward into a blunt, wedge-shaped calcified battering-ram prow, with tight seams of milky ivory membrane and subtle cyan veins peeking between armor joints.
- TOP-RIGHT (Carrier - Medium-large fluid logistics & pressure support): Wide, steady transport organism carrying a symmetrical cluster of four interconnected translucent pearlescent ivory nutrient fluid-sac tanks mounted along its back, linked by slender semi-transparent pressure tubes with faint cyan liquid inside, cradled within a curved slate-blue mineral rib-chassis.
- BOTTOM-LEFT (NodeCommander - Large tactical command apex unit): Regal, unmistakable high-priority leader organism. An upright symmetrical crown of faceted slate-blue resonance mineral crystals arching behind a luminous pulsing central pearlescent core orb with intricate pale cyan internal veins, surrounded by graceful layered ivory veil membranes and mineral collar plates.
- BOTTOM-RIGHT (GreatReductionBed - Colossal 3x3 stationary bio-hive structure): Top-down 3/4 architectural sprite of a large organic-mineral reclamation base. A broad irregular-oval moist bleached pearlescent ivory membrane bed spreading cleanly across the base, ringed by symmetrical calcified slate-blue mineral intake vents and hydro-siphon collector organs, rising into a central domed maternal brood-spire of layered mineral shells and glowing pale cyan nutrient conduits.

STRICT NEGATIVE CONSTRAINTS:
Pure flat solid white background (#FFFFFF) everywhere. NO cast shadows, NO drop shadows, NO ground shadows, NO extra terrain outside the GreatReductionBed's own membrane silhouette. NO horror, NO gore, NO blood, NO slime, NO zombie decay, NO Eldritch/Lovecraftian tentacles or eyes, NO insects, NO spiders, NO beetles, NO metallic robots or mechanoid parts, NO neon bloom, NO text, NO letters, NO grid lines, NO borders, NO watermarks.
```

### Sheet C（側面 East 4 種：Glider / Ingestor / MembraneShield / PressureSpitter）

```text
Create a clean 2x2 grid sprite sheet (1:1 square canvas, divided into 4 equal invisible quadrants with generous white margin around each creature, NO drawn grid lines, NO borders, NO frames, NO text, NO numbers, NO labels) of four bio-mineral swarm creatures for a RimWorld 1.7 mod, all viewed from a consistent top-down 3/4 side-profile angle facing RIGHT (EAST) for in-game horizontal movement.

UNIFIED ART DIRECTION:
Enhanced RimWorld 2D game sprite illustration style matching RimWorld's top-down 3/4 east-facing pawn perspective. Medium-thick crisp closed dark slate-ink outer outlines (#1F2730), finer dark slate interior linework (#384552), clean anime-inspired cel shading with restrained soft translucency. Unified ecological palette: pearlescent milky ivory semi-translucent membranes and fluid sacs (#F2EFE9), layered matte slate-blue mineral carbonate shells (#5A6D7E) with calcified gray edges (#8E9BA6), and faint pale cyan-teal internal nutrient veins (#6CD4CC). Serene, clean, bio-mineral reclamation organisms.

QUADRANT LAYOUT (ALL FACING RIGHT / EAST):
- TOP-LEFT (Glider - East side profile): Streamlined low-slung bio-mineral glider oriented to the right. Tapered slate-blue mineral head prow pointing right, swept-back pearlescent ivory translucent glide-wing membrane angled cleanly rearward with pale cyan veins, and nimble curved gliding runner limbs positioned underneath in a forward-gliding stance.
- TOP-RIGHT (Ingestor - East side profile): Medium decomposer organism facing right. Forward-pointing calcified slate-blue mineral dismantling calyx mouthparts on the right side, balanced by a large rounded translucent pearlescent ivory fluid sac extending behind it to the left with subtle cyan veins visible inside, supported by sturdy stubby mineral-plated ambulatory pads.
- BOTTOM-LEFT (MembraneShield - East side profile): Medium-large vanguard defender facing right. A tall, thick curved shield wall of multi-layered pearlescent ivory membrane reinforced by slate-blue mineral ribs anchored vertically at the front right edge, with the compact armored body and bracing mineral legs tucked firmly behind it to the left.
- BOTTOM-RIGHT (PressureSpitter - East side profile): Medium bio-mineral artillery unit facing right. A distinct forward-extending calcified mineral nozzle barrel pointing right at a slight upward angle, connected directly to a large swollen pressurized pearlescent white fluid sac perched on the upper back with faint cyan pressure veins, braced by angled slate-blue mineral stabilizer plates.

STRICT NEGATIVE CONSTRAINTS:
Pure flat solid white background (#FFFFFF) everywhere. NO cast shadows, NO drop shadows, NO ground shadows, NO floor tiles. NO horror, NO gore, NO blood, NO slime, NO zombie decay, NO Eldritch/Lovecraftian tentacles or eyes, NO insects, NO spiders, NO beetles, NO metallic robots or mechanoid parts, NO neon bloom, NO text, NO letters, NO grid lines, NO borders, NO watermarks.
```

### Sheet D（側面 East 3 種＋白化膜地形タイル：HardenedShell / Carrier / NodeCommander / Bleached Membrane Tile）

```text
Create a clean 2x2 grid sprite sheet (1:1 square canvas, divided into 4 equal invisible quadrants with generous white margin around each of the three creatures, NO drawn grid lines, NO borders, NO frames, NO text, NO numbers, NO labels) containing three large bio-mineral swarm creatures facing RIGHT (EAST) and one top-down seamless terrain tile swatch for a RimWorld 1.7 mod.

UNIFIED ART DIRECTION:
Enhanced RimWorld 2D game sprite illustration style matching RimWorld's top-down 3/4 east-facing perspective for the three units, and flat top-down orthographic view for the terrain tile. Medium-thick crisp closed dark slate-ink outer outlines (#1F2730), finer dark slate interior linework (#384552), clean anime-inspired cel shading. Unified ecological palette: pearlescent milky ivory membranes (#F2EFE9), layered matte slate-blue mineral carbonate shells (#5A6D7E) with calcified gray edges (#8E9BA6), and faint pale cyan-teal internal nutrient veins (#6CD4CC). Serene, clean bio-mineral aesthetic.

QUADRANT LAYOUT:
- TOP-LEFT (HardenedShell - East side profile, facing RIGHT): Heavy siege organism in right-facing 3/4 profile. Thick terraced slate-blue mineral armor plates overlapping like stepped shale from front to back, culminating at the right front in a massive blunt wedge-shaped calcified battering-ram head, supported by dense pillar-like mineral feet with thin milky ivory membrane seams between plates.
- TOP-RIGHT (Carrier - East side profile, facing RIGHT): Medium-large logistics organism in right-facing 3/4 profile. An elongated curved slate-blue mineral chassis moving right, carrying a neat longitudinal row of translucent pearlescent ivory fluid-sac tanks along its back, joined by thin arched pressure tubes glowing faintly with pale cyan nutrient fluid.
- BOTTOM-LEFT (NodeCommander - East side profile, facing RIGHT): Large command organism in right-facing 3/4 profile. A dignified floating-posture bio-mineral leader with an arching crown of faceted slate-blue resonance crystals sweeping up and slightly back, framing a softly pulsing central pearlescent core orb with pale cyan veins and trailing layered milky ivory veil membranes.
- BOTTOM-RIGHT (Bleached Membrane Terrain Tile - Top-down seamless floor swatch): A clean square top-down orthographic RimWorld ground terrain texture tile (filling most of its quadrant cleanly as a square tile) depicting moist bleached pearlescent ivory reclamation membrane (#EAE6DC to #F2EFE9) interwoven with smooth recessed slate-blue mineral crust ripples (#6E7F8F) and very subtle branching pale cyan capillary nutrient veins (#6CD4CC). Clean stylized 2D game tile art, readable yet low-contrast enough for pawns to stand out clearly on top.

STRICT NEGATIVE CONSTRAINTS:
Pure flat solid white background (#FFFFFF) around all quadrants and subjects. NO cast shadows, NO drop shadows, NO ground shadows. NO horror, NO gore, NO blood, NO slime, NO zombie decay, NO Eldritch/Lovecraftian tentacles or eyes, NO insects, NO spiders, NO beetles, NO metallic robots or mechanoid parts, NO neon bloom, NO text, NO letters, NO grid lines, NO borders, NO watermarks.
```

---

## 2. 背面（North）個別プロンプト 7 本

- **Glider (`_north.png`)**
```text
Single 2D top-down 3/4 rear-facing (north-facing, seen from behind moving upward) RimWorld 1.7 game sprite of the bio-mineral Glider creature. Smooth tapered slate-blue mineral dorsal carapace (#5A6D7E) narrowing toward the top, wide swept-back pearlescent ivory translucent glide-membrane wings (#F2EFE9) extending symmetrically to left and right with subtle pale cyan nutrient veins (#6CD4CC), and a compact streamlined rear stabilizer tail fin. Crisp closed dark slate-ink outline (#1F2730), clean cel shading, centered with 15% margin on a pure flat solid white background (#FFFFFF). NO cast shadows, NO text, NO horror, NO insect/robot features.
```

- **Ingestor (`_north.png`)**
```text
Single 2D top-down 3/4 rear-facing (north-facing, seen from behind moving upward) RimWorld 1.7 game sprite of the bio-mineral Ingestor creature. Dominated from the rear by its large plump rounded translucent pearlescent ivory fluid sac (#F2EFE9) showing delicate pale cyan internal veins (#6CD4CC), hugged along the lower sides by curved matte slate-blue mineral shell plates (#5A6D7E), with the front dismantling mouthparts hidden on the far top side. Crisp closed dark slate-ink outline (#1F2730), clean cel shading, centered with 15% margin on a pure flat solid white background (#FFFFFF). NO cast shadows, NO text, NO horror, NO insect/robot features.
```

- **MembraneShield (`_north.png`)**
```text
Single 2D top-down 3/4 rear-facing (north-facing, seen from behind moving upward) RimWorld 1.7 game sprite of the bio-mineral MembraneShield creature. Rear view showing the sturdy slate-blue mineral structural support frame (#5A6D7E) and compact armored torso bracing the back of its wide curved fan-shaped pearlescent ivory multi-layered shield (#F2EFE9), with the broad outer curve of the shield framing the upper silhouette and subtle pale cyan veins (#6CD4CC) along the inner support ribs. Crisp closed dark slate-ink outline (#1F2730), clean cel shading, centered with 12% margin on a pure flat solid white background (#FFFFFF). NO cast shadows, NO text, NO horror, NO insect/robot features.
```

- **PressureSpitter (`_north.png`)**
```text
Single 2D top-down 3/4 rear-facing (north-facing, seen from behind moving upward) RimWorld 1.7 game sprite of the bio-mineral PressureSpitter creature. Rear view dominated by the prominent bulbous pressurized pearlescent ivory fluid sac (#F2EFE9) with glowing pale cyan pressure channels (#6CD4CC) nestled between symmetrical angled matte slate-blue mineral recoil-stabilizer plates (#5A6D7E), with only the tip of the calcified nozzle barely peeking at the very top. Crisp closed dark slate-ink outline (#1F2730), clean cel shading, centered with 15% margin on a pure flat solid white background (#FFFFFF). NO cast shadows, NO text, NO horror, NO insect/robot features.
```

- **HardenedShell (`_north.png`)**
```text
Single 2D top-down 3/4 rear-facing (north-facing, seen from behind moving upward) RimWorld 1.7 game sprite of the large bio-mineral HardenedShell siege creature. Imposing rear view of heavy stepped terraces of overlapping matte slate-blue mineral carbonate armor plates (#5A6D7E) with calcified gray bevels (#8E9BA6) tapering cleanly toward the rear, tight seams of pearlescent ivory membrane (#F2EFE9) and faint pale cyan veins (#6CD4CC) visible between armor segments, and sturdy mineral rear legs. Crisp closed dark slate-ink outline (#1F2730), clean cel shading, centered with 12% margin on a pure flat solid white background (#FFFFFF). NO cast shadows, NO text, NO horror, NO insect/robot features.
```

- **Carrier (`_north.png`)**
```text
Single 2D top-down 3/4 rear-facing (north-facing, seen from behind moving upward) RimWorld 1.7 game sprite of the medium-large bio-mineral Carrier logistics creature. Rear view showing its symmetrical array of interconnected translucent pearlescent ivory fluid-sac tanks (#F2EFE9) mounted neatly inside a broad curved slate-blue mineral rib-chassis (#5A6D7E), linked by slender arched pressure conduits containing faint pale cyan nutrient liquid (#6CD4CC). Crisp closed dark slate-ink outline (#1F2730), clean cel shading, centered with 12% margin on a pure flat solid white background (#FFFFFF). NO cast shadows, NO text, NO horror, NO insect/robot features.
```

- **NodeCommander (`_north.png`)**
```text
Single 2D top-down 3/4 rear-facing (north-facing, seen from behind moving upward) RimWorld 1.7 game sprite of the large bio-mineral NodeCommander apex creature. Rear view showcasing the majestic symmetrical crown of faceted matte slate-blue resonance mineral crystals (#5A6D7E) rising above layered translucent pearlescent ivory veil membranes (#F2EFE9), with soft pale cyan light (#6CD4CC) emanating subtly from the central core through the crystalline gaps. Crisp closed dark slate-ink outline (#1F2730), clean cel shading, centered with 12% margin on a pure flat solid white background (#FFFFFF). NO cast shadows, NO text, NO horror, NO insect/robot features.
```

---

## 3. 単体リファイン／高解像度化テンプレート（生成後の微調整用）

```text
Refine and upscale this single RimWorld 1.7 bio-mineral creature sprite ([UNIT_NAME], facing [DIRECTION: south / east]) while preserving its exact silhouette, proportions, and design identity from the reference image.

REQUIREMENTS:
- Keep the exact RimWorld enhanced 2D top-down 3/4 game sprite style: crisp uniform dark slate-ink outer outline (#1F2730), clean dark slate interior lines (#384552), tidy anime-inspired cel shading, zero painterly noise.
- Enforce exact color palette: pearlescent ivory translucent membranes (#F2EFE9), matte layered slate-blue mineral shells (#5A6D7E), calcified gray accents (#8E9BA6), subtle pale cyan internal nutrient veins (#6CD4CC).
- Center the creature cleanly inside a 1:1 square canvas with 12% empty margin on all four sides.
- Pure flat solid white background (#FFFFFF), ZERO cast shadows, ZERO drop shadows, ZERO text, ZERO borders, ZERO horror/gore/insect/robot elements.
```
