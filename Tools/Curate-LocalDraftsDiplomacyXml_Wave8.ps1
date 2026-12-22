[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = 'C:\Inheritance'
$out = Join-Path $root 'work\codex-sprint-20261218-wave8\curated-xml'
$dirs = @(Get-ChildItem (Join-Path $root 'work') -Directory -Filter 'local-strata-batch*' | Where-Object { $_.Name -match '^local-strata-batch(?:[2-9]|1[0-4])?-\d{8}$' } | Sort-Object Name)
if ($dirs.Count -ne 14) { throw "Expected 14 input directories; found $($dirs.Count)." }
$files = @($dirs | ForEach-Object { Get-ChildItem (Join-Path $_.FullName 'outputs') -File -Filter '*.md' } | Sort-Object FullName)
$simp = '[块汉语龙门风云铁还继发说这为与东乐书车长术实传记录遗产历现过时样缝剂纹丝档仪最后建筑基因组织数据功能净扫洁时候关节处传递辉护库义险质营场升叠条错会种异体国属认记证灭复师药草剂热灭优选达进众术权仅临视络统踪杀敌伤坏断运设须对获际劳层尔拥项连细伟夺疗责约惊挥费宝亲变动线数态围团结务饰导码电蓝声灵兽绘拓宽很远这的]'
$excluded = '(?i)\banomaly\b|\bmonolith\b|\bshambler\b|\bfleshbeast\b|アノマリー|異常存在|肉塊獣'
$aliases = '星塚|星墳|鉄の樹|鉄木|鍛冶場|白い冠|潮の環|空の標|還元の群れ|継承領域|この星的家|(?i:Star\s+Mound|Iron\s+Tree|White\s+Crown|Tide\s+Ring|Sky\s+Mark|Inheritance\s+Circle)'
$pairs = @(@('星墓','Starmound'),@('鉄樹','Irontree'),@('白冠','Whitecrown'),@('潮環','Tidering'),@('空標','Skymark'),@('還元群','Reduction Swarm'),@('継承圏','Inheritance Sphere'),@('リラ・継ぎ手','Lira, the Inheritor'),@('この星の家','Home on This World'))
$candidates = New-Object 'System.Collections.Generic.List[object]'
$seen = @{}
$categories = @{ diplomacy=0; city=0; lira=0; item=0 }
$rejected = 0
function Add-Pair([string]$ja,[string]$en,[string]$category,[string]$path,[int]$line) {
    $ja = [System.Net.WebUtility]::HtmlDecode(($ja -replace '\s+',' ').Trim())
    $en = [System.Net.WebUtility]::HtmlDecode(($en -replace '\s+',' ').Trim())
    if (($ja + ' ' + $en) -match $excluded) { throw 'Excluded DLC content rejected.' }
    if ($ja.Length -lt 12 -or $ja.Length -gt 600 -or $en.Length -lt 25 -or $en.Length -gt 1800) { return }
    if ($ja -notmatch '[ぁ-ん]' -or $ja -match '[A-Za-z]{2}|[<>]|' + $simp) { return }
    if ($en -notmatch '[A-Za-z]{3}' -or $en -match '[\u3040-\u30ff\u3400-\u9fff<>]' -or ($ja + ' ' + $en) -match $aliases) { return }
    foreach ($p in $pairs) { if ($ja.Contains($p[0]) -ne ($en.IndexOf($p[1],[StringComparison]::OrdinalIgnoreCase) -ge 0)) { return } }
    if ($ja -notmatch '[。！？]$' -or $en -notmatch '[.!?]$') { return }
    $key = $ja + "`n" + $en
    if ($seen.ContainsKey($key)) { return }; $seen[$key] = $true
    $score = 70
    if ($ja.Length -ge 30 -and $en.Length -ge 60) { $score += 10 }
    if ($ja -match '、' -and $en -match ',') { $score += 10 }
    if ($ja.Length -le 250 -and $en.Length -le 800) { $score += 10 }
    $candidates.Add([pscustomobject]@{ Category=$category; Score=$score; Path=$path; Line=$line; JA=$ja; EN=$en })
}
foreach ($f in $files) {
    $name = $f.Name
    $cat = if ($name -match '(?i)letter|diplomacy') { 'diplomacy' } elseif ($name -match '(?i)citylore|cityenc') { 'city' } elseif ($name -match '(?i)lira|chronicle') { 'lira' } elseif ($name -match '(?i)item|^A\d+_INH_') { 'item' } else { continue }
    $categories[$cat]++
    $body = [IO.File]::ReadAllText($f.FullName,[Text.Encoding]::UTF8)
    $path = $f.FullName.Substring($root.Length + 1).Replace('\','/')
    $patterns = @('(?is)<ja>\s*(?<ja>[^<>]+?)\s*</ja>\s*<en>\s*(?<en>[^<>]+?)\s*</en>', '(?is)<[A-Za-z0-9_.-]*JA>\s*(?<ja>[^<>]+?)\s*</[A-Za-z0-9_.-]*JA>\s*<[A-Za-z0-9_.-]*EN>\s*(?<en>[^<>]+?)\s*</[A-Za-z0-9_.-]*EN>', '(?is)\*\*(?:日本語|Japanese|JA)\s*[:：]\*\*\s*(?<ja>[^\r\n]+)\s*\r?\n\s*\*\*(?:英語|English|EN)\s*[:：]\*\*\s*(?<en>[^\r\n]+)')
    $patterns += '(?is)<(?<tag>[A-Za-z][\w.-]*)\s+ja="(?<ja>[^"<>]+)"\s*/>\s*<\k<tag>\s+en="(?<en>[^"<>]+)"\s*/>'
    $patterns += '(?is)##\s*日本語版[^\r\n]*\r?\n\s*(?<ja>[^\r\n#*]+)\s*\r?\n\s*(?:---\s*)?##\s*(?:英語版|English Version)[^\r\n]*\r?\n\s*(?<en>[^\r\n#*]+)'
    foreach ($pattern in $patterns) { foreach ($m in [regex]::Matches($body,$pattern)) {
        $line = 1 + [regex]::Matches($body.Substring(0,$m.Index),"`n").Count
        try { Add-Pair $m.Groups['ja'].Value $m.Groups['en'].Value $cat $path $line } catch { if ($_.Exception.Message -ne 'Excluded DLC content rejected.') { throw }; $rejected++ }
    } }
}
$ranked = @($candidates | Sort-Object @{Expression='Score';Descending=$true},Path,Line | Select-Object -First 120)
[void][IO.Directory]::CreateDirectory($out)
$xmlPath = Join-Path $out '371a-DiplomacyAndWorld_Candidate.xml'
$settings = New-Object System.Xml.XmlWriterSettings
$settings.Indent = $true; $settings.Encoding = New-Object System.Text.UTF8Encoding($false)
$writer = [System.Xml.XmlWriter]::Create($xmlPath,$settings)
try {
    $writer.WriteStartDocument(); $writer.WriteStartElement('CandidatePack'); $writer.WriteAttributeString('status','unverified')
    $n = 0
    foreach ($c in $ranked) { $n++; $writer.WriteStartElement('Candidate'); $writer.WriteAttributeString('id',('371a-{0:D3}' -f $n)); $writer.WriteAttributeString('category',$c.Category); $writer.WriteAttributeString('score',[string]$c.Score); $writer.WriteAttributeString('source',$c.Path); $writer.WriteAttributeString('line',[string]$c.Line); $writer.WriteElementString('ja',$c.JA); $writer.WriteElementString('en',$c.EN); $writer.WriteEndElement() }
    $writer.WriteEndElement(); $writer.WriteEndDocument()
} finally { $writer.Dispose() }
$readerSettings = New-Object System.Xml.XmlReaderSettings
$readerSettings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit; $readerSettings.XmlResolver = $null
$reader = [System.Xml.XmlReader]::Create($xmlPath,$readerSettings)
try { while ($reader.Read()) {} } finally { $reader.Dispose() }
$report = New-Object System.Text.StringBuilder
[void]$report.AppendLine('# 371a 候補選別報告')
[void]$report.AppendLine(('走査: {0} バッチ、outputs 内 {1} ファイル。対象ファイル: 外交 {2}、都市 {3}、リラ {4}、アイテム {5}。' -f $dirs.Count,$files.Count,$categories.diplomacy,$categories.city,$categories.lira,$categories.item))
[void]$report.AppendLine(('抽出候補 {0} 件、選出 {1} 件、除外 DLC による拒否 {2} 件。' -f $candidates.Count,$ranked.Count,$rejected))
[void]$report.AppendLine('対象ファイル名と閉じた日英隣接タグ・ラベルを使う形式選別。点数は文長と句読点に基づく。原本の未対応形式は抽出しない。有限の禁止語・簡体字・別名リストでは完全な検出はできず、品質、翻訳整合、24都市の網羅、正準名称、ゲーム XML 互換性は未検証。Tier 1 の原本照合と採否判断が必要。')
[void]$report.AppendLine('候補 XML はレビュー用の独自形式であり、ゲームに直接導入しない。')
foreach ($group in ($ranked | Group-Object Category)) { [void]$report.AppendLine(('- {0}: {1} 件' -f $group.Name,$group.Count)) }
[IO.File]::WriteAllText((Join-Path $out '371a-DiplomacyCurateReport.md'),$report.ToString(),(New-Object Text.UTF8Encoding($true)))
Write-Output ("Files=$($files.Count) candidates=$($candidates.Count) selected=$($ranked.Count) rejected=$rejected")
