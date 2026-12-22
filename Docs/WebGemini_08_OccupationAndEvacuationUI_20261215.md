# Web Gemini 向け実装指示書 #8：『継承圏』占領都市統治 ＆ プレイヤー都市失陥・優先退避・奪還台帳コントローラ＆UI

以下の仕様に従って、RimWorld 1.7（Steam **1.7.5037 rev1386** / WaylithCLR）MOD「**継承圏（Inheritance Sphere）**」の原本設計書 第 3 節後半＆第 14 節「占領した街の管理・運営」および「プレイヤー都市の失陥・退避・再建・奪還」を実装する **1 ファイル完結の C# 5 ソースコード**（`WorldComponent`＋`Window`）を作成してください。

---

## 1. 出力してほしい成果物

1. **省略なしの完全な単一 C# 5 ソースファイル**
   - 配置予定パス：`C:\Inheritance\Source\World\RimWorld17OccupationAndEvacuationController.cs`
   - 名前空間：`namespace Inheritance.World`
   - 収録クラス（同一ファイル内）：
     1. `public sealed class OccupiedCityRecord : IExposable`（占領都市の管理国・元文化・3 統治方針・被害/復興・反乱リスク記録）
     2. `public sealed class CapturedPlayerCityRecord : IExposable`（失陥したプレイヤー拠点の建物/被害/残留住民・避難記録・奪還状態）
     3. `public sealed class RimWorld17OccupationAndEvacuationController : WorldComponent`
     4. `public sealed class RimWorld17OccupationAndEvacuationWindow : Window`
   - そのまま保存して `Build-1.7.ps1 -WithWorld` で **警告 0 / エラー 0** でコンパイルできる完全版コードを出力すること。

---

## 2. 厳守すべき技術・コンパイルルール（超重要）

- **C# 5 厳守（`/langversion:5`・`/warnaserror+`）**：`$"..."`、`?.`、`??`、`nameof(...)`、`=>`、`out var`、タプルは **一切使用禁止**。
- **RimWorld 1.7 固有注意点**：
  - コンストラクタは必ず `public RimWorld17OccupationAndEvacuationController(RimWorld.Planet.World world) : base(world)` と完全修飾すること。
  - `FinalizeInit` を使う場合は必ず `public override void FinalizeInit(bool fromLoad)` とすること。
  - `DiplomacyStance` は `Allied, NonAggression, Neutral, Tense, Hostile, Truce` のみ（`War` は禁止）。
  - ジェネリック型 `List<Map>` 等を省略しないこと。
- **参照可能アセンブリ**：`Assembly-CSharp.dll`、`Inheritance.Core.dll`、`UnityEngine.*`、`System.dll`、`System.Core.dll`、`System.Xml.dll` のみ。**`System.Xml.Linq` 禁止**・**Anomaly 完全除外**・**0-DLC 安全**・**簡体字禁止**。

---

## 3. 利用可能な既存 API（すべてコンパイル検証済み）

```csharp
bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
// liveCtrl.ImproveNationRelation(string targetNationId, int goodwillGain) -> string
// liveCtrl.FocusCityOnWorldMap(string cityId) -> bool
RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
// host.IsEnabled, host.Campaign.CurrentDay, host.Campaign.World
RimWorld17CityDefenseAndLiberationController defCtrl = RimWorld17CityDefenseAndLiberationController.Current;
// defCtrl.ActiveSieges

// 本拠地マップの入植者・動物・積荷重量の実測（Find.Maps != null 確認必須）
// map.IsPlayerHome, map.mapPawns.FreeColonists, map.mapPawns.SpawnedColonyAnimals
// Silver ドロップ時は必ず ThingDefOf.Silver.stackLimit (500) 以下に分割して DropPodUtility.DropThingsNear(...)
// Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.NeutralEvent / PositiveEvent / NegativeEvent)
```

---

## 4. 機能・UI 仕様（設計書 第 3・14 節忠実実装・2 タブ構成）

### タブ 1：占領都市の統治（元文化保持・二重徴税防止・反乱兆候管理）
- 設計書原則：
  - **元の文化（`originalCultureKey`）** と **現在の管理国（`controllingNationId`、`player` または 6 国家）** を厳密に分離して表示（占領しても住民や建築の元文化を消さない）。
  - 3 つの統治方針を切替可能：
    1. **現地自治（LocalAutonomy）**：文化尊重・反乱リスク低・純税収控えめ（80 銀/7 日）
    2. **共同行政（JointAdmin）**：復興速度高・均衡型（130 銀/7 日・復興 +15%）
    3. **直接統治（DirectRule）**：高生産（190 銀/7 日）だが守備負担＆抵抗リスク増
  - 占領直後は被害度（`damagePercent`）に応じて稼働率が低下し、守備費・復興費を差し引いた **純税収** のみを 7 日ごとに受領可能（無料全生産禁止＆二重徴税防止）。
  - 反乱リスクには具体的な理由（被害残存・税負担・直接統治摩擦）を表示し、**「復興資材支援（スチール 30 で被害 -20%＆反乱 -15%）」** や **「旧国へ外交返還（友好 +25）」** で平和解決可能。
  - テスト＆実戦用に、包囲解放や作戦で保護・統治下に入った都市を登録できる「暫定保護統治の開始」アクションも用意。

### タブ 2：プレイヤー都市の侵攻予告・優先退避計画＆失陥/奪還台帳
- 設計書原則：
  - **優先退避シミュレーター＆実行**：本拠地マップの実在する入植者（子供・負傷者を自動優先分類！）、運搬動物、および重要物資（食料・医薬品・シルバー・コンポーネント）の実重量と積載可能量を自動計算し、「安全退避計画」を可視化！
  - **最後の街からの野営再起**：もし全拠点が失陥しても、持ち出した人員・動物・積荷のみで新天地野営地から再起する記録を残せる（持ち出さなかった在庫を無償復元しない）。
  - **失陥都市の保存台帳＆奪還作戦**：失陥したプレイヤー都市の ID・元名称・被害度・残留住民の個体状態区分（捕虜 X 名／占領下住民 Y 名／逃亡 Z 名）を消去せず台帳に保持し、**「軍事奪還作戦の開始」** または **「外交返還交渉（シルバー＋友好条件）」** により当時の被害・修復状態を引き継いだまま奪還・残留住民救出を実行できる！

### ウィンドウ UI（`RimWorld17OccupationAndEvacuationWindow : Window`・1060 × 680）
- 上部 2 タブ：`[占領都市の統治管理]` / `[自拠点の退避計画＆失陥都市奪還台帳]`
- 各タブとも左右 2 ペイン（左：都市・台帳一覧／右：詳細ステータスバー・統治方針切替・優先退避重量ゲージ・アクションボタン）。

---

## 5. 最終チェックリスト
- [ ] C# 5 厳守（`??` 含め禁止構文 0）・`RimWorld.Planet.World` 明示・`FinalizeInit(bool fromLoad)`・`System.Xml.Linq` 0・`Anomaly` 0。
- [ ] 全 Scribe キーに `INH_OccEvac_` プレフィックス。Silver ドロップは 500 分割対応。
- [ ] `InitialSize = new Vector2(1060f, 680f)`、全 `BeginScrollView` に `try/finally`、全 `Text/GUI` 状態復元、0-DLC 安全。
- [ ] 省略なしの完全な `RimWorld17OccupationAndEvacuationController.cs` 全文を出力すること。
