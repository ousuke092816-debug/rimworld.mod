[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-astra-wave16'
)

$ErrorActionPreference = 'Stop'
foreach ($d in @(
    $SprintDir,
    (Join-Path $SprintDir 'hotfix-patches'),
    (Join-Path $SprintDir 'combined-sims'),
    (Join-Path $SprintDir 'adoption-kits')
)) {
    if (-not (Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null }
}

function Write-PromptFile([string]$tag, [string]$body) {
    Set-Content -LiteralPath (Join-Path $SprintDir ("prompt-$tag.txt")) -Value $body -Encoding UTF8
}

function Get-AstraRules([string]$tag) {
    return @"
【厳守制約（C:\Inheritance / Wave 16 Astra Tier-1 ホットフィックス設計＆併用検証パック / gpt-6.3-astra / 並列セーフ）】
- C# 5 厳守（/langversion:5・/warnaserror+）。文字列補間(`$""`), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（文章・設計書・XML へ記載禁止。コード上の拒否検証のみ許可）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準 10 用語を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。簡体字中国語は 1 文字も使用禁止。
- 【同時稼働ロック（絶対触らないこと）】：
  裏で Stage 8〜9（実機検証）・Wave 17（Terra パック）が稼働中のため、以下は完全読み取り専用（変更・作成禁止）：
  - Source\Core\* / Source\World\* / Source\Colony\*（読み取り専用！修正 diff と回帰テストはすべて work\codex-astra-wave16\ 配下へ出力すること）
  - Tools\ReviewedContent\ / Tools\Stage-Mod175036.ps1 / Tools\Enrich-StagedContent175037.ps1 / Tools\Build-ReleasePackage175037.ps1 / Docs\CurrentStatus.md / Docs\ContextSummary.md / Docs\Release\ / Docs\CommunityKit\
  - Mods\ / Build\Build-1.7.ps1 / Tests\PureTests\ / Tests\*Smoke\ / work\staging-mods-175036\ / work\native-smoke-175036\ / work\release-package-175037\ / work\codex-terra-wave17\
- RimWorld.exe の起動は行わないこと。独立 C# 5 コンパイル/実行・精密 diff 検証・XML 検証で完結させること。
- 「Tier 1 判断待ち」で先送りせず、直ちに Stage 10 で 1 コマンド適用できる完成度まで仕上げること。
"@
}

# ==============================================================================
# PILLAR 1 (701..714): Surgical Patch Blueprints & Standalone Regression Harnesses for ALL 69 Wave 13 P0/P1 Findings
# ==============================================================================
$hotfixGroups = @(
    @{ Id=701; Group='A01_A02_C08_DistrictReturnAndMapPreservation'; Title='P0 A01・A02・C08：地区マップ退出帰還確認＆空きタイル入場拒否＆地図保全'; Scope='`work\codex-astra-mega-wave13\MasterP0P1HotfixPlan.md` の A01・A02・C08 を実ソースと突合し、即適用可能な厳密パッチ diff＋独立 C# 5 回帰再現ハーネス（帰還先なし・2人目移送失敗・空き0・既存地図保護を全検証）を作成・実行' },
    @{ Id=702; Group='A03_A06_TestButtonsAndRepeatRewards';          Title='P0 A03〜A06・D10：通常画面からのテスト給付/反復報酬経路の隔離'; Scope='A03〜A06・D10 の通常画面ボタンおよび実行関数を DevMode/テスト専用へ隔離する厳密 diff＋独立 C# 5 検証ハーネスを作成・実行' },
    @{ Id=703; Group='A07_A08_A09_A10_RateLimitsAndTribute';       Title='P0 A07〜A10：外交5日共通判定・避難船団上限・偵察10日CD・貢物銀100保全'; Scope='A07・A08・A09・A10 の厳密 diff（永続日付保存・同日連打抑止・銀100確保）＋独立 C# 5 回帰ハーネスを作成・実行' },
    @{ Id=704; Group='B01_B02_AtomicPaymentAndId64';               Title='P0 B02・P1 B01：64bit 採番再開＆本拠地ID固定・分割直前原子決済'; Scope='B01・B02 の厳密 diff（64bit採番・他地図/禁止/予約済み徴収0・全額確保まで破棄0）＋独立 C# 5 回帰ハーネスを作成・実行' },
    @{ Id=705; Group='B03_B04_TransportRecoveryAndBaseGuard';      Title='P0 B03・B04：輸送失敗時の人物/積荷個別復旧＆一時地図登録禁止'; Scope='B03・B04 の厳密 diff（複製0・未収容0・撤収済み拠点休止保全）＋独立 C# 5 回帰ハーネスを作成・実行' },
    @{ Id=706; Group='B05_B06_B07_B08_SaveLimitAndLedger';         Title='P0/P1 B05〜B08：障害記録上限 16,384→24,576字・支払元/残数保存'; Scope='B05〜B08 の厳密 diff（4件16,387字・5件20,404字往復一致含む）＋独立 C# 5 回帰ハーネスを作成・実行' },
    @{ Id=707; Group='B09_B12_PaymentIdempotencyAndDrops';         Title='P0/P1 B09〜B12：未受理返却・受付不明時自動再送0・投下受付/着地分離'; Scope='B09〜B12 の厳密 diff（通知失敗で履歴巻戻し0含む）＋独立 C# 5 回帰ハーネスを作成・実行' },
    @{ Id=708; Group='B13_D11_D18_MilestonesApprenticeConsent';    Title='P0 B13・D11・D18：first_delegated_base 通知・師弟分野1回制限・発送元変更再同意'; Scope='B13・D11・D18 の厳密 diff（達成7→8・繁栄140→160・第八章誤完了防止）＋独立 C# 5 回帰ハーネスを作成・実行' },
    @{ Id=709; Group='C01_C05_RestoreValidationAndScribe';         Title='P0/P1 C01〜C05：セーブ復元検査・未知状態防御・Scribe境界保護'; Scope='C01〜C05 の厳密 diff＋独立 C# 5 回帰ハーネスを作成・実行' },
    @{ Id=710; Group='C06_C10_C11_C13_PaidFlowsAndUiGuards';       Title='P0 C09・C11・C13・P1 C06〜C12：有料フロー操作ID保存＆UIガード補強'; Scope='C06〜C13 の厳密 diff＋独立 C# 5 回帰ハーネスを作成・実行' },
    @{ Id=711; Group='D01_D05_SwarmOccupationAndGazette';          Title='P1 D01〜D05：還元群・占領・継承圏報の境界＆競合修正'; Scope='D01〜D05 の厳密 diff＋独立 C# 5 回帰ハーネスを作成・実行' },
    @{ Id=712; Group='D06_D12_ChronicleFestivalAndGene';           Title='P1 D06〜D12（D10/D11除く）：年代記・祭典・遺伝子・リラのエッジ修正'; Scope='D06〜D12 の厳密 diff＋独立 C# 5 回帰ハーネスを作成・実行' },
    @{ Id=713; Group='D13_D19_ColonyRefugeeAndCoreBridge';         Title='P1/P2 D13〜D19（D18除く）：委任・難民・Coreブリッジの残件修正'; Scope='D13〜D19 の厳密 diff＋独立 C# 5 回帰ハーネスを作成・実行' },
    @{ Id=714; Group='Batch509_And_106Tests_GapClosure';           Title='Wave 13 639b 残 1 枠（Batch 509 未検出分離＆106/106 完全緑化パッチ）'; Scope='`work\codex-astra-mega-wave13\639b-Verification.md` の残 1 枠を完全に解明し、106/106 全件 PASS となるパッチ案と実測レポートを作成' }
)

foreach ($hg in $hotfixGroups) {
    $id = $hg.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $outPatch = "work\codex-astra-wave16\hotfix-patches\${tagA}-$($hg.Group)_Patch.md"
    $outTest = "work\codex-astra-wave16\hotfix-patches\Test${id}_$($hg.Group).cs"
    $rulesA = Get-AstraRules $tagA; $rulesB = Get-AstraRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Wave 16 Astra Batch $tagA ===

タスク（Tier 1 ホットフィックス精密実装案＆独立回帰ハーネス：$($hg.Title)）：
$($hg.Scope)
要件：
- 対象ソースの実ファイル・最新行番号・前後コンテキストを原本確認し、Stage 10 で機械的に適用できる厳密な修正差分と受入条件を ``$outPatch`` に出力すること。
- 修正前（バグ再現）と修正後（完全防御）の双方を検証する独立 C# 5 テスト ``$outTest`` を作成し、``csc.exe /langversion:5 /warnaserror+`` でビルド・実行して 0 failed を確認すること。

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Wave 16 Astra Batch $tagB ===

タスク（ホットフィックス diff 実在照合＆回帰ハーネス独立再検証：$($hg.Title)）：
``$outPatch`` の全行番号・コード引用が現行ソースと完全一致し C# 5 厳守・Schema v9 維持・3 DLL 依存違反 0 であることを検証し、``$outTest`` を独立再ビルド・再実行して ``work\codex-astra-wave16\hotfix-patches\${tagB}-Verification.md`` に出力してください。

$rulesB
"@
}

# ==============================================================================
# PILLAR 2 (715..722): Combined Multi-System Monte-Carlo Verification (併用試験 for All 8 Balance Tunings)
# ==============================================================================
$comboSims = @(
    @{ Id=715; Slug='Combo_SwarmMercyAndScaling';    Title='併用モンテカルロ(1/8)：損害後 180,000 tick 慈悲抑止 × 還元群 0.425〜0.775 倍率＆序盤上限'; Scope='628＋622 の同時併用を 10,000 キャンペーン×複数シードで検証（序盤突破 <= 2%、終盤適正波 >= 85%、救済設定の上限継続案 93.69% 比較）' },
    @{ Id=716; Slug='Combo_TradeAndDelegatedRoi';    Title='併用モンテカルロ(2/8)：配送税 10%+送料 2%+5日CD × 委任拠点 Tier 1〜3 ROI ＆ 休止停止'; Scope='621＋625 の同時併用を 10,000 キャンペーンで検証（無限銀増殖 0、委任 Tier 2/3 回収日数安定、5 日純益上限 510 銀遵守）' },
    @{ Id=717; Slug='Combo_XenotypeAndWeaponTtk';    Title='併用モンテカルロ(3/8)：16 ゼノタイプ案 1〜4 × 遠距離 6 品（鉄樹吹き矢 1 発 2.2s 等）TTK'; Scope='623＋624 の同時併用で 16 ゼノタイプ×6 文化装備の戦闘＆食料調達枠 D=(32p+99)/100 を 10,000 回検証' },
    @{ Id=718; Slug='Combo_DiplomacyAndHomeVictory'; Title='併用モンテカルロ(4/8)：6 国家再交渉 60 案 × 《この星の家》302 日目緩和＆最短 180 日勝利'; Scope='627＋626 の同時併用を 1,000 ワールド×3 難易度プリセットで検証（180〜480 日達成 >= 90%、180 日未満 0%、亡命崩壊 0）' },
    @{ Id=719; Slug='Combo_Full8SystemsStandard';    Title='全 8 調整フル連結モンテカルロ(5/8)：Standard プリセット 10,000 キャンペーン総合証明'; Scope='8 大バランス調整すべてを同時有効化した Standard プリセット総合シミュレータを実行し、全 KPI 同時達成を証明' },
    @{ Id=720; Slug='Combo_Full8SystemsPeacefulHard';Title='全 8 調整フル連結モンテカルロ(6/8)：Peaceful ＆ Hard プリセット各 5,000 キャンペーン証明'; Scope='Peaceful（救済上限継続案）および Hard の 2 プリセットで全 8 調整の破綻ゼロ・適正達成年数を証明' },
    @{ Id=721; Slug='Combo_All8ScenariosBalance';    Title='全 8 シナリオ別（4/5/4/5/4/4/8/6人）8 大調整適用後 10 年生存率シミュレータ(7/8)'; Scope='原本準拠 8 シナリオそれぞれの初期人数・初期ゼノタイプ・初期資源に 8 大調整を適用した 10 年生存/勝利曲線を算出' },
    @{ Id=722; Slug='Combo_ExactBalancePatchSpec';   Title='8 大バランス調整 製品適用用 exact diff ＆ 回帰境界テスト定義(8/8)'; Scope='715〜721 の全実測結果を踏まえ、Stage 10 でそのまま製品ソース/XML へ適用できる厳密な数値差分パッチ仕様書を作成' }
)

foreach ($cs in $comboSims) {
    $id = $cs.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $csFile = "work\codex-astra-wave16\combined-sims\Combo${id}_$($cs.Slug).cs"
    $exeFile = "work\codex-astra-wave16\combined-sims\Combo${id}_$($cs.Slug).exe"
    $repFile = "work\codex-astra-wave16\combined-sims\${tagA}-$($cs.Slug)Report.md"
    $rulesA = Get-AstraRules $tagA; $rulesB = Get-AstraRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Wave 16 Astra Batch $tagA ===

タスク（Tier 1 併用モンテカルロ検証：$($cs.Title)）：
``work\codex-astra-mega-wave13\MasterBalanceTuningPlan.md`` と ``638b-Verification.md`` の確定数式（特に整数除算境界 ``D=(32*p+99)/100``・302 日目緩和・180,000 tick 抑止）に基づき、独立 C# 5 シミュレータ ``$csFile`` を作成・``csc /langversion:5 /warnaserror+`` でビルド＆実実行し、現行 vs 単独 vs 併用（複数シード）の比較表を ``$repFile`` に出力してください。
対象：$($cs.Scope)

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Wave 16 Astra Batch $tagB ===

タスク（併用モンテカルロ再現性＆KPI ゲート判定：$($cs.Title)）：
``$exeFile`` を別シード含め再実行して決定論一致および全 KPI 閾値（序盤突破<=2%・終盤適正>=85%・180-480日達成>=90%・180日未満0%）の合否を独立判定し、``work\codex-astra-wave16\combined-sims\${tagB}-Verification.md`` に出力してください。

$rulesB
"@
}

# ==============================================================================
# PILLAR 3 (723..728): Zero-Risk Integration Kits for ALL Wave 13 (300 Defs + 2,726 Pairs) & Wave 15 (328 Pairs)
# ==============================================================================
$adoptKits = @(
    @{ Id=723; Slug='Adopt_Wave13_4KeyedPacks';       Title='Wave 13 先行 4 組（614a/615a/616a/617a：524 日英対）表示接続コード設計＆配置検査キット'; Scope='新規 Def 不要な 4 組（還元群図鑑 120・商人噂 96・外交演説 180・リラ手紙 128）を `Tools\ReviewedContent\` へ導入＆UI/イベント表示接続するための厳密 diff と検証スクリプト作成' },
    @{ Id=724; Slug='Adopt_Wave13_611a_Backstories';  Title='Wave 13 611a（6 種族 60 バックストーリー Def＋DefInjected）配置＆抽選フィルタ統合キット'; Scope='`611a` の 60 BackstoryDef と `DefInjected/BackstoryDef` への正しい配置変換・文化別 spawnCategories 接続・衝突 0 検証スクリプト作成' },
    @{ Id=725; Slug='Adopt_Wave13_612a_613a_RuleArt'; Title='Wave 13 612a（固有名詞 84 Def/1,488 対）＆613a（芸術 120 Def/240 対＋補助2本）統合キット'; Scope='612a/613a の全 5+3 XML 配置手順・作品番号ペア抽選コード設計・日英プレースホルダ＆衝突 0 検証スクリプト作成' },
    @{ Id=726; Slug='Adopt_Wave13_618_620_DlcPacks';  Title='Wave 13 618a/619a/620a（Ideology/Royalty/Odyssey 条件付き 3 組）統合キット'; Scope='MayRequire 保護＋0-DLC 地上出典フォールバック（特に 620a「峠の旗の裏側」6 文化順追跡）の厳密配線 diff と検証スクリプト作成' },
    @{ Id=727; Slug='Adopt_Wave15_8KeyedPacks';       Title='Wave 15 8 大 Keyed 拡張パック（666a〜673a：328 日英対）横断重複検査＆表示接続キット'; Scope='Wave 15 の 16 XML（328 対）と既存 2,087 キー＋Wave 13 2,726 対との全衝突 0 検査＆各 UI 表示接続設計書作成' },
    @{ Id=728; Slug='Adopt_MasterContentInventory';   Title='既存＋Wave 13＋Wave 15 合計 5,141 日英キー＆1,224 Def 統合衝突ゼロ証明キット'; Scope='全導入予定 XML を仮想マージして defName 重複 0・Keyed 重複 0・JA/EN 差分 0・簡体字 0・Anomaly 0 を一括証明する自動検査器作成・実実行' }
)

foreach ($ak in $adoptKits) {
    $id = $ak.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $outMd = "work\codex-astra-wave16\adoption-kits\${tagA}-$($ak.Slug).md"
    $rulesA = Get-AstraRules $tagA; $rulesB = Get-AstraRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Wave 16 Astra Batch $tagA ===

タスク（Tier 1 文学・拡張 XML 統合キット設計＆自動検証：$($ak.Title)）：
$($ak.Scope)
出力先：``$outMd``（＋検証スクリプトは ``work\codex-astra-wave16\adoption-kits\`` 配下へ配置し実実行すること。既存製品・ReviewedContent は変更禁止）。

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Wave 16 Astra Batch $tagB ===

タスク（統合キット独立検証＆負例テスト：$($ak.Title)）：
Batch $tagA の設計書と検証スクリプトを独立実行し、正常系 PASS・意図的衝突/簡体字混入の負例 FAIL を確認して ``work\codex-astra-wave16\adoption-kits\${tagB}-Verification.md`` に出力してください。

$rulesB
"@
}

# ==============================================================================
# PILLAR 4 (729..730): Master Verification & Stage 10 Unified Runbook (4 batches -> Total 60 batches)
# ==============================================================================
$tail = @(
    @{ Tag='729a'; Title='Wave 16 全 14 ホットフィックス回帰ハーネス＋全 8 併用シミュレータ＋全 6 統合キット一括検証'; Body='`work\codex-astra-wave16\` 配下の全 C# 回帰ハーネス・併用モンテカルロ・統合キット検証を一括再実行し、PASS/FAIL 集計を `work\codex-astra-wave16\729a-Wave16MasterVerification.md` に出力してください。' },
    @{ Tag='729b'; Title='Wave 16 一括検証の SHA-256 台帳＆独立根拠照合'; Body='`729a-Wave16MasterVerification.md` の全成果物パス・SHA-256・PASS 根拠を照合し、`work\codex-astra-wave16\729b-Verification.md` に出力してください。' },
    @{ Tag='730a'; Title='Stage 10 向け一括適用ランブック（69 P0/P1 修正＋8 バランス＋3,054 対文学 XML）作成'; Body='Stage 10（`gpt-6.3-astra` `high`）が最小ミスで安全に全 69 ホットフィックス・8 大バランス調整・Wave 13/15 文学 XML 資産を段階適用→実機検証できる完全順序ランブックを `work\codex-astra-wave16\730a-Stage10ExecutionRunbook.md` に作成してください。' },
    @{ Tag='730b'; Title='Wave 16 Astra パック最終総括レビュー（全 60 バッチ）'; Body='Wave 16 全 60 バッチ（701a〜730a）の成果・残存リスク・Stage 10 の受入基準を `work\codex-astra-wave16\730b-Wave16FinalSummary.md` に簡潔に総括してください。' }
)

foreach ($t in $tail) {
    Write-PromptFile $t.Tag ("=== Inheritance Sphere Wave 16 Astra Batch $($t.Tag) ===`n`nタスク（$($t.Title)）：`n$($t.Body)`n`n" + (Get-AstraRules $t.Tag))
}

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt').Count
Write-Host "WAVE16_ASTRA_PROMPTS_READY count=$count dir=$SprintDir"
