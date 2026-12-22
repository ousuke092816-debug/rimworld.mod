[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-terra-wave12'
)

$ErrorActionPreference = 'Stop'
foreach ($d in @($SprintDir, 'C:\Inheritance\Tools\WikiSite', 'C:\Inheritance\Tools\ArtPipeline')) {
    if (-not (Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null }
}

function Write-PromptFile([string]$tag, [string]$body) {
    Set-Content -LiteralPath (Join-Path $SprintDir ("prompt-$tag.txt")) -Value $body -Encoding UTF8
}

function Get-TerraRules([string]$tag) {
    return @"
【厳守制約（C:\Inheritance / gpt-6.1-terra high / 並列セーフ・Stage 5〜9 & ローカル AI 同時稼働中）】
- C# 5 厳守（/langversion:5・/warnaserror+）。文字列補間(`$""`), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（文書・Wiki・ガイドには一切記載禁止。コード上の拒否テストのみ許可）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準 10 用語を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。簡体字中国語は 1 文字も使用禁止。
- 【同時稼働ロック（絶対触らないこと）】：
  以下の領域は別プロセス（Stage 5〜9 `gpt-6.3-astra` およびローカル AI）が稼働中のため変更・作成禁止：
  - Source\Core\* / Source\World\* / Source\Colony\*（読み取り専用！）
  - Tools\ReviewedContent\ / Tools\Stage-Mod175036.ps1 / Tools\Enrich-StagedContent175037.ps1 / Tools\Build-ReleasePackage175037.ps1 / Tools\UiPreview\
  - Docs\CurrentStatus.md / Docs\ContextSummary.md / Docs\Release\
  - Mods\ / Build\Build-1.7.ps1 / Build\Run-PureTests.ps1 / Tests\PureTests\ / Tests\*Smoke\
  - work\staging-mods-175036\ / work\native-smoke-175036\ / work\release-package-175037\ / work\local-strata-batch*
- RimWorld.exe の起動は行わないこと（PowerShell / Node / 静的解析 / 独立純粋 C# 検証のみで完結させること）。
- 「Tier 1 判断待ち」で先送りせず、必ず成果物の生成・実行・検証まで完遂すること。
"@
}

$pairs = @(
    # PART 1: Interactive Browser Player Wiki & Encyclopedia Portal (Tools\WikiSite\)
    @{
        Id=519; Title='ブラウザ攻略 Wiki データモジュール(1/5)：8 シナリオ＆導入データ生成'
        TaskA='`Docs\PlayerGuide\01_EightScenariosStarterGuide_*.md` および `work\staging-mods-175036\`（読み取り専用）を照合し、8 シナリオ全件の日英データ（人数・初期ゼノタイプ・特徴・序盤指針）を `Tools\WikiSite\data-scenarios.js`（グローバル `window.WIKI_SCENARIOS` 定義）として生成してください（簡体字 0・Anomaly 0）。'
        TaskB='`Tools\WikiSite\data-scenarios.js` を Node でロード検証する `Tools\WikiSite\test-519.js` を作成・実行し、8/8 シナリオ完備・JA/EN 完備・簡体字 0・Anomaly 0 を確認して `work\codex-terra-wave12\519b-Verification.md` に出力。'
    },
    @{
        Id=520; Title='ブラウザ攻略 Wiki データモジュール(2/5)：6 文化・16 ゼノタイプ(-2..0)・遺伝子データ生成'
        TaskA='`Docs\PlayerGuide\02_SixCulturesAndDiplomacyGuide_*.md` および `work\staging-mods-175036\Metabolism.md`（読み取り専用）を照合し、6 文化・16 ゼノタイプ（正確な代謝 -2..0 数値付）・代表遺伝子・外交相性データを `Tools\WikiSite\data-cultures.js`（`window.WIKI_CULTURES`）として生成してください。'
        TaskB='`Tools\WikiSite\data-cultures.js` を Node で検証する `Tools\WikiSite\test-520.js` を作成・実行し、6 文化・16 ゼノタイプ全件 `-2..0` 一致・簡体字 0・Anomaly 0 を確認して `work\codex-terra-wave12\520b-Verification.md` に出力。'
    },
    @{
        Id=521; Title='ブラウザ攻略 Wiki データモジュール(3/5)：24 都市・ランドマーク・交易ルートデータ生成'
        TaskA='`Docs\PlayerGuide\03_TwentyFourCitiesAndTradeAtlas_*.md` および `Tools\ReviewedContent\`（読み取り専用）を照合し、全 24 都市の固有ランドマーク・所属文化・ティア・特産品・季節交易データを `Tools\WikiSite\data-cities.js`（`window.WIKI_CITIES`）として生成してください。'
        TaskB='`Tools\WikiSite\data-cities.js` を Node で検証する `Tools\WikiSite\test-521.js` を作成・実行し、24/24 都市完備・重複 ID 0・簡体字 0・Anomaly 0 を確認して `work\codex-terra-wave12\521b-Verification.md` に出力。'
    },
    @{
        Id=522; Title='ブラウザ攻略 Wiki データモジュール(4/5)：装備・建築・18 家宝・還元群 8 ユニットデータ生成'
        TaskA='`Docs\PlayerGuide\05_ReductionSwarmCountermeasures_*.md` および `Tools\ReviewedContent\`（読み取り専用）を照合し、6 文化装備・24 機能建築・18 名工家宝・還元群 8 ユニット＆中枢ボス 4 フェーズ戦術データを `Tools\WikiSite\data-gear-swarm.js`（`window.WIKI_GEAR_SWARM`）として生成してください。'
        TaskB='`Tools\WikiSite\data-gear-swarm.js` を Node で検証する `Tools\WikiSite\test-522.js` を作成・実行し、8 ユニット・18 家宝・24 建築完備・簡体字 0・Anomaly 0 を確認して `work\codex-terra-wave12\522b-Verification.md` に出力。'
    },
    @{
        Id=523; Title='ブラウザ攻略 Wiki データモジュール(5/5)：委任拠点・4-DLC・FAQ データ生成'
        TaskA='`Docs\PlayerGuide\04_DelegatedColoniesAndCaravans_*.md` と `06_FourDlcAndTroubleshootingFaq_*.md`（読み取り専用）を照合し、5 専門委任拠点・危機 3 択・4-DLC 比較表・トラブルシューティング FAQ データを `Tools\WikiSite\data-colony-dlc.js`（`window.WIKI_COLONY_DLC`）として生成してください（Anomaly 記載 0 厳守）。'
        TaskB='`Tools\WikiSite\data-colony-dlc.js` を Node で検証する `Tools\WikiSite\test-523.js` を作成・実行し、4-DLC 全件・FAQ・簡体字 0・Anomaly 0 を確認して `work\codex-terra-wave12\523b-Verification.md` に出力。'
    },
    @{
        Id=524; Title='サーバー不要ブラウザ攻略ポータル本体（Tools\WikiSite\index.html）構築'
        TaskA='`data-scenarios.js` / `data-cultures.js` / `data-cities.js` / `data-gear-swarm.js` / `data-colony-dlc.js` を読み込み、ローカル HTML として直接開くだけで検索・フィルタ・JA/EN 即時切替・8 シナリオ比較・24 都市アトラス・還元群 4 フェーズ早見表が美しく動く `Tools\WikiSite\index.html` を構築してください。'
        TaskB='`Tools\WikiSite\index.html` と全 5 データファイルを Node 擬似 DOM で全タブ・検索・JA/EN 切替まで検証する `Tools\WikiSite\test-wiki-portal.js` を作成・実行し、例外 0・全セクション描画 OK・簡体字 0・Anomaly 0 を `work\codex-terra-wave12\524b-Verification.md` に出力。'
    },

    # PART 2: Art Drop-In Automation & Pixel Measurement Pipeline (Ready for Final Art Sprint!)
    @{
        Id=525; Title='最終アート用自動ツール(1/6)：6 種族アニメ髪型 16 種（#10）2x2 自動スライス＆正規化スクリプト'
        TaskA='`Docs\ArtDirection\ChatGPT_SixSpeciesHairstyles_16Styles_12Sheets_2x2.md`（読み取り専用）に完全準拠し、生成した 2x2 シート PNG を自動 4 分割・余白透過トリム・256x256 中央下寄せ正規化・`_north/_south/_east` 命名＆`HairDef` XML 出力まで行う `Tools\ArtPipeline\Build-SixSpeciesHairPack.ps1` を作成してください（.NET System.Drawing 使用、既存 Mods/ へは既定で出力せず `-OutputDir` 指定制）。'
        TaskB='合成 2x2 テスト PNG を一時生成して `Tools\ArtPipeline\Build-SixSpeciesHairPack.ps1` を実実行する `Tools\ArtPipeline\Test-SixSpeciesHairPack.ps1` を作成・実行し、4 分割出力サイズ 256x256・透過保持・XML パース PASS を確認して `work\codex-terra-wave12\525b-Verification.md` に出力。'
    },
    @{
        Id=526; Title='最終アート用自動ツール(2/6)：還元群 8 ユニット（#5）2x2 自動スライス＆方向スプライト正規化スクリプト'
        TaskA='`Docs\ArtDirection\ChatGPT_ReductionSwarm_8Units_4Sheets_2x2.md`（読み取り専用）に完全準拠し、還元群 8 ユニット（滑走体〜大還元床 3x3）の 2x2 シート＆北向き単体画像を自動切出し・透過正規化・`_north/_south/_east` 出力する `Tools\ArtPipeline\Build-ReductionSwarmArtPack.ps1` を作成してください（`-OutputDir` 指定制）。'
        TaskB='合成 2x2 テスト PNG で `Tools\ArtPipeline\Build-ReductionSwarmArtPack.ps1` を実実行する `Tools\ArtPipeline\Test-ReductionSwarmArtPack.ps1` を作成・実行し、出力ファイル数・解像度・透過保持 PASS を確認して `work\codex-terra-wave12\526b-Verification.md` に出力。'
    },
    @{
        Id=527; Title='最終アート用実測分析(3/6)：既存頭・胴体・服 PNG の実ピクセル境界ボックス計測＆胴体/服フィット補正表'
        TaskA='`Art\Processed\` および `work\staging-mods-175036\` 配下の全カスタム頭・胴体・服 PNG（読み取り専用）を `.NET System.Drawing.Bitmap` で実ピクセル走査する `Tools\ArtPipeline\Audit-BodyApparelFitAndScale.ps1` を作成・実行し、各 PNG の不透明領域バウンディングボックス（幅・高さ・占有率・重心位置）を全件計測し、「胴体が大きすぎる・服と胴体のズレ」を数値で特定する推奨 `drawSize`／縮小率補正表を `work\codex-terra-wave12\527a-BodyApparelFitMeasurements.md` に出力してください。'
        TaskB='`Tools\ArtPipeline\Audit-BodyApparelFitAndScale.ps1` のセルフテスト `Tools\ArtPipeline\Test-BodyApparelFitAndScale.ps1` を作成・実行し、合成の過大胴体 PNG と適正サイズ PNG の計測・分類精度を検証して `work\codex-terra-wave12\527b-Verification.md` に出力。'
    },
    @{
        Id=528; Title='最終アート用自動品質ゲート(4/6)：全 PNG 解像度・透過フリンジ・欠番自動検査器'
        TaskA='指定ディレクトリ配下の全 PNG について、解像度・32bpp ARGB 透過・エッジ孤立ゴミピクセル（alpha 1〜15 の滲み）・方向サフィックス組（`_south/_north/_east`）を自動検査する `Tools\ArtPipeline\Test-AllModPngTextures.ps1` を作成し、`Art\Processed\` への実行結果を `work\codex-terra-wave12\528a-PngQualityGateReport.md` に出力してください。'
        TaskB='正常 PNG とエッジ滲み/非透過/欠番の合成 PNG で `Tools\ArtPipeline\Test-AllModPngTextures.ps1` を検証し、`work\codex-terra-wave12\528b-Verification.md` に出力。'
    },
    @{
        Id=529; Title='最終アート＆公開用(5/6)：Steam Workshop プレビュー＆スクリーンショット撮影チェックリスト＆ギャラリー構成案'
        TaskA='Steam Workshop 公開に必要なサムネイル（640x360 / 16:9）・スクリーンショット 12 枚撮影リスト（29 画面 UI・6 種族・24 都市マップ・還元群・季節祭典・《この星の家》）・日英キャプション案を `work\codex-terra-wave12\529a-WorkshopVisualShowcasePlan.md` に作成してください（簡体字 0・Anomaly 0）。'
        TaskB='`529a-WorkshopVisualShowcasePlan.md` の正準 10 用語・簡体字 0・Anomaly 0・実在画面名一致を検査する検証を実行し、`work\codex-terra-wave12\529b-Verification.md` に出力。'
    },
    @{
        Id=530; Title='最終アート統合ゲート(6/6)：アート一括ドロップイン検証ハーネス作成'
        TaskA='Batch 525〜528 のアート処理＆品質ゲートを 1 コマンドで検証できる `Tools\ArtPipeline\Verify-ArtDropInReady.ps1` を作成・実行し、最終アート投入時の手順書兼レポートを `work\codex-terra-wave12\530a-ArtDropInPlaybook.md` に出力してください。'
        TaskB='`Tools\ArtPipeline\Verify-ArtDropInReady.ps1` のセルフテストを実行し、`work\codex-terra-wave12\530b-Verification.md` に出力。'
    },

    # PART 3: Direct Pre-Analysis Inputs for Stage 7 / 8 / 9 (gpt-6.3-astra high)
    @{
        Id=531; Title='Stage 7 事前分析：全 29 画面 UI 矩形レイアウト＆1.0x/1.25x/1.5x 文字はみ出し静的監査'
        TaskA='`Source\Core`・`Source\World`・`Source\Colony` 配下の全 26 UI コントローラ＆両ダッシュボード（読み取り専用）を静的解析する `Tools\Audit-All29UiLayoutOverflow_Wave12.ps1` を作成・実行し、各 Window の `InitialSize`・ボタン `Rect` 重なり候補・1280x720 × UI スケール 1.25x/1.5x 時の見切れリスク・長文 JA/EN ラベル溢れ候補を優先度付きで `work\codex-terra-wave12\531a-All29UiLayoutOverflowAudit.md` に出力してください。'
        TaskB='`Tools\Audit-All29UiLayoutOverflow_Wave12.ps1` のセルフテストを実行し、合成のボタン重なり＆幅超過 Rect を 100% 検出することを証明し `work\codex-terra-wave12\531b-Verification.md` に出力。'
    },
    @{
        Id=532; Title='Stage 8 事前分析：主要人気 MOD（HAR/CE/HugsLib/RimHUD/Dubs/VE）互換設計書＆パッチ雛形'
        TaskA='`Source\`・`Mods\`・`Tools\ReviewedContent\`（読み取り専用）の全 Harmony パッチ・`ThingDef`・`PawnKindDef`・`XenotypeDef`・`WorldObjectDef` を解析し、HAR / Combat Extended / HugsLib / RimHUD / Dubs Bad Hygiene / Vanilla Expanded との潜在競合点と安全な `MayRequire` 互換パッチ設計書＆雛形 XML を `work\codex-terra-wave12\532a-MajorModCompatBlueprint.md` および `work\codex-terra-wave12\532a-CompatPatchTemplates.xml` に出力してください。'
        TaskB='`532a-CompatPatchTemplates.xml` の System.Xml パース・MayRequire 保護・Anomaly 0・簡体字 0 を検証し `work\codex-terra-wave12\532b-Verification.md` に出力。'
    },
    @{
        Id=533; Title='全装備・建築・18 家宝・ゼノタイプ総合バランス比較マトリクス（対バニラ 1.7 基準）'
        TaskA='`work\staging-mods-175036\` および `Tools\ReviewedContent\`（読み取り専用）の全武器・防具・機能建築 24 種・名工家宝 18 種・ゼノタイプ 16 種の数値（DPS・貫通・防御・コスト・工数・市場価値・代謝）を抽出する `Tools\Audit-FullBalanceMatrix_Wave12.ps1` を作成・実行し、バニラ RimWorld 1.7 基準値との比較表＆外れ値リストを `work\codex-terra-wave12\533a-FullBalanceMatrixReport.md` に出力してください。'
        TaskB='`Tools\Audit-FullBalanceMatrix_Wave12.ps1` のセルフテストを実行し、合成の極端な外れ値（DPS 過剰・代謝超過）を 100% 検出することを証明し `work\codex-terra-wave12\533b-Verification.md` に出力。'
    },
    @{
        Id=534; Title='Steam Workshop v0.5.0 RC 公開コピー完全キット（JA/EN BBCode・変更履歴・ロード順・FAQ）'
        TaskA='最新実装（全 29 画面 UI・6 文化・8 シナリオ・24 都市・還元群 8 ユニット＆ボス 4 フェーズ・300 件厳選伝承・18 家宝・24 季節祭典・全 7 DLC シナリオ PASS・Steam 1.7.5041 対応）に 100% 一致する Steam Workshop 公開文案一式（JA/EN）を `work\codex-terra-wave12\534a-SteamWorkshop_v050RC_JA.md` および `534a-SteamWorkshop_v050RC_EN.md` に作成してください（簡体字 0・Anomaly 記載 0 厳守）。'
        TaskB='`534a-SteamWorkshop_v050RC_{JA,EN}.md` の BBCode 閉じタグ整合・正準 10 用語・簡体字 0・Anomaly 0 を自動検証し、`work\codex-terra-wave12\534b-Verification.md` に出力。'
    },
    @{
        Id=535; Title='SaveHeader Schema v9 全 61+ コンポーネント Scribe キー完全台帳＆後方互換契約書'
        TaskA='`Source\Core`・`Source\World`・`Source\Colony` 全ファイル（読み取り専用）の `Scribe_*` 呼出を全数抽出する `Tools\Audit-CompleteScribeRegistry_Wave12.ps1` を作成・実行し、コンポーネント別 Scribe キー完全台帳・衝突 0 確認・デフォルト値有無一覧を `work\codex-terra-wave12\535a-CompleteScribeRegistry.md` に出力してください。'
        TaskB='`Tools\Audit-CompleteScribeRegistry_Wave12.ps1` のセルフテストを実行し、合成のキー衝突を 100% 検出することを証明し `work\codex-terra-wave12\535b-Verification.md` に出力。'
    },

    # PART 4: Security / Global Hygiene / Wave 12 Master Verifier
    @{
        Id=536; Title='XML セキュリティ＆耐性監査（XXE / DTD / 制御文字 / 巨大ペイロード / 不正 UTF-8）'
        TaskA='`Source\` 全ファイルの XML 読込箇所および `Tools\ReviewedContent\` 全 XML（読み取り専用）を検査する `Tools\Audit-XmlSecurityHardening_Wave12.ps1` を作成・実行し、DTD 禁止・XmlResolver null・System.Xml.Linq 0・制御文字/BOM 汚染 0 を全数検証して `work\codex-terra-wave12\536a-XmlSecurityHardeningReport.md` に出力してください。'
        TaskB='`Tools\Audit-XmlSecurityHardening_Wave12.ps1` のセルフテストを実行し、合成の DTD 許可設定・XmlLinq・不正制御文字を 100% 検出することを証明し `work\codex-terra-wave12\536b-Verification.md` に出力。'
    },
    @{
        Id=537; Title='全 450+ C# ソース C# 5 厳格準拠＆デッドコード／重複型棚卸しレポート'
        TaskA='`Source\Core`・`Source\World`・`Source\Colony` 全 C# ファイル（読み取り専用）を解析する `Tools\Audit-GlobalCodebaseInventory_Wave12.ps1` を作成・実行し、レイヤー別ファイル数・クラス数・partial 正当分類・C# 5 禁止構文 0 確認・未使用候補一覧を `work\codex-terra-wave12\537a-GlobalCodebaseInventory.md` に出力してください。'
        TaskB='`Tools\Audit-GlobalCodebaseInventory_Wave12.ps1` のセルフテストを実行し、`work\codex-terra-wave12\537b-Verification.md` に出力。'
    },
    @{
        Id=538; Title='Wave 12 全 19 検証一括マスターランナー実行＆総括レポート'
        TaskA='Batch 519b〜537b の全検証スクリプト＆Node テストを一括実行・集計する `Tools\Run-Wave12AllVerifiers.ps1` を作成・実行し、全件 PASS/FAIL 結果を `work\codex-terra-wave12\538a-Wave12MasterSummary.md` に出力してください。'
        TaskB='Wave 12 全 40 バッチの成果物一覧・Stage 7/8/9 への引き継ぎインプット要約・最終アート準備完了状態を `work\codex-terra-wave12\538b-Wave12FinalSummary.md` に簡潔に総括してください。'
    }
)

foreach ($p in $pairs) {
    $id = $p.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $rulesA = Get-TerraRules $tagA; $rulesB = Get-TerraRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Codex Terra Wave 12 Batch $tagA ===

タスク（$($p.Title)）：
$($p.TaskA)

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Codex Terra Wave 12 Batch $tagB ===

タスク（$($p.Title) 検証）：
$($p.TaskB)

$rulesB
"@
}

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt').Count
Write-Host "WAVE12_TERRA_PROMPTS_READY count=$count dir=$SprintDir"
