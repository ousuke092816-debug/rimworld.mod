# Web Gemini 向け実装指示書 #7：『継承圏』裏切り・秘密工作・兆候ニュース＆調査依頼コントローラ＆UI

以下の仕様に従って、RimWorld 1.7（Steam **1.7.5037 rev1386** / WaylithCLR）MOD「**継承圏（Inheritance Sphere）**」の原本設計書 第 3 節「国家間の外交、同盟、裏切り（秘密工作・兆候・調査依頼・誤情報の訂正）」を実装する **1 ファイル完結の C# 5 ソースコード**（`WorldComponent`＋`Window`）を作成してください。

---

## 1. 出力してほしい成果物

1. **省略なしの完全な単一 C# 5 ソースファイル**
   - 配置予定パス：`C:\Inheritance\Source\World\RimWorld17IntrigueAndBetrayalController.cs`
   - 名前空間：`namespace Inheritance.World`
   - 収録クラス（同一ファイル内）：
     1. `public sealed class ActiveIntrigueCaseRecord : IExposable`（1 件の疑惑・調査・解決データ）
     2. `public sealed class RimWorld17IntrigueAndBetrayalController : WorldComponent`
     3. `public sealed class RimWorld17IntrigueWindow : Window`
   - そのまま保存して `Build-1.7.ps1 -WithWorld` で **警告 0 / エラー 0** でコンパイルできる完全版コードを出力すること。

---

## 2. 厳守すべき技術・コンパイルルール（超重要）

- **C# 5 厳守（`/langversion:5`・`/warnaserror+`）**：
  - `$"..."`、`?.`、`??`、`nameof(...)`、式形式メンバー（`=>`）、`out var`、タプルは **一切使用禁止**（特に `??` は必ず `x != null ? x : ""` にすること）。
- **RimWorld 1.7 固有の落とし穴を必ず回避すること**：
  - `WorldComponent` コンストラクタ引数は必ず `RimWorld.Planet.World world` と完全修飾すること（`World` のみだと `Inheritance.World` 名前空間と衝突します！）。
  - `FinalizeInit` をオーバーライドする場合は必ず `public override void FinalizeInit(bool fromLoad)` とすること。
  - `DiplomacyStance` の列挙値は `Allied, NonAggression, Neutral, Tense, Hostile, Truce` の 6 個のみ（`War` は存在しません！）。
  - ジェネリック型 `List<Map>` 等を省略せず必ず型引数を書くこと。
- **参照可能アセンブリ**：`Assembly-CSharp.dll`、`Inheritance.Core.dll`、`UnityEngine.*`、`System.dll`、`System.Core.dll`、`System.Xml.dll` のみ。**`System.Xml.Linq` 禁止**・**Anomaly 完全除外**・**0-DLC 安全**・**簡体字禁止**。

---

## 3. 利用可能な既存 API（すべてコンパイル検証済み）

```csharp
bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
// liveCtrl.ImproveNationRelation(string targetNationId, int goodwillGain) -> string
RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
// host != null && host.IsEnabled && host.Campaign != null -> host.Campaign.CurrentDay
RimWorld17SixNationTreatyController treatyCtrl = RimWorld17SixNationTreatyController.Current;
// treatyCtrl.HasTreaty(string cultureKey, SixNationTreatyKind kind)
RimWorld17TechExchangeController techCtrl = RimWorld17TechExchangeController.Current;
// techCtrl.GetCultureGoodwill(string cultureKey) -> int

// 本拠地マップのシルバー確認・消費（Find.Maps != null 確認必須、ドロップ時は stackLimit 500 以下に分割）
// Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.NeutralEvent / NegativeEvent / PositiveEvent)
```

---

## 4. 機能・UI 仕様（設計書 第 3 節「裏切り・秘密工作」忠実実装）

設計書の核心思想：
> - 裏切りは **5 つの具体的な行為**（①援軍の無断撤回／②敵対国との秘密協定／③輸出品の横流し／④通行権の軍事悪用／⑤国境都市の寝返り工作）で表現する。
> - **疑惑だけで自動的に全面戦争を確定させない**。まず不審な兆候（不審な交易・使節の失踪・守備隊の移動）を通知し、**調査依頼**によって真実か**誤情報（冤罪）**かを確認できる。
> - 誤情報だった場合は訂正でき、相手国との信頼が回復する。事実だった場合は「①抗議と再交渉／②制裁と信用糾弾／③黙認して裏補償を受領」の 3 択を選べ、選択前に予想される代償を確認できる。

### A. コントローラ（`RimWorld17IntrigueAndBetrayalController : WorldComponent`）
- `public static RimWorld17IntrigueAndBetrayalController Current`
- 永続化データ（全 Scribe キーに `INH_Intrigue_` プレフィックス）：
  - `List<ActiveIntrigueCaseRecord> activeCases`（最大 3 件同時進行）
  - `List<string> resolvedHistory`（最新 20 件の解決記録）
  - `int totalInvestigatedCount`, `int falseFlagsClearedCount`, `int betrayalsExposedCount`
  - `int lastAutoEventDay`
- 10 日ごとに自動で 1 件の疑惑兆候を発生（同時 2 件未満のとき）＋ UI から手動で `[新たな兆候を偵察・受信]`（確認・テスト用）も可能。
- 各疑惑（`ActiveIntrigueCaseRecord`）の状態遷移：
  1. **`Suspected`（疑惑・兆候段階）**：対象国・5 手口のいずれか・兆候テキスト・裏の真偽フラグ（約 35% は誤情報／65% は事実、調査するまでプレイヤーには非公開！）。
  2. **`Investigated`（調査完了段階）**：
     - 調査手段 2 種：`[使節調査（無料・友好-2）]` または `[専門調査網（80 シルバー消費・摩擦なし）]`。
     - 結果が **誤情報（冤罪）** なら即座に「誤報を訂正して謝罪・関係改善（対象国友好 +8）」ボタンが有効化！
     - 結果が **事実（裏切り確定）** なら 3 択決議（各ボタンに予想される友好・物資・第三国への影響を事前明記！）：
       - **案 A：正式抗議と再交渉**（対象国 -8、第三国からの信頼 +3、賠償スチール 45 ドロップ）
       - **案 B：公開糾弾と厳格制裁**（対象国 -18、全第三国友好 +6、賠償シルバー 180 ドロップ）
       - **案 C：水面下で黙認し裏補償を得る**（対象国 +4、賠償シルバー 240 ドロップ、ただし自国信用ログに記録）
  3. **`Resolved`（解決済み）**：履歴へ記録。

### B. ウィンドウ UI（`RimWorld17IntrigueWindow : Window`・1040 × 680）
- **ヘッダー**：タイトル「継承圏 — 秘密工作・裏切り調査局」、累計統計（調査数・冤罪訂正数・裏切り摘発数）、`[新たな国境兆候を偵察する]` ボタン。
- **左ペイン（幅 340px）**：進行中の疑惑ケース一覧（`[疑惑中]`＝黄、`[調査済：事実]`＝赤、`[調査済：誤情報]`＝水色）＋下段に過去解決履歴。
- **右ペイン（幅 660px）**：選択ケースの詳細調査カード（対象国・5 手口・兆候レポート・調査実行ボタン 2 種・判明後の 3 択/冤罪訂正ボタンと**選択前の代償プレビュー枠**）。

---

## 5. 最終チェックリスト
- [ ] C# 5 厳守（`??` 含め禁止構文 0）・`RimWorld.Planet.World` 明示・`FinalizeInit(bool fromLoad)`・`System.Xml.Linq` 0・`Anomaly` 0。
- [ ] `InitialSize = new Vector2(1040f, 680f)`、全 `BeginScrollView` に `try/finally`、全 `Text/GUI` 状態復元、0-DLC 安全。
- [ ] 省略なしの完全な `RimWorld17IntrigueAndBetrayalController.cs` 全文を出力すること。
