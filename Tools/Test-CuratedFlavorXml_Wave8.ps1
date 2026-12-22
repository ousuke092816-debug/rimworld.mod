[CmdletBinding()]
param(
    [string]$XmlPath = 'C:\Inheritance\work\codex-sprint-20261218-wave8\curated-xml\370a-FlavorAndLore_Candidate.xml',
    [string]$PairsPath = 'C:\Inheritance\work\codex-sprint-20261218-wave8\370a-FlavorCurateReport.md',
    [string]$ReportPath = 'C:\Inheritance\work\codex-sprint-20261218-wave8\370b-Verification.md'
)
$ErrorActionPreference = 'Stop'
$excluded = '(?i)\b(?:anomaly|monolith|shambler\w*|fleshbeast\w*|void provocation|void awakening|entity containment|anomalous)\b|アノマリー|異常存在|肉塊獣'
$simplified = '[协块汉语龙门风云铁还继发说这为与东乐书车长术实传记录遗产历现过时样缝剂纹丝档仪组织数据功能净扫洁关节处递辉护库义险质营场升叠条错会种异体国属认证灭复师药热优选达进众权仅临视络统踪杀敌伤坏断运设须对获际劳层尔拥项连细伟夺疗责约惊挥费宝亲变动线数态围团结务饰导码电蓝声灵兽绘]'
$aliases = '星塚|星墳|鉄の樹|鉄木|鍛冶場|白い冠|潮の環|空の標|還元の群れ|継承領域|(?i:Star\s+Mound|Iron\s+Tree|White\s+Crown|Tide\s+Ring|Sky\s+Mark|Reduction\s+Swarms|Inheritance\s+Circle)'
$canonical = @(@('星墓','Starmound'),@('鉄樹','Irontree'),@('炉','Forge'),@('白冠','Whitecrown'),@('潮環','Tidering'),@('空標','Skymark'),@('還元群','Reduction Swarm'),@('継承圏','Inheritance Sphere'),@('リラ・継ぎ手','Lira, the Inheritor'),@('この星の家','Home on This World'))
function Read-SafeXml([string]$path) {
    $s = New-Object System.Xml.XmlReaderSettings
    $s.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $s.XmlResolver = $null
    $r = [System.Xml.XmlReader]::Create($path,$s)
    try { $d = New-Object System.Xml.XmlDocument; $d.XmlResolver = $null; $d.Load($r); return $d } finally { $r.Dispose() }
}
function Tokens([string]$value) {
    return (([regex]::Matches($value,'\{[^{}]+\}|\[[A-Z][A-Z0-9_]*\]|%\d*\$?[sdif]') | ForEach-Object { $_.Value } | Sort-Object) -join '|')
}
function Check-Pair([string]$ja,[string]$en) {
    $issues = New-Object 'System.Collections.Generic.List[string]'
    if (($ja + ' ' + $en) -match $excluded) { throw 'Excluded Anomaly term rejected' }
    if ($ja -match $simplified) { $issues.Add('simplified: ' + (($matches[0]))) }
    if (($ja + ' ' + $en) -match $aliases) { $issues.Add('alias: ' + $matches[0]) }
    foreach ($pair in $canonical) { if ($ja.Contains($pair[0]) -ne ($en.IndexOf($pair[1],[StringComparison]::OrdinalIgnoreCase) -ge 0)) { $issues.Add('canonical: ' + $pair[0] + ' / ' + $pair[1]) } }
    if ((Tokens $ja) -cne (Tokens $en)) { $issues.Add('format tokens differ') }
    return $issues.ToArray()
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$issues = New-Object 'System.Collections.Generic.List[string]'
$tests = 0
function Assert-Check([bool]$condition,[string]$name) { $script:tests++; if (-not $condition) { throw ('Self-test failed: ' + $name) } }
try {
    Assert-Check (@(Check-Pair '協力します' 'Cooperate').Count -eq 0) 'valid'
    Assert-Check (@(Check-Pair '协力します' 'Cooperate').Count -gt 0) 'simplified'
    Assert-Check (@(Check-Pair '星塚' 'Star Mound').Count -gt 0) 'alias'
    Assert-Check (@(Check-Pair '星墓' 'Other').Count -gt 0) 'canonical'
    Assert-Check (@(Check-Pair '値 {0}' 'Value {1}').Count -gt 0) 'token'
    $rejected = $false; try { Check-Pair '文章' 'Anomaly' | Out-Null } catch { $rejected = $true }; Assert-Check $rejected 'Anomaly rejection'
    $tmp = Join-Path ([IO.Path]::GetDirectoryName($ReportPath)) ('370b-dtd-' + [guid]::NewGuid().ToString('N') + '.xml')
    try { [IO.File]::WriteAllText($tmp,'<!DOCTYPE x [<!ENTITY e "x">]><x>&e;</x>'); $rejected = $false; try { Read-SafeXml $tmp | Out-Null } catch { $rejected = $true }; Assert-Check $rejected 'DTD rejection' } finally { Remove-Item -LiteralPath $tmp -ErrorAction SilentlyContinue }
    $doc = Read-SafeXml $XmlPath
    if ($doc.DocumentElement.Name -cne 'LanguageData') { throw 'Unexpected XML root' }
    $content = [IO.File]::ReadAllText($PairsPath,[Text.Encoding]::UTF8)
    $pairs = [regex]::Matches($content,'(?m)^### (\d{3})[^\r\n]*\r?\n- JA: (.*)\r?\n- EN: (.*)\r?$')
    $map = @{}; foreach ($p in $pairs) { if ($map.ContainsKey($p.Groups[1].Value)) { throw 'Duplicate pair number' }; $map[$p.Groups[1].Value] = $p }
    $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    $count = 0
    foreach ($node in $doc.DocumentElement.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        $count++; if (-not $seen.Add($node.Name)) { $issues.Add('Duplicate key: ' + $node.Name) }
        if ($node.Name -cnotmatch '^Inheritance_W8_370a_Flavor_(\d{3})$') { $issues.Add('Unexpected key: ' + $node.Name); continue }
        $id = $matches[1]; if (-not $map.ContainsKey($id)) { $issues.Add('Missing pair: ' + $id); continue }
        $p = $map[$id]; $ja = $p.Groups[2].Value.TrimEnd([char]13); $en = $p.Groups[3].Value.TrimEnd([char]13)
        if ($node.InnerText -cne $ja) { $issues.Add($id + ': XML/JA mismatch') }
        foreach ($issue in @(Check-Pair $node.InnerText $en)) { $issues.Add($id + ': ' + $issue) }
    }
    if ($count -ne 120 -or $pairs.Count -ne 120) { $issues.Add(('Expected 120 XML entries and pairs; got {0} / {1}' -f $count,$pairs.Count)) }
    $lines.Add('# 370b Verification'); $lines.Add(''); $lines.Add(('XML entries: {0}; report pairs: {1}; self-tests: {2} passed.' -f $count,$pairs.Count,$tests))
    $lines.Add(('XML SHA256: ' + (Get-FileHash -LiteralPath $XmlPath -Algorithm SHA256).Hash))
    $lines.Add(('Pair report SHA256: ' + (Get-FileHash -LiteralPath $PairsPath -Algorithm SHA256).Hash))
    $lines.Add(('Findings: {0}; verdict: {1}' -f $issues.Count,$(if ($issues.Count) { 'FAIL' } else { 'limited checks passed' })))
    $lines.Add('Scope: System.Xml with DTD prohibited and resolver disabled; duplicate keys; paired text; bounded simplified-character, excluded-word and alias lists; listed canonical pairs; recognized brace, bracket and printf tokens. These lists are not exhaustive and cannot establish zero simplified Chinese, all excluded terminology, or semantic translation accuracy. Tier 1 review remains necessary.')
    foreach ($issue in $issues) { $lines.Add('- ' + $issue) }
} catch { $lines.Add('# 370b Verification'); $lines.Add('FAIL: ' + $_.Exception.Message); $issues.Add($_.Exception.Message) }
[IO.File]::WriteAllLines($ReportPath,$lines,(New-Object Text.UTF8Encoding($true)))
$lines | Write-Output
if ($issues.Count) { exit 1 }
