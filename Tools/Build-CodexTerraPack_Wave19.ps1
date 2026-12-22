[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-terra-wave19'
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $SprintDir)) {
    New-Item -ItemType Directory -Path $SprintDir -Force | Out-Null
}

$commonRules = @"
【厳守事項（継承圏 Wave 19 Terra / 同時稼働ロック保護）】
- 作業ディレクトリは C:\Inheritance。
- 以下の同時稼働ロック領域には絶対に書き込まないこと（読み取り専用も必要最小限のみ）：
  - Source\ 配下、Tools\ReviewedContent\ 配下、work\staging-mods-175036\ 配下、work\native-smoke-175036\ 配下、work\release-package-175037\ 配下
  - work\codex-astra-wave16\ 配下、work\codex-astra-tier1-20261219\ 配下
  - Docs\CurrentStatus.md、Docs\ContextSummary.md、Build\Build-1.7.ps1、Tests\*Smoke\ 配下、Steam 実環境 Mods\、AppData\LocalLow\
- RimWorld 実ゲームは起動しないこと。
- 技術制約：C# 5（/langversion:5, /warnaserror）、System.Xml のみ（System.Xml.Linq 禁止、DtdProcessing.Prohibit、XmlResolver = null）、Anomaly 完全除外（文字列混入ゼロ）、正準10語（星墓・鉄樹・炉・白冠・潮環・空標・還元群・継承圏・リラ・継ぎ手・この星の家）厳守、簡体字混入ゼロ（繁体字は厳密に繁体字のみ）。
- 出力レポート末尾に、実測根拠（コマンド・終了コード・件数・SHA-256）と未検証範囲を誠実に明記すること（未実施をPASSと書かない）。
"@

function Write-Prompt([string]$tag, [string]$body) {
    $path = Join-Path $SprintDir ("prompt-$tag.txt")
    $full = $body.Trim() + "`r`n`r`n" + $commonRules.Trim() + "`r`n"
    [System.IO.File]::WriteAllText($path, $full, (New-Object System.Text.UTF8Encoding($false)))
}

# ============================================================
# Workstream A: 8 Global Community Languages Complete Closure (786a/b - 793a/b)
# ============================================================
$missingLocales = @(
    @{ Tag='786'; File='ChineseTraditional_Extended200.xml'; Lang='繁体字中国語（Traditional Chinese / zh-TW）'; Note='簡体字コードポイント（例: 继承/还原/铁树/炉 等）を一切混ぜず、厳密な繁体字（例: 繼承圈/還原群/鐵樹/星墓/爐/白冠/潮環/空標/里拉・繼承者/這個星球的家 等、ChineseTraditional_Core100.xml と完全整合する訳語）で翻訳すること。' },
    @{ Tag='787'; File='Korean_Extended200.xml'; Lang='韓国語（Korean / ko-KR）'; Note='Korean_Core100.xml の訳語・敬体/文体トーンと完全統一すること。' },
    @{ Tag='788'; File='German_Extended200.xml'; Lang='ドイツ語（German / de-DE）'; Note='German_Core100.xml の訳語・大文字小文字規約と完全統一すること。' },
    @{ Tag='789'; File='Russian_Extended200.xml'; Lang='ロシア語（Russian / ru-RU）'; Note='Russian_Core100.xml の訳語・キリル表記と完全統一すること。' },
    @{ Tag='790'; File='Italian_Extended200.xml'; Lang='イタリア語（Italian / it-IT）'; Note='Italian_Core100.xml の訳語・トーンと完全統一すること。' },
    @{ Tag='791'; File='PortugueseBrazilian_Extended200.xml'; Lang='ブラジルポルトガル語（PortugueseBrazilian / pt-BR）'; Note='PortugueseBrazilian_Core100.xml の訳語・ブラジル標準表記と完全統一すること。' }
)

foreach ($loc in $missingLocales) {
    $t = $loc.Tag
    $f = $loc.File
    $coreFile = $f -replace '_Extended200\.xml$', '_Core100.xml'
    Write-Prompt "${t}a" @"
【Batch ${t}a：$($loc.Lang) 拡張200キー XML 生成】
Wave 18 で欠落していた `Docs\CommunityKit\Locales\$f` を完成させること。

手順：
1. 基準キー一覧として `Docs\CommunityKit\Locales\Spanish_Extended200.xml`（全200要素）を System.Xml（DtdProcessing.Prohibit, XmlResolver=null）で読み取り、全200キー名とプレースホルダー（`{0}` や `{PAWN_labelShort}` 等）を厳密に抽出する。
2. 既存の `Docs\CommunityKit\Locales\$coreFile` を読み、用語・文体を確認する。また可能なら `work\codex-terra-wave15\xml-packs\` や既存英語/日本語キー定義を読み取り専用で参照し、各キーの意味を正確に把握する。
3. `Docs\CommunityKit\Locales\$f` を UTF-8（BOMなし）、ルート `<LanguageData>`、厳密に200要素で生成する。
   - $($loc.Note)
   - 重複キー 0、空値 0、英語未翻訳の放置 0、プレースホルダー一致 100%、Anomaly 関連語 0。
4. PowerShell + System.Xml で以下を自己検証し、`work\codex-terra-wave19\${t}a-report.md` に結果と SHA-256 を記録する：
   - 要素数 = 200、Spanish_Extended200.xml とのキー集合対称差 = 0、プレースホルダー差分 = 0、重複 0、空値 0。
"@

    Write-Prompt "${t}b" @"
【Batch ${t}b：$($loc.Lang) 拡張200キー 独立検証】
`Docs\CommunityKit\Locales\$f` を独立検証し、`work\codex-terra-wave19\${t}b-report.md` に判定を記録すること。

検証項目（System.Xml, DtdProcessing.Prohibit, XmlResolver=null を使用）：
1. XML 構文妥当性、ルート `<LanguageData>`、直下要素数 == 200、重複キー == 0、空/空白のみ値 == 0。
2. `Docs\CommunityKit\Locales\Spanish_Extended200.xml` とのキー集合完全一致（差分 0）および各キーの `{...}` プレースホルダー集合完全一致（差分 0）。
3. `Docs\CommunityKit\Locales\$coreFile` とのキー重複（Core100と意図せぬ衝突がないか確認・件数記録）および用語一貫性チェック。
4. Anomaly 語彙（Anomaly/Horax/Monolith/Shambler/Ghoul 等）ヒット 0 件。繁体字の場合は簡体字コードポイント検査も実施。
5. 欠陥が見つかった場合は、自分で修正せず具体的なキー名・理由を明記して FAIL と報告すること。全項目達成時のみ PASS。
"@
}

Write-Prompt '792a' @"
【Batch 792a：French_Extended200.xml 74キー未照合解消・完全品質監査】
Wave 18 の独立検証で「74キーの比較元を確認できず未達」となった `Docs\CommunityKit\Locales\French_Extended200.xml` を完全監査・修正すること。

手順：
1. `Docs\CommunityKit\Locales\French_Extended200.xml` と `Docs\CommunityKit\Locales\Spanish_Extended200.xml` の全200キーを System.Xml（DtdProcessing.Prohibit, XmlResolver=null）で比較する。
2. 200キーそれぞれの出典元（`Languages\` または `work\codex-terra-wave15\xml-packs\` 等）を読み取り専用で照合し、出典マッピング表 `work\codex-terra-wave19\792a-Extended200KeySourceMap.md` を作成する（リポジトリ内に原本が無いキーは `Spanish_Extended200.xml` / `French_Extended200.xml` の設計キーとして明記し、全200キーの対照表を完成させる）。
3. `French_Extended200.xml` のフランス語訳・プレースホルダー `{...}`・`French_Core100.xml` との用語統一・Anomaly 語彙ゼロを監査し、不備があれば修正する。
4. 修正前後（または無修正確認）の SHA-256 と200/200チェック結果を `work\codex-terra-wave19\792a-report.md` に報告する。
"@

Write-Prompt '792b' @"
【Batch 792b：French_Extended200.xml ＆ 200キー出典台帳 独立検証】
`Docs\CommunityKit\Locales\French_Extended200.xml` および `work\codex-terra-wave19\792a-Extended200KeySourceMap.md` を独立検証すること。
- System.Xml（DtdProcessing.Prohibit, XmlResolver=null）で全200要素、重複0、空値0、`Spanish_Extended200.xml` とのキー差0、プレースホルダー差0、Anomaly 0を確認。
- 結果を `work\codex-terra-wave19\792b-report.md` に記録する。
"@

Write-Prompt '793a' @"
【Batch 793a：全8コミュニティ言語 2,400キー横断自動検証スクリプト構築・実行】
`Tools\CommunityKit\Test-All8CommunityLocales.ps1` を新規作成し実行すること。

仕様：
1. 対象16ファイル：`Docs\CommunityKit\Locales\` 配下の8言語（ChineseTraditional, French, German, Italian, Korean, PortugueseBrazilian, Russian, Spanish）×（`_Core100.xml` + `_Extended200.xml`）＝計 **2,400キー**。
2. すべて `System.Xml.XmlReader`（`DtdProcessing = Prohibit`, `XmlResolver = $null`）で安全に読み込み（System.Xml.Linq 禁止）。
3. 厳格チェック項目：
   - 16ファイルすべて存在、XML妥当、ルート `<LanguageData>`。
   - Core100 各100要素・8言語間キー集合完全一致（差0）、プレースホルダー完全一致（差0）。
   - Extended200 各200要素・8言語間キー集合完全一致（差0）、プレースホルダー完全一致（差0）。
   - 重複キー 0、空値/空白のみ 0、Anomaly 禁止語 0。
   - ChineseTraditional 2ファイルに対する簡体字禁止字検査（誤検出を避けつつ典型簡体字を検出）。
   - 不一致が1件でもあれば終了コード 1、全PASSなら終了コード 0。
   - `-ReportPath` オプションで Markdown 検証表を出力可能にする。
4. スクリプトを実行し、レポートを `work\codex-terra-wave19\793a-All8LocalesReport.md` に保存し、`work\codex-terra-wave19\793a-report.md` に結果をまとめる。
"@

Write-Prompt '793b' @"
【Batch 793b：Test-All8CommunityLocales.ps1 独立検証（正常系＋異常系テスト）】
`Tools\CommunityKit\Test-All8CommunityLocales.ps1` を独立検証すること。
1. 実ディレクトリ `Docs\CommunityKit\Locales` に対して実行し、終了コードと2,400キーの結果を確認。
2. `work\codex-terra-wave19\793b-neg-test\` に一時コピーを作り、意図的に (a) 1キー欠落、(b) プレースホルダー改変、(c) DTD宣言混入 の3異常ケースを実行し、すべて確実に非ゼロ終了＋エラー検出されることを確認する（テスト後は一時フォルダ削除または保持を明記）。
3. 結果を `work\codex-terra-wave19\793b-report.md` に記録する。
"@

# ============================================================
# Workstream B: Wave 18 Debt Closure + 2 New Zero-Server Portals (794a/b - 798a/b)
# ============================================================
Write-Prompt '794a' @"
【Batch 794a：ReleaseHub リンク契約修正＆既存7ポータル横断テスト整備】
Wave 18 で `Tools\ReleaseHub\test-hub.js` が「リンク29件 vs 期待値25件」で exit 1 になっていた契約不整合を解消すること。

手順：
1. `Tools\ReleaseHub\index.html` と `Tools\ReleaseHub\test-hub.js` を精査し、29件のリンクすべてが実在する正当な成果物・ポータルへのリンクであるかを確認する。
2. 壊れたリンクがあれば修正し、`test-hub.js` のハードコード期待値（25件）を実際の意図されたリンク契約（存在確認＋重複なし＋主要ポータル必須チェック＋最小/正確なリンク契約）に更新する。
3. 既存7ポータル（`UiPreview`, `WikiSite`, `BalanceLab`, `ShowcasePage`, `ReleaseHub`, `ScenarioQuiz`, `CheatSheet`）それぞれの Node テストを実行し、全件 exit 0 であることを確認する。
4. `work\codex-terra-wave19\794a-report.md` に変更差分と全7ポータルの実行結果を記録する。
"@

Write-Prompt '794b' @"
【Batch 794b：ReleaseHub リンク契約修正 独立検証】
`Tools\ReleaseHub\index.html` と `Tools\ReleaseHub\test-hub.js` を独立検証し、`node Tools\ReleaseHub\test-hub.js` が exit 0 で通ること、全リンク先がディスク上に実在すること、壊れたリンクをテストがちゃんと検知できることを確認する。結果を `work\codex-terra-wave19\794b-report.md` に記録する。
"@

Write-Prompt '796a' @"
【Batch 796a：Wave 11 Batch 253 失敗1件（tampered XML with recalculated digest）の完全修正版モデル＆テスト】
Wave 11/18 で唯一 FAIL だった Batch 253（`SaveMigrationSchema9To10DryRunModelTests` の `tampered XML with recalculated digest`）を調査し、Wave 11 の過去ファイルは破壊せず、`work\codex-terra-wave19\pure-models\796\` に完全修正版（`SaveMigrationSchema9To10DryRunModelV2.cs` + `SaveMigrationSchema9To10DryRunModelV2Tests.cs`）を作成すること。

手順：
1. Wave 11 の Batch 253 と Wave 16 `714a`（存在すれば読み取り専用で参照）を確認し、なぜ `tampered XML with recalculated digest` が失敗したかの根本原因を特定する。
2. `work\codex-terra-wave19\pure-models\796\SaveMigrationSchema9To10DryRunModelV2.cs` と `SaveMigrationSchema9To10DryRunModelV2Tests.cs` を作成する（C# 5 `/langversion:5 /warnaserror`、System.Xml のみ、DtdProcessing.Prohibit、XmlResolver=null）。
3. 元の全テストケース＋改ざん検知・再計算ダイジェスト検証・DTD拒否・Schema 9→10 dry-run 境界テストをすべて実装し、独立した一時ビルドフォルダ `work\codex-terra-wave19\build-796\` でコンパイル＆実行して 100% PASS（exit 0）を実証する。
4. 結果を `work\codex-terra-wave19\796a-report.md` に記録する。
"@

Write-Prompt '796b' @"
【Batch 796b：Batch 796a（SaveMigrationSchema9To10DryRunModelV2）独立検証】
`work\codex-terra-wave19\pure-models\796\` のソースを独立ビルド（`/langversion:5 /warnaserror`、`work\codex-terra-wave19\build-796b\`）して実行し、System.Xml.Linq 未使用・DTD禁止・全アサーション PASS を確認する。結果を `work\codex-terra-wave19\796b-report.md` に記録する。
"@

Write-Prompt '795a' @"
【Batch 795a：全Wave統合PureTestsランナー v2（Run-AllWavesPureTestsMaster_Wave19.ps1）構築】
Wave 18 の `Tools\Run-AllWavesPureTestsMaster_Wave18.ps1` で判明した3課題：
(1) Wave 18（Batch 764-773）の10件が探索漏れで欠落していた
(2) 標準エラー付き失敗時に実行済みテストを `not run` と誤表示する制限があった
(3) Wave 19（Batch 796, 799-808）を含めた統合実行ができていない
をすべて解決した新ランナー `Tools\Run-AllWavesPureTestsMaster_Wave19.ps1` を作成すること。

仕様：
- Wave 6〜Wave 19 の全 PureTest を自動探索（Wave 18 `764`〜`773`、Wave 19 `796`, `799`〜`808` を確実に検出）。
- オプション `-UseWave19Batch253Fix`（既定 `$true`）指定時は、既知の旧 Batch 253 を `796` の V2 修正版で代替検証し、旧 Batch 253 の状態も別欄に正直に記録する（`false` 指定時は旧 Batch 253 もそのまま走らせる）。
- 各テストを独立一時フォルダで C# 5 `/langversion:5 /warnaserror` コンパイル＆実行し、stdout/stderr 混在時でも正確な `PASS` / `FAIL` / `COMPILE_FAIL` / `MISSING` ステータスを記録（`not run` 誤表示を根絶）。
- 1件でも FAIL / COMPILE_FAIL / MISSING があれば確実に exit 1、全PASSのみ exit 0。
- 試走して結果を `work\codex-terra-wave19\795a-MasterRunnerSummary.md` および `work\codex-terra-wave19\795a-report.md` に記録する。
"@

Write-Prompt '795b' @"
【Batch 795b：Run-AllWavesPureTestsMaster_Wave19.ps1 独立検証（正常系＋異常系）】
`Tools\Run-AllWavesPureTestsMaster_Wave19.ps1` を独立検証すること。
1. 既定実行（`-UseWave19Batch253Fix`）で PASS 件数・FAIL 0・MISSING 0・exit 0 を確認。
2. 独立した一時テストディレクトリに意図的な (a) コンパイル失敗、(b) stderr 出力付きアサーション失敗 を仕込んで小規模スコープで実行し、非ゼロ終了かつ `not run` 誤表示が出ないことを確認する。
3. 結果を `work\codex-terra-wave19\795b-report.md` に記録する。
"@

Write-Prompt '797a' @"
【Batch 797a：ゼロサーバーHTMLポータル『Mod互換マトリクス＆ロード順チェッカー（CompatChecker）』】
ブラウザでローカル HTML を開くだけで動作する（外部CDN・サーバー不要・完全オフライン・単一HTMLまたは同フォルダ完結）プレイヤー向けツール `Tools\CompatChecker\index.html` と Node 擬似DOM自動テスト `Tools\CompatChecker\test-compatchecker.js` を作成すること。

機能：
- JA / EN 切替ボタン（デフォルト JA）。
- 継承圏（Core / World / Colony）と主要DLC（Royalty / Ideology / Biotech / Odyssey、※Anomaly は非対象・除外仕様を明確表示）および主要MOD（Harmony, HugsLib, HAR, Combat Extended, RimHUD, Dubs Bad Hygiene, Vanilla Expanded Framework）の互換ステータス一覧（Stage 8 の実測検証結果に基づく）。
- プレイヤーが手元の `ModsConfig.xml` テキストを貼り付けると、ブラウザ内JSのみでロード順違反（Coreより前にWorld/Colony、Harmony欠落、loadAfter違反、Anomaly混入警告、重複packageId）を即時診断し、推奨並び順を提示するチェッカー機能（外部送信ゼロ、XSS対策エスケープ厳守）。
- `node Tools\CompatChecker\test-compatchecker.js` で JA/EN 切替、正常 `ModsConfig.xml`、順序違反・Anomaly混入・破損XML・XSS文字列の各診断ケースを自動テストし exit 0 を確認。
- 結果を `work\codex-terra-wave19\797a-report.md` に記録する。
"@

Write-Prompt '797b' @"
【Batch 797b：CompatChecker 独立検証】
`Tools\CompatChecker\index.html` と `Tools\CompatChecker\test-compatchecker.js` を独立監査・実行し、外部CDN参照ゼロ、XSSエスケープ、Anomaly除外表記、Nodeテスト exit 0 を確認する。結果を `work\codex-terra-wave19\797b-report.md` に記録する。
"@

Write-Prompt '798a' @"
【Batch 798a：ゼロサーバーHTMLポータル『6国年代記・継承圏アトラス（ChronicleAtlas）』】
完全オフラインで動くプレイヤー向け世界観エクスプローラー `Tools\ChronicleAtlas\index.html` と Node 擬似DOM自動テスト `Tools\ChronicleAtlas\test-atlas.js` を作成すること。

機能：
- JA / EN 切替（正準10語：`星墓・鉄樹・炉・白冠・潮環・空標・還元群・継承圏・リラ・継ぎ手・この星の家` を厳守、Anomaly 語ゼロ、簡体字ゼロ）。
- タブ切替：(1) 6国＆24都市アトラス、(2) 24季節祭事カレンダー、(3) 18継承遺物ギャラリー、(4) 還元群8ユニット図鑑＆4フェーズ警戒表、(5) 8シナリオ＋『この星の家』到達年表。
- 全文インクリメンタル検索＋国/種別フィルター＋ネタバレ隠しトグル（還元群ボス・エンディング詳細）。
- `node Tools\ChronicleAtlas\test-atlas.js` で全5タブ描画、JA/EN 切替、検索フィルタ、ネタバレトグル、正準10語存在、Anomaly語0、例外0を検証し exit 0 を確認。
- 結果を `work\codex-terra-wave19\798a-report.md` に記録する。
"@

Write-Prompt '798b' @"
【Batch 798b：ChronicleAtlas 独立検証】
`Tools\ChronicleAtlas\index.html` と `Tools\ChronicleAtlas\test-atlas.js` を独立監査・実行し、外部CDNゼロ、正準10語、Anomaly語0、Nodeテスト exit 0 を確認する。結果を `work\codex-terra-wave19\798b-report.md` に記録する。
"@

# ============================================================
# Workstream C: 10 New Pure C# 5 v0.5.0 Release-Readiness Models + Tests (799a/b - 808a/b)
# ============================================================
$pureModels = @(
    @{ Tag='799'; Name='WorkshopUploadManifestModel'; Desc='Steam Workshop About.xml・Preview.png容量(<1MB)・supportedVersions(1.7)・loadAfter・semver(0.5.0-rc1)・Anomaly除外を厳格検証する純C#5マニフェスト監査モデル。System.Xml(DtdProcessing.Prohibit, XmlResolver=null)でAbout.xmlを解析し、全違反を構造化コードで返す。' },
    @{ Tag='800'; Name='ArtDropInResolutionValidatorModel'; Desc='最終アート投入（6種族×16髪型＋還元群8体＋体格/衣装）向けに、PNGバイナリの先頭シグネチャとIHDRチャンクを純C#5で直接解析し、解像度・アスペクト比・2の冪チェック・_north/_east/_south/_west方向サフィックス欠落を検証するモデル。' },
    @{ Tag='801'; Name='LocalePlaceholderAndGlossaryGuardModel'; Desc='JA/EN＋コミュニティ8言語（計10言語）のKeyed XMLをSystem.Xml(DtdProcessing.Prohibit, XmlResolver=null)で比較し、{0}..{9}/{PAWN_labelShort}プレースホルダー一致・重複キー・空値・正準10語・簡体字禁止・Anomaly除外を一括判定するモデル。' },
    @{ Tag='802'; Name='LongRunSaveGrowthBudgetModel'; Desc='Day 1/30/60/180/360/600の各スナップショットからコンポーネント別XMLバイト肥大率・線形/指数成長回帰・上限超過（fault log > 24576, gazette > 200, diplomacy > 500等）を検出し、セーブ肥大アラートを出す純C#5統計モデル。' },
    @{ Tag='803'; Name='SteamLaunchSmokeLogClassifierModel'; Desc='RimWorld Player.log テキスト行を分類（ConfigError / NullReferenceException / MissingMethodException / XmlError / HarmlessCrashHandlerSandbox / Info）し、誤検知なしに起動スモーク合否ゲートを判定する純C#5ログ分類モデル。' },
    @{ Tag='804'; Name='ScenarioDifficultyCurveEstimatorModel'; Desc='メイン8シナリオ＋Wave 17チャレンジ6シナリオ＝計14シナリオの Day 1〜600 難易度曲線（初期資産・人数・ゼノタイプ代謝・季節祭事ムード補正・還元群脅威度）を計算し、序盤詰み/終盤緩み区間を数値化する純C#5モデル。' },
    @{ Tag='805'; Name='CrossDlcFeatureMatrixContractModel'; Desc='Royalty/Ideology/Biotech/Odyssey の全16組合せ（2^4、Anomalyは常時false強制）について、有効化されるDef群・MayRequireフォールバック・UIタブ表示・機能契約の整合性を検証する純C#5マトリクスモデル。' },
    @{ Tag='806'; Name='KeyboardAndAccessibilityUiNavModel'; Desc='全46ウィンドウ（29+17）のショートカットキー衝突検知、Escape閉鎖スタック順序、Tabフォーカス循環、1.0x/1.25x/1.5x/1.75x UIスケール時の最小クリック領域・画面収まり検証を行う純C#5 UIアクセシビリティモデル。' },
    @{ Tag='807'; Name='DeterministicReplaySeedAuditModel'; Desc='同一シード・同一ティックで継承圏報抽選・文化クエスト予約・還元群編成・キャラバン遭遇を複数回（リロード挟み含む）実行し、ビット単位・順序単位の再現性と決定論逸脱を検証する純C#5決定論監査モデル。' },
    @{ Tag='808'; Name='ReleaseNotesAndChangelogAssemblerModel'; Desc='構造化マイルストーンデータ（v0.4.18→v0.5.0 RC）から Markdown および Steam Workshop BBCode のリリースノートを JA/EN 対訳で決定論的に生成し、見出し数・項目数・Anomaly除外・リンク整合を検証する純C#5モデル。' }
)

foreach ($pm in $pureModels) {
    $t = $pm.Tag
    $n = $pm.Name
    Write-Prompt "${t}a" @"
【Batch ${t}a：純C#5 リリース品質モデル『$n』＆網羅テスト実装】
$($pm.Desc)

配置先：
- `work\codex-terra-wave19\pure-models\$t\$n.cs`
- `work\codex-terra-wave19\pure-models\$t\${n}Tests.cs`

要件：
1. RimWorld/Unity DLL への依存ゼロ（純 .NET Framework / C# 5 コンパイル、`/langversion:5 /warnaserror`、System.Xml.Linq 禁止、XML使用時は必ず `DtdProcessing.Prohibit` と `XmlResolver = null`）。
2. 正常系・境界値・異常系・改ざん/DTD拒否（XML使用時）を含む充実した自己完結テストスイート（最低50アサーション以上、失敗時は必ず非ゼロ終了コード 1 を返す `Main`）。
3. 独立一時ディレクトリ `work\codex-terra-wave19\build-$t\` で `csc.exe` ビルド＆テスト実行し、警告0・全アサーション PASS・exit 0 を実証する。
4. 結果を `work\codex-terra-wave19\${t}a-report.md` に記録する。
"@

    Write-Prompt "${t}b" @"
【Batch ${t}b：『$n』独立再ビルド＆コード監査】
`work\codex-terra-wave19\pure-models\$t\$n.cs` と `${n}Tests.cs` を独立監査・再検証すること。
1. C# 5 厳格準拠（`/langversion:5 /warnaserror`）、`System.Xml.Linq` 未使用、`DtdProcessing.Prohibit`・`XmlResolver = null`（XML処理時）、Anomaly 語彙ゼロを確認。
2. 独立ディレクトリ `work\codex-terra-wave19\build-${t}b\` で新規ビルド＆実行し、全テスト PASS・exit 0 を確認。
3. テストの抜け漏れやハードコードごまかしが無いかチェックし、結果を `work\codex-terra-wave19\${t}b-report.md` に記録する。
"@
}

# ============================================================
# Workstream D: v0.5.0 RC Docs, Modder API, Trailer & Art Final Runbook (809a/b - 813a/b)
# ============================================================
$docTasks = @(
    @{ Tag='809'; Out='Docs\PlayerGuide\13_ChallengeScenariosAndEndgameGuide_JA_EN.md'; Desc='メイン8シナリオ＋Wave 17 チャレンジ6シナリオの攻略ガイド＆『この星の家（Home On This World）』到達ルート解説（JA/EN併記）。既存の Stage 5 レポート（work\stage5-scenarios-1219\EightScenariosReport.md）と Wave 17 チャレンジXMLを読み取り専用で参照し、正確な条件・戦略・注意点をまとめる。' },
    @{ Tag='810'; Out='Docs\PlayerGuide\14_PerformanceAndModCompatibilityFAQ_JA_EN.md'; Desc='Stage 8（work\stage8-compat-1219\ModCompatVerificationReport.md）と Stage 9（work\stage9-perf-1219\LongRunPerformanceReport.md）の実測結果に基づく『パフォーマンス最適化＆他MOD互換・ロード順FAQ』（JA/EN併記）。HAR/CE/RimHUD/Dubs/VEFの推奨順、1,883 TPS実測値、トラブル時のPlayer.log確認手順を明快に整理。' },
    @{ Tag='811'; Out='Docs\CommunityKit\ModderExtensionAPI_v050.md'; Desc='他MOD作者が継承圏向けアドオン/サブMODを作るための拡張ポイントリファレンス（JA/EN見出し併記）。Source\ 配下を読み取り専用で調査し、Core/World/Colony の3DLL境界、Def命名規約、Keyed翻訳キー規約、XML Patch（MayRequire）の安全な書き方、SaveHeader schema v9 互換ルールを正確にまとめる。' },
    @{ Tag='812'; Out='Docs\Release\v050_TrailerAndScreenshotShotList_JA_EN.md'; Desc='Steam Workshop 公開用 12枚スクリーンショット撮影リスト＆90秒トレーラー絵コンテ台本（JA/EN併記）。6国・29UI・24季節祭事・18継承遺物・還元群4フェーズボス・『この星の家』到達シーンの魅力を伝える構成にし、Anomaly 要素は一切含めないこと。' },
    @{ Tag='813'; Out='Docs\Release\ArtFinalPhaseRunbook_v050.md'; Desc='全システム完了後の最終工程『アート実装フェーズ』のための完全実行ランブック。Tools\ArtPipeline\ 配下（Build-SixSpeciesHairPack.ps1, Build-ReductionSwarmArtPack.ps1, Verify-ArtDropInReady.ps1）および work\codex-terra-wave12\527a-BodyApparelFitMeasurements.md 等を読み取り専用で参照し、6種族×16髪型・還元群8体・168枚PNG体格フィット修正・投入検証・Vulkan実機目視確認までの迷わないチェックリストを1本化する。' }
)

foreach ($dt in $docTasks) {
    $t = $dt.Tag
    $o = $dt.Out
    Write-Prompt "${t}a" @"
【Batch ${t}a：v0.5.0 ドキュメント作成『$o』】
$($dt.Desc)
- 出力先：`C:\Inheritance\$o`
- 正準10語を厳守し、Anomaly 語彙ゼロ・簡体字ゼロ・実測根拠の捏造ゼロ。
- 作成後、行数・見出し構成・禁止語チェック・SHA-256 を `work\codex-terra-wave19\${t}a-report.md` に記録する。
"@

    Write-Prompt "${t}b" @"
【Batch ${t}b：ドキュメント『$o』独立査読】
`C:\Inheritance\$o` を独立査読し、根拠ファイルとの整合性・正準10語・Anomaly語彙ゼロ・簡体字ゼロ・リンク切れゼロ・誇張や未実測の断定がないかを検証する。結果を `work\codex-terra-wave19\${t}b-report.md` に記録する。
"@
}

# ============================================================
# Workstream E: Sequential Final Master Verification & Wave 19 Gate (814a/b, 815a/b)
# ============================================================
Write-Prompt '814a' @"
【Batch 814a：Wave 19 全成果物・全Wave統合テスト・8言語2,400キー・9ポータル一括検証】
以下をすべて実際に実行し、統合レポート `work\codex-terra-wave19\814a-Wave19MasterTestSummary.md` および `work\codex-terra-wave19\814a-report.md` に実測結果を記録すること：
1. `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\CommunityKit\Test-All8CommunityLocales.ps1 -ReportPath C:\Inheritance\work\codex-terra-wave19\814a-LocalesCheck.md`（全8言語×300＝2,400キー）
2. `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Run-AllWavesPureTestsMaster_Wave19.ps1`（Wave 6〜19 全PureTests）
3. 全9ゼロサーバーHTMLポータルの Node 自動テスト：
   - `Tools\UiPreview` / `Tools\WikiSite` / `Tools\BalanceLab` / `Tools\ShowcasePage` / `Tools\ReleaseHub` / `Tools\ScenarioQuiz` / `Tools\CheatSheet` / `Tools\CompatChecker` / `Tools\ChronicleAtlas` の各 `test-*.js`
4. 1件でも FAIL があれば隠さず明記すること。
"@

Write-Prompt '814b' @"
【Batch 814b：814a 横断検証結果の独立監査】
`work\codex-terra-wave19\814a-Wave19MasterTestSummary.md` の各項目について、対象ファイルと終了コード・件数の整合性を独立再確認し、未検証範囲（実ブラウザ描画・RimWorld実機起動・最終アート等）を明示した監査レポートを `work\codex-terra-wave19\814b-report.md` に記録する。
"@

Write-Prompt '815a' @"
【Batch 815a：ReleaseHub v0.5.0 更新（全9ポータル統合）＆ Wave 19 成果物 SHA-256 台帳作成】
1. `Tools\ReleaseHub\index.html` に新設の `CompatChecker`（`../CompatChecker/index.html`）および `ChronicleAtlas`（`../ChronicleAtlas/index.html`）と、Wave 19 の新ドキュメント群へのリンクを追加する。
2. `Tools\ReleaseHub\test-hub.js` のリンク契約も新構成に完全一致させ、`node Tools\ReleaseHub\test-hub.js` が exit 0 で PASS することを実証する。
3. Wave 19 で新規作成・更新した全成果物（`Docs\CommunityKit\Locales\*_Extended200.xml`、`Tools\CommunityKit\Test-All8CommunityLocales.ps1`、`Tools\Run-AllWavesPureTestsMaster_Wave19.ps1`、`Tools\CompatChecker\*`、`Tools\ChronicleAtlas\*`、`Tools\ReleaseHub\*`、`Docs\PlayerGuide\13_*`・`14_*`、`Docs\CommunityKit\ModderExtensionAPI_v050.md`、`Docs\Release\v050_*`・`ArtFinalPhaseRunbook_v050.md`、`work\codex-terra-wave19\pure-models\*`）の SHA-256 台帳 `work\codex-terra-wave19\815a-Wave19Sha256Ledger.md` を作成し、`work\codex-terra-wave19\815a-report.md` にまとめる。
"@

Write-Prompt '815b' @"
【Batch 815b：Wave 19 Terra 最終総括ゲートレポート】
Batch 786a〜815a の全成果を誠実に集約し、`work\codex-terra-wave19\815b-Wave19FinalSummary.md` および `work\codex-terra-wave19\815b-report.md` を作成すること。
- 8コミュニティ言語 2,400/2,400キー結果
- 全Wave PureTests（Wave 6〜19＋Batch 253 V2修正版）結果
- 全9 HTMLポータル Node テスト結果（ReleaseHub含む）
- 新規ドキュメント5本査読結果
- 未検証範囲（実ブラウザ確認・RimWorld実機・最終アート・Tier 1最終検収）の明記
"@

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt' -File).Count
Write-Host "Generated $count prompt files in $SprintDir"
if ($count -ne 60) {
    throw "Expected 60 prompt files, got $count"
}
