[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch3-20261214"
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
  1. 星墓（Starmound）／星墓の継承者／碑原評議会／首都：第一碑庭（碑守村・石庫町・修碑市・第一碑庭）
  2. 鉄樹（Irontree）／鉄樹の民／根海共同体／首都：万根の庭（苗根村・樹液町・種環市・万根の庭）
  3. 炉（Forge）／炉の氏族／炉路氏族連盟／首都：千炉環（鉱炉村・鍛路町・工廠市・千炉環）
  4. 白冠（Whitecrown）／白冠の獣侯／白冠諸侯盟約／首都：白冠の座（角旗村・街道町・城塞市・白冠の座）
  5. 潮環（Tidering）／潮環の民／潮衡水務連邦／首都：分水の都（水取村・配水町・浄水市・分水の都）
  6. 空標（Skymark）／空標の民／遠標観測同盟／首都：灯群台（遠見村・中継町・観測市・灯群台）
- 脅威：還元群（Reduction Swarm）※「還元群体」は禁止
- ストーリーテラー：リラ・継ぎ手（Lira, the Inheritor）
- 対象DLC：Royalty / Ideology / Biotech / Odyssey（※Anomalyは完全除外・言及禁止）
- 言語ルール：日本語は自然な日本の漢字のみ使用し、中国語簡体字（档案/仪式/最后/建筑/基因 等）を1文字も混ぜないこと。
"@

function Add-Job([string]$id, [string]$category, [string]$mode, [string]$task, [string]$refText, [int]$maxTokens = 1400) {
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

# 1. T01..T36 (36 jobs): All 36 Cultural Order Terminal items (deep lore + tactical note + merchant pitch EN/JA)
$orderItems = @(
    @("starmound","INH_Wep_StarmoundHammer","石碑大槌","近接武器・重打撃"),
    @("starmound","INH_Wep_StarmoundEchoGun","反響共鳴銃","射撃武器・中距離3連射・射程30"),
    @("starmound","INH_App_StarmoundArmor","星墓重装鎧","防具・高鋭利防御"),
    @("starmound","INH_App_StarmoundMantle","記録守りの外套","衣服・防寒と威厳"),
    @("starmound","INH_Good_StarmoundTablet","刻印記憶石板","特産品・歴史記録"),
    @("starmound","INH_Good_StarmoundSalt","石庫保存塩","特産品・長期備蓄"),
    @("irontree","INH_Wep_IrontreeSpear","鉄樹長槍","近接武器・刺突"),
    @("irontree","INH_Wep_IrontreeBlowgun","鉄樹吹矢筒","射撃武器・軽量速射2連・射程22"),
    @("irontree","INH_App_IrontreeCoat","樹皮織り外套","衣服・森林適応"),
    @("irontree","INH_App_IrontreeHood","共生胞子フード","衣服・衛生保護"),
    @("irontree","INH_Good_IrontreeSap","精製鉄樹樹液","特産品・医薬原料"),
    @("irontree","INH_Good_IrontreeFungus","乾燥共生菌塊","特産品・栽培資材"),
    @("forge","INH_Wep_ForgeMaul","大炉鍛冶槌","近接武器・装甲破砕"),
    @("forge","INH_Wep_ForgeShotgun","鉱滓散弾銃","射撃武器・近距離高火力・射程16"),
    @("forge","INH_App_ForgeArmor","耐熱鍛冶鎧","防具・高温作業と防護"),
    @("forge","INH_App_ForgeMask","防塵溶接面","防具・頭部と視覚防護"),
    @("forge","INH_Good_ForgeIron","精錬錬鉄インゴット","特産品・鍛造素材"),
    @("forge","INH_Good_ForgeCeramic","耐熱陶板","特産品・炉壁断熱材"),
    @("whitecrown","INH_Wep_WhitecrownSpear","白冠儀仗槍","近接武器・護衛制圧"),
    @("whitecrown","INH_Wep_WhitecrownBow","白冠高地長弓","射撃武器・高威力単発・射程31"),
    @("whitecrown","INH_App_WhitecrownHelm","白冠角飾兜","防具・頭部重装甲"),
    @("whitecrown","INH_App_WhitecrownCoat","雪原護衛外套","衣服・極寒耐性"),
    @("whitecrown","INH_Good_WhitecrownTextile","白毛厚織布","特産品・防寒織物"),
    @("whitecrown","INH_Good_WhitecrownMeat","薫製高地保存肉","特産品・遠征食料"),
    @("tidering","INH_Wep_TideringHarpoon","潮環捕鯨銛","近接武器・水陸両用"),
    @("tidering","INH_Wep_TideringWaterJet","高圧水撃銃","射撃武器・中近距離3連・射程23"),
    @("tidering","INH_App_TideringCoat","防水釉布外套","衣服・雨濡れ防止"),
    @("tidering","INH_App_TideringBoots","湿地踏破長靴","衣服・機動力確保"),
    @("tidering","INH_Good_TideringSalt","精製海塩結晶","特産品・交易主力"),
    @("tidering","INH_Good_TideringMembrane","浄水濾過膜","特産品・衛生インフラ"),
    @("skymark","INH_Wep_SkymarkSword","空標軽儀剣","近接武器・軽量護身"),
    @("skymark","INH_Wep_SkymarkRifle","空標長距離狙撃銃","射撃武器・超長距離精密・射程40"),
    @("skymark","INH_App_SkymarkGoggles","測距観測ゴーグル","防具・照準と防風"),
    @("skymark","INH_App_SkymarkCoat","高地防風マント","衣服・高所移動"),
    @("skymark","INH_Good_SkymarkLens","精密研磨レンズ","特産品・光学機器"),
    @("skymark","INH_Good_SkymarkFrameGood","軽量航空骨格材","特産品・構造部材")
)
for ($i = 0; $i -lt $orderItems.Count; $i++) {
    $it = $orderItems[$i]
    $c = $cultures | Where-Object { $_.Key -eq $it[0] } | Select-Object -First 1
    $id = ("T{0:D2}_OrderItem_{1}" -f ($i + 1), $it[1])
    $ref = "文化：$($c.Ja)（$($c.Nation)）／DefName：$($it[1])／名称：$($it[2])／種別：$($it[3])／特色：$($c.Style)"
    Add-Job $id "order_item_lore" "lore" `
        "六文化特注発注端末で扱う『$($it[2])』（$($it[1])）のゲーム内紹介資料（EN/JA）を作成してください。(1) 職人による製造背景と造形描写、(2) 実戦・拠点運営での強みと弱点、(3) 特注端末での商人推薦コメント2種（通常／通商条約『良品』特典時）。" `
        $ref 1200
}

# 2. D01..D18 (18 jobs): 6 Nations x 3 Bilateral Treaties formal text & signing letter (EN/JA)
$treatyTypes = @(
    @("TradeCompact","通商条約","特注端末10%割引＋10日ごとのシルバー＆特産品配当便"),
    @("CulturalFellowship","文化交流協定","入植者への士気向上（TreatyHope）＋友好関係深化"),
    @("MutualDefensePact","相互防衛条約","防衛スチール支給＋還元群襲来時の同盟援軍連携")
)
$dIdx = 0
foreach ($c in $cultures) {
    foreach ($tt in $treatyTypes) {
        $dIdx++
        $id = ("D{0:D2}_Treaty_{1}_{2}" -f $dIdx, $c.Pascal, $tt[0])
        $ref = "相手国：$($c.Nation)（$($c.Ja)・首都：$($c.Capital)）／条約種別：$($tt[1])（$($tt[0])）／ゲーム効果：$($tt[2])"
        Add-Job $id "treaty_text" "lore" `
            "$($c.Nation)との『$($tt[1])』締結時の公式書簡＆条約文面草案（EN/JA）を作成してください。(1) 調印レタータイトルと本文、(2) 条約の主要3条項、(3) 相手国代表の調印挨拶、(4) 配当・支援到着時の短い通知文。" `
            $ref 1200
    }
}

# 3. G01..G12 (12 jobs): Six-Nation Grand Council (4 decrees x 3 world situations)
$decrees = @(
    @("TradeCharter","全土通商振興令","奨励金320シルバー投下＆全6国家友好+3"),
    @("SwarmContainment","還元群共同包囲網","スチール60＆コンポーネント2投下＆包囲脅威緩和"),
    @("HeritageCharter","文化遺産保護憲章","全6国家友好+5＆入植者へTreatyHope士気付与"),
    @("FrontierRelief","辺境・難民復興基金","医薬品8＆非常食12投下＆全6国家友好+3")
)
$situations = @(
    @("Calm","平穏期（還元群の活動が静かな時期）"),
    @("Alert","警戒期（辺境で還元群の兆候が増えた時期）"),
    @("Crisis","危機期（複数都市が包囲・圧力を受けている時期）")
)
$gIdx = 0
foreach ($dec in $decrees) {
    foreach ($sit in $situations) {
        $gIdx++
        $id = ("G{0:D2}_Council_{1}_{2}" -f $gIdx, $dec[0], $sit[0])
        $ref = "決議：$($dec[1])（$($dec[2])）／世界情勢：$($sit[1])"
        Add-Job $id "grand_council" "lore" `
            "六国家合同評議会における『$($dec[1])』（情勢：$($sit[1])）の議事録・採択レター草案（EN/JA）を作成してください。(1) 議長宣言、(2) 6国家代表の短い一言コメント各1行、(3) プレイヤー拠点宛ての採択通知レター本文。" `
            $ref 1300
    }
}

# 4. P01..P30 (30 jobs): 15 Culture Pairs x 2 themes (Cooperation / Friction & Mediation)
$pIdx = 0
for ($a = 0; $a -lt $cultures.Count; $a++) {
    for ($b = $a + 1; $b -lt $cultures.Count; $b++) {
        $ca = $cultures[$a]; $cb = $cultures[$b]
        $pIdx++
        $id1 = ("P{0:D2}_PairCoop_{1}_{2}" -f $pIdx, $ca.Pascal, $cb.Pascal)
        Add-Job $id1 "pair_diplomacy" "lore" `
            "$($ca.Ja)（$($ca.Nation)）と$($cb.Ja)（$($cb.Nation)）の『協調・共同事業』に関する外交エピソード＆3択イベント草案（EN/JA）を作成してください。各選択肢の友好度・物資トレードオフを明記すること。" `
            "国A：$($ca.Ja)/$($ca.Nation)($($ca.Style)) vs 国B：$($cb.Ja)/$($cb.Nation)($($cb.Style))" 1300
        $pIdx++
        $id2 = ("P{0:D2}_PairMediate_{1}_{2}" -f $pIdx, $ca.Pascal, $cb.Pascal)
        Add-Job $id2 "pair_diplomacy" "lore" `
            "$($ca.Ja)（$($ca.Nation)）と$($cb.Ja)（$($cb.Nation)）の『国境・資源摩擦の調停』に関する外交イベント＆3択草案（EN/JA）を作成してください。プレイヤーが仲介役として選べる3案（A側支持／B側支持／中立折衷）を含めること。" `
            "国A：$($ca.Ja)/$($ca.Nation)($($ca.Style)) vs 国B：$($cb.Ja)/$($cb.Nation)($($cb.Style))" 1300
    }
}

# 5. B01..B36 (36 jobs): 6 Cultures x 3 Roles x 2 Life Stages (Childhood / Adulthood) backstories + 5 chatter lines
$roles = @(
    @("Artisan","職人・技師"),
    @("Diplomat","外交官・記録員"),
    @("Guardian","衛兵・辺境守備")
)
$stages = @(
    @("Childhood","幼年期"),
    @("Adulthood","成年期")
)
$bIdx = 0
foreach ($c in $cultures) {
    foreach ($r in $roles) {
        foreach ($st in $stages) {
            $bIdx++
            $id = ("B{0:D2}_Backstory_{1}_{2}_{3}" -f $bIdx, $c.Pascal, $r[0], $st[0])
            $ref = "文化：$($c.Ja)（$($c.Nation)）／職能：$($r[1])／区分：$($st[1])／特色：$($c.Style)"
            Add-Job $id "backstory_dialogue" "lore" `
                "$($c.Ja)の『$($r[1])（$($st[1])）』バックストーリー草案（EN/JA）を作成してください。(1) 称号（短縮名＆正式名）、(2) 経歴説明文（RimWorldの[PAWN_nameDef]プレースホルダ使用）、(3) 想定スキル補正案、(4) この経歴の入植者が拠点で話す日常セリフ5種。" `
                $ref 1200
        }
    }
}

# 6. M01..M30 (30 jobs): 6 Cultures x 5 Cultural Thoughts flavor diaries & dialogue (EN/JA)
$thoughts = @(
    @("FestivalJoy","文化祭の喜び"),
    @("AncestralArchitecturePride","継承建築の誇り"),
    @("CulturalHospitality","文化交流の温もり"),
    @("EvacuationResolve","避難と再起の決意"),
    @("SwarmDread","還元群への警戒")
)
$mIdx = 0
foreach ($c in $cultures) {
    foreach ($th in $thoughts) {
        $mIdx++
        $id = ("M{0:D2}_Thought_{1}_{2}" -f $mIdx, $c.Pascal, $th[0])
        $ref = "文化：$($c.Ja)／心情Def：INH_Thought_$($c.Pascal)_$($th[0])（$($th[1])）／特色：$($c.Style)"
        Add-Job $id "thought_flavor" "localization" `
            "$($c.Ja)の心情『$($th[1])』に関するRimWorld表示用の洗練されたラベル・説明文（EN/JA）と、この心情を抱いた入植者の短い日記・呟きバリエーション4種を作成してください。" `
            $ref 1000
    }
}

# 7. S01..S24 (24 jobs): Reduction Swarm 7 Units x 3 Threat Phases + Great Reduction Bed x 3 Stages
$swarmUnits = @(
    @("Glider","滑走体","高速偵察・奇襲・低耐久"),
    @("Ingestor","摂取体","資源・建築侵食・工兵役"),
    @("MembraneShield","膜盾体","前衛防御・射撃吸収"),
    @("PressureSpitter","圧射体","中距離酸圧射撃・制圧"),
    @("HardenedShell","凝殻体","重装甲突撃・拠点破壊"),
    @("Carrier","運搬体","群れ補給・増援搬入"),
    @("NodeCommander","中枢指揮体","戦術統率・最優先撃破目標")
)
$phases = @(
    @("Early","初期兆候（小規模偵察）"),
    @("Mid","警戒期（混成侵攻）"),
    @("Late","総力包囲（大規模攻城）")
)
$sIdx = 0
foreach ($su in $swarmUnits) {
    foreach ($ph in $phases) {
        $sIdx++
        $id = ("S{0:D2}_Swarm_{1}_{2}" -f $sIdx, $su[0], $ph[0])
        $ref = "還元群ユニット：$($su[1])（$($su[0])・特性：$($su[2])）／脅威段階：$($ph[1]) ※Anomaly用語は一切禁止"
        Add-Job $id "swarm_codex" "lore" `
            "還元群『$($su[1])』の$($ph[1])における現地偵察レポート・戦術対策メモ・撃退後記録（EN/JA）を作成してください。将来アート制作時の視覚特徴メモ（3行）も添えること。" `
            $ref 1200
    }
}
$bedStages = @(
    @("S22","Bed_Dormant","大還元床・休眠徴候（地下振動と土壌変質）"),
    @("S23","Bed_Awakening","大還元床・活性展開（周辺都市包囲と迎撃戦）"),
    @("S24","Bed_Purified","大還元床・浄化完了（六国家合同復興と土地再生）")
)
foreach ($bs in $bedStages) {
    Add-Job "$($bs[0])_Swarm_$($bs[1])" "swarm_codex" "lore" `
        "還元群の最終脅威構造『$($bs[2])』の調査記録・警報レター・浄化後年代記（EN/JA）を作成してください。※Anomaly用語は完全禁止。" `
        "対象：$($bs[2])" 1300
}

# 8. X01..X30 (30 jobs): 6 Cultures x 5 Delegated Outpost Specialties field reports & shipment invoices (EN/JA)
$specialties = @(
    @("Agriculture","農業専門（食料・薬草供給）"),
    @("Mining","採掘専門（スチール・石材・プラスチール）"),
    @("Forging","鍛造専門（部品・金属製品）"),
    @("Trade","交易専門（シルバー・各国名産仲介）"),
    @("Medicine","医薬専門（医薬品・衛生支援）")
)
$xIdx = 0
foreach ($c in $cultures) {
    foreach ($sp in $specialties) {
        $xIdx++
        $id = ("X{0:D2}_Outpost_{1}_{2}" -f $xIdx, $c.Pascal, $sp[0])
        $ref = "文化圏：$($c.Ja)（$($c.Nation)）／委任拠点専門：$($sp[1])"
        Add-Job $id "delegated_outpost" "lore" `
            "$($c.Ja)圏内に設けた『$($sp[1])』委任拠点の定期報告書・輸送ドロップポッド送り状・冬季備蓄警戒メッセージ（EN/JA）を作成してください。" `
            $ref 1100
    }
}

# 9. U01..U24 (24 jobs): Player Guides, 8 Scenario Quickstarts, 4 DLC Synergy Guides, Release Notes & FAQ (EN/JA)
$guides = @(
    @("U01","StartGuide_Starmound","星墓単独開始シナリオ：最初の30日攻略ガイド"),
    @("U02","StartGuide_Irontree","鉄樹単独開始シナリオ：最初の30日攻略ガイド"),
    @("U03","StartGuide_Forge","炉単独開始シナリオ：最初の30日攻略ガイド"),
    @("U04","StartGuide_Whitecrown","白冠単独開始シナリオ：最初の30日攻略ガイド"),
    @("U05","StartGuide_Tidering","潮環単独開始シナリオ：最初の30日攻略ガイド"),
    @("U06","StartGuide_Skymark","空標単独開始シナリオ：最初の30日攻略ガイド"),
    @("U07","StartGuide_MixedSix","六文化混成開拓（8人）シナリオ：序盤の役割分担ガイド"),
    @("U08","StartGuide_FrontierCaravan","辺境交易隊（6人）シナリオ：初動交易ルートガイド"),
    @("U09","DlcGuide_BaseOnly","DLCなし（Baseのみ）での継承圏の遊び方と縮退仕様ガイド"),
    @("U10","DlcGuide_Royalty","Royalty連携ガイド：6国家×3階級（全18爵位）と勅許支援"),
    @("U11","DlcGuide_Ideology","Ideology連携ガイド：8ミーム・8祭典・6文化様式"),
    @("U12","DlcGuide_Biotech","Biotech連携ガイド：300遺伝子・16異種族・ゼノパック合成"),
    @("U13","DlcGuide_Odyssey","Odyssey連携ガイド：軌道リレー網・古代遺跡スキャン"),
    @("U14","FeatureGuide_CityDistrict","24都市市街区マップ訪問（Tier 1〜4）＆使節交渉ガイド"),
    @("U15","FeatureGuide_TreatiesCouncil","六国家条約（全18枠）＆合同評議会（4大決議）活用ガイド"),
    @("U16","FeatureGuide_OrderTerminal","六文化特注発注端末（全36品）＆割引最大化のコツ"),
    @("U17","FeatureGuide_TechExchange","6大協働技術交流協定＆協働建築・装備の使い所"),
    @("U18","FeatureGuide_SiegeDefense","都市包囲警報・3D安全度オーバーレイ・解放作戦ガイド"),
    @("U19","FeatureGuide_DelegatedColonies","多拠点委任システム・食料輸送・5専門産出ガイド"),
    @("U20","FeatureGuide_LiraChronicle","ストーリーテラー《リラ・継ぎ手》・季節祭・年代記ガイド"),
    @("U21","FeatureGuide_ProsperityScore","長期非脱出目標：繁栄度スコア1000点＆5段階称号ガイド"),
    @("U22","Faq_Compatibility","導入・ロード順・既存セーブ互換・よくある質問（FAQ 15問）"),
    @("U23","ReleaseNotes_0417","Steam Workshop 公開用リリースノート v0.4.17（日英）"),
    @("U24","SteamShowcase_Highlights","Steam Workshop スクリーンショット用キャプション12枚分（日英）")
)
foreach ($g in $guides) {
    Add-Job "$($g[0])_$($g[1])" "player_guide" "guide" `
        "『$($g[2])』の分かりやすいプレイヤー向けガイド（日本語＋英語要点）をMarkdown形式で作成してください。専門用語を避け、初心者でも迷わない具体的手順を含めること。" `
        "テーマ：$($g[2])" 1400
}

$queueObj = [pscustomobject]@{
    BatchId     = "local-strata-batch3-20261214"
    CreatedAt   = (Get-Date).ToString("o")
    TotalJobs   = $jobs.Count
    Jobs        = $jobs
}
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH3_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
