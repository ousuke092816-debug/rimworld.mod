# Codex CLI 向け 還元群ドロップ素材 8 種＋6 文化農作物＆加工品 24 種（計 8 シート）生成ハンドオフ指示書

この文書は **RimWorld 1.7 MOD『継承圏（Inheritance Sphere）』**（`C:\Inheritance`）に、
1. **還元群の死体解体素材 6 種＋還元精製材 2 種（計 8 種 ＝ 2 シート）**
2. **6 文化それぞれの農作物（成熟・若芽）・生収穫物・専用加工品（6 文化 × 4 枠 ＝ 24 枚 ＝ 6 シート）**
を追加するための完全アート仕様書です。

> **並列作業安全ルール**：
> - 書き込み先は新規フォルダ `C:\Inheritance\Art\MaterialExpansionSheets\` のみ（全 8 ファイル）。
> - 既存フォルダやコード・`work\` 配下は一切変更しないこと。
> - 8 枚の画像生成と保存のみを行い、完了後に報告すること。

---

## 0. 統一画風・技術仕様（全 8 シート厳守）

- **画風リファレンス**：`C:\Inheritance\Art\CultureExpansionSheets\Starmound_01.png`、`Irontree_01.png`、`Tidering_01.png` および `C:\Inheritance\Art\SwarmSheets\Swarm_South_A.png` と **完全統一**。
- **サイズ**：1024×1024 正方形、2×2 グリッド（左上＝1、右上＝2、左下＝3、右下＝4）、100% 純白背景 `#FFFFFF`、広い白余白、均一な濃スレート主線 `#1F2730`、2 段階セル塗り＋ハイライト。
- **禁止**：床影・枠線・区切り線・文字・ラベル・人物・手・鉢植えの四角台座（畑の植物は根元を自然に描き、土台やプランターなしで直接地面に生えるトップダウン 3/4 ビュー）。

---

## 1. 還元群ドロップ素材・還元精製材（2 シート ＝ 8 種）

### `C:\Inheritance\Art\MaterialExpansionSheets\SwarmDrops_01.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld resource item icons on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching the bio-mineral Reduction Swarm palette (pale chalk-bone limestone #D8CEB8, weathered dark slate carapace #4B565C, luminous turquoise-cyan mineral veins #7FE3E0, thick #1F2730 outline, clean 2-tone cel-shading). NO shadows, NO grid lines, NO borders, NO text.
QUADRANTS:
- Top-Left (Reduction Crystal Shard / INH_Swarm_CrystalShard): Cluster of razor-sharp faceted glowing turquoise-cyan mineral crystal shards bound together with pale chalk-bone mineral roots.
- Top-Right (Bio-Mineral Membrane / INH_Swarm_BioMembrane): Folded iridescent translucent teal-and-ivory fibrous bio-mineral tissue sheets layered like living kevlar membrane with faint cyan veins.
- Bottom-Left (Hardened Carapace Plate / INH_Swarm_HardShellPlate): Heavy interlocking hexagonal dark-slate and bone-white calcified armor shell plates notched with glowing turquoise crystal seams.
- Bottom-Right (Healing Spore Gland / INH_Swarm_HealingGland): Translucent jade-teal organic bio-sac glowing softly with emerald-cyan restorative bioluminescent fluid, framed in pale ribbed cartilage.
```

### `C:\Inheritance\Art\MaterialExpansionSheets\SwarmDrops_02.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld rare resource & refined material icons on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching the Reduction Swarm palette (pale chalk-bone #D8CEB8, dark slate #4B565C, radiant turquoise-cyan #7FE3E0, warm amber-gold core highlights, thick #1F2730 outline, clean 2-tone cel-shading). NO shadows, NO grid lines, NO borders, NO text.
QUADRANTS:
- Top-Left (Resonance Command Core / INH_Swarm_ResonanceCore): Radiant multi-faceted turquoise-and-gold crystal octahedron suspended inside a carved dark-slate and bone mineral ring cage (elite boss drop).
- Top-Right (Great Brood Crystal Embryo / INH_Swarm_BroodCore): Majestic golden-amber and glowing cyan layered mineral egg-gem encased in sculpted limestone petals pulsing with dormant energy (boss drop).
- Bottom-Left (Refined Bio-Mineral Alloy / INH_Swarm_RefinedAlloy): Neat stack of gleaming dark-slate forged ingots inlaid with luminous turquoise crystalline alloy channels.
- Bottom-Right (Concentrated Reduction Gel / INH_Swarm_RefinedGel): Sealed heavy glass laboratory canister filled with shimmering emerald-cyan purified bio-mineral healing catalyst gel and brass cap.
```

---

## 2. 6 文化の農作物（成熟・若芽）・生収穫物・専用加工品（6 シート ＝ 24 枚）

> **全 6 シート共通の 4 枠構成**：
> - **左上（Mature Plant）**：畑に育った成熟作物（RimWorld トップダウン 3/4、プランターなし、葉や実が豊かに茂る姿）
> - **右上（Immature Sprout）**：畑の若芽・育成途中（同種の小さな新芽・若木、プランターなし）
> - **左下（Raw Crop）**：収穫したばかりの生作物アイテムアイコン
> - **右下（Processed Good）**：作業台で加工した文化特産加工品アイテムアイコン

### `C:\Inheritance\Art\MaterialExpansionSheets\Crop_Starmound.png`（星墓：星穀草）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld plant & crop item sprites on 100% pure flat solid white background (#FFFFFF) with generous white margins, Starmound palette (dark basalt leaves #4A5258, radiant golden-amber grain #E5B94E, #1F2730 outline, 2-tone cel-shading). NO pots, NO planters, NO soil clumps, NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Mature Stargrain Plant / INH_Plant_Stargrain): Lush cluster of upright dark-slate mineral-stalked grain plants heavy with glowing golden-amber star-shaped grain ears (top-down 3/4 farm crop).
- Top-Right (Immature Stargrain Sprout / INH_Plant_Stargrain_Immature): Small young clump of slender dark-slate grass sprouts with tiny budding golden tips.
- Bottom-Left (Raw Stargrain Ears / INH_Crop_Stargrain): Harvested bundle of shimmering golden-amber stargrain wheat sheaves tied cleanly with dark basalt twine.
- Bottom-Right (Stargrain Gold-Flour / INH_Proc_StargrainFlour): Dark-basalt woven sack opened slightly at the top revealing fine luminous golden stargrain flour and a small brass scoop.
```

### `C:\Inheritance\Art\MaterialExpansionSheets\Crop_Irontree.png`（鉄樹：翠蜜実樹）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld plant & crop item sprites on 100% pure flat solid white background (#FFFFFF) with generous white margins, Irontree palette (warm ironwood bark #6B4E38, vibrant moss green #5B8A42, glowing emerald-jade berries #58E09B, #1F2730 outline, 2-tone cel-shading). NO pots, NO planters, NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Mature Emerald Sap-Berry Bush / INH_Plant_SapBerry): Compact lush miniature living-ironwood orchard shrub overflowing with broad green leaves and glowing jade-emerald honey berries (top-down 3/4 farm crop).
- Top-Right (Immature Sap-Berry Sapling / INH_Plant_SapBerry_Immature): Small budding living-ironwood sapling with fresh bright green twin leaves and tiny jade buds.
- Bottom-Left (Raw Sap-Berries / INH_Crop_SapBerry): Woven green leaf basket heaped with glistening translucent jade-emerald forest berries dripping tiny golden honey-sap drops.
- Bottom-Right (Concentrated Emerald Syrup / INH_Proc_EmeraldSyrup): Corked carved-wood and clear glass apothecary bottle filled with glowing viscous emerald-gold honey sap syrup tied with a leaf tag.
```

### `C:\Inheritance\Art\MaterialExpansionSheets\Crop_Forge.png`（炉：熾火根）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld plant & crop item sprites on 100% pure flat solid white background (#FFFFFF) with generous white margins, Forge palette (charcoal-red leaves #5C3A36, glowing ember-orange tuber #F28C38, copper accents #C4713A, #1F2730 outline, 2-tone cel-shading). NO pots, NO planters, NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Mature Ember-Root Plant / INH_Plant_EmberRoot): Hardy volcanic-heat farm plant with spiky charcoal-bronze foliage and a glowing bright ember-orange root crown peeking at its base (top-down 3/4).
- Top-Right (Immature Ember-Root Sprout / INH_Plant_EmberRoot_Immature): Small sturdy reddish-bronze fern-like shoots with warm orange stem tips.
- Bottom-Left (Raw Ember-Root Tubers / INH_Crop_EmberRoot): Harvested cluster of plump fire-orange and dark-skinned spicy ginger-like tubers radiating faint ember warmth.
- Bottom-Right (Roasted Ember Spice / INH_Proc_EmberSpice): Riveted dark-copper spice tin opened to show vibrant crimson-orange roasted ember spice powder and a tiny iron spoon.
```

### `C:\Inheritance\Art\MaterialExpansionSheets\Crop_Whitecrown.png`（白冠：霜実低木）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld plant & crop item sprites on 100% pure flat solid white background (#FFFFFF) with generous white margins, Whitecrown palette (frost-white foliage #E8EFF5, ice-silver stems, vivid ruby-crimson berries #B52A3A, #1F2730 outline, 2-tone cel-shading). NO pots, NO planters, NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Mature Frost-Berry Shrub / INH_Plant_FrostBerry): Elegant snowy-white frosted winter shrub laden with glossy clusters of vivid ruby-crimson frost-berries (top-down 3/4 farm crop).
- Top-Right (Immature Frost-Berry Shoot / INH_Plant_FrostBerry_Immature): Delicate small frosted pale-silver winter twig sprout with tiny frost-tipped leaves.
- Bottom-Left (Raw Crimson Frost-Berries / INH_Crop_FrostBerry): Freshly picked clusters of gleaming ruby-red winter berries dusted with delicate white frost crystals on silver twigs.
- Bottom-Right (Fermented Frost-Berry Extract / INH_Proc_FrostExtract): Frosted crystal vial with silver stopper filled with deep glowing ruby-crimson winter berry essence.
```

### `C:\Inheritance\Art\MaterialExpansionSheets\Crop_Tidering.png`（潮環：真珠海藻）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld plant & crop item sprites on 100% pure flat solid white background (#FFFFFF) with generous white margins, Tidering palette (deep sea-teal fronds #2E7E8A, aqua highlights #7AE3E0, lustrous pearl-white nodes #F0FAFA, coral accents, #1F2730 outline, 2-tone cel-shading). NO pots, NO planters, NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Mature Pearl-Kelp Crop / INH_Plant_PearlKelp): Flowing cluster of glossy undulating sea-teal kelp fronds dotted with luminous pearl-white nutrient bladders (top-down 3/4 farm crop).
- Top-Right (Immature Pearl-Kelp Sprout / INH_Plant_PearlKelp_Immature): Small fresh tuft of curled aqua-teal kelp ribbons with tiny pearl buds.
- Bottom-Left (Raw Pearl-Kelp / INH_Crop_PearlKelp): Neatly stacked bundle of glistening wet emerald-teal sea kelp fronds studded with bright white pearls.
- Bottom-Right (Refined Kelp Fiber & Agar / INH_Proc_KelpFiber): Neatly rolled bolts of shimmering waterproof aqua-teal woven kelp membrane fiber beside crystal-clear agar cubes tied with coral twine.
```

### `C:\Inheritance\Art\MaterialExpansionSheets\Crop_Skymark.png`（空標：風荷草）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld plant & crop item sprites on 100% pure flat solid white background (#FFFFFF) with generous white margins, Skymark palette (silvery sage-olive leaves #7F9478, ivory-gold blossoms #F2E9C9, crisp cyan-mint highlights #8BE8F0, #1F2730 outline, 2-tone cel-shading). NO pots, NO planters, NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Mature Wind-Mint Herb / INH_Plant_WindMint): Graceful windswept clump of feathery silvery-olive alpine mint herbs topped with delicate glowing cyan-and-ivory star blossoms (top-down 3/4).
- Top-Right (Immature Wind-Mint Sprout / INH_Plant_WindMint_Immature): Small dainty alpine herb sprout with silvery-green paired leaves.
- Bottom-Left (Raw Wind-Mint Leaves / INH_Crop_WindMint): Crisp tied bouquet of aromatic silvery-mint highland leaves and pale ivory-cyan flowers.
- Bottom-Right (Concentrated Wind-Mint Essence / INH_Proc_WindEssence): Sleek brushed-aluminum and brass dropper bottle filled with sparkling pale-cyan aromatic wind-mint concentrate.
```
