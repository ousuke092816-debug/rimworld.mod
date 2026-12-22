# Codex CLI 向け 6 文化特有アイテム大幅拡充 72 種（各 12 種 ＝ 18 シート）生成ハンドオフ指示書

この文書は **RimWorld 1.7 MOD『継承圏（Inheritance Sphere）』**（`C:\Inheritance`）で 6 種族（星墓・鉄樹・炉・白冠・潮環・空標）それぞれに **12 種類ずつの新規固有アイテム（計 72 種）** を追加するための完全アート仕様書です。

> **並列作業安全ルール**：
> - 書き込み先は新規フォルダ `C:\Inheritance\Art\CultureExpansionSheets\` のみ（全 18 ファイル）。
> - 既存フォルダや `work\s12cs` は一切変更しないこと。
> - 画像生成と保存のみを行い、ビルド・ステージングは実行しないで完了報告すること。

---

## 0. 統一画風・技術仕様（全 18 シート厳守）

- **画風リファレンス**：`C:\Inheritance\Art\ThingsSheets\Arch_Starmound.png`、`Good_01.png`、`Wep_01.png`、`HeirloomSheets\Heirloom_01.png` と **完全統一**。
- **サイズ**：1024×1024 正方形、2×2 グリッド（左上＝1、右上＝2、左下＝3、右下＝4）、100% 純白背景 `#FFFFFF`、広い白余白、均一な濃スレート主線 `#1F2730`、2 段階セル塗り＋金属/宝石ハイライト。
- **禁止**：床影・枠線・区切り線・文字・ラベル・手・人物・マネキン。
- **各文化 12 種（3 シート）の固定構成**：
  - **`<Culture>_01.png`（食・薬・嗜好 3 種 ＋ 希少工芸 1 種）**
  - **`<Culture>_02.png`（追加武器 2 種 ＋ 装身具/実用装備 2 種）**
  - **`<Culture>_03.png`（固有防衛/設備/家具/装飾建築 4 種）**

---

## 1. 星墓（Starmound）3 シート（12 種）

### `C:\Inheritance\Art\CultureExpansionSheets\Starmound_01.png`（食・薬・嗜好・工芸）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld item icons on 100% pure white (#FFFFFF) matching C:\Inheritance\Art\ThingsSheets\Good_01.png quality (dark basalt #4A4E58, gold mineral inlays #D8B15A, warm amber glow, thick #1F2730 outline). NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Stargrain Ration Cake / INH_Food_StarmoundRation): Compact golden-dusted layered travel biscuit wrapped in dark slate wax-cloth tied with gold thread.
- Top-Right (Amber Mineral Tea / INH_Drug_StarmoundTea): Refined dark-stone spouted teapot and tiny gilded cup steaming with luminous warm amber herbal mineral tea.
- Bottom-Left (Strata Mineral Salve / INH_Med_StarmoundSalve): Hexagonal carved dark-basalt apothecary jar filled with glowing golden-amber healing mineral balm and tiny brass spoon.
- Bottom-Right (Resonant Star-Crystal Core / INH_Mat_StarmoundCore): Faceted amber-gold crystal prism encased in a precision dark-basalt gyroscope cage.
```

### `C:\Inheritance\Art\CultureExpansionSheets\Starmound_02.png`（武器・装備・装身具）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld weapon & equipment sprites on 100% pure white (#FFFFFF) matching Wep_01.png & AppIcon_01.png (basalt #4A4E58, gold #D8B15A, amber glow, #1F2730 outline). Weapons angled upper-right. NO hands, NO bodies, NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Resonance Chisel-Blade / INH_Wep_StarmoundBlade): Heavy dark-basalt ceremonial short-sword inlaid with a glowing golden acoustic channel along the spine.
- Top-Right (Seismic Mortar Cannon / INH_Wep_StarmoundCannon): Compact heavy dark-stone portable shoulder launcher with golden sighting rings and amber crystal charge drum.
- Bottom-Left (Archivist Starlight Diadem / INH_App_StarmoundCirclet): Elegant dark-slate and gold forehead circlet cradling a tiny warm amber star-gem at the center.
- Bottom-Right (Strata Buckle Utility Belt / INH_App_StarmoundBelt): Heavy leather-and-basalt tool belt with golden survey plumb, tablet pouch, and glowing amber pocket lamp.
```

### `C:\Inheritance\Art\CultureExpansionSheets\Starmound_03.png`（固有建築・家具・防衛）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D top-down 3/4 RimWorld building/furniture sprites on 100% pure white (#FFFFFF) matching Arch_Starmound.png (basalt #4A4E58, gold #D8B15A, warm amber light, #1F2730 outline). NO floor shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Acoustic Resonance Turret / INH_Arch_StarmoundTurret): Compact automated basalt stone defense turret topped with twin gilded resonance prongs and a glowing amber core.
- Top-Right (Archivist Reading Desk / INH_Arch_StarmoundDesk): Carved dark-stone scholarly desk holding an open gold-bound chronicle, brass astrolabe, and warm amber desk lantern.
- Bottom-Left (Heir's Stone Bed / INH_Arch_StarmoundBed): Dignified dark-basalt framed bed draped with warm ochre-gold woven blankets and gold-stitched pillow.
- Bottom-Right (Memorial Star Obelisk / INH_Arch_StarmoundObelisk): Ornate miniature standing basalt monument obelisk etched with glowing golden constellations for colonist recreation/beauty.
```

---

## 2. 鉄樹（Irontree）3 シート（12 種）

### `C:\Inheritance\Art\CultureExpansionSheets\Irontree_01.png`（食・薬・嗜好・工芸）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld item icons on 100% pure white (#FFFFFF) matching Good_01.png quality (living ironwood #6B4E38, moss green #5B8A42, jade bioluminescent glow, #1F2730 outline). NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Canopy Honey-Nut Loaf / INH_Food_IrontreeLoaf): Leaf-wrapped forest trail bread studded with amber sap glaze, berries, and toasted nuts.
- Top-Right (Emerald Sap Brew / INH_Drug_IrontreeBrew): Carved wooden tankard overflowing with frothy sparkling jade-green herbal sap elixir and a fresh mint leaf.
- Bottom-Left (Symbiotic Mycelium Poultice / INH_Med_IrontreePoultice): Woven leaf medical kit packed with luminous jade-white healing fungal gauze and amber sap vials.
- Bottom-Right (Living Ironwood Heart-Timber / INH_Mat_IrontreeHeartwood): Rich dark-grained living ironwood log glowing faintly with green sap rings and tiny sprouting buds.
```

### `C:\Inheritance\Art\CultureExpansionSheets\Irontree_02.png`（武器・装備・装身具）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld weapon & equipment sprites on 100% pure white (#FFFFFF) matching Wep_01.png & AppIcon_01.png (ironwood, emerald leaves, jade crystal, #1F2730 outline). Weapons angled upper-right. NO hands, NO bodies, NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Thorn-Whip Greatbow / INH_Wep_IrontreeGreatbow): Graceful recurve living-ironwood longbow entwined with green thorny vines and a glowing jade arrow rest.
- Top-Right (Root-Cleaver Hatchet / INH_Wep_IrontreeHatchet): Sturdy curved ironwood-and-jade-stone forest tomahawk wrapped with green vine grip.
- Bottom-Left (Canopy Vine Cloak-Scarf / INH_App_IrontreeScarf): Layered moss-green woven woodland scarf pinned with a glowing jade leaf brooch.
- Bottom-Right (Herbalist Seed Satchel Belt / INH_App_IrontreeBelt): Leather-and-bark ranger utility belt stocked with small glass sap phials, dried herbs, and seed pouches.
```

### `C:\Inheritance\Art\CultureExpansionSheets\Irontree_03.png`（固有建築・家具・防衛）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D top-down 3/4 RimWorld building/furniture sprites on 100% pure white (#FFFFFF) matching Arch_Irontree.png (#1F2730 outline). NO floor shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Spore-Dart Defense Pod / INH_Arch_IrontreeTurret): Living wooden-and-moss automated bio-turret bulb that launches defensive tranquilizing spore darts, glowing soft jade.
- Top-Right (Root-Weave Dining Table / INH_Arch_IrontreeTable): Polished round living-ironwood table with intertwined root legs and a tiny moss centerpiece bowl.
- Bottom-Left (Bioluminescent Moss Lantern / INH_Arch_IrontreeLantern): Graceful arched ironwood branch lamp post hanging a glass globe filled with softly glowing jade moss.
- Bottom-Right (Ancestral Sap Shrine / INH_Arch_IrontreeShrine): Serene carved hollow tree-trunk cultural shrine cradling a glowing emerald crystal sprout for meditation/beauty.
```

---

## 3. 炉（Forge）3 シート（12 種）

### `C:\Inheritance\Art\CultureExpansionSheets\Forge_01.png`（食・薬・嗜好・工芸）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld item icons on 100% pure white (#FFFFFF) matching Good_02.png quality (blackened steel #3E424A, copper #C4713A, ember orange #F28C38, #1F2730 outline). NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Hearth-Baked Ironpan Stew / INH_Food_ForgeStew): Heavy cast-iron skillet meal filled with hearty sizzling roasted meat, root vegetables, and crusty hearth bread.
- Top-Right (Ember-Spiced Cinder Tonic / INH_Drug_ForgeTonic): Riveted copper-and-glass thermos flask radiating warm ember-orange spiced ginger-iron tonic.
- Bottom-Left (Thermal Cautery Med-Kit / INH_Med_ForgeMedkit): Compact dark-steel and copper industrial first-aid case stamped with an orange cross, containing burn ointment and sterilized bandages.
- Bottom-Right (Crucible Alloy Gear-Core / INH_Mat_ForgeAlloyCore): Precision-machined interlocked blackened-steel and gleaming brass turbine gear assembly.
```

### `C:\Inheritance\Art\CultureExpansionSheets\Forge_02.png`（武器・装備・装身具）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld weapon & equipment sprites on 100% pure white (#FFFFFF) matching Wep_02.png & AppIcon_02.png (#1F2730 outline). Weapons angled upper-right. NO hands, NO bodies, NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Rivet-Driver Heavy Repeater / INH_Wep_ForgeRepeater): Industrial blackened-steel and copper rapid-fire rivet carbine with brass drum magazine and glowing heat vents.
- Top-Right (Thermal Cleaver-Sword / INH_Wep_ForgeCleaver): Broad forged-iron cleaver greatsword with a heated glowing ember-orange cutting edge and wrapped leather grip.
- Bottom-Left (Smith's Reinforced Gauntlets / INH_App_ForgeGloves): Pair of heavy articulated blackened-steel and copper-trimmed heatproof smithing gauntlets.
- Bottom-Right (Foundry Tool-Rig Harness / INH_App_ForgeBelt): Sturdy riveted leather smith's utility belt hung with brass wrenches, miniature hammer, and ember-heat pouch.
```

### `C:\Inheritance\Art\CultureExpansionSheets\Forge_03.png`（固有建築・家具・防衛）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D top-down 3/4 RimWorld building/furniture sprites on 100% pure white (#FFFFFF) matching Arch_Forge.png (#1F2730 outline). NO floor shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Slag-Bolt Autocannon Turret / INH_Arch_ForgeTurret): Armored blackened-steel industrial sentry turret with twin copper-shrouded barrels and glowing amber ammo box.
- Top-Right (Hearth-Iron Warm Bed / INH_Arch_ForgeBed): Sturdy riveted dark-iron framed bed with warm rust-orange quilted blanket and heated copper footboard pipe.
- Bottom-Left (Foundry Brazier Lamp / INH_Arch_ForgeLamp): Heavy industrial cast-iron and copper caged ember brazier lamp emitting warm orange light.
- Bottom-Right (Masterwork Iron Gear Sculpture / INH_Arch_ForgeSculpture): Impressive artistic monument of interlocking gleaming brass and forged-steel gears atop a stone plinth.
```

---

## 4. 白冠（Whitecrown）3 シート（12 種）

### `C:\Inheritance\Art\CultureExpansionSheets\Whitecrown_01.png`（食・薬・嗜好・工芸）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld item icons on 100% pure white (#FFFFFF) matching Good_02.png quality (snow white fur #F2EFE9, deep crimson #8C2D36, frost-silver & pale horn, #1F2730 outline). NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Snow-Hunt Roast Platter / INH_Food_WhitecrownRoast): Silver-rimmed wooden feast tray bearing glazed crimson-berry winter venison roast and white herb dumplings.
- Top-Right (Frost-Berry Spiced Wine / INH_Drug_WhitecrownWine): Elegant frost-glass decanter and silver goblet filled with rich ruby-crimson spiced winter wine.
- Bottom-Left (Snow-Lodge Warming Balm / INH_Med_WhitecrownBalm): Polished ivory-and-silver medicine box containing frostbite-healing crimson herbal salve and clean linen wraps.
- Bottom-Right (Carved Frost-Horn Ivory / INH_Mat_WhitecrownIvory): Gleaming pair of intricately etched pale winter-beast horns banded with frost-silver rings.
```

### `C:\Inheritance\Art\CultureExpansionSheets\Whitecrown_02.png`（武器・装備・装身具）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld weapon & equipment sprites on 100% pure white (#FFFFFF) matching Wep_02.png & AppIcon_02.png (#1F2730 outline). Weapons angled upper-right. NO hands, NO bodies, NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Frost-Fang Greatsword / INH_Wep_WhitecrownSword): Majestic pale frost-steel broadsword with curved ivory-horn crossguard and crimson-wrapped pommel.
- Top-Right (Snow-Stalker Bolt Rifle / INH_Wep_WhitecrownRifle): Refined carved pale-wood and silver winter hunting rifle accented with crimson leather sling.
- Bottom-Left (Whitecrown Fur Mantle-Shawl / INH_App_WhitecrownShawl): Plush snow-white beast-fur shoulder mantle clasped with a faceted crimson-and-silver crest pin.
- Bottom-Right (Beastlord Honor Sash-Belt / INH_App_WhitecrownBelt): Regal deep-crimson embroidered waist sash with frost-silver horn buckle and ornamental winter dagger sheath.
```

### `C:\Inheritance\Art\CultureExpansionSheets\Whitecrown_03.png`（固有建築・家具・防衛）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D top-down 3/4 RimWorld building/furniture sprites on 100% pure white (#FFFFFF) matching Arch_Whitecrown.png (#1F2730 outline). NO floor shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Frost-Bolt Ballista Turret / INH_Arch_WhitecrownTurret): Compact noble silver-and-horn automated repeating crossbow defense turret draped with a tiny crimson pennant.
- Top-Right (White-Fur Canopy Bed / INH_Arch_WhitecrownBed): Luxurious pale-timber bed piled with thick snow-white winter pelts, crimson throw blanket, and carved horn headboard.
- Bottom-Left (Winter Hearth Brazier / INH_Arch_WhitecrownHearth): Ornate frost-silver and pale-stone warming hearth fire-bowl with bright cozy flame and crimson banner trim.
- Bottom-Right (Beastlord Horn Throne / INH_Arch_WhitecrownThrone): Majestic high-backed pale-oak throne upholstered in deep crimson velvet and crowned with sweeping carved ivory horns.
```

---

## 5. 潮環（Tidering）3 シート（12 種）

### `C:\Inheritance\Art\CultureExpansionSheets\Tidering_01.png`（食・薬・嗜好・工芸）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld item icons on 100% pure white (#FFFFFF) matching Good_03.png quality (sea-teal #2E7E8A, pearl white #E8F4F4, coral orange accents, #1F2730 outline). NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Harbor Kelp-Seafood Bento / INH_Food_TideringMeal): Lacquered sea-teal sailor's lunchbox neatly arranged with grilled fish, emerald seaweed rolls, and pearl rice.
- Top-Right (Pearl-Kelp Sparkling Tea / INH_Drug_TideringTea): Translucent pearl-glass bottle and shell cup brimming with refreshing shimmering turquoise sea-mint tea.
- Bottom-Left (Brine-Pearl Antiseptic Kit / INH_Med_TideringMedkit): Waterproof sea-teal marine medical pouch containing clear saline ampoules, coral-paste bandages, and pearl gauze.
- Bottom-Right (Luminous Sea-Pearl Cluster / INH_Mat_TideringPearl): Cluster of lustrous iridescent pearl-white sea gems cradled in a delicate teal coral filigree basket.
```

### `C:\Inheritance\Art\CultureExpansionSheets\Tidering_02.png`（武器・装備・装身具）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld weapon & equipment sprites on 100% pure white (#FFFFFF) matching Wep_03.png & AppIcon_03.png (#1F2730 outline). Weapons angled upper-right. NO hands, NO bodies, NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Coral-Edge Boarding Cutlass / INH_Wep_TideringCutlass): Curved sea-teal steel maritime saber with pearl-shell basket guard and coral-orange grip wrap.
- Top-Right (Pneumatic Harpoon Carbine / INH_Wep_TideringCarbine): Compact brass-and-teal pressurized bolt launcher with turquoise air cylinder and coral sight ring.
- Bottom-Left (Navigator's Weather Hat / INH_App_TideringHat): Stylish waterproof sea-teal wide-brimmed mariner hat banded with pearl-white cord and coral buckle.
- Bottom-Right (Harbor Diver Utility Belt / INH_App_TideringBelt): Waterproof teal membrane belt fitted with coral buckles, coiled rope, pearl compass, and small dive knife.
```

### `C:\Inheritance\Art\CultureExpansionSheets\Tidering_03.png`（固有建築・家具・防衛）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D top-down 3/4 RimWorld building/furniture sprites on 100% pure white (#FFFFFF) matching Arch_Tidering.png (#1F2730 outline). NO floor shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Hydro-Pulse Defense Turret / INH_Arch_TideringTurret): Sleek sea-teal and pearl-white pressurized water-jet defense turret with clear turquoise pressure dome.
- Top-Right (Tide-Hammock Cabin Bed / INH_Arch_TideringBed): Cozy driftwood-and-teal-canvas maritime cabin bed with crisp aqua-white striped blanket and pearl pillow.
- Bottom-Left (Pearl-Globe Harbor Lamp / INH_Arch_TideringLamp): Graceful curved sea-teal ship lantern post holding a glowing pearl-turquoise glass beacon orb.
- Bottom-Right (Tide-Coral Fountain Shrine / INH_Arch_TideringFountain): Compact sculpted pearl-stone basin fountain gently bubbling clear turquoise water around coral-orange shells.
```

---

## 6. 空標（Skymark）3 シート（12 種）

### `C:\Inheritance\Art\CultureExpansionSheets\Skymark_01.png`（食・薬・嗜好・工芸）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld item icons on 100% pure white (#FFFFFF) matching Good_03.png quality (olive-sage #6B7352, ivory #EAE4D0, brushed aluminum & brass, cyan optical lenses, #1F2730 outline). NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Highland Aviator Ration Pack / INH_Food_SkymarkRation): Sleek vacuum-sealed ivory-and-olive expedition meal pouch with golden triangle emblem and dried fruit energy bars.
- Top-Right (Wind-Mint Focus Infusion / INH_Drug_SkymarkTea): Brushed-aluminum insulated sky-flask and tiny brass cup filled with crisp pale-gold highland wind-mint tea.
- Bottom-Left (Altitude Oxygen-Stim Medkit / INH_Med_SkymarkMedkit): Lightweight ivory-and-olive alloy field trauma pack with tiny cyan pressure gauge and clean sterile patches.
- Bottom-Right (Gyro-Prism Navigation Module / INH_Mat_SkymarkGyro): Delicate gleaming brass-and-cyan-crystal precision gyroscope sphere inside an ultralight aluminum ring.
```

### `C:\Inheritance\Art\CultureExpansionSheets\Skymark_02.png`（武器・装備・装身具）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld weapon & equipment sprites on 100% pure white (#FFFFFF) matching Wep_03.png & AppIcon_03.png (#1F2730 outline). Weapons angled upper-right. NO hands, NO bodies, NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Wind-Shear Burst Pistol / INH_Wep_SkymarkPistol): Sleek ultralight silver-alloy and brass aviator sidearm with cyan optical dot-sight and olive grip.
- Top-Right (Highland Halberd-Spear / INH_Wep_SkymarkHalberd): Featherweight elongated brushed-alloy polearm with golden wind-vane tassel and razor cyan-edged blade.
- Bottom-Left (Aviator's Wind Scarf / INH_App_SkymarkScarf): Crisp flowing ivory-cream and olive flight scarf fastened with a golden triangular wind-pin.
- Bottom-Right (Skywatcher Harness Belt / INH_App_SkymarkBelt): Lightweight olive-and-brass flight harness belt holding an optical rangefinder, map scroll tube, and signal whistle.
```

### `C:\Inheritance\Art\CultureExpansionSheets\Skymark_03.png`（固有建築・家具・防衛）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D top-down 3/4 RimWorld building/furniture sprites on 100% pure white (#FFFFFF) matching Arch_Skymark.png (#1F2730 outline). NO floor shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Optical Precision Sentry / INH_Arch_SkymarkTurret): Slender ultralight alloy automated sniper turret fitted with a gleaming cyan laser-optic lens and brass stabilizer.
- Top-Right (Aviator's Field Cot / INH_Arch_SkymarkBed): Clean collapsible brushed-aluminum and olive-canvas camp bed topped with an ivory wool quilt and gold-trimmed pillow.
- Bottom-Left (Beacon-Lens Floodlight / INH_Arch_SkymarkLamp): Sleek tripod-mounted brass-and-cyan optical prism lantern casting crisp bright beacon light.
- Bottom-Right (Brass Astrolabe Orrery / INH_Arch_SkymarkOrrery): Intricate rotating brass-and-ivory celestial astrolabe globe sculpture on a sleek alloy pedestal for beauty/recreation.
```
