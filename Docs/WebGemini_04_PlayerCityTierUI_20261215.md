# Web Gemini 向け実装指示書 #4：『継承圏』プレイヤー都市 4 段階（L1〜L4）発展＆平和専門化ボード UI

以下の仕様に従って、RimWorld 1.7（Steam **1.7.5037 rev1386** / WaylithCLR）MOD「**継承圏（Inheritance Sphere）**」の原本設計書 第 3・14・15 節「プレイヤーの街の 4 段階発展・主都指定・平和な街の専門化」を実装する **1 ファイル完結の C# 5 ソースコード**（`WorldComponent`＋`Window`）を作成してください。

---

## 1. 出力してほしい成果物

1. **省略なしの完全な単一 C# 5 ソースファイル**
   - 配置予定パス：`C:\Inheritance\Source\World\RimWorld17PlayerCityTierController.cs`
   - 名前空間：`namespace Inheritance.World`
   - 収録クラス（同一ファイル内）：
     1. `public sealed class PlayerCityProgressRecord : IExposable`（拠点マップごとの現在段階 L1〜L4・最高到達段階・主都フラグ・平和専門化種別）
     2. `public sealed class RimWorld17PlayerCityTierController : WorldComponent`（実マップ測定・ヒステリシス付き昇格判定・主都指定・平和 4 専門化支援・`INH_PlayerCity_*` Scribe 永続化）
     3. `public sealed class RimWorld17PlayerCityTierWindow : Window`（拠点一覧・L1→L4 昇格条件チェックリスト＆ゲージ・主都指定・平和 4 専門化選択カード UI）
   - `// ...` や `TODO` は一切書かず、そのまま保存して `Build-1.7.ps1 -WithWorld` で **警告 0 / エラー 0** でコンパイルできる完全版コードとして出力すること。

---

## 2. 厳守すべき技術・仕様ルール

- **C# 5 厳守（`/langversion:5`・`/warnaserror+`）**：`$"..."`、`?.`、`??`、`nameof(...)`、`=>`、`out var`、タプル禁止。
- **参照可能アセンブリ**：`Assembly-CSharp.dll`（`Verse`, `RimWorld`, `RimWorld.Planet`）、`Inheritance.Core.dll`（`Inheritance.Core`）、`UnityEngine.*`、`System.dll`、`System.Core.dll`、`System.Xml.dll` のみ。**`System.Xml.Linq` 禁止**。
- **0-DLC 完全安全**・**Anomaly 完全除外**・**簡体字禁止**。

---

## 3. 利用可能な既存 API（すべてコンパイル検証済み）

```csharp
bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;

// プレイヤー本拠地マップ一覧と実測値
// Find.Maps -> map.IsPlayerHome, map.uniqueID, map.Parent.Label (nullチェック必須)
// 入植者数: map.mapPawns.FreeColonists.Count
// ベッド数: map.listerBuildings.AllBuildingsColonistOfClass<Building_Bed>().Count()
// 作業台・研究卓数: map.listerBuildings.AllBuildingsColonistOfClass<Building_WorkTable>().Count() / <Building_ResearchBench>().Count()
// 食料総栄養: map.resourceCounter != null ? map.resourceCounter.TotalHumanEdibleNutrition : 0f
// 所持シルバー: map.listerThings.ThingsOfDef(ThingDefOf.Silver) の stackCount 合計
// 文化建築数: map.listerBuildings.allBuildingsColonist のうち def.defName.StartsWith("INH_Arch_") または "INH_Exch_"
// 医薬品数: ThingCategoryDefOf.Medicine に属するマップ上アイテム数または MedicineHerbal/MedicineIndustrial の合計

// 専門化支援ドロップポッド:
// IntVec3 spot = DropCellFinder.TradeDropSpot(map);
// DropPodUtility.DropThingsNear(spot, map, things, 110, false, false, true, false);
// 祝賀レター: Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.PositiveEvent);
```

---

## 4. 機能・UI 仕様（設計書 第 3・14・15 節忠実実装）

設計書の核心思想：
> - プレイヤーの街にも **L1（村）→ L2（町）→ L3（都市）→ L4（大都市）** の 4 段階を適用する。
> - 人口だけでなく **食料・住居・医療・生産・文化設備・備蓄** が整うことで昇格させ、**一時的な人口増減だけで段階を上下させない（ヒステリシス／降格保護）**。
> - 複数拠点を持つ場合は、そのうち **1 つを主都（Capital）に指定** できる（特定種族の人数を必須にしない）。
> - L2 以上に発展した街は、**平和な街の 4 専門化**（地域医療拠点／交易の中心／共同研究都市／文化遺産の都）を選べ、7 日ごとの定期支援（医療補給・交易ボーナス・研究協力・友好向上）を受けられる。

### A. 4 段階の明確な昇格基準（実マップ測定）
- **L1（村・集落）**：初期状態（入植者 1 名〜）
- **L2（町）**：入植者 5 名以上 ＆ ベッド 5 床以上 ＆ 食料栄養 15 以上 ＆ 作業台/研究卓 合計 2 台以上
- **L3（都市）**：入植者 8 名以上 ＆ ベッド 8 床以上 ＆ 食料栄養 35 以上 ＆ 作業台/研究卓 合計 5 台以上 ＆ 文化建築（`INH_Arch_*`/`INH_Exch_*`）2 棟以上 ＆ シルバー 500 以上
- **L4（大都市）**：入植者 12 名以上 ＆ ベッド 12 床以上 ＆ 食料栄養 60 以上 ＆ 作業台/研究卓 合計 8 台以上 ＆ 文化建築 4 棟以上 ＆ シルバー 1500 以上
- **ヒステリシス（降格保護）**：一度昇格した段階は、一時的な遠征・死傷で下回っても即座には降格させず、「維持警戒中（支援推奨）」と表示して安定運用を守る。

### B. 平和な街の 4 専門化（L2 以上で選択可・7 日クールダウンで専門支援発動可）
1. `MedicalHub` — **地域医療拠点**（7 日ごとに医薬品補給ポッド＋全入植者への温かな士気支援）
2. `TradeCenter` — **交易の中心**（7 日ごとに交易配当シルバー投下［スタック上限 500 分割］＋文化商隊との友好+2）
3. `ResearchCity` — **共同研究都市**（7 日ごとに現在研究中のプロジェクトへ進捗ボーナス付与＋資材支援）
4. `HeritageCapital` — **文化遺産の都**（7 日ごとに六国家すべてとの友好+2＋入植者士気向上）

### C. ウィンドウ UI（`RimWorld17PlayerCityTierWindow : Window`・1040 × 680）
- **左ペイン（幅 280px）**：プレイヤーの全本拠地リスト（主都には金色の `★ 主都` バッジ、現在段階 `L1`〜`L4`、専門化バッジ、`[主都に指定]` ボタン）。
- **右ペイン（幅 720px・選択拠点の詳細）**：
  - 上段：拠点名・現在段階（L1 村〜L4 大都市）・総合達成ゲージ・`[今すぐ再評価＆昇格判定]` ボタン。
  - 中段：**次の段階への昇格条件チェックリスト（6 項目すべてに `✓ / ×` と横ゲージ：`入植者 X/Y`、`ベッド X/Y`、`食料栄養 X/Y`、`生産/研究設備 X/Y`、`継承圏文化建築 X/Y`、`備蓄シルバー X/Y`）**。
  - 下段：**平和な街の 4 専門化カード（2×2 グリッド）**＋選択中の専門化支援を今すぐ受領できる **`[専門拠点の定期恩恵を受け取る（7日周期）]`** ボタン！

---

## 5. 最終チェックリスト
- [ ] C# 5 禁止構文・`System.Xml.Linq`・`Anomaly` が 0 件。
- [ ] Silver 等をドロップする際は必ず `def.stackLimit`（500）以下に分割する安全ループを使用。
- [ ] 全 Scribe キーに `INH_PlayerCity_` プレフィックス。
- [ ] `InitialSize = new Vector2(1040f, 680f)`、全 `BeginScrollView` に `try/finally`、全 `Text/GUI` 状態復元。
- [ ] 省略なしの完全な `RimWorld17PlayerCityTierController.cs` 全文を出力すること。
