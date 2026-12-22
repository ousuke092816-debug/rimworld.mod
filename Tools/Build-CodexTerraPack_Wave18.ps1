[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-terra-wave18'
)

$ErrorActionPreference = 'Stop'
foreach ($d in @(
    $SprintDir,
    'C:\Inheritance\Docs\CommunityKit\Locales',
    'C:\Inheritance\Docs\CommunityKit\StoreCopy',
    'C:\Inheritance\Tools\ScenarioQuiz',
    'C:\Inheritance\Tools\CheatSheet',
    'C:\Inheritance\Tools\AudioPipeline'
)) {
    if (-not (Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null }
}

function Write-PromptFile([string]$tag, [string]$body) {
    Set-Content -LiteralPath (Join-Path $SprintDir ("prompt-$tag.txt")) -Value $body -Encoding UTF8
}

function Get-TerraRules([string]$tag) {
    return @"
【厳守制約（C:\Inheritance / gpt-6.1-terra high / Wave 18 並列セーフ・Stage 9 & Wave 16 Astra 同時稼働中）】
- C# 5 厳守（/langversion:5・/warnaserror+）。文字列補間(`$""`), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（文書・XML・ガイドへ記載禁止。コード上の拒否検証のみ許可）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準 10 用語を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。簡体字中国語は 1 文字も使用禁止。
- 【同時稼働ロック（絶対触らないこと）】：
  裏で Stage 9（実機 TPS 最適化）・Wave 16（Astra パック）が稼働中のため、以下は変更・作成禁止：
  - 既存の Source\*\RimWorld17*.cs および既存 pure model（764a〜773a の新規 1 ファイル作成のみ許可）
  - Tools\ReviewedContent\ / Tools\Stage-Mod175036.ps1 / Tools\Enrich-StagedContent175037.ps1 / Tools\Build-ReleasePackage175037.ps1 / Tools\UiPreview\
  - Docs\CurrentStatus.md / Docs\ContextSummary.md / Docs\Release\ / Docs\DesignDeep\
  - Mods\ / Build\Build-1.7.ps1 / Tests\PureTests\ / Tests\*Smoke\ / work\staging-mods-175036\ / work\native-smoke-175036\ / work\release-package-175037\ / work\codex-astra-wave16\ / work\local-strata-batch*
- RimWorld.exe の起動は行わないこと。テストランナーは失敗時に必ず非ゼロ終了すること。
"@
}

# ==============================================================================
# PART 1 (756..763): Expand ALL 8 Community Locales by +200 Keyed UI/Gameplay Entries Each (1,600 keys!)
# ==============================================================================
$extLocales = @(
    @{ Id=756; Code='ChineseTraditional';  File='ChineseTraditional_Extended200.xml';  Label='繁體中文（簡体字 0 厳守）' },
    @{ Id=757; Code='Korean';              File='Korean_Extended200.xml';              Label='韓国語（Korean）' },
    @{ Id=758; Code='German';              File='German_Extended200.xml';              Label='ドイツ語（German）' },
    @{ Id=759; Code='French';              File='French_Extended200.xml';              Label='フランス語（French）' },
    @{ Id=760; Code='Spanish';             File='Spanish_Extended200.xml';             Label='スペイン語（Spanish）' },
    @{ Id=761; Code='Russian';             File='Russian_Extended200.xml';             Label='ロシア語（Russian）' },
    @{ Id=762; Code='Italian';             File='Italian_Extended200.xml';             Label='イタリア語（Italian）' },
    @{ Id=763; Code='PortugueseBrazilian'; File='PortugueseBrazilian_Extended200.xml'; Label='ブラジルポルトガル語（PortugueseBrazilian）' }
)

foreach ($el in $extLocales) {
    $id = $el.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $outXml = "Docs\CommunityKit\Locales\$($el.File)"
    Write-PromptFile $tagA ("=== Inheritance Sphere Codex Terra Wave 18 Batch $tagA ===`n`nタスク（多言語拡張 +200 キー生成：$($el.Label)）：`n`Tools\ReviewedContent\` および `work\staging-mods-175036\` の英語 Keyed XML（読み取り専用）から、既存の `Docs\CommunityKit\Locales\*_Core100.xml` に未収録の重要 200 キー（キー名昇順で先頭 200 件の決定論選出、全 8 言語で同一 200 キー集合を使うこと）を自然な $($el.Label) へ翻訳した `<LanguageData>` XML を ``$outXml`` に生成してください（厳密 200 キー・既存 Core100 と重複 0・プレースホルダ一致・簡体字 0・Anomaly 0・System.Xml パース合格）。`n`n" + (Get-TerraRules $tagA))
    Write-PromptFile $tagB ("=== Inheritance Sphere Codex Terra Wave 18 Batch $tagB ===`n`nタスク（多言語拡張 +200 キー検証：$($el.Label)）：`n``$outXml`` を自動検証し、厳密 200 キー・Core100 と重複 0・プレースホルダ一致・System.Xml（DTD 禁止）パース・簡体字 0・Anomaly 0 を確認して ``work\codex-terra-wave18\${tagB}-Verification.md`` に出力してください（不備があれば修正して PASS）。`n`n" + (Get-TerraRules $tagB))
}

# ==============================================================================
# PART 2 (764..773): 10 Brand-New Pure C# 5 Deep Compat / Art / Endgame Models + 10 Unit Tests
# ==============================================================================
$models = @(
    @{ Id=764; Layer='Core';   Ns='Inheritance.Core';   Class='HarAlienRaceGraphicsCompatModel';          Theme='HAR（Humanoid Alien Races）の drawSize・crownType・頭/体オフセット・服フィット許容範囲検証モデル' },
    @{ Id=765; Layer='Core';   Ns='Inheritance.Core';   Class='CombatExtendedAmmoAndArmorPenModel';       Theme='Combat Extended 互換の RHA/MPa 装甲貫通・弾薬口径マッピング（6 文化装備＆還元群 8 ユニット）モデル' },
    @{ Id=766; Layer='Core';   Ns='Inheritance.Core';   Class='ModConfigXmlBackupAndRollbackModel';       Theme='ModsConfig/Prefs の安全バックアップ・SHA-256 照合・障害時ロールバック契約モデル' },
    @{ Id=767; Layer='World';  Ns='Inheritance.World';  Class='WorldMapZoomLodAndLabelCullModel';         Theme='ワールドマップ 24 都市ラベル重なり回避＆ズーム段階 LOD カリング計算モデル' },
    @{ Id=768; Layer='World';  Ns='Inheritance.World';  Class='MultiFrontSwarmThreatAllocationModel';     Theme='同時多発都市包囲時の還元群圧力配分・AI 防衛隊割当＆救援トリアージモデル' },
    @{ Id=769; Layer='World';  Ns='Inheritance.World';  Class='SixCultureDiplomaticGiftValuationModel';   Theme='6 文化別贈り物好感度倍率・逓減曲線・友好上限クランプ計算モデル' },
    @{ Id=770; Layer='World';  Ns='Inheritance.World';  Class='SeasonalMigrationAndPilgrimageFlowModel';  Theme='24 都市ランドマークへの季節巡礼キャラバン流入・奉納・文化交流ポイントモデル' },
    @{ Id=771; Layer='Colony'; Ns='Inheritance.Colony'; Class='ColonistCulturalTraitSynergyModel';        Theme='6 文化性格/バックストーリー相性行列・調和ムード＆作業効率上限モデル' },
    @{ Id=772; Layer='Colony'; Ns='Inheritance.Colony'; Class='DelegatedSiteSpecializationRespecModel';   Theme='委任拠点専門変更クールダウン・再訓練コスト・Tier 部分維持計算モデル' },
    @{ Id=773; Layer='Colony'; Ns='Inheritance.Colony'; Class='ColonyArtifactDisplayAndMuseumBonusModel'; Theme='18 名工家宝の展示部屋美観・威信キャップ・文化収集ボーナス計算モデル' }
)

foreach ($m in $models) {
    $id = $m.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $modelPath = "Source\$($m.Layer)\$($m.Class).cs"
    $testFile = "Tests\Batch$id\$($m.Class)Tests.cs"
    $rulesA = Get-TerraRules $tagA; $rulesB = Get-TerraRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Codex Terra Wave 18 Batch $tagA ===

タスク（単体純粋 C# 5 モデル本実装）：
新規ファイル ``$modelPath``（名前空間 ``$($m.Ns)``）を完全実装してください（既存ファイルは一切変更しないこと）。
要件：
- 対象テーマ：$($m.Theme)
- RimWorld / Unity 名前空間非依存、不変スナップショット、厳密入力検証（null/空/範囲外/重複/対象外 DLC 拒否）、System.Xml 正規化ラウンドトリップ（DTD 禁止・XmlResolver null）＆SHA-256 整合ダイジェストを実装すること。
- 単体厳格コンパイル確認：
  C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /target:library /langversion:5 /warnaserror+ /r:System.Xml.dll /out:C:\Inheritance\work\codex-terra-wave18\model-$tagA.dll C:\Inheritance\$modelPath

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Codex Terra Wave 18 Batch $tagB ===

タスク（単体網羅テスト作成＆実実行）：
``$modelPath`` に対する独立 C# 5 テスト ``$testFile`` を作成・ビルド・実行し、40+ アサーション・0 failed を確認してください。
- 実行コマンド：
  C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /target:exe /langversion:5 /warnaserror+ /r:System.Xml.dll /out:C:\Inheritance\work\codex-terra-wave18\test-$tagB.exe C:\Inheritance\$modelPath C:\Inheritance\$testFile
  C:\Inheritance\work\codex-terra-wave18\test-$tagB.exe

$rulesB
"@
}

# ==============================================================================
# PART 3 (774..782): Scenario Quiz, CheatSheet, Audio Scaffold, Multilingual Store Copy & Save Bloat Audit
# ==============================================================================
$part3 = @(
    @{
        Id=774; Title='ブラウザ 8 シナリオ＆6 文化診断クイズ Tools\ScenarioQuiz\index.html 構築'
        TaskA='プレイスタイル 6 問に答えると最適なシナリオ（8 種）と推奨文化（6 種）・難易度プリセットを提案してくれるゼロサーバー HTML アプリ `Tools\ScenarioQuiz\index.html`（JA/EN 即時切替・外部 CDN ゼロ・簡体字 0・Anomaly 0）を構築してください。'
        TaskB='`Tools\ScenarioQuiz\index.html` を Node 擬似 DOM で検証する `Tools\ScenarioQuiz\test-quiz.js` を作成・実行し、全回答分岐→全 8 シナリオ到達可能・JA/EN 切替・例外 0 を確認して `work\codex-terra-wave18\774b-Verification.md` に出力。'
    },
    @{
        Id=775; Title='Wave 17 753b 終了コード修正（失敗時非ゼロ終了の完全修復）'
        TaskA='Wave 17 `753b-Verification.md` で指摘されたテストランナー（存在パスを確認して修正）の意図的 FAIL 時終了コード 0 バグを修正し、正常 10/10 は exit 0、意図的 FAIL 注入時は必ず非ゼロ終了することを実実行で確認し `work\codex-terra-wave18\775a-Wave17RunnerFixReport.md` に出力してください。'
        TaskB='修正後のランナーを正常系＆異常系で独立再検証し、`work\codex-terra-wave18\775b-Verification.md` に出力。'
    },
    @{
        Id=776; Title='全 Wave 統合純粋単体テストマスターランナー Tools\Run-AllWavesPureTestsMaster_Wave18.ps1'
        TaskA='Wave 6〜18 の全独立純粋単体テスト（`Tests\Batch242..271`, `282..311`, `322..366`, `645..654`, `674..683`, `737..746`, `764..773`）を自動発見・個別 `/langversion:5 /warnaserror+` ビルド・実行・集計し、1 件でも FAIL/欠落があれば確実に非ゼロ終了する `Tools\Run-AllWavesPureTestsMaster_Wave18.ps1` を作成してください（実行は `783a` 後の `784a` または今あるスイートで試走）。'
        TaskB='`Tools\Run-AllWavesPureTestsMaster_Wave18.ps1` の異常系（意図的 FAIL 注入→非ゼロ終了）セルフテストを実行し、`work\codex-terra-wave18\776b-Verification.md` に出力。'
    },
    @{
        Id=777; Title='最終オーディオ投入用自動化検証スクリプト Tools\AudioPipeline\Verify-AudioAssetsReady.ps1'
        TaskA='`Docs\DesignDeep\05_AudioAndMusicDirectionSpec.md`（存在時、読み取り専用）に基づき、将来追加する 6 文化 BGM・還元群効果音・UI 効果音（`.ogg`/`.wav`）のフォーマット検査・ファイル名規約検査・`SoundDef` XML テンプレート生成を行う `Tools\AudioPipeline\Verify-AudioAssetsReady.ps1` を作成してください。'
        TaskB='一時ダミー `.wav`（正常＋壊れファイル）に対して `Verify-AudioAssetsReady.ps1` を実実行し、正常 PASS・異常 FAIL を確認して `work\codex-terra-wave18\777b-Verification.md` に出力。'
    },
    @{
        Id=778; Title='Steam Workshop 多言語ストア紹介文キット(1/2)：繁體中文（簡体字 0）＆韓国語'
        TaskA='現行 v0.4.18〜v0.5.0 RC の実装仕様と 100% 一致する Steam Workshop ストア紹介文（BBCode）を `Docs\CommunityKit\StoreCopy\SteamWorkshop_TC.md`（簡体字 0 厳守）と `SteamWorkshop_KO.md` に作成してください（Anomaly 0）。'
        TaskB='上記 2 ファイルの BBCode 閉じタグ整合・簡体字 0・Anomaly 0 を自動検証し `work\codex-terra-wave18\778b-Verification.md` に出力。'
    },
    @{
        Id=779; Title='Steam Workshop 多言語ストア紹介文キット(2/2)：ドイツ語＆フランス語'
        TaskA='現行実装仕様と 100% 一致する Steam Workshop ストア紹介文（BBCode）を `Docs\CommunityKit\StoreCopy\SteamWorkshop_DE.md` と `SteamWorkshop_FR.md` に作成してください（Anomaly 0）。'
        TaskB='上記 2 ファイルの BBCode 閉じタグ整合・Anomaly 0 を自動検証し `work\codex-terra-wave18\779b-Verification.md` に出力。'
    },
    @{
        Id=780; Title='印刷対応 1 ページ攻略チートシート Tools\CheatSheet\index.html 構築'
        TaskA='6 文化比較・16 ゼノタイプ代謝（-2..0）・24 都市首都＆特産・還元群 8 ユニット弱点・全 29 UI ショートカットを 1 ページで見渡せる印刷対応 HTML チートシート `Tools\CheatSheet\index.html`（JA/EN 切替・外部 CDN 0・簡体字 0・Anomaly 0）を構築してください。'
        TaskB='`Tools\CheatSheet\index.html` を Node 擬似 DOM で検証する `Tools\CheatSheet\test-cheatsheet.js` を作成・実行し、`work\codex-terra-wave18\780b-Verification.md` に出力。'
    },
    @{
        Id=781; Title='統合ランチャー Tools\ReleaseHub\index.html へ ScenarioQuiz・CheatSheet・8 言語キットを接続更新'
        TaskA='`Tools\ReleaseHub\index.html` に `Tools\ScenarioQuiz\index.html`・`Tools\CheatSheet\index.html`・`Docs\CommunityKit\Locales\`・`Docs\CommunityKit\StoreCopy\` へのカードリンクを追加し、既存機能を壊さず更新してください。'
        TaskB='`Tools\ReleaseHub\test-releasehub.js` を更新・実実行して全相対リンク実在・JA/EN 切替・例外 0 を確認し `work\codex-terra-wave18\781b-Verification.md` に出力。'
    },
    @{
        Id=782; Title='セーブサイズ＆XML 肥大化監査ツール Tools\Audit-SaveSizeAndBloat_Wave18.ps1 作成・実実行'
        TaskA='`work\stage2-legacy-save-1219\`・`work\stage5-scenarios-1219\`・`work\stage6-swarm-1219\` 内の既存実機 `.rws`（読み取り専用）を `System.Xml`（DTD 禁止）で解析し、継承圏 61+ コンポーネントのセーブ占有バイト比率・上限なし配列膨張の有無を計測する `Tools\Audit-SaveSizeAndBloat_Wave18.ps1` を作成・実実行して `work\codex-terra-wave18\782a-SaveBloatAuditReport.md` に出力してください。'
        TaskB='`Audit-SaveSizeAndBloat_Wave18.ps1` の合成膨張 `.rws`＋DTD 拒否セルフテストを実行し `work\codex-terra-wave18\782b-Verification.md` に出力。'
    }
)

foreach ($p in $part3) {
    $id = $p.Id; $tagA = "${id}a"; $tagB = "${id}b"
    Write-PromptFile $tagA ("=== Inheritance Sphere Codex Terra Wave 18 Batch $tagA ===`n`nタスク（$($p.Title)）：`n$($p.TaskA)`n`n" + (Get-TerraRules $tagA))
    Write-PromptFile $tagB ("=== Inheritance Sphere Codex Terra Wave 18 Batch $tagB ===`n`nタスク（$($p.Title) 検証）：`n$($p.TaskB)`n`n" + (Get-TerraRules $tagB))
}

# ==============================================================================
# PART 4 (783..785): Sequential Tail (6 batches -> Total 60 batches: 756a..785b)
# ==============================================================================
$tail = @(
    @{ Tag='783a'; Title='Wave 18 新規 10 単体テスト一括実行（10/10 PASS・失敗時非ゼロ終了）'; Body='`Tests\Batch764`〜`Tests\Batch773` の全 10 テストを `/langversion:5 /warnaserror+` で一括ビルド・実行・集計し `work\codex-terra-wave18\783a-Wave18PureTestsSummary.md` に出力してください（失敗時は必ず exit 1）。' },
    @{ Tag='783b'; Title='Wave 18 単体テストランナー異常系セルフテスト'; Body='`783a` ランナーが意図的 FAIL テストで確実に非ゼロ終了することを検証し `work\codex-terra-wave18\783b-Verification.md` に出力してください。' },
    @{ Tag='784a'; Title='全 8 拡張言語(+1,600キー)＋全ブラウザポータル(Quiz/CheatSheet/ReleaseHub)横断検証'; Body='`Docs\CommunityKit\Locales\*_Extended200.xml`（8 言語×200＝1,600 キー）と `ScenarioQuiz`・`CheatSheet`・`ReleaseHub` を一括検証し `work\codex-terra-wave18\784a-Wave18ContentMasterSummary.md` に出力してください。' },
    @{ Tag='784b'; Title='横断検証レポートの根拠照合'; Body='`784a-Wave18ContentMasterSummary.md` の全ファイル実在・キー一致・PASS 根拠を照合し `work\codex-terra-wave18\784b-Verification.md` に出力してください。' },
    @{ Tag='785a'; Title='Wave 18 全 60 バッチ成果物 SHA-256 台帳作成'; Body='Wave 18 全成果物のパスと SHA-256 台帳を `work\codex-terra-wave18\785a-Wave18AssetIndex.md` に出力してください。' },
    @{ Tag='785b'; Title='Wave 18 最終総括レポート作成'; Body='Wave 18 全 60 バッチ（8 言語計 2,400 キー到達・10 新規モデル/テスト・Quiz/CheatSheet/ReleaseHub・セーブ肥大監査）の成果を `work\codex-terra-wave18\785b-Wave18FinalSummary.md` に簡潔に総括してください。' }
)

foreach ($t in $tail) {
    Write-PromptFile $t.Tag ("=== Inheritance Sphere Codex Terra Wave 18 Batch $($t.Tag) ===`n`nタスク（$($t.Title)）：`n$($t.Body)`n`n" + (Get-TerraRules $t.Tag))
}

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt').Count
Write-Host "WAVE18_TERRA_PROMPTS_READY count=$count dir=$SprintDir"
