param([string]$InputDir = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261219-wave10\content-xml'))
$ErrorActionPreference = 'Stop'
try {
  $names = @('starmound','irontree','forge','whitecrown','tidering','skymark','four_fires_one_home','six_hands_home')
  $parts = @('PrologueTitle','PrologueBody','TurningTitle','TurningBody','EndingTitle','EndingBody')
  $expected = @{}; foreach ($n in $names) { foreach ($p in $parts) { $expected["INH_Story_${n}_$p"] = $true } }
  $maps = @{}
  foreach ($lang in @('JA','EN','Defs')) {
    $suffix = if ($lang -eq 'Defs') { 'Defs' } else { "Keyed_$lang" }
    $path = Join-Path $InputDir "468a-EightScenarioStories_$suffix.xml"
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader) } finally { $reader.Dispose() }
    $root = if ($lang -eq 'Defs') { 'Defs' } else { 'LanguageData' }
    if ($doc.DocumentElement.Name -cne $root) { throw "Invalid root: $lang" }
    if ($doc.OuterXml -match '(?i)anomaly') { throw "Anomaly rejected: $lang" }
    if ($lang -eq 'Defs') {
      if (@($doc.DocumentElement.ChildNodes | Where-Object { $_.NodeType -eq [System.Xml.XmlNodeType]::Element }).Count -ne 0) { throw 'Unexpected Defs content' }
      continue
    }
    $map = @{}
    foreach ($node in $doc.DocumentElement.ChildNodes) {
      if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
      $key = $node.Name
      if ($map.ContainsKey($key) -or -not $expected.ContainsKey($key)) { throw "Duplicate or unexpected key: $lang/$key" }
      if ($node.Attributes.Count -ne 0 -or @($node.ChildNodes | Where-Object { $_.NodeType -ne [System.Xml.XmlNodeType]::Text }).Count -ne 0 -or [string]::IsNullOrWhiteSpace($node.InnerText)) { throw "Invalid content: $lang/$key" }
      $map[$key] = $node.InnerText
    }
    foreach ($key in $expected.Keys) { if (-not $map.ContainsKey($key)) { throw "Missing key: $lang/$key" } }
    $maps[$lang] = $map
  }
  $jaNames = @('星墓','鉄樹','炉','白冠','潮環','空標','四つの火、ひとつの家','六つの手で築く家')
  $enNames = @('Starmound','Irontree','Forge','Whitecrown','Tidering','Skymark','Four Fires, One Home','A Home Built by Six Hands')
  for ($i = 0; $i -lt $names.Count; $i++) {
    $n = $names[$i]
    foreach ($lang in @('JA','EN')) {
      $m = $maps[$lang]; $label = if ($lang -eq 'JA') { $jaNames[$i] } else { $enNames[$i] }
      foreach ($part in @('PrologueTitle','TurningTitle','EndingTitle')) { if (-not $m["INH_Story_${n}_$part"].Contains($label)) { throw "Scenario title mismatch: $lang/$n/$part" } }
      $lira = if ($lang -eq 'JA') { 'リラ・継ぎ手' } else { 'Lira, the Inheritor' }
      foreach ($part in @('PrologueTitle','TurningBody','EndingBody')) { if (-not $m["INH_Story_${n}_$part"].Contains($lira)) { throw "Missing narrator: $lang/$n/$part" } }
      $endingName = if ($lang -eq 'JA') { 'この星の家' } else { 'Home on This World' }
      foreach ($part in @('EndingTitle','EndingBody')) { if (-not $m["INH_Story_${n}_$part"].Contains($endingName)) { throw "Missing ending: $lang/$n/$part" } }
      $sphere = if ($lang -eq 'JA') { '継承圏' } else { 'Inheritance Sphere' }
      if (-not $m["INH_Story_${n}_PrologueBody"].Contains($sphere)) { throw "Missing sphere: $lang/$n" }
    }
  }
  # Representative simplified-only characters; not an exhaustive language detector.
  $simplified = '[这为与丛丝举义乌习乡买争亏亚产亲仅从仓们众优伙传伤伦伟侦侧侨俩俭债倾偿储兰关养兽冈军农冲况冻净凉减凤凯击创删剂剧劝办务动励劲劳势协单卖卫历压厌双变叙叠吗呐呕呗员呛呜咙咛哟唤啰啸喷围图场坏块坚坛坝坞坟坠垄垒垦垫墙壮声壳处备复够头夹夺奋奖妈妆娇娱婴婵婶宁实审宪宫宽宾寝对导寿将尔尘尝岂岖岗峡峦崭巅帅师帐带帧帮庆庐库应庙庞废开异弃张弥弯弹强归当彻径忆忧怀态怂怅怜总恋恳恶恼悦悬惊惧惨惩惫惬惭惮惯愤愿懒戏战执扩扫扬扰抚抛抢护报担拟拢拣拥拦拧拨择挚挛挞挟挠挡挣挤挥损捡换掳掷掸掺揽搀搁搂搅摄摆摇摊敌敛斩断无时旷显晓晕暂机杀杂权来杨极构枢枣枪枫柜柠标栈栋栏树样档桥桦桨桩梦检楼榄槛横樱橱欢欧歼殇残殒殓殡毁毕毙气氢汇汉汤沟沥沦沧沪泞泪泷泸泻泼泽洁洒洼浅浆浇浊测济浏浑浓涛涝涟涡涣涤润涧涨涩渊渍渎渐渔渗湾湿溃溅滚滞满滤滥滨滩潇澜濑濒灭灵灶灾灿炖炜炽烁烂烛烟烦烧烩烫烬热焕爱爷牵牺犊犹狈狞狮狱猎献玛环玺珑琐电畅疗疟疡疮疯痈痉痒痨痪痫瘫瘾癞癣癫皑皱盏盐监盖盗盘睁睐睑瞒瞩矫矶矾矿码砖砚砺础硕确碍祷祸禄禅离秃秆种积称秽稳穷窃窍窑窜窝窥窦竞笃笋笔笺笼筑筛筝筹签简箩箪箫篮篱类粪粮紧纠红纤约级纪纬纯纱纲纳纵纷纸纹纺纽线练组细织终绍经绑结绕绘给络绝绞统绢绣继绩绪续绳维绵绸综绽绿缀缅缆缉缎缓缔编缘缚缝缠缤缩缴网罗罚罢羁翘耸耻聂职联聋肃肠肤肾肿胀胁胆胜胶脉脏脐脑脓脚脱脸腻腾舰舱艰艳艺节芜苇苍苏苹茎茏茧荆荐荚荞荟荡荣荤荧荫药莱莲获莹莺萝萤营萧萨葱蒋蓝蔷蔺蔼蕴藓虑虚虽虾蚀蚁蚂蚕蛊蛎蛮蛰蜕蜗蜡蝇蝉螨衅衔补衬袜袭装裤见观规觅视览觉触誉计订认讨让训议讯记讲许论设访诀证评识诉诊词译试诗诚话诞诡询该详误诱说请诸诺读课谁调谈谊谋谎谐谓谚谜谢谣谦谨谱贝贞负贡财责贤败账货质贩贪贫购贮贯贱贴贵贷贸费贺贼贿赁资赋赌赎赏赔赖赚赛赞赠赡赢赵赶趋跃践踪躯车轨轩转轮软轰轴轻载轿较辅辆辈辉辑输辖辞边辽达迁过迈运还进远违连迟迹适选逊递逻遗遥邓邮邹邻郑酝酱酿释鉴针钉钓钞钟钠钢钥钦钧钨钩钱钳钻铁铃铅铜铝铲银铸铺链销锁锋锐错锡锣锤锦键锯锻镀镁镇镜镰长门闪闭问闯闲间闷闹闻阅阐阔队阳阴阵阶际陆陈陕险随隐难雏雾霁霭靓韦韩韵页顶项顺须顾顿颁颂预领颇颈颊频颖颗题颜额颠风飓飘飞饥饭饮饰饱饲饶饼饿馆馈馋馒马驭驮驯驰驱驳驴驶驹驻驼驾驿骁骂骄骆骇骋验骏骑骗骚骤鱼鲁鲜鲸鸟鸡鸣鸥鸦鸭鸽鸿鹅鹏鹰麦齐齿龄龙龟]'
  foreach ($key in $expected.Keys) { if ($maps.JA[$key] -match $simplified) { throw "Simplified-character heuristic hit: $key ($($Matches[0]))" } }
  Write-Output 'PASS: 8 scenarios, 48 keys per language, key sets identical, canonical markers, simplified-character heuristic 0.'
  exit 0
} catch { [Console]::Error.WriteLine("FAIL: " + $_.Exception.Message); exit 1 }


