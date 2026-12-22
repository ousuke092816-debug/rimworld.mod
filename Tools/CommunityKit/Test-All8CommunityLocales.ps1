param([string]$ReportPath)
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..\..\Docs\CommunityKit\Locales'
$languages = @('ChineseTraditional','French','German','Italian','Korean','PortugueseBrazilian','Russian','Spanish')
$issues = New-Object 'System.Collections.Generic.List[string]'
$rows = New-Object 'System.Collections.Generic.List[string]'
$total = 0
$valid = 0
$simplified = '[这为与国发门风云龙书车东两义乌乐习乡买争于亲仅从们会传伤伦体侠侣侧侦债倾偿储儿党兰关兴养兽内写军农冲决况净凉减刘则刚创删别剂剑剧劝办务动励劳势区医华协单卖卢卫厂厅历厉压厌县参双变叙叠号叹听启员呜咏咙响哑哗唤啸喷团园围图圆场坏块坚坛坝坟坠垄垒垦垫墙壮声壳处备复够头夹夺奋奖奥妇妈妆娇娱婴婵婶孙学宁宝实宠审宪宫宽宾寝对导寿将尔尘尝尧尽层届属岁岂岗岛岭峡崭币帅师帐带帮帜帘库应庙废开异弃张弥弯弹强归当录彻径忆怀态总恋恶恼悦悬惊惧惨惩惯戏户扑执扩扫扬扰抚抛抢护报担拟拥拦拨择挚挛挞挟挠挡挣挥损换据掳掷掸掺揽搁搂搅摄摆摇摊敌数斋断无旧时旷显晋晓暂术权杀杂机条来杨极构枪枫柜标栋栏树样桥桦档检楼欢欧歼残毁毕气汇汉汤沟没沦沧沪泪泽洁洒浅浆浇浊测济浑浓涂涛涝涡涣涤润涨涩渊渍渐渔温湾湿溃溅滚滞滤滥滨滩灯灵灾灿炉炖炼烁烂烛烟烦烧烨烩烫热焕爱爷牺犊状犹独狭狮狱猎猪猫献环现电画畅疗疯痒瘫监盖盗盘睁矫矿码砖础硕碍礼祸离种积称稳穷窃窍窥窜窝竖竞笃笔笋筑筛筝筹签简粮紧红约级纪纬纯纲纳纵纷纸纹纺纽线练组细织终绍经绑绒结绕绘给络绝统绣继绩续绳维绵综绿缀缆缔缕编缘缚缝缩缴网罗罚罢羁翘职联肃肠肤肾肿胀胁胆胜胶脉脏脑脚脱脸腊腻腾舰舱艳艺节芜苇苍苏苹茧荐药莲获莹营萧萨蓝虑虚虫虽虾蚀蚁蚂蚕蛮蛰蜡蝇蝉补衬袜袭装裤见观规视览觉觅觑触誉誊计订认讨让训议讯记讲许论设访证评识诉诊词译试诗诚话诞诡询该详语误诱说请诸诺读课谁调谅谈谋谎谐谱谴贝负财贡责贤败账货质贩贪贫贬购贯贱贴贵贷贸费贺贼贿赁赂赃资赋赌赏赐赔赖赛赞赠赵赶趋跃践跷踪轨转轮软轰轻载较辅辆辈辉辑输辖辗辞边达迁过迈运还进远违连迟迩适选逊递逻遗邮邻酝酱酿释鉴针钉钓钟钢钥钦钧钩钱钳钻铁铃铅铜铝铭银铺链销锁锅锋锐错锚锡锣锦键镇镜长闪闭问闯闲间闷闹闻阔队阶际陆陈陕险随隐难雾页顶项顺须顾顿颁预领颇颈频颗题颜额飞饭饮饲饱饼饿馆馈马驭驱驳驻驾骂骄验骑骗骚骤鱼鸟鸡鸣鸭鸽鸿鹅麦黄齐齿龄龟]'
function Tokens([string]$value) {
    $matches = [regex]::Matches($value, '(?<!\{)\{[A-Za-z0-9_]+(?:,[^{}]+)?(?::[^{}]+)?\}(?!\})')
    return (($matches | ForEach-Object { $_.Value } | Sort-Object -CaseSensitive) -join ',')
}
foreach ($part in @('Core100','Extended200')) {
    $expected = if ($part -eq 'Core100') { 100 } else { 200 }
    $baseline = $null
    foreach ($language in $languages) {
        $name = "${language}_${part}.xml"
        $path = Join-Path $root $name
        $problems = New-Object 'System.Collections.Generic.List[string]'
        $map = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([StringComparer]::Ordinal)
        $count = 0
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { $problems.Add('missing') }
        else {
            try {
                $settings = New-Object System.Xml.XmlReaderSettings
                $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
                $settings.XmlResolver = $null
                $reader = [System.Xml.XmlReader]::Create($path, $settings)
                try {
                    $doc = New-Object System.Xml.XmlDocument
                    $doc.XmlResolver = $null
                    $doc.Load($reader)
                } finally { $reader.Dispose() }
                if ($doc.DocumentElement.Name -cne 'LanguageData' -or $doc.DocumentElement.NamespaceURI -ne '') { throw 'invalid root' }
                foreach ($node in $doc.DocumentElement.ChildNodes) {
                    if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
                    $count++
                    $key = $node.Name
                    $value = $node.InnerText
                    if ($map.ContainsKey($key)) { $problems.Add("duplicate:$key") } else { $map.Add($key, $value) }
                    if ([string]::IsNullOrWhiteSpace($value)) { $problems.Add("empty:$key") }
                    if (($key + ' ' + $value) -match '(?i)anomaly') { $problems.Add("forbidden:$key") }
                    if ($language -eq 'ChineseTraditional' -and $value -cmatch $simplified) { $problems.Add("simplified:${key}:$($Matches[0])") }
                }
                if ($count -ne $expected) { $problems.Add("count:$count/$expected") }
                $valid++
                $total += $count
            } catch { $problems.Add("xml:$($_.Exception.Message)") }
        }
        if ($map.Count -gt 0) {
            if ($null -eq $baseline) { $baseline = $map; $baselineName = $name }
            else {
                foreach ($key in $baseline.Keys) {
                    if (-not $map.ContainsKey($key)) { $problems.Add("missing-key:$key") }
                    elseif ((Tokens $baseline[$key]) -cne (Tokens $map[$key])) { $problems.Add("placeholder:$key") }
                }
                foreach ($key in $map.Keys) { if (-not $baseline.ContainsKey($key)) { $problems.Add("extra-key:$key") } }
            }
        }
        $status = if ($problems.Count) { 'FAIL' } else { 'PASS' }
        $rows.Add("| $name | $count/$expected | $status | $($problems.Count) |")
        foreach ($problem in $problems) { $issues.Add("${name}: $problem") }
    }
}
$result = if ($issues.Count) { 'FAIL' } else { 'PASS' }
$lines = @('# All eight community locales', '', "Overall: **$result**; parsed files: $valid/16; elements: $total/2400; findings: $($issues.Count).", '', 'Comparison baseline: first nonempty readable file in each group (normally ChineseTraditional). Missing files are failures; their content and cross-language comparisons cannot be verified.', '', '| File | Elements | Result | Findings |', '| --- | ---: | --- | ---: |') + $rows.ToArray() + @('', '## Findings', '')
if ($issues.Count) { $lines += @($issues | ForEach-Object { '- ' + $_ }) } else { $lines += '- None.' }
$lines += @('', '## Scope and limitations', '', 'Placeholders are compared as multisets of brace tokens; the forbidden-word check covers the literal English DLC name, case-insensitively. The simplified-character check is a conservative explicit character list, not a complete linguistic classifier. Translation quality, glossary fidelity, semantic equivalence, unlisted prohibited terms, and in-game behavior were not verified.')
$lines += @('', '## Evidence', '', 'Command: powershell -NoProfile -ExecutionPolicy Bypass -File Tools\CommunityKit\Test-All8CommunityLocales.ps1 -ReportPath work\codex-terra-wave19\793a-All8LocalesReport.md', "Exit code: $(if ($issues.Count) { 1 } else { 0 }); parsed files: $valid/16; elements: $total/2400; findings: $($issues.Count).", "Script SHA-256: $((Get-FileHash -Algorithm SHA256 -LiteralPath $PSCommandPath).Hash)", '', 'Input SHA-256:')
foreach ($part in @('Core100','Extended200')) {
    foreach ($language in $languages) {
        $name = "${language}_${part}.xml"
        $path = Join-Path $root $name
        if (Test-Path -LiteralPath $path -PathType Leaf) { $lines += "- ${name}: $((Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash)" }
    }
}
if ($ReportPath) { [System.IO.File]::WriteAllLines([System.IO.Path]::GetFullPath($ReportPath), [string[]]$lines, (New-Object System.Text.UTF8Encoding($false))) }
$lines | Write-Output
if ($issues.Count) { exit 1 } else { exit 0 }
