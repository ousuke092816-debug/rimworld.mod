$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root 'work\codex-terra-wave11\516b-Verification.md'
$files = @('Docs\PlayerGuide\06_FourDlcAndTroubleshootingFaq_JA.md', 'Docs\PlayerGuide\06_FourDlcAndTroubleshootingFaq_EN.md')
$errors = New-Object System.Collections.Generic.List[string]
$results = New-Object System.Collections.Generic.List[string]
$terms = @(
    @('星墓','Starmound'), @('鉄樹','Irontree'), @('炉','Forge'), @('白冠','Whitecrown'),
    @('潮環','Tidering'), @('空標','Skymark'), @('還元群','Reduction Swarm'),
    @('継承圏','Inheritance Sphere'), @('リラ・継ぎ手','Lira, the Inheritor'), @('この星の家','Home on This World')
)
$expectedHeadings = @(
    @('# 4 DLC 連携と困ったときの FAQ','## はじめに','## ハブでできること','## セーブと FAQ'),
    @('# Four-DLC integration and troubleshooting FAQ','## Getting started','## Using the hub','## Saves and FAQ')
)
# Characters that are simplified forms not normally used as Japanese shinjitai.
$simplifiedOnly = '这为来们国经关现发还进过时说对从开无会后里点个与将种动应该见让长门东车书马鱼鸟龙爱实学习语话请问问题难体头边处变条万专业两严丧个人临丽举义乌乐乔习乡买乱争于亏云亚产亩亲亿仅从仓仪价众优伙传伤伦伪体余佣佥侠侣侥侦侧侨侩侪侬俣俦俨俩俪俭债倾偿储儿兑党兰关兴养兽内冈册写军农冯冲决况冻净凉减凑凛几凤凭凯击刘则刚创删别刬刽剂剐剑剧劝办务动励劲劳势勋匀区医华协单卖卢卫却卤厅历厉压厌厕厘县参双収叠叶号叹吓吗吕听启吴呐呜咏咙咛咝咤咴哑哒哓哔哕哗哙哜哝哟唛唝唠唡唢唣唤唿啧啬啭啮啰啴啸喷喽嗫嗳嘘嘤噜噼嚣团园围图圆圣场坏块坚坛坝坞坟坠垄垆垒垦垩垫垭垲垴埙埚埝埯堑堕墙壮声壳壶处备复够头夹夺奋奖奥妇妈妆妪妩妫姗姜娄娅娇娈娱娲娴婴婵婶媪嫒嫔嫱孙学宁宝实宠审宪宫宽宾寝对寻导寿将尔尘尝尧尸尽层属屡屦屿岁岂岖岗岚岛岭岳峡峥峦崂崃崭嵘巅巩巯币帅师帐带帮帜帡幂广庄庆庐库应庙庞废廪开异弃张弥弯弹强归当录彝彻径徕御忆忏忧怀态怂怃怄怅怆怜总怼怿恋恒恳恶恸恹恺恻恼恽悦悬悭悯惊惧惨惩惫惬惭惮惯愍愠愤愿慑懑懒懔戆戋戏戗战户扑执扩扫扬扰抚抛抟抠抢护报拟拢拣拥拦拧拨择挂挚挛挞挟挠挡挣挤挥损换据掳掴掷掸掺揽搀搁搂搅携摄摆摇摈摊撄撑撵撷撸撺擞攒敌敛数斋斓斗斩断无旧时旷旸昙昼显晋晓晔晕晖暂术朴机杀杂权条来杨极构枞枢枣枥枧枨枪枫枭柜柠查标栈栉栋栌栎栏树样核根格案桥桦桧桨桩梦检棂椟椠椤椭楼榄榇榈枪樱橥橱橹橼欢欧歼殁残殒殓殚殡毁毕毙毡氇气氢氩氲汇汉汤沟没沣沤沥沦沧沪沨沩泪泶泷泸泺泻泼泽洁洒洼浃浅浆浇浈浊测浍济浏浑浓浔浕浠浡浣浤浥浨浫浬浭浮浴海浸涂涌涛涝涞涟涠涡涣涤润涨涩淀渊渍渐渔渗温湾湿溃溅滚滞满滤滥滦滨滩漓漏满滔滟滠滢滥滦滩潇潜潴澜濑濒灏灭灯灵灶灿炉炖炼炽烁烂烃烛烟烦烧烨烩烫热焕焖焘爱爷牍牦牵牺犊状犷犸犹狈狍狝狞独狭狮狯狰狱狲猃猎猕猡猪猫献獭玑玛玮环现玱玺珐珑珰珲琏琐琼瑶瑷璎瓒瓯电画畅畴疗疟疡疠疬疮疯疱疴疽疾病症痈痉痒痖痨痪痫瘅瘆瘗瘘瘪瘫瘾瘿癞癣癫皑皱盏盐监盖盗盘眍眦眬着睁睐睑瞒瞩矫矶矿码砖砗砚砜砺砻砾础硕硖硗确碍碛碜碱礼祢祯祷祸禀禄禅离秃秆种积称秽秾税稳穑穷窃窍窑窜窝窥窦窭竞笃笋笔笕笺笼筑筛筝筹签简箓箦箧箨箩箪箫篑篓篮篱簖籁籴类籼粜粤粪粮紧絷纟纠纡红纣纤约级纨纩纪纫纬纭纯纰纱纲纳纵纶纷纸纹纺纾线练组绅细织终绉绊绍绎经绑绒结绕绘给绚络绝绞统绢绣绥绦继绩绪续绮绯绰绳维绵绷绸综绽绿缀缁缂缄缅缆缉缎缓缔缕编缘缚缝缠缩缪缴缰缺罂网罗罚罢罴羁羟翘耢耧耸耻聂职联聪肃肠肤肮肴肾肿胀胁胆胜胧胨胪胫胶脉脍脏脐脑脓脚脱脸腊腻腼腾腭腻膑臜舆舰舱舻艰艳艺节芈芗芜苇苈苋苌苍苏苎苹范茎茏茑茔茕荆荐荚荛荜荞荟荠荡荣荤荥荦荧荨荩荪荫荬药莅莱莲莳莴莶获莸莹莺莼萝萤营萦萧萨葱蒋蒌蓝蓟蓠蓣蓥蓦蔷蔹蔺蔼蕲蕴薮藓虏虑虚虫虬虮虽虾虿蚀蚁蚂蚕蚝蚬蛊蛎蛏蛮蛰蛱蛲蛳蛴蜕蜗蜡蝇蝈蝉蝎蝼蝾螀螨蟏衅衔补衬衮袄袅袜袭装裆裢裣裤裥褛褴襁见观规觅视觇览觉觊觋觌觎觏觐觑触觯誉誊讠计订讣认讥讦讧讨让讪讫训议讯记讲讳讴讵讶讷许讹论讼讽设访诀证诂诃评诅识诈诉诊诋词译试诗诘诚诛话诞诟诠诡询诣诤该详诧诨诩诫诬语误诰诱诲说诵请诸诺读诽课诿谀谁调谄谅谆谈谊谋谍谎谏谐谑谒谓谚谜谢谣谤谦谨谩谪谬谭谱谲谴谵谶谷谿豮贝贞负贡财责贤败账货质贩贪贫贬购贮贯贰贱贴贵贷贸费贺贻贼贽贾贿赀赁赂赃资赅赆赇赈赉赊赋赌赎赏赐赓赔赕赖赘赙赚赛赞赠赡赢赣赵赶趋趱跃跄跞践跷跸跹跻踊踌踪踬踯躏躜躯车轧轨轩转轮软轰轱轲轳轴轵轶轷轹轺轻轼载轾轿辁辂较辄辅辆辇辈辉辊辋辍辎辏辐辑输辔辕辖辗辘辙辚辞辟辩辫边辽达迁过迈运还这进远违连迟迩迳迹适选逊递逻遗遥邓邝邬邮邹邺邻郁郏郐郑郓郦郧酝酱酽酾酿释里鉴銮錾针钉钊钋钌钍钎钏钐钑钒钓钔钕钗钙钛钝钞钟钠钡钢钣钤钥钦钧钨钩钮钯钰钱钲钳钻钵钹钺钿铀铁铂铃铄铅铆铈铉铊铋铌铍铎铐铑铒铕铗铙铛铜铝铟铠铡铣铤铥铧铨铩铬铭铮铯铰铱铲铳铴铵银铷铸铺链销锁锂锄锅锆锇锈锉锊锋锌锍锏锐锑锒锓锔锕锖锗锘错锚锛锜锝锞锟锡锢锣锤锥锦锨锩锪锫锬锭键锯锰锱锲锴锵锶锷锸锹锺锻锼锽锾锿镀镁镂镄镅镆镇镉镊镌镍镏镐镑镒镓镔镖镗镘镙镛镜镝镞镟镡镢镣镤镥镦镧镨镩镪镫镬镭镯镰镱镲镳镴镶长门闩闪闫闭问闯闰闱闲闳间闵闷闸闹闺闻闼闽闾闿阀阁阂阃阄阅阆阇阈阉阊阋阌阍阎阏阐阑阒阔阕阖阗阙阚阛队阳阴阵阶际陆陇陈陉陕陨险随隐隶隽难雏雠雳雾霁霉霭靓静韦韧韩韪韫韬韵页顶顷项顺须顽顾顿颁颂预颅领颇颈颉颊颋颌颍颎颏颐频颓颔颖颗题颙颚颛颜额颞颟颠颡颢颤颥颦颧风飏飐飑飒飓飔飕飗飘飙飚飞飨餍饣饥饧饨饩饪饫饬饭饮饯饰饱饲饴饵饶饷饺饼饽饿馀馁馄馅馆馇馈馊馋馍馏馐馑馒馓馔馕马驭驮驯驰驱驳驴驶驷驸驹驻驼驽驾驿骀骁骂骄骅骆骇骈骊骋验骏骐骑骒骓骖骗骘骚骛骜骝骞骟骠骡骢骣骤骥骧髅髋髌鬓魇鱼鲁鲂鲅鲆鲇鲈鲋鲍鲎鲐鲑鲒鲔鲕鲚鲛鲜鲞鲟鲠鲡鲢鲣鲤鲥鲦鲧鲨鲩鲫鲭鲮鲰鲱鲲鲳鲴鲵鲶鲷鲸鲺鲻鲼鲽鳄鳅鳆鳇鳊鳋鳌鳍鳎鳏鳐鳑鳒鳓鳔鳕鳖鳗鳘鳙鳜鳝鳞鳟鳡鳢鳣鸟鸠鸡鸢鸣鸥鸦鸨鸩鸪鸫鸬鸭鸮鸯鸱鸲鸳鸵鸶鸷鸸鸹鸺鸽鸾鸿鹀鹁鹂鹃鹄鹅鹆鹇鹈鹉鹊鹋鹌鹍鹎鹏鹑鹕鹗鹘鹚鹛鹜鹞鹟鹠鹡鹢鹣鹤鹥鹦鹧鹨鹩鹪鹫鹬鹭鹯鹰鹱鹲鹳鹾麦麸黄黉黡黩黪黾鼋鼍鼹齐齑齿龀龁龂龃龄龅龆龇龈龉龊龋龌龙龚龛龟'
# Exclude characters also routinely used in Japanese, including canonical terms.
$shared = '国会後里点個将種動見長東車書馬魚鳥愛実学習語話問題体頭辺処変条万専門業両厳個人臨麗挙義烏楽争于雲亜産親億僅倉儀価衆優伝傷倫偽余佣侠侶偵側僑債傾償儲児党蘭関興養獣内冊写軍農決況凍減凛凡鳳凱撃則剛創削別剣劇勧弁務励労勢勲区医華協単売衛卻歴圧厭厘県参双収叠叶号嘆呉咏姜查核根格案浮浴海浸温湿滔漏潜炉煙熱獣猪猫献環現画症疾病碁礼祈離秃税穏競筑粤欠缺羨肴脳脚脱膠臓舞虫蛇蛍蛮蝉蝎衆補装谷辞辟郁鈴銀銅鉄銭鋼金静韓風飛館験驚駅黄齊龜翔'.ToCharArray()
foreach ($ch in $shared) { $simplifiedOnly = $simplifiedOnly.Replace([string]$ch, '') }
foreach ($ch in '携数状当着断残'.ToCharArray()) { $simplifiedOnly = $simplifiedOnly.Replace([string]$ch, '') }
$texts = @()
for ($i = 0; $i -lt 2; $i++) {
    $path = Join-Path $root $files[$i]
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { $errors.Add("Missing: $($files[$i])"); $texts += ''; continue }
    try { $text = [IO.File]::ReadAllText($path, (New-Object Text.UTF8Encoding($false,$true))) } catch { $errors.Add("Invalid UTF-8: $($files[$i])"); $texts += ''; continue }
    $texts += $text
    $hits = @($text.ToCharArray() | Where-Object { $simplifiedOnly.Contains([string]$_) })
    if ($hits.Count) { $errors.Add("Simplified-only characters in $($files[$i]): $($hits -join '')") }
    $forbidden = [regex]::Matches($text, '(?i)anomaly|アノマリー|異常現象|异常现象')
    if ($forbidden.Count) { $errors.Add("Excluded DLC in $($files[$i]): $($forbidden.Count)") }
    $heads = @([regex]::Matches($text, '(?m)^#{1,6}\s+[^\r\n]+') | ForEach-Object { $_.Value.Trim() })
    if (($heads -join "`n") -cne ($expectedHeadings[$i] -join "`n")) { $errors.Add("Heading structure mismatch: $($files[$i])") }
    foreach ($pair in $terms) { if (-not $text.Contains($pair[$i])) { $errors.Add("Missing canonical term in $($files[$i]): $($pair[$i])") } }
    # All inline links must resolve locally or be well-formed HTTP(S); fragments must resolve to a heading.
    foreach ($m in [regex]::Matches($text, '(?<!\!)\[[^\]\r\n]+\]\(([^)\r\n]+)\)')) {
        $target = $m.Groups[1].Value.Trim()
        if ($target -match '^https?://') { $uri = $null; if (-not [Uri]::TryCreate($target, [UriKind]::Absolute, [ref]$uri)) { $errors.Add("Invalid URL: $target") }; continue }
        $parts = $target -split '#', 2; $linkPath = $path
        if ($parts[0]) { $linkPath = Join-Path (Split-Path $path) ([uri]::UnescapeDataString($parts[0])); if (-not (Test-Path -LiteralPath $linkPath -PathType Leaf)) { $errors.Add("Broken link: $target"); continue } }
        if ($parts.Count -gt 1) { $dest = [IO.File]::ReadAllText($linkPath); $slugs = @([regex]::Matches($dest, '(?m)^#{1,6}\s+(.+?)\s*$') | ForEach-Object { ($_.Groups[1].Value.ToLowerInvariant() -replace '[^\p{L}\p{N}_\- ]','' -replace ' ','-') }); if ($slugs -cnotcontains $parts[1].ToLowerInvariant()) { $errors.Add("Broken fragment: $target") } }
    }
    $results.Add("- $($files[$i]): headings=$($heads.Count), simplified-only hits=$($hits.Count), excluded DLC hits=$($forbidden.Count)")
}
foreach ($dlc in @('Royalty','Ideology','Biotech','Odyssey')) { foreach ($text in $texts) { if (-not $text.Contains($dlc)) { $errors.Add("Missing DLC: $dlc") } } }
$status = if ($errors.Count) { 'FAIL' } else { 'PASS' }
$report = @('# Batch 516b verification', '', "Result: **$status**", '', '## Checks', '', '- UTF-8; 10 required canonical names in each corresponding language; four DLC names; excluded DLC terms; expected aligned heading sequence; inline link destinations and local fragments.', '- Simplified-character scan uses an explicit character set after excluding common Japanese characters. Shared Han characters and contextual language cannot be classified reliably by character alone; this is not a proof of zero Chinese.', '- HTTP links are syntax checked only; no network request. Markdown reference links, HTML links and arbitrary malformed markup are outside this check.', '') + $results + @('', '## Findings', '')
if ($errors.Count) { $report += @($errors | ForEach-Object { "- $_" }) } else { $report += '- No findings within the stated checks.' }
New-Item -ItemType Directory -Path (Split-Path $output) -Force | Out-Null
[IO.File]::WriteAllLines($output, [string[]]$report, (New-Object Text.UTF8Encoding($false)))
Write-Output ($report -join "`n")
if ($errors.Count) { exit 1 }
exit 0
