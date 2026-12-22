# Web Gemini 向け実装指示書 #12：『継承圏』開拓世代記・継承アーカイブ（世代年表・創設者・遺産・追悼碑）コントローラ＆UI

以下の仕様に従って、RimWorld 1.7（Steam **1.7.5037 rev1386** / WaylithCLR）MOD「**継承圏（Inheritance Sphere）**」の原本設計書 第 5・15 節の核心テーマである **「世代を超えてこの星に暮らしを継ぐ」** 体験を可視化・永続化する **1 ファイル完結の C# 5 ソースコード**（`WorldComponent`＋`Window`）を作成してください。

---

## 1. 出力してほしい成果物

- 配置予定パス：`C:\Inheritance\Source\World\RimWorld17GenerationalLegacyArchiveController.cs`
- 名前空間：`namespace Inheritance.World`
- 収録クラス（同一ファイル内）：
  1. `public sealed class LegacyColonistChronicleRecord : IExposable`（入植者の世代区分［第 1 世代創設者／後続移住者／新世代］・出身文化・功績メモ・生死＆追悼文）
  2. `public sealed class LegacyTimelineEntryRecord : IExposable`（開拓年表の 1 行：発生日・カテゴリ・題名・本文）
  3. `public sealed class RimWorld17GenerationalLegacyArchiveController : WorldComponent`
  4. `public sealed class RimWorld17GenerationalLegacyArchiveWindow : Window`
- `Build-1.7.ps1 -WithWorld` で **警告 0 / エラー 0** でコンパイルできる省略なしの完全版コードを出力すること。

---

## 2. 厳守すべき技術・コンパイル＆正準名称ルール（超重要）

- **C# 5 厳守（`/langversion:5`・`/warnaserror+`）**：`$"..."`、`?.`、`??`、`nameof(...)`、`=>`、`out var`、タプルは **一切使用禁止**。
- **RimWorld 1.7 固有注意点**：
  - コンストラクタは `public RimWorld17GenerationalLegacyArchiveController(RimWorld.Planet.World world) : base(world)`。
  - `FinalizeInit` は `public override void FinalizeInit(bool fromLoad)`。
  - `List<Map>`・`List<Pawn>` などジェネリック型引数を省略しないこと。
- **参照可能アセンブリ**：`Assembly-CSharp.dll`、`Inheritance.Core.dll`、`UnityEngine.*`、`System.dll`、`System.Core.dll`、`System.Xml.dll` のみ。0-DLC 安全（Biotech の子供/年齢判定も `pawn.ageTracker.AgeBiologicalYears` で安全に動作させること）・簡体字禁止。
- **正準 6 文化名（架空文化名の創作厳禁！）**：
  - `starmound`（星墓）／`irontree`（鉄樹）／`forge`（炉）／`whitecrown`（白冠）／`tidering`（潮環）／`skymark`（空標）

---

## 3. 利用可能な既存 API（すべてコンパイル検証済み）

```csharp
bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
// host != null && host.IsEnabled && host.Campaign != null -> host.Campaign.CurrentDay
RimWorld17HomeOnThisWorldController homeCtrl = RimWorld17HomeOnThisWorldController.Current;
// 本拠地マップの実在入植者（Find.Maps != null 確認必須）：
// map.IsPlayerHome, map.mapPawns.FreeColonists (Pawn.ThingID, Pawn.LabelShortCap, Pawn.Name.ToStringFull, pawn.ageTracker.AgeBiologicalYears, pawn.Dead)
// Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.PositiveEvent / NeutralEvent)
```

---

## 4. 機能・UI 仕様（3 タブ構成・1060 × 680）

### A. コントローラ（`RimWorld17GenerationalLegacyArchiveController : WorldComponent`）
- `public static RimWorld17GenerationalLegacyArchiveController Current`
- 全 Scribe キーに `INH_Legacy_` プレフィックス：
  - `string settlementMotto`（入植地の継承標語、プレイヤーが UI で編集可能）
  - `List<LegacyColonistChronicleRecord> colonistRecords`（最大 80 名まで自動同期＋手動記念登録）
  - `List<LegacyTimelineEntryRecord> timelineEntries`（最大 60 件：設立・新住民合流・世代継承・名作登録・追悼など）
  - `int foundedDay`, `int generationsCount`（最低 1、若年層や次世代継承登録で増加）
  - `int memorialsDedicatedCount`
- **実プレイ連動機能**：
  1. **本拠地入植者の自動スキャン＆世代台帳同期 (`SyncFromPlayerMaps`)**：
     - 初回同期時に存在する入植者を自動的に **「第 1 世代・創設者」** として登録！
     - 後から増えた入植者は **「第 2 世代／合流者」**（生物学的年齢 13 歳未満または誕生合流は **「次世代・星の子」**）として自動分類！
     - もし登録済み入植者が死亡・不在になっても記録を消さず、追悼対象として保存！
  2. **継承メモ＆名言の追記**：選択した入植者にプレイヤー自身のひとこと記録（例：「第一碑庭の交渉をまとめた名外交官」）を保存可能。
  3. **自由年表イベントの記帳 (`AddCustomMilestone`)**：プレイヤーが好きな節目を年表へ手動記録できる（例：「初めての冬を越えた」「大工房が完成した」）。
  4. **追悼・継承式典の挙行 (`DedicateMemorialFor`)**：記録対象に対して記念碑への献辞を刻み、記念レターを発行して `memorialsDedicatedCount` を加算。

### B. ウィンドウ UI（`RimWorld17GenerationalLegacyArchiveWindow : Window`・1060 × 680）
- **ヘッダー**：タイトル「開拓世代記 — 継承アーカイブ」、経過日数・登録世代数・創設者数・追悼碑数、標語入力欄、`[現在マップの住民を台帳同期]` ボタン。
- **タブ 1：世代名簿＆創設者プロフィール**（左：世代フィルタ付名簿一覧／右：出身・年齢・登録日・功績メモ編集＆追悼献辞ボタン）。
- **タブ 2：開拓世代年表（タイムライン）**（時系列カード表示＋下部に「新しい節目を年表へ刻む」入力フォーム＆カテゴリ選択［開拓／外交／建築／家族・世代／追悼］）。
- **タブ 3：追悼碑＆継承の誓いプレート**（記念碑風の落ち着いた額装パネルで、創設者一覧・標語・追悼者・世代の歩みを一望できる鑑賞画面）。

---

## 5. 最終チェックリスト
- [ ] 正準 6 文化名のみ使用・C# 5 厳守（`??` 禁止）・`RimWorld.Planet.World` 明示・`FinalizeInit(bool fromLoad)`・`List<Map>` 等省略禁止。
- [ ] 全 Scribe キーに `INH_Legacy_` プレフィックス。
- [ ] `InitialSize = new Vector2(1060f, 680f)`、全 `BeginScrollView` に `try/finally`、全 `Text/GUI` 状態復元、日英バイリンガル対応、0-DLC 安全。
- [ ] 省略なしの完全な `RimWorld17GenerationalLegacyArchiveController.cs` 全文を出力すること。
