# Web Gemini 向け実装指示書 #13：『継承圏』都市地区 交流イベント・短期客員協力者＆名物市況メモ コントローラ＆UI

以下の仕様に従って、RimWorld 1.7（Steam **1.7.5037 rev1386** / WaylithCLR）MOD「**継承圏（Inheritance Sphere）**」の原本設計書 第 2・8 節「24 都市訪問の旅情・文化交流イベント・都市ごとの特産市況＆短期客員職人/案内人の招聘」を実装する **1 ファイル完結の C# 5 ソースコード**（`WorldComponent`＋`Window`）を作成してください。

---

## 1. 出力してほしい成果物

- 配置予定パス：`C:\Inheritance\Source\World\RimWorld17DistrictEncounterAndHospitalityController.cs`
- 名前空間：`namespace Inheritance.World`
- 収録クラス（同一ファイル内）：
  1. `public sealed class CityMarketMemoRecord : IExposable`（都市ごとの名物・相場傾向・最新訪問日メモ）
  2. `public sealed class CulturalGuestSpecialistRecord : IExposable`（招聘中の短期客員協力者：文化・役割・残り日数・提供恩恵）
  3. `public sealed class DistrictEncounterEventRecord : IExposable`（都市地区で発生する 3 択文化交流イベント）
  4. `public sealed class RimWorld17DistrictEncounterAndHospitalityController : WorldComponent`
  5. `public sealed class RimWorld17DistrictEncounterAndHospitalityWindow : Window`
- `Build-1.7.ps1 -WithWorld` で **警告 0 / エラー 0** でコンパイルできる省略なしの完全版コードを出力すること。

---

## 2. 厳守すべき技術・コンパイル＆正準名称ルール（超重要）

- **C# 5 厳守（`/langversion:5`・`/warnaserror+`）**：`$"..."`、`?.`、`??`、`nameof(...)`、`=>`、`out var`、タプルは **一切使用禁止**。
- **RimWorld 1.7 固有注意点**：
  - コンストラクタは `public RimWorld17DistrictEncounterAndHospitalityController(RimWorld.Planet.World world) : base(world)`。
  - `FinalizeInit` は `public override void FinalizeInit(bool fromLoad)`。
  - `List<Map>` などのジェネリック型引数を省略しないこと。
- **参照可能アセンブリ**：`Assembly-CSharp.dll`、`Inheritance.Core.dll`、`UnityEngine.*`、`System.dll`、`System.Core.dll`、`System.Xml.dll` のみ。0-DLC 安全・簡体字禁止。
- **正準 6 文化・国家・首都名（架空名称の創作厳禁！）**：
  1. `"starmound"` — 星墓（碑原評議会／首都：第一碑庭）
  2. `"irontree"` — 鉄樹（根海共同体／首都：万根の庭）
  3. `"forge"` — 炉（炉路氏族連盟／首都：千炉環）
  4. `"whitecrown"` — 白冠（白冠諸侯盟約／首都：白冠の座）
  5. `"tidering"` — 潮環（潮衡水務連邦／首都：分水の都）
  6. `"skymark"` — 空標（遠標観測同盟／首都：灯群台）

---

## 3. 利用可能な既存 API（すべてコンパイル検証済み）

```csharp
bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
// liveCtrl.ImproveNationRelation(string targetNationId, int goodwillGain) -> string
RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
// host != null && host.IsEnabled && host.Campaign != null -> host.Campaign.CurrentDay
RimWorld17CityDistrictMapController distCtrl = RimWorld17CityDistrictMapController.Current;
// distCtrl.IsDistrictMapOpen, distCtrl.ActiveCityId
// 本拠地マップの実シルバー消費・DropPodUtility.DropThingsNear（500以下分割）
// Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.PositiveEvent / NeutralEvent)
```

---

## 4. 機能・UI 仕様（3 タブ構成・1060 × 680）

### A. コントローラ（`RimWorld17DistrictEncounterAndHospitalityController : WorldComponent`）
- `public static RimWorld17DistrictEncounterAndHospitalityController Current`
- 全 Scribe キーに `INH_DistrictEnc_` プレフィックス：
  - `List<CityMarketMemoRecord> marketMemos`（6 文化の主要都市・名物・買い時/売り時ヒント。5 日ごとに市況が緩やかに循環変動）
  - `List<CulturalGuestSpecialistRecord> activeGuests`（最大 2 名同時招聘可能、期間 10 日間）
  - `DistrictEncounterEventRecord currentEncounter`（現在の 3 択都市交流イベント）
  - `List<string> travelJournal`（最新 25 件の旅の記録）
  - `int totalEncountersResolved`, `int totalGuestsHosted`
- **3 つのコア体験**：
  1. **都市地区 3 択文化交流イベント (`DrawNextCityEncounter(string cultureKey)`)**：
     - 各文化に固有の旅情あふれるイベント（例：星墓の碑文解読会／鉄樹の林冠茶会／炉の夜間鍛造市／白冠の聖堂診療奉仕／潮環の潮見競漕／空標の灯台星見会）を発生。
     - **3 択**（①文化へ深く参加［小額シルバーまたは資材で友好 +6＆記念物資ドロップ］／②技術・噂を聞き取る［無料・市況メモ更新＆友好 +2］／③静かに見送り記録へ残す［無料・旅日記記録］）を提示し、選択前に結果を明記！
  2. **6 文化の短期客員協力者 招聘 (`InviteCulturalGuest(string cultureKey)`)**：
     - 本拠地シルバー `120` で 10 日間、各文化の専門客員（星墓の記録官／鉄樹の農林技師／炉の鍛造師範／白冠の巡回医師／潮環の水利商／空標の気象測量士）を招聘！
     - 契約期間中、5 日目に **実物のお土産・支援資材ドロップポッド**（医薬品・スチール・保存食・コンポーネント等、スタック上限遵守）を届け、契約満了時に友好 `+5` ＆旅日記へ記録を残す。
  3. **6 文化・名物＆市況メモ帳 (`RefreshMarketMemos`)**：
     - 今どの文化圏で「食料」「スチール」「医薬品」「工芸品」が需要高／供給豊富かを一覧化（キャラバン交易の計画ツールとして実用的！）。

### B. ウィンドウ UI（`RimWorld17DistrictEncounterAndHospitalityWindow : Window`・1060 × 680）
- **タブ 1：都市交流イベント（3 択）** — 6 文化選択ボタン＋イベント本文カード＋3 択（予想効果プレビュー付）＋旅日記フィード。
- **タブ 2：文化客員・短期協力者の招聘（最大 2 名）** — 6 文化の客員カード（費用 120 銀・期間 10 日・恩恵説明・招聘ボタン）＋現在の滞在客員ステータス。
- **タブ 3：六文化・名物＆市況メモ帳** — 6 都市の特産品・需要/供給トレンド表＋`[最新市況を照会]` ボタン。

---

## 5. 最終チェックリスト
- [ ] 正準 6 文化キー＆名称のみ使用・C# 5 厳守（`??` 禁止）・`RimWorld.Planet.World` 明示・`FinalizeInit(bool fromLoad)`・`List<Map>` 等省略禁止。
- [ ] 全 Scribe キーに `INH_DistrictEnc_` プレフィックス。Silver/物資ドロップは `stackLimit` 遵守。
- [ ] `InitialSize = new Vector2(1060f, 680f)`、全 `BeginScrollView` に `try/finally`、全 `Text/GUI` 状態復元、日英バイリンガル対応、0-DLC 安全。
- [ ] 省略なしの完全な `RimWorld17DistrictEncounterAndHospitalityController.cs` 全文を出力すること。
