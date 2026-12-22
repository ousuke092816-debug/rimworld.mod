# Codex CLI 向け 6 文化アイテム・建築 60 種＋真 3 方向着用装備（計 24 シート）高品質リメイク指示書

この文書は **RimWorld 1.7 MOD『継承圏（Inheritance Sphere）』**（`C:\Inheritance`）のうち、初期プロトタイプ版だった `Inheritance\Things`（60 PNG）と `Inheritance\WornApparel`（117 PNG）を、完成済みの還元群 8 体・6 種族アニメ髪型 16 種と同じ **高品質アニメ調セル塗りゲームスプライト水準へ全面リメイク** するための完全ハンドオフ仕様書です。

---

## 0. 必須ルール・統一画風（全 24 シート厳守）

- **画風リファレンス（必ず事前参照すること）**：
  - 還元群シートのディテール＆セル塗り水準：`C:\Inheritance\Art\SwarmSheets\Swarm_South_A.jpg`、`Swarm_East_C.png`
  - 6 種族アニメ頭部＆髪型水準：`C:\Inheritance\Art\Processed\Textures\Inheritance\Species\starmound\Head\Female_AverageNormal_south.png`、`C:\Inheritance\Art\HairSheets\S1.png`
  - **目標クオリティ**：初期の平坦なアイコン画ではなく、**金属光沢・石層の彫り込み・毛皮のふわふわ感・革ベルト・留め具・発光アクセント・微細なハイライト＆2 段階セル影** まで丁寧に描き込まれた、RimWorld 1.7 の 256×256 縮小表示でもシルエットと質感がパッと伝わるプロ品質 2D ゲームスプライト。
- **共通技術仕様**：
  - サイズ：**1024×1024 正方形**（`.png` または `.jpg`）
  - 構成：**2×2 グリッド（左上＝1、右上＝2、左下＝3、右下＝4）**
  - 背景：**100% 純白フラット `#FFFFFF`**（床影・グラデーション・枠線・区切り線・文字・番号・ラベルは一切禁止）
  - 輪郭線：均一でくっきりした濃チャコールスレート主線（`#1F2730`）
  - 余白：各 512×512 マスの端や中央線に絵が触れないよう四方に十分な白余白を確保。
- **6 文化カラー＆素材テーマ**：
  - **星墓（Starmound）**：濃い玄武岩・層状石板（`#4A4E58`）＋金色の鉱脈・象嵌（`#D8B15A`）＋星灯りの淡い琥珀光
  - **鉄樹（Irontree）**：生きた濃茶樹皮（`#6B4E38`）＋深緑の苔・若葉（`#5B8A42`）＋淡い翡翠色の共生菌糸
  - **炉（Forge）**：黒鉄・鍛造鋼（`#3E424A`）＋赤銅・真鍮（`#C4713A`）＋炉心の熾火オレンジ（`#F28C38`）
  - **白冠（Whitecrown）**：純白の厚手冬毛皮（`#F2EFE9`）＋深紅の礼装布（`#8C2D36`）＋骨角・銀金具
  - **潮環（Tidering）**：青緑の防水薄膜（`#2E7E8A`）＋真珠白の海塩結晶（`#E8F4F4`）＋珊瑚オレンジの留め具
  - **空標（Skymark）**：オリーブ＆アイボリーの軽量耐風布（`#6B7352` / `#EAE4D0`）＋真鍮光学レンズ・軽量アルミフレーム

---

## 1. パート 1：6 文化 建築 24 種（6 シート）

**保存先フォルダ**：`C:\Inheritance\Art\ThingsSheets\`

### 1-1. `C:\Inheritance\Art\ThingsSheets\Arch_Starmound.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D top-down 3/4 RimWorld building/furniture sprites on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game sprite matching Swarm_South_A.jpg quality; crisp uniform dark charcoal-slate outline (#1F2730), 2-step cel-shading, subtle specular highlights. Starmound culture theme: dark layered basalt stone (#4A4E58), engraved gold mineral inlays (#D8B15A), warm amber starlight lanterns.
STRICT NEGATIVES: NO floor cast shadows, NO ground tiles, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS (1x1 top-down 3/4 view):
- Top-Left (Gravity Anchor Lamp): Sculpted basalt stone lantern pillar with suspended glowing warm-amber crystal orb ringed by delicate gold gyroscopic inlays.
- Top-Right (Record Archive): Tiered ancient basalt archive cabinet holding neat rows of gold-inlaid stone tablets and glowing index markers.
- Bottom-Left (Layered Repair Bench): Heavy dark-stone precision repair workbench with inlaid gold alignment grid, brass calipers, and stone-cutting tools.
- Bottom-Right (Stele Wall): Solid carved basalt defensive wall block with geometric gold vein reliefs and stepped top cap, clean square top-down wall silhouette.
```

### 1-2. `C:\Inheritance\Art\ThingsSheets\Arch_Irontree.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D top-down 3/4 RimWorld building/furniture sprites on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game sprite, crisp dark charcoal-slate outline (#1F2730), 2-step cel-shading. Irontree culture theme: living dark ironwood bark (#6B4E38), lush forest moss & leaves (#5B8A42), soft jade-white bioluminescent mycelium.
STRICT NEGATIVES: NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Mycelial Treatment Bed): Carved living ironwood healing cot lined with soft glowing jade-white symbiotic moss cushions and small leafy headboard sprouts.
- Top-Right (Root Lattice Fence): Intertwined dark ironwood root lattice barrier woven with vibrant green leaves and thorn knots.
- Bottom-Left (Symbiotic Greenhouse): Compact arched glass-and-ironwood botanical dome housing lush glowing herbs and jade fungi inside.
- Bottom-Right (Sap Fermentation Vat): Round banded dark-bark wooden fermentation vat brimming with luminous golden-amber refined tree sap and vine conduits.
```

### 1-3. `C:\Inheritance\Art\ThingsSheets\Arch_Forge.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D top-down 3/4 RimWorld building/furniture sprites on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game sprite, crisp dark charcoal-slate outline (#1F2730), metallic cel-shading. Forge culture theme: blackened forged steel (#3E424A), copper/bronze trim (#C4713A), glowing ember-orange furnace cores (#F28C38).
STRICT NEGATIVES: NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Heavy Forging Bench / Anvil): Massive blackened-steel smithing anvil mounted on a riveted ironwork block with copper tongs and a glowing orange ingot on top.
- Top-Right (High Heat Smelter): Compact cylindrical dark-iron smelter kiln with riveted bronze bands, chimney vent, and bright glowing molten-orange grate.
- Bottom-Left (Waste Heat Generator): Industrial copper-and-iron thermal turbine generator with glowing ember heat-exchanger fins and pressure dial.
- Bottom-Right (Heat Shield Wall): Thick interlocking blackened-steel armored wall block with sloped copper heat-deflection ribs and rivets.
```

### 1-4. `C:\Inheritance\Art\ThingsSheets\Arch_Whitecrown.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D top-down 3/4 RimWorld building/furniture sprites on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game sprite, crisp dark charcoal-slate outline (#1F2730), 2-step cel-shading. Whitecrown culture theme: snow-white fur (#F2EFE9), deep crimson banner cloth (#8C2D36), carved pale horn & frost-silver timber.
STRICT NEGATIVES: NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Guard Lodge Floor Tile): Ornate square top-down frost-timber and pale-stone lodge floor panel inlaid with crimson-and-silver geometric border trim.
- Top-Right (Fur Drying Rack): Sturdy pale-wood A-frame drying rack draped with a plush snow-white winter pelt tied with crimson cords.
- Bottom-Left (Beast Lord Council Table): Noble carved pale-oak round council table topped with a crimson runner cloth, carved horn emblems, and parchment map.
- Bottom-Right (Road Watchtower): Compact highland timber-and-stone watchtower beacon topped with a snow-dusted pitched roof, horn finials, and warm brazier flame.
```

### 1-5. `C:\Inheritance\Art\ThingsSheets\Arch_Tidering.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D top-down 3/4 RimWorld building/furniture sprites on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game sprite, crisp dark charcoal-slate outline (#1F2730), 2-step cel-shading. Tidering culture theme: sea-teal waterproof composites (#2E7E8A), pearl-white salt-stone (#E8F4F4), coral-orange valves & clear turquoise water.
STRICT NEGATIVES: NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Tidal Storage Basin): Octagonal pearl-stone and sea-teal cistern basin filled with clear shimmering turquoise water and brass gauge pipe.
- Top-Right (Brine Purification Tank): Tall twin-chamber sea-teal desalination tank with transparent glass water cylinder, white salt filter trays, and coral-orange valve wheel.
- Bottom-Left (Coastal Drying Rack): Weathered driftwood and teal-cord maritime rack hanging translucent waterproof sea-membrane sheets and salt baskets.
- Bottom-Right (Tidal Barrier Wall): Curved interlocking sea-teal and pale-coral stone seawall block designed to deflect waves, with bronze drainage grates.
```

### 1-6. `C:\Inheritance\Art\ThingsSheets\Arch_Skymark.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D top-down 3/4 RimWorld building/furniture sprites on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game sprite, crisp dark charcoal-slate outline (#1F2730), 2-step cel-shading. Skymark culture theme: lightweight brushed aluminum & brass frames, olive-sage canvas (#6B7352), ivory trim (#EAE4D0), cyan optical lenses.
STRICT NEGATIVES: NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Precision Maintenance Bench): Sleek lightweight alloy workbench with brass optical calibration rig, blueprint scroll, and neatly arranged aviation tools.
- Top-Right (Lightweight Glider Frame): Compact folded ivory-and-olive canvas glider wing rack resting on a riveted aluminum maintenance cradle.
- Bottom-Left (Wind Signal Mast): Tall slender alloy mast with spinning brass anemometer cups, olive wind-sock pennant, and glowing amber signal beacon.
- Bottom-Right (Highland Observation Tower): Compact alloy-and-canvas highland lookout tripod platform crowned with a brass telescope and optical lens dome.
```

---

## 2. パート 2：6 文化 武器 12 種（3 シート）

**保存先フォルダ**：`C:\Inheritance\Art\ThingsSheets\`（全武器 45 度右斜め上向きで統一）

### 2-1. `C:\Inheritance\Art\ThingsSheets\Wep_01.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld weapon sprites angled cleanly diagonally (pointing upper-right) on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game weapon sprites, crisp uniform dark charcoal-slate outline (#1F2730), metallic/stone cel-shading with crisp specular highlights.
STRICT NEGATIVES: NO hands, NO characters, NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Starmound Echo Stone Launcher): Heavy dark-basalt rail-cannon inlaid with golden resonance runes and a glowing warm-amber crystal chamber.
- Top-Right (Starmound Heavy Stele Hammer): Monumental layered dark-basalt warhammer etched with glowing gold geometric veins and wrapped leather grip.
- Bottom-Left (Irontree Spore Blowgun): Graceful carved living-ironwood long blowgun wrapped with green leaf fins and a glowing jade-spore bulb near the mouthpiece.
- Bottom-Right (Irontree Thornwood Spear): Sleek dark-wood spear tipped with a razor-sharp intertwined thorn-and-jade-resin leaf blade.
```

### 2-2. `C:\Inheritance\Art\ThingsSheets\Wep_02.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld weapon sprites angled cleanly diagonally (pointing upper-right) on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game weapon sprites, crisp uniform dark charcoal-slate outline (#1F2730), metallic cel-shading.
STRICT NEGATIVES: NO hands, NO characters, NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Forge Fire Iron Maul): Massive blackened-steel furnace war-maul with riveted copper plates and glowing ember-orange heat vents along the hammerhead.
- Top-Right (Forge Slag Shotgun): Chunky industrial double-barrel blackened-steel shotgun with copper heat-shield shroud, wood stock, and glowing slag chamber.
- Bottom-Left (Whitecrown Repeating Longbow): Noble carved pale-horn and frost-wood recurve repeating longbow with sleek silver bolt magazine and crimson grip wrap.
- Bottom-Right (Whitecrown Horn Blade Pike): Regal long polearm forged from curved ivory beast-horn and frost-steel with a crimson tassel below the crossguard.
```

### 2-3. `C:\Inheritance\Art\ThingsSheets\Wep_03.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld weapon sprites angled cleanly diagonally (pointing upper-right) on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game weapon sprites, crisp uniform dark charcoal-slate outline (#1F2730), metallic/glossy cel-shading.
STRICT NEGATIVES: NO hands, NO characters, NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Tidering Tide Blade Harpoon): Sleek barbed sea-teal steel harpoon spear with pearl-white bone barbs and coiled coral-orange retrieval line.
- Top-Right (Tidering High Pressure Water Jet): Pressurized maritime hydro-cannon with sea-teal casing, clear turquoise water pressure tank, and brass jet nozzle.
- Bottom-Left (Skymark Long Range Precision Rifle): Elegant slim lightweight alloy sniper rifle with brass telescopic cyan-lens scope and olive-wrapped grip.
- Bottom-Right (Skymark Light Signal Sword): Featherweight curved aviation saber with brushed silver-alloy blade, brass wind-guard hilt, and golden triangle pommel.
```

---

## 3. パート 3：6 文化 交易品 12 種（3 シート）

**保存先フォルダ**：`C:\Inheritance\Art\ThingsSheets\`

### 3-1. `C:\Inheritance\Art\ThingsSheets\Good_01.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld resource/trade-good item sprites on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game item icons, crisp dark charcoal-slate outline (#1F2730), glossy 2-step cel-shading.
STRICT NEGATIVES: NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Starmound Preserving Mineral Salt): Faceted pale-amber and white mineral salt crystals neatly piled inside a small dark-basalt stone dish with gold rim.
- Top-Right (Starmound Layered Stone Tablet): Stack of finely carved dark-basalt record tablets etched with delicate golden geometric script lines.
- Bottom-Left (Irontree Dried Symbiotic Fungus): Tied bundle of crisp dried jade-cap forest mushrooms bound with dark vine twine and fresh green leaves.
- Bottom-Right (Irontree Refined Sap): Stoppered rounded glass phial glowing with rich golden-amber tree sap, corked with dark bark and a tiny leaf charm.
```

### 3-2. `C:\Inheritance\Art\ThingsSheets\Good_02.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld resource/trade-good item sprites on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game item icons, crisp dark charcoal-slate outline (#1F2730), 2-step cel-shading.
STRICT NEGATIVES: NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Forge Heat Resistant Ceramic Plate): Neat stack of gleaming hexagonal dark-bronze glazed industrial ceramic armor tiles strapped with copper bands.
- Top-Right (Forge Purified Wrought Iron Ingot): Three stacked gleaming forged dark-steel metal ingots stamped with a subtle ember-orange anvil emblem.
- Bottom-Left (Whitecrown Preserved Smoked Meat Pack): Neatly tied waxed-parchment and twine expedition rations parcel showing rich smoked meat cuts inside.
- Bottom-Right (Whitecrown Fine Beast Wool Textile): Plump rolled bolt of luxurious snow-white wool cloth tied cleanly with a deep-crimson woven ribbon.
```

### 3-3. `C:\Inheritance\Art\ThingsSheets\Good_03.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld resource/trade-good item sprites on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game item icons, crisp dark charcoal-slate outline (#1F2730), 2-step cel-shading.
STRICT NEGATIVES: NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Tidering Waterproof Membrane Cloth): Folded roll of shimmering translucent sea-teal waterproof bio-membrane fabric secured with coral-orange clasps.
- Top-Right (Tidering Refined Sea Salt Crystals): Woven coastal salt pouch open at the top revealing sparkling pure-white sea salt crystal cubes.
- Bottom-Left (Skymark Light Alloy Frame): Precision-machined triangular hollow brushed-aluminum aviation truss struts neatly bundled with brass fasteners.
- Bottom-Right (Skymark Precision Optical Lens): Gleaming multi-coated cyan glass optical telescope lens nestled in a protective brass ring housing.
```

---

## 4. パート 4：6 文化 固有装備 地面アイコン 12 種（3 シート）

**保存先フォルダ**：`C:\Inheritance\Art\ThingsSheets\`

### 4-1. `C:\Inheritance\Art\ThingsSheets\AppIcon_01.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld apparel ground-item icons (front view, neatly laid out) on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game sprites, crisp uniform dark charcoal-slate outline (#1F2730), 2-step cel-shading, fine buckles/stitching/folds.
STRICT NEGATIVES: NO mannequins, NO bodies, NO heads, NO hands, NO cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Starmound Strata Heavy Armor): Layered dark-basalt slate lamellar chestplate armor with gleaming gold horizontal clasp bars and dark padded shoulders.
- Top-Right (Starmound Archivist Mantle): Draped ochre-gold woven scholar's shoulder cloak fastened with a square dark-basalt brooch and geometric brown hem stripes.
- Bottom-Left (Irontree Bark Coat): Tailored forest-brown living-bark ranger cloak with sculpted moss-green layered leaf pauldrons and wooden toggle clasps.
- Bottom-Right (Irontree Mycelial Filter Hood): Rich moss-green forest ranger cowl hood with soft cream inner lining and stitched botanical leaf trim.
```

### 4-2. `C:\Inheritance\Art\ThingsSheets\AppIcon_02.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld apparel ground-item icons (front view, neatly laid out) on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game sprites, crisp uniform dark charcoal-slate outline (#1F2730), 2-step cel-shading.
STRICT NEGATIVES: NO mannequins, NO bodies, NO heads, NO cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Forge Heat Resistant Smith Armor): Heavy blackened-steel smithing cuirass with rounded riveted shoulder guards and a thick slate-blue leather apron trimmed in glowing copper-orange.
- Top-Right (Forge Dustproof Welding Mask): Rugged forged dark-iron industrial welding mask with wide tinted blue-steel visor glass, rivets, and copper-orange breather vent.
- Bottom-Left (Whitecrown White Fur Winter Coat): Luxurious deep-crimson tailored winter greatcoat crowned with a lush fluffy snow-white fur collar, plush white fur hem, and silver clasps.
- Bottom-Right (Whitecrown Horn Adorned Helm): Sculpted frost-steel open-face dome helmet with twin sweeping ivory horn-crest reliefs and curved side cutouts for natural horns.
```

### 4-3. `C:\Inheritance\Art\ThingsSheets\AppIcon_03.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld apparel ground-item icons (front view, neatly laid out) on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Rich anime-influenced 2D game sprites, crisp uniform dark charcoal-slate outline (#1F2730), 2-step cel-shading.
STRICT NEGATIVES: NO mannequins, NO bodies, NO heads, NO cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Tidering Water Repellent Membrane Coat): Sleek sea-teal waterproof maritime rain-cloak trimmed in bright aqua-white piping with a coral-orange chest buckle.
- Top-Right (Tidering Salt Resistant Work Boots): Pair of sturdy sea-teal waterproof coastal deck boots with thick non-slip dark soles, aqua cuff trim, and coral-orange strap buckles.
- Bottom-Left (Skymark Light Windproof Coat): Stylish asymmetric olive-sage aviator poncho-coat with crisp ivory collar, silver wind-zip stripe, and golden triangle emblem.
- Bottom-Right (Skymark Hearing Protection Goggles): High-detail dark-slate aviator goggles with gleaming cyan-tinted glass lenses, brass nose-bridge clasp, and olive acoustic ear-guards.
```

---

## 5. パート 5：真 3 方向 着用用スプライト（`WornApparel`：全 9 シート）

**保存先フォルダ**：`C:\Inheritance\Art\WornApparelSheets\`

### 着用用スプライト全 9 シート共通ルール（超重要！）
- RimWorld ポーンの胴体（丸みを帯びたコンパクトなちびキャラ胴体）または頭部にそのまま重なる **「服・頭防具パーツ単体」** として描くこと。
- **顔・目・首・手・足・肌・マネキンは一切描かないこと**。
- 東向き（`East`）は **本物の右向き横姿**（袖・襟・バイザー・留め具が右向き）、北向き（`North`）は **本物の後ろ姿**（マントの背中・甲冑の背板・ゴーグルの後ろベルト）として描き分けること！
- **`IrontreeHood`（南・東）だけは、顔が収まる中央の楕円窓を完全に純白 `#FFFFFF` のくり抜き空間にする**こと（被ったときに入植者のアニメ目と口がフードの中から可愛く見えるようにするため）。

### 5-1. 胴体グループ A（4 種：`StarmoundArmor` / `StarmoundMantle` / `IrontreeCoat` / `ForgeArmor`）

#### `C:\Inheritance\Art\WornApparelSheets\WornBody_A_South.png`（FRONT / SOUTH）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld WORN TORSO APPAREL OVERLAY sprites in FRONT-FACING SOUTH view shaped cleanly for a compact chibi bean-shaped RimWorld torso on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Match AppIcon_01.png & AppIcon_02.png exactly. Crisp thick uniform dark charcoal-slate outline (#1F2730), rich 2-step cel-shading, fine buckles & folds.
STRICT NEGATIVES: NO head, NO neck, NO arms/hands, NO legs/feet, NO skin, NO mannequin, NO floor shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS (FRONT / SOUTH worn torso overlay):
- Top-Left (StarmoundArmor south): Layered dark-basalt lamellar chest armor hugging a compact RimWorld torso with three gleaming gold horizontal clasps.
- Top-Right (StarmoundMantle south): Ochre-gold archivist shoulder mantle draped asymmetrically across a compact RimWorld torso with square basalt shoulder brooch and brown diagonal folds.
- Bottom-Left (IrontreeCoat south): Tailored forest-brown bark ranger coat with lush moss-green leaf shoulder pauldrons and central wooden toggle front opening.
- Bottom-Right (ForgeArmor south): Blackened-steel smithing cuirass with riveted rounded pauldrons and slate-blue leather lower apron with copper-orange hem bar.
```

#### `C:\Inheritance\Art\WornApparelSheets\WornBody_A_East.png`（TRUE RIGHT-FACING SIDE PROFILE / EAST）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld WORN TORSO APPAREL OVERLAY sprites in TRUE RIGHT-FACING EAST SIDE PROFILE (slimmer side-view silhouette of a RimWorld pawn torso facing RIGHT) on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Match WornBody_A_South.png exactly. Crisp thick dark charcoal-slate outline (#1F2730), rich 2-step cel-shading.
STRICT NEGATIVES: NO head, NO neck, NO hands, NO feet, NO skin, NO mannequin, NO shadows, NO grid lines, NO text.
QUADRANTS (RIGHT-FACING EAST side profile — front edge on RIGHT, back on LEFT):
- Top-Left (StarmoundArmor east): Side profile of layered dark-basalt chestplate showing curved shoulder plate, overlapping side-laced straps, and gold front clasp edges on right.
- Top-Right (StarmoundMantle east): Side profile of ochre-gold draped shoulder cloak sweeping slightly backward to the left with basalt clasp near right shoulder.
- Bottom-Left (IrontreeCoat east): Side profile of forest-brown bark coat with curved moss-green leaf shoulder cap and flowing coat hem sweeping gently back left.
- Bottom-Right (ForgeArmor east): Side profile of blackened-steel cuirass showing domed shoulder pauldron, side straps, and slate-blue leather apron hanging cleanly down the right front.
```

#### `C:\Inheritance\Art\WornApparelSheets\WornBody_A_North.png`（TRUE BACK VIEW / NORTH）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld WORN TORSO APPAREL OVERLAY sprites in TRUE BACK-FACING NORTH VIEW (rear view of a compact RimWorld pawn torso) on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Match WornBody_A_South.png exactly. Crisp thick dark charcoal-slate outline (#1F2730), rich 2-step cel-shading.
STRICT NEGATIVES: NO head, NO neck, NO hands, NO feet, NO skin, NO mannequin, NO shadows, NO grid lines, NO text.
QUADRANTS (BACK / NORTH rear view):
- Top-Left (StarmoundArmor north): Rear view of dark-basalt layered backplate armor with central spine seam and subtle gold corner rivets.
- Top-Right (StarmoundMantle north): Full back drape of ochre-gold woven archivist cloak with clean vertical folds and dark geometric hem trim.
- Bottom-Left (IrontreeCoat north): Rear view of forest-brown bark ranger cloak with twin moss-green leaf shoulder guards and clean stitched back seam.
- Bottom-Right (ForgeArmor north): Rear view of blackened-steel backplate with crossed heavy leather apron straps buckled at the lower back.
```

### 5-2. 胴体グループ B（3 種：`WhitecrownCoat` / `TideringCoat` / `SkymarkCoat` ＋ 右下余白用 `TideringBoots`）

#### `C:\Inheritance\Art\WornApparelSheets\WornBody_B_South.png`（FRONT / SOUTH）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld WORN APPAREL OVERLAY sprites in FRONT-FACING SOUTH view on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Match AppIcon_02.png & AppIcon_03.png exactly. Crisp thick dark charcoal-slate outline (#1F2730), rich 2-step cel-shading.
STRICT NEGATIVES: NO head, NO neck, NO hands, NO feet, NO skin, NO mannequin, NO shadows, NO grid lines, NO text.
QUADRANTS (FRONT / SOUTH):
- Top-Left (WhitecrownCoat south): Deep-crimson winter greatcoat shaped for a compact RimWorld torso with plush fluffy snow-white fur collar, plush white fur hem, and vertical silver-button front seam.
- Top-Right (TideringCoat south): Sea-teal waterproof maritime cloak shaped for a compact RimWorld torso with bright aqua-white vertical piping and coral-orange collar clasp.
- Bottom-Left (SkymarkCoat south): Asymmetric olive-sage windproof aviator poncho-coat with crisp ivory collar, vertical silver zip stripe, and golden triangle chest emblem.
- Bottom-Right (TideringBoots pair): Front view of sturdy sea-teal waterproof coastal deck boots (decorative placeholder slot).
```

#### `C:\Inheritance\Art\WornApparelSheets\WornBody_B_East.png`（TRUE RIGHT-FACING SIDE PROFILE / EAST）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld WORN APPAREL OVERLAY sprites in TRUE RIGHT-FACING EAST SIDE PROFILE on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Match WornBody_B_South.png exactly. Crisp thick dark charcoal-slate outline (#1F2730), rich 2-step cel-shading.
STRICT NEGATIVES: NO head, NO neck, NO hands, NO feet, NO skin, NO mannequin, NO shadows, NO grid lines, NO text.
QUADRANTS (RIGHT-FACING EAST side profile — front on RIGHT, back on LEFT):
- Top-Left (WhitecrownCoat east): Side profile of crimson winter coat with fluffy white fur collar wrapping the upper neck, tailored sleeve fold, and plush white fur hem.
- Top-Right (TideringCoat east): Side profile of sleek sea-teal waterproof cloak curving cleanly down with aqua trim along the right front opening and bottom hem.
- Bottom-Left (SkymarkCoat east): Side profile of olive-sage aviator poncho with crisp ivory collar, angled hem draping lower toward the back-left, and shoulder seam.
- Bottom-Right (TideringBoots east): Side profile of sea-teal waterproof boot facing right (decorative placeholder slot).
```

#### `C:\Inheritance\Art\WornApparelSheets\WornBody_B_North.png`（TRUE BACK VIEW / NORTH）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld WORN APPAREL OVERLAY sprites in TRUE BACK-FACING NORTH VIEW on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Match WornBody_B_South.png exactly. Crisp thick dark charcoal-slate outline (#1F2730), rich 2-step cel-shading.
STRICT NEGATIVES: NO head, NO neck, NO hands, NO feet, NO skin, NO mannequin, NO shadows, NO grid lines, NO text.
QUADRANTS (BACK / NORTH rear view):
- Top-Left (WhitecrownCoat north): Rear view of crimson winter greatcoat showing full plush snow-white fur shoulder mantle across the upper back and plush white fur hem.
- Top-Right (TideringCoat north): Rear view of sea-teal waterproof cloak with smooth rain-shedding back folds and bright aqua lower border trim.
- Bottom-Left (SkymarkCoat north): Rear view of asymmetric olive-sage aviator poncho with crisp ivory back collar and clean diagonal hem.
- Bottom-Right (TideringBoots north): Rear view of sea-teal boots (decorative placeholder slot).
```

### 5-3. 頭防具 4 種（`IrontreeHood` / `ForgeMask` / `WhitecrownHelm` / `SkymarkGoggles` × 3 方向 ＝ 3 シート）

#### `C:\Inheritance\Art\WornApparelSheets\WornHead_South.png`（FRONT / SOUTH）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld WORN HEADGEAR OVERLAY sprites in FRONT-FACING SOUTH view designed to sit directly over a chibi anime RimWorld head on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Match AppIcon_01..03 & HairSheets quality. Crisp thick uniform dark charcoal-slate outline (#1F2730), rich 2-step cel-shading.
STRICT NEGATIVES: NO face, NO eyes, NO nose, NO mouth, NO skin, NO hair, NO mannequin, NO cast shadows, NO grid lines, NO text.
QUADRANTS (FRONT / SOUTH worn headgear overlay):
- Top-Left (IrontreeHood south): Moss-green forest ranger hood framing the head with leaf embroidery and a COMPLETELY EMPTY PURE WHITE (#FFFFFF) OVAL FACE OPENING in the center so the wearer's anime eyes and smile show cleanly through!
- Top-Right (ForgeMask south): Rugged blackened-steel industrial welding mask covering the face cleanly with wide glossy blue-slate visor glass, corner rivets, and copper-orange breather grille.
- Bottom-Left (WhitecrownHelm south): Noble frost-steel dome helmet sitting on the upper crown with twin ivory horn-crest inlays and curved side cutouts leaving room for natural horns.
- Bottom-Right (SkymarkGoggles south): Sleek dark-slate aviator goggles with gleaming translucent cyan-tinted glass lenses, brass nose bridge, and olive side acoustic pods.
```

#### `C:\Inheritance\Art\WornApparelSheets\WornHead_East.png`（TRUE RIGHT-FACING SIDE PROFILE / EAST）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld WORN HEADGEAR OVERLAY sprites in TRUE RIGHT-FACING EAST SIDE PROFILE on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Match WornHead_South.png exactly. Crisp thick dark charcoal-slate outline (#1F2730), rich 2-step cel-shading.
STRICT NEGATIVES: NO face, NO eyes, NO skin, NO hair, NO mannequin, NO shadows, NO grid lines, NO text.
QUADRANTS (RIGHT-FACING EAST side profile — front on RIGHT, back on LEFT):
- Top-Left (IrontreeHood east): Side profile of moss-green pointed forest hood draping softly to the back-left with an OPEN PURE WHITE face cutout on the right side!
- Top-Right (ForgeMask east): Side profile of dark-iron welding mask showing curved front visor plate on the right, side hinge rivet, and dark leather head-strap wrapping to the left.
- Bottom-Left (WhitecrownHelm east): Side profile of frost-steel dome helmet with curved horn cutout notch, ivory crest relief, and rounded neck guard extending slightly back-left.
- Bottom-Right (SkymarkGoggles east): Side profile of aviator goggles showing protruding cyan glass lens cup on the right, olive ear-pod at center, and slim dark strap wrapping left.
```

#### `C:\Inheritance\Art\WornApparelSheets\WornHead_North.png`（TRUE BACK VIEW / NORTH）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld WORN HEADGEAR OVERLAY sprites in TRUE BACK-FACING NORTH VIEW on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Match WornHead_South.png exactly. Crisp thick dark charcoal-slate outline (#1F2730), rich 2-step cel-shading.
STRICT NEGATIVES: NO face, NO skin, NO hair, NO mannequin, NO shadows, NO grid lines, NO text.
QUADRANTS (BACK / NORTH rear view):
- Top-Left (IrontreeHood north): Full back view of moss-green forest hood with gentle folded drapery seam and stitched leaf motif at the back.
- Top-Right (ForgeMask north): Rear view of the dark-iron welding mask's thick leather harness straps and central copper buckle clasp (open around the strap so back of hair/head shows).
- Bottom-Left (WhitecrownHelm north): Rear view of the frost-steel dome helmet with clean curved neck plate and subtle silver ridge line.
- Bottom-Right (SkymarkGoggles north): Rear view of the slim dark-slate elastic goggle strap with brass adjustment buckle and olive side-pod edges visible on left and right.
```

---

## 6. 生成完了後の自動切り出し・配線・検証コマンド

全 24 シート（`ThingsSheets` 15 枚＋`WornApparelSheets` 9 枚）を保存したら、以下のコマンドを実行すると **60 アイテム/建築 PNG＋117 真 3 方向着用装備 PNG の自動切り出し・透過デフリンジ・ステージング・PNG 全量品質ゲート** まで一括完了します：

```powershell
# 1. 60 Things ＋ 117 真 3 方向 WornApparel を自動切り出し＆フィット
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\ArtPipeline\Import-ThingsAndWornDropIn.ps1

# 2. ステージング更新（自動配線）
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Stage-Mod175036.ps1 -OutputRoot C:\Inheritance\work\s12cs -SkipPackExport

# 3. 全 PNG 品質ゲート（0 issues 確認）
New-Item -ItemType Directory -Force -Path C:\Inheritance\work\stage13c-things-remake | Out-Null
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\ArtPipeline\Test-AllModPngTextures.ps1 -Directory C:\Inheritance\work\s12cs\Inheritance.Core\Textures -ReportPath C:\Inheritance\work\stage13c-things-remake\png-audit.md
```
