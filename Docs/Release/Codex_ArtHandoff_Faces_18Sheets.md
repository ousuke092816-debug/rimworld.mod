# Codex CLI 向け 6 種族・男女追加顔 24 種 × 3 方向（計 18 シート）生成ハンドオフ指示書

この文書は **RimWorld 1.7 MOD『継承圏（Inheritance Sphere）』**（`C:\Inheritance`）のキャラメイク拡充として、全 6 種族の男女それぞれに **2 パターンの新規顔（Type2＝クール・凛々しい系／Type3＝柔和・活発系）** を追加し、既存の Type1 と合わせて **各種族男女各 3 顔（計 36 パターン）** にするための完全仕様書です。

> **並列作業安全ルール**：
> - 書き込み先は新規フォルダ `C:\Inheritance\Art\FaceSheets\` のみ（全 18 ファイル）。
> - 既存の `Species/`, `HairSheets/`, `ThingsSheets/`, `work\s12cs` は一切変更しないこと。
> - 画像生成と保存のみを行い、ビルド・ステージングは実行しないで完了報告すること。

---

## 0. 必須リファレンス・完全統一仕様（全 18 シート厳守！）

**必ず事前に以下の既存 Type1 頭部 PNG を参照し、肌色・耳・角・模様・目サイズ・輪郭線幅を 100% 一致させること**：
- 星墓：`C:\Inheritance\Art\Processed\Textures\Inheritance\Species\starmound\Head\Female_AverageNormal_south.png` / `Male_AverageNormal_south.png`（暗灰玄武岩肌＋金鉱脈ヒビ＋琥珀/金の宝石アニメ瞳）
- 鉄樹：`C:\Inheritance\Art\Processed\Textures\Inheritance\Species\irontree\Head\Female_AverageNormal_south.png` / `Male_AverageNormal_south.png`（温かな肌＋エルフ耳と小さな若葉＋頬の樹皮/蔓模様＋エメラルド緑のアニメ瞳）
- 炉：`C:\Inheritance\Art\Processed\Textures\Inheritance\Species\forge\Head\Female_AverageNormal_south.png` / `Male_AverageNormal_south.png`（濃いブロンズ銅肌＋頬/顎の耐熱ダークライン＋熱い琥珀オレンジのアニメ瞳）
- 白冠：`C:\Inheritance\Art\Processed\Textures\Inheritance\Species\whitecrown\Head\Female_AverageNormal_south.png` / `Male_AverageNormal_south.png`（淡い肌＋白ふさ獣耳＋左右に巻く濃い茶角＋頬の白い飾り毛＋真紅のアニメ瞳）
- 潮環：`C:\Inheritance\Art\Processed\Textures\Inheritance\Species\tidering\Head\Female_AverageNormal_south.png` / `Male_AverageNormal_south.png`（淡い青灰水棲肌＋青緑のヒレ耳＋頬の鰓ライン＋シアン水色のアニメ瞳）
- 空標：`C:\Inheritance\Art\Processed\Textures\Inheritance\Species\skymark\Head\Female_AverageNormal_south.png` / `Male_AverageNormal_south.png`（青白い雪紫肌＋横に長い尖りエルフ耳＋こめかみ白ライン＋紫金のアニメ瞳）

### 全 18 シート共通技術仕様（超重要！）
- **サイズ**：1024×1024 正方形（`.png` または `.jpg`）
- **構成**：2×2 グリッド（**左上＝Male Type2、右上＝Male Type3、左下＝Female Type2、右下＝Female Type3**）
- **背景**：100% 純白フラット `#FFFFFF`、広い白余白、枠線・区切り線・文字・影は一切禁止。
- **最重要ネガティブ指定**：RimWorld は髪を別レイヤーで上に重ねるため、**全 18 シートとも「完全に髪なし（坊主／スキンヘッドの頭部単体）」** で描くこと！**NO hair, NO bangs, NO wig, NO neck, NO shoulders, NO body, NO clothes!**
- **輪郭線・塗り**：既存 Type1 と全く同じ太く均一な濃チャコール主線（`#1F2730`）＋すっきりしたアニメ調セル塗り＋右縁の控えめな影三日月。
- **3 方向の統一**：
  - `South`：正面（両目・眉・口・両耳/両角が左右対称に収まる）
  - `East`：右向き側面プロフィール（顔が右を向き、右側に片目・鼻筋・口、左側に耳/角/後頭部）
  - `North`：背面（顔パーツなし、後頭部の肌・耳/角・模様のみ、Type2/Type3 の頭部輪郭に合わせて統一）

---

## 1. 星墓（Starmound）3 シート

### `C:\Inheritance\Art\FaceSheets\Face_Starmound_South.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites (FRONT-FACING SOUTH) matching the EXACT skin tone, dark basalt-gray color, golden mineral vein cracks, ear shape, thick dark charcoal outline (#1F2730), and cel-shading of C:\Inheritance\Art\Processed\Textures\Inheritance\Species\starmound\Head\Female_AverageNormal_south.png on a 100% pure flat solid white background (#FFFFFF) with generous white margins.
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO bangs, NO eyebrows covered by hair, NO neck, NO shoulders, NO body, NO clothes, NO grid lines, NO borders, NO text, NO shadows.
QUADRANTS (Starmound dark mineral skin + glowing golden cracks + amber-gold anime eyes):
- Top-Left (Male Type2 — Cool/Stoic): Sharp half-lidded stoic amber-gold eyes, firm straight brows, calm composed straight mouth, crisp angular gold vein across left cheek.
- Top-Right (Male Type3 — Warm/Gentle): Slightly rounder friendly warm amber-gold eyes, relaxed curved brows, gentle reassuring smile, subtle branched gold vein near right temple.
- Bottom-Left (Female Type2 — Cool/Regal): Elegant narrow almond-shaped golden eyes with refined dark lashes, poised slender brows, serene subtle smile, delicate gold fracture along right cheek.
- Bottom-Right (Female Type3 — Bright/Spirited): Large sparkling bright golden-amber anime eyes with lively lashes, soft raised brows, cheerful warm open-hearted smile, small twin gold veins on cheeks.
```

### `C:\Inheritance\Art\FaceSheets\Face_Starmound_East.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites in RIGHT-FACING EAST SIDE PROFILE matching Face_Starmound_South.png and existing Starmound east head style on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO neck, NO shoulders, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS (facing RIGHT):
- Top-Left (Male Type2 east): Stoic sharp amber-gold eye on right profile, firm brow, composed mouth, gold vein on cheek.
- Top-Right (Male Type3 east): Warm friendly amber-gold eye on right profile, gentle brow, soft smile, gold vein near temple.
- Bottom-Left (Female Type2 east): Elegant narrowed golden eye with refined lashes on right profile, serene expression, delicate cheek gold vein.
- Bottom-Right (Female Type3 east): Bright sparkling round golden eye with lively lashes on right profile, cheerful smile, gold vein accent.
```

### `C:\Inheritance\Art\FaceSheets\Face_Starmound_North.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites seen FROM BEHIND (BACK-FACING NORTH — back of bald head only, NO eyes/mouth) matching Face_Starmound_South.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO face, NO neck, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS (back of dark basalt-gray Starmound head with ears & subtle golden mineral vein lines on back of skull):
- Top-Left (Male Type2 north) / Top-Right (Male Type3 north) / Bottom-Left (Female Type2 north) / Bottom-Right (Female Type3 north) — matching crisp head silhouettes with subtle varied golden mineral vein lines across the nape/crown.
```

---

## 2. 鉄樹（Irontree）3 シート

### `C:\Inheritance\Art\FaceSheets\Face_Irontree_South.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites (FRONT-FACING SOUTH) matching the EXACT warm skin tone, pointed elf ears with tiny green leaf sprouts, brown root/bark cheek markings, emerald-green anime eyes, thick dark outline (#1F2730), and cel-shading of C:\Inheritance\Art\Processed\Textures\Inheritance\Species\irontree\Head\Female_AverageNormal_south.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO bangs, NO neck, NO shoulders, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS (Irontree warm skin + pointed leaf-sprout ears + bark cheek markings + green eyes):
- Top-Left (Male Type2 — Cool Scout): Sharp focused forest-green eyes, confident angled brows, calm slight smirk, sleek bark lines along cheekbones.
- Top-Right (Male Type3 — Kind Healer): Gentle droopy-soft emerald eyes, kind arched brows, warm reassuring smile, delicate curling vine markings on cheeks.
- Bottom-Left (Female Type2 — Serene Sage): Poised calm almond-shaped jade-green eyes with long delicate lashes, tranquil brows, soft knowing smile, graceful leaf-vein cheek marks.
- Bottom-Right (Female Type3 — Lively Sprite): Big bright sparkling lime-emerald eyes, cheerful expressive brows, happy beaming smile, petite sprout-markings on cheeks.
```

### `C:\Inheritance\Art\FaceSheets\Face_Irontree_East.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites in RIGHT-FACING EAST SIDE PROFILE matching Face_Irontree_South.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO neck, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS (facing RIGHT, pointed ear with tiny green leaves, bark cheek mark):
- Top-Left (Male Type2 east): Focused sharp green eye, confident smirk.
- Top-Right (Male Type3 east): Kind gentle green eye, warm smile.
- Bottom-Left (Female Type2 east): Serene almond jade-green eye, tranquil smile.
- Bottom-Right (Female Type3 east): Bright sparkling green eye, lively cheerful smile.
```

### `C:\Inheritance\Art\FaceSheets\Face_Irontree_North.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites seen FROM BEHIND (NORTH — back of bald head only, pointed elf ears with tiny green leaves protruding symmetrically on left & right) matching Face_Irontree_South.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO face, NO neck, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS: Top-Left (Male Type2 north) / Top-Right (Male Type3 north) / Bottom-Left (Female Type2 north) / Bottom-Right (Female Type3 north) with subtle symmetrical bark-line details near nape.
```

---

## 3. 炉（Forge）3 シート

### `C:\Inheritance\Art\FaceSheets\Face_Forge_South.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites (FRONT-FACING SOUTH) matching the EXACT warm bronze-copper skin tone, dark heat-resistant jaw/cheek line markings, amber-orange anime eyes, thick dark outline (#1F2730), and cel-shading of C:\Inheritance\Art\Processed\Textures\Inheritance\Species\forge\Head\Female_AverageNormal_south.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO bangs, NO beard, NO neck, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS (Forge bronze skin + dark heat-line cheek/jaw accents + fiery amber-orange eyes):
- Top-Left (Male Type2 — Fierce Smith): Bold sharp determined amber-orange eyes, thick angled brows, confident grin, strong dark jawline markings.
- Top-Right (Male Type3 — Steady Veteran): Calm relaxed warm copper-amber eyes, sturdy level brows, dependable gentle smile, subtle dark cheek trim.
- Bottom-Left (Female Type2 — Cool Artisan): Sharp confident fiery-amber eyes with bold lashes, sleek arched brows, poised cool smirk, crisp geometric cheek accents.
- Bottom-Right (Female Type3 — Energetic Apprentice): Large bright sparkling golden-orange eyes, upbeat lively brows, cheerful sunny smile, light cheek accents.
```

### `C:\Inheritance\Art\FaceSheets\Face_Forge_East.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites in RIGHT-FACING EAST SIDE PROFILE matching Face_Forge_South.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO beard, NO neck, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS (facing RIGHT): Top-Left (Male Type2 fierce east) / Top-Right (Male Type3 steady east) / Bottom-Left (Female Type2 cool east) / Bottom-Right (Female Type3 energetic east).
```

### `C:\Inheritance\Art\FaceSheets\Face_Forge_North.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites seen FROM BEHIND (NORTH — back of bald bronze-copper Forge head with ears & subtle dark protective nape markings) matching Face_Forge_South.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO face, NO neck, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS: Top-Left (Male Type2 north) / Top-Right (Male Type3 north) / Bottom-Left (Female Type2 north) / Bottom-Right (Female Type3 north).
```

---

## 4. 白冠（Whitecrown）3 シート

### `C:\Inheritance\Art\FaceSheets\Face_Whitecrown_South.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites (FRONT-FACING SOUTH) matching the EXACT pale peach-ivory skin, upright fluffy cream-white beast ears on top, dark brown curved side horns, fluffy white cheek tufts, crimson-red anime eyes, thick dark outline (#1F2730), and cel-shading of C:\Inheritance\Art\Processed\Textures\Inheritance\Species\whitecrown\Head\Female_AverageNormal_south.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD SCALP — NO human hair, NO bangs, NO neck, NO body, NO grid lines, NO text, NO shadows (ONLY the species' upright fluffy animal ears, curved horns, and small cheek fur tufts!).
QUADRANTS (Whitecrown pale skin + upright fluffy ears + curved brown horns + crimson-red eyes):
- Top-Left (Male Type2 — Proud Lord): Regal sharp crimson eyes, noble arched brows, composed proud expression.
- Top-Right (Male Type3 — Gentle Guardian): Soft warm ruby-red eyes, kind relaxed brows, gentle protective smile.
- Bottom-Left (Female Type2 — Noble Lady): Elegant narrowed ruby-crimson eyes with refined lashes, graceful serene expression, poised slight smile.
- Bottom-Right (Female Type3 — Cheerful Cub): Bright sparkling big crimson eyes, playful soft brows, sweet bright smile.
```

### `C:\Inheritance\Art\FaceSheets\Face_Whitecrown_East.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites in RIGHT-FACING EAST SIDE PROFILE matching Face_Whitecrown_South.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD SCALP — NO human hair, NO bangs, NO neck, NO body, NO grid lines, NO text, NO shadows (keep upright fluffy beast ear, curved horn, and cheek fur tuft!).
QUADRANTS (facing RIGHT): Top-Left (Male Type2 proud east) / Top-Right (Male Type3 gentle east) / Bottom-Left (Female Type2 noble east) / Bottom-Right (Female Type3 cheerful east).
```

### `C:\Inheritance\Art\FaceSheets\Face_Whitecrown_North.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites seen FROM BEHIND (NORTH — back of bald Whitecrown head with upright fluffy white animal ears, symmetrical curved dark horns, and cheek tufts) matching Face_Whitecrown_South.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD SCALP — NO human hair, NO face, NO neck, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS: Top-Left (Male Type2 north) / Top-Right (Male Type3 north) / Bottom-Left (Female Type2 north) / Bottom-Right (Female Type3 north).
```

---

## 5. 潮環（Tidering）3 シート

### `C:\Inheritance\Art\FaceSheets\Face_Tidering_South.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites (FRONT-FACING SOUTH) matching the EXACT pale blue-gray aquatic skin, translucent sea-teal fin ears, subtle cheek gill-lines, luminous aqua-cyan anime eyes, thick dark outline (#1F2730), and cel-shading of C:\Inheritance\Art\Processed\Textures\Inheritance\Species\tidering\Head\Female_AverageNormal_south.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO bangs, NO neck, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS (Tidering pale sea-mist skin + teal fin ears + aqua-cyan eyes):
- Top-Left (Male Type2 — Sharp Navigator): Cool keen deep-teal eyes, confident straight brows, calm adventurous smirk.
- Top-Right (Male Type3 — Calm Sailor): Warm friendly bright-aqua eyes, easygoing curved brows, gentle smile.
- Bottom-Left (Female Type2 — Graceful Siren): Elegant slender shimmering cyan eyes with delicate lashes, tranquil poised smile.
- Bottom-Right (Female Type3 — Bright Mariner): Big sparkling turquoise anime eyes, lively cheerful brows, upbeat bright smile.
```

### `C:\Inheritance\Art\FaceSheets\Face_Tidering_East.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites in RIGHT-FACING EAST SIDE PROFILE matching Face_Tidering_South.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO neck, NO body, NO grid lines, NO text, NO shadows (keep sea-teal fin ear!).
QUADRANTS (facing RIGHT): Top-Left (Male Type2 sharp east) / Top-Right (Male Type3 calm east) / Bottom-Left (Female Type2 graceful east) / Bottom-Right (Female Type3 bright east).
```

### `C:\Inheritance\Art\FaceSheets\Face_Tidering_North.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites seen FROM BEHIND (NORTH — back of bald pale blue-gray Tidering head with symmetrical sea-teal fin ears) matching Face_Tidering_South.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO face, NO neck, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS: Top-Left (Male Type2 north) / Top-Right (Male Type3 north) / Bottom-Left (Female Type2 north) / Bottom-Right (Female Type3 north).
```

---

## 6. 空標（Skymark）3 シート

### `C:\Inheritance\Art\FaceSheets\Face_Skymark_South.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites (FRONT-FACING SOUTH) matching the EXACT pale lavender-ivory skin, long horizontal pointed elf ears, delicate white temple markings, violet-gold anime eyes, thick dark outline (#1F2730), and cel-shading of C:\Inheritance\Art\Processed\Textures\Inheritance\Species\skymark\Head\Female_AverageNormal_south.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO bangs, NO neck, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS (Skymark pale lavender-ivory skin + long pointed elf ears + violet-gold anime eyes):
- Top-Left (Male Type2 — Sharp Aviator): Cool focused violet-amber eyes, sleek straight brows, calm confident expression.
- Top-Right (Male Type3 — Curious Scholar): Soft gentle bright-violet eyes, curious raised brows, warm friendly smile.
- Bottom-Left (Female Type2 — Cool Observer): Refined narrow violet-gold eyes with crisp lashes, serene intelligent smile.
- Bottom-Right (Female Type3 — Breezy Cheerful): Big sparkling lavender-gold anime eyes, bright happy brows, joyful warm smile.
```

### `C:\Inheritance\Art\FaceSheets\Face_Skymark_East.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites in RIGHT-FACING EAST SIDE PROFILE matching Face_Skymark_South.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO neck, NO body, NO grid lines, NO text, NO shadows (keep long pointed elf ear!).
QUADRANTS (facing RIGHT): Top-Left (Male Type2 sharp east) / Top-Right (Male Type3 curious east) / Bottom-Left (Female Type2 cool east) / Bottom-Right (Female Type3 cheerful east).
```

### `C:\Inheritance\Art\FaceSheets\Face_Skymark_North.png`
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated BALD anime chibi RimWorld HEAD-ONLY sprites seen FROM BEHIND (NORTH — back of bald pale lavender-ivory Skymark head with long symmetrical pointed elf ears) matching Face_Skymark_South.png on 100% pure white (#FFFFFF).
STRICT NEGATIVES: COMPLETELY BALD — NO hair, NO face, NO neck, NO body, NO grid lines, NO text, NO shadows.
QUADRANTS: Top-Left (Male Type2 north) / Top-Right (Male Type3 north) / Bottom-Left (Female Type2 north) / Bottom-Right (Female Type3 north).
```
