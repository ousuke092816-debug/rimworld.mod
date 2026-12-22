# Codex CLI アート生成仕様書：赤ちゃん・子供専用アート 12 シート（6種族幼い顔 6枚 ＋ 6文化おくるみ 6枚）

## 目的
RimWorld 1.7 MOD「継承圏（Inheritance Sphere）」の **赤ちゃん（0〜2歳）・子供（3〜12歳）** の描画を完全オリジナル化する。
1アイテム／1種族＝1枚の **2×2 グリッド（1024×1024 PNG・完全白背景 `#FFFFFF`）** で生成し、南・東・北の 3 方向でデザイン・肌色・線画・塗りを 100% 一致させる。

## 出力先（厳守）
1. **6種族 幼い顔（赤ちゃん・子供用）6シート** → `C:\Inheritance\Art\BabyChildSheets\Faces\`
   - `ChildFace_Starmound.png`
   - `ChildFace_Irontree.png`
   - `ChildFace_Forge.png`
   - `ChildFace_Whitecrown.png`
   - `ChildFace_Tidering.png`
   - `ChildFace_Skymark.png`
2. **6文化 赤ちゃんおくるみ（Swaddle）6シート** → `C:\Inheritance\Art\BabyChildSheets\Swaddles\`
   - `Swaddle_Starmound.png`
   - `Swaddle_Irontree.png`
   - `Swaddle_Forge.png`
   - `Swaddle_Whitecrown.png`
   - `Swaddle_Tidering.png`
   - `Swaddle_Skymark.png`

---

## 共通アートルール（厳守）
- **キャンバス**: `1024×1024` PNG、厳密な **2×2 グリッド**（各セル `512×512`）、**枠線・格子線・文字・ラベル・影・床は一切描かない**。
- **背景**: 純白 `#FFFFFF`（完全フラット・グラデーション禁止・ドロップシャドウ禁止）。
- **画風**: 既存の継承圏アニメ chibi / RimWorld 高精細 2D スプライト調（くっきりした暗めの輪郭線、柔らかいセルシェーディング、高彩度で視認性が高い）。
- **色見本参照**: 各シート生成時は必ず対応する種族の既存大人顔 PNG（`C:\Inheritance\Art\Processed\Textures\Inheritance\Species\<culture>\Head\Female_AverageNormal_south.png`）を参照し、**肌色・瞳の色・種族固有の頬紋様を 100% 同一トーン**に揃えること！

---

## Part 1：6種族 幼い顔 6シート（`Art\BabyChildSheets\Faces\`）

### 2×2 セル配置（全6枚共通・厳守）
- **左上（Top-Left）**: **子供顔・南（正面 / South）** — 可愛らしい 5〜8 歳児の正面アニメ顔（丸みのある柔らかい頬、大きめのキラキラした瞳、小さな鼻と優しい笑顔、**完全な坊主頭・髪は一切描かない**）。
- **右上（Top-Right）**: **子供顔・東（右向き横顔 / East）** — 左上と完全一致する右向き（→）の横顔。丸い頬と小さな鼻先、大きな瞳、**髪なし（坊主）**。
- **左下（Bottom-Left）**: **子供顔・北（後ろ頭 / North）** — 左上と完全一致する丸い後頭部（肌色一色＋柔らかい立体陰影、**髪なし**）。
- **右下（Bottom-Right）**: **赤ちゃん顔・南（正面 / Baby South）** — 0〜2 歳児のさらにぷっくりしたほっぺ・ほんのり桃色のチーク・くりくりした大きな瞳の可愛い乳児正面顔（**髪なし**）。

### 重要制約（重ね合わせ破綻防止）
- **髪・帽子・服・首より下の胴体は絶対に描かない**（頭部のみを各セル中央に配置）。
- **鉄樹・白冠・潮環・空標は「突き出た耳・角・ヒレ・葉」を描かない**（ゲーム内で種族パーツ `INH_Features_*` が別レイヤーで自動描画されるため、二重耳・二重角を防ぐため通常の丸い頭部輪郭のみにする）。
- 頭のサイズと縦横比は各セル内で **60〜68% 程度の均一な丸みのある chibi 頭** に統一する。

### 6種族の肌色・瞳・特徴仕様
1. `ChildFace_Starmound.png`（星墓の民 / Starmound）
   - 参照: `Species\starmound\Head\Female_AverageNormal_south.png`
   - 肌: 滑らかな深みのあるダークブラウン／黒曜石肌。頬に小さく繊細な**金継ぎ風の細い金色ライン**。
   - 瞳: 澄んだ黄金色（アンバーゴールド）の大きな瞳。穏やかで聡明な表情。
2. `ChildFace_Irontree.png`（鉄樹の民 / Irontree）
   - 参照: `Species\irontree\Head\Female_AverageNormal_south.png`
   - 肌: 健康的な明るい暖色ベージュ肌。頬にうっすら自然のそばかす／柔らかいチーク。
   - 瞳: 新緑のような鮮やかなエメラルドグリーンの大きな瞳。元気で優しい笑顔。
3. `ChildFace_Forge.png`（炉の民 / Forge）
   - 参照: `Species\forge\Head\Female_AverageNormal_south.png`
   - 肌: 温かみのある健康的なテラコッタ／小麦〜銅褐色肌。こめかみ〜頬端に小さな幾何学ダーク紋様（控えめに）。
   - 瞳: 燃える琥珀色・オレンジゴールドの大きな瞳。きりっとしつつも愛らしい子ども顔。
4. `ChildFace_Whitecrown.png`（白冠の民 / Whitecrown）
   - 参照: `Species\whitecrown\Head\Female_AverageNormal_south.png`
   - 肌: 雪のように透き通った色白ポーセリン肌＋ほんのり紅潮した柔らかい頬。
   - 瞳: 澄んだルビーレッド〜ガーネット色の大きな瞳。上品で愛らしい表情（※角・獣耳は別レイヤー描画なので描かない）。
5. `ChildFace_Tidering.png`（潮環の民 / Tidering）
   - 参照: `Species\tidering\Head\Female_AverageNormal_south.png`
   - 肌: 淡いアクアブルー／真珠青肌。頬に小さな淡い青緑の光の斑点（または小さな潮紋）。
   - 瞳: 透明感のあるシアン／アクアマリン色の大きな瞳。好奇心いっぱいの愛らしい笑顔（※エラ耳は別レイヤー描画なので描かない）。
6. `ChildFace_Skymark.png`（空標の民 / Skymark）
   - 参照: `Species\skymark\Head\Female_AverageNormal_south.png`
   - 肌: 淡いラベンダーアイボリー／薄紫白肌。目尻の横に控えめな細い銀紫の風紋。
   - 瞳: 透き通るアメジスト紫＋金色のハイライトの大きな瞳。優しくて夢見がちな表情（※エルフ耳は別レイヤー描画なので描かない）。

---

## Part 2：6文化 赤ちゃんおくるみ（Swaddle）6シート（`Art\BabyChildSheets\Swaddles\`）

### 2×2 セル配置（全6枚共通・厳守）
- **左上（Top-Left）**: **おくるみ・南（正面 / South）** — ふんわり布で包まれた丸みのある縦長楕円のおくるみ本体（**頭・顔・手足は一切描かない**。上端に首元が開いた折り返し襟があり、そこに赤ちゃんの頭がちょこんと乗る構造）。
- **右上（Top-Right）**: **おくるみ・東（右向き側面 / East）** — 左上と完全一致する右向き（→）側面のおくるみ。
- **左下（Bottom-Left）**: **おくるみ・北（背面 / North）** — 左上と完全一致する背面のおくるみ（結び目や刺繍の裏側）。
- **右下（Bottom-Right）**: **おくるみ・南（別模様／予備正面）** — 左上と同じシルエット・色調のふんわりした正面おくるみ。

### 重要制約
- **頭・顔・髪の毛・ゆりかご・枕は絶対に描かない**（布のおくるみ本体のみ）。
- シルエットは RimWorld の赤ちゃんおくるみ（ふっくらした小判型／卵型の布包み）に合わせ、どの向きでも可愛く丸みのあるコンパクトな形状にする。

### 6文化のおくるみデザイン仕様
1. `Swaddle_Starmound.png`（星墓）: 深い藍黒（オブシディアンネイビー）の柔らかい織布に、金色の小さな星と月・金糸の縁取り刺繍、金の留め結び。
2. `Swaddle_Irontree.png`（鉄樹）: 温かな生成りクリームと森の若草色（セージ／エメラルド）の二重布、小さな若葉と蔦の刺繍、木の実ボタン風リボン。
3. `Swaddle_Forge.png`（炉）: 柔らかなチャコールスレート布に、温かい銅橙（アンバーオレンジ）のキルト縫い目と小さな太陽／歯車風の可愛い刺繍、もこもこ縁取り。
4. `Swaddle_Whitecrown.png`（白冠）: ふわふわの真っ白な雪毛ファー襟付きパールホワイト布、深紅（クリムゾン）と金糸の王冠・雪結晶刺繍、小さな赤いリボン。
5. `Swaddle_Tidering.png`（潮環）: 清潔なパールホワイトと爽やかなティール（青緑）の波模様ボーダー布、小さな貝殻・珊瑚モチーフの留め具と水色リボン。
6. `Swaddle_Skymark.png`（空標）: 淡いアイボリーとシャンパンゴールド・薄ミントの羽根模様キルト布、小さな翼と羅針盤の金刺繍、ふんわりした雲襟。

---

## 完了条件
- 合計 **12 枚** の `1024×1024` PNG が指定フォルダに揃っていること：
  - `C:\Inheritance\Art\BabyChildSheets\Faces\`（6枚）
  - `C:\Inheritance\Art\BabyChildSheets\Swaddles\`（6枚）
- 全シートで白背景・枠線なし・文字なし・頭/おくるみ単体描画であること。
