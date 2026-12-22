param(
    [string]$InputPath = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261218-wave9\patches\436a-CleanReleaseDocs_v0418.md'),
    [string]$OutputPath = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261218-wave9\436b-Verification.md')
)
$ErrorActionPreference = 'Stop'
$text = [IO.File]::ReadAllText((Resolve-Path -LiteralPath $InputPath), [Text.Encoding]::UTF8)
$hash = (Get-FileHash -LiteralPath $InputPath -Algorithm SHA256).Hash
$findings = New-Object 'System.Collections.Generic.List[string]'
$results = New-Object 'System.Collections.Generic.List[string]'
function Check($ok, [string]$name, [string]$detail) {
    if ($ok) { $results.Add("- PASS: $name — $detail") }
    else { $results.Add("- FAIL: $name — $detail"); $findings.Add($name) }
}
$badDlc = [regex]::Matches($text, '(?i)anomaly|アノマリー|异常|異常DLC')
Check ($badDlc.Count -eq 0) 'Excluded DLC name' ("matches=" + $badDlc.Count)
$terms = @(
    @('星墓','Starmound'), @('鉄樹','Irontree'), @('炉','Forge'), @('白冠','Whitecrown'),
    @('潮環','Tidering'), @('空標','Skymark'), @('還元群','Reduction Swarm'),
    @('継承圏','Inheritance Sphere'), @('リラ・継ぎ手','Lira, the Inheritor'), @('この星の家','Home on This World')
)
foreach ($pair in $terms) {
    Check ($text.Contains($pair[0]) -and $text.Contains($pair[1])) 'Canonical term' ($pair[0] + ' / ' + $pair[1])
}
# This conservative character list is a screening aid, not a language classifier.
$simplified = [regex]::Matches($text, '[龙国华汉语简体这为与万专东丝业丛两严个丰临丽举么义乌乐乔习乡书买乱争于亏云亚产亩亲亿仅从仓仪们价众优会伞伟传伤伦伪余佥侠侣侥侦侧侨侩侪侬俩俭债倾偿储儿兑党兰关兴养兽冈册写军农冲决况冻净减凑凤凭凯击划刘则刚创删别制剑剂剧劝办务动励劲劳势区医华协单卖卢卫却厂厅历厉压厌厍厢县参双发变叙叠叶号叹吗听启吴呐呕呗员呛呜咏咙咛响哑哒哓哔哕哗哙哜哝哟唛唝唠唡唢唣唤啧啬啭啮啰啴啸喷喽喾嗫嗳嘘嘤嘱噜嚣团园围图圆圣场坏块坚坛坝坞坟坠垄垒垦垩垫垭垱垲垴埘埙埚埯堑堕墙壮声壳处备复够头夹夺奋奖奥妇妈妆妩妪妫姗姹娄娅娆娇娈娱娲娴婴婵婶媪嫒嫔嫱孙学宁宝实宠审宪宫宽宾寝对寻导寿将尔尘尝尧尴尸尽层屃届属屡屿岁岂岖岗岘岙岚岛岭岳岽岿峃峡峥峦崂崃崭嵘嵚嵝巅巩币帅师帐帘帜带帧帮帱帻帼幂干并广庄庆庐庑库应庙庞废廪开异弃张弥弯弹强归当录彟彻征径徕御忆忏忧忾怀态怂怃怄怅怆怜总怼怿恋恳恶恸恹恺恻恼恽悦悬悭悯惊惧惨惩惫惬惭惮惯愠愤愿慑懑懒懔戆戏戗战戬户扑执扩扫扬扰抚抛抟抠抡抢护报担拟拢拣拥拦拨择挂挚挛挜挝挞挟挠挡挣挤挥挦捞损捡换捣据掳掴掷掸掺揽搀搁搂搅携摄摆摇摈摊撄撑撵撷撸撺擞攒敌敛数斋斓斗斩断无旧时旷昙昼显晋晌晒晓晔晕晖暂术朴机杀杂权条来杨极构枞枢枣枪枫枭柜柠标栈栋栏树样核桠桡桢档桥桦桧桨桩梦检棂椁椟椠椤椭楼概榄榇榈榉槛槟槠横樯樱橱橹橼檩欢欧歼殁殇残殒殓殚殡毁毂毕毙毡毵气氢氩氲汇汉汤沟没沣沤沥沦沧沪泞泪泶泷泸泺泻泼泽洁洒洼浃浅浆浇浊测浍济浏浑浒浓浔浕涂涌涛涝涞涟涠涡涣涤润涧涨涩渊渌渍渎渐渔渖渗温湾湿溃溅滚滞满滤滥滨滩滪漤潆潇潋潍潜澜濒灏灭灯灵灶灾灿炉炖炜炝点炼炽烁烂烃烛烟烦烧烨烩烫烬热焕焖焘爱爷牍牦牵牺犊状犷犹狈狝狞独狭狮狯狰狱狲猎猕猡猪猫献獭獬玛玑玚玮环现玱玺珐珑珰珲琐琼瑶瑷璎瓒电画畅疗疟疠疡疬疮疯疱疴痒痖痨痪痫瘘瘪瘫瘾瘿癞癣癫皑皱盏盐监盖盗盘眍眦眬着睁睐睑瞒瞩矫矶矾矿砀码砖砗砚砜砺砻砾础硕确碍碛碜碱礼祎祢祯祷祸禀禄禅离秃秆种积称秽秾稆税稳穑穷窃窍窑窜窝窥窦窭窿竖竞笃笋笔笕笺笼笾筑筛筝筹签简箓箦箧箨箩箪箫篑篓篮篱簖籁类籼粜粤粝粪粮紧纠纡红纣纤约级纨纩纪纫纬纭纯纰纱纲纳纵纶纷纸纹纺纻纽纾线绀练组绅细织终绉绊绍绎经绑绒结绕绘给绚络绝绞统绠绡绢绣绥继绨绩绪绫续绮绯绰绳维绵绶绷绸综绽绾绿缀缁缂缃缄缅缆缇缈缉缋缌缎缏缓缔缕编缗缘缙缚缛缜缝缟缠缡缢缣缤缥缦缧缨缩缪缫缬缭缮缯缰缱缲缳缴缵罂网罗罚罢罴羁羟翘耢耧耸耻聂聋职联聩聪肃肠肤肮肾肿胀胁胆胜胶脉脏脐脑脚脱脸腊腘腭腻腼腾膑臜舆舰舱舻艰艳艺节芈芗芜苇苈苋苌苍苎苏苹范茎茏茑茔茕茧荆荐荙荚荛荜荞荟荠荡荣荤荥荦荧荨荩荪荫荬荭药莅莱莲莳莴莶获莸莹莺莼萝萤营萦萧萨葱蒇蒉蒋蒌蓝蓟蓠蓣蓥蓦蔷蔹蔺蕲蕴薮藓虏虑虚虫虬虽虾虿蚀蚁蚂蚕蚬蛊蛋蛮蛰蛱蛲蛳蛴蜕蜗蜡蝇蝈蝉蝼蝾螀螨蟏衅衔补表衬衮袄袅袜袭装裆裢裣裤裥褛褴襁见观规觅视觇览觉觊觋觌觎觏觐觑触觯誉誊计订讣认讥讦讧讨让讪讫训议讯记讲讳讴讵讶讷许讹论讼讽设访诀证诂诃评诅识诈诉诊诋诌词诎诏译诒诓诔试诖诗诘诙诚诛诜话诞诟诠诡询诣诤该详诧诨诩诫诬语诮误诰诱诲诳说诵诶请诸诹诺读诼诽课诿谀谁谂调谄谅谆谈谊谋谌谍谎谏谐谑谒谓谔谕谖谗谘谙谚谛谜谟谢谣谤谥谦谧谨谩谪谫谬谭谮谯谰谱谲谳谴谵谶谷豮贝贞负贡财责贤败账货质贩贪贫贬购贮贯贰贱贴贵贶贷贸费贺贻贼贽贾贿赀赁赂赃资赅赆赇赈赉赊赋赌赍赎赏赐赓赔赕赖赘赙赚赛赜赞赠赡赢赣赵赶趋趱跃跄践跷跸跹跻踊踌踪踬踯蹑蹒蹰蹿躏躜躯车轧轨轩转轭轮软轰轱轲轳轴轵轶轸轹轺轻轼载轾轿辁辂较辄辅辆辇辈辉辊辋辍辎辏辐辑输辔辕辖辗辘辙辚辞辟边辽达迁过迈运还这进远违连迟迩迳迹适选逊递逻遗遥邓邝邬邮邹邺邻郁郏郐郑郓郦郧郸酝酱酽酾酿释里鉴銮鋈錾钆钇针钉钊钋钌钍钎钏钐钑钒钓钔钕钗钙钚钛钜钝钞钟钠钡钢钣钤钥钦钧钨钩钪钬钮钯钰钱钲钳钴钵钶钷钹钺钻钼钽钾钿铀铁铂铃铄铅铆铈铉铊铋铌铍铎铐铑铒铕铗铙铛铜铝铞铠铡铢铣铤铥铦铧铨铩铪铫铬铭铮铯铰铱铲铳铴铵银铷铸铺铼链铿销锁锂锃锄锅锆锇锈锉锊锋锌锍锎锏锐锑锒锓锔锕锖锗锘错锚锛锝锟锠锡锢锣锤锥锦锨锩锪锫锬锭键锯锰锱锲锴锶锷锸锹锺锻锼锾锿镀镁镂镄镅镆镇镉镊镋镌镍镎镏镐镑镒镓镔镕镖镗镘镙镚镛镜镝镞镟镡镢镣镤镥镦镧镨镩镪镫镬镭镯镰镱镲镳镴镶长门闩闪闫闭问闯闰闱闲闳间闵闶闷闸闹闺闻闽闾闿阀阁阂阃阄阅阆阈阉阊阋阌阍阎阏阐阑阒阔阕阖阗阙阚队阳阴阵阶际陆陇陈陉陕陧陨险随隐隶隽难雏雠雳雾霁霭靓静靥鞑鞒鞯韦韧韩韪韫韬页顶顷项顺须顼顽顾顿颀颁颂预颅领颇颈颉颊颌颍颏颐频颓颔颖颗题颚颛颜额颞颟颠颡颢颤颥颦颧风飏飒飓飕飘飙飞饥饧饨饩饪饫饬饭饮饯饰饱饲饴饵饶饷饺饼饽饿馁馄馅馆馇馈馊馋馍馏馐馑馒馓馔馕马驭驮驯驰驱驳驴驶驷驸驹驺驻驼驽驾驿骀骁骂骄骅骆骇骈骊骋验骏骐骑骒骓骖骗骘骚骛骜骝骞骟骠骡骢骣骤骥骧髅髋髌鬓魇鱼鱿鲁鲂鲅鲆鲇鲈鲋鲍鲎鲐鲑鲒鲔鲕鲚鲛鲜鲞鲟鲠鲡鲢鲣鲤鲥鲦鲧鲨鲩鲫鲭鲮鲰鲱鲲鲳鲴鲵鲷鲸鲺鲻鲼鲽鳄鳅鳆鳇鳊鳋鳌鳍鳎鳏鳐鳓鳔鳕鳗鳘鳙鳜鳝鳟鳢鸟鸠鸡鸢鸣鸥鸦鸨鸩鸪鸫鸬鸭鸯鸱鸲鸳鸵鸶鸷鸸鸹鸺鸽鸾鸿鹁鹂鹃鹄鹅鹆鹇鹈鹉鹊鹋鹌鹎鹏鹑鹕鹗鹘鹚鹛鹜鹞鹣鹤鹦鹧鹨鹩鹪鹫鹬鹭鹰鹱鹳鹾麦麸黄黉黡黩黪黾鼋鼍鼹齐齑齿龀龄龃龅龆龇龈龉龊龋龌龙龚龛龟]')
$screen = @($simplified | ForEach-Object { $_.Value } | Sort-Object -Unique) -join ''
$results.Add('- INFO: Simplified-character screening candidates (includes Japanese/shared forms): ' + $screen)
$results.Add('- UNVERIFIED: A character blacklist cannot establish the absence of Simplified Chinese; human language review required.')
$findings.Add('Simplified Chinese zero cannot be established by character screening')
$blocks = [regex]::Matches($text, '(?ms)^```xml\s*\r?\n(.*?)^```\s*$')
Check ($blocks.Count -eq 3) 'XML block count' ("count=" + $blocks.Count)
$ids = @('inheritance.core','inheritance.world','inheritance.colony')
for ($i = 0; $i -lt $blocks.Count; $i++) {
    try {
        $settings = New-Object System.Xml.XmlReaderSettings
        $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
        $settings.XmlResolver = $null
        $reader = [System.Xml.XmlReader]::Create((New-Object IO.StringReader($blocks[$i].Groups[1].Value)), $settings)
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        try { $doc.Load($reader) } finally { $reader.Dispose() }
        $id = $doc.SelectSingleNode('/ModMetaData/packageId').InnerText
        $deps = @($doc.SelectNodes('/ModMetaData/modDependencies/li/packageId') | ForEach-Object { $_.InnerText })
        $after = @($doc.SelectNodes('/ModMetaData/loadAfter/li') | ForEach-Object { $_.InnerText })
        $expected = if ($i -eq 0) { '' } else { 'inheritance.core' }
        Check ($i -lt 3 -and $id -ceq $ids[$i] -and ($deps -join ',') -ceq $expected -and ($after -join ',') -ceq $expected) 'XML package/dependency' $id
    } catch { Check $false 'XML parsing' $_.Exception.Message }
}
$urls = @([regex]::Matches($text, 'https?://[^\s<>\)\]]+') | ForEach-Object { $_.Value })
$expectedUrl = 'https://github.com/ousuke092816-debug/rimworld.mod'
Check ($urls.Count -eq 2 -and @($urls | Where-Object { $_ -cne $expectedUrl }).Count -eq 0) 'Dependency URL consistency' ("count=" + $urls.Count + '; ' + $expectedUrl)
$results.Add('- UNVERIFIED: URL reachability and repository suitability were not checked; no Workshop item IDs are supplied.')
$results.Add('- UNVERIFIED: Candidate explicitly contains description excerpts and FAQ replacement fragments, not complete release text; unlisted FAQ entries were not reviewed.')
$findings.Add('Full description and FAQ absent')
$lines = @('# 436b independent verification', '', ('Input: ' + (Resolve-Path -LiteralPath $InputPath).Path), ('SHA256: ' + $hash), '', 'Result: INCOMPLETE / not a clean-release PASS', '') + $results + @('', 'Scope: Static inspection of the supplied candidate only. No game or save compatibility assertion.', 'Usage limits: tool unavailable; begin/end observations missing.', '')
[IO.File]::WriteAllLines([IO.Path]::GetFullPath($OutputPath), [string[]]$lines, (New-Object Text.UTF8Encoding($false)))
if ($badDlc.Count -gt 0) { throw "Excluded DLC name rejected; see report." }
if ($findings.Count -gt 0) { Write-Output ("INCOMPLETE: " + ($findings -join '; ')); exit 1 }
