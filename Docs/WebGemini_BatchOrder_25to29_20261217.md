# Web Gemini 専属 Gem 連続オーダーシート 第 3 弾（#25〜#29：5 本まとめ）

**使い方（新しいチャットを 1 つ開いて連続 5 本！）**
1. 登録済みの **『継承圏 UI 専属プログラマー』Gem** でチャットを **1 つだけ** 開く。
2. このファイルを貼って **「まず #25 を全文出力して」** → DL → **「続けて #26 を全文出力して」** …と `#29` まで一言連打！
3. 終わったら Antigravity に **「DL したよ」と一言だけ** 伝えるだけで自動回収・統合・実機 1.7.5037 検証まで完了します！

---

## #25：委任拠点 医療トリアージ・疫病隔離＆医薬品管理盤（Colony 独立）
- **配置パス**：`C:\Inheritance\Source\Colony\RimWorld17DelegatedMedicalTriageController.cs`
- **名前空間**：`namespace Inheritance.Colony`（※`using Inheritance.World;` 絶対禁止！）
- **収録クラス**：
  1. `public sealed class DelegatedMedicalCaseRecord : IExposable`（症例 ID・委任拠点名・患者名・症状［軽傷/重傷/季節疫病］・状態［Waiting/HeldUnresolved/Treated/Evacuated］・予約医薬品数・発生日）
  2. `public sealed class RimWorld17DelegatedMedicalTriageController : WorldComponent`（`Current`、Scribe プレフィックス `INH_DelMed_`）
  3. `public sealed class RimWorld17DelegatedMedicalTriageWindow : Window`（`1040 × 680`）
- **主な機能＆UI（2 タブ）**：
  - **タブ 1：トリアージ待機＆治療・保留解消**：待機中の症例に対し **「本拠地医薬品で治療（薬草 2 または工業薬 1 消費）」**・**「保留（HeldUnresolved）症例の明示的再調整／予約解放（在庫凍結ゼロ保証！）」**・**「本拠地へ医療搬送」** を実行可能。テスト用の「新規症例を受信」ボタン付。
  - **タブ 2：委任拠点 医療備蓄＆治療実績**：本拠地の薬草/工業医薬品の実在庫表示、累計治癒数、治療履歴（最新 25 件）。

---

## #26：委任拠点 建築拡張・施設アップグレード台帳（Colony 独立）
- **配置パス**：`C:\Inheritance\Source\Colony\RimWorld17DelegatedFacilityUpgradeController.cs`
- **名前空間**：`namespace Inheritance.Colony`（※`using Inheritance.World;` 絶対禁止！）
- **収録クラス**：
  1. `public sealed class DelegatedSiteUpgradeRecord : IExposable`（拠点 ID・専門名・現在 Tier 1〜3・累計投資スチール・累計投資シルバー・最終拡張日）
  2. `public sealed class RimWorld17DelegatedFacilityUpgradeController : WorldComponent`（`Current`、Scribe プレフィックス `INH_DelUpgr_`）
  3. `public sealed class RimWorld17DelegatedFacilityUpgradeWindow : Window`（`1040 × 680`）
- **主な機能＆UI（2 タブ）**：
  - **タブ 1：5 専門委任拠点の段階拡張（Tier 1 → Tier 3）**：農業・採掘・鍛造・交易・医薬の 5 拠点ごとに現在 Tier、産出効率倍率（1.0× / 1.35× / 1.75×）、次段階コスト（Tier 2＝スチール 60＋銀 80、Tier 3＝スチール 120＋銀 180）を表示し、本拠地の実資材を消費して 1 クリック拡張可能！
  - **タブ 2：設備投資サマリ＆拡張履歴**：全 5 拠点の合計 Tier、投資総額、拡張ログ（最新 25 件）。

---

## #27：六文化 24 機能建築・施設リンク＆建築計画図鑑（Core 独立）
- **配置パス**：`C:\Inheritance\Source\Core\RimWorld17ArchitectureBlueprintGuideController.cs`
- **名前空間**：`namespace Inheritance.Core`（※`using Inheritance.World;` / `using Inheritance.Colony;` 絶対禁止！）
- **収録クラス**：
  1. `public sealed class ArchitectureWishlistRecord : IExposable`（`defName`・メモ・建築済マーク）
  2. `public sealed class RimWorld17ArchitectureBlueprintGuideController : WorldComponent`（`Current`、Scribe プレフィックス `INH_ArchGuide_`）
  3. `public sealed class RimWorld17ArchitectureBlueprintGuideWindow : Window`（`1080 × 680`）
- **主な機能＆UI（2 タブ）**：
  - **タブ 1：24 機能建築カタログ＆実マップ照合**：`DefDatabase<ThingDef>` から `INH_Arch_*` を自動抽出し、6 文化フィルタ付で `label`・`description`・実 `costList`・`WorkToBuild`・施設リンク効果・本拠地マップでの既存建築数をリアルタイム表示！各建築に **`[★建築計画に追加]`** ボタン付。
  - **タブ 2：自拠点 建築ウィッシュリスト＆必要資材合計**：ブックマークした建築の合計スチール・コンポーネント必要量を自動合算し、本拠地の実在庫と過不足比較バーを表示！

---

## #28：Odyssey 軌道リレー・古代遺跡調査＆グラヴ技術ログ（World）
- **配置パス**：`C:\Inheritance\Source\World\RimWorld17OrbitalRelayAndRuinsController.cs`
- **名前空間**：`namespace Inheritance.World`
- **収録クラス**：
  1. `public sealed class AncientSiteSurveyRecord : IExposable`（遺跡 ID・名称・関連文化・調査段階 0〜100・発見遺物メモ・完了日）
  2. `public sealed class RimWorld17OrbitalRelayAndRuinsController : WorldComponent`（`Current`、Scribe プレフィックス `INH_Orbital_`）
  3. `public sealed class RimWorld17OrbitalRelayAndRuinsWindow : Window`（`1060 × 680`）
- **主な機能＆UI（2 タブ）**：
  - **タブ 1：軌道リレー走査＆古代遺跡調査盤**：`ModsConfig.OdysseyActive` を自動検出し、Odyssey 導入時は「軌道リレー走査モード」、非導入時は「地上広域測量モード（0-DLC 安全フォールバック）」として動作！6 文化圏の古代継承遺跡をスキャン・調査進展（+35%）・完了時に記念レター＆回収資材（スチール/コンポーネント/シルバー少量、500 分割安全）ドロップ！
  - **タブ 2：回収遺物アーカイブ＆グラヴ技術メモ**：調査完了した遺跡の物語記録と累計発見数。

---

## #29：継承圏 総合実績＆記念バッジ館（Core 独立）
- **配置パス**：`C:\Inheritance\Source\Core\RimWorld17SphereAchievementsController.cs`
- **名前空間**：`namespace Inheritance.Core`（※`using Inheritance.World;` / `using Inheritance.Colony;` 絶対禁止！）
- **収録クラス**：
  1. `public sealed class SphereAchievementProgressRecord : IExposable`（実績 ID・達成フラグ・達成日・お気に入りピン留め）
  2. `public sealed class RimWorld17SphereAchievementsController : WorldComponent`（`Current`、Scribe プレフィックス `INH_Achieve_`）
  3. `public sealed class RimWorld17SphereAchievementsWindow : Window`（`1060 × 680`）
- **主な機能＆UI（2 タブ）**：
  - **タブ 1：全 30 種 継承圏実績一覧（6 カテゴリフィルタ）**：開拓・建築・文化収集・外交・長期生存・世代継承の 6 カテゴリ×5 項目＝全 30 実績。本拠地の実入植者数・実経過日数・実建築数・実研究完了数・実所持 `INH_*` 品数から **リアルタイム自動評価（`EvaluateLiveAchievements()`）** を行い、達成時に祝福メッセージ＆達成日を記録！
  - **タブ 2：総合達成率ダッシュボード＆ピン留めトロフィー棚**：全体達成率ゲージ（%）・カテゴリ別達成バー・お気に入りバッジの展示棚。
