[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-terra-wave22'
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $SprintDir)) {
    New-Item -ItemType Directory -Path $SprintDir -Force | Out-Null
}

$commonRules = @'
【厳守事項（継承圏 Wave 22 Terra / 100%グリーン閉鎖＆全12ポータル完成パック）】
- 作業ディレクトリは C:\Inheritance。
- 以下の同時稼働ロック領域には絶対に書き込まないこと：
  - Source\ 配下、Tools\ReviewedContent\ 配下、work\staging-mods-175036\ 配下、work\native-smoke-175036\ 配下、work\release-package-175037\ 配下
  - work\codex-astra-wave16\ 配下、work\codex-astra-wave20\ 配下、work\codex-astra-tier1-20261219\ 配下、work\stage10a2-challenges-1219\ 配下
  - Docs\CurrentStatus.md、Docs\ContextSummary.md、Build\Build-1.7.ps1、Tests\*Smoke\ 配下、Steam 実環境 Mods\、AppData\LocalLow\
- RimWorld 実ゲームは起動しないこと。
- 技術制約：C# 5（/langversion:5, /warnaserror）、System.Xml のみ（System.Xml.Linq 禁止、DtdProcessing.Prohibit、XmlResolver = null）、非対象DLCの固有名詞ゼロ、正準10用語（星墓・鉄樹・炉・白冠・潮環・空標・還元群・継承圏・リラ・継ぎ手・この星の家）厳守、簡体字ゼロ。
- 必須出力ファイルは必ずディスクへ実保存し、Test-Path・実測コマンド・終了コード・SHA-256 をレポート末尾に記録すること。
'@

function Write-Prompt([string]$tag, [string]$body) {
    $path = Join-Path $SprintDir ("prompt-$tag.txt")
    $full = $body.Trim() + "`r`n`r`n" + $commonRules.Trim() + "`r`n"
    [System.IO.File]::WriteAllText($path, $full, (New-Object System.Text.UTF8Encoding($false)))
}

# ============================================================
# Track A (856a/b - 859a/b): Final 3 Missing Extended200 XMLs -> 16/16 XMLs, 2,400/2,400 Keys 100% PASS!
# ============================================================
$lastThree = @(
    @{ Tag='856'; File='German_Extended200.xml'; Core='German_Core100.xml'; Lang='ドイツ語 (de-DE)' },
    @{ Tag='857'; File='Korean_Extended200.xml'; Core='Korean_Core100.xml'; Lang='韓国語 (ko-KR)' },
    @{ Tag='858'; File='PortugueseBrazilian_Extended200.xml'; Core='PortugueseBrazilian_Core100.xml'; Lang='ブラジルポルトガル語 (pt-BR)' }
)

foreach ($loc in $lastThree) {
    $t = $loc.Tag
    $bA = @'
【Batch __T__a：__LANG__ 拡張200キー XML 確実生成（Docs\CommunityKit\Locales\__FILE__）】
残り3言語の1つ `C:\Inheritance\Docs\CommunityKit\Locales\__FILE__` を確実にディスクへ作成すること。
手順：
1. `C:\Inheritance\Docs\CommunityKit\Locales\Spanish_Extended200.xml` を System.Xml（DtdProcessing.Prohibit, XmlResolver=null）で読み、全200キー名と `{...}` プレースホルダーを抽出する。
2. `C:\Inheritance\Docs\CommunityKit\Locales\__CORE__` の用語・トーンに完全統一して全200要素を __LANG__ へ翻訳し、UTF-8（BOMなし）で `C:\Inheritance\Docs\CommunityKit\Locales\__FILE__` に書き出す。
3. 書き出し後、PowerShell + System.Xml で「ファイル実在・ルート `<LanguageData>`・要素数=200・重複0・空値0・Spanish_Extended200とのキー差0・プレースホルダー差0・非対象DLC語0」を必ず検証し、SHA-256と検証結果を `work\codex-terra-wave22\__T__a-report.md` に記録すること。
'@.Replace('__T__', $t).Replace('__LANG__', $loc.Lang).Replace('__FILE__', $loc.File).Replace('__CORE__', $loc.Core)
    Write-Prompt "${t}a" $bA

    $bB = @'
【Batch __T__b：__LANG__ 拡張200キー XML 独立検証】
`C:\Inheritance\Docs\CommunityKit\Locales\__FILE__` の実在・200要素・重複0・空値0・Spanish_Extended200とのキー/プレースホルダー差0・非対象DLC語0を System.Xml（DtdProcessing.Prohibit, XmlResolver=null）で独立検証し、`work\codex-terra-wave22\__T__b-report.md` に SHA-256 と判定を記録する。
'@.Replace('__T__', $t).Replace('__LANG__', $loc.Lang).Replace('__FILE__', $loc.File)
    Write-Prompt "${t}b" $bB
}

Write-Prompt '859a' @'
【Batch 859a：全8言語×300＝2,400キー完全達成ゲート（16/16 XML PASS）】
`powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\CommunityKit\Test-All8CommunityLocales.ps1 -ReportPath C:\Inheritance\work\codex-terra-wave22\859a-All8Locales2400Report.md` を実行し、**16/16 XML・2,400/2,400キー・終了コード 0** を達成・実証すること（もし軽微なプレースホルダー差があれば即修正して再実行し exit 0 にする）。結果を `work\codex-terra-wave22\859a-report.md` に記録する。
'@

Write-Prompt '859b' @'
【Batch 859b：全8言語 2,400キー完全達成 独立再検証】
`Test-All8CommunityLocales.ps1` を独立再実行し、16/16 XML・2,400/2,400キー・exit 0 および全16ファイルの SHA-256 を `work\codex-terra-wave22\859b-report.md` に記録する。
'@

# ============================================================
# Track B (860a/b - 861a/b): Missing Model 851 + Unified Wave 6..22 Master PureTests Runner (100% GREEN)
# ============================================================
Write-Prompt '860a' @'
【Batch 860a：Wave 21 未作成モデル『PortalIntegrityManifestModel』＆網羅テスト実装】
配置先：
- `work\codex-terra-wave21\pure-models\851\PortalIntegrityManifestModel.cs`
- `work\codex-terra-wave21\pure-models\851\PortalIntegrityManifestModelTests.cs`
内容：全オフラインHTMLポータル群の相対リンク解決・外部CDN(`http://`/`https://` の script/link 参照)ゼロ・未閉鎖タグ・XSS危険パターン検出・マニフェスト整合を検証する純C#5モデル＆網羅テスト（`/langversion:5 /warnaserror`、System.Xml.Linq禁止、最低60アサーション、失敗時 exit 1）。
独立ビルドフォルダ `work\codex-terra-wave22\build-860\` でビルド＆実行し PASS（exit 0）を実証、`work\codex-terra-wave22\860a-report.md` に記録する。
'@

Write-Prompt '860b' @'
【Batch 860b：『PortalIntegrityManifestModel』独立再ビルド＆監査】
`work\codex-terra-wave21\pure-models\851\` を `work\codex-terra-wave22\build-860b\` で独立再ビルド（`/langversion:5 /warnaserror`）＆実行し、全テストPASS・C#5準拠・exit 0 を確認して `work\codex-terra-wave22\860b-report.md` に記録する。
'@

Write-Prompt '861a' @'
【Batch 861a：全Wave統合 PureTests マスタランナー v3（Wave 6〜Wave 22 全件探索＆100%緑化）】
`Tools\Run-AllWavesPureTestsMaster_Wave19.ps1` をベースに、Wave 6〜Wave 19 に加えて **Wave 21（847〜853 全7件、851含む）＋Wave 22（867〜870 全4件）** まで自動探索・個別ビルド＆実行する `Tools\Run-AllWavesPureTestsMaster_Wave22.ps1` を作成すること（`-UseWave19Batch253Fix` 既定 `$true`、stderr混在時の誤表示なし、1件でもFAIL/MISSINGなら exit 1）。
実行結果を `work\codex-terra-wave22\861a-MasterRunnerSummary.md` と `work\codex-terra-wave22\861a-report.md` に記録する。
'@

Write-Prompt '861b' @'
【Batch 861b：Run-AllWavesPureTestsMaster_Wave22.ps1 独立再実行＆検証】
`Tools\Run-AllWavesPureTestsMaster_Wave22.ps1` を独立実行し、全スイート PASS・FAIL 0・MISSING 0・exit 0・総アサーション数を確認して `work\codex-terra-wave22\861b-report.md` に記録する。
'@

# ============================================================
# Track C (862a/b - 866a/b): Upgrade SaveInspectorWeb + 2 New Offline Portals + Translation Kit + Player FAQ
# ============================================================
Write-Prompt '862a' @'
【Batch 862a：SaveInspectorWeb 機能強化（6国関係・18遺物・24祭事・還元群4フェーズ個別診断追加）】
既存の `Tools\SaveInspectorWeb\index.html` と `Tools\SaveInspectorWeb\test-saveinspector.js` を強化し、`.rws` XML 貼付/ドロップ時に Schema v9・日数・肥大警告に加えて **6国関係・18継承遺物取得状況・24季節祭事履歴・還元群4フェーズ警戒度** の4セクションを個別パース＆可視化できるようにすること（完全オフライン・XSSエスケープ厳守・DTD宣言拒否・JA/EN切替）。
`node Tools\SaveInspectorWeb\test-saveinspector.js` を拡張して全診断ケース exit 0 を実証し `work\codex-terra-wave22\862a-report.md` に記録する。
'@

Write-Prompt '862b' @'
【Batch 862b：SaveInspectorWeb 強化版 独立検証】
`Tools\SaveInspectorWeb\index.html` と `test-saveinspector.js` を独立監査・実行し、外部CDNゼロ・XSS安全・DTD拒否・全テスト exit 0 を確認して `work\codex-terra-wave22\862b-report.md` に記録する。
'@

Write-Prompt '863a' @'
【Batch 863a：新オフラインHTMLポータル『16ゼノタイプ＆代謝プランナー（XenotypePlanner）』】
`Tools\XenotypePlanner\index.html` と Node 擬似DOMテスト `Tools\XenotypePlanner\test-xenotype.js` を作成すること。
機能：
- JA / EN 切替（完全オフライン、外部CDNゼロ）。
- 継承圏の全16ゼノタイプ（6国専門系含む、471a 代謝再調整済 `-2..0` レンジ、Biotech対応）の比較カード、代謝シミュレーター、3〜8人パーティ編成バランス診断（食料効率・戦闘・研究・建築・外交）。
- `node Tools\XenotypePlanner\test-xenotype.js` で全16ゼノタイプ描画、代謝計算、パーティ編成診断、JA/EN切替、XSS安全、例外0を検証し exit 0 を確認。結果を `work\codex-terra-wave22\863a-report.md` に記録する。
'@

Write-Prompt '863b' @'
【Batch 863b：XenotypePlanner 独立検証】
`Tools\XenotypePlanner\index.html` と `test-xenotype.js` を独立監査・実行し exit 0 を確認、`work\codex-terra-wave22\863b-report.md` に記録する。
'@

Write-Prompt '864a' @'
【Batch 864a：新オフラインHTMLポータル『24季節祭事＆18継承遺物キャンペーン記録帳（FestivalAndHeirloomTracker）』】
`Tools\FestivalAndHeirloomTracker\index.html` と Node 擬似DOMテスト `Tools\FestivalAndHeirloomTracker\test-tracker.js` を作成すること。
機能：
- JA / EN 切替、完全オフライン、`localStorage` 自動保存＋JSON エクスポート/インポート（不正JSON防御＋XSSエスケープ）。
- 24季節祭事チェックリスト（春/夏/秋/冬×6国）＋18継承遺物コレクション進捗バー＋《この星の家》到達マイルストーン管理。
- `node Tools\FestivalAndHeirloomTracker\test-tracker.js` で進捗チェック、JSON往復、不正JSON拒否、JA/EN切替、正準用語、非対象語0を検証し exit 0。結果を `work\codex-terra-wave22\864a-report.md` に記録する。
'@

Write-Prompt '864b' @'
【Batch 864b：FestivalAndHeirloomTracker 独立検証】
`Tools\FestivalAndHeirloomTracker\index.html` と `test-tracker.js` を独立監査・実行し exit 0 を確認、`work\codex-terra-wave22\864b-report.md` に記録する。
'@

Write-Prompt '865a' @'
【Batch 865a：ボランティア翻訳者向け CSV/TSV 出力ツール＆貢献ガイド】
1. `Tools\CommunityKit\Export-TranslationTemplateCsv.ps1` を新規作成（System.Xml, DtdProcessing.Prohibit, XmlResolver=null で `Docs\CommunityKit\Locales\` の全16 XMLを読み、8言語横並び対照 CSV を `work\codex-terra-wave22\865a-All8LocalesMatrix.csv` へ出力。CSVインジェクション対策＋UTF-8）。
2. `Docs\CommunityKit\ContributorTranslationPack_v050.md`（JA/EN）を作成（翻訳貢献フロー、プレースホルダー規約、正準用語ルール、`Test-All8CommunityLocales.ps1` によるセルフチェック手順）。
3. 実行結果と出力行数を `work\codex-terra-wave22\865a-report.md` に記録する。
'@

Write-Prompt '865b' @'
【Batch 865b：翻訳CSV出力ツール＆貢献ガイド 独立検証】
`Export-TranslationTemplateCsv.ps1` を独立実行して出力CSVの行数・列数・DTD禁止・System.Xml.Linq未使用を確認し、`ContributorTranslationPack_v050.md` を査読して `work\codex-terra-wave22\865b-report.md` に記録する。
'@

Write-Prompt '866a' @'
【Batch 866a：v0.5.0 プレイヤー向け既知事項＆トラブルシューティング総合FAQ（JA/EN）】
`Docs\Release\v050_KnownIssuesAndFaqMatrix_JA_EN.md` を作成すること。
内容：Base 0-DLC vs 1〜4 DLC 動作差、Steam 1.7.5041 導入手順、Schema v9 セーブ互換、1.0x/1.25x/1.5x UIスケール推奨、他MODロード順、`Player.log` 取得＆バグ報告テンプレート、現在「最終アート投入前（システム先行RC）」である旨の正直な明記。非対象DLC固有名詞ゼロ・簡体字ゼロ・正準10用語厳守。結果を `work\codex-terra-wave22\866a-report.md` に記録する。
'@

Write-Prompt '866b' @'
【Batch 866b：v0.5.0 総合FAQ 独立査読】
`Docs\Release\v050_KnownIssuesAndFaqMatrix_JA_EN.md` を独立査読し、事実整合・非対象語0・簡体字0・正準用語・リンク整合を確認して `work\codex-terra-wave22\866b-report.md` に記録する。
'@

# ============================================================
# Track D (867a/b - 870a/b): 4 Additional Pure C# 5 Release Utility Models + Tests
# ============================================================
$models22 = @(
    @{ Tag='867'; Name='CampaignMilestoneExportModel'; Desc='24季節祭事・18遺物・14シナリオ・《この星の家》到達記録を安全にJSON/XML相互変換し、改ざん・欠損・上限超過を検証する純C#5モデル＆テスト（System.Xml, DTD禁止）。' },
    @{ Tag='868'; Name='LocalStorageJsonSchemaValidatorModel'; Desc='ブラウザツール（Tracker/Planner）がエクスポートしたJSON設定の構文・型・範囲・ネスト深さ・XSS文字エスケープを検証する純C#5モデル＆テスト。' },
    @{ Tag='869'; Name='CsvTranslationRoundtripModel'; Desc='8言語対照CSVのエスケープ・改行含む訳文・プレースホルダー保存・CSV式インジェクション防御(=,+,-,@先頭)の往復一致を検証する純C#5モデル＆テスト。' },
    @{ Tag='870'; Name='SteamCollectionDependencyResolverModel'; Desc='Steam Workshop コレクション定義から必須前提MOD（Harmony等）・任意DLC（4種）・順序制約を解決し欠落や循環を検知する純C#5モデル＆テスト。' }
)

foreach ($m in $models22) {
    $t = $m.Tag
    $n = $m.Name
    $bA = @'
【Batch __T__a：純C#5 ユーティリティモデル『__N__』＆網羅テスト】
__DESC__
配置先：`work\codex-terra-wave22\pure-models\__T__\__N__.cs` および `__N__Tests.cs`
独立ビルド：`work\codex-terra-wave22\build-__T__\`（`/langversion:5 /warnaserror`、System.Xml.Linq禁止、最低50アサーション、失敗時 exit 1）。実行PASSを実証し `work\codex-terra-wave22\__T__a-report.md` に記録する。
'@.Replace('__T__', $t).Replace('__N__', $n).Replace('__DESC__', $m.Desc)
    Write-Prompt "${t}a" $bA

    $bB = @'
【Batch __T__b：『__N__』独立再ビルド＆コード監査】
`work\codex-terra-wave22\pure-models\__T__\` を `work\codex-terra-wave22\build-__T__b\` で独立再ビルド（`/langversion:5 /warnaserror`）＆実行し、全テストPASS・exit 0 を確認して `work\codex-terra-wave22\__T__b-report.md` に記録する。
'@.Replace('__T__', $t).Replace('__N__', $n)
    Write-Prompt "${t}b" $bB
}

# ============================================================
# Track E (871a/b): Sequential Triple-Green Master Gate (12 Portals + 2,400 Locales + 166 PureTests)
# ============================================================
Write-Prompt '871a' @'
【Batch 871a：ReleaseHub 全12ポータル統合＆トリプルグリーン総ゲート実行】
1. `Tools\ReleaseHub\index.html` と `Tools\ReleaseHub\test-hub.js` に新設の `XenotypePlanner`（`../XenotypePlanner/index.html`）、`FestivalAndHeirloomTracker`（`../FestivalAndHeirloomTracker/index.html`）、`ContributorTranslationPack_v050.md`、`v050_KnownIssuesAndFaqMatrix_JA_EN.md` を追加し、リンク契約を完全一致させる。
2. `Tools\Run-All12PortalsTest.ps1` を新規作成（ストリーム解析警告を出さないクリーン実装）し、全12ポータル（UiPreview, WikiSite, BalanceLab, ShowcasePage, ReleaseHub, ScenarioQuiz, CheatSheet, CompatChecker, ChronicleAtlas, SaveInspectorWeb, XenotypePlanner, FestivalAndHeirloomTracker）を一括テストして **12/12 PASS (exit 0)** を実証する。
3. 以下のトリプルグリーン総ゲートをすべて連続実行し、`work\codex-terra-wave22\871a-TripleGreenReport.md` および `work\codex-terra-wave22\871a-report.md` に記録する：
   - (A) `Tools\CommunityKit\Test-All8CommunityLocales.ps1`（目標：16/16 XML, 2,400/2,400 keys, exit 0）
   - (B) `Tools\Run-AllWavesPureTestsMaster_Wave22.ps1`（目標：全スイート PASS, 0 FAIL, 0 MISSING, exit 0）
   - (C) `Tools\Run-All12PortalsTest.ps1`（目標：12/12 Portals PASS, exit 0）
'@

Write-Prompt '871b' @'
【Batch 871b：Wave 22 Terra 最終総括＆トリプルグリーン独立監査】
871a の3ゲート出力および Wave 22 全成果物を独立確認し、`work\codex-terra-wave22\871b-Wave22FinalSummary.md` および `work\codex-terra-wave22\871b-report.md` を作成すること（16/16 言語 2,400キー結果、Wave 6〜22 全PureTests件数＆アサーション総数、全12ポータル結果、SHA-256台帳、未検証範囲の誠実な明記）。
'@

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt' -File).Count
Write-Host "Generated $count prompt files in $SprintDir"
if ($count -ne 32) {
    throw "Expected 32 prompt files, got $count"
}
