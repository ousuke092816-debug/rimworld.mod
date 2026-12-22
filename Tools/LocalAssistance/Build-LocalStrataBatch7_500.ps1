[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch7-20261216"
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

function Add-Job([string]$id, [string]$category, [string]$mode, [string]$task, [string]$refText, [int]$maxTokens = 850) {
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

# 1. P001..P120 (120 jobs): 6 cultures x 20 BackstoryDef drafts (10 Childhood + 10 Adulthood)
$childRoles = @("書庫見習い","苗床の手伝い","炉火の番","聖堂の歌い手","水門の見張り","風見塔の使い走り","旅商人の子","星見の孤児","薬草摘み","石工の弟子")
$adultRoles = @("古碑修復官","樹冠林務師","精密鍛冶工","巡回診療医","分水路技師","気流観測士","六国連絡使節","辺境測量隊長","文化祭総代","継承圏記録師")
$pNum = 0
foreach ($c in $cultures) {
    foreach ($cr in $childRoles) {
        $pNum++
        Add-Job ("P{0:D3}_Child_{1}" -f $pNum, $c.Key) "backstory_childhood" "lore" `
            "RimWorld BackstoryDef（幼少期）のドラフト（日英タイトル・短縮名・本文160字前後・得意スキル補正案2種）を作成してください。" `
            "出身文化：$($c.Ja)（$($c.Nation)） / 幼少期ロール：$cr" 800
    }
    foreach ($ar in $adultRoles) {
        $pNum++
        Add-Job ("P{0:D3}_Adult_{1}" -f $pNum, $c.Key) "backstory_adulthood" "lore" `
            "RimWorld BackstoryDef（成人期）のドラフト（日英タイトル・短縮名・本文180字前後・得意スキル補正案2種）を作成してください。" `
            "出身文化：$($c.Ja)（$($c.Nation)） / 成人期ロール：$ar" 800
    }
}

# 2. A001..A096 (96 jobs): 6 cultures x 16 Art / Sculpture / Masterwork Tale flavor drafts
$artThemes = @("星図と夜空","古木と根網","炉火と鍛鋼","白冠の誓い","潮路と分水","風塔と飛翔","開拓初日","最初の冬越し","二国和解","豊作の祝祭","疫病からの回復","大商隊の帰還","辺境の防衛","新世代の誕生","異文化の婚姻","静かな追悼")
$aNum = 0
foreach ($c in $cultures) {
    foreach ($at in $artThemes) {
        $aNum++
        Add-Job ("A{0:D3}_Art_{1}" -f $aNum, $c.Key) "art_masterwork_tales" "lore" `
            "名作彫刻・傑作武器・記念碑に刻まれる美しいアート描写テキスト（JA/EN タイトル＋描写文120字前後＋制作者のひと言）を作成してください。" `
            "様式文化：$($c.Ja) / 題材：$at" 800
    }
}

# 3. B001..B090 (90 jobs): Inter-cultural Pawn Banter & Social Interaction logs (15 pairs x 6 topics)
$topics = @("故郷の料理と保存食","道具と職人のこだわり","季節の移ろいと気候","地元のお祭りの思い出","古い伝説と歴史","この星で築きたい未来")
$bNum = 0
for ($i = 0; $i -lt $cultures.Count; $i++) {
    for ($j = $i + 1; $j -lt $cultures.Count; $j++) {
        $c1 = $cultures[$i]; $c2 = $cultures[$j]
        foreach ($tp in $topics) {
            $bNum++
            Add-Job ("B{0:D3}_Banter_{1}_{2}" -f $bNum, $c1.Key, $c2.Key) "intercultural_banter" "lore" `
                "$($c1.Ja)出身と$($c2.Ja)出身の入植者同士による心温まる短い掛け合い（4往復）とRimWorld社交ログ1行要約（JA/EN）を作成してください。" `
                "組み合わせ：$($c1.Ja) × $($c2.Ja) / 話題：$tp" 850
        }
    }
}

# 4. Q001..Q072 (72 jobs): Regional Chain Quest Letters (6 cultures x 4 seasons x 3 scales)
$seasons = @("春","夏","秋","冬")
$scales = @("小規模・日常支援依頼","中規模・技術＆物資共同事業","大規模・国際連帯プロジェクト")
$qNum = 0
foreach ($c in $cultures) {
    foreach ($se in $seasons) {
        foreach ($sc in $scales) {
            $qNum++
            Add-Job ("Q{0:D3}_ChainQuest_{1}" -f $qNum, $c.Key) "chain_quest_letters" "lore" `
                "連鎖文化依頼の導入レター・中間経過報告・達成祝辞・辞退時フォロー文の4点セット（JA/EN）を作成してください。" `
                "依頼元：$($c.Ja)（$($c.Nation)／首都：$($c.Capital)） / 季節：$se / 規模：$sc" 950
        }
    }
}

# 5. T001..T060 (60 jobs): 6 cultures x 10 items Artisan Commentary & Care Guide
$itemSlots = @("代表建築1（居住・灯火）","代表建築2（工房・設備）","代表建築3（保管・流通）","代表建築4（防衛・記念）","近接武器","射撃武器","防具・外套","頭部装備・装飾","名物交易品1（基礎資材系）","名物交易品2（工芸・医薬系）")
$tNum = 0
foreach ($c in $cultures) {
    foreach ($sl in $itemSlots) {
        $tNum++
        Add-Job ("T{0:D3}_ArtisanNote_{1}" -f $tNum, $c.Key) "item_artisan_notes" "lore" `
            "文化図鑑および商隊トーク用の職人解説（歴史的背景・手入れ方法・贈答マナー、JA/EN）を作成してください。" `
            "文化：$($c.Ja) / 品目枠：$sl" 800
    }
}

# 6. X001..X062 (62 jobs): 16 Xenotypes lifestyle (32) + 18 Royal Titles investiture (18) + 12 4-DLC/Mixed special letters (12)
$xenos = @(
    "星墓の民（Starmound）","鉄樹の民（Irontree）","炉の氏族（Forge）","白冠の獣侯（Whitecrown）",
    "潮環の民（Tidering）","空標の民（Skymark）","星墓・星暦守（ArchiveKeeper）","鉄樹・樹冠歩み（CanopyStrider）",
    "炉・耐熱工匠（ThermalColossus）","白冠・聖癒者（SereneHealer）","潮環・深潜士（TideDiver）","空標・風乗り（HorizonPathfinder）",
    "浄化生態士（BioPurifier）","辺境踏査者（FrontierExplorer）","災禍防人（CataclysmVanguard）","六文化混成子（SphereHybrid）"
)
$xNum = 0
foreach ($xn in $xenos) {
    $xNum++
    Add-Job ("X{0:D3}_XenoDaily" -f $xNum) "xenotype_lifestyle" "lore" `
        "異種族『$xn』の日常習慣・好みの食事・得意な役割と注意点（強みと代償のバランス描写、JA/EN）を作成してください。" `
        "異種族：$xn / 視点：日常と暮らし" 800
    $xNum++
    Add-Job ("X{0:D3}_XenoImpression" -f $xNum) "xenotype_lifestyle" "lore" `
        "他文化の旅人から見た異種族『$xn』の第一印象と、長く暮らして気づく長所（JA/EN）を作成してください。" `
        "異種族：$xn / 視点：異文化からの眼差し" 800
}
$titleRanks = @("第1階級（初位・実務官）","第2階級（中位・地域代官）","第3階級（高位・評議会代表）")
foreach ($c in $cultures) {
    foreach ($tr in $titleRanks) {
        $xNum++
        Add-Job ("X{0:D3}_Title_{1}" -f $xNum, $c.Key) "royal_title_ceremony" "lore" `
            "Royalty 連携の六国家爵位叙任式辞と勅許支援ドロップ通達文（JA/EN）を作成してください。" `
            "授与国：$($c.Ja)（$($c.Nation)） / 階級：$tr" 800
    }
}
$specialEvents = @(
    "Royalty：六国合同儀礼使節の来訪","Royalty：非帝国ルートでの独立名誉授与式",
    "Ideology：六文化合同の収穫感謝祭","Ideology：遺伝子倫理をめぐる穏やかな公開討論会",
    "Biotech：コロニー初の異文化混成児誕生祝い","Biotech：遺伝子バンク共同寄託プロジェクト",
    "Odyssey：軌道リレーからの古代継承圏信号受信","Odyssey：古代遺跡調査隊の無事帰還報告",
    "混成都市：六文化屋台通りの一夜限りの夜市","混成都市：多拠点委任ネットワーク全線開通記念",
    "リラ特別書簡：5年目（300日目）の静かな祝福","リラ特別書簡：10年目（600日目）の世代継承記念"
)
foreach ($se in $specialEvents) {
    $xNum++
    Add-Job ("X{0:D3}_SpecialEvent" -f $xNum) "special_dlc_letters" "lore" `
        "特別イベント『$se』のゲーム内レター本文（JA/EN・温かく記憶に残る筆致）を作成してください。" `
        "イベント：$se" 850
}

$queueObj = [pscustomobject]@{
    BatchId   = "local-strata-batch7-20261216"
    CreatedAt = (Get-Date).ToString("o")
    TotalJobs = $jobs.Count
    Jobs      = $jobs
}
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH7_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
