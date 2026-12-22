[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-terra-wave21'
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $SprintDir)) {
    New-Item -ItemType Directory -Path $SprintDir -Force | Out-Null
}

$commonRules = @'
【厳守事項（継承圏 Wave 21 Terra / 同時稼働ロック保護）】
- 作業ディレクトリは C:\Inheritance。
- 以下の同時稼働ロック領域には絶対に書き込まないこと：
  - Source\ 配下、Tools\ReviewedContent\ 配下、work\staging-mods-175036\ 配下、work\native-smoke-175036\ 配下、work\release-package-175037\ 配下
  - work\codex-astra-wave16\ 配下、work\codex-astra-wave20\ 配下、work\codex-astra-tier1-20261219\ 配下、work\stage10a2-challenges-1219\ 配下
  - Docs\CurrentStatus.md、Docs\ContextSummary.md、Build\Build-1.7.ps1、Tests\*Smoke\ 配下、Steam 実環境 Mods\、AppData\LocalLow\
- RimWorld 実ゲームは起動しないこと。
- 技術制約：C# 5（/langversion:5, /warnaserror）、System.Xml のみ（System.Xml.Linq 禁止、DtdProcessing.Prohibit、XmlResolver = null）、Anomaly 完全除外（説明文でも除外DLCの固有名詞を出さず「非対象DLC」等と表現すること）、正準10用語（星墓・鉄樹・炉・白冠・潮環・空標・還元群・継承圏・リラ・継ぎ手・この星の家）厳守、簡体字混入ゼロ。
- 出力レポート末尾に実測根拠（コマンド・終了コード・件数・SHA-256）と未検証範囲を誠実に記録すること。
'@

function Write-Prompt([string]$tag, [string]$body) {
    $path = Join-Path $SprintDir ("prompt-$tag.txt")
    $full = $body.Trim() + "`r`n`r`n" + $commonRules.Trim() + "`r`n"
    [System.IO.File]::WriteAllText($path, $full, (New-Object System.Text.UTF8Encoding($false)))
}

# ============================================================
# Track A (836a/b - 841a/b): Finish the Final 5 Missing Extended200 XMLs -> 16/16 XMLs, 2,400/2,400 Keys PASS!
# ============================================================
$fiveMissing = @(
    @{ Tag='836'; File='German_Extended200.xml'; Core='German_Core100.xml'; Lang='ドイツ語 (de-DE)' },
    @{ Tag='837'; File='Italian_Extended200.xml'; Core='Italian_Core100.xml'; Lang='イタリア語 (it-IT)' },
    @{ Tag='838'; File='Korean_Extended200.xml'; Core='Korean_Core100.xml'; Lang='韓国語 (ko-KR)' },
    @{ Tag='839'; File='PortugueseBrazilian_Extended200.xml'; Core='PortugueseBrazilian_Core100.xml'; Lang='ブラジルポルトガル語 (pt-BR)' },
    @{ Tag='840'; File='Russian_Extended200.xml'; Core='Russian_Core100.xml'; Lang='ロシア語 (ru-RU)' }
)

foreach ($loc in $fiveMissing) {
    $t = $loc.Tag
    $bA = @'
【Batch __T__a：__LANG__ 拡張200キー XML 生成（必須出力：Docs\CommunityKit\Locales\__FILE__）】
Wave 19 で未出力だった `C:\Inheritance\Docs\CommunityKit\Locales\__FILE__` を確実にディスクへ書き出し完成させること。

手順（必ず実際にファイルを書き出して検証すること）：
1. `C:\Inheritance\Docs\CommunityKit\Locales\Spanish_Extended200.xml` を System.Xml（DtdProcessing.Prohibit, XmlResolver=null）で読み込み、全200キー名と `{...}` プレースホルダーを抽出する。
2. `C:\Inheritance\Docs\CommunityKit\Locales\__CORE__` を読み、固有名詞・文体を完全統一する。
3. `C:\Inheritance\Docs\CommunityKit\Locales\__FILE__` を UTF-8（BOMなし）、ルート `<LanguageData>`、直下要素厳密200件で生成・保存する（重複0、空値0、英語未翻訳0、プレースホルダー差0、非対象DLC語0）。
4. 出力後に `Test-Path` と System.Xml 検証を実行し、200/200一致・SHA-256・終了コード0を確認して `work\codex-terra-wave21\__T__a-report.md` に報告する。
'@.Replace('__T__', $t).Replace('__LANG__', $loc.Lang).Replace('__FILE__', $loc.File).Replace('__CORE__', $loc.Core)
    Write-Prompt "${t}a" $bA

    $bB = @'
【Batch __T__b：__LANG__ 拡張200キー XML 独立検証】
`C:\Inheritance\Docs\CommunityKit\Locales\__FILE__` が実在し、System.Xml（DtdProcessing.Prohibit, XmlResolver=null）で 200要素・重複0・空値0・`Spanish_Extended200.xml` とのキー集合差0・プレースホルダー差0・非対象DLC語0であることを独立検証し、`work\codex-terra-wave21\__T__b-report.md` に記録する。
'@.Replace('__T__', $t).Replace('__LANG__', $loc.Lang).Replace('__FILE__', $loc.File)
    Write-Prompt "${t}b" $bB
}

Write-Prompt '841a' @'
【Batch 841a：8言語×300＝2,400キー完全達成ゲート検証】
全16 XML（8 Core100 + 8 Extended200）が揃った `C:\Inheritance\Docs\CommunityKit\Locales\` に対して `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\CommunityKit\Test-All8CommunityLocales.ps1 -ReportPath C:\Inheritance\work\codex-terra-wave21\841a-All8Locales2400Report.md` を実行し、**16/16 XML・2,400/2,400キー・終了コード 0** を実証すること（もし軽微なプレースホルダー差や空値があれば即修正して再実行）。結果を `work\codex-terra-wave21\841a-report.md` に記録する。
'@

Write-Prompt '841b' @'
【Batch 841b：8言語 2,400キー完全達成 独立再検証】
`Test-All8CommunityLocales.ps1` を独立再実行し、16/16 XML・2,400/2,400キー・exit 0・全16ファイルの SHA-256 一覧を `work\codex-terra-wave21\841b-report.md` に記録する。
'@

# ============================================================
# Track B (842a/b - 846a/b): Close ALL Wave 19 Doc & Pure-Model Edge-Case Findings
# ============================================================
$fixes = @(
    @{ Tag='842'; Title='Wave 19 文書5本査読指摘の完全修正（13_ChallengeGuide / ArtFinalPhaseRunbook 他3本）'; Body='Wave 19 の独立査読（`work\codex-terra-wave19\809b-report.md`, `810b-report.md`, `811b-report.md`, `812b-report.md`, `813b-review.md`）で挙がった指摘をすべて原本確認し、`Docs\PlayerGuide\13_ChallengeScenariosAndEndgameGuide_JA_EN.md`, `14_PerformanceAndModCompatibilityFAQ_JA_EN.md`, `Docs\CommunityKit\ModderExtensionAPI_v050.md`, `Docs\Release\v050_TrailerAndScreenshotShotList_JA_EN.md`, `Docs\Release\ArtFinalPhaseRunbook_v050.md` を的確に修正すること（tick数整合、南向き単体 vs 3方向検査の整合、警告エラー設定の区別、14シナリオ最新化）。修正差分とSHA-256を `work\codex-terra-wave21\842a-report.md` に記録する。' },
    @{ Tag='843'; Title='Wave 19 純C#5モデル 799/801/803/806/807/808 のエッジケース指摘完全修正'; Body='Wave 19 総括（`work\codex-terra-wave19\815b-Wave19FinalSummary.md` 第2節）で指摘された `work\codex-terra-wave19\pure-models\` のエッジケース（799 CDATA分割禁止語検知、801 用語・字種・除外語検査追加、803 未知エラーの厳格分類、806 極端座標境界、807 履歴上限の保存読込一致、808 除外文字列除去＆品質改善）をすべて修正し、各テストを増強して `/langversion:5 /warnaserror` コンパイル＆実行で 6/6 全PASS（exit 0）を実証すること。結果を `work\codex-terra-wave21\843a-report.md` に記録する。' },
    @{ Tag='844'; Title='全9ポータル統一テストランナー（UiPreview テスト追加＋CompatChecker 除外語表記クリーン化）'; Body='(1) `Tools\UiPreview\test-uipreview.js` を整備して29画面すべての擬似DOM描画を exit 0 で検証可能にし、(2) `Tools\CompatChecker\index.html` 内の除外対象DLCの固有名詞表記を「非対象DLC（対象外）」等のクリーン表現へ置き換えテストも更新し、(3) 全9ポータル（UiPreview, WikiSite, BalanceLab, ShowcasePage, ReleaseHub, ScenarioQuiz, CheatSheet, CompatChecker, ChronicleAtlas）を一括実行・合否判定する `Tools\Run-All9PortalsTest.ps1` を作成・実行して **9/9 PASS (exit 0)** を実証すること。結果を `work\codex-terra-wave21\844a-report.md` に記録する。' },
    @{ Tag='845'; Title='新ゼロサーバーHTMLツール『ブラウザ完結 .rws セーブ診断ツール（SaveInspectorWeb）』'; Body='プレイヤーがブラウザ上でローカルの RimWorld `.rws`（XML）をドラッグ＆ドロップまたは貼付すると、外部送信一切なし・オフラインJSのみで『継承圏』の Schema v9 ヘッダー・日数・6国関係・18遺物・24祭事・還元群状態・コンポーネント別サイズと肥大警告を可視化する `Tools\SaveInspectorWeb\index.html` と Node 自動テスト `Tools\SaveInspectorWeb\test-saveinspector.js`（JA/EN切替、正常XML、破損XML、DTD宣言拒否、XSSエスケープ、肥大警告）を作成・実行して exit 0 を実証すること。結果を `work\codex-terra-wave21\845a-report.md` に記録する。' },
    @{ Tag='846'; Title='Steam Workshop 10言語紹介文＆ピン留めガイドパック（JA/EN + 8コミュニティ言語）'; Body='Steam Workshop 公開ページ＆スレッドのピン留めガイド用に、JA / EN / 繁体字 / 韓国語 / 独 / 仏 / 西 / 露 / 伊 / 葡(BR) の **全10言語** での BBCode 紹介文・導入手順・DLC対応表（4DLC対応・非対象DLCの固有名詞は一切記載しない）・FAQを `Docs\Release\Workshop10LanguagesBBCode\` 配下に10ファイル作成し、文字種・BBCodeタグ閉じ整合・非対象語0を検証して `work\codex-terra-wave21\846a-report.md` に記録する。' }
)

foreach ($fx in $fixes) {
    $t = $fx.Tag
    $bA = @'
【Batch __T__a：__TITLE__】
__BODY__
'@.Replace('__T__', $t).Replace('__TITLE__', $fx.Title).Replace('__BODY__', $fx.Body)
    Write-Prompt "${t}a" $bA

    $bB = @'
【Batch __T__b：Batch __T__a（__TITLE__）独立検証】
Batch __T__a の全変更・新規成果物を独立検証し、コマンド再実行（exit 0）・SHA-256・未解決残件0を確認して `work\codex-terra-wave21\__T__b-report.md` に記録する。
'@.Replace('__T__', $t).Replace('__TITLE__', $fx.Title)
    Write-Prompt "${t}b" $bB
}

# ============================================================
# Track C (847a/b - 853a/b): 7 Additional Pure C# 5 v1.0 Ship-Readiness Models + Tests
# ============================================================
$extraModels = @(
    @{ Tag='847'; Name='SteamWorkshopBbcodeValidatorModel'; Desc='Steam Workshop BBCode（[h1],[b],[list],[*],[url],[table]等）のタグ入れ子・未閉鎖タグ・文字数上限(8000文字)・禁止語ゼロ・10言語見出し一致を検証する純C#5モデル＆テスト。' },
    @{ Tag='848'; Name='LocalizationCoverageScorecardModel'; Desc='Core100・Extended200・Stage10A文学拡張・チャレンジ6シナリオの10言語別カバレッジ率・未訳キー数・平均文字膨張率を算出する純C#5スコアカードモデル＆テスト。' },
    @{ Tag='849'; Name='RimWorldModsConfigLoadOrderSolverModel'; Desc='RimWorld の ModsConfig.xml を System.Xml（DtdProcessing.Prohibit, XmlResolver=null）で読み込み、Core/4DLC/Harmony/継承圏3MOD/人気15MODの最適トポロジカルソート順を算出し循環依存や違反を検知する純C#5ソルバー＆テスト。' },
    @{ Tag='850'; Name='SaveArchiveBackupRotationModel'; Desc='プレイヤーが安全に旧セーブを世代管理するためのバックアップローテーション・SHA-256改ざん検知・ディスク容量上限管理を行う純C#5モデル＆テスト。' },
    @{ Tag='851'; Name='PortalIntegrityManifestModel'; Desc='全10オフラインHTMLポータル（UiPreview〜SaveInspectorWeb）の相対リンク解決・外部CDN参照ゼロ・scriptタグ健全性を一括検証する純C#5モデル＆テスト。' },
    @{ Tag='852'; Name='AudioAndSfxCueBudgetModel'; Desc='効果音・祭事ジングル・還元群警報音の同時発音数制限・クールダウン・音量正規化・Ogg/Wavメタヘッダ検証を行う純C#5モデル＆テスト。' },
    @{ Tag='853'; Name='ReleaseCandidateDiffGateModel'; Desc='前回RCと今回RCのZIPマニフェスト（ファイル一覧＋SHA-256＋Def数＋Keyed数）を比較し、意図せぬファイル消失・Def減少・Keyed減少・禁止ファイル混入を自動ブロックする純C#5出荷差分ゲートモデル＆テスト。' }
)

foreach ($em in $extraModels) {
    $t = $em.Tag
    $n = $em.Name
    $bA = @'
【Batch __T__a：純C#5 出荷品質モデル『__N__』＆網羅テスト】
__DESC__
配置先：`work\codex-terra-wave21\pure-models\__T__\__N__.cs` および `__N__Tests.cs`
独立ビルド：`work\codex-terra-wave21\build-__T__\`（`/langversion:5 /warnaserror`、System.Xml のみ、DTD禁止、最低50アサーション、失敗時 exit 1）。ビルド＆実行で PASS を実証し `work\codex-terra-wave21\__T__a-report.md` に記録する。
'@.Replace('__T__', $t).Replace('__N__', $n).Replace('__DESC__', $em.Desc)
    Write-Prompt "${t}a" $bA

    $bB = @'
【Batch __T__b：『__N__』独立再ビルド＆コード監査】
`work\codex-terra-wave21\pure-models\__T__\` を `work\codex-terra-wave21\build-__T__b\` で独立再ビルド（`/langversion:5 /warnaserror`）＆実行し、全テストPASS・C#5準拠・System.Xml.Linq未使用・DTD禁止を確認して `work\codex-terra-wave21\__T__b-report.md` に記録する。
'@.Replace('__T__', $t).Replace('__N__', $n)
    Write-Prompt "${t}b" $bB
}

# ============================================================
# Track D (854a/b - 855a/b): Sequential Master Green-Gate & ReleaseHub 10-Portal Update
# ============================================================
Write-Prompt '854a' @'
【Batch 854a：ReleaseHub 全10ポータル統合更新＆全10ポータル一括テスト実行】
1. `Tools\ReleaseHub\index.html` に新設の `SaveInspectorWeb`（`../SaveInspectorWeb/index.html`）と 10言語 Workshop BBCode パックを追加し、`Tools\ReleaseHub\test-hub.js` のリンク契約を完全一致させる。
2. `Tools\Run-All9PortalsTest.ps1` を更新（または全10ポータル対応）し、`UiPreview`, `WikiSite`, `BalanceLab`, `ShowcasePage`, `ReleaseHub`, `ScenarioQuiz`, `CheatSheet`, `CompatChecker`, `ChronicleAtlas`, `SaveInspectorWeb` の **全10ポータル PASS (exit 0)** を実証する。
3. 結果を `work\codex-terra-wave21\854a-report.md` に記録する。
'@

Write-Prompt '854b' @'
【Batch 854b：854a 全10ポータル統合 独立再実行検証】
全10ポータルの Node テストと `ReleaseHub` リンク契約を独立再実行し、10/10 PASS・exit 0・ハッシュを `work\codex-terra-wave21\854b-report.md` に記録する。
'@

Write-Prompt '855a' @'
【Batch 855a：Wave 21 全成果物＆全Wave統合マスタ一括実行（2,400言語＋162 PureTests＋10ポータル）】
以下をすべて実際に実行し、統合レポート `work\codex-terra-wave21\855a-Wave21MasterGreenReport.md` と `work\codex-terra-wave21\855a-report.md` を出力すること：
1. `Tools\CommunityKit\Test-All8CommunityLocales.ps1`（目標：16/16 XML, 2,400/2,400 keys, exit 0）
2. `Tools\Run-AllWavesPureTestsMaster_Wave19.ps1`＋Wave 21 新規7モデル（847〜853）の一括コンパイル＆実行（目標：全件 PASS, exit 0）
3. 全10オフラインHTMLポータル一括テスト（目標：10/10 PASS, exit 0）
4. 10言語 Workshop BBCode パックの検証＆Wave 21 全成果物 SHA-256 台帳作成
'@

Write-Prompt '855b' @'
【Batch 855b：Wave 21 Terra 最終総括ゲートレポート】
Batch 836a〜855a の全実測結果を誠実に集約し、`work\codex-terra-wave21\855b-Wave21FinalSummary.md` および `work\codex-terra-wave21\855b-report.md` に記録すること（2,400/2,400多言語結果、PureTests総数＆アサーション数、10/10ポータル結果、文書5本修正結果、10言語Workshopパック結果、および未検証範囲の明記）。
'@

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt' -File).Count
Write-Host "Generated $count prompt files in $SprintDir"
if ($count -ne 40) {
    throw "Expected 40 prompt files, got $count"
}
