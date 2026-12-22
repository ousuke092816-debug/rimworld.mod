[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch5-20261215",
    [string]$StagedRoot = "C:\Inheritance\work\staging-mods-175036"
)

$ErrorActionPreference = "Stop"
$utf8 = New-Object System.Text.UTF8Encoding($false)
$packetsDir = Join-Path $BatchDir "packets"
$outputsDir = Join-Path $BatchDir "outputs"
New-Item -ItemType Directory -Force -Path $BatchDir, $packetsDir, $outputsDir | Out-Null

$coreDefs = Join-Path $StagedRoot "Inheritance.Core\Defs\Inheritance_17"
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
- 対象DLC：Royalty / Ideology / Biotech / Odyssey（※除外DLC名や超常ホラー表現は一切禁止）
- 言語ルール：日本語は自然な日本の漢字のみ使用し、中国語簡体字（档案/仪式/最后/建筑/基因/系统/项目/经验/训练 等）を1文字も混ぜないこと。
"@

function Add-Job([string]$id, [string]$category, [string]$mode, [string]$task, [string]$refText, [int]$maxTokens = 1000) {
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

# 1. G001..G300 (300 jobs): Deep per-gene encyclopedia entry for EVERY single gene in staged Genes_300.xml!
$genesPath = Join-Path $coreDefs "Genes_300.xml"
[xml]$gdoc = Get-Content -LiteralPath $genesPath -Raw -Encoding UTF8
$gIdx = 0
foreach ($gd in $gdoc.Defs.GeneDef) {
    $gIdx++
    $dn = [string]$gd.defName
    $lbl = [string]$gd.label
    $desc = [string]$gd.description
    $cat = [string]$gd.displayCategory
    $met = [string]$gd.biostatMet
    $stats = ""
    if ($null -ne $gd.statOffsets) {
        $pairs = @()
        foreach ($cn in $gd.statOffsets.ChildNodes) {
            if ($cn.NodeType -eq [System.Xml.XmlNodeType]::Element) { $pairs += "$($cn.Name)=$($cn.InnerText)" }
        }
        $stats = ($pairs -join ", ")
    }
    $id = ("G{0:D3}_{1}" -f $gIdx, $dn)
    $ref = "DefName: $dn`nLabel: $lbl`nCategory: $cat`nbiostatMet: $met`nStatOffsets: $stats`nOriginalDesc: $desc"
    Add-Job $id "gene_encyclopedia_300" "lore" `
        "遺伝子『$dn（$lbl）』のゲーム内遺伝子ブラウザ向け図鑑カード（EN/JA）を作成してください。(1) 自然な日本語名と1〜2文の洗練された説明文、(2) 生体メカニズムと運用上の代償（弱点）の分かりやすい解説、(3) 相性の良い役割・設備・組み合わせ提案。" `
        $ref 900
}

# 2. A01..A24 (24 jobs): All 24 Cultural Buildings blueprint lore & optimal colony placement
$aIdx = 0
foreach ($af in (Get-ChildItem -LiteralPath $coreDefs -Filter "Architecture_*.xml" -File | Sort-Object Name)) {
    [xml]$adoc = Get-Content -LiteralPath $af.FullName -Raw -Encoding UTF8
    foreach ($td in $adoc.Defs.ThingDef) {
        $aIdx++
        $dn = [string]$td.defName
        $lbl = [string]$td.label
        $desc = [string]$td.description
        $id = ("A{0:D2}_{1}" -f $aIdx, $dn)
        $ref = "BuildingDef: $dn`nLabel: $lbl`nDesc: $desc`nSourceFile: $($af.Name)"
        Add-Job $id "architecture_guide" "lore" `
            "文化建築『$dn（$lbl）』の建築図鑑＆配置ガイド（EN/JA）を作成してください。(1) 文化的背景と建築意匠の描写、(2) 施設リンク・電力・暖房/照明・防衛面での最適な配置コツ、(3) 建設職人のひとことコメント。" `
            $ref 1000
    }
}

# 3. X01..X16 (16 jobs): All 16 Xenotypes detailed species encyclopedia
$xenoPath = Join-Path $coreDefs "Xenotypes_16.xml"
[xml]$xdoc = Get-Content -LiteralPath $xenoPath -Raw -Encoding UTF8
$xIdx = 0
foreach ($xd in $xdoc.Defs.XenotypeDef) {
    $xIdx++
    $dn = [string]$xd.defName
    $lbl = [string]$xd.label
    $desc = [string]$xd.description
    $inh = [string]$xd.inheritable
    $geneList = @($xd.genes.li | ForEach-Object { [string]$_ }) -join ", "
    $id = ("X{0:D2}_{1}" -f $xIdx, $dn)
    $ref = "XenotypeDef: $dn`nLabel: $lbl`nInheritable: $inh`nDesc: $desc`nGenes: $geneList"
    Add-Job $id "xenotype_encyclopedia" "lore" `
        "異種族『$dn（$lbl）』の詳細生態図鑑＆運用ガイド（EN/JA）を作成してください。(1) 歴史と外見・気質の特徴、(2) 強みと弱点（食料・環境・得意職能）、(3) 拠点での活かし方とおすすめの装備・相棒種族。" `
        $ref 1150
}

# 4. Q01..Q18 (18 jobs): All 18 Cultural & Cooperative Exchange Research Projects completion letters
$resPath = Join-Path $coreDefs "CultureResearch.xml"
[xml]$rdoc = Get-Content -LiteralPath $resPath -Raw -Encoding UTF8
$qIdx = 0
foreach ($rd in $rdoc.Defs.ResearchProjectDef) {
    $qIdx++
    $dn = [string]$rd.defName
    $lbl = [string]$rd.label
    $desc = [string]$rd.description
    $cost = [string]$rd.baseCost
    $id = ("Q{0:D2}_{1}" -f $qIdx, $dn)
    $ref = "ResearchDef: $dn`nLabel: $lbl`nCost: $cost`nDesc: $desc"
    Add-Job $id "research_completion" "lore" `
        "研究『$dn（$lbl）』の完了報告レター＆技術論文抜粋（EN/JA）を作成してください。(1) 研究完了通知本文、(2) 解禁された技術の歴史的背景、(3) 次に目指すべき関連研究・建築の案内。" `
        $ref 1000
}

# 5. L01..L42 (42 jobs): 36 Crafting Recipes + 6 Cooperative Exchange Masterworks quality flavor
$recPath = Join-Path $coreDefs "CultureRecipes.xml"
[xml]$rcdoc = Get-Content -LiteralPath $recPath -Raw -Encoding UTF8
$lIdx = 0
foreach ($rc in $rcdoc.Defs.RecipeDef) {
    $lIdx++
    $dn = [string]$rc.defName
    $lbl = [string]$rc.label
    $desc = [string]$rc.description
    $id = ("L{0:D2}_{1}" -f $lIdx, $dn)
    $ref = "RecipeDef: $dn`nLabel: $lbl`nDesc: $desc"
    Add-Job $id "recipe_craft_lore" "lore" `
        "製作レシピ『$dn（$lbl）』の工房作業ノート（EN/JA）を作成してください。(1) 製作工程の情景描写、(2) 品質（粗悪／標準／名品／伝説）に応じた仕上がり描写、(3) 熟練職人の制作アドバイス。" `
        $ref 950
}
$exchPath = Join-Path $coreDefs "CultureExchangeItems.xml"
[xml]$edoc = Get-Content -LiteralPath $exchPath -Raw -Encoding UTF8
foreach ($et in $edoc.Defs.ThingDef) {
    $lIdx++
    $dn = [string]$et.defName
    $lbl = [string]$et.label
    $desc = [string]$et.description
    $id = ("L{0:D2}_Exch_{1}" -f $lIdx, $dn)
    $ref = "ExchangeThingDef: $dn`nLabel: $lbl`nDesc: $desc"
    Add-Job $id "exchange_masterwork" "lore" `
        "二国間協働技術の傑作『$dn（$lbl）』の共同開発秘話・設計解説・実戦評価コメント（EN/JA）を作成してください。" `
        $ref 1050
}

# 6. I01..I24 (24 jobs): Ideology 8 Memes + 8 Rituals + 6 Styles + 2 Interfaith Dialogues
$ideoItems = @(
    @("I01","Meme_Starmound","ミーム：星墓の記憶継承"),
    @("I02","Meme_Irontree","ミーム：鉄樹の根圏共生"),
    @("I03","Meme_Forge","ミーム：炉の鍛造連帯"),
    @("I04","Meme_Whitecrown","ミーム：白冠の街道守護"),
    @("I05","Meme_Tidering","ミーム：潮環の公共水利"),
    @("I06","Meme_Skymark","ミーム：空標の公開観測"),
    @("I07","Meme_MixedHarmony","ミーム：多文化共存憲章"),
    @("I08","Meme_GeneEthics","ミーム：適応改良と選択の倫理"),
    @("I09","Ritual_Starmound","祭典：星墓・碑文朗読の夜"),
    @("I10","Ritual_Irontree","祭典：鉄樹・新芽と種子の祝祭"),
    @("I11","Ritual_Forge","祭典：炉・大熔鉱炉の点灯式"),
    @("I12","Ritual_Whitecrown","祭典：白冠・雪原旗挙げの儀"),
    @("I13","Ritual_Tidering","祭典：潮環・分水門の清め祭"),
    @("I14","Ritual_Skymark","祭典：空標・星図改訂の観測会"),
    @("I15","Ritual_SixCoalition","祭典：六国家合同継承祭"),
    @("I16","Ritual_Memorial","祭典：辺境復興と鎮魂の灯火"),
    @("I17","Style_Starmound","様式：星墓様式（石造・金継ぎ意匠）"),
    @("I18","Style_Irontree","様式：鉄樹様式（生体木・葉脈意匠）"),
    @("I19","Style_Forge","様式：炉様式（鋲打鉄・耐熱陶意匠）"),
    @("I20","Style_Whitecrown","様式：白冠様式（白鎧・角飾意匠）"),
    @("I21","Style_Tidering","様式：潮環様式（白陶・青緑釉薬・銅管意匠）"),
    @("I22","Style_Skymark","様式：空標様式（淡金属・藍外装・測地意匠）"),
    @("I23","Interfaith_GeneDebate","思想対話：原型保存派と適応改良派の公開討論"),
    @("I24","Interfaith_WaterInfo","思想対話：水利共有（潮環）と情報公開（空標）の理念対談")
)
foreach ($ii in $ideoItems) {
    Add-Job "$($ii[0])_$($ii[1])" "ideology_flavor" "lore" `
        "Ideology要素『$($ii[2])』の説教・祝詞・美術解説＆ゲーム内イベントテキスト（EN/JA）を作成してください。" `
        "対象：$($ii[2])" 1050
}

# 7. C01..C26 (26 jobs): 24 Cities + 2 Neutral Frontier Crossroads — 4-Season Traveler Guide & Local Cuisine
$travelPlaces = @(
    @("C01","Starmound_T1","星墓・碑守村（Tier 1）"),@("C02","Starmound_T2","星墓・石庫町（Tier 2）"),
    @("C03","Starmound_T3","星墓・修碑市（Tier 3）"),@("C04","Starmound_T4","星墓首都・第一碑庭（Tier 4）"),
    @("C05","Irontree_T1","鉄樹・苗根村（Tier 1）"),@("C06","Irontree_T2","鉄樹・樹液町（Tier 2）"),
    @("C07","Irontree_T3","鉄樹・種環市（Tier 3）"),@("C08","Irontree_T4","鉄樹首都・万根の庭（Tier 4）"),
    @("C09","Forge_T1","炉・鉱炉村（Tier 1）"),@("C10","Forge_T2","炉・鍛路町（Tier 2）"),
    @("C11","Forge_T3","炉・工廠市（Tier 3）"),@("C12","Forge_T4","炉首都・千炉環（Tier 4）"),
    @("C13","Whitecrown_T1","白冠・角旗村（Tier 1）"),@("C14","Whitecrown_T2","白冠・街道町（Tier 2）"),
    @("C15","Whitecrown_T3","白冠・城塞市（Tier 3）"),@("C16","Whitecrown_T4","白冠首都・白冠の座（Tier 4）"),
    @("C17","Tidering_T1","潮環・水取村（Tier 1）"),@("C18","Tidering_T2","潮環・配水町（Tier 2）"),
    @("C19","Tidering_T3","潮環・浄水市（Tier 3）"),@("C20","Tidering_T4","潮環首都・分水の都（Tier 4）"),
    @("C21","Skymark_T1","空標・遠見村（Tier 1）"),@("C22","Skymark_T2","空標・中継町（Tier 2）"),
    @("C23","Skymark_T3","空標・観測市（Tier 3）"),@("C24","Skymark_T4","空標首都・灯群台（Tier 4）"),
    @("C25","Neutral_SixCross","中立境界帯・六道交差宿場（混成交易地）"),
    @("C26","Neutral_OldBeacon","中立未開拓地・旧開拓期ビーコン跡（辺境開拓拠点）")
)
foreach ($tp in $travelPlaces) {
    Add-Job "$($tp[0])_Travel_$($tp[1])" "traveler_almanac" "lore" `
        "『$($tp[2])』の四季（春・夏・秋・冬）ごとの旅人ガイド、名物料理・宿場エピソード、訪問時の短い環境描写（EN/JA）を作成してください。" `
        "地点：$($tp[2])" 1050
}

$queueObj = [pscustomobject]@{
    BatchId     = "local-strata-batch5-20261215"
    CreatedAt   = (Get-Date).ToString("o")
    TotalJobs   = $jobs.Count
    Jobs        = $jobs
}
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH5_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
