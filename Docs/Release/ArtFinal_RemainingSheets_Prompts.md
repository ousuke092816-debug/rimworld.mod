# 最終アート残り 16 シート ドロップイン生成プロンプト集

## 進捗状況（2026-12-20）
- **完了・実機目視済み**：
  - 6 種族 頭部＆胴体（72 PNG）＋固有アイテム/建築/武器（60 PNG）＋世界地図アイコン（10 PNG）
  - **6 種族 固有装備 着用用スプライト（117 PNG）**（`wornGraphicPath`・`renderSkipFlags` 配線済・実画面目視済）
  - **《還元群》8 体 南向きトップダウン 3/4 アート（8 PNG）**（全 12 PawnKindDef 配線済・実画面目視済）
- **残り 16 シート（Antigravity 内蔵画像生成クォータ回復後に自動生成、または Web Gemini / ChatGPT で先取り投入可能）**：
  1. **《還元群》東向き・北向き 4 シート** → 保存先：`C:\Inheritance\Art\SwarmSheets\`
     - `Swarm_East_C.png`（または `.jpg`）
     - `Swarm_East_D.png`
     - `Swarm_North_E.png`
     - `Swarm_North_F.png`
  2. **6 種族専用アニメ髪型 16 種 × 3 方向（計 12 シート）** → 保存先：`C:\Inheritance\Art\HairSheets\`
     - 南（正面）：`S1.png` / `S2.png` / `S3.png` / `S4.png`
     - 東（右向き側面）：`E1.png` / `E2.png` / `E3.png` / `E4.png`
     - 北（背面）：`N1.png` / `N2.png` / `N3.png` / `N4.png`

保存後、以下の 1 コマンド（または「入ったよ」のひと言）で自動切り出し・透過デフリンジ・頭頂アライン・XML 配線・2番方式実画面撮影まで一括実行されます：
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\ArtPipeline\Import-ArtDropIn.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Stage-Mod175036.ps1 -OutputRoot C:\Inheritance\work\s12cs -SkipPackExport
```

---

## パート 1：《還元群》東向き・北向き 4 シート

### `Swarm_East_C`（東向き右プロフィール：Glider / Ingestor / MembraneShield / PressureSpitter）
> Generate a 1024x1024 2x2 grid of 4 isolated 2D top-down 3/4 RimWorld game sprites in RIGHT-FACING EAST side profile on a 100% pure flat solid white background (#FFFFFF) with generous white margins. Style: runaway ancient terraforming bio-mineral organisms ("Reduction Swarm"), translucent pearl-ivory bio-membranes (#F2EFE6), layered slate-blue mineral carapace plates (#5B6F82/#3D4E5E), subtle pale cyan nutrient veins (#7FE3E0), crisp thick uniform dark charcoal-slate outline (#1F2730), clean cel-shading. NO horror, NO gore, NO insect legs, NO metal robot parts, NO grid lines, NO text, NO labels, NO cast shadows.
> Top-Left: Glider facing RIGHT (pointed slate-blue prow right, swept-back pearl-ivory membrane wings left).
> Top-Right: Ingestor facing RIGHT (radial mineral grinding mouth right, bloated translucent ivory fluid sac behind left with cyan veins).
> Bottom-Left: MembraneShield facing RIGHT (tall curved multi-layered pearl-white shield upright on the right, braced by arched slate-blue struts).
> Bottom-Right: PressureSpitter facing RIGHT (bulbous pressurized dorsal sac glowing cyan on upper back left, feeding thick slate-blue calcified nozzle pointing right).

### `Swarm_East_D`（東向き右プロフィール：HardenedShell / Carrier / NodeCommander / GreatReductionBed）
> Same exact style, pure white #FFFFFF background, 1024x1024 2x2 grid, RIGHT-FACING EAST profile, generous margins, NO grid lines/text/shadows/horror/insects/robots.
> Top-Left: HardenedShell facing RIGHT (blunt slate-blue layered hexagonal mineral ram prow right, overlapping armor plates sloping back left with cyan ivory seams).
> Top-Right: Carrier facing RIGHT (elongated pearlescent body carrying four chained translucent ivory fluid tanks in slate-blue cradles with cyan tubes).
> Bottom-Left: NodeCommander facing RIGHT (tall crown of slate-blue resonant crystals above a glowing cyan-ivory orb, draped pearl membrane fins trailing left).
> Bottom-Right: GreatReductionBed angled 3/4 side-top view (spreading circular calcified ivory membrane mat with intake vents, cyan ducts, and central domed slate-blue mother nest).

### `Swarm_North_E`（北向き背面：Glider / Ingestor / MembraneShield / PressureSpitter）
> Same exact style, pure white #FFFFFF background, 1024x1024 2x2 grid, BACK VIEW FACING NORTH (pointing upward), generous margins, NO grid lines/text/shadows/horror/insects/robots.
> Top-Left: Glider from behind facing UP (swept-back pearl-ivory membrane wings, tapered slate-blue dorsal ridge and tail fin).
> Top-Right: Ingestor from behind facing UP (plump translucent ivory nutrient sac filling rear with branching cyan veins, slate-blue shoulder plates).
> Bottom-Left: MembraneShield from behind facing UP (rear of arched slate-blue mineral brace frame supporting wide curved pearl-white shield across top edge).
> Bottom-Right: PressureSpitter from behind facing UP (bulbous pearlescent dorsal sac glowing cyan in foreground, nozzle tip peeking upward).

### `Swarm_North_F`（北向き背面：HardenedShell / Carrier / NodeCommander / GreatReductionBed）
> Same exact style, pure white #FFFFFF background, 1024x1024 2x2 grid, BACK VIEW FACING NORTH (pointing upward), generous margins, NO grid lines/text/shadows/horror/insects/robots.
> Top-Left: HardenedShell from behind facing UP (broad layered slate-blue mineral back shell with recessed cyan-glowing ivory vents).
> Top-Right: Carrier from behind facing UP (symmetrical rear view of paired translucent ivory tanks in slate-blue cradles with cyan conduits).
> Bottom-Left: NodeCommander from behind facing UP (tall fan crown of slate-blue crystals framing glowing cyan core from behind, draped pearl membrane trails).
> Bottom-Right: GreatReductionBed from behind/top-down 3/4 view (circular calcified ivory membrane base, radial mineral ducts, central slate-blue mother dome).

---

## パート 2：6 種族専用アニメ髪型 16 種 × 3 方向（12 シート）

共通ルール（全 12 シート厳守）：
- **1024×1024 2×2 グリッド、純白 `#FFFFFF` 背景、各マスに広い余白**。
- **顔・目・鼻・口・耳・肌・首・肩・マネキン頭部は一切描かない（髪パーツ単体・カツラ状、顔が入る中央下部は白く空ける）**。
- **RimWorld の髪色乗算に対応するため、ニュートラルな明銀灰セル塗り（`#DCE0E6` ベース／影 `#9099A8`／天使の輪ハイライト `#FFFFFF`）＋くっきり太めの濃スレート主線 `#1F2730`**。

| グループ | Top-Left | Top-Right | Bottom-Left | Bottom-Right |
|---|---|---|---|---|
| **1 (`S1/E1/N1`)** | `H01` 星墓・女（長髪ストレート＋こめかみ三つ編み） | `H02` 星墓・男（長め前髪知的ショート） | `H03` 鉄樹・女（豊かウェーブ＋高め編み込みお団子） | `H04` 鉄樹・男（ワイルドなミディアムウルフ） |
| **2 (`S2/E2/N2`)** | `H05` 炉・女（高めポニーテール＋元気な跳ね前髪） | `H06` 炉・男（精悍スパイキー短髪） | `H07` 白冠・女（優雅なハーフアップ＋内巻きカール） | `H08` 白冠・男（上品なセンター分けミディアム） |
| **3 (`S3/E3/N3`)** | `H09` 潮環・女（軽やか外ハネボブ＋サイド結び） | `H10` 潮環・男（爽やかレイヤーショート） | `H11` 空標・女（軽快ツインテール／低めツーサイドアップ） | `H12` 空標・男（アシンメトリー流線形ショート） |
| **4 (`S4/E4/N4`)** | `H13` 儀礼（編み込み冠ヘア） | `H14` 汎用（清潔なショートボブ） | `H15` 長髪（低め一つ結び） | `H16` 柔髪（ふんわりカール） |

> 英語プロンプト雛形（各 `S1..S4` = FRONT SOUTH / `E1..E4` = RIGHT SIDE EAST / `N1..N4` = BACK NORTH に差し替えて使用）：
> `Generate a 1024x1024 2x2 grid of 4 isolated 2D anime RimWorld game HAIR-ONLY WIG sprites in [FRONT SOUTH / RIGHT SIDE EAST / BACK NORTH] view on a 100% pure flat solid white background (#FFFFFF) with generous white margins. Neutral silver-gray cel-shading (#DCE0E6 base, #9099A8 shadow, #FFFFFF glossy anime highlight band) so the game engine can tint hair colors cleanly, with crisp uniform thick dark charcoal-slate outline (#1F2730). STRICT NEGATIVES: NO face, NO eyes, NO nose, NO mouth, NO ears, NO skin, NO neck, NO shoulders, NO body, NO mannequin head, NO grid lines, NO borders, NO text, NO shadows; leave an empty white oval where the face sits. Quadrants: [Top-Left / Top-Right / Bottom-Left / Bottom-Right from table above].`
