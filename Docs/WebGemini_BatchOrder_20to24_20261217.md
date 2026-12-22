# Web Gemini 専属 Gem 連続オーダーシート 第 2 弾（#20〜#24：5 本まとめ）

**使い方（前回と同じ・超簡単！）**
1. 登録済みの **『継承圏 UI 専属プログラマー』Gem** でチャットを **1 つだけ** 開く。
2. このファイルを貼って **「まず #20 を全文出力して」** → DL → **「続けて #21 を全文出力して」** …と `#24` まで一言連打！
3. 終わったら Antigravity に **「DL したよ」と一言だけ** 伝えるだけで自動回収・統合・実機 1.7.5037 検証まで完了します！

---

## #20：六文化・貿易収支＆関税トレンド台帳（World）
- **配置パス**：`C:\Inheritance\Source\World\RimWorld17TradeLedgerAndTariffController.cs`
- **名前空間**：`namespace Inheritance.World`
- **収録クラス**：
  1. `public sealed class CultureTradeBalanceRecord : IExposable`（文化キー・累計購入額・累計売却額・累計配当・取引回数・最終取引日）
  2. `public sealed class RimWorld17TradeLedgerAndTariffController : WorldComponent`（`Current`、Scribe プレフィックス `INH_TradeLedger_`）
  3. `public sealed class RimWorld17TradeLedgerAndTariffWindow : Window`（`1060 × 680`）
- **主な機能＆UI（2 タブ）**：
  - **タブ 1：六国家 収支サマリ＆関税割引ボード**：正準 6 国家ごとの条約有無（`RimWorld17SixNationTreatyController.Current` 連動）・友好度・現在適用中の割引率（最大 25%・裁定増殖防止済）・累計取引額を一覧＆横棒比較で表示。テスト記帳ボタン（`RecordSampleTransaction`）＋本拠地実シルバー残高表示付。
  - **タブ 2：季節別・推奨交易ルート＆損益履歴**：季節ごとの買い時/売り時ヒント一覧と、直近 30 件の取引ログ表示。

---

## #21：文化祭・六国合同祝祭カレンダー＆開催プランナー（World）
- **配置パス**：`C:\Inheritance\Source\World\RimWorld17FestivalCalendarAndPlannerController.cs`
- **名前空間**：`namespace Inheritance.World`
- **収録クラス**：
  1. `public sealed class PlannedFestivalRecord : IExposable`（祭典 ID・主催文化・季節［春/夏/秋/冬］・招待国リスト・開催済フラグ・開催日・参加評価）
  2. `public sealed class RimWorld17FestivalCalendarAndPlannerController : WorldComponent`（`Current`、Scribe プレフィックス `INH_FestivalPlan_`）
  3. `public sealed class RimWorld17FestivalCalendarAndPlannerWindow : Window`（`1060 × 680`）
- **主な機能＆UI（2 タブ）**：
  - **タブ 1：四季の祭典カレンダー（春・夏・秋・冬）**：6 文化の固有季節祭を 4 季節タブ/行で整理表示。開催前に必要な本拠地物資（食料またはシルバー少量）と予想友好波及（主催国 +6・招待国 +3）をプレビュー表示し、1 クリックで **「文化祭を開催する（実在庫消費→記念レター＆友好反映）」** を実行可能！
  - **タブ 2：開催履歴＆記念アルバム**：過去の開催記録（最新 25 件）と累計開催数・最多友好獲得祭典の表示。

---

## #22：難民受入・避難船団＆人道支援センター（World）
- **配置パス**：`C:\Inheritance\Source\World\RimWorld17RefugeeAndAsylumCenterController.cs`
- **名前空間**：`namespace Inheritance.World`
- **収録クラス**：
  1. `public sealed class RefugeeConvoyRecord : IExposable`（船団 ID・出身文化・出身都市名・人数［一般/子供/負傷者］・状態［Arriving/Sheltered/Rerouted/Returned］・必要食料・到着日）
  2. `public sealed class RimWorld17RefugeeAndAsylumCenterController : WorldComponent`（`Current`、Scribe プレフィックス `INH_Refugee_`）
  3. `public sealed class RimWorld17RefugeeAndAsylumCenterWindow : Window`（`1060 × 680`）
- **主な機能＆UI（2 タブ）**：
  - **タブ 1：到着中の避難船団＆3 択受入対応**：戦火や還元群から逃れてきた避難船団に対し、**①一時庇護して食料支援（本拠地食料 15 消費・出身国友好 +10）**／**②安全な友好都市へ転送誘導（Reroute・無料・友好 +4・人口保存則維持）**／**③復興後の故郷帰還を見送る（友好 +8・感謝物資ドロップ）** を選択可能。手動テスト用の「新規避難船団を受信」ボタン付。
  - **タブ 2：人道支援統計＆累計救済台帳**：累計受入人数・転送成功数・無事帰還数・支援履歴（最新 25 件）。

---

## #23：異文化の師弟・技の継承＆絆アーカイブ（World）
- **配置パス**：`C:\Inheritance\Source\World\RimWorld17ApprenticeshipAndBondsController.cs`
- **名前空間**：`namespace Inheritance.World`
- **収録クラス**：
  1. `public sealed class ApprenticeshipPairRecord : IExposable`（ペア ID・師匠 ThingID/名前・弟子 ThingID/名前・分野［工芸/医療/建築/研究/農林/外交］・開始日・進捗 0〜100・修了フラグ）
  2. `public sealed class RimWorld17ApprenticeshipAndBondsController : WorldComponent`（`Current`、Scribe プレフィックス `INH_Apprentice_`）
  3. `public sealed class RimWorld17ApprenticeshipAndBondsWindow : Window`（`1040 × 680`）
- **主な機能＆UI（2 タブ）**：
  - **タブ 1：師弟ペア編成＆稽古進捗**：本拠地マップの実在入植者（`FreeColonists`）から師匠と弟子を選んで 1 クリックでペア登録（同一人物の二重師弟防止）。「稽古・指導を進める（進捗 +25%）」および進捗 100% 時の **「免許皆伝式典（記念レター発行＋弟子の対象スキル経験値付与）」** を実装！
  - **タブ 2：修了した継承系譜＆名匠録**：累計免許皆伝数と過去の師弟系譜リスト。

---

## #24：非帝国 Royalty・六国家公的役職＆勅許コンソール（World）
- **配置パス**：`C:\Inheritance\Source\World\RimWorld17SixNationOfficeAndHonorController.cs`
- **名前空間**：`namespace Inheritance.World`
- **収録クラス**：
  1. `public sealed class NationOfficeStatusRecord : IExposable`（文化キー・現在役職ランク 0〜3・個人名誉点・前回勅許行使日・累計勅許回数）
  2. `public sealed class RimWorld17SixNationOfficeAndHonorController : WorldComponent`（`Current`、Scribe プレフィックス `INH_Office_`）
  3. `public sealed class RimWorld17SixNationOfficeAndHonorWindow : Window`（`1060 × 680`）
- **主な機能＆UI（2 タブ）**：
  - **タブ 1：六国家 公的役職（全 18 階級）＆個人名誉ボード**：設計書 第 11 節「帝国除外時の六国家公的役職・個人名誉と外交信用の分離」を忠実実装。6 国家ごとの階級（0＝無位／1＝実務官／2＝地域代官／3＝評議会代表）と名誉点を一覧表示し、**「公的功績を報告（名誉 +5）」**・**「昇任申請（名誉消費でランク上昇＆記念レター）」** ができる（`ModsConfig.RoyaltyActive` の有無を検出し、0-DLC Base でも完全動作！）。
  - **タブ 2：文化別 勅許支援（クールダウン 10 日）**：ランク 1 以上で解放される支援要請（スチール補給／医薬品便／文化工芸資材ドロップ、500 分割安全）を実行＆クールダウン残日数を表示。
