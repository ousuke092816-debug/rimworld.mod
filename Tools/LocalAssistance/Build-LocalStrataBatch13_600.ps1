[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch13-20261218"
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

function Add-Job([string]$id, [string]$category, [string]$mode, [string]$task, [string]$refText, [int]$maxTokens = 760) {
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

# 1. DJ001..DJ150 (150 jobs): In-game Tooltip & Codex 2-line Polished Summaries (6 cultures x 25 slots)
$slots25 = @(
    "建築1：住居・灯火","建築2：作業リンク","建築3：保管庫","建築4：医療・防衛","近接武器","射撃武器","外套・防具","頭部装備","基礎特産品","高級特産品",
    "協働交換傑作","基本異種族","特化異種族A","特化異種族B","開始シナリオ","基礎研究","協働技術研究","還元群対策研究","第1階級爵位","第2階級爵位",
    "第3階級爵位","固有ミーム","固有祭典儀式","固有建築様式","固有外交案件"
)
$n1 = 0
foreach ($c in $cultures) {
    foreach ($sl in $slots25) {
        $n1++
        Add-Job ("DJ{0:D3}_Tooltip_{1}" -f $n1, $c.Key) "tooltip_polish" "translation" `
            "RimWorld 1.7 のツールチップ＆図鑑カード向け、簡潔でわかりやすい 2 行説明文と英訳（JA/EN 各2案）を作成してください。" `
            "文化：$($c.Ja) / 対象枠：$sl" 720
    }
}

# 2. LT001..LT150 (150 jobs): In-Game Letter & Toast Notification Variants (6 cultures x 25 triggers)
$triggers25 = @(
    "文化商隊の到着","同盟援軍の到着","10日通商配当ポッド投下","特注発注品の良品到着","都市地区マップ入場歓迎",
    "都市地区からの安全帰還","通商協定の締結完了","文化交流協定の締結完了","相互防衛条約の締結完了","六国合同評議会の決議採択",
    "季節祭の開催通知","文化依頼の納品達成","協働技術交流の解禁","還元群包囲警報の発生","空輸救援による都市解放",
    "短期客員協力者の到着","客員5日目のお土産便","難民船団の無事庇護","占領都市の復興完了","旧国への平和返還完了",
    "公的役職の昇任通知","勅許支援物資の到着","古代遺跡の調査完了","師弟の免許皆伝祝報","異文化交流イベント成功"
)
$n2 = 0
foreach ($c in $cultures) {
    foreach ($tg in $triggers25) {
        $n2++
        Add-Job ("LT{0:D3}_Letter_{1}" -f $n2, $c.Key) "letter_notifications" "lore" `
            "ゲーム内通知トースト（1行）とレター本文（120字前後）のセット（JA/EN）を作成してください。" `
            "関係文化：$($c.Ja)（$($c.Nation)） / 通知イベント：$tg" 720
    }
}

# 3. TD001..TD150 (150 jobs): 6 Cultures x 25 Trader Dialogue & Bargaining Lines
$traderKinds = @("総合商隊","武器職人商","防具仕立商","建材・部品商","医療・薬草商")
$traderMoments = @("到着時の口上","特産品の売り込み","買い取り査定のひと言","条約割引の案内","見送り・再訪の挨拶")
$n3 = 0
foreach ($c in $cultures) {
    foreach ($tk in $traderKinds) {
        foreach ($tm in $traderMoments) {
            $n3++
            Add-Job ("TD{0:D3}_Trader_{1}" -f $n3, $c.Key) "trader_dialogues" "lore" `
                "都市地区・来訪キャラバン商人の生き生きとした台詞バリエーション 3 案（JA/EN）を作成してください。" `
                "出身文化：$($c.Ja) / 商人種別：$tk / 場面：$tm" 720
        }
    }
}

# 4. MR001..MR150 (150 jobs): Colonist Mood (ThoughtDef) & Memory Flavor (6 cultures x 25 moods)
$moods25 = @(
    "故郷の伝統料理を味わった","異文化の珍しい料理を楽しんだ","季節祭で心を満たした","通商条約の希望を感じた","難民を受け入れた誇り",
    "都市防衛の成功に安堵した","師弟の免許皆伝を祝った","名作装備の完成に感動した","L3中核都市の市民としての誇り","L4大継承都市の栄光",
    "《この星の家》式典の感動","きれいな文化建築で過ごした","異文化の客員と語り合った","定期便の食料が届き安心した","委任拠点の無事帰還に安堵",
    "冤罪を訂正し友情を守った","古碑・星図の解読に知的好奇心","静かな追悼式で心を整えた","新しい世代の誕生を祝福した","共同研究の突破に歓喜した",
    "白冠の丁寧な治療に感謝した","潮環の清潔な水設備で快適","炉の暖かい暖房にほっとした","鉄樹の緑に癒やされた","空標の晴れ渡る空に爽快感"
)
$n4 = 0
foreach ($c in $cultures) {
    foreach ($md in $moods25) {
        $n4++
        Add-Job ("MR{0:D3}_Mood_{1}" -f $n4, $c.Key) "colonist_thoughts" "translation" `
            "RimWorld ThoughtDef 用の心情ラベル・説明文（JA/EN）と入植者の短い独り言メモを作成してください。" `
            "文化背景：$($c.Ja) / 心情テーマ：$md" 700
    }
}

$queueObj = [pscustomobject]@{ BatchId="local-strata-batch13-20261218"; CreatedAt=(Get-Date).ToString("o"); TotalJobs=$jobs.Count; Jobs=$jobs }
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH13_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
