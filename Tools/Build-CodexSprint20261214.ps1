[CmdletBinding()]
param(
    [string]$SprintDir = "C:\Inheritance\work\codex-sprint-20261214"
)

$ErrorActionPreference = "Stop"
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
New-Item -ItemType Directory -Force -Path $SprintDir | Out-Null

$commonRules = @"
【厳守制約（C:\Inheritance / RimWorld 1.7.5037 rev1386）】
- C# 5 厳守（/langversion:5）。文字列補間($""), ?., ??, nameof, 式形式メンバー(=>) は使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。
- Anomaly DLC は完全除外（参照・言及禁止）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準名称を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere)。
- 既存の RimWorld17*.cs・Mods/・Build/Build-1.7.ps1・Tests/*Smoke/ は変更禁止（Antigravity Tier 1 作業との競合防止）。
- 作業完了後は必ず以下でコンパイル確認し、結果を簡潔に報告すること：
  powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-verify
"@

function Write-Prompt([string]$tag, [string]$body) {
    $path = Join-Path $SprintDir ("prompt-$tag.txt")
    $full = "=== Inheritance Sphere Codex CLI Batch $tag ===`n`n$body`n`n$commonRules`n"
    [IO.File]::WriteAllText($path, $full, $utf8NoBom)
}

# Phase 1: 12 independent pure C# 5 model pairs (130a..141b = 24 batches)
$modelSpecs = @(
    @{ Num="130"; Ns="Inheritance.World";  Folder="Source\World";  File="CitySpecialtyMarketModel.cs";           Topic="24都市（6文化×Tier 1..4）の名産品・季節/友好度/包囲状態による価格変動＆在庫生成の決定論的純C#5モデル＋System.Xml 厳密コーデック＋SHA-256 ダイジェスト" },
    @{ Num="131"; Ns="Inheritance.World";  Folder="Source\World";  File="LiraSeasonalChronicleModel.cs";         Topic="ストーリーテラー《リラ・継ぎ手》の4季節×6文化の季節祭イベント＆年次年代記マイルストーン（年×季節の重複防止・日英テキスト・XML永続化）純C#5モデル" },
    @{ Num="132"; Ns="Inheritance.Core";   Folder="Source\Core";   File="CultureBackstoryAndNamingModel.cs";     Topic="6文化×3職能（職人・外交官・衛兵）の36種バックストーリー＆男女/姓の人名カタログ・スキル補正検証・日英整合チェック純C#5モデル" },
    @{ Num="133"; Ns="Inheritance.World";  Folder="Source\World";  File="CulturalQuestEconomyModel.cs";          Topic="全12文化依頼（同時最大3件・納品要求物資・報酬シルバー/特別品・友好度収支・裁定無限利益防止不変条件・XML永続化）純C#5モデル" },
    @{ Num="134"; Ns="Inheritance.World";  Folder="Source\World";  File="CooperativeTechExchangeGraphModel.cs";  Topic="6大協働技術交流協定（2文化ペア友好度条件・シルバー代替費・研究解禁DAG・試作品支給・重複締結防止・XML永続化）純C#5モデル" },
    @{ Num="135"; Ns="Inheritance.World";  Folder="Source\World";  File="CitySiegeLiberationPlanModel.cs";       Topic="24都市の還元群包囲警報・3救援作戦（スチール空輸/救援資金/難民保護）・3D安全度レベル遷移・人口保存検証純C#5モデル" },
    @{ Num="136"; Ns="Inheritance.World";  Folder="Source\World";  File="FourDlcLiveHubContractModel.cs";        Topic="4 DLC統合ハブ（Royalty 18爵位＆勅許・Biotech 300遺伝子ゼノパック・Ideology 合同儀礼・Odyssey 軌道スキャン）の16通りDLC組合せ縮退安全性＆Anomaly拒否純C#5モデル" },
    @{ Num="137"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="DelegatedSpecialtyLogisticsModel.cs";   Topic="委任拠点の5専門（農業/採掘/鍛造/交易/医薬）産出テーブル・3日クールダウン・実食料発送冪等性・長期収支バランス純C#5モデル" },
    @{ Num="138"; Ns="Inheritance.World";  Folder="Source\World";  File="TenDiplomacyEventMatrixModel.cs";       Topic="原本10大外交イベント（D01..D10）×3択＝30分岐の友好度変動・報酬・未読上限2件ガード・セーブ復元不変条件純C#5モデル" },
    @{ Num="139"; Ns="Inheritance.World";  Folder="Source\World";  File="TerritoryBiomeClusteringModel.cs";      Topic="6勢力圏のバイオーム/標高/沿岸/河川スコアリング・首都離隔距離・中立境界帯・4段階安全度分類の決定論純C#5モデル" },
    @{ Num="140"; Ns="Inheritance.World";  Folder="Source\World";  File="ReductionSwarmSevenUnitModel.cs";       Topic="還元群7ユニット（滑走体・摂取体・膜盾体・圧射体・凝殻体・運搬体・大還元床）の脅威度別編成・耐性・戦術役割・将来アート接続用仕様純C#5モデル" },
    @{ Num="141"; Ns="Inheritance.Core";   Folder="Source\Core";   File="ReleasePackageIntegrityModel.cs";       Topic="Steam Workshop出荷パッケージ（3 MOD・LoadFolders DLCゲート・Preview.png・日英翻訳・SHA-256マニフェスト・Anomaly 0件）の厳密監査純C#5モデル" }
)

foreach ($m in $modelSpecs) {
    $aTag = "$($m.Num)a"
    $bTag = "$($m.Num)b"
    $modelPath = Join-Path $m.Folder $m.File
    $testDir   = "Tests\Batch$($m.Num)"
    $testFile  = Join-Path $testDir ($m.File -replace '\.cs$','Tests.cs')

    Write-Prompt $aTag @"
タスク（実装）：
新規の純粋 C# 5 モデルファイル `$modelPath`（名前空間 `$($m.Ns)`）を新規作成してください。
要件：
- 対象テーマ：$($m.Topic)
- 既存の製品コード・RimWorld17*.cs は一切変更しないこと（純粋 C# 5 独立モデルとして完結させ、RimWorld/Unity 名前空間へ依存しないこと）。
- 不変値型/スナップショット、明確な入力検証（null/範囲外/重複/Anomaly 文字列の拒否）、System.Xml のみを使った正規化 XML シリアライズ/デシリアライズ＆SHA-256 整合チェックを実装すること。
- `Build/Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-verify` が 0 warnings / 0 errors で通ることを確認すること。
"@

    Write-Prompt $bTag @"
タスク（網羅単体テスト）：
Batch $aTag で作成された `$modelPath` に対する独立 C# 5 単体テスト `$testFile` を新規作成し、実際にコンパイル＆実行して全テスト PASS を確認してください。
要件：
- 正常系全パターン、境界値、異常入力拒否（null/空/範囲外/重複/Anomaly 拒否）、XML ラウンドトリップ完全一致、XML 改ざん・DTD 注入の拒否を最低 25 アサーション以上検証すること。
- テスト実行は `C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /langversion:5` で `$modelPath` と `$testFile`（必要最小限の純粋依存のみ）を `C:\Inheritance\work\codex-sprint-20261214\test-$bTag.exe` としてビルド・実行し、0 failed を確認すること。
- `Build/Run-PureTests.ps1` は並列競合防止のため変更しないこと（Batch 145a でまとめて検証する）。
"@
}

# Phase 2: Independent audit scripts, integration stress tests & Tier-2 review (142a..145b = 8 batches)
Write-Prompt "142a" @"
タスク（ローカル AI 220 件草案の自動監査ツール作成）：
`Tools\Audit-LocalDrafts220.ps1` を新規作成・実行し、`work\local-strata-batch-20261214\outputs`（120件）と `work\local-strata-batch2-20261214\outputs`（100件）を自動監査してください。
要件：
- 正準固有名詞の準拠チェック、簡体字・Anomaly 混入件数、文字数・構造（EN/JA 両方揃っているか）を自動採点し、`work\codex-sprint-20261214\LocalDrafts220_AuditReport.md` に採用候補ランキング＆要修正一覧を出力すること。
- ローカル草案ファイル自体は一切改変しないこと（読み取り専用監査）。
"@

Write-Prompt "142b" @"
タスク（RimWorld17 アダプタ静的品質・Scribe 衝突・0-DLC 安全監査ツール作成）：
`Tools\Audit-RimWorld17Adapters.ps1` を新規作成・実行し、`Source\**\RimWorld17*.cs` 全ファイルを読み取り専用で静的監査してください。
要件：
- Scribe キー重複・未プレフィックスキー検出、C# 6+ 構文混入検出、System.Xml.Linq 検出、ModsConfig ガード無しの DLC 参照検出、Anomaly 漏洩検出を行い、`work\codex-sprint-20261214\RimWorld17Adapters_AuditReport.md` を出力すること。
"@

Write-Prompt "143a" @"
タスク（60 アイテム・24 建築・300 遺伝子バランス統計監査ツール作成）：
`Tools\Audit-GameBalance175037.ps1` を新規作成・実行し、`work\staging-mods-175036` 配下の全 ThingDef・GeneDef・XenotypeDef・TraderKindDef を統計監査してください。
要件：
- 6 文化間の建築耐久/コスト/電力バランス、武器/衣服のコスト対性能比、300 遺伝子の biostatMet 分布＆トレードオフ有無、16 異種族の代謝バランスを集計し、外れ値があれば `work\codex-sprint-20261214\GameBalance175037_AuditReport.md` へ報告すること（ステージングファイルは変更禁止）。
"@

Write-Prompt "143b" @"
タスク（日英翻訳・DefInjected 参照整合監査ツール作成）：
`Tools\Audit-LocalizationParity175037.ps1` を新規作成・実行し、`work\staging-mods-175036` 配下の全 Defs と全 Languages/Japanese・English（Compat/* 配下含む）の整合性を自動監査してください。
要件：
- 定義済み全 INH_* Def に対する日本語 DefInjected カバレッジ率、存在しない defName を指す孤立 DefInjected キー検出、簡体字/文字化け検出を行い、`work\codex-sprint-20261214\LocalizationParity175037_AuditReport.md` を出力すること。
"@

Write-Prompt "144a" @"
タスク（10 年間 600 日横断統合ストレステスト）：
`Tests\Batch144\TenYearCampaignIntegrationTests.cs` を新規作成し、Batch 130a〜141a で追加された新規純粋モデル群を横断結合して 10 年間（600 日）の六国家キャンペーン・季節祭・10 大外交・12 依頼・都市包囲＆解放・委任拠点物流・4 DLC ハブの長期整合性＆XML ラウンドトリップを検証・実行（0 failed）してください。
"@

Write-Prompt "144b" @"
タスク（境界値・改ざん・DLC 16 組合せファズテスト）：
`Tests\Batch144\EdgeCaseFuzzSuiteTests.cs` を新規作成し、Batch 130a〜141a の全モデルに対して決定論的シードによる境界値・XML 改ざん・DLC 16 組合せ・Anomaly 文字列注入拒否のファズテスト（100 ケース以上）を実装・実行（0 failed）してください。
"@

Write-Prompt "145a" @"
タスク（新規 12 モデル＆テスト一括ビルド＆既存 PureTests 影響ゼロ検証）：
1. `Build/Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175037-codex145-verify`（6 ターゲット 0 warnings / 0 errors）
2. `Build/Run-PureTests.ps1`（既存 23,031 件 0 failed）
3. `Tests/Batch130..144` の全単体・統合・ファズテスト一括実行（0 failed）
を実行し、証拠ログと合計テスト数を報告してください。
"@

Write-Prompt "145b" @"
タスク（Tier 2 独立最終レビュー総括）：
Batch 130a〜145a の全成果物（新規 12 モデル・14 テストスイート・4 監査ツール・4 監査レポート）を独立レビューし、残存する P0/P1/P2 指摘と次フェーズの推奨改善を `work\codex-sprint-20261214\145b-Tier2-FinalReview.md` にまとめてください。
"@

Write-Host "CODEX_SPRINT_20261214_BUILT total=32 dir=$SprintDir"
