[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch8-20261217"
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

# 1. M001..M096 (96 jobs): #22 Refugee Asylum & Safe Return Stories (24 cities x 4 situations)
$refSituations = @("避難船団の到着嘆願書","一時庇護中の住民日記","友好都市への安全転送（Reroute）報告","故郷復興後の帰還感謝レター")
$mNum = 0
foreach ($ct in $cities24) {
    foreach ($rs in $refSituations) {
        $mNum++
        Add-Job ("M{0:D3}_Refugee_{1}" -f $mNum, ($ct[0] -replace '-','_')) "refugee_asylum" "lore" `
            "難民受入・人道支援センター UI 用の温かく誠実な住民書簡（JA/EN）を作成してください。" `
            "出身都市：$($ct[1]) / 場面：$rs" 800
    }
}

# 2. F001..F072 (72 jobs): #21 Cultural Festivals Calendar & Joint Celebrations (6 cultures x 4 seasons x 3 angles)
$seasons = @("春","夏","秋","冬")
$fAngles = @("祭典招待状と準備リスト","開催当日の情景と演目","閉幕後の他国使節からの礼状")
$fNum = 0
foreach ($c in $cultures) {
    foreach ($se in $seasons) {
        foreach ($fa in $fAngles) {
            $fNum++
            Add-Job ("F{0:D3}_Festival_{1}" -f $fNum, $c.Key) "festival_calendar" "lore" `
                "文化祭・六国合同祝祭プランナー UI 用のイベントテキスト（JA/EN）を作成してください。" `
                "主催文化：$($c.Ja)（$($c.Capital)） / 季節：$se / 種類：$fa" 800
        }
    }
}

# 3. K001..K072 (72 jobs): #23 Master-Apprentice Mentorship & Craft Graduation (6 cultures x 6 crafts x 2 phases)
$crafts = @("工芸・鍛造","医療・薬学","建築・石工","研究・記録","農林・園芸","外交・儀礼")
$kPhases = @("弟子入り初日の稽古と師匠の教え","免許皆伝式典の祝辞と次世代への贈る言葉")
$kNum = 0
foreach ($c in $cultures) {
    foreach ($cr in $crafts) {
        foreach ($kp in $kPhases) {
            $kNum++
            Add-Job ("K{0:D3}_Mentor_{1}" -f $kNum, $c.Key) "apprenticeship_bonds" "lore" `
                "『異文化の師弟・技の継承』UI 用の心温まる師弟エピソード＆式典レター（JA/EN）を作成してください。" `
                "文化：$($c.Ja) / 分野：$cr / 場面：$kp" 800
        }
    }
}

# 4. R001..R072 (72 jobs): #24 Six-Nation Public Offices & Non-Empire Royalty Permits (6 nations x 3 ranks x 4 docs)
$ranks = @("第1階級（実務官）","第2階級（地域代官）","第3階級（評議会代表）")
$rDocs = @("昇任推薦書","叙任宣誓と権限解説","勅許物資支援の通達","個人名誉と外交信用の分離解説")
$rNum = 0
foreach ($c in $cultures) {
    foreach ($rk in $ranks) {
        foreach ($rd in $rDocs) {
            $rNum++
            Add-Job ("R{0:D3}_Office_{1}" -f $rNum, $c.Key) "six_nation_office" "lore" `
                "非帝国 Royalty・六国家公的役職コンソール用の公式文書ドラフト（JA/EN）を作成してください。" `
                "国家：$($c.Ja)（$($c.Nation)） / 階級：$rk / 文書：$rd" 800
        }
    }
}

# 5. V001..V060 (60 jobs): #16 Caravan Routes & #25 Delegated Medical Triage & #26 Outpost Tier 1-3 Upgrades
$outposts = @("辺境農園（農業）","稜線鉱山（採掘）","渓谷工房（鍛造）","街道宿場（交易）","白嶺療養所（医薬）")
$vNum = 0
foreach ($op in $outposts) {
    foreach ($tier in @("Tier 1→2 施設拡張完了報告","Tier 2→3 本格拠点化完了報告","定期補給キャラバン到着・受領報告","季節疫病・トリアージ治療完了報告","医療保留症例の再調整・無事回復報告","冬季備蓄点検＆安全輸送マニュアル")) {
        $vNum++
        Add-Job ("V{0:D3}_OutpostLog" -f $vNum) "delegated_ops_logs" "lore" `
            "委任拠点の連絡局ログ・施設拡張・医療トリアージ・補給到着報告（JA/EN）を作成してください。" `
            "委任拠点：$op / 報告種別：$tier" 800
    }
}
foreach ($op in $outposts) {
    foreach ($cargo in @("保存食・穀物便","スチール・建材便","薬草・工業医薬品便","銀貨・交易精算便","冬支度・防寒被服便","緊急予備部品便")) {
        $vNum++
        Add-Job ("V{0:D3}_CaravanLog" -f $vNum) "caravan_supply_logs" "lore" `
            "キャラバン輸送ルート計画司令盤の運行記録・隊長の道中メモ（JA/EN）を作成してください。" `
            "目的地：$op / 積荷：$cargo" 750
    }
}

# 6. U001..U060 (60 jobs): #28 Odyssey Orbital Relay & Ancient Inheritance Ruins Surveys (6 cultures x 10 sites/logs)
$ruinThemes = @("古代継承ビーコン塔","埋没した六文化星図室","旧時代の水利制御室","結晶化された鉱物温室","軌道リレー地上受信局","初代開拓者の石碑倉庫","静謐な白化膜の古層跡","古代工匠の試作炉跡","未解読の六国憲章断片","軌道衛星からの残響通信")
$uNum = 0
foreach ($c in $cultures) {
    foreach ($rt in $ruinThemes) {
        $uNum++
        Add-Job ("U{0:D3}_OrbitalRuin_{1}" -f $uNum, $c.Key) "orbital_ruins_survey" "lore" `
            "軌道リレー・古代遺跡調査ログ（発見報告・調査進捗メモ・遺物回収時の解説、JA/EN、0-DLC 地上測量互換描写）を作成してください。" `
            "関連文化圏：$($c.Ja) / 遺跡：$rt" 850
    }
}

# 7. W001..W072 (72 jobs): #18 24-City Atlas Deep Profiles (24) + #19 Lira Story Theater Extended Chapters/Festivals (24) + #27 24 Architecture Blueprint Guides (24)
$wNum = 0
foreach ($ct in $cities24) {
    $wNum++
    Add-Job ("W{0:D3}_Atlas_{1}" -f $wNum, ($ct[0] -replace '-','_')) "world_atlas_profiles" "lore" `
        "24都市アトラス＆安全度統計用の都市プロフィール（地理・名産・安全度変化時の街の様子・旅人の一言メモ、JA/EN）を作成してください。" `
        "都市：$($ct[1])" 800
}
for ($ch = 1; $ch -le 8; $ch++) {
    foreach ($tone in @("年代記本編の朗読テキスト","未解放時の優しいヒント文","解放記念の《リラ・継ぎ手》書簡")) {
        $wNum++
        Add-Job ("W{0:D3}_LiraCh{1}" -f $wNum, $ch) "lira_story_theater" "lore" `
            "《リラ・継ぎ手》8大年代記シアター 第${ch}章 向けのテキスト（JA/EN）を作成してください。" `
            "章番号：第${ch}章 / 種別：$tone" 850
    }
}
foreach ($c in $cultures) {
    foreach ($bSlot in @("居住・灯火施設","生産・作業リンク施設","保管・流通施設","医療・防衛・記念施設")) {
        $wNum++
        Add-Job ("W{0:D3}_ArchGuide_{1}" -f $wNum, $c.Key) "architecture_blueprint_guide" "lore" `
            "24機能建築プランナー図鑑用の設計解説（おすすめの配置場所・バニラ作業台/医療ベッドとの相性・文化意匠、JA/EN）を作成してください。" `
            "文化：$($c.Ja) / 建築枠：$bSlot" 800
    }
}

# 8. Z001..Z096 (96 jobs): #29 30 Sphere Achievements (30) + #20 Trade Ledger Market Bulletins (36) + #17 Tech/Masterwork Curator Essays (30)
$zNum = 0
for ($ac = 1; $ac -le 30; $ac++) {
    $zNum++
    Add-Job ("Z{0:D3}_Achievement_{1:D2}" -f $zNum, $ac) "sphere_achievements" "lore" `
        "『継承圏 総合実績＆記念バッジ館』の実績 #$ac 用テキスト（日英タイトル・達成条件のわかりやすい説明・達成時の祝福レター）を作成してください。" `
        "実績番号：#$ac / カテゴリ循環（開拓・建築・文化収集・外交・長期生存・世代継承）" 750
}
foreach ($c in $cultures) {
    foreach ($good in @("穀物・保存食","スチール・鉱石","薬草・医薬品","衣服・織物","武器・工具","文化特産品")) {
        $zNum++
        Add-Job ("Z{0:D3}_TradeNote_{1}" -f $zNum, $c.Key) "trade_ledger_bulletins" "lore" `
            "貿易収支＆関税トレンド台帳用の相場メモ＆キャラバン商人のアドバイス（JA/EN）を作成してください。" `
            "文化：$($c.Ja)（$($c.Capital)） / 品目：$good" 750
    }
}
foreach ($c in $cultures) {
    foreach ($mw in @("代表近接武器の傑作論","代表射撃武器の運用記","代表防具の仕立て評","協働技術交流の舞台裏","文化コレクション完遂の祝辞")) {
        $zNum++
        Add-Job ("Z{0:D3}_Masterwork_{1}" -f $zNum, $c.Key) "masterwork_curator" "lore" `
            "協働技術＆60アイテム傑作進捗ボード用の学芸員解説＆収集達成メッセージ（JA/EN）を作成してください。" `
            "文化：$($c.Ja) / テーマ：$mw" 800
    }
}

$queueObj = [pscustomobject]@{
    BatchId   = "local-strata-batch8-20261217"
    CreatedAt = (Get-Date).ToString("o")
    TotalJobs = $jobs.Count
    Jobs      = $jobs
}
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH8_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
