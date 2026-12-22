[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-terra-wave11'
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $SprintDir)) { New-Item -ItemType Directory -Path $SprintDir -Force | Out-Null }

function Write-PromptFile([string]$tag, [string]$body) {
    Set-Content -LiteralPath (Join-Path $SprintDir ("prompt-$tag.txt")) -Value $body -Encoding UTF8
}

function Get-TerraRules([string]$tag) {
    return @"
【厳守制約（C:\Inheritance / gpt-6.1-terra high / 並列セーフ・Stage 3 & ローカル AI 同時稼働中）】
- C# 5 厳守（/langversion:5・/warnaserror+）。文字列補間(`$""`), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（参照・受理を禁止し、入力時は例外で拒否）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準 10 用語を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。簡体字中国語は 1 文字も使用禁止。
- 【同時稼働ロック（絶対触らないこと）】：
  以下の領域は別プロセス（Stage 3 `gpt-6.3-astra` およびローカル AI）が稼働中のため変更・作成禁止：
  - Source\World\RimWorld17*.cs / Source\Core\RimWorld17*.cs / Source\Colony\RimWorld17*.cs
  - Tools\ReviewedContent\ / Tools\Stage-Mod175036.ps1 / Tools\Enrich-StagedContent175037.ps1 / Tools\Build-ReleasePackage175037.ps1
  - Docs\CurrentStatus.md / Docs\ContextSummary.md / Docs\Release\
  - Mods\ / Build\Build-1.7.ps1 / Build\Run-PureTests.ps1 / Tests\PureTests\ / Tests\*Smoke\
  - work\staging-mods-175036\ / work\native-smoke-175036\ / work\release-package-175037\ / work\local-strata-batch*
- RimWorld.exe の起動は行わないこと（純粋 C# コンパイル/実行・Node テスト・文書/静的監査のみで完結させること）。
- 「Tier 1 判断待ち」で先送りせず、本プロンプトの確定仕様どおり必ず実装・検証・報告まで完遂すること。
"@
}

# ==============================================================================
# PART 1 (501..508): Wave 6 Missing 8 Pure Models + 8 Unit Tests (Batch 250..257)
# ==============================================================================
$w6Missing = @(
    @{ TagId=501; OrigBatch=250; Layer='Core';  Ns='Inheritance.Core';  Class='OdysseyGravshipAndOrbitalRelayContractModel'; Theme='軌道リレー走査・古代遺跡探索・グラヴ技術代替入手（0-DLC 縮退含む）の純 C# 5 モデル（SchemaVersion=9・未知キー厳格拒否）' },
    @{ TagId=502; OrigBatch=251; Layer='Core';  Ns='Inheritance.Core';  Class='ArtAndTaleRulePackGrammarModel';              Theme='6 文化の彫刻・傑作銘文・記念碑ルールパック文法生成＆未展開プレースホルダ 0 検証の純 C# 5 モデル（SchemaVersion=9・未知キー厳格拒否）' },
    @{ TagId=503; OrigBatch=252; Layer='Core';  Ns='Inheritance.Core';  Class='EightScenarioStartingWealthAndRosterModel';   Theme='8 シナリオ（4/5/4/5/4/4/8/6 人）の初期資産・スキル偏り・食料/医薬品耐久日数評価の純 C# 5 モデル（SchemaVersion=9・未知キー厳格拒否）' },
    @{ TagId=504; OrigBatch=253; Layer='Core';  Ns='Inheritance.Core';  Class='SaveMigrationSchema9To10DryRunModel';         Theme='Schema-9 保全と将来 Schema-10 拡張時の後方互換ドライラン・未知キー安全透過検証の純 C# 5 モデル（未知要素は安全透過バッファへ保全し検証）' },
    @{ TagId=505; OrigBatch=254; Layer='World'; Ns='Inheritance.World'; Class='WorldGlobe24CityGeodesicSpacingModel';        Theme='24 都市の球面距離最小間隔・文化バイオーム適性・首都中心配置の決定論検証純 C# 5 モデル（SchemaVersion=9・未知キー厳格拒否）' },
    @{ TagId=506; OrigBatch=255; Layer='World'; Ns='Inheritance.World'; Class='TerritoryInfluenceAndSafetyHeatmapModel';     Theme='6 国家勢力圏・安全度（安全/警戒/戦域）のタイル伝播・包囲時低下・解放後回復の純 C# 5 モデル（SchemaVersion=9・未知キー厳格拒否）' },
    @{ TagId=507; OrigBatch=256; Layer='World'; Ns='Inheritance.World'; Class='CityDistrictScalingTier1To4BlueprintModel';   Theme='Tier 1(65x65)〜Tier 4(95x95) 都市地区マップの建物数・商人枠・NPC 数・防衛隊規模決定論純 C# 5 モデル（SchemaVersion=9・未知キー厳格拒否）' },
    @{ TagId=508; OrigBatch=257; Layer='World'; Ns='Inheritance.World'; Class='SixNationGrandCouncilVotingSimulationModel';  Theme='六国家合同評議会（4 大決議）の各国賛否投票・友好/条約重み・否決時妥協案の純 C# 5 モデル（SchemaVersion=9・未知キー厳格拒否）' }
)

foreach ($m in $w6Missing) {
    $tid = $m.TagId; $ob = $m.OrigBatch
    $tagA = "${tid}a"; $tagB = "${tid}b"
    $modelPath = "Source\$($m.Layer)\$($m.Class).cs"
    $testFile = "Tests\Batch$ob\$($m.Class)Tests.cs"
    $rulesA = Get-TerraRules $tagA; $rulesB = Get-TerraRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Codex Terra Wave 11 Batch $tagA (Wave 6 Batch ${ob}a 補完) ===

タスク（単体純粋 C# 5 モデル実装）：
新規ファイル ``$modelPath``（名前空間 ``$($m.Ns)``）を完全実装してください（他ファイルは一切編集しないこと）。
要件：
- 対象テーマ：$($m.Theme)
- RimWorld / Unity 名前空間に一切依存しない完全独立の純粋 C# 5 モデルとして完結させること。
- 不変スナップショット、厳密入力検証（null/空/範囲外/重複/対象外 DLC 文字列の拒否）、System.Xml のみを使った正規化 XML ラウンドトリップ（DtdProcessing.Prohibit & XmlResolver = null）＆SHA-256 整合ダイジェストを実装すること。
- 完了後、必ず以下コマンドで単体厳格コンパイル（0 warnings / 0 errors）を確認して報告すること：
  C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /target:library /langversion:5 /warnaserror+ /r:System.Xml.dll /out:C:\Inheritance\work\codex-terra-wave11\model-$tagA.dll C:\Inheritance\$modelPath

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Codex Terra Wave 11 Batch $tagB (Wave 6 Batch ${ob}b 補完) ===

タスク（単体網羅テスト実装＆実実行）：
Batch $tagA で作成された ``$modelPath`` に対する独立 C# 5 単体テスト ``$testFile`` を新規作成し、実際にコンパイル＆実行して 0 failed を確認してください。
要件：
- 正常系全パターン、境界値、異常入力拒否、対象外 DLC 拒否、XML ラウンドトリップ完全一致、改ざん/再計算ダイジェスト拒否、DTD 注入拒否を最低 40 アサーション以上検証すること。
- 以下のコマンドでコンパイル＆実行し、0 warnings / 0 errors / 0 failed と実測アサーション数を報告すること：
  C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /target:exe /langversion:5 /warnaserror+ /r:System.Xml.dll /out:C:\Inheritance\work\codex-terra-wave11\test-$tagB.exe C:\Inheritance\$modelPath C:\Inheritance\$testFile
  C:\Inheritance\work\codex-terra-wave11\test-$tagB.exe

$rulesB
"@
}

# ==============================================================================
# PART 2 (509..510): True 10-Model Chained 500Y Stress & 2,000-Case Fuzz + All Pure Tests Aggregator
# ==============================================================================
$rules509a = Get-TerraRules '509a'; $rules509b = Get-TerraRules '509b'
Write-PromptFile '509a' @"
=== Inheritance Sphere Codex Terra Wave 11 Batch 509a ===

タスク（本物の 10 モデル連結 500 年耐久＆2,000 ケース異常系ファズテスト本実装＆実実行）：
新規ファイル ``Tests\Batch509\Wave11TrueTenModel500YAnd2000FuzzTests.cs`` を作成し、実際にコンパイル＆実行して 0 failed を確認してください。
対象 10 モデル（すべて既存の純粋 C# 5 モデルを実際にインスタンス化して連結すること）：
1. Source\World\CulturalDiplomacyTreatyLedgerModel.cs
2. Source\World\ReductionSwarmInvasionDoctrineModel.cs
3. Source\World\LiraNarrativeTensionPacingModel.cs
4. Source\World\SphereBorderFrictionAndCorridorModel.cs
5. Source\World\SphereEconomicInflationAndTaxModel.cs
6. Source\World\RefugeeEvacuationFlowAndShelterModel.cs
7. Source\Colony\SixSpeciesCrossCultureInheritanceModel.cs
8. Source\Colony\DelegatedColonyQuotaAndCrisisModel.cs
9. Source\Colony\HomeOnThisWorldVictoryMilestoneModel.cs
10. Source\Core\SaveSchemaV1ToV9MigrationPlannerModel.cs
（各モデルの正確なコンストラクタ/メソッドをソースから確認した上で連結し、必要依存ソースがあれば csc 引数に含めること）
要件：
- **500 年耐久**：全 10 モデルを連結して 500 年相当（年次・季節・イベントサイクルを含め最低 60,000 ステップ相当）の連続状態更新を行い、NaN / Infinity / 負数破綻 / オーバーフローが 0 件であることを検証。
- **2,000 ケース決定論ファズ**：10 モデル各 200 件＝計 2,000 件の異常系/境界値/null/重複/Anomaly 文字列/DTD 注入 XML 入力を生成し、2,000/2,000 安全拒否を検証。
- 全 10 モデルの最終状態統合 SHA-256 ダイジェストを標準出力へ表示し、結果を ``work\codex-terra-wave11\509a-TenModel500YAnd2000FuzzReport.md`` に保存すること。

$rules509a
"@

Write-PromptFile '509b' @"
=== Inheritance Sphere Codex Terra Wave 11 Batch 509b ===

タスク（10 モデル 500 年耐久＆2,000 ファズ 決定論再現性＆実行時間検証）：
Batch 509a で作成した ``Tests\Batch509\Wave11TrueTenModel500YAnd2000FuzzTests.cs`` を 2 回独立実行する ``Tools\Verify-Wave11TenModelDeterminism.ps1`` を作成・実行し、2 回の統合 SHA-256 ダイジェスト 100% 一致・0 failed・実行時間を ``work\codex-terra-wave11\509b-Verification.md`` に出力してください。

$rules509b
"@

$rules510a = Get-TerraRules '510a'; $rules510b = Get-TerraRules '510b'
Write-PromptFile '510a' @"
=== Inheritance Sphere Codex Terra Wave 11 Batch 510a ===

タスク（Wave 6〜11 全純粋単体テスト一括マスター実行＆集計）：
Wave 6（今回補完した Batch 250〜257 を含む全 30 本）・Wave 7（30 本）・Wave 8（45 本）・Wave 11（Batch 509）＝計 106 本の独立純粋テストを一括ビルド・実行・集計する ``Tools\Run-Wave6To11AllPureTests_Wave11.ps1`` を作成・実行し、106/106 の実測 PASS/FAIL・総アサーション数・所要時間を ``work\codex-terra-wave11\510a-All106PureTestsSummary.md`` に出力してください。

$rules510a
"@

Write-PromptFile '510b' @"
=== Inheritance Sphere Codex Terra Wave 11 Batch 510b ===

タスク（全 106 純粋テストランナーの異常系検出セルフテスト）：
``Tools\Run-Wave6To11AllPureTests_Wave11.ps1`` が意図的 FAIL テスト 1 件を含む隔離コピーで確実に非ゼロ終了し、集計行の改ざん・矛盾を検出できることを検証して ``work\codex-terra-wave11\510b-Verification.md`` に出力してください。

$rules510b
"@

# ==============================================================================
# PART 3 (511..516): Complete Player Guide & Wiki Pack (JA + EN under Docs\PlayerGuide\)
# ==============================================================================
$guidePacks = @(
    @{ Id=511; Slug='01_EightScenariosStarterGuide'; Title='8 シナリオ別スターター攻略ガイド（JA/EN）'; Scope='原本準拠 8 シナリオ（初期人数 4/5/4/5/4/4/8/6・初期ゼノタイプ・序盤30日の立ち回り・《リラ》導入イベント・おすすめ難易度）を現行 Mods/・Source/ の実仕様と突合して解説' },
    @{ Id=512; Slug='02_SixCulturesAndDiplomacyGuide'; Title='6 文化・6 種族ゼノタイプ・外交＆条約相性ガイド（JA/EN）'; Scope='星墓/鉄樹/炉/白冠/潮環/空標の特徴・基本6種＋専門10種ゼノタイプ（代謝 -2..0 調整済）・6×6外交相性・18条約＆合同評議会・18公的役職＆勅許の完全攻略' },
    @{ Id=513; Slug='03_TwentyFourCitiesAndTradeAtlas'; Title='惑星 24 都市・固有ランドマーク・交易＆市況ガイド（JA/EN）'; Scope='全 24 都市の所属国家・首都/ティア・地区訪問＆客員招聘・季節別交易ルート＆関税割引（最大25%）・プレイヤー都市格 L1〜L4 と 4 平和特化の解説' },
    @{ Id=514; Slug='04_DelegatedColoniesAndCaravans'; Title='委任拠点（5専門）・危機 3 択・キャラバン補給マニュアル（JA/EN）'; Scope='農業/採掘/鍛造/交易/医薬の 5 専門拠点・Tier 1〜3 施設拡張・人員/動物異動（二重登録防止）・危機 3 択判断・医療トリアージ・定期補給 8 ルート運用法' },
    @{ Id=515; Slug='05_ReductionSwarmCountermeasures'; Title='還元群（Reduction Swarm）4 段階・8 ユニット＆中枢ボス攻略マニュアル（JA/EN）'; Scope='第 1〜4 段階の進行・白化膜対策・全 8 ユニットの弱点と生態調査・中枢ボス 4 フェーズ攻略・都市包囲救援＆奪還・六国共同防戦の戦術ガイド' },
    @{ Id=516; Slug='06_FourDlcAndTroubleshootingFaq'; Title='4-DLC 連携ガイド（Royalty/Ideology/Biotech/Odyssey）＆トラブルシューティング FAQ（JA/EN）'; Scope='0-DLC Base プレイと 4 対象 DLC それぞれの拡張内容（非帝国公的役職・文化儀礼・6種族遺伝子・Odyssey軌道リレー）・導入手順・セーブ互換・よくある質問（Anomaly は絶対記載禁止）' }
)

foreach ($g in $guidePacks) {
    $id = $g.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $jaPath = "Docs\PlayerGuide\$($g.Slug)_JA.md"
    $enPath = "Docs\PlayerGuide\$($g.Slug)_EN.md"
    $rulesA = Get-TerraRules $tagA; $rulesB = Get-TerraRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Codex Terra Wave 11 Batch $tagA ===

タスク（プレイヤー向け完全ガイド作成：$($g.Title)）：
現行リポジトリの実装・正準名称と 100% 一致する、プレイヤーがそのまま読んで楽しく遊べる詳細ガイド（日本語版 ``$jaPath`` および英語版 ``$enPath`` の 2 ファイル）を作成してください。
要件：
- 対象範囲：$($g.Scope)
- 必ず実コード・実 XML（読み取り専用）と照合し、存在しない機能や架空国家名を書かないこと。
- 正準 10 用語厳守・簡体字 0・対象外 DLC 語 0（0 件厳守！）・見やすい Markdown 表と箇条書きで構成すること。

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Codex Terra Wave 11 Batch $tagB ===

タスク（プレイヤーガイド品質監査：$($g.Title)）：
Batch $tagA で作成された ``$jaPath`` と ``$enPath`` を厳密検査する ``Tools\Verify-PlayerGuide${id}_Wave11.ps1`` を作成・実行し、簡体字 0・対象外 DLC 語 0・正準 10 用語整合・Markdown 見出し＆リンク健全性・JA/EN 章構成一致を確認して ``work\codex-terra-wave11\${tagB}-Verification.md`` に出力してください（問題があればガイド側を最小修正して PASS・exit 0 を確認）。

$rulesB
"@
}

# ==============================================================================
# PART 4 (517..518): 29-Screen UiPreview Node Regression + Static Hot-Path & Hygiene Audit
# ==============================================================================
$rules517a = Get-TerraRules '517a'; $rules517b = Get-TerraRules '517b'
Write-PromptFile '517a' @"
=== Inheritance Sphere Codex Terra Wave 11 Batch 517a ===

タスク（UI プレビュー全 29 画面×全タブ×日英切替 Node 自動回帰テスト作成＆実行）：
``Tools\UiPreview\index.html``（読み取り専用）の全 29 画面・全タブ切替・日英切替（JA/EN）・主要ボタンハンドラ呼び出し・ID 一意性・簡体字 0・対象外 DLC 語 0 を検証する Node テスト ``Tests\Batch517\Test-UiPreview29Screens.js`` を作成・実行し、結果を ``work\codex-terra-wave11\517a-UiPreview29RegressionReport.md`` に出力してください。

$rules517a
"@

Write-PromptFile '517b' @"
=== Inheritance Sphere Codex Terra Wave 11 Batch 517b ===

タスク（UI プレビュー 29 画面テストの負例検出セルフテスト）：
``Tests\Batch517\Test-UiPreview29Screens.js`` が意図的な壊れ HTML（重複 ID・未定義 onclick・簡体字混入の一時コピー）で確実に FAIL（非ゼロ終了）することを検証し、``work\codex-terra-wave11\517b-Verification.md`` に出力してください。

$rules517b
"@

$rules518a = Get-TerraRules '518a'; $rules518b = Get-TerraRules '518b'
Write-PromptFile '518a' @"
=== Inheritance Sphere Codex Terra Wave 11 Batch 518a ===

タスク（全 C# ソース静的ホットパス・TPS 負荷・防御監査レポート作成：次段階 Stage 9 最適化へのインプット）：
``Source\Core``・``Source\World``・``Source\Colony`` の全 C# ファイル（読み取り専用）を解析する ``Tools\Audit-HotPathAndHygiene_Wave11.ps1`` を作成・実行し、
- ``WorldComponentTick`` / ``MapComponentTick`` / ``CompTick`` / ``DoWindowContents`` 内の毎 tick 重処理・GC アロケーション候補（LINQ・リスト新規生成・DefDatabase 全走査等）を重要度順にランク付け
- 潜在 null 参照・Scribe ガード漏れ候補の棚卸し
を ``work\codex-terra-wave11\518a-StaticHygieneAndHotPathReport.md`` に出力してください（既存 C# ファイルは編集禁止）。

$rules518a
"@

Write-PromptFile '518b' @"
=== Inheritance Sphere Codex Terra Wave 11 Batch 518b ===

タスク（ホットパス監査スクリプトのセルフテスト検証）：
``Tools\Audit-HotPathAndHygiene_Wave11.ps1`` のセルフテスト ``Tools\Test-HotPathAndHygiene_Wave11.ps1`` を作成・実行し、合成の毎 tick 重処理コードと間引き済み正常コードを 100% 弁別できることを検証して ``work\codex-terra-wave11\518b-Verification.md`` に出力してください。

$rules518b
"@

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt').Count
Write-Host "WAVE11_TERRA_PROMPTS_READY count=$count dir=$SprintDir"
