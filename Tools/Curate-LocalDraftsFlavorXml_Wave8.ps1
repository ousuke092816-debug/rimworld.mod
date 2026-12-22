[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$rootFull = 'C:\Inheritance'
$output = Join-Path $rootFull 'work\codex-sprint-20261218-wave8'
$files = New-Object 'System.Collections.Generic.List[object]'
$dirs = @(Get-ChildItem -LiteralPath (Join-Path $rootFull 'work') -Directory -Filter 'local-strata-batch*' | Where-Object { $_.Name -match '^local-strata-batch(?<n>\d*)-202612\d{2}$' -and ($Matches.n -eq '' -or [int]$Matches.n -le 14) } | Sort-Object Name)
if ($dirs.Count -ne 14) { throw "Expected 14 batch directories, found $($dirs.Count)" }
foreach ($dir in $dirs) {
    $source = Join-Path $dir.FullName 'outputs'
    if (!(Test-Path -LiteralPath $source -PathType Container)) { throw "Missing outputs: $source" }
    foreach ($f in @(Get-ChildItem -LiteralPath $source -File -Filter '*.md' | Sort-Object Name)) { $files.Add($f) }
}
$before = @{}
foreach ($f in $files) { $before[$f.FullName] = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash }
# These finite lists only flag known forms: no dictionary proves language or semantic correctness.
$simp = '[块汉语龙门风云铁还继发说这为与东乐书车长术实传记录遗产历现过时样缝剂纹丝档仪最后建筑基因组织数据功能净扫洁时候关节处传递辉护库义险质营场升叠条错会种异体国属认记证灭复师药草剂热灭优选达进众术权仅临视络统踪杀敌伤坏断运设须对获际劳层尔拥项连细伟夺历疗责约惊挥费宝亲变处动线数敌场态围团结伟务饰导码电蓝证声灵兽绘纹]'
$excluded = '(?i)\b(?:anomaly|monolith|shambler|shamblers|fleshbeast|fleshbeasts|shamblerkin|void provocation|void awakening|entity containment|anomalous)\b|アノマリー|異常存在|肉塊獣'
$aliases = '星塚|星墳|鉄の樹|鉄木|鍛冶場|白い冠|潮の環|空の標|還元の群れ|継承領域|(?i:Star\s+Mound|Iron\s+Tree|White\s+Crown|Tide\s+Ring|Sky\s+Mark|Reduction\s+Swarms|Inheritance\s+Circle)'
$canonical = @(@('星墓','Starmound'),@('鉄樹','Irontree'),@('炉','Forge'),@('白冠','Whitecrown'),@('潮環','Tidering'),@('空標','Skymark'),@('還元群','Reduction Swarm'),@('継承圏','Inheritance Sphere'),@('リラ・継ぎ手','Lira, the Inheritor'),@('この星の家','Home on This World'))
$results = New-Object 'System.Collections.Generic.List[object]'
$candidates = New-Object 'System.Collections.Generic.List[object]'
$seen = @{}
function Add-Candidate([string]$ja,[string]$en,[int]$offset,[string]$kind,[string]$body,[string]$path) {
    $ja = [System.Net.WebUtility]::HtmlDecode(($ja -replace '\s+',' ').Trim())
    $en = [System.Net.WebUtility]::HtmlDecode(($en -replace '\s+',' ').Trim())
    # Reject forbidden terms regardless of whether other validation would also reject the pair.
    if (($ja + ' ' + $en) -match $excluded) { throw 'Rejected excluded DLC term in candidate.' }
    if ($ja.Length -lt 20 -or $en.Length -lt 35 -or $ja.Length -gt 500 -or $en.Length -gt 1000) { return }
    if ($ja -notmatch '[\u3040-\u30ff\u3400-\u9fff]' -or $en -notmatch '[A-Za-z]{3}' -or $en -match '[\u3040-\u30ff\u3400-\u9fff]') { return }
    if ($ja -match '[A-Za-z]{2}' -or $ja -match $simp -or ($ja + ' ' + $en) -match $aliases) { return }
    # Reviewed examples with meaning shifts or awkward wording must not return on reruns.
    if ($ja -eq '灼熱岩鉄表面を冷却して灰色岩盤に変換した板材。高温加工環境の温度管理に使用される。' -or
        $ja -eq '「青視石は塔の調整に必要だ。高地で採る、光を放つ。灯群台へ送る前にも使う。」' -or
        $ja -eq '第一碑庭の石庫町から見る市場は、巨大な碑壁の影が通路を覆う。訪問者は碑文の表面に触れ、文字が指先に残る感覚を覚える。リラ・継ぎ手としてこの地を記録する——星墓の継承者の足音は石に刻まれている。') { return }
    foreach ($pair in $canonical) {
        $hasJa = $ja.Contains($pair[0]); $hasEn = $en.IndexOf($pair[1], [StringComparison]::OrdinalIgnoreCase) -ge 0
        if ($hasJa -ne $hasEn) { return }
    }
    $key = $ja + "`n" + $en
    if ($seen.ContainsKey($key)) { return }
    $seen[$key] = $true
    $line = 1 + [regex]::Matches($body.Substring(0,$offset), "`n").Count
    $score = 50
    if ($ja -match '[。！？]' -and $en -match '[.!?]') { $score += 20 }
    if ($ja -match '[\u3040-\u309f]') { $score += 10 }
    if ($ja.Length -ge 12 -and $en.Length -ge 25) { $score += 10 }
    if ($kind -eq 'xml-pair') { $score += 5 }
    if ($ja -match '[、。]' -and $en -match '[,.]') { $score += 5 }
    $candidates.Add([pscustomobject]@{ Score=$score; Path=$path; Line=$line; JA=$ja; EN=$en; Kind=$kind })
}
foreach ($f in $files) {
    $text = [IO.File]::ReadAllText($f.FullName, [Text.Encoding]::UTF8)
    $path = $f.FullName.Substring($rootFull.Length + 1).Replace('\','/')
    $body = $text
    $ja = [regex]::IsMatch($body, '(?i)lang\s*=\s*["'']ja["'']|<\w*JA\b|日本語|Japanese')
    $en = [regex]::IsMatch($body, '(?i)lang\s*=\s*["'']en["'']|<\w*EN\b|英語|English')
    $s = [regex]::Matches($body,$simp).Count
    $x = [regex]::Matches($body,$excluded).Count
    $a = [regex]::Matches($body,$aliases).Count
    $finish = if ($text -match 'Finish=([^ |]+)') { $Matches[1] } else { 'unknown' }
    $score = 100 - 15 * [int](-not $ja) - 15 * [int](-not $en) - [Math]::Min(20,2*$s) - 25 * [int]($x -gt 0) - 10 * [int]($a -gt 0) - 10 * [int]($finish -eq 'length')
    $score = [Math]::Max(0,$score)
    $rejected = 0
    # A closed JA/EN tag pair is extracted as text only, even from a truncated XML fence.
    $pattern = '(?is)<(?<base>[A-Za-z0-9_.-]*)(?:JA|Japanese)>\s*(?<ja>[^<>]+?)\s*</\k<base>(?:JA|Japanese)>\s*<\k<base>(?:EN|English)>\s*(?<en>[^<>]+?)\s*</\k<base>(?:EN|English)>'
    foreach ($m in [regex]::Matches($body,$pattern)) {
        try { Add-Candidate $m.Groups['ja'].Value $m.Groups['en'].Value $m.Index 'xml-pair' $body $path } catch { $rejected++ }
    }
    # Adjacent explicitly labelled Markdown samples, in either order.
    $pattern = '(?is)\*\*(?<l>日本語|Japanese|JA|英語|English|EN)\s*[:：]\*\*\s*(?<a>[^\r\n]+)\s*\r?\n\s*\*\*(?<r>日本語|Japanese|JA|英語|English|EN)\s*[:：]\*\*\s*(?<b>[^\r\n]+)'
    foreach ($m in [regex]::Matches($body,$pattern)) {
        $leftJa = $m.Groups['l'].Value -match '(?i)日本語|Japanese|^JA$'; $rightJa = $m.Groups['r'].Value -match '(?i)日本語|Japanese|^JA$'
        if ($leftJa -eq $rightJa) { continue }
        $vja = if ($leftJa) { $m.Groups['a'].Value } else { $m.Groups['b'].Value }; $ven = if ($leftJa) { $m.Groups['b'].Value } else { $m.Groups['a'].Value }
        try { Add-Candidate $vja $ven $m.Index 'markdown-pair' $body $path } catch { $rejected++ }
    }
    # Tables containing a single Japanese name followed by an English name in parentheses.
    $pattern = '(?m)^\|[^\r\n|]*\|\s*\*\*(?<ja>[^*|（）()]+)\*\*\s*[（(](?<en>[A-Za-z][A-Za-z ''-]{2,})[）)]\s*\|'
    foreach ($m in [regex]::Matches($body,$pattern)) {
        try { Add-Candidate $m.Groups['ja'].Value $m.Groups['en'].Value $m.Index 'table-name' $body $path } catch { $rejected++ }
    }
    $results.Add([pscustomobject]@{ Path=$path; Score=$score; JA=$ja; EN=$en; Simplified=$s; Excluded=$x; Aliases=$a; Finish=$finish; Rejected=$rejected })
}
foreach ($f in $files) { if ((Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash -ne $before[$f.FullName]) { throw "Input changed: $($f.FullName)" } }
$ranked = @($candidates | Sort-Object @{Expression='Score';Descending=$true},Path,Line)

$selected = @($ranked | Select-Object -First 120)
$dir = Join-Path $output 'curated-xml'
[IO.Directory]::CreateDirectory($dir) | Out-Null
$xml = Join-Path $dir '370a-FlavorAndLore_Candidate.xml'
$report = Join-Path $output '370a-FlavorCurateReport.md'
$settings = New-Object System.Xml.XmlWriterSettings
$settings.Encoding = New-Object System.Text.UTF8Encoding($false)
$settings.Indent = $true
$writer = [System.Xml.XmlWriter]::Create($xml,$settings)
try {
    $writer.WriteStartDocument(); $writer.WriteStartElement('LanguageData')
    $i = 0
    foreach ($c in $selected) {
        $i++
        if (($c.JA + ' ' + $c.EN) -match $excluded) { throw 'Excluded DLC term rejected.' }
        $writer.WriteElementString(('Inheritance_W8_370a_Flavor_{0:D3}' -f $i),$c.JA)
    }
    $writer.WriteEndElement(); $writer.WriteEndDocument()
} finally { $writer.Dispose() }
$rs = New-Object System.Xml.XmlReaderSettings
$rs.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
$rs.XmlResolver = $null
$reader = [System.Xml.XmlReader]::Create($xml,$rs)
try { while ($reader.Read()) {} } finally { $reader.Dispose() }
$sb = New-Object Text.StringBuilder
[void]$sb.AppendLine('# 370a フレーバー・伝承候補の機械選別')
[void]$sb.AppendLine(('Batch 1–14: {0} ファイル、抽出 {1} 件、選定 {2} 件。SHA-256 で入力の前後一致を確認。' -f $files.Count,$ranked.Count,$selected.Count))
[void]$sb.AppendLine('既存選別器の対訳抽出・限定辞書・形式点を使用。日本語20〜500文字、英語35〜1000文字。同点はパスと行順。名前のみの表項目は長さで除外。')
[void]$sb.AppendLine('簡体字・別名・対象外 DLC は限定パターンで検査し、該当した候補を除外。検出漏れ、翻訳の意味、文脈、フレーバー適合性、自然さ、最高品質は自動判定で保証できない。Tier 1 による原本照合と採用判断が必要。')
[void]$sb.AppendLine('XML は日本語 Keyed 候補であり、対応する英語は下記に記録。DTD禁止・外部リゾルバー無効の System.Xml で読取検証。ゲーム内の参照キーは未接続。')
$i=0
foreach ($c in $selected) {
    $i++
    [void]$sb.AppendLine(('### {0:D3} — {1} 点 `{2}:{3}` ({4})' -f $i,$c.Score,$c.Path,$c.Line,$c.Kind))
    [void]$sb.AppendLine(('- JA: ' + $c.JA))
    [void]$sb.AppendLine(('- EN: ' + $c.EN))
    [void]$sb.AppendLine('')
}
if ($selected.Count -lt 120) { [void]$sb.AppendLine('条件に適合する自動抽出候補が120件未満。') }
[IO.File]::WriteAllText($report,$sb.ToString(),(New-Object Text.UTF8Encoding($true)))
Write-Output ("Scanned {0} drafts; extracted {1}; selected {2}." -f $files.Count,$ranked.Count,$selected.Count)
