[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-terra-wave15'
)

$ErrorActionPreference = 'Stop'
foreach ($d in @(
    $SprintDir,
    (Join-Path $SprintDir 'xml-packs'),
    'C:\Inheritance\Docs\CommunityKit\Locales',
    'C:\Inheritance\Tools\ReleaseHub'
)) {
    if (-not (Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null }
}

function Write-PromptFile([string]$tag, [string]$body) {
    Set-Content -LiteralPath (Join-Path $SprintDir ("prompt-$tag.txt")) -Value $body -Encoding UTF8
}

function Get-TerraRules([string]$tag) {
    return @"
【厳守制約（C:\Inheritance / gpt-6.1-terra high / Wave 15 並列セーフ・Stage 7〜9 & Wave 13 同時稼働中）】
- C# 5 厳守（/langversion:5・/warnaserror+）。文字列補間(`$""`), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（文書・XML・ガイドへ記載禁止。コード上の拒否検証のみ許可）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準 10 用語を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。簡体字中国語は 1 文字も使用禁止。
- 【同時稼働ロック（絶対触らないこと）】：
  裏で Stage 7〜9（実機検証）・Wave 13（Astra メガパック）が稼働中のため、以下は変更・作成禁止：
  - 既存の Source\*\RimWorld17*.cs および既存 pure model（674a〜683a の新規 1 ファイル作成のみ許可）
  - Tools\ReviewedContent\ / Tools\Stage-Mod175036.ps1 / Tools\Enrich-StagedContent175037.ps1 / Tools\Build-ReleasePackage175037.ps1 / Tools\UiPreview\
  - Docs\CurrentStatus.md / Docs\ContextSummary.md / Docs\Release\ / Docs\PlayerGuide\ / Docs\DesignDeep\
  - Mods\ / Build\Build-1.7.ps1 / Build\Run-PureTests.ps1 / Tests\PureTests\ / Tests\*Smoke\
  - work\staging-mods-175036\ / work\native-smoke-175036\ / work\release-package-175037\ / work\local-strata-batch* / work\codex-astra-mega-wave13\
- RimWorld.exe の起動は行わないこと。必ず成果物の実生成・実実行・PASS 確認まで完遂すること。
"@
}

# ==============================================================================
# PART 1 (666..673): 8 Playable Lore / Event / Dialogue Keyed XML Expansion Packs (328 JA + 328 EN)
# ==============================================================================
$xmlPacks = @(
    @{ Id=666; Slug='SixCultureDailyBanter60';    Cnt=60; Title='6 文化 日常コロニー会話・酒場/作業台雑談フレーバー 60 編（JA/EN Keyed）'; Scope='6 文化×10 編＝60 編の日常会話・作業台雑談・異文化の微笑ましいすれ違いテキスト（キー接頭辞 INH_W15_Banter_）' },
    @{ Id=667; Slug='SixCultureWeatherEvents36'; Cnt=36; Title='6 文化 季節の天気・異常気象イベントテキスト 36 編（JA/EN Keyed）'; Scope='星降る夜/鉄樹の花粉嵐/炉の熱風/白冠の霧/潮環の大潮/空標の成層圏風の各 6 編＝36 編（キー接頭辞 INH_W15_Weather_）' },
    @{ Id=668; Slug='CaravanRoadEncounters36';   Cnt=36; Title='キャラバン道中ランダム遭遇イベント 36 編（JA/EN Keyed）'; Scope='6 文化×6 種（行商/遺跡発見/遭難者/関所/旅芸人/還元群偵察）＝36 編（キー接頭辞 INH_W15_Road_）' },
    @{ Id=669; Slug='DelegatedSiteDailyLogs40';  Cnt=40; Title='委任拠点 5 専門×四季の現場日報＆成功/トラブル報告 40 編（JA/EN Keyed）'; Scope='農業/採掘/鍛造/交易/医薬の各 8 編＝40 編の現場日報＆3 択危機前兆文（キー接頭辞 INH_W15_Outpost_）' },
    @{ Id=670; Slug='LifeMilestonesAndBonds36';  Cnt=36; Title='異文化結婚・出産・葬儀・追悼碑・世代交代イベント文 36 編（JA/EN Keyed）'; Scope='世代継承と家族・師弟の節目 36 編（キー接頭辞 INH_W15_Life_）' },
    @{ Id=671; Slug='City24MarketSpecialties48'; Cnt=48; Title='24 都市 市場特産品・工芸品・郷土料理フレーバー説明 48 編（JA/EN Keyed）'; Scope='24 都市×2 品（工芸特産＋郷土料理）＝48 編（キー接頭辞 INH_W15_Specialty_）' },
    @{ Id=672; Slug='ArtisanWorkshopLegends36';  Cnt=36; Title='名工伝説・失敗作・師弟の秘話・工房逸話 36 編（JA/EN Keyed）'; Scope='6 文化×6 編＝36 編の工房伝承と名工の逸話（キー接頭辞 INH_W15_Artisan_）' },
    @{ Id=673; Slug='HomeOnThisWorldCharter36';  Cnt=36; Title='《この星の家》5 段階記念演説・憲章 6 条項・エンディング後日談 36 編（JA/EN Keyed）'; Scope='5 段階式典演説・憲章 6 条項・6 文化別後日談計 36 編（キー接頭辞 INH_W15_HomeEnd_）' }
)

foreach ($xp in $xmlPacks) {
    $id = $xp.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $base = "work\codex-terra-wave15\xml-packs\${tagA}-$($xp.Slug)"
    Write-PromptFile $tagA ("=== Inheritance Sphere Codex Terra Wave 15 Batch $tagA ===`n`nタスク（$($xp.Title)）：`nRimWorld 1.7 正式 `<LanguageData>` Keyed XML として ``${base}_JA.xml``（厳密 $($xp.Cnt) キー）および ``${base}_EN.xml``（対応する自然な英語 $($xp.Cnt) キー）を生成してください。`n対象範囲：$($xp.Scope)`n要件：System.Xml（DTD 禁止）パース合格・JA/EN キー 100% 一致・プレースホルダ一致・簡体字 0・Anomaly 語 0・正準 10 用語厳守・既存 Keyed と衝突 0。`n`n" + (Get-TerraRules $tagA))
    Write-PromptFile $tagB ("=== Inheritance Sphere Codex Terra Wave 15 Batch $tagB ===`n`nタスク（$($xp.Title) 検証）：`n``${base}_JA.xml`` と ``${base}_EN.xml`` を検証する PowerShell スクリプトを作成・実行し、厳密 $($xp.Cnt) キー一致・System.Xml パース・簡体字 0・Anomaly 0・重複 0 を確認（不備があれば修正して PASS）し ``work\codex-terra-wave15\${tagB}-Verification.md`` に出力してください。`n`n" + (Get-TerraRules $tagB))
}

# ==============================================================================
# PART 2 (674..683): 10 New Pure C# 5 Endgame / System Models + 10 Unit Tests
# ==============================================================================
$models = @(
    @{ Id=674; Layer='Core';   Ns='Inheritance.Core';   Class='AchievementUnlockTriggerMatrixModel';      Theme='30 実績の解放条件 DAG・閾値境界・再評価冪等性＆リプレイ安全モデル' },
    @{ Id=675; Layer='Core';   Ns='Inheritance.Core';   Class='LanguageFallbackAndPluralizationModel';    Theme='JA/EN/多言語フォールバック連鎖・プレースホルダ安全エスケープ・複数形ルールモデル' },
    @{ Id=676; Layer='Core';   Ns='Inheritance.Core';   Class='ModSettingsProfileSerializationModel';     Theme='プレイヤー Mod 設定プリセット・範囲クランプ・旧設定移行＆安全リセットモデル' },
    @{ Id=677; Layer='World';  Ns='Inheritance.World';  Class='WorldTradeEmbargoAndSanctionModel';        Theme='外交禁輸・経済制裁・密輸リスク・関税上乗せ＆解除条件モデル' },
    @{ Id=678; Layer='World';  Ns='Inheritance.World';  Class='AlliedReinforcementArrivalTimelineModel';  Theme='6 国家援軍到着 ETA・輸送ポッド/キャラバン経路・損害分担＆感謝ポイントモデル' },
    @{ Id=679; Layer='World';  Ns='Inheritance.World';  Class='CityReconstructionAndRepopulationModel';   Theme='解放後荒廃都市の復興段階 0〜100%・難民帰還率・物資投入コスト曲線モデル' },
    @{ Id=680; Layer='World';  Ns='Inheritance.World';  Class='SphereWorldEventCooldownSchedulerModel';   Theme='6 文化インシデント・継承圏報号外・リラ語り・還元群波の全体スパム防止スケジューラモデル' },
    @{ Id=681; Layer='Colony'; Ns='Inheritance.Colony'; Class='ColonistMemorialAndLegacyScoreModel';      Theme='入植者生涯功績・追悼碑銘文生成・次世代への威信引継ぎ計算モデル' },
    @{ Id=682; Layer='Colony'; Ns='Inheritance.Colony'; Class='CulturalWorkshopCraftQualityBonusModel';   Theme='6 文化作業台シナジー・師弟補助・名工/伝説確率クランプ計算モデル' },
    @{ Id=683; Layer='Colony'; Ns='Inheritance.Colony'; Class='ColonyDefenseTurretAndKillboxAmmoModel';   Theme='対還元群防衛設備の弾薬/電力準備率＆突破対策カバー率評価モデル' }
)

foreach ($m in $models) {
    $id = $m.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $modelPath = "Source\$($m.Layer)\$($m.Class).cs"
    $testFile = "Tests\Batch$id\$($m.Class)Tests.cs"
    $rulesA = Get-TerraRules $tagA; $rulesB = Get-TerraRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Codex Terra Wave 15 Batch $tagA ===

タスク（単体純粋 C# 5 モデル本実装）：
新規ファイル ``$modelPath``（名前空間 ``$($m.Ns)``）を完全実装してください（既存ファイルは一切変更しないこと）。
要件：
- 対象テーマ：$($m.Theme)
- RimWorld / Unity 名前空間に依存しない完全独立の純粋 C# 5 モデルとして完結させること。
- 不変スナップショット、厳密入力検証（null/空/範囲外/重複/対象外 DLC 文字列の拒否）、System.Xml のみを使った正規化 XML ラウンドトリップ（DTD 禁止・XmlResolver null）＆SHA-256 整合ダイジェストを実装すること。
- 完了後、必ず以下コマンドで単体厳格コンパイル（0 warnings / 0 errors）を確認して報告すること：
  C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /target:library /langversion:5 /warnaserror+ /r:System.Xml.dll /out:C:\Inheritance\work\codex-terra-wave15\model-$tagA.dll C:\Inheritance\$modelPath

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Codex Terra Wave 15 Batch $tagB ===

タスク（単体網羅テスト作成＆実実行）：
Batch $tagA で作成された ``$modelPath`` に対する独立 C# 5 単体テスト ``$testFile`` を作成し、コンパイル＆実実行して 0 failed を確認してください。
要件：
- 正常系全パターン、境界値、異常入力拒否、対象外 DLC 拒否、XML ラウンドトリップ完全一致、改ざん/再計算ダイジェスト拒否、DTD 注入拒否を最低 40 アサーション以上検証すること。
- 実行コマンド：
  C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /target:exe /langversion:5 /warnaserror+ /r:System.Xml.dll /out:C:\Inheritance\work\codex-terra-wave15\test-$tagB.exe C:\Inheritance\$modelPath C:\Inheritance\$testFile
  C:\Inheritance\work\codex-terra-wave15\test-$tagB.exe

$rulesB
"@
}

# ==============================================================================
# PART 3 (684..692): 4 Multi-Language Starter Packs + Unified ReleaseHub + Tooling
# ==============================================================================
$part3 = @(
    @{
        Id=684; Title='多言語スターターパック(1/4)：繁體中文（ChineseTraditional）100 コア UI キー生成（簡体字 0 厳守）'
        TaskA='`Tools\ReviewedContent\` および `work\staging-mods-175036\` の英語/日本語主要 Keyed XML（読み取り専用）から最重要 100 UI キーを選び、正統な繁體中文（簡体字 0 厳守・正準 10 用語の繁體統一）の `<LanguageData>` XML を `Docs\CommunityKit\Locales\ChineseTraditional_Core100.xml` に作成してください。'
        TaskB='`ChineseTraditional_Core100.xml` を検証し、System.Xml パース・100 キー・プレースホルダ一致・簡体字固有字 0・Anomaly 0 を確認して `work\codex-terra-wave15\684b-Verification.md` に出力。'
    },
    @{
        Id=685; Title='多言語スターターパック(2/4)：韓国語（Korean）100 コア UI キー生成'
        TaskA='同じ最重要 100 UI キーについて自然な韓国語訳の `<LanguageData>` XML を `Docs\CommunityKit\Locales\Korean_Core100.xml` に作成してください（Anomaly 0・プレースホルダ完全一致）。'
        TaskB='`Korean_Core100.xml` を検証し、System.Xml パース・100 キー一致・プレースホルダ一致・Anomaly 0 を確認して `work\codex-terra-wave15\685b-Verification.md` に出力。'
    },
    @{
        Id=686; Title='多言語スターターパック(3/4)：ドイツ語（German）100 コア UI キー生成'
        TaskA='同じ最重要 100 UI キーについて自然なドイツ語訳の `<LanguageData>` XML を `Docs\CommunityKit\Locales\German_Core100.xml` に作成してください（Anomaly 0・プレースホルダ完全一致）。'
        TaskB='`German_Core100.xml` を検証し、System.Xml パース・100 キー一致・プレースホルダ一致・Anomaly 0 を確認して `work\codex-terra-wave15\686b-Verification.md` に出力。'
    },
    @{
        Id=687; Title='多言語スターターパック(4/4)：フランス語（French）100 コア UI キー生成'
        TaskA='同じ最重要 100 UI キーについて自然なフランス語訳の `<LanguageData>` XML を `Docs\CommunityKit\Locales\French_Core100.xml` に作成してください（Anomaly 0・プレースホルダ完全一致）。'
        TaskB='`French_Core100.xml` を検証し、System.Xml パース・100 キー一致・プレースホルダ一致・Anomaly 0 を確認して `work\codex-terra-wave15\687b-Verification.md` に出力。'
    },
    @{
        Id=688; Title='統合ランチャーポータル Tools\ReleaseHub\index.html 構築（4 大ブラウザツール＆全ガイド入口）'
        TaskA='`Tools\UiPreview\index.html`（29 画面）・`Tools\WikiSite\index.html`（攻略 Wiki）・`Tools\BalanceLab\index.html`（バランスラボ）・`Tools\ShowcasePage\index.html`（紹介ページ）・`Docs\PlayerGuide\`・`Docs\CommunityKit\` へ 1 クリック遷移できるダークテーマ統合ランチャー `Tools\ReleaseHub\index.html` を構築してください（JA/EN 切替・外部 CDN 依存 0・簡体字 0・Anomaly 0）。'
        TaskB='`Tools\ReleaseHub\index.html` の相対リンク全実在・Node 擬似 DOM 描画・JA/EN 切替・簡体字 0・Anomaly 0 を検証する `Tools\ReleaseHub\test-releasehub.js` を作成・実行し、`work\codex-terra-wave15\688b-Verification.md` に出力。'
    },
    @{
        Id=689; Title='Wave 14 Preflight 残課題 1 件修復（7/7 全ツール PASS 達成）'
        TaskA='`work\codex-terra-wave14\664a-Wave14ToolsMasterSummary.md` で未検証だった `Tools\Preflight-SteamWorkshopUpload_Wave14.ps1` の文字確認 1 項目を完全実装・修復し、実実行して 100% PASS 結果を `work\codex-terra-wave15\689a-PreflightFixedReport.md` に出力してください。'
        TaskB='`Preflight-SteamWorkshopUpload_Wave14.ps1` の正常系＆異常系（簡体字/Anomaly/過大 Preview）セルフテストを実行し、`work\codex-terra-wave15\689b-Verification.md` に出力。'
    },
    @{
        Id=690; Title='リリース変更履歴自動生成スクリプト Tools\Generate-ReleaseChangelog_Wave15.ps1 作成'
        TaskA='`Docs\CurrentStatus.md`（読み取り専用）から v0.4.17 → v0.4.18 → v0.5.0 RC 向けの整理済み日英変更履歴を生成する `Tools\Generate-ReleaseChangelog_Wave15.ps1` を作成・実行し、`work\codex-terra-wave15\690a-Changelog_JA.md` および `690a-Changelog_EN.md` に出力してください（簡体字 0・Anomaly 0）。'
        TaskB='生成された日英 Changelog の正準 10 用語・簡体字 0・Anomaly 0・Markdown 構造を検証し `work\codex-terra-wave15\690b-Verification.md` に出力。'
    },
    @{
        Id=691; Title='全 924 ステージング Def 翻訳カバレッジ自動監査 Tools\Audit-FullDefTranslationCoverage_Wave15.ps1'
        TaskA='`work\staging-mods-175036\`（読み取り専用）の全 924 Def の `label` / `description` と日本語 `DefInjected` を突き合わせる `Tools\Audit-FullDefTranslationCoverage_Wave15.ps1` を作成・実行し、Def 種別ごとの日本語カバレッジ率・英語残存候補一覧を `work\codex-terra-wave15\691a-DefTranslationCoverageReport.md` に出力してください。'
        TaskB='`Audit-FullDefTranslationCoverage_Wave15.ps1` の合成 XML（翻訳済＋未翻訳）セルフテストを実行し、`work\codex-terra-wave15\691b-Verification.md` に出力。'
    },
    @{
        Id=692; Title='セーブ互換回帰マトリクス自動監査 Tools\Audit-SaveSchemaEvolution_Wave15.ps1'
        TaskA='`Source\`（読み取り専用）の全 Scribe キー台帳と `work\stage2-legacy-save-1219\`・`work\stage5-scenarios-1219\` の検証証拠を突合する `Tools\Audit-SaveSchemaEvolution_Wave15.ps1` を作成・実行し、`work\codex-terra-wave15\692a-SaveSchemaEvolutionMatrix.md` に出力してください。'
        TaskB='`Audit-SaveSchemaEvolution_Wave15.ps1` のセルフテストを実行し、`work\codex-terra-wave15\692b-Verification.md` に出力。'
    }
)

foreach ($p in $part3) {
    $id = $p.Id; $tagA = "${id}a"; $tagB = "${id}b"
    Write-PromptFile $tagA ("=== Inheritance Sphere Codex Terra Wave 15 Batch $tagA ===`n`nタスク（$($p.Title)）：`n$($p.TaskA)`n`n" + (Get-TerraRules $tagA))
    Write-PromptFile $tagB ("=== Inheritance Sphere Codex Terra Wave 15 Batch $tagB ===`n`nタスク（$($p.Title) 検証）：`n$($p.TaskB)`n`n" + (Get-TerraRules $tagB))
}

# ==============================================================================
# PART 4 (693..695): Sequential Tail (6 batches -> Total 60 batches: 666a..695b)
# ==============================================================================
$tail = @(
    @{ Tag='693a'; Title='Wave 15 新規 10 単体テスト一括マスターランナー実行（10/10 PASS）'; Body='`Tests\Batch674`〜`Tests\Batch683` の全 10 テストを `/langversion:5 /warnaserror+` で個別ビルド・実行・集計する `Tools\Run-Wave15AllPureTests.ps1` を作成・実行し、10/10 PASS と総アサーション数を `work\codex-terra-wave15\693a-Wave15PureTestsSummary.md` に出力してください。' },
    @{ Tag='693b'; Title='Wave 15 単体テストランナー異常系セルフテスト'; Body='`Tools\Run-Wave15AllPureTests.ps1` が意図的 FAIL テストを 100% 検出して非ゼロ終了することを検証し `work\codex-terra-wave15\693b-Verification.md` に出力してください。' },
    @{ Tag='694a'; Title='Wave 15 全 8 XML パック(328対訳)＋4 多言語パック＋ReleaseHub 一括マスター検証'; Body='`work\codex-terra-wave15\xml-packs\*.xml`（16 ファイル）・`Docs\CommunityKit\Locales\*.xml`（4 ファイル）・`Tools\ReleaseHub\test-releasehub.js` を一括検証する `Tools\Run-Wave15AllContentVerifiers.ps1` を作成・実行し、`work\codex-terra-wave15\694a-Wave15ContentMasterSummary.md` に出力してください。' },
    @{ Tag='694b'; Title='Wave 15 コンテンツ一括検証の根拠照合'; Body='`694a-Wave15ContentMasterSummary.md` の全ファイル実在・キー件数・PASS 根拠を照合し `work\codex-terra-wave15\694b-Verification.md` に出力してください。' },
    @{ Tag='695a'; Title='Wave 15 全 60 バッチ成果物 SHA-256 台帳作成'; Body='Wave 15（666a〜694b）の全成果物パスと SHA-256 台帳を `work\codex-terra-wave15\695a-Wave15AssetIndex.md` に出力してください。' },
    @{ Tag='695b'; Title='Wave 15 最終総括レポート作成'; Body='Wave 15 全 60 バッチの完了率・新規 328 日英 Keyed・4 多言語スターター・10 新規モデル/テスト・ReleaseHub の成果を `work\codex-terra-wave15\695b-Wave15FinalSummary.md` に簡潔に総括してください。' }
)

foreach ($t in $tail) {
    Write-PromptFile $t.Tag ("=== Inheritance Sphere Codex Terra Wave 15 Batch $($t.Tag) ===`n`nタスク（$($t.Title)）：`n$($t.Body)`n`n" + (Get-TerraRules $t.Tag))
}

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt').Count
Write-Host "WAVE15_TERRA_PROMPTS_READY count=$count dir=$SprintDir"
