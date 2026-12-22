[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-sprint-20261219-wave10'
)

$ErrorActionPreference = 'Stop'
foreach ($d in @($SprintDir, (Join-Path $SprintDir 'patches'), (Join-Path $SprintDir 'curated-xml'), (Join-Path $SprintDir 'content-xml'))) {
    if (-not (Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null }
}

function Write-PromptFile([string]$tag, [string]$body) {
    $path = Join-Path $SprintDir ("prompt-$tag.txt")
    Set-Content -LiteralPath $path -Value $body -Encoding UTF8
}

function Get-CommonRules([string]$tag) {
    return @"
【厳守制約（C:\Inheritance / Steam RimWorld 1.7.5041 rev1065 / ChatGPT Pro 20並列・Antigravity 同時稼働セーフ）】
- C# 5 厳守（/langversion:5・/warnaserror+ 相当の警告ゼロ）。文字列補間(`$""`), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（参照・受理禁止、入力時は例外で拒否）。対象 DLC は Royalty / Ideology / Biotech / Odyssey（0-DLC Base でもエラーゼロ）。
- 3 DLL 依存方向を厳守：Source\Core は World/Colony 参照禁止。Source\Colony は World 参照禁止。Source\World は Colony 参照禁止。
- 正準名称を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。簡体字中国語は一切使用禁止。
- 【Antigravity 同時稼働ロック（絶対触らないこと）】：
  以下のファイル・フォルダは Antigravity（Tier 1）が並行編集中なので変更・作成禁止：
  - Source\World\RimWorld17WorldDashboardWindow.cs / Source\Colony\RimWorld17DelegatedDashboardWindow.cs
  - #20〜#29 の 10 UI コントローラ（RimWorld17TradeLedgerAndTariffController.cs 〜 RimWorld17SphereAchievementsController.cs）
  - Tools\UiPreview\ / Mods\ / Docs\ / Build\ / Tests\PureTests\ / Tests\*Smoke\ / work\staging-mods-175036\ / work\native-smoke-175036\ / work\release-package-175037\ / work\local-strata-batch*
- すべての新規パッチ・選別 XML・拡張 XML・レポートは C:\Inheritance\work\codex-sprint-20261219-wave10\ 配下に出力すること。
- 「Tier 1 判断待ち」で実装を先送りせず、本プロンプト記載の Tier 1 確定方針に従って必ず完遂すること。
- 作業完了後は以下の専用出力先でコンパイル確認（他並列ジョブと重なった場合は3秒待って1回再試行）、0 warnings / 0 errors を確認して結果を報告すること：
  powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w10\b-$tag
"@
}

$repairPairs = @(
    # 1..3: Wave 9 Missing 3 Runtime Classes (Tier 1 decisions finalized!)
    @{
        Id=457; Title='Wave 9 欠落稼働クラス補完(1/3)：潮環文化インシデントワーカー本実装'
        TaskA='新規ファイル `Source\World\RimWorld17Incident_TideringTradeConvoy.cs`（名前空間 `Inheritance.World`、`IncidentWorker` 継承）を完全実装してください。Tier 1 確定方針：潮環(Tidering)沿岸交易船団イベントとして、本拠地マップ null 防御・0-DLC 完全安全・特産品交換ボーナスと関税優遇レター発行（500 分割安全）・static 純粋計算ヘルパーを公開すること。'
        TaskB='`Source\World\RimWorld17Incident_TideringTradeConvoy.cs` を検証する `Tools\Verify-Batch457_Wave10.ps1` を作成・実行し、C# 5・3 DLL 依存方向・簡体字 0・Anomaly 0・実ビルド DLL 内の型存在を検証して `work\codex-sprint-20261219-wave10\457b-Verification.md` に出力（PASS・exit 0 を確認）。'
    },
    @{
        Id=458; Title='Wave 9 欠落稼働クラス補完(2/3)：還元群中枢ボス 4 フェーズ HediffComp（Core 自己完結）'
        TaskA='新規ファイル `Source\Core\RimWorld17HediffComp_SwarmBossCorePhase.cs`（名前空間 `Inheritance.Core`、`HediffCompProperties`＋`HediffComp` 継承）を完全実装してください。Tier 1 確定方針：Core 独立を厳守するため `Inheritance.World` は参照せず、Core 内自己完結の 4 フェーズ閾値（Phase1: 100%-75% / Phase2: 75%-50% / Phase3: 50%-25% / Phase4: <25%）・部位再生タイマー・Scribe 永続化（プレフィックス `INH_SwarmBossCore_`）・static 純粋フェーズ遷移計算関数を実装すること。'
        TaskB='`Source\Core\RimWorld17HediffComp_SwarmBossCorePhase.cs` を検証する `Tools\Verify-Batch458_Wave10.ps1` を作成・実行し、Core 独立（World/Colony 参照 0）・4 フェーズ遷移・Scribe プレフィックス・実ビルド成功を検証して `work\codex-sprint-20261219-wave10\458b-Verification.md` に出力（PASS・exit 0）。'
    },
    @{
        Id=459; Title='Wave 9 欠落稼働クラス補完(3/3)：都市ランドマーク＆6文化建築シナジー MapComponent（Colony 自己完結）'
        TaskA='新規ファイル `Source\Colony\RimWorld17MapComp_CityLandmarkBonus.cs`（名前空間 `Inheritance.Colony`、`MapComponent` 継承）を完全実装してください。Tier 1 確定方針：Colony 独立を厳守するため `Inheritance.World` は参照せず、マップ上の `INH_Arch_*` 建築数を安全集計して 6 文化別の快適・美観・断熱シナジー倍率を算出＆Scribe 永続化（プレフィックス `INH_LandmarkMap_`）し、static 純粋計算ヘルパーを公開すること。'
        TaskB='`Source\Colony\RimWorld17MapComp_CityLandmarkBonus.cs` を検証する `Tools\Verify-Batch459_Wave10.ps1` を作成・実行し、Colony 独立（World 参照 0）・Scribe プレフィックス・実ビルド成功を検証して `work\codex-sprint-20261219-wave10\459b-Verification.md` に出力（PASS・exit 0）。'
    },

    # 4..7: Wave 6 Missing Batches 250..257 (2 models per batch = 8 models + 8 tests, Tier 1 spec locked!)
    @{
        Id=460; Title='Wave 6 欠落 Batch 250〜251 純粋 C# 5 モデル本実装（Tier 1 仕様確定）'
        TaskA='`work\codex-sprint-20261216-wave6\prompt-250a.txt` と `prompt-251a.txt` を読み、未存在の純粋 C# 5 モデル 2 本をそのまま完全実装してください。Tier 1 確定方針：SchemaVersion=9 互換メタデータ、未知 XML 要素/属性は厳格拒否（例外送出）、System.Xml のみ（DTD 禁止・XmlResolver null）、Anomaly 拒否、SHA-256 ダイジェスト付き、既存コード変更禁止。'
        TaskB='Batch 250・251 の独立単体テスト（`Tests\Batch250\*.cs`・`Tests\Batch251\*.cs`）を作成・ビルド・実行し、各 35+ アサーション・0 failed を確認して `work\codex-sprint-20261219-wave10\460b-Verification.md` に出力。'
    },
    @{
        Id=461; Title='Wave 6 欠落 Batch 252〜253 純粋 C# 5 モデル本実装（Tier 1 仕様確定）'
        TaskA='`work\codex-sprint-20261216-wave6\prompt-252a.txt` と `prompt-253a.txt` を読み、未存在の純粋 C# 5 モデル 2 本を完全実装してください。Tier 1 確定方針：SchemaVersion=9 互換、未知キー厳格拒否、System.Xml（DTD 禁止・XmlResolver null）、Anomaly 拒否、SHA-256 ダイジェスト付き、既存コード変更禁止。'
        TaskB='Batch 252・253 の独立単体テスト（`Tests\Batch252\*.cs`・`Tests\Batch253\*.cs`）を作成・ビルド・実行し、各 35+ アサーション・0 failed を確認して `work\codex-sprint-20261219-wave10\461b-Verification.md` に出力。'
    },
    @{
        Id=462; Title='Wave 6 欠落 Batch 254〜255 純粋 C# 5 モデル本実装（Tier 1 仕様確定）'
        TaskA='`work\codex-sprint-20261216-wave6\prompt-254a.txt` と `prompt-255a.txt` を読み、未存在の純粋 C# 5 モデル 2 本を完全実装してください。Tier 1 確定方針：SchemaVersion=9 互換、未知キー厳格拒否、System.Xml（DTD 禁止・XmlResolver null）、Anomaly 拒否、SHA-256 ダイジェスト付き、既存コード変更禁止。'
        TaskB='Batch 254・255 の独立単体テスト（`Tests\Batch254\*.cs`・`Tests\Batch255\*.cs`）を作成・ビルド・実行し、各 35+ アサーション・0 failed を確認して `work\codex-sprint-20261219-wave10\462b-Verification.md` に出力。'
    },
    @{
        Id=463; Title='Wave 6 欠落 Batch 256〜257 純粋 C# 5 モデル本実装（Tier 1 仕様確定）'
        TaskA='`work\codex-sprint-20261216-wave6\prompt-256a.txt` と `prompt-257a.txt` を読み、未存在の純粋 C# 5 モデル 2 本を完全実装してください。Tier 1 確定方針：SchemaVersion=9 互換、未知キー厳格拒否、System.Xml（DTD 禁止・XmlResolver null）、Anomaly 拒否、SHA-256 ダイジェスト付き、既存コード変更禁止。'
        TaskB='Batch 256・257 の独立単体テスト（`Tests\Batch256\*.cs`・`Tests\Batch257\*.cs`）を作成・ビルド・実行し、Wave 6 全 30/30 テストが PASS することを証明して `work\codex-sprint-20261219-wave10\463b-Verification.md` に出力。'
    },

    # 8..13: Wave 9 Missing/Failed 6 Content XML Packs (440, 441, 443, 445, 447, 451)
    @{
        Id=464; Title='Wave 9 欠落コンテンツ補完(1/6)：白冠文化 専用クエスト＆物語 XML パック生成'
        TaskA='白冠(Whitecrown)固有の評議会調停・難民庇護・憲章護送等 6 クエスト/イベントの日英完全対訳 RimWorld 1.7 XML パックを `work\codex-sprint-20261219-wave10\content-xml\464a-WhitecrownQuests_{Defs,Keyed_JA,Keyed_EN}.xml` と `464a-WhitecrownQuests_Manifest.md` に生成してください（簡体字 0・Anomaly 0・正準名 100%・System.Xml パース済）。'
        TaskB='`464a-WhitecrownQuests_*.xml` を厳密検証する `Tools\Test-ContentPack464_Wave10.ps1` を作成・実行し、パース・defName一意・JA/ENキー一致・簡体字0・Anomaly0 を全 PASS（exit 0）確認し `work\codex-sprint-20261219-wave10\464b-Verification.md` に出力。'
    },
    @{
        Id=465; Title='Wave 9 コンテンツ修正(2/6)：潮環文化 専用クエスト XML クリーン完全版生成'
        TaskA='Wave 9 `441b` の失敗指摘（`work\codex-sprint-20261218-wave9\441b-Verification.md`）を解消した潮環(Tidering)専用クエスト 6 件の完全クリーン版を `work\codex-sprint-20261219-wave10\content-xml\465a-TideringQuests_{Defs,Keyed_JA,Keyed_EN}.xml` と `465a-TideringQuests_Manifest.md` に生成してください。'
        TaskB='`465a-TideringQuests_*.xml` を厳密検証する `Tools\Test-ContentPack465_Wave10.ps1` を作成・実行し、全項目 PASS（exit 0）を `work\codex-sprint-20261219-wave10\465b-Verification.md` に出力。'
    },
    @{
        Id=466; Title='Wave 9 コンテンツ修正(3/6)：還元群 8 ユニット PawnKind/Hediff/Weapon XML 完全版'
        TaskA='Wave 9 `443b` の 2 指摘（`work\codex-sprint-20261218-wave9\443b-Verification.md`）を完全解消し、`Docs\ArtDirection\ChatGPT_ReductionSwarm_8Units_4Sheets_2x2.md` 準拠の還元群 8 ユニット完全 XML パックを `work\codex-sprint-20261219-wave10\content-xml\466a-ReductionSwarmUnits_{Defs,Keyed_JA,Keyed_EN}.xml` と `466a-ReductionSwarmUnits_Manifest.md` に生成してください（Anomaly 0・簡体字 0）。'
        TaskB='`466a-ReductionSwarmUnits_*.xml` を厳密検証する `Tools\Test-ContentPack466_Wave10.ps1` を作成・実行し、8 ユニット全定義・既存 Def 非衝突・JA/EN一致・簡体字0・Anomaly0 を PASS（exit 0）確認し `work\codex-sprint-20261219-wave10\466b-Verification.md` に出力。'
    },
    @{
        Id=467; Title='Wave 9 コンテンツ修正(4/6)：24 都市 固有ランドマーク Def＋Keyed 完全版（24/24 全網羅）'
        TaskA='Wave 9 `445b` で欠落していた Def XML を完備し、6 文化×4 都市＝全 24 都市固有ランドマークの Def＋日英 Keyed 完全版を `work\codex-sprint-20261219-wave10\content-xml\467a-TwentyFourLandmarks_{Defs,Keyed_JA,Keyed_EN}.xml` と `467a-TwentyFourLandmarks_Manifest.md` に生成してください。'
        TaskB='`467a-TwentyFourLandmarks_*.xml` を厳密検証する `Tools\Test-ContentPack467_Wave10.ps1` を作成・実行し、24/24 都市の Def＋JA＋EN 全揃い・重複0・簡体字0 を PASS（exit 0）確認し `work\codex-sprint-20261219-wave10\467b-Verification.md` に出力。'
    },
    @{
        Id=468; Title='Wave 9 コンテンツ修正(5/6)：8 シナリオ 導入・転機・《この星の家》エンディング完全版'
        TaskA='Wave 9 `447b` の指摘を確認・解消し、原本準拠 8 シナリオ全件の導入・中盤転機・勝利エンディング分岐の Def/Keyed 完全版を `work\codex-sprint-20261219-wave10\content-xml\468a-EightScenarioStories_{Defs,Keyed_JA,Keyed_EN}.xml` と `468a-EightScenarioStories_Manifest.md` に生成してください。'
        TaskB='`468a-EightScenarioStories_*.xml` を厳密検証する `Tools\Test-ContentPack468_Wave10.ps1` を作成・実行し、8/8 シナリオ完備・JA/EN一致・簡体字0 を PASS（exit 0）確認し `work\codex-sprint-20261219-wave10\468b-Verification.md` に出力。'
    },
    @{
        Id=469; Title='Wave 9 欠落コンテンツ補完(6/6)：4-DLC 連携 PatchOperation XML パック（Tier 1 仕様確定）'
        TaskA='Tier 1 確定方針に基づき Royalty / Ideology / Biotech / Odyssey それぞれ `MayRequire="Ludeon.RimWorld.<DLC>"` 保護付きの安全な PatchOperation XML パック（Royalty: 非帝国 6 国家公的役職フレーバー、Ideology: 6 文化ミーム/戒律フレーバー、Biotech: 6 種族ゼノタイプ重み、Odyssey: 空標/軌道リレー測量ボーナス、Anomaly 一切禁止）を `work\codex-sprint-20261219-wave10\content-xml\469a-FourDlcSynergyPatches_{Defs,Keyed_JA,Keyed_EN}.xml` と `469a-FourDlcSynergyPatches_Manifest.md` に生成してください。'
        TaskB='`469a-FourDlcSynergyPatches_*.xml` を厳密検証する `Tools\Test-ContentPack469_Wave10.ps1` を作成・実行し、4 DLC すべての MayRequire 保護・Anomaly 0・System.Xml パース・JA/EN 一致を PASS（exit 0）確認し `work\codex-sprint-20261219-wave10\469b-Verification.md` に出力。'
    },

    # 14..16: Wave 9 Unfinished Curated 300 XML, Exact GeneDef Metabolism Patch, True JA/EN Parity Fill
    @{
        Id=470; Title='424 完遂：ローカル AI 6,162 件 → 簡体字ゼロ 300 件正式 Keyed XML 生成'
        TaskA='`work\local-strata-batch*` 全件（Batch 1〜14）を読み取り専用で走査する `Tools\Curate-LocalDraftsClean300_Wave10.ps1` を作成・実行し、簡体字 0・対象外 DLC 語 0・正準名一致の高品質 300 件（フレーバー/伝承/外交/24都市/リラ年代記/アイテム伝承 各50件＝計300件）を RimWorld 1.7 正式 `<LanguageData>` Keyed XML として必ず `work\codex-sprint-20261219-wave10\curated-xml\470a-InheritanceCurated300_JA.xml` と出典索引 `470a-Curated300Sources.md` に出力してください（未生成禁止）。'
        TaskB='`470a-InheritanceCurated300_JA.xml` を独立検証する `Tools\Test-Curated300Xml_Wave10.ps1` を作成・実行し、厳密 300 キー・キー重複 0・簡体字 0・対象外語 0・System.Xml パース・合成簡体字テストでの確実 FAIL を全 PASS（exit 0）確認し `work\codex-sprint-20261219-wave10\470b-Verification.md` に出力。'
    },
    @{
        Id=471; Title='425 完遂：実 Biotech GeneDef 解決版 専門ゼノタイプ代謝 -2..0 パッチ候補 XML 生成'
        TaskA='Tier 1 確定目標：全専門ゼノタイプの合計 `biostatMet` を厳密に `-2..0` の範囲に収めること。Steam `C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Data\Biotech\Defs\GeneDefs` および `Mods\` / `work\staging-mods-175036\` の実 `GeneDef` を読み取り専用で解決する `Tools\Build-ExactMetabolismRebalance_Wave10.ps1` を作成・実行し、必ず実 PatchOperation XML を `work\codex-sprint-20261219-wave10\patches\471a-XenotypeMetabolismPatch_Candidate.xml` と計算証明 `471a-MetabolismExactProof.md` に出力してください（未生成禁止）。'
        TaskB='`471a-XenotypeMetabolismPatch_Candidate.xml` の仮想適用シミュレーションを行う `Tools\Test-ExactMetabolismRebalance_Wave10.ps1` を作成・実行し、適用後すべての専門ゼノタイプが `-2..0` 収束・未解決遺伝子 0・Anomaly 0 を PASS（exit 0）確認し `work\codex-sprint-20261219-wave10\471b-Verification.md` に出力。'
    },
    @{
        Id=472; Title='426 完遂：JA/EN 真の不足 Keyed 補完 XML 生成＆検出器 v3 完全修復'
        TaskA='`Mods\`・`work\staging-mods-175036\`・`Source\*\RimWorld17*.cs` を読み取り専用で解析する `Tools\Audit-JaEnTrueParityV3_Wave10.ps1` を作成・実行し、正常 Def 本文を誤カウントせず真の片側欠落 Keyed キーをすべて抽出し、非空の即適用可能補完 XML を `work\codex-sprint-20261219-wave10\patches\472a-TrueMissingJaEnKeys_Candidate.xml` と `472a-JaEnParityV3Report.md` に出力してください（プレースホルダ `{0}` 一致・簡体字 0）。'
        TaskB='`Tools\Audit-JaEnTrueParityV3_Wave10.ps1` の独立セルフテスト `Tools\Test-JaEnTrueParityV3_Wave10.ps1` を作成・実行し、正常/JA欠落/EN欠落/プレースホルダ不一致/簡体字混入の 5 ケース全 PASS（exit 0）を証明し `work\codex-sprint-20261219-wave10\472b-Verification.md` に出力。'
    },

    # 17..23: Repair ALL 7 Wave 9 Failing v2 Auditors -> v3 (100% Green Self-Tests!)
    @{
        Id=473; Title='監査器 v3 修復(1/7)：対象外 DLC ガード vs 真違反 100% 分離監査器（5/5 PASS）'
        TaskA='Wave 9 `427b` の 3/5 失敗原因を修正した `Tools\Audit-ExcludedDlcStrictV3_Wave10.ps1` を作成・実行し、拒否ガードコードと真の違反を 100% 分離した実監査レポートを `work\codex-sprint-20261219-wave10\473a-ExcludedDlcStrictV3Report.md` に出力してください。'
        TaskB='`Tools\Test-ExcludedDlcStrictV3_Wave10.ps1` を作成・実行し、5/5 全合成ケース（正常・ガードコード・違反文書・違反コード・簡体字混入）100% PASS（exit 0）を証明し `work\codex-sprint-20261219-wave10\473b-Verification.md` に出力。'
    },
    @{
        Id=474; Title='監査器 v3 修復(2/7)：Scribe 動的/継承キー＆0-DLC 監査器（8/8 PASS）'
        TaskA='Wave 9 `428b` の対象欠落を解消した `Tools\Audit-ScribeAndZeroDlcV3_Wave10.ps1` を作成・実行し、既存アダプター 2 箇所の対象外 DLC 参照修正案と全 Scribe キー検査結果を `work\codex-sprint-20261219-wave10\patches\474a-ScribeAndZeroDlcV3Report.md` に出力してください。'
        TaskB='`Tools\Test-ScribeAndZeroDlcV3_Wave10.ps1` を作成・実行し、8/8 全合成判定 100% PASS（exit 0）を証明し `work\codex-sprint-20261219-wave10\474b-Verification.md` に出力。'
    },
    @{
        Id=475; Title='監査器 v3 修復(3/7)：Def 758 vs 688 厳密内訳＆重複/参照欠落検出器（100% PASS）'
        TaskA='Wave 9 `429b` の参照欠落見逃しを完全修正した `Tools\Audit-DefExactBreakdownV3_Wave10.ps1` を作成・実行し、差分 70 の完全内訳と実参照検証結果を `work\codex-sprint-20261219-wave10\475a-DefExactBreakdownV3Report.md` に出力してください。'
        TaskB='`Tools\Test-DefExactBreakdownV3_Wave10.ps1` を作成・実行し、重複 defName・欠損親 Abstract・参照切れ・正常 XML 全ケース 100% PASS（exit 0）を証明し `work\codex-sprint-20261219-wave10\475b-Verification.md` に出力。'
    },
    @{
        Id=476; Title='監査器 v3 修復(4/7)：1.7.5041 API シンボル互換検査器（実メタデータ照合）'
        TaskA='Wave 9 `431b` の限界を解消し、C# 5 コンパイラまたは PE メタデータ解析で Steam 1.7.5041 `Assembly-CSharp.dll` 上の全参照型・メソッドの存在を検証する `Tools\Audit-ApiCompat175041V3_Wave10.ps1` を作成・実行し、`work\codex-sprint-20261219-wave10\476a-ApiCompat175041V3Report.md` に出力してください。'
        TaskB='`Tools\Test-ApiCompat175041V3_Wave10.ps1` を作成・実行し、実在 API と欠損 API を 100% 弁別（PASS・exit 0）して `work\codex-sprint-20261219-wave10\476b-Verification.md` に出力。'
    },
    @{
        Id=477; Title='監査器 v3 修復(5/7)：全 143 PNG＆texPath 方向サフィックス 5 区分分類器'
        TaskA='Wave 9 `432b` の対象欠落を解消した `Tools\Audit-ArtTexPathExactV3_Wave10.ps1` を作成・実行し、方向サフィックス解決済みの 5 区分分類結果を `work\codex-sprint-20261219-wave10\477a-ArtTexPathExactV3Report.md` に出力してください。'
        TaskB='`Tools\Test-ArtTexPathExactV3_Wave10.ps1` を作成・実行し、5 区分すべての合成テスト 100% PASS（exit 0）を証明し `work\codex-sprint-20261219-wave10\477b-Verification.md` に出力。'
    },
    @{
        Id=478; Title='監査器 v3 修復(6/7)：全 26 UI Scribe 衝突検出＆0-DLC マトリクス検査器'
        TaskA='Wave 9 `433b` の衝突判定未証明を解消した `Tools\Audit-All26UiMatrixV3_Wave10.ps1` を作成・実行し、全 26 UI コントローラの Scribe 一意性・0-DLC 安全性を `work\codex-sprint-20261219-wave10\478a-All26UiMatrixV3Report.md` に出力してください。'
        TaskB='`Tools\Test-All26UiMatrixV3_Wave10.ps1` を作成・実行し、実ファイル 26 件検出＋合成 Scribe 衝突テストの確実検出（PASS・exit 0）を `work\codex-sprint-20261219-wave10\478b-Verification.md` に出力。'
    },
    @{
        Id=479; Title='監査器 v3 修復(7/7)：全純粋モデル＆稼働ブリッジ配線グラフ（partial 誤分類 0）'
        TaskA='Wave 9 `434b` の同名 partial 誤分類を完全修正した `Tools\Audit-ModelWiringGraphV3_Wave10.ps1` を作成・実行し、重複誤報ゼロの完全配線マップを `work\codex-sprint-20261219-wave10\479a-ModelWiringGraphV3Report.md` に出力してください。'
        TaskB='`Tools\Test-ModelWiringGraphV3_Wave10.ps1` を作成・実行し、partial クラス正常処理＋真の重複型検出（PASS・exit 0）を `work\codex-sprint-20261219-wave10\479b-Verification.md` に出力。'
    },

    # 24..26: Repair Wave 9 False-Positive Verifier Scripts (394, 395, 399, 408, 417) -> Clean Wave 10 Verifiers
    @{
        Id=480; Title='Wave 9 稼働クラス検証修復(1/2)：Batch 394・395・399 厳密クリーン検証（文字列/コメント誤報除去）'
        TaskA='`Source\World\RimWorld17Incident_ForgeMasterworkTrial.cs`・`RimWorld17Incident_WhitecrownCouncilEnvoy.cs`・`RimWorld17SwarmDoctrineWaveCoordinator.cs` を、コメント/リテラル誤報を除いた正確な構文・依存方向・実ビルド検証する `Tools\Verify-Batch394_395_399_Wave10.ps1` を作成・実行し、`work\codex-sprint-20261219-wave10\480a-Verify394_395_399Report.md` に出力（実欠陥があれば対象ファイルのみ最小修正）。'
        TaskB='`Tools\Verify-Batch394_395_399_Wave10.ps1` のセルフテスト `Tools\Test-Verify394_395_399_Wave10.ps1` を作成・実行し、正常 PASS・合成違反 FAIL（exit 0）を確認し `work\codex-sprint-20261219-wave10\480b-Verification.md` に出力。'
    },
    @{
        Id=481; Title='Wave 9 稼働クラス検証修復(2/2)：Batch 408・417 厳密クリーン検証'
        TaskA='`Source\Core\RimWorld17ThingComp_GenerationalHeirloom.cs`・`Source\Colony\RimWorld17PrisonerParoleRuntimeBridge.cs` を正確に検証する `Tools\Verify-Batch408_417_Wave10.ps1` を作成・実行し、`work\codex-sprint-20261219-wave10\481a-Verify408_417Report.md` に出力（実欠陥があれば対象ファイルのみ最小修正）。'
        TaskB='`Tools\Verify-Batch408_417_Wave10.ps1` のセルフテスト `Tools\Test-Verify408_417_Wave10.ps1` を作成・実行し、正常 PASS・合成違反 FAIL（exit 0）を確認し `work\codex-sprint-20261219-wave10\481b-Verification.md` に出力。'
    },
    @{
        Id=482; Title='453 完遂：本物の 10 モデル連結 500 年耐久＆2,000 ケース異常系ファズテスト'
        TaskA='Wave 9 `453a` の部分実装を完全克服し、実際の 10 個の純粋 C# 5 モデルすべてをインスタンス化・相互連結して 500 年（60,000 ステップ以上）の連続状態更新で NaN/Infinity/発散 0 を確認し、さらに 10 モデル各 200 件＝計 2,000 ケースの決定論異常系/境界値/DTD/Anomaly ファズ入力を全件拒否する `Tests\Batch482\Wave10TrueTenModel500YAnd2000FuzzTests.cs` を作成・ビルド・実行し、`work\codex-sprint-20261219-wave10\482a-TrueTenModel500YAnd2000FuzzReport.md` に出力してください。'
        TaskB='`Tests\Batch482\Wave10TrueTenModel500YAnd2000FuzzTests.cs` を同一シードで 2 回独立実行し、10 モデル全状態の統合 SHA-256 ダイジェスト 100% 一致・0 failed・2,000/2,000 拒否を検証する `Tools\Verify-Wave10TenModelDeterminism.ps1` を作成・実行し、`work\codex-sprint-20261219-wave10\482b-Verification.md` に出力。'
    }
)

foreach ($p in $repairPairs) {
    $id = $p.Id
    $tagA = "${id}a"; $tagB = "${id}b"
    $rulesA = Get-CommonRules $tagA; $rulesB = Get-CommonRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Codex Pro Wave 10 Batch $tagA ===

タスク（$($p.Title)）：
$($p.TaskA)

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Codex Pro Wave 10 Batch $tagB ===

タスク（$($p.Title) 検証）：
$($p.TaskB)

$rulesB
"@
}

# Tail (483..486 = 8 sequential batches -> Total 60 batches: 457a..486b)
$tailSpecs = @(
    @{
        Tag='483a'; Title='Wave 10 全 26 検証スクリプト一括マスターランナー実行（26/26 PASS ゲート）'
        Body='Batch 457b〜482b の全検証スクリプト（26 本）を自動発見・一括実行・集計する `Tools\Run-Wave10AllVerifiers.ps1` を作成・実行し、26/26 PASS 結果を `work\codex-sprint-20261219-wave10\483a-Wave10MasterVerifierSummary.md` に出力してください。'
    },
    @{
        Tag='483b'; Title='Wave 10 マスター検証ランナー異常系セルフテスト'
        Body='`Tools\Run-Wave10AllVerifiers.ps1` が意図的 FAIL テストを 100% 検出し非ゼロ終了することを検証し、`work\codex-sprint-20261219-wave10\483b-Verification.md` に出力してください。'
    },
    @{
        Tag='484a'; Title='Wave 6〜10 全純粋単体テスト最新ソース一括再実行＆集計'
        Body='Wave 6（補完済み 30/30）・Wave 7（30/30）・Wave 8（45/45）・Wave 10（482 10モデル500年＆2000ファズ）の計 106 テストスイートを現行最新ソースで実際に一括ビルド・再実行する `Tools\Run-Wave6To10AllPureTests.ps1` を作成・実行し、実測 PASS/FAIL と総アサーション数を `work\codex-sprint-20261219-wave10\484a-AllPureTestsLiveSummary.md` に出力してください。'
    },
    @{
        Tag='484b'; Title='Wave 6〜10 一括テストランナー再現性・異常系検証'
        Body='`Tools\Run-Wave6To10AllPureTests.ps1` の出力整合性と失敗検出能力を検証し、`work\codex-sprint-20261219-wave10\484b-Verification.md` に出力してください。'
    },
    @{
        Tag='485a'; Title='全ソース /langversion:5 /warnaserror+ 厳格ビルド最終証明（Steam 1.7.5041）'
        Body='`Source\Core`・`Source\World`・`Source\Colony` の全最新ソースに対し、`csc.exe /langversion:5 /warnaserror+` を直接呼び出して 0 warnings / 0 errors を証明する `Tools\Verify-StrictWarnAsErrorBuild_Wave10.ps1` を実行し、全 DLL ハッシュとソース総数を `work\codex-sprint-20261219-wave10\485a-StrictBuildWave10Proof.md` に出力してください。'
    },
    @{
        Tag='485b'; Title='厳格ビルド検証スクリプト異常系セルフテスト'
        Body='`Tools\Verify-StrictWarnAsErrorBuild_Wave10.ps1` が警告コード入り一時ファイルで確実に非ゼロ終了することを検証し、`work\codex-sprint-20261219-wave10\485b-Verification.md` に出力してください。'
    },
    @{
        Tag='486a'; Title='Wave 10 最終採用インデックス＆1コマンド組込ガイド作成（Tier 1 向け）'
        Body='Wave 10 で 100% クリーン完遂した全成果物（新規稼働クラス 3 件・Wave 6 補完 8 件・クリーン XML コンテンツ 6 パック・300 件 Keyed XML・実 GeneDef 代謝パッチ・JA/EN 補完 XML・7 種 v3 監査器・10 モデル 500 年＆2000 ファズ）のファイルパスと SHA-256 ハッシュ一覧を `work\codex-sprint-20261219-wave10\486a-Wave10AdoptionIndex.md` に出力してください。'
    },
    @{
        Tag='486b'; Title='Tier 2 Wave 10 最終総括レビュー（全 60 バッチ完了監査）'
        Body='Wave 10 全 60 バッチ（457a〜486a）の完了率・26/26 検証結果・106 純粋テスト実測・厳格ビルド結果・残る実機検収項目を正直に独立総括し、`work\codex-sprint-20261219-wave10\486b-Tier2-Wave10FinalReview.md` に出力してください。'
    }
)

foreach ($t in $tailSpecs) {
    $rules = Get-CommonRules $t.Tag
    Write-PromptFile $t.Tag @"
=== Inheritance Sphere Codex Pro Wave 10 Batch $($t.Tag) ===

タスク（$($t.Title)）：
$($t.Body)

$rules
"@
}

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt').Count
Write-Host "WAVE10_PROMPTS_READY count=$count dir=$SprintDir"
