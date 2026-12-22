[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch11-20261218"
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

function Add-Job([string]$id, [string]$category, [string]$mode, [string]$task, [string]$refText, [int]$maxTokens = 800) {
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

# 1. RE001..RE120 (120 jobs): 6 Cultures x 4 Seasons x 5 Weather & Natural Phenomena Flavor Letters
$seasons = @("春","夏","秋","冬")
$phenomena = @("穏やかな星明かり・彩雲の夜","季節風と地域の香り","長雨・恵みの水気","寒波・霜夜の備え","移り変わりの吉兆現象")
$n1 = 0
foreach ($c in $cultures) {
    foreach ($se in $seasons) {
        foreach ($ph in $phenomena) {
            $n1++
            Add-Job ("RE{0:D3}_Weather_{1}" -f $n1, $c.Key) "seasonal_weather_flavor" "lore" `
                "季節の自然現象レターと入植者の短い心情・生活メモ（JA/EN）を作成してください。" `
                "地域文化：$($c.Ja)（$($c.Capital)） / 季節：$se / 現象：$ph" 780
        }
    }
}

# 2. AN001..AN096 (96 jobs): 6 Cultures x 16 Livestock, Pack Animals & Wildlife Lore
$animalScenes = @(
    "運搬動物キャラバンの頼もしい活躍","厳冬期の家畜小屋の温もり","春の新生仔の誕生祝い","長老が語る古い名付けの習わし",
    "毛刈り・乳搾りの収穫日","辺境偵察に同行する賢い相棒","負傷動物の手厚い看護","都市市場での名馬・優良家畜の競り",
    "農園の害獣を追う番犬の夜警","季節の渡り鳥と空の観測","湿地・水辺に棲む固有野生動物","山岳鉱脈周辺の頑丈な荷役獣",
    "子どもと幼獣のほほえましい絆","祭典パレードを飾る礼装の動物","老いた愛獣の静かな見送り","他文化へ贈る優良種畜の交換"
)
$n2 = 0
foreach ($c in $cultures) {
    foreach ($as in $animalScenes) {
        $n2++
        Add-Job ("AN{0:D3}_Animal_{1}" -f $n2, $c.Key) "colony_animals_lore" "lore" `
            "継承圏の動物・家畜・運搬獣に関する温かい日常記録と飼育メモ（JA/EN）を作成してください。" `
            "文化圏：$($c.Ja) / テーマ：$as" 760
    }
}

# 3. RS001..RS108 (108 jobs): 18 Research Tracks x 6 Milestones
$researchTracks = @(
    "星墓基礎技術","鉄樹基礎技術","炉基礎技術","白冠基礎技術","潮環基礎技術","空標基礎技術",
    "協働：沿岸斥候装備","協働：射撃陣地補強","協働：重鍛造要塞扉","協働：観測哨戒塔","協働：浄化培養槽","協働：応急修復防壁",
    "還元群対策：センサー掃討","還元群対策：白化膜中和","還元群対策：鉱物殻破砕","還元群対策：共鳴妨害","還元群対策：封鎖陣設計","還元群対策：共同防衛規約"
)
$resScenes = @("研究着手時の仮説ノート","50%中間発見メモ","研究完了の祝賀レター","現場職人による実用レビュー","他国学者からの照会手紙","次世代への入門教科書解説")
$n3 = 0
foreach ($rt in $researchTracks) {
    foreach ($rs in $resScenes) {
        $n3++
        Add-Job ("RS{0:D3}_Research" -f $n3) "research_chronicle" "lore" `
            "研究プロジェクト『$rt』の現場記録・完了レター・学問メモ（JA/EN）を作成してください。" `
            "研究題目：$rt / 場面：$rs" 780
    }
}

# 4. MD001..MD120 (120 jobs): 6 Cultures x 20 Medical, Herbal & Mental Care Stories
$medTopics = @(
    "伝統薬草の調合レシピ","戦傷の迅速な応急処置","難手術の成功と感謝","季節疫病の予防と隔離作法","産婆と新生命の健やかな誕生",
    "不眠と心労を癒やす静養室","寒冷凍傷の温熱治療","熱中症と脱水への水務対策","義肢・補助具のリハビリ指導","老いた開拓者への穏やかな緩和ケア",
    "移動診療団の辺境巡回日誌","白冠聖堂との医学書交換","薬草園の栽培と乾燥保存","清潔な手術室の設備リンク設計","子どもたちの定期健康診断",
    "避難民の栄養回復献立","毒傷・感染症への解毒手順","心理カウンセリングと語り合いの夜","戦場衛生兵の携行薬箱","若手医師への実技伝授"
)
$n4 = 0
foreach ($c in $cultures) {
    foreach ($mt in $medTopics) {
        $n4++
        Add-Job ("MD{0:D3}_Medical_{1}" -f $n4, $c.Key) "medical_care_stories" "lore" `
            "コロニー医療・薬学・心のケアに関する誠実で温かい記録（JA/EN）を作成してください。" `
            "文化圏：$($c.Ja) / 医療テーマ：$mt" 760
    }
}

# 5. CR001..CR156 (156 jobs): 6 Cultures x 26 Craft Workshop & Masterpiece Moments
$n5 = 0
foreach ($c in $cultures) {
    for ($cw = 1; $cw -le 26; $cw++) {
        $n5++
        $focus = @("鍛造・金属加工","裁縫・防具仕立て","石工・彫刻意匠","木工・家具製作","精密機械・部品組立","調理・醸造・保存食","建築・施設リンク工夫","道具修繕・手入れ","傑作完成の瞬間","異文化技法の融合","若手工匠の初作品","特注発注品の検品","街の工房の日常風景")[($cw - 1) % 13]
        Add-Job ("CR{0:D3}_Craft_{1}_{2:D2}" -f $n5, $c.Key, $cw) "workshop_craft_episodes" "lore" `
            "$($c.Ja)の工房で生まれるものづくりエピソード #$cw（作業の工夫・傑作銘文例・職人のひと言、JA/EN）を作成してください。" `
            "文化：$($c.Ja) / 領域：$focus / 連番：#$cw" 760
    }
}

$queueObj = [pscustomobject]@{
    BatchId   = "local-strata-batch11-20261218"
    CreatedAt = (Get-Date).ToString("o")
    TotalJobs = $jobs.Count
    Jobs      = $jobs
}
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH11_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
