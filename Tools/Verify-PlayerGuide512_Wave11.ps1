param(
    [string]$GuideDirectory = (Join-Path $PSScriptRoot '..\Docs\PlayerGuide'),
    [string]$ReportPath = (Join-Path $PSScriptRoot '..\work\codex-terra-wave11\512b-Verification.md')
)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false, $true)
$errorsFound = New-Object 'System.Collections.Generic.List[string]'
$linesOut = New-Object 'System.Collections.Generic.List[string]'
$pairs = @(
    @('星墓','Starmound'), @('鉄樹','Irontree'), @('炉','Forge'),
    @('白冠','Whitecrown'), @('潮環','Tidering'), @('空標','Skymark'),
    @('還元群','Reduction Swarm'), @('継承圏','Inheritance Sphere'),
    @('リラ・継ぎ手','Lira, the Inheritor'), @('この星の家','Home on This World')
)
$expected = @{
    JA = @('六文化と外交ガイド（調査中）','正準用語','六文化','条約','合同評議会','公的役職と勅許支援')
    EN = @('Six Cultures and Diplomacy Guide (work in progress)','Canonical terminology','The six cultures','Treaties','Grand Council','Offices and charter support')
}
# These characters are common simplified forms not used in standard Japanese.
# Shared Han characters cannot be classified by code point alone.
$simplified = '汉语简体国图书门风龙后发这为与专业东丝丢两严个临丽举义乌乐乔习乡买乱争于亏云亚产亩亲亿仅从仓仪们价众优会伞伟传伤伦伪体余侠侣侥侦侧侨侩侪侬俭债倾偿储儿兑兰关兴养兽内冈册写军农冲决况净凉减凑几凤凭凯击刘则刚创删别刭剂剑剧劝办务动励劲劳势勋区医华协单卖卢卫却厂厅历厉压厌厕厢县参双变叙叠号叶叹听启吴员呜咏响哑唤啸圆圣场坏块坚坛坝坟坠垄垦垫垭埙埚埯堑墙壮声壳处备复够头夺奋奖奥妇妈妆妮妇妩妪妫姗娄娅娆娇娈娱婴婵婶孙学宁宝实宠审宪宫宽宾寝对寻导寿将尔尘尝尧尸尽层届属岁岂岚岛岭岳岿峡峦币帅师帐帘帜带帮帧废开异弃张弥弯弹强归当录彻径忆忧怀态怂怃怄怅怆怜总恋恒恳恶恼悬惊惧惨惩惫惬惭惯愤愿慑懑戏战户扑执扩扫扬扰抚抛抟抠抢护报拟拢拣拥拦拨择挂挚挛挝挞挟挠挡挣挤挥损捡换据掳掷掸掺揽揿搀搁搂搅携摄摆摇摈摊撄撑撵撷撸撺擞敌敛数斋斓斗斩断无旧时旷显晋晓晕晖暂术机杀杂权条来杨极构枪枫枭柜柠查标栈栉栊栋栏树样核栾桊桠桡桢档桥桦桧桨桩梦检棂椁椟椠椤椭楼榄榇榈槛槟横樯樱橥橱橹橼欢欧歼残毁殴毕毙毵毡气氢氩氲汇汉污汤沟没沣沤沥沦沧沪沨泞泪泷泸泺泻泼泽洁洒洼浃浅浆浇浊测浍济浏浑浓浔浚浒浕涛涝涞涟涠涡涣涤润涨涩渊渍渐渔渗温湾湿溃溅滚滞滟滠满滤滥滦滨滩滪漤潇潜潋潍澜濑濒灏灭灯灵灶灿炀炉炖炜炝点炼炽烁烂烃烛烟烦烧烨烩烫烬热焕焖焘爱爷牍牦牵牺犊状犷犸犹狈狝狞独狭狮狯狰狱狲猎猕猡献獭玑玛玮环现玺珐珑琐琼瑶瑷璎瓒瓯电画畅疗疟疠疡疬疮疯痈痉痒痖痨瘘瘪瘫瘾瘿癞癣癫皑皱盏盐监盖盗盘眍眦眬着睁睐睑瞒瞩矫矶矾矿码砖砗砚砜砺砻砾础硕硖硗确硷碍碛碜碱礼祎祢祯祷祸禀禄离秃秆种积称秽秾稆税稳稻穑穷窃窍窎窑窜窝窥窦竞笃笋笔笕笺笼笾筑筛筝筹签简箓箦箧箨箩箪箫篑篓篮篱簖籁粜粤粪粮粝粜粼粽精糁系紧纟纠纡红纣纤约级纨纩纪纫纬纯纰纱纲纳纵纶纷纸纹纺纽纾线练组绅细织终绉绊绍绎经绑绒结绕绘给络绝绞统绢绣继绩绪续绮绯绰绲绳维绵绷绸综绽绿缀缁缄缅缆缉缎缓缔缕编缘缚缛缝缟缠缡缢缣缤缥缦缧缨缩缪缫缬缭缮缯缰缱缲缳缴缵网罗罚罢罴羁羟翘耢耧耸耻聂聋职联聩聪肃肠肤肾肿胀胁胆胜胶脉脍脏脑脓脔脚脱脸腊腘腭腻腾膑臜舆舰舱舻艰艳艺节芈芗芜芦苇苈苋苌苍苎苏苹范茎茏茑茔茕茧荆荐荙荚荛荜荞荟荠荡荣荤荥荦荧荨荩荪荫荬荭药莅莱莲莳莴莶获莸莹莺莼萝营萦萧萨葱蒋蒇蒉蒋蒌蓝蓟蓠蓣蓥蓦蔷蔹蔺蔼蕲蕴薮藓虏虑虚虫虽虾虿蚀蚁蚂蚕蚝蛊蛎蛏蛮蛰蛱蛲蛳蛴蜕蜗蜡蝇蝈蝉蝼蝾螀螨蟏衅衔补表衬衮袄袅袜袭装裆裢裣裤裥褛褴见观规觅视览觉觊觋觌觎觏觐觑触詟誉誊计订讣认讥讦讧讨让讪讫训议讯记讲讳讴讵讶讷许讹论讼讽设访诀证诂诃评诅识诈诉诊诋词译试诖诗诘诚诛话诞诟诠诡询诣诤该详诧诨诩诫诬语误诰诱诲诳说诵请诸诺读诽课诿谀谁谂调谄谅谆谈谊谋谌谍谎谏谐谑谒谓谔谕谖谗谙谚谛谜谟谢谣谤谦谧谨谩谪谫谬谭谮谯谰谱谲谴谵谶贝贞负贡财责贤败账货质贩贪贫贬购贮贯贰贱贴贵贷贸费贺贻贼贽贾贿赂赃资赈赉赊赋赌赍赎赏赐赓赔赕赖赘赙赚赛赜赞赠赡赢赣赵赶趋跃跄践跷跸跹跻踊踌踪踬踯蹑蹒蹰蹿躏躜车轧轨轩转轮软轰轲轴轵轶轻轼载轾轿辀较辂辅辆辇辈辉辊辋辍辎辏辐辑输辔辕辖辗辘辙辚辞辟边辽达迁过迈运还这进远违连迟迩迳迹适选逊递逻遗遥邓邝邬邮邹邻郁郑郓郏郐郧郸酂酝酦酱酽酾酿释里鉴銮錾针钉钊钋钌钍钎钏钐钒钓钔钕钗钙钛钡钣钤钥钦钧钨钩钪钫钭钮钯钰钱钲钳钴钵钹钺钻钼钽钾铁铀铂铃铄铅铆铝铜铣铨铩铭铮铰铱铲银铸铺链销锁锄锅锈锋锌锐错锚锣锤锦键锯锰锻镀镁镇镜长门闪闭问闯闰闲间闷闸闹闻闽阀阁阂阉阎阐阔阖队阳阴阵阶际陆陈险随隐隶难雏雾霁霉霭靓静面鞑鞒鞯鞴韦韩韪韫韬页顶顷项顺须顽顾顿颁颂预领颇颈颉颊颌颍颏频颓颖颗题颜额颠颡颢颤风飏飓飘飞饥饭饮饰饱饲饵饶饺饼饿馁馅馆馈馋马驭驮驯驰驱驳驴驶驹驻驼驾骂骄骆骇验骏骑骗骚骤鱼鲁鲜鲍鲸鸟鸡鸣鸥鸦鸭鸽鸿鹅鹊鹏鹤鹰麦黄齐齿龙龟';
# Japanese shinjitai and shared forms must remain allowed.
$japaneseAllowed = '会医学属当条炉点精表装誉';
$forbiddenDlc = '(?i)anomaly|アノマリー|異常体|异常体'
$docs = @{}
$headings = @{}
$linkCount = 0
$charHits = 0
$dlcHits = 0
foreach ($lang in @('JA','EN')) {
    $path = Join-Path $GuideDirectory ("02_SixCulturesAndDiplomacyGuide_{0}.md" -f $lang)
    try { $content = [IO.File]::ReadAllText([IO.Path]::GetFullPath($path), $utf8) }
    catch { $errorsFound.Add("$lang input unreadable: $($_.Exception.Message)"); continue }
    $docs[$lang] = $content
    $number = 0; $inFence = $false; $headers = New-Object 'System.Collections.Generic.List[string]'; $levels = New-Object 'System.Collections.Generic.List[int]'; $anchors = @{}
    foreach ($line in ($content -split "`r?`n")) {
        $number++
        foreach ($c in $line.ToCharArray()) { if ($simplified.Contains([string]$c) -and -not $japaneseAllowed.Contains([string]$c)) { $charHits++; $errorsFound.Add("${lang}:${number} suspicious simplified character U+$('{0:X4}' -f [int]$c)") } }
        if ($line -match $forbiddenDlc) { $dlcHits++; $errorsFound.Add("${lang}:${number} excluded DLC term") }
        if ($line -match '^\s*(`{3,}|~{3,})') { $inFence = -not $inFence; continue }
        if ($inFence) { continue }
        if ($line -match '^\s{0,3}(#{1,6})\s+(.+?)\s*#*\s*$') {
            $level = $matches[1].Length; $title = $matches[2].Trim(); $headers.Add($title); $levels.Add($level)
            $slug = [regex]::Replace($title.ToLowerInvariant(), '[^\p{L}\p{N}\p{M}_\- ]', '') -replace ' ', '-'
            if ($anchors.ContainsKey($slug)) { $anchors[$slug]++; $slug = "$slug-$($anchors[$slug])" } else { $anchors[$slug] = 0 }
            $anchors[$slug] = 0
        } elseif ($line -match '^\s{0,3}#{1,6}\S') { $errorsFound.Add("${lang}:${number} malformed heading") }
    }
    if ($inFence) { $errorsFound.Add("$lang unclosed code fence") }
    $headings[$lang] = $levels.ToArray()
    if ($headers.Count -ne $expected[$lang].Count) { $errorsFound.Add("$lang heading count mismatch: $($headers.Count)") }
    for ($i=0; $i -lt [Math]::Min($headers.Count, $expected[$lang].Count); $i++) {
        if ($headers[$i] -cne $expected[$lang][$i]) { $errorsFound.Add("$lang heading mismatch at index $i") }
        $want = 2; if ($i -eq 0) { $want = 1 }
        if ($levels[$i] -ne $want) { $errorsFound.Add("$lang heading level mismatch at index $i") }
    }
    foreach ($pair in $pairs) {
        $canonical = $pair[0] + ' (' + $pair[1] + ')'
        if (-not $content.Contains($canonical)) { $errorsFound.Add("$lang missing canonical pair: $canonical") }
    }
    # Inline local links are resolved against their source file; remote availability is not tested.
    foreach ($match in [regex]::Matches($content, '(?m)(?<!\\)\[[^\]\r\n]+\]\(([^\s)]+)(?:\s+"[^"]*")?\)')) {
        $linkCount++; $target = $match.Groups[1].Value
        if ($target -match '^(https?://|mailto:)') { continue }
        $parts = $target -split '#', 2; $filePart = [Uri]::UnescapeDataString($parts[0]); $destination = $path
        if ($filePart) { $destination = Join-Path $GuideDirectory $filePart }
        if (-not (Test-Path -LiteralPath $destination -PathType Leaf)) { $errorsFound.Add("$lang missing link target: $target"); continue }
        if ($parts.Count -gt 1 -and $parts[1]) {
            if ($filePart) { $errorsFound.Add("$lang external-file fragment requires manual review: $target") }
            elseif (-not $anchors.ContainsKey([Uri]::UnescapeDataString($parts[1]))) { $errorsFound.Add("$lang missing anchor: $target") }
        }
    }
    if ($content -match '(?m)^\s*\[[^\]]+\]:\s*\S+' -or $content -match '\]\[[^\]]*\]') { $errorsFound.Add("$lang reference-style links require manual review") }
    $linesOut.Add("- ${lang}: headings=$($headers.Count), SHA-256=$((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash)")
}
if ($headings.Count -eq 2 -and (($headings.JA -join ',') -cne ($headings.EN -join ','))) { $errorsFound.Add('JA/EN heading levels differ') }
$status = 'PASS'; if ($errorsFound.Count -gt 0 -or $docs.Count -ne 2) { $status = 'FAIL' }
$report = New-Object 'System.Collections.Generic.List[string]'
$report.Add('# Batch 512b player guide verification')
$report.Add('')
$report.Add("- Result: **$status** (defined static checks only)")
$report.Add("- Suspicious simplified-only character hits: $charHits; excluded DLC term hits: $dlcHits")
$report.Add("- Canonical pairs: 10 required in each guide; inline Markdown links checked: $linkCount")
$report.Add('- JA/EN heading titles and levels are checked against the explicitly paired six-section outline.')
foreach ($s in $linesOut) { $report.Add($s) }
$report.Add('- Limits: the simplified-character scan uses a finite denylist with Japanese/shared-character exclusions; it cannot establish absence of all Chinese text or distinguish shared Han by character alone. Terminology checks require exact paired glossary entries, not semantic validation of every occurrence. External URLs are not fetched. Markdown support is limited to ATX headings and inline links; reference links and external-file fragments require manual review.')
$report.Add('- Both guides explicitly remain incomplete: xenotypes and cultural compatibility are not covered. This result does not certify gameplay accuracy or completeness.')
$report.Add('- Usage limits: unavailable in this session; no raw API observation or comparison can be recorded.')
if ($errorsFound.Count) { $report.Add(''); $report.Add('## Findings'); foreach ($e in $errorsFound) { $report.Add("- $e") } }
$directory = Split-Path -Parent ([IO.Path]::GetFullPath($ReportPath)); [IO.Directory]::CreateDirectory($directory) | Out-Null
[IO.File]::WriteAllText([IO.Path]::GetFullPath($ReportPath), ($report -join "`n") + "`n", $utf8)
Write-Output ("{0}: {1} finding(s); report: {2}" -f $status, $errorsFound.Count, $ReportPath)
if ($status -ne 'PASS') { exit 1 }
exit 0
