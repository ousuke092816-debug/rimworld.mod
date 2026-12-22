[CmdletBinding()]
param(
    [string]$Root = 'C:\Inheritance',
    [string]$ReportPath = 'C:\Inheritance\work\codex-sprint-20261214\LocalDrafts220_AuditReport.md'
)
$ErrorActionPreference = 'Stop'
$dirs = @('work\local-strata-batch-20261214\outputs', 'work\local-strata-batch2-20261214\outputs')
$files = @($dirs | ForEach-Object { Get-ChildItem -LiteralPath (Join-Path $Root $_) -File -Filter '*.md' } | Sort-Object FullName)
if ($files.Count -ne 220) { throw "Expected 220 Markdown drafts; found $($files.Count)." }
$reportFull = [IO.Path]::GetFullPath($ReportPath)
foreach ($dir in $dirs) {
    $inputDir = [IO.Path]::GetFullPath((Join-Path $Root $dir)).TrimEnd('\') + '\'
    if ($reportFull.StartsWith($inputDir, [StringComparison]::OrdinalIgnoreCase)) { throw 'Report must not be written inside an input directory.' }
}
$before = @{}
foreach ($f in $files) { $before[$f.FullName] = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash }
# This deliberately small, auditable dictionary is a heuristic, not a Chinese language detector.
$simplified = '[汉语龙门风云铁还继发说这为与东乐书车长术实传记录遗产历现过时样缝剂纹]'
$excluded = '(?i)\b(?:anomaly|monolith|shambler|shamblers|fleshbeast|fleshbeasts|shamblerkin|void provocation|void awakening)\b|アノマリー|異常存在|肉塊獣'
$aliases = [ordered]@{
    '星塚'='星墓'; '星墳'='星墓'; '鉄の樹'='鉄樹'; '鉄木'='鉄樹'; '鍛冶場'='炉';
    '白い冠'='白冠'; '潮の環'='潮環'; '空の標'='空標'; '還元の群れ'='還元群'; '継承領域'='継承圏';
    'Star Mound'='Starmound'; 'Iron Tree'='Irontree'; 'White Crown'='Whitecrown'; 'Tide Ring'='Tidering'; 'Sky Mark'='Skymark'; 'Reduction Swarms'='Reduction Swarm'; 'Inheritance Circle'='Inheritance Sphere'
}
$canonical = @('星墓','鉄樹','炉','白冠','潮環','空標','還元群','継承圏','Starmound','Irontree','Forge','Whitecrown','Tidering','Skymark','Reduction Swarm','Inheritance Sphere')
$results = New-Object System.Collections.Generic.List[object]
foreach ($f in $files) {
    $text = [IO.File]::ReadAllText($f.FullName, [Text.Encoding]::UTF8)
    $body = [regex]::Replace($text, '^\s*<!-- LOCAL TIER-3[^\r\n]*-->\s*', '')
    $sHits = [regex]::Matches($body, $simplified)
    $xHits = [regex]::Matches($body, $excluded)
    $aliasHits = New-Object System.Collections.Generic.List[string]
    foreach ($key in $aliases.Keys) {
        $n = [regex]::Matches($body, [regex]::Escape($key), [Text.RegularExpressions.RegexOptions]::IgnoreCase).Count
        if ($n -gt 0) { $aliasHits.Add(('{0}→{1}×{2}' -f $key,$aliases[$key],$n)) }
    }
    $canonHits = @($canonical | Where-Object { $body.IndexOf($_, [StringComparison]::OrdinalIgnoreCase) -ge 0 })
    # Explicit language markers indicate presence only, not corresponding fields or quality.
    $ja = [regex]::IsMatch($body, '(?i)\blang\s*=\s*["'']ja["'']|</?[\w.-]+JA\b|(?:^|\n)\s*(?:#+\s*)?(?:JA|Japanese|日本語)\s*[:：\-\]]')
    $en = [regex]::IsMatch($body, '(?i)\blang\s*=\s*["'']en["'']|</?[\w.-]+EN\b|(?:^|\n)\s*(?:#+\s*)?(?:EN|English|英語)\s*[:：\-\]]')
    $kana = [regex]::IsMatch($body, '[\u3040-\u30ff]')
    $latin = [regex]::IsMatch($body, '\b[A-Za-z]{3,}\b')
    $blocks = [regex]::Matches($body, '(?is)```xml\s*\r?\n(.*?)```')
    $openCount = [regex]::Matches($body, '(?im)^\s*```xml\s*$').Count
    $xmlErrors = 0
    foreach ($block in $blocks) {
        try {
            $settings = New-Object System.Xml.XmlReaderSettings
            $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
            $settings.XmlResolver = $null
            $reader = [System.Xml.XmlReader]::Create((New-Object IO.StringReader($block.Groups[1].Value)), $settings)
            try { while ($reader.Read()) {} } finally { $reader.Dispose() }
        } catch { $xmlErrors++ }
    }
    $unfinished = [Math]::Max(0, $openCount - $blocks.Count)
    $finish = if ($text -match 'Finish=([^ |]+)') { $Matches[1] } else { 'unknown' }
    $chars = $body.Trim().Length
    $issues = New-Object System.Collections.Generic.List[string]
    if (-not $ja -or -not $en) { $issues.Add('日英の明示マーカー不足') }
    if ($chars -lt 200) { $issues.Add('本文200文字未満') }
    if ($sHits.Count -gt 0) { $issues.Add(('簡体字候補 {0}' -f $sHits.Count)) }
    if ($xHits.Count -gt 0) { $issues.Add(('除外DLC語候補 {0}' -f $xHits.Count)) }
    if ($aliasHits.Count -gt 0) { $issues.Add(('名称候補: ' + ($aliasHits -join ', '))) }
    if ($xmlErrors -gt 0 -or $unfinished -gt 0) { $issues.Add(('XML構文不正 {0} / 未閉鎖 {1}' -f $xmlErrors,$unfinished)) }
    if ($finish -eq 'length') { $issues.Add('生成長上限で終了') }
    $score = 100
    if (-not $ja) { $score -= 15 }; if (-not $en) { $score -= 15 }
    if ($chars -lt 200) { $score -= 10 }
    $score -= [Math]::Min(20, $sHits.Count * 2)
    if ($xHits.Count -gt 0) { $score -= 25 }
    if ($aliasHits.Count -gt 0) { $score -= 10 }
    if ($xmlErrors -gt 0 -or $unfinished -gt 0) { $score -= 20 }
    if ($finish -eq 'length') { $score -= 10 }
    $relative = $f.FullName.Substring([IO.Path]::GetFullPath($Root).TrimEnd('\').Length + 1).Replace('\','/')
    $results.Add([pscustomobject]@{ Path=$relative; Score=[Math]::Max(0,$score); Chars=$chars; JA=$ja; EN=$en; Kana=$kana; Latin=$latin; Simplified=$sHits.Count; SimplifiedChars=(($sHits | ForEach-Object Value | Sort-Object -Unique) -join ''); Excluded=$xHits.Count; Aliases=($aliasHits -join ', '); Canonical=($canonHits -join ', '); XmlErrors=$xmlErrors; Unfinished=$unfinished; Finish=$finish; Issues=($issues -join '；') })
}
foreach ($f in $files) { if ((Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash -ne $before[$f.FullName]) { throw "Input changed during audit: $($f.FullName)" } }
$sb = New-Object Text.StringBuilder
function Add-Line([string]$line) { [void]$sb.AppendLine($line) }
Add-Line '# ローカル草案 220 件 自動監査'
Add-Line ''
Add-Line ('対象: {0} 件（batch 1: {1}、batch 2: {2}）。原本 SHA-256 を前後比較し全件一致。' -f $results.Count, (@($files | Where-Object { $_.DirectoryName -eq (Join-Path $Root $dirs[0]) }).Count), (@($files | Where-Object { $_.DirectoryName -eq (Join-Path $Root $dirs[1]) }).Count))
Add-Line '暫定的な機械的順位であり、採用・品質・翻訳対応・仕様準拠の合格判定ではない。原本と照合した人手レビューが必要。'
Add-Line ''
Add-Line ('日英明示マーカー両方: {0} 件、片方以下: {1} 件。簡体字候補: {2} 件 / {3} ファイル。除外DLC語候補: {4} 件 / {5} ファイル。名称の既知別表記: {6} ファイル。XML不正または未閉鎖: {7} ファイル。長さ上限終了: {8} ファイル。' -f @($results | Where-Object {$_.JA -and $_.EN}).Count, @($results | Where-Object {-not $_.JA -or -not $_.EN}).Count, (($results | Measure-Object Simplified -Sum).Sum), @($results | Where-Object {$_.Simplified -gt 0}).Count, (($results | Measure-Object Excluded -Sum).Sum), @($results | Where-Object {$_.Excluded -gt 0}).Count, @($results | Where-Object {$_.Aliases}).Count, @($results | Where-Object {$_.XmlErrors -or $_.Unfinished}).Count, @($results | Where-Object {$_.Finish -eq 'length'}).Count)
Add-Line ''
Add-Line '## 方法と限界'
Add-Line '- 文字数は先頭の生成メタデータを除いた本文の前後空白を除く UTF-16 コード単位数。200 未満を要確認とする便宜的基準。'
Add-Line '- 日英は lang 属性、JA/EN 接尾辞付き XML タグ、言語見出しの明示マーカーを各々検出。両方あっても対応する全フィールドの対訳は保証しない。かな・英字の存在は補助情報のみで、マーカー欠落は未検出として扱う。'
Add-Line ('- 簡体字は限定文字集合 `'+ $simplified +'` の出現回数。日本語でも使う文字や文脈により誤検出があり、集合外の漏れもある。')
Add-Line ('- 除外DLC語は限定辞書 `'+ $excluded +'` の非重複マッチ数であり、完全な除外の証明ではない。')
Add-Line ('- 正準語は '+ ($canonical -join ' / ') +'。既知別表記の辞書一致だけを指摘し、正準語がないことを誤りとしない。意味上の誤用や未登録の表記揺れは検出できない。')
Add-Line '- XML は閉じた xml フェンスごとに外部実体を無効化して構文検査。未閉鎖フェンスも計上する。XML 以外の内容、ゲーム仕様、翻訳の完全性は検査しない。'
Add-Line '- 100 点から JA/EN マーカー欠落各15、短文10、簡体字候補1件につき2（最大20）、除外DLC語25、名称候補10、XML不正・未閉鎖20、生成長上限10を減点し、下限0。順位は点数降順、同点はパス順。'
Add-Line ''
Add-Line '## 採用候補ランキング（全件）'
Add-Line ''
Add-Line '| 順位 | 草案 | 点 | 文字数 | JA / EN 明示 | かな / 英字 | 簡体字候補 | 除外DLC語候補 | XML不正 / 未閉鎖 | 終了 |'
Add-Line '|---:|---|---:|---:|---|---|---:|---:|---|---|'
$rank = 0
foreach ($r in ($results | Sort-Object @{Expression='Score';Descending=$true}, Path)) {
    $rank++
    Add-Line ('| {0} | `{1}` | {2} | {3} | {4} / {5} | {6} / {7} | {8} ({9}) | {10} | {11} / {12} | {13} |' -f $rank,$r.Path,$r.Score,$r.Chars,[int]$r.JA,[int]$r.EN,[int]$r.Kana,[int]$r.Latin,$r.Simplified,$r.SimplifiedChars,$r.Excluded,$r.XmlErrors,$r.Unfinished,$r.Finish)
}
Add-Line ''
Add-Line '## 要修正・要確認一覧'
Add-Line ''
foreach ($r in ($results | Where-Object { $_.Issues } | Sort-Object Path)) { Add-Line ('- `{0}`: {1}' -f $r.Path,$r.Issues) }
Add-Line ''
Add-Line '上記は辞書・形式による検出候補。修正前に対象箇所を文脈で確認すること。'
$parent = Split-Path -Parent $reportFull
if (-not (Test-Path -LiteralPath $parent)) { [void](New-Item -ItemType Directory -Path $parent -Force) }
[IO.File]::WriteAllText($reportFull, $sb.ToString(), (New-Object Text.UTF8Encoding($true)))
Write-Output ("Audited {0} files; report: {1}" -f $results.Count, $reportFull)
