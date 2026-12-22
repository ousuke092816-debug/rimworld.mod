[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-sprint-20261218-wave9'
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
【厳守制約（C:\Inheritance / Steam RimWorld 1.7.5041 rev1065 基準・1.7.5037 互換 / ChatGPT Pro 20並列セーフ）】
- C# 5 厳守（/langversion:5・/warnaserror+ 相当の警告ゼロ）。文字列補間(`$""`), ?., ??, nameof, 式形式メンバー(=>), out var, タプルは使用禁止。
- XML は System.Xml のみ使用（System.Xml.Linq 禁止）。XmlReaderSettings では DtdProcessing = DtdProcessing.Prohibit と XmlResolver = null を徹底すること。
- Anomaly DLC は完全除外（参照・受理を禁止し、入力されたら例外で拒否すること）。対象 DLC は Royalty / Ideology / Biotech / Odyssey（0-DLC Base 環境でもエラーゼロで動作すること）。
- 3 DLL 依存方向を厳守：Source\Core は Inheritance.World / Inheritance.Colony 参照禁止。Source\Colony は Inheritance.World 参照禁止。Source\World は Inheritance.Colony 参照禁止。
- 正準名称を厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。簡体字中国語は一切使用禁止。
- 既存の RimWorld17*.cs・Mods/・Docs/・Build/Build-1.7.ps1・Build/Run-PureTests.ps1・Tests\PureTests\・Tools/Enrich-StagedContent175037.ps1・Tools/Stage-Mod175036.ps1・Tests/*Smoke/・work/staging-mods-175036・work/local-strata-batch* は変更・新規ファイル配置禁止。新規パッチ/選別XML/拡張XMLは C:\Inheritance\work\codex-sprint-20261218-wave9\ 配下へ出力すること。
- RimWorld 1.7 API 注意点：Find.WorldPawns.AllPawnsDead は HashSet<Pawn> のため foreach で走査すること。Window 描画は Widgets.BeginScrollView/EndScrollView・GUI.color = Color.white・Text.Font = GameFont.Small の後片付けを徹底すること。物資ドロップは 500 分割安全・本拠地マップ null 防御を行うこと。
- 作業完了後は必ず以下の **専用出力先** でコンパイル確認し（他並列ジョブの一時書込と重なった場合は3秒待って1回再試行）、0 warnings / 0 errors を確認して結果を簡潔に報告すること：
  powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -OutputDir C:\Inheritance\work\build-codex-w9\b-$tag
"@
}

# ==============================================================================
# PILLAR 1 (382..391): Web Gemini #20..#29 Real RimWorld 1.7 UI Controllers (10 pairs = 20 batches)
# ==============================================================================
$uiSpecs = @(
    @{
        Id=382; Layer='World'; Ns='Inheritance.World'; File='RimWorld17TradeLedgerAndTariffController.cs'; Prefix='INH_TradeLedger_'; Win='1060x680'
        Title='#20 六文化・貿易収支＆関税トレンド台帳（World）'
        Spec='CultureTradeBalanceRecord : IExposable、RimWorld17TradeLedgerAndTariffController : WorldComponent（Current、Scribe INH_TradeLedger_）、RimWorld17TradeLedgerAndTariffWindow : Window（1060x680）を実装。2タブ構成：(1) 正準6国家ごとの友好度・適用中関税割引率（最大25%・裁定増殖防止）・累計購入/売却/配当/取引回数の横棒比較＆テスト記帳ボタン(RecordSampleTransaction)＆本拠地実シルバー残高表示、(2) 季節別推奨交易ルートと直近30件の取引履歴。日英切替（LanguageDatabase.activeLanguage が Japanese かどうか）対応。'
    },
    @{
        Id=383; Layer='World'; Ns='Inheritance.World'; File='RimWorld17FestivalCalendarAndPlannerController.cs'; Prefix='INH_FestivalPlan_'; Win='1060x680'
        Title='#21 文化祭・六国合同祝祭カレンダー＆開催プランナー（World）'
        Spec='PlannedFestivalRecord : IExposable、RimWorld17FestivalCalendarAndPlannerController : WorldComponent（Current、Scribe INH_FestivalPlan_）、RimWorld17FestivalCalendarAndPlannerWindow : Window（1060x680）を実装。2タブ構成：(1) 春夏秋冬の4季節×6文化固有祭典カレンダー、開催必要物資と予想友好波及（主催+6・招待+3）プレビュー、1クリック「文化祭を開催する」（実在庫チェック・消費→記念レター＆友好反映）、(2) 開催履歴最新25件＆累計開催数・最多友好獲得祭典アルバム。日英切替対応。'
    },
    @{
        Id=384; Layer='World'; Ns='Inheritance.World'; File='RimWorld17RefugeeAndAsylumCenterController.cs'; Prefix='INH_Refugee_'; Win='1060x680'
        Title='#22 難民受入・避難船団＆人道支援センター（World）'
        Spec='RefugeeConvoyRecord : IExposable、RimWorld17RefugeeAndAsylumCenterController : WorldComponent（Current、Scribe INH_Refugee_）、RimWorld17RefugeeAndAsylumCenterWindow : Window（1060x680）を実装。2タブ構成：(1) 到着中の避難船団一覧（出身文化・都市・一般/子供/負傷者人数・状態 Arriving/Sheltered/Rerouted/Returned）と3択対応（①一時庇護＋食料15消費・友好+10／②安全友好都市へ転送・無料・友好+4／③故郷帰還見送り・友好+8＋感謝物資500分割安全ドロップ）＋テスト用「新規避難船団を受信」ボタン、(2) 累計救済人数・転送数・帰還数・支援履歴最新25件。日英切替対応。'
    },
    @{
        Id=385; Layer='World'; Ns='Inheritance.World'; File='RimWorld17ApprenticeshipAndBondsController.cs'; Prefix='INH_Apprentice_'; Win='1040x680'
        Title='#23 異文化の師弟・技の継承＆絆アーカイブ（World）'
        Spec='ApprenticeshipPairRecord : IExposable、RimWorld17ApprenticeshipAndBondsController : WorldComponent（Current、Scribe INH_Apprentice_）、RimWorld17ApprenticeshipAndBondsWindow : Window（1040x680）を実装。2タブ構成：(1) 本拠地 FreeColonists から師匠・弟子と分野（工芸/医療/建築/研究/農林/外交）を選んでペア登録（同一人物二重防止）、「稽古を進める(+25%)」＆100%到達時の「免許皆伝式典」（記念レター＋対象スキル経験値付与）、(2) 累計免許皆伝数と修了系譜・名匠録。日英切替対応。'
    },
    @{
        Id=386; Layer='World'; Ns='Inheritance.World'; File='RimWorld17SixNationOfficeAndHonorController.cs'; Prefix='INH_Office_'; Win='1060x680'
        Title='#24 非帝国 Royalty・六国家公的役職＆勅許コンソール（World）'
        Spec='NationOfficeStatusRecord : IExposable、RimWorld17SixNationOfficeAndHonorController : WorldComponent（Current、Scribe INH_Office_）、RimWorld17SixNationOfficeAndHonorWindow : Window（1060x680）を実装。2タブ構成：(1) 6国家×4階級（0無位/1実務官/2地域代官/3評議会代表＝18公的役職）と個人名誉点ボード、「公的功績を報告(名誉+5)」「昇任申請(名誉消費で昇格＆記念レター)」（ModsConfig.RoyaltyActive 検出付・0-DLC完全動作）、(2) ランク1以上解放の文化別勅許支援（10日クールダウン・スチール/医薬品/工芸資材500分割安全ドロップ）。日英切替対応。'
    },
    @{
        Id=387; Layer='Colony'; Ns='Inheritance.Colony'; File='RimWorld17DelegatedMedicalTriageController.cs'; Prefix='INH_DelMed_'; Win='1040x680'
        Title='#25 委任拠点 医療トリアージ・疫病隔離＆医薬品管理盤（Colony 独立）'
        Spec='DelegatedMedicalCaseRecord : IExposable、RimWorld17DelegatedMedicalTriageController : WorldComponent（Current、Scribe INH_DelMed_）、RimWorld17DelegatedMedicalTriageWindow : Window（1040x680）を実装（using Inheritance.World 絶対禁止）。2タブ構成：(1) 待機症例（軽傷/重傷/季節疫病、状態 Waiting/HeldUnresolved/Treated/Evacuated）に対する「本拠地医薬品で治療（薬草2または工業薬1消費）」「保留症例の明示的再調整・予約解放（在庫凍結ゼロ保証）」「本拠地へ医療搬送」＋テスト用「新規症例を受信」ボタン、(2) 本拠地薬草/工業薬実在庫表示・累計治癒数・治療履歴25件。日英切替対応。'
    },
    @{
        Id=388; Layer='Colony'; Ns='Inheritance.Colony'; File='RimWorld17DelegatedFacilityUpgradeController.cs'; Prefix='INH_DelUpgr_'; Win='1040x680'
        Title='#26 委任拠点 建築拡張・施設アップグレード台帳（Colony 独立）'
        Spec='DelegatedSiteUpgradeRecord : IExposable、RimWorld17DelegatedFacilityUpgradeController : WorldComponent（Current、Scribe INH_DelUpgr_）、RimWorld17DelegatedFacilityUpgradeWindow : Window（1040x680）を実装（using Inheritance.World 絶対禁止）。2タブ構成：(1) 5専門委任拠点（農業/採掘/鍛造/交易/医薬）の現在Tier 1〜3・効率倍率（1.0x/1.35x/1.75x）・次段階コスト（Tier2:鋼60+銀80、Tier3:鋼120+銀180）表示と本拠地実資材消費1クリック拡張、(2) 合計Tier・投資総額・拡張ログ最新25件。日英切替対応。'
    },
    @{
        Id=389; Layer='Core'; Ns='Inheritance.Core'; File='RimWorld17ArchitectureBlueprintGuideController.cs'; Prefix='INH_ArchGuide_'; Win='1080x680'
        Title='#27 六文化 24 機能建築・施設リンク＆建築計画図鑑（Core 独立）'
        Spec='ArchitectureWishlistRecord : IExposable、RimWorld17ArchitectureBlueprintGuideController : WorldComponent（Current、Scribe INH_ArchGuide_）、RimWorld17ArchitectureBlueprintGuideWindow : Window（1080x680）を実装（using Inheritance.World/Colony 絶対禁止）。2タブ構成：(1) DefDatabase<ThingDef> から INH_Arch_* を自動抽出し6文化フィルタ付で label/description/costList/WorkToBuild/本拠地既存建築数をリアルタイム表示＆「★建築計画に追加」ボタン、(2) 建築ウィッシュリストの必要スチール・コンポーネント合計と本拠地実在庫の過不足比較バー表示。日英切替対応。'
    },
    @{
        Id=390; Layer='World'; Ns='Inheritance.World'; File='RimWorld17OrbitalRelayAndRuinsController.cs'; Prefix='INH_Orbital_'; Win='1060x680'
        Title='#28 Odyssey 軌道リレー・古代遺跡調査＆グラヴ技術ログ（World）'
        Spec='AncientSiteSurveyRecord : IExposable、RimWorld17OrbitalRelayAndRuinsController : WorldComponent（Current、Scribe INH_Orbital_）、RimWorld17OrbitalRelayAndRuinsWindow : Window（1060x680）を実装。2タブ構成：(1) ModsConfig.OdysseyActive を自動検出し Odyssey 導入時は「軌道リレー走査モード」、非導入時は「地上広域測量モード（0-DLC安全フォールバック）」で6文化圏古代遺跡をスキャン・調査進展(+35%)・完了時記念レター＆回収資材500分割安全ドロップ、(2) 回収遺物アーカイブ＆グラヴ技術メモ・累計発見数。日英切替対応。'
    },
    @{
        Id=391; Layer='Core'; Ns='Inheritance.Core'; File='RimWorld17SphereAchievementsController.cs'; Prefix='INH_Achieve_'; Win='1060x680'
        Title='#29 継承圏 総合実績＆記念バッジ館（Core 独立）'
        Spec='SphereAchievementProgressRecord : IExposable、RimWorld17SphereAchievementsController : WorldComponent（Current、Scribe INH_Achieve_）、RimWorld17SphereAchievementsWindow : Window（1060x680）を実装（using Inheritance.World/Colony 絶対禁止）。2タブ構成：(1) 全30種実績（開拓/建築/文化収集/外交/長期生存/世代継承 6カテゴリ×5項目）を本拠地実入植者数・実経過日数・実建築数・実研究完了数・実所持 INH_* 品数からリアルタイム自動評価(EvaluateLiveAchievements)し達成時祝福通知＆達成日記録、(2) 総合達成率ゲージ・カテゴリ別達成バー・お気に入りピン留めトロフィー棚。日英切替対応。'
    }
)

foreach ($u in $uiSpecs) {
    $id = $u.Id
    $tagA = "${id}a"; $tagB = "${id}b"
    $path = "Source\$($u.Layer)\$($u.File)"
    $rulesA = Get-CommonRules $tagA; $rulesB = Get-CommonRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Codex Pro Wave 9 Batch $tagA ===

タスク（実 RimWorld 1.7 UI コントローラ本実装：$($u.Title)）：
新規ファイル ``$path``（名前空間 ``$($u.Ns)``）を完全実装してください（既存の RimWorld17*.cs は変更禁止）。
詳細仕様：
- $($u.Spec)
- Scribe プレフィックス ``$($u.Prefix)`` を全 Scribe 呼び出しに一貫適用し、null リスト初期化・Save/Load ラウンドトリップ安全を保証すること。
- 既存モデルとの併用や純粋ヘルパーメソッド（static で単体検証可能な計算関数）を同クラス内に含め、実機 1.7.5041 / 0-DLC Base でも赤ログ 0 で動作する防御的コードにすること。

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Codex Pro Wave 9 Batch $tagB ===

タスク（実 RimWorld 1.7 UI コントローラ静的契約・純粋ロジック検証：$($u.Title)）：
Batch $tagA で作成した ``$path`` を検査・検証する PowerShell 検証スクリプト ``Tools\Verify-Batch${id}UiController_Wave9.ps1`` を作成・実行し、結果を ``work\codex-sprint-20261218-wave9\${tagB}-Verification.md`` に出力してください。
検証項目（全件 PASS を確認）：
- C# 5 禁止構文 0 件・System.Xml.Linq 0 件・Anomaly 参照 0 件・簡体字 0 件。
- 3 DLL 依存方向違反 0 件（Core→World/Colony禁止、Colony→World禁止、World→Colony禁止）。
- Scribe プレフィックス ``$($u.Prefix)`` の一貫使用・既存 RimWorld17*.cs との Scribe キー衝突 0 件。
- Window サイズ ($($u.Win))・BeginScrollView/EndScrollView 対称性・GUI.color/Text.Font 復元・Find.WorldPawns.AllPawnsDead の List<Pawn> 誤用 0 件。
- 実ビルドした DLL をリフレクション検査（または型シンボル検査）し、要求された Record / WorldComponent / Window の全公開型・メソッドが存在することを確認。

$rulesB
"@
}

# ==============================================================================
# PILLAR 2 (392..421): 30 Real RimWorld 1.7 In-Game Runtime Classes + 30 Verification Suites (60 batches)
# ==============================================================================
$runtimeSpecs = @(
    @{ Id=392; Layer='World';  Ns='Inheritance.World';  File='RimWorld17Incident_StarmoundVigil.cs';             Desc='星墓文化インシデントワーカー（IncidentWorker 継承）：夜警の星見・古代記憶碑の祝福・友好＆研究進行ボーナス・0-DLC完全安全' },
    @{ Id=393; Layer='World';  Ns='Inheritance.World';  File='RimWorld17Incident_IrontreeGroveBlessing.cs';      Desc='鉄樹文化インシデントワーカー（IncidentWorker 継承）：巨樹の芽吹き・木材/薬草恵み＆環境回復・0-DLC完全安全' },
    @{ Id=394; Layer='World';  Ns='Inheritance.World';  File='RimWorld17Incident_ForgeMasterworkTrial.cs';       Desc='炉文化インシデントワーカー（IncidentWorker 継承）：鍛冶試練・名工素材の到来＆製作インスピレーション・0-DLC完全安全' },
    @{ Id=395; Layer='World';  Ns='Inheritance.World';  File='RimWorld17Incident_WhitecrownCouncilEnvoy.cs';     Desc='白冠文化インシデントワーカー（IncidentWorker 継承）：評議会特使・外交調停と条約信用ボーナス・0-DLC完全安全' },
    @{ Id=396; Layer='World';  Ns='Inheritance.World';  File='RimWorld17Incident_TideringTradeConvoy.cs';        Desc='潮環文化インシデントワーカー（IncidentWorker 継承）：海上/沿岸交易船団・特産物交換＆関税優遇・0-DLC完全安全' },
    @{ Id=397; Layer='World';  Ns='Inheritance.World';  File='RimWorld17Incident_SkymarkObservatorySignal.cs';   Desc='空標文化インシデントワーカー（IncidentWorker 継承）：高空観測信号・遠征座標開示＆Odyssey連携（0-DLCフォールバック付）' },
    @{ Id=398; Layer='World';  Ns='Inheritance.World';  File='RimWorld17SwarmEightUnitSpawnerAdapter.cs';        Desc='還元群 8 ユニット実スポーンアダプタ：ReductionSwarmInvasionDoctrineModel と接続し実マップへ安全な編隊スポーン計画・フォールバック PawnKind 解決を行う実行ブリッジ' },
    @{ Id=399; Layer='World';  Ns='Inheritance.World';  File='RimWorld17SwarmDoctrineWaveCoordinator.cs';        Desc='還元群 強襲/包囲/投下ポッド戦術波コーディネータ（WorldComponent・Scribe INH_SwarmWave_）：前線圧力に応じた波編成とクールダウン管理' },
    @{ Id=400; Layer='Core';   Ns='Inheritance.Core';   File='RimWorld17HediffComp_SwarmBossCorePhase.cs';       Desc='還元群中枢ボス 4 フェーズ移行 HediffComp（Core 独立）：HP 閾値に応じたフェーズ遷移・部位再生タイマー・撃破通知イベント発行' },
    @{ Id=401; Layer='World';  Ns='Inheritance.World';  File='RimWorld17SwarmAdaptationGameBridge.cs';           Desc='還元群 対抗策適応ブリッジ（WorldComponent・Scribe INH_SwarmAdapt_）：プレイヤー戦術履歴から適応値と対抗ボーナスを安全記録' },
    @{ Id=402; Layer='World';  Ns='Inheritance.World';  File='RimWorld17SwarmPressureOverlayHelper.cs';          Desc='ワールドマップ還元群圧力＆24都市危険度オーバーレイ補助クラス：WorldAtlasSafetyHeatMapModel と接続し色計算・ラベル整形を提供' },
    @{ Id=403; Layer='World';  Ns='Inheritance.World';  File='RimWorld17SwarmLiberationRewardDispatcher.cs';     Desc='還元群撃退・都市解放報酬ディスパッチャ：500分割安全ドロップ・関係値回復・解放レター発行を一貫処理' },
    @{ Id=404; Layer='World';  Ns='Inheritance.World';  File='RimWorld17LiraPacingRuntimeBridge.cs';             Desc='ストーリーテラー《リラ・継ぎ手》緊張曲線＆慈悲クールダウン稼働ブリッジ（WorldComponent・Scribe INH_LiraPace_）：LiraNarrativeTensionPacingModel と実ゲーム日付を接続' },
    @{ Id=405; Layer='World';  Ns='Inheritance.World';  File='RimWorld17EightScenarioPrologueRuntimeBridge.cs';  Desc='8 シナリオ導入プロローグ実行ブリッジ（WorldComponent・Scribe INH_ScenProl_）：EightScenarioPrologueStateBuilderModel と接続し初日導入レター・初期関係値適用を安全制御' },
    @{ Id=406; Layer='World';  Ns='Inheritance.World';  File='RimWorld17SeasonalFestivalRuntimeBridge.cs';       Desc='6文化×4季節祭典自動通知＆バフ適用ブリッジ（WorldComponent・Scribe INH_FestRt_）：季節切替検知・祭典レター・参加者ムード付与' },
    @{ Id=407; Layer='World';  Ns='Inheritance.World';  File='RimWorld17BorderFrictionRuntimeBridge.cs';         Desc='6勢力圏国境摩擦＆回廊遮断ランタイムブリッジ（WorldComponent・Scribe INH_BorderRt_）：SphereBorderFrictionAndCorridorModel と実ワールド日付を同期' },
    @{ Id=408; Layer='Core';   Ns='Inheritance.Core';   File='RimWorld17ThingComp_GenerationalHeirloom.cs';      Desc='世代継承家宝 ThingComp（Core 独立）：歴代所持者履歴・伝説刻印・継承回数・ツールチップ表示＆Scribe永続化（INH_Heirloom_）' },
    @{ Id=409; Layer='Core';   Ns='Inheritance.Core';   File='RimWorld17HediffComp_CulturalAssimilation.cs';     Desc='異文化順応・郷愁ムード HediffComp（Core 独立）：滞在日数と儀礼参加に応じた順応度進行＆Scribe永続化' },
    @{ Id=410; Layer='Core';   Ns='Inheritance.Core';   File='RimWorld17ThoughtWorker_CulturalHarmony.cs';       Desc='6文化調和 ThoughtWorker（Core 独立）：同文化・異文化共生状況に応じた動的ムード段階評価（0-DLC完全安全）' },
    @{ Id=411; Layer='Core';   Ns='Inheritance.Core';   File='RimWorld17ThoughtWorker_HomeOnThisWorldHope.cs';   Desc='《この星の家》希望ムード ThoughtWorker（Core 独立）：入植地の繁栄・安定マイルストーンに応じた希望ムード評価' },
    @{ Id=412; Layer='Colony'; Ns='Inheritance.Colony'; File='RimWorld17MapComp_CityLandmarkBonus.cs';           Desc='都市ランドマーク＆6文化建築シナジー MapComponent（Colony 独立・Scribe INH_LandmarkMap_）：実マップの INH_Arch_* 建築数を定期評価しボーナス状態を保持' },
    @{ Id=413; Layer='Colony'; Ns='Inheritance.Colony'; File='RimWorld17MapComp_HospitalityDistrictTracker.cs';  Desc='歓待区滞在客・交流ギフト MapComponent（Colony 独立・Scribe INH_HospMap_）：実マップ来訪者の満足度と文化交流記録を追跡' },
    @{ Id=414; Layer='Colony'; Ns='Inheritance.Colony'; File='RimWorld17DelegatedQuotaRuntimeBridge.cs';         Desc='委任拠点生産割当＆危機ブリッジ（WorldComponent・Colony 独立・Scribe INH_DelQuota_）：DelegatedColonyQuotaAndCrisisModel と実ゲーム日を同期' },
    @{ Id=415; Layer='Colony'; Ns='Inheritance.Colony'; File='RimWorld17DelegatedRosterShiftBridge.cs';          Desc='委任人員シフト＆疲労ローテーションブリッジ（WorldComponent・Colony 独立・Scribe INH_DelShift_）：DelegatedRosterShiftAndFatigueModel を接続' },
    @{ Id=416; Layer='Colony'; Ns='Inheritance.Colony'; File='RimWorld17ColonySpoilageForecastBridge.cs';        Desc='拠点備蓄・腐敗予測＆冬越し警報ブリッジ（MapComponent・Colony 独立・Scribe INH_SpoilMap_）：実マップ食料在庫を ColonyStorageAndSpoilageForecastModel で評価' },
    @{ Id=417; Layer='Colony'; Ns='Inheritance.Colony'; File='RimWorld17PrisonerParoleRuntimeBridge.cs';         Desc='捕虜仮釈放・身代金交渉ランタイムブリッジ（WorldComponent・Colony 独立・Scribe INH_ParoleRt_）：PrisonerParoleAndRansomOfferModel を接続' },
    @{ Id=418; Layer='Colony'; Ns='Inheritance.Colony'; File='RimWorld17XenotypeCrossInheritanceBridge.cs';      Desc='6種族交雑遺伝子＆代謝バランス実行ブリッジ（WorldComponent・Colony 独立・Scribe INH_XenoCross_）：Biotech有無を安全検知し 0-DLC Base でもフォールバック動作' },
    @{ Id=419; Layer='World';  Ns='Inheritance.World';  File='RimWorld17GravshipExpeditionRuntimeBridge.cs';     Desc='Odyssey 重力艦/シャトル軌道遠征ランタイムブリッジ（WorldComponent・Scribe INH_GravExp_）：OrbitalGravshipExpeditionFuelModel と接続（0-DLC地上代替モード付）' },
    @{ Id=420; Layer='World';  Ns='Inheritance.World';  File='RimWorld17EmergencyAirDropRuntimeBridge.cs';       Desc='孤立都市への緊急輸送ポッド投下ランタイムブリッジ（WorldComponent・Scribe INH_AirDrop_）：EmergencyReliefAirDropPlannerModel を接続・500分割安全' },
    @{ Id=421; Layer='World';  Ns='Inheritance.World';  File='RimWorld17BorderSkirmishRuntimeBridge.cs';         Desc='NPC 6国家間国境小競り合い＆継承圏インフレ同期ブリッジ（WorldComponent・Scribe INH_Skirmish_）：InterFactionBorderSkirmishResolverModel と SphereEconomicInflationAndTaxModel を接続' }
)

foreach ($r in $runtimeSpecs) {
    $id = $r.Id
    $tagA = "${id}a"; $tagB = "${id}b"
    $path = "Source\$($r.Layer)\$($r.File)"
    $rulesA = Get-CommonRules $tagA; $rulesB = Get-CommonRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Codex Pro Wave 9 Batch $tagA ===

タスク（実 RimWorld 1.7 インゲーム稼働クラス実装）：
新規ファイル ``$path``（名前空間 ``$($r.Ns)``）を完全実装してください（既存の RimWorld17*.cs は変更禁止）。
要件：
- 機能：$($r.Desc)
- 実 RimWorld 1.7.5041 API（Verse / RimWorld / RimWorld.Planet / UnityEngine）に準拠し、null 防御・0-DLC 安全フォールバック・固有 Scribe プレフィックスを徹底すること。
- 関連する既存純粋モデル（Wave 1〜8 で作成済み）と実際に型安全接続し、単体検証可能な static 計算/検証エントリポイントも公開すること。

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Codex Pro Wave 9 Batch $tagB ===

タスク（実 RimWorld 1.7 稼働クラス契約＆接続検証）：
Batch $tagA で作成した ``$path`` を検証するスクリプト ``Tools\Verify-Batch${id}Runtime_Wave9.ps1`` を作成・実行し、結果を ``work\codex-sprint-20261218-wave9\${tagB}-Verification.md`` に出力してください。
検証項目：
- C# 5 厳守・System.Xml.Linq 0 件・Anomaly 0 件・簡体字 0 件・3 DLL 依存方向違反 0 件。
- Scribe キー重複 0 件・0-DLC 安全（未保護 DLC API 呼び出し 0 件）・null 防御確認。
- ビルド済み DLL に目的クラスおよび公開メソッドが存在し、既存純粋モデルとの接続参照がコンパイル解決されていることを確認。

$rulesB
"@
}

# ==============================================================================
# PILLAR 3 (422..436): Direct Fixes & Repaired v2 Auditors for ALL Wave 8 Go/No-Go Gaps (15 pairs = 30 batches)
# ==============================================================================
$fixPairs = @(
    @{
        Id=422; Title='Wave 6 欠落 Batch 250〜253 の純モデル＆単体テスト完全補完'
        TaskA='`work\codex-sprint-20261218-wave8\367a-Wave6GapClosureAudit.md` と `work\codex-sprint-20261216-wave6\prompt-250a.txt`〜`prompt-253b.txt` を確認し、欠落していた Batch 250〜253 の純粋 C# 5 モデル（未存在のもののみ）と独立単体テスト（`Tests\Batch250`〜`Tests\Batch253`）を完全実装・実行して 4/4 PASS を確認し、`work\codex-sprint-20261218-wave9\422a-Wave6Fix250to253Report.md` に記録してください。'
        TaskB='Batch 250〜253 の全テストを一括ビルド・再実行し、0 failed・35+ アサーション/件・C# 5/DTD禁止/Anomaly拒否を独立検証する `Tools\Verify-Wave6Fix250to253_Wave9.ps1` を作成・実行し、`work\codex-sprint-20261218-wave9\422b-Verification.md` に出力してください。'
    },
    @{
        Id=423; Title='Wave 6 欠落 Batch 254〜257 の純モデル＆単体テスト完全補完'
        TaskA='`work\codex-sprint-20261218-wave8\367a-Wave6GapClosureAudit.md` と `work\codex-sprint-20261216-wave6\prompt-254a.txt`〜`prompt-257b.txt` を確認し、欠落していた Batch 254〜257 の純粋 C# 5 モデル（未存在のもののみ）と独立単体テスト（`Tests\Batch254`〜`Tests\Batch257`）を完全実装・実行して 4/4 PASS を確認し、`work\codex-sprint-20261218-wave9\423a-Wave6Fix254to257Report.md` に記録してください。'
        TaskB='Batch 254〜257 の全テストを一括ビルド・再実行し、Wave 6 全 30/30 テストが揃ったことを独立確認する `Tools\Verify-Wave6Fix254to257_Wave9.ps1` を作成・実行し、`work\codex-sprint-20261218-wave9\423b-Verification.md` に出力してください。'
    },
    @{
        Id=424; Title='370a/371a 簡体字ゼロ完全クリーン化＆正式 RimWorld 1.7 Keyed XML 300 件パック生成'
        TaskA='Wave 8 の `370b`/`371b` で検出された簡体字混入（`Flavor_031`・`371a-003`等）と未抽出カテゴリ（年代記・アイテム伝承）を完全解消する `Tools\Curate-LocalDraftsClean300_Wave9.ps1` を作成・実行し、`work\local-strata-batch*` 全 6,162 件から厳密な簡体字フィルタ（全 GB2312 固有簡体字範囲＋辞書）・正準名称チェックを通過した高品質 300 件（フレーバー/伝承/外交/24都市/リラ年代記/アイテム伝承 各50件）を RimWorld 1.7 正式 `<LanguageData>` Keyed XML 形式で `work\codex-sprint-20261218-wave9\curated-xml\424a-InheritanceCurated300_JA.xml` に出力してください。'
        TaskB='`424a-InheritanceCurated300_JA.xml` を独立検証する `Tools\Test-Curated300Xml_Wave9.ps1` を作成・実行し、300件厳密一致・簡体字 0・対象外 DLC 語 0・正準名称 100%・System.Xml パース・キー重複 0・合成簡体字注入時の確実な FAIL を検証し、`work\codex-sprint-20261218-wave9\424b-Verification.md` に出力してください。'
    },
    @{
        Id=425; Title='374a 専門ゼノタイプ代謝 -2..0 実 GeneDef 解決版パッチ候補 XML 生成'
        TaskA='RimWorld 1.7 Biotech の実 `GeneDef`（Steam 配下 Data\Biotech\Defs\GeneDefs）および `Mods\` / `work\staging-mods-175036\` の `INH_*` 遺伝子・ゼノタイプ定義を読み取り専用で実解決する `Tools\Build-ExactMetabolismRebalance_Wave9.ps1` を作成・実行し、全ゼノタイプの正確な代謝収支を計算し、専門ゼノタイプを `-2..0` に収める厳密な PatchOperation XML 候補を `work\codex-sprint-20261218-wave9\patches\425a-XenotypeMetabolismPatch_Candidate.xml` と `425a-MetabolismProofReport.md` に出力してください。'
        TaskB='`425a-XenotypeMetabolismPatch_Candidate.xml` を適用シミュレーション検証する `Tools\Test-ExactMetabolismRebalance_Wave9.ps1` を作成・実行し、適用後すべての専門ゼノタイプ代謝が `-2..0` 範囲内に収まり、未解決遺伝子 0 件・Anomaly 参照 0 件であることを証明し、`work\codex-sprint-20261218-wave9\425b-Verification.md` に出力してください。'
    },
    @{
        Id=426; Title='375a/b JA/EN 翻訳欠落キー真の補完 XML 生成＆検出器 v2 完全修復'
        TaskA='Wave 8 の `375a`/`375b` の課題（空 XML・プレースホルダ/簡体字検出漏れ・正常 Def 本文の誤カウント）を完全に修復する `Tools\Audit-JaEnTrueParityV2_Wave9.ps1` を作成・実行し、真の未翻訳/片側欠落 Keyed キーをすべて抽出し、正準名称・プレースホルダ `{0}` 一致・簡体字 0 の即適用可能な補完 XML を `work\codex-sprint-20261218-wave9\patches\426a-TrueMissingJaEnKeys_Candidate.xml` と `426a-JaEnTrueParityReport.md` に出力してください。'
        TaskB='`Tools\Audit-JaEnTrueParityV2_Wave9.ps1` の独立セルフテスト `Tools\Test-JaEnTrueParityV2_Wave9.ps1` を作成・実行し、正常/JA欠落/EN欠落/プレースホルダ不一致/簡体字混入の5ケースすべて 100% 検出（0 偽陰性・0 偽陽性）を証明し、`work\codex-sprint-20261218-wave9\426b-Verification.md` に出力してください。'
    },
    @{
        Id=427; Title='368a/b 対象外 DLC ガード vs 真違反 100% 分離監査器 v2＆安全パッチ生成'
        TaskA='Wave 8 の `368b` 失敗 2 件を完全修正する `Tools\Audit-ExcludedDlcStrictV2_Wave9.ps1` を作成・実行し、対象外 DLC 文字列の「拒否ガードコード」「過去監査ログ」と「製品・About・紹介文の真の違反」を厳密分離し、真の違反のみを除去する完全置換差分を `work\codex-sprint-20261218-wave9\patches\427a-TrueExcludedDlcCleanupPatch.md` に出力してください。'
        TaskB='`Tools\Audit-ExcludedDlcStrictV2_Wave9.ps1` のセルフテスト `Tools\Test-ExcludedDlcStrictV2_Wave9.ps1` を作成・実行し、5/5（全合成ケース）100% PASS を証明して `work\codex-sprint-20261218-wave9\427b-Verification.md` に出力してください。'
    },
    @{
        Id=428; Title='372a/b Scribe 動的/継承キー＆既存アダプター2箇所の対象外 DLC 参照修正案'
        TaskA='Wave 8 の `372a` が指摘した既存アダプター 2 箇所の対象外 DLC 参照の正確な行番号・安全修正差分を作成し、さらに `372b` の 6 失敗を全解消する `Tools\Audit-ScribeAndZeroDlcV2_Wave9.ps1` を作成・実行して、`work\codex-sprint-20261218-wave9\patches\428a-ScribeAndAdapterFixPlan.md` に出力してください。'
        TaskB='`Tools\Audit-ScribeAndZeroDlcV2_Wave9.ps1` のセルフテスト `Tools\Test-ScribeAndZeroDlcV2_Wave9.ps1` を作成・実行し、8/8 全合成判定（リテラル衝突/動的キー衝突/継承衝突/未保護DLC/正常ケース）100% PASS を証明し、`work\codex-sprint-20261218-wave9\428b-Verification.md` に出力してください。'
    },
    @{
        Id=429; Title='373a/b Def 758 vs 688（差分 70）完全内訳証明＆重複 defName 検出器 v2'
        TaskA='Wave 8 の `373b`（重複 defName 見逃し）を完全修正し、`Mods\` と `work\staging-mods-175036\` の Def 758 vs 688（差分 70）を 1 件単位の表で完全特定する `Tools\Audit-DefExactBreakdownV2_Wave9.ps1` を作成・実行し、`work\codex-sprint-20261218-wave9\429a-Def758vs688ExactProof.md` に出力してください。'
        TaskB='`Tools\Audit-DefExactBreakdownV2_Wave9.ps1` のセルフテスト `Tools\Test-DefExactBreakdownV2_Wave9.ps1` を作成・実行し、重複 defName・欠損親 Abstract・参照切れ・正常 XML を 100% 弁別することを証明し、`work\codex-sprint-20261218-wave9\429b-Verification.md` に出力してください。'
    },
    @{
        Id=430; Title='Workshop 公開文書監査器 v2（FAQ 版矛盾・相対リンク・簡体字 3 検出漏れ完全修正）'
        TaskA='Wave 6 の `276b` で検出漏れとなった FAQ 版矛盾・相対リンク切れ・簡体字の 3 点を完全に検出・報告する `Tools\Audit-WorkshopDocsStrictV2_Wave9.ps1` を作成・実行し、現行 `Docs\Release\*` と `Mods\*\About\About.xml` の全数監査結果を `work\codex-sprint-20261218-wave9\430a-WorkshopDocsStrictV2Report.md` に出力してください。'
        TaskB='`Tools\Audit-WorkshopDocsStrictV2_Wave9.ps1` のセルフテスト `Tools\Test-WorkshopDocsStrictV2_Wave9.ps1` を作成・実行し、7/7 全合成テストケース（旧 3 失敗ケース含む）100% PASS を証明し、`work\codex-sprint-20261218-wave9\430b-Verification.md` に出力してください。'
    },
    @{
        Id=431; Title='Steam 1.7.5037 vs 1.7.5041 Assembly-CSharp 精密 API Diff＆リフレクション互換証明'
        TaskA='`369a` で検出された 2 DLL 差分に関し、`Source\*\RimWorld17*.cs` が呼び出す全 RimWorld/Unity API シンボル（型・メソッド・プロパティ・フィールド・リフレクション文字列）を抽出し、現行 Steam 1.7.5041 `Assembly-CSharp.dll` 上で 100% 解決・シグネチャ一致することを検証する `Tools\Audit-ApiReflectionCompat175041_Wave9.ps1` を作成・実行し、`work\codex-sprint-20261218-wave9\431a-ApiCompat175041Proof.md` に出力してください。'
        TaskB='`Tools\Audit-ApiReflectionCompat175041_Wave9.ps1` のセルフテスト `Tools\Test-ApiReflectionCompat175041_Wave9.ps1` を作成・実行し、実在 API と欠損/シグネチャ不一致 API を 100% 弁別することを証明し、`work\codex-sprint-20261218-wave9\431b-Verification.md` に出力してください。'
    },
    @{
        Id=432; Title='全 143 PNG＆96 texPath 方向サフィックス対応精密分類（真の参照切れ vs 正常 _north/_south/_east）'
        TaskA='RimWorld の方向サフィックス規約（`_north`/`_south`/`_east`/`_west`・Graphic_Multi・Graphic_StackCount）を正確に解決する `Tools\Audit-ArtTexPathExact_Wave9.ps1` を作成・実行し、`376a` の不一致候補 83 画像・30 参照を「正常サフィックス一致」「バニラ参照」「真の参照切れ」「真の未使用 PNG」「未完アート（髪型16/還元群8）欠番」の 5 区分に完全分類して `work\codex-sprint-20261218-wave9\432a-ArtTexPathExactClassification.md` に出力してください。'
        TaskB='`Tools\Audit-ArtTexPathExact_Wave9.ps1` のセルフテスト `Tools\Test-ArtTexPathExact_Wave9.ps1` を作成・実行し、5 区分すべての合成テストが 100% 正確に分類されることを証明し、`work\codex-sprint-20261218-wave9\432b-Verification.md` に出力してください。'
    },
    @{
        Id=433; Title='全 26 UI コントローラ（#1〜#29）Scribe/GUI状態復元/0-DLC 統合マトリクス検証'
        TaskA='既存 16 UI コントローラ＋Wave 9 新規 10 UI コントローラ（計 26 本）の全 Scribe キー・Window 寸法・タブ構成・0-DLC 動作・GUI 状態復元項目を横断表にまとめる `Tools\Audit-All26UiControllersMatrix_Wave9.ps1` を作成・実行し、`work\codex-sprint-20261218-wave9\433a-All26UiMatrixReport.md` に出力してください。'
        TaskB='`Tools\Audit-All26UiControllersMatrix_Wave9.ps1` のセルフテスト `Tools\Test-All26UiControllersMatrix_Wave9.ps1` を作成・実行し、26 本全検出・Scribe 衝突 0・合成衝突の確実検出を検証し、`work\codex-sprint-20261218-wave9\433b-Verification.md` に出力してください。'
    },
    @{
        Id=434; Title='Wave 1〜9 全純粋モデル＆実稼働ブリッジ接続マップ自動生成'
        TaskA='`Source\Core`・`Source\World`・`Source\Colony` 全 C# ファイルを解析し、純粋モデルと RimWorld17 稼働ブリッジ間の実参照グラフ・未接続モデル一覧・重複型名チェックを出力する `Tools\Audit-ModelToRuntimeWiringGraph_Wave9.ps1` を作成・実行し、`work\codex-sprint-20261218-wave9\434a-ModelRuntimeWiringGraph.md` に出力してください。'
        TaskB='`Tools\Audit-ModelToRuntimeWiringGraph_Wave9.ps1` のセルフテスト `Tools\Test-ModelToRuntimeWiringGraph_Wave9.ps1` を作成・実行し、partial クラスの誤報なし・接続/未接続分類の正確性を検証し、`work\codex-sprint-20261218-wave9\434b-Verification.md` に出力してください。'
    },
    @{
        Id=435; Title='6 文化・24 都市・8 シナリオ DefInjected（JA/EN）充実候補パック生成'
        TaskA='`Mods\`・`work\staging-mods-175036\` および `work\local-strata-batch*` を読み取り専用で参照し、6 文化・24 都市・8 シナリオの DefInjected 表現を豊かにする JA/EN 対訳候補 XML を `work\codex-sprint-20261218-wave9\curated-xml\435a-DefInjectedEnrichment_JA.xml` および `435a-DefInjectedEnrichment_EN.xml` に生成してください（簡体字 0・正準名 100%・キー完全一致）。'
        TaskB='`435a-DefInjectedEnrichment_JA.xml` と `_EN.xml` を検証する `Tools\Test-DefInjectedEnrichment_Wave9.ps1` を作成・実行し、System.Xml パース・JA/EN キー 100% 一致・簡体字 0・対象外 DLC 語 0・正準名一致を証明し、`work\codex-sprint-20261218-wave9\435b-Verification.md` に出力してください。'
    },
    @{
        Id=436; Title='Steam Workshop v0.4.18 向け 3 Mod About.xml＋日英紹介文＋FAQ 完全クリーン版候補生成'
        TaskA='`Docs\Release\*` と `Mods\*\About\About.xml` を読み取り専用で参照し、対象外 DLC 名 0・簡体字 0・実実装（26 UI・6 文化・8 シナリオ・24 都市・還元群・リラ・1.7.5041 対応）と 100% 一致する最新改訂版候補を `work\codex-sprint-20261218-wave9\patches\436a-CleanReleaseDocs_v0418.md` に生成してください（3 About.xml 全文＋JA/EN Steam BBCode 抜粋＋FAQ 差分）。'
        TaskB='`436a-CleanReleaseDocs_v0418.md` を検証する `Tools\Test-CleanReleaseDocsV0418_Wave9.ps1` を作成・実行し、対象外 DLC 名 0・簡体字 0・正準 10 用語全網羅・リンク整合を証明し、`work\codex-sprint-20261218-wave9\436b-Verification.md` に出力してください。'
    }
)

foreach ($f in $fixPairs) {
    $id = $f.Id
    $tagA = "${id}a"; $tagB = "${id}b"
    $rulesA = Get-CommonRules $tagA; $rulesB = Get-CommonRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Codex Pro Wave 9 Batch $tagA ===

タスク（$($f.Title)）：
$($f.TaskA)

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Codex Pro Wave 9 Batch $tagB ===

タスク（$($f.Title) 独立検証）：
$($f.TaskB)

$rulesB
"@
}

# ==============================================================================
# PILLAR 4 (437..451): 15 Playable RimWorld 1.7 XML Content Expansion Candidate Packs + 15 Validators (30 batches)
# ==============================================================================
$contentPacks = @(
    @{ Id=437; Slug='StarmoundQuests';       Title='星墓文化 専用クエスト・インシデント＆物語 Keyed XML 拡張候補パック（JA/EN）'; Scope='星墓(Starmound)固有の遺跡夜警・星図回収・記憶継承クエスト Def/Keyed 候補（最低 6 クエスト/イベント＋日英完全対訳）' },
    @{ Id=438; Slug='IrontreeQuests';        Title='鉄樹文化 専用クエスト・インシデント＆物語 Keyed XML 拡張候補パック（JA/EN）'; Scope='鉄樹(Irontree)固有の巨樹護衛・苗木移植・森林再生クエスト Def/Keyed 候補（最低 6 クエスト/イベント＋日英完全対訳）' },
    @{ Id=439; Slug='ForgeQuests';           Title='炉文化 専用クエスト・インシデント＆物語 Keyed XML 拡張候補パック（JA/EN）'; Scope='炉(Forge)固有の名工鍛造試練・希少鉱脈防衛・炉心改修クエスト Def/Keyed 候補（最低 6 クエスト/イベント＋日英完全対訳）' },
    @{ Id=440; Slug='WhitecrownQuests';      Title='白冠文化 専用クエスト・インシデント＆物語 Keyed XML 拡張候補パック（JA/EN）'; Scope='白冠(Whitecrown)固有の評議会調停・難民庇護・憲章護送クエスト Def/Keyed 候補（最低 6 クエスト/イベント＋日英完全対訳）' },
    @{ Id=441; Slug='TideringQuests';        Title='潮環文化 専用クエスト・インシデント＆物語 Keyed XML 拡張候補パック（JA/EN）'; Scope='潮環(Tidering)固有の沿岸船団護衛・灯台復旧・交易協定クエスト Def/Keyed 候補（最低 6 クエスト/イベント＋日英完全対訳）' },
    @{ Id=442; Slug='SkymarkQuests';         Title='空標文化 専用クエスト・インシデント＆物語 Keyed XML 拡張候補パック（JA/EN）'; Scope='空標(Skymark)固有の高空観測塔修理・気流調査・軌道信号解読クエスト Def/Keyed 候補（最低 6 クエスト/イベント＋日英完全対訳）' },
    @{ Id=443; Slug='ReductionSwarmUnits';   Title='還元群 8 ユニット PawnKind / Hediff / Weapon Def XML 拡張候補パック'; Scope='`Docs\ArtDirection\ChatGPT_ReductionSwarm_8Units_4Sheets_2x2.md` に準拠した還元群 8 ユニットの PawnKindDef / HediffDef（中枢4フェーズ含む）/ IncidentDef 候補 XML（日英対訳付・Anomaly 0）' },
    @{ Id=444; Slug='ReductionSwarmEvents';  Title='還元群 侵攻キャンペーン・前線警報・解放祝賀 Keyed XML 拡張候補パック（JA/EN）'; Scope='還元群の強襲/包囲/投下ポッド警報・都市防衛戦・解放祝賀レター 30 種以上の日英 Keyed XML 候補' },
    @{ Id=445; Slug='TwentyFourLandmarks';   Title='24 都市 固有ランドマーク＆地域伝承 Def/Keyed XML 拡張候補パック（JA/EN）'; Scope='正準 6 文化×4 都市＝全 24 都市それぞれ固有のランドマーク説明・特産品・歴史伝承の完全対訳 XML 候補（24/24 全網羅）' },
    @{ Id=446; Slug='SphereGazetteEditions'; Title='継承圏報 6 文化論調×季節号外テンプレート Keyed XML 拡張候補パック（JA/EN）'; Scope='6 文化それぞれの新聞論調による外交・戦況・経済・祭典・名工・復興ニュース記事テンプレート 48 件以上の日英 Keyed XML 候補' },
    @{ Id=447; Slug='EightScenarioStories';  Title='8 シナリオ 導入プロローグ・中盤転機・《この星の家》エンディング Keyed XML 候補パック（JA/EN）'; Scope='原本準拠 8 シナリオすべての導入語り（リラ・継ぎ手）・中盤転機レター・勝利エンディング分岐の完全日英 Keyed XML 候補' },
    @{ Id=448; Slug='SixSpecies16HairDefs';  Title='6 種族アニメ髪型 16 種 HairDef XML 候補パック（#10 仕様準拠）'; Scope='`Docs\ArtDirection\ChatGPT_SixSpeciesHairstyles_16Styles_12Sheets_2x2.md` に完全準拠した 16 種 HairDef XML（texPath・styleTags・日英 label 完備）' },
    @{ Id=449; Slug='SixCultureHeirlooms';   Title='6 文化 名工遺物・世代家宝 ThingDef XML 候補パック（JA/EN）'; Scope='各文化 3 種×6 文化＝計 18 種の名工遺物/世代家宝 ThingDef（RimWorld17ThingComp_GenerationalHeirloom 接続前提・バランス検証済・日英完備）' },
    @{ Id=450; Slug='FourSeasonFestivals';   Title='6 文化×4 季節祭典 ThoughtDef / TaleDef / Keyed XML 候補パック（JA/EN）'; Scope='春夏秋冬×6 文化＝24 祭典の開催レター・ムード ThoughtDef・記念 TaleDef の完全日英 XML 候補' },
    @{ Id=451; Slug='FourDlcSynergyPatches'; Title='Royalty / Ideology / Biotech / Odyssey 4-DLC 連携 PatchOperation XML 候補パック'; Scope='4 対象 DLC それぞれ MayRequire 保護付の安全 PatchOperation XML（非帝国公的役職・文化イデオロギー・6種族ゼノタイプ・Odyssey軌道リレー連携、Anomaly 一切禁止）' }
)

foreach ($cp in $contentPacks) {
    $id = $cp.Id
    $tagA = "${id}a"; $tagB = "${id}b"
    $outBase = "work\codex-sprint-20261218-wave9\content-xml\${tagA}-$($cp.Slug)"
    $rulesA = Get-CommonRules $tagA; $rulesB = Get-CommonRules $tagB

    Write-PromptFile $tagA @"
=== Inheritance Sphere Codex Pro Wave 9 Batch $tagA ===

タスク（RimWorld 1.7 プレイアブル XML コンテンツ拡張候補パック生成：$($cp.Title)）：
既存 Mods/ 構造と命名規約（`INH_*`）に完全準拠した、即レビュー・即ステージ組込可能な RimWorld 1.7 XML 候補ファイル群を生成してください（配置先は ``${outBase}_Defs.xml`` / ``${outBase}_Keyed_JA.xml`` / ``${outBase}_Keyed_EN.xml`` および概要 ``${outBase}_Manifest.md``）。
要件：
- 対象範囲：$($cp.Scope)
- すべての XML は System.Xml でパース可能・DTD なし・defName/キー一意・正準 10 用語厳守・簡体字 0・Anomaly 語 0・MayRequire 保護徹底（0-DLC Base でエラー 0）。
- 既存 Mods/ や staging へ直接書き込まず、必ず ``work\codex-sprint-20261218-wave9\content-xml\`` 配下に生成すること。

$rulesA
"@

    Write-PromptFile $tagB @"
=== Inheritance Sphere Codex Pro Wave 9 Batch $tagB ===

タスク（XML コンテンツ拡張候補パック厳密検証：$($cp.Title)）：
Batch $tagA が生成した ``${outBase}_*.xml`` を検証するスクリプト ``Tools\Test-ContentPack${id}_Wave9.ps1`` を作成・実行し、結果を ``work\codex-sprint-20261218-wave9\${tagB}-Verification.md`` に出力してください。
検証項目（全件 PASS を確認）：
- System.Xml（DTD 禁止・XmlResolver null）による全 XML 厳密パース。
- defName 重複 0・既存 Mods/ Def との意図しない衝突 0・JA/EN キー 100% 一致・プレースホルダ `{0}` 一致。
- 簡体字 0・対象外 DLC 語 0・正準名称遵守・必須タグ欠落 0。

$rulesB
"@
}

# ==============================================================================
# PILLAR 5 (452..456): Sequential Tail (10 batches)
# ==============================================================================
$tailSpecs = @(
    @{
        Tag='452a'; Title='Wave 9 全 40 実稼働クラス＆全 15 コンテンツパック一括検証マスターランナー実行'
        Body='Batch 382b〜421b（40 検証スクリプト）および Batch 437b〜451b（15 XML 検証スクリプト）を自動発見・一括実行・集計する `Tools\Run-Wave9AllVerifiers.ps1` を作成・実行し、全 55 検証の PASS/FAIL 内訳を `work\codex-sprint-20261218-wave9\452a-Wave9MasterVerifierSummary.md` に出力してください。'
    },
    @{
        Tag='452b'; Title='Wave 9 マスター検証ランナー異常系セルフテスト'
        Body='`Tools\Run-Wave9AllVerifiers.ps1` が意図的 FAIL スクリプトを 100% 検出して非ゼロ終了することを検証する `Tools\Test-Wave9MasterVerifier.ps1` を作成・実行し、`work\codex-sprint-20261218-wave9\452b-Verification.md` に出力してください。'
    },
    @{
        Tag='453a'; Title='本物の 10 モデル連結・全ティック 500 年耐久＆2,000 ケース異常系ファズテスト実行'
        Body='Wave 8 の `380a` で指摘された不足（2モデルのみ・年次評価のみ）を完全克服し、実際の 10 個の純粋モデル（外交条約・還元群侵攻・リラ緊張・6勢力圏摩擦・インフレ税収・難民避難・ゼノタイプ継承・委任割当・《この星の家》勝利・セーブ移行）を連結して 500 年相当の連続状態更新で NaN/Infinity/発散 0 を確認し、さらに 10 モデルすべてに対して決定論シードで計 2,000 ケースの異常系/境界値/DTD注入/対象外DLCファズ入力を全件安全拒否する `Tests\Batch453\Wave9TenModel500YAnd2000FuzzTests.cs` を作成・ビルド・実行し、`work\codex-sprint-20261218-wave9\453a-TenModel500YAnd2000FuzzReport.md` に出力してください。'
    },
    @{
        Tag='453b'; Title='10 モデル 500 年耐久＆2,000 ファズテスト完全決定論＆性能検証'
        Body='`Tests\Batch453\Wave9TenModel500YAnd2000FuzzTests.cs` を同一シードで 2 回独立実行し、10 モデル全状態の統合 SHA-256 ダイジェスト 100% 一致と実行時間を検証する `Tools\Verify-Wave9TenModelDeterminism.ps1` を作成・実行し、`work\codex-sprint-20261218-wave9\453b-Verification.md` に出力してください。'
    },
    @{
        Tag='454a'; Title='全ソース /warnaserror+ 厳格ビルド検査＆Wave 1〜9 全単体テスト総合集計'
        Body='`Source\Core`・`Source\World`・`Source\Colony` 全ファイル（Wave 9 新規 40 稼働クラス含む）を Steam 1.7.5041 参照＋C# 5＋`/warnaserror+` で厳格ビルド検査し（既存 `Build-1.7.ps1` は改変せず検証用スクリプト `Tools\Verify-StrictWarnAsErrorBuild_Wave9.ps1` から `csc.exe` を直接呼出）、さらに Wave 4〜9 の全単体テスト集計を `work\codex-sprint-20261218-wave9\454a-StrictBuildAndAllWavesTests.md` に出力してください。'
    },
    @{
        Tag='454b'; Title='厳格ビルド検証スクリプト異常系セルフテスト'
        Body='`Tools\Verify-StrictWarnAsErrorBuild_Wave9.ps1` が未使用変数等の警告コードを含む一時 C# ファイルを確実に FAIL（非ゼロ）にすることを検証し、`work\codex-sprint-20261218-wave9\454b-Verification.md` に出力してください。'
    },
    @{
        Tag='455a'; Title='新規 10 UI コントローラ（#20〜#29）ダッシュボード配線設計＆UiPreview 追加データ生成'
        Body='Wave 9 で本実装した `#20`〜`#29` の 10 UI コントローラを `RimWorld17WorldDashboardWindow.cs` / `RimWorld17DelegatedDashboardWindow.cs` / `DefProbeMod.cs` へ安全配線するための最小差分設計書と、`Tools\UiPreview\index.html` へ 10 画面（計 29 画面）を追加するための JSON メタデータ定義を `work\codex-sprint-20261218-wave9\patches\455a-TenUiDashboardWiringAndPreview.md` および `455a-UiPreview20to29.json` に出力してください（既存ファイルは編集禁止）。'
    },
    @{
        Tag='455b'; Title='ダッシュボード配線設計＆UiPreview JSON 構文・型名実在検証'
        Body='`455a-UiPreview20to29.json` の JSON パース、および `455a-TenUiDashboardWiringAndPreview.md` が参照する全 10 コントローラ/Window 型名が Wave 9 の実ソース＆ビルド済み DLL に実在することを検証し、`work\codex-sprint-20261218-wave9\455b-Verification.md` に出力してください。'
    },
    @{
        Tag='456a'; Title='Steam 1.7.5041 対応 公開前 Go/No-Go Wave 9 更新＆即統合アクションパック'
        Body='Wave 9 の全成果物（新規 10 UI・30 稼働クラス・Wave 6 欠落補完 8 件・簡体字ゼロ 300 件 XML・実 GeneDef 代謝パッチ・JA/EN 補完・15 コンテンツ拡張 XML・全 v2 監査器・10 モデル 500 年耐久/2000 ファズ・/warnaserror+ 厳格ビルド）を横断統合し、残課題と Tier 1 向け一括採用チェックリストを `work\codex-sprint-20261218-wave9\456a-WorkshopReleaseGoNoGo_Wave9.md` に出力してください。未確認事項（実機目視・旧セーブ移行・未完アート等）は正直に未確認と明記すること。'
    },
    @{
        Tag='456b'; Title='Tier 2 Wave 9 最終総括レビュー（150 バッチ完了監査）'
        Body='Wave 9 全 150 バッチ（382a〜456a）の完了率・PASS/FAIL・実際に解消した Wave 8 課題・残る Tier 1 判断項目を厳密に独立総括し、`work\codex-sprint-20261218-wave9\456b-Tier2-Wave9FinalReview.md` に出力してください。'
    }
)

foreach ($t in $tailSpecs) {
    $rules = Get-CommonRules $t.Tag
    Write-PromptFile $t.Tag @"
=== Inheritance Sphere Codex Pro Wave 9 Batch $($t.Tag) ===

タスク（$($t.Title)）：
$($t.Body)

$rules
"@
}

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt').Count
Write-Host "WAVE9_PROMPTS_READY count=$count dir=$SprintDir"
