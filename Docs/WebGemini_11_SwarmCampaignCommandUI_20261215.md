# Web Gemini 向け実装指示書 #11：『継承圏』還元群 4 段階進行＆大還元床・六国共同防戦 司令部コントローラ＆UI

以下の仕様に従って、RimWorld 1.7（Steam **1.7.5037 rev1386** / WaylithCLR）MOD「**継承圏（Inheritance Sphere）**」の原本設計書 第 6 節「還元群（Reduction Swarm）の 4 段階進行・六国共同防戦・7 ユニット＆大還元床の生態記録」を実装する **1 ファイル完結の C# 5 ソースコード**（`WorldComponent`＋`Window`）を作成してください。

---

## 1. 出力してほしい成果物

- 配置予定パス：`C:\Inheritance\Source\World\RimWorld17SwarmCampaignCommandController.cs`
- 名前空間：`namespace Inheritance.World`
- 収録クラス（同一ファイル内）：
  1. `public sealed class SwarmJointOperationRecord : IExposable`（六国共同防戦・偵察・防衛拠出の進行記録）
  2. `public sealed class RimWorld17SwarmCampaignCommandController : WorldComponent`
  3. `public sealed class RimWorld17SwarmCampaignCommandWindow : Window`
- `Build-1.7.ps1 -WithWorld` で **警告 0 / エラー 0** でコンパイルできる省略なしの完全版コードを出力すること。

---

## 2. 厳守すべき技術・コンパイル＆正準名称ルール（超重要）

- **C# 5 厳守（`/langversion:5`・`/warnaserror+`）**：`$"..."`、`?.`、`??`、`nameof(...)`、`=>`、`out var`、タプルは **一切使用禁止**（`??` は必ず `x != null ? x : ""` にすること）。
- **RimWorld 1.7 固有の落とし穴対策**：
  - コンストラクタは必ず `public RimWorld17SwarmCampaignCommandController(RimWorld.Planet.World world) : base(world)`。
  - `FinalizeInit` は `public override void FinalizeInit(bool fromLoad)`。
  - `DiplomacyStance` は `Allied, NonAggression, Neutral, Tense, Hostile, Truce` のみ（`War` 禁止）。
  - `List<Map>`・`List<Pawn>` などのジェネリック型引数を絶対に省略しないこと。
- **参照可能アセンブリ**：`Assembly-CSharp.dll`、`Inheritance.Core.dll`、`UnityEngine.*`、`System.dll`、`System.Core.dll`、`System.Xml.dll` のみ。LINQ-to-XML 禁止・0-DLC 安全・簡体字禁止・ホラー表現禁止（還元群は「静謐な鉱物・生体回収生態系」として描写）。
- **正準 6 文化・国家キー（架空国家名の創作厳禁！必ず以下の 6 キーのみ使用すること！）**：
  1. `"starmound"` — 星墓（碑原評議会 / Stelefield Council）
  2. `"irontree"` — 鉄樹（根海共同体 / Rootsea Commonwealth）
  3. `"forge"` — 炉（炉路氏族連盟 / Forgeroad Clan League）
  4. `"whitecrown"` — 白冠（白冠諸侯盟約 / Whitecrown Compact）
  5. `"tidering"` — 潮環（潮衡水務連邦 / Tidebalance Hydro-Federation）
  6. `"skymark"` — 空標（遠標観測同盟 / Farbeacon Observatory League）

---

## 3. 利用可能な既存 API（すべてコンパイル検証済み）

```csharp
bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
// liveCtrl.ImproveNationRelation(string targetNationId, int goodwillGain) -> string
RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
// host != null && host.IsEnabled && host.Campaign != null -> host.Campaign.CurrentDay
RimWorld17SixNationTreatyController treatyCtrl = RimWorld17SixNationTreatyController.Current;
// treatyCtrl.HasTreaty(string cultureKey, SixNationTreatyKind.MutualDefensePact)
RimWorld17CityDefenseAndLiberationController defCtrl = RimWorld17CityDefenseAndLiberationController.Current;
// defCtrl.ActiveSieges.Count, defCtrl.CitiesLiberatedCount
// 本拠地マップの実在庫消費（Steel / Silver / ComponentIndustrial）・DropPodUtility.DropThingsNear（500以下分割）
// Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.NeutralEvent / PositiveEvent / ThreatSmall)
```

---

## 4. 機能・UI 仕様（3 タブ構成・1060 × 680）

### A. コントローラ（`RimWorld17SwarmCampaignCommandController : WorldComponent`）
- `public static RimWorld17SwarmCampaignCommandController Current`
- 全 Scribe キーに `INH_SwarmCmd_` プレフィックスを付与：
  - `int threatPoints`（0〜1000、4 段階を自動決定：0〜249=第 1 段階「微弱兆候期」、250〜499=第 2 段階「辺境局地発生期」、500〜749=第 3 段階「地域侵蝕危機」、750〜1000=第 4 段階「大還元床活性化」）
  - `int bleachedMembraneCoveragePercent`（0〜100：惑星辺境の白化膜拡大率）
  - `int researchObservationLevel`（0〜100：生態調査進捗。25/50/75/100 で生態図鑑と対策ヒントが段階解放）
  - `List<SwarmJointOperationRecord> jointOperations`（実行履歴・最新 20 件）
  - `int totalJointDefenseOps`, `int totalThreatSuppressed`
- **4 つの実戦コマンド（実際に資源・友好・脅威値を連動させる）**：
  1. **広域センサー掃討（無料・クールダウン 5 日）**：生態調査進捗 `+15`、白化膜の動向レポートを更新。
  2. **防衛物資の共同拠出（本拠地スチール 40 消費）**：脅威値 `-65`、白化膜 `-8%`、選択国家の友好 `+6`。
  3. **六国共同防戦作戦の発動（本拠地シルバー 150 消費・相互防衛条約国が多いほど効果倍増）**：脅威値 `-140`（条約国 1 国ごとに追加 `-20`）、白化膜 `-15%`、全六国友好 `+4`、記念レター発行＋戦果物資ドロップ（プラスチールまたはコンポーネント少量）。
  4. **辺境状況の進捗シミュレート（Dev/テスト用・脅威値 +120）**：段階遷移や防戦作戦を即座に検証可能。

### B. ウィンドウ UI（`RimWorld17SwarmCampaignCommandWindow : Window`・1060 × 680）
- **上部ヘッダー**：現在の還元群フェーズ（1〜4 段階ステッパーバー）、脅威値ゲージ（0〜1000）、白化膜拡大率（%）、生態調査進捗（%）。
- **タブ 1：司令部・六国共同防戦**：4 つの作戦コマンドカード（選択前のコスト・効果プレビュー明記）、六国家の相互防衛条約参加状況バッジ、最新作戦ログ。
- **タブ 2：還元群 7 ユニット＋大還元床 生態図鑑**：
  - 原本設計書準拠の 8 種（滑走体 Glider／摂取体 Ingestor／膜盾体 MembraneShield／圧噴体 PressureSpitter／硬化殻体 HardenedShell／担送体 Carrier／節指揮体 NodeCommander／大還元床 GreatReductionBed）を左一覧・右詳細で表示。
  - 生態調査進捗に応じて「弱点・対策戦術」欄がアンロックされる楽しい進行設計！
- **タブ 3：対策研究＆白化膜対処ガイド**：既存の還元群対策研究（`INH_Swarm_*`）の完了状況を `DefDatabase<ResearchProjectDef>` から実照合して進捗表示（0-DLC 安全）。

---

## 5. 最終チェックリスト
- [ ] 正準 6 文化キー（`starmound`/`irontree`/`forge`/`whitecrown`/`tidering`/`skymark`）のみ使用（架空国家 0）。
- [ ] C# 5 厳守（`??` 禁止）・`RimWorld.Planet.World` 明示・`FinalizeInit(bool fromLoad)`・`List<Map>` 等省略禁止。
- [ ] 全 `BeginScrollView` に `try/finally`、全 `Text/GUI` 状態復元、日英バイリンガル対応、0-DLC 安全。
- [ ] 省略なしの完全な `RimWorld17SwarmCampaignCommandController.cs` 全文を出力すること。
