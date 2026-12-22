# Web Gemini 向け実装指示書 #3：『継承圏』5 日ごとの世界新聞『継承圏報知』リーダー UI

以下の仕様に従って、RimWorld 1.7（Steam **1.7.5037 rev1386** / WaylithCLR）MOD「**継承圏（Inheritance Sphere）**」の原本設計書 第 3・6 節「5 日ごとの国家情勢報告」を新聞紙面風 UI として楽しめる **1 ファイル完結の C# 5 ソースコード**（`WorldComponent`＋`Window`）を作成してください。

---

## 1. 出力してほしい成果物

1. **省略なしの完全な単一 C# 5 ソースファイル**
   - 配置予定パス：`C:\Inheritance\Source\World\RimWorld17SphereGazetteController.cs`
   - 名前空間：`namespace Inheritance.World`
   - 収録クラス（同一ファイル内）：
     1. `public sealed class GazetteIssueRecord : IExposable`（1 号分の新聞データ・Scribe 永続化）
     2. `public sealed class RimWorld17SphereGazetteController : WorldComponent`（5 日ごとの自動発行・最新 24 号保存・手動号外発行・`INH_Gazette_*` Scribe 永続化）
     3. `public sealed class RimWorld17SphereGazetteWindow : Window`（本物の新聞風 2 段組み紙面＆過去 24 号バックナンバーリーダー UI）
   - `// ...` や `TODO` は一切書かず、そのまま保存して `Build-1.7.ps1 -WithWorld` で **警告 0 / エラー 0** でコンパイルできる完全版コードとして出力すること。

---

## 2. 厳守すべき技術・仕様ルール

- **C# 5 厳守（`/langversion:5`・`/warnaserror+`）**：`$"..."`、`?.`、`??`、`nameof(...)`、`=>`、`out var`、タプル禁止。
- **参照可能アセンブリ**：`Assembly-CSharp.dll`、`Inheritance.Core.dll`、`UnityEngine.*`、`System.dll`、`System.Core.dll`、`System.Xml.dll` のみ。**`System.Xml.Linq` 禁止**。
- **0-DLC 完全安全**・**Anomaly 完全除外**・**簡体字禁止**。
- **正準固有名詞**：継承圏（Inheritance Sphere）／星墓（碑原評議会・第一碑庭）／鉄樹（根海共同体・万根の庭）／炉（炉路氏族連盟・千炉環）／白冠（白冠諸侯盟約・白冠の座）／潮環（潮衡水務連邦・分水の都）／空標（遠標観測同盟・灯群台）／還元群（Reduction Swarm）／リラ・継ぎ手（Lira, the Inheritor）。

---

## 3. 利用可能な既存 API（すべてコンパイル検証済み）

```csharp
bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
// host.IsEnabled, host.Campaign.CurrentDay, host.Campaign.CurrentTick, host.Campaign.World
// host.Campaign.World.Threat -> ThreatPoints, Phase, CoalitionActive
// host.Campaign.World.GetRelation(a, b) -> Stance, Goodwill, LastCause
// host.Campaign.World.GetCapitalStatus(n) -> CapitalCityId, TemporaryCapital, IsExiled

RimWorld17SixNationTreatyController treatyCtrl = RimWorld17SixNationTreatyController.Current;
// SignedTreatyCount, TotalCouncilSessionsHeld, LastCouncilDecreeId, HasTreaty(cultureKey, SixNationTreatyKind)
RimWorld17CityDefenseAndLiberationController defCtrl = RimWorld17CityDefenseAndLiberationController.Current;
// ActiveSieges, CitiesLiberatedCount
RimWorld17CulturalQuestBoardController questCtrl = RimWorld17CulturalQuestBoardController.Current;
// CompletedQuestsCount, ActiveQuestCount
RimWorld17CulturalOrderTerminalController orderCtrl = RimWorld17CulturalOrderTerminalController.Current;
// TotalOrdersPlaced, TotalSilverSpent
RimWorld17TechExchangeController techCtrl = RimWorld17TechExchangeController.Current;
// SignedPactCount, GetCultureGoodwill(cultureKey)
RimWorld17DiplomacyWorldEventController dipCtrl = RimWorld17DiplomacyWorldEventController.Current;
// EventsResolvedCount
RimWorld17ChronicleDirector chronCtrl = RimWorld17ChronicleDirector.Current;
// UnlockedCount, SeasonalFestivalsSentCount
```

---

## 4. 機能・UI 仕様（1060 × 700・新聞紙面風リーダー）

### A. コントローラ（`RimWorld17SphereGazetteController : WorldComponent`）
- `public static RimWorld17SphereGazetteController Current`
- `WorldComponentTick()` で 1500 Tick ごとに現在日（`CurrentDay`）を確認し、前回発行から **5 日以上経過** していたら自動で最新号を編集・発行（最大 24 号を保持し、古い号はローテーション削除）。
- `PublishIssueNow(bool isExtraEdition)` で手動「号外発行」も可能。
- 各号（`GazetteIssueRecord`）は以下を保持（`ExposeData` で保存・復元）：
  - `int issueNumber`（第 N 号）、`int publishedDay`、`string seasonLabelJa / En`
  - `string headlineJa / En`（一面トップ見出し：包囲中都市があれば緊急見出し、条約/評議会/協働技術が進んでいれば外交・技術見出し、平穏時は季節＆交易見出し）
  - `string leadArticleJa / En`（一面リード記事 3〜4 文）
  - `string nationsColumnJa / En`（六国家ショートトピック＆推定情報帯メモ）
  - `string swarmColumnJa / En`（還元群警戒コラム＆防衛助言）
  - `string marketColumnJa / En`（六文化交易・特注端末トレンド＆おすすめ行動）
- 将来の任意ローカル AI 連携から記事本文を差し替えられる `public void OverrideLatestLeadArticle(string jaText, string enText)` フックも 1 つ用意すること。

### B. 新聞紙面風 UI（`RimWorld17SphereGazetteWindow : Window`）
- **温かみのある羊皮紙〜新聞紙トーンの背景カード**（暗い RimWorld UI の中でも読みやすい落ち着いたアイボリー／セピア調または濃紺＋金字の見出しヘッダー）。
- **新聞題字ヘッダー**：
  - 中央大タイトル：**「継 承 圏 報 知 — THE INHERITANCE GAZETTE」**
  - 左右に `第 N 号`・`発行日：Day X`・`季節`・`[最新号を発行（号外）]` ボタン。
- **左サイドバー（幅 200px）**：過去 24 号のバックナンバー一覧（`第 N 号 (Day X)` をクリック切替）。
- **メイン紙面（幅 820px・スクロール対応）**：
  - 上段：**一面トップ大見出し（太枠＆二重罫線）＋リード記事**
  - 中段（**2 列段組みレイアウト**）：
    - 左列：**【六国家情勢欄】**（6 国家の友好度・条約・首都状況・推定帯ニュース）
    - 右列：**【還元群・辺境警戒欄】**（脅威段階・包囲状況・解放実績）＋ **【交易・特注市況欄】**（特注端末・依頼・協働技術トレンド）
  - 下段フッター：`[この記事をクリップボードへコピー]`、`[六国家条約画面へ]`、`[都市防衛画面へ]` のショートカットボタン。

---

## 5. 最終チェックリスト
- [ ] C# 5 禁止構文・`System.Xml.Linq`・`Anomaly` が 0 件。
- [ ] 全 Scribe キーに `INH_Gazette_` プレフィックス（`GazetteIssueRecord` 内の子キーも含め衝突なし）。
- [ ] `InitialSize = new Vector2(1060f, 700f)`、全 `BeginScrollView` に `try/finally`、全 `Text/GUI` 状態復元。
- [ ] 省略なしの完全な `RimWorld17SphereGazetteController.cs` 全文を出力すること。
