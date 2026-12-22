[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch6-20261216"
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

function Add-Job([string]$id, [string]$category, [string]$mode, [string]$task, [string]$refText, [int]$maxTokens = 950) {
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
    @("starmound-1","星墓・石標村（Tier 1）","starmound"), @("starmound-2","星墓・拓本町（Tier 2）","starmound"),
    @("starmound-3","星墓・静廊市（Tier 3）","starmound"), @("starmound-4","星墓首都・第一碑庭（Tier 4）","starmound"),
    @("irontree-1","鉄樹・苗床村（Tier 1）","irontree"),  @("irontree-2","鉄樹・枝渡町（Tier 2）","irontree"),
    @("irontree-3","鉄樹・樹冠市（Tier 3）","irontree"),  @("irontree-4","鉄樹首都・万根の庭（Tier 4）","irontree"),
    @("forge-1","炉・鉱床村（Tier 1）","forge"),          @("forge-2","炉・鍛造町（Tier 2）","forge"),
    @("forge-3","炉・工廠市（Tier 3）","forge"),          @("forge-4","炉首都・千炉環（Tier 4）","forge"),
    @("whitecrown-1","白冠・角旗村（Tier 1）","whitecrown"), @("whitecrown-2","白冠・街道町（Tier 2）","whitecrown"),
    @("whitecrown-3","白冠・城塞市（Tier 3）","whitecrown"), @("whitecrown-4","白冠首都・白冠の座（Tier 4）","whitecrown"),
    @("tidering-1","潮環・水取村（Tier 1）","tidering"),  @("tidering-2","潮環・配水町（Tier 2）","tidering"),
    @("tidering-3","潮環・浄水市（Tier 3）","tidering"),  @("tidering-4","潮環首都・分水の都（Tier 4）","tidering"),
    @("skymark-1","空標・遠見村（Tier 1）","skymark"),    @("skymark-2","空標・中継町（Tier 2）","skymark"),
    @("skymark-3","空標・観測市（Tier 3）","skymark"),    @("skymark-4","空標首都・灯群台（Tier 4）","skymark")
)

# 1. G001..G120 (120 jobs): Sphere Gazette 5-day newspaper editions (6 cultures x 4 seasons x 5 themes)
$seasons = @("春（Aprimay）","夏（Jugust）","秋（Septober）","冬（Decembary）")
$gThemes = @("通商と特注市況","六国家外交と条約","季節祭と文化交流","辺境の還元群動向","市民の暮らしと工芸")
$gNum = 0
foreach ($c in $cultures) {
    foreach ($se in $seasons) {
        foreach ($th in $gThemes) {
            $gNum++
            $id = ("G{0:D3}_{1}" -f $gNum, $c.Key)
            Add-Job $id "sphere_gazette" "lore" `
                "世界新聞『継承圏報知』の記事ドラフト（日英の見出し・リード文・本文200字前後・《リラ・継ぎ手》の余白手記2行）を作成してください。" `
                "主役文化：$($c.Ja)（$($c.Nation)／首都：$($c.Capital)） / 季節：$se / テーマ：$th" 900
        }
    }
}

# 2. N001..N090 (90 jobs): #7 Intrigue & Betrayal (6 nations x 5 acts x 3 phases)
$acts = @("援軍の無断撤回","敵対国との秘密協定","輸出品の横流し","通行権の軍事悪用","国境都市の寝返り工作")
$iPhases = @("兆候ニュース（不審な噂・真偽未確定）","調査完了：事実確定報告書＆3択決議（抗議/制裁/黙認）本文","調査完了：誤情報（冤罪）判明＆訂正謝罪レター")
$nNum = 0
foreach ($c in $cultures) {
    foreach ($act in $acts) {
        foreach ($ph in $iPhases) {
            $nNum++
            $id = ("N{0:D3}_{1}" -f $nNum, $c.Key)
            Add-Job $id "intrigue_betrayal" "lore" `
                "秘密工作・裏切り調査局 UI 用の自然なゲーム内文書ドラフト（JA/EN タイトル・本文・選択肢の予想影響メモ）を作成してください。" `
                "対象国家：$($c.Ja)（$($c.Nation)） / 手口：$act / 段階：$ph" 900
        }
    }
}

# 3. O001..O072 (72 jobs): #8 Occupation & Evacuation (24 cities x 3 governance policies)
$policies = @("現地自治（文化尊重・低反乱）","共同行政（復興重視・均衡型）","直接統治（高生産・守備摩擦）")
$oNum = 0
foreach ($ct in $cities24) {
    foreach ($pol in $policies) {
        $oNum++
        $id = ("O{0:D3}_{1}" -f $oNum, ($ct[0] -replace '-','_'))
        Add-Job $id "occupation_evacuation" "lore" `
            "占領・暫定保護下の都市統治レポート（元文化を尊重した住民の声・反乱兆候理由・復興支援完了メッセージ・外交返還または奪還時の帰還メッセージ、JA/EN）を作成してください。" `
            "対象都市：$($ct[1])（元文化キー：$($ct[2])） / 統治方針：$pol" 900
    }
}

# 4. D001..D075 (75 jobs): #9 Delegated Roster & 3-Choice Crisis (5 specialties x 3 crises x 5 variations)
$specs = @("農業拠点（穀物・保存食）","採掘拠点（スチール・鉱石）","鍛造拠点（部品・工具）","交易宿場（シルバー・中継）","医薬療養所（薬草・医薬品）")
$crKinds = @("敵襲・還元群偵察接近","冬季補給路途絶","疫病・衛生危機")
$dNum = 0
foreach ($sp in $specs) {
    foreach ($ck in $crKinds) {
        for ($v = 1; $v -le 5; $v++) {
            $dNum++
            $id = ("D{0:D3}_Crisis_v{1}" -f $dNum, $v)
            Add-Job $id "delegated_crisis" "lore" `
                "委任拠点の3択戦略危機イベント（警報レター＋案A現地防衛/案B緊急空輸救援/案C安全退避それぞれの結末メッセージ、JA/EN）を作成してください。" `
                "委任拠点専門：$sp / 危機種：$ck / バリエーション：#$v（既出と異なる状況描写にすること）" 900
        }
    }
}

# 5. S001..S064 (64 jobs): #11 Swarm 4-Stage & 8 Bio-Mineral Units Encyclopedia + Joint Defense Dispatches
$swarmUnits = @("滑走体（Glider）","摂取体（Ingestor）","膜盾体（MembraneShield）","圧噴体（PressureSpitter）","硬化殻体（HardenedShell）","担送体（Carrier）","節指揮体（NodeCommander）","大還元床（GreatReductionBed）")
$obsTiers = @("調査25%：初見の生態観察","調査50%：構造・鉱物殻の分析","調査75%：行動パターンと弱点","調査100%：完全対策マニュアル")
$sNum = 0
foreach ($u in $swarmUnits) {
    foreach ($ot in $obsTiers) {
        $sNum++
        $id = ("S{0:D3}_UnitObs" -f $sNum)
        Add-Job $id "swarm_codex" "lore" `
            "還元群司令部の生態図鑑エントリ（JA/EN 観察記録と実戦対策ヒント。ホラー表現を避け、静謐な鉱物・生体回収生態系として描写）を作成してください。" `
            "対象：$u / 調査段階：$ot" 900
    }
}
$stages = @("第1段階：微弱兆候期","第2段階：辺境局地発生期","第3段階：地域侵蝕危機","第4段階：大還元床活性化")
foreach ($c in $cultures) {
    foreach ($st in $stages) {
        $sNum++
        $id = ("S{0:D3}_Joint_{1}" -f $sNum, $c.Key)
        Add-Job $id "swarm_joint_defense" "lore" `
            "六国共同防戦作戦における各国からの通信文・戦果報告（JA/EN）を作成してください。" `
            "発信国：$($c.Ja)（$($c.Nation)） / 還元群フェーズ：$st" 850
    }
}
$swarmTechs = @("広域センサー掃討","白化膜の中和処理","鉱物殻破砕弾","共鳴結晶ジャミング","体液輸送路遮断","辺境避難誘導網","大還元床封鎖陣","六国共同防衛通信規約")
foreach ($stTech in $swarmTechs) {
    $sNum++
    $id = ("S{0:D3}_TechReport" -f $sNum)
    Add-Job $id "swarm_tech" "lore" `
        "還元群対策技術『$stTech』の現場運用報告書と研究完了メッセージ（JA/EN）を作成してください。" `
        "対策技術：$stTech" 850
}

# 6. E001..E072 (72 jobs): #13 City District Encounters (24 cities x 2) + Cultural Guest Specialists (6 cultures x 4)
$eNum = 0
foreach ($ct in $cities24) {
    for ($ev = 1; $ev -le 2; $ev++) {
        $eNum++
        $id = ("E{0:D3}_CityEnc_{1}_v{2}" -f $eNum, ($ct[0] -replace '-','_'), $ev)
        Add-Job $id "district_encounter" "lore" `
            "都市地区訪問時の3択文化交流イベント（題名・情景描写・案1深く参加/案2噂と市況聴取/案3旅日記記録の3択と結末、JA/EN）を作成してください。" `
            "訪問都市：$($ct[1]) / イベント枠：#$ev" 950
    }
}
$guestPhases = @("到着時の挨拶と抱負","滞在5日目：お土産・支援資材ドロップポッド添え状","滞在中の工房・診療所エピソード","10日目契約満了：別れの手紙と再訪の約束")
foreach ($c in $cultures) {
    foreach ($gp in $guestPhases) {
        $eNum++
        $id = ("E{0:D3}_Guest_{1}" -f $eNum, $c.Key)
        Add-Job $id "cultural_guest" "lore" `
            "$($c.Ja)の短期客員協力者による温かい書簡・滞在記録（JA/EN）を作成してください。" `
            "出身文化：$($c.Ja)（$($c.Capital)） / 場面：$gp" 850
    }
}

# 7. L001..L060 (60 jobs): #3 & #12 Home on This World Charter + Generational Legacy Milestones
$charters = @("相互扶助条項","開かれた記録条項","平和工芸条項","鉄樹共生条項","潮環航路条項","空標見張り条項")
$cForms = @("式典での朗読演説","記念碑への短い刻文（JA/EN）","次世代の子供たちへの解説手紙")
$lNum = 0
foreach ($ch in $charters) {
    foreach ($cf in $cForms) {
        $lNum++
        $id = ("L{0:D3}_Charter" -f $lNum)
        Add-Job $id "home_charter" "lore" `
            "《この星の家》共同体憲章『$ch』に関する式典・記念碑テキスト（JA/EN）を作成してください。" `
            "憲章条項：$ch / 形式：$cf" 850
    }
}
$milestones = @("第一世代・開拓初日の誓い","初めての冬を越えた夜","この星で最初の子供が誕生","世代を繋ぐ結婚式典","熟練職人から次世代への技の継承","自都市がL4大継承都市へ昇格","創設者への静かな追悼碑文")
foreach ($c in $cultures) {
    foreach ($ms in $milestones) {
        $lNum++
        $id = ("L{0:D3}_Legacy_{1}" -f $lNum, $c.Key)
        Add-Job $id "generational_legacy" "lore" `
            "『開拓世代記・継承アーカイブ』に刻まれる年代記エントリと追悼・祝辞フレーバー（JA/EN）を作成してください。" `
            "中心文化：$($c.Ja) / 世代の節目：$ms" 850
    }
}

# 8. H001..H047 (47 jobs): #10 16 Custom Anime Hairstyles (16) + 8 Scenarios Diaries (16) + #14 Presets/DLC Guides (15)
$hairs = @(
    "H01_Starmound_Female（星墓・司書の長髪三つ編み）","H02_Starmound_Male（星墓・観測士の整ったショート）",
    "H03_Irontree_Female（鉄樹・森守りの編み込みお団子）","H04_Irontree_Male（鉄樹・林冠斥候のウルフカット）",
    "H05_Forge_Female（炉・工匠の高めポニーテール）","H06_Forge_Male（炉・技師の精悍スパイキー）",
    "H07_Whitecrown_Female（白冠・聖堂医の優雅ハーフアップ）","H08_Whitecrown_Male（白冠・外交官のセンター分け）",
    "H09_Tidering_Female（潮環・航海士の外ハネボブ）","H10_Tidering_Male（潮環・操舵手のレイヤーショート）",
    "H11_Skymark_Female（空標・風塔見張り手のツインテール）","H12_Skymark_Male（空標・飛空士のアシメショート）",
    "H13_Sphere_BraidCrown（継承圏・儀礼編み込み冠）","H14_Sphere_ShortBob（継承圏・汎用清潔ボブ）",
    "H15_Sphere_LongTied（継承圏・長髪低め一つ結び）","H16_Sphere_FluffyCurls（継承圏・ふんわりカール）"
)
$hNum = 0
foreach ($hr in $hairs) {
    $hNum++
    $id = ("H{0:D3}_HairDef" -f $hNum)
    Add-Job $id "hair_defs_ja_en" "translation" `
        "RimWorld 1.7 HairDef 用の日英 label・短い説明文・文化美容メモ（DefInjected XML 草案付き）を作成してください。" `
        "髪型：$hr" 750
}
$scenarios = @("星墓の記録隊（4人）","鉄樹の苗守団（5人）","炉の開拓工匠（4人）","白冠の辺境使節（5人）","潮環の分水開拓団（4人）","空標の遠見観測隊（4人）","六文化混成開拓団（8人）","辺境再起の旅人たち（6人）")
foreach ($sc in $scenarios) {
    $hNum++
    Add-Job ("H{0:D3}_ScenDay1" -f $hNum) "scenario_diary" "lore" `
        "開始シナリオ『$sc』の到着1日目の導入レター・開拓日記（JA/EN）を作成してください。" `
        "シナリオ：$sc / 時点：到着1日目" 850
    $hNum++
    Add-Job ("H{0:D3}_ScenDay30" -f $hNum) "scenario_diary" "lore" `
        "開始シナリオ『$sc』の開拓30日目の振り返りレター・《リラ・継ぎ手》からの添え書き（JA/EN）を作成してください。" `
        "シナリオ：$sc / 時点：30日目" 850
}
$guideTopics = @(
    "プリセット：長期定住・穏やか（PeacefulSettlement）推奨プレイヤー像",
    "プリセット：継承圏 標準（StandardSphere）推奨プレイヤー像",
    "プリセット：辺境開拓・厳格（FrontierHard）推奨プレイヤー像",
    "世界モード：継承圏中心 vs バニラ併用の選び方",
    "0-DLC Base 単体で遊ぶときのフル体験ガイド",
    "Royalty 導入時の六国家爵位＆勅許連携ガイド",
    "Ideology 導入時の6文化思想＆季節祭典ガイド",
    "Biotech 導入時の300遺伝子ブラウザ＆16異種族活用ガイド",
    "Odyssey 導入時の軌道リレー＆古代遺跡連携ガイド",
    "多拠点委任ダッシュボード＆5専門の効率的運用ガイド",
    "六国家条約（18枠）＆合同評議会の戦略活用ガイド",
    "都市地区訪問＆特注発注端末の賢い交易ガイド",
    "秘密工作・裏切り調査局で冤罪を防ぎ同盟を守るコツ",
    "占領都市の元文化尊重と自拠点の優先退避の備え方",
    "《この星の家》5段階到達に向けた長期ロードマップ"
)
foreach ($gt in $guideTopics) {
    $hNum++
    Add-Job ("H{0:D3}_CodexGuide" -f $hNum) "ingame_codex_guide" "lore" `
        "ゲーム内ガイド図鑑・設定ハブ用のわかりやすい解説カード（JA/EN 各250字以内）を作成してください。" `
        "解説テーマ：$gt" 800
}

$queueObj = [pscustomobject]@{
    BatchId   = "local-strata-batch6-20261216"
    CreatedAt = (Get-Date).ToString("o")
    TotalJobs = $jobs.Count
    Jobs      = $jobs
}
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH6_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
