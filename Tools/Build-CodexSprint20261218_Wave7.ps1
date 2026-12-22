[CmdletBinding()]
param(
    [string]$SprintDir = "C:\Inheritance\work\codex-sprint-20261218-wave7"
)

$ErrorActionPreference = "Stop"
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
New-Item -ItemType Directory -Force -Path $SprintDir | Out-Null

function Get-CommonRules([string]$tag) {
    $outDir = "C:\Inheritance\work\build-codex-w7\b-$tag"
    return @"
【厳守制約（C:\Inheritance / RimWorld 1.7.5037 rev1386 / ChatGPT Pro 16並列セーフ）】
- C# 5 厳守（/langversion:5・/warnaserror+）。文字列補間($""), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（参照・受理を禁止し、入力されたら例外で拒否すること）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準名称を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。
- 既存の RimWorld17*.cs・Mods/・Build/Build-1.7.ps1・Build/Run-PureTests.ps1・Tests\PureTests\・Tools/Enrich-StagedContent175037.ps1・Tools/Stage-Mod175036.ps1・Tests/*Smoke/・work/staging-mods-175036・work/local-strata-batch* は変更・新規ファイル配置禁止（Antigravity / Web Gemini / ローカル AI との競合防止）。
- 作業完了後は必ず以下の **専用出力先** でコンパイル確認し（16並列時の DLL ロック競合防止！）、0 warnings / 0 errors を確認して結果を簡潔に報告すること：
  powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -OutputDir $outDir
"@
}

function Write-Prompt([string]$tag, [string]$body) {
    $path = Join-Path $SprintDir ("prompt-$tag.txt")
    $rules = Get-CommonRules $tag
    $full = "=== Inheritance Sphere Codex Pro Wave 7 Batch $tag ===`n`n$body`n`n$rules`n"
    [IO.File]::WriteAllText($path, $full, $utf8NoBom)
}

# Phase 1 & 2: 30 brand-new pure C# 5 models + 30 comprehensive unit test suites (282a..311b = 60 batches)
$modelSpecs = @(
    @{ Num="282"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="CaravanMultiSiteRoutePlannerModel.cs";      Topic="#16 対応：多拠点定期補給 8 ルート・実積載量・重複発送ガード・在庫不足安全処理の純 C# 5 モデル" },
    @{ Num="283"; Ns="Inheritance.World";  Folder="Source\World";  File="TechAnd60ItemMasterworkTrackerModel.cs";    Topic="#17 対応：6 協働技術＋60 文化品＋6 傑作の収集率・文化別進捗・重複排除の純 C# 5 モデル" },
    @{ Num="284"; Ns="Inheritance.World";  Folder="Source\World";  File="World24CityAtlasSafetyIndexModel.cs";       Topic="#18 対応：24 都市フィルタ・首都/包囲/安全度重み・お気に入り＆メモ永続の純 C# 5 モデル" },
    @{ Num="285"; Ns="Inheritance.World";  Folder="Source\World";  File="LiraStoryTheaterArchiveModel.cs";           Topic="#19 対応：8 年代記章・4 季節祭・6 固有イベントの解放順序・読了/お気に入り管理の純 C# 5 モデル" },
    @{ Num="286"; Ns="Inheritance.World";  Folder="Source\World";  File="TradeLedgerTariffAndBalanceModel.cs";       Topic="#20 対応：6 文化の貿易収支・関税割引上限 25%・裁定ゼロ検証・30 件取引台帳の純 C# 5 モデル" },
    @{ Num="287"; Ns="Inheritance.World";  Folder="Source\World";  File="CulturalFestivalSeasonPlannerModel.cs";     Topic="#21 対応：四季祭典カレンダー・招待国波及友好・資材消費検証・開催履歴の純 C# 5 モデル" },
    @{ Num="288"; Ns="Inheritance.World";  Folder="Source\World";  File="RefugeeAsylumAndRerouteLedgerModel.cs";     Topic="#22 対応：避難船団の受入/転送/帰還・子供/負傷者優先・人口保存則 100% の純 C# 5 モデル" },
    @{ Num="289"; Ns="Inheritance.World";  Folder="Source\World";  File="MasterApprenticeSkillTransferModel.cs";     Topic="#23 対応：師弟ペア二重登録防止・稽古進捗 0〜100・免許皆伝スキル経験値の純 C# 5 モデル" },
    @{ Num="290"; Ns="Inheritance.World";  Folder="Source\World";  File="SixNationPublicOfficeHonorModel.cs";        Topic="#24 対応：非帝国 18 役職・個人名誉と外交信用の分離・10 日勅許クールダウンの純 C# 5 モデル" },
    @{ Num="291"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="DelegatedMedicalTriageRecoveryModel.cs";    Topic="#25 対応：委任医療トリアージ・HeldUnresolved 明示解消＆予約医薬品解放の純 C# 5 モデル" },
    @{ Num="292"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="DelegatedOutpostTier1To3UpgradeModel.cs";   Topic="#26 対応：5 専門拠点 Tier 1→3 投資・産出倍率 1.0x/1.35x/1.75x・減価防止の純 C# 5 モデル" },
    @{ Num="293"; Ns="Inheritance.Core";   Folder="Source\Core";   File="Architecture24BlueprintWishlistModel.cs";   Topic="#27 対応：24 機能建築ウィッシュリスト・資材合算＆実在庫過不足計算の純 C# 5 モデル" },
    @{ Num="294"; Ns="Inheritance.World";  Folder="Source\World";  File="OdysseyOrbitalRelaySurveyModel.cs";         Topic="#28 対応：Odyssey 軌道走査＆0-DLC 地上測量フォールバック・遺物回収台帳の純 C# 5 モデル" },
    @{ Num="295"; Ns="Inheritance.Core";   Folder="Source\Core";   File="Sphere30AchievementsEvaluationModel.cs";    Topic="#29 対応：6 カテゴリ×5＝30 実績の決定論評価・達成日不変・ピン留めの純 C# 5 モデル" },
    @{ Num="296"; Ns="Inheritance.Core";   Folder="Source\Core";   File="SeasonalWeatherPhenomenaCatalogModel.cs";   Topic="6 文化×4 季節×5 自然現象の心情・移動・作物影響バランスの純 C# 5 モデル" },
    @{ Num="297"; Ns="Inheritance.Core";   Folder="Source\Core";   File="ColonyLivestockAndPackAnimalModel.cs";      Topic="運搬動物積載・冬季飼料消費・繁殖/負傷保護バランスの純 C# 5 モデル" },
    @{ Num="298"; Ns="Inheritance.Core";   Folder="Source\Core";   File="Research18TrackDependencyDagModel.cs";      Topic="基礎 6＋協働 6＋還元群対策 6＝18 研究の DAG 非循環＆前提検証の純 C# 5 モデル" },
    @{ Num="299"; Ns="Inheritance.Core";   Folder="Source\Core";   File="CulturalCuisineAndNutritionModel.cs";       Topic="6 文化の伝統料理・保存食・栄養効率・腐敗耐性バランスの純 C# 5 モデル" },
    @{ Num="300"; Ns="Inheritance.Core";   Folder="Source\Core";   File="PawnBackstory120SkillBalanceModel.cs";      Topic="6 文化×20 種＝120 バックストーリーのスキル補正分散＆極端値防止の純 C# 5 モデル" },
    @{ Num="301"; Ns="Inheritance.Core";   Folder="Source\Core";   File="RulePackGrammarPlaceholderAuditModel.cs";   Topic="RulePackDef 文法プレースホルダ解決＆無限再帰・未定義トークン 0 検証の純 C# 5 モデル" },
    @{ Num="302"; Ns="Inheritance.Core";   Folder="Source\Core";   File="HediffStageSeverityCurveModel.cs";          Topic="HediffDef 段階遷移・治療回復曲線・致命閾値安全マージンの純 C# 5 モデル" },
    @{ Num="303"; Ns="Inheritance.Core";   Folder="Source\Core";   File="ThoughtMoodStackingCapModel.cs";            Topic="ThoughtDef 重複上限・心情インフレ/デフレ防止・文化祭/条約バフ減衰の純 C# 5 モデル" },
    @{ Num="304"; Ns="Inheritance.Core";   Folder="Source\Core";   File="Gene300SynergyAndExclusionGraphModel.cs";   Topic="300 遺伝子間の排他グラフ・2 遺伝子シナジー・全 16 異種族代謝 -2..0 収束の純 C# 5 モデル" },
    @{ Num="305"; Ns="Inheritance.World";  Folder="Source\World";  File="CityNpc144RoleDistributionModel.cs";        Topic="24 都市×6 役職＝144 名物 NPC の配置・世代交代・友好効果の純 C# 5 モデル" },
    @{ Num="306"; Ns="Inheritance.World";  Folder="Source\World";  File="CaravanRoadEncounterOutcomeModel.cs";       Topic="街道/荒野/遺跡 3 択遭遇イベントのリスク/報酬期待値バランスの純 C# 5 モデル" },
    @{ Num="307"; Ns="Inheritance.World";  Folder="Source\World";  File="DiplomaticMediation15PairModel.cs";         Topic="六国家全 15 ペアの仲裁調停・信用ポイント・第三国波及計算の純 C# 5 モデル" },
    @{ Num="308"; Ns="Inheritance.World";  Folder="Source\World";  File="SwarmBiomeCounterplayMatrixModel.cs";       Topic="還元群 8 種 × 6 バイオーム × 6 文化装備の相性係数＆被害予測の純 C# 5 モデル" },
    @{ Num="309"; Ns="Inheritance.World";  Folder="Source\World";  File="TenYearChroniclePacingCurveModel.cs";       Topic="1 年目〜10 年目の《リラ》イベント密度・平和期/危機期リズム制御の純 C# 5 モデル" },
    @{ Num="310"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="WinterFoodStockpileSafetyBufferModel.cs";   Topic="本拠地＋委任拠点全体の冬季 30 日食料安全余裕度＆緊急配給の純 C# 5 モデル" },
    @{ Num="311"; Ns="Inheritance.Core";   Folder="Source\Core";   File="LocalizationDefInjectedKeyParityModel.cs";  Topic="英語原本 Def と日本語 DefInjected キー 1:1 対応・孤立 0・簡体字 0 検証の純 C# 5 モデル" }
)

foreach ($m in $modelSpecs) {
    $aTag = "$($m.Num)a"
    $bTag = "$($m.Num)b"
    $modelPath = Join-Path $m.Folder $m.File
    $testDir   = "Tests\Batch$($m.Num)"
    $testFile  = Join-Path $testDir ($m.File -replace '\.cs$','Tests.cs')

    Write-Prompt $aTag @"
タスク（純粋 C# 5 モデル実装）：
新規の純粋 C# 5 モデルファイル ``$modelPath``（名前空間 ``$($m.Ns)``）を作成してください。
要件：
- 対象テーマ：$($m.Topic)
- RimWorld/Unity 名前空間へ依存しない完全独立の純粋 C# 5 モデルとして完結させ、既存の製品コード・RimWorld17*.cs は一切変更しないこと。
- 不変スナップショット、厳密な入力検証（null/空/範囲外/重複/対象外DLC文字列の拒否）、System.Xml のみを使った正規化 XML シリアライズ/デシリアライズ（DTD 禁止）＆SHA-256 整合ダイジェストを実装すること。
"@

    Write-Prompt $bTag @"
タスク（網羅単体テスト作成＆実行）：
Batch $aTag で作成された ``$modelPath`` に対する独立 C# 5 単体テスト ``$testFile`` を新規作成し、実際にコンパイル＆実行して全テスト PASS（0 failed）を確認してください。
要件：
- 正常系全パターン、境界値、異常入力拒否、XML ラウンドトリップ完全一致、正常 XML を起点とした属性/要素変異＆再計算済みダイジェストの拒否、DTD 注入拒否を最低 35 アサーション以上検証すること。
- ``C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /langversion:5 /warnaserror+`` で ``C:\Inheritance\work\codex-sprint-20261218-wave7\test-$bTag.exe`` をビルドし、PowerShell .NET ホストで ``Main`` を呼び出して 0 failed を確認すること。
- ``Build/Run-PureTests.ps1`` および ``Tests\PureTests\`` は変更・配置禁止。
"@
}

# Phase 3: 20 Pro-Grade Release Audits, Dashboard Geometry, Zip Integrity, Preview E2E, 200Y Stress, 500-Case Fuzz & Go/No-Go (312a..321b)
Write-Prompt "312a" @"
タスク（ローカル AI 全バッチ横断マスター品質監査スクリプト＆ベスト 300 採用索引）：
``work\local-strata-batch*`` 全ディレクトリを読み取り専用で横断検査する ``Tools\Audit-AllLocalDraftsMaster_Wave7.ps1`` を作成・実行し、総件数・簡体字 0 合格率・除外語混入件数・カテゴリ別採用候補トップ 300 を ``work\codex-sprint-20261218-wave7\312a-AllLocalDraftsMasterReport.md`` に出力してください。
"@
Write-Prompt "312b" @"
タスク（Batch 312a ベスト 300 採用候補の安全統合パック生成）：
Batch 312a の合格候補から、新聞・年代記・ツールチップ・文化交流イベントの即戦力採用案を ``work\codex-sprint-20261218-wave7\312b-ReadyToAdoptFlavorPack.md`` に整理し、簡体字 0・XML エスケープ安全・正準名称一致を自動検証してください。
"@
Write-Prompt "313a" @"
タスク（全 16 大型 Web Gemini UI [#1〜#19・29,919行] 統合安全監査）：
``Source\**\RimWorld17*.cs`` 全件（特に #1〜#19）を読み取り専用で検査する ``Tools\Audit-Wave7All16WebGeminiUis.ps1`` を作成・実行し、Scribe キー衝突 0・0-DLC ガード・stackLimit 500 分割・ScrollView try/finally・GUI 状態復元・架空国家名 0 を ``work\codex-sprint-20261218-wave7\313a-All16WebGeminiUiAudit.md`` へ報告してください。
"@
Write-Prompt "313b" @"
タスク（Batch 313a 統合監査の合成セルフテスト＆P0/P1/P2 修正優先度表）：
``Tests\Batch313\Test-All16UiAudit.ps1`` で監査スクリプトの誤検知・見逃し 0 を実証し、見つかった軽微改善点があれば優先度付き表としてまとめてください。
"@
Write-Prompt "314a" @"
タスク（World/Colony ダッシュボードのボタン幾何・重なり・画面溢れ自動監査）：
``Source\World\RimWorld17WorldDashboardWindow.cs`` と ``Source\Colony\RimWorld17DelegatedDashboardWindow.cs`` の全 ``new Rect(...)`` を読み取り専用で解析する ``Tools\Audit-Wave7DashboardGeometry.ps1`` を作成・実行し、ボタン同士の座標重複・ウィンドウ幅（920/900）超過・スクロール高さ不足が無いか ``work\codex-sprint-20261218-wave7\314a-DashboardGeometryAudit.md`` に検証報告してください。
"@
Write-Prompt "314b" @"
タスク（全 19 ウィンドウの InitialSize・解像度 1280x720 収まりチェック）：
``Tests\Batch314\Test-AllWindowBounds.ps1`` を作成・実行し、全 ``RimWorld17*Window`` の ``InitialSize`` が標準解像度（1280x720 / 1600x900 / 1920x1080）で破綻しないか検査して報告してください。
"@
Write-Prompt "315a" @"
タスク（最新リリース ZIP v0.4.17 6.61MB のディープ出荷監査）：
``work\release-package-175037\InheritanceSphere_0.4.17-rw1.7.5037.zip`` を読み取り専用で展開検査する ``Tools\Audit-Wave7ReleaseZipDeep.ps1`` を作成・実行し、全 324 ファイル・174 XML・143 PNG・3 DLL SHA-256・About.xml・LoadFolders.xml の完全性を ``work\codex-sprint-20261218-wave7\315a-ReleaseZipDeepAudit.md`` に記録してください。
"@
Write-Prompt "315b" @"
タスク（隔離プレイテスト環境＆ステージング差分ゼロ監査）：
``work\staging-mods-175036`` と最新 ZIP 内の 3 MOD のファイル数・ハッシュ一致を検証する ``Tests\Batch315\Test-StagingToZipParity.ps1`` を作成・実行してください。
"@
Write-Prompt "316a" @"
タスク（全 688 ステージ済み Def の統計的ゲームバランス外れ値監査）：
``work\staging-mods-175036`` の全 688 Def を読み取り専用で集計する ``Tools\Audit-Wave7BalanceOutliers.ps1`` を作成・実行し、コスト・DPS・防御・建築工数・市場価値・遺伝子代謝の極端な外れ値（上位/下位）を ``work\codex-sprint-20261218-wave7\316a-BalanceOutliersAudit.md`` にレポートしてください。
"@
Write-Prompt "316b" @"
タスク（専門異種族 3 種の代謝 -2..0 調整＆バランス改善パッチ設計書）：
Batch 316a の結果を踏まえ、Tier 1 が ``Enrich-StagedContent175037.ps1`` へ最小差分で反映できる具体的数値提案書を ``work\codex-sprint-20261218-wave7\316b-ActionableBalancePatchPlan.md`` にまとめてください。
"@
Write-Prompt "317a" @"
タスク（UI プレビューサイト Tools/UiPreview/index.html 全 19 画面 E2E Node 自動テスト）：
``Tests\Batch317\Test-UiPreviewAll19Screens.js`` を作成・実行し、全 19 画面の描画、全タブ切替、JA/EN 言語切替、右アラート切替、全インタラクティブ関数呼び出しで例外 0・空描画 0 を実証してください。
"@
Write-Prompt "317b" @"
タスク（UI プレビューサイトと実 C# ウィンドウ 19 画面の仕様パリティ検証）：
``Tests\Batch317\Test-UiPreview19Parity.ps1`` で ``Tools\UiPreview\index.html`` の 19 画面と実 ``Source\**\RimWorld17*.cs`` の存在・画面サイズ・配線ボタンの一致を検証してください。
"@
Write-Prompt "318a" @"
タスク（Wave 7 全 30 単体テストスイート一括自動ランナー構築＆実行）：
``Tests\Batch282``〜``Tests\Batch311`` の全 30 テストを自動発見して ``csc.exe /langversion:5 /warnaserror+`` コンパイル＋PowerShell .NET ホスト実行する ``Tests\Batch318\Run-AllWave7Tests.ps1`` を作成・実行し、結果を ``work\codex-sprint-20261218-wave7\318a-Wave7TestSummary.md`` へ出力してください。
"@
Write-Prompt "318b" @"
タスク（Wave 1〜Wave 7 全累積オフラインテスト＆モデル総目録レポート）：
``work\codex-sprint-20261218-wave7\318b-AllWavesCumulativeLedger.md`` に Wave 1〜7 の全モデル一覧・テスト件数・合否・未統合リストを誇張なく整理してください。
"@
Write-Prompt "319a" @"
タスク（3-DLL 独立性＆循環依存ゼロ完全自動検証）：
Core / World / Colony の全ソース間の名前空間参照・型依存を読み取り専用で検査する ``Tools\Audit-Wave7ThreeDllArchitecture.ps1`` を作成・実行し、依存ルール違反 0 を ``work\codex-sprint-20261218-wave7\319a-ThreeDllArchitectureAudit.md`` に証明してください。
"@
Write-Prompt "319b" @"
タスク（正準名称・簡体字 0・対象外 DLC 除外の横断最終コンプライアンス検査）：
``Source\`` および ``Docs\Release\`` 全ファイルを検査する ``Tools\Audit-Wave7GlobalCompliance.ps1`` を作成・実行し、``work\codex-sprint-20261218-wave7\319b-GlobalComplianceReport.md`` を出力してください。
"@
Write-Prompt "320a" @"
タスク（200 年 12,000 日超長期マルチ世代・フル継承圏決定論ストレスシミュレーション）：
Wave 7 新規モデル群を結合した 200 年（12,000 日）ストレスハーネス ``Tests\Batch320\TwoHundredYearSphereStressTests.cs`` を作成・実行し、オーバーフロー 0・NaN/Infinity 0・人口保存則 100%・決定論一致 100% を確認してください。
"@
Write-Prompt "320b" @"
タスク（500 ケース敵対的 XML / Scribe 改ざん・境界ファズテスト）：
Wave 7 新規 30 モデルから代表 12 モデルを選定し、DTD 注入・巨大入力・制御文字・非正準文化キー・重複 ID・再ハッシュ改ざんを含む 500 ケースのファズテスト ``Tests\Batch320\Wave7AdversarialFuzz500Tests.cs`` を作成・実行してください。
"@
Write-Prompt "321a" @"
タスク（Steam Workshop v0.4.17 正式公開前 Go/No-Go 総合チェックリスト）：
Wave 5〜7 の全監査結果・実機 E2E 記録・配布 ZIP 検査・紹介文/FAQ 整合を 1 枚に統合した ``work\codex-sprint-20261218-wave7\321a-WorkshopReleaseGoNoGoChecklist.md`` を作成してください（実機目視確認や未完アート 2 系統の残課題も誠実に明記すること）。
"@
Write-Prompt "321b" @"
タスク（Tier 2 Wave 7 最終独立総括レビュー）：
Wave 7 全 80 バッチ（282a〜321a）の成果物・テスト・監査結果を独立検収し、最終総括レポート ``work\codex-sprint-20261218-wave7\321b-Tier2-Wave7FinalReview.md`` を作成して、最終コンパイル 0 warnings / 0 errors を確認してください。
"@

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter "prompt-*.txt").Count
Write-Host "WAVE7_PROMPTS_READY count=$count dir=$SprintDir"
