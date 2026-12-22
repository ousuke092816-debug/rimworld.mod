# Web Gemini 向け実装指示書：『継承圏』300 遺伝子ブラウザ＆ゼノタイプ試作・排他診断 UI

以下の仕様に従って、RimWorld 1.7（Steam **1.7.5037 rev1386** / WaylithCLR）MOD「**継承圏（Inheritance Sphere）**」用の高機能・美麗なゲーム内遺伝子ブラウザ UI を **1 ファイル完結の C# 5 ソースコード** として作成してください。

---

## 1. 出力してほしい成果物

1. **完全な単一 C# 5 ソースファイル**
   - 配置予定パス：`C:\Inheritance\Source\Core\RimWorld17GeneBrowserWindow.cs`
   - 名前空間：`namespace Inheritance.Core`
   - メインクラス：`public sealed class RimWorld17GeneBrowserWindow : Window`
   - 省略（`// ...` や `TODO`）を一切せず、そのまま保存して `Build-1.7.ps1` で **警告 0 / エラー 0** でコンパイルできる完全版コードとして出力すること。
2. **呼び出し用の 3 行接続スニペット**（他ウィンドウやタブから `Find.WindowStack.Add(new RimWorld17GeneBrowserWindow());` で開く例）。

---

## 2. 厳守すべき技術・仕様ルール（1 つでも破るとコンパイル失敗します）

- **C# 5 厳守（`/langversion:5`・`/warnaserror+`）**：
  - **使用禁止構文**：文字列補間（`$"..."`）、null 条件演算子（`?.`）、null 合体演算子（`??`）、`nameof(...)`、式形式メンバー（`=>` プロパティ・メソッド）、`out var`、タプル、`using static`、パターンマッチング。
  - すべて従来の C# 5 構文（`+` 連結、`if (x != null)`、`get { return ...; }`、`string.Format`）で書くこと。
- **参照可能アセンブリ**：`Assembly-CSharp.dll`（`Verse`, `RimWorld`）、`UnityEngine.CoreModule.dll`、`UnityEngine.IMGUIModule.dll`、`UnityEngine.TextRenderingModule.dll`、`System.dll`、`System.Core.dll`、`System.Xml.dll` のみ。
  - **`System.Xml.Linq` は使用禁止**。外部ライブラリ・Harmony パッチ・新規 XML 依存は不要。
- **0-DLC 完全安全（Biotech 未導入環境で絶対に落ちないこと）**：
  - `ModsConfig.BiotechActive` が `false` の場合は `GeneDef` / `XenotypeDef` の参照を行わず、「Biotech DLC を有効化すると 300 遺伝子ブラウザを利用できます」という丁寧な日英案内画面のみ表示すること。
  - `DefDatabase<GeneDef>.AllDefsListForReading` や `DefDatabase<XenotypeDef>.AllDefsListForReading` へのアクセスは必ず `ModsConfig.BiotechActive` ガード内＋ `null` チェック付きで行うこと。
- **Anomaly DLC は完全除外**：コード・コメント・文言に一切言及しないこと。
- **日本語・英語の自動切替**：
  - 以下のヘルパーで自動判定（簡体字は 1 文字も混ぜない）：
    ```csharp
    private static bool IsJapanese()
    {
        return LanguageDatabase.activeLanguage != null
            && LanguageDatabase.activeLanguage.folderName != null
            && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase);
    }
    ```
- **正準固有名詞（厳守）**：
  - MOD 名：継承圏（Inheritance Sphere）
  - 6 文化：星墓（Starmound）／鉄樹（Irontree）／炉（Forge）／白冠（Whitecrown）／潮環（Tidering）／空標（Skymark）
  - 4 カテゴリ：
    - `INH_BodyFrame` → 体格（Body Frame）
    - `INH_Metabolism` → 代謝（Metabolism）
    - `INH_Sensory` → 感覚（Sensory）
    - `INH_LaborAndCombat` → 労働と戦闘（Labor & Combat）

---

## 3. 実データ仕様（`Genes_300.xml` と `Xenotypes_16.xml` の実在構造）

MOD に実装されている 300+ 遺伝子は以下の命名規則と XML 構造を持っています：

- **`defName` 命名規則**：
  - 300 遺伝子本体：`INH_Gene_<Culture>_<Feature>_<Tier>`
    - `<Culture>`：`Starmound` / `Irontree` / `Forge` / `Whitecrown` / `Tidering` / `Skymark`
    - `<Tier>`：`_Base`（基本・`biostatMet = 0`）、`_Improved`（改良・`biostatMet = -1`）、`_Advanced` / `_Specialized`（特化・`biostatMet = -1`）、および `_H7_*`（高度特化）
  - 容姿・髪色遺伝子：`INH_Appearance_<Culture>`、`INH_HairColor_Tidering`、`INH_HairColor_Skymark`
  - 異種族（16 種）：`INH_Xeno_Starmound`, `INH_Xeno_Irontree`, `INH_Xeno_Forge`, `INH_Xeno_Whitecrown`, `INH_Xeno_Tidering`, `INH_Xeno_Skymark`（基本 6 種）＋ `INH_Xeno_BioPurifier`, `INH_Xeno_CataclysmVanguard`, `INH_Xeno_DeepArchiveSage`, `INH_Xeno_FortressArtificer`, `INH_Xeno_FrontierExplorer`, `INH_Xeno_HeavyArtificer`, `INH_Xeno_HorizonPathfinder`, `INH_Xeno_SphereArbiter`, `INH_Xeno_ThermalColossus`, `INH_Xeno_TideStrider`（特化 10 種）。
- **利用してよい実在 RimWorld 1.7 `GeneDef` メンバー**：
  - `string defName`, `string label`, `string description`, `string LabelCap`
  - `GeneCategoryDef displayCategory`（`displayCategory != null ? displayCategory.defName : ""`）
  - `int biostatMet`, `int biostatCpx`, `int biostatArc`
  - `GeneDef prerequisite`（前提遺伝子、null 可）
  - `List<StatModifier> statOffsets`, `List<StatModifier> statFactors`（各要素は `sm.stat.LabelCap` と `sm.value`、`sm.stat.ValueToString(sm.value, ToStringNumberSense.Offset)` / `ToStringNumberSense.Factor`）
  - `List<string> exclusionTags`（null 可）
  - `Texture2D Icon`, `Color IconColor`
- **取得済み（保有中）判定（軽量キャッシュ・ウィンドウ起動時に 1 回集計）**：
  - `Find.Maps` 上の全プレイヤー拠点の `FreeColonists` の `p.genes != null ? p.genes.GenesListForReading : null` から保有 `GeneDef` を収集。
  - さらにマップ上の `Thing` のうち `Genepack`（`Genepack gp = t as Genepack; if (gp != null && gp.GeneSet != null)` → `gp.GeneSet.GenesListForReading`）および `Building_GeneBank` 内の `innerContainer` にある `Genepack` からも収集し、「拠点で取得済み（✓）」としてマークできるようにする。

---

## 4. UI 画面構成と機能要件（1120 × 720・3 ペイン構成・見た目も重視）

RimWorld 標準の IMGUI（`Widgets` / `GUI` / `Text`）を使い、**ごちゃつかず、視認性が高く、300 個の遺伝子を直感的に探して遊べる洗練された UI** にしてください。

### A. 上部ヘッダー＆スマートフィルタバー（高さ約 110px）
1. **タイトル＆統計サマリー**：
   - 「継承圏 — 300 遺伝子ブラウザ＆ゼノタイプ試作盤」＋ `表示中 X / 全 Y 件 ｜ 拠点取得済み Z 件`
2. **1 行目フィルタ（文化タブ 7 ボタン＋検索欄）**：
   - `[すべて] [星墓] [鉄樹] [炉] [白冠] [潮環] [空標]`（選択中ボタンはハイライト背景色＋太字または枠線強調）
   - キーワード検索ボックス（`Widgets.TextField`：日本語名・英語名・`defName`・能力名・説明文に部分一致）＋ `[×]` クリアボタン
3. **2 行目フィルタ（分野・段階・保有・ソート）**：
   - 分野切替：`[全分野] [体格] [代謝] [感覚] [労働・戦闘]`
   - 段階/代謝切替：`[全段階] [基本(代謝0)] [改良・特化(代謝-1)] [容姿・その他]`
   - トグルチェック：`[ ] 拠点で取得済みのみ`、`[ ] 継承圏(INH_)のみ`（OFF でバニラ遺伝子も混ぜて比較できると最高！）
   - ソート切替：`[文化順]` / `[名前順]` / `[代謝順]` / `[複雑度順]`

### B. 左ペイン：遺伝子一覧リスト（幅 360px・仮想スクロール高速描画）
- 300 件以上でも 60fps で滑らかに動くよう、**表示範囲外の行は描画スキップ（ビューポートカリング）**すること。
- 各行（高さ 46px・交互の薄いストライプ背景・ホバー＆選択ハイライト）：
  - 左端：34×34 の遺伝子アイコン（`gene.Icon` を `gene.IconColor` で描画、背景に丸み/暗色バッジ）
  - 中央上段：遺伝子名（`LabelCap`）＋ 拠点取得済みなら緑色の `[取得済]` バッジ
  - 中央下段：文化カラー付き小ラベル（星墓=金・鉄樹=緑・炉=橙・白冠=氷青・潮環=青緑・空標=藍）＋ カテゴリ名
  - 右側：`代謝` 数値バッジ（`0`＝緑、負＝橙赤、正＝水色）＋ 試作バスケット追加/削除トグルボタン（`[+]` / `[✓]`）

### C. 中央ペイン：選択中遺伝子の詳細カード（幅 390px・スクロール対応）
- **ヘッダーカード**：大きめアイコン（56×56）、日本語/英語名、`defName`（薄い灰色）、文化・カテゴリ・`biostatMet`・`biostatCpx`・拠点保有状況。
- **説明文ボックス**：枠付き読みやすい折り返しテキスト（`Text.CalcHeight` で動的計算し文字切れゼロ）。
- **強み vs 運用上の代償（自動色分け分解）**：
  - `statOffsets` と `statFactors` を一覧表示し、有利な補正（`> 0` や `> 1.0`、ただし `ComfyTemperatureMin` の低下は有利・上昇は代償として賢く判定！）を**緑色（強み）**、不利な補正を**橙赤色（運用上の代償）**として直感的に色分け表示。
- **前提遺伝子＆上位系統チェーン**：
  - `gene.prerequisite` がある場合はクリックでその前提遺伝子へジャンプできるボタンを表示。
  - 逆にこの遺伝子を `prerequisite` にしている上位遺伝子があれば一覧表示（クリックでジャンプ）。
- **排他タグ＆同時発現不可リスト**：
  - `gene.exclusionTags` をタグバッジ表示し、同じ排他タグを持つ他の遺伝子を最大 10 件まで表示（クリックでジャンプ）。
- 下部アクションボタン：`[試作バスケットに追加 / 削除]`。

### D. 右ペイン：ゼノタイプ試作＆矛盾チェッカー（幅 330px・スクロール対応）
プレイヤーが理想の専門家ゼノタイプを設計・検証できる「シミュレーター」です：
1. **既存 16 異種族プリセット読込ボタン**：
   - `[プリセット読込 ▼]`（`FloatMenu` で全 16 種の `INH_Xeno_*` から 1 クリックでその異種族の全遺伝子をバスケットに読み込み！改造や比較ができる）。
2. **リアルタイム代謝＆食料倍率ゲージ**：
   - 合計 `biostatMet`、合計 `biostatCpx`、**実効食料倍率**（バニラ Biotech 計算式：負 1 点につき `+25%`、正 1 点につき `-10%`、50%〜225% でクランプ）を**カラーバー付き**で表示！
   - 例：`代謝合計: -2 ｜ 食料消費: 150%（良好）`、`代謝合計: -5 ｜ 食料消費: 225%（警告：高負荷）`。
3. **矛盾・前提のリアルタイム診断パネル**：
   - **排他タグ衝突（赤警告）**：バスケット内に同じ `exclusionTags` を持つ遺伝子ペアがある場合、「⚠ 排他衝突：[遺伝子A] と [遺伝子B]（理由：タグ `XXX` が重複するため同時発現不可）」と明示し、片方を外す `[Aを外す]` ボタンを表示。
   - **前提遺伝子不足（黄警告）**：`prerequisite` がバスケットに未投入の場合、「前提不足：[前提遺伝子名]」＋ **`[不足分を自動追加]`** ボタンを表示。
   - 問題ゼロなら緑色で「✓ 矛盾なし・このままゼノタイプ設計可能です」。
4. **合算ステータス変化サマリー**：
   - バスケット内全遺伝子の `statOffsets` を `StatDef` ごとに合算して見やすく一覧表示（強い順に上位表示）。
5. **バスケット内遺伝子リスト＆フッター**：
   - 各行にクリック選択＆ `[×]` 削除ボタン。
   - 下部に `[全クリア]` と `[構成メモをコピー]`（`GUIUtility.systemCopyBuffer` へ日英構成テキストをコピーし `Messages.Message` で通知）。

---

## 5. 最終チェックリスト（出力前に必ず自己検証すること）

- [ ] `$"..."`, `?.`, `??`, `nameof`, `=>`, `out var`, `System.Xml.Linq`, `Anomaly` が **1 箇所も存在しない**。
- [ ] `Window` の `InitialSize` は `new Vector2(1120f, 720f)`、`doCloseX = true`、`resizeable = true`、`draggable = true`、`absorbInputAroundWindow = false`。
- [ ] すべての `Widgets.BeginScrollView` に `try { ... } finally { Widgets.EndScrollView(); }` を使い、例外が出ても IMGUI スタックが壊れない。
- [ ] すべての `Text.Font` / `Text.Anchor` / `GUI.color` の変更は描画後に必ず元（`GameFont.Small`, `TextAnchor.UpperLeft`, `Color.white`）へ戻す。
- [ ] ウィンドウを閉じた後や Biotech 無効時、マップ未ロード時（メインメニュー等）でも `NullReferenceException` が 100% 起きない。
- [ ] 出力は **省略なしの完全な `RimWorld17GeneBrowserWindow.cs` 全文** とする。
