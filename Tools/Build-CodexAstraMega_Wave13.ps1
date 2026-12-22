[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-astra-mega-wave13'
)

$ErrorActionPreference = 'Stop'
foreach ($d in @(
    $SprintDir,
    (Join-Path $SprintDir 'reviews'),
    (Join-Path $SprintDir 'expansion-xml'),
    (Join-Path $SprintDir 'simulators'),
    'C:\Inheritance\Docs\DesignDeep'
)) {
    if (-not (Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null }
}

function Write-PromptFile([string]$tag, [string]$body) {
    Set-Content -LiteralPath (Join-Path $SprintDir ("prompt-$tag.txt")) -Value $body -Encoding UTF8
}

function Get-AstraRules([string]$tag) {
    return @"
【厳守制約（C:\Inheritance / Tier 1 深層解析・制作パック Wave 13 / gpt-6.3-astra / 並列セーフ）】
- C# 5 厳守（/langversion:5・/warnaserror+）。文字列補間(`$""`), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（文章・XML・設計書へ記載禁止。コード上の拒否検証のみ許可）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準 10 用語を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。簡体字中国語は 1 文字も使用禁止。
- 【同時稼働ロック（絶対触らないこと）】：
  裏で Stage 5〜9（実機検証）・Wave 12（Wiki/ArtPipeline）・ローカル AI（Batch 14〜17）が稼働中のため、以下は完全読み取り専用（変更・作成禁止）：
  - Source\Core\* / Source\World\* / Source\Colony\*（読み取り専用！修正案はすべて diff/レポートとして work\codex-astra-mega-wave13\ へ出力すること。※639a のみ Tests\Batch253 のテスト修正可）
  - Tools\ReviewedContent\ / Tools\Stage-Mod175036.ps1 / Tools\Enrich-StagedContent175037.ps1 / Tools\Build-ReleasePackage175037.ps1 / Tools\UiPreview\ / Tools\WikiSite\ / Tools\ArtPipeline\
  - Docs\CurrentStatus.md / Docs\ContextSummary.md / Docs\Release\ / Docs\PlayerGuide\
  - Mods\ / Build\Build-1.7.ps1 / Build\Run-PureTests.ps1 / Tests\PureTests\ / Tests\*Smoke\
  - work\staging-mods-175036\ / work\native-smoke-175036\ / work\release-package-175037\ / work\local-strata-batch* / work\codex-terra-wave12\
- RimWorld.exe の起動は行わないこと（精密なコード読解・独立 C# 5 シミュレータ実行・XML/テキスト検証のみで完結させること）。
- 「Tier 1 判断待ち」で先送りせず、あなた自身が Tier 1 シニアアーキテクトとして具体的かつ実効的な成果物・パッチ案・数値結論まで出し切ること。
"@
}

# ==============================================================================
# PILLAR 1 (601..610): Line-by-Line Tier 1 Deep Code Review & Bug Hunt of ALL ~98 RimWorld17*.cs
# ==============================================================================
$reviewSlices = @(
    @{ Id=601; Slice='LiveCampaign・MapGen・PlanetCities・Overlay'; Pattern='LiveCampaign|PlanetCity|Territory|OpeningLetter|ReviewedContent' },
    @{ Id=602; Slice='WorldDashboard・MainTab・Atlas・Codex・Prosperity'; Pattern='WorldDashboard|MainTab|WorldAtlas|Codex|Prosperity|FourDlcHub' },
    @{ Id=603; Slice='Diplomacy・Treaties・Intrigue・CulturalOrders'; Pattern='Diplomacy|Treaty|Intrigue|CulturalOrder|SixNationOffice|TradeLedger' },
    @{ Id=604; Slice='Occupation・CityDefense・ReductionSwarm 戦術＆ボス'; Pattern='Occupation|CityDefense|Swarm|BorderSkirmish|BorderFriction|EmergencyAirDrop' },
    @{ Id=605; Slice='Storyteller リラ・Chronicle・Gazette・Festivals・Incidents'; Pattern='Lira|Chronicle|Gazette|Festival|Incident_|EightScenarioPrologue' },
    @{ Id=606; Slice='DelegatedColony・Logistics・Caravan・Roster・Medical・Facility'; Pattern='Delegated|ColonyBridge|Caravan|Spoilage|PrisonerParole|MapComp_' },
    @{ Id=607; Slice='GeneBrowser・Xenotypes・Species・ThoughtWorker・HediffComp'; Pattern='GeneBrowser|Xenotype|ThoughtWorker|HediffComp|ThingComp' },
    @{ Id=608; Slice='HomeOnThisWorld・Legacy・PlayerCityTier・Achievements・Architecture'; Pattern='HomeOnThisWorld|Legacy|PlayerCityTier|Achievements|ArchitectureBlueprint' },
    @{ Id=609; Slice='Refugee・Apprenticeship・DistrictEncounter・TechBoard・OrbitalRelay'; Pattern='Refugee|Apprenticeship|District|TechAndMasterwork|TechExchange|OrbitalRelay|Gravship' },
    @{ Id=610; Slice='CoreMod・CrossModBridge・CampaignPreset・Scribe・Save基盤'; Pattern='CoreMod|CoreWorld|CrossMod|CampaignPreset|Adapter|Bootstrap|Save' }
)

foreach ($rs in $reviewSlices) {
    $id = $rs.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $outMd = "work\codex-astra-mega-wave13\reviews\${tagA}-DeepCodeAudit.md"
    $rulesA = Get-AstraRules $tagA; $rulesB = Get-AstraRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Wave 13 Astra Mega-Pack Batch $tagA ===

タスク（Tier 1 敵対的深層コードレビュー＆修正パッチ設計：$($rs.Slice)）：
``Source\Core``・``Source\World``・``Source\Colony`` からパターン ``$($rs.Pattern)`` に該当する ``RimWorld17*.cs`` および関連製品ファイルを全行精読し、プロのシニアエンジニア視点で実運用バグを徹底的に洗い出してください。
必ず検査する観点：
1. **P0（クラッシュ・セーブ破損・増殖バグ）**：null 参照、IndexOutOfRange、銀/アイテム無限増殖・消失、Scribe ロード時の型不一致・null リスト、0-DLC 環境でのクラッシュ、500 分割漏れ、本拠地マップ null 未防御。
2. **P1（実ゲーム破綻・UX 劣化・性能劣化）**：毎 tick 重処理/GC スパイク、UI 描画の GUI.color/Text.Font/EndScrollView 復元漏れ、日英切替漏れ・簡体字、通知スパム、クールダウン破綻。
3. **P2（保守性・防御強化）**：境界値クランプ漏れ、例外握りつぶし、デッドブランチ。
出力先：``$outMd``（対象全ファイル一覧・発見ごとに「ファイル名:行番号・重要度・再現手順・具体的な修正 unified diff パッチ」を記載。問題 0 件のファイルも検査済み根拠を明記）。

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Wave 13 Astra Mega-Pack Batch $tagB ===

タスク（深層コードレビュー根拠検証＆誤報除外：$($rs.Slice)）：
Batch $tagA が出力した ``$outMd`` の全指摘事項を実ソースの該当行と 1 件ずつ突き合わせ、誤報・行番号ズレ・C# 5 違反パッチ案を除外・修正した確定版検証記録を ``work\codex-astra-mega-wave13\reviews\${tagB}-VerifiedFindings.md`` に出力してください。

$rulesB
"@
}

# ==============================================================================
# PILLAR 2 (611..620): Literary-Grade RimWorld 1.7 XML Content Expansion Packs (JA + EN)
# ==============================================================================
$expPacks = @(
    @{ Id=611; Slug='SixSpecies60Backstories';   Title='6 種族×10 種＝全 60 種 固有バックストーリー BackstoryDef XML パック（JA/EN）'; Scope='星墓/鉄樹/炉/白冠/潮環/空標の各 10 種（幼少期 5＋成人期 5＝計 60 種）の RimWorld 1.7 BackstoryDef XML（スキル増減・spawnCategories・正準名称・簡体字 0・日英完全対訳）' },
    @{ Id=612; Slug='SixCultureNameRulePacks';   Title='6 文化 固有名詞・人名・都市・船・遺物 RulePackDef XML パック（JA/EN）'; Scope='6 文化それぞれ 200 語彙以上の人名/姓/称号/拠点名/作品名 RulePackDef XML（未展開プレースホルダ 0・日英完全対訳）' },
    @{ Id=613; Slug='SixCultureArtAndTales60';   Title='6 文化 芸術作品・彫刻・石碑・名工銘文 60 種 RulePackDef＆TaleDef パック（JA/EN）'; Scope='6 文化×10 種＝60 種の彫刻/記念碑/名工銘文テキスト＆TaleDef 拡張（日英完全対訳）' },
    @{ Id=614; Slug='SwarmEcologyArchive40';     Title='還元群 生物生態記録・調査日誌・白化膜現象アーカイブ 40 編 Keyed XML（JA/EN）'; Scope='8 ユニット別の生態観察・白化膜進行・弱点解析・討伐記録 40 編（日英完全対訳・Anomaly 語 0）' },
    @{ Id=615; Slug='LiraChronicleLetters64';    Title='《リラ・継ぎ手》8 シナリオ×四季×節目 語り＆手紙 64 編 Keyed XML（JA/EN）'; Scope='序盤・中盤・危機・復興・《この星の家》エンディング分岐を含む文学品質の語り 64 編（日英完全対訳）' },
    @{ Id=616; Slug='City24MerchantRumors96';    Title='惑星 24 都市 商人セリフ・訪問歓迎・広場の噂 96 編 Keyed XML（JA/EN）'; Scope='24 都市それぞれ 4 種（歓迎/特産商談/広場の噂/戦時の声）＝計 96 編（日英完全対訳）' },
    @{ Id=617; Slug='SixNationDiplomacySpeeches60'; Title='6 国家 外交決裂・停戦・同盟・裏切り・共同防戦演説 60 編 Keyed XML（JA/EN）'; Scope='6 国家×10 局面＝60 編の風格ある外交書簡・評議会演説（日英完全対訳）' },
    @{ Id=618; Slug='IdeologySixCultureMemes';   Title='Ideology 6 文化ミーム・戒律・儀礼スピーチ拡張パック（MayRequire 保護・JA/EN）'; Scope='`MayRequire="Ludeon.RimWorld.Ideology"` 保護付きの 6 文化儀礼・戒律フレーバー＆Keyed 48 件（日英完全対訳）' },
    @{ Id=619; Slug='RoyaltySixNationOffices';   Title='Royalty 非帝国 6 国家 18 公的役職 任命書・昇任勅語・式典演説パック（JA/EN）'; Scope='6 国家×3 階級＝18 役職の任命書・昇任勅語・勅許支援応答 54 編（`MayRequire="Ludeon.RimWorld.Royalty"` 保護＋0-DLC Keyed・日英完全対訳）' },
    @{ Id=620; Slug='OdysseyOrbitalArchives48';  Title='Odyssey 軌道リレー通信傍受ログ・古代衛星アーカイブ・遠征日誌 48 編（JA/EN）'; Scope='`MayRequire="Ludeon.RimWorld.Odyssey"` 保護＋0-DLC 地上測量対応の 48 編アーカイブ（日英完全対訳）' }
)

foreach ($ep in $expPacks) {
    $id = $ep.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $base = "work\codex-astra-mega-wave13\expansion-xml\${tagA}-$($ep.Slug)"
    $rulesA = Get-AstraRules $tagA; $rulesB = Get-AstraRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Wave 13 Astra Mega-Pack Batch $tagA ===

タスク（高品質 RimWorld 1.7 文学コンテンツ拡張 XML パック制作：$($ep.Title)）：
そのまま製品へ採用できる品質の RimWorld 1.7 XML パック（``${base}_Defs.xml``［必要な場合］・``${base}_Keyed_JA.xml``・``${base}_Keyed_EN.xml``・``${base}_Manifest.md``）を作成してください。
要件：
- 対象範囲：$($ep.Scope)
- ありきたりな機械的反復を避け、6 文化それぞれの世界観・語彙・美学が際立つ文学的な日本語と自然な英語を執筆すること。
- System.Xml パース 100% 合格・DTD 禁止・defName/キー一意・既存 Mods/ や Tools/ReviewedContent/ とキー衝突 0・簡体字 0・Anomaly 語 0・正準 10 用語厳守。

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Wave 13 Astra Mega-Pack Batch $tagB ===

タスク（文学コンテンツ XML パック厳密品質検証：$($ep.Title)）：
Batch $tagA が生成した ``${base}_*.xml`` を自動検証する PowerShell スクリプトを作成・実行し、System.Xml（DTD 禁止）パース・JA/EN 100% キー一致・プレースホルダ一致・簡体字 0・Anomaly 0・既存キー非衝突・要求件数達成を確認して ``work\codex-astra-mega-wave13\expansion-xml\${tagB}-Verification.md`` に出力してください（不備があれば修正して PASS を確認）。

$rulesB
"@
}

# ==============================================================================
# PILLAR 3 (621..628): 10,000-Run Monte-Carlo Balance & Exploit-Proof C# 5 Simulators
# ==============================================================================
$simSpecs = @(
    @{ Id=621; Slug='TradeArbitrageProof';     Title='銀経済＆6 文化関税・裁定取引（無限増殖）不在の 10,000 回モンテカルロ証明'; Scope='6 国家の関税割引（最大 25%）・季節相場変動・交易ルート 10,000 サイクルを C# 5 シミュレータで走らせ、無限銀増殖ループが存在しないこと＆適正利益率（+8%〜+25%）を数学的に検証' },
    @{ Id=622; Slug='SwarmRaidPowerCurve';     Title='還元群 4 段階・20 年間襲撃戦力曲線 10,000 回モンテカルロ検証'; Scope='1〜20 年目のコロニー資産/人数推移に対する還元群 4 段階・8 ユニット編成予算曲線をシミュレートし、序盤即死率と終盤手応えの最適バランス係数を算出' },
    @{ Id=623; Slug='XenotypeFairnessMatrix';  Title='基本 6 種＋専門 10 種ゼノタイプ（代謝 -2..0）総合性能公平性シミュレータ'; Scope='全 16 ゼノタイプの戦闘・作業・研究・外交・食料消費スコアを 10,000 回のコロニー環境で比較し、突出/最弱の偏り有無と微調整案を数値証明' },
    @{ Id=624; Slug='WeaponsArmorTtkSim';      Title='6 文化武器/防具 60 品 vs バニラ 1.7＆還元群 8 ユニット TTK 戦闘シミュレータ'; Scope='ステージング済み武器/防具の実 XML 数値（読み取り専用）を読み込み、バニラ装備＆還元群 8 ユニットに対する 10,000 戦闘 TTK・装甲貫通バランスを算出' },
    @{ Id=625; Slug='DelegatedOutpostRoiSim';  Title='委任拠点 5 専門（Tier 1〜3）10 年間 ROI＆食料/医療持続性シミュレータ'; Scope='農業/採掘/鍛造/交易/医薬の 5 専門拠点の維持費・Tier 投資回収期間・危機 3 択発生時の破綻率を 10,000 回検証' },
    @{ Id=626; Slug='HomeVictoryPacingSim';    Title='《この星の家》5 段階勝利条件 難易度 3 プリセット達成年数シミュレータ'; Scope='Peaceful / Standard / Hard 3 プリセットで 10,000 キャンペーンを回し、目標達成年数（3〜8 年）に収束するかを検証' },
    @{ Id=627; Slug='Geopolitics100YearSim';   Title='6 国家 6x6 外交・条約・戦争・同盟 100 年間勢力図シミュレータ'; Scope='100 年間の NPC 6 国家間外交・国境小競り合い・条約締結を 1,000 ワールド走らせ、全員開戦ロックや完全停滞が起きない均衡パラメータを証明' },
    @{ Id=628; Slug='LiraTensionMercySim';     Title='ストーリーテラー《リラ・継ぎ手》緊張曲線＆慈悲クールダウン 10,000 回検証'; Scope='大損害後の慈悲回復ウィンドウ・季節祭典/平穏期/危機期のリズムを 10,000 回シミュレートし、理不尽連続襲撃率 0% を証明' }
)

foreach ($sim in $simSpecs) {
    $id = $sim.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $csPath = "work\codex-astra-mega-wave13\simulators\Sim${id}_$($sim.Slug).cs"
    $exePath = "work\codex-astra-mega-wave13\simulators\Sim${id}_$($sim.Slug).exe"
    $repPath = "work\codex-astra-mega-wave13\simulators\${tagA}-$($sim.Slug)Report.md"
    $rulesA = Get-AstraRules $tagA; $rulesB = Get-AstraRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Wave 13 Astra Mega-Pack Batch $tagA ===

タスク（Tier 1 モンテカルロ数理バランス検証：$($sim.Title)）：
現行の製品コード＆XML（読み取り専用）の実数値・実式に基づいて、決定論シード付き C# 5 モンテカルロシミュレータ ``$csPath`` を作成し、``csc.exe /langversion:5 /warnaserror+`` で ``$exePath`` をビルド・実実行して、詳細な統計レポート（中央値・P95・外れ値・具体的な推奨調整値）を ``$repPath`` に出力してください。
対象：$($sim.Scope)

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Wave 13 Astra Mega-Pack Batch $tagB ===

タスク（モンテカルロシミュレータ再現性＆極端条件検証：$($sim.Title)）：
``$exePath`` を同一シードで 2 回独立実行して完全決定論一致を確認し、さらに極端パラメータ入力での安全性を検証して ``work\codex-astra-mega-wave13\simulators\${tagB}-Verification.md`` に出力してください。

$rulesB
"@
}

# ==============================================================================
# PILLAR 4 (629..635): Deep v0.6-v1.0 Architecture Blueprints (Docs\DesignDeep\)
# ==============================================================================
$designDocs = @(
    @{ Id=629; Slug='01_SaveSchemaV9ToV10Architecture';    Title='Save Schema v9 → v10 無損失移行＆長期後方互換アーキテクチャ設計書' },
    @{ Id=630; Slug='02_MultiplayerDeterminismAssessment'; Title='RimWorld マルチプレイ互換性＆決定論（乱数/Scribe/UI）詳細評価設計書' },
    @{ Id=631; Slug='03_OptionalLocalAiCompanionSpec';     Title='任意ローカル AI 連携（既定完全 OFF・検疫・タイムアウト・ゲーム無影響契約）設計書' },
    @{ Id=632; Slug='04_GlobalLocalizationKitSpec';        Title='多言語コミュニティ翻訳キット（繁體/韓国/独/仏/西/露・用語ロック＆自動検証）設計書' },
    @{ Id=633; Slug='05_AudioAndMusicDirectionSpec';       Title='6 文化音楽モチーフ・還元群音響・UI 効果音サウンドディレクション設計書' },
    @{ Id=634; Slug='06_ReleaseAutomationCiBlueprint';     Title='1 クリック出荷 CI パイプライン（ビルド→S01〜S07→8シナリオ→旧セーブ→ZIP）設計書' },
    @{ Id=635; Slug='07_PostLaunchV06ToV10Roadmap';        Title='v0.6〜v1.0 拡張ロードマップ（軌道深層編・大還元床メガダンジョン・次世代王朝）設計書' }
)

foreach ($dd in $designDocs) {
    $id = $dd.Id; $tagA = "${id}a"; $tagB = "${id}b"
    $docPath = "Docs\DesignDeep\$($dd.Slug).md"
    $rulesA = Get-AstraRules $tagA; $rulesB = Get-AstraRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Wave 13 Astra Mega-Pack Batch $tagA ===

タスク（Tier 1 アーキテクチャ設計書作成：$($dd.Title)）：
現行リポジトリの実装・正本仕様（読み取り専用）を正確に踏まえ、将来の拡張や保守でそのまま実装指示書として使える詳細アーキテクチャ設計書 ``$docPath`` を作成してください（Mermaid 図・具体クラス/契約表・リスク対策・テスト計画を含む。簡体字 0・Anomaly 0・正準 10 用語厳守）。

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Wave 13 Astra Mega-Pack Batch $tagB ===

タスク（アーキテクチャ設計書レビュー＆整合検査：$($dd.Title)）：
``$docPath`` を現行コードベースと突合レビューし、矛盾・架空シンボル参照・簡体字・対象外 DLC 語の有無を検査（問題があれば修正）して ``work\codex-astra-mega-wave13\${tagB}-Verification.md`` に出力してください。

$rulesB
"@
}

# ==============================================================================
# PILLAR 5 (636..640): Master Consolidations & Wave 11 Batch 253 Fix (10 batches)
# ==============================================================================
$tailSpecs = @(
    @{ Tag='636a'; Title='全 10 領域深層コードレビュー（601〜610）統合 P0/P1 ホットフィックス実行計画作成'; Body='`work\codex-astra-mega-wave13\reviews\601b`〜`610b-VerifiedFindings.md` を横断統合し、真の P0/P1 バグのみを重複排除・優先順位付けした Tier 1 ホットフィックス実行計画書を `work\codex-astra-mega-wave13\MasterP0P1HotfixPlan.md` に出力してください。' },
    @{ Tag='636b'; Title='MasterP0P1HotfixPlan のソース実在＆重要度妥当性検証'; Body='`MasterP0P1HotfixPlan.md` の全ファイルパス・行番号・重要度根拠を実ソースと照合し、`work\codex-astra-mega-wave13\636b-Verification.md` に出力してください。' },
    @{ Tag='637a'; Title='全 10 文学コンテンツ拡張 XML（611〜620）横断マスター検証（パース・JA/EN・重複・文字種）'; Body='`work\codex-astra-mega-wave13\expansion-xml\611a`〜`620a` の全 XML を一括検査する PowerShell 監査を実行し、総 Def 数・総 JA/EN キー数・衝突 0・簡体字 0・Anomaly 0 を `work\codex-astra-mega-wave13\MasterExpansionXmlAudit.md` に出力してください。' },
    @{ Tag='637b'; Title='MasterExpansionXmlAudit の異常系セルフテスト検証'; Body='`637a` の横断検証が合成の簡体字・重複キー・Anomaly 語・片側欠落を 100% 検出することを検証し、`work\codex-astra-mega-wave13\637b-Verification.md` に出力してください。' },
    @{ Tag='638a'; Title='全 8 モンテカルロ数理バランス証明（621〜628）統合チューニング計画書作成'; Body='`work\codex-astra-mega-wave13\simulators\621a`〜`628a` の全実測結果を統合し、ゲーム全体の経済・戦闘・ゼノタイプ・委任・勝利年数・外交・リラ緊張の推奨パラメータ調整一覧を `work\codex-astra-mega-wave13\MasterBalanceTuningPlan.md` に出力してください。' },
    @{ Tag='638b'; Title='MasterBalanceTuningPlan 数値整合・根拠照合検証'; Body='`MasterBalanceTuningPlan.md` の全数値が `621a`〜`628a` の実測ログと一致することを検証し、`work\codex-astra-mega-wave13\638b-Verification.md` に出力してください。' },
    @{ Tag='639a'; Title='Wave 11 Batch 253 の 1 件失敗修復＆全 106 純粋単体テスト 106/106 100% PASS 達成'; Body='`work\codex-terra-wave11\510a-All106PureTestsSummary.md` で唯一失敗した `Tests\Batch253\SaveMigrationSchema9To10DryRunModelTests.cs`（1/121 assertion: tampered XML with recalculated digest）および必要なら `Source\Core\SaveMigrationSchema9To10DryRunModel.cs` のみをピンポイント確認・修正し、`Tools\Run-Wave6To11AllPureTests_Wave11.ps1` を再実行して **106/106 100% PASS** を `work\codex-astra-mega-wave13\639a-All106TestsGreenReport.md` に記録してください。' },
    @{ Tag='639b'; Title='Batch 253 修正＆全 106 テスト独立再検証'; Body='`Tests\Batch253\SaveMigrationSchema9To10DryRunModelTests.cs` の独立ビルド実行（0 warnings / 0 errors / 0 failed）と 106/106 集計の整合性を確認し、`work\codex-astra-mega-wave13\639b-Verification.md` に出力してください。' },
    @{ Tag='640a'; Title='Wave 13 Astra Mega-Pack 全 80 バッチ成果物インデックス＆SHA-256 台帳作成'; Body='Wave 13（601a〜639b）で生成した全レビュー・全 10 文学 XML・全 8 モンテカルロシミュレータ・全 7 設計書・106/106 テスト記録のパスと SHA-256 台帳を `work\codex-astra-mega-wave13\640a-Wave13AssetIndex.md` に出力してください。' },
    @{ Tag='640b'; Title='Wave 13 Astra Mega-Pack Tier 1 最終エグゼクティブサマリー作成'; Body='Wave 13 全 80 バッチの総合成果・最優先で製品へ取り込むべき P0/P1 ホットフィックス Top 10・即採用可能な文学 XML 資産・バランス調整トップ項目を `work\codex-astra-mega-wave13\640b-Wave13AstraMegaSummary.md` に総括してください。' }
)

foreach ($t in $tailSpecs) {
    $rules = Get-AstraRules $t.Tag
    Write-PromptFile $t.Tag @"
=== Inheritance Sphere Wave 13 Astra Mega-Pack Batch $($t.Tag) ===

タスク（$($t.Title)）：
$($t.Body)

$rules
"@
}

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt').Count
Write-Host "WAVE13_ASTRA_MEGA_PROMPTS_READY count=$count dir=$SprintDir"
