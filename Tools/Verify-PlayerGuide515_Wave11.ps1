param(
    [string]$JapanesePath = (Join-Path $PSScriptRoot '../Docs/PlayerGuide/05_ReductionSwarmCountermeasures_JA.md'),
    [string]$EnglishPath = (Join-Path $PSScriptRoot '../Docs/PlayerGuide/05_ReductionSwarmCountermeasures_EN.md'),
    [string]$ReportPath = (Join-Path $PSScriptRoot '../work/codex-terra-wave11/515b-Verification.md')
)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false, $true)
$errors = New-Object 'System.Collections.Generic.List[string]'
$results = New-Object 'System.Collections.Generic.List[string]'
$terms = @(
    @('星墓','Starmound'), @('鉄樹','Irontree'), @('炉','Forge'),
    @('白冠','Whitecrown'), @('潮環','Tidering'), @('空標','Skymark'),
    @('還元群','Reduction Swarm'), @('継承圏','Inheritance Sphere'),
    @('リラ・継ぎ手','Lira, the Inheritor'), @('この星の家','Home on This World')
)
$expected = @(
    @(1,'還元群対策：辺境を守るための手引き','Reduction Swarm countermeasures: defending the frontier'),
    @(2,'四つの段階','Four stages'), @(2,'白化膜と生態調査','Membrane and observation'),
    @(3,'八つの図鑑項目','Eight codex entries'), @(2,'中枢との戦い','Fighting the core'),
    @(2,'都市の救援と奪還','City relief and liberation'), @(2,'六国共同防戦','Six-Nation Joint Defense')
)
# Characters distinctive of simplified Chinese, excluding forms normally used in Japanese.
# This finite list is a screening rule, not a language classifier.
$simplified = '这还过进远连选种类体发废关观现规见觉计订认讨让议讯记讲许论设访证评识诉词译试诗诚话该详语误请诸读课谁调谈谊谋谢谣败贩货质贪贫购贮贯贰贴贵贸费贺贼赁赂赃资赈赋赌赏赐赔赖赚赛赞赵赶趋跃践踪车轧轨轩转轮软轰轴轻载较辅辆辈辉辑输辖辙边辽达迁运违迟适递逻遗邮邻郁郑酝释里鉴针钉钓钩钱钻铁铃铜银销锁锅锈锋锐错锡锦键镇镜长门闪闭问闯闲间闷闹闻阅阐队阳阴阵阶际陆陈险随隐难雾静页顶项顺须顾顿预领颇频颗题额风飞饭饮饰饲饱饺饿馆马驳驶驻驾骂验骑骗骤鱼鸟鸡鸣鸭鸽鸿鹅鹤麦黄齐齿龙龟东丝两严丧个丰临为丽举义乌乐乔习乡书买乱争亏云亚产亩亲亿仅从仓仪们价众优伙会伞伟传伤伦伪伫余佣侠侣侥侦侧侨侩侪侬俩俭债倾偿储儿兑党兰兽冈册写军农冯冲决况冻净减凑凉凌凤凭凯击刘则刚创删别刮制剂剑剧劝办务动励劲劳势勋区医华协单卖卢卫却厅历厉压厌厕县参双变叙叠叶号叹吕吗听启吴呐员呛呜咏咙响哑哗哟唤啸喷噜团园围图圆圣场坏块坚坛坝坟坠垄垒垦垫垮埙埚埝堑墙壮声壳处备复够头夸夺奋奖奥妇妈妆妒妓妖妩妪妫姗姜娄娇娅娆娇娱婴婵婶媪嫒嫔孙学宁宝实宠审宪宫宽宾寝对寻导寿将尔尘尝尧尸尽层届属屡岁岂岗岛岭岳峡峦币帅师帐带帮帜帡帧帐帼帮干并广庄庆庐库应庙废开异弃张弥弯弹强归当录彝彻径徕忆忧怀态怂怃怄怅怆怜总恋恒恳恶恸恹恺恻恼悦悬惊惧惨惩惫惬惭惮惯愠愤愿慑懒戆戏战户扑执扩扪扫扬扰抚抛抟抠抡抢护报担拟拢拣拥拦拧拨择挂挚挛挝挞挟挠挡挣挤挥损换据掳掴掷掸掺揽搀搁搂搅携摄摆摇摊撄撑撵撸撷撸擞敌数斋斓斗斩断无旧时旷昙昼显晋晓晕暂术朴机杀杂权条来杨极构枪枫枭柜柠标栈栋栏树样桥桦档检棂楼榄槛横樯欢欧歼残毁毙毡气汇汉汤沟没沣沤沥沦沧沪泪泼泽洁洒浅浆浇浊测浏济浑浓涛涝涡涣涤润涨涩渊渔渗温湾湿溃溅滚滞满滤滥滨滩漓滢潇潜潴澜濑灏灭灯灵灾灿炀炉炖炼烟烦烧烛烂烃烛焕焖焘煅煳熏营萧萨葱蒋蓝蓟蔷蔼蕴薮藓虏虑虚虫虽虾蚀蚁蚂蚕蛊蛎蛏蛮蛰蜕蜗蝇蝉蝎蝼蝴蝾螀螨衅衔补衬衫袄袜袭装裆裢裤裥褛褴襁见觅视览触誉誊计讳讶讷讹诊诃评诅诋诈诉诊诏诡询诣诤诧诫诬诵诽课谀谁谎谏谐谑谒谓谚谜谟谤谥谦谨谬谱谴谷豁贝负贡财责贤败账货质贩贪贫贬购贯贱贲贳贴贸费贺贻贼贾贿赁赂赃资赋赌赏赐赔赖赚赛赞赠赢赣';
# Remove characters standard in modern Japanese, including shared simplified forms.
$japaneseShared = '写装体担区余侠制剤劝劲医华単却双叙叶启吴咏哑圣块坛垄垫姜妓妖干并庄庆庐应庙弥强当録彻径忆忧总恒恳恶悦惨惩愿戏战户扩扫扬扰抚报拟拢挂挚挡挣损换据数断旧时显晋晕术朴机杀杂权条来杨极构枪枫柜标栋栏树样桥档检楼横欧歼残毁毙气汇汉汤沟没泪泽洁浅浊测济浑浓涛润涨涩渊渔温湾湿溃满滤滥滨滩潜灭灯灵灾灿炉烟烦烧烛烂炼烦营虫虽蚀蚁蚕蛮触誉财贤账败贩货质贫购贱贴贸费贺贼贿资赋赌赏赔赖赞赠赢谷静里';
$docs = @()
try {
    foreach ($path in @($JapanesePath, $EnglishPath)) {
        $full = [IO.Path]::GetFullPath($path)
        $content = $utf8.GetString([IO.File]::ReadAllBytes($full)).TrimStart([char]0xFEFF)
        $docs += [pscustomobject]@{ Path=$full; Text=$content; Lines=@($content -split "`r?`n") }
    }
} catch { $errors.Add('Input read/UTF-8 error: ' + $_.Exception.Message) }
if ($docs.Count -eq 2) {
    $heads = @()
    foreach ($doc in $docs) {
        $name = [IO.Path]::GetFileName($doc.Path)
        $found = New-Object 'System.Collections.Generic.List[object]'
        $slugs = @{}
        $fence = $false
        $lineNo = 0
        $simpleHits = 0; $dlcHits = 0; $linkCount = 0
        foreach ($line in $doc.Lines) {
            $lineNo++
            foreach ($c in $line.ToCharArray()) {
                if ($simplified.Contains([string]$c) -and -not $japaneseShared.Contains([string]$c)) {
                    $simpleHits++; $errors.Add("${name}:${lineNo}: simplified screening character U+$('{0:X4}' -f [int]$c) ($c)")
                }
            }
            if ($line -match '(?i)anomaly|アノマリー|异常|異常DLC') { $dlcHits++; $errors.Add("${name}:${lineNo}: excluded DLC term") }
            if ($line -match '^\s*(`{3,}|~{3,})') { $fence = -not $fence; continue }
            if ($fence) { continue }
            if ($line -match '^\s{0,3}(#{1,6})(?:\s+(.+?)\s*#*\s*)?$') {
                $level = $Matches[1].Length; $title = $Matches[2]
                if ([string]::IsNullOrWhiteSpace($title)) { $errors.Add("${name}:${lineNo}: empty heading"); continue }
                if ($found.Count -eq 0 -and $level -ne 1) { $errors.Add("${name}:${lineNo}: first heading is not H1") }
                if ($found.Count -gt 0 -and $level -gt ($found[$found.Count-1].Level + 1)) { $errors.Add("${name}:${lineNo}: skipped heading level") }
                $found.Add([pscustomobject]@{Level=$level; Title=$title})
                $slug = ($title.ToLowerInvariant() -replace '[^\p{L}\p{Nd}\s_-]','' -replace '\s','-')
                $base = $slug; $n = 0
                while ($slugs.ContainsKey($slug)) { $n++; $slug = $base + '-' + $n }
                $slugs[$slug] = $true
            } elseif ($line -match '^\s{0,3}#{1,6}\S') { $errors.Add("${name}:${lineNo}: malformed ATX heading") }
        }
        if ($fence) { $errors.Add("${name}: unclosed code fence") }
        # Inline links and images; reference-style links are rejected instead of silently ignored.
        $inFence = $false; $lineNo = 0
        foreach ($line in $doc.Lines) {
            $lineNo++
            if ($line -match '^\s*(`{3,}|~{3,})') { $inFence = -not $inFence; continue }
            if ($inFence) { continue }
            $clean = $line -replace '`[^`]*`',''
            $matchesLinks = [regex]::Matches($clean, '!?\[([^\]]+)\]\(([^\s()]+)(?:\s+"[^"]*")?\)')
            foreach ($m in $matchesLinks) {
                $linkCount++; $dest = $m.Groups[2].Value
                if ($dest -match '^(https?://|mailto:)') {
                    $uri = $null
                    if (-not [uri]::TryCreate($dest, [UriKind]::Absolute, [ref]$uri)) { $errors.Add("${name}:${lineNo}: invalid URL $dest") }
                } elseif ($dest -match '^[a-zA-Z][a-zA-Z0-9+.-]*:') { $errors.Add("${name}:${lineNo}: unsupported URL $dest") }
                else {
                    $parts = $dest.Split('#',2); $target = $doc.Path
                    if ($parts[0]) { $target = [IO.Path]::GetFullPath((Join-Path (Split-Path $doc.Path) ([uri]::UnescapeDataString($parts[0])))) }
                    if (-not [IO.File]::Exists($target)) { $errors.Add("${name}:${lineNo}: missing link target $dest"); continue }
                    if ($parts.Count -eq 2 -and $parts[1]) {
                        if ($target -ne $doc.Path) { $errors.Add("${name}:${lineNo}: cross-file anchor not supported: $dest") }
                        elseif (-not $slugs.ContainsKey([uri]::UnescapeDataString($parts[1]))) { $errors.Add("${name}:${lineNo}: missing anchor $dest") }
                    }
                }
            }
            $remaining = [regex]::Replace($clean, '!?\[([^\]]+)\]\(([^\s()]+)(?:\s+"[^"]*")?\)', '')
            if ($remaining -match '!?\[[^\]]*\]\s*[\[(]') { $errors.Add("${name}:${lineNo}: malformed or unsupported Markdown link") }
        }
        $heads += ,@($found.ToArray())
        $results.Add("- ${name}: simplified screening hits=$simpleHits; excluded DLC hits=$dlcHits; headings=$($found.Count); inline links=$linkCount; SHA-256=$((Get-FileHash -Algorithm SHA256 -LiteralPath $doc.Path).Hash)")
    }
    for ($lang = 0; $lang -lt 2; $lang++) {
        if ($heads[$lang].Count -ne $expected.Count) { $errors.Add("Language $lang heading count differs from expected $($expected.Count)") }
        for ($i = 0; $i -lt [Math]::Min($heads[$lang].Count,$expected.Count); $i++) {
            if ($heads[$lang][$i].Level -ne $expected[$i][0] -or $heads[$lang][$i].Title -cne $expected[$i][$lang+1]) { $errors.Add("Language $lang heading $($i+1) does not match expected structure") }
        }
    }
    foreach ($term in $terms) {
        $ja = $term[0]; $en = $term[1]
        # Any English label immediately following a Japanese canonical name must match.
        $pattern = [regex]::Escape($ja) + '[（(]([^）)]+)[）)]'
        foreach ($m in [regex]::Matches($docs[0].Text, $pattern)) {
            if ($m.Groups[1].Value -cne $en) { $errors.Add("Incorrect paired term: $($m.Value), expected $ja ($en)") }
        }
    }
    foreach ($term in $terms[0..5]) {
        if (-not $docs[0].Text.Contains($term[0] + '（' + $term[1] + '）')) { $errors.Add("Missing canonical Japanese/English nation pair: $($term[0]) / $($term[1])") }
        if (-not $docs[1].Text.Contains($term[1])) { $errors.Add("Missing canonical English nation name: $($term[1])") }
    }
    foreach ($term in $terms[6..7]) {
        if (-not $docs[0].Text.Contains($term[0]) -or -not $docs[1].Text.Contains($term[1])) { $errors.Add("Missing required term: $($term[0]) / $($term[1])") }
    }
    $results.Add('- Canonical terms: 10 pairs checked; six nation pairs and two subject names required; remaining two are optional when absent. Pair spelling checked where parenthesized.')
    $results.Add('- Structure: exact seven corresponding headings, including levels and order, checked in each language.')
}
$status = if ($errors.Count -eq 0) { 'PASS' } else { 'FAIL' }
$report = @('# Batch 515b Player Guide Verification', '', "Result: **$status**", '', '## Results', '') + @($results) + @('', '## Findings', '')
if ($errors.Count -eq 0) { $report += '- No findings within the checks described above.' } else { $report += @($errors | ForEach-Object { '- ' + $_ }) }
$report += @('', '## Scope and limitations', '', '- Simplified Chinese: finite distinctive-character screening only; shared Japanese/Chinese forms and characters outside the list cannot be classified reliably. Zero hits does not prove absence of simplified Chinese.', '- Excluded DLC: case-insensitive English name and listed Japanese/Chinese spellings; other aliases are not covered.', '- Terms: exact known pairs and required names are checked; arbitrary misspellings or unlisted aliases are not exhaustively detectable.', '- Markdown: ATX headings and inline links outside fenced code are checked; unsupported reference links and cross-file anchors fail. External URLs are syntax-checked only, without network requests.', '- Static document audit only; gameplay claims and in-game behavior are outside this check.', '- Usage-limit tool unavailable in this session; begin/end observations are missing.')
$parent = Split-Path -Parent ([IO.Path]::GetFullPath($ReportPath))
if (-not [IO.Directory]::Exists($parent)) { [void][IO.Directory]::CreateDirectory($parent) }
[IO.File]::WriteAllText([IO.Path]::GetFullPath($ReportPath), (($report -join "`n") + "`n"), $utf8)
Write-Output ("{0}: {1} finding(s); report: {2}" -f $status,$errors.Count,$ReportPath)
if ($errors.Count -gt 0) { exit 1 }
exit 0
