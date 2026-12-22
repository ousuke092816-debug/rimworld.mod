[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-terra-wave14'
)

$ErrorActionPreference = 'Stop'
foreach ($d in @(
    $SprintDir,
    'C:\Inheritance\Tools\BalanceLab',
    'C:\Inheritance\Tools\ShowcasePage',
    'C:\Inheritance\Docs\CommunityKit'
)) {
    if (-not (Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null }
}

function Write-PromptFile([string]$tag, [string]$body) {
    Set-Content -LiteralPath (Join-Path $SprintDir ("prompt-$tag.txt")) -Value $body -Encoding UTF8
}

function Get-TerraRules([string]$tag) {
    return @"
【厳守制約（C:\Inheritance / gpt-6.1-terra high / Wave 14 並列セーフ・Stage 6〜9 & Wave 13 同時稼働中）】
- C# 5 厳守（/langversion:5・/warnaserror+）。文字列補間(`$""`), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（文書・Wiki・ガイドへ記載禁止。コード上の拒否検証のみ許可）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準 10 用語を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。簡体字中国語は 1 文字も使用禁止。
- 【同時稼働ロック（絶対触らないこと）】：
  裏で Stage 6〜9（実機検証）・Wave 13（Astra メガパック）が稼働中のため、以下は変更・作成禁止：
  - 既存の Source\*\RimWorld17*.cs および既存 pure model（645a〜654a の新規 1 ファイル作成のみ許可）
  - Tools\ReviewedContent\ / Tools\Stage-Mod175036.ps1 / Tools\Enrich-StagedContent175037.ps1 / Tools\Build-ReleasePackage175037.ps1 / Tools\UiPreview\
  - Docs\CurrentStatus.md / Docs\ContextSummary.md / Docs\Release\ / Docs\PlayerGuide\ / Docs\DesignDeep\
  - Mods\ / Build\Build-1.7.ps1 / Build\Run-PureTests.ps1 / Tests\PureTests\ / Tests\*Smoke\
  - work\staging-mods-175036\ / work\native-smoke-175036\ / work\release-package-175037\ / work\local-strata-batch* / work\codex-astra-mega-wave13\
- RimWorld.exe の起動は行わないこと。必ず成果物の実生成・実実行・PASS 確認まで完遂すること。
"@
}

# ==============================================================================
# PART 1 (641..644): Finish Wave 12 Wiki Portal, ArtPipeline Gaps & Interactive Balance Lab
# ==============================================================================
$part1 = @(
    @{
        Id=641; Title='Wave 12 完遂(1/4)：サーバー不要ブラウザ攻略ポータル Tools\WikiSite\index.html 本実装'
        TaskA='`Tools\WikiSite\data-scenarios.js`・`data-cultures.js`・`data-cities.js`・`data-gear-swarm.js`・`data-colony-dlc.js` の実データ構造を原本確認した上で、ローカル HTML として開くだけで全 5 タブ（8シナリオ／6文化＆16ゼノタイプ／24都市アトラス／装備＆還元群8ユニット／委任＆4-DLC FAQ）・全文検索・文化フィルタ・JA/EN 即時切替が滑らかに動作する `Tools\WikiSite\index.html` を完全実装してください（ダーク RimWorld 風デザイン・簡体字 0・Anomaly 0）。'
        TaskB='`Tools\WikiSite\index.html` と全 5 データファイルを Node 擬似 DOM で実ロード・全タブ切替・検索・JA/EN 切替まで検証する `Tools\WikiSite\test-wiki-portal.js` を作成・実行し、例外 0・全タブ描画 PASS を `work\codex-terra-wave14\641b-Verification.md` に出力。'
    },
    @{
        Id=642; Title='Wave 12 完遂(2/4)：WikiSite 全 5 データ検証スクリプト修復＆5/5 PASS 達成'
        TaskA='`Tools\WikiSite\test-519.js`〜`test-523.js`（未存在分も含む）と `data-*.js` を検査し、`521b` で起きた誤検出や未完了テストをすべて修正・補完して、5/5 すべて Node 実行 exit 0 で PASS する状態に仕上げ、`work\codex-terra-wave14\642a-WikiDataAll5PassReport.md` に出力してください。'
        TaskB='全 5 テストを一括実行して 5/5 PASS、さらに意図的な簡体字/Anomaly 混入の負例テストで確実に FAIL することを検証し `work\codex-terra-wave14\642b-Verification.md` に出力。'
    },
    @{
        Id=643; Title='Wave 12 完遂(3/4)：ArtPipeline 不透明 PNG 検出修復＆統合検証ハーネス Verify-ArtDropInReady.ps1 完成'
        TaskA='`Tools\ArtPipeline\Test-AllModPngTextures.ps1` の不透明画像（24bpp RGB または alpha=255 全面埋め）検出漏れを修正し、さらに `Build-SixSpeciesHairPack.ps1`・`Build-ReductionSwarmArtPack.ps1`・`Audit-BodyApparelFitAndScale.ps1`・`Test-AllModPngTextures.ps1` を 1 コマンドで全検証する `Tools\ArtPipeline\Verify-ArtDropInReady.ps1` を作成・実実行して `work\codex-terra-wave14\643a-ArtPipelineGreenReport.md` に出力してください。'
        TaskB='`Verify-ArtDropInReady.ps1` の正常系＋合成不透明 PNG 異常系セルフテストを実行し、全件 PASS を `work\codex-terra-wave14\643b-Verification.md` に出力。'
    },
    @{
        Id=644; Title='ブラウザ・インタラクティブバランス＆戦闘計算ラボ Tools\BalanceLab\index.html 構築'
        TaskA='`work\staging-mods-175036\Metabolism.md`・`work\codex-terra-wave12\533a-FullBalanceMatrixReport.md`（存在時）・`Tools\WikiSite\data-*.js`（読み取り専用）を参照し、16 ゼノタイプ代謝（-2..0）比較・6 文化装備＆18 家宝スペック比較・還元群 8 ユニット＆ボス 4 フェーズ試算・委任拠点 Tier 1〜3 効率計算をブラウザ上で即座に試せるゼロサーバー HTML アプリ `Tools\BalanceLab\index.html` を作成してください（JA/EN 切替・簡体字 0・Anomaly 0）。'
        TaskB='`Tools\BalanceLab\index.html` を Node 擬似 DOM で検証する `Tools\BalanceLab\test-balancelab.js` を作成・実行し、全計算ビュー描画 OK・例外 0・簡体字 0・Anomaly 0 を `work\codex-terra-wave14\644b-Verification.md` に出力。'
    }
)

foreach ($p in $part1) {
    $id = $p.Id; $tagA = "${id}a"; $tagB = "${id}b"
    Write-PromptFile $tagA ("=== Inheritance Sphere Codex Terra Wave 14 Batch $tagA ===`n`nタスク（$($p.Title)）：`n$($p.TaskA)`n`n" + (Get-TerraRules $tagA))
    Write-PromptFile $tagB ("=== Inheritance Sphere Codex Terra Wave 14 Batch $tagB ===`n`nタスク（$($p.Title) 検証）：`n$($p.TaskB)`n`n" + (Get-TerraRules $tagB))
}

# ==============================================================================
# PART 2 (645..654): 10 Brand-New Pure C# 5 Endgame / QOL / Ecosystem Models + 10 Unit Tests
# ==============================================================================
$models = @(
    @{ Id=645; Layer='Core';   Ns='Inheritance.Core';   Class='ModLoadOrderAndDependencyResolverModel';     Theme='RimWorld 1.7 + 4 DLC + HAR/HugsLib/CE/RimHUD + Inheritance 3-Mod のロード順 DAG 解決＆循環/Anomaly 拒否モデル' },
    @{ Id=646; Layer='Core';   Ns='Inheritance.Core';   Class='DynamicTooltipFormattingAndOverflowModel';   Theme='UI スケール 1.0x〜1.75x における日本語全角/英語半角の折返し幅・クリップ安全計算モデル' },
    @{ Id=647; Layer='Core';   Ns='Inheritance.Core';   Class='PerformanceTickBudgetGovernorModel';         Theme='61+ コンポーネントの適応ティック間引き・予算配分・TPS 60 維持ガバナーモデル' },
    @{ Id=648; Layer='World';  Ns='Inheritance.World';  Class='WorldMapCaravanWeatherHazardModel';          Theme='6 バイオーム×季節災害（吹雪/熱波/嵐）のキャラバン速度・食料腐敗・避難迂回計算モデル' },
    @{ Id=649; Layer='World';  Ns='Inheritance.World';  Class='SixCultureCulturalHeritageMuseumModel';      Theme='60 文化特産＋18 家宝＋24 都市ランドマーク収集の博物館威信ティア＆観光誘致モデル' },
    @{ Id=650; Layer='World';  Ns='Inheritance.World';  Class='MultiGenerationDynastySuccessionModel';      Theme='創設者引退・後継者指名・師弟継承ボーナス・追悼碑刻印の世代交代王朝モデル' },
    @{ Id=651; Layer='Colony'; Ns='Inheritance.Colony'; Class='DelegatedSiteEmergencyAirBridgeModel';       Theme='輸送ポッド／Odyssey シャトルによる多段緊急医療空輸＆退避キャパ計画モデル' },
    @{ Id=652; Layer='Colony'; Ns='Inheritance.Colony'; Class='ColonySeasonalPowerAndHeatingGridModel';     Theme='寒波/熱波時の電力・暖房不足予測＆6 文化建築断熱シナジーモデル' },
    @{ Id=653; Layer='Colony'; Ns='Inheritance.Colony'; Class='CulturalCuisineAndBanquetBuffModel';         Theme='6 文化名物料理・食材代替・腐敗耐性・祭典宴会ムードティア計算モデル' },
    @{ Id=654; Layer='World';  Ns='Inheritance.World';  Class='EndgameGreatReductionBedRaidPlannerModel';   Theme='大還元床（3x3 メガ構造体）最終攻略の補給基地・六国援軍・白化膜抑制タイマー計画モデル' }
)

foreach ($m in $models) {
    $id = $m.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $modelPath = "Source\$($m.Layer)\$($m.Class).cs"
    $testFile = "Tests\Batch$id\$($m.Class)Tests.cs"
    $rulesA = Get-TerraRules $tagA; $rulesB = Get-TerraRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Codex Terra Wave 14 Batch $tagA ===

タスク（単体純粋 C# 5 モデル本実装）：
新規ファイル ``$modelPath``（名前空間 ``$($m.Ns)``）を完全実装してください（既存ファイルは一切変更しないこと）。
要件：
- 対象テーマ：$($m.Theme)
- RimWorld / Unity 名前空間に依存しない完全独立の純粋 C# 5 モデルとして完結させること。
- 不変スナップショット、厳密入力検証（null/空/範囲外/重複/対象外 DLC 文字列の拒否）、System.Xml のみを使った正規化 XML ラウンドトリップ（DTD 禁止・XmlResolver null）＆SHA-256 整合ダイジェストを実装すること。
- 完了後、必ず以下コマンドで単体厳格コンパイル（0 warnings / 0 errors）を確認して報告すること：
  C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /target:library /langversion:5 /warnaserror+ /r:System.Xml.dll /out:C:\Inheritance\work\codex-terra-wave14\model-$tagA.dll C:\Inheritance\$modelPath

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Codex Terra Wave 14 Batch $tagB ===

タスク（単体網羅テスト作成＆実実行）：
Batch $tagA で作成された ``$modelPath`` に対する独立 C# 5 単体テスト ``$testFile`` を作成し、コンパイル＆実実行して 0 failed を確認してください。
要件：
- 正常系全パターン、境界値、異常入力拒否、対象外 DLC 拒否、XML ラウンドトリップ完全一致、改ざん/再計算ダイジェスト拒否、DTD 注入拒否を最低 40 アサーション以上検証すること。
- 実行コマンド：
  C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /target:exe /langversion:5 /warnaserror+ /r:System.Xml.dll /out:C:\Inheritance\work\codex-terra-wave14\test-$tagB.exe C:\Inheritance\$modelPath C:\Inheritance\$testFile
  C:\Inheritance\work\codex-terra-wave14\test-$tagB.exe

$rulesB
"@
}

# ==============================================================================
# PART 3 (655..662): Community Modding / Translation Kits, Showcase Page & CLI Diagnostic Tools
# ==============================================================================
$part3 = @(
    @{
        Id=655; Title='サードパーティ拡張＆モッダー向け API ガイド（JA/EN）作成'
        TaskA='現行コードの拡張ポイント（Def 命名規約 `INH_*`・6 文化追加・カスタム都市ランドマーク・カスタム継承圏報・カスタム名工家宝）を実ソースと照合し、`Docs\CommunityKit\ModdingAndAddonApiGuide_JA.md` および `ModdingAndAddonApiGuide_EN.md` を作成してください（簡体字 0・Anomaly 0）。'
        TaskB='上記 2 ファイルの正準用語・実在クラス/Def 名照合・簡体字 0・Anomaly 0 を自動検証し `work\codex-terra-wave14\655b-Verification.md` に出力。'
    },
    @{
        Id=656; Title='コミュニティ多言語翻訳スターターキット＆正準用語集マスター CSV 作成'
        TaskA='`Tools\ReviewedContent\`・`work\staging-mods-175036\`（読み取り専用）の全正準名称・UI 用語・プレースホルダ規約を整理し、`Docs\CommunityKit\TranslationGlossary_Master.csv`・`Docs\CommunityKit\TranslatorStarterGuide_{JA,EN}.md`・翻訳検証ツール `Tools\Test-CommunityTranslationPack.ps1` を作成してください。'
        TaskB='`Tools\Test-CommunityTranslationPack.ps1` を実実行し、CSV 整合＋合成の正常/異常翻訳ファイル検出 PASS を `work\codex-terra-wave14\656b-Verification.md` に出力。'
    },
    @{
        Id=657; Title='Steam Workshop アップロード直前プリフライト検査スクリプト作成'
        TaskA='Steam Workshop 公開前の必須項目（Preview.png サイズ<=1MB/16:9、`About.xml` packageId/supportedVersions 1.7、BBCode 閉じタグ、SHA256SUMS 照合、対象外 DLC 語 0、簡体字 0）を 1 コマンドで検査する `Tools\Preflight-SteamWorkshopUpload_Wave14.ps1` を作成・実実行し、`work\codex-terra-wave14\657a-WorkshopPreflightReport.md` に出力してください。'
        TaskB='`Preflight-SteamWorkshopUpload_Wave14.ps1` の合成異常系セルフテストを実行し、`work\codex-terra-wave14\657b-Verification.md` に出力。'
    },
    @{
        Id=658; Title='プレイヤー向け不具合報告診断バンドル収集ツール＆案内書（JA/EN）作成'
        TaskA='プレイヤーが不具合報告時に安全に診断 ZIP（Player.log・ModsConfig.xml・継承圏セーブヘッダ抜粋、個人情報パス匿名化）を作成できる `Tools\Collect-PlayerBugReportBundle.ps1` と案内書 `Docs\CommunityKit\BugReportGuide_{JA,EN}.md` を作成してください。'
        TaskB='一時ダミーフォルダに対して `Collect-PlayerBugReportBundle.ps1` を実実行し、ZIP 生成＆ユーザー名パス匿名化 PASS を `work\codex-terra-wave14\658b-Verification.md` に出力。'
    },
    @{
        Id=659; Title='継承圏 六文化ロアバイブル正典リファレンス（JA/EN）作成'
        TaskA='`Docs\PlayerGuide\`・`Tools\ReviewedContent\`（読み取り専用）と 100% 整合する世界観正典まとめ `Docs\CommunityKit\SixCultureLoreBible_JA.md` および `SixCultureLoreBible_EN.md`（6 文化の歴史・建築美学・24 都市・8 シナリオ・リラ・還元群・《この星の家》）を作成してください（簡体字 0・Anomaly 0）。'
        TaskB='上記 2 ファイルの正準 10 用語網羅・簡体字 0・Anomaly 0・JA/EN 章構成一致を自動検証し `work\codex-terra-wave14\659b-Verification.md` に出力。'
    },
    @{
        Id=660; Title='ビジュアル MOD 紹介ランディングページ Tools\ShowcasePage\index.html 構築'
        TaskA='Steam Workshop や配布案内からそのまま開ける、洗練された 1 ページ紹介サイト `Tools\ShowcasePage\index.html`（JA/EN 即時切替・6 文化カード・全 29 UI 機能ハイライト・4-DLC 対応表・導入ステップ、外部 CDN 依存ゼロ・簡体字 0・Anomaly 0）を構築してください。'
        TaskB='`Tools\ShowcasePage\index.html` を Node 擬似 DOM で検査する `Tools\ShowcasePage\test-showcase.js` を作成・実行し、JA/EN 切替・例外 0・簡体字 0・Anomaly 0 を `work\codex-terra-wave14\660b-Verification.md` に出力。'
    },
    @{
        Id=661; Title='読み取り専用セーブ診断 CLI ツール Tools\Inspect-InheritanceSaveRws.ps1 作成'
        TaskA='任意の `.rws` セーブファイルを `System.Xml`（DTD 禁止・XmlResolver null・完全読み取り専用）で解析し、Schema バージョン・全 61+ 継承圏コンポーネントの有無・24 都市数・条約数・異常キー有無を見やすく表示する `Tools\Inspect-InheritanceSaveRws.ps1` を作成し、既存の `work\stage2-legacy-save-1219\` または `work\native-smoke-175036\` 配下の `.rws`（読み取り専用）で実実行して `work\codex-terra-wave14\661a-SaveInspectorSampleReport.md` に出力してください。'
        TaskB='`Inspect-InheritanceSaveRws.ps1` の合成正常 `.rws`＋DTD 注入拒否セルフテストを実行し、`work\codex-terra-wave14\661b-Verification.md` に出力。'
    },
    @{
        Id=662; Title='全 924 Def 依存関係グラフ解析ツール Tools\Inspect-ModDefGraph.ps1 作成'
        TaskA='`work\staging-mods-175036\`（読み取り専用）の全 XML Def を `System.Xml`（DTD 禁止）で走査し、`ParentName` 継承木・`ThingDef`/`XenotypeDef`/`IncidentDef`/`FactionDef`/`ResearchProjectDef` 間の参照グラフと Mermaid 図を `work\codex-terra-wave14\662a-ModDefDependencyGraph.md` に出力する `Tools\Inspect-ModDefGraph.ps1` を作成・実行してください。'
        TaskB='`Inspect-ModDefGraph.ps1` の合成 XML（正常継承＋欠損親検出）セルフテストを実行し、`work\codex-terra-wave14\662b-Verification.md` に出力。'
    }
)

foreach ($p in $part3) {
    $id = $p.Id; $tagA = "${id}a"; $tagB = "${id}b"
    Write-PromptFile $tagA ("=== Inheritance Sphere Codex Terra Wave 14 Batch $tagA ===`n`nタスク（$($p.Title)）：`n$($p.TaskA)`n`n" + (Get-TerraRules $tagA))
    Write-PromptFile $tagB ("=== Inheritance Sphere Codex Terra Wave 14 Batch $tagB ===`n`nタスク（$($p.Title) 検証）：`n$($p.TaskB)`n`n" + (Get-TerraRules $tagB))
}

# ==============================================================================
# PART 4 (663..665): Sequential Tail (6 batches -> Total 50 batches: 641a..665b)
# ==============================================================================
$tail = @(
    @{ Tag='663a'; Title='Wave 14 新規 10 単体テスト一括マスターランナー実行（10/10 PASS）'; Body='`Tests\Batch645`〜`Tests\Batch654` の全 10 テストを `/langversion:5 /warnaserror+` で個別ビルド・実行・集計する `Tools\Run-Wave14AllPureTests.ps1` を作成・実行し、10/10 PASS と総アサーション数を `work\codex-terra-wave14\663a-Wave14PureTestsSummary.md` に出力してください。' },
    @{ Tag='663b'; Title='Wave 14 単体テストランナー異常系セルフテスト'; Body='`Tools\Run-Wave14AllPureTests.ps1` が意図的 FAIL テストを 100% 検出して非ゼロ終了することを検証し `work\codex-terra-wave14\663b-Verification.md` に出力してください。' },
    @{ Tag='664a'; Title='Wave 14 全ツール＆HTML ポータル一括検証実行'; Body='`Tools\WikiSite\test-wiki-portal.js`・`Tools\BalanceLab\test-balancelab.js`・`Tools\ShowcasePage\test-showcase.js`・`Tools\ArtPipeline\Verify-ArtDropInReady.ps1`・`Preflight-SteamWorkshopUpload_Wave14.ps1`・`Inspect-InheritanceSaveRws.ps1`・`Inspect-ModDefGraph.ps1` を一括実行し、全件結果を `work\codex-terra-wave14\664a-Wave14ToolsMasterSummary.md` に出力してください。' },
    @{ Tag='664b'; Title='Wave 14 ツール一括検証レポートの根拠照合'; Body='`664a-Wave14ToolsMasterSummary.md` の全出力ファイル実在・PASS/FAIL 根拠を照合し `work\codex-terra-wave14\664b-Verification.md` に出力してください。' },
    @{ Tag='665a'; Title='Wave 14 全 50 バッチ成果物 SHA-256 台帳作成'; Body='Wave 14 で作成・更新した全 50 バッチ分の新規ファイル一覧と SHA-256 台帳を `work\codex-terra-wave14\665a-Wave14AssetIndex.md` に出力してください。' },
    @{ Tag='665b'; Title='Wave 14 最終総括レポート作成'; Body='Wave 14 全 50 バッチの完了率・PASS 実績・ブラウザ 3 大ポータル（UiPreview / WikiSite / BalanceLab / ShowcasePage）・最終アート自動化パイプラインの完了状況を `work\codex-terra-wave14\665b-Wave14FinalSummary.md` に簡潔に総括してください。' }
)

foreach ($t in $tail) {
    Write-PromptFile $t.Tag ("=== Inheritance Sphere Codex Terra Wave 14 Batch $($t.Tag) ===`n`nタスク（$($t.Title)）：`n$($t.Body)`n`n" + (Get-TerraRules $t.Tag))
}

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt').Count
Write-Host "WAVE14_TERRA_PROMPTS_READY count=$count dir=$SprintDir"
