[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch-20261214",
    [string]$StagedRoot = "C:\Inheritance\work\staging-mods-175036"
)

$ErrorActionPreference = "Stop"
$utf8 = New-Object System.Text.UTF8Encoding($false)
$packetsDir = Join-Path $BatchDir "packets"
$outputsDir = Join-Path $BatchDir "outputs"
New-Item -ItemType Directory -Force -Path $BatchDir, $packetsDir, $outputsDir | Out-Null

$jobs = New-Object System.Collections.Generic.List[object]

function Add-Job([string]$id, [string]$category, [string]$mode, [string]$task, [string]$refText, [int]$maxTokens = 2048) {
    $pktPath = Join-Path $packetsDir ($id + ".txt")
    [IO.File]::WriteAllText($pktPath, $refText, $utf8)
    $jobs.Add([pscustomobject]@{
        Id          = $id
        Category    = $category
        Mode        = $mode
        MaxTokens   = $maxTokens
        Task        = $task
        PacketPath  = $pktPath
        OutputPath  = (Join-Path $outputsDir ($id + ".md"))
    })
}

$coreDefs = Join-Path $StagedRoot "Inheritance.Core\Defs\Inheritance_17"
$worldDefs = Join-Path $StagedRoot "Inheritance.World\Defs\Inheritance_17"

# --- Group 1: Japanese DefInjected translation drafts (T01..T12) ---
$xenoXml = Get-Content (Join-Path $coreDefs "Xenotypes_16.xml") -Raw -Encoding UTF8
Add-Job "T01_JA_Xenotypes_And_Appearance" "translate" "translate" `
    "以下のXenotypes_16.xmlに含まれる全16件のXenotypeDefについて、RimWorld 1.7日本語DefInjected XML（<LanguageData>形式）の草案を作成してください。正準表記：星墓の民・鉄樹の民・炉の民・白冠の民・潮環の民・空標の民。各defName.labelとdefName.descriptionを自然で世界観に合う日本語にし、未確認タグは作らないでください。" `
    $xenoXml 2500

$scenXml = Get-Content (Join-Path $coreDefs "CultureScenarios.xml") -Raw -Encoding UTF8
Add-Job "T02_JA_Scenarios_8Routes" "translate" "translate" `
    "以下のCultureScenarios.xmlの全8開始シナリオについて、RimWorld 1.7日本語DefInjected XML草案を作成してください。原本の8ルート名（星墓：最後の記録守／鉄樹：新しい根／炉：船を降りた氏族／白冠：旗のない領地／潮環：干上がった水路／空標：途絶えた観測網／混成：四つの火、ひとつの家／混成：六つの手で築く家）に準拠し、各defName.label・description・scenario.name・scenario.summary・scenario.descriptionを出力してください。" `
    $scenXml 2500

$cultures = @(
    @{ Id="T03"; Key="Starmound";  Ja="星墓の継承者"; Style="石造・記憶庫・金継ぎ・重装" },
    @{ Id="T04"; Key="Irontree";   Ja="鉄樹の民";     Style="生体木・共生菌・種子・医療" },
    @{ Id="T05"; Key="Forge";      Ja="炉の氏族";     Style="工業金属・鍛造・高温・重工" },
    @{ Id="T06"; Key="Whitecrown"; Ja="白冠の獣侯";   Style="白装甲・寒冷・護衛・街道" },
    @{ Id="T07"; Key="Tidering";   Ja="潮環の民";     Style="白陶・青緑釉薬・銅管・浄水配水" },
    @{ Id="T08"; Key="Skymark";    Ja="空標の民";     Style="淡金属・藍色外装・観測塔・通信測量" }
)
foreach ($c in $cultures) {
    $archTxt = Get-Content (Join-Path $coreDefs ("Architecture_" + $c.Key + ".xml")) -Raw -Encoding UTF8
    $arsTxt  = Get-Content (Join-Path $coreDefs ("Arsenal_" + $c.Key + ".xml")) -Raw -Encoding UTF8
    $ref = "=== Architecture ===`n$archTxt`n=== Arsenal ===`n$arsTxt"
    if ($ref.Length -gt 14000) { $ref = $ref.Substring(0, 14000) }
    Add-Job ($c.Id + "_JA_Things_" + $c.Key) "translate" "translate" `
        "以下の$($c.Ja)（特徴：$($c.Style)）の全10品（建築4・武器2・衣服2・交易品2）について、RimWorld 1.7日本語DefInjected XML（ThingDef用<LanguageData>）草案を作成してください。各defName.labelとdefName.descriptionを簡潔で格好良い日本語にしてください。" `
        $ref 2500
}

$titlesXml = Get-Content (Join-Path $coreDefs "CultureTitles.xml") -Raw -Encoding UTF8
Add-Job "T09_JA_RoyalTitles_18" "translate" "translate" `
    "以下のCultureTitles.xmlの全18爵位について、原本第11節の文化別役職名（星墓：記録守・碑庭評議員／鉄樹：種子庫の保管者・根海の調停者／炉：工房監督・炉路の調整役／白冠：旗手・領境守護侯／潮環：配水監督・水務評議員／空標：観測員・遠標調整官）を参考に、RimWorld 1.7日本語DefInjected XML草案を作成してください。" `
    $titlesXml 2500

$facXml = Get-Content (Join-Path $worldDefs "FactionsAndIncidents.xml") -Raw -Encoding UTF8
$woXml  = Get-Content (Join-Path $worldDefs "WorldObjectsAndSites.xml") -Raw -Encoding UTF8
$facRef = "=== Factions (excerpt) ===`n" + ($facXml.Substring(0, [Math]::Min(6500, $facXml.Length))) + "`n=== WorldObjects (excerpt) ===`n" + ($woXml.Substring(0, [Math]::Min(6500, $woXml.Length)))
Add-Job "T10_JA_Factions_And_Cities" "translate" "translate" `
    "以下の6国家（碑原評議会・根海共同体・炉路氏族連盟・白冠諸侯盟約・潮衡水務連邦・遠標観測同盟）・還元群・24都市・拠点について、RimWorld 1.7日本語DefInjected XML草案（FactionDef / WorldObjectDef / SitePartDef別）を作成してください。" `
    $facRef 2500

$resXml = Get-Content (Join-Path $coreDefs "CultureResearch.xml") -Raw -Encoding UTF8
Add-Job "T11_JA_Research_18" "translate" "translate" `
    "以下のCultureResearch.xmlの全18研究プロジェクト（基礎6・文化工芸6・合作技術6）について、RimWorld 1.7日本語DefInjected XML草案（ResearchProjectDef用<LanguageData>）を作成してください。" `
    $resXml 2500

$ideoXml = Get-Content (Join-Path $coreDefs "CultureIdeology.xml") -Raw -Encoding UTF8
$qstXml  = Get-Content (Join-Path $worldDefs "CulturalQuests.xml") -Raw -Encoding UTF8
Add-Job "T12_JA_Ideology_And_Quests" "translate" "translate" `
    "以下のCultureIdeology.xml（ミーム・戒律）およびCulturalQuests.xml（クエスト）について、RimWorld 1.7日本語DefInjected XML草案を作成してください。" `
    ("`n=== Ideology ===`n" + $ideoXml.Substring(0, [Math]::Min(7000, $ideoXml.Length)) + "`n=== Quests ===`n" + $qstXml.Substring(0, [Math]::Min(5500, $qstXml.Length))) 2500

# --- Group 2: Remaining 276 Genes mechanical effects + tradeoffs + exclusionTags drafts (G01..G12) ---
[xml]$gdoc = Get-Content (Join-Path $coreDefs "Genes_300.xml") -Raw -Encoding UTF8
$emptyGenes = @($gdoc.Defs.GeneDef | Where-Object { $null -eq $_.statOffsets -and $null -eq $_.statFactors -and $null -eq $_.capMods })
$chunkSize = [Math]::Ceiling($emptyGenes.Count / 12.0)
$validStatsNote = "使用可能なバニラStatDef例: ArmorRating_Sharp, ArmorRating_Blunt, ArmorRating_Heat, ComfyTemperatureMin, ComfyTemperatureMax, CarryingCapacity, MiningSpeed, MiningYield, ConstructionSpeed, ImmunityGainSpeed, InjuryHealingFactor, MedicalTendQuality, MedicalTendSpeed, PlantHarvestYield, PlantWorkSpeed, GeneralLaborSpeed, SmeltingSpeed, WorkSpeedGlobal, MeleeHitChance, MeleeDodgeChance, HuntingStealth, SocialImpact, TradePriceImprovement, CookSpeed, NegotiationAbility, AnimalGatherYield, ResearchSpeed, PsychicSensitivity, ShootingAccuracyPawn, GlobalLearningFactor, MoveSpeed, ToxicEnvironmentResistance, RestFallRateFactor, PainShockThreshold"

for ($b = 0; $b -lt 12; $b++) {
    $slice = @($emptyGenes | Select-Object -Skip ($b * $chunkSize) -First $chunkSize)
    if ($slice.Count -eq 0) { continue }
    $lines = foreach ($g in $slice) {
        "$($g.defName) | cat=$($g.displayCategory) | cpx=$($g.biostatCpx) met=$($g.biostatMet) | label=$($g.label) | desc=$($g.description)"
    }
    $bid = "G" + ($b + 1).ToString("00") + "_GeneEffects_Batch" + ($b + 1).ToString("00")
    Add-Job $bid "gene-design" "content" `
        "原本第10節「代償を伴う強力な専門化」に従い、下記$($slice.Count)個のGeneDefすべてに対して、RimWorld 1.7 Biotechで有効な効果と弱点・排他タグのJSON設計草案を作成してください。出力はJSON配列のみ。各要素keys: defName, labelJa, descriptionJa, biostatMet(-3..+3), statOffsets(オブジェクト), statFactors(オブジェクト), exclusionTags(配列), tradeoffNote(日本語1文)。Base→Improved→Advanced/Specializedの段階差をつけ、万能化を防いでください。$validStatsNote" `
        ($lines -join "`n") 3500
}

# --- Group 3: 24 Cultural Buildings real mechanical comps/stats XML templates (B01..B06) ---
$bSpecs = @(
    @{ Id="B01"; Key="Starmound";  Ja="星墓"; Roles="重力錨ランプ=照明(CompGlower+電力), 記録庫=研究速度ボーナス(CompFacility)+美観, 積層修理台=工作/修理作業台, 要塞隔壁/防衛設備=高耐久遮蔽" },
    @{ Id="B02"; Key="Irontree";   Ja="鉄樹"; Roles="共生菌照明/苗床/医療施設/種子庫など用途に応じてCompGlower・医療設備CompFacility・栽培/保存機能・美観を付与" },
    @{ Id="B03"; Key="Forge";      Ja="炉";   Roles="工業炉/工作台/蓄熱・発電設備/資材保管など用途に応じてCompPowerTrader・CompHeatPusher・CompFacility・作業効率ボーナスを付与" },
    @{ Id="B04"; Key="Whitecrown"; Ja="白冠"; Roles="監視篝火/防壁/護衛詰所/街道標など用途に応じてCompGlower・防衛遮蔽・体温保護・美観/団結ボーナスを付与" },
    @{ Id="B05"; Key="Tidering";   Ja="潮環"; Roles="浄水槽/配水塔/共同浴場/水門など用途に応じて清潔度/医療・娯楽(Joy)・温度調整・作業効率ボーナスを付与" },
    @{ Id="B06"; Key="Skymark";    Ja="空標"; Roles="気象観測所/無線中継塔/地図製作室/測地標など用途に応じて通信(Building_CommsConsole類似または研究CompFacility)・電力・美観を付与" }
)
foreach ($bs in $bSpecs) {
    $archTxt = Get-Content (Join-Path $coreDefs ("Architecture_" + $bs.Key + ".xml")) -Raw -Encoding UTF8
    Add-Job ($bs.Id + "_BuildingMechanics_" + $bs.Key) "xml-mechanics" "xml" `
        "以下の$($bs.Ja)の建築4種について、見た目の構造物から『実際にゲームで役立つ機能的建築』へアップグレードするためのRimWorld 1.7 XML追記案（comps / statBases / building / fillPercent / pathCost等）を作成してください。方針：$($bs.Roles)。未確認C#クラスは捏造せず、バニラ標準のCompProperties_Power, CompProperties_Glower, CompProperties_HeatPusher, CompProperties_Facility, CompProperties_AffectedByFacilities等のみ使用してください。" `
        $archTxt 2500
}

# --- Group 4: 6 Cooperative Exchange Tech Items/Buildings XML + EN/JA drafts (E01..E03) ---
Add-Job "E01_Exchange_Barricade_And_Emplacement" "xml-exchange" "xml" `
    "原本第15節および研究定義 INH_ExchangeResearch_repair_barricade（星墓×鉄樹：自己修復防壁）と INH_ExchangeResearch_firing_emplacement（炉×空標：観測連動射撃陣地）について、対応するRimWorld 1.7 ThingDef + RecipeDef + 日英Keyed翻訳のXML雛形草案を作成してください。既存文化の上位互換ではなく用途特化＋維持/コスト代償をつけてください。" `
    $resXml 2500

Add-Job "E02_Exchange_FortressDoor_And_CultivationTank" "xml-exchange" "xml" `
    "研究定義 INH_ExchangeResearch_heavy_forged_fortress_door（星墓×炉：重鍛要塞門）と INH_ExchangeResearch_purifying_cultivation_tank（鉄樹×潮環：浄化栽培槽）について、対応するRimWorld 1.7 ThingDef + 日英Keyed翻訳のXML雛形草案を作成してください。バニラ標準のBuilding_Door・PlantGrower/CompProperties_Power等のみを使用してください。" `
    $resXml 2500

Add-Job "E03_Exchange_CoastalScoutGear_And_PatrolTower" "xml-exchange" "xml" `
    "研究定義 INH_ExchangeResearch_coastal_scout_gear（白冠×潮環：沿岸斥候装具）と INH_ExchangeResearch_observation_patrol_tower（白冠×空標：観測哨戒塔）について、対応するRimWorld 1.7 ThingDef + RecipeDef + 日英Keyed翻訳のXML雛形草案を作成してください。" `
    $resXml 2500

# --- Group 5: Storyteller Lira, 8 Original Scenarios, "Home on This World" Victory Arc (S01..S03) ---
Add-Job "S01_Storyteller_Lira_Draft" "storyteller" "xml" `
    "原本第6節『独自ストーリーテラー《リラ・継ぎ手》』のRimWorld 1.7 StorytellerDef XML雛形草案（バニラCassandraベース継承、定住・発展・復旧重視のペース配分）と、原本の固有事件6種（境界市の日／一つの遺跡、二つの権利／新しい根を求めて／古い旗の保護状／継承の相談／二つ目の灯）の日英タイトル・本文レター文案を作成してください。" `
    "Storyteller: リラ・継ぎ手 (INH_Storyteller_Lira). Focus: 開拓→発展→危機→回復の長期定住物語。対象DLC: Royalty/Ideology/Biotech/Odyssey (Anomaly除外)。" 3000

Add-Job "S02_Scenarios_OriginalSpec_Draft" "scenarios" "xml" `
    "原本第4節の8開始ルート仕様（星墓4名・鉄樹5名・炉4名・白冠5名・潮環4名・空標4名・四種族混成各2名=8名・六種族混成各1名=6名＋各開始課題用物資/設備）に完全準拠したRimWorld 1.7 ScenarioDef XML草案（Biotech xenotypeCounts対応のScenPart_ConfigPage_ConfigureStartingPawns_Xenotypes使用）を作成してください。" `
    $scenXml 3500

Add-Job "S03_HomeOnThisWorld_Milestones_Draft" "victory-lore" "content" `
    "原本第5節『全ルート共通の目標：この星の家』の5段階（1.定住 → 2.自立 → 3.分担 → 4.継承 → 5.定住圏の確立）および任意到達イベント《この星の家》の共同体憲章テキストについて、日英のレタータイトル・本文・達成条件サマリをJSON形式で作成してください。" `
    "目標：星からの脱出ではなく、この星に次世代まで続く故郷を築く。単一大都市でも多拠点連合でも到達可能。" 2500

# --- Group 6: Reduction Swarm 7 Original Units + Great Reduction Bed Design & Art Prompts (R01..R02) ---
Add-Job "R01_Swarm_7Units_Design_And_ArtPrompts" "swarm-design" "content" `
    "原本第8節『新しい共通敵《還元群》』の6移動個体（滑走体・摂取体・膜盾体・圧射体・凝殻体・運搬体/導圧体）について、1) 各個体のRimWorld 1.7戦闘ステータス比較表（HP・移動速度・攻撃・装甲・combatPower・弱点・対処法）、2) 乳白色と青灰色の薄膜・液嚢・鉱物積層殻で統一したWeb ChatGPT 2x2スプライトシート生成用英語プロンプト案を作成してください。" `
    "還元群：不要資源を土壌と大気へ戻す環境還元生物。Anomaly超常現象は使わない。薄膜、液嚢、鉱物の積層殻、乳白色と青灰色。" 3000

Add-Job "R02_Swarm_GreatReductionBed_XML" "swarm-xml" "xml" `
    "原本第8節の固定拠点《大還元床》および前線構造《湿潤膜床》《給水器官》について、RimWorld 1.7 ThingDef + IncidentDef（白化の予兆→膜床形成→本隊侵攻）のXML雛形草案と日英レター文案を作成してください。" `
    "大還元床：外部の採取・給水器官を破壊して攻略する長期侵攻拠点。排除すると地域の侵攻圧が下がり復興へ進める。" 2500

# --- Group 7: NPC City District Visit Maps (Market / Civic) Layout & Dialogue (M01..M02) ---
Add-Job "M01_CityDistrict_MapLayouts_6Cultures" "district-maps" "content" `
    "原本第3・15節『NPC都市への地区マップ訪問（市場地区・行政区）』について、6文化（星墓・鉄樹・炉・白冠・潮環・空標）それぞれの市場地区・行政区小規模マップ（例: 60x60〜80x80）の建築配置テンプレート・特徴オブジェクト・商人/使節/警備配置・入場条件と料金表を構造化Markdownで設計してください。" `
    "6文化：星墓(碑原評議会・石造記憶庫)、鉄樹(根海共同体・母樹と種子市場)、炉(炉路氏族連盟・鍛冶と工廠市場)、白冠(白冠諸侯盟約・城壁街道市場)、潮環(潮衡水務連邦・階段貯水庭と白陶市場)、空標(遠標観測同盟・観測塔と地図交換所)。" 3000

Add-Job "M02_CityDistrict_Dialogues_EN_JA" "district-dialogue" "content" `
    "NPC都市の市場地区・行政区を訪問した際の日英ダイアログ＆通知レター文案（6文化それぞれの歓迎挨拶・交易開始・条約交渉・占領中都市の対応・滞在中の開戦/退去警告・帰還精算サマリ）をKeyed XML形式で作成してください。" `
    "6文化の口調の違いを出しつつ、簡潔で読みやすいRimWorld UI向けテキストにすること。プレースホルダ {0}=都市名, {1}=国家名。" 3000

$queueObj = [pscustomobject]@{
    BatchId       = "local-strata-batch-20261214"
    CreatedAtUtc  = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    Tier          = "Tier3_UnverifiedDraftsOnly"
    TotalJobs     = $jobs.Count
    Jobs          = $jobs
}

$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output "BATCH_QUEUE_BUILT total=$($jobs.Count) path=$queuePath"
