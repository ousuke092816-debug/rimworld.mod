[CmdletBinding()]
param(
    [string]$SprintDir = "C:\Inheritance\work\codex-sprint-20261215-wave3"
)

$ErrorActionPreference = "Stop"
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
New-Item -ItemType Directory -Force -Path $SprintDir | Out-Null

$commonRules = @"
【厳守制約（C:\Inheritance / RimWorld 1.7.5037 rev1386）】
- C# 5 厳守（/langversion:5）。文字列補間($""), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（参照・言及・受理を禁止し、入力されたら例外で拒否すること）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準名称を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere)。
- 既存の RimWorld17*.cs・Mods/・Build/Build-1.7.ps1・Build/Run-PureTests.ps1・Tests\PureTests\・Tools/Enrich-StagedContent175037.ps1・Tools/Stage-Mod175036.ps1・Tests/*Smoke/・work/staging-mods-175036 は変更・新規ファイル配置禁止（Antigravity Tier 1 作業との競合防止）。
- 作業完了後は必ず以下でコンパイル確認し、0 warnings / 0 errors を確認して結果を簡潔に報告すること：
  powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w3-verify
"@

function Write-Prompt([string]$tag, [string]$body) {
    $path = Join-Path $SprintDir ("prompt-$tag.txt")
    $full = "=== Inheritance Sphere Codex CLI Wave 3 Batch $tag ===`n`n$body`n`n$commonRules`n"
    [IO.File]::WriteAllText($path, $full, $utf8NoBom)
}

# Phase 1 & 2: 24 brand-new independent pure C# 5 models + 24 exhaustive unit test suites (172a..195b = 48 batches)
$modelSpecs = @(
    @{ Num="172"; Ns="Inheritance.World";  Folder="Source\World";  File="SixNationTradeRouteGraphModel.cs";          Topic="24都市間の陸路・海路・高地空路ネットワーク（距離・危険度・季節通行可否・最適交易路探索・包囲封鎖時の自動迂回）純C#5モデル" },
    @{ Num="173"; Ns="Inheritance.World";  Folder="Source\World";  File="CityGrowthAndInfrastructureModel.cs";       Topic="24都市のTier 1->2->3->4発展条件・人口/治安/食料/インフラ指標・包囲戦災からの段階的復興シミュレーション純C#5モデル" },
    @{ Num="174"; Ns="Inheritance.World";  Folder="Source\World";  File="CulturalFestivalCalendarModel.cs";          Topic="6文化×4季節×10年間の祭典カレンダー（全24通り到達保証）・参加友好ボーナス・開催重複調整・祝祭交易特需純C#5モデル" },
    @{ Num="175"; Ns="Inheritance.Core";   Folder="Source\Core";   File="GeneSynergyAndComboValidatorModel.cs";      Topic="300遺伝子の系統別シナジー＆排他タグ衝突ゼロ検証・過剰代謝警告・目的別（戦闘/建築/農耕/医療/外交/研究）推奨構成純C#5モデル" },
    @{ Num="176"; Ns="Inheritance.Core";   Folder="Source\Core";   File="WeaponArmorBalanceMatrixModel.cs";          Topic="6文化×近接6・射撃6（散弾16/吹矢22/水圧23/反響30/長弓31/狙撃40）・防具/衣服12のDPS/射程/防寒防暑/製造コスト総合スコア＆メタ偏り検知純C#5モデル" },
    @{ Num="177"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="DelegatedWorkforceAllocationModel.cs";      Topic="委任拠点住民のスキル適性（農耕/採掘/工芸/社交/医療）別最適配置・疲労/士気/負傷時の自動再配分純C#5モデル" },
    @{ Num="178"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="DelegatedWarehouseInventoryModel.cs";       Topic="委任拠点の品目別在庫上限・季節腐敗/劣化計算・安全在庫閾値・本拠地への自動補給発注トリガー純C#5モデル" },
    @{ Num="179"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="InterColonyConvoyLedgerModel.cs";           Topic="本拠地⇔複数委任拠点間の定期輸送便台帳・積載重量・護衛戦力・途上襲撃損失の厳密精算＆冪等リプレイ純C#5モデル" },
    @{ Num="180"; Ns="Inheritance.World";  Folder="Source\World";  File="SwarmInvasionCampaignDirectorModel.cs";     Topic="還元群7ユニット＋大還元床の侵攻前線拡大・偵察→浸透→包囲→浄化フェーズ遷移＆脅威度予算配分純C#5モデル" },
    @{ Num="181"; Ns="Inheritance.World";  Folder="Source\World";  File="RefugeeIntegrationAndHousingModel.cs";      Topic="包囲都市からの避難民受入・出身文化別適応・一時保護→定住/帰還選択・食料＆住居負荷＆人口保存則純C#5モデル" },
    @{ Num="182"; Ns="Inheritance.Core";   Folder="Source\Core";   File="ScenarioBalanceAndPacingModel.cs";          Topic="8起源シナリオ（6単独4〜5人＋六文化混成8人＋辺境交易隊6人）の初動30日生存性・初期物資価値・難易度指数検証純C#5モデル" },
    @{ Num="183"; Ns="Inheritance.World";  Folder="Source\World";  File="StorytellerLiraPacingCurveModel.cs";        Topic="ストーリーテラー《リラ・継ぎ手》のイベント間隔・好機/試練比率・連続危機クールダウン抑制・長期定住ペースカーブ決定論純C#5モデル" },
    @{ Num="184"; Ns="Inheritance.Core";   Folder="Source\Core";   File="RoyalTitlePrivilegeMatrixModel.cs";         Topic="Royalty 6国家×3階級（全18爵位）の必要名声・勅許支援内容・クールダウン・0-DLC時無害縮退契約純C#5モデル" },
    @{ Num="185"; Ns="Inheritance.Core";   Folder="Source\Core";   File="IdeologyMemeAndRitualScoreModel.cs";        Topic="Ideology 8ミーム・8祭典・6文化様式の組合せ相性・祭典品質係数・気分補正・0-DLC時無害縮退契約純C#5モデル" },
    @{ Num="186"; Ns="Inheritance.World";  Folder="Source\World";  File="OdysseyRelicExpeditionLootModel.cs";        Topic="Odyssey 軌道スキャン＆古代遺跡遠征の報酬テーブル・希少度重み・重複防止・0-DLC時無害縮退契約純C#5モデル" },
    @{ Num="187"; Ns="Inheritance.Core";   Folder="Source\Core";   File="LocalizationCompletenessContractModel.cs";  Topic="日英全Defフィールド（label/description/stages/tools/letterLabel/letterText）の6 DLC構成別翻訳網羅率＆簡体字・用語揺れゲート純C#5モデル" },
    @{ Num="188"; Ns="Inheritance.Core";   Folder="Source\Core";   File="SaveSnapshotCompressionAuditModel.cs";      Topic="長期20〜30年プレイ時のScribe XMLサイズ肥大見積・重複履歴圧縮・スキーマ前方互換＆上限ガード純C#5モデル" },
    @{ Num="189"; Ns="Inheritance.World";  Folder="Source\World";  File="DiplomacyReputationMemoryModel.cs";         Topic="6国家の外交記憶（援助・条約遵守・破棄・包囲救援・交易実績）の時間減衰と長期信頼スコア算出純C#5モデル" },
    @{ Num="190"; Ns="Inheritance.World";  Folder="Source\World";  File="SixNationCoalitionVictoryModel.cs";         Topic="非脱出型グランドゴール『継承圏の星（繁栄度850+・六国協調・還元群浄化）』達成判定＆世代継承年代記生成純C#5モデル" },
    @{ Num="191"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="DelegatedMedicalTriageModel.cs";            Topic="委任拠点の傷病トリアージ・医薬品消費優先度・重症者の本拠地緊急搬送判断＆医療在庫予約整合純C#5モデル" },
    @{ Num="192"; Ns="Inheritance.Core";   Folder="Source\Core";   File="SoundAndVisualCueMappingModel.cs";          Topic="武器発射音・建築完了・条約締結・包囲警報・季節祭の全オーディオ/アイコン参照整合＆バニラフォールバック純C#5モデル" },
    @{ Num="193"; Ns="Inheritance.World";  Folder="Source\World";  File="WorldMapTerritoryBorderModel.cs";           Topic="6勢力圏の領土境界線・緩衝中立地帯・都市占領/解放時の3Dタイル再計算範囲＆整合性検証純C#5モデル" },
    @{ Num="194"; Ns="Inheritance.Core";   Folder="Source\Core";   File="ModConflictPreCheckModel.cs";               Topic="他大型MOD（HAR等）とのDefName衝突・LoadFolders順序・PatchOperation XPath安全性事前診断純C#5モデル" },
    @{ Num="195"; Ns="Inheritance.World";  Folder="Source\World";  File="LongTermEconomyInflationGuardModel.cs";     Topic="10〜30年長期プレイでのシルバー総量・特注端末/通商配当/文化依頼/交易の収支バランス＆インフレ抑制診断純C#5モデル" }
)

foreach ($m in $modelSpecs) {
    $aTag = "$($m.Num)a"
    $bTag = "$($m.Num)b"
    $modelPath = Join-Path $m.Folder $m.File
    $testDir   = "Tests\Batch$($m.Num)"
    $testFile  = Join-Path $testDir ($m.File -replace '\.cs$','Tests.cs')

    Write-Prompt $aTag @"
タスク（純粋 C# 5 モデル実装）：
新規の純粋 C# 5 モデルファイル `$modelPath`（名前空間 `$($m.Ns)`）を作成してください。
要件：
- 対象テーマ：$($m.Topic)
- RimWorld/Unity 名前空間へ依存しない完全独立の純粋 C# 5 モデルとして完結させ、既存の製品コード・RimWorld17*.cs は一切変更しないこと。
- 不変値型または厳密検証付きスナップショット、明確な入力検証（null/空/範囲外/重複/Anomaly 文字列の拒否）、System.Xml のみを使った正規化 XML シリアライズ/デシリアライズ（DTD 禁止）＆SHA-256 整合ダイジェストを実装すること。
- `Build/Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w3-verify` が 0 warnings / 0 errors で通ることを確認すること。
"@

    Write-Prompt $bTag @"
タスク（網羅単体テスト作成＆実行）：
Batch $aTag で作成された `$modelPath` に対する独立 C# 5 単体テスト `$testFile` を新規作成し、実際にコンパイル＆実行して全テスト PASS（0 failed）を確認してください。
要件：
- 正常系全パターン、境界値、異常入力拒否（null/空/範囲外/重複/Anomaly 拒否）、XML ラウンドトリップ完全一致、正常 XML を起点とした属性/要素変異＆再計算済みダイジェストの拒否、DTD 注入拒否を最低 30 アサーション以上検証すること。
- テスト実行は `C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /langversion:5 /warnaserror+` で `$modelPath` と `$testFile`（必要最小限の純粋依存のみ）を `C:\Inheritance\work\codex-sprint-20261215-wave3\test-$bTag.exe` としてビルドし、PowerShell .NET ホストで `Main` を呼び出して 0 failed を確認すること。
- `Build/Run-PureTests.ps1` および `Tests\PureTests\` フォルダは変更・ファイル配置厳禁（必ず `$testFile` すなわち `Tests\Batch$($m.Num)\` 配下のみに配置すること）。
"@
}

# Phase 3: 12 Deep Audits, Action Plans for Tier 1, Master Runner, 30Y Stress, 288-Case Fuzz & Tier-2 Review (196a..201b)
Write-Prompt "196a" @"
タスク（ローカル AI Batch 3 全 240 件の完全監査＆トップ 60 フレーズ抽出）：
`Tools\Audit-LocalDraftsBatch3_240.ps1` を新規作成・実行し、`work\local-strata-batch3-20261214\outputs`（全 240 ファイル）を読み取り専用で全件監査してください。
要件：
- 正準固有名詞準拠・簡体字出現箇所・`Anomaly` 出現箇所（「除外明記」vs「実参照」の区別）・EN/JA 両言語構成・文字数を 0〜100 点で自動採点すること。
- `work\codex-sprint-20261215-wave3\LocalDraftsBatch3_240_AuditReport.md` に全体統計・簡体字/Anomaly 要清掃リスト・即採用候補トップ 60 フレーズ抜粋を出力すること（元ファイルは一切改変禁止）。
"@

Write-Prompt "196b" @"
タスク（ローカル AI 累計 460 件横断マスター索引＆採用マップ作成）：
`Tools\Audit-AllLocalDrafts460_MasterIndex.ps1` を新規作成・実行し、Batch 1（`work\local-strata-batch-20261214\outputs` 120件）・Batch 2（`work\local-strata-batch2-20261214\outputs` 100件）・Batch 3（`work\local-strata-batch3-20261214\outputs` 240件）の累計 460 件を読み取り専用で横断索引化してください。
- カテゴリ別件数・品質上位ファイル・重複テーマ・製品 XML/UI への推奨採用先マップを `work\codex-sprint-20261215-wave3\AllLocalDrafts460_MasterIndex.md` に出力すること。
"@

Write-Prompt "197a" @"
タスク（全 C# ソース C# 5 厳格規約クリーンアップ計画書作成 — 読み取り専用）：
`Tools\Audit-CSharp5StrictHygiene.ps1` を新規作成・実行し、`Source\Core`・`Source\World`・`Source\Colony` 配下の全 `.cs` ファイルを読み取り専用で精査してください。
- 禁止構文（`??`, `?.`, `$"..."`, `nameof(`, 式形式メンバー `=>`）・`System.Xml.Linq`・空の `catch` をファイル・行番号単位で一覧化し、「既存 RimWorld17 アダプタ」「純粋モデル」に分類した Tier 1 向け修正計画書を `work\codex-sprint-20261215-wave3\CSharp5Hygiene_ActionPlan.md` に出力すること（C# ソース自体は一切改変禁止）。
"@

Write-Prompt "197b" @"
タスク（フィールド単位日本語翻訳 89.61% -> 99.5%+ 引き上げ設計書作成 — 読み取り専用）：
`Tools\Audit-FieldLocalizationGapPlan.ps1` を新規作成・実行し、Wave 2 `work\codex-sprint-20261214-wave2\DlcFieldLevelLocalization_All-4-DLC.csv` と `work\staging-mods-175036` の実 XML を読み取り専用で突合してください。
- 未翻訳と判定された全フィールド（`stages.0.*`・`tools.*.label`・`letterLabel`・`letterText`・残 `label`/`description`）について、正確な DefType・defName・XML フィールドパス・推奨日本語訳案（簡体字 0・正準名称厳守）を網羅した実装表を `work\codex-sprint-20261215-wave3\FieldLocalizationGap_ActionPlan.md` に出力すること。
"@

Write-Prompt "198a" @"
タスク（配布 ZIP 内 Anomaly 検出 70 件の精密分類監査 — 読み取り専用）：
`Tools\Audit-AnomalyGuardFalsePositives.ps1` を新規作成・実行し、`work\release-package-175037\InheritanceSphere_0.4.17-rw1.7.5037.zip` および `Source/` 内の `Anomaly` 文字列出現箇所を読み取り専用で全件分類してください。
- (A) Anomaly 除外を強制する正当な防御ガードコード、(B) ドキュメント上の「Anomaly 除外」明記、(C) 万一の意図せぬ言及/参照 の 3 区分に 100% 分類し、`work\codex-sprint-20261215-wave3\AnomalyGuardAudit_Report.md` へ出力すること。
"@

Write-Prompt "198b" @"
タスク（特化 3 異種族の代謝 -5/-4 -> -2..0 最適化設計書作成 — 読み取り専用）：
`Tools\Audit-SpecialistXenotypeRebalancePlan.ps1` を新規作成・実行し、Steam 1.7.5037 実 Biotech `GeneDefs` XML と `work\staging-mods-175036\Inheritance.Core\Defs\Inheritance_17\Xenotypes_16.xml` を読み取り専用で解析してください。
- `INH_Xeno_BioPurifier`（現在 -5 / 225%）・`INH_Xeno_FrontierExplorer`（現在 -4 / 200%）・`INH_Xeno_HorizonPathfinder`（現在 -4 / 200%）を、排他タグ衝突 0 件を維持したまま実効 `biostatMet = -2..0`（食料倍率 100%〜150%）へ収めるためのバニラ実在補償遺伝子案（根拠 XML パス・代謝値・タグ一覧付き）を `work\codex-sprint-20261215-wave3\XenotypeRebalance_ActionPlan.md` に出力すること。
"@

Write-Prompt "199a" @"
タスク（Wave 1+2+3 全スイート常設一括テストランナー作成＆実行）：
`Build\Run-Batch130To195Tests.ps1` を新規作成・実行し、`Tests\Batch130`〜`Tests\Batch195`（Wave 1 + Wave 2 + Wave 3 の全単体・統合スイート）を `csc.exe /langversion:5 /warnaserror+` で個別コンパイル＆実行し、1件でも失敗があれば必ず非ゼロ終了コードで失敗伝播する常設ランナーを構築してください。
- 結果一覧（スイート数・PASS/FAIL・所要時間・入力 SHA-256）を `work\codex-sprint-20261215-wave3\Batch130To195_Summary.md` に出力すること。既存の `Build\Run-PureTests.ps1` は変更禁止。
"@

Write-Prompt "199b" @"
タスク（30 年間 1,800 日・120 季節グランド文明存続ストレステスト作成＆実行）：
`Tests\Batch199\ThirtyYearCivilizationStressTests.cs` を新規作成し、Wave 3（Batch 172a〜195a の全 24 モデル）を横断結合した 30 年間（1,800 日・120 季節・6 文化×4 季節＝全 24 通り完全到達保証）の長期文明存続・インフレ抑制・還元群浄化・繁栄度 850+ 到達・XML ラウンドトリップ＆SHA-256 一貫性テストを実装・コンパイル・実行して 0 failed を確認してください。
"@

Write-Prompt "200a" @"
タスク（288 ケース決定論セキュリティ＆正常 XML 変異ファズテスト作成＆実行）：
`Tests\Batch200\Wave3MutatedXmlAndSecurityFuzzTests.cs` を新規作成し、Wave 3 全 24 モデルに対し 1 モデルあたり最低 12 ケース＝288 ケース以上の決定論ファズテスト（XXE/DTD 注入、正常 XML 起点の属性/子要素変異、再計算済みダイジェスト改ざん、極端境界値/負数/オーバーフロー、DLC 16 組合せ、Anomaly 文字列注入拒否）を実装・コンパイル・実行して 0 failed を確認してください。
"@

Write-Prompt "200b" @"
タスク（Steam Workshop 出荷前総合チェックリスト自動監査ツール作成＆実行）：
`Tools\Audit-SteamWorkshopLaunchChecklist175037.ps1` を新規作成・実行し、`work\release-package-175037\InheritanceSphere_0.4.17-rw1.7.5037.zip`・`work\staging-mods-175036\StagingManifest.json`・`Docs\Release\*.md` を読み取り専用で一括点検し、Steam Workshop 公開可否の客観チェック表（未完了の任意アート項目［髪型 H01..H09・還元群 7 種ビジュアル］と出荷必須要件を明確分離）を `work\codex-sprint-20261215-wave3\SteamWorkshopLaunchChecklist_Report.md` に出力してください。
"@

Write-Prompt "201a" @"
タスク（Wave 3 全成果物 一括ビルド＆回帰テスト最終検証）：
以下をすべて実際に実行し、証拠ログと合計テスト数（既存 PureTests と新規バッチを混同せず分離記載）を報告してください：
1. `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175037-codexw3-verify`（6 ターゲット 0 warnings / 0 errors）
2. `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1`（既存 23,031 件 0 failed）
3. `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-Batch130To195Tests.ps1`（全スイート 0 failed）
4. `Tests\Batch199` と `Tests\Batch200` の 2 本のストレステスト＆ファズテスト実行（0 failed）
"@

Write-Prompt "201b" @"
タスク（Wave 3 独立 Tier 2 最終検収レビュー総括）：
Batch 172a〜201a の全成果物（新規 24 純粋モデル・26 テストスイート・7 監査＆設計ツール・各レポート）を独立レビューし、`work\codex-sprint-20261215-wave3\201b-Tier2-Wave3FinalReview.md` に P0/P1/P2 指摘・Tier 1 への優先改善トップ 5・Steam Workshop 公開に向けた客観評価を簡潔にまとめてください。
"@

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt').Count
Write-Output ("GENERATED_WAVE3_PROMPTS={0} DIR={1}" -f $count, $SprintDir)
