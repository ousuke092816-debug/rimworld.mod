# Codex CLI 向け 追加アート 19 ファイル制作ハンドオフ指示書（18 継承遺物＋追加アニメ髪型 16 種＋ストーリーテラー「リラ」完全新規）

この文書は **RimWorld 1.7 MOD『継承圏（Inheritance Sphere）』**（`C:\Inheritance`）の仕上げアート追加パック（全 19 ファイル）を、別フォルダのみへ安全に生成・保存するための完全仕様書です。

> **並列実行の安全ルール（厳守）**：
> - 書き込み先は `C:\Inheritance\Art\HeirloomSheets\`、`C:\Inheritance\Art\HairSheetsExtra\`、`C:\Inheritance\Art\StorytellerSheets\` の **3 新規フォルダのみ**。
> - 既存の `ThingsSheets` / `WornApparelSheets` / `HairSheets` / `SwarmSheets` / `work\s12cs` は一切変更しないこと。
> - 今回は **全 19 ファイルの画像生成と保存のみ** を行い、ステージングやビルドスクリプトは実行せずに完了報告すること。

---

## 0. 共通画風リファレンス（必ず事前参照すること）

- 既存アニメ髪型見本：`C:\Inheritance\Art\HairSheets\S1.png`、`E1.png`、`N1.png`
- 既存 6 種族アニメ頭部見本：`C:\Inheritance\Art\Processed\Textures\Inheritance\Species\starmound\Head\Female_AverageNormal_south.png`
- 既存還元群ディテール見本：`C:\Inheritance\Art\SwarmSheets\Swarm_South_A.jpg`

---

## 1. パート 1：18 種の《継承遺物（家宝）》専用アイコン（5 シート）

**保存先フォルダ**：`C:\Inheritance\Art\HeirloomSheets\`
**共通仕様**：1024×1024 正方形、2×2 グリッド、100% 純白背景 `#FFFFFF`、くっきり均一な濃スレート主線 `#1F2730`、2 段階セル塗り＋宝石/金属ハイライト、枠線・区切り線・文字・床影禁止、各マスに十分な白余白。

### 1-1. `C:\Inheritance\Art\HeirloomSheets\Heirloom_01.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld treasured family heirloom relic item icons on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Ornate anime-influenced 2D game artifact icons matching Swarm_South_A.jpg detail level; crisp uniform dark charcoal-slate outline (#1F2730), luminous 2-step cel-shading, fine engraved metalwork and soft gem glow.
STRICT NEGATIVES: NO floor cast shadows, NO pedestals, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Starmound Stele Shard): Hand-sized polished dark-basalt ancestral stele fragment inlaid with glowing golden star-map veins and wrapped with a braided gold cord.
- Top-Right (Starmound Vigil Lamp): Delicate antique dark-stone and gilded brass hanging vigil lantern enclosing a warm glowing amber crystal flame.
- Bottom-Left (Starmound Council Seal): Heavy octagonal carved dark-basalt and gold heraldic signet stamp engraved with a starburst archive crest.
- Bottom-Right (Irontree Seed Vessel): Sculpted teardrop-shaped dark-ironwood reliquary capsule with clear glass window showcasing a glowing emerald-jade ancestral seed sprout inside.
```

### 1-2. `C:\Inheritance\Art\HeirloomSheets\Heirloom_02.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld treasured family heirloom relic item icons on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Ornate anime-influenced 2D game artifact icons, crisp dark charcoal-slate outline (#1F2730), rich 2-step cel-shading.
STRICT NEGATIVES: NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Irontree Root Token): Carved intertwined dark-ironwood medallion ring sprouted with two vibrant green leaves and subtle jade-white mycelium inlay.
- Top-Right (Irontree Rootwood Cup): Ceremonial hand-carved living-bark wooden chalice banded in leaf-motif bronze with warm amber sap sheen inside.
- Bottom-Left (Forge Smith Hammer): Masterwork heirloom blackened-steel and polished copper forging hammer with glowing ember-rune inlays on the head and braided leather grip.
- Bottom-Right (Forge Hearth Tongs): Ornate articulated forged-iron and brass ceremonial hearth tongs accented with tiny copper rivets and warm metallic sheen.
```

### 1-3. `C:\Inheritance\Art\HeirloomSheets\Heirloom_03.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld treasured family heirloom relic item icons on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Ornate anime-influenced 2D game artifact icons, crisp dark charcoal-slate outline (#1F2730), rich 2-step cel-shading.
STRICT NEGATIVES: NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Forge Smith Gauge): Precision brass-and-dark-steel master craftsman's caliper and vernier gauge etched with tiny measurement ticks and copper dial.
- Top-Right (Whitecrown Crown Brooch): Regal frost-silver circular mantle brooch shaped like twin curved ivory horns cradling a faceted deep-crimson gemstone.
- Bottom-Left (Whitecrown House Signet): Heavy silver noble signet ring topped with a carved crimson-and-white snow-crest seal.
- Bottom-Right (Whitecrown Ceremonial Ribbon): Folded luxurious deep-crimson silk sash embroidered with snow-white fur trim and gleaming silver honor tassels.
```

### 1-4. `C:\Inheritance\Art\HeirloomSheets\Heirloom_04.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld treasured family heirloom relic item icons on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Ornate anime-influenced 2D game artifact icons, crisp dark charcoal-slate outline (#1F2730), rich 2-step cel-shading.
STRICT NEGATIVES: NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Tidering Sailor Knot): Intricate ceremonial sea-teal and pearl-white woven maritime knot charm threaded with a polished coral-orange bead.
- Top-Right (Tidering Shell Keepsake): Iridescent spiral pearl-white nautilus shell heirloom mounted in delicate sea-teal filigree and gleaming turquoise mother-of-pearl sheen.
- Bottom-Left (Tidering Tide Weight): Sculpted brass-and-teal plumb bob tide-measuring weight engraved with wave rings and attached to a short coiled cord.
- Bottom-Right (Skymark Survey Lens): Handheld brass collapsible spyglass / monocle survey lens gleaming with multi-coated cyan optical glass and leather case loop.
```

### 1-5. `C:\Inheritance\Art\HeirloomSheets\Heirloom_05.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld treasured family heirloom relic item icons on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STYLE: Ornate anime-influenced 2D game artifact icons, crisp dark charcoal-slate outline (#1F2730), rich 2-step cel-shading.
STRICT NEGATIVES: NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS:
- Top-Left (Skymark Wayfinder Compass): Gleaming open brass aviation pocket compass with luminous cyan-and-gold star needle dial and lightweight alloy hinge.
- Top-Right (Skymark Horizon Marker): Precision brass-and-ivory highland astrolabe / horizon inclinometer ring with fine degree ticks and golden triangle sight.
- Bottom-Left (Bonus Sphere Star Compass): Decorative golden six-pointed Inheritance Sphere emblem charm (reserve icon).
- Bottom-Right (Bonus Sphere Record Scroll): Rolled ivory archival chronicle scroll tied with a slate-blue ribbon and gold seal (reserve icon).
```

---

## 2. パート 2：追加アニメ髪型 第 2 弾 16 種 × 3 方向（12 シート：`H17`〜`H32`）

**保存先フォルダ**：`C:\Inheritance\Art\HairSheetsExtra\`

### 共通ルール（`HairSheets\S1..N4` と完全一致させること！）
- 1024×1024 正方形、2×2 グリッド、100% 純白背景 `#FFFFFF`、広い余白。
- **顔・目・鼻・口・耳・肌・首・肩・体・マネキン頭部は絶対に描かない**（`S5..S8` と `E5..E8` は顔が収まる位置を純白の空き空間にする）。
- ニュートラル明銀灰セル塗り（`#DCE0E6` ベース／影 `#9099A8`／天使の輪ハイライト `#FFFFFF`）＋均一な濃スレート主線 `#1F2730`。

### 2-1. 正面・南向き（`S5.png`〜`S8.png`）

#### `C:\Inheritance\Art\HairSheetsExtra\S5.png`（South: H17–H20）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld HAIR-ONLY WIG sprites in FRONT-FACING SOUTH view on a 100% pure flat solid white background (#FFFFFF) with generous margins.
STYLE: Match C:\Inheritance\Art\HairSheets\S1.png identically. Neutral light silver-gray cel-shading (#DCE0E6 base, #9099A8 shadow, #FFFFFF glossy anime highlight band), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO nose, NO mouth, NO ears, NO skin, NO neck, NO shoulders, NO body, NO mannequin, NO grid lines, NO text, NO shadows; leave an empty white oval where the face sits.
QUADRANTS (FRONT / SOUTH):
- Top-Left (H17 Starmound SideBraid Female): Graceful long anime hair swept into a thick braided plait draping down over the left shoulder with soft diagonal bangs.
- Top-Right (H18 Starmound SweptBack Male): Dignified archivist medium-short hair brushed smoothly back off the forehead with a couple of neat loose temple strands.
- Bottom-Left (H19 Irontree HimeWave Female): Enchanting forest-keeper long gently wavy anime hair with classic straight blunt cheek-length hime side locks and full wispy bangs.
- Bottom-Right (H20 Irontree SoftMash Male): Gentle natural layered mushroom-cut short anime hair with rounded fluffy bangs and clean tapered nape.
```

#### `C:\Inheritance\Art\HairSheetsExtra\S6.png`（South: H21–H24）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld HAIR-ONLY WIG sprites in FRONT-FACING SOUTH view on a 100% pure flat solid white background (#FFFFFF) with generous margins.
STYLE: Match HairSheets\S1.png identically. Neutral silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO ears, NO skin, NO neck, NO mannequin, NO grid lines, NO text, NO shadows; empty white face gap.
QUADRANTS (FRONT / SOUTH):
- Top-Left (H21 Forge SidePony Female): Spirited artisan side ponytail tied high on the right side draping forward-downward, with lively slanted bangs.
- Top-Right (H22 Forge UndercutCrop Male): Sharp practical foundry-worker short cropped hair with crisp shaved undercut sides and textured forward fringe.
- Bottom-Left (H23 Whitecrown NobleChignon Female): Regal palace chignon bun tucked neatly at the back crown with graceful long curling face-framing tendrils (leave upper temple sides open for horns).
- Bottom-Right (H24 Whitecrown NobleSweep Male): Aristocratic long layered anime hair with dramatic swept fringe angling gracefully across one brow and sleek shoulder-length back locks.
```

#### `C:\Inheritance\Art\HairSheetsExtra\S7.png`（South: H25–H28）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld HAIR-ONLY WIG sprites in FRONT-FACING SOUTH view on a 100% pure flat solid white background (#FFFFFF) with generous margins.
STYLE: Match HairSheets\S1.png identically. Neutral silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO ears, NO skin, NO neck, NO mannequin, NO grid lines, NO text, NO shadows; empty white face gap.
QUADRANTS (FRONT / SOUTH):
- Top-Left (H25 Tidering TwinBuns Female): Playful harbor-city twin round buns sitting symmetrically high on both sides with airy parted bangs and short stray side wisps.
- Top-Right (H26 Tidering TideWave Male): Breezy coastal wavy short anime hair with tousled ocean-wave curls swept softly across the forehead.
- Bottom-Left (H27 Skymark AsymBob Female): Sharp aerodynamic asymmetric short bob longer on one side and chin-cut sleek on the other, with crisp angled bangs.
- Bottom-Right (H28 Skymark WindKnot Male): Cool highland scout half-up short hair with a small topknot peeking at the crown and sharp spiky bangs.
```

#### `C:\Inheritance\Art\HairSheetsExtra\S8.png`（South: H29–H32）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld HAIR-ONLY WIG sprites in FRONT-FACING SOUTH view on a 100% pure flat solid white background (#FFFFFF) with generous margins.
STYLE: Match HairSheets\S1.png identically. Neutral silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO ears, NO skin, NO neck, NO mannequin, NO grid lines, NO text, NO shadows; empty white face gap.
QUADRANTS (FRONT / SOUTH):
- Top-Left (H29 Sphere LongRinglets Female): Grand ceremonial long hair styled into twin spiraled drill-ringlet curls framing the face opening with neat straight bangs.
- Top-Right (H30 Sphere CenterBob Unisex): Calm scholarly classic rounded chin-length bob with a clean center part and smooth curved silhouette.
- Bottom-Left (H31 Sphere ElderLong Male): Dignified master-craftsman straight shoulder-to-chest length hair worn loose and parted cleanly off the brow.
- Bottom-Right (H32 Sphere AhogeShort Unisex): Cheerful tousled anime short hair crowned with a cute prominent curved cowlick ahoge strand sticking up at the top.
```

### 2-2. 右向き側面・東向き（`E5.png`〜`E8.png`）

#### `C:\Inheritance\Art\HairSheetsExtra\E5.png`（East Right Profile: H17–H20）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld HAIR-ONLY WIG sprites in RIGHT-FACING EAST SIDE PROFILE (bangs on RIGHT, back on LEFT) on a 100% pure flat solid white background (#FFFFFF) with generous margins.
STYLE: Match S5.png & HairSheets\E1.png identically. Neutral silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO ears, NO skin, NO neck, NO mannequin, NO grid lines, NO text, NO shadows.
QUADRANTS (RIGHT-FACING EAST):
- Top-Left (H17 SideBraid east): Long smooth hair gathered into a thick braided plait hanging gracefully down the front-side/left, soft diagonal bangs on right.
- Top-Right (H18 SweptBack east): Medium-short hair brushed cleanly backward to the left with tidy tapered nape and one loose front temple lock on right.
- Bottom-Left (H19 HimeWave east): Long wavy hair flowing down the left with distinct blunt straight hime cheek lock in front-center and wispy bangs on right.
- Bottom-Right (H20 SoftMash east): Rounded layered fluffy mushroom-cut short hair in right-facing profile.
```

#### `C:\Inheritance\Art\HairSheetsExtra\E6.png`（East Right Profile: H21–H24）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld HAIR-ONLY WIG sprites in RIGHT-FACING EAST SIDE PROFILE (bangs on RIGHT, back on LEFT) on a 100% pure flat solid white background (#FFFFFF) with generous margins.
STYLE: Match S6.png & HairSheets\E1.png identically. Neutral silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO ears, NO skin, NO neck, NO mannequin, NO grid lines, NO text, NO shadows.
QUADRANTS (RIGHT-FACING EAST):
- Top-Left (H21 SidePony east): High side ponytail tied near the upper back-side flowing lively downward-left, spirited bangs on right.
- Top-Right (H22 UndercutCrop east): Clean short cropped hair with sharp tapered undercut back-left and textured forward bangs on right.
- Bottom-Left (H23 NobleChignon east): Elegant low-to-mid chignon bun coiled neatly at the back-left with curling front tendril on right.
- Bottom-Right (H24 NobleSweep east): Aristocratic long layered anime hair sweeping dramatically forward on right and flowing down shoulder-length at left.
```

#### `C:\Inheritance\Art\HairSheetsExtra\E7.png`（East Right Profile: H25–H28）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld HAIR-ONLY WIG sprites in RIGHT-FACING EAST SIDE PROFILE (bangs on RIGHT, back on LEFT) on a 100% pure flat solid white background (#FFFFFF) with generous margins.
STYLE: Match S7.png & HairSheets\E1.png identically. Neutral silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO ears, NO skin, NO neck, NO mannequin, NO grid lines, NO text, NO shadows.
QUADRANTS (RIGHT-FACING EAST):
- Top-Left (H25 TwinBuns east): Playful round high hair bun visible on the upper side-back with tidy nape and airy bangs on right.
- Top-Right (H26 TideWave east): Tousled wavy short coastal anime hair curving softly backward to the left and feathered bangs on right.
- Bottom-Left (H27 AsymBob east): Sharp asymmetric sleek short bob angled forward toward the chin on right and crisp nape on left.
- Bottom-Right (H28 WindKnot east): Cool scout short hair with a small high topknot tied at the upper back-crown and sharp bangs on right.
```

#### `C:\Inheritance\Art\HairSheetsExtra\E8.png`（East Right Profile: H29–H32）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld HAIR-ONLY WIG sprites in RIGHT-FACING EAST SIDE PROFILE (bangs on RIGHT, back on LEFT) on a 100% pure flat solid white background (#FFFFFF) with generous margins.
STYLE: Match S8.png & HairSheets\E1.png identically. Neutral silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO ears, NO skin, NO neck, NO mannequin, NO grid lines, NO text, NO shadows.
QUADRANTS (RIGHT-FACING EAST):
- Top-Left (H29 LongRinglets east): Ceremonial long spiraled drill-ringlet curls cascading down the left/side with neat bangs on right.
- Top-Right (H30 CenterBob east): Smooth rounded classic chin-length bob curving cleanly in side profile.
- Bottom-Left (H31 ElderLong east): Dignified straight long hair flowing cleanly down the back-left with parted front sweep on right.
- Bottom-Right (H32 AhogeShort east): Lively tousled short anime hair topped with a prominent curved ahoge strand sticking up from the crown.
```

### 2-3. 背面・北向き（`N5.png`〜`N8.png`）

#### `C:\Inheritance\Art\HairSheetsExtra\N5.png`（North Back View: H17–H20）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld HAIR-ONLY WIG sprites in BACK-FACING NORTH VIEW on a 100% pure flat solid white background (#FFFFFF) with generous margins.
STYLE: Match S5.png & HairSheets\N1.png identically. Neutral silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO ears, NO skin, NO neck, NO shoulders, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS (BACK / NORTH):
- Top-Left (H17 SideBraid north): Long smooth hair swept cleanly into a thick side braid draping off to the left side from behind.
- Top-Right (H18 SweptBack north): Smooth brushed-back medium-short hair seen from behind with neat tapered nape.
- Bottom-Left (H19 HimeWave north): Full flowing gently wavy long forest hair curtain seen from behind.
- Bottom-Right (H20 SoftMash north): Soft rounded layered mushroom-cut short hair seen from behind.
```

#### `C:\Inheritance\Art\HairSheetsExtra\N6.png`（North Back View: H21–H24）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld HAIR-ONLY WIG sprites in BACK-FACING NORTH VIEW on a 100% pure flat solid white background (#FFFFFF) with generous margins.
STYLE: Match S6.png & HairSheets\N1.png identically. Neutral silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO ears, NO skin, NO neck, NO shoulders, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS (BACK / NORTH):
- Top-Left (H21 SidePony north): Spirited asymmetric side ponytail tied high on the right back side draping down-right.
- Top-Right (H22 UndercutCrop north): Crisp short cropped hair with neat shaved undercut lower nape seen from behind.
- Bottom-Left (H23 NobleChignon north): Regal coiled chignon bun centered cleanly at the back of the head.
- Bottom-Right (H24 NobleSweep north): Sleek shoulder-length layered aristocratic hair seen from behind.
```

#### `C:\Inheritance\Art\HairSheetsExtra\N7.png`（North Back View: H25–H28）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld HAIR-ONLY WIG sprites in BACK-FACING NORTH VIEW on a 100% pure flat solid white background (#FFFFFF) with generous margins.
STYLE: Match S7.png & HairSheets\N1.png identically. Neutral silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO ears, NO skin, NO neck, NO shoulders, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS (BACK / NORTH):
- Top-Left (H25 TwinBuns north): Playful symmetrical twin round buns high on left and right sides with clean bobbed back nape.
- Top-Right (H26 TideWave north): Tousled wavy short coastal hair seen from behind.
- Bottom-Left (H27 AsymBob north): Sleek asymmetric short bob slightly longer on one side seen from behind.
- Bottom-Right (H28 WindKnot north): Short scout hair gathered into a small crisp topknot at the upper crown seen from behind.
```

#### `C:\Inheritance\Art\HairSheetsExtra\N8.png`（North Back View: H29–H32）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated 2D anime RimWorld HAIR-ONLY WIG sprites in BACK-FACING NORTH VIEW on a 100% pure flat solid white background (#FFFFFF) with generous margins.
STYLE: Match S8.png & HairSheets\N1.png identically. Neutral silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO ears, NO skin, NO neck, NO shoulders, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS (BACK / NORTH):
- Top-Left (H29 LongRinglets north): Grand twin spiraled drill-ringlet curls cascading symmetrically down the back.
- Top-Right (H30 CenterBob north): Classic smooth rounded chin-length bob seen from behind.
- Bottom-Left (H31 ElderLong north): Dignified straight loose long hair curtain seen from behind.
- Bottom-Right (H32 AhogeShort north): Lively tousled short hair crowned with a prominent curved ahoge strand sticking up from the top.
```

---

## 3. パート 3：ストーリーテラー「リラ・継ぎ手（Lira the Heir）」完全新規オリジナル立ち絵＆アイコン（2 ファイル）

**保存先フォルダ**：`C:\Inheritance\Art\StorytellerSheets\`

> **重要**：以前の `LiraLarge.png` は空標（Skymark）種族の横顔コンセプト画の流用だったため、今回は **リラ専用の完全オリジナルキャラクター** として新規に描き起こします（どの 1 国にも偏らない「6 国家の記憶を継ぐ旅の記録官」）。

### 3-1. `C:\Inheritance\Art\StorytellerSheets\Lira_Portrait.png`（RimWorld ストーリーテラー選択画面の大型立ち絵：`LiraLarge` 用）
```text
Generate a high-resolution vertical anime character illustration (1024x1280 or 1024x1024) of "Lira the Heir" (Lira the Chronicler), an original RimWorld Storyteller character, waist-up / thighs-up three-quarter standing pose on a 100% PURE FLAT SOLID WHITE BACKGROUND (#FFFFFF) with clean margins around the head and shoulders so she can be cleanly extracted to transparent PNG.
CHARACTER DESIGN (100% original — NOT an elf, NOT wearing Skymark goggles, normal human ears):
- Gentle, wise young woman in her early 20s with a warm, serene, slightly nostalgic smile and luminous warm amber-gold eyes.
- Soft silver-flaxen / pale champagne-blonde medium-long hair with delicate side-swept bangs, one side tucked gently behind her ear with a small golden starlight hairpin.
- Attire: Refined traveler-archivist coat and shoulder cape in deep midnight-slate navy (#263242) and warm ivory-cream (#EFECE4) with subtle antique gold trim. Along her collar/sash hang six tiny jeweled bookmark charms representing the Six Nations (cobalt blue, forest green, ember orange, snow white, sea teal, and sky violet).
- Props & Pose: Cradling a thick leather-bound "Sphere Chronicle" tome inlaid with a golden star compass against one arm, while her other hand gently holds an antique brass fountain pen or small glowing starlight pocket lantern.
STYLE: Polished modern Japanese anime key-visual / RimWorld Storyteller portrait style — clean crisp lineart, rich soft cel-shading with warm rim lighting, expressive face, zero clutter.
STRICT NEGATIVES: NO background scenery, NO floor shadow, NO frame, NO circle border, NO text, NO watermark, NO pointy elf ears, NO aviator goggles.
```

### 3-2. `C:\Inheritance\Art\StorytellerSheets\Lira_Icon.png`（RimWorld ストーリーテラー一覧の顔アイコン：`LiraTiny` 用）
```text
Generate a 1024x1024 square high-detail anime bust/headshot portrait icon of the EXACT SAME character "Lira the Heir" as Lira_Portrait.png — facing 3/4 forward with a warm serene smile, luminous amber-gold eyes, silver-flaxen medium-long hair with a small golden starlight hairpin, wearing the deep midnight-slate navy and ivory archivist collar with tiny six-color charm clasp — framed cleanly inside a soft dark-slate starlit circular/square portrait backdrop (#1E2733 with subtle warm gold rim glow) so it reads crisply when scaled down to 128x128px in RimWorld's Storyteller selection list.
STRICT NEGATIVES: NO text, NO letters, NO watermark, NO pointy elf ears, NO aviator goggles.
```
