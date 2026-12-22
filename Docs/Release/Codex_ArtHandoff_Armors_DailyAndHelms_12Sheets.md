# Codex CLI 向け 防具拡張①：6 文化の日常服 6 種 ＋ 決戦パワーアーマー兜 6 種（計 12 シート）生成ハンドオフ指示書

この文書は **RimWorld 1.7 MOD『継承圏（Inheritance Sphere）』**（`C:\Inheritance`）に、
1. **序盤〜普段着のインナー／作業服 6 種（`OnSkin`、既存コートや鎧の下に着込める）**
2. **終盤決戦パワーアーマー用の兜・バイザー 6 種（`Overhead`）**
を追加するための完全アート仕様書です。

> **並列作業安全ルール**：
> - 書き込み先は新規フォルダ `C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms\` のみ（全 12 ファイル）。
> - `PowerSuits\` や既存フォルダ・コード・`work\` 配下は一切変更しないこと。
> - 12 枚の画像生成と保存のみを行い、完了後に報告すること。

---

## 0. 超重要・全 12 シート共通レイアウト（1 アイテム ＝ 1 シート 4 方向統一！）

各シートは **1024×1024 正方形の 2×2 グリッド** で、**同一アイテムの 4 ビューを 1 枚に描いてデザイン・色味を 100% 統一**します：
- **左上（Top-Left / Ground Icon）**：床に置いた／折りたたんだ装備アイテムアイコン（斜め 3/4、綺麗なたたみ姿／置き姿）
- **右上（Top-Right / Worn South）**：RimWorld ポーンが **正面（南）を向いて着用したときの衣服／兜の前面スプライト単体**
- **左下（Bottom-Left / Worn East）**：RimWorld ポーンが **右向き（東）を向いて着用したときの衣服／兜の右側面プロフィール単体**
- **右下（Bottom-Right / Worn North）**：RimWorld ポーンが **背面（北）を向いて着用したときの衣服／兜の背面スプライト単体**

### 必須技術ルール
- **背景**：100% 純白フラット `#FFFFFF`、広い白余白、枠線・区切り線・文字・影は一切禁止。
- **人物なし（最重要！）**：**顔・頭・肌・首・手・足・マネキンは一切描かない**こと！衣服・兜のパーツ単体だけを描くこと。
- **日常服（Worn South/East/North）の形**：RimWorld のちび体（丸みのある縦長ベル型の胴体シルエット、首元は小さな U 字開き、裾は丸く閉じる）にそのまま被るクリーンなアニメ調セル塗り＋太い濃スレート輪郭線 `#1F2730`。既存 `C:\Inheritance\Art\WornApparelSheets\Worn_Coat_Starmound.png` を必ず参照すること。
- **決戦兜（Worn South/East）の形**：入植者の可愛いアニメ顔・目・角・耳が見えるよう、**顔正面がくり抜かれたオープンフェイス／半透明シアンバイザー冠型（または純白 `#FFFFFF` の顔窓あきフルフレーム兜）** にすること！既存 `C:\Inheritance\Art\WornApparelSheets\Worn_Headgear_A.png` を参照すること。

---

## PART A：6 文化の日常服・作業着 6 種（`OnSkin`・6 シート）

### 1. `C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms\Daily_Starmound.png`（星墓の玄武作業チュニック）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld clothing sprites for ONE item ("Starmound Basalt Tunic") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching C:\Inheritance\Art\WornApparelSheets\Worn_Coat_Starmound.png (#1F2730 thick outline, 2-tone cel-shading). NO person, NO head, NO skin, NO hands, NO mannequin, NO shadows, NO grid lines, NO text.
DESIGN: Practical dark-slate charcoal inner work tunic with subtle warm ochre-gold collar trim, small brass buttons, and thin woven waist belt.
QUADRANTS:
- Top-Left (Ground Icon): Neatly folded Starmound dark-slate tunic with gold collar trim visible.
- Top-Right (Worn South - Front): Front-facing RimWorld chibi rounded-bell torso tunic sprite, neat U-neck opening, straight hem.
- Bottom-Left (Worn East - Right Side Profile): Narrower right-facing side-profile RimWorld chibi torso tunic sprite with gold shoulder seam and sleeve cuff.
- Bottom-Right (Worn North - Back): Back-facing RimWorld chibi rounded-bell torso tunic sprite showing clean back seams and gold collar edge.
```

### 2. `C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms\Daily_Irontree.png`（鉄樹の葉織りシャツ）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld clothing sprites for ONE item ("Irontree Leaf-Weave Shirt") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching C:\Inheritance\Art\WornApparelSheets\Worn_Coat_Starmound.png (#1F2730 thick outline, 2-tone cel-shading). NO person, NO head, NO skin, NO hands, NO mannequin, NO shadows, NO grid lines, NO text.
DESIGN: Breathable warm cream-and-moss-green woven woodland inner shirt with brown laced neckline and small embroidered emerald leaf motif.
QUADRANTS:
- Top-Left (Ground Icon): Neatly folded cream-and-moss-green woodland tunic shirt.
- Top-Right (Worn South - Front): Front-facing RimWorld chibi rounded-bell torso shirt sprite with brown front lacing.
- Bottom-Left (Worn East - Right Side Profile): Narrower right-facing side-profile RimWorld chibi torso shirt sprite.
- Bottom-Right (Worn North - Back): Back-facing RimWorld chibi rounded-bell torso shirt sprite with neat moss-green shoulder yoke.
```

### 3. `C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms\Daily_Forge.png`（炉の耐熱作業シャツ）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld clothing sprites for ONE item ("Forge Heatproof Workshirt") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching C:\Inheritance\Art\WornApparelSheets\Worn_Coat_Starmound.png (#1F2730 thick outline, 2-tone cel-shading). NO person, NO head, NO skin, NO hands, NO mannequin, NO shadows, NO grid lines, NO text.
DESIGN: Sturdy charcoal-indigo and rust-copper heavy canvas forge undershirt with riveted leather chest pocket and copper shoulder reinforcement.
QUADRANTS:
- Top-Left (Ground Icon): Neatly folded charcoal-and-copper forge workshirt.
- Top-Right (Worn South - Front): Front-facing RimWorld chibi rounded-bell torso workshirt sprite with riveted pocket.
- Bottom-Left (Worn East - Right Side Profile): Narrower right-facing side-profile RimWorld chibi torso workshirt sprite.
- Bottom-Right (Worn North - Back): Back-facing RimWorld chibi rounded-bell torso workshirt sprite with sturdy back stitching.
```

### 4. `C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms\Daily_Whitecrown.png`（白冠の冬羊毛チュニック）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld clothing sprites for ONE item ("Whitecrown Winter Wool Tunic") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching C:\Inheritance\Art\WornApparelSheets\Worn_Coat_Starmound.png (#1F2730 thick outline, 2-tone cel-shading). NO person, NO head, NO skin, NO hands, NO mannequin, NO shadows, NO grid lines, NO text.
DESIGN: Cozy snow-white knitted winter inner tunic accented with deep crimson Nordic embroidery along the collar and cuffs and a tiny silver clasp.
QUADRANTS:
- Top-Left (Ground Icon): Neatly folded snow-white and crimson embroidered winter wool tunic.
- Top-Right (Worn South - Front): Front-facing RimWorld chibi rounded-bell torso winter tunic sprite with crimson trim.
- Bottom-Left (Worn East - Right Side Profile): Narrower right-facing side-profile RimWorld chibi torso winter tunic sprite.
- Bottom-Right (Worn North - Back): Back-facing RimWorld chibi rounded-bell torso winter tunic sprite with clean crimson hem border.
```

### 5. `C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms\Daily_Tidering.png`（潮環の海員シャツ）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld clothing sprites for ONE item ("Tidering Mariner Shirt") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching C:\Inheritance\Art\WornApparelSheets\Worn_Coat_Starmound.png (#1F2730 thick outline, 2-tone cel-shading). NO person, NO head, NO skin, NO hands, NO mannequin, NO shadows, NO grid lines, NO text.
DESIGN: Crisp pearl-white and sea-teal striped mariner inner shirt with neat teal sailor collar and small coral-orange knot tie.
QUADRANTS:
- Top-Left (Ground Icon): Neatly folded sea-teal and pearl-white mariner shirt.
- Top-Right (Worn South - Front): Front-facing RimWorld chibi rounded-bell torso mariner shirt sprite with coral knot.
- Bottom-Left (Worn East - Right Side Profile): Narrower right-facing side-profile RimWorld chibi torso mariner shirt sprite.
- Bottom-Right (Worn North - Back): Back-facing RimWorld chibi rounded-bell torso mariner shirt sprite showing crisp teal sailor flap.
```

### 6. `C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms\Daily_Skymark.png`（空標の軽量飛行インナー）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld clothing sprites for ONE item ("Skymark Flight Undersuit") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching C:\Inheritance\Art\WornApparelSheets\Worn_Coat_Starmound.png (#1F2730 thick outline, 2-tone cel-shading). NO person, NO head, NO skin, NO hands, NO mannequin, NO shadows, NO grid lines, NO text.
DESIGN: Sleek ivory-cream and sage-olive fitted aviator inner flight suit with fine brass zipper, diagonal chest strap, and small gold triangle emblem.
QUADRANTS:
- Top-Left (Ground Icon): Neatly folded ivory-and-olive aviator undersuit.
- Top-Right (Worn South - Front): Front-facing RimWorld chibi rounded-bell torso undersuit sprite with brass zip.
- Bottom-Left (Worn East - Right Side Profile): Narrower right-facing side-profile RimWorld chibi torso undersuit sprite.
- Bottom-Right (Worn North - Back): Back-facing RimWorld chibi rounded-bell torso undersuit sprite with olive harness seams.
```

---

## PART B：6 文化の終盤決戦パワーアーマー兜 6 種（`Overhead`・6 シート）

> **重要**：各兜は RimWorld のキャラの可愛い顔が隠れすぎない **オープンフェイス／広い純白 `#FFFFFF` の顔窓あきフレーム兜（＋還元群のシアン発光結晶 `#7FE3E0` アクセント）** にしてください！顔・頭・髪は一切描かず、兜本体のみ描くこと。

### 7. `C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms\ApexHelm_Starmound.png`（星墓の星震重装兜）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld ENDGAME POWER-ARMOR HELMET sprites for ONE item ("Starmound Starquake Helm") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching C:\Inheritance\Art\WornApparelSheets\Worn_Headgear_A.png (#1F2730 thick outline, 2-tone cel-shading). NO face, NO head, NO hair, NO neck, NO shadows, NO grid lines, NO text.
DESIGN: Regal dark-basalt and gleaming gold heavy sci-fi crown-helmet inlaid with glowing turquoise-cyan Reduction Swarm crystal forehead core (#7FE3E0), leaving a clean open pure-white (#FFFFFF) front face window so the wearer's eyes remain visible.
QUADRANTS:
- Top-Left (Ground Icon): 3/4 angled showcase view of the Starmound Starquake Helm resting cleanly.
- Top-Right (Worn South - Front): Front-facing symmetrical open-face helmet frame with pure-white (#FFFFFF) open interior face area, gold crest, and glowing cyan brow crystal.
- Bottom-Left (Worn East - Right Side Profile): Right-facing side-profile helmet covering crown, back of head, and jaw-guard with open front right edge.
- Bottom-Right (Worn North - Back): Back-facing solid basalt-and-gold armored helmet shell with glowing cyan rear vent line.
```

### 8. `C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms\ApexHelm_Irontree.png`（鉄樹の翠晶生体兜）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld ENDGAME POWER-ARMOR HELMET sprites for ONE item ("Irontree Emerald Bio-Helm") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching Worn_Headgear_A.png (#1F2730 thick outline, 2-tone cel-shading). NO face, NO head, NO hair, NO neck, NO shadows, NO grid lines, NO text.
DESIGN: Sculpted dark living-ironwood and emerald-jade bio-armor helmet adorned with glowing cyan-emerald crystal leaf-crests (#7FE3E0) and cheek guards, with a clean open pure-white (#FFFFFF) front face cutout.
QUADRANTS:
- Top-Left (Ground Icon): 3/4 angled showcase view of the Irontree Emerald Bio-Helm.
- Top-Right (Worn South - Front): Front-facing symmetrical open-face bio-helmet frame with pure-white (#FFFFFF) face cutout and glowing emerald-cyan brow gem.
- Bottom-Left (Worn East - Right Side Profile): Right-facing side-profile sculpted ironwood-and-crystal helmet with ear cutout and open front.
- Bottom-Right (Worn North - Back): Back-facing armored living-wood helmet shell inlaid with glowing emerald-cyan bio-veins.
```

### 9. `C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms\ApexHelm_Forge.png`（炉の坩堝重装ヘルム）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld ENDGAME POWER-ARMOR HELMET sprites for ONE item ("Forge Crucible Power-Helm") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching Worn_Headgear_A.png (#1F2730 thick outline, 2-tone cel-shading). NO face, NO head, NO hair, NO neck, NO shadows, NO grid lines, NO text.
DESIGN: Heavy blackened-steel and copper industrial juggernaut helmet with glowing ember-orange side vents, glowing cyan Swarm-crystal brow sensor (#7FE3E0), and an open pure-white (#FFFFFF) eye-and-face visor cutout.
QUADRANTS:
- Top-Left (Ground Icon): 3/4 angled showcase view of the Forge Crucible Power-Helm.
- Top-Right (Worn South - Front): Front-facing symmetrical heavy helmet frame with pure-white (#FFFFFF) front face opening, copper brow plate, and cyan optic core.
- Bottom-Left (Worn East - Right Side Profile): Right-facing side-profile armored industrial helmet with copper breather cheek guard and open front.
- Bottom-Right (Worn North - Back): Back-facing riveted blackened-steel helmet shell with glowing ember-orange heat-sink fins.
```

### 10. `C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms\ApexHelm_Whitecrown.png`（白冠の白銀王冠兜）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld ENDGAME POWER-ARMOR HELMET sprites for ONE item ("Whitecrown Sovereign Power-Helm") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching Worn_Headgear_A.png (#1F2730 thick outline, 2-tone cel-shading). NO face, NO head, NO hair, NO neck, NO shadows, NO grid lines, NO text.
DESIGN: Majestic frost-silver and pearl-white noble power-armor diadem-helm trimmed in deep crimson with a glowing cyan crystal crest (#7FE3E0) and side horn slots, leaving a wide pure-white (#FFFFFF) open face area.
QUADRANTS:
- Top-Left (Ground Icon): 3/4 angled showcase view of the Whitecrown Sovereign Power-Helm.
- Top-Right (Worn South - Front): Front-facing symmetrical noble silver-and-crimson open-face helm with pure-white (#FFFFFF) open face window and glowing cyan crest gem.
- Bottom-Left (Worn East - Right Side Profile): Right-facing side-profile silver-and-crimson regal armored helm with open front.
- Bottom-Right (Worn North - Back): Back-facing sculpted frost-silver helmet shell with crimson crest stripe.
```

### 11. `C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms\ApexHelm_Tidering.png`（潮環の深海耐圧ヘルム）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld ENDGAME POWER-ARMOR HELMET sprites for ONE item ("Tidering Abyssal Pressure-Helm") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching Worn_Headgear_A.png (#1F2730 thick outline, 2-tone cel-shading). NO face, NO head, NO hair, NO neck, NO shadows, NO grid lines, NO text.
DESIGN: Sleek sea-teal and pearl-white hydrodynamic dive-armor helmet with coral-gold trim, side fin-guards, glowing turquoise Swarm-crystal temple lights (#7FE3E0), and a wide clear pure-white (#FFFFFF) front face window.
QUADRANTS:
- Top-Left (Ground Icon): 3/4 angled showcase view of the Tidering Abyssal Pressure-Helm.
- Top-Right (Worn South - Front): Front-facing symmetrical sleek teal-and-pearl helmet frame with wide pure-white (#FFFFFF) face window and cyan brow nodes.
- Bottom-Left (Worn East - Right Side Profile): Right-facing side-profile streamlined maritime armor helmet with fin crest and open front.
- Bottom-Right (Worn North - Back): Back-facing sea-teal and pearl armored dome with glowing turquoise pressure valve.
```

### 12. `C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms\ApexHelm_Skymark.png`（空標の天球光学ヘルム）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld ENDGAME POWER-ARMOR HELMET sprites for ONE item ("Skymark Astrolabe Optic-Helm") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching Worn_Headgear_A.png (#1F2730 thick outline, 2-tone cel-shading). NO face, NO head, NO hair, NO neck, NO shadows, NO grid lines, NO text.
DESIGN: Ultralight ivory-alloy and gleaming brass aerospace pilot power-helmet with sleek side ear-wing cutouts, raised glowing cyan optical HUD brow visor (#7FE3E0), and wide pure-white (#FFFFFF) open face area.
QUADRANTS:
- Top-Left (Ground Icon): 3/4 angled showcase view of the Skymark Astrolabe Optic-Helm.
- Top-Right (Worn South - Front): Front-facing symmetrical ivory-and-brass pilot power-helm with glowing cyan optic brow and wide pure-white (#FFFFFF) open face window.
- Bottom-Left (Worn East - Right Side Profile): Right-facing side-profile sleek aerospace helmet with brass wing sensor and open front.
- Bottom-Right (Worn North - Back): Back-facing ivory-alloy helmet shell with brass trim and cyan telemetry light.
```
