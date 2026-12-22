# Web Gemini 向け実装指示書 #2：『継承圏』到達イベント《この星の家》儀式＆共同体憲章 UI

以下の仕様に従って、RimWorld 1.7（Steam **1.7.5037 rev1386** / WaylithCLR）MOD「**継承圏（Inheritance Sphere）**」の原本設計書 第 5 節「全ルート共通の目標：この星の家」を実装する **1 ファイル完結の C# 5 ソースコード**（`WorldComponent`＋`Window`）を作成してください。

---

## 1. 出力してほしい成果物

1. **省略なしの完全な単一 C# 5 ソースファイル**
   - 配置予定パス：`C:\Inheritance\Source\World\RimWorld17HomeOnThisWorldController.cs`
   - 名前空間：`namespace Inheritance.World`
   - 収録クラス（同一ファイル内）：
     1. `public sealed class RimWorld17HomeOnThisWorldController : WorldComponent`（状態保持・5 段階評価・儀式実行・`INH_Home_*` Scribe 永続化）
     2. `public sealed class RimWorld17HomeOnThisWorldWindow : Window`（5 段階ステップゲージ・共同体名＆憲章 3 条制定・記念碑プレート＆歴史年表 UI）
   - `// ...` や `TODO` は一切書かず、そのまま保存して `Build-1.7.ps1 -WithWorld` で **警告 0 / エラー 0** でコンパイルできる完全版コードとして出力すること。

---

## 2. 厳守すべき技術・仕様ルール

- **C# 5 厳守（`/langversion:5`・`/warnaserror+`）**：
  - **使用禁止構文**：`$"..."`、`?.`、`??`、`nameof(...)`、式形式メンバー（`=>`）、`out var`、タプル、`using static`、パターンマッチング。
- **参照可能アセンブリ**：`Assembly-CSharp.dll`（`Verse`, `RimWorld`, `RimWorld.Planet`）、`Inheritance.Core.dll`（`Inheritance.Core`）、`UnityEngine.*`、`System.dll`、`System.Core.dll`、`System.Xml.dll` のみ。**`System.Xml.Linq` 禁止**。
- **0-DLC 完全安全**・**Anomaly 完全除外**（言及・参照一切禁止）。
- **Scribe 永続化**：全キーに `INH_Home_` プレフィックスを付け、重複キーを作らないこと。
- **正準固有名詞（簡体字禁止）**：
  - 継承圏（Inheritance Sphere）／星墓（Starmound）／鉄樹（Irontree）／炉（Forge）／白冠（Whitecrown）／潮環（Tidering）／空標（Skymark）／還元群（Reduction Swarm）／リラ・継ぎ手（Lira, the Inheritor）／この星の家（Home on This World）。

---

## 3. 利用可能な既存 API（すべてコンパイル検証済み）

```csharp
bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;

// 繁栄スコア＆6本柱の実測取得
int alliedNations, questsDone, techPacts, citiesLib, chronicles, dlcFeats;
int prosperityScore = RimWorld17ProsperityOverviewWindow.ComputeProsperityScore(
    out alliedNations, out questsDone, out techPacts, out citiesLib, out chronicles, out dlcFeats);
string rankTitle = RimWorld17ProsperityOverviewWindow.ResolveRankTitle(prosperityScore, ja);

// キャンペーン・条約・特注・外交の実測
RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
// host != null && host.IsEnabled && host.Campaign != null -> host.Campaign.CurrentDay, host.Campaign.StartRoute
RimWorld17SixNationTreatyController treatyCtrl = RimWorld17SixNationTreatyController.Current;
// treatyCtrl.SignedTreatyCount, treatyCtrl.TotalCouncilSessionsHeld
RimWorld17CulturalOrderTerminalController orderCtrl = RimWorld17CulturalOrderTerminalController.Current;
// orderCtrl.TotalOrdersPlaced
RimWorld17DiplomacyWorldEventController dipCtrl = RimWorld17DiplomacyWorldEventController.Current;
// dipCtrl.EventsResolvedCount
RimWorld17CultureCaravanVisitorController visCtrl = RimWorld17CultureCaravanVisitorController.Current;
// visCtrl.CaravansSummonedCount, visCtrl.AlliedAidCalledCount

// プレイヤー本拠地の実測（Find.Maps != null を必ず確認）
// map.IsPlayerHome, map.mapPawns.FreeColonists.Count, map.listerThings.ThingsOfDef(ThingDefOf.Silver) 等
// 気分付与: DefDatabase<ThoughtDef>.GetNamedSilentFail("INH_Thought_Starmound_FestivalJoy")
// 祝賀レター: Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.PositiveEvent)
```

---

## 4. 機能・UI 仕様（設計書 第 5 節「この星の家」忠実実装）

設計書の核心思想：
> - 発展の節目は **「① 定住 → ② 自立 → ③ 分担 → ④ 継承 → ⑤ 定住圏の確立」** の 5 段階。
> - **一つの大都市でも、役割分担する複数コロニーでも** 到達できる条件を用意する（拠点数だけを増やすことを強制しない）。
> - 任意の到達イベント《この星の家》では、**共同体の名称と憲章（3 条）を定め、暮らしと歴史を振り返る**。
> - 惑星脱出やリセットではなく、**儀式を終えたあともそのまま永遠に運営を続けられる**。

### A. コントローラ（`RimWorld17HomeOnThisWorldController : WorldComponent`）
- `public static RimWorld17HomeOnThisWorldController Current`
- 永続化データ（`ExposeData`、`INH_Home_*`）：
  - `bool ceremonyCompleted`（到達儀式を完了したか）
  - `int completedDay`（達成した経過日数）
  - `string communityName`（プレイヤーが命名した共同体名、既定は日英で「継承圏・新故郷」/「New Hearth of the Sphere」）
  - `int settlementStyleIndex`（0: 単一大都市 / 1: 多拠点連合 / 2: 六国家仲裁の要衝）
  - `List<string> selectedCharterIds`（選んだ共同体憲章 3 条の ID）
  - `List<string> memorialLogEntries`（達成時に自動刻銘される拠点の歴史ハイライト行）
- **5 段階の自動評価メソッド `EvaluateStages()`**：
  1. **第 1 段階：定住（Settlement）** — 本拠地マップあり ＆ 入植者 3 名以上 ＆ 生存 1 日以上
  2. **第 2 段階：自立（Self-Reliance）** — 入植者 5 名以上 ＆ 食料またはシルバー備蓄安定（あるいは文化依頼 1 件以上達成 / 経過 10 日以上）
  3. **第 3 段階：分担（Specialization）** — 協働技術 1 件以上 OR 条約 1 件以上 OR 複数拠点（2 拠点以上）OR 繁栄スコア 150 以上
  4. **第 4 段階：継承（Succession）** — 繁栄スコア 350 以上 OR（同盟国 2 カ国以上 ＆ 年代記マイルストーン 2 件以上）
  5. **第 5 段階：定住圏の確立（Homeland Established）** — 繁栄スコア 600 以上 OR（単一大都市：入植者 10 名以上＋同盟 3 カ国以上）OR（多拠点連合：2 拠点以上＋条約 3 件以上＋協働技術 2 件以上）
- **到達儀式実行メソッド `EnactHomelandCeremony(string name, int styleIndex, List<string> charterIds)`**：
  - 憲章 3 条が選択済み＆名称非空を検証（未到達時でも「プレビュー／早期宣言（DevMode）」または到達済みで正式執行可能）。
  - 実行すると `ceremonyCompleted = true`、現在の全実績（経過日数・入植者数・同盟国数・条約数・解放都市数・協働技術数・繁栄スコア）から美しい記念碑歴史年表を生成して保存、全入植者へ祝祭心情（`INH_Thought_Starmound_FestivalJoy` があれば付与）、《リラ・継ぎ手》からの感動的な祝賀レターを発行！

### B. ウィンドウ UI（`RimWorld17HomeOnThisWorldWindow : Window`・1040 × 680）
- **上部：5 段階ステッププログレスバー**
  - ①定住 → ②自立 → ③分担 → ④継承 → ⑤定住圏の確立 を 5 枚の横並びカードで表示（達成済みは金/緑、次目標はハイライト、各カードに達成条件と現在値を明記）。
- **左ペイン（共同体憲章＆名称制定パネル）**：
  - 共同体名の入力欄（`Widgets.TextField`）
  - 発展スタイル選択 3 ボタン：`[単一大都市]` / `[多拠点連合]` / `[六国家仲裁の要衝]`
  - **6 つの憲章候補から 3 条を選ぶカードリスト**（トグル選択、3/3 選択で実行ボタン有効化）：
    1. `charter_open_hearth` — **開かれた炉端条項**（出身種族を問わず門戸を開き共存する）
    2. `charter_living_archive` — **生きた記録条項**（技術・失敗・記憶を次世代へ公に継承する）
    3. `charter_mutual_shield` — **相互防衛と避難条項**（包囲や災害時に六国の民と難民を守る）
    4. `charter_fair_water_trade` — **公正な水利と交易条項**（資源独占を排し持続可能な交易網を築く）
    5. `charter_ethical_genes` — **選択の遺伝子倫理条項**（改良を強制せず本人の意思と多様性を尊重する）
    6. `charter_eternal_home` — **定住の誓い条項**（逃避ではなくこの星に根を下ろし続ける）
- **右ペイン（記念碑プレート＆歴史年表プレビュー）**：
  - 到達前：現在の拠点実績サマリーと「《この星の家》まであと何が必要か」のガイドを表示。
  - 到達後：金枠の **「記念碑プレート（共同体名・制定日・憲章 3 条・《リラ・継ぎ手》の碑文・歴史ハイライト年表）」** を美麗に描画し、`[記念碑テキストをコピー]`（`GUIUtility.systemCopyBuffer`）ボタン＋「この星での暮らしはこれからも続きます」メッセージを表示！

---

## 5. 最終チェックリスト
- [ ] C# 5 禁止構文・`System.Xml.Linq`・`Anomaly` が 0 件。
- [ ] `InitialSize = new Vector2(1040f, 680f)`、`doCloseX = true`、`resizeable = true`、`draggable = true`。
- [ ] 全 `Widgets.BeginScrollView` に `try/finally`、全 `Text/GUI` 状態復元、0-DLC / マップ未ロード時でも例外 0。
- [ ] 省略なしの完全な `RimWorld17HomeOnThisWorldController.cs` 全文を出力すること。
