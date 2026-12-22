[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch2-20261214",
    [string]$StagedRoot = "C:\Inheritance\work\staging-mods-175036"
)

$ErrorActionPreference = "Stop"
$utf8 = New-Object System.Text.UTF8Encoding($false)
$packetsDir = Join-Path $BatchDir "packets"
$outputsDir = Join-Path $BatchDir "outputs"
New-Item -ItemType Directory -Force -Path $BatchDir, $packetsDir, $outputsDir | Out-Null

$jobs = New-Object System.Collections.Generic.List[object]

$canonicalGuard = @"
【厳守：正準固有名詞（絶対に創作・改変・中国語簡体字混入禁止）】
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
- 言語ルール：日本語は自然な日本の漢字のみ使用し、簡体字（如：档案/仪式/最后/建筑/基因 等）を1文字も混ぜないこと。
"@

function Clip-Text([string]$s, [int]$maxChars = 5500) {
    if ($null -eq $s) { return "" }
    if ($s.Length -le $maxChars) { return $s }
    return $s.Substring(0, $maxChars) + "`n...[trimmed]"
}

function Add-Job([string]$id, [string]$category, [string]$mode, [string]$task, [string]$refText, [int]$maxTokens = 1600) {
    $pktPath = Join-Path $packetsDir ($id + ".txt")
    $fullRef = $canonicalGuard + "`n`n" + $refText
    [IO.File]::WriteAllText($pktPath, (Clip-Text $fullRef 6000), $utf8)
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
    @{ Key="starmound";  Pascal="Starmound";  Ja="星墓"; Nation="碑原評議会";   Style="石造・記憶庫・金継ぎ・重装・巨体"; Cities=@("碑守村","石庫町","修碑市","第一碑庭") },
    @{ Key="irontree";   Pascal="Irontree";   Ja="鉄樹"; Nation="根海共同体";   Style="生体木・共生菌・種子・医療・森林"; Cities=@("苗根村","樹液町","種環市","万根の庭") },
    @{ Key="forge";      Pascal="Forge";      Ja="炉";   Nation="炉路氏族連盟"; Style="工業金属・鍛造・高温・重工・輸送"; Cities=@("鉱炉村","鍛路町","工廠市","千炉環") },
    @{ Key="whitecrown"; Pascal="Whitecrown"; Ja="白冠"; Nation="白冠諸侯盟約"; Style="白装甲・寒冷・護衛・街道・角と毛皮"; Cities=@("角旗村","街道町","城塞市","白冠の座") },
    @{ Key="tidering";   Pascal="Tidering";   Ja="潮環"; Nation="潮衡水務連邦"; Style="白陶・青緑釉薬・銅管・浄水配水・沿岸"; Cities=@("水取村","配水町","浄水市","分水の都") },
    @{ Key="skymark";    Pascal="Skymark";    Ja="空標"; Nation="遠標観測同盟"; Style="淡金属・藍色外装・観測塔・通信測量・高地"; Cities=@("遠見村","中継町","観測市","灯群台") }
)

# 1. A01..A24: 24 Cities Individual Lore, Market & District Visitor Dialogues (EN/JA)
$idx = 0
foreach ($c in $cultures) {
    for ($tier = 1; $tier -le 4; $tier++) {
        $idx++
        $id = ("A{0:D2}_CityLore_{1}_T{2}" -f $idx, $c.Pascal, $tier)
        $cityName = $c.Cities[$tier - 1]
        $tierLabel = @("Tier 1（村）","Tier 2（町）","Tier 3（市）","Tier 4（首都）")[$tier - 1]
        $ref = "文化：$($c.Ja)（$($c.Pascal)）／国家：$($c.Nation)／都市名：$cityName／段階：$tierLabel／特徴：$($c.Style)"
        Add-Job $id "city_lore" "lore" `
            "都市「$cityName」（$($c.Ja)・$tierLabel）の個別設定資料（EN/JA）を作成してください。(1) 都市の成り立ちと景観描写、(2) 市場地区で取引される名産品5種と商人セリフ3種、(3) 行政区の外交使節セリフ3種、(4) 還元群接近時の住民の反応。" `
            $ref 1600
    }
}

# 2. C01..C18: 18 Storyteller Lira Seasonal & Chronicle Milestone Letters (EN/JA)
$chronicles = @(
    @("C01","Spring_Starmound","春：星墓の碑文磨きと記録整理"),
    @("C02","Spring_Irontree","春：鉄樹の芽吹きと種子配布"),
    @("C03","Summer_Forge","夏：炉の大熔鉱祭と鍛冶競技"),
    @("C04","Summer_Tidering","夏：潮環の増水期と水門点検"),
    @("C05","Autumn_Whitecrown","秋：白冠の冬備え街道護衛"),
    @("C06","Autumn_Skymark","秋：空標の澄天観測と星図更新"),
    @("C07","Winter_Starmound","冬：星墓の地下記憶庫での越冬朗読"),
    @("C08","Winter_Irontree","冬：鉄樹の温室保温と薬草煎じ"),
    @("C09","Winter_Whitecrown","冬：白冠の雪原哨戒と焚火交歓"),
    @("C10","Milestone_Year1","年代記・1年目：最初の四季を越えた拠点"),
    @("C11","Milestone_Year3","年代記・3年目：六国家に名を知られる中堅拠点"),
    @("C12","Milestone_Year5","年代記・5年目：継承圏の要衝となった大拠点"),
    @("C13","Milestone_Year10","年代記・10年目：次世代へ受け継がれる永遠の故郷"),
    @("C14","Milestone_FirstAlliance","節目：初の正式同盟締結"),
    @("C15","Milestone_FirstExchange","節目：初の協働技術研究の完成"),
    @("C16","Milestone_FirstDelegated","節目：初の委任拠点設立と定期便開通"),
    @("C17","Milestone_SwarmRepelled","節目：還元群の大規模侵攻撃退"),
    @("C18","Milestone_SixNationHarmony","節目：六国家すべてとの友好達成")
)
foreach ($ch in $chronicles) {
    Add-Job ("$($ch[0])_LiraChronicle_$($ch[1])") "chronicle" "lore" `
        "ストーリーテラー《リラ・継ぎ手》がプレイヤーへ届けるレター「$($ch[2])」の日本語版・英語版ペアを作成してください。タイトル（20字以内）・本文（150〜240字）・リラの短い結びの一言を含めること。" `
        "テーマ：$($ch[2])" 1400
}

# 3. P01..P18: 6 Cultures x 3 Roles BackstoryDef & Naming Conventions (EN/JA)
$roles = @(
    @{ Code="Artisan";  Ja="職人・建築家"; Desc="建築・鍛造・工芸・記録修復・医療などの生産職" },
    @{ Code="Diplomat"; Ja="外交使節・商人"; Desc="都市間交易・条約交渉・記録管理・文化交流の担い手" },
    @{ Code="Warden";   Ja="都市衛兵・辺境守備"; Desc="街道警備・還元群防衛・哨戒・護衛の専門家" }
)
$pIdx = 0
foreach ($c in $cultures) {
    foreach ($r in $roles) {
        $pIdx++
        $id = ("P{0:D2}_Backstory_{1}_{2}" -f $pIdx, $c.Pascal, $r.Code)
        $ref = "文化：$($c.Ja)（$($c.Pascal)）／特徴：$($c.Style)／職能：$($r.Ja)（$($r.Desc)）"
        Add-Job $id "backstory" "design" `
            "$($c.Ja)の「$($r.Ja)」向けの RimWorld BackstoryDef 草案（幼少期2種＋成人期3種、日英テキスト・スキル補正・適性タグ付き）と、$($c.Ja)らしい人名（男女各10名・姓8種）を提案してください。" `
            $ref 1600
    }
}

# 4. Q01..Q12: 12 Cultural Side Quests & Envoy Commissions (EN/JA)
$quests = @(
    @("Q01","Starmound_LostStele","星墓：風化した旧碑文の拓本回収"),
    @("Q02","Starmound_GoldMend","星墓：破損した記憶器の金継ぎ修復依頼"),
    @("Q03","Irontree_BlightCure","鉄樹：辺境林の菌害対策と薬草供出"),
    @("Q04","Irontree_SeedVault","鉄樹：希少種子の低温保管と輸送護衛"),
    @("Q05","Forge_FurnaceRelight","炉：停止した前哨鍛冶炉の再点火資材調達"),
    @("Q06","Forge_AlloyTrial","炉：新型合金工具の実地試験と報告"),
    @("Q07","Whitecrown_SnowConvoy","白冠：吹雪の街道を行く補給隊の護衛"),
    @("Q08","Whitecrown_BorderPact","白冠：国境哨戒所の合同点検と報告"),
    @("Q09","Tidering_SluiceRepair","潮環：老朽水門の銅管修理資材納品"),
    @("Q10","Tidering_PureWater","潮環：沿岸難民キャンプへの浄水設備供与"),
    @("Q11","Skymark_BeaconAlign","空標：高地観測ビーコンの照準校正依頼"),
    @("Q12","Skymark_SignalDecode","空標：断片化した旧衛星通信の解読支援")
)
foreach ($q in $quests) {
    Add-Job ("$($q[0])_Quest_$($q[1])") "quest" "design" `
        "サイドクエスト「$($q[2])」の詳細設計（EN/JA）を作成してください。(1) クエスト名・依頼文、(2) 達成条件・期限・難易度バリエーション、(3) 報酬候補（シルバー・文化品・友好度）、(4) 成功／失敗時の結末レター。" `
        "クエスト：$($q[2])" 1600
}

# 5. T01..T12: 12 Cultural Art & Tale Description RulePacks (EN/JA)
$tales = @(
    @("T01","Starmound_Art","星墓の石彫・金継ぎ装飾の芸術描写ルール（RulePack）"),
    @("T02","Irontree_Art","鉄樹の木彫・植物文様の芸術描写ルール（RulePack）"),
    @("T03","Forge_Art","炉の鍛金・刻印意匠の芸術描写ルール（RulePack）"),
    @("T04","Whitecrown_Art","白冠の紋章・毛皮織物の芸術描写ルール（RulePack）"),
    @("T05","Tidering_Art","潮環の白陶・青緑釉薬画の芸術描写ルール（RulePack）"),
    @("T06","Skymark_Art","空標の星図・測量儀意匠の芸術描写ルール（RulePack）"),
    @("T07","Tale_DistrictVisit","都市地区訪問・市場交易の逸話（TaleDef）"),
    @("T08","Tale_TreatySigned","六国家条約締結の逸話（TaleDef）"),
    @("T09","Tale_ExchangeCompleted","協働技術完成の逸話（TaleDef）"),
    @("T10","Tale_SwarmDefense","還元群襲撃撃退の逸話（TaleDef）"),
    @("T11","Tale_DelegatedSupply","遠隔委任拠点への補給成功の逸話（TaleDef）"),
    @("T12","Tale_GenerationPassed","次世代への遺伝子・技術継承の逸話（TaleDef）")
)
foreach ($tl in $tales) {
    Add-Job ("$($tl[0])_ArtTale_$($tl[1])") "art_tale" "lore" `
        "$($tl[2]) のための RimWorld 芸術描写フレーズ集（モチーフ10種・構図8種・日本語／英語サンプル文5件）を作成してください。" `
        "対象：$($tl[2])" 1400
}

# 6. X01..X10: 10 QA, Terminology & Balance Audit Drafts against real staged XMLs
$coreDefs = Join-Path $StagedRoot "Inheritance.Core\Defs\Inheritance_17"
$jaCoreDir = Join-Path $StagedRoot "Inheritance.Core\Languages\Japanese\DefInjected"
$worldDefs = Join-Path $StagedRoot "Inheritance.World\Defs\Inheritance_17"

$auditTargets = @(
    @("X01","JA_Items_Audit",       (Join-Path $jaCoreDir "ThingDef\INH_CultureItems_JA.xml"), "日本語 DefInjected（66アイテム）の自然な日本語表現・誤字・用語揺れ・簡体字混入の有無を監査し改善案を挙げてください。"),
    @("X02","JA_Research_Audit",    (Join-Path $jaCoreDir "ResearchProjectDef\INH_Research_JA.xml"), "日本語 DefInjected（18研究）の表現自然さ・用語統一・説明の明確さを監査してください。"),
    @("X03","ExchangeItems_Balance",(Join-Path $coreDefs "CultureExchangeItems.xml"), "6種の協働交換アイテムのコスト・耐久・機能バランスを RimWorld バニラ基準でレビューし調整案を出してください。"),
    @("X04","FacilityLinks_Balance",(Join-Path $StagedRoot "Inheritance.Core\Patches\CultureFacilityLinks.xml"), "24文化建築の施設リンクパッチのゲームバランス・過剰バフ有無・使い勝手をレビューしてください。"),
    @("X05","LiraIncidents_Audit",  (Join-Path $worldDefs "LiraSignatureIncidents.xml"), "ストーリーテラー《リラ》の6大固有イベントの発生頻度・報酬バランス・説明文をレビューしてください。"),
    @("X06","Scenarios_Audit",      (Join-Path $coreDefs "CultureScenarios.xml"), "8開始シナリオの初期物資・人数・難易度のバランスを比較レビューしてください。"),
    @("X07","Xenotypes_Audit",      (Join-Path $coreDefs "Xenotypes_16.xml"), "16異種族の代謝値（biostatMet）・種族個性・専門職差別化のバランスをレビューしてください。"),
    @("X08","Factions_Audit",       (Join-Path $worldDefs "FactionsAndIncidents.xml"), "6国家および還元群のファクション定義・異種族比率・初期関係値をレビューしてください。"),
    @("X09","Traders_Audit",        (Join-Path $worldDefs "CultureTraders.xml"), "6文化の商人在庫テーブルの特色・シルバー量・経済バランスをレビューしてください。"),
    @("X10","ReleaseChecklist",     (Join-Path $StagedRoot "StagingManifest.json"), "Steam Workshop 正式公開前に確認すべき QA チェックリスト（0-DLC・4DLC・日本語UI・セーブ互換・アート表示・パフォーマンス）を作成してください。")
)
foreach ($at in $auditTargets) {
    $content = if (Test-Path -LiteralPath $at[2]) { Get-Content -LiteralPath $at[2] -Raw -Encoding UTF8 } else { "Target file path: $($at[2])" }
    Add-Job ("$($at[0])_Audit_$($at[1])") "audit" "review" $at[3] $content 1600
}

# 7. R01..R06: 6 Player Strategy Guides (one per culture, canonical names strictly enforced)
$rIdx = 0
foreach ($c in $cultures) {
    $rIdx++
    $id = ("R{0:D2}_PlayerGuide_{1}" -f $rIdx, $c.Pascal)
    $ref = "文化：$($c.Ja)（$($c.Pascal)）／国家：$($c.Nation)／首都：$($c.Cities[3])／特徴：$($c.Style)"
    Add-Job $id "guide" "lore" `
        "プレイヤー向けの「$($c.Ja)ルート攻略ガイド（日本語）」を作成してください。(1) 向いているプレイスタイル、(2) 1年目の立ち上げ手順、(3) おすすめの専用建築・装備・協働研究、(4) 相性の良い他国家と外交戦略、(5) 還元群への防衛戦術。" `
        $ref 1600
}

$queueObj = [pscustomobject]@{
    BatchId      = "local-strata-batch2-20261214"
    CreatedAtUtc = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    Tier         = "Tier3_UnverifiedDraftsOnly"
    TotalJobs    = $jobs.Count
    Jobs         = $jobs
}
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Host "BATCH2_QUEUE_READY total=$($jobs.Count) path=$queuePath"
