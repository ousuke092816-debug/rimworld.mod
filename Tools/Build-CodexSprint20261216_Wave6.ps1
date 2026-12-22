[CmdletBinding()]
param(
    [string]$SprintDir = "C:\Inheritance\work\codex-sprint-20261216-wave6"
)

$ErrorActionPreference = "Stop"
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
New-Item -ItemType Directory -Force -Path $SprintDir | Out-Null

$commonRules = @"
【厳守制約（C:\Inheritance / RimWorld 1.7.5037 rev1386）】
- C# 5 厳守（/langversion:5・/warnaserror+）。文字列補間($""), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（参照・受理を禁止し、入力されたら例外で拒否すること）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準名称を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。
- 既存の RimWorld17*.cs・Mods/・Build/Build-1.7.ps1・Build/Run-PureTests.ps1・Tests\PureTests\・Tools/Enrich-StagedContent175037.ps1・Tools/Stage-Mod175036.ps1・Tests/*Smoke/・work/staging-mods-175036・work/local-strata-batch* は変更・新規ファイル配置禁止（Antigravity / Web Gemini / ローカル AI との競合防止）。
- 作業完了後は必ず以下でコンパイル確認し、0 warnings / 0 errors を確認して結果を簡潔に報告すること：
  powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w6-verify
"@

function Write-Prompt([string]$tag, [string]$body) {
    $path = Join-Path $SprintDir ("prompt-$tag.txt")
    $full = "=== Inheritance Sphere Codex CLI Wave 6 Batch $tag ===`n`n$body`n`n$commonRules`n"
    [IO.File]::WriteAllText($path, $full, $utf8NoBom)
}

# Phase 1 & 2: 30 brand-new pure C# 5 models + 30 comprehensive unit test suites (242a..271b = 60 batches)
$modelSpecs = @(
    @{ Num="242"; Ns="Inheritance.Core";   Folder="Source\Core";   File="SixCultureNamingAndEpithetGeneratorModel.cs";    Topic="6 文化の住民名・姓・街区名・作品称号の決定論ジェネレータ（日英完全対称・簡体字 0・重複回避）の純 C# 5 モデル" },
    @{ Num="243"; Ns="Inheritance.Core";   Folder="Source\Core";   File="CulturalApparelClimateAndArmorModel.cs";         Topic="6 文化防具 12 種の気温快適帯・部位防御・作業ペナルティ・原価均衡の検証を行う純 C# 5 モデル" },
    @{ Num="244"; Ns="Inheritance.Core";   Folder="Source\Core";   File="CulturalWeaponCombatRoleMatrixModel.cs";         Topic="6 文化近接 6 種＋射撃 6 種（散弾/吹矢/水圧連射/反響銃/長弓/狙撃）の DPS・射程・貫通・抑止役割バランス純 C# 5 モデル" },
    @{ Num="245"; Ns="Inheritance.Core";   Folder="Source\Core";   File="FacilityLinkThroughputAndPowerModel.cs";         Topic="24 文化建築とバニラ作業台/研究卓/医療ベッドのリンク上限・電力収支・建築工数検証の純 C# 5 モデル" },
    @{ Num="246"; Ns="Inheritance.Core";   Folder="Source\Core";   File="GeneInheritanceAndHybridOffspringModel.cs";      Topic="Biotech 世代交代時の異文化両親からの遺伝子継承確率・代謝バランス・排他タグ無衝突算出の純 C# 5 モデル" },
    @{ Num="247"; Ns="Inheritance.Core";   Folder="Source\Core";   File="GenePackExtractionAndRegrowthCycleModel.cs";     Topic="300 遺伝子抽出クールダウン・ジーンパック市場価値・遺伝子バンク容量計画の純 C# 5 モデル" },
    @{ Num="248"; Ns="Inheritance.Core";   Folder="Source\Core";   File="RoyaltyTitleHonorAndPermitCooldownModel.cs";     Topic="6 国家×3 階級（18 爵位）の昇格名誉・勅許クールダウン・非帝国ルート代替要件の純 C# 5 モデル" },
    @{ Num="249"; Ns="Inheritance.Core";   Folder="Source\Core";   File="IdeologyRitualQualityAndMemeSynergyModel.cs";    Topic="8 ミーム（6 文化＋混成＋遺伝子倫理）の儀式品質・相互相性・改宗摩擦計算の純 C# 5 モデル" },
    @{ Num="250"; Ns="Inheritance.Core";   Folder="Source\Core";   File="OdysseyGravshipAndOrbitalRelayContractModel.cs"; Topic="軌道リレー走査・古代遺跡探索・グラヴ技術代替入手（0-DLC 縮退含む）の純 C# 5 モデル" },
    @{ Num="251"; Ns="Inheritance.Core";   Folder="Source\Core";   File="ArtAndTaleRulePackGrammarModel.cs";              Topic="6 文化の彫刻・傑作銘文・記念碑ルールパック文法生成＆未展開プレースホルダ 0 検証の純 C# 5 モデル" },
    @{ Num="252"; Ns="Inheritance.Core";   Folder="Source\Core";   File="EightScenarioStartingWealthAndRosterModel.cs";   Topic="8 シナリオ（4/5/4/5/4/4/8/6 人）の初期資産・スキル偏り・食料/医薬品耐久日数評価の純 C# 5 モデル" },
    @{ Num="253"; Ns="Inheritance.Core";   Folder="Source\Core";   File="SaveMigrationSchema9To10DryRunModel.cs";         Topic="Schema-9 保全と将来 Schema-10 拡張時の後方互換ドライラン・未知キー安全透過検証の純 C# 5 モデル" },
    @{ Num="254"; Ns="Inheritance.World";  Folder="Source\World";  File="WorldGlobe24CityGeodesicSpacingModel.cs";        Topic="24 都市の球面距離最小間隔・文化バイオーム適性・首都中心配置の決定論検証純 C# 5 モデル" },
    @{ Num="255"; Ns="Inheritance.World";  Folder="Source\World";  File="TerritoryInfluenceAndSafetyHeatmapModel.cs";     Topic="6 国家勢力圏・安全度（安全/警戒/戦域）のタイル伝播・包囲時低下・解放後回復の純 C# 5 モデル" },
    @{ Num="256"; Ns="Inheritance.World";  Folder="Source\World";  File="CityDistrictScalingTier1To4BlueprintModel.cs";   Topic="Tier 1(65x65)〜Tier 4(95x95) 都市地区マップの建物数・商人枠・NPC 数・防衛隊規模決定論純 C# 5 モデル" },
    @{ Num="257"; Ns="Inheritance.World";  Folder="Source\World";  File="SixNationGrandCouncilVotingSimulationModel.cs";  Topic="六国家合同評議会（4 大決議）の各国賛否投票・友好/条約重み・否決時妥協案の純 C# 5 モデル" },
    @{ Num="258"; Ns="Inheritance.World";  Folder="Source\World";  File="BilateralTreatyDividendAndBreachPenaltyModel.cs";Topic="6 国家×3 条約（18 枠）の 10 日配当・500 銀スタック分割・違反ペナルティ＆停戦復旧の純 C# 5 モデル" },
    @{ Num="259"; Ns="Inheritance.World";  Folder="Source\World";  File="CulturalOrderTerminalPricingAntiArbitrageModel.cs"; Topic="36 品特注端末の 1.25x 基準・友好/条約最大 25% 割引・良品品質＆転売裁定 0 証明の純 C# 5 モデル" },
    @{ Num="260"; Ns="Inheritance.World";  Folder="Source\World";  File="CulturalQuestBoardRotationAndRewardModel.cs";    Topic="12 文化依頼ボードの季節ローテ・納品在庫消費・ボーナス装備重複防止の純 C# 5 モデル" },
    @{ Num="261"; Ns="Inheritance.World";  Folder="Source\World";  File="LiraChronicleEightChapterUnlockModel.cs";        Topic="《リラ・継ぎ手》8 大年代記＋4 季節祭＋6 固有イベントの重複発火防止＆解放順序の純 C# 5 モデル" },
    @{ Num="262"; Ns="Inheritance.World";  Folder="Source\World";  File="CaravanSupplyLineAndAmbushRiskModel.cs";         Topic="キャラバン経路・季節通行難易度・護衛力と遭遇率・安全離脱コスト計算の純 C# 5 モデル" },
    @{ Num="263"; Ns="Inheritance.World";  Folder="Source\World";  File="RefugeeConvoyCapacityAndAsylumGoodwillModel.cs"; Topic="包囲都市からの避難船団収容上限・経由地変更（Reroute）・受入後定住/帰還の人口保存則純 C# 5 モデル" },
    @{ Num="264"; Ns="Inheritance.World";  Folder="Source\World";  File="SwarmGreatReductionBedInvasionLifecycleModel.cs";Topic="大還元床の出現→白化膜拡大→周囲吸気弁制圧→封鎖→浄化完了の完全ライフサイクル純 C# 5 モデル" },
    @{ Num="265"; Ns="Inheritance.World";  Folder="Source\World";  File="WorldProsperity1000ScoreAttributionModel.cs";    Topic="繁栄度 1,000 点スコア（外交/経済/文化/定住/防衛/世代）の寄与分解と上限整合の純 C# 5 モデル" },
    @{ Num="266"; Ns="Inheritance.World";  Folder="Source\World";  File="InterCulturalFestivalDiplomacyRippleModel.cs";   Topic="文化祭・合同式典の参加国波及友好・士気効果・連続開催減衰の純 C# 5 モデル" },
    @{ Num="267"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="DelegatedFiveSpecialtyOutputCurveModel.cs";      Topic="委任拠点 5 専門（農/鉱/鍛/交/医）の配属人数・適性・食料供給率に応じた産出曲線の純 C# 5 モデル" },
    @{ Num="268"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="DelegatedFoodReserveAndStarvationGuardModel.cs"; Topic="委任拠点の食料消費・警告閾値（7日/3日/1日）・本拠地実食料輸送の冪等反映純 C# 5 モデル" },
    @{ Num="269"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="MultiSiteCaravanSchedulingAndLockModel.cs";      Topic="多拠点間の定期便スケジュール・在庫排他ロック・キャンセル時リーク 0 検証の純 C# 5 モデル" },
    @{ Num="270"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="DelegatedMedicalTriageAndEpidemicModel.cs";      Topic="委任拠点の負傷/疫病トリアージ・医薬品予約解放（HeldUnresolved 解消手順含む）の純 C# 5 モデル" },
    @{ Num="271"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="LiveSidebarAlertAggregationAndThrottleModel.cs"; Topic="右サイドバー通知（包囲/依頼/配当/危機/食料）の 60 Tick キャッシュ・優先度・集約・例外安全の純 C# 5 モデル" }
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
- `Build/Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w6-verify` が 0 warnings / 0 errors で通ることを確認すること。
"@

    Write-Prompt $bTag @"
タスク（網羅単体テスト作成＆実行）：
Batch $aTag で作成された ``$modelPath`` に対する独立 C# 5 単体テスト ``$testFile`` を新規作成し、実際にコンパイル＆実行して全テスト PASS（0 failed）を確認してください。
要件：
- 正常系全パターン、境界値、異常入力拒否、XML ラウンドトリップ完全一致、正常 XML を起点とした属性/要素変異＆再計算済みダイジェストの拒否、DTD 注入拒否を最低 35 アサーション以上検証すること。
- ``C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /langversion:5 /warnaserror+`` で ``C:\Inheritance\work\codex-sprint-20261216-wave6\test-$bTag.exe`` をビルドし、PowerShell .NET ホストで ``Main`` を呼び出して 0 failed を確認すること。
- `Build/Run-PureTests.ps1` および `Tests\PureTests\` は変更・配置禁止。
"@
}

# Phase 3: 20 High-Impact Release Audits, Perf/XML/Art/Workshop Checks, Master Runner, 100Y Stress, 300-Case Fuzz & Final Review (272a..281b)
Write-Prompt "272a" @"
タスク（ローカル AI 全 6 バッチ累計 1,810 件マスター索引スクリプト＆監査）：
`work\local-strata-batch-20261214`〜`batch6-20261216` の全出力を読み取り専用で走査する `Tools\Audit-AllLocalDrafts1810_MasterIndex.ps1` を作成・実行し、`work\codex-sprint-20261216-wave6\AllLocalDrafts1810_MasterIndex.md` を出力してください（原本無変更、除外語・簡体字・文字化けを仕分けし、各 UI 系統ごとの最優良採用候補トップ 200 を抽出）。
"@
Write-Prompt "272b" @"
タスク（Batch 272a 採用候補トップ 200 の検証済み取り込み用パッケージ作成）：
`AllLocalDrafts1810_MasterIndex.md` の上位採用候補を、UI 別（新聞／裏切り／占領／委任危機／還元群図鑑／都市交流／世代記／髪型）に整理した `work\codex-sprint-20261216-wave6\CuratedFlavorPacks_Top200.md` を作成し、簡体字 0・正準名称一致・重複 0 を機械検証してください。
"@
Write-Prompt "273a" @"
タスク（全 RimWorld17*.cs の OnGUI / WorldComponentTick ホットパス負荷＆GC アロケーション監査）：
`Source\**\RimWorld17*.cs` 全件を読み取り専用で検査する `Tools\Audit-Wave6HotpathPerformance.ps1` を作成・実行し、毎フレーム呼ばれる `DoWindowContents` / `WorldComponentTick` / `GetReport` 内の不要な `new Texture2D`・`DefDatabase` 全走査・無制限ループ・未キャッシュ計算を `work\codex-sprint-20261216-wave6\273a-HotpathPerformanceAudit.md` に P0/P1/P2 分類で報告してください。
"@
Write-Prompt "273b" @"
タスク（Batch 273a 負荷監査のセルフテスト＆優先最適化提案書）：
`Tools\Audit-Wave6HotpathPerformance.ps1` の合成セルフテスト `Tests\Batch273\Test-HotpathAudit.ps1` を作成・実行して誤検知/見逃し 0 を確認し、改善効果の高いトップ 5 最適化案を `work\codex-sprint-20261216-wave6\273b-Top5PerfOptimizationPlan.md` にまとめてください。
"@
Write-Prompt "274a" @"
タスク（全 174 ステージ済み XML の RimWorld 1.7 ConfigErrors 事前予測ディープ監査）：
`work\staging-mods-175036` 内の全 XML を読み取り専用で検査する `Tools\Audit-Wave6StagedXmlDeepLint.ps1` を作成・実行し、`ParentName` 解決・`defName` 正規表現・`texPath`/`iconPath` 実在・`recipe` 循環・`costList` 負値/極端値・`MayRequire` 欠落を `work\codex-sprint-20261216-wave6\274a-StagedXmlDeepLint.md` へ出力してください。
"@
Write-Prompt "274b" @"
タスク（Batch 274a XML 監査のセルフテスト＆バニラ 1.7.5037 クロスチェック再証跡）：
`Tools\Audit-Wave6StagedXmlDeepLint.ps1` の合成異常 XML テスト `Tests\Batch274\Test-XmlDeepLint.ps1` を実行し、全違反パターンを確実に検知できることを実証してください。
"@
Write-Prompt "275a" @"
タスク（全 132 枚カスタム PNG アートの自動品質監査）：
`work\staging-mods-175036` 内のカスタム PNG 132 枚を読み取り専用で System.Drawing で解析する `Tools\Audit-Wave6CustomPngQuality.ps1` を作成・実行し、解像度・32bit RGBA アルファ有無・完全透明/不透明異常・四隅白フチ残留率・重心ズレを `work\codex-sprint-20261216-wave6\275a-CustomPngQualityAudit.md` に数値表で報告してください。
"@
Write-Prompt "275b" @"
タスク（Batch 275a PNG 品質監査のセルフテスト＆修正候補リスト）：
合成テスト画像に対する `Tests\Batch275\Test-PngQualityAudit.ps1` を実行し、白フチ残留やズレが目立つ上位アイテム/種族パーツがあれば一覧化してください。
"@
Write-Prompt "276a" @"
タスク（Steam Workshop 公開前チェックリスト完全自動監査）：
`Docs\Release\SteamWorkshop_Description_{JA,EN}.md`, `SteamWorkshop_FAQ_ReleaseNotes_{JA,EN}.md`, `work\staging-mods-175036\Inheritance.*\About\About.xml`, `Preview.png`, `LoadFolders.xml` を横断検査する `Tools\Audit-Wave6WorkshopShipReadiness.ps1` を作成・実行し、`work\codex-sprint-20261216-wave6\276a-WorkshopShipReadiness.md` を出力してください。
"@
Write-Prompt "276b" @"
タスク（Workshop 紹介文・FAQ・About.xml 差分照合セルフテスト）：
`Tests\Batch276\Test-WorkshopShipReadiness.ps1` でバージョン不一致・リンク切れ・簡体字混入・BBCode 閉じタグ漏れを検知できることを検証してください。
"@
Write-Prompt "277a" @"
タスク（全 15 画面 UI 間のクロス連動＆Scribe ロード順安全監査）：
`RimWorld17WorldDashboardWindow.cs`・`RimWorld17DelegatedDashboardWindow.cs`・全 12 大型 UI コントローラを読み取り専用で解析する `Tools\Audit-Wave6CrossUiIntegration.ps1` を作成・実行し、起動ボタン未配線・言語判定不統一・`Current` null 参照リスク・Scribe ロード時順序依存を `work\codex-sprint-20261216-wave6\277a-CrossUiIntegrationAudit.md` に報告してください。
"@
Write-Prompt "277b" @"
タスク（全 15 画面 UI プレビューサイトと実 C# ウィンドウ仕様のパリティ照合）：
`Tools\UiPreview\index.html` の 15 画面定義と実 `Source\**\RimWorld17*.cs` のクラス名・`InitialSize`・タブ構成を自動照合する `Tests\Batch277\Test-UiPreviewToSourceParity.ps1` を作成・実行して結果をレポートしてください。
"@
Write-Prompt "278a" @"
タスク（Wave 1〜6 全純粋モデルの棚卸し＆名前衝突ゼロ統合マップ）：
`Source\Core` / `Source\World` / `Source\Colony` にある全純粋モデルの型名・依存・テスト所在を網羅一覧化し、`Build/Run-PureTests.ps1` への将来一括統合時に衝突や循環がないか検証する `Tools\Audit-Wave6AllPureModelsInventory.ps1` と `work\codex-sprint-20261216-wave6\278a-AllPureModelsInventory.md` を作成してください。
"@
Write-Prompt "278b" @"
タスク（全純粋モデルの C# 5 厳格構文・XML DTD 禁止・対象外 DLC 拒否横断監査）：
`Tools\Audit-Wave6PureModelsCompliance.ps1` を作成・実行し、Wave 1〜6 の全純粋モデルにおける C# 5 遵守・`XmlReaderSettings` DTD 禁止・`System.Xml.Linq` 0 を一括検査して `work\codex-sprint-20261216-wave6\278b-PureModelsComplianceReport.md` を出力してください。
"@
Write-Prompt "279a" @"
タスク（Wave 6 全 30 単体テストスイート一括自動ランナー構築＆実行）：
`Tests\Batch242`〜`Tests\Batch271` の全 30 独立 C# 5 テストを自動発見し、`csc.exe /langversion:5 /warnaserror+` で個別ビルド＋PowerShell .NET ホスト実行して全件集計する `Tests\Batch279\Run-AllWave6Tests.ps1` を作成・実行し、`work\codex-sprint-20261216-wave6\279a-Wave6TestSummary.md` を出力してください。
"@
Write-Prompt "279b" @"
タスク（Wave 2〜Wave 6 累積全オフラインテスト横断サマリ生成）：
Wave 2〜6 のテスト結果ログと `Build/Run-PureTests.ps1` の結果を読み取り専用で集計し、テスト総数・失敗数・カバレッジ領域・未検証領域を誇張なく整理した `work\codex-sprint-20261216-wave6\279b-CumulativeTestLedger.md` を作成してください。
"@
Write-Prompt "280a" @"
タスク（100 年 6,000 日超長期フル継承圏ストレスシミュレーション）：
Wave 6 の新規モデル群（世代継承・六国評議会・条約配当・特注端末裁定防止・大還元床 4 周期・委任拠点 5 専門）を結合した 100 年（6,000 日）決定論ストレスハーネス `Tests\Batch280\HundredYearSphereStressTests.cs` を作成・実行し、オーバーフロー 0・NaN/Infinity 0・人口保存則 100%・決定論再現 100% を確認してください。
"@
Write-Prompt "280b" @"
タスク（300 ケース敵対的 XML / Scribe 改ざん・境界ファズテスト）：
Wave 6 新規 30 モデルから代表 10 モデルを選定し、DTD 注入・巨大ネスト・不正文字・極端数値・非正準文化キー・重複 ID・ダイジェスト再計算済み改ざんを含む 300 ケースの敵対的ファズテスト `Tests\Batch280\Wave6AdversarialFuzz300Tests.cs` を作成・実行し、全 300 ケース安全処理・拒否を実証してください。
"@
Write-Prompt "281a" @"
タスク（次期 Tier 1 仕上げスプリント用・修正パッチ設計カタログ作成）：
Wave 5（222a〜241b）および Wave 6（272a〜280b）の全監査レポートを横断集計し、Tier 1（Antigravity）が最小工数で最大効果を出せる修正・採用タスクリスト（P0/P1/P2・対象ファイル・根拠・検証手順付き）を `work\codex-sprint-20261216-wave6\281a-Tier1ActionableBacklog.md` にまとめてください。
"@
Write-Prompt "281b" @"
タスク（Tier 2 Wave 6 最終独立総括レビュー）：
Wave 6 全 80 バッチ（242a〜281a）の成果物・テスト・監査結果を独立検収し、最終総括レポート `work\codex-sprint-20261216-wave6\281b-Tier2-Wave6FinalReview.md` を作成し、最後に `Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w6-verify` が 0 warnings / 0 errors であることを確認してください。
"@

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter "prompt-*.txt").Count
Write-Host "WAVE6_PROMPTS_READY count=$count dir=$SprintDir"
