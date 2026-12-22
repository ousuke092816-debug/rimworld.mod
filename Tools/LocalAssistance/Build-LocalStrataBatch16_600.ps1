[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch16-20261218"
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

# 1. RP001..RP150 (150 jobs): RulePackDef XML Grammar Drafts (6 cultures x 25 themes)
$rpThemes = @(
    "彫刻銘文：開拓と星灯り","彫刻銘文：豊作と季節祭","彫刻銘文：名匠の技","彫刻銘文：友情と和解","彫刻銘文：防衛と勇気",
    "傑作武器の銘文","傑作防具の銘文","記念碑の碑文","都市街区名の命名規則","商隊・船団名の命名規則",
    "開拓村名の命名規則","中核都市名の命名規則","大継承都市名の命名規則","山脈・河川の地理命名","祭典・祝日の命名規則",
    "評議会決議の宣言文","通商協定書の冒頭定型","同盟救援電文の定型","学問書・年代記の題名","伝統料理の料理名規則",
    "工房・宿屋の屋号規則","家系・氏族の姓規則","子どもへの祝福の言葉","追悼碑の結語定型","旅人の道標の刻字"
)
$n1 = 0
foreach ($c in $cultures) {
    foreach ($rt in $rpThemes) {
        $n1++
        Add-Job ("RP{0:D3}_RulePack_{1}" -f $n1, $c.Key) "rulepack_xml_drafts" "xml" `
            "RimWorld 1.7 RulePackDef の <rulesStrings><li>...</li></rulesStrings> 草案（JA/EN 各6行以上・壊れたプレースホルダ禁止）を作成してください。" `
            "文化：$($c.Ja) / 文法テーマ：$rt" 740
    }
}

# 2. HD001..HD150 (150 jobs): HediffDef & Stage Label DefInjected Drafts (6 cultures x 25)
$hdTopics = @(
    "伝統薬草の穏やかな効能","季節祭の高揚と活力","通商条約の安心感バフ","寒冷地順応の体質保護","高温炉作業の耐熱保護",
    "湿潤気候の呼吸保護","長距離行軍の疲労回復","白冠聖堂の術後安定","星墓の夜視集中状態","鉄樹の樹液湿布効果",
    "潮環の電解水補給効果","空標の高地呼吸順応","軽度の冬季風邪（3段階）","辺境花粉によるくしゃみ","白化膜微粉の軽度刺激（中和可）",
    "工房長時間作業の肩こり","難民支援後の心地よい疲労","師弟稽古の技量冴え","協働研究のひらめき状態","文化料理の栄養充実状態",
    "戦傷治療後の回復期","極寒夜警の冷え込み","砂塵嵐の目のかすみ","長期定住の落ち着いた心身","世代継承式典の深い誇り"
)
$n2 = 0
foreach ($c in $cultures) {
    foreach ($ht in $hdTopics) {
        $n2++
        Add-Job ("HD{0:D3}_Hediff_{1}" -f $n2, $c.Key) "hediff_definjected_drafts" "translation" `
            "RimWorld 1.7 HediffDef の label / description / stages.0..2.label の日英 DefInjected XML 草案を作成してください。" `
            "文化：$($c.Ja) / 状態テーマ：$ht" 720
    }
}

# 3. QS001..QS150 (150 jobs): QuestScriptDef Quest Name & Description Rules (6 cultures x 25)
$qsTopics = @(
    "緊急医薬品のキャラバン配送","冬季保存食の相互融通","古碑拓本の保護と輸送","傷んだ水門の資材支援","鍛造炉の予備部品調達",
    "辺境観測塔のレンズ納品","季節祭用の文化織物手配","避難民キャラバンの一時受入","包囲都市へのスチール空輸","還元群偵察隊の迎撃協力",
    "他国使節の安全護衛","若手職人の短期交換留学","移動診療団の宿営地提供","古代継承遺跡の共同測量","軌道リレー信号の現地照合",
    "希少薬草の栽培と納品","名作武器の試作見本納品","通商路の橋梁補修資材","六国評議会向けの報告書作成","失陥都市の住民安否調査",
    "冤罪誤報の証拠照合協力","文化交流展の展示品貸出","運搬動物の育成と譲渡","新設委任拠点の立ち上げ支援","10周年記念碑の石材調達"
)
$n3 = 0
foreach ($c in $cultures) {
    foreach ($qt in $qsTopics) {
        $n3++
        Add-Job ("QS{0:D3}_Quest_{1}" -f $n3, $c.Key) "questscript_drafts" "lore" `
            "RimWorld 1.7 QuestScriptDef 用の依頼タイトル3案・依頼本文・達成礼状・期限切れ連絡（JA/EN）を作成してください。" `
            "依頼主：$($c.Ja)（$($c.Nation)／首都：$($c.Capital)） / 依頼内容：$qt" 760
    }
}

# 4. PK001..PK150 (150 jobs): PawnKindDef Citizens, Guards, Envoys & Specialists (6 cultures x 25)
$pkRoles = @(
    "開拓市民","若年見習い","熟練農林師","採掘作業員","精密鍛冶職人","伝統裁縫師","建築石工","調理・醸造師","巡回医師","記録官・学者",
    "商隊隊長","商隊護衛","外交使節","文化祭司会","地区民兵","前衛盾兵","近接精鋭","射撃主力","長距離狙撃手","高速斥候",
    "都市守備隊長","評議会代表","辺境測量士","救護衛生兵","長老・語り部"
)
$n4 = 0
foreach ($c in $cultures) {
    foreach ($pr in $pkRoles) {
        $n4++
        Add-Job ("PK{0:D3}_PawnKind_{1}" -f $n4, $c.Key) "pawnkind_drafts" "translation" `
            "RimWorld 1.7 PawnKindDef 用の日英名称（label / labelPlural）・装備と役割の短い説明・登場時の印象（JA/EN）を作成してください。" `
            "文化：$($c.Ja) / 職能ロール：$pr" 720
    }
}

$queueObj = [pscustomobject]@{ BatchId="local-strata-batch16-20261218"; CreatedAt=(Get-Date).ToString("o"); TotalJobs=$jobs.Count; Jobs=$jobs }
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH16_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
