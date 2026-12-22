# Codex CLI 向け 防具拡張②：6 文化の終盤決戦パワーアーマー胴鎧 6 種（計 6 シート）生成ハンドオフ指示書

この文書は **RimWorld 1.7 MOD『継承圏（Inheritance Sphere）』**（`C:\Inheritance`）に、
**バニラのマリーン／カタフラクト級に匹敵する 6 文化の終盤決戦パワーアーマー胴鎧 6 種（`Middle + Shell`）** を追加するための完全アート仕様書です。

> **並列作業安全ルール**：
> - 書き込み先は新規フォルダ `C:\Inheritance\Art\ArmorExpansionSheets\PowerSuits\` のみ（全 6 ファイル）。
> - `DailyAndHelms\` や既存フォルダ・コード・`work\` 配下は一切変更しないこと。
> - 6 枚の画像生成と保存のみを行い、完了後に報告すること。

---

## 0. 全 6 シート共通レイアウト（1 アーマー ＝ 1 シート 4 ビュー完全統一！）

各シートは **1024×1024 正方形の 2×2 グリッド** で、**同一パワーアーマーの 4 ビューを 1 枚に描いて色味・装甲デザインを 100% 統一**します：
- **左上（Top-Left / Ground Icon）**：床置き展示用の堂々たるパワーアーマー胴鎧アイコン（斜め 3/4）
- **右上（Top-Right / Worn South）**：RimWorld ポーンが **正面（南）を向いて着用したときの胴鎧前面スプライト単体**
- **左下（Bottom-Left / Worn East）**：RimWorld ポーンが **右向き（東）を向いて着用したときの胴鎧右側面プロフィール単体**
- **右下（Bottom-Right / Worn North）**：RimWorld ポーンが **背面（北）を向いて着用したときの胴鎧背面スプライト単体**

### 必須技術ルール
- **背景**：100% 純白フラット `#FFFFFF`、広い白余白、枠線・区切り線・文字・影は一切禁止。
- **人物なし（最重要！）**：**頭・顔・肌・手・足・マネキンは一切描かない**こと！RimWorld のちび体（丸みのある縦長ベル型の胴体シルエット）にそのままフィットする **胴体アーマー単体** のみ描くこと。
- **画風リファレンス**：`C:\Inheritance\Art\WornApparelSheets\Worn_Coat_Starmound.png` および `C:\Inheritance\Art\WeaponExpansionSheets\Weapons_Tier3_03.png` と完全統一（太く均一な濃スレート輪郭線 `#1F2730`、2 段階セル塗り、各文化の最高意匠＋**還元群のシアン発光結晶 `#7FE3E0` コア**を胸・背面に組み込んだハイテク重装甲！）。

---

## 1. `C:\Inheritance\Art\ArmorExpansionSheets\PowerSuits\ApexArmor_Starmound.png`（星墓の星震重装アーマー）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld ENDGAME POWER-ARMOR TORSO sprites for ONE item ("Starmound Starquake Power-Armor") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching C:\Inheritance\Art\WornApparelSheets\Worn_Coat_Starmound.png silhouette and Weapons_Tier3_03.png luxury detail (#1F2730 thick outline, 2-tone cel-shading). NO head, NO face, NO skin, NO hands, NO legs, NO mannequin, NO shadows, NO grid lines, NO text.
DESIGN: Heavy dark-basalt and gleaming gold layered power-armor cuirass inlaid with a glowing turquoise-cyan Reduction Swarm resonance core (#7FE3E0) on the chest and heavy gold-trimmed pauldrons.
QUADRANTS:
- Top-Left (Ground Icon): 3/4 angled showcase icon of the Starmound Starquake Power-Armor torso piece.
- Top-Right (Worn South - Front): Front-facing RimWorld chibi rounded-bell torso heavy armor sprite showing layered basalt plates, gold trim, and glowing cyan chest core.
- Bottom-Left (Worn East - Right Side Profile): Narrower right-facing side-profile RimWorld chibi torso armor sprite with layered basalt shoulder pauldron and gold plating.
- Bottom-Right (Worn North - Back): Back-facing RimWorld chibi rounded-bell torso armor sprite showing heavy basalt back-reactor pack with glowing cyan mineral vents.
```

## 2. `C:\Inheritance\Art\ArmorExpansionSheets\PowerSuits\ApexArmor_Irontree.png`（鉄樹の翠晶生体アーマー）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld ENDGAME POWER-ARMOR TORSO sprites for ONE item ("Irontree Emerald Bio-Armor") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching Worn_Coat_Starmound.png silhouette (#1F2730 thick outline, 2-tone cel-shading). NO head, NO face, NO skin, NO hands, NO legs, NO mannequin, NO shadows, NO grid lines, NO text.
DESIGN: Organic sculpted living-ironwood and emerald-jade bio-power-armor fused with luminous turquoise-cyan Reduction Swarm crystal carapace plates (#7FE3E0) and woven emerald shoulder leaf-guards.
QUADRANTS:
- Top-Left (Ground Icon): 3/4 angled showcase icon of the Irontree Emerald Bio-Armor torso piece.
- Top-Right (Worn South - Front): Front-facing RimWorld chibi rounded-bell torso bio-armor sprite with sculpted ironwood plates and glowing emerald-cyan chest crystal.
- Bottom-Left (Worn East - Right Side Profile): Narrower right-facing side-profile RimWorld chibi torso bio-armor sprite with leaf-layered pauldron.
- Bottom-Right (Worn North - Back): Back-facing RimWorld chibi rounded-bell torso bio-armor sprite showing glowing emerald-cyan symbiotic dorsal pods.
```

## 3. `C:\Inheritance\Art\ArmorExpansionSheets\PowerSuits\ApexArmor_Forge.png`（炉の坩堝カタフラクト鎧）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld ENDGAME POWER-ARMOR TORSO sprites for ONE item ("Forge Crucible Cataphract Armor") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching Worn_Coat_Starmound.png silhouette (#1F2730 thick outline, 2-tone cel-shading). NO head, NO face, NO skin, NO hands, NO legs, NO mannequin, NO shadows, NO grid lines, NO text.
DESIGN: Massive juggernaut blackened-steel and riveted copper fortress power-armor with glowing ember-orange furnace vents, heavy hexagonal pauldrons, and a radiant cyan crystal reactor core (#7FE3E0) in the chest.
QUADRANTS:
- Top-Left (Ground Icon): 3/4 angled showcase icon of the Forge Crucible Cataphract Armor torso piece.
- Top-Right (Worn South - Front): Front-facing RimWorld chibi rounded-bell torso ultra-heavy armor sprite with blackened-steel plates, copper rivets, and cyan-ember chest core.
- Bottom-Left (Worn East - Right Side Profile): Narrower right-facing side-profile RimWorld chibi torso heavy armor sprite with thick copper-trimmed shoulder shield.
- Bottom-Right (Worn North - Back): Back-facing RimWorld chibi rounded-bell torso armor sprite showing twin copper exhaust pipes and glowing cyan-orange power furnace.
```

## 4. `C:\Inheritance\Art\ArmorExpansionSheets\PowerSuits\ApexArmor_Whitecrown.png`（白冠の白銀王装アーマー）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld ENDGAME POWER-ARMOR TORSO sprites for ONE item ("Whitecrown Sovereign Power-Armor") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching Worn_Coat_Starmound.png silhouette (#1F2730 thick outline, 2-tone cel-shading). NO head, NO face, NO skin, NO hands, NO legs, NO mannequin, NO shadows, NO grid lines, NO text.
DESIGN: Majestic frost-silver and pearl-white royal battle power-armor draped with snow-white fur collar trim, deep crimson heraldic tabard accents, and a faceted glowing cyan-and-ruby crystal chest crest (#7FE3E0).
QUADRANTS:
- Top-Left (Ground Icon): 3/4 angled showcase icon of the Whitecrown Sovereign Power-Armor torso piece.
- Top-Right (Worn South - Front): Front-facing RimWorld chibi rounded-bell torso royal armor sprite with silver plates, white fur collar, crimson sash, and cyan crystal crest.
- Bottom-Left (Worn East - Right Side Profile): Narrower right-facing side-profile RimWorld chibi torso royal armor sprite with sculpted silver pauldron and fur shoulder mantle.
- Bottom-Right (Worn North - Back): Back-facing RimWorld chibi rounded-bell torso royal armor sprite showing silver backplate, white fur shoulders, and crimson banner hem.
```

## 5. `C:\Inheritance\Art\ArmorExpansionSheets\PowerSuits\ApexArmor_Tidering.png`（潮環の深海耐圧アーマー）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld ENDGAME POWER-ARMOR TORSO sprites for ONE item ("Tidering Abyssal Pressure-Armor") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching Worn_Coat_Starmound.png silhouette (#1F2730 thick outline, 2-tone cel-shading). NO head, NO face, NO skin, NO hands, NO legs, NO mannequin, NO shadows, NO grid lines, NO text.
DESIGN: Sleek hydrodynamic sea-teal and pearl-white deep-sea power-armor accented with coral-gold trim and twin glowing turquoise-cyan Swarm-crystal hydro-stabilizer coils (#7FE3E0).
QUADRANTS:
- Top-Left (Ground Icon): 3/4 angled showcase icon of the Tidering Abyssal Pressure-Armor torso piece.
- Top-Right (Worn South - Front): Front-facing RimWorld chibi rounded-bell torso sleek sea-teal and pearl armor sprite with glowing turquoise chest stabilizers.
- Bottom-Left (Worn East - Right Side Profile): Narrower right-facing side-profile RimWorld chibi torso sleek marine armor sprite with coral-gold shoulder fin.
- Bottom-Right (Worn North - Back): Back-facing RimWorld chibi rounded-bell torso marine armor sprite showing twin glowing turquoise hydro-thruster cylinders.
```

## 6. `C:\Inheritance\Art\ArmorExpansionSheets\PowerSuits\ApexArmor_Skymark.png`（空標の天球機動アーマー）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld ENDGAME POWER-ARMOR TORSO sprites for ONE item ("Skymark Astrolabe Recon-Armor") on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching Worn_Coat_Starmound.png silhouette (#1F2730 thick outline, 2-tone cel-shading). NO head, NO face, NO skin, NO hands, NO legs, NO mannequin, NO shadows, NO grid lines, NO text.
DESIGN: Ultralight ivory-alloy, sage-olive, and gleaming brass aerospace recon power-armor featuring crisp aerodynamic shoulder wings and a glowing cyan optical-crystal reactor ring (#7FE3E0) on the chest.
QUADRANTS:
- Top-Left (Ground Icon): 3/4 angled showcase icon of the Skymark Astrolabe Recon-Armor torso piece.
- Top-Right (Worn South - Front): Front-facing RimWorld chibi rounded-bell torso sleek ivory-and-brass recon armor sprite with glowing cyan triangular chest core.
- Bottom-Left (Worn East - Right Side Profile): Narrower right-facing side-profile RimWorld chibi torso sleek aerospace armor sprite with olive-and-brass shoulder wing.
- Bottom-Right (Worn North - Back): Back-facing RimWorld chibi rounded-bell torso aerospace armor sprite showing compact brass gyro-pack with glowing cyan stabilization vents.
```
