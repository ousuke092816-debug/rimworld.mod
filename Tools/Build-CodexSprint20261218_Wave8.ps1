[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-sprint-20261218-wave8'
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $SprintDir)) {
    New-Item -ItemType Directory -Path $SprintDir -Force | Out-Null
}

function Write-PromptFile([string]$tag, [string]$body) {
    $path = Join-Path $SprintDir ("prompt-$tag.txt")
    Set-Content -LiteralPath $path -Value $body -Encoding UTF8
}

function Get-CommonRules([string]$tag) {
    return @"
【厳守制約（C:\Inheritance / Steam RimWorld 1.7.5041 rev1065 基準・1.7.5037 互換 / ChatGPT Pro 20並列セーフ）】
- C# 5 厳守（/langversion:5・/warnaserror+）。文字列補間(`$""`), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（参照・受理を禁止し、入力されたら例外で拒否すること）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準名称を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。簡体字中国語は一切使用禁止。
- 既存の RimWorld17*.cs・Mods/・Docs/・Build/Build-1.7.ps1・Build/Run-PureTests.ps1・Tests\PureTests\・Tools/Enrich-StagedContent175037.ps1・Tools/Stage-Mod175036.ps1・Tests/*Smoke/・work/staging-mods-175036・work/local-strata-batch* は変更・新規ファイル配置禁止（競合防止）。パッチ案や選別 XML はすべて C:\Inheritance\work\codex-sprint-20261218-wave8\ 配下に出力すること。
- 作業完了後は必ず以下の **専用出力先** でコンパイル確認し（20並列時の DLL ロック競合防止）、0 warnings / 0 errors を確認して結果を簡潔に報告すること：
  powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w8\b-$tag
"@
}

$modelSpecs = @(
    @{ Id=322; Layer='World';  Ns='Inheritance.World';  Class='CulturalDiplomacyTreatyLedgerModel';       Theme='Web Gemini #20 対応：6国家二国間条約（不戦/通商/同盟/停戦）・違約ペナルティ・期間更新・条約紛争解決の純 C# 5 モデル' },
    @{ Id=323; Layer='World';  Ns='Inheritance.World';  Class='ReductionSwarmInvasionDoctrineModel';      Theme='Web Gemini #21 対応：還元群 8ユニット編成予算・強襲/包囲/投下ポッド戦術選択・対抗策適応行列の純 C# 5 モデル' },
    @{ Id=324; Layer='World';  Ns='Inheritance.World';  Class='LiraNarrativeTensionPacingModel';          Theme='Web Gemini #22 対応：ストーリーテラー《リラ・継ぎ手》緊張曲線・慈悲クールダウン・8シナリオ固有ビートの純 C# 5 モデル' },
    @{ Id=325; Layer='Colony'; Ns='Inheritance.Colony'; Class='SixSpeciesCrossCultureInheritanceModel';   Theme='Web Gemini #23 対応：6種族交雑遺伝子・ゼノタイプ代謝収支(-2..0)検証・世代継承規則の純 C# 5 モデル' },
    @{ Id=326; Layer='World';  Ns='Inheritance.World';  Class='SphereBorderFrictionAndCorridorModel';     Theme='Web Gemini #24 対応：6勢力圏国境摩擦・陸路/海路/Odyssey重力艦回廊・補給線遮断計算の純 C# 5 モデル' },
    @{ Id=327; Layer='Colony'; Ns='Inheritance.Colony'; Class='DelegatedColonyQuotaAndCrisisModel';       Theme='Web Gemini #25 対応：委任拠点生産割当・納品遅延・危機エスカレーションと鎮静化の純 C# 5 モデル' },
    @{ Id=328; Layer='World';  Ns='Inheritance.World';  Class='CityLandmarkAndArchitectureSynergyModel';  Theme='Web Gemini #26 対応：24都市固有ランドマーク効果・6文化建築の快適/美観/断熱ボーナスの純 C# 5 モデル' },
    @{ Id=329; Layer='Core';   Ns='Inheritance.Core';   Class='FourDlcSynergyEligibilityMatrixModel';     Theme='Web Gemini #27 対応：Royalty/Ideology/Biotech/Odyssey 4DLC 組合せ 16 パターン有効化と Anomaly 厳格拒否の純 C# 5 モデル' },
    @{ Id=330; Layer='Core';   Ns='Inheritance.Core';   Class='SaveSchemaV1ToV9MigrationPlannerModel';    Theme='Web Gemini #28 対応：SaveHeader Schema v1..v9 段階移行計画・フォールバック・破損検出＆ロールバック証明書の純 C# 5 モデル' },
    @{ Id=331; Layer='Core';   Ns='Inheritance.Core';   Class='CanonicalLocalizationTermLockModel';       Theme='Web Gemini #29 対応：正準日英用語ロック・簡体字 0 検証・書式トークン {0}/{PAWN_nameDef} 一致検査の純 C# 5 モデル' },

    @{ Id=332; Layer='World';  Ns='Inheritance.World';  Class='EightScenarioPrologueStateBuilderModel';   Theme='8シナリオ初期資源・6国家初期関係値・24都市配置・リラ導入イベント決定の純 C# 5 モデル' },
    @{ Id=333; Layer='World';  Ns='Inheritance.World';  Class='RefugeeEvacuationFlowAndShelterModel';     Theme='陥落都市からの難民流出・受入キャパ・衛生/食糧負担・帰還計画計算の純 C# 5 モデル' },
    @{ Id=334; Layer='World';  Ns='Inheritance.World';  Class='TradeCaravanPriceDriftAndTariffModel';     Theme='6文化市場相場変動・関税・特産品需給・暴落防止サーキットブレーカーの純 C# 5 モデル' },
    @{ Id=335; Layer='World';  Ns='Inheritance.World';  Class='SwarmCoreBossPhaseTransitionModel';        Theme='還元群中枢ボス 4 フェーズ移行・部位破壊・再構成タイマー・勝利報酬計算の純 C# 5 モデル' },
    @{ Id=336; Layer='World';  Ns='Inheritance.World';  Class='RegionalAllianceCoalitionVoteModel';       Theme='多国間防衛連盟・議決権・共同派兵コスト分担・離脱ペナルティ計算の純 C# 5 モデル' },
    @{ Id=337; Layer='Colony'; Ns='Inheritance.Colony'; Class='ColonistCulturalAssimilationModel';        Theme='移住者・捕虜の文化順応・郷愁ムード・儀礼参加による忠誠度変化の純 C# 5 モデル' },
    @{ Id=338; Layer='Colony'; Ns='Inheritance.Colony'; Class='MasterworkCommissionQueueModel';           Theme='名工武器/防具/遺物オーダーキュー・素材品質重み・納期＆名声獲得の純 C# 5 モデル' },
    @{ Id=339; Layer='Colony'; Ns='Inheritance.Colony'; Class='SeasonalFestivalRhythmAndBuffModel';       Theme='6文化×4季節祭典スケジュール・準備度・開催結果ティア・地域波及バフの純 C# 5 モデル' },
    @{ Id=340; Layer='Colony'; Ns='Inheritance.Colony'; Class='HospitalityDistrictVisitorLedgerModel';    Theme='歓待区滞在客スロット・満足度採点・文化交流ギフト・スパイ警戒度計算の純 C# 5 モデル' },
    @{ Id=341; Layer='Colony'; Ns='Inheritance.Colony'; Class='GenerationalHeirloomLineageModel';         Theme='世代継承家宝・歴代所持者履歴・伝説刻印・継承儀式共鳴補正の純 C# 5 モデル' },
    @{ Id=342; Layer='Colony'; Ns='Inheritance.Colony'; Class='HomeOnThisWorldVictoryMilestoneModel';     Theme='《この星の家》勝利条件 6 柱進捗・最終宣言検証・エンディング分岐判定の純 C# 5 モデル' },
    @{ Id=343; Layer='World';  Ns='Inheritance.World';  Class='WorldGazetteHeadlinePriorityModel';        Theme='継承圏報の重大度スコアリング・重複記事抑止・6文化別論調テンプレート選択の純 C# 5 モデル' },
    @{ Id=344; Layer='World';  Ns='Inheritance.World';  Class='PlayerCityTierUpgradeGateModel';           Theme='プレイヤー都市ティア 1〜5 昇格条件・人口/防衛/交易/文化評判ゲートの純 C# 5 モデル' },
    @{ Id=345; Layer='World';  Ns='Inheritance.World';  Class='EspionageRumorsAndCounterIntelModel';      Theme='諜報網・噂の真偽確率・防諜網捕捉・二重スパイ摘発判定の純 C# 5 モデル' },
    @{ Id=346; Layer='World';  Ns='Inheritance.World';  Class='OrbitalGravshipExpeditionFuelModel';       Theme='Odyssey 重力艦/シャトル軌道遠征・燃料消費・再突入リスク・積載最適化の純 C# 5 モデル' },

    @{ Id=347; Layer='Core';   Ns='Inheritance.Core';   Class='CampaignDifficultyPresetProfileModel';     Theme='キャンペーン難易度プリセット・襲撃倍率・外交感度・委任自動度プロファイルの純 C# 5 モデル' },
    @{ Id=348; Layer='Core';   Ns='Inheritance.Core';   Class='ResearchTechTreeUnlockGraphModel';         Theme='6文化技術ツリー DAG・前提検証・循環検出・文化ボーナス研究速度計算の純 C# 5 モデル' },
    @{ Id=349; Layer='Core';   Ns='Inheritance.Core';   Class='EquipmentTierAndArmorPenetrationModel';    Theme='6文化武器/防具ティア・装甲貫通・対還元群特効バランス評価の純 C# 5 モデル' },
    @{ Id=350; Layer='Core';   Ns='Inheritance.Core';   Class='XenotypeMetabolismBalanceBudgetModel';     Theme='専門ゼノタイプ代謝収支(-2..0)自動検査・遺伝子コスト最適化アルゴリズムの純 C# 5 モデル' },
    @{ Id=351; Layer='Core';   Ns='Inheritance.Core';   Class='UiDashboardTabStateSnapshotModel';         Theme='19+ UI 画面のタブ/フィルタ/スクロール/選択状態永続化＆安全復元の純 C# 5 モデル' },
    @{ Id=352; Layer='Core';   Ns='Inheritance.Core';   Class='ScribeKeyNamespaceRegistryModel';          Theme='全コントローラ Scribe キー名前空間台帳・重複/衝突ゼロ保証検査の純 C# 5 モデル' },
    @{ Id=353; Layer='Core';   Ns='Inheritance.Core';   Class='ZeroDlcFallbackCapabilityModel';           Theme='0 DLC 環境での機能縮退マップ・安全な無効化と代替 UI メッセージ解決の純 C# 5 モデル' },
    @{ Id=354; Layer='Core';   Ns='Inheritance.Core';   Class='DefCrossReferenceIntegrityGraphModel';     Theme='XML Def 参照グラフ・欠損 DefName/循環/孤立ノード検出の純 C# 5 モデル' },
    @{ Id=355; Layer='Core';   Ns='Inheritance.Core';   Class='ArtSpriteAtlasPivotValidationModel';       Theme='頭/胴体/髪/服/還元群スプライト解像度・アルファ余白・ピボット整合検証の純 C# 5 モデル' },
    @{ Id=356; Layer='Core';   Ns='Inheritance.Core';   Class='WorkshopPackageManifestVerifierModel';     Theme='配布 ZIP マニフェスト・SHA256SUMS 自己除外件数定義・ハッシュ整合検証の純 C# 5 モデル' },
    @{ Id=357; Layer='Colony'; Ns='Inheritance.Colony'; Class='DelegatedRosterShiftAndFatigueModel';      Theme='委任人員シフト配分・疲労蓄積・緊急招集・医療休養ローテーションの純 C# 5 モデル' },
    @{ Id=358; Layer='Colony'; Ns='Inheritance.Colony'; Class='ColonyStorageAndSpoilageForecastModel';    Theme='拠点備蓄・腐敗予測・季節冬越し安全日数・緊急配給トリガー計算の純 C# 5 モデル' },
    @{ Id=359; Layer='Colony'; Ns='Inheritance.Colony'; Class='PrisonerParoleAndRansomOfferModel';        Theme='捕虜仮釈放・身代金交渉・勢力好感度回復・再犯/脱走リスク判定の純 C# 5 モデル' },
    @{ Id=360; Layer='Colony'; Ns='Inheritance.Colony'; Class='CulturalArtisanApprenticeshipModel';       Theme='6文化職人徒弟制度・師弟熟練度伝承・流派ボーナス解放計算の純 C# 5 モデル' },
    @{ Id=361; Layer='Colony'; Ns='Inheritance.Colony'; Class='ColonyMedicalTriageAndQuarantineModel';    Theme='疫病/戦傷トリアージ優先順位・隔離室割当・医療物資消費予測の純 C# 5 モデル' },
    @{ Id=362; Layer='World';  Ns='Inheritance.World';  Class='WorldAtlasSafetyHeatMapModel';             Theme='24都市＆街道安全度ヒートマップ・還元群圧力・季節災害重み合成の純 C# 5 モデル' },
    @{ Id=363; Layer='World';  Ns='Inheritance.World';  Class='EmergencyReliefAirDropPlannerModel';       Theme='孤立都市への緊急輸送ポッド/シャトル投下計画・命中精度・損失率計算の純 C# 5 モデル' },
    @{ Id=364; Layer='World';  Ns='Inheritance.World';  Class='HistoricalChronicleTimelineIndexModel';    Theme='年代記イベント時系列索引・検索フィルタ・世代別サマリー集計の純 C# 5 モデル' },
    @{ Id=365; Layer='World';  Ns='Inheritance.World';  Class='InterFactionBorderSkirmishResolverModel';  Theme='NPC 6国家間の自動国境小競り合い解決・戦力損耗・停戦判定の純 C# 5 モデル' },
    @{ Id=366; Layer='World';  Ns='Inheritance.World';  Class='SphereEconomicInflationAndTaxModel';       Theme='継承圏全体インフレ指標・都市税収・戦時国債・通貨安定化計算の純 C# 5 モデル' }
)

foreach ($m in $modelSpecs) {
    $id = $m.Id
    $tagA = "${id}a"
    $tagB = "${id}b"
    $modelPath = "Source\$($m.Layer)\$($m.Class).cs"
    $testDir = "Tests\Batch$id"
    $testFile = "$testDir\$($m.Class)Tests.cs"
    $rulesA = Get-CommonRules $tagA
    $rulesB = Get-CommonRules $tagB

    $promptA = @"
=== Inheritance Sphere Codex Pro Wave 8 Batch $tagA ===

タスク（純粋 C# 5 モデル実装）：
新規の純粋 C# 5 モデルファイル ``$modelPath``（名前空間 ``$($m.Ns)``）を作成してください。
要件：
- 対象テーマ：$($m.Theme)
- RimWorld/Unity 名前空間へ依存しない完全独立の純粋 C# 5 モデルとして完結させ、既存の製品コード・RimWorld17*.cs は一切変更しないこと。
- 不変スナップショット、厳密な入力検証（null/空/範囲外/重複/対象外DLC文字列の拒否）、System.Xml のみを使った正規化 XML シリアライズ/デシリアライズ（DTD 禁止）＆SHA-256 整合ダイジェストを実装すること。

$rulesA
"@
    Write-PromptFile $tagA $promptA

    $promptB = @"
=== Inheritance Sphere Codex Pro Wave 8 Batch $tagB ===

タスク（網羅単体テスト作成＆実行）：
Batch $tagA で作成された ``$modelPath`` に対する独立 C# 5 単体テスト ``$testFile`` を新規作成し、実際にコンパイル＆実行して全テスト PASS（0 failed）を確認してください。
要件：
- 正常系全パターン、境界値、異常入力拒否、対象外 DLC 拒否、XML ラウンドトリップ完全一致、正常 XML を起点とした属性/要素変異＆再計算済みダイジェストの拒否、DTD 注入拒否を最低 35 アサーション以上検証すること。
- ``C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /langversion:5 /warnaserror+`` で ``C:\Inheritance\work\codex-sprint-20261218-wave8\test-$tagB.exe`` をビルドし、PowerShell .NET ホストで ``Main`` を呼び出して 0 failed を確認すること。
- Build/Run-PureTests.ps1 および Tests\PureTests\ は変更・配置禁止。

$rulesB
"@
    Write-PromptFile $tagB $promptB
}

$auditPairs = @(
    @{
        Id=367; Title='Wave 6 欠落テスト 8 件＆セルフテスト 3 失敗の完全原因特定＆修復ガイド'
        TaskA='`work\codex-sprint-20261216-wave6\279a-Wave6TestSummary.md` および `276b-Verification.md`、さらに `Tests\Batch250..278` を読み取り専用で調査する `Tools\Audit-Wave6GapClosure_Wave8.ps1` を作成・実行し、未発見 8 テストの正確なファイル名・原因、およびセルフテスト 3 失敗の具体的修正手順を `work\codex-sprint-20261218-wave8\367a-Wave6GapClosureAudit.md` に出力してください。'
        TaskB='`Tools\Audit-Wave6GapClosure_Wave8.ps1` のセルフテスト `Tools\Test-Wave6GapClosure_Wave8.ps1` を作成・実行し、合成の欠落テスト/存在テスト/セルフテスト失敗ケースで 100% 正確に分類できることを検証し、結果を `work\codex-sprint-20261218-wave8\367b-Verification.md` に出力してください。'
    },
    @{
        Id=368; Title='対象外 DLC 文字列 11 件＆同梱文書クリーニング差分パッチ候補生成'
        TaskA='`Docs\Release\*`、`Mods\*\About\About.xml`、`Source\*\RimWorld17*.cs` を読み取り専用で全数走査する `Tools\Audit-ExcludedDlcAndDocsClean_Wave8.ps1` を作成・実行し、対象外 DLC 名の全ヒット行・誤記・旧版記述を特定し、即適用できる厳密な置換差分表を `work\codex-sprint-20261218-wave8\patches\368a-ExcludedDlcCleanPatch.md` に出力してください（原本は編集禁止）。'
        TaskB='`Tools\Audit-ExcludedDlcAndDocsClean_Wave8.ps1` のセルフテスト `Tools\Test-ExcludedDlcAndDocsClean_Wave8.ps1` を作成・実行し、擬似文書（正常/対象外 DLC 混入/簡体字混入/旧版混入）を 100% 検出することを検証し、`work\codex-sprint-20261218-wave8\368b-Verification.md` に出力してください。'
    },
    @{
        Id=369; Title='Steam 1.7.5041 rev1065 API 差分＆/warnaserror+ 互換性監査'
        TaskA='現行ビルド参照先（Steam RimWorld 1.7.5041 rev1065）のアセンブリおよび `Source\Core` / `Source\World` / `Source\Colony` 全体を読み取り専用で検査する `Tools\Audit-Steam175041Compatibility_Wave8.ps1` を作成・実行し、`/warnaserror+` を付与した場合の潜在警告・1.7.5037 からの参照差分・非推奨 API 使用の有無を `work\codex-sprint-20261218-wave8\369a-Steam175041CompatAudit.md` に出力してください。'
        TaskB='`Tools\Audit-Steam175041Compatibility_Wave8.ps1` のセルフテスト `Tools\Test-Steam175041Compatibility_Wave8.ps1` を作成・実行し、警告誘発コードと正常コードの弁別が正確であることを検証し、`work\codex-sprint-20261218-wave8\369b-Verification.md` に出力してください。'
    },
    @{
        Id=370; Title='ローカル AI 6,162 件ドラフト自動選別 → フレーバー/伝承 XML 候補パック生成'
        TaskA='`work\local-strata-batch*` 全ディレクトリ（Batch 1〜14）を読み取り専用で走査する `Tools\Curate-LocalDraftsFlavorXml_Wave8.ps1` を作成・実行し、簡体字 0・対象外 DLC 語 0・正準 6 文化名一致・文字数適正の最高品質ドラフト上位 120 件を RimWorld 1.7 Keyed XML 形式（DTD なし・System.Xml 検証済）で `work\codex-sprint-20261218-wave8\curated-xml\370a-FlavorAndLore_Candidate.xml` と選定レポート `370a-FlavorCurateReport.md` に出力してください。'
        TaskB='`370a-FlavorAndLore_Candidate.xml` を検証する `Tools\Test-CuratedFlavorXml_Wave8.ps1` を作成・実行し、System.Xml パース・キー一意性・簡体字 0・対象外語 0・正準名称一致・フォーマットトークン整合を 100% 検証し、`work\codex-sprint-20261218-wave8\370b-Verification.md` に出力してください。'
    },
    @{
        Id=371; Title='ローカル AI 6,162 件ドラフト自動選別 → 外交書簡/都市/リラ語り XML 候補パック生成'
        TaskA='`work\local-strata-batch*` 全ディレクトリ（Batch 1〜14）を読み取り専用で走査する `Tools\Curate-LocalDraftsDiplomacyXml_Wave8.ps1` を作成・実行し、外交書簡・24都市紹介・リラ年代記・アイテム伝承カテゴリから高品質ドラフト上位 120 件を選別して `work\codex-sprint-20261218-wave8\curated-xml\371a-DiplomacyAndWorld_Candidate.xml` と `371a-DiplomacyCurateReport.md` に出力してください。'
        TaskB='`371a-DiplomacyAndWorld_Candidate.xml` を検証する `Tools\Test-CuratedDiplomacyXml_Wave8.ps1` を作成・実行し、System.Xml パース・キー衝突 0（370a とも重複 0）・簡体字 0・正準名一致を検証し、`work\codex-sprint-20261218-wave8\371b-Verification.md` に出力してください。'
    },
    @{
        Id=372; Title='全 16+ Web Gemini UI コントローラ Scribe キー衝突ゼロ＆0-DLC 経路完全監査'
        TaskA='`Source\*\RimWorld17*.cs` 全ファイルを読み取り専用で静的解析する `Tools\Audit-ScribeKeysAndZeroDlc_Wave8.ps1` を作成・実行し、全 `Scribe_Values` / `Scribe_Collections` / `Scribe_Deep` / `Scribe_References` キー一覧と衝突判定、さらに 0-DLC 時の安全経路・GUI 状態復元漏れ有無を `work\codex-sprint-20261218-wave8\372a-ScribeAndZeroDlcAudit.md` に出力してください。'
        TaskB='`Tools\Audit-ScribeKeysAndZeroDlc_Wave8.ps1` のセルフテスト `Tools\Test-ScribeKeysAndZeroDlc_Wave8.ps1` を作成・実行し、重複 Scribe キーおよび未保護 DLC 呼び出しの合成サンプルを 100% 検出することを検証し、`work\codex-sprint-20261218-wave8\372b-Verification.md` に出力してください。'
    },
    @{
        Id=373; Title='Def 静的集計 758 vs 期待 688（差分 70）完全内訳解明＆クロスリファレンス監査'
        TaskA='`Mods\` および `work\staging-mods-175036\` の全 XML Def を読み取り専用で解析する `Tools\Audit-DefCountAndCrossRef_Wave8.ps1` を作成・実行し、Def 種別ごとの正確カウント・758 vs 688 の差分 70 の完全内訳・欠損 DefName 参照有無を `work\codex-sprint-20261218-wave8\373a-DefCountAndCrossRefAudit.md` に出力してください。'
        TaskB='`Tools\Audit-DefCountAndCrossRef_Wave8.ps1` のセルフテスト `Tools\Test-DefCountAndCrossRef_Wave8.ps1` を作成・実行し、欠損参照・重複 defName・正常 XML の弁別を検証し、`work\codex-sprint-20261218-wave8\373b-Verification.md` に出力してください。'
    },
    @{
        Id=374; Title='専門ゼノタイプ代謝 -2..0 再バランス＆装備外れ値パッチ候補 XML 生成'
        TaskA='`Mods\`・`work\staging-mods-175036\` および `work\codex-sprint-20261218-wave7\316a-BalanceOutliersAudit.md` を読み取り専用で解析する `Tools\Build-BalanceRebalancePatch_Wave8.ps1` を作成・実行し、専門ゼノタイプ代謝収支を `-2..0` に収める調整案と装備外れ値修正パッチ候補 XML を `work\codex-sprint-20261218-wave8\patches\374a-BalanceRebalanceCandidate.xml` と `374a-BalanceRebalanceReport.md` に出力してください。'
        TaskB='`374a-BalanceRebalanceCandidate.xml` を検証する `Tools\Test-BalanceRebalancePatch_Wave8.ps1` を作成・実行し、XML 構文・全ゼノタイプ代謝が `-2..0` 範囲内に収まること・対象外 DLC 非参照を検証し、`work\codex-sprint-20261218-wave8\374b-Verification.md` に出力してください。'
    },
    @{
        Id=375; Title='JA/EN キー完全パリティ監査＆不足翻訳補完 XML 候補生成'
        TaskA='`Mods\`・`work\staging-mods-175036\`・`Source\*\RimWorld17*.cs` の全 `.Translate(` キーと JA/EN Keyed/DefInjected XML を読み取り専用で突合する `Tools\Audit-JaEnKeyParityAndFill_Wave8.ps1` を作成・実行し、片側欠落キー・未翻訳英語残存キー一覧と補完 XML 候補を `work\codex-sprint-20261218-wave8\patches\375a-MissingJaEnKeys_Candidate.xml` と `375a-JaEnParityReport.md` に出力してください。'
        TaskB='`Tools\Audit-JaEnKeyParityAndFill_Wave8.ps1` のセルフテスト `Tools\Test-JaEnKeyParityAndFill_Wave8.ps1` を作成・実行し、JA 欠落・EN 欠落・プレースホルダ不一致・簡体字混入の検出精度を検証し、`work\codex-sprint-20261218-wave8\375b-Verification.md` に出力してください。'
    },
    @{
        Id=376; Title='全 132+ カスタム PNG 品質監査＆未完アート（髪型/還元群）欠番スロットマップ'
        TaskA='`Mods\` および `work\staging-mods-175036\` 配下の全 PNG と XML `texPath` を読み取り専用で検査する `Tools\Audit-CustomArtAndMissingSlots_Wave8.ps1` を作成・実行し、解像度・アルファチャンネル・未使用 PNG・参照切れ `texPath`・髪型 16 種＆還元群 8 体の期待ファイルパス欠番マップを `work\codex-sprint-20261218-wave8\376a-ArtAndMissingSlotsReport.md` に出力してください。'
        TaskB='`Tools\Audit-CustomArtAndMissingSlots_Wave8.ps1` のセルフテスト `Tools\Test-CustomArtAndMissingSlots_Wave8.ps1` を作成・実行し、正常 PNG / 参照切れ / 欠番スロットの検出精度を検証し、`work\codex-sprint-20261218-wave8\376b-Verification.md` に出力してください。'
    },
    @{
        Id=377; Title='配布 ZIP 324 vs 325 計数契約統一＆About 3 種説明文リフレッシュ案生成'
        TaskA='`work\release-package-175037\InheritanceSphere_0.4.17-rw1.7.5037.zip`・`Mods\*\About\About.xml`・`Docs\Release\*` を読み取り専用で検査する `Tools\Audit-ZipManifestAndAboutRefresh_Wave8.ps1` を作成・実行し、SHA256SUMS 自己除外/包含の計数契約仕様と、3 Mod の最新 v0.4.17 準拠 About.xml 改訂案（対象外 DLC 名 0）を `work\codex-sprint-20261218-wave8\patches\377a-AboutRefreshAndZipContract.md` に出力してください。'
        TaskB='`Tools\Audit-ZipManifestAndAboutRefresh_Wave8.ps1` のセルフテスト `Tools\Test-ZipManifestAndAboutRefresh_Wave8.ps1` を作成・実行し、SHA256SUMS 改ざん・余剰ファイル・対象外 DLC 記載の検出を検証し、`work\codex-sprint-20261218-wave8\377b-Verification.md` に出力してください。'
    },
    @{
        Id=378; Title='Wave 1〜8 全純粋モデル（400+ ファイル）統合カタログ＆1.7 コントローラ配線設計図'
        TaskA='`Source\Core`・`Source\World`・`Source\Colony` 配下の全純粋モデルと `RimWorld17*.cs` を読み取り専用でスキャンする `Tools\Build-AllWavesModelCatalog_Wave8.ps1` を作成・実行し、Wave 1〜8 で構築された全モデルの責務分類・接続先 UI コントローラ対応表・優先統合ロードマップを `work\codex-sprint-20261218-wave8\378a-AllWavesModelCatalogAndWiring.md` に出力してください。'
        TaskB='`Tools\Build-AllWavesModelCatalog_Wave8.ps1` のセルフテスト `Tools\Test-AllWavesModelCatalog_Wave8.ps1` を作成・実行し、全モデル件数の一致・孤立ファイル検出・重複クラス名 0 を検証し、`work\codex-sprint-20261218-wave8\378b-Verification.md` に出力してください。'
    }
)

foreach ($a in $auditPairs) {
    $id = $a.Id
    $tagA = "${id}a"
    $tagB = "${id}b"
    $rulesA = Get-CommonRules $tagA
    $rulesB = Get-CommonRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Codex Pro Wave 8 Batch $tagA ===

タスク（$($a.Title)）：
$($a.TaskA)

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Codex Pro Wave 8 Batch $tagB ===

タスク（$($a.Title) セルフテスト検証）：
$($a.TaskB)

$rulesB
"@
}

$tailSpecs = @(
    @{
        Tag='379a'; Title='Wave 8 全 45 単体テスト一括マスターランナー作成＆実行'
        Body='Batch 322b〜366b で作成された全 45 単体テスト（`Tests\Batch322`〜`Tests\Batch366`）を自動発見・個別ビルド・実行・集計する `Tools\Run-Wave8AllTests.ps1` を作成し、実際に全 45 テストを実行して PASS/FAIL と総アサーション数を `work\codex-sprint-20261218-wave8\379a-Wave8TestSummary.md` に出力してください（45/45 発見＆全 PASS を確認。不足や失敗があれば詳細を記録）。'
    },
    @{
        Tag='379b'; Title='Wave 8 テストランナー異常系セルフテスト検証'
        Body='`Tools\Run-Wave8AllTests.ps1` の結果および異常系（意図的 FAIL テスト 1 件を含む一時コピー）を検証する `Tools\Test-Wave8AllTestsRunner.ps1` を作成・実行し、0 件偽陽性・FAIL 時非ゼロ終了を検証して `work\codex-sprint-20261218-wave8\379b-Verification.md` に出力してください。'
    },
    @{
        Tag='380a'; Title='500 年超長期シミュレーション耐久テスト＆1,000 ケース異常系ファズテスト作成＆実行'
        Body='Wave 8 で追加した主要純粋モデル（外交条約・還元群侵攻・リラ緊張曲線・6勢力圏摩擦・インフレ税収・難民避難・ゼノタイプ継承・委任拠点割当・勝利条件・セーブ移行）を連結し、500 年相当の超長期ティック進行で NaN/Infinity/オーバーフロー/状態発散がゼロであることと、決定論シードによる 1,000 ケース異常系/境界値ファズ入力（null・負数・極大値・重複・対象外 DLC・DTD XML 注入）を全件安全拒否することを検証する `Tests\Batch380\Wave8UltraStressAndFuzzTests.cs` を作成・ビルド・実行し、結果を `work\codex-sprint-20261218-wave8\380a-UltraStressAndFuzzReport.md` に出力してください。'
    },
    @{
        Tag='380b'; Title='Wave 8 耐久・ファズテスト再現性＆実行時間検証'
        Body='`Tests\Batch380\Wave8UltraStressAndFuzzTests.cs` を同一シードで 2 回独立実行して完全決定論（SHA-256 ダイジェスト 100% 一致）と実行時間（10 秒以内目標）を検証する `Tools\Verify-Wave8StressDeterminism.ps1` を作成・実行し、`work\codex-sprint-20261218-wave8\380b-Verification.md` に出力してください。'
    },
    @{
        Tag='381a'; Title='Steam 1.7.5041 対応版 公開前 Go/No-Go 更新チェックリスト作成'
        Body='Wave 5〜8 の全監査レポート（特に 367a〜380b）とパッチ候補（368a・370a・371a・374a・375a・377a）を横断統合し、Steam RimWorld 1.7.5041 rev1065 基準の最新公開前 Go/No-Go チェックリストと Tier 1 向け即適用アクション順序を `work\codex-sprint-20261218-wave8\381a-WorkshopReleaseGoNoGo_175041.md` に出力してください。未確認項目は正直に未確認と記載すること。'
    },
    @{
        Tag='381b'; Title='Tier 2 Wave 8 最終総括＆次段階統合ハンドオフレビュー'
        Body='Wave 8 全 120 バッチ（322a〜381a）の成果物・テスト結果・パッチ候補・残課題を厳密に独立総括し、Antigravity（Tier 1）が即座に採否・統合作業へ入れる構造化ハンドオフレポートを `work\codex-sprint-20261218-wave8\381b-Tier2-Wave8FinalReview.md` に出力してください。'
    }
)

foreach ($t in $tailSpecs) {
    $rules = Get-CommonRules $t.Tag
    Write-PromptFile $t.Tag @"
=== Inheritance Sphere Codex Pro Wave 8 Batch $($t.Tag) ===

タスク（$($t.Title)）：
$($t.Body)

$rules
"@
}

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt').Count
Write-Host "WAVE8_PROMPTS_READY count=$count dir=$SprintDir"
