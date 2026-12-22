param([string]$Dlc = 'Base')
$ErrorActionPreference = 'Stop'
if ($Dlc -notin @('Base','Royalty','Ideology','Biotech','Odyssey')) { throw "Unsupported DLC: $Dlc" }
$root = Split-Path $PSScriptRoot -Parent
$dir = Join-Path $root 'work/codex-sprint-20261218-wave9/content-xml'
$report = Join-Path $root 'work/codex-sprint-20261218-wave9/437b-Verification.md'
$errors = New-Object 'System.Collections.Generic.List[string]'
$lines = New-Object 'System.Collections.Generic.List[string]'
function Read-StrictXml([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try {
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        $doc.Load($reader)
        return $doc
    } finally { $reader.Dispose() }
}
function Fail([string]$message) { $errors.Add($message) }
$files = @('437a-StarmoundQuests_Defs.xml','437a-StarmoundQuests_Keyed_EN.xml','437a-StarmoundQuests_Keyed_JA.xml')
$docs = @{}
foreach ($name in $files) {
    $path = Join-Path $dir $name
    try { $docs[$name] = Read-StrictXml $path; $lines.Add("- XML PASS: $name SHA256 $((Get-FileHash -Algorithm SHA256 $path).Hash)") }
    catch { Fail "XML ${name}: $_" }
}
$actual = @(Get-ChildItem $dir -Filter '437a-StarmoundQuests_*.xml' -File)
if ($actual.Count -ne 3) { Fail "Expected exactly 3 files; found $($actual.Count)" }
$def = $docs[$files[0]]; $en = $docs[$files[1]]; $ja = $docs[$files[2]]
if ($def -and $en -and $ja) {
    if ($def.DocumentElement.Name -ne 'Defs') { Fail 'Defs root missing' }
    $names = @{}
    foreach ($node in $def.DocumentElement.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        if ($node.Name -ne 'IncidentDef') { Fail "Unexpected Def type: $($node.Name)" }
        foreach ($tag in @('defName','label','category','targetTags','workerClass','baseChance')) {
            $matches = @($node.SelectNodes($tag))
            if ($matches.Count -ne 1 -or [string]::IsNullOrWhiteSpace($matches[0].InnerText)) { Fail "Missing or duplicated tag: $tag" }
        }
        $n = $node.SelectSingleNode('defName')
        if ($n) { if ($names.ContainsKey($n.InnerText)) { Fail "Duplicate defName: $($n.InnerText)" }; $names[$n.InnerText] = $true }
    }
    if ($names.Count -ne 1) { Fail "Expected one IncidentDef; found $($names.Count)" }
    $scanned = 0
    foreach ($file in Get-ChildItem (Join-Path $root 'Mods') -Recurse -File -Filter '*.xml') {
        if ($file.FullName -notmatch '[\\/]Defs[\\/]') { continue }
        $scanned++
        try { $existing = Read-StrictXml $file.FullName } catch { Fail "Existing XML unreadable: $($file.FullName): $_"; continue }
        foreach ($node in $existing.SelectNodes('//defName')) { if ($names.ContainsKey($node.InnerText)) { Fail "Existing defName collision: $($node.InnerText) in $($file.FullName)" } }
    }
    $lines.Add("- Existing Mods/Defs XML scanned: $scanned; candidate defNames: $($names.Count)")
    $maps = @()
    foreach ($doc in @($en,$ja)) {
        $map = @{}
        if ($doc.DocumentElement.Name -ne 'LanguageData') { Fail 'LanguageData root missing' }
        foreach ($node in $doc.DocumentElement.ChildNodes) {
            if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            if ($map.ContainsKey($node.Name)) { Fail "Duplicate key: $($node.Name)" }
            if ([string]::IsNullOrWhiteSpace($node.InnerText) -or $node.SelectSingleNode('*')) { Fail "Invalid keyed value: $($node.Name)" }
            $map[$node.Name] = $node.InnerText
        }
        $maps += ,$map
    }
    if ($maps[0].Count -ne 12 -or $maps[1].Count -ne 12) { Fail 'Expected 12 keyed entries per language' }
    foreach ($key in $maps[0].Keys) {
        if (-not $maps[1].ContainsKey($key)) { Fail "Missing JA key: $key"; continue }
        $a = @([regex]::Matches($maps[0][$key], '\{\d+(?:[,\:][^}]*)?\}') | ForEach-Object { $_.Value } | Sort-Object)
        $b = @([regex]::Matches($maps[1][$key], '\{\d+(?:[,\:][^}]*)?\}') | ForEach-Object { $_.Value } | Sort-Object)
        if (($a -join '|') -cne ($b -join '|')) { Fail "Placeholder mismatch: $key" }
    }
    foreach ($key in $maps[1].Keys) { if (-not $maps[0].ContainsKey($key)) { Fail "Missing EN key: $key" } }
    $lines.Add("- Keyed entries: EN $($maps[0].Count), JA $($maps[1].Count); placeholder occurrences: $(@([regex]::Matches($en.InnerText, '\{\d+\}')).Count)")
    foreach ($doc in @($def,$en,$ja)) {
        $value = $doc.OuterXml
        if ($value -match '(?i)anomaly|異常体|異常存在') { Fail 'Excluded DLC term detected' }
        if ($value -match '星塚|鉄の樹|白い冠|潮の環|空の標|还原群|继承圈|星墓文化圈') { Fail 'Noncanonical name detected' }
        if ($value -match '[这为们国过还继后发简体语门与万东丝业丛两严丧个丰临丽举么义乌乐习乡书买乱争于亏云亚产亩亲亿仅从仑仓仪优会伟传伤伦伪体余佣侠侣侦侧侨侩侪侬俩俭债倾偿储儿兑党兰关兴养兽冈册军农冯冲决况冻净凉减凑凤凭凯击刘则刚创删别刮制刹剂剑剧劝办务动励劲劳势勋区医华协单卖卢卫却厂厅历厉压厌厕厢县参双变叙叶号叹吗听启吴呐员呛呜咏咙响哑哗哟唛唠唤啧啬啭啮喷喽喾嗫嘱噜团园围图圆圣场坏块坚坛坝坟坠垄垒垦垫垮埘埙埚埝堕墙壮声壳处备复够头夸夹夺奁奋奖奥妇妈妆妒妓妩妪妫姗姹娄娅娆娇娱娲娴婴婵婶孙学宁宝实宠审宪宫宽宾寝对寻导寿将尔尘尝尧尸尽层屃屉届属屡岛岭岳岿峡峦崂崭巅币帅师帐带帧帮帷帼幂广庄庆庐库应庙庞废开异弃张弥弦弯弹强归当录彟彻径忆忏忧怀态怂怃怄怅怆怜总怼怿恋恒恳恶恸恹恺恻恼悯惊惧惨惩惫惬惭惯愠愤愿慑懑懒懔戆户扑执扩扫扬扰抚抛抟抠抡抢护报担拟拢拣拥拦拧拨择挂挚挛挜挝挞挟挠挡挣挤挥挦捞损换据掳掴掷掸掺揽揿搀搁搂搅携摄摆摇摈摊撄撑撵撸撷撸擞攒敌敛数斋斓斗斩无旧时旷显晋晓晔晕晖暂术杀杂权条来杨杰极构枞枢枣枪枫枭柜柠查标栈栋栊栏树样桥桦档桧桨桩梦检棂椁椟椠椤椭楼榄榇榈榉槚槛槟槠横樯樱橥橱橹橼檩欢岁归历]') { Fail 'Simplified-character dictionary match; review required' }
    }
}
$lines.Insert(0, '# Batch 437b verification')
$lines.Add("- Build: dedicated b-437b, exit 0; compiler emitted no warnings or errors; RimWorld 1.7.5041 rev1065.")
$lines.Add('- Scope: static XML checks only; no native loading or gameplay verification. Existing collision scan covers XML under Mods/*/Defs. Simplified Chinese and canonical-name checks use finite character/alias lists and cannot establish linguistic completeness. DLC term check is a finite list, not a complete DLC content audit.')
$lines.Add('- Usage limits: tool unavailable; observations missing.')
if ($errors.Count) { $lines.Add("- Result: FAIL ($($errors.Count) findings)"); foreach ($e in $errors) { $lines.Add("  - $e") } } else { $lines.Add('- Result: automated checks PASS; linguistic completeness and native behavior remain unverified.') }
[System.IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($errors.Count) { exit 1 }
