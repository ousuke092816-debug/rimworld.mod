[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch9-20261217"
)

$ErrorActionPreference = "Stop"
$utf8 = New-Object System.Text.UTF8Encoding($false)
$packetsDir = Join-Path $BatchDir "packets"
$outputsDir = Join-Path $BatchDir "outputs"
New-Item -ItemType Directory -Force -Path $BatchDir, $packetsDir, $outputsDir | Out-Null

$jobs = New-Object System.Collections.Generic.List[object]

$canonicalGuard = @"
【厳守：正準固有名詞（絶対に創作・改変・簡体字混入禁止）】
- MOD名：継承圏（Inheritance Sphere）
- 6文化／6種族／6国家／首都：
  1. 星墓（Starmound）／星墓の継承者／碑原評議会／首都：第一碑庭
  2. 鉄樹（Irontree）／鉄樹の民／根海共同体／首都：万根の庭
  3. 炉（Forge）／炉の氏族／炉路氏族連盟／首都：千炉環
  4. 白冠（Whitecrown）／白冠の獣侯／白冠諸侯盟約／首都：白冠の座
  5. 潮環（Tidering）／潮環の民／潮衡水務連邦／首都：分水の都
  6. 空標（Skymark）／空標の民／遠標観測同盟／首都：灯群台
- 脅威：還元群（Reduction Swarm）※「還元群体」は禁止。静謐な鉱物・生体回収生態系として描写（ホラー・流血表現禁止）
- ストーリーテラー：リラ・継ぎ手（Lira, the Inheritor）
- 到達目標：この星の家（Home on This World）
- 対象DLC：Royalty / Ideology / Biotech / Odyssey（※対象外DLCや超常ホラー表現は一切禁止）
- 言語ルール：日本語は自然な日本の漢字のみ使用し、中国語簡体字（档案/仪式/最后/建筑/基因/系统/项目/经验/训练/发现/时间 等）を1文字も混ぜないこと。
"@

function Add-Job([string]$id, [string]$category, [string]$mode, [string]$task, [string]$refText, [int]$maxTokens = 820) {
    $pktPath = Join-Path $packetsDir ($id + ".txt")
    $fullRef = $canonicalGuard + "`n`n" + $refText
    [IO.File]::WriteAllText($pktPath, $fullRef, $utf8)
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

$cultures = @(
    @{ Key="starmound";  Ja="星墓"; En="Starmound";  Nation="碑原評議会";   Capital="第一碑庭" },
    @{ Key="irontree";   Ja="鉄樹"; En="Irontree";   Nation="根海共同体";   Capital="万根の庭" },
    @{ Key="forge";      Ja="炉";   En="Forge";      Nation="炉路氏族連盟"; Capital="千炉環" },
    @{ Key="whitecrown"; Ja="白冠"; En="Whitecrown"; Nation="白冠諸侯盟約"; Capital="白冠の座" },
    @{ Key="tidering";   Ja="潮環"; En="Tidering";   Nation="潮衡水務連邦"; Capital="分水の都" },
    @{ Key="skymark";    Ja="空標"; En="Skymark";    Nation="遠標観測同盟"; Capital="灯群台" }
)

$cities24 = @(
    @("starmound-1","星墓・石標村（Tier 1）"), @("starmound-2","星墓・拓本町（Tier 2）"),
    @("starmound-3","星墓・静廊市（Tier 3）"), @("starmound-4","星墓首都・第一碑庭（Tier 4）"),
    @("irontree-1","鉄樹・苗床村（Tier 1）"),  @("irontree-2","鉄樹・枝渡町（Tier 2）"),
    @("irontree-3","鉄樹・樹冠市（Tier 3）"),  @("irontree-4","鉄樹首都・万根の庭（Tier 4）"),
    @("forge-1","炉・鉱床村（Tier 1）"),          @("forge-2","炉・鍛造町（Tier 2）"),
    @("forge-3","炉・工廠市（Tier 3）"),          @("forge-4","炉首都・千炉環（Tier 4）"),
    @("whitecrown-1","白冠・角旗村（Tier 1）"), @("whitecrown-2","白冠・街道町（Tier 2）"),
    @("whitecrown-3","白冠・城塞市（Tier 3）"), @("whitecrown-4","白冠首都・白冠の座（Tier 4）"),
    @("tidering-1","潮環・水取村（Tier 1）"),  @("tidering-2","潮環・配水町（Tier 2）"),
    @("tidering-3","潮環・浄水市（Tier 3）"),  @("tidering-4","潮環首都・分水の都（Tier 4）"),
    @("skymark-1","空標・遠見村（Tier 1）"),    @("skymark-2","空標・中継町（Tier 2）"),
    @("skymark-3","空標・観測市（Tier 3）"),    @("skymark-4","空標首都・灯群台（Tier 4）")
)

# 1. NP001..NP144 (144 jobs): 24 Cities x 6 Notable NPC Personas (Governor/Merchant/Artisan/Innkeeper/Medic/Scholar)
$roles = @("地区長・代表","名物商人","熟練職人","宿場主人","巡回医師","土地の記録官")
$n1 = 0
foreach ($ct in $cities24) {
    foreach ($rl in $roles) {
        $n1++
        Add-Job ("NP{0:D3}_{1}" -f $n1, ($ct[0] -replace '-','_')) "city_npc_personas" "lore" `
            "都市地区マップ訪問時に出会う名物NPC（名前・人柄・初対面の挨拶・交易/滞在時のひとこと・別れの台詞、JA/EN）を作成してください。" `
            "都市：$($ct[1]) / 役職：$rl" 800
    }
}

# 2. DI001..DI120 (120 jobs): 6 Cultures x 10 Major Diplomacy Events x 2 Phases
$dipEvents = @(
    "国境関税の引き下げ協議","共同防衛演習の招待","古文献・技術図面の交換提案","飢饉地域への緊急食料融通",
    "第三国との仲裁調停要請","商隊襲撃事件の共同捜査","文化使節団の長期滞在受入","鉱脈・水資源の共同管理協定",
    "脱走兵・難民の引き渡し交渉","六国評議会への共同議案提出"
)
$dipPhases = @("発生レター＆3択（受諾/条件付妥協/丁重辞退）の事前影響説明","各3択を選んだ後の後日談＆相手国の反応レター")
$n2 = 0
foreach ($c in $cultures) {
    foreach ($de in $dipEvents) {
        foreach ($dp in $dipPhases) {
            $n2++
            Add-Job ("DI{0:D3}_Dip_{1}" -f $n2, $c.Key) "diplomacy_events_10" "lore" `
                "10大外交イベント（3択 ChoiceLetter）用の読みやすいゲーム内レター草案（JA/EN）を作成してください。" `
                "関係国：$($c.Ja)（$($c.Nation)） / 外交案件：$de / 段階：$dp" 850
        }
    }
}

# 3. TR001..TR108 (108 jobs): 18 Bilateral Treaty Slots (6 nations x 3 kinds) x 6 Scenes
$treatyKinds = @("通商協定（TradeCompact）","文化交流協定（CulturalFellowship）","相互防衛条約（MutualDefensePact）")
$treatyScenes = @("締結交渉の挨拶","調印式完了レター","10日ごとの配当・恩恵到着通知","条約履行の現場エピソード","摩擦・遅延時の円満調整連絡","長期継続1周年記念の祝辞")
$n3 = 0
foreach ($c in $cultures) {
    foreach ($tk in $treatyKinds) {
        foreach ($ts in $treatyScenes) {
            $n3++
            Add-Job ("TR{0:D3}_Treaty_{1}" -f $n3, $c.Key) "bilateral_treaties" "lore" `
                "六国家条約（全18枠）UI＆通知レター用のテキスト（JA/EN）を作成してください。" `
                "相手国：$($c.Ja)（$($c.Nation)） / 条約：$tk / 場面：$ts" 780
        }
    }
}

# 4. CU001..CU120 (120 jobs): 6 Cultures x 20 Cultural Encyclopedia Entries (Cuisine/Tea/Architecture/Fashion/Music/Etiquette)
$cultTopics = @(
    "主食と日常食卓","冬の保存食と知恵","祝祭のごちそう料理","伝統茶・飲み物文化","住居の間取りと採光",
    "公共広場の建築様式","街灯・暖房の工夫","普段着の素材と色","礼装・式典衣装","職人の作業着と道具袋",
    "伝統楽器と夜の音楽","労働歌と行進曲","季節の挨拶と礼法","来客をもてなす作法","子どもの遊びと学び",
    "成人・一人前の通過儀礼","婚姻の誓いと贈り物","長老への敬意と相談役","追悼と記憶の残し方","他文化へ贈る定番土産"
)
$n4 = 0
foreach ($c in $cultures) {
    foreach ($ctop in $cultTopics) {
        $n4++
        Add-Job ("CU{0:D3}_Culture_{1}" -f $n4, $c.Key) "culture_encyclopedia" "lore" `
            "継承圏 文化図鑑（Codex）用の簡潔で魅力的な生活文化解説（JA/EN 各220字前後）を作成してください。" `
            "文化：$($c.Ja)（首都：$($c.Capital)） / 項目：$ctop" 800
    }
}

# 5. EV001..EV108 (108 jobs): Caravan & Frontier Road Encounters (6 cultures x 4 seasons x 3 terrains = 72 + 36 Neutral)
$seasons = @("春","夏","秋","冬")
$terrains = @("主要街道・宿場付近","辺境荒野・峠道","旧開拓期の遺跡沿い")
$n5 = 0
foreach ($c in $cultures) {
    foreach ($se in $seasons) {
        foreach ($tr in $terrains) {
            $n5++
            Add-Job ("EV{0:D3}_Road_{1}" -f $n5, $c.Key) "caravan_encounters" "lore" `
                "キャラバン行軍中の3択ロード遭遇イベント（状況描写・案1協力/案2交易・情報交換/案3慎重通過と結末、JA/EN）を作成してください。" `
                "通過圏：$($c.Ja)領 / 季節：$se / 地形：$tr" 820
        }
    }
}
for ($ne = 1; $ne -le 36; $ne++) {
    $n5++
    Add-Job ("EV{0:D3}_NeutralRoad_{1:D2}" -f $n5, $ne) "caravan_encounters" "lore" `
        "六文化の境界帯・中立街道で起きる旅情ある3択キャラバン遭遇イベント #$ne（JA/EN）を作成してください。" `
        "地点：中立境界帯 / シナリオ番号：#$ne（旅商人・迷い動物・故障荷車・星座観測・野営焚き火など多彩に）" 820
}

$queueObj = [pscustomobject]@{
    BatchId   = "local-strata-batch9-20261217"
    CreatedAt = (Get-Date).ToString("o")
    TotalJobs = $jobs.Count
    Jobs      = $jobs
}
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH9_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
