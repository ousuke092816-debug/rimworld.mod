param(
    [string]$JapanesePath = (Join-Path $PSScriptRoot '../Docs/PlayerGuide/04_DelegatedColoniesAndCaravans_JA.md'),
    [string]$EnglishPath = (Join-Path $PSScriptRoot '../Docs/PlayerGuide/04_DelegatedColoniesAndCaravans_EN.md'),
    [string]$ReportPath = (Join-Path $PSScriptRoot '../work/codex-terra-wave11/514b-Verification.md')
)
$ErrorActionPreference = 'Stop'
$issues = New-Object 'System.Collections.Generic.List[string]'
$results = New-Object 'System.Collections.Generic.List[string]'
$utf8 = New-Object System.Text.UTF8Encoding($false, $true)
$expected = @(
    @('# 委任拠点とキャラバン', '# Delegated colonies and caravans'),
    @('## 五つの専門と配属', '## Five specialties and assignments'),
    @('## 施設を育てる', '## Upgrade facilities'),
    @('## 危機の三択', '## Choose a crisis response'),
    @('## 医療トリアージ', '## Medical triage'),
    @('## 定期補給ルートを組む', '## Plan up to eight supply routes'),
    @('## 元個体保管と食品確認', '## Original-pawn custody and food preview')
)
$canonical = @(
    @('星墓', 'Starmound'), @('鉄樹', 'Irontree'), @('炉', 'Forge'),
    @('白冠', 'Whitecrown'), @('潮環', 'Tidering'), @('空標', 'Skymark'),
    @('還元群', 'Reduction Swarm'), @('継承圏', 'Inheritance Sphere'),
    @('リラ・継ぎ手', 'Lira, the Inheritor'), @('この星の家', 'Home on This World')
)
# Distinctive simplified forms, not shared Japanese characters such as 国 or 会.
$simplified = '这为与专业东丝丛两严丧个临丽举义乌乐习乡书买乱争于亏云亚产亩亲亿仅从仓仪们价众优伙传伤伦伪体余佣债倾偿儿兑党兰关兴养兽内冈册写军农冯冲决况冻净凉减几凤凭凯击刘则刚创删别刮剂剑剧劝办务动励劲劳势勋区医华协单卖卢卫却厂厅历厉压厌县参双发变叠号叶叹听启吴呐员呜咏响哑哗哟唤喷团园围图圆圣场坏块坚坛坝坟坠垄垒垦垫垮埋埙堑墙壮声壳处备复够头夸夹夺奋奖奥妇妈妆姊娄娱孙学宁宝实宠审宪宫宽宾寝对寻导寿将尔尘尝尽层属岁岂岗岛岭岳峡币帅师帐帘带帧帮庄庆庐库应庙庞废开异弃张弥弯弹强归当录彻征径忆怀态怂怜总恋恒恳恶恼悦悬惊惧惨惩惯愤愿慑战户扑执扩扫扬扰抚抛抢护报担拟拢拣拥拦择挂挚挛挞挟挠挡挣挤挥损换据掳掷掸掺揽搀搁搂搅携摄摆摇摊撑敌敛数斋斓斗斩断无旧时旷昼显晋晓暂术朴机杀杂权条来杨极构枢枣枪枫柜柠标栈栋栏树样核档桥桦检楼横樱欢欧歼残毁毕毙气汇汉汤沟没沪沦沧沨沩泪泶泷泸泺泻泼泽洁洒洼浑浓浔浒浏浑浙浚涛涝涟涡涣涤润涧涨涩渊渍渎渐渔渖渗温湾湿溃溅滚滞满滤滥滦滨滩滪漓潇潜潴澜濒灯灵灾灿炉炖炜炝点炼炽烁烂烃烛烟烦烧烨烩烫热焕焖焘爱爷牍牵犊状犷犹狈狞独狭狮狱狰狱猎猫献獭玛环现玺珐珑琐琼瑶璎瓒瓮电画畅畴疖疗疟疠疡疬疯疮疱疴痈痒痖痨痪痫痰瘫瘾瘿癞癣癫皑盐监盖盗盘眍眦眬着睁睐睑瞒瞩矫矶矿码砖砚砺砾础硁硕硖硗确碍碛碜碱碹礼祎祢祯祷祸禀禄禅离秃秆种积称秽秾稀税稳穑穷窃窍窑窝窥窜窝笃笋笔笕笺笼筑筛筝筹签简箓箦篑篓篮篱类籴粜粝粤粪粮紧纠纪约级纯纲纳纵纶纷纸纹纺纽线练组细织终绊绍经绑绒结绕绘给络绝绞统继绩续绮绯绰绳维绵绷绸综绽绿缀缆缎缓缔缕编缘缚缝缩缪缴罐网罗罚罢羁羟翘耢聂职联聪肃肠肤肮肴肾肿胀胁胆胜胶脉脏脑脚脱脸腊腘腻腾舰舱舣舲艰艳艺节芜芦苁苇苋苌苍苏苹范茎荆荐荚荞荟荡荣荤荧荨荫药莅莱莲莳莴获莹莺萝萤营萦萨葱蒇蒉蒋蓝蓟蓠蓣蓥蓦蔷蔹蔺蕴薮藓虏虑虚虫虽虾蚀蚁蚂蚕蛊蛎蛏蛮蛰蛱蛲蛳蛴蜕蜗蜡蝇蝈蝉蝼蝾螀螨蟏衅衔补衬衮袄袅袜袭装裆裢裣裤裥褛褴见观规觅视觇览觉觊觋觌觎觏觐觑触觞訾詟誉誊计订认讥讦讧讨让讪讫训议讯记讲讳讴讵讶讷许讹论讼讽设访诀证评诅识诈诉诊词译试诗诚话诞询诣诤该详诧诨诩诫诬语误诱诲说诵请诸诺读诽课谁调谅谈谊谋谍谎谏谐谑谒谓谚谜谢谣谤谦谨谩谬谭谴谶谷豮贝贞负贡财责贤败账货质贩贪贫贬购贮贯贰贱贴贵贷贸费贺贼贽贾贿赁赂赃资赅赈赉赋赌赎赏赐赔赖赚赛赞赠赢赡赣赵赶趋趱跃跄践跷跸跹跻踊踌踪踬踯蹑蹒蹿躏躜车轧轨轩转轮软轰轱轲轴轵轶轸轹轺轻轼载轾轿辁辂较辄辅辆辇辈辉辊辋辍辎辏辐辑输辔辕辖辗辘辙辚辞辟辩边辽达迁过迈运还这进远违连迟迩迳迹适选逊递逦逻遗遥邓邮邻郁郑郓郦郧酝酱酽酾酿释鉴銮錾针钉钊钙钝钞钟钢钥钦钧钩钰钱钳钻钴钵钹钾铁铃铅铆铎铜铝铡铣铧铨铬铭铮铰银铸铺链销锁锄锅锈锋锌锐错锡锣锤锦键锯锰锹锻镀镇镐镑镖镗镜镣镭镰镶长门闪闭问闯闲间闷闸闹闻闽阁阅阀阑阔阙队阳阴阵阶际陆陈陕陨险随隐隶难雏雾霁霭静靥鞑鞒鞯韦韧韩韬韵页顶顷项顺须顽顾顿颁颂预领颇颈颊频颓颖颗题额颚颜颠颤风飒飓飘飞饥饭饮饯饰饱饲饵饶饺饼饿馁馅馆馈馋馏馒馔马驭驮驯驰驱驳驴驶驹驻驼驾骂骄骆骇验骑骗骚骤骥骨髅髋髌鬓鱼鲁鲜鲤鲨鲸鸟鸡鸣鸥鸦鸭鸽鸿鹅鹤鹰麦黄齐齿龄龙龟';
# Japanese shinjitai shared with simplified Chinese cannot be classified by character alone.
$sharedJapanese = '余医体状埋旧専門業両単変国図実対導寿将尽属歳岐岳師帯庄応廃弾強当録徴径恒悦数斎断時昼晋暁術朴机殺雑権条来極構枢栃標桟棟欄検楼横欧残気没沢潔浜温灯災炉点煙煩熱献環現画塩監蓋盗盤着礼禄禅種積称税穏窃窟笛筆筑筒箇算範類粋粧粛腸肌肥肝肢肪肯育胃胞胡胴胸能脂脇脳脚脱腎臓膚芸芽花英若苦茂茎荘荷菓菌菊菜華落葉著葬蒸蔵薄薬藍藤虫蛍蛮融衆補複見観規視覧覚触訴訟証評詞試詩誠話誌誤誘説読課誰調談諸謀謡謹譲議谷豊負貢財責貧貨質販貯貫貴貸貿費賀賃賄賂資賛賜賠賢賞賦購贈贋贖践踊車軌軒転輪軟軽軸載較輝輸辞辺達遷過運還進遠違連遅適選遺郷郵隣郁酔酢酪酬酵酷酸醸釈針鈍鈴鉄鉛銅銀銃鋭鋳鋼錘錠錦錬錯録鍋鍵鎖鎮鏡鐘長門閉問閑間闘閲閣閥阜隊陽陰陣階際陸険随隠隷難雲雰雫電霧静音韻頁頂項順須頑頒頌頓頗領頬頭頻頼顔題額顎顕風飛食飯飲飢飼飽餓館馬駅駆駐駒駄駆駒駆駐験騎騒骨魚鮮鯨鳥鳴鶏麦黄黒黙齢龍亀';
$bannedNames = @('アノマリー', 'アノマリ', '異常体', '异常', 'Anomaly', 'Ludeon.RimWorld.Anomaly')
$badTerms = @('星塚', '鉄木', '白い冠', '潮の輪', '空の標', '還元スウォーム', '継承領域', 'Lira the Inheritor', 'Home on this Planet')
$texts = @()
foreach ($path in @($JapanesePath, $EnglishPath)) {
    try { $texts += [IO.File]::ReadAllText((Resolve-Path -LiteralPath $path).Path, $utf8) }
    catch { $issues.Add("Cannot read UTF-8 file: $path : $_"); $texts += '' }
}
for ($i = 0; $i -lt 2; $i++) {
    $path = @($JapanesePath, $EnglishPath)[$i]
    $text = $texts[$i]
    $heads = @([regex]::Matches($text, '(?m)^#{1,6}[ \t]+[^\r\n]+') | ForEach-Object { $_.Value.TrimEnd() })
    $want = @($expected | ForEach-Object { $_[$i] })
    if (($heads -join "`n") -cne ($want -join "`n")) { $issues.Add("Heading order or text differs: $path") }
    if ([regex]::IsMatch($text, '(?m)^#{1,6}[^#\s]')) { $issues.Add("Malformed heading: $path") }
    foreach ($c in $text.ToCharArray()) {
        if ($simplified.Contains([string]$c) -and -not $sharedJapanese.Contains([string]$c)) { $issues.Add("Simplified-character candidate U+$('{0:X4}' -f [int]$c) in $path") }
    }
    foreach ($term in $bannedNames + $badTerms) {
        if ($text.IndexOf($term, [StringComparison]::OrdinalIgnoreCase) -ge 0) { $issues.Add("Forbidden or noncanonical term '$term' in $path") }
    }
    $lines = $text -split "`r?`n"
    $fenced = $false
    $anchors = @{}
    foreach ($h in $heads) {
        $slug = ($h -replace '^#+\s+', '').ToLowerInvariant() -replace '[^\p{L}\p{Nd}\s_-]', '' -replace '\s', '-'
        if ($anchors.ContainsKey($slug)) { $issues.Add("Duplicate heading anchor '$slug' in $path") } else { $anchors[$slug] = $true }
    }
    foreach ($line in $lines) {
        if ($line -match '^\s*(```|~~~)') { $fenced = -not $fenced; continue }
        if ($fenced) { continue }
        $clean = [regex]::Replace($line, '`[^`]*`', '')
        $links = [regex]::Matches($clean, '!?\[[^\[\]]+\]\(([^\s()]+)(?:\s+"[^"]*")?\)')
        $remainder = [regex]::Replace($clean, '!?\[[^\[\]]+\]\(([^\s()]+)(?:\s+"[^"]*")?\)', '')
        if ($remainder -match '!?\[[^\]]*\]\(' -or $remainder -match '\]\([^)]*$') { $issues.Add("Malformed inline link in $path : $line") }
        foreach ($link in $links) {
            $target = $link.Groups[1].Value
            if ($target -match '^https?://') { continue }
            if ($target -match '^[a-zA-Z][a-zA-Z0-9+.-]*:') { $issues.Add("Unsupported link scheme in $path : $target"); continue }
            $parts = $target -split '#', 2
            if ($parts[0]) {
                $local = Join-Path (Split-Path -Parent (Resolve-Path -LiteralPath $path).Path) ([Uri]::UnescapeDataString($parts[0]))
                if (-not (Test-Path -LiteralPath $local -PathType Leaf)) { $issues.Add("Missing link target in $path : $target") }
                elseif ($parts.Count -gt 1 -and $parts[1]) { $issues.Add("External-file anchor not verified in $path : $target") }
            } elseif ($parts.Count -gt 1 -and -not $anchors.ContainsKey([Uri]::UnescapeDataString($parts[1]))) { $issues.Add("Missing anchor in $path : $target") }
        }
    }
    if ($fenced) { $issues.Add("Unclosed code fence: $path") }
    $results.Add("- $path : headings=$($heads.Count), inline-links=$([regex]::Matches($text, '!?\[[^\[\]]+\]\([^\r\n]*\)').Count), SHA256=$((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash)")
}
$results.Add('- Canonical term catalog: ' + (($canonical | ForEach-Object { $_[0] + ' / ' + $_[1] }) -join '; '))
$jaCount = [regex]::Matches($texts[0], [regex]::Escape('継承圏')).Count
$enCount = [regex]::Matches($texts[1], [regex]::Escape('Inheritance Sphere')).Count
if ($jaCount -eq 0 -or $enCount -eq 0) { $issues.Add('The shared canonical title is missing from one guide.') }
foreach ($pair in $canonical) {
    if ($pair[1] -eq 'Forge') { continue }
    foreach ($match in [regex]::Matches($texts[1], [regex]::Escape($pair[1]), [Text.RegularExpressions.RegexOptions]::IgnoreCase)) {
        if ($match.Value -cne $pair[1]) { $issues.Add("Noncanonical capitalization: $($match.Value)") }
    }
}
$results.Add("- Shared title occurrences: JA=$jaCount, EN=$enCount. Simplified-character candidates=0 and excluded-DLC terms=0 when findings are empty.")
$results.Add('- The catalog is checked for listed noncanonical variants; terms absent from this subject-specific guide are not required to appear. Forge in an ordinary outpost name is not treated as the proper name.')
$results.Add('- Simplified check: curated distinctive-character denylist and Chinese wording; Japanese-shared forms are excluded to avoid false positives. Zero candidates is not proof of zero Chinese language or every possible simplified character.')
$results.Add('- Markdown check covers the expected ordered headings, heading anchors, inline links, local file targets and balanced code fences; HTTP links are syntax checked only, and cross-file anchors fail closed.')
$results.Add('- Scope: static document checks only; no game execution or gameplay verification. Usage-limit API unavailable, so begin/end observations are missing.')
$status = if ($issues.Count -eq 0) { 'PASS' } else { 'FAIL' }
$report = @('# Batch 514b verification', '', "Result: **$status**", '', '## Checks', '') + @($results) + @('', '## Findings', '')
if ($issues.Count -eq 0) { $report += '- None within the stated checks.' } else { $report += @($issues | ForEach-Object { '- ' + $_ }) }
[IO.Directory]::CreateDirectory((Split-Path -Parent ([IO.Path]::GetFullPath($ReportPath)))) | Out-Null
[IO.File]::WriteAllText([IO.Path]::GetFullPath($ReportPath), (($report -join "`n") + "`n"), $utf8)
Write-Output "$status : $ReportPath (findings=$($issues.Count))"
if ($issues.Count -ne 0) { exit 1 }
exit 0
