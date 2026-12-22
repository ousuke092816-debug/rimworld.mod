[CmdletBinding()]
param(
    [string]$SprintDir = "C:\Inheritance\work\codex-sprint-20261215-wave4"
)

$ErrorActionPreference = "Stop"
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
New-Item -ItemType Directory -Force -Path $SprintDir | Out-Null

$commonRules = @"
【厳守制約（C:\Inheritance / RimWorld 1.7.5037 rev1386）】
- C# 5 厳守（/langversion:5）。文字列補間($""), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（参照・言及・受理を禁止し、入力されたら例外で拒否すること）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準名称を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。
- 既存の RimWorld17*.cs・Mods/・Build/Build-1.7.ps1・Build/Run-PureTests.ps1・Tests\PureTests\・Tools/Enrich-StagedContent175037.ps1・Tools/Stage-Mod175036.ps1・Tests/*Smoke/・work/staging-mods-175036・work/local-strata-batch* は変更・新規ファイル配置禁止（Antigravity / Dot / Web Gemini / ローカル AI との競合防止）。
- 作業完了後は必ず以下でコンパイル確認し、0 warnings / 0 errors を確認して結果を簡潔に報告すること：
  powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w4-verify
"@

function Write-Prompt([string]$tag, [string]$body) {
    $path = Join-Path $SprintDir ("prompt-$tag.txt")
    $full = "=== Inheritance Sphere Codex CLI Wave 4 Batch $tag ===`n`n$body`n`n$commonRules`n"
    [IO.File]::WriteAllText($path, $full, $utf8NoBom)
}

# Phase 1 & 2: 16 brand-new pure C# 5 design-doc-core models + 16 unit test suites (202a..217b = 32 batches)
$modelSpecs = @(
    @{ Num="202"; Ns="Inheritance.Core";   Folder="Source\Core";   File="GeneBrowserQueryAndConflictModel.cs";       Topic="300遺伝子検索フィルタ（6文化/4分野/代謝/キーワード）・前提遺伝子検証・exclusionTags衝突理由判定・実効食料倍率(50%〜225%)算出の純C#5モデル" },
    @{ Num="203"; Ns="Inheritance.World";  Folder="Source\World";  File="InterStateWarFrontlineEngineModel.cs";      Topic="六国家全15ペアの領土要求→封鎖→開戦→補給線→前線推移→戦争疲弊→停戦/返還の自律戦争決定論純C#5モデル" },
    @{ Num="204"; Ns="Inheritance.World";  Folder="Source\World";  File="IntrigueEvidenceAndFalseFlagModel.cs";      Topic="裏切り5手口（援軍撤回/秘密協定/横流し/通行権悪用/国境寝返り）・兆候・調査依頼・誤情報(冤罪)訂正・信用低下と第三国警戒の純C#5モデル" },
    @{ Num="205"; Ns="Inheritance.World";  Folder="Source\World";  File="OccupiedCityTaxAndRebellionModel.cs";       Topic="占領都市の元文化保持・現管理国移転・3統治方針（現地自治/共同行政/直接統治）・守備/復興費控除後の純税収・反乱兆候理由の純C#5モデル" },
    @{ Num="206"; Ns="Inheritance.World";  Folder="Source\World";  File="PlayerCityEvacuationAndRecaptureModel.cs";  Topic="プレイヤー都市失陥の侵攻予告・優先退避（子供/負傷者/動物/積荷重量）・最後の一都市からの野営再起・残留住民個体記録＆奪還時状態引継の純C#5モデル" },
    @{ Num="207"; Ns="Inheritance.World";  Folder="Source\World";  File="HomeOnThisWorldCharterModel.cs";            Topic="全ルート共通到達イベント『この星の家』の5段階判定（単一大都市/多拠点連合両対応）・共同体名＆憲章3条・脱出誘導抑止の純C#5モデル" },
    @{ Num="208"; Ns="Inheritance.World";  Folder="Source\World";  File="SphereGazetteEditionModel.cs";              Topic="5日ごとの国家情勢報告『継承圏報知』号生成・他国戦力の推定帯＆情報確度（公的/使節/偵察）・直近24号アーカイブ純C#5モデル" },
    @{ Num="209"; Ns="Inheritance.World";  Folder="Source\World";  File="PlayerSettlementFourTierModel.cs";          Topic="プレイヤー拠点のL1村→L2町→L3都市→L4大都市ヒステリシス昇格・主都指定・平和4専門化（医療/交易/研究/文化）純C#5モデル" },
    @{ Num="210"; Ns="Inheritance.World";  Folder="Source\World";  File="DistrictPersistentMarketLedgerModel.cs";    Topic="NPC都市地区マップの永続残在庫・建物被害・再訪時の無償再補充防止（5日クールダウン）・滞在中開戦/管理国交代検知の純C#5モデル" },
    @{ Num="211"; Ns="Inheritance.World";  Folder="Source\World";  File="LiraSharedCrisisBudgetModel.cs";            Topic="ストーリーテラー《リラ・継ぎ手》複数拠点共通危機枠・新設小村への大軍連打防止・国家軍連動・無人化悪用防止の純C#5モデル" },
    @{ Num="212"; Ns="Inheritance.Core";   Folder="Source\Core";   File="NoEmpireRoyaltyProgressionModel.cs";        Topic="帝国除外時の六国家公的役職・個人名誉と外交信用の分離・精神技術と高度装備研究の代替入手経路・0-DLC縮退純C#5モデル" },
    @{ Num="213"; Ns="Inheritance.World";  Folder="Source\World";  File="MechAndInsectReplacementMapModel.cs";       Topic="設計書第9節の旧敵置換9経路（墜落船/虫巣/古代脅威/クラスター/メカニター/Ideology/Odyssey/グラヴ技術/素材代替）詰みゼロ検証純C#5モデル" },
    @{ Num="214"; Ns="Inheritance.Core";   Folder="Source\Core";   File="OptionalLocalAiSanitizerModel.cs";          Topic="任意ローカルAI連携（デフォルトOFF）の応答検疫（簡体字/Anomaly/長文/タイムアウト棄却＆標準日英テキスト即時フォールバック）純C#5モデル" },
    @{ Num="215"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="DelegatedPawnCustodyAndCrisisModel.cs";     Topic="委任拠点の住民・動物異動の二重登録防止台帳＆3択戦略危機（防衛/救援/退避・疫病・冬季補給途絶）純C#5モデル" },
    @{ Num="216"; Ns="Inheritance.Core";   Folder="Source\Core";   File="ModularDependencyMatrixModel.cs";           Topic="設計書第12節の個別導入モジュール（Core/6 Species/6 Arch/6 Ars/Exchange/Genes/World/Starts/Enemy/Replacement/Colony）依存組合せ検証純C#5モデル" },
    @{ Num="217"; Ns="Inheritance.World";  Folder="Source\World";  File="SixNation15PairMonteCarloModel.cs";         Topic="六陣営全15組の野戦・防衛・攻城・補給遮断・長期戦パワーバランス決定論評価＆常勝/即滅亡/永久膠着検知純C#5モデル" }
)

foreach ($m in $modelSpecs) {
    $aTag = "$($m.Num)a"
    $bTag = "$($m.Num)b"
    $modelPath = Join-Path $m.Folder $m.File
    $testDir   = "Tests\Batch$($m.Num)"
    $testFile  = Join-Path $testDir ($m.File -replace '\.cs$','Tests.cs')

    Write-Prompt $aTag @"
タスク（純粋 C# 5 モデル実装）：
新規の純粋 C# 5 モデルファイル `$modelPath`（名前空間 `$($m.Ns)`）を作成してください。
要件：
- 対象テーマ：$($m.Topic)
- RimWorld/Unity 名前空間へ依存しない完全独立の純粋 C# 5 モデルとして完結させ、既存の製品コード・RimWorld17*.cs は一切変更しないこと。
- 不変値型または厳密検証付きスナップショット、明確な入力検証（null/空/範囲外/重複/Anomaly 文字列の拒否）、System.Xml のみを使った正規化 XML シリアライズ/デシリアライズ（DTD 禁止）＆SHA-256 整合ダイジェストを実装すること。
- `Build/Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w4-verify` が 0 warnings / 0 errors で通ることを確認すること。
"@

    Write-Prompt $bTag @"
タスク（網羅単体テスト作成＆実行）：
Batch $aTag で作成された `$modelPath` に対する独立 C# 5 単体テスト `$testFile` を新規作成し、実際にコンパイル＆実行して全テスト PASS（0 failed）を確認してください。
要件：
- 正常系全パターン、境界値、異常入力拒否（null/空/範囲外/重複/Anomaly 拒否）、XML ラウンドトリップ完全一致、正常 XML を起点とした属性/要素変異＆再計算済みダイジェストの拒否、DTD 注入拒否を最低 30 アサーション以上検証すること。
- テスト実行は `C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /langversion:5 /warnaserror+` で `$modelPath` と `$testFile`（必要最小限の純粋依存のみ）を `C:\Inheritance\work\codex-sprint-20261215-wave4\test-$bTag.exe` としてビルドし、PowerShell .NET ホストで `Main` を呼び出して 0 failed を確認すること。
- `Build/Run-PureTests.ps1` および `Tests\PureTests\` フォルダは変更・ファイル配置厳禁（必ず `$testFile` すなわち `Tests\Batch$($m.Num)\` 配下のみに配置すること）。
"@
}

# Phase 3: 8 High-Impact Audits (Local Batch 4 & 5), Master Runner, 40Y Full-Design-Doc Stress, Fuzz & Tier-2 Review (218a..221b)
Write-Prompt "218a" @"
タスク（ローカル AI Batch 4 全 300 件の完全検疫＆即採用トップ 60 抽出 — 読み取り専用）：
`Tools\Audit-LocalDraftsBatch4_300.ps1` を新規作成・実行し、`work\local-strata-batch4-20261215\outputs`（全 300 件）を読み取り専用で採点してください。
- 正準固有名詞準拠・簡体字 0・Anomaly 0・EN/JA 構成・文字数を 0〜100 点で自動採点し、`work\codex-sprint-20261215-wave4\LocalDraftsBatch4_300_AuditReport.md` に統計・要清掃リスト・即採用トップ 60 フレーズを出力すること。
"@

Write-Prompt "218b" @"
タスク（ローカル AI Batch 5 300 遺伝子図鑑＆建築/異種族草案の検疫ツール作成＆実行 — 読み取り専用）：
`Tools\Audit-LocalDraftsBatch5_450.ps1` を新規作成・実行し、`work\local-strata-batch5-20261215\outputs` に存在する完了済み全ファイル（最大 450 件）を読み取り専用で採点してください。
- 遺伝子 defName 一致・簡体字 0・Anomaly 0・EN/JA 構成を検査し、`work\codex-sprint-20261215-wave4\LocalDraftsBatch5_AuditReport.md` に結果と高品質遺伝子解説サンプル一覧を出力すること（稼働中でも安全に完了済みファイルのみ読み取ること）。
"@

Write-Prompt "219a" @"
タスク（Wave 1〜4 全スイート常設一括テストランナー作成＆実行）：
`Build\Run-Batch130To217Tests.ps1` を新規作成・実行し、`Tests\Batch130`〜`Tests\Batch217` に存在する全単体・統合スイートを `csc.exe /langversion:5 /warnaserror+` で個別コンパイル＆実行し、1件でも失敗があれば非ゼロ終了コードで失敗伝播する常設ランナーを構築してください。
- 結果を `work\codex-sprint-20261215-wave4\Batch130To217_Summary.md` に出力すること。`Build\Run-PureTests.ps1` は変更禁止。
"@

Write-Prompt "219b" @"
タスク（設計書全 16 章貫通 40 年間 2,400 日グランド統合テスト作成＆実行）：
`Tests\Batch219\DesignDoc16ChapterEndToEndModelTests.cs` を新規作成し、Wave 4（Batch 202a〜217a の全 16 モデル）を横断結合した 40 年間（2,400 日・160 季節・6 文化×4 季節＝全 24 通り完全到達）のグランド統合テスト（戦争・裏切り調査・占領統治・都市失陥と奪還・《この星の家》到達・新聞 24 号・リラ危機枠・任意 AI 検疫フォールバック）を実装・コンパイル・実行して 0 failed を確認してください。
"@

Write-Prompt "220a" @"
タスク（Wave 4 全 16 モデル × 12 ケース＝192 ケース正常 XML 変異＆セキュリティファズテスト）：
`Tests\Batch220\Wave4SecurityAndBoundaryFuzzTests.cs` を新規作成し、Wave 4 全 16 モデルに対して 192 ケース以上の決定論ファズテスト（XXE/DTD 注入、正常 XML 起点の属性/子要素変異、再計算済みダイジェスト改ざん、極端境界値、DLC 16 組合せ、Anomaly 拒否）を実装・コンパイル・実行して 0 failed を確認してください。
"@

Write-Prompt "220b" @"
タスク（Dot サブエージェントパック進捗＆残ギャップ自動突合ツール作成＆実行 — 読み取り専用）：
`Tools\Audit-DotPackReadiness175037.ps1` を新規作成・実行し、`Docs\DotSubagentPack_20261215.md` に記載された `DOT-01`〜`DOT-24` の担当ファイル実在状況・ビルド状態・未着手リストを自動チェックし、`work\codex-sprint-20261215-wave4\DotPackReadiness_Report.md` に出力してください。
"@

Write-Prompt "221a" @"
タスク（Wave 4 全成果物 一括ビルド＆回帰テスト最終検証）：
以下をすべて実際に実行し、証拠ログと合計テスト数（既存 PureTests と新規バッチを混同せず分離記載）を報告してください：
1. `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175037-codexw4-verify`（6 ターゲット 0 warnings / 0 errors）
2. `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1`（既存 23,031 件 0 failed）
3. `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-Batch130To217Tests.ps1`（全スイート 0 failed）
4. `Tests\Batch219` と `Tests\Batch220` の 2 本の統合＆ファズテスト実行（0 failed）
"@

Write-Prompt "221b" @"
タスク（Wave 4 独立 Tier 2 最終検収レビュー総括）：
Batch 202a〜221a の全成果物（新規 16 純粋モデル・18 テストスイート・4 監査ツール・各レポート）を独立レビューし、`work\codex-sprint-20261215-wave4\221b-Tier2-Wave4FinalReview.md` に P0/P1/P2 指摘・次期 Tier 1 配線優先度トップ 5・設計書 16 章達成度メモをまとめてください。
"@

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt').Count
Write-Output ("GENERATED_WAVE4_PROMPTS={0} DIR={1}" -f $count, $SprintDir)
