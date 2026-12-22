[CmdletBinding()]
param(
    [string]$Root = 'C:\Inheritance',
    [string]$ReportPath = 'C:\Inheritance\work\codex-sprint-20261214-wave2\LocalDrafts220_CuratedTop40.md'
)
$ErrorActionPreference = 'Stop'
$rootFull = [IO.Path]::GetFullPath($Root).TrimEnd('\')
$reportFull = [IO.Path]::GetFullPath($ReportPath)
$allowedReport = [IO.Path]::GetFullPath((Join-Path $rootFull 'work\codex-sprint-20261214-wave2\LocalDrafts220_CuratedTop40.md'))
if (-not $reportFull.Equals($allowedReport, [StringComparison]::OrdinalIgnoreCase)) { throw 'ReportPath must be the designated report under Root.' }
$inputDirs = @('work\local-strata-batch-20261214\outputs', 'work\local-strata-batch2-20261214\outputs')
$files = New-Object 'System.Collections.Generic.List[object]'
foreach ($dir in $inputDirs) {
    $fullDir = [IO.Path]::GetFullPath((Join-Path $rootFull $dir)).TrimEnd('\') + '\'
    if ($reportFull.StartsWith($fullDir, [StringComparison]::OrdinalIgnoreCase)) { throw 'Output must be outside input directories.' }
    $batch = @(Get-ChildItem -LiteralPath $fullDir -Filter '*.md' -File | Sort-Object Name)
    $expected = if ($dir -like '*batch2*') { 100 } else { 120 }
    if ($batch.Count -ne $expected) { throw "Unexpected input count in $dir : $($batch.Count), expected $expected" }
    foreach ($f in $batch) { $files.Add($f) }
}
$before = @{}
foreach ($f in $files) { $before[$f.FullName] = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash }
# These finite lists only flag known forms: no dictionary proves language or semantic correctness.
$simp = '[块汉语龙门风云铁还继发说这为与东乐书车长术实传记录遗产历现过时样缝剂纹丝档仪最后建筑基因组织数据功能净扫洁时候关节处传递辉护库义险质营场升叠条错会种异体国属认记证灭复师药草剂热灭优选达进众术权仅临视络统踪杀敌伤坏断运设须对获际劳层尔拥项连细伟夺历疗责约惊挥费宝亲变处动线数敌场态围团结伟务饰导码电蓝证声灵兽绘纹]'
$excluded = '(?i)\b(?:anomaly|monolith|shambler|shamblers|fleshbeast|fleshbeasts|shamblerkin|void provocation|void awakening|entity containment|anomalous)\b|アノマリー|異常存在|肉塊獣'
$aliases = '星塚|星墳|鉄の樹|鉄木|鍛冶場|白い冠|潮の環|空の標|還元の群れ|継承領域|(?i:Star\s+Mound|Iron\s+Tree|White\s+Crown|Tide\s+Ring|Sky\s+Mark|Reduction\s+Swarms|Inheritance\s+Circle)'
$canonical = @(@('星墓','Starmound'),@('鉄樹','Irontree'),@('炉','Forge'),@('白冠','Whitecrown'),@('潮環','Tidering'),@('空標','Skymark'),@('還元群','Reduction Swarm'),@('継承圏','Inheritance Sphere'))
$results = New-Object 'System.Collections.Generic.List[object]'
$candidates = New-Object 'System.Collections.Generic.List[object]'
$seen = @{}
function Add-Candidate([string]$ja,[string]$en,[int]$offset,[string]$kind,[string]$body,[string]$path) {
    $ja = [System.Net.WebUtility]::HtmlDecode(($ja -replace '\s+',' ').Trim())
    $en = [System.Net.WebUtility]::HtmlDecode(($en -replace '\s+',' ').Trim())
    # Reject forbidden terms regardless of whether other validation would also reject the pair.
    if (($ja + ' ' + $en) -match $excluded) { throw 'Rejected excluded DLC term in candidate.' }
    if ($ja.Length -lt 3 -or $en.Length -lt 3 -or $ja.Length -gt 500 -or $en.Length -gt 1000) { return }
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
$sb = New-Object Text.StringBuilder
function Add-Line([string]$line) { [void]$sb.AppendLine($line) }
Add-Line '# ローカル草案220件：対訳候補と全件採点'
Add-Line ''
Add-Line ('対象120 + 100件、原本の処理前後SHA-256一致。抽出候補 {0} 件。' -f $ranked.Count)
Add-Line 'この順位は形式・限定辞書による機械選別であり、翻訳の意味、自然さ、仕様適合、簡体字・除外要素の完全不在を証明しない。Tier 1 の原本照合・採用判断前に製品へ反映しない。'
Add-Line '採点はファイル単位100点から日英マーカー欠落各15、簡体字候補各2（最大20）、除外要素25、名称別表記10、長さ上限終了10を減点。候補単位は50点から文末記号対応20、かな10、長さ10、XML対訳タグ5、句読点対応5を加点。同点はパス・行順。簡体字や名称は限定辞書のため誤検出・見逃しがある。'
Add-Line '対訳は隣接する明示的な言語タグ・ラベルまたは同じ表セルから抜粋し、空白を整形。長さ上限で途切れた原本でも、閉じた対訳のみ候補化する。XMLブロックの妥当性・ゲーム内での実装可能性は判定していない。'
Add-Line '出力点検で確認した不自然な表現や意味のずれ3件を再現可能な除外リストに追加。これは全候補の人手検収を意味しない。'
Add-Line ''
Add-Line '## 対訳候補 上位40件'
Add-Line ''
$n = 0
foreach ($c in ($ranked | Select-Object -First 40)) {
    $n++
    Add-Line ('### {0}. {1}点 — `{2}:{3}` ({4})' -f $n,$c.Score,$c.Path,$c.Line,$c.Kind)
    Add-Line ('- JA: ' + $c.JA)
    Add-Line ('- EN: ' + $c.EN)
    Add-Line ''
}
if ($ranked.Count -lt 40) { Add-Line ('有効な機械抽出候補は {0} 件のみ。40件に届かない。' -f $ranked.Count); Add-Line '' }
Add-Line '## 全220件の機械採点'
Add-Line ''
Add-Line '| 草案 | 点 | JA / EN | 簡体字候補 | 除外語候補 | 別表記候補 | 終了 | 候補拒否 |'
Add-Line '|---|---:|---|---:|---:|---:|---|---:|'
foreach ($r in ($results | Sort-Object @{Expression='Score';Descending=$true},Path)) {
    Add-Line ('| `{0}` | {1} | {2} / {3} | {4} | {5} | {6} | {7} | {8} |' -f $r.Path,$r.Score,[int]$r.JA,[int]$r.EN,$r.Simplified,$r.Excluded,$r.Aliases,$r.Finish,$r.Rejected)
}
$parent = Split-Path -Parent $reportFull
if (-not (Test-Path -LiteralPath $parent)) { [void](New-Item -ItemType Directory -Path $parent -Force) }
[IO.File]::WriteAllText($reportFull,$sb.ToString(),(New-Object Text.UTF8Encoding($true)))
Write-Output ("Audited {0} files; {1} candidate pairs; {2} selected. Report: {3}" -f $results.Count,$ranked.Count,[Math]::Min(40,$ranked.Count),$reportFull)
