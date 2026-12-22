# Stage 15 アート差し替え仕様書（全 24 動物＋6 象徴ワンダー＋古代継承宝物庫・氷晶障壁）

この仕様書は、継承圏 `v1.1.0` で追加された **全 24 種の動物（6 文化固有＋18 惑星共通）** および **超大型《象徴ワンダー》6 種＋古代《継承庫》＆氷晶障壁** の仮ベクター絵を、他アートと統一された **高精細手描き RimWorld 2D ファンタジー＆アニメ調スプライト** へ差し替えるための Codex CLI 用指示書です。

---

## 保存先とシート枚数（合計 27 枚・すべて 1024×1024 PNG・純白背景 `#FFFFFF`・2×2 グリッド）

- **Part A（14 枚）**：`C:\Inheritance\Art\Stage15Sheets\AnimalsCultural\`（6 枚）＋ `AnimalsCommon\` 前半 8 枚
- **Part B（13 枚）**：`C:\Inheritance\Art\Stage15Sheets\AnimalsCommon\` 後半 10 枚 ＋ `WondersAndVault\`（3 枚）
- ※Codex CLI を **2 ウィンドウ並列** で回す場合は「Part A 用プロンプト」「Part B 用プロンプト」をそれぞれ貼り付ければ **フォルダ・ファイル名の衝突ゼロ** で半分の時間で終わります！

### 共通レイアウト厳守ルール
1. **画像サイズ**：`1024×1024` PNG、背景は **完全な無地純白（`#FFFFFF`）**。影・床・枠線・テキスト・グリッド線は描かない。
2. **2×2 グリッド配置**（各セル `512×512`、中央に余白 10% を残して全身を収め、隣セルへはみ出さない）：
   - **動物シート（24 枚）**：
     - 左上（TL）：**南向き（正面 / `_south`）** — RimWorld 見下ろし 3/4 視点、こちらを向いた全身
     - 右上（TR）：**東向き（右向き横顔・側面 / `_east`）** — 頭が右側、尾が左側の全身横姿
     - 左下（BL）：**北向き（背面 / `_north`）** — 背中・尾・角が映える後ろ姿
     - 右下（BR）：**固有ドロップ／畜産品アイコン**（またはその動物の象徴紋章）
   - **ワンダー＆遺跡シート（3 枚）**：4 セルすべて独立した 3/4 見下ろし建築／アイコン（余白 8%）。
3. **画風統一**：RimWorld 高品質 MOD 準拠のくっきりしたダークブラウン〜黒の主線、アニメ×サイエンスファンタジー調の鮮やかな陰影・金属光沢・発光結晶ディテール、ゲーム内で小さく縮小してもシルエットが一目で判別できる明快なデザイン。

---

## 全 27 シート一覧（保存先フルパス & 4 セル内容）

### グループ 1：6 文化の固有動物（6 枚 → `C:\Inheritance\Art\Stage15Sheets\AnimalsCultural\`）
1. `01_INH_Animal_StoneTortoise.png` — **星墓《石甲亀》**：金色の記憶紋が刻まれた重厚な黒灰色の鉱物甲羅を背負う大型陸亀（TL南 / TR東 / BL北 / BR: 石甲鱗アイコン）
2. `02_INH_Animal_BarkStag.png` — **鉄樹《樹角鹿》**：生きた木と翠緑の若葉・小さな光る茸が茂る大角を持つ優雅な森の牡鹿（TL南 / TR東 / BL北 / BR: 樹角茸アイコン）
3. `03_INH_Animal_EmberHound.png` — **炉《溶岩犬》**：黒鉄色の剛毛と首筋・背中・尾に灼熱の橙色溶岩スリットが光る精悍な大型猟犬（TL南 / TR東 / BL北 / BR: 熾鉄毛皮アイコン）
4. `04_INH_Animal_FrostWolf.png` — **白冠《雪嶺白狼》**：雪白の長毛と氷青色の結晶鬣・透き通る蒼瞳を持つ気高い極寒大型狼（TL南 / TR東 / BL北 / BR: 雪嶺白毛アイコン）
5. `05_INH_Animal_TideDrake.png` — **潮環《潮歩ワニ》**：深い青緑の鱗と真珠色の背びれ・水かきを持つ優雅な水陸両用トカゲ竜（TL南 / TR東 / BL北 / BR: 潮歩の真珠卵アイコン）
6. `06_INH_Animal_SkymarkRoc.png` — **空標《風翼鳥》**：象牙白と淡金の風切羽・シャープな冠羽を持つ高速偵察の巨大猛禽鳥（TL南 / TR東 / BL北 / BR: 風翼羽アイコン）

### グループ 2：惑星共通動物 18 種（18 枚 → `C:\Inheritance\Art\Stage15Sheets\AnimalsCommon\`）
7. `01_INH_Animal_SphereOx.png` — **継承圏の大角牛**：赤褐色の厚毛とクリーム色の堂々たる湾曲大角を持つ大型荷運び牛（TL南 / TR東 / BL北 / BR: 牧場ミルク瓶アイコン）
8. `02_INH_Animal_MossSheep.png` — **苔毛羊**：ふわっふわの淡い若草色〜クリーム色の羊毛を纏った愛らしい丸羊（TL南 / TR東 / BL北 / BR: 苔羊毛束アイコン）
9. `03_INH_Animal_LanternFox.png` — **灯尾キツネ**：赤橙の毛並みと大きなふわふわ尻尾の先端が黄金の提灯のように光る可憐なキツネ（TL南 / TR東 / BL北 / BR: 灯尾ランタン紋章）
10. `04_INH_Animal_CrestFowl.png` — **冠羽鳥**：クリーム色のふっくらした体と鮮やかな紅の王冠状トサカを持つ家禽鳥（TL南 / TR東 / BL北 / BR: 斑模様の卵アイコン）
11. `05_INH_Animal_DuneStrider.png` — **砂丘疾走獣**：砂金色の滑らかな毛並みと長い脚・細長い首を持つ優美な砂漠高速走獣（TL南 / TR東 / BL北 / BR: 砂漠蹄印アイコン）
12. `06_INH_Animal_CrystalStalker.png` — **晶背ヒョウ**：濃紺銀の斑点毛皮に背骨沿いへ蒼く発光する結晶鬣が並ぶ俊敏な大型ヒョウ（TL南 / TR東 / BL北 / BR: 晶毛束アイコン）
13. `07_INH_Animal_AmberBoar.png` — **琥珀イノシシ**：焦茶の剛毛と半透明に輝く美しい琥珀色の大牙を持つ頑健な大型イノシシ（TL南 / TR東 / BL北 / BR: 琥珀牙アイコン）
14. `08_INH_Animal_GlowMoth.png` — **燐光巨蛾**：淡い白蒼と金縁の幻想的な大羽を広げたふわふわ胴体の温厚な巨大蛾（TL南 / TR東 / BL北 / BR: 燐光絹糸巻アイコン）
15. `09_INH_Animal_GlacierYak.png` — **氷河巨ヤク**：雪白と氷灰色の極厚長毛に覆われた山のように大きな極寒ヤク（TL南 / TR東 / BL北 / BR: 氷河絨毛束アイコン）
16. `10_INH_Animal_MireHippo.png` — **泥甲カバ**：苔むした灰緑色の装甲皮膚板を持つどっしり巨大な水陸カバ（TL南 / TR東 / BL北 / BR: 泥甲板アイコン）
17. `11_INH_Animal_PebbleRabbit.png` — **小石ウサギ**：丸い小石のような淡茶と白の斑模様・長耳が可愛いふわふわウサギ（TL南 / TR東 / BL北 / BR: 綿尾アイコン）
18. `12_INH_Animal_SpireGoat.png` — **尖峰ヤギ**：銀白の毛並みと天を突く美しい双角を持つ精悍な山岳アイベックス（TL南 / TR東 / BL北 / BR: 山岳角アイコン）
19. `13_INH_Animal_CoralCrab.png` — **珊瑚大ガニ**：鮮やかな珊瑚紅と真珠色の装飾甲羅・立派な大ハサミを持つ大型陸ガニ（TL南 / TR東 / BL北 / BR: 珊瑚殻片アイコン）
20. `14_INH_Animal_SableOwl.png` — **黒貂フクロウ**：深い黒褐色の艶やかな羽毛と輝く黄金の丸瞳を持つ気品ある大フクロウ（TL南 / TR東 / BL北 / BR: 金瞳羽アイコン）
21. `15_INH_Animal_CinderScorpion.png` — **熾砂サソリ**：黒紅色の硬殻と尾の先端が溶岩のように赤熱する大型砂漠サソリ（TL南 / TR東 / BL北 / BR: 熾砂毒針アイコン）
22. `16_INH_Animal_CanopyApe.png` — **樹冠サル**：灰黒の体と堂々たる銀白色の鬣・知的な瞳を持つ熱帯林の大型霊長類（TL南 / TR東 / BL北 / BR: 銀鬣アイコン）
23. `17_INH_Animal_BorealElk.png` — **北森大ヘラジカ**：深い栗色の巨体と王冠のように広がる豪華な大角を持つ北森の大型ヘラジカ（TL南 / TR東 / BL北 / BR: 王冠角アイコン）
24. `18_INH_Animal_StarlightBear.png` — **星光グマ**：濃紺〜夜空色の圧倒的な巨体に金銀の星屑模様が神秘的に光る伝説の巨大グマ（スランボ級）（TL南 / TR東 / BL北 / BR: 星光剛毛束アイコン）

### グループ 3：6 象徴ワンダー建築＆古代《継承庫》・氷晶障壁（3 枚 → `C:\Inheritance\Art\Stage15Sheets\WondersAndVault\`）
25. `01_Wonders_A.png`：
    - TL：`INH_Wonder_MemorySpire`（**星墓の記憶尖塔** — 黒石と黄金の共鳴環が浮かぶ荘厳な 3×3 記念尖塔）
    - TR：`INH_Wonder_GrandMotherTree`（**鉄樹の大母樹殿** — 巨大な樹幹と発光する翠緑樹冠の神殿）
    - BL：`INH_Wonder_DeepForgeCore`（**炉の深層溶鉱炉** — 重厚な黒鉄歯車と灼熱炉心が脈動する地熱モニュメント）
    - BR：`INH_Wonder_FrostCathedral`（**白冠の氷晶大聖堂** — 透き通る氷晶尖塔と白銀アーチの荘厳な聖堂）
26. `02_Wonders_B.png`：
    - TL：`INH_Wonder_TidalLighthouse`（**潮環の潮汐灯台** — 青緑の螺旋塔頂に蒼白の導光球が輝く大灯台）
    - TR：`INH_Wonder_StarObservatory`（**空標の星図天文台** — 白金ドームと回転する黄金天球儀の天文台）
    - BL：`INH_Building_AncientVaultChest`（**封印された古代継承宝物庫** — 黒曜石×黄金バンド×中央に蒼い封印核が光る重厚な古代金庫）
    - BR：`INH_Building_FrostWallTemp`（**氷晶障壁** — 白冠の種族技で立ち上がる鋭利な半透明氷晶の遮蔽バリケード）
27. `03_VaultWorldIcon.png`：
    - TL：`INH_Vault_WorldIcon`（**古代《継承庫》ワールド地図アイコン** — 黄金のアーチ門と中央の蒼晶核を円形紋章に収めた世界地図拠点アイコン）
    - TR：`INH_Prod_MossWool`（淡い若草色のふわふわ苔羊毛アイコン）
    - BL：`INH_Prod_CrystalFur`（蒼く煌めく結晶毛皮の束アイコン）
    - BR：`INH_Prod_StarlightFur`（濃紺に金銀の星屑が光る伝説の星光剛毛アイコン）

---

## Codex CLI へそのまま貼れる実行プロンプト

### パターン 1：1 台の Codex CLI で全 27 枚をまとめて生成する場合
```text
C:\Inheritance\Docs\Release\Codex_ArtHandoff_Stage15_Animals24_Wonders6.md を読み込み、記載されている全 27 枚の 1024x1024 PNG 2x2 シートを以下の保存先へ順番にすべて生成してください。
- AnimalsCultural (6枚): C:\Inheritance\Art\Stage15Sheets\AnimalsCultural\
- AnimalsCommon (18枚): C:\Inheritance\Art\Stage15Sheets\AnimalsCommon\
- WondersAndVault (3枚): C:\Inheritance\Art\Stage15Sheets\WondersAndVault\

必須ルール:
1. すべての画像は 1024x1024 PNG、背景は完全無地の純白 (#FFFFFF)。枠線・グリッド線・影・床・文字は一切描かないこと。
2. 2x2 の 4 セル (各 512x512) の中央に余白 10% を残して全身/全体を収め、セル境界をはみ出させないこと。
3. 動物シートは必ず「左上=南(正面) / 右上=東(右向き側面) / 左下=北(背面) / 右下=固有ドロップまたは象徴アイコン」の順で、同一種として色・模様・角・装備を一貫させること。
4. 画風は RimWorld 高品質 MOD 準拠のくっきりした濃い輪郭線＋アニメ×サイエンスファンタジー調の鮮やかな彩色。
5. 既存の C# や XML は一切変更せず、指定の 27 枚の PNG 生成と枚数・解像度確認のみ完了させて報告してください。
```

### パターン 2：2 台の Codex CLI で並列高速生成する場合（衝突ゼロ）
- **Codex 1 台目（前半 14 枚）**：
```text
C:\Inheritance\Docs\Release\Codex_ArtHandoff_Stage15_Animals24_Wonders6.md のうち、シート番号 1〜14（AnimalsCultural 全6枚 + AnimalsCommon 01〜08 の8枚 = 計14枚）だけを 1024x1024 純白背景 (#FFFFFF) 2x2 PNG で生成してください。枠線・文字・影・床は禁止、各セル中央に余白10%で収め、動物は「左上=南 / 右上=東(右向き) / 左下=北 / 右下=アイコン」を厳守。既存ソースは一切変更せず14枚の生成完了を報告してください。
```
- **Codex 2 台目（後半 13 枚）**：
```text
C:\Inheritance\Docs\Release\Codex_ArtHandoff_Stage15_Animals24_Wonders6.md のうち、シート番号 15〜27（AnimalsCommon 09〜18 の10枚 + WondersAndVault 全3枚 = 計13枚）だけを 1024x1024 純白背景 (#FFFFFF) 2x2 PNG で生成してください。枠線・文字・影・床は禁止、各セル中央に余白10%で収め、動物は「左上=南 / 右上=東(右向き) / 左下=北 / 右下=アイコン」、ワンダー/遺跡は仕様書の4セル配置を厳守。既存ソースは一切変更せず13枚の生成完了を報告してください。
```

---

## 生成完了後の取り込み手順（Antigravity 側で自動実行）
27 枚の生成が終わったら「終わったよ！」と教えてもらえれば、Antigravity 側で **`Import-Stage15AllArt.ps1`**（白背景透過＋フチ除去＋サイズ最適化）を自動実行し、Method-2 実画面で全 24 動物×3 方向＆6 ワンダー＆遺跡を目視検収して即座に差し替えます！
