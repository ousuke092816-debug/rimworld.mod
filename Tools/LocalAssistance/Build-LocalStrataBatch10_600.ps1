[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch10-20261217"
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

# 1. GB001..GB150 (150 jobs): 300-Gene Browser Practical Xenotype Prototyping Recipes (6 cultures x 25 roles)
$buildRoles = @(
    "夜間警備員","長距離キャラバン隊員","高速研究員","精密鍛冶職人","外科・救急医師",
    "厳寒地開拓者","酷暑・砂漠開拓者","湿地・沿岸開拓者","森の林務・農耕師","地下採掘スペシャリスト",
    "外交使節・交渉官","芸術家・彫刻師","建築・要塞工兵","動物の調教師","調理・保存食職人",
    "重装前衛タンク","遠距離狙撃手","機動力スカウト","精神安定リーダー","長寿・世代の語り部",
    "少食・省燃費開拓民","高速治癒サポーター","異文化混成バランス型","多拠点委任拠点長","辺境還元群対策隊員"
)
$g1 = 0
foreach ($c in $cultures) {
    foreach ($br in $buildRoles) {
        $g1++
        Add-Job ("GB{0:D3}_GeneBuild_{1}" -f $g1, $c.Key) "gene_browser_recipes" "lore" `
            "300遺伝子ブラウザ＆ゼノタイプ試作台用の実用ビルド解説（構成方針・強み・運用上の代償・推奨代謝 -2..0 設計メモ、JA/EN）を作成してください。" `
            "ベース文化：$($c.Ja) / 目的ビルド：$br" 800
    }
}

# 2. SW001..SW120 (120 jobs): 24 Cities x 5 Swarm Defense & Liberation Dispatches
$swScenes = @("辺境センサー初兆候警報","還元群先遣隊による包囲戦況報告","プレイヤー空輸救援物資の到着速報","包囲突破・都市解放祝賀レター","白化膜浄化・都市復興完了報告")
$g2 = 0
foreach ($ct in $cities24) {
    foreach ($ss in $swScenes) {
        $g2++
        Add-Job ("SW{0:D3}_Defense_{1}" -f $g2, ($ct[0] -replace '-','_')) "city_swarm_defense" "lore" `
            "都市防衛・救援作戦 UI＆レター用の迫真かつ節度ある通信文（ホラー禁止、JA/EN）を作成してください。" `
            "対象都市：$($ct[1]) / 戦況段階：$ss" 780
    }
}

# 3. DL001..DL120 (120 jobs): Multi-Colony Delegated Outpost Seasonal & Multi-Year Reports (5 specialties x 4 seasons x 6 phases)
$outposts = @("農業拠点（辺境農園）","採掘拠点（稜線鉱山）","鍛造拠点（渓谷工房）","交易拠点（街道宿場）","医薬拠点（白嶺療養所）")
$seasons = @("春","夏","秋","冬")
$dlPhases = @("設立初年度・立ち上げ期","2年目・補給網安定期","3年目・Tier 2 拡張期","4年目・危機克服期","5年目・Tier 3 完成期","長期定住・次世代引継期")
$g3 = 0
foreach ($op in $outposts) {
    foreach ($se in $seasons) {
        foreach ($dp in $dlPhases) {
            $g3++
            Add-Job ("DL{0:D3}_OutpostReport" -f $g3) "delegated_seasonal_reports" "lore" `
                "多拠点委任ダッシュボード＆定期産出便に添えられる拠点長の季節定例報告書（JA/EN）を作成してください。" `
                "専門拠点：$op / 季節：$se / 運用期：$dp" 780
        }
    }
}

# 4. CH001..CH120 (120 jobs): Storyteller Lira 10-Year Long-Term Chronicle Letters (10 years x 4 seasons x 3 city tiers)
$cityStages = @("L1開拓村","L2-L3中核都市","L4大継承都市")
$g4 = 0
for ($yr = 1; $yr -le 10; $yr++) {
    foreach ($se in $seasons) {
        foreach ($cs in $cityStages) {
            $g4++
            Add-Job ("CH{0:D3}_LiraY{1:D2}" -f $g4, $yr) "lira_10year_letters" "lore" `
                "ストーリーテラー《リラ・継ぎ手》による、理不尽な破滅ではなく記憶と歳月を紡ぐ季節書簡（JA/EN 各180字前後）を作成してください。" `
                "開拓年次：${yr}年目 / 季節：$se / プレイヤー拠点規模：$cs" 780
        }
    }
}

# 5. QA001..QA090 (90 jobs): In-Game Codex Tips & 19-Screen UI Mastery Mini-Guides (90 topics)
$g5 = 0
for ($tp = 1; $tp -le 90; $tp++) {
    $g5++
    $bucket = @("序盤サバイバル＆8シナリオ活用","6国家外交＆6x6マトリクス","24都市訪問＆地区交易","300遺伝子＆16異種族設計","多拠点委任＆補給ルート","還元群4段階＆六国共同防戦","裏切り調査＆占領・退避管理","世代継承＆《この星の家》到達","4DLC自動連携＆0-DLC安全運用")[($tp - 1) % 9]
    Add-Job ("QA{0:D3}_CodexTip_{1:D2}" -f $g5, $tp) "ingame_tips_encyclopedia" "lore" `
        "ゲーム内ヘルプ・ローディング画面・ガイド図鑑用の実用的な一言ヒント＆ミニ解説 #$tp（JA/EN）を作成してください。" `
        "カテゴリ：$bucket / ヒント番号：#$tp（重複せず具体的な運用コツを書くこと）" 720
}

$queueObj = [pscustomobject]@{
    BatchId   = "local-strata-batch10-20261217"
    CreatedAt = (Get-Date).ToString("o")
    TotalJobs = $jobs.Count
    Jobs      = $jobs
}
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH10_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
