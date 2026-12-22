[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$inputDir = Join-Path $root 'work\local-strata-batch3-20261214\outputs'
$report = Join-Path $root 'work\codex-sprint-20261215-wave3\LocalDraftsBatch3_240_AuditReport.md'
$files = @(Get-ChildItem -LiteralPath $inputDir -File | Sort-Object Name)
if ($files.Count -ne 240 -or @($files | Where-Object { $_.Extension -ne '.md' }).Count -ne 0) { throw 'Expected exactly 240 Markdown files.' }
if (@($files | Where-Object { ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 }).Count -gt 0) { throw 'Input links are not accepted.' }
$utf8 = New-Object System.Text.UTF8Encoding($false, $true)
# Finite simplified-only character set; Japanese shared shinjitai are deliberately omitted.
$simp = '[汉语龙门风云铁还继发说这为东乐书车长术实传录遗产历现过时样缝剂纹丝档仪组数净扫洁关处递辉护库义险质营场升叠条错异属认证灭复师药热优选达进众权仅临视络统踪杀敌伤坏运设须对获际劳层尔拥项连细伟夺疗责约惊挥费宝亲变动线态围团结务饰导码电蓝声灵兽绘块诊锤资报员链个们则并从应该让战军两开闭问间观测经级释业习惯杂计议验]' 
$alias = '(?i:星塚|星墳|鉄の樹|鉄木|鍛冶場|白い冠|潮の環|空の標|還元群体|還元の群れ|継承領域|Star\s+Mound|Iron\s+Tree|White\s+Crown|Tide\s+Ring|Sky\s+Mark|Reduction\s+Swarms|Inheritance\s+Circle)'
$excluded = '(?i)(?<![A-Za-z])anomal(?:y|ous)(?:-class|-related)?(?![A-Za-z])|アノマリー|\bshamblers?\b|\bfleshbeasts?\b|\bmonoliths?\b|\bvoid\s+(?:provocation|awakening)\b|肉塊獣'
$canonical = @(@('星墓','Starmound'),@('鉄樹','Irontree'),@('炉','Forge'),@('白冠','Whitecrown'),@('潮環','Tidering'),@('空標','Skymark'),@('還元群','Reduction Swarm'),@('継承圏','Inheritance Sphere'))
$results = New-Object 'System.Collections.Generic.List[object]'
$candidates = New-Object 'System.Collections.Generic.List[object]'
$findings = New-Object 'System.Collections.Generic.List[object]'
$hashes = @{}
$seen = @{}
function Add-Pair([string]$ja, [string]$en, [int]$offset, [string]$body, [string]$path, [int]$fileScore) {
    $ja = [System.Net.WebUtility]::HtmlDecode(($ja -replace '\s+',' ').Trim()) -replace '^>\s*',''
    $en = [System.Net.WebUtility]::HtmlDecode(($en -replace '\s+',' ').Trim()) -replace '^>\s*',''
    # Reject excluded terms even in exclusion statements; never copy them into candidate output.
    if (($ja + ' ' + $en) -match $excluded) { throw 'Excluded DLC term in candidate.' }
    if ($ja.Length -lt 8 -or $ja.Length -gt 220 -or $en.Length -lt 15 -or $en.Length -gt 500) { return }
    if ($ja -notmatch '[\u3040-\u309f]' -or $en -notmatch '[A-Za-z]{3}' -or $en -match '[\u3040-\u30ff\u3400-\u9fff]' -or $ja -match '[A-Za-z]{2}|\[|\]|\{|\}|看見|日志|完整|冷たが|子守の頃' -or $ja -match $simp -or ($ja + ' ' + $en) -match $alias) { return }
    if ($ja -notmatch '[。！？]$' -or $en -notmatch '[.!?]$') { return }
    foreach ($pair in $canonical) {
        # The single character 炉 also occurs in common compound nouns; it cannot be matched safely as a proper noun.
        if ($pair[0] -eq '炉') { continue }
        $hasJa = $ja.Contains($pair[0]); $hasEn = [regex]::IsMatch($en, '(?i)\b' + [regex]::Escape($pair[1]) + '\b')
        if ($hasJa -ne $hasEn) { return }
    }
    $key = $ja + "`n" + $en
    if ($seen.ContainsKey($key)) { return }
    $seen[$key] = $true
    $line = 1 + [regex]::Matches($body.Substring(0, $offset), "`n").Count
    $candidates.Add([pscustomobject]@{ JA=$ja; EN=$en; Path=$path; Line=$line; Score=$fileScore; Paired=1 })
}
function Add-Single([string]$ja, [int]$line, [string]$path, [int]$fileScore) {
    $ja = [System.Net.WebUtility]::HtmlDecode($ja.Trim())
    if ($ja -match $excluded) { throw 'Excluded DLC term in candidate.' }
    if ($ja.Length -lt 12 -or $ja.Length -gt 120 -or $ja -notmatch '[\u3040-\u309f]' -or $ja -notmatch '[。！？]$' -or $ja -match '[A-Za-z0-9<>\[\]{}＋]|看見|日志|完整|冷たが|三二百|医薬品八投|非常食十二投|ストーリーテラー' -or $ja -match $simp -or $ja -match $alias) { return }
    if ($ja -notmatch '(?:た|る|ない|だ|です|ます|たい|よう|こと|もの|よ|ね)[。！？]$') { return }
    $key = 'single:' + $ja
    if ($seen.ContainsKey($key)) { return }
    $seen[$key] = $true
    $candidates.Add([pscustomobject]@{ JA=$ja; EN=''; Path=$path; Line=$line; Score=$fileScore; Paired=0 })
}
foreach ($f in $files) {
    $bytes = [IO.File]::ReadAllBytes($f.FullName)
    $sha = [Security.Cryptography.SHA256]::Create()
    try { $hashes[$f.FullName] = [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-','') } finally { $sha.Dispose() }
    $body = $utf8.GetString($bytes).TrimStart([char]0xFEFF)
    $path = 'work/local-strata-batch3-20261214/outputs/' + $f.Name
    $hasJa = [regex]::IsMatch($body, '(?i)<(?:Japanese|JA)\b|日本語|^\s*#{1,6}\s*JA\b|\*\*(?:JA|Japanese)\b|lang=["'']ja', 'Multiline')
    $hasEn = [regex]::IsMatch($body, '(?i)<(?:English|EN)\b|英語|English|^\s*#{1,6}\s*EN\b|\*\*(?:EN|English)\b|lang=["'']en', 'Multiline')
    $simplifiedCount = 0; $exclusionCount = 0; $referenceCount = 0; $aliasCount = 0
    $lines = [regex]::Split($body, '\r?\n')
    for ($i = 0; $i -lt $lines.Length; $i++) {
        $lineText = $lines[$i]
        $s = [regex]::Matches($lineText, $simp)
        $a = [regex]::Matches($lineText, $alias)
        $x = [regex]::Matches($lineText, $excluded)
        $simplifiedCount += $s.Count; $aliasCount += $a.Count
        if ($s.Count -gt 0) {
            $items = @($s | ForEach-Object { '{0}@{1}' -f $_.Value, ($_.Index + 1) }) -join ', '
            $findings.Add([pscustomobject]@{ Kind='簡体字候補'; Path=$path; Line=($i+1); Detail=$items })
        }
        if ($a.Count -gt 0) {
            $items = @($a | ForEach-Object { '{0}@{1}' -f $_.Value, ($_.Index + 1) }) -join ', '
            $findings.Add([pscustomobject]@{ Kind='名称別表記候補'; Path=$path; Line=($i+1); Detail=$items })
        }
        foreach ($hit in $x) {
            # Only narrowly phrased scope exclusions are classified as such; content/compatibility claims remain references.
            $isExclusion = $lineText -match '(?i)(?:anomaly|アノマリー)\s*(?:DLC\s*)?(?:は|を|:|：|is|are)?\s*(?:完全除外|除外|対象外|言及禁止|言及なし|excluded|strictly excluded)' -and $lineText -notmatch '(?i)互換|干渉|セーブ|汚染|contamination|signature|classification|phenomen|現象|特徴|使用して|有効'
            $kind = if ($isExclusion) { $exclusionCount++; '除外明記' } else { $referenceCount++; '実参照・文脈要確認' }
            $excerpt = ($lineText -replace '\s+',' ').Trim()
            if ($excerpt.Length -gt 220) { $excerpt = $excerpt.Substring(0,220) + '…' }
            $findings.Add([pscustomobject]@{ Kind=$kind; Path=$path; Line=($i+1); Detail=('{0}@{1}: {2}' -f $hit.Value,($hit.Index+1),$excerpt) })
        }
    }
    $finish = if ($body -match 'Finish=([^ |]+)') { $Matches[1] } else { 'unknown' }
    # 30 canonical + 25 simplified + 20 excluded + 15 language + 10 length; capped in each component.
    $canonicalScore = [Math]::Max(0, 30 - 10 * $aliasCount)
    $simpScore = [Math]::Max(0, 25 - 2 * $simplifiedCount)
    $exScore = if ($referenceCount -gt 0) { 0 } elseif ($exclusionCount -gt 0) { 10 } else { 20 }
    $languageScore = 8 * [int]$hasJa + 7 * [int]$hasEn
    $lengthScore = if ($body.Length -ge 500 -and $body.Length -le 15000) { 10 } elseif ($body.Length -ge 200 -and $body.Length -le 30000) { 5 } else { 0 }
    $score = $canonicalScore + $simpScore + $exScore + $languageScore + $lengthScore
    $results.Add([pscustomobject]@{ Path=$path; Score=$score; Chars=$body.Length; JA=$hasJa; EN=$hasEn; Simple=$simplifiedCount; Exclusion=$exclusionCount; Reference=$referenceCount; Alias=$aliasCount; Finish=$finish })
    # Closed adjacent language tags, including parallel single child tags, work even in a truncated document.
    $patterns = @(
        '(?is)<(?<l>English|Japanese|EN|JA)>\s*(?<a>[^<>]+?)\s*</\k<l>>\s*<(?<r>English|Japanese|EN|JA)>\s*(?<b>[^<>]+?)\s*</\k<r>>',
        '(?is)<(?<l>English|Japanese)>\s*<(?<tag>[A-Za-z][\w.-]*)>\s*(?<a>[^<>]+?)\s*</\k<tag>>\s*</\k<l>>\s*<(?<r>English|Japanese)>\s*<\k<tag>>\s*(?<b>[^<>]+?)\s*</\k<tag>>\s*</\k<r>>',
        '(?im)^\s*\*\*(?<l>English|Japanese|EN|JA|日本語|英語)\s*[:：]?\*\*\s*[:：]?\s*(?<a>[^\r\n]+)\r?\n\s*\*\*(?<r>English|Japanese|EN|JA|日本語|英語)\s*[:：]?\*\*\s*[:：]?\s*(?<b>[^\r\n]+)'
    )
    foreach ($pattern in $patterns) { foreach ($m in [regex]::Matches($body,$pattern)) {
        $leftJa = $m.Groups['l'].Value -match '(?i)^(JA|Japanese|日本語)$'
        $rightJa = $m.Groups['r'].Value -match '(?i)^(JA|Japanese|日本語)$'
        if ($leftJa -eq $rightJa) { continue }
        $ja = if ($leftJa) { $m.Groups['a'].Value } else { $m.Groups['b'].Value }
        $en = if ($leftJa) { $m.Groups['b'].Value } else { $m.Groups['a'].Value }
        try { Add-Pair $ja $en $m.Index $body $path $score } catch { if ($_.Exception.Message -ne 'Excluded DLC term in candidate.') { throw } }
    } }
    # Standalone Japanese sentences supplement paired material. Do not invent an English counterpart.
    for ($i = 0; $i -lt $lines.Length; $i++) {
        $unit = $lines[$i].Trim()
        if ($unit -match $excluded -or $unit -match '[A-Za-z0-9\[\]{}]' -or $unit -match '^\s*(#|<!--|\||```)' ) { continue }
        $unit = $unit -replace '^\s*(?:[-*>]\s*)+', '' -replace '<[^>]+>', '' -replace '\*\*', ''
        foreach ($m in [regex]::Matches($unit, '[^。！？]+[。！？]')) {
            $sentence = $m.Value.Trim().Trim('「','」','"','“','”','『','』',' ')
            try { Add-Single $sentence ($i+1) $path $score } catch { if ($_.Exception.Message -ne 'Excluded DLC term in candidate.') { throw } }
        }
    }
}
foreach ($f in $files) { if ((Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash -ne $hashes[$f.FullName]) { throw ('Input changed during audit: ' + $f.FullName) } }
$ranked = @($candidates | Sort-Object @{Expression='Paired';Descending=$true},@{Expression='Score';Descending=$true},Path,Line)
$sb = New-Object Text.StringBuilder
function Add-Line([string]$value) { [void]$sb.AppendLine($value) }
Add-Line '# ローカル草案 Batch 3：240件監査'
Add-Line ''
Add-Line ('対象 {0} 件。全入力の読み込み直前のバイト列と監査終了時の SHA-256 は一致。文字数は UTF-16 コード単位（改行を含む）。' -f $results.Count)
Add-Line ('平均 {0:N1} 点、中央値 {1} 点。簡体字候補 {2} 件／{3} ファイル、除外明記 {4} 件、実参照・文脈要確認 {5} 件／{6} ファイル、名称別表記候補 {7} 件。' -f (($results | Measure-Object Score -Average).Average), (@($results | Sort-Object Score)[119].Score), (($results | Measure-Object Simple -Sum).Sum), @($results | Where-Object Simple -gt 0).Count, (($results | Measure-Object Exclusion -Sum).Sum), (($results | Measure-Object Reference -Sum).Sum), @($results | Where-Object Reference -gt 0).Count, (($results | Measure-Object Alias -Sum).Sum))
Add-Line ('日英マーカー両方 {0} 件、終了理由 length {1} 件。候補は対訳 {2} 件・日本語単文 {3} 件。' -f @($results | Where-Object { $_.JA -and $_.EN }).Count, @($results | Where-Object Finish -eq 'length').Count, @($ranked | Where-Object Paired -eq 1).Count, @($ranked | Where-Object Paired -eq 0).Count)
Add-Line ''
Add-Line '採点：名称別表記 30 点（限定辞書のヒット1件につき10点減）、簡体字候補 25 点（1文字2点減）、除外対象 20 点（実参照・文脈要確認があれば0、除外明記のみなら10）、EN/JA マーカー 15 点（EN 7・JA 8）、文字数 10 点（500〜15000文字、200〜499または15001〜30000文字は5点、他0）。各項目は0点を下限とする。名称の不在は準拠の証明ではない。'
Add-Line '限定文字辞書は日本語と共通の字形も含む可能性があり、誤検出・見逃しがある。列番号はUTF-16基準。除外明記は狭い定型のみで、それ以外は実参照・文脈要確認に分類する。一般語の誤検出も含む。どちらも製品掲載前に消去・確認が必要。候補は閉じた隣接対訳を優先し、不足分は日本語単文で補う。対訳優先、次いでファイル点・パス・行順、同一ファイル最大3件。禁止語があれば例外で拒否。点は原本のファイル点であり、言語品質や対訳の一致、実装済み仕様を検証するものではない。Tier 1 の原本確認・採否判断が必要。'
Add-Line ''
Add-Line '## 即採用候補：機械選別上位60件（未検収）'
Add-Line ''
$n=0; $selectedByPath = @{}
foreach ($c in $ranked) {
    if ($n -ge 60) { break }
    if (-not $selectedByPath.ContainsKey($c.Path)) { $selectedByPath[$c.Path] = 0 }
    if ($selectedByPath[$c.Path] -ge 3) { continue }
    $selectedByPath[$c.Path]++
    $n++; Add-Line ('### {0}. {1}点 `{2}:{3}`' -f $n,$c.Score,$c.Path,$c.Line)
    Add-Line ('- JA: ' + $c.JA); if ($c.Paired -eq 1) { Add-Line ('- EN: ' + $c.EN) } else { Add-Line '- EN: 対訳未抽出' }; Add-Line ''
}
if ($n -lt 60) { Add-Line ('選出できた候補は {0} 件のみ。60件には不足。' -f $n); Add-Line '' }
Add-Line '## 全240件の採点'
Add-Line ''
Add-Line '| 草案 | 点 | 文字数 | JA/EN | 簡体字候補 | 除外明記 | 実参照・要確認 | 名称候補 | 終了 |'
Add-Line '|---|---:|---:|---|---:|---:|---:|---:|---|'
foreach ($r in $results) { Add-Line ('| `{0}` | {1} | {2} | {3}/{4} | {5} | {6} | {7} | {8} | {9} |' -f $r.Path,$r.Score,$r.Chars,[int]$r.JA,[int]$r.EN,$r.Simple,$r.Exclusion,$r.Reference,$r.Alias,$r.Finish) }
foreach ($kind in @('簡体字候補','除外明記','実参照・文脈要確認','名称別表記候補')) {
    Add-Line ''; Add-Line ('## 要清掃：' + $kind); Add-Line ''
    $found = @($findings | Where-Object Kind -eq $kind)
    if ($found.Count -eq 0) { Add-Line '検出なし。' }
    foreach ($item in $found) { Add-Line ('- `{0}:{1}` — {2}' -f $item.Path,$item.Line,($item.Detail -replace '\|','\|')) }
}
$parent = Split-Path -Parent $report
if (-not (Test-Path -LiteralPath $parent)) { [void](New-Item -ItemType Directory -Path $parent -Force) }
[IO.File]::WriteAllText($report, $sb.ToString(), (New-Object Text.UTF8Encoding($true)))
Write-Output ('Audited {0} files; {1} candidates; {2} selected. Report: {3}' -f $results.Count,$ranked.Count,$n,$report)
