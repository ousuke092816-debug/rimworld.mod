[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch17-20261218"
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

# 1. DL4_001..DL4_150 (150 jobs): Deep 4-DLC Specific Flavor & Gameplay Guides (Royalty 40 / Ideology 40 / Biotech 40 / Odyssey 30)
$n1 = 0
for ($i = 1; $i -le 40; $i++) {
    $n1++; $c = $cultures[($i - 1) % 6]
    Add-Job ("DL4_{0:D3}_Royalty_{1}" -f $n1, $c.Key) "dlc_royalty_deep" "lore" `
        "Royalty 連携（非帝国ルート・六国家公的役職・個人名誉と外交信用の分離・勅許支援）のイベント文＆運用メモ #$i（JA/EN）を作成してください。" `
        "DLC：Royalty / 文化：$($c.Ja) / 連番：#$i" 740
}
for ($i = 1; $i -le 40; $i++) {
    $n1++; $c = $cultures[($i - 1) % 6]
    Add-Job ("DL4_{0:D3}_Ideology_{1}" -f $n1, $c.Key) "dlc_ideology_deep" "lore" `
        "Ideology 連携（8ミーム・季節祭典・聖遺物・異文化共存説教）の儀礼テキスト＆説教スピーチ #$i（JA/EN）を作成してください。" `
        "DLC：Ideology / 文化：$($c.Ja) / 連番：#$i" 740
}
for ($i = 1; $i -le 40; $i++) {
    $n1++; $c = $cultures[($i - 1) % 6]
    Add-Job ("DL4_{0:D3}_Biotech_{1}" -f $n1, $c.Key) "dlc_biotech_deep" "lore" `
        "Biotech 連携（子どもの成長学習・異文化混成児・300遺伝子バンク運用・代謝均衡）の温かいエピソード＆ヒント #$i（JA/EN）を作成してください。" `
        "DLC：Biotech / 文化：$($c.Ja) / 連番：#$i" 740
}
for ($i = 1; $i -le 30; $i++) {
    $n1++; $c = $cultures[($i - 1) % 6]
    Add-Job ("DL4_{0:D3}_Odyssey_{1}" -f $n1, $c.Key) "dlc_odyssey_deep" "lore" `
        "Odyssey 連携（軌道リレー走査・古代継承遺跡探索・グラヴ技術代替研究・0-DLC 地上測量互換）の探査ログ #$i（JA/EN）を作成してください。" `
        "DLC：Odyssey / 文化：$($c.Ja) / 連番：#$i" 740
}

# 2. CM001..CM150 (150 jobs): Tactical Defense & Peaceful Security Battle Logs (6 cultures x 25)
$cmScenes = @(
    "城壁前での初陣防衛","反響銃による中距離制圧","吹き矢による森林奇襲防衛","水圧連射による進撃阻止","長弓部隊の斉射支援",
    "狙撃手による節指揮体排除","散弾銃による近接突破迎撃","膜盾体の側面包囲戦術","硬化殻体への重火器集中","大還元床の吸気弁制圧",
    "同盟援軍の劇的な到着","負傷者の安全な後方搬送","民間人避難誘導の成功","夜間照明と監視塔の連携","雪中防衛戦の持久戦",
    "砂塵嵐の中の計器防衛","防衛成功後の迅速な施設修繕","白化膜の中和清掃作業","捕虜の人道的保護と送還","防衛英雄への感謝式典",
    "委任拠点への緊急空輸救援","キャラバン護衛隊の無事生還","都市包囲網の突破作戦","失陥拠点の無血外交奪還","平和維持パトロールの平穏な一日"
)
$n2 = 0
foreach ($c in $cultures) {
    foreach ($cs in $cmScenes) {
        $n2++
        Add-Job ("CM{0:D3}_DefenseLog_{1}" -f $n2, $c.Key) "tactical_defense_logs" "lore" `
            "戦術防衛・平和維持の簡潔な戦闘記録＆振り返り教訓（残酷描写禁止、JA/EN）を作成してください。" `
            "中心文化：$($c.Ja) / 場面：$cs" 740
    }
}

# 3. EC001..EC150 (150 jobs): Colony Economy & Supply Chain Case Studies (6 cultures x 25)
$ecThemes = @(
    "初年度の安定シルバー確保術","通商協定の優先締結ルート","10日配当を最大化する外交計画","特注発注端末36品のおすすめ購入順","良品保証を活かした装備更新",
    "裁定増殖に頼らない健全な交易路","冬季の食料備蓄安全ライン","本拠地と農業委任拠点の連携","採掘委任拠点からのスチール安定供給","鍛造委任拠点のコンポーネント量産",
    "交易宿場委任拠点の銀収支設計","医薬委任拠点の薬草・医薬品備蓄","運搬動物と積載重量の最適編成","24都市Tier1〜4の品揃え活用","文化祭投資と友好リターンの均衡",
    "協働技術交流6種の投資対効果","24機能建築の施設リンク優先順","発電・電力収支の安定化","占領都市の純税収と復興投資バランス","難民支援の食料コストと外交利益",
    "短期客員120銀の活用テクニック","L2→L3都市昇格の資産計画","L3→L4大都市のインフラ投資","60アイテム収集コレクション計画","長期10年経済の安定ポートフォリオ"
)
$n3 = 0
foreach ($c in $cultures) {
    foreach ($et in $ecThemes) {
        $n3++
        Add-Job ("EC{0:D3}_Economy_{1}" -f $n3, $c.Key) "economy_case_studies" "lore" `
            "継承圏の経済・補給・都市経営ガイド記事（実践数値目安・注意点、JA/EN）を作成してください。" `
            "開始文化例：$($c.Ja) / 経済テーマ：$et" 740
    }
}

# 4. UI001..UI150 (150 jobs): All 29 UI Screens Beginner Tutorial & Q&A (29 screens x 5 + 5 overview)
$uiScreens = @(
    "01_ワールドダッシュボード","02_委任拠点ダッシュボード","03_六国家条約＆合同評議会","04_六文化特注発注端末","05_300遺伝子ブラウザ＆試作台",
    "06_六国情勢＆6x6外交マトリクス","07_この星の家5段階＆憲章","08_継承圏報知5日新聞","09_自都市L1〜L4＆4特化","10_秘密工作・裏切り調査局",
    "11_占領都市統治＆退避奪還台帳","12_委任名簿＆3択戦略危機","13_還元群司令部＆生態図鑑","14_開拓世代記・継承アーカイブ","15_都市交流・客員・市況メモ",
    "16_世界プリセット＆4DLC設定","17_キャラバン編成＆輸送計画","18_協働技術＆60品傑作ボード","19_24都市アトラス＆安全統計","20_リラ年代記＆季節祭シアター",
    "21_貿易収支＆関税トレンド台帳","22_文化祭カレンダー＆プランナー","23_難民受入＆人道支援センター","24_異文化師弟＆技の継承窓口","25_六国家公的役職＆勅許コンソール",
    "26_委任医療トリアージ管理盤","27_委任拠点Tier1〜3拡張台帳","28_24機能建築＆施設リンク図鑑","29_軌道リレー遺跡＆総合実績館","30_全画面連携＆初心者スタートガイド"
)
$qaAngles = @("この画面で最初に押すべきボタン","序盤〜中盤の活用コツ","よくある勘違いと注意点","セーブ互換・0-DLC時の安心挙動","他画面と連動させると楽しい連携例")
$n4 = 0
foreach ($us in $uiScreens) {
    foreach ($qa in $qaAngles) {
        $n4++
        Add-Job ("UI{0:D3}_Guide" -f $n4) "ui_tutorial_qa" "lore" `
            "プログラミングやMODに詳しくないプレイヤーにも一目でわかる UI 操作ガイド＆Q&A（JA/EN）を作成してください。" `
            "対象画面：$us / 質問切り口：$qa" 720
    }
}

$queueObj = [pscustomobject]@{ BatchId="local-strata-batch17-20261218"; CreatedAt=(Get-Date).ToString("o"); TotalJobs=$jobs.Count; Jobs=$jobs }
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH17_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
