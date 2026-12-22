# 継承圏（Inheritance Sphere）— Dot サブエージェント向け Tier 1 / Tier 2 大規模並列タスクパック（全 24 並列ミッション＋最終統合 1 本）

作成日：2026-12-15  
対象リポジトリ：`C:\Inheritance`  
対象基準：Steam **RimWorld 1.7.5037 rev1386**（WaylithCLR / .NET 10.0）・C# 5（`/langversion:5`）・`System.Xml` のみ（`System.Xml.Linq` 厳禁）・対象 DLC：Royalty / Ideology / Biotech / Odyssey（**Anomaly 完全除外**）。  
原本設計書：`C:\Users\Ousuk\Documents\Codex\2026-10-06\new-chat\outputs\復元_20261007\継承圏_設計書_六文化制作開始版.md`

---

## 0. 並列実行の厳守ルール（競合防止・品質保証）

1. **現在バックグラウンド稼働中の他系統と絶対に競合させないこと**：
   - Codex Wave 3 が稼働中（`Tests\Batch130..200`、`work\codex-sprint-*`、`Source\*\*Model.cs` の一部）→ **変更・配置禁止**。
   - ローカル AI Batch 4 が稼働中（`work\local-strata-batch4-20261215\`）→ **読み取り専用・変更禁止**。
   - 実 Steam `C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods` および実 `AppData\LocalLow` セーブ → **絶対に触らない**。
   - `Build\Build-1.7.ps1`・`Build\Run-PureTests.ps1`・`Tests\PureTests\`・`Tests\*Smoke\`・`Mods\` → **並列サブエージェントからは変更禁止**（統合フェーズまたは Tier 1 検収時のみ扱う）。
2. **各サブエージェントは必ず「担当ファイル（Exclusive Output）」のみを作成・編集すること**：
   - `DOT-01`〜`DOT-24` はすべて作成ファイルが 1 対 1 で完全分離されているため、**最大 24 体まで安全に並列実行可能**。
3. **コーディング厳守制約**：
   - **C# 5 厳守（`/langversion:5`）**：`$"..."`、`?.`、`??`、`nameof(...)`、式形式メンバー（`=>`）、`out var`、タプルは使用禁止。
   - **XML**：`System.Xml` のみ使用（`DtdProcessing = DtdProcessing.Prohibit`、`XmlResolver = null`）。`System.Xml.Linq` 禁止。
   - **Scribe 永続化**：すべての `Scribe_Values` / `Scribe_Collections` キーに `INH_` プレフィックスを付け、重複キーを禁止。`SaveHeader.CurrentSchemaVersion = 9` は絶対に変更しない。
   - **0-DLC 安全**：Royalty / Ideology / Biotech / Odyssey 固有 API や Def は必ず `ModsConfig.*Active` または `DefDatabase<T>.GetNamedSilentFail(...)` でガードし、Base 単体起動でも例外 0 とすること。
   - **正準名称**：星墓（Starmound）／鉄樹（Irontree）／炉（Forge）／白冠（Whitecrown）／潮環（Tidering）／空標（Skymark）／還元群（Reduction Swarm）／継承圏（Inheritance Sphere）／リラ・継ぎ手（Lira, the Inheritor）／この星の家（Home on This World）。簡体字・Anomaly 参照は厳禁。
4. **コンパイル確認コマンド（各 C# 担当サブエージェント共通）**：
   - 並列競合を避けるため、各サブエージェントは固有の出力先ディレクトリ（例：`C:\Inheritance\work\build-dot-verify\DOT-01`）を指定して確認すること：
     ```powershell
     powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-dot-verify\DOT-XX
     ```

---

## Track A：設計書の中核未実装システム — 実機 Tier 1 実装（完全並列 10 本：`DOT-01`〜`DOT-10`）

> すべて新規 `RimWorld17*.cs` ファイル単体で完結させること（既存の `RimWorld17WorldDashboardWindow.cs` 等は Track D の統合担当が最後に一括接続する）。

### `DOT-01` [Tier 1] 到達イベント《この星の家》儀式＆共同体憲章システム（設計書 第 5 節）
- **担当ファイル（Exclusive）**：`Source\World\RimWorld17HomeOnThisWorldController.cs`
- **実装内容**：
  - `WorldComponent`（`RimWorld17HomeOnThisWorldController.Current`）＋ UI（`RimWorld17HomeOnThisWorldWindow`）。
  - 5 段階の定住節目（定住 → 自立 → 分担 → 継承 → 定住圏の確立）を実ゲーム状態（生存日数・入植者数・食料/医療備蓄・協働技術・友好国数・繁栄スコア）から自動評価。
  - 単一大都市でも多拠点連合でも到達可能な条件を判定し、到達後は任意のタイミングで《この星の家》儀式を実行可能（共同体名入力・共同体憲章 3 条の選択・歴史回顧祝辞レター発行・その後も永遠にプレイ継続可能）。
  - `ExposeData` で `INH_Home_*` キーにて完全永続化。日英完全対応。

### `DOT-02` [Tier 1] 300 遺伝子 目的別検索・排他理由・代償確認ブラウザ UI（設計書 第 10 節）
- **担当ファイル（Exclusive）**：`Source\Core\RimWorld17GeneBrowserWindow.cs`
- **実装内容**：
  - 0-DLC 安全なゲーム内検索ウィンドウ（Biotech 無効時は案内メッセージのみ表示、有効時は `DefDatabase<GeneDef>` から `INH_*` 全 300+ 遺伝子を動的読込）。
  - 文化別（6 文化＋すべて）・分野別（`INH_BodyFrame` / `INH_Metabolism` / `INH_Sensory` / `INH_LaborAndCombat`）・キーワード検索・代謝フィルタ（0 / -1）・取得済み確認フィルタを実装。
  - 遺伝子を選択すると、実能力（`statOffsets` / `statFactors`）、運用上の代償（トレードオフ）、`exclusionTags`、および「比較バスケット」へ複数入れた際の**同時発現できない排他衝突と理由**をリアルタイム警告表示。日英完全対応。

### `DOT-03` [Tier 1] 六国家どうしの自律戦争・前線・停戦＆陣営情勢画面（設計書 第 3 節後半・第 14 節）
- **担当ファイル（Exclusive）**：`Source\World\RimWorld17SixNationWarSimulationController.cs`
- **実装内容**：
  - `WorldComponent`（`RimWorld17SixNationWarSimulationController.Current`）＋ UI（`RimWorld17FactionSituationWindow`）。
  - 5 日周期で 6 国家（全 15 ペア）の外交状態（和平・緊張・封鎖・開戦・停戦交渉）と前線・戦争疲弊・補給圧力を自律シミュレーション（急滅亡や永久膠着を防ぐ均衡ルール実装）。
  - 6 指標（人口・復旧力／経済・備蓄／兵站／軍事／結束／対外支援）を算出し、自勢力は実測値、他国は**推定帯（例：中規模 180〜240）＋情報確度（公的／使節／偵察）＋更新日**で表示。
  - 対戦相手と対象戦線ごとの「優勢／膠着／劣勢」と直近変化理由を表示し、活動中の戦線を `RimWorld17WorldTerritoryOverlay` へ連動反映。`INH_WarSim_*` で Scribe 永続化。

### `DOT-04` [Tier 1] 裏切り・秘密工作・兆候ニュース＆調査依頼コントローラ（設計書 第 3 節）
- **担当ファイル（Exclusive）**：`Source\World\RimWorld17IntrigueAndBetrayalController.cs`
- **実装内容**：
  - `WorldComponent`（`RimWorld17IntrigueAndBetrayalController.Current`）＋ UI（`RimWorld17IntrigueWindow`）。
  - 5 手口（援軍撤回・秘密協定・輸出品横流し・通行権悪用・国境都市寝返り工作）の不審な兆候を発生させる（疑惑だけで自動全面戦争にしない）。
  - プレイヤーは「調査依頼（シルバーまたは使節派遣）」を実行でき、**真実（裏切り確定）**または**誤情報（冤罪訂正）**を判定。
  - 事実発覚時は 3 択（抗議と再交渉／条約破棄と制裁／黙認して裏取引）を選択でき、信用スコア・第三国の警戒・友好度へ実反映。`INH_Intrigue_*` で永続化。

### `DOT-05` [Tier 1] 占領都市の統治・税収・守備・復興＆反乱兆候コントローラ（設計書 第 3 節後半）
- **担当ファイル（Exclusive）**：`Source\World\RimWorld17OccupiedCityGovernanceController.cs`
- **実装内容**：
  - `WorldComponent`（`RimWorld17OccupiedCityGovernanceController.Current`）＋ UI（`RimWorld17OccupiedCityWindow`）。
  - 占領された都市について **元文化（OriginalCulture）** と **現管理国（ControllingNation）** を分離管理（住民・建築文化を強制置換しない・旧国との二重徴税を禁止）。
  - 3 統治方針（現地自治／共同行政／直接統治）の切替、復興費・守備費を差し引いた純税収の計上、反乱リスクの理由と兆候表示、および援助・交渉による鎮静化・旧国への返還コマンドを実装。`INH_Occupy_*` で永続化。

### `DOT-06` [Tier 1] プレイヤー都市の失陥・侵攻予告・退避・野営再起＆奪還台帳（設計書 第 3 節・第 14 節）
- **担当ファイル（Exclusive）**：`Source\World\RimWorld17PlayerCityFallAndRecaptureController.cs`
- **実装内容**：
  - `WorldComponent`（`RimWorld17PlayerCityFallAndRecaptureController.Current`）＋ UI（`RimWorld17EvacuationAndRecaptureWindow`）。
  - 敵国侵攻の予告通知・退避計画 UI（子供・負傷者・運搬役・動物・実積荷重量の集計と避難先選択・最後の街の場合の一時野営地再出発フロー）。
  - 失陥したプレイヤー都市の ID・建物概要・被害度・残留住民（捕虜／占領下住民／逃亡／死亡の個体記録）を消去せず台帳保存し、後の奪還作戦・外交返還交渉へ接続できる基盤を実装。`INH_CityFall_*` で永続化。

### `DOT-07` [Tier 1] 5 日ごとの『継承圏報知（世界新聞）』＆国家情勢アーカイブ UI（設計書 第 3・6 節）
- **担当ファイル（Exclusive）**：`Source\World\RimWorld17SphereGazetteController.cs`
- **実装内容**：
  - `WorldComponent`（`RimWorld17SphereGazetteController.Current`）＋ UI（`RimWorld17SphereGazetteWindow`）。
  - 5 日ごとに実ゲームの現在状態（外交・条約・包囲・特注・季節・年代記）を集計して『継承圏報知』号を発行し、最新 24 号を `INH_Gazette_*` で永続保存。
  - 将来の任意ローカル AI 連携ブリッジ（`DOT-10`）から非同期記事本文を受け取れる差し替えスロット（未接続時は高品質な日英記事を即時生成）を用意。

### `DOT-08` [Tier 1] 委任拠点の住民・動物異動 UI ＆ 委任拠点危機イベント 3 択（設計書 第 7・14 節）
- **担当ファイル（Exclusive）**：`Source\Colony\RimWorld17DelegatedRosterAndCrisisController.cs`
- **実装内容**：
  - `WorldComponent`（`RimWorld17DelegatedRosterAndCrisisController.Current`）＋ UI（`RimWorld17DelegatedRosterWindow`）。
  - 委任拠点ごとの配置人員・動物名簿と作業専門（農業/採掘/鍛造/交易/医薬）を一覧し、重複登録防止ガード付きで派遣予約・帰還予約を管理。
  - 委任拠点向けの戦略危機イベント（敵襲時の防衛／本拠地救援／安全退避 3 択、冬季補給逼迫、疫病発生）を実ゲーム時間と連動して発火・解決・`INH_DelCrisis_*` 永続化。

### `DOT-09` [Tier 1] プレイヤー都市の 4 段階（L1〜L4）発展・主都指定・平和専門化システム（設計書 第 3・14・15 節）
- **担当ファイル（Exclusive）**：`Source\World\RimWorld17PlayerCityTierAndSpecializationController.cs`
- **実装内容**：
  - `WorldComponent`（`RimWorld17PlayerCityTierAndSpecializationController.Current`）＋ UI（`RimWorld17PlayerCityTierWindow`）。
  - プレイヤー拠点マップの実況（人口・食料備蓄・寝床数・医療設備・作業台・防衛設備）を評価し、一時的な人口増減で上下しないヒステリシス付きで **L1 村 → L2 町 → L3 都市 → L4 大都市** へ昇格判定。
  - 複数拠点時の「主都指定」、および平和都市の 4 専門化（地域医療拠点／交易の中心／共同研究都市／文化遺産の都）選択と実ゲーム恩恵（来訪頻度・医療/研究支援）を実装。`INH_PlayerTier_*` 永続化。

### `DOT-10` [Tier 1] 任意ローカル AI 連携オプションブリッジ（Strata / LM Studio / Ollama 非同期・安全フォールバック）（新規拡張）
- **担当ファイル（Exclusive）**：`Source\Core\RimWorld17OptionalLocalAiBridge.cs`
- **実装内容**：
  - デフォルト OFF（100% 任意）。設定値（有効化フラグ・API URL 既定 `http://127.0.0.1:8092/v1`・モデル名自動検出・タイムアウト秒数）を保持。
  - `System.Threading.ThreadPool` による完全非同期 HTTP POST（メインスレッド絶対無停止・`enable_thinking: false`）。
  - 返却文字列の検疫（空文字・タイムアウト・簡体字・Anomaly 文字列・長過ぎる応答を自動棄却し、即座に標準テキストへフォールバック）と接続テスト機能を提供。

---

## Track B：設計書 第 8・9・11・12 節「世界完全置換・還元群 7 種・モジュール分割・リラ危機枠」（完全並列 6 本：`DOT-11`〜`DOT-16`）

### `DOT-11` [Tier 1] 旧人間勢力（帝国・海賊・部族・アウトランダー）完全置換 XML パッチジェネレータ（設計書 第 3・9・16 節）
- **担当ファイル（Exclusive）**：`Tools\WorldReplacement\Build-SixNationFactionReplacementPatches.ps1`、`Docs\Specs\SixNationFactionReplacement_Spec.md`
- **実装内容**：
  - 実 Steam 1.7.5037 `Data\Core|Royalty|Ideology|Biotech|Odyssey\Defs\FactionDefs\*.xml` を読み取り専用で全解析。
  - 初期生成・隠れ派閥・クエスト派閥・宇宙交易組織から旧人間勢力を安全に六国家へ置き換える `PatchOperation` XML 群を `work\dot-artifacts\world-replacement\Factions\` へ出力し、参照エラーが出ない根拠表を仕様書にまとめる。

### `DOT-12` [Tier 1] メカノイド＆虫系（9 経路すべて）全面置換パッチジェネレータ（設計書 第 9 節）
- **担当ファイル（Exclusive）**：`Tools\WorldReplacement\Build-MechAndInsectReplacementPatches.ps1`、`Docs\Specs\MechInsectReplacement_Spec.md`
- **実装内容**：
  - 実 Steam 1.7.5037 XML から 9 経路（墜落船・虫巣/深部掘削・古代脅威・Royalty クラスター・Biotech メカニター/メカリンク・Ideology 嗜好・Odyssey 地下/軌道ドローン・グラヴ技術・旧敵素材代替）の正確な defName をすべて特定し、還元群／六国家へ差し替えるパッチ群を `work\dot-artifacts\world-replacement\MechInsect\` へ生成（素材・研究の詰みゼロ検証表付き）。

### `DOT-13` [Tier 1] 帝国なし Royalty 進行＆脱出エンド誘導整理パッチジェネレータ（設計書 第 5・11 節）
- **担当ファイル（Exclusive）**：`Tools\WorldReplacement\Build-NoEmpireRoyaltyAndSettlementPatches.ps1`、`Docs\Specs\NoEmpireRoyalty_Spec.md`
- **実装内容**：
  - 実 Steam 1.7.5037 `Data\Royalty\Defs\` と Core 脱出/Ideology 売却クエスト定義を調査し、六国家からの役職授与・精神技術・支援許可・高度装備研究の完全な代替経路パッチと、定住キャンペーン時の脱出誘導抑止パッチを `work\dot-artifacts\world-replacement\RoyaltySettlement\` へ生成。

### `DOT-14` [Tier 1] 還元群 7 ユニット＋大還元床の独自 `ThingDef(Race)`・`PawnKindDef`・戦術 XML 生成（設計書 第 8 節）
- **担当ファイル（Exclusive）**：`Tools\WorldReplacement\Build-ReductionSwarmSevenRacesXml.ps1`、`Docs\Specs\ReductionSwarmSevenRaces_Spec.md`
- **実装内容**：
  - 滑走体・摂取体・膜盾体・圧射体・凝殻体・運搬体・中枢指揮体・大還元床の独自 RimWorld 1.7 XML 定義（`ThingDef` / `PawnKindDef` / `BodyDef` 参照 / 戦闘能力 / 将来アート差し替え用 `texPath` フック）を `work\dot-artifacts\swarm-seven-races\` へ生成し、全バニラ参照を実 Steam 1.7.5037 と自動照合。

### `DOT-15` [Tier 2] 設計書 第 12 節準拠・個別導入モジュール分割パッケージ生成ツール
- **担当ファイル（Exclusive）**：`Tools\Build-ModularSplitPackages175037.ps1`、`Docs\Specs\ModularPackaging_Spec.md`
- **実装内容**：
  - `work\staging-mods-175036` を読み取り専用で入力とし、設計書第 12 節の独立モジュール群（Core / 6 Species / 6 Architecture / 6 Arsenal / Exchange / Genes / World / Starts / Settlement / Lira / Enemy / Replacement / Colony）へ自動分割パッケージングするツールを作成し、`work\modular-packages-175037\` へ出力＆依存グラフ検証を実施。

### `DOT-16` [Tier 1] ストーリーテラー《リラ・継ぎ手》複数拠点「共通危機枠」＆国家軍連動コントローラ（設計書 第 6・14 節）
- **担当ファイル（Exclusive）**：`Source\World\RimWorld17LiraSharedCrisisBudgetController.cs`
- **実装内容**：
  - `WorldComponent`（`RimWorld17LiraSharedCrisisBudgetController.Current`）：複数拠点全体で危機予算とクールダウンを共有し、新設・復旧中の小村へ連合総資産基準の大襲撃が連打されるのを防ぎつつ、到着済み国家軍を消去せず・無人化悪用も防ぐ制御ロジックを実装（`INH_LiraCrisis_*` 永続化）。

---

## Track C：品質 99.9% 化・バランス検証・単体テスト＆データ整備（完全並列 8 本：`DOT-17`〜`DOT-24`）

### `DOT-17` [Tier 2] `DOT-01`〜`DOT-05` 向け静的契約・境界値・Scribe 規約検証テスト
- **担当ファイル（Exclusive）**：`Tests\DotAgents\Dot17\Dot01To05ContractTests.cs`＋実行スクリプト `Tests\DotAgents\Dot17\Run-Dot17.ps1`
- **検証内容**：`DOT-01`〜`DOT-05` のソースに対する C# 5 厳守・`INH_` Scribe キー重複ゼロ・0-DLC ガード・Anomaly ゼロ・RimWorld 1.7 ビルド成功（0 warnings / 0 errors）を自動検証。

### `DOT-18` [Tier 2] `DOT-06`〜`DOT-10` & `DOT-16` 向け静的契約・非同期 AI フォールバック安全テスト
- **担当ファイル（Exclusive）**：`Tests\DotAgents\Dot18\Dot06To10And16Tests.cs`＋`Tests\DotAgents\Dot18\Run-Dot18.ps1`
- **検証内容**：`DOT-06`〜`DOT-10` と `DOT-16` のビルド＆規約検証に加え、`RimWorld17OptionalLocalAiBridge` のタイムアウト・簡体字混入・Anomaly 混入・オフライン時の即時フォールバック動作を純 C# 単体テストで完全実証。

### `DOT-19` [Tier 2] 六国家 15 ペア戦争バランス 1,000 戦モンテカルロ自動検証ツール（設計書 第 3 節）
- **担当ファイル（Exclusive）**：`Tests\DotAgents\Dot19\SixNation15PairBalanceSim.cs`＋`Tests\DotAgents\Dot19\Run-Dot19.ps1`＋レポート `work\dot-artifacts\SixNation15PairBalance_Report.md`
- **検証内容**：設計書第 3 節の要件どおり、全 15 ペアについて野戦・防衛・攻城・補給遮断・長期戦を 1,000 戦以上シミュレートし、「常勝国」「即滅亡国」「永久膠着ペア」の有無と推奨係数チューニング表を出力。

### `DOT-20` [Tier 2] NPC 都市地区マップ永続在庫・建物被害・再訪無償補充防止台帳（設計書 第 3・15 節）
- **担当ファイル（Exclusive）**：`Source\World\RimWorld17DistrictPersistenceLedger.cs`＋`Tests\DotAgents\Dot20\Run-Dot20.ps1`
- **実装内容**：`WorldComponent` で都市 ID×地区 ID ごとの「購入済み残在庫」「建物損傷率」「最終補充日（5 日未満の再訪では無償補充しない）」「滞在中の開戦/管理国交代検知フック」を `INH_DistPersist_*` で永続管理。

### `DOT-21` [Tier 2] 300 遺伝子 12 分野別「固有能力＆非空腹トレードオフ」拡張データテーブル生成（設計書 第 10 節）
- **担当ファイル（Exclusive）**：`Tools\DotQA\Build-Gene300DistinctEffectsTable.ps1` → 出力 `work\dot-artifacts\Gene300_DistinctEffects.json`
- **内容**：現行 300 遺伝子を設計書第 10 節の 12 分野（骨格/代謝/気候/知覚/労働/免疫/生殖/戦闘/情動/共生/Royalty 精神 20/Odyssey 軌道 16）へマッピングし、実在する RimWorld 1.7 `StatDef` のみを使った個性豊かな能力＆運用上トレードオフ設計表を生成（Steam 1.7 `StatDefs` 実在照合付）。

### `DOT-22` [Tier 2] フィールド単位日本語 89.6% → 99.5%+ 完全補完パッチ生成
- **担当ファイル（Exclusive）**：`Tools\DotQA\Build-RemainingJaDefInjected100.ps1` → 出力 `work\dot-artifacts\ja-100-patch\`
- **内容**：`work\codex-sprint-20261214-wave2\DlcFieldLevelLocalization_All-4-DLC.csv` を読み取り、未翻訳の全フィールド（心情 `stages.0.*`・武器 `tools.*.label`・リラ `letterLabel`/`letterText`・残 `label`/`description`）の正確な RimWorld 1.7 `DefInjected` XML を生成（簡体字 0・孤立 0・正準名称 100% 自動検証付）。

### `DOT-23` [Tier 2] 特化 3 異種族（`BioPurifier` / `FrontierExplorer` / `HorizonPathfinder`）代謝 `-2..0` リバランス検証
- **担当ファイル（Exclusive）**：`Tools\DotQA\Verify-XenotypeRebalance16.ps1` → 出力 `work\dot-artifacts\XenotypeRebalance16_Report.md`
- **内容**：Steam 1.7.5037 実 Biotech `GeneDefs` XML を解決し、上記 3 特化異種族の実効代謝を `-2..0`（食料倍率 100%〜150%）かつ排他タグ衝突 0 件に収める正確な遺伝子差分リストと検証結果を出力。

### `DOT-24` [Tier 2] ローカル AI 累計 460 件（Batch 1〜3）検疫＆クリーン日英テキストバンク生成
- **担当ファイル（Exclusive）**：`Tools\DotQA\Build-CleanedLoreTextBankFromLocal460.ps1` → 出力 `work\dot-artifacts\CleanedLoreTextBank.xml`＆`work\dot-artifacts\CleanedLoreTextBank_Audit.md`
- **内容**：`work\local-strata-batch-20261214\outputs`（120）・`work\local-strata-batch2-20261214\outputs`（100）・`work\local-strata-batch3-20261214\outputs`（240）を読み取り専用で全件検疫し、簡体字 0・Anomaly 0・正準名称 100% の採用可能テキストのみを構造化 XML テキストバンクとして抽出。

---

## Track D：最終統合＆Steam 1.7.5037 実機検収（全並列サブエージェント完了後に 1 体のみ直列実行：`DOT-INTEGRATE`）

1. `RimWorld17WorldDashboardWindow.cs`・`RimWorld17DelegatedDashboardWindow.cs`・`RimWorld17ModSettingsWindow.cs` へ `DOT-01`〜`DOT-10` の UI 入口ボタンを接続。
2. `DOT-22`（日本語 99.5%+）と `DOT-23`（特化 3 異種族代謝調整）を `Tools\Enrich-StagedContent175037.ps1`・`Tools\Stage-Mod175036.ps1` へ反映。
3. `Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests`（6 ターゲット 0 warnings / 0 errors）＋ `Build\Run-PureTests.ps1`（23,031+ 件 0 failed）＋ `Tools\Stage-Mod175036.ps1 -IncludeGeneratedContent -SkipPackExport` ＋ Steam 1.7.5037 `S01/S02/S05/S06/S07` ＆ `Live08/Live09` E2E 全 PASS を確認。
4. `Docs\CurrentStatus.md` と `Docs\ContextSummary.md` を更新し、最終検収レポートを提出。
