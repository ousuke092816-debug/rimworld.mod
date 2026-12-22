# Web Gemini 1 チャット連続オーダーシート（#16〜#19）

**使い方（超簡単・1 チャット完結！）**
1. 作成した **『継承圏 UI 専属 Gem』** のチャットを **1 つだけ** 開く。
2. このファイルの内容（またはファイル自体）を最初に貼り、最後に **「まず #16 を全文出力して」** と送信。
3. 出力されたらダウンロード → 同じチャットで **「続けて #17 を全文出力して」** → **「続けて #18 を全文出力して」** → **「続けて #19 を全文出力して」** と一言送るだけ！
4. 4 つダウンロードし終わったら、Antigravity に **「DL したよ」と一言だけ** 伝えれば、パス貼り付け不要で自動回収・監査・実機検証まで全部やります！

---

## #16：キャラバン編成・多拠点輸送ルート計画司令盤（Colony 独立）
- **配置パス**：`C:\Inheritance\Source\Colony\RimWorld17CaravanLogisticsPlannerController.cs`
- **名前空間**：`namespace Inheritance.Colony`（※`using Inheritance.World;` 絶対禁止！）
- **収録クラス**：
  1. `public sealed class PlannedSupplyRouteRecord : IExposable`（ルート ID・出発地・目的地［5 専門委任拠点］・積荷種別［食料/スチール/医薬品/保存食］・数量・周期日数・有効状態・累計発送回数）
  2. `public sealed class RimWorld17CaravanLogisticsPlannerController : WorldComponent`（`Current`、Scribe プレフィックス `INH_CaravanPlan_`）
  3. `public sealed class RimWorld17CaravanLogisticsPlannerWindow : Window`（`1040 × 680`）
- **主な機能＆UI（2 タブ）**：
  - **タブ 1：本拠地積載＆安全編成シミュレーター**：本拠地マップの実在入植者・運搬動物（`packAnimal`）・実在庫（食料/スチール/医薬品/シルバー）から総積載可能重量（kg）と推奨護衛人数を自動計算してゲージ表示。
  - **タブ 2：定期補給ルート計画表（最大 8 ルート）**：5 専門委任拠点向けの定期補給ルートを作成・ON/OFF 切替・削除・**「今すぐ実発送テスト実行（本拠地実在庫消費＋ログ記録）」** ができる。二重発送防止＆在庫不足時の安全メッセージ付。

---

## #17：六文化・協働技術交流＆傑作クラフト進捗ボード（World）
- **配置パス**：`C:\Inheritance\Source\World\RimWorld17TechAndMasterworkBoardController.cs`
- **名前空間**：`namespace Inheritance.World`
- **収録クラス**：
  1. `public sealed class MasterworkCollectionNoteRecord : IExposable`（収集・製作メモ）
  2. `public sealed class RimWorld17TechAndMasterworkBoardController : WorldComponent`（`Current`、Scribe プレフィックス `INH_TechBoard_`）
  3. `public sealed class RimWorld17TechAndMasterworkBoardWindow : Window`（`1080 × 680`）
- **主な機能＆UI（3 タブ）**：
  - **タブ 1：6 大協働技術交流ボード**：全 6 種（`INH_ExchangeResearch_coastal_scout_gear`, `firing_emplacement`, `heavy_forged_fortress_door`, `observation_patrol_tower`, `purifying_cultivation_tank`, `repair_barricade`）の `DefDatabase<ResearchProjectDef>.GetNamedSilentFail` 完了状況・友好度・1 クリック協定締結（`RimWorld17TechExchangeController.Current.SignExchangePact` 連動）を表示。
  - **タブ 2：6 文化 60 アイテム図鑑＆所持チェッカー**：`DefDatabase<ThingDef>` から `INH_Wep_*` / `INH_App_*` / `INH_Good_*` / `INH_Arch_*` / `INH_Exch_*` を自動集計し、6 文化フィルタ付で「本拠地マップに実在（所持/建築済）」か未所持かをバッジ表示！
  - **タブ 3：傑作目標＆達成進捗サマリ**：文化別の収集率バー（%）と進捗メモ記録。

---

## #18：ワールド勢力圏・安全度統計＆24 都市比較アナライザー（World）
- **配置パス**：`C:\Inheritance\Source\World\RimWorld17WorldAtlasAndSafetyController.cs`
- **名前空間**：`namespace Inheritance.World`
- **収録クラス**：
  1. `public sealed class CityBookmarkRecord : IExposable`（お気に入り都市 ID・プレイヤーメモ）
  2. `public sealed class RimWorld17WorldAtlasAndSafetyController : WorldComponent`（`Current`、Scribe プレフィックス `INH_Atlas_`）
  3. `public sealed class RimWorld17WorldAtlasAndSafetyWindow : Window`（`1080 × 680`）
- **主な機能＆UI（2 タブ）**：
  - **タブ 1：24 都市 比較検索＆ワンクリック移動**：正準 6 文化×Tier 1〜4 の全 24 都市を文化フィルタ・Tier フィルタ・お気に入りフィルタで絞り込み、首都バッジ・安全度ステータス（包囲中かどうか `RimWorld17CityDefenseAndLiberationController.Current` と連動）を表示。各行から **`[地図フォーカス]`**（`FocusCityOnWorldMap`）、**`[地区マップへ入場]`**（`EnterCityDistrictMap`）、**`[★お気に入り＋メモ]`** が可能！
  - **タブ 2：六国家勢力圏＆安全度サマリ盤**：6 国家ごとの都市数・友好度・締結条約数・包囲警報数を横棒グラフ＋一覧で一望できる統計ダッシュボード。

---

## #19：《リラ・継ぎ手》年代記＆季節祭・物語シアター（World）
- **配置パス**：`C:\Inheritance\Source\World\RimWorld17LiraStoryTheaterController.cs`
- **名前空間**：`namespace Inheritance.World`
- **収録クラス**：
  1. `public sealed class StoryBookmarkRecord : IExposable`（お気に入り章・読了フラグ）
  2. `public sealed class RimWorld17LiraStoryTheaterController : WorldComponent`（`Current`、Scribe プレフィックス `INH_LiraTheater_`）
  3. `public sealed class RimWorld17LiraStoryTheaterWindow : Window`（`1040 × 680`）
- **主な機能＆UI（3 タブ）**：
  - **タブ 1：8 大年代記（Chronicle Chapters）リーダー**：`RimWorld17ChronicleDirector.Current` の解放状態と連動し、解放済みの章を落ち着いた物語ウィンドウで再読・お気に入り登録・朗読レター再発行できる。未解放の章には優しい解放ヒントを表示。
  - **タブ 2：4 季節祭アーカイブ＆記念開催**：春・夏・秋・冬の 4 季節祭の解説・開催記録・`TriggerSeasonalFestivalIfDue(true)` 連動ボタン。
  - **タブ 3：《リラ・継ぎ手》6 大固有イベント鑑賞室**：6 つの固有イベント（`INH_Lira_*`）の物語概要と、現在の経過日数・ストーリーテラーからの語りかけメッセージ枠。
