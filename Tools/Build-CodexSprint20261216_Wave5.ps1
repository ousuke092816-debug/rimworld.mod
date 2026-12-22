[CmdletBinding()]
param(
    [string]$SprintDir = "C:\Inheritance\work\codex-sprint-20261216-wave5"
)

$ErrorActionPreference = "Stop"
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
New-Item -ItemType Directory -Force -Path $SprintDir | Out-Null

$commonRules = @"
【厳守制約（C:\Inheritance / RimWorld 1.7.5037 rev1386）】
- C# 5 厳守（/langversion:5・/warnaserror+）。文字列補間($""), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（参照・受理を禁止し、入力されたら例外で拒否すること）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準名称を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。
- 既存の RimWorld17*.cs・Mods/・Build/Build-1.7.ps1・Build/Run-PureTests.ps1・Tests\PureTests\・Tools/Enrich-StagedContent175037.ps1・Tools/Stage-Mod175036.ps1・Tests/*Smoke/・work/staging-mods-175036・work/local-strata-batch* は変更・新規ファイル配置禁止（Antigravity / Web Gemini / ローカル AI との競合防止）。
- 作業完了後は必ず以下でコンパイル確認し、0 warnings / 0 errors を確認して結果を簡潔に報告すること：
  powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w5-verify
"@

function Write-Prompt([string]$tag, [string]$body) {
    $path = Join-Path $SprintDir ("prompt-$tag.txt")
    $full = "=== Inheritance Sphere Codex CLI Wave 5 Batch $tag ===`n`n$body`n`n$commonRules`n"
    [IO.File]::WriteAllText($path, $full, $utf8NoBom)
}

# Phase 1A: 5 Deep Independent Static Audits of ALL 12 Web Gemini UIs (#1..#14) + Verification Suites (222a..226b = 10 batches)
$uiAudits = @(
    @{ Num="222"; Script="Tools\Audit-Wave5ScribeKeyRegistry.ps1"; Report="222-ScribeKeyRegistryAudit.md"; Scope="Source\Core\RimWorld17*.cs, Source\World\RimWorld17*.cs, Source\Colony\RimWorld17*.cs の全 Scribe_Values/Scribe_Collections/Scribe_Deep キーを全件抽出し、キー重複・プレフィックス逸脱・null リスト復元漏れ・既定値欠落を検出する静的監査スクリプトとレポート" },
    @{ Num="223"; Script="Tools\Audit-Wave5ZeroDlcAndBoundary.ps1"; Report="223-ZeroDlcAndBoundaryAudit.md"; Scope="全 RimWorld17*.cs（特に新規 12 UI 系統）における 0-DLC 安全（ModsConfig.*Active / GetNamedSilentFail ガード）、Core の World/Colony 非依存、Colony の World 非依存、Anomaly 参照 0 の網羅監査スクリプトとレポート" },
    @{ Num="224"; Script="Tools\Audit-Wave5EconomyAndStackLimit.ps1"; Report="224-EconomyAndStackLimitAudit.md"; Scope="全 RimWorld17*.cs のシルバー決済・DropPodUtility.DropThingsNear スタック上限（500 分割）・無限増殖/二重受領/負値入力防止を検証する静的監査スクリプトとレポート" },
    @{ Num="225"; Script="Tools\Audit-Wave5UiLayoutAndStateRestore.ps1"; Report="225-UiLayoutAndStateRestoreAudit.md"; Scope="全 15 種の RimWorld17*Window クラスの InitialSize、BeginScrollView/EndScrollView の try/finally 保証、Text.Font/Text.Anchor/GUI.color 復元、ボタン幅オーバーフロー可能性を検査する静的監査スクリプトとレポート" },
    @{ Num="226"; Script="Tools\Audit-Wave5CanonicalParityAndJaEn.ps1"; Report="226-CanonicalParityAndJaEnAudit.md"; Scope="全 Source\**\RimWorld17*.cs と Docs\Release\*.md の正準 6 文化/国家/首都名一致、架空国家名 0、簡体字 0、日英バイリンガル文字列対称性を検証する静的監査スクリプトとレポート" }
)

foreach ($a in $uiAudits) {
    Write-Prompt "$($a.Num)a" @"
タスク（Tier 2 独立静的監査スクリプト＆レポート作成）：
新規監査スクリプト ``$($a.Script)`` を作成して実行し、詳細レポート ``work\codex-sprint-20261216-wave5\$($a.Report)`` を生成してください。
対象：$($a.Scope)
要件：
- 既存の製品ファイル・RimWorld17*.cs は一切編集せず読み取り専用で検査すること。
- 検出した P0/P1/P2 候補はファイルパス・行番号・根拠コード抜粋・推奨修正案を表形式で記載すること（問題が 0 件なら検査対象ファイル数・検査項目数・0 件根拠を明記）。
"@
    Write-Prompt "$($a.Num)b" @"
タスク（監査スクリプトのセルフテスト＆再現検証）：
Batch $($a.Num)a の ``$($a.Script)`` を独立した合成テストケース（正常ケース＋意図的違反ケースを work\codex-sprint-20261216-wave5\selftest-$($a.Num)\ に一時生成）で検証するテストスクリプト ``Tests\Batch$($a.Num)\Test-Audit$($a.Num).ps1`` を作成・実行し、検知漏れ 0・誤検知 0 を確認してレポートしてください。
"@
}

# Phase 1B & 2: 7 New Pure C# 5 Models matching tonight's new #10-#15 subsystems + 7 comprehensive unit test suites (227a..233b = 14 batches)
$modelSpecs = @(
    @{ Num="227"; Ns="Inheritance.World";  Folder="Source\World";  File="SwarmFourStageMembraneModel.cs";          Topic="還元群 4 段階進行（0-1000 脅威点）・白化膜拡大率（0-100%）・生態調査進捗（25/50/75/100%図鑑解放）・六国共同防戦（相互防衛条約ボーナス）の決定論純 C# 5 モデル" },
    @{ Num="228"; Ns="Inheritance.World";  Folder="Source\World";  File="GenerationalLineageContinuityModel.cs";   Topic="開拓世代記（第1世代創設者/合流者/次世代・星の子）・生死と追悼碑献辞・自由年表・世代交代の不変履歴と整合検証を行う純 C# 5 モデル" },
    @{ Num="229"; Ns="Inheritance.World";  Folder="Source\World";  File="CityHospitalityAndMarketCycleModel.cs";   Topic="6 文化都市地区の 3 択交流イベント・短期客員協力者（最大2名・10日間・5日目お土産便）・5日循環市況トレンドの純 C# 5 モデル" },
    @{ Num="230"; Ns="Inheritance.Core";   Folder="Source\Core";   File="CampaignPresetScalingContractModel.cs";   Topic="世界プリセット 3 種（穏やか/標準/厳格）・倍率クランプ・4 DLC 検出縮退契約・任意ローカル AI フック（既定 OFF）安全仕様の純 C# 5 モデル" },
    @{ Num="231"; Ns="Inheritance.Core";   Folder="Source\Core";   File="SixSpeciesHairManifestModel.cs";          Topic="6 種族専用アニメ髪型 16 スタイル（H01〜H16 × 3 方向 = 48 PNG）・文化割当・RGB 乗算着色向けパレット規約・HairDef XML 出力検証の純 C# 5 モデル" },
    @{ Num="232"; Ns="Inheritance.Core";   Folder="Source\Core";   File="WorkshopReleaseMetadataContractModel.cs"; Topic="Steam Workshop 3 パック（Core/World/Colony）のロード順・バージョン整合・0-DLC 宣言・日英紹介文＆FAQ の整合検証を行う純 C# 5 モデル" },
    @{ Num="233"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="DelegatedCrisisLogisticsTimingModel.cs";  Topic="委任拠点 5 専門の人員/動物配属（ThingID 二重登録防止・適性計算）と 3 択危機（現地防衛成功率・空輸資材コスト・安全退避休止）の純 C# 5 モデル" }
)

foreach ($m in $modelSpecs) {
    $aTag = "$($m.Num)a"
    $bTag = "$($m.Num)b"
    $modelPath = Join-Path $m.Folder $m.File
    $testDir   = "Tests\Batch$($m.Num)"
    $testFile  = Join-Path $testDir ($m.File -replace '\.cs$','Tests.cs')

    Write-Prompt $aTag @"
タスク（純粋 C# 5 モデル実装）：
新規の純粋 C# 5 モデルファイル ``$modelPath``（名前空間 ``$($m.Ns)``）を作成してください。
要件：
- 対象テーマ：$($m.Topic)
- RimWorld/Unity 名前空間へ依存しない完全独立の純粋 C# 5 モデルとして完結させ、既存の製品コード・RimWorld17*.cs は一切変更しないこと。
- 不変スナップショット、厳密な入力検証（null/空/範囲外/重複/対象外DLC文字列の拒否）、System.Xml のみを使った正規化 XML シリアライズ/デシリアライズ（DTD 禁止）＆SHA-256 整合ダイジェストを実装すること。
- `Build/Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w5-verify` が 0 warnings / 0 errors で通ることを確認すること。
"@

    Write-Prompt $bTag @"
タスク（網羅単体テスト作成＆実行）：
Batch $aTag で作成された ``$modelPath`` に対する独立 C# 5 単体テスト ``$testFile`` を新規作成し、実際にコンパイル＆実行して全テスト PASS（0 failed）を確認してください。
要件：
- 正常系全パターン、境界値、異常入力拒否、XML ラウンドトリップ完全一致、正常 XML を起点とした属性/要素変異＆再計算済みダイジェストの拒否、DTD 注入拒否を最低 35 アサーション以上検証すること。
- ``C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /langversion:5 /warnaserror+`` で ``C:\Inheritance\work\codex-sprint-20261216-wave5\test-$bTag.exe`` をビルドし、PowerShell .NET ホストで ``Main`` を呼び出して 0 failed を確認すること。
- `Build/Run-PureTests.ps1` および `Tests\PureTests\` は変更・配置禁止。
"@
}

# Phase 3: 16 High-Impact Content, Localization, Balance, Fact-Check, Master Runner, 60Y Stress, Fuzz & Final Tier-2 Review (234a..241b)
Write-Prompt "234a" @"
タスク（ローカル AI 全 5 バッチ 1,210 件マスター索引＆品質仕分け）：
`work/local-strata-batch-20261214/`(120)・`batch2`(100)・`batch3`(240)・`batch4`(300)・`batch5`(450) の全件を読み取り専用で横断監査する `Tools\Audit-AllLocalDrafts1210_MasterIndex.ps1` を作成・実行し、`work\codex-sprint-20261216-wave5\AllLocalDrafts1210_MasterIndex.md` を出力してください（原本無変更、除外語・簡体字・文字化け・空出力を自動仕分けし、採用候補 Top 100 をカテゴリ別に抽出）。
"@
Write-Prompt "234b" @"
タスク（Batch 234a 抽出済みローカル草案の採用候補 XML/テキスト下書き生成）：
`AllLocalDrafts1210_MasterIndex.md` の合格候補から、新聞『継承圏報知』記事・300 遺伝子フレーバー・建築/レシピ解説の「Tier 1 検収待ち採用案パッチ草案」を `work\codex-sprint-20261216-wave5\AdoptedLocalDrafts_Candidates.md` に整理し、簡体字 0・正準名称一致・XML エスケープ安全を自動検証してください。
"@
Write-Prompt "235a" @"
タスク（残り ~10% 日本語 DefInjected サブフィールド網羅監査）：
`work\staging-mods-175036` を読み取り専用で走査し、`stages.0.*` / `tools.*.label` / `letterLabel` / `letterText` / `description` のうち日本語 `DefInjected` が未定義のキーを全件列挙する `Tools\Audit-JaSubfieldGaps175037.ps1` を作成・実行し、`work\codex-sprint-20261216-wave5\JaSubfieldGaps_Report.md` に一覧化してください。
"@
Write-Prompt "235b" @"
タスク（残り日本語サブフィールド DefInjected 補完案 XML 草案の生成＆検証）：
Batch 235a で抽出された全未翻訳サブフィールドに対する自然な日本語訳の `DefInjected` XML 草案を `work\codex-sprint-20261216-wave5\Proposed_JaSubfields_DefInjected\` に生成し、System.Xml（DTD 禁止）で全ファイル well-formed・孤立キー 0・簡体字 0 を自動検証してください（`work/staging-mods-175036` や `Mods/` へは直接書き込まないこと）。
"@
Write-Prompt "236a" @"
タスク（専門異種族 3 種の代謝バランス再設計提案）：
Wave 2 監査で検出された 3 種（`BioPurifier=-5`, `FrontierExplorer=-4`, `HorizonPathfinder=-4`）を実 XML ベースで再解析し、排他タグ衝突 0 のまま全 16 異種族を代謝 `-2..0`（食料倍率 100%〜125%）へ収める最小遺伝子調整案を `work\codex-sprint-20261216-wave5\XenotypeMetabolismRebalance_Proposal.md` に作成してください。
"@
Write-Prompt "236b" @"
タスク（Batch 236a 再設計案のオフラインシミュレーション検証）：
Batch 236a の調整案をメモリ上で適用した仮想シミュレーションスクリプト `Tests\Batch236\Verify-XenotypeRebalanceProposal.ps1` を作成・実行し、全 16 異種族で排他タグ衝突 0・代謝 `-2..0` 収束・全遺伝子 Def 実在を数値証明してください。
"@
Write-Prompt "237a" @"
タスク（Wave 3 レビュー指摘 `Batch 181` 食料需要オーバーフロー独立再現＆修正案）：
`work\codex-sprint-20261215-wave3\201b-Tier2-Wave3FinalReview.md` で指摘された Batch 181 の食料需要オーバーフロー境界バグを調査し、安全な修正パッチ案と詳細原因分析を `work\codex-sprint-20261216-wave5\237a-Batch181OverflowFixPlan.md` にまとめ、可能なら `Tests\Batch237\Batch181OverflowRegressionTests.cs` で修正前後の挙動を検証してください（既存モデル本体を直す場合も 0 warnings / 0 errors と関連テスト全 PASS を必ず確認すること）。
"@
Write-Prompt "237b" @"
タスク（Wave 3/4 未統合純粋モデルの Run-PureTests 互換チェック）：
`Source\Core` / `Source\World` / `Source\Colony` にある Wave 1〜4 の全純粋モデルと `Build/Run-PureTests.ps1` の収録差分を読み取り専用で調査し、`Build/Run-PureTests.ps1` 自体は編集せずに、統合時に名前衝突・依存欠落が起きないか一括検証する `Tools\Audit-PureModelIntegrationReadiness.ps1` とレポート `work\codex-sprint-20261216-wave5\PureModelIntegrationReadiness.md` を作成してください。
"@
Write-Prompt "238a" @"
タスク（Steam Workshop 紹介文 #6 ＆ FAQ #15 の事実整合ファクトチェック）：
`Docs\Release\SteamWorkshop_Description_JA.md`, `EN.md`, `SteamWorkshop_FAQ_ReleaseNotes_JA.md`, `EN.md` に記載された全数値（Def 数・アイテム数・遺伝子数・異種族数・都市数・UI 数・アート数・バージョン・DLC 仕様）を、`work\staging-mods-175036` および `Source\` の実測値と機械照合する `Tools\Audit-WorkshopCopyFactCheck.ps1` とレポート `work\codex-sprint-20261216-wave5\WorkshopCopyFactCheck_Report.md` を作成してください。
"@
Write-Prompt "238b" @"
タスク（アートプロンプト集 #5 ＆ #10 のファイル命名規約・自動切出し互換チェック）：
`Docs\ArtDirection\ChatGPT_ReductionSwarm_8Units_4Sheets_2x2.md` と `ChatGPT_SixSpeciesHairstyles_16Styles_12Sheets_2x2.md` の全ユニット名・髪型 ID・ファイルパス規約が、`Tools\Split-SpeciesSheets2x2.ps1` や `Tools\Process-ArtTextures.ps1` / `Stage-Mod175036.ps1` の仕様と矛盾なく接続できるかを検証し、次期自動切出しパイプライン仕様書を `work\codex-sprint-20261216-wave5\ArtPipelineCompatibility_Report.md` にまとめてください。
"@
Write-Prompt "239a" @"
タスク（Wave 4 + Wave 5 全純粋テスト一括ランナー構築）：
`Tests\Batch202`〜`Tests\Batch233` に存在する全独立 C# 5 単体テストを自動発見し、`csc.exe /langversion:5 /warnaserror+` で個別コンパイル＋PowerShell .NET ホスト実行して合否集計を出す `Tests\Batch239\Run-AllWave4And5Tests.ps1` を作成・実行し、結果を `work\codex-sprint-20261216-wave5\239a-Wave4And5TestSummary.md` へ出力してください。
"@
Write-Prompt "239b" @"
タスク（UI プレビューサイト Tools/UiPreview/index.html の品質・全画面自動テスト）：
`Tools\UiPreview\index.html` を読み取り専用で検証する Node ベース自動チェック `Tests\Batch239\Test-UiPreviewStudio.js` を作成・実行し、全 15 画面の描画、全タブ切替、全インタラクティブボタンの `onclick` ハンドラに未定義変数やランタイム例外が無いことを実証してください。
"@
Write-Prompt "240a" @"
タスク（60 年 3,600 日フル継承圏・長期間決定論ストレスシミュレーション）：
Wave 4/5 の新規モデル群（還元群 4 段階・世代継承・都市交流＆市況・プリセット倍率・委任危機）を組み合わせた 60 年（3,600 日）決定論ストレスハーネス `Tests\Batch240\SixtyYearFullSphereStressTests.cs` を作成・実行し、オーバーフロー 0・NaN/Infinity 0・二重登録 0・不変条件違反 0・決定論再現性 100% を確認してください。
"@
Write-Prompt "240b" @"
タスク（200 ケース敵対的 XML / Scribe 改ざん・境界ファズテスト）：
Wave 5 新規 7 モデルを対象に、DTD 注入・エンティティ展開・不正タグ・極端数値・空文字・非正準文化キー・重複 ID・ダイジェスト再計算済み改ざんを含む 200 ケースの敵対的ファズテスト `Tests\Batch240\Wave5AdversarialFuzzTests.cs` を作成・実行し、全 200 ケース期待通り拒否または安全処理されることを確認してください。
"@
Write-Prompt "241a" @"
タスク（最新リリース ZIP v0.4.17 総合出荷ゲート監査）：
`work\release-package-175037\InheritanceSphere_0.4.17-rw1.7.5037.zip` を読み取り専用で全ファイル展開検査し、XML 全件 well-formed、PNG 全件ヘッダ＆デコード正常、3 DLL 存在・SHA-256 記録、About.xml / LoadFolders.xml 整合、配布漏れ有無を確認するレポート `work\codex-sprint-20261216-wave5\241a-ReleaseZipShipGateAudit.md` を作成してください。
"@
Write-Prompt "241b" @"
タスク（Tier 2 Wave 5 最終独立総括レビュー）：
Wave 5 全 40 バッチ（222a〜241a）の成果物・テスト結果・監査レポートを横断確認し、Tier 1（Antigravity）が次に取り組むべき優先修正・採用候補を P0/P1/P2 に整理した最終総括レポート `work\codex-sprint-20261216-wave5\241b-Tier2-Wave5FinalReview.md` を作成し、最後に `Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w5-verify` が 0 warnings / 0 errors であることを確認してください。
"@

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter "prompt-*.txt").Count
Write-Host "WAVE5_PROMPTS_READY count=$count dir=$SprintDir"
