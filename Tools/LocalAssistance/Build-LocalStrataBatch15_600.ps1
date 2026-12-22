[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch15-20261218"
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

# 1. GE001..GE150 (150 jobs): 300-Gene Browser 2-Gene Synergy & Exclusion Warning Tips
$domains = @("感覚・視力","知性・研究","肉体・耐久","環境・温度","精神・医療","代謝・食料")
$n1 = 0
for ($i = 0; $i -lt 150; $i++) {
    $n1++
    $c = $cultures[$i % 6]
    $d1 = $domains[$i % 6]
    $d2 = $domains[($i + 1 + [int]($i / 30)) % 6]
    Add-Job ("GE{0:D3}_GeneSynergy_{1}" -f $n1, $c.Key) "gene_synergy_tips" "lore" `
        "300遺伝子ブラウザ試作台向けの『2遺伝子シナジー＆排他衝突注意』解説カード #$n1（強み・代償・代謝補整のコツ、JA/EN）を作成してください。" `
        "文化軸：$($c.Ja) / 領域ペア：$d1 × $d2 / カード番号：#$n1" 740
}

# 2. SV001..SV150 (150 jobs): Reduction Swarm Tactical Defense & Biome Counterplay Guides
$swarmUnits = @("滑走体","摂取体","膜盾体","圧噴体","硬化殻体","担送体","節指揮体","大還元床")
$biomes = @("温帯平地","鬱蒼森林","山岳要塞","沿岸湿地","極寒雪原","乾燥砂漠")
$n2 = 0
for ($i = 0; $i -lt 150; $i++) {
    $n2++
    $u = $swarmUnits[$i % 8]
    $b = $biomes[$i % 6]
    $c = $cultures[$i % 6]
    Add-Job ("SV{0:D3}_SwarmTactic_{1}" -f $n2, $c.Key) "swarm_tactical_guides" "lore" `
        "還元群司令部向けの地形別・装備別対策ガイド #$n2（布陣のコツ・白化膜対処・被害軽減策、ホラー禁止、JA/EN）を作成してください。" `
        "主な敵性体：$u / 地形：$b / 推奨協力文化装備：$($c.Ja) / 番号：#$n2" 740
}

# 3. FM001..FM150 (150 jobs): Generational Legacy Family Letters & Keepsakes (6 cultures x 25)
$famOccasions = @(
    "創設者から10年後の市長へ宛てた手紙","祖父から孫の成人式へ贈る言葉","異文化夫婦の結婚5周年記念メモ","初めて生まれた星の子への名付けの由来",
    "委任拠点へ旅立つ若者へ渡すお守りメモ","本拠地へ無事帰還した家族の再会日記","熟練職人から一番弟子へ譲る愛用の道具","老いた医師が残す手作りの薬草帳",
    "冬至の夜に囲炉裏で語る初代開拓の思い出","遠方の首都へ留学する子からの便り","新しい家に最初の一本の木を植えた日","初めて自分たちで作ったパンを分け合った日",
    "亡き創設者の追悼碑へ添えた花と言葉","異文化の隣人から届いた出産祝い","子どもが描いた『この星の家』の地図","次世代へ引き継ぐ農園の種袋メモ",
    "街の鐘楼が完成した日の家族写真風記録","初めて六国合同祭へ参加した子どもの日記","長い旅から戻ったキャラバン隊長の土産話","兄弟で協力して建てた最初の工房",
    "白冠の聖堂医に命を救われた家族の礼状","星墓の記録庫に収められた一族の系譜","鉄樹の苗木を三代にわたって育てた記録","潮環の水路橋を渡った夏の思い出","空標の灯台から見た満天の星の手記"
)
$n3 = 0
foreach ($c in $cultures) {
    foreach ($fo in $famOccasions) {
        $n3++
        Add-Job ("FM{0:D3}_Family_{1}" -f $n3, $c.Key) "generational_family_letters" "lore" `
            "『開拓世代記・継承アーカイブ』に収録する温かな家族・世代間の手紙＆思い出記録（JA/EN）を作成してください。" `
            "文化：$($c.Ja) / 場面：$fo" 760
    }
}

# 4. GD001..GD150 (150 jobs): Complete Player Handbook & World Glossary (150 entries)
$guideCats = @("全19画面UI操作ガイド","6文化・6国家・24都市用語辞典","序盤〜中盤の経済・外交戦略","終盤《この星の家》＆L4大都市攻略","4DLC連携＆0-DLC安心プレイ手引き")
$n4 = 0
for ($i = 0; $i -lt 150; $i++) {
    $n4++
    $gc = $guideCats[$i % 5]
    $c = $cultures[$i % 6]
    Add-Job ("GD{0:D3}_Handbook_{1:D3}" -f $n4, $n4) "player_handbook_glossary" "lore" `
        "『継承圏 完全攻略＆世界観読本』項目 #$n4（見出し・わかりやすい解説200字・実践ワンポイント、JA/EN）を作成してください。" `
        "章：$gc / 関連文化：$($c.Ja) / 連番：#$n4" 740
}

$queueObj = [pscustomobject]@{ BatchId="local-strata-batch15-20261218"; CreatedAt=(Get-Date).ToString("o"); TotalJobs=$jobs.Count; Jobs=$jobs }
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH15_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
