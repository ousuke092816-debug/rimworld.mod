# Web Gemini 向け実装指示書 #1：『継承圏』六国家・陣営情勢＆6×6 外交マトリクス画面 UI

以下の仕様に従って、RimWorld 1.7（Steam **1.7.5037 rev1386** / WaylithCLR）MOD「**継承圏（Inheritance Sphere）**」用の戦略俯瞰ウィンドウ（原本設計書 第 3 節「陣営の優勢・劣勢の表示」準拠）を **1 ファイル完結の C# 5 ソースコード** として作成してください。

---

## 1. 出力してほしい成果物

1. **省略なしの完全な単一 C# 5 ソースファイル**
   - 配置予定パス：`C:\Inheritance\Source\World\RimWorld17FactionSituationWindow.cs`
   - 名前空間：`namespace Inheritance.World`
   - メインクラス：`public sealed class RimWorld17FactionSituationWindow : Window`
   - `// ...` や `TODO` は一切書かず、そのまま保存して `Build-1.7.ps1 -WithWorld` で **警告 0 / エラー 0** でコンパイルできる完全版コードとして出力すること。
2. **呼び出し用の 3 行接続スニペット**（`RimWorld17WorldDashboardWindow` から `Find.WindowStack.Add(new RimWorld17FactionSituationWindow());` で開く例）。

---

## 2. 厳守すべき技術・仕様ルール（1 つでも破るとコンパイル失敗します）

- **C# 5 厳守（`/langversion:5`・`/warnaserror+`）**：
  - **使用禁止構文**：文字列補間（`$"..."`）、null 条件演算子（`?.`）、null 合体演算子（`??`）、`nameof(...)`、式形式メンバー（`=>` プロパティ・メソッド）、`out var`、タプル、`using static`、パターンマッチング。
  - すべて従来の C# 5 構文（`+` 連結、`if (x != null)`、`get { return ...; }`、`string.Format`）で書くこと。
- **参照可能アセンブリ**：`Assembly-CSharp.dll`（`Verse`, `RimWorld`, `RimWorld.Planet`）、`Inheritance.Core.dll`（`Inheritance.Core`）、`UnityEngine.CoreModule.dll`、`UnityEngine.IMGUIModule.dll`、`UnityEngine.TextRenderingModule.dll`、`System.dll`、`System.Core.dll`、`System.Xml.dll`。
  - **`System.Xml.Linq` は使用禁止**。外部ライブラリや Harmony は不要。
- **0-DLC 完全安全**：Royalty / Ideology / Biotech / Odyssey が 0 個の Base 環境でも例外 0 で動作すること。
- **Anomaly DLC は完全除外**：コード・コメント・文言に一切言及しないこと。
- **正準固有名詞（厳守・簡体字禁止）**：
  - 6 文化／国家／首都／ID（`nationId` / `cultureKey`）：
    1. `starmound`：星墓（Starmound）／碑原評議会／首都：第一碑庭
    2. `irontree`：鉄樹（Irontree）／根海共同体／首都：万根の庭
    3. `forge`：炉（Forge）／炉路氏族連盟／首都：千炉環
    4. `whitecrown`：白冠（Whitecrown）／白冠諸侯盟約／首都：白冠の座
    5. `tidering`：潮環（Tidering）／潮衡水務連邦／首都：分水の都
    6. `skymark`：空標（Skymark）／遠標観測同盟／首都：灯群台
  - 脅威：還元群（Reduction Swarm）※「還元群体」は禁止

---

## 3. プロジェクト内で実在する参照可能 API（すべてコンパイル確認済み）

`namespace Inheritance.World` 内から以下の既存クラス・メソッドをそのまま直接利用できます（これら以外の未定義メソッドは推測して呼ばないこと！）：

```csharp
// 言語判定（Japanese / English）
bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;

// キャンペーン本体とワールド外交エンジン
RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
// host == null || !host.IsEnabled || host.Campaign == null のときは未開始案内＋開始ボタンを表示
// host.Campaign.CurrentDay (int)
// host.Campaign.CurrentTick (long)
// host.Campaign.World (WorldDiplomacyAndGrowthEngine)

// WorldDiplomacyAndGrowthEngine（同一アセンブリ Inheritance.World 内）
// - BaselineNations (IEnumerable<WorldBaselineNation>: NationId, CultureKey, Name, OriginalCapitalCityId)
// - BaselineCities  (IEnumerable<WorldBaselineCity>: CityId, CultureKey, InitialOwnerNationId, InitialLevel)
// - GetRelation(string nationId1, string nationId2) -> DiplomacyRelationSnapshot
//     DiplomacyRelationSnapshot:
//       DiplomacyStance Stance  (Allied=0, NonAggression=1, Neutral=2, Tense=3, Hostile=4, War=5)
//       int Goodwill
//       string LastCause
//       bool CoalitionCeasefire
// - GetCapitalStatus(string nationId) -> CapitalStatusSnapshot
//     CapitalStatusSnapshot: CapitalCityId, OriginalCapitalCityId, TemporaryCapital, IsExiled
// - GetCityEffectiveLevel(string cityId, long atTick) -> int (1..4)
// - GetCityController(string cityId, long atTick) -> string (nationId)
// - GetCityGovernanceStatus(string cityId, long atTick) -> CityGovernanceStatus (Normal=0, Occupied=1, Evacuated=2)
// - Threat -> ReductionThreatSnapshot (ThreatPoints, Phase [Dormant/Scouting/Raiding/Siege/Cataclysm], CoalitionActive)

// 条約＆合同評議会コントローラ
RimWorld17SixNationTreatyController treatyCtrl = RimWorld17SixNationTreatyController.Current;
// - HasTreaty(string cultureKey, SixNationTreatyKind kind)
//     SixNationTreatyKind: TradeCompact=0, CulturalFellowship=1, MutualDefensePact=2
// - SignedTreatyCount (int), TotalCouncilSessionsHeld (int)

// 都市包囲防衛コントローラ
RimWorld17CityDefenseAndLiberationController defCtrl = RimWorld17CityDefenseAndLiberationController.Current;
// - ActiveSieges (IList<ActiveCitySiegeAlert>: cityId, cultureKey, cityDisplayName, startedDay, severity)
// - CitiesLiberatedCount (int)

// 対プレイヤー親善度＆外交アクション
RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
// - ActivateCampaign(string startRouteId) -> bool
// - ImproveNationRelation(string targetNationId, int goodwillGain) -> string
// - FocusCityOnWorldMap(string cityId) -> bool

// 関連ウィンドウを開く
// Find.WindowStack.Add(new RimWorld17SixNationTreatyWindow());
// Find.WindowStack.Add(new RimWorld17CityDefenseWindow());
```

※注意：`BaselineNations` の `NationId` は通常 `"starmound"` 等の文化キー小文字ですが、念のため `CultureKey`（小文字）と `NationId` の両方を安全に解決するヘルパーを用意し、`GetRelation` 呼び出し時は `try/catch` で安全にフォールバックすること。

---

## 4. UI 画面構成と機能要件（1140 × 720・情報が見やすく美しい戦略ダッシュボード）

設計書 第 3 節「陣営の優勢・劣勢の表示」の思想を忠実に実装してください：
> - 「国家全体の力」と「個別の戦線での戦況」を分離する。
> - 平時の国家へ無意味な「優勢」を付けず、対戦相手と対象戦線を明示する。
> - 自勢力の数値は実測表示、他国の軍備・備蓄は **推定帯（例：`180〜230`）＋情報確度（公的／使節／偵察）＋更新日** で表現する（設定トグルで「詳細完全公開モード」と「偵察・推定重視モード」を切替可能！）。

### A. ヘッダーバー（高さ 64px）
- タイトル：「継承圏 — 六国家・陣営情勢＆外交マトリクス」（英語：`Inheritance Sphere — Six-Nation Strategic Situation`）
- 右側サマリー：経過日数 `Day X`・還元群脅威段階（色付きバッジ：`平穏 / 偵察 / 襲撃 / 包囲 / 災厄`）・包囲中都市数
- 情報表示モード切替トグルボタン：
  - `[情報モード：推定帯・確度重視]` ⇔ `[情報モード：全数値公開]`（設計書第 3 節「詳細の完全公開と、偵察・使節による情報収集を重視する設定を選べる」）
- 画面切替タブ 3 つ：
  1. **`[陣営情勢・国力6指標]`**（メイン画面）
  2. **`[6×6 外交マトリクス]`**（六国家どうしの関係一覧表）
  3. **`[前線・還元群・変化ログ]`**（活動中の対立/戦争戦線と直近変化の理由）

### B. タブ 1：陣営情勢・国力 6 指標（左右 2 ペイン）
- **左ペイン（幅 360px・6 国家カード一覧）**：
  - 6 国家＋最上段に **「自勢力（プレイヤー共同体：実測値）」** カードを表示。
  - 各国家カード（文化カラー縦バー付き）：
    - 国家名＋首都名（臨時首都なら `[臨時]`、亡命状態なら `[亡命]`）
    - 都市構成（例：`L4×1 / L3×1 / L2×1 / L1×1`、占領中/包囲中の警告アイコン）
    - 現在の情勢タグ（**戦争中なら対戦相手別に「優勢／膠着／劣勢」**、**平時なら「安定／警戒／復旧中」**と表示し、平時に無意味な「優勢」を出さない！）
    - 推移矢印：`↗ 改善` / `→ 横ばい` / `↘ 消耗`
- **右ペイン（幅 740px・選択国家の詳細分析パネル）**：
  - **国力 6 指標の横棒グラフ（設計書第 3 節の 6 項目そのまま）**：
    1. 人口・復旧力（稼働都市レベル・占領/包囲被害から算出）
    2. 経済・備蓄（都市段階合計・通商条約数・平和状態から算出）
    3. 兵站（首都健全性・包囲有無・保有都市数から算出）
    4. 軍事（都市段階・相互防衛条約・対立数から算出）
    5. 結束（首都維持・戦時疲弊・同盟数から算出）
    6. 対外支援（同盟国数・条約締結数・友好度平均から算出）
  - **推定帯＆確度表示**：
    - 「推定帯・確度重視モード」時、他国は条約/友好度に応じて確度が変わる（例：同盟または友好 60+ → **確度：使節（誤差±8%）**、友好 20+ → **確度：交易網（誤差±18%）**、それ以下 → **確度：公的推定（誤差±30%）**）とし、`推定 145〜185 [使節・Day X更新]` のように表示！
    - 自勢力カード選択時は、実際の `Find.Maps` 上のプレイヤー入植者数・備蓄シルバー・食料数・締結済み条約数・解放都市数を **実測値** で表示！
  - **締結済み条約バッジ**：通商条約／文化交流協定／相互防衛条約の締結状況を色分け表示。
  - **直近の変化要因・分析コメント**：占領・包囲・還元群脅威・同盟状況から具体的な理由文を箇条書き表示。
  - **下部クイックアクションボタン**：
    - `[首都を世界地図で表示]`（`liveCtrl.FocusCityOnWorldMap(...)`）
    - `[親善使節を派遣 (+10)]`（`liveCtrl.ImproveNationRelation(...)`）
    - `[六国家条約画面を開く]` / `[都市防衛画面を開く]`

### C. タブ 2：6×6 外交マトリクス（国家間の関係が一目でわかる色分け表）
- 縦軸 6 国家 × 横軸 6 国家のグリッド表。
- 対角セルは文化カラー＋国家略称、各交差セルには `GetRelation(nA, nB)` の結果を色分け描画：
  - `Allied`（同盟：青緑）、`NonAggression`（協調/不可侵：緑）、`Neutral`（中立：灰）、`Tense`（緊張：黄）、`Hostile`（敵対：橙）、`War`（戦争：赤）。
- セル内に短い状態語＋友好度数値（例：`同盟 +82` / `戦争 -65`）を表示。
- 任意の交差セルをクリックすると、表の下にある **関係詳細ボックス** にその 2 カ国の関係詳細（現在の外交状態・友好度・直近の変化要因 `LastCause`・連合停戦 `CoalitionCeasefire` の有無・両国の都市数比較）が表示される！

### D. タブ 3：前線・還元群・変化の理由サマリー
- 活動中の戦争・緊張ペア一覧（対戦国 A vs B・どちらが優勢/膠着/劣勢か・補給/首都状況による理由）。
- 還元群の現在脅威（`Threat.ThreatPoints`, `Threat.Phase`, `CoalitionActive`）と、現在包囲中の都市リスト（`defCtrl.ActiveSieges` から表示＋クリックで `RimWorld17CityDefenseWindow` を開く）。
- 平和な場合は「現在、六国家間で大規模な全面戦争は発生していません（建設・交易・復興の好機です）」と明示。

---

## 5. 最終チェックリスト（出力前に必ず自己検証すること）

- [ ] `$"..."`, `?.`, `??`, `nameof`, `=>`, `out var`, `System.Xml.Linq`, `Anomaly` が **1 箇所も存在しない**。
- [ ] `InitialSize` は `new Vector2(1140f, 720f)`、`doCloseX = true`、`resizeable = true`、`draggable = true`、`absorbInputAroundWindow = false`。
- [ ] すべての `Widgets.BeginScrollView` に `try { ... } finally { Widgets.EndScrollView(); }` を使用。
- [ ] すべての `Text.Font` / `Text.Anchor` / `GUI.color` の変更は必ず既定値へ戻す。
- [ ] キャンペーン未開始時・`Find.Maps == null` 時・0-DLC 時でも `NullReferenceException` が 0 件。
- [ ] 出力は **省略なしの完全な `RimWorld17FactionSituationWindow.cs` 全文** とすること。
