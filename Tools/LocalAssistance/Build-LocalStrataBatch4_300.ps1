[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch4-20261215"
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
- 脅威：還元群（Reduction Swarm）※「還元群体」は禁止
- ストーリーテラー：リラ・継ぎ手（Lira, the Inheritor）
- 到達目標：この星の家（Home on This World）
- 対象DLC：Royalty / Ideology / Biotech / Odyssey（※除外DLC名や超常ホラー表現は一切書かないこと）
- 言語ルール：日本語は自然な日本の漢字のみ使用し、中国語簡体字（档案/仪式/最后/建筑/基因/系统/项目/经验/训练 等）を1文字も混ぜないこと。
"@

function Add-Job([string]$id, [string]$category, [string]$mode, [string]$task, [string]$refText, [int]$maxTokens = 1200) {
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
    @{ Key="starmound";  Pascal="Starmound";  Ja="星墓"; Nation="碑原評議会";   Capital="第一碑庭"; Style="石造・記憶庫・金継ぎ・重装・記録継承" },
    @{ Key="irontree";   Pascal="Irontree";   Ja="鉄樹"; Nation="根海共同体";   Capital="万根の庭"; Style="生体木・共生菌・種子・医療・森林共生" },
    @{ Key="forge";      Pascal="Forge";      Ja="炉";   Nation="炉路氏族連盟"; Capital="千炉環";   Style="工業金属・鍛造・高温・重工・輸送網" },
    @{ Key="whitecrown"; Pascal="Whitecrown"; Ja="白冠"; Nation="白冠諸侯盟約"; Capital="白冠の座"; Style="白装甲・寒冷・護衛・街道防衛・角と毛皮" },
    @{ Key="tidering";   Pascal="Tidering";   Ja="潮環"; Nation="潮衡水務連邦"; Capital="分水の都"; Style="白陶・青緑釉薬・銅管・浄水配水・沿岸交易" },
    @{ Key="skymark";    Pascal="Skymark";    Ja="空標"; Nation="遠標観測同盟"; Capital="灯群台";   Style="淡金属・藍色外装・観測塔・精密測量・高地通信" }
)

# 1. W01..W45 (45 jobs): Six-Nation Inter-State Wars (15 pairs x 3 war stages)
$warStages = @(
    @("Outbreak","開戦段階（領土要求・封鎖・動員・宣戦布告）"),
    @("Stalemate","前線膠着・補給逼迫段階（損耗と戦争疲弊）"),
    @("Armistice","停戦・領土返還・捕虜交換会談")
)
$wIdx = 0
for ($a = 0; $a -lt $cultures.Count; $a++) {
    for ($b = $a + 1; $b -lt $cultures.Count; $b++) {
        $ca = $cultures[$a]; $cb = $cultures[$b]
        foreach ($ws in $warStages) {
            $wIdx++
            $id = ("W{0:D2}_War_{1}_{2}_{3}" -f $wIdx, $ca.Pascal, $cb.Pascal, $ws[0])
            $ref = "交戦国A：$($ca.Nation)（$($ca.Ja)） vs 交戦国B：$($cb.Nation)（$($cb.Ja)）／局面：$($ws[1])"
            Add-Job $id "interstate_war" "lore" `
                "$($ca.Nation)と$($cb.Nation)の戦争における『$($ws[1])』のゲーム内通知文・新聞速報・プレイヤー仲介/支援の3択イベント草案（EN/JA）を作成してください。" `
                $ref 1150
        }
    }
}

# 2. V01..V30 (30 jobs): Betrayal, Covert Ops & Investigation (6 nations x 5 methods)
$betrayals = @(
    @("WithdrawAid","援軍の無断撤回"),
    @("SecretPact","敵対国との秘密協定"),
    @("Smuggling","輸出品・救援物資の横流し"),
    @("TransitAbuse","通行権の軍事悪用"),
    @("BorderDefection","国境都市の寝返り工作")
)
$vIdx = 0
foreach ($c in $cultures) {
    foreach ($bt in $betrayals) {
        $vIdx++
        $id = ("V{0:D2}_Betrayal_{1}_{2}" -f $vIdx, $c.Pascal, $bt[0])
        $ref = "疑惑国：$($c.Nation)（$($c.Ja)）／手口：$($bt[1])／設計方針：疑惑だけで即全面戦争にせず、兆候・調査依頼・誤情報訂正の余地を残す"
        Add-Job $id "betrayal_intrigue" "lore" `
            "$($c.Nation)にまつわる『$($bt[1])』疑惑イベント（EN/JA）を作成してください。(1) 不審な兆候の速報、(2) 調査依頼レター、(3) 事実発覚時の3択（抗議と再交渉／条約破棄と制裁／黙認して裏取引）、(4) 誤情報だった場合の訂正通知。" `
            $ref 1200
    }
}

# 3. O01..O36 (36 jobs): Occupied City Governance (18) + Player City Fall, Evacuation & Recapture (18)
$govPolicies = @(
    @("LocalAutonomy","現地自治（文化尊重・反乱低・税収控えめ）"),
    @("JointAdmin","共同行政（復興速度高・均衡型）"),
    @("DirectRule","直接統治（高生産・守備負担と抵抗リスク増）")
)
$oIdx = 0
foreach ($c in $cultures) {
    foreach ($gp in $govPolicies) {
        $oIdx++
        $id = ("O{0:D2}_OccupyGov_{1}_{2}" -f $oIdx, $c.Pascal, $gp[0])
        $ref = "被占領都市の元文化：$($c.Ja)（$($c.Style)）／統治方針：$($gp[1])／原則：住民や建築の元文化は残したまま管理国のみ移転"
        Add-Job $id "occupation_governance" "lore" `
            "$($c.Ja)文化の占領都市に『$($gp[1])』を敷いた際の統治画面フレーバー・住民反応3種・反乱兆候の警告と対話解決イベント（EN/JA）を作成してください。" `
            $ref 1150
    }
}
$fallPhases = @(
    @("EvacuationWarning","侵攻予告と退避判断（子供・負傷者・積荷の優先退避）"),
    @("RefugeeCampRestart","最後の街の失陥後、一時野営地からの再出発"),
    @("CityRecapture","占領された旧自拠点の奪還戦＆残留住民救出・復興")
)
foreach ($c in $cultures) {
    foreach ($fp in $fallPhases) {
        $oIdx++
        $id = ("O{0:D2}_PlayerFall_{1}_{2}" -f $oIdx, $c.Pascal, $fp[0])
        $ref = "舞台となる文化圏：$($c.Ja)（$($c.Nation)）／段階：$($fp[1])"
        Add-Job $id "player_city_fall" "lore" `
            "$($c.Ja)圏内での『$($fp[1])』に関する緊急レター・決断テキスト・《リラ・継ぎ手》の語りかけ（EN/JA）を作成してください。" `
            $ref 1150
    }
}

# 4. H01..H24 (24 jobs): "Home on This World" Ending Ceremony (8 routes x 3 community styles)
$routes = @(
    @("Starmound","星墓：最後の記録守（4名）"),
    @("Irontree","鉄樹：新しい根（5名）"),
    @("Forge","炉：船を降りた氏族（4名）"),
    @("Whitecrown","白冠：旗のない領地（5名）"),
    @("Tidering","潮環：干上がった水路（4名）"),
    @("Skymark","空標：途絶えた観測網（4名）"),
    @("MixedFour","混成：四つの火、ひとつの家（8名）"),
    @("MixedSix","混成：六つの手で築く家（6名）")
)
$endStyles = @(
    @("GrandMetropolis","一つの大都市として確立"),
    @("ColonyNetwork","役割分担する複数拠点連合として確立"),
    @("SphereArbiter","六国家を結ぶ中立仲裁の要衝として確立")
)
$hIdx = 0
foreach ($rt in $routes) {
    foreach ($es in $endStyles) {
        $hIdx++
        $id = ("H{0:D2}_HomeEnding_{1}_{2}" -f $hIdx, $rt[0], $es[0])
        $ref = "開始ルート：$($rt[1])／達成形態：$($es[1])／設計方針：脱出ではなく定住の節目として祝賀し、その後も運営が続く"
        Add-Job $id "home_on_this_world" "lore" `
            "到達イベント『この星の家』（$($rt[1]) × $($es[1])）の祝賀レター・共同体憲章の例文3条・《リラ・継ぎ手》による歴史回顧スピーチ（EN/JA）を作成してください。" `
            $ref 1200
    }
}

# 5. N01..N36 (36 jobs): 5-Day "Inheritance Sphere Gazette" World Situation Reports (6 nations x 6 states)
$states = @(
    @("Prospering","繁栄・拡張期（後背地安定）"),
    @("TradeBoom","通商好況・文化交流拡大"),
    @("BorderTension","警戒地帯拡大・国境緊張"),
    @("WarAdvantage","戦争優勢・前線前進"),
    @("WarExhausted","戦争劣勢・補給逼迫と疲弊"),
    @("SwarmCrisis","還元群侵食危機・共同防衛要請")
)
$nIdx = 0
foreach ($c in $cultures) {
    foreach ($st in $states) {
        $nIdx++
        $id = ("N{0:D2}_Gazette_{1}_{2}" -f $nIdx, $c.Pascal, $st[0])
        $ref = "対象国：$($c.Nation)（$($c.Ja)・首都：$($c.Capital)）／情勢：$($st[1])／原則：他国の兵力・備蓄は推定帯と情報確度で表現する"
        Add-Job $id "world_gazette" "lore" `
            "5日ごとの国家情勢報告『継承圏報知』に掲載する$($c.Nation)の『$($st[1])』記事（見出し・本文・推定戦力メモ・プレイヤーへの助言1行、EN/JA）を作成してください。" `
            $ref 1050
    }
}

# 6. R01..R36 (36 jobs): No-Empire Royalty (18) + Old Enemy Replacement (9) + Unified Six-Nation Space/Salvage (9)
$titleRanks = @(
    @("Rank1","第1階級（現場監督・記録守・旗手・観測員）"),
    @("Rank2","第2階級（地域調整役・保管者・領境守護）"),
    @("Rank3","第3階級（評議員・上級調整官・名誉侯）")
)
$rIdx = 0
foreach ($c in $cultures) {
    foreach ($tr in $titleRanks) {
        $rIdx++
        $id = ("R{0:D2}_RoyaltyCeremony_{1}_{2}" -f $rIdx, $c.Pascal, $tr[0])
        $ref = "授与国：$($c.Nation)（$($c.Ja)）／役職段階：$($tr[1])／原則：君主制に統一せず文化固有の公的役職として描写"
        Add-Job $id "royalty_no_empire" "lore" `
            "$($c.Nation)の$($tr[1])叙任儀礼レター・奉仕依頼1件・支援許可（勅許）到着メッセージ（EN/JA）を作成してください。" `
            $ref 1150
    }
}
$replacements = @(
    @("R19","CrashShip","墜落船→還元群の漂着胞嚢・侵食残骸への置換イベント文"),
    @("R20","Infestation","虫巣・深部掘削→白化地層・湿潤膜床の湧出イベント文"),
    @("R21","AncientDanger","古代脅威・遺跡守備→旧開拓期封印施設＆還元群/六国守備への再設計文"),
    @("R22","Cluster","Royaltyクラスター→還元群の前進圧射陣地＆共同討伐依頼文"),
    @("R23","NoMechanitor","Biotechメカニター代替：味方メカなしでの遺伝子専門化＆委任拠点活用ガイド文"),
    @("R24","IdeoPrecepts","Ideology嗜好再設計：自律兵器や虫の代わりに文化継承・遺伝子倫理を扱う戒律説明"),
    @("R25","OdysseyOrbit","Odyssey地下・軌道施設：敵ドローンを還元群侵食区画へ置換した探索ログ"),
    @("R26","GravTech","Odysseyグラヴ技術：侵食された旧開拓船から技術を回収する連続依頼テキスト"),
    @("R27","AltMaterials","旧敵素材の代替調達：六国家交易・遺跡・研究から必要素材が止まらない解説文")
)
foreach ($rp in $replacements) {
    Add-Job "$($rp[0])_Replace_$($rp[1])" "world_replacement" "lore" `
        "設計書第9節『旧敵全面置換』の『$($rp[2])』用ゲーム内テキスト＆イベント草案（EN/JA）を作成してください。" `
        "テーマ：$($rp[2])" 1150
}
$spaceOrgs = @(
    @("R28","Starmound_ArchiveFleet","星墓・軌道記録回収船団"),
    @("R29","Irontree_SeedArk","鉄樹・共生種子方舟隊"),
    @("R30","Forge_HeavyFreighter","炉・重工軌道貨物船団"),
    @("R31","Whitecrown_EscortWing","白冠・航路護衛巡察隊"),
    @("R32","Tidering_AquaTanker","潮環・氷水補給輸送船団"),
    @("R33","Skymark_SurveyRelay","空標・軌道測地観測隊"),
    @("R34","Coalition_Salvage","六国家合同サルベージ隊"),
    @("R35","Coalition_RelicGuard","六国家共同遺跡調査団"),
    @("R36","Coalition_MedEvac","六国家広域救護支援船")
)
foreach ($so in $spaceOrgs) {
    Add-Job "$($so[0])_SpaceOrg_$($so[1])" "six_nation_space" "lore" `
        "帝国や旧宇宙組織の代わりに登場する『$($so[2])』の軌道通信挨拶・交易品の特徴・救援依頼レター（EN/JA）を作成してください。" `
        "組織：$($so[2])" 1050
}

# 7. E01..E48 (48 jobs): 300-Gene 12 Domains x 4 Specialization Cards (for Gene Search UI & Tooltip Polish)
$geneDomains = @(
    @("Skeleton","骨格・体格（支柱骨格・衝撃分散関節・大型化）"),
    @("Metabolism","代謝・食性（蓄積代謝・鉱質補給・廃熱回収）"),
    @("Climate","気候・環境（放熱皮膚・冷却休眠・塩分排出腺）"),
    @("Sensory","知覚・神経（振動感知・暗所輪郭視・刺激遮断）"),
    @("Labor","労働・技能適応（触覚精密化・反復動作学習・瞬間集中）"),
    @("Immunity","免疫・回復（修復性休眠・凝血膜・病原代謝分解）"),
    @("Growth","生殖・成長（成長段階適応・子供期栄養備蓄）"),
    @("Combat","戦闘・防御（殻化皮膚・瞬発筋・硬化反射）"),
    @("Emotion","行動・情動（協働適応・単独集中・危機後集中）"),
    @("Symbiosis","共生・分泌（根圏共生・樹脂分泌・共生菌）"),
    @("Psychic","精神技術〈Royalty〉（精神緩衝・瞑想回復・負荷制御）"),
    @("Orbital","航行・軌道生活〈Odyssey〉（低酸素備蓄・平衡感覚・減圧感知）")
)
$geneTiers = @(
    @("Starter","基礎適応型（序盤向け・低負担）"),
    @("WorkSpec","専門労働型（強み＋作業運用上の代償）"),
    @("CombatSpec","専門戦闘・防衛型（強み＋戦術的弱点）"),
    @("RareSynergy","希少シナジー型（他分野との相乗＆排他理由）")
)
$eIdx = 0
foreach ($gd in $geneDomains) {
    foreach ($gt in $geneTiers) {
        $eIdx++
        $id = ("E{0:D2}_GeneCard_{1}_{2}" -f $eIdx, $gd[0], $gt[0])
        $ref = "遺伝子分野：$($gd[1])／役割区分：$($gt[1])／原則：代償を食費増だけに寄せず、移動・休息・環境・他作業適性で設計する"
        Add-Job $id "gene_search_card" "lore" `
            "遺伝子検索UI向け『$($gd[1])・$($gt[1])』の詳細解説カード（EN/JA）を作成してください。(1) 代表遺伝子2案の名称と効果説明、(2) 運用上の代償・弱点、(3) 同時発現できない排他理由の分かりやすい説明文、(4) おすすめの入手経路。" `
            $ref 1100
    }
}

# 8. C01..C27 (27 jobs): Delegated Outpost Crisis Events (15) + Peaceful City Specializations (12)
$outpostSpecs = @("Agriculture:農業","Mining:採掘","Forging:鍛造","Trade:交易","Medicine:医薬")
$outpostCrises = @(
    @("RaidChoice","敵襲接近（防衛／本拠地から救援／安全退避の3択）"),
    @("DiseaseOutbreak","疫病・衛生危機（医薬品急送／隔離処置／医療班派遣）"),
    @("WinterShortage","冬季補給途絶（非常食空輸／備蓄節約／一時人員引揚げ）")
)
$cIdx = 0
foreach ($os in $outpostSpecs) {
    $parts = $os.Split(":")
    foreach ($oc in $outpostCrises) {
        $cIdx++
        $id = ("C{0:D2}_OutpostCrisis_{1}_{2}" -f $cIdx, $parts[0], $oc[0])
        Add-Job $id "outpost_crisis" "lore" `
            "拠点連絡局で発生する『$($parts[1])専門の委任拠点：$($oc[1])』戦略イベント（警告レター＆3択の結果文、EN/JA）を作成してください。" `
            "専門：$($parts[1])／危機：$($oc[1])" 1100
    }
}
$peaceSpecs = @(
    @("MedicalHub","地域医療拠点（難民救護・疫病対策）"),
    @("TradeCenter","交易の中心（定期市・広域物流）"),
    @("ResearchCity","共同研究都市（他文化技術交流・教育）"),
    @("HeritageCapital","文化遺産の都（記録保存・祭典と外交仲裁）")
)
$cityLevels = @("L2:町","L3:都市","L4:大都市")
foreach ($ps in $peaceSpecs) {
    foreach ($cl in $cityLevels) {
        $lp = $cl.Split(":")
        $cIdx++
        $id = ("C{0:D2}_PeaceCity_{1}_{2}" -f $cIdx, $ps[0], $lp[0])
        Add-Job $id "peaceful_city_spec" "lore" `
            "プレイヤー都市が『$($lp[1])（$($lp[0])）』段階の『$($ps[1])』へ発展した際の認定祝辞・公共設備の運用メモ・来訪者の感想（EN/JA）を作成してください。" `
            "専門化：$($ps[1])／規模：$($lp[1])" 1050
    }
}

# 9. K01..K18 (18 jobs): Dynamic District Visit Events (12) + Optional Local AI Persona Guides (6)
$districtEvents = @(
    @("K01","WarDuringVisit","市場滞在中に相手国との開戦が勃発：交渉中断・退去勧告・帰路危険警告"),
    @("K02","OwnerChanged","滞在中に都市の管理国が交代：新統治軍の検問と通行再交渉"),
    @("K03","TollNegotiation","関税・通行料の現場交渉（友好度または特産品での減免）"),
    @("K04","RareBlueprintRumor","市場の裏路地で他文化設計図の噂を入手"),
    @("K05","RevisitStockNotice","再訪時の在庫引き継ぎ説明（前回購入分の品薄・復興中の様子）"),
    @("K06","EnvoyEscortOffer","行政区の使節から帰路の共同護衛を提案される"),
    @("K07","FestivalMarketDay","季節祭の日に都市訪問した際の特別露店＆祝祭セリフ"),
    @("K08","DamagedDistrict","包囲戦直後の復興中地区を訪れた際の住民・商人の会話"),
    @("K09","RefugeePetition","行政区で避難民代表から受け入れを嘆願されるイベント"),
    @("K10","DiplomaticGaffe","使節会談での文化礼儀の違いをフォローする3択イベント"),
    @("K11","JointProjectPitch","首都行政区で二国間協働技術の共同出資を持ちかけられる"),
    @("K12","DepartureFarewell","充実した取引と交渉を終えて安全帰還する際の送り出し台詞")
)
foreach ($de in $districtEvents) {
    Add-Job "$($de[0])_DistrictDyn_$($de[1])" "district_dynamic" "lore" `
        "NPC都市地区マップ訪問時の動的イベント『$($de[2])』の通知・会話・選択肢テキスト（EN/JA）を作成してください。" `
        "場面：$($de[2])" 1100
}
$kIdx = 12
foreach ($c in $cultures) {
    $kIdx++
    $id = ("K{0:D2}_AiPersona_{1}" -f $kIdx, $c.Pascal)
    $ref = "国家：$($c.Nation)（$($c.Ja)・首都：$($c.Capital)）／文化特徴：$($c.Style)"
    Add-Job $id "optional_local_ai_persona" "guide" `
        "将来的な『任意ローカルAI連携オプション』向けに、$($c.Nation)の外交使節・商人のロールプレイ用ペルソナ定義（口調・価値観・絶対守る固有名詞・NG表現・サンプル会話5往復、EN/JA）を作成してください。" `
        $ref 1200
}

$queueObj = [pscustomobject]@{
    BatchId     = "local-strata-batch4-20261215"
    CreatedAt   = (Get-Date).ToString("o")
    TotalJobs   = $jobs.Count
    Jobs        = $jobs
}
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH4_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
