[CmdletBinding()]
param(
    [string]$SprintDir = "C:\Inheritance\work\codex-sprint-20261214-wave2"
)

$ErrorActionPreference = "Stop"
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
New-Item -ItemType Directory -Force -Path $SprintDir | Out-Null

$commonRules = @"
【厳守制約（C:\Inheritance / RimWorld 1.7.5037 rev1386）】
- C# 5 厳守（/langversion:5）。文字列補間($""), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（参照・言及・受理を禁止し、入力されたら例外で拒否すること）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準名称を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere)。
- 既存の RimWorld17*.cs・Mods/・Build/Build-1.7.ps1・Build/Run-PureTests.ps1・Tests\PureTests\・Tools/Enrich-StagedContent175037.ps1・Tools/Stage-Mod175036.ps1・Tests/*Smoke/・work/staging-mods-175036 は変更・新規ファイル配置禁止（Antigravity Tier 1 作業との競合防止）。
- 作業完了後は必ず以下でコンパイル確認し、0 warnings / 0 errors を確認して結果を簡潔に報告すること：
  powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w2-verify
"@

function Write-Prompt([string]$tag, [string]$body) {
    $path = Join-Path $SprintDir ("prompt-$tag.txt")
    $full = "=== Inheritance Sphere Codex CLI Wave 2 Batch $tag ===`n`n$body`n`n$commonRules`n"
    [IO.File]::WriteAllText($path, $full, $utf8NoBom)
}

# Phase 1: 19 independent pure C# 5 model pairs (146a..161b + 166a..168b = 38 batches)
$modelSpecs = @(
    @{ Num="146"; Ns="Inheritance.Core";   Folder="Source\Core";   File="XenotypeMetabolismBalanceModel.cs";          Topic="16異種族（6基本種＋10特化種）の biostatMet 実効収支・遺伝子排他タグ衝突ゼロ検証・食料消費率（50%〜225%）評価・過剰代謝負担時の補償遺伝子提案純C#5モデル" },
    @{ Num="147"; Ns="Inheritance.Core";   Folder="Source\Core";   File="CulturalArsenalTacticalProfileModel.cs";     Topic="6文化×武器（近接6＋射撃6：散弾16/吹矢22/水圧23/反響30/長弓31/狙撃40）＋衣服12＋建築24の戦術役割DPS/射程/コスト効率・外れ値検知純C#5モデル" },
    @{ Num="148"; Ns="Inheritance.World";  Folder="Source\World";  File="CityDistrictEconomyFlowModel.cs";            Topic="24都市（Tier 1..4）の市街地訪問時の取引枠・首都二重商人（拠点商人＋キャラバン商人）・特産品在庫補充・友好度交渉（+5..+8）収支循環＆シルバー無限増殖防止純C#5モデル" },
    @{ Num="149"; Ns="Inheritance.World";  Folder="Source\World";  File="MultiYearDiplomacyStabilityModel.cs";        Topic="6国家間の5日周期外交イベント（D01..D10）・同盟/中立/敵対遷移・領土安全度4段階・10年間長期シミュレーション安定性＆発散検知純C#5モデル" },
    @{ Num="150"; Ns="Inheritance.Core";   Folder="Source\Core";   File="SaveMigrationForwardCompatModel.cs";         Topic="SaveHeader Schema 8→9→将来10の前方/後方互換検証・Scribeキー命名規約（INH_プレフィックス/重複禁止）・破損スナップショット安全縮退純C#5モデル" },
    @{ Num="151"; Ns="Inheritance.Core";   Folder="Source\Core";   File="ModLoadOrderDiagnosticsModel.cs";            Topic="LoadFolders.xml の DLC 条件分岐（Royalty/Ideology/Biotech/Odyssey 全16組合せ・0-DLC安全・Anomaly完全除外）と MOD ロード順（Core→World→Colony）診断純C#5モデル" },
    @{ Num="152"; Ns="Inheritance.World";  Folder="Source\World";  File="TradeCaravanScheduleModel.cs";               Topic="6国家アニメ種族隊商の来訪周期・季節/友好度による規模・交易在庫ロール・拠点防衛時の同盟援軍派遣クールダウン計算純C#5モデル" },
    @{ Num="153"; Ns="Inheritance.World";  Folder="Source\World";  File="AlliedReinforcementScoreModel.cs";           Topic="同盟援軍要請の戦力ポイント配分・脅威度スケーリング・友好度消費・6文化別兵科構成（星墓重歩兵/鉄樹衛生兵/炉工兵/白冠儀仗/潮環水陸/空標狙撃）純C#5モデル" },
    @{ Num="154"; Ns="Inheritance.World";  Folder="Source\World";  File="ProsperityVictoryArcAuditModel.cs";          Topic="繁栄度スコア6本柱（外交/交易/技術/文化遺産/防衛/委任網、合計1000点）と5段階称号ランクの到達曲線・ソフトロック防止・進行監査純C#5モデル" },
    @{ Num="155"; Ns="Inheritance.Core";   Folder="Source\Core";   File="BackstoryTraitCompatibilityModel.cs";        Topic="6文化×3職能（36バックストーリー）とバニラ特性（Trait）・労働不可タグ（WorkTags）・初期スキル補正の競合ゼロ検証＆推奨編成純C#5モデル" },
    @{ Num="156"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="SeasonalFoodAndHeatingModel.cs";             Topic="委任拠点5専門の季節別食料消費・冬季暖房電力需要・遠隔補給遅延・備蓄枯渇アラート閾値（7日/3日/緊急）決定論純C#5モデル" },
    @{ Num="157"; Ns="Inheritance.Core";   Folder="Source\Core";   File="WorkshopMetadataValidationModel.cs";         Topic="Steam Workshop 3 MOD（About.xml/LoadFolders.xml/Preview.png 640x360/パッケージID・依存・バージョン 0.4.17・日英説明文字数）自動検収純C#5モデル" },
    @{ Num="158"; Ns="Inheritance.World";  Folder="Source\World";  File="OpeningLetterAndMilestoneDirectorModel.cs";  Topic="8起源シナリオ別の初日導入書簡＋8大拠点マイルストーン＋年次季節祭（年×季節キー重複防止）の日英テンプレート整合＆発火条件純C#5モデル" },
    @{ Num="159"; Ns="Inheritance.World";  Folder="Source\World";  File="OdysseyOrbitalRelayNetworkModel.cs";         Topic="Odyssey 導入時の6文化軌道リレー＆地上リレー接続網・スキャン報酬・電力負荷・Odyssey 非導入時の完全無害縮退契約純C#5モデル" },
    @{ Num="160"; Ns="Inheritance.Core";   Folder="Source\Core";   File="ArtAssetManifestAndAtlasModel.cs";           Topic="132カスタムPNG（60アイテム＋6種族男女頭/胴/アイコン＋3 Workshop Preview＋将来の髪型H01..H09・還元群7ユニット）解像度/透過/参照パス完全整合純C#5モデル" },
    @{ Num="161"; Ns="Inheritance.Colony"; Folder="Source\Colony"; File="DelegatedIncidentRecoveryModel.cs";          Topic="委任拠点の医療/製造未解決状態（HeldUnresolved）からの明示的回復手順・予約在庫解放・監査ログ記録・再発防止不変条件純C#5モデル" },
    @{ Num="166"; Ns="Inheritance.World";  Folder="Source\World";  File="SixNationTreatyAndCouncilBalanceModel.cs";   Topic="六国家二国間3条約（通商/文化交流/相互防衛、全18枠）・10日通商配当のSilverスタック500分割・15日合同評議会4大決議の長期経済＆友好バランス純C#5モデル" },
    @{ Num="167"; Ns="Inheritance.World";  Folder="Source\World";  File="CulturalOrderTerminalPricingModel.cs";       Topic="六文化×36品特注発注端末の基準価格1.25倍・友好度＋通商条約による最大25%割引・バニラ売却0.6倍に対するシルバー無限増殖不可能証明＆良品昇格ルール純C#5モデル" },
    @{ Num="168"; Ns="Inheritance.World";  Folder="Source\World";  File="LiveAlertRoutingAndCooldownModel.cs";        Topic="実機右サイドバーライブアラート3種（都市包囲警報/文化依頼納品可能/通商配当受領可）の優先度・60Tickキャッシュ・クリック遷移先・通知過多防止純C#5モデル" }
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
- `Build/Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w2-verify` が 0 warnings / 0 errors で通ることを確認すること。
"@

    Write-Prompt $bTag @"
タスク（網羅単体テスト作成＆実行）：
Batch $aTag で作成された `$modelPath` に対する独立 C# 5 単体テスト `$testFile` を新規作成し、実際にコンパイル＆実行して全テスト PASS（0 failed）を確認してください。
要件：
- 正常系全パターン、境界値、異常入力拒否（null/空/範囲外/重複/Anomaly 拒否）、XML ラウンドトリップ完全一致、正常 XML を起点とした属性/要素変異＆再計算済みダイジェストの拒否、DTD 注入拒否を最低 30 アサーション以上検証すること。
- テスト実行は `C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /langversion:5 /warnaserror+` で `$modelPath` と `$testFile`（必要最小限の純粋依存のみ）を `C:\Inheritance\work\codex-sprint-20261214-wave2\test-$bTag.exe` としてビルドし実行（または PowerShell .NET ホストで `Main` を呼び出して）0 failed を確認すること。
- `Build/Run-PureTests.ps1` および `Tests\PureTests\` フォルダは変更・ファイル配置厳禁（必ず `$testFile` すなわち `Tests\Batch$($m.Num)\` 配下のみに配置すること）。
"@
}

# Phase 2 & 3: 14 QA / Deep Audit / Archive Verification / Stress / Fuzz / Final Review batches (162a..164b, 169a..171b)
Write-Prompt "162a" @"
タスク（Batch 130〜169 常設一括テストランナー作成＆実行 — 145b P1-2 対応）：
`Build\Run-Batch130To169Tests.ps1` を新規作成・実行し、Wave 1（`Tests\Batch130`〜`144`）および Wave 2（`Tests\Batch146`〜`169`）に存在する全単体・統合テストスイートを `C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /langversion:5 /warnaserror+` で個別コンパイル＆実行し、1件でも失敗があれば確実に非ゼロ終了コードで失敗伝播する常設ランナーを構築してください。
- 実行結果一覧（スイート数・PASS/FAIL・所要時間・入力ハッシュ）を `work\codex-sprint-20261214-wave2\Batch130To169_Summary.md` に出力すること。
- 既存の `Build\Run-PureTests.ps1` は変更禁止。
"@

Write-Prompt "162b" @"
タスク（ローカル AI 220 件草案の完全採点＆即採用トップ 40 フレーズ抽出）：
`Tools\Audit-LocalDrafts220.ps1` を活用または拡張した読み取り専用スクリプト `Tools\Extract-CuratedLocalDrafts220.ps1` を作成・実行し、`work\local-strata-batch-20261214\outputs`（120件）と `work\local-strata-batch2-20261214\outputs`（100件）から正準名称準拠・簡体字0・Anomaly0・日英対応が最も高品質なトップ 40 フレーズを抽出し、`work\codex-sprint-20261214-wave2\LocalDrafts220_CuratedTop40.md` へ出力してください（元ファイルは一切改変禁止）。
"@

Write-Prompt "163a" @"
タスク（Steam RimWorld 1.7.5037 バニラ XML 実体照合ディープスキーマ監査）：
`Tools\Audit-Vanilla175037DeepSchema.ps1` を新規作成・実行し、`work\staging-mods-175036` 配下の全 XML 定義を実ゲーム `C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Data`（Core/Royalty/Ideology/Biotech/Odyssey、Anomaly 除外）と読み取り専用で照合してください。
- 全 `ParentName`・`defaultProjectile`・`soundCast`・`prerequisites`・`researchPrerequisites`・`exclusionTags`・カスタム `texPath`/`iconPath` の実在性を検証し、実行時刻・ステージマニフェスト SHA-256 付きで `work\codex-sprint-20261214-wave2\Vanilla175037DeepSchema_AuditReport.md` に出力すること。
"@

Write-Prompt "163b" @"
タスク（Source 全 C# ソースの静的コード品質・C#5 規約・未テスト棚卸し監査）：
`Tools\Audit-PureCSharpCodeQuality.ps1` を新規作成・実行し、`Source\Core`・`Source\World`・`Source\Colony` 配下の全 `.cs` ファイルを読み取り専用で静的監査してください。
- 禁止構文（`$"..."`, `?.`, `??`, `nameof(`, `=>`）、`System.Xml.Linq`、`Anomaly` 言及、空の `catch`、未テストモデルの棚卸しを行い、`work\codex-sprint-20261214-wave2\PureCSharpCodeQuality_AuditReport.md` に出力すること。
"@

Write-Prompt "169a" @"
タスク（実配布 ZIP アーカイブの実体・画像デコード・SHA-256 完全監査 — 145b P1-3 対応）：
`Tools\Verify-ReleaseArchiveIntegrity175037.ps1` を新規作成・実行し、実際の配布アーカイブ `work\release-package-175037\InheritanceSphere_0.4.17-rw1.7.5037.zip` を `System.IO.Compression.ZipFile` で読み取り専用に開いて以下を実体検証してください：
1. アーカイブ自体の SHA-256 と内包全ファイル数・各ファイルサイズ・`About.xml` / `LoadFolders.xml` / 全 `.xml` の `System.Xml` パース（DTD 禁止）
2. 3 MOD の `Preview.png` を `System.Drawing.Image` で実デコードし 640x360 解像度であることを実測確認
3. 全 132 カスタム PNG の非破損実デコード確認と Anomaly 文字列 0 件確認
結果を `work\codex-sprint-20261214-wave2\ReleaseArchiveIntegrity_Report.md` に出力すること（ZIP およびステージングは一切改変禁止）。
"@

Write-Prompt "169b" @"
タスク（Wave 1 12 モデル向け：全 24 通り文化×季節到達＆正常 XML 変異ファズ補強 — 145b P2-1/P2-2 対応）：
`Tests\Batch169\Full24CultureSeasonAndMutatedXmlTests.cs` を新規作成・コンパイル・実行し、Wave 1 の 12 モデルについて以下を 0 failed で検証してください：
1. 統合シミュレーションで 6 文化 × 4 季節 ＝ 全 24 通りすべてに到達することを明示追跡・アサートすること（145b P2-2 の 12/24 盲点を完全解消）。
2. 全 12 モデルの正常生成 XML を起点に、各属性・子要素を 1 箇所ずつ変異させ（さらに改変後に SHA-256 ダイジェストを再計算した悪意ある改変データを含む）、不正値・境界外・重複・順序崩れが確実に拒否されることを検証すること（145b P2-1 解消）。
"@

Write-Prompt "170a" @"
タスク（全 Def 全フィールド単位の精密翻訳＆4 DLC 条件別ロード実効監査 — 145b P2-3 対応）：
`Tools\Audit-DlcFieldLevelLocalization175037.ps1` を新規作成・実行し、`work\staging-mods-175036` 内の `Inheritance.Core/LoadFolders.xml` と `Inheritance.World/LoadFolders.xml` の `IfModActive` 条件を実際に評価したうえで、Base 0-DLC / Biotech / Royalty / Ideology / Odyssey / All-4-DLC の各構成ごとにロードされる Def の `label`・`description`・`stages.0.label` 等のフィールド単位日本語翻訳率を算出し、`work\codex-sprint-20261214-wave2\DlcFieldLevelLocalization_Report.md` に出力してください。
"@

Write-Prompt "170b" @"
タスク（Steam 1.7.5037 実 Biotech GeneDefs 継承解決による 16 異種族実効代謝監査 — 145b P2-5 対応）：
`Tools\Audit-EffectiveXenotypeMetabolism175037.ps1` を新規作成・実行し、`C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Data\Biotech\Defs\GeneDefs` の実 XML（`ParentName` 継承および `GeneTemplateDef` 展開含む）と `work\staging-mods-175036\Inheritance.Core\Defs\Inheritance_17\Genes_300.xml`・`Xenotypes_16.xml` を読み取り専用で結合解決し、全 16 異種族の **実効 `biostatMet`・食料消費倍率(%)・実効排他タグ衝突件数** を算出して `work\codex-sprint-20261214-wave2\EffectiveXenotypeMetabolism_Report.md` に出力してください。
"@

Write-Prompt "164a" @"
タスク（20 年間 1200 日グランドキャンペーン横断ストレステスト作成＆実行）：
`Tests\Batch164\TwentyYearGrandCampaignStressTests.cs` を新規作成し、Wave 2（Batch 146a〜161a および 166a〜168a の全 19 モデル）を横断結合した 20 年間（1200 日・80 季節・6文化×4季節＝全24通り完全到達保証）の統合シミュレーション＆XML ラウンドトリップ＆SHA-256 一貫性テストを実装・コンパイル・実行して 0 failed を確認してください。
"@

Write-Prompt "164b" @"
タスク（190 ケース決定論セキュリティ＆正常 XML 変異ファズテスト作成＆実行）：
`Tests\Batch164\SecurityAndTamperFuzzTests.cs` を新規作成し、Wave 2 全 19 モデルに対し、決定論シードによる 190 ケース以上（1モデルあたり最低 10 ケース：XXE/DTD 注入、正常 XML 起点のフィールド変異、ダイジェスト再計算済み不正データ、極端な境界値/負数/オーバーフロー、DLC 16 組合せ、Anomaly 文字列混入拒否）のファズテストを実装・コンパイル・実行して 0 failed を確認してください。
"@

Write-Prompt "171a" @"
タスク（Wave 2 全成果物 一括ビルド＆回帰テスト最終検証）：
以下をすべて実際に実行し、証拠ログと合計テスト数（既存 PureTests と新規バッチを混同せず分離記載）を報告してください：
1. `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175037-codexw2-verify`（6 ターゲット 0 warnings / 0 errors）
2. `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1`（既存 23,031 件 0 failed）
3. `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-Batch130To169Tests.ps1`（全スイート 0 failed）
4. `Tests\Batch164` の 2 本のストレステスト＆ファズテスト実行（0 failed）
"@

Write-Prompt "171b" @"
タスク（Wave 2 独立 Tier 2 最終検収レビュー総括）：
Batch 146a〜171a の全成果物（新規 19 純粋モデル・22 テストスイート・6 監査＆実アーカイブ検証ツール・各レポート）を独立レビューし、`work\codex-sprint-20261214-wave2\171b-Tier2-Wave2FinalReview.md` に `145b` 指摘の解消状況・残存する P0/P1/P2 指摘・Steam Workshop 公開前最終チェック結果を簡潔にまとめてください。
"@

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt').Count
Write-Output ("GENERATED_PROMPTS={0} DIR={1}" -f $count, $SprintDir)
