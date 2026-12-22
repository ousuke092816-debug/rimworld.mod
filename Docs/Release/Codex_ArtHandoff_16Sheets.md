# Codex CLI 向け 最終アート残り 16 シート制作・投入ハンドオフ指示書

この文書は **RimWorld 1.7 MOD『継承圏（Inheritance Sphere）』**（作業ディレクトリ：`C:\Inheritance`）の最終アート残り **16 シート** を生成・配置・自動配線・検証するための完全仕様書です。

---

## 0. 必須ルール・前提（厳守）

- **対象**：Steam RimWorld `1.7.5041 rev1065`（Royalty / Ideology / Biotech / Odyssey、**Anomaly 完全除外**）。
- **既存ファイルの上書き禁止**：`Swarm_South_A.jpg` / `Swarm_South_B.jpg` や `Art/Processed/Textures/Inheritance/Species/` はすでに完成・実機目視済みのため変更しないこと。
- **全 16 シートの共通画像仕様**：
  - サイズ：**1024×1024 正方形**（`.png` または `.jpg`）
  - 構成：**2×2 グリッド（左上＝1、右上＝2、左下＝3、右下＝4）**
  - 背景：**100% 純白フラット `#FFFFFF`**（床影・グラデーション・枠線・区切り線・文字・番号・ラベルは一切禁止）
  - 余白：各 512×512 区画の端や中央分割線に絵が触れないよう、四方に十分な白余白を取ること。
  - **画風リファレンス（必ず事前参照すること）**：
    - 還元群の統一画風見本：`C:\Inheritance\Art\SwarmSheets\Swarm_South_A.jpg`、`C:\Inheritance\Art\SwarmSheets\Swarm_South_B.jpg`
    - 6 種族アニメ頭部見本（線幅・頭身合わせ）：`C:\Inheritance\Art\Processed\Textures\Inheritance\Species\starmound\Head\Female_AverageNormal_south.png`、`irontree/Head/Female_AverageNormal_south.png`、`whitecrown/Head/Female_AverageNormal_south.png`
    - 既存頭部の実測寸法：256×256 キャンバス上で顔楕円 `x=68..187, y=68..187`（中心 `128,128`）、目 `y=128..155`、頭頂 `y=68`、主線は太く均一な濃スレート `#1F2730`。

---

## 1. パート A：《還元群》東向き・北向き 4 シート

**保存先フォルダ**：`C:\Inheritance\Art\SwarmSheets\`

### A-1. `C:\Inheritance\Art\SwarmSheets\Swarm_East_C.png`（東向き右プロフィール：4 体）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D top-down 3/4 RimWorld game sprites in SIDE PROFILE FACING RIGHT (EAST) on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins around each quadrant.
STYLE: Match Swarm_South_A.jpg / Swarm_South_B.jpg ("Reduction Swarm" ancient terraforming bio-mineral organisms). Translucent pearl-ivory bio-membranes (#F2EFE6 / #DFDCD0), layered slate-blue mineral carapace plates (#5B6F82 / #3D4E5E), subtle pale cyan nutrient veins (#7FE3E0). Crisp 2D anime game sprite, thick uniform dark charcoal-slate outline (#1F2730), clean cel-shading.
STRICT NEGATIVES: NO horror, NO gore, NO blood, NO spider/beetle insect legs, NO metal robot parts, NO floor cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS (all 4 facing RIGHT / EAST):
- Top-Left (Glider east): Small sleek scout facing RIGHT; pointed slate-blue mineral prow on the right, swept-back translucent pearl-ivory membrane wings extending left, faint cyan flank vein.
- Top-Right (Ingestor east): Medium recycler facing RIGHT; front-right radial mineral grinding petals, bloated translucent ivory fluid sac abdomen behind on the left with cyan veins, layered slate-blue dorsal plates.
- Bottom-Left (MembraneShield east): Medium-large defender facing RIGHT; tall curved multi-layered pearl-white membrane shield held upright on the right front, braced by arched slate-blue mineral ribs from compact rear body on the left.
- Bottom-Right (PressureSpitter east): Medium artillery facing RIGHT; bulbous pressurized pearlescent dorsal sac glowing cyan on upper back (left), feeding a thick slate-blue calcified nozzle pointing RIGHT.
```

### A-2. `C:\Inheritance\Art\SwarmSheets\Swarm_East_D.png`（東向き右プロフィール：4 体）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D top-down 3/4 RimWorld game sprites in SIDE PROFILE FACING RIGHT (EAST) on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins around each quadrant.
STYLE: Match Swarm_South_A.jpg / Swarm_South_B.jpg ("Reduction Swarm" bio-mineral organisms). Pearl-ivory bio-membranes (#F2EFE6), layered slate-blue mineral plates (#5B6F82 / #3D4E5E), subtle pale cyan veins (#7FE3E0), thick dark charcoal-slate outline (#1F2730), clean cel-shading.
STRICT NEGATIVES: NO horror, NO gore, NO insect legs, NO metal robots, NO cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS (all 4 facing RIGHT / EAST):
- Top-Left (HardenedShell east): Large heavy siege-breaker facing RIGHT; blunt hexagonal slate-blue layered mineral ram prow on the right, overlapping armored carapace sloping back left with cyan-glowing ivory seams.
- Top-Right (Carrier east): Medium-large logistics organism facing RIGHT; elongated pearlescent body carrying four chained translucent ivory nutrient tanks along its back in slate-blue mineral cradles linked by cyan tubes.
- Bottom-Left (NodeCommander east): Large boss command organism facing RIGHT; tall crown of slate-blue resonant mineral crystals above a luminous cyan-ivory core orb, draped translucent pearl membrane fins trailing left.
- Bottom-Right (GreatReductionBed east): Massive organic hive structure in slightly angled 3/4 side-top view; circular spreading calcified ivory membrane base with radial mineral intake vents, cyan ducts, and central domed slate-blue/ivory mother structure.
```

### A-3. `C:\Inheritance\Art\SwarmSheets\Swarm_North_E.png`（北向き背面：4 体）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D top-down 3/4 RimWorld game sprites seen FROM BEHIND (FACING NORTH / UPWARD) on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins around each quadrant.
STYLE: Match Swarm_South_A.jpg / Swarm_South_B.jpg ("Reduction Swarm" bio-mineral organisms). Pearl-ivory bio-membranes (#F2EFE6), layered slate-blue mineral plates (#5B6F82 / #3D4E5E), subtle pale cyan veins (#7FE3E0), thick dark charcoal-slate outline (#1F2730), clean cel-shading.
STRICT NEGATIVES: NO horror, NO gore, NO insect legs, NO metal robots, NO cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS (all 4 seen from BEHIND / facing UP):
- Top-Left (Glider north): Small sleek scout from behind facing UP; swept-back pearl-ivory membrane wings, tapered slate-blue dorsal ridge and tail fin, faint cyan veins.
- Top-Right (Ingestor north): Medium recycler from behind facing UP; plump translucent ivory nutrient sac filling the rear with branching cyan veins, slate-blue shoulder plates toward top.
- Bottom-Left (MembraneShield north): Medium-large defender from behind facing UP; rear side of wide arched slate-blue mineral brace frame holding the wide curved pearl-white membrane shield along the top edge, compact core behind.
- Bottom-Right (PressureSpitter north): Medium artillery from behind facing UP; large bulbous pearlescent pressurized dorsal sac glowing cyan in rear foreground, tip of slate-blue nozzle peeking forward at top.
```

### A-4. `C:\Inheritance\Art\SwarmSheets\Swarm_North_F.png`（北向き背面：4 体）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D top-down 3/4 RimWorld game sprites seen FROM BEHIND (FACING NORTH / UPWARD) on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins around each quadrant.
STYLE: Match Swarm_South_A.jpg / Swarm_South_B.jpg ("Reduction Swarm" bio-mineral organisms). Pearl-ivory bio-membranes (#F2EFE6), layered slate-blue mineral plates (#5B6F82 / #3D4E5E), subtle pale cyan veins (#7FE3E0), thick dark charcoal-slate outline (#1F2730), clean cel-shading.
STRICT NEGATIVES: NO horror, NO gore, NO insect legs, NO metal robots, NO cast shadows, NO grid lines, NO borders, NO text, NO labels.
QUADRANTS (all 4 seen from BEHIND / facing UP):
- Top-Left (HardenedShell north): Large heavy siege-breaker from behind facing UP; broad layered slate-blue mineral back shell plates with recessed cyan-glowing ivory vents along the rear seams.
- Top-Right (Carrier north): Medium-large logistics organism from behind facing UP; symmetrical rear view of paired translucent ivory nutrient tanks nestled in slate-blue cradles with pale cyan conduits.
- Bottom-Left (NodeCommander north): Large boss command organism from behind facing UP; tall fan-like crown of slate-blue resonant mineral crystals framing a glowing cyan core from behind, translucent pearl membrane trails draped below.
- Bottom-Right (GreatReductionBed north): Massive organic hive structure from behind/top-down 3/4 view; circular calcified ivory-white membrane base with radial mineral ducts and central domed slate-blue mother nest with soft cyan glow.
```

---

## 2. パート B：6 種族専用アニメ髪型 16 種 × 3 方向（12 シート）

**保存先フォルダ**：`C:\Inheritance\Art\HairSheets\`

### 髪型全 12 シート共通ルール（超重要！）
- RimWorld の `HairDef` は「**髪パーツ単体（カツラ状）**」を顔スプライトの上に重ねて描画します。
- **顔・目・鼻・口・耳・肌・首・肩・体・マネキン頭部は絶対に描かないこと**（正面 `S1..S4` と横向き `E1..E4` は顔が収まる中央下部を純白の空き空間にする）。
- RimWorld の髪色 RGB 乗算着色に対応するため、**ニュートラルな明銀灰グレースケール調セル塗り（ベース `#DCE0E6`・影 `#9099A8`・アニメ天使の輪ハイライト `#FFFFFF`）＋くっきり均一な太め濃スレート主線 `#1F2730`** で統一すること。

### B-1. 正面・南向き（`S1.png`〜`S4.png`）

#### `C:\Inheritance\Art\HairSheets\S1.png`（South: H01–H04）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D anime RimWorld game HAIR-ONLY WIG sprites in FRONT-FACING SOUTH view on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins.
STYLE: Clean 2D anime cel-shaded hair-only wigs matching chibi RimWorld anime heads. Neutral light silver-gray grayscale cel-shading (#DCE0E6 base, #9099A8 crisp shadow, #FFFFFF glossy anime highlight band) so the game engine can tint hair colors cleanly, with crisp uniform thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO nose, NO mouth, NO ears, NO skin, NO neck, NO shoulders, NO body, NO mannequin head, NO grid lines, NO borders, NO text, NO shadows; leave an empty pure white oval gap where the face sits beneath the bangs.
QUADRANTS (FRONT / SOUTH view):
- Top-Left (H01 Starmound Female): Serene archivist long straight waist-length anime hair with parted wispy bangs and a slender side braid by each temple.
- Top-Right (H02 Starmound Male): Neat scholarly short anime hair with slightly long parted bangs framing the forehead cleanly and tidy tapered sides.
- Bottom-Left (H03 Irontree Female): Lush wavy forest-keeper anime hair with soft flowing locks and a high braided top bun sitting cleanly at the crown.
- Bottom-Right (H04 Irontree Male): Wild windswept medium wolf-cut anime hair with layered jagged bangs and fluffy shoulder-grazing back strands.
```

#### `C:\Inheritance\Art\HairSheets\S2.png`（South: H05–H08）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D anime RimWorld game HAIR-ONLY WIG sprites in FRONT-FACING SOUTH view on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins.
STYLE: Neutral light silver-gray cel-shading (#DCE0E6 base, #9099A8 shadow, #FFFFFF glossy anime highlight band), thick uniform dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO nose, NO mouth, NO ears, NO skin, NO neck, NO shoulders, NO body, NO mannequin head, NO grid lines, NO borders, NO text, NO shadows; empty white face opening beneath bangs.
QUADRANTS (FRONT / SOUTH view):
- Top-Left (H05 Forge Female): Energetic artisan high ponytail anime hair peeking up from behind the crown, lively slightly spiky bangs and tidy side locks.
- Top-Right (H06 Forge Male): Sharp resolute short spiky anime hair with clean tapered undercut sides and bold swept-up front tufts.
- Bottom-Left (H07 Whitecrown Female): Elegant noble half-up anime hair with graceful side sweeps and soft inward-curling shoulder-length ends (leave crown sides open slightly for horns).
- Bottom-Right (H08 Whitecrown Male): Refined diplomat medium anime hair with a neat center part, smooth curved bangs, and graceful chin-length framing strands.
```

#### `C:\Inheritance\Art\HairSheets\S3.png`（South: H09–H12）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D anime RimWorld game HAIR-ONLY WIG sprites in FRONT-FACING SOUTH view on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins.
STYLE: Neutral light silver-gray cel-shading (#DCE0E6 base, #9099A8 shadow, #FFFFFF glossy anime highlight band), thick uniform dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO nose, NO mouth, NO ears, NO skin, NO neck, NO shoulders, NO body, NO mannequin head, NO grid lines, NO borders, NO text, NO shadows; empty white face opening beneath bangs.
QUADRANTS (FRONT / SOUTH view):
- Top-Left (H09 Tidering Female): Breezy navigator flipped-out anime bob with airy bangs and a small tied side-tuft on one side.
- Top-Right (H10 Tidering Male): Fresh sea-breeze layered short anime hair with light feathered bangs swept slightly to the side.
- Bottom-Left (H11 Skymark Female): Cheerful sky-watcher twin tails / low twin side-up anime hair with light fluttery ends and delicate straight bangs.
- Bottom-Right (H12 Skymark Male): Sleek asymmetric streamlined short anime hair with longer swept diagonal fringe on one side and crisp short opposite side.
```

#### `C:\Inheritance\Art\HairSheets\S4.png`（South: H13–H16）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D anime RimWorld game HAIR-ONLY WIG sprites in FRONT-FACING SOUTH view on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins.
STYLE: Neutral light silver-gray cel-shading (#DCE0E6 base, #9099A8 shadow, #FFFFFF glossy anime highlight band), thick uniform dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO nose, NO mouth, NO ears, NO skin, NO neck, NO shoulders, NO body, NO mannequin head, NO grid lines, NO borders, NO text, NO shadows; empty white face opening beneath bangs.
QUADRANTS (FRONT / SOUTH view):
- Top-Left (H13 Sphere BraidCrown): Ceremonial woven braid-crown anime hair circling the head with soft framing strands.
- Top-Right (H14 Sphere ShortBob): Clean unisex classic straight short bob anime hair with even gentle bangs.
- Bottom-Left (H15 Sphere LongTied): Dignified long anime hair pulled neatly back into a low tied tail visible at the nape, with parted bangs.
- Bottom-Right (H16 Sphere FluffyCurls): Soft fluffy curly unisex medium anime hair with bouncy rounded ringlets framing the face opening.
```

### B-2. 右向き側面・東向き（`E1.png`〜`E4.png`）

#### `C:\Inheritance\Art\HairSheets\E1.png`（East Right Profile: H01–H04）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D anime RimWorld game HAIR-ONLY WIG sprites in RIGHT-FACING EAST SIDE PROFILE on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins.
STYLE: Match S1.png exactly. Neutral light silver-gray cel-shading (#DCE0E6 base, #9099A8 shadow, #FFFFFF glossy anime highlight band), thick uniform dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO nose, NO mouth, NO ears, NO skin, NO neck, NO shoulders, NO body, NO mannequin head, NO grid lines, NO borders, NO text, NO shadows; leave clean open white cutout on the right side for the face profile.
QUADRANTS (RIGHT-FACING EAST profile — bangs on RIGHT, back of hair on LEFT):
- Top-Left (H01 Starmound Female east): Long straight anime hair flowing down the left/back, wispy bangs on right, slender temple braid visible.
- Top-Right (H02 Starmound Male east): Scholarly short anime hair with longer forehead bangs on right and neatly tapered nape on left.
- Bottom-Left (H03 Irontree Female east): Lush wavy anime hair with high braided top bun clearly visible on upper back-crown and flowing back waves.
- Bottom-Right (H04 Irontree Male east): Wild windswept medium wolf-cut anime hair with layered jagged bangs on right and shaggy mullet-like back locks on left.
```

#### `C:\Inheritance\Art\HairSheets\E2.png`（East Right Profile: H05–H08）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D anime RimWorld game HAIR-ONLY WIG sprites in RIGHT-FACING EAST SIDE PROFILE on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins.
STYLE: Match S2.png exactly. Neutral light silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO nose, NO mouth, NO ears, NO skin, NO neck, NO shoulders, NO body, NO mannequin head, NO grid lines, NO borders, NO text, NO shadows.
QUADRANTS (RIGHT-FACING EAST profile — bangs on RIGHT, back on LEFT):
- Top-Left (H05 Forge Female east): High bouncy ponytail flowing backward to the left, lively spiky bangs on right.
- Top-Right (H06 Forge Male east): Sharp short spiky anime hair with clean tapered undercut nape on left and swept-up spikes on right.
- Bottom-Left (H07 Whitecrown Female east): Elegant half-up anime hair with gathered upper twist at the back-left and inward-curling lower locks.
- Bottom-Right (H08 Whitecrown Male east): Refined medium parted anime hair curving smoothly over the temple and cleanly down the back-left.
```

#### `C:\Inheritance\Art\HairSheets\E3.png`（East Right Profile: H09–H12）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D anime RimWorld game HAIR-ONLY WIG sprites in RIGHT-FACING EAST SIDE PROFILE on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins.
STYLE: Match S3.png exactly. Neutral light silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO nose, NO mouth, NO ears, NO skin, NO neck, NO shoulders, NO body, NO mannequin head, NO grid lines, NO borders, NO text, NO shadows.
QUADRANTS (RIGHT-FACING EAST profile — bangs on RIGHT, back on LEFT):
- Top-Left (H09 Tidering Female east): Flipped-out anime bob curving playfully outward at the back-left nape, airy bangs on right, small side tie visible.
- Top-Right (H10 Tidering Male east): Fresh layered short anime hair with feathered bangs on right and airy layered back on left.
- Bottom-Left (H11 Skymark Female east): Light twin-tail / low side-up anime hair with flowing tail trailing down the left, delicate bangs on right.
- Bottom-Right (H12 Skymark Male east): Sleek asymmetric streamlined short anime hair with sharp diagonal swept fringe on right and crisp nape on left.
```

#### `C:\Inheritance\Art\HairSheets\E4.png`（East Right Profile: H13–H16）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D anime RimWorld game HAIR-ONLY WIG sprites in RIGHT-FACING EAST SIDE PROFILE on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins.
STYLE: Match S4.png exactly. Neutral light silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO eyes, NO nose, NO mouth, NO ears, NO skin, NO neck, NO shoulders, NO body, NO mannequin head, NO grid lines, NO borders, NO text, NO shadows.
QUADRANTS (RIGHT-FACING EAST profile — bangs on RIGHT, back on LEFT):
- Top-Left (H13 Sphere BraidCrown east): Ceremonial woven braid crown wrapping horizontally around the head in side profile.
- Top-Right (H14 Sphere ShortBob east): Classic straight short bob in side profile with clean curved back and gentle bangs on right.
- Bottom-Left (H15 Sphere LongTied east): Long anime hair pulled back into a neat low ponytail trailing down the lower left nape.
- Bottom-Right (H16 Sphere FluffyCurls east): Soft fluffy curly medium anime hair with bouncy rounded curls in side profile.
```

### B-3. 背面・北向き（`N1.png`〜`N4.png`）

#### `C:\Inheritance\Art\HairSheets\N1.png`（North Back View: H01–H04）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D anime RimWorld game HAIR-ONLY WIG sprites in BACK-FACING NORTH VIEW (solid full back of head hair, no face opening) on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins.
STYLE: Match S1.png exactly. Neutral light silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO ears, NO skin, NO neck, NO shoulders, NO body, NO grid lines, NO borders, NO text, NO shadows.
QUADRANTS (BACK / NORTH view):
- Top-Left (H01 Starmound Female north): Full long straight waist-length anime hair curtain seen from behind, subtle temple braids tucked at edges.
- Top-Right (H02 Starmound Male north): Neat scholarly short anime hair from behind with clean tapered neckline.
- Bottom-Left (H03 Irontree Female north): Lush wavy anime hair from behind topped with a centered high braided bun.
- Bottom-Right (H04 Irontree Male north): Wild windswept medium wolf-cut anime hair from behind with shaggy layered ends.
```

#### `C:\Inheritance\Art\HairSheets\N2.png`（North Back View: H05–H08）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D anime RimWorld game HAIR-ONLY WIG sprites in BACK-FACING NORTH VIEW on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins.
STYLE: Match S2.png exactly. Neutral light silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO ears, NO skin, NO neck, NO shoulders, NO body, NO grid lines, NO borders, NO text, NO shadows.
QUADRANTS (BACK / NORTH view):
- Top-Left (H05 Forge Female north): High centered ponytail draping cleanly down the back of the head.
- Top-Right (H06 Forge Male north): Short spiky anime hair from behind with crisp undercut nape.
- Bottom-Left (H07 Whitecrown Female north): Elegant half-up gathered knot at upper back with inward-curling lower hair.
- Bottom-Right (H08 Whitecrown Male north): Smooth neat medium diplomat anime hair curving evenly at the nape.
```

#### `C:\Inheritance\Art\HairSheets\N3.png`（North Back View: H09–H12）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D anime RimWorld game HAIR-ONLY WIG sprites in BACK-FACING NORTH VIEW on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins.
STYLE: Match S3.png exactly. Neutral light silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO ears, NO skin, NO neck, NO shoulders, NO body, NO grid lines, NO borders, NO text, NO shadows.
QUADRANTS (BACK / NORTH view):
- Top-Left (H09 Tidering Female north): Playful flipped-out short bob seen from behind.
- Top-Right (H10 Tidering Male north): Fresh layered short anime hair seen from behind.
- Bottom-Left (H11 Skymark Female north): Symmetrical twin tails / low twin side-up anime hair seen from behind.
- Bottom-Right (H12 Skymark Male north): Sleek asymmetric streamlined short anime hair seen from behind.
```

#### `C:\Inheritance\Art\HairSheets\N4.png`（North Back View: H13–H16）
```text
Generate a single 1024x1024 square image arranged as a clean 2x2 grid of 4 isolated 2D anime RimWorld game HAIR-ONLY WIG sprites in BACK-FACING NORTH VIEW on a 100% pure flat solid white background (#FFFFFF) with generous empty white margins.
STYLE: Match S4.png exactly. Neutral light silver-gray cel-shading (#DCE0E6 / #9099A8 / #FFFFFF), thick dark charcoal-slate outline (#1F2730).
STRICT NEGATIVES: NO face, NO ears, NO skin, NO neck, NO shoulders, NO body, NO grid lines, NO borders, NO text, NO shadows.
QUADRANTS (BACK / NORTH view):
- Top-Left (H13 Sphere BraidCrown north): Ceremonial woven braid-crown hairstyle seen cleanly from behind.
- Top-Right (H14 Sphere ShortBob north): Clean straight classic short bob seen from behind.
- Bottom-Left (H15 Sphere LongTied north): Long anime hair gathered smoothly into a low tied tail down the center back.
- Bottom-Right (H16 Sphere FluffyCurls north): Soft fluffy curly medium anime hair seen from behind.
```

---

## 3. 生成完了後の自動切り出し・配線・検証コマンド

全 16 シート（または完了した分だけ段階的にでも可）を上記パスへ保存したら、以下を順に実行すると **透過デフリンジ切り出し → 頭頂アライン → XML 自動配線（16 HairDef＋3方向還元群）→ PNG 全量品質ゲート → 隔離実画面 2 番方式撮影** まで一括完了します：

```powershell
# 1. スマート透過切り出し＆頭頂アライン（還元群 24 PNG ＋ 髪型 48 PNG）
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\ArtPipeline\Import-ArtDropIn.ps1

# 2. ビルド＆ステージング（16 HairDef + 日本語訳 + 3方向還元群を自動配線）
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Stage-Mod175036.ps1 -OutputRoot C:\Inheritance\work\s12cs -SkipPackExport

# 3. 全 PNG 品質ゲート（0 issues 確認）
New-Item -ItemType Directory -Force -Path C:\Inheritance\work\stage13b-art-final | Out-Null
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\ArtPipeline\Test-AllModPngTextures.ps1 -Directory C:\Inheritance\work\s12cs\Inheritance.Core\Textures -ReportPath C:\Inheritance\work\stage13b-art-final\png-audit.md

# 4. 2番方式・実画面自動撮影（6種族 南/東/北 ＋ 還元群 8 体）
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Capture-RimWorldVisuals.ps1 -StagingModsDir C:\Inheritance\work\s12cs -OutDir C:\Inheritance\work\visual-shots-art-final -Shots art_species_south,art_species_east,art_species_north,art_swarm_showcase
```
