param(
    [string]$GuideRoot = (Join-Path $PSScriptRoot '..\Docs\PlayerGuide'),
    [string]$ReportPath = (Join-Path $PSScriptRoot '..\work\codex-terra-wave11\511b-Verification.md')
)
Set-StrictMode -Version 2
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false, $true)
$issues = New-Object 'System.Collections.Generic.List[string]'
$details = New-Object 'System.Collections.Generic.List[string]'
$terms = @(
    @('星墓','Starmound'), @('鉄樹','Irontree'), @('炉','Forge'), @('白冠','Whitecrown'),
    @('潮環','Tidering'), @('空標','Skymark'), @('還元群','Reduction Swarm'),
    @('継承圏','Inheritance Sphere'), @('リラ・継ぎ手','Lira, the Inheritor'), @('この星の家','Home on This World')
)
$expectedJA = @('継承圏：8シナリオのスターターガイド','30日の共通手順','開始ごとの楽しみ方','星墓：最後の記録守','鉄樹：新しい根','炉：船を降りた氏族','白冠：旗のない領地','潮環：干上がった水路','空標：途絶えた観測網','混成：四つの火、ひとつの家','混成：六つの手で築く家','リラ・継ぎ手との出会い')
$expectedEN = @('Inheritance Sphere: Eight Starter Scenarios','Your first 30 days','Choose your opening','Starmound: Last Record-Keepers','Irontree: New Roots','Forge: Clan Off the Hull','Whitecrown: Bannerless Hold','Tidering: Dry Channels','Skymark: Silent Relay','Mixed: Four Fires, One Home','Mixed: A Home Built by Six Hands','Meeting Lira, the Inheritor')
$levels = @(1,2,2,3,3,3,3,3,3,3,3,2)
# This is a conservative set of simplified forms not normally used in Japanese;
# shared Han characters cannot identify a language without context.
$simplified = '这为国发还铁树后门开关应说话龙风书车东专业丛临个丰义乌乐乔习乡买乱争于亏云亚产亩亲亿仅从仓们价众优会伞伟传伤伦伪体余佣侠侣侥侦侧侨侩侪侬俭债倾偿储儿党兰关兴养兽内冈册写军农冯冲决况冻净凉减凑凤击刘则刚创删别剂剧劝办务动励劲劳势勋区医华协单卖卢卫却厂厅历厉压厌县参双变叙叠叶号叹听启吴呐员呜咏咙响哑哒哓哔哕哗哙哜哝哟唛唝唠唢唣唤啧啬啭啮啸喷喽喾嗫嗬嘘嘤嘱噜噼嚣团园围图圆圣场坏块坚坛坝坞坟坠垄垅垆垒垦垩垫垭垮垲垴埘埚埙埯堑堕墙壮声壳处备复够头夸夹夺奋奖奥妇妈妆妖妩妪妫姗姹娄娅娇娈娱娲娴婴婵婶媪嫒嫔嫱孙学宁宝实宠审宪宫宽宾寝对寻导寿将尔尘尝尧尴尸尽层届属屡屦岁岂岖岗岘岭岳岿峄峡峦岛峻崂崃崭巅币帅师帐帘帜带帧帮帷帻帼幂广庄庆庐庑库应庙庞废廪廿异弃张弥弯弹强归当录彝彻径忆忧怀态怂怃怄怅怆怜总恋恒恳恶恸恹恺恻恼恽悦悬悭悯惊惧惨惩惫惬惭惯愍愤愿慑懑懒懔戆戏户扑执扩扫扬扰抚抛抟抠抡抢护报拟拢拣拥拦拨择挂挚挛挝挞挟挠挡挣挤挥捞损换据捣掳掴掷掸掺揽搀搁搂搅携摄摆摇摈摊撑撵撷撸撺擞攒敌敛数斋斓斗斩断无旧时旷昙昼显晋晓晔晕晖暂术朴机杀杂权条来杨极构枪枫枭柜柠查标栈栉栋栏树样核根格栖桥桦桨桩梦检棂椁椟椠椭楼榄榇榈榉槛槟横樯樱橥橱橹橼欢欤欧歼残毁殴气汇汉汤沟没沣沤沥沦沧沪泪泶泷泸泺泻泼泽洁洒洼浃浅浆浇浈浊测济浏浑浒浓浔涂涌涛涝涞涟涠涡涣涤润涧涨涩渊渍渎渐渔渗温湾湿溃溅滚滞满滤滥滨滩滪漓漏演潇潜潋潍澜濑濒灭灯灵灶灿炉炖炜炝炽烁烂烃烛烟烦烧烨烩烫烬热焕焖焘爱爷牍牦牵牺犊状犷犸犹狈狞独狭狮狯狰狱狲猃猎猕猡猪猫献獭獾玛玑玙玚玟玫环现玱玺珑珐珑珰珲琏琐琼瑶瑷璎瓒电画畅疗疟疠疡疬疮疯疱疹疼痈痉痒痖痨痪瘫瘾瘿癞癣癫皑皱盏盐监盖盗盘着睁睐睑瞒瞩矫矶矾矿码砖砗砚砜砺础硕硖硗硙硚确碍碛碜碱碹磁磙礼祎祢祯祷祸禀禄禅离秃秆种积称秽秾稆税稳稻稼稽稿穆穑穷窃窍窑窜窝窥窦竞笃笋笔笺笼筑筛筝筹签简箓箦箧箨箩箪箫篑篮篱簖籁类籼粜粤粝粪粮粲粼粽精糁紧累绪续绎绐绑绒结绕绘给绚绝绞统绠绡绢绣继绩绪绫绮绯绰绳维绵绶绷绸综绽绿缀缁缂缃缄缅缆缉缎缓缔缕编缘缙缚缛缜缝缟缠缡缢缤缥缦缧缨缩缪缫缬缭缮缯缰缱缲缴缵缺缶网罗罚罢职联聪肃肠肤肮肴肾肿胀胁胆胜胶脉脍脏脐脑脓脚脱脸腊腌腘腻腼腾膑舆舰舱舻艰艳艺节芈芗芜芦苁苇苈苋苌苍苎苏苹茎茏茑茔茕茧荆荐荚荞荟荠荡荣荤荥荦荧荨荩荪荫荬荭药莅莱莲莳莴莶获莸莺莼萤营萦萧萨葱蒋蒇蒉蒋蓝蓟蓠蓣蓥蓦蔷蔹蔺蕲蕴薮藓虏虑虚虫虽虾虮蚀蚁蚂蚕蛊蛎蛏蛮蛰蛱蛲蛳蛴蜗蜡蝇蝈蝉蝎蝼蝾螀螨蟏衅衔补表衬衮袄袅袆袜袭装裆裢裣裤裥褛褴襁见观规觅视览觉觊觋觌觎觏觐觑觞触觯誉誊计订认讥讦讧讨让讪讫训议讯记讲讳讴讶讷许讹论讼讽设访诀证诂诃评诅识诈诉诊诋词译诒诓诔试诖诗诘诙诚诛诜话诞诟诠诡询诣诤该详诧诨诩诫诬语误诰诱诲诳说诵请诸诹诺读诼诽课诿谀谁谂调谄谅谆谈谊谋谌谍谎谏谐谑谒谓谔谕谖谗谘谙谚谛谜谝谟谠谡谢谣谤谥谦谧谨谩谪谫谬谭谮谯谰谱谲谳谴谵谶贝贞负贡财责贤败账货质贩贪贫贬购贮贯贰贱贲贳贴贵贶贷贸费贺贻贼贽贾贿赀赁赂赃资赅赆赇赈赉赊赋赌赍赎赏赐赓赔赕赖赘赙赚赛赜赝赞赟赠赡赢赣赵赶趋趱跃跄践跷跸跹跻踊踌踊踪踬踯蹑蹒蹿躏躜车轧轨轩转轭轮软轰轱轲轳轴轵轶轷轸轹轺轻轼载轾轿辀辁辂较辄辅辆辇辈辉辊辋辍辎辏辐辑输辔辕辖辗辘辙辚辞辟边辽达迁过迈运还进远违连迟迩迳迹适选逊递逦逻遗遥邓邝邬邮邹邻郁郏郐郑郓郦郧郸酂酝酦酱酽酾酿释鉴銮錾钆钇针钉钊钋钌钍钎钏钐钒钓钔钕钗钙钚钛钜钝钞钟钠钡钢钣钤钥钦钧钨钩钪钫钬钭钮钯钰钱钲钳钻钴钵钹钺钼钽钾钿铀铁铂铃铅铆铈铉铊铋铌铍铎铐铑铒铕铖铗铘铙铛铜铝铟铠铡铢铣铤铥铧铨铩铪铫铬铭铮铯铰铱铲铳铴铵银铷铸铺铼链铿销锁锄锅锆锇锈锉锊锋锌锍锎锏锐锑锒锓锔锕锖锗错锚锛锜锝锞锟锠锡锢锣锤锥锦锨锩锪锫锬锭键锯锰锱锲锳锴锵锶锷锸锹锺锻锼锾锿镀镁镂镃镄镅镆镇镈镉镊镋镌镍镎镏镐镑镒镓镔镕镖镗镘镙镛镜镝镞镟镠镡镢镣镤镥镦镧镨镩镪镫镬镭镮镯镰镱镲镳镴镵镶长门闪闫闭问闯闰闱闲闳间闵闷闸闹闺闻闼闽闾闿阀阁阂阃阄阅阆阇阈阉阊阋阌阍阎阏阐阑阒阔阕阖阗阙阚队阳阴阵阶际陆陈陉陕陧陨险随隐隶隽难雏雠雾霁霉霭靓静靥鞑鞒鞯韦韧韩韪韫韬页顶顷项顺须顼顽顾顿颀颁颂预颅领颇颈颉颊颋颌颍颏颐频颓颔颖颗题颚颛颜额颞颟颠颡颢颤颥颦颧风飏飐飑飒飓飔飕飗飘飙飚飞饥饧饨饩饪饫饬饭饮饯饰饱饲饴饵饶饷饸饹饺饻饼饽饿馀馁馂馃馄馅馆馇馈馉馊馋馍馏馐馑馒馓馔馕马驭驮驯驰驱驳驴驶驷驸驹驻驼驾驿骀骁骂骃骄骅骆骇骈骊骋验骏骐骑骒骓骖骗骘骚骛骜骝骞骟骠骡骢骣骤骥骦骧髅髋髌鬓鬟鱼鱿鲁鲂鲅鲆鲇鲈鲋鲍鲎鲐鲑鲒鲔鲕鲚鲛鲜鲞鲟鲠鲡鲢鲣鲤鲥鲦鲧鲨鲩鲫鲭鲮鲰鲱鲲鲳鲴鲵鲷鲸鲺鲻鳄鳅鳆鳇鳊鳋鳌鳍鳎鳏鳐鳓鳔鳕鳖鳗鳘鳙鳜鳝鳞鳟鳢鸟鸠鸡鸢鸣鸥鸦鸨鸩鸪鸫鸬鸭鸯鸱鸲鸳鸵鸶鸷鸸鸹鸺鸽鸾鸿鹀鹁鹂鹃鹄鹅鹆鹇鹈鹉鹊鹋鹌鹍鹎鹏鹑鹒鹓鹕鹖鹗鹘鹙鹚鹛鹜鹝鹞鹟鹠鹡鹢鹣鹤鹥鹦鹧鹨鹩鹪鹫鹬鹭鹮鹯鹰鹱鹳麦麸黄黉黡黩黪黾鼋鼍鼹齐齑齿龀龁龂龃龄龅龆龇龈龉龊龋龌龙龚龛龟'
# Remove characters also used in ordinary Japanese, including canonical 炉.
$shared = '為国発後門開関応話風書車東業争云産親会体余側倹債償児党内冊写軍農冗冲決況凍減創別劇勧務動励労勢区医協単売衛参双叙号呉員唄唖唸唯唾啄商団園囲図円場塊壇墳墜塗塑填壁壮声処備復頭夾奪奮賞奥婦妊妙妖姦娯婉媚嫉孫学寧実審宮宰寸寿尉屈届属岐岳峡島峻崇巌巣帆布帷幌幡幣幹広庄康廃弐弓弔弦弧弩弾弾帰当彙径忠快念怒怠怪恨恐恭息悔患悩悟悠悦悶惑惚情惨惰愁愉愚慈慌慕慢慧懇戯戚房扇把抑投抗折抱披抽拙拍拝拠拡括拭拮拷拾持指按挟捕捜捨据捺掃授掌排掘掛控推措掲描提揚換揮援損搬搭搾摂撮摘摩撃撤操擁擦攫敵敷文斗斜斥新方施旅族旗既日旨早旬旭昇昆明易昔星映春昭是昼時晩普景晴晶智暁暑暖暗暦暮暴曇月有木未末本札朱朴机杉材村条来杯東松板林枚果枝枯架柄柏某柑染柔柱柳栃株根格栽桁桃桑桟桧梁梅梓梗梢棚森植検椎楓業極構槽標横権樹橋機欄欠次欧欲歓止正武歯死殉殊殴段殺殻母毎毒比毛氏民気水氷永求汎汐汗汚江池沖沙没沢河沸油治沼沿況泉泊泌法泡波泥注泰洋洗洞津洪洲活派流浄浅浜浦浪浮浴海浸消涙涯液涵涼淑淡深混添清渇済渋渓減渡渦温港湖湯湾湿満源準溶滅滋滑滝漢漁漂漆演漠漬漸潔潜潮潤濁濃濫瀬火灯灰災炉炊炎炭点為烈烏無焦然焼煮照熟熱燃燈燕爆爪父片版牙牛牧物特犠犬犯状狂狩独狭猛猫猶獄獣玉王玩珍珠現球理琴瑞環瓜瓦甘生産用田由甲申男町画界畑留略番異畳疎疑疫疲病症痛痢痴療癒発登白百的皆皮盆益盛盟目直相省看真眠眺着睡瞳矛矢知短石砂研破硝硬確磁磨礎示社礼祈祖祝神祥祭禁福禍禎禅禿秀私秋科秒秘租秩称移税程種稲稼稿穀穂積穴究空突窓窒窮立章童端競竹笑笛符第筆等筋筒答策算管箱節範築簡籍米粉粒粗粋粘粛粧精糖糸系紅紀約級純素索紫累細終組経結給統絵絶絹継続綱網緑線編練縁縄縦繁繊缶罪置署羊美群義羽翌習翼老考者耐耕耳聖聞聴肉肌肖肘肝股肩肯育肺胃胆背胎胞胸能脂脅脈脱脳腕腰腸腹膨臓臣自至致臼舌舞舟航般船良色艶花芳芸芽若苦英茂茎草荒荘荷菊菌菜華萎落葉著葛葡葬蒸蓄蓋蔵薄薫藍藤藩藻虎虐虚虫虹蚊蛇蛍蛮蜂融血行術街衛衝衣表衰袋被裁裂装裏補裸製複襲西要覆見規視覚覧観角解言訂計訓記訪設許訳訴診証評詞詠試詩詰話該詳誇誉誌認誓誘語誠誤説読課調談諸諭諮諾謀謁謙講謝識譜警議護谷豆豊貝負財貢貧貨販責貯貴買貸費賀資賛賜賞賢質賭購赤走起超越足距跡路跳踊踏躍身車軍軒軟転軽載輪輸辛辞辰辱農辺近返迫述迷追退送逆透通速造連進遊運過道達違遠遺適遭遮選避還那邦邪邸郊郎郡部郭郵郷都配酒酢酪酬酵酷酸醜采釈里重野量金針釣鈍鉄鉛銅銘銀銭鋭鋼錠錯録鍋鍛鍵鎖鏡長門閉間関防阻附降限院除陣陪陰陳陵陶陸険陽隅隊階随隔隙際障隠隣隷難雨雪雲零雷電需震霊霜霞霧露青静非面革靴音響頂頃項順須預領頭顔額風飛食飯飲飾餌館首香馬駅騎験骨高髪鬼魂魔魚鮮鯉鯨鳥鳴鶏鶴鹿麦麺麻黄黒黙鼓鼻齢龍';
$shared += '数寝残'
foreach ($c in $shared.ToCharArray()) { $simplified = $simplified.Replace([string]$c, '') }
$docs = @{}
foreach ($lang in @('JA','EN')) {
    $file = Join-Path $GuideRoot ('01_EightScenariosStarterGuide_{0}.md' -f $lang)
    try { $content = [IO.File]::ReadAllText((Resolve-Path -LiteralPath $file).Path, $utf8) } catch { $issues.Add("$lang input unreadable: $_"); continue }
    $docs[$lang] = $content
    $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $file).Hash
    $details.Add("- $lang SHA-256: ``$hash``")
    $lines = $content -split "`r?`n"
    $heads = New-Object 'System.Collections.Generic.List[object]'
    $fence = $null
    $anchors = @{}
    $links = New-Object 'System.Collections.Generic.List[object]'
    $definitions = @{}
    for ($i=0; $i -lt $lines.Length; $i++) {
        $line = $lines[$i]; $number = $i + 1
        if ($line -match '^ {0,3}(`{3,}|~{3,})') { $mark=$Matches[1]; if ($null -eq $fence) { $fence=$mark } elseif ($mark[0] -eq $fence[0] -and $mark.Length -ge $fence.Length) { $fence=$null }; continue }
        if ($null -ne $fence) { continue }
        if ($line -match '^ {0,3}(#{1,6})\s+(.+?)\s*#*\s*$') {
            $title = $Matches[2]; $level = $Matches[1].Length
            $heads.Add(@($level,$title))
            $slug = $title.ToLowerInvariant() -replace '[^\p{L}\p{Nd}_\-\s]', '' -replace '\s','-'
            if ($anchors.ContainsKey($slug)) { $anchors[$slug]++; $slug += '-' + $anchors[$slug] } else { $anchors[$slug]=0 }
            $anchors[$slug] = 0
        } elseif ($line -match '^\s*#{1,6}\S') { $issues.Add("$lang line ${number}: malformed heading") }
        if ($line -match '^\s*\[([^\]]+)\]:\s*(\S+)') { $definitions[$Matches[1].ToLowerInvariant()] = $Matches[2] }
        foreach ($m in [regex]::Matches($line, '(?<!\\)!?\[([^\]]+)\]\(([^\s)]+)(?:\s+"[^"]*")?\)|(?<!\\)!?\[([^\]]+)\]\[([^\]]*)\]')) { $links.Add(@($number,$m)) }
        if ($line -match '(?<!\\)\[[^\]]+\]\([^)]*$') { $issues.Add("$lang line ${number}: unclosed link") }
    }
    if ($null -ne $fence) { $issues.Add("${lang}: unclosed code fence") }
    $expected = if ($lang -eq 'JA') { $expectedJA } else { $expectedEN }
    if ($heads.Count -ne $expected.Count) { $issues.Add("$lang heading count: $($heads.Count), expected $($expected.Count)") }
    for ($i=0; $i -lt [Math]::Min($heads.Count,$expected.Count); $i++) { if ($heads[$i][0] -ne $levels[$i] -or $heads[$i][1] -cne $expected[$i]) { $issues.Add("$lang heading $($i+1) differs from expected structure") } }
    foreach ($link in $links) {
        $m=$link[1]; $dest=$m.Groups[2].Value
        if (-not $dest) { $id=$m.Groups[4].Value; if (-not $id) { $id=$m.Groups[3].Value }; $id=$id.ToLowerInvariant(); if (-not $definitions.ContainsKey($id)) { $issues.Add("$lang line $($link[0]): undefined link reference $id"); continue }; $dest=$definitions[$id] }
        if ($dest -match '^(https?://|mailto:)') { continue }
        if ($dest -match '^[a-zA-Z][a-zA-Z0-9+.-]*:') { $issues.Add("$lang line $($link[0]): unsupported link scheme"); continue }
        $parts = $dest -split '#',2; $path = [Uri]::UnescapeDataString($parts[0]); $anchor = if ($parts.Count -gt 1) { [Uri]::UnescapeDataString($parts[1]) } else { '' }
        $target = if ($path) { Join-Path (Split-Path $file) $path } else { $file }
        if (-not (Test-Path -LiteralPath $target -PathType Leaf)) { $issues.Add("$lang line $($link[0]): missing link target $dest"); continue }
        if ($anchor) {
            if ($path) { $issues.Add("$lang line $($link[0]): cross-file anchors require manual validation: $dest") }
            elseif (-not $anchors.ContainsKey($anchor)) { $issues.Add("$lang line $($link[0]): missing anchor $anchor") }
        }
    }
    $hits = 0
    foreach ($c in $content.ToCharArray()) { if ($simplified.Contains([string]$c)) { $hits++; $issues.Add("$lang simplified-form candidate U+$('{0:X4}' -f [int]$c): $c") } }
    $dlcHits = [regex]::Matches($content, '(?i)anomaly|アノマリー|異常体|异常体').Count
    if ($dlcHits) { $issues.Add("$lang excluded DLC references: $dlcHits") }
    $details.Add("- $lang headings: $($heads.Count)/12; links: $($links.Count); simplified-form candidates: $hits; excluded DLC hits: $dlcHits")
}
if ($docs.Count -eq 2) {
    foreach ($term in $terms) { for ($i=0; $i -lt 2; $i++) { $lang = @('JA','EN')[$i]; if (-not $docs[$lang].Contains($term[$i])) { $issues.Add("$lang missing canonical term: $($term[$i])") } } }
    $aliases = @('Starmound(s)?\b','Iron\s+tree','Star\s+mound','White\s+crown','Tide\s+ring','Sky\s+mark','Reduction\s+Swarms\b','Inheritance\s+Spheres\b','リラ[＝=・ ]+インヘリター','還元スウォーム','星塚','鉄木')
    # Canonical Starmound must not be treated as an alias.
    $aliases = $aliases | Select-Object -Skip 1
    foreach ($lang in @('JA','EN')) { foreach ($alias in $aliases) { if ($docs[$lang] -match "(?i)$alias") { $issues.Add("$lang noncanonical term candidate: $($Matches[0])") } } }
    $details.Add('- Canonical terms: 10 required JA/EN pairs checked for presence; known variants checked.')
    $details.Add('- Chapter alignment: all 12 heading titles and levels checked against the paired outline, including eight scenarios in order.')
}
$result = if ($issues.Count -eq 0 -and $docs.Count -eq 2) { 'PASS' } else { 'FAIL' }
$report = @('# Batch 511b: Player guide verification', '', "Result: **$result**", '', '## Results', '') + @($details) + @('', '## Findings', '')
if ($issues.Count) { $report += @($issues | ForEach-Object { '- ' + $_ }) } else { $report += '- No findings within the checks described below.' }
$report += @('', '## Scope and limitations', '', '- The simplified-form check uses a conservative character list with Japanese/shared characters removed. Zero candidates is not proof that all Chinese text is absent; language and shared Han characters require contextual human review.', '- Terminology checks require the ten specified terms and reject listed variants; they do not prove all possible paraphrases or translation usage.', '- Markdown checks cover the fixed ATX heading outline, fenced blocks, inline/reference links, local files, and same-file anchors. External URLs are syntactically recognized but not fetched; cross-file anchors require manual validation. This is not a complete CommonMark parser.', '- Usage limits API unavailable in this session; begin/end raw observations and comparison are unavailable.', '- Static document audit only; no game execution.', '')
$parent = Split-Path -Parent ([IO.Path]::GetFullPath($ReportPath)); [IO.Directory]::CreateDirectory($parent) | Out-Null
[IO.File]::WriteAllText([IO.Path]::GetFullPath($ReportPath), ($report -join "`r`n"), (New-Object System.Text.UTF8Encoding($false)))
Write-Output "$result : $ReportPath"
if ($result -ne 'PASS') { exit 1 }
exit 0
