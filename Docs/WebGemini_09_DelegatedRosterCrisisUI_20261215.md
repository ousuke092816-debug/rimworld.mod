# Web Gemini 向け実装指示書 #9：『継承圏』委任拠点 住民・動物異動名簿 ＆ 3 択戦略危機イベントコントローラ＆UI

以下の仕様に従って、RimWorld 1.7（Steam **1.7.5037 rev1386** / WaylithCLR）MOD「**継承圏（Inheritance Sphere）**」の原本設計書 第 7・14 節「拠点連絡局・委任拠点への人員/動物異動および委任拠点の防衛・救援・退避 3 択戦略イベント」を実装する **1 ファイル完結の C# 5 ソースコード**（`WorldComponent`＋`Window`）を作成してください。

---

## 1. 出力してほしい成果物

1. **省略なしの完全な単一 C# 5 ソースファイル**
   - 配置予定パス：`C:\Inheritance\Source\Colony\RimWorld17DelegatedRosterAndCrisisController.cs`
   - 名前空間：`namespace Inheritance.Colony`
   - 収録クラス（同一ファイル内）：
     1. `public sealed class DelegatedRosterEntryRecord : IExposable`（委任拠点へ配置登録された人員・動物の台帳レコード）
     2. `public sealed class DelegatedCrisisEventRecord : IExposable`（委任拠点で発生した 3 択戦略危機レコード）
     3. `public sealed class RimWorld17DelegatedRosterAndCrisisController : WorldComponent`
     4. `public sealed class RimWorld17DelegatedRosterAndCrisisWindow : Window`
   - そのまま保存して `Build-1.7.ps1 -WithWorld -WithColony` で **警告 0 / エラー 0** でコンパイルできる完全版コードを出力すること。

---

## 2. 厳守すべき技術・コンパイルルール（超重要）

- **C# 5 厳守（`/langversion:5`・`/warnaserror+`）**：`$"..."`、`?.`、`??`、`nameof(...)`、`=>`、`out var`、タプルは **一切使用禁止**。
- **アセンブリ依存制約（超重要！）**：
  - `Inheritance.Colony.dll` は **`Assembly-CSharp.dll` と `Inheritance.Core.dll` のみを参照**します（**`Inheritance.World` 名前空間は参照できません！絶対に `using Inheritance.World;` を書かないこと！**）。
- **RimWorld 1.7 固有注意点**：
  - コンストラクタは必ず `public RimWorld17DelegatedRosterAndCrisisController(RimWorld.Planet.World world) : base(world)` と完全修飾すること。
  - `FinalizeInit` を使う場合は必ず `public override void FinalizeInit(bool fromLoad)` とすること。
  - ジェネリック型 `List<Map>` 等を省略せず必ず型引数を書くこと。
- **参照可能アセンブリ**：`Assembly-CSharp.dll`（`Verse`, `RimWorld`, `RimWorld.Planet`）、`Inheritance.Core.dll`（`Inheritance.Core`）、`UnityEngine.*`、`System.dll`、`System.Core.dll`、`System.Xml.dll` のみ。**`System.Xml.Linq` 禁止**・**Anomaly 完全除外**・**0-DLC 安全**・**簡体字禁止**。

---

## 3. 利用可能な既存 API（`Inheritance.Colony` 内でコンパイル検証済み）

```csharp
// 言語判定（Colony 側で安全に判定）
private static bool IsJapanese()
{
    return LanguageDatabase.activeLanguage != null
        && LanguageDatabase.activeLanguage.folderName != null
        && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase);
}

// 既存委任ロジスティクス（同一アセンブリ Inheritance.Colony 内）
RimWorld17DelegatedLogisticsRuntime logi = RimWorld17DelegatedLogisticsRuntime.Current;
// ※null の場合も安全に既定の委任拠点リスト（例："site_frontier_agri", "site_ridge_mine" 等）へフォールバック可能にする

// 本拠地マップの実在入植者・運搬動物・資材（Find.Maps != null 確認必須）
// map.IsPlayerHome, map.mapPawns.FreeColonists (Pawn.ThingID, Pawn.LabelShortCap)
// map.mapPawns.SpawnedColonyAnimals (Pawn.ThingID, Pawn.LabelShortCap, Pawn.RaceProps.packAnimal)
// 物資確認・消費：ThingDefOf.Steel, ThingDefOf.Silver, ThingDefOf.MedicineIndustrial / MedicineHerbal, MealSurvivalPack
// 報酬・回収ポッド：DropPodUtility.DropThingsNear(...)（stackLimit 遵守）
// 緊急通知レター：Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.ThreatSmall / PositiveEvent)
```

---

## 4. 機能・UI 仕様（設計書 第 7・14 節忠実実装・2 タブ構成）

### タブ 1：委任拠点・住民＆運搬動物 異動名簿（二重登録防止）
- 委任拠点（5 専門：農業／採掘／鍛造／交易／医薬）ごとの配属名簿を表示。
- 本拠地の入植者・運搬動物一覧から **1 クリックで「派遣登録（委任連絡局へ配属予約）」**・**「本拠地へ帰還解除」** ができ、同じ `Pawn.ThingID` が複数拠点へ二重登録されることを厳格に禁止（二重計上防止ガード）。
- 各入植者の得意スキル（農耕・採掘・工芸・社交・医療）を読み取り、配属先の専門と合致しているか **`[適性◎]` / `[適性○]`** バッジで表示！

### タブ 2：委任拠点 3 択戦略危機イベント（防衛／救援／退避）
- 委任拠点に発生する 3 種の危機（①敵襲接近／②冬季補給途絶／③疫病・衛生危機）を管理（7 日周期の自動評価＋ UI から `[辺境警戒スキャン（危機テスト発生）]` ボタン対応）。
- 設計書第 14 節どおり、通知なしに委任拠点を消失させず、必ず **3 択の戦略判断** を提示：
  1. **案 A：現地防衛・現地対応**（本拠地コスト 0・現地配属人数が多いほど成功率高・成功時ボーナス物資、軽微損耗リスクあり）
  2. **案 B：本拠地から緊急空輸救援**（本拠地の実資材［スチール 35 または医薬品 4 または食料］を消費して **100% 確実に拠点防衛＆信頼回復**）
  3. **案 C：安全退避・一時引揚げ**（人員・動物を無傷で本拠地名簿へ帰還させ、施設のみ一時休止にする安全策）
- 解決履歴（最新 20 件）と累計防衛成功数を `INH_DelRoster_*` Scribe キーで完全永続化。

### ウィンドウ UI（`RimWorld17DelegatedRosterAndCrisisWindow : Window`・1040 × 680）
- 上部 2 タブ：`[委任名簿・人員＆動物異動]` / `[委任拠点 危機対応（3択）]`
- 各タブとも左右 2 ペイン、日英完全対応、危機発生中はタブ見出しに `(警報 N 件)` バッジ表示。

---

## 5. 最終チェックリスト
- [ ] **`using Inheritance.World;` を絶対に書かないこと**（`Inheritance.Colony` 独立コンパイル厳守）。
- [ ] C# 5 厳守（`??` 含め禁止構文 0）・`RimWorld.Planet.World` 明示・`FinalizeInit(bool fromLoad)`・`System.Xml.Linq` 0・`Anomaly` 0。
- [ ] 全 Scribe キーに `INH_DelRoster_` プレフィックス。
- [ ] `InitialSize = new Vector2(1040f, 680f)`、全 `BeginScrollView` に `try/finally`、全 `Text/GUI` 状態復元、0-DLC 安全。
- [ ] 省略なしの完全な `RimWorld17DelegatedRosterAndCrisisController.cs` 全文を出力すること。
