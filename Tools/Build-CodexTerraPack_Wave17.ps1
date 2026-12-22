[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-terra-wave17'
)

$ErrorActionPreference = 'Stop'
foreach ($d in @(
    $SprintDir,
    (Join-Path $SprintDir 'challenge-xml'),
    'C:\Inheritance\Docs\CommunityKit\Locales'
)) {
    if (-not (Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null }
}

function Write-PromptFile([string]$tag, [string]$body) {
    Set-Content -LiteralPath (Join-Path $SprintDir ("prompt-$tag.txt")) -Value $body -Encoding UTF8
}

function Get-TerraRules([string]$tag) {
    return @"
【厳守制約（C:\Inheritance / gpt-6.1-terra high / Wave 17 並列セーフ・Stage 8〜9 & Wave 16 同時稼働中）】
- C# 5 厳守（/langversion:5・/warnaserror+）。文字列補間(`$""`), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（文書・XML・ガイドへ記載禁止。コード上の拒否検証のみ許可）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準 10 用語を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。簡体字中国語は 1 文字も使用禁止。
- 【同時稼働ロック（絶対触らないこと）】：
  裏で Stage 8〜9（実機検証）・Wave 16（Astra パック）が稼働中のため、以下は変更・作成禁止：
  - 既存の Source\*\RimWorld17*.cs および既存 pure model（737a〜746a の新規 1 ファイル作成のみ許可）
  - Tools\ReviewedContent\ / Tools\Stage-Mod175036.ps1 / Tools\Enrich-StagedContent175037.ps1 / Tools\Build-ReleasePackage175037.ps1 / Docs\CurrentStatus.md / Docs\ContextSummary.md / Docs\Release\ / Docs\DesignDeep\
  - Mods\ / Build\Build-1.7.ps1 / Tests\PureTests\ / Tests\*Smoke\ / work\staging-mods-175036\ / work\native-smoke-175036\ / work\release-package-175037\ / work\codex-astra-wave16\
- RimWorld.exe の起動は行わないこと。必ず成果物の実生成・実実行・PASS 確認まで完遂すること。
"@
}

# ==============================================================================
# PART 1 (731..736): Complete Missing 2 Locales (KO/DE) + 4 More Global Community Locales (ES/RU/IT/PT-BR)
# ==============================================================================
$locales = @(
    @{ Id=731; Code='Korean';              File='Korean_Core100.xml';              Label='韓国語（Korean：Wave 15 欠落補完）' },
    @{ Id=732; Code='German';              File='German_Core100.xml';              Label='ドイツ語（German：Wave 15 欠落補完）' },
    @{ Id=733; Code='Spanish';             File='Spanish_Core100.xml';             Label='スペイン語（Spanish）' },
    @{ Id=734; Code='Russian';             File='Russian_Core100.xml';             Label='ロシア語（Russian）' },
    @{ Id=735; Code='Italian';             File='Italian_Core100.xml';             Label='イタリア語（Italian）' },
    @{ Id=736; Code='PortugueseBrazilian'; File='PortugueseBrazilian_Core100.xml'; Label='ブラジルポルトガル語（PortugueseBrazilian）' }
)

foreach ($loc in $locales) {
    $id = $loc.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $outXml = "Docs\CommunityKit\Locales\$($loc.File)"
    Write-PromptFile $tagA ("=== Inheritance Sphere Codex Terra Wave 17 Batch $tagA ===`n`nタスク（多言語スターター 100 コア UI キー生成：$($loc.Label)）：`n既存の `Docs\CommunityKit\Locales\ChineseTraditional_Core100.xml` または `French_Core100.xml`（読み取り専用）と同一の 100 UI キー集合に対し、自然な $($loc.Label) 訳の `<LanguageData>` XML を ``$outXml`` に生成してください（厳密 100 キー・プレースホルダ `{0}` 等完全一致・Anomaly 語 0・簡体字 0・System.Xml パース合格）。`n`n" + (Get-TerraRules $tagA))
    Write-PromptFile $tagB ("=== Inheritance Sphere Codex Terra Wave 17 Batch $tagB ===`n`nタスク（多言語スターター検証：$($loc.Label)）：`n``$outXml`` を自動検証し、厳密 100 キー・既存基準キーと 100% 一致・プレースホルダ一致・System.Xml（DTD 禁止）パース・Anomaly 0 を確認して ``work\codex-terra-wave17\${tagB}-Verification.md`` に出力してください（不備があれば修正して PASS）。`n`n" + (Get-TerraRules $tagB))
}

# ==============================================================================
# PART 2 (737..746): 10 Pure C# 5 Contract Models Directly Encoding Wave 13 P0 Hotfixes & Balance Math + 10 Unit Tests
# ==============================================================================
$models = @(
    @{ Id=737; Layer='World';  Ns='Inheritance.World';  Class='DistrictReturnAndMapPreservationContractModel'; Theme='Wave 13 P0 A01/A02 契約：地区退出時の派遣者・携行者帰還検証、失敗時の地図/サイト保全、空きタイル枯渇時の入場拒否モデル' },
    @{ Id=738; Layer='Core';   Ns='Inheritance.Core';   Class='AtomicSilverPaymentAndReservationModel';        Theme='Wave 13 P0 B02/B03 契約：本拠地 ID 固定・分割直前所属/禁止/予約検査・全額確保まで破棄 0・失敗時原物返却モデル' },
    @{ Id=739; Layer='Core';   Ns='Inheritance.Core';   Class='IdempotentOperationIdAndReplayGuardModel';      Theme='Wave 13 P1 B01・決済冪等契約：64bit 単調採番再開・操作 ID 重複拒否・通知失敗時履歴不変・受付不明時自動再送 0 モデル' },
    @{ Id=740; Layer='World';  Ns='Inheritance.World';  Class='RefugeeAndDiplomacyRateLimitContractModel';     Theme='Wave 13 P0 A07/A08/A09 契約：外交 5 の倍数日共通判定・未読 2 件未満制限・避難船団 1 日 1 件＆未決中停止・偵察 10 日 CD モデル' },
    @{ Id=741; Layer='World';  Ns='Inheritance.World';  Class='LossMercyRaidSuppressionContractModel';         Theme='Wave 13 Balance #1 契約：直近 60,000 tick に別人 2 名以上喪失時、180,000 tick 未満の敵襲/還元群を抑止（ちょうど 180,000 は許可）モデル' },
    @{ Id=742; Layer='World';  Ns='Inheritance.World';  Class='EarlyToEndgameSwarmScalingContractModel';       Theme='Wave 13 Balance #2 契約：入植者 6 人以下 0.425 倍〜18 人以上 0.775 倍線形補間＆初 2 年間上限キャップ（4 人耐性 5＝854 点）モデル' },
    @{ Id=743; Layer='Colony'; Ns='Inheritance.Colony'; Class='DelegatedOutpostRoiAndSuspensionModel';         Theme='Wave 13 Balance #3 契約：休止拠点の発送前停止・Tier 1/2/3 各 100/135/175% 産出＆回収期間計算・非農業維持食料 D=(32*p+99)/100 モデル' },
    @{ Id=744; Layer='World';  Ns='Inheritance.World';  Class='CrossCultureDeliveryTaxAndCooldownModel';       Theme='Wave 13 Balance #4 契約：配送専用税 10%＋送料 2%・異文化最低 1 日・納品後 5 日停止・6 文化 5 日純益上限 510 銀（裁定黒字 0）モデル' },
    @{ Id=745; Layer='World';  Ns='Inheritance.World';  Class='SixNationDynamicPeaceWarEquilibriumModel';      Theme='Wave 13 Balance #7 契約：同盟 45〜75 日・満了後 30 日不可侵・同時交戦 2 組以下・各国 3〜5 都市均衡モデル' },
    @{ Id=746; Layer='World';  Ns='Inheritance.World';  Class='HomeVictoryRelaxationCurveContractModel';       Theme='Wave 13 Balance #8 契約：第 5 段階最短 180 日・302 日目から緩和開始・300/301/302/480 日＝700/700/699/575 点（既達成不取消）モデル' }
)

foreach ($m in $models) {
    $id = $m.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $modelPath = "Source\$($m.Layer)\$($m.Class).cs"
    $testFile = "Tests\Batch$id\$($m.Class)Tests.cs"
    $rulesA = Get-TerraRules $tagA; $rulesB = Get-TerraRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Codex Terra Wave 17 Batch $tagA ===

タスク（Wave 13 P0/バランス契約 純粋 C# 5 モデル本実装）：
新規ファイル ``$modelPath``（名前空間 ``$($m.Ns)``）を完全実装してください（既存ファイルは一切変更しないこと）。
要件：
- 対象契約：$($m.Theme)
- RimWorld / Unity 名前空間非依存、不変スナップショット、厳密入力検証（null/範囲外/重複/対象外 DLC 拒否）、System.Xml 正規化ラウンドトリップ（DTD 禁止・XmlResolver null）＆SHA-256 ダイジェストを実装すること。
- 単体厳格コンパイル（0 warnings / 0 errors）確認：
  C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /target:library /langversion:5 /warnaserror+ /r:System.Xml.dll /out:C:\Inheritance\work\codex-terra-wave17\model-$tagA.dll C:\Inheritance\$modelPath

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Codex Terra Wave 17 Batch $tagB ===

タスク（単体網羅テスト作成＆実実行）：
``$modelPath`` に対する独立 C# 5 テスト ``$testFile`` を作成・ビルド・実行し、40+ アサーション・0 failed を確認してください。
- 実行コマンド：
  C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /target:exe /langversion:5 /warnaserror+ /r:System.Xml.dll /out:C:\Inheritance\work\codex-terra-wave17\test-$tagB.exe C:\Inheritance\$modelPath C:\Inheritance\$testFile
  C:\Inheritance\work\codex-terra-wave17\test-$tagB.exe

$rulesB
"@
}

# ==============================================================================
# PART 3 (747..752): 6 Post-Launch Challenge Scenario & Endgame Event XML Packs (JA/EN)
# ==============================================================================
$challenges = @(
    @{ Id=747; Slug='Challenge01_SwarmLastStand';     Title='チャレンジシナリオ候補 1：還元群最終防衛線（JA/EN XML）'; Scope='辺境要塞から大還元床を迎え撃つ高難度チャレンジ ScenarioDef 候補＋日英 20 Keyed（簡体字 0・Anomaly 0）' },
    @{ Id=748; Slug='Challenge02_LoneNomadHeir';      Title='チャレンジシナリオ候補 2：孤独な継ぎ手の巡礼（1人開始・JA/EN XML）'; Scope='入植者 1 名で 24 都市を巡り仲間を集める巡礼チャレンジ ScenarioDef 候補＋日英 20 Keyed' },
    @{ Id=749; Slug='Challenge03_SixNationMerchant';  Title='チャレンジシナリオ候補 3：六国大商会の和平交易（JA/EN XML）'; Scope='戦闘を抑え 6 国家条約と交易網で《この星の家》を目指す平和商隊チャレンジ候補＋日英 20 Keyed' },
    @{ Id=750; Slug='Challenge04_OrbitalRuinHunters'; Title='チャレンジシナリオ候補 4：空標軌道遺跡調査団（Odyssey 対応・JA/EN XML）'; Scope='空標文化中心で古代軌道リレーと 6 文化遺跡を走査する探検チャレンジ候補＋日英 20 Keyed（0-DLC フォールバック対応）' },
    @{ Id=751; Slug='Challenge05_CenturyDynasty';     Title='チャレンジシナリオ候補 5：百年継承王朝（世代交代特化・JA/EN XML）'; Scope='師弟継承・家宝・追悼碑・世代交代に焦点を当てた長期キャンペーン候補＋日英 20 Keyed' },
    @{ Id=752; Slug='Challenge06_SixCulturesUnited';  Title='チャレンジシナリオ候補 6：六文化同盟・大合同都市（JA/EN XML）'; Scope='6 文化 6 種族すべてが初日から共闘し全 24 都市との協調を目指すグランドチャレンジ候補＋日英 20 Keyed' }
)

foreach ($ch in $challenges) {
    $id = $ch.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $base = "work\codex-terra-wave17\challenge-xml\${tagA}-$($ch.Slug)"
    Write-PromptFile $tagA ("=== Inheritance Sphere Codex Terra Wave 17 Batch $tagA ===`n`nタスク（$($ch.Title)）：`n``${base}_Defs.xml``・``${base}_Keyed_JA.xml``・``${base}_Keyed_EN.xml`` を生成してください。`n対象：$($ch.Scope)`n要件：System.Xml（DTD 禁止）パース合格・JA/EN 厳密 20 キー一致・簡体字 0・Anomaly 0・正準 10 用語厳守・既存 defName/キー衝突 0。`n`n" + (Get-TerraRules $tagA))
    Write-PromptFile $tagB ("=== Inheritance Sphere Codex Terra Wave 17 Batch $tagB ===`n`nタスク（$($ch.Title) 検証）：`n``${base}_*.xml`` の System.Xml パース・JA/EN 20 キー一致・簡体字 0・Anomaly 0・衝突 0 を検証し ``work\codex-terra-wave17\${tagB}-Verification.md`` に出力してください。`n`n" + (Get-TerraRules $tagB))
}

# ==============================================================================
# PART 4 (753..755): Sequential Tail (6 batches -> Total 50 batches: 731a..755b)
# ==============================================================================
$tail = @(
    @{ Tag='753a'; Title='Wave 17 新規 10 単体テスト一括マスター実行（10/10 PASS）'; Body='`Tests\Batch737`〜`Tests\Batch746` の全 10 テストを `/langversion:5 /warnaserror+` で一括ビルド・実行・集計し `work\codex-terra-wave17\753a-Wave17PureTestsSummary.md` に出力してください。' },
    @{ Tag='753b'; Title='Wave 17 単体テストランナー異常系セルフテスト'; Body='`753a` ランナーが意図的 FAIL テストを 100% 検出し非ゼロ終了することを検証して `work\codex-terra-wave17\753b-Verification.md` に出力してください。' },
    @{ Tag='754a'; Title='全 8 多言語スターター（TC/KO/DE/FR/ES/RU/IT/PT-BR）＋6 チャレンジパック横断マスター検証'; Body='`Docs\CommunityKit\Locales\*_Core100.xml`（全 8 言語＝800 キー）と `work\codex-terra-wave17\challenge-xml\*.xml`（6 チャレンジ）を一括検査し、`work\codex-terra-wave17\754a-LocalesAndChallengesMasterSummary.md` に出力してください（8/8 言語＋6/6 チャレンジ全 PASS 確認）。' },
    @{ Tag='754b'; Title='横断マスター検証の根拠照合'; Body='`754a-LocalesAndChallengesMasterSummary.md` の全ファイル実在・キー一致・PASS 根拠を照合し `work\codex-terra-wave17\754b-Verification.md` に出力してください。' },
    @{ Tag='755a'; Title='Wave 17 全 50 バッチ成果物 SHA-256 台帳作成'; Body='Wave 17 全成果物のパスと SHA-256 台帳を `work\codex-terra-wave17\755a-Wave17AssetIndex.md` に出力してください。' },
    @{ Tag='755b'; Title='Wave 17 最終総括レポート作成'; Body='Wave 17 全 50 バッチ（8 言語スターター・10 契約モデル/テスト・6 チャレンジ XML）の成果を `work\codex-terra-wave17\755b-Wave17FinalSummary.md` に簡潔に総括してください。' }
)

foreach ($t in $tail) {
    Write-PromptFile $t.Tag ("=== Inheritance Sphere Codex Terra Wave 17 Batch $($t.Tag) ===`n`nタスク（$($t.Title)）：`n$($t.Body)`n`n" + (Get-TerraRules $t.Tag))
}

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt').Count
Write-Host "WAVE17_TERRA_PROMPTS_READY count=$count dir=$SprintDir"
