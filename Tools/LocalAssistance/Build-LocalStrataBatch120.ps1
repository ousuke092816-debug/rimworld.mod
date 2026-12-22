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

function Clip-Text([string]$s, [int]$maxChars = 5500) {
    if ($null -eq $s) { return "" }
    if ($s.Length -le $maxChars) { return $s }
    return $s.Substring(0, $maxChars) + "`n...[trimmed]"
}

function Add-Job([string]$id, [string]$category, [string]$mode, [string]$task, [string]$refText, [int]$maxTokens = 1800) {
    $pktPath = Join-Path $packetsDir ($id + ".txt")
    [IO.File]::WriteAllText($pktPath, (Clip-Text $refText 6000), $utf8)
    $jobs.Add([pscustomobject]@{
        Id         = $id
        Category   = $category
        Mode       = $mode
        MaxTokens  = $maxTokens
        Task       = $task
        PacketPath = $pktPath
        OutputPath = (Join-Path $outputsDir ($id + ".md"))
    })
}

$coreDefs = Join-Path $StagedRoot "Inheritance.Core\Defs\Inheritance_17"
$worldDefs = Join-Path $StagedRoot "Inheritance.World\Defs\Inheritance_17"

# ==============================================================================
# 1. Japanese DefInjected Translation Drafts (T01..T18 = 18 jobs)
# ==============================================================================
[xml]$xdoc = Get-Content (Join-Path $coreDefs "Xenotypes_16.xml") -Raw -Encoding UTF8
$xSummary = ($xdoc.Defs.XenotypeDef | ForEach-Object { "$($_.defName) | $($_.label) | $($_.description)" }) -join "`n"
Add-Job "T01_JA_Xenotypes_And_Appearance" "translate" "translate" `
    "以下の全16 XenotypeDef について RimWorld 1.7 日本語 DefInjected XML（<LanguageData>形式、各 defName.label と defName.description）草案を作成してください。正準名：星墓の民・鉄樹の民・炉の民・白冠の民・潮環の民・空標の民。" `
    $xSummary 1600

[xml]$sdoc = Get-Content (Join-Path $coreDefs "CultureScenarios.xml") -Raw -Encoding UTF8
$sSummary = ($sdoc.Defs.ScenarioDef | ForEach-Object { "$($_.defName) | $($_.label) | $($_.description)" }) -join "`n"
Add-Job "T02_JA_Scenarios_8Routes" "translate" "translate" `
    "以下の全8開始シナリオについて RimWorld 1.7 日本語 DefInjected XML 草案を作成してください。原本8ルート名（星墓：最後の記録守／鉄樹：新しい根／炉：船を降りた氏族／白冠：旗のない領地／潮環：干上がった水路／空標：途絶えた観測網／混成：四つの火、ひとつの家／混成：六つの手で築く家）に準拠すること。" `
    $sSummary 1800

$cultures = @(
    @{ TId="T03"; BId="B01"; WId="B07"; AId="B13"; MId="M01"; Key="Starmound";  Ja="星墓の継承者"; Nation="碑原評議会"; Capital="第一碑庭"; Style="石造・記憶庫・金継ぎ・重装・巨体" },
    @{ TId="T04"; BId="B02"; WId="B08"; AId="B14"; MId="M02"; Key="Irontree";   Ja="鉄樹の民";     Nation="根海共同体"; Capital="万根の庭"; Style="生体木・共生菌・種子・医療・森林" },
    @{ TId="T05"; BId="B03"; WId="B09"; AId="B15"; MId="M03"; Key="Forge";      Ja="炉の氏族";     Nation="炉路氏族連盟"; Capital="千炉環"; Style="工業金属・鍛造・高温・重工・輸送" },
    @{ TId="T06"; BId="B04"; WId="B10"; AId="B16"; MId="M04"; Key="Whitecrown"; Ja="白冠の獣侯";   Nation="白冠諸侯盟約"; Capital="白冠の座"; Style="白装甲・寒冷・護衛・街道・角と毛皮" },
    @{ TId="T07"; BId="B05"; WId="B11"; AId="B17"; MId="M05"; Key="Tidering";   Ja="潮環の民";     Nation="潮衡水務連邦"; Capital="分水の都"; Style="白陶・青緑釉薬・銅管・浄水配水・沿岸" },
    @{ TId="T08"; BId="B06"; WId="B12"; AId="B18"; MId="M06"; Key="Skymark";    Ja="空標の民";     Nation="遠標観測同盟"; Capital="灯群台"; Style="淡金属・藍色外装・観測塔・通信測量・高地" }
)

foreach ($c in $cultures) {
    [xml]$ad = Get-Content (Join-Path $coreDefs ("Architecture_" + $c.Key + ".xml")) -Raw -Encoding UTF8
    [xml]$wd = Get-Content (Join-Path $coreDefs ("Arsenal_" + $c.Key + ".xml")) -Raw -Encoding UTF8
    $tLines = @($ad.Defs.ThingDef + $wd.Defs.ThingDef | ForEach-Object { "$($_.defName) | $($_.label) | $($_.description)" }) -join "`n"
    Add-Job ($c.TId + "_JA_Things_" + $c.Key) "translate" "translate" `
        "$($c.Ja)（$($c.Style)）の全10品（建築4・武器2・衣服2・交易品2）の RimWorld 1.7 日本語 DefInjected XML 草案を作成してください。" `
        $tLines 1600
}

[xml]$tdoc = Get-Content (Join-Path $coreDefs "CultureTitles.xml") -Raw -Encoding UTF8
$tSummary = ($tdoc.Defs.RoyalTitleDef | ForEach-Object { "$($_.defName) | $($_.label) | tags=$(@($_.tags.li) -join ',')" }) -join "`n"
Add-Job "T09_JA_RoyalTitles_18" "translate" "translate" `
    "全18爵位の RimWorld 1.7 日本語 DefInjected XML 草案を作成してください（星墓：記録守・碑庭評議員／鉄樹：種子庫の保管者・根海の調停者／炉：工房監督・炉路の調整役／白冠：旗手・領境守護侯／潮環：配水監督・水務評議員／空標：観測員・遠標調整官に準拠）。" `
    $tSummary 1600

[xml]$fdoc = Get-Content (Join-Path $worldDefs "FactionsAndIncidents.xml") -Raw -Encoding UTF8
$fSummary = (@($fdoc.Defs.FactionDef | ForEach-Object { "Faction: $($_.defName) | $($_.label)" }) + @($fdoc.Defs.IncidentDef | ForEach-Object { "Incident: $($_.defName) | $($_.label)" })) -join "`n"
Add-Job "T10_JA_Factions_And_Incidents" "translate" "translate" `
    "6国家・還元群・8文化インシデントの RimWorld 1.7 日本語 DefInjected XML 草案を作成してください。" `
    $fSummary 1600

[xml]$wodoc = Get-Content (Join-Path $worldDefs "WorldObjectsAndSites.xml") -Raw -Encoding UTF8
$woSummary = (@($wodoc.Defs.WorldObjectDef | Where-Object { $_.defName } | ForEach-Object { "WO: $($_.defName) | $($_.label)" }) + @($wodoc.Defs.SitePartDef | ForEach-Object { "Site: $($_.defName) | $($_.label)" })) -join "`n"
Add-Job "T11_JA_WorldObjects_And_Sites" "translate" "translate" `
    "24文化都市＋4委任拠点＋4地区サイトの RimWorld 1.7 日本語 DefInjected XML 草案を作成してください。" `
    $woSummary 1800

[xml]$rdoc = Get-Content (Join-Path $coreDefs "CultureResearch.xml") -Raw -Encoding UTF8
$rSummary = ($rdoc.Defs.ResearchProjectDef | ForEach-Object { "$($_.defName) | $($_.label) | $($_.description)" }) -join "`n"
Add-Job "T12_JA_Research_18" "translate" "translate" `
    "全18研究プロジェクト（基礎6・文化工芸6・合作技術6）の RimWorld 1.7 日本語 DefInjected XML 草案を作成してください。" `
    $rSummary 1600

[xml]$recdoc = Get-Content (Join-Path $coreDefs "CultureRecipes.xml") -Raw -Encoding UTF8
$allRec = @($recdoc.Defs.RecipeDef | ForEach-Object { "$($_.defName) | $($_.label) | job=$($_.jobString)" })
Add-Job "T13_JA_Recipes_Part1" "translate" "translate" `
    "前半18レシピの RimWorld 1.7 日本語 DefInjected XML 草案（label / jobString / description）を作成してください。" `
    (($allRec | Select-Object -First 18) -join "`n") 1600
Add-Job "T14_JA_Recipes_Part2" "translate" "translate" `
    "後半18レシピの RimWorld 1.7 日本語 DefInjected XML 草案（label / jobString / description）を作成してください。" `
    (($allRec | Select-Object -Skip 18) -join "`n") 1600

[xml]$idoc = Get-Content (Join-Path $coreDefs "CultureIdeology.xml") -Raw -Encoding UTF8
$iSummary = (@($idoc.Defs.MemeDef | ForEach-Object { "Meme: $($_.defName) | $($_.label) | $($_.description)" }) + @($idoc.Defs.PreceptDef | ForEach-Object { "Precept: $($_.defName) | $($_.label)" })) -join "`n"
Add-Job "T15_JA_Ideology_Memes_Precepts" "translate" "translate" `
    "文化ミーム・戒律の RimWorld 1.7 日本語 DefInjected XML 草案を作成してください。" `
    $iSummary 1600

[xml]$qdoc = Get-Content (Join-Path $worldDefs "CulturalQuests.xml") -Raw -Encoding UTF8
$qSummary = ($qdoc.Defs.QuestScriptDef | ForEach-Object { "$($_.defName)" }) -join "`n"
Add-Job "T16_JA_Quests_12" "translate" "translate" `
    "12文化クエスト（QuestScriptDef）の日本語クエスト名・依頼文・成功/失敗レター Keyed XML 草案を作成してください。" `
    $qSummary 1600

[xml]$hdoc = Get-Content (Join-Path $coreDefs "CultureHediffs.xml") -Raw -Encoding UTF8
$hSummary = ($hdoc.Defs.HediffDef | ForEach-Object { "$($_.defName) | $($_.label) | $($_.description)" }) -join "`n"
Add-Job "T17_JA_Hediffs_Polish" "translate" "translate" `
    "18個の文化HediffDefについて、より自然で世界観に沿った日本語 label・description の改善案（DefInjected XML）を作成してください。" `
    $hSummary 1600

[xml]$thdoc = Get-Content (Join-Path $coreDefs "CultureThoughts.xml") -Raw -Encoding UTF8
$thSummary = ($thdoc.Defs.ThoughtDef | ForEach-Object { "$($_.defName) | stages=$(@($_.stages.li | ForEach-Object { $_.label }) -join ', ')" }) -join "`n"
Add-Job "T18_JA_Thoughts_Polish" "translate" "translate" `
    "30個の文化ThoughtDefについて、自然で感情が伝わる日本語 label・description の改善案（DefInjected XML）を作成してください。" `
    $thSummary 1800

# ==============================================================================
# 2. Remaining 276 Genes mechanical effects + tradeoffs + exclusionTags (G01..G18 = 18 jobs)
# ==============================================================================
[xml]$gdoc = Get-Content (Join-Path $coreDefs "Genes_300.xml") -Raw -Encoding UTF8
$emptyGenes = @($gdoc.Defs.GeneDef | Where-Object { $null -eq $_.statOffsets -and $null -eq $_.statFactors -and $null -eq $_.capMods })
$gChunk = [Math]::Ceiling($emptyGenes.Count / 18.0)
$validStatsNote = "有効StatDef例: ArmorRating_Sharp, ArmorRating_Blunt, ArmorRating_Heat, ComfyTemperatureMin, ComfyTemperatureMax, CarryingCapacity, MiningSpeed, MiningYield, ConstructionSpeed, ImmunityGainSpeed, InjuryHealingFactor, MedicalTendQuality, PlantHarvestYield, PlantWorkSpeed, GeneralLaborSpeed, SmeltingSpeed, WorkSpeedGlobal, MeleeHitChance, MeleeDodgeChance, HuntingStealth, SocialImpact, TradePriceImprovement, CookSpeed, NegotiationAbility, AnimalGatherYield, ResearchSpeed, PsychicSensitivity, ShootingAccuracyPawn, GlobalLearningFactor, MoveSpeed, ToxicEnvironmentResistance, RestFallRateFactor, PainShockThreshold"

for ($b = 0; $b -lt 18; $b++) {
    $slice = @($emptyGenes | Select-Object -Skip ($b * $gChunk) -First $gChunk)
    if ($slice.Count -eq 0) { continue }
    $lines = foreach ($g in $slice) {
        "$($g.defName) | cat=$($g.displayCategory) | cpx=$($g.biostatCpx) met=$($g.biostatMet) | $($g.label)"
    }
    $bid = "G" + ($b + 1).ToString("00") + "_GeneEffects_Batch" + ($b + 1).ToString("00")
    Add-Job $bid "gene-design" "content" `
        "原本第10節『代償を伴う強力な専門化』に従い、下記$($slice.Count)個のGeneDefすべてに対してRimWorld 1.7 Biotech実効果・弱点・排他タグのJSON配列を作成してください。各要素keys: defName, labelJa, descriptionJa, biostatMet(-3..+3), statOffsets, statFactors, exclusionTags, tradeoffJa。$validStatsNote" `
        ($lines -join "`n") 2400
}

# ==============================================================================
# 3. 24 Buildings + 12 Weapons + 12 Apparel/Goods detailed mechanics (B01..B18 = 18 jobs)
# ==============================================================================
foreach ($c in $cultures) {
    $archTxt = Get-Content (Join-Path $coreDefs ("Architecture_" + $c.Key + ".xml")) -Raw -Encoding UTF8
    $arsTxt  = Get-Content (Join-Path $coreDefs ("Arsenal_" + $c.Key + ".xml")) -Raw -Encoding UTF8
    [xml]$arsDoc = $arsTxt
    $weps = ($arsDoc.Defs.ThingDef | Where-Object { $_.defName -like '*Wep*' } | ForEach-Object { $_.OuterXml }) -join "`n"
    $apps = ($arsDoc.Defs.ThingDef | Where-Object { $_.defName -notlike '*Wep*' } | ForEach-Object { $_.OuterXml }) -join "`n"

    Add-Job ($c.BId + "_BuildingMechanics_" + $c.Key) "xml-mechanics" "xml" `
        "$($c.Ja)（$($c.Style)）の建築4種に、用途別の実機能（バニラ標準CompProperties_Glower/Power/HeatPusher/Facility/Joy等）とバランスの取れたstatBases/costListを付与するRimWorld 1.7 XML追記案を作成してください。" `
        $archTxt 2000

    Add-Job ($c.WId + "_WeaponBalance_" + $c.Key) "balance-weapons" "xml" `
        "$($c.Ja)の武器2種について、原本第2・3節の戦法特徴（長所と弱点）を活かした具体的なダメージ・射程・クールダウン・装甲貫通・ツール/射撃定義のRimWorld 1.7 XMLチューニング案と他5文化との差別化メモを作成してください。" `
        $weps 1800

    Add-Job ($c.AId + "_ApparelAndGoods_" + $c.Key) "balance-apparel" "xml" `
        "$($c.Ja)の衣服2種・交易品2種について、気候耐性・装甲・作業補正（equippedStatOffsets）・価格・重さ・交易需要のRimWorld 1.7 XMLチューニング案を作成してください。" `
        $apps 1800
}

# ==============================================================================
# 4. 6 Cooperative Exchange Tech Items/Buildings XML + EN/JA (E01..E06 = 6 jobs)
# ==============================================================================
$exchanges = @(
    @{ Id="E01"; Res="INH_ExchangeResearch_repair_barricade";          Pair="星墓×鉄樹"; Name="自己修復防壁";   Spec="石造外殻＋生体補修。耐久回復または高耐久だが建設・維持コスト高" },
    @{ Id="E02"; Res="INH_ExchangeResearch_firing_emplacement";        Pair="炉×空標";   Name="観測連動射撃陣地"; Spec="高精度射撃補助＋遮蔽。電力と視界確保が必要" },
    @{ Id="E03"; Res="INH_ExchangeResearch_heavy_forged_fortress_door";Pair="星墓×炉";   Name="重鍛要塞門";     Spec="超高耐久Building_Door。開閉が遅く電力・鋼材大" },
    @{ Id="E04"; Res="INH_ExchangeResearch_purifying_cultivation_tank";Pair="鉄樹×潮環"; Name="浄化栽培槽";     Spec="高効率栽培＋汚染耐性。電力と維持が必要" },
    @{ Id="E05"; Res="INH_ExchangeResearch_coastal_scout_gear";        Pair="白冠×潮環"; Name="沿岸斥候装具";   Spec="軽量機動＋防滴・寒冷耐性アパレル。重防御は弱め" },
    @{ Id="E06"; Res="INH_ExchangeResearch_observation_patrol_tower";  Pair="白冠×空標"; Name="観測哨戒塔";     Spec="防衛拠点・照明/視界/治安象徴。建築サイズとコスト大" }
)
foreach ($ex in $exchanges) {
    Add-Job ($ex.Id + "_Exchange_" + $ex.Res) "xml-exchange" "xml" `
        "合作技術『$($ex.Name)』（$($ex.Pair)、前提研究：$($ex.Res)）の完全なRimWorld 1.7 ThingDef + RecipeDef（装備時）+ 日英Keyed翻訳XML雛形を作成してください。仕様：$($ex.Spec)。単独文化の上位互換にせず明確な代償をつけること。" `
        "Research: $($ex.Res)`nPair: $($ex.Pair)`nName: $($ex.Name)`nSpec: $($ex.Spec)" 1800
}

# ==============================================================================
# 5. Storyteller Lira + 6 Signature Events + 8 Scenarios + Home on This World (S01..S10 = 10 jobs)
# ==============================================================================
Add-Job "S01_Storyteller_Lira_Def" "storyteller" "xml" `
    "原本第6節『独自ストーリーテラー《リラ・継ぎ手》』のRimWorld 1.7 StorytellerDef（INH_Storyteller_Lira）XML雛形と日英説明文を作成してください。開拓→発展→危機→回復のリズム重視、Cassandraベース継承、Anomaly項目は含めないこと。" `
    "リラ・継ぎ手：古い開拓計画の記録に現在の暮らしを書き足す語り手。作ったものが次世代へ残るかに注目。建設・交易・復興の時間を確保しつつ長期の波を作る。" 1800

Add-Job "S02_Lira_Events_1_2" "storyteller-events" "content" `
    "リラ固有事件①『境界市の日』と②『一つの遺跡、二つの権利』について、発生条件・選択肢・結果バランス・日英レター文面をJSON形式で設計してください。" `
    "境界市の日：複数文化の境界で開かれる定期市。一つの遺跡、二つの権利：星墓（保存）と炉（部品解体）が古代遺跡の権利を巡り対立。" 1800

Add-Job "S03_Lira_Events_3_4" "storyteller-events" "content" `
    "リラ固有事件③『新しい根を求めて』と④『古い旗の保護状』について、発生条件・選択肢・結果バランス・日英レター文面をJSON形式で設計してください。" `
    "新しい根を求めて：鉄樹の移住者・種子移送。古い旗の保護状：白冠の旧守護契約と護衛・徴税を巡る選択。" 1800

Add-Job "S04_Lira_Events_5_6" "storyteller-events" "content" `
    "リラ固有事件⑤『継承の相談』と⑥『二つ目の灯』について、発生条件・選択肢・結果バランス・日英レター文面をJSON形式で設計してください。" `
    "継承の相談：世代交代・遺伝子や技術の継承選択。二つ目の灯：第2拠点・委任拠点の立ち上げや空標中継網の灯火を祝う事件。" 1800

Add-Job "S05_Scenarios_Single6_OriginalXML" "scenarios" "xml" `
    "原本第4節に完全準拠した単独6文化シナリオ（星墓4名・鉄樹5名・炉4名・白冠5名・潮環4名・空標4名、各INH_Xeno_*固定、各開始課題用初期物資付き）のRimWorld 1.7 ScenarioDef XML草案を作成してください。" `
    $sSummary 2400

Add-Job "S06_Scenarios_Mixed2_OriginalXML" "scenarios" "xml" `
    "原本第4節の混成2シナリオ（『四つの火、ひとつの家』4種族各2名=計8名、『六つの手で築く家』6種族各1名=計6名、中立境界開始・共同憲章導入テキスト）のRimWorld 1.7 ScenarioDef XML草案を作成してください。" `
    $sSummary 2000

Add-Job "S07_HomeOnThisWorld_5Stages" "victory-lore" "content" `
    "原本第5節『全ルート共通の目標：この星の家』5段階（定住→自立→分担→継承→定住圏の確立）の達成条件案（単一大都市でも多拠点連合でも達成可能）と日英マイルストーン通知文を作成してください。" `
    "日数制限や惑星脱出を目標にしない。食料・医療・産業・教育・外交・防衛を整え次世代へ残す。" 1800

Add-Job "S08_HomeOnThisWorld_CharterEvent" "victory-lore" "content" `
    "任意到達イベント《この星の家》での共同体憲章・歴史振り返り画面の日英テキストテンプレート（6文化別フレーバー＋混成フレーバー、到達後も運営継続）を作成してください。" `
    "到達してもゲーム終了せず、記念憲章を刻んでその後も定住を続けられる。" 1800

Add-Job "S09_DisableEscapeEndings_Plan" "victory-lore" "xml" `
    "定住キャンペーン時にバニラの脱出船・Royalty離星・Ideology売却リセット型終幕の自動誘導を抑えるための安全なRimWorld 1.7 XML/設計メモ（文化パック単体導入時はバニラを変えない方針）を作成してください。" `
    "既存バニラ定義を削除せず、定住シナリオ／World有効時のみ誘導クエストを置換または抑制する方針。" 1600

Add-Job "S10_CultureStarts_OpeningLetters" "scenarios" "content" `
    "8つの開始ルートそれぞれで1日目に届く『導入レター（最初の課題の案内）』の日英Keyed XML文案を作成してください。" `
    "星墓：損傷した記録庫の修復／鉄樹：種子床の育成／炉：地上工房と運搬基盤／白冠：村の防備と護衛契約／潮環：干上がった水路の配水再建／空標：途絶えた観測網の連絡回復／混成2種：共同憲章。" 2000

# ==============================================================================
# 6. Six-Nation Diplomacy, Treaties, Betrayal & 10 Major Diplomatic Events (D01..D12 = 12 jobs)
# ==============================================================================
$dipEvents = @(
    @{ Id="D01"; Name="街道協定";       Parties="炉×白冠";       Issue="輸送と護衛の負担配分" },
    @{ Id="D02"; Name="水源会議";       Parties="鉄樹×炉";       Issue="鉄樹の水源保護と炉の工業操業" },
    @{ Id="D03"; Name="分水条約";       Parties="潮環×鉄樹×炉"; Issue="民間配水・生態系水量・冷却水の配分" },
    @{ Id="D04"; Name="観測報告の疑義"; Parties="空標×諸国";     Issue="観測報告の公開範囲と軍事・航路判断" },
    @{ Id="D05"; Name="守護契約の再審"; Parties="白冠×星墓";     Issue="断絶後も統治権・命令権が残るか" },
    @{ Id="D06"; Name="遺跡共同管理";   Parties="星墓×炉";       Issue="古代遺跡の保存か部品解体か" },
    @{ Id="D07"; Name="防衛同盟の招請"; Parties="六国家共通";    Issue="国境防衛と還元群への共同対処" },
    @{ Id="D08"; Name="条約履行の危機"; Parties="同盟・条約国";  Issue="援軍・物資・通行条件の未履行と遅延・抗議" },
    @{ Id="D09"; Name="政権の転換";     Parties="各国指導部";    Issue="保守派・改革派・強硬派の交代による政策変更" },
    @{ Id="D10"; Name="捕虜交換・停戦会談"; Parties="交戦両国";  Issue="長期戦と損耗を受けた停戦・会場提供・仲裁" }
)
foreach ($de in $dipEvents) {
    Add-Job ($de.Id + "_Diplomacy_" + $de.Id) "diplomacy" "content" `
        "原本第3節の外交イベント『$($de.Name)』（当事国：$($de.Parties)、争点：$($de.Issue)）について、発生条件・4つのプレイヤー選択肢（それぞれ関係値/信用/物資/条約への影響と事前明示される代償）・日英レター文案をJSON形式で作成してください。" `
        "イベント：$($de.Name)`n当事国：$($de.Parties)`n争点：$($de.Issue)" 1800
}

Add-Job "D11_Diplomacy_Betrayal_And_Espionage" "diplomacy" "content" `
    "原本第3節『裏切り・秘密工作・調査依頼』（援軍撤回・秘密協定・横流し・通行権悪用・国境都市寝返り・疑惑の調査で誤情報訂正）の日英レター＆兆候通知テキスト集を作成してください。" `
    "疑惑だけで自動全面戦争にせず、調査依頼で事実確認できる設計。" 2000

Add-Job "D12_Diplomacy_15Pairs_Briefings" "diplomacy" "content" `
    "原本第2節の6文化×全15組の『協力する理由・対立する理由』をもとに、情勢画面や使節報告に表示する短い日英ワンライナー解説（15組×協力/対立＝30本）をKeyed XML形式で作成してください。" `
    "星墓・鉄樹・炉・白冠・潮環・空標の全15ペア。簡潔でUIに収まる1行文。" 2000

# ==============================================================================
# 7. Reduction Swarm 7 Units + Great Reduction Bed + Vanilla Replacement (R01..R08 = 8 jobs)
# ==============================================================================
Add-Job "R01_Swarm_Glide_And_Ingest_Units" "swarm-design" "xml" `
    "原本第8節の還元群①『滑走体』（高速・外縁施設/積荷狙い）と②『摂取体』（設備と資源を分解回収・回収中は無防備）のRimWorld 1.7 ThingDef(Race)+PawnKindDef XML雛形と戦闘行動メモを作成してください。乳白色・青灰色の薄膜/液嚢生物、Anomaly不使用。" `
    "滑走体：素早く外縁施設や積荷へ接近。摂取体：設備と資源を分解して回収。" 2000

Add-Job "R02_Swarm_Shield_And_Pressure_Units" "swarm-design" "xml" `
    "原本第8節の還元群③『膜盾体』（多層膜で後方保護・乾燥と近接に弱い）と④『圧射体』（圧力で鉱物片を射出・膨張予兆）のRimWorld 1.7 ThingDef(Race)+PawnKindDef XML雛形を作成してください。" `
    "膜盾体：多層膜で後方個体を保護。圧射体：圧力で鉱物片を射出。" 2000

Add-Job "R03_Swarm_Shell_And_Carrier_Units" "swarm-design" "xml" `
    "原本第8節の還元群⑤『凝殻体』（厚い鉱物殻の攻城型・旋回遅い）と⑥『運搬体・導圧体』（養液補給と隊列維持）のRimWorld 1.7 ThingDef(Race)+PawnKindDef XML雛形を作成してください。" `
    "凝殻体：厚い鉱物殻で門と防壁を破る。運搬体・導圧体：補給と隊列を維持、切り離すと本隊弱体化。" 2000

Add-Job "R04_Swarm_GreatReductionBed_XML" "swarm-xml" "xml" `
    "原本第8節の固定拠点『大還元床』と『湿潤膜床』『外部採取・給水器官』のRimWorld 1.7 ThingDef + IncidentDef（白化の予兆→前進拠点→侵攻）XML雛形と日英レター文案を作成してください。" `
    "大還元床：外部の採取・給水器官を破壊して攻略する長期侵攻拠点。排除すると地域の侵攻圧が下がり土壌回復へ進む。" 2000

Add-Job "R05_Swarm_7Units_ArtPrompts_2x2" "swarm-art" "content" `
    "還元群7種（滑走体・摂取体・膜盾体・圧射体・凝殻体・運搬体/導圧体・大還元床）を、既存6種族・60アイテムと画風統一（乳白色と青灰色の薄膜・液嚢・鉱物積層殻、黒線アニメ/イラスト調、純白背景）でWeb ChatGPTに生成させるための2x2スプライトシート英語プロンプト集を作成してください。" `
    "RimWorldトップダウン2Dスプライト（正面/横/背面）。昆虫やグロテスクなホラーではなく、無機質で美しい環境還元生物。" 2200

Add-Job "R06_Replacement_Mechanoid_And_Insect_Map" "replacement" "content" `
    "原本第9節『メカノイド・虫の全面置換』について、通常襲撃・墜落船・虫巣・深部掘削・古代脅威・Royaltyクラスターを還元群・人間守備隊へ置き換えるためのRimWorld 1.7 XML Patch対象リストと安全な置換方針書（既存定義を消さず参照エラーゼロ）を作成してください。" `
    "ゲーム既存ファイルは削除しない。野生動物は残す。新規継承圏ワールドのみ適用。" 2000

Add-Job "R07_Replacement_Biotech_Mechanitor_Plan" "replacement" "content" `
    "原本第9節『Biotechのメカニター（開始・メカリンク・味方製造・ボス進行）を新規継承圏プレイで利用不可にし、遺伝子・子育て・世代継承中心へ寄せる』ためのRimWorld 1.7 置換・代替報酬設計案を作成してください。" `
    "入手不能な旧敵チップや素材で研究・製造が止まらないよう代替経路を明記すること。" 1800

Add-Job "R08_Replacement_Odyssey_GravTech_Plan" "replacement" "content" `
    "原本第9節『Odysseyの地下・軌道施設の旧敵/ドローンを還元群侵食開拓船・研究施設からのグラヴ技術回収へ再構成』するクエスト構成と日英フレーバー文案を作成してください。" `
    "自律メカ・ドローンを再導入せず、六国家の探索隊や還元群侵食船からグラヴ技術を回収する経路。" 1800

# ==============================================================================
# 8. NPC City District Maps + Dialogues + Fall/Evacuation/Retake (M01..M10 = 10 jobs)
# ==============================================================================
foreach ($c in $cultures) {
    Add-Job ($c.MId + "_DistrictLayout_" + $c.Key) "district-maps" "content" `
        "原本第3・15節のNPC都市『市場地区』『行政区』訪問マップについて、$($c.Ja)（$($c.Nation)／首都：$($c.Capital)、特徴：$($c.Style)）専用の小規模マップ設計書（64x64グリッド構成・主要区画・文化建築配置・商人/使節/警備ロール・L1〜L4での規模差）を作成してください。" `
        "文化：$($c.Ja)`n国家：$($c.Nation)`n首都：$($c.Capital)`n特徴：$($c.Style)" 1800
}

Add-Job "M07_District_Market_Dialogues_EN_JA" "district-dialogue" "content" `
    "6文化の『市場地区』で商人に話しかけた際の日英Keyed XMLダイアログ集（通常歓迎・同盟歓迎・警戒中・占領下の現地商人・設計図交渉・取引完了）を作成してください。{0}=都市名, {1}=国家名。" `
    "星墓・鉄樹・炉・白冠・潮環・空標の口調差を出すこと。" 2000

Add-Job "M08_District_Civic_Dialogues_EN_JA" "district-dialogue" "content" `
    "6文化の『行政区』で使節に話しかけた際の日英Keyed XMLダイアログ集（条約交渉・通行許可・保護協定・同盟申請・滞在中の開戦による退去勧告）を作成してください。{0}=都市名, {1}=国家名。" `
    "星墓・鉄樹・炉・白冠・潮環・空標の政治文化に合わせた口調。" 2000

Add-Job "M09_PlayerCity_Fall_Evacuation_Letters" "siege-lore" "content" `
    "原本第3節『プレイヤー都市の失陥・退避・臨時野営地』の一連の日英レター文案（侵攻予告・包囲開始・退避出発・最後の街喪失と野営地設営・降伏条件提示）をKeyed XML形式で作成してください。" `
    "敗戦しても生存者が新天地から再建・奪還できる希望あるトーン。" 1800

Add-Job "M10_PlayerCity_Occupation_Retake_Letters" "siege-lore" "content" `
    "原本第3節『占領統治（現地自治／共同行政／直接統治）と奪還後の復興』の日英レター＆状況報告テキスト（占領完了・統治方針切替・反乱兆候・奪還成功・残留住民との再会）をKeyed XML形式で作成してください。" `
    "旧都市IDと残存建築・住民を引き継ぐ設定を反映すること。" 1800

# ==============================================================================
# 9. 4 DLC Deepening: Royalty / Ideology / Biotech / Odyssey (L01..L10 = 10 jobs)
# ==============================================================================
Add-Job "L01_Royalty_Starmound_Irontree_Ceremonies" "dlc-royalty" "content" `
    "原本第11節『帝国を登場させないRoyalty進行』より、星墓（記録守・碑庭評議員）と鉄樹（種子庫の保管者・根海の調停者）の役職授与儀礼・支援内容・日英フレーバーテキストを作成してください。" `
    "君主制に統一せず、各文化の公的役割として表現。国家名誉と外交信用は分離。" 1800

Add-Job "L02_Royalty_Forge_Whitecrown_Ceremonies" "dlc-royalty" "content" `
    "原本第11節より、炉（工房監督・炉路の調整役）と白冠（旗手・領境守護侯）の役職授与儀礼・支援内容・日英フレーバーテキストを作成してください。" `
    "炉：製造・設備復旧・輸送支援。白冠：護衛・都市防衛・街道保護。" 1800

Add-Job "L03_Royalty_Tidering_Skymark_Ceremonies" "dlc-royalty" "content" `
    "原本第11節より、潮環（配水監督・水務評議員）と空標（観測員・遠標調整官）の役職授与儀礼・支援内容・日英フレーバーテキストを作成してください。" `
    "潮環：生活供給・衛生・復興支援。空標：偵察・航路・情報公開と外交支援。" 1800

Add-Job "L04_Ideology_6Culture_Rituals_EN_JA" "dlc-ideology" "content" `
    "原本第11節のIdeology（原型保存・適応改良・自由改良・血統管理・共同憲章・文化儀礼）について、6文化それぞれの固有儀礼名・説明・成功/失敗メッセージの日英Keyed XML草案を作成してください。" `
    "星墓：記憶朗読祭／鉄樹：播種共生祭／炉：初火鍛造祭／白冠：旗誓いの宴／潮環：分水感謝祭／空標：星測の夜会。" 2000

Add-Job "L05_Ideology_MixedCharter_Precepts" "dlc-ideology" "content" `
    "混成コロニー向けの『共同憲章』戒律・思想フレーバー（身体や出身文化の違いで自動的に破綻させず、儀礼と政策で協調を表現する設計）の日英文案を作成してください。" `
    "四種族混成・六種族混成ルートで違和感なく遊べる共通思想。" 1600

Add-Job "L06_Biotech_GeneResearch_And_Extraction" "dlc-biotech" "content" `
    "原本第10節の『継承遺伝子庫』収集経路（交易・文化交流・遺跡・環境試料・合成研究・還元群試料）のゲーム内ヒント＆イベント通知の日英Keyed XML文案を作成してください。" `
    "敵パック未導入でも入手が止まらない設計を反映すること。" 1800

Add-Job "L07_Biotech_Generations_And_Childhood" "dlc-biotech" "content" `
    "原本第5・11節の『次世代への継承・子育て・教育イベント』（6文化それぞれの成人の儀・技能継承・混成家庭の出来事）の日英フレーバーイベント文案を作成してください。" `
    "定住と世代の継承をテーマにした温かい日常・成長イベント。" 1800

Add-Job "L08_Odyssey_InfectedArkShip_Quest" "dlc-odyssey" "content" `
    "原本第9・11節のOdyssey連携クエスト『還元群に侵食された古代開拓船からのグラヴ技術回収』の段階構成・マップ要素・日英クエスト文面を作成してください。" `
    "旧メカノイドではなく還元群の膜床と採取器官に覆われた開拓船。" 1800

Add-Job "L09_Odyssey_OrbitalObservatory_Quest" "dlc-odyssey" "content" `
    "空標・星墓・炉が連携するOdyssey軌道探索クエスト『旧測地軌道リレーの再起動』の段階構成・報酬・日英クエスト文面を作成してください。" `
    "軌道探索を定住圏の通信・航路・観測網強化へ結び付ける設計。" 1800

Add-Job "L10_Odyssey_Gravship_MultiColony_Guide" "dlc-odyssey" "content" `
    "グラヴシップを『脱出用』ではなく『多拠点・委任拠点・軌道を巡る移動工房＆補給船』として運用するゲーム内ガイド＆イベント文案（日英）を作成してください。" `
    "拠点連絡局と任意連携するOdysseyの遊び方提案。" 1600

# ==============================================================================
# 10. Steam Workshop Release & Player Guides / Tutorials (W01..W10 = 10 jobs)
# ==============================================================================
Add-Job "W01_Workshop_Description_JA" "release-docs" "content" `
    "Steam Workshop公開用の日本語MOD紹介ページ草案（キャッチコピー・世界観・6種族紹介・主な機能・対応DLC Royalty/Ideology/Biotech/Odyssey・Anomaly不要・ロード順・FAQ）を作成してください。未実装機能は『今後の拡張予定』と正直に区別すること。" `
    "MOD名：継承圏（Inheritance Sphere）。RimWorld 1.7対応。6種族・6文化60アイテム・24都市ワールド・300遺伝子庫・拠点連絡局。" 2200

Add-Job "W02_Workshop_Description_EN" "release-docs" "content" `
    "Create an English Steam Workshop description draft for 'Inheritance Sphere' (RimWorld 1.7, supports Royalty/Ideology/Biotech/Odyssey, no Anomaly required). Clearly distinguish playable features from upcoming roadmap items." `
    "6 cultures/species (Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark), 60 custom cultural items, 24-city world campaign, 300-gene library, delegated colony hub." 2200

Add-Job "W03_Species_Codex_JA" "player-guide" "content" `
    "プレイヤー向け『継承圏 6種族図鑑（日本語）』を作成してください。各種族の見た目・性格傾向・得意作業・弱点・おすすめ開始スタイルを表と短い紹介文で分かりやすく整理すること。" `
    "星墓・鉄樹・炉・白冠・潮環・空標の6種族。" 2000

Add-Job "W04_Species_Codex_EN" "player-guide" "content" `
    "Write a concise English player codex introducing the 6 Inheritance Sphere species (Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark): lore role, visual traits, strengths, tradeoffs, and recommended playstyle." `
    "Six species of Inheritance Sphere." 2000

Add-Job "W05_InGameGuide_WorldAndCities" "player-guide" "content" `
    "初心者でも迷わず遊べる『世界ダッシュボード＆24都市・外交ガイド』（日本語・ゲーム内ヘルプ画面想定、1000字以内）を作成してください。" `
    "継承圏メインタブ→キャンペーン有効化→六国家・二十四都市・還元群タブの使い方を非エンジニア向けに説明。" 1500

Add-Job "W06_InGameGuide_ColonyAndDelegation" "player-guide" "content" `
    "初心者向け『拠点連絡局＆委任拠点・輸送ガイド』（日本語・ゲーム内ヘルプ画面想定、1000字以内）を作成してください。" `
    "直接操作2〜3拠点＋周辺委任拠点の役割分担・食料維持・輸送予約の仕組みを分かりやすく説明。" 1500

Add-Job "W07_InGameGuide_GenesAndXenotypes" "player-guide" "content" `
    "初心者向け『継承遺伝子庫＆ゼノタイプ専門化ガイド』（日本語・1000字以内）を作成してください。" `
    "代償を伴う専門化の考え方・代謝効率バランス・6種族ごとの強み弱みを分かりやすく説明。" 1500

Add-Job "W08_InGameGuide_SwarmSurvival" "player-guide" "content" `
    "初心者向け『還元群の生態と対策マニュアル』（日本語・1000字以内）を作成してください。" `
    "滑走体・摂取体・膜盾体・圧射体・凝殻体・運搬体・大還元床の特徴と6文化ごとの対処法。" 1500

Add-Job "W09_InstallAndLoadOrder_Guide" "release-docs" "content" `
    "導入構成別ガイド（Core単体／Core+種族建築のみ／Core+Colonyのみ／フル3モジュール＋4DLC）とロード順・既存セーブへの後付け注意点・トラブルシューティングを日本語・英語併記で作成してください。" `
    "ロード順：Core → Royalty/Ideology/Biotech/Odyssey → Inheritance.Core → Inheritance.World → Inheritance.Colony。Anomaly不要。" 2000

Add-Job "W10_TerritoryAndSafety_OverlaySpec" "world-design" "content" `
    "原本第3節『ワールドマップの6勢力圏（地形の好み＋境界帯）と3切替オーバーレイ（文化圏／政治領土／安全度）』のUI・色設計・凡例（色覚配慮含む）・プレイヤー向け説明文をまとめてください。" `
    "6勢力圏カラー＋安定した後背地／警戒地帯／戦争地帯／還元群侵食地の見分けやすい配色と日英凡例。" 1800

$queueObj = [pscustomobject]@{
    BatchId      = "local-strata-batch-20261214"
    CreatedAtUtc = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    Tier         = "Tier3_UnverifiedDraftsOnly"
    TotalJobs    = $jobs.Count
    Jobs         = $jobs
}

$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output "MEGA_BATCH_QUEUE_BUILT total=$($jobs.Count) path=$queuePath"
