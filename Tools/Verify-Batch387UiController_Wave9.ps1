$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'Source/Colony/RimWorld17DelegatedMedicalTriageController.cs'
$out = Join-Path $root 'work/codex-sprint-20261218-wave9/387b-Verification.md'
$dll = Join-Path $root 'work/build-codex-w9/b-387b/Inheritance.Colony.dll'
$s = [IO.File]::ReadAllText($source)
$results = New-Object System.Collections.Generic.List[string]
$failed = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $state = 'PASS' } else { $state = 'FAIL'; $script:failed++ }
    $script:results.Add("- $state : $name - $detail")
}
$forbidden = '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\b(?:ValueTuple|System\.Tuple)\b'
Check 'C# 5 prohibited tokens' (-not [regex]::IsMatch($s,$forbidden)) 'token scan; actual compiler /langversion:5 also used'
Check 'System.Xml.Linq' (-not $s.Contains('System.Xml.Linq')) 'target source'
Check 'Anomaly' (-not [regex]::IsMatch($s,'Anomaly','IgnoreCase')) 'target source'
$simp = '[为与专业东丝丢两严丧个临丽举么义乌乐乔习乡书买乱争于亏云亚产亩亲亿仅从仓仪们价众优会伞伟传伤伦体余佣侠侣侦侧侨侩侪侬俣俦俨俩俪俭债倾偿储儿兑党兰关兴养兽内冈册写军农冯冲决况冻净凉减凑凤凭凯击刘则刚创删别剑剂剧劝办务动励劲劳势勋区医华协单卖卢卫却厂厅历厉压厌厕厢厦厨县叁参双发变叙叶号叹听启吴员呜咏咙咛哑哗响哟唤啧啬啮嘱噜团园围图圆圣场坏块坚坛坝坞坟坠垄垒垦垫垭垮埙埚堑堕墙壮声壳处备复够头夹夺奋奖奥妇妈妆妇孙学宁宝实审宪宫宽宾寝对导寿将层属岁岂岚岛岭岳峡崭币帅师帐带帮广庄庆庐库应庙废开异弃张弹强归当录彻径忆忧怀态怜总恋恳恶恼悬惊惧惨惩惫惬惯愤愿戏户扑执扩扪扫扬扰抚抛抟抢护报担拟拢拣拥拨择挂挚挛挝挞挟挠挡挣挤挥损换据掳掴掷掸掺揽揿搀搁搂搅携摄摆摇摊敌数斋斓斗断无旧时旷旸显晋晓晔晕晖暂术朴机杀杂权条来杨极构枪枢枣柜标栋栈树样桥档检楼欢欧残毁毕气汇汉汤沟没沣沦沪泪泽洁洒浅浆浇浊测济浓浔浑浒浙涛涝涞涟涡涣涤润涨涩渊渔渗温湾湿溃溅滚滞满滤滥滨滩滩灭灯灵灶灿炉炖炜炝点炼炽烁烂烛烟烦烧烨烩烫热焕爱爷牵犹独狭狮狱猎猪猫献环现电画畅疗疯痒痪瘫皱监盘着睁矿码砖础硕确碍礼祸种称积稳穷窃窍窑窝窥竞笔笃笋笼筑筛筝筹签简粮纠红纤约级纪纯纱纲纳纵纷纸纹纺纽线练组细织终绊绍经绑结绕绘给络绝统继续绿维缓编缘缝缩网罗罚罢职联聪肃肠肤肾肿胀胆胜胶脉脏脑脚脱脸腾舰艺节芜苇苍苏苹范茎茧荡荣药获莹营萧萨蓝虑虚虫虽虾蚀蚁蚂虽蛮蛰蛾蜡蝇蝉补衬衫袭装裤见观规视览觉触誉计订认讨让训议讯记讲许论设访诀证评识诉诊词译试诗诚话诞询该详语误说请诸诺读课谁调谈谅谊谋谎谐谜谢谣谨谱谷贝负贡财责贤败账货质贩贪贫购贯贰贱贴贵费贺贼资赋赌赏赔赖赚赛赞赠赵赶趋跃车轨轩转轮软轰轻载较辅辆辈辉输辖达迁过运还这进远违连迟迹适选逊递逻遗邮邻郁郑酝酱酿释鉴针钉钓钙钝钞钟钢钥钦钧钩钮钱钳钻铁铃铅铜铝银销锁锅锈锋锐错锚锡锣锤键锯锦锻镇镜长门闪闭问闯闲间闷闹闻阁阅队阳阴阵阶际陆陈险随隐难雾静顶顷项顺须顽顾顿颁颂预领颇颈频颓颖题颜额风飞饭饮饰饱饲饶馆馈馋马驭驱驶驻驾骂骄验骑骗骚骤鱼鸟鸡鸣鸭鸦鸽鸿鹤麦黄齐齿龙龟]'
$simp = $simp.Replace('医','').Replace('数','').Replace('点','')
Check 'Simplified Chinese character heuristic' (-not [regex]::IsMatch($s,$simp)) 'character list only; shared Japanese characters excluded; cannot prove language identity'
$rules = @{ Core=@('Inheritance.World','Inheritance.Colony'); World=@('Inheritance.Colony'); Colony=@('Inheritance.World') }
foreach ($part in @('Core','World','Colony')) {
    $assemblyPath = Join-Path $root "work/build-codex-w9/b-387b/Inheritance.$part.dll"
    $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($assemblyPath)
    $hits = @($assembly.GetReferencedAssemblies() | Where-Object { $rules[$part] -ccontains $_.Name })
    Check "$part DLL references" ($hits.Count -eq 0) ("forbidden references: " + $hits.Count)
}
$calls = [regex]::Matches($s,'Scribe_\w+\.Look\s*\(\s*ref\s+\w+\s*,\s*"([^"]+)"')
$keys = @($calls | ForEach-Object { $_.Groups[1].Value })
Check 'Scribe prefix and unique keys' ($keys.Count -gt 0 -and @($keys | Where-Object { -not $_.StartsWith('INH_DelMed_') }).Count -eq 0 -and @($keys | Select-Object -Unique).Count -eq $keys.Count) ("keys: " + $keys.Count)
$collisions = @()
foreach ($f in Get-ChildItem (Join-Path $root 'Source') -Filter 'RimWorld17*.cs' -Recurse) {
    if ($f.FullName -eq $source) { continue }
    $other = [IO.File]::ReadAllText($f.FullName)
    foreach ($key in $keys) { if ($other.Contains('"' + $key + '"')) { $collisions += "$($f.FullName):$key" } }
}
Check 'Scribe collisions' ($collisions.Count -eq 0) ("collisions: " + ($collisions -join ', '))
Check 'Window size' ($s -match 'new\s+Vector2\s*\(\s*1040f?\s*,\s*680f?\s*\)') '1040 x 680'
$beg = [regex]::Matches($s,'Widgets\.BeginScrollView\s*\(').Count
$end = [regex]::Matches($s,'Widgets\.EndScrollView\s*\(').Count
Check 'Scroll and GUI cleanup' ($beg -eq 1 -and $end -eq 1 -and $s -match '(?s)finally\s*\{\s*Widgets\.EndScrollView\(\);\s*GUI\.color\s*=\s*Color\.white;\s*Text\.Font\s*=\s*GameFont\.Small;') "begin=$beg end=$end; finally cleanup"
Check 'AllPawnsDead List misuse' (-not [regex]::IsMatch($s,'AllPawnsDead')) 'no AllPawnsDead usage in target'
$choice = [regex]::Match($s,'public static int MedicineChoice\(int herbal, int industrial\)\s*\{[^}]+\}').Value
$adjust = [regex]::Match($s,'public static bool CanAdjust\(DelegatedMedicalCaseStatus status\)\s*\{[^}]+\}').Value
if ($choice -and $adjust) {
    Add-Type -TypeDefinition ("public enum DelegatedMedicalCaseStatus { Waiting, HeldUnresolved, Treated, Evacuated } public static class Batch387Logic { $choice $adjust }")
    $ok = $true
    foreach ($herbal in -1..4) { foreach ($industrial in -1..3) {
        $expected = if ($industrial -ge 1) { 1 } elseif ($herbal -ge 2) { 2 } else { 0 }
        if ([Batch387Logic]::MedicineChoice($herbal,$industrial) -ne $expected) { $ok = $false }
    } }
    foreach ($status in [Enum]::GetValues([DelegatedMedicalCaseStatus])) {
        if ([Batch387Logic]::CanAdjust($status) -ne ($status -eq [DelegatedMedicalCaseStatus]::HeldUnresolved)) { $ok = $false }
    }
    Check 'Extracted pure logic' $ok '30 medicine combinations and 4 statuses; extracted source compiled separately'
} else { Check 'Extracted pure logic' $false 'methods not found' }
if (Test-Path $dll) {
    $bytes = [IO.File]::ReadAllBytes($dll)
    $binary = [Text.Encoding]::GetEncoding(28591).GetString($bytes)
    if (-not $binary) { $binary = [Text.Encoding]::GetEncoding(28591).GetString($bytes) }
    foreach ($name in @('DelegatedMedicalCaseKind','DelegatedMedicalCaseStatus','DelegatedMedicalCaseRecord','RimWorld17DelegatedMedicalTriageController','RimWorld17DelegatedMedicalTriageWindow','ExposeData','MedicineChoice','CanAdjust','StockCount','ReceiveTestCase','Adjust','Treat','get_Current','get_Cases','get_History','get_Cured','get_InitialSize','DoWindowContents')) {
        Check "DLL symbol $name" ($binary.Contains(([char]0 + $name + [char]0))) 'metadata string presence; ownership and visibility not established'
    }
} else { Check 'Built DLL' $false 'missing' }
$header = @('# Batch 387b verification', '', 'Static checks; source and DLL metadata-string inspection. Build separately performed against RimWorld 1.7.5041 rev1065, without warnings or errors. No native execution or save compatibility claim.', '', 'Simplified Chinese detection is heuristic. DLL string presence does not establish public visibility or method ownership.', '')
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
[IO.File]::WriteAllLines($out, [string[]]($header + $results + @('', "Failures: $failed")), (New-Object Text.UTF8Encoding($false)))
$results | ForEach-Object { Write-Output $_ }
if ($failed -gt 0) { exit 1 }

