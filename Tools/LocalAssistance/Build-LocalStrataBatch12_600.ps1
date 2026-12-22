[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch12-20261218"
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

# 1. HI001..HI120 (120 jobs): Canonical Sphere History Archive (6 cultures x 20 historical eras)
$eras = @(
    "初代降下と最初の野営地","首都の定礎と名付け","最初の厳冬と相互扶助","他文化との初接触","最初の通商路開通",
    "大干ばつ・飢饉の克服","伝統建築様式の確立","代表武器・防具の誕生","固有の遺伝子適応の歩み","隣国との国境紛争と和解",
    "最初の二国間平和条約","大図書館・記録庫の創設","疫病克服と公衆衛生改革","海上・空路・街道網の整備","六国家合同評議会の前身",
    "還元群の初観測と驚愕","辺境都市防衛戦の英雄たち","協働技術交流の幕開け","次世代憲章の草案議論","現代・新しい開拓者への期待"
)
$n1 = 0
foreach ($c in $cultures) {
    foreach ($er in $eras) {
        $n1++
        Add-Job ("HI{0:D3}_History_{1}" -f $n1, $c.Key) "canonical_history" "lore" `
            "『継承圏 正史アーカイブ』の歴史記事（時代背景・史実風本文200字・現代に残る教訓、JA/EN）を作成してください。" `
            "国家：$($c.Ja)（$($c.Nation)／首都：$($c.Capital)） / 歴史項目：$er" 800
    }
}

# 2. PL001..PL120 (120 jobs): Grand Council 4 Decrees x 6 Nations x 5 Political Perspectives
$decrees = @("全土通商振興令","還元群共同包囲網","文化遺産保護憲章","辺境・難民復興基金")
$angles = @("議場での提案演説","賛成派代表の討論","慎重派の懸念と修正提案","採択後の一般市民の反応","施行15日後の実益レポート")
$n2 = 0
foreach ($dc in $decrees) {
    foreach ($c in $cultures) {
        foreach ($ag in $angles) {
            $n2++
            Add-Job ("PL{0:D3}_Council_{1}" -f $n2, $c.Key) "grand_council_politics" "lore" `
                "六国家合同評議会における決議『$dc』に関する政治記録・報道（JA/EN）を作成してください。" `
                "決議：$dc / 発言国：$($c.Ja)（$($c.Nation)） / 視点：$ag" 780
        }
    }
}

# 3. ST001..ST120 (120 jobs): 8 Start Scenarios x 15 Long-Term Narrative Beats
$scenarios = @("星墓の記録隊（4人）","鉄樹の苗守団（5人）","炉の開拓工匠（4人）","白冠の辺境使節（5人）","潮環の分水開拓団（4人）","空標の遠見観測隊（4人）","六文化混成開拓団（8人）","辺境再起の旅人たち（6人）")
$beats = @(
    "着陸初夜の語らい","15日目・最初の屋根と炉","45日目・最初の収穫","60日目・初冬の試練","1年目末・記念日の乾杯",
    "初の都市地区訪問の感動","初の二国間条約締結","初の委任拠点開設","還元群初襲撃を退けた夜","初の協働傑作完成",
    "L3中核都市昇格の祝辞","次世代の誕生と未来の誓い","L4大継承都市の威容","《この星の家》式典当日の手記","到達後・10年目の静かな余韻"
)
$n3 = 0
foreach ($sc in $scenarios) {
    foreach ($bt in $beats) {
        $n3++
        Add-Job ("ST{0:D3}_ScenArc" -f $n3) "scenario_narrative_arcs" "lore" `
            "シナリオ『$sc』固有の長期物語イベント本文（JA/EN）を作成してください。" `
            "開始シナリオ：$sc / 物語の節目：$bt" 780
    }
}

# 4. GN001..GN120 (120 jobs): Biotech/Ideology Gene Ethics & Coexistence Dialogues (120 items)
$ethicsThemes = @(
    "医療目的の遺伝子治療への合意","代謝負担（強みと代償）への誠実な説明","異文化混成児の健やかな成長","強制改変を禁じる倫理憲章",
    "環境適応遺伝子と開拓の安全","長寿と世代交代のバランス","遺伝子バンクの公共管理","六国間の遺伝子技術共有ルール",
    "自然体で生きる住民への敬意","農業・医療職能の遺伝子支援","若者の自己選択権の尊重","未来世代への責任を語る討論"
)
$n4 = 0
for ($gi = 0; $gi -lt 120; $gi++) {
    $n4++
    $c = $cultures[$gi % 6]
    $th = $ethicsThemes[($gi / 6) % 12]
    Add-Job ("GN{0:D3}_GeneEthics_{1}" -f $n4, $c.Key) "gene_ethics_dialogues" "lore" `
        "Biotech＆Ideology連携用の穏やかで思慮深い『遺伝子倫理と共存』対話・公開討論テキスト（JA/EN）を作成してください。" `
        "主役文化：$($c.Ja) / テーマ：$th / 連番：#$n4" 780
}

# 5. EP001..EP120 (120 jobs): Post-"Home on This World" Epilogues (6 cultures x 4 specializations x 5 epilogues)
$citySpecs = @("交易ハブ","学術・研究都市","医療・避難聖域","文化工芸工房")
$epScenes = @("六国代表からの到達祝賀書簡","街の広場の記念碑除幕式","次世代の子どもたちへの手紙","《リラ・継ぎ手》の最終章語らい","100年後の歴史家による回想録")
$n5 = 0
foreach ($c in $cultures) {
    foreach ($sp in $citySpecs) {
        foreach ($ep in $epScenes) {
            $n5++
            Add-Job ("EP{0:D3}_Epilogue_{1}" -f $n5, $c.Key) "home_world_epilogues" "lore" `
                "《この星の家》到達後に贈られる感動的な後日談・祝辞テキスト（JA/EN）を作成してください。" `
                "中心文化：$($c.Ja) / 自都市特化：$sp / 場面：$ep" 800
        }
    }
}

$queueObj = [pscustomobject]@{
    BatchId   = "local-strata-batch12-20261218"
    CreatedAt = (Get-Date).ToString("o")
    TotalJobs = $jobs.Count
    Jobs      = $jobs
}
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH12_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
