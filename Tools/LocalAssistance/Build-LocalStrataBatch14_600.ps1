[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch14-20261218"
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

function Add-Job([string]$id, [string]$category, [string]$mode, [string]$task, [string]$refText, [int]$maxTokens = 780) {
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

# 1. CT001..CT150 (150 jobs): Player City L1-L4 & 4 Specializations 3-Choice Civic Events
$cityEvents = @(
    "市場通りの拡張請願","夜間照明と治安巡回の強化","異文化留学生の受入申請","病院病棟の増築と薬品備蓄","工芸ギルドの品質認定会",
    "冬期暖房網の共同点検","水道・衛生設備の刷新","迎賓館での六国夕食会","若手技術者の試作展示会","図書館・記録室の一般開放",
    "城壁・防衛拠点の景観調和","キャラバン駐車場の混雑対策","音楽堂・広場の市民演奏会","農園と工房の人員融通","首都宣言に向けた市民投票",
    "特化転換をめぐる評議会討論","避難所スペースの常設化","他国建築家の視察受入","老朽施設の計画的改修","子どもたちの学び舎開設",
    "特産品ブランドの認証登録","季節市の出店枠配分","消防・防災訓練の実施","外交使節団の常駐館整備","次世代都市憲章の起草"
)
$n1 = 0
foreach ($c in $cultures) {
    foreach ($ce in $cityEvents) {
        $n1++
        Add-Job ("CT{0:D3}_Civic_{1}" -f $n1, $c.Key) "player_city_civic_events" "lore" `
            "プレイヤー都市格（L1〜L4）向けの平和的3択市政イベント（状況・3択と予想影響・結末、JA/EN）を作成してください。" `
            "文化基調：$($c.Ja) / 市政案件：$ce" 780
    }
}

# 2. WR001..WR150 (150 jobs): All 15 Six-Nation Pairs x 10 Bilateral World News & Mediation Events
$pairScenes = @(
    "二国間の新通商協定調印","国境交易税の摩擦と調停要請","合同防衛演習の開催発表","文化芸術交流展の開幕","災害時の緊急物資融通",
    "希少資源の共同採掘合意","国境警備の誤解と平和解決","技術者交換プログラム始動","停戦後の復興協力覚書","六国評議会での共同提案"
)
$n2 = 0
for ($i = 0; $i -lt $cultures.Count; $i++) {
    for ($j = $i + 1; $j -lt $cultures.Count; $j++) {
        $c1 = $cultures[$i]; $c2 = $cultures[$j]
        foreach ($ps in $pairScenes) {
            $n2++
            Add-Job ("WR{0:D3}_Pair_{1}_{2}" -f $n2, $c1.Key, $c2.Key) "interstate_news_15pairs" "lore" `
                "6×6外交マトリクス＆『継承圏報知』用の二国間国際ニュースとプレイヤー仲裁3択メモ（JA/EN）を作成してください。" `
                "二国ペア：$($c1.Ja)（$($c1.Nation)） × $($c2.Ja)（$($c2.Nation)） / 事案：$ps" 780
        }
    }
}

# 3. OC001..OC150 (150 jobs): Occupation Governance, Priority Evacuation & Recapture Human Drama (150 items)
$ocThemes = @(
    "子どもと負傷者を最優先する退避指揮官の日誌","最後の街を離れる夜、持ち出した種子と道具の記録","新天地野営地で再び火を熾した朝の手記",
    "占領下都市の元文化を守る現地自治代表の演説","共同行政で復興が進む街並みの報告","直接統治の摩擦を和らげる復興支援物資の到着",
    "失陥都市に残留した住民からの無事連絡メモ","軍事奪還作戦の前夜、民間被害最小化の誓い","外交返還交渉が妥結した日の歓喜の書簡",
    "奪還した旧拠点で当時の建物と再会した記録","捕虜・逃亡住民が家族と再会した場面","元文化の広場を修復し終えた記念碑文",
    "二重徴税を禁じ純税収を透明化した会計報告","旧国へ街を平和返還する式典の挨拶","避難用運搬動物の積載計画を練る補給官メモ",
    "包囲予告を受け冷静に重要物資を選別する記録","復興資材スチール30で修繕された診療所の礼状","反乱兆候の理由を対話で解消した記録",
    "暫定保護統治の開始にあたっての布告文","戦火を乗り越えた市民たちの合同感謝祭","失陥台帳を大切に保管し続けた記録官の独白",
    "退避キャラバンが友好都市へ無事到着した速報","戦後修復率100%を達成した日の鐘の音","再起した開拓地が再びL2町へ育った記録","平和統治の模範として六国に称えられた記事"
)
$n3 = 0
foreach ($c in $cultures) {
    foreach ($ot in $ocThemes) {
        $n3++
        Add-Job ("OC{0:D3}_OccDrama_{1}" -f $n3, $c.Key) "occupation_evacuation_drama" "lore" `
            "占領都市統治＆退避・奪還台帳 UI 用の人間味あふれる記録・書簡（JA/EN）を作成してください。" `
            "関連文化：$($c.Ja) / 場面：$ot" 780
    }
}

# 4. IN001..IN150 (150 jobs): Intrigue Evidence Dossiers, Cipher Fragments & False-Flag Corrections (6 nations x 25)
$inTypes = @(
    "国境交易所での不審な夜間着陸報告","使節団の連絡途絶に関する調査票","守備隊の異常移動を捉えた観測記録","暗号電文の解読断片（事実裏付け）","港湾積荷目録の不自然な改ざん跡",
    "第三国商船による目撃証言録","通行証の偽造発覚レポート","悪天候による航路変更が誤伝された冤罪証拠","第三勢力による偽装工作の判明報告","使節調査（無料・摩擦小）の現地報告書",
    "専門調査網（80銀）による極秘照合レポート","誤報訂正と誠実な謝罪文（友好+8）","謝罪を受け入れた相手国からの返書","案A：正式抗議と再交渉の外交文書","案A：賠償スチール45受領の確認書",
    "案B：六国公開糾弾と厳格制裁の声明文","案B：第三国からの支持表明メッセージ","案C：水面下の黙認と裏補償240銀の覚書","案C：自国信用ログに残された苦渋の記録","援軍無断撤回の弁明書と反証",
    "敵対国との秘密協定疑惑の検証記録","輸出品横流しルート追跡メモ","通行権軍事悪用の国境監視ログ","国境都市寝返り工作の未然防止報告","調査局の年次透明性・冤罪防止レビュー"
)
$n4 = 0
foreach ($c in $cultures) {
    foreach ($it in $inTypes) {
        $n4++
        Add-Job ("IN{0:D3}_Dossier_{1}" -f $n4, $c.Key) "intrigue_dossiers" "lore" `
            "秘密工作・裏切り調査局 UI の証拠カード＆外交文書ドラフト（JA/EN）を作成してください。" `
            "対象国：$($c.Ja)（$($c.Nation)） / 文書種別：$it" 760
    }
}

$queueObj = [pscustomobject]@{ BatchId="local-strata-batch14-20261218"; CreatedAt=(Get-Date).ToString("o"); TotalJobs=$jobs.Count; Jobs=$jobs }
$queuePath = Join-Path $BatchDir "queue.json"
[IO.File]::WriteAllText($queuePath, ($queueObj | ConvertTo-Json -Depth 6), $utf8)
Write-Output ("BATCH14_READY total={0} queue={1}" -f $jobs.Count, $queuePath)
