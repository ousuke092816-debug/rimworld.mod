[CmdletBinding()]
param(
    [string]$BatchDir,
    [string]$ReportPath
)
$ErrorActionPreference = 'Stop'
if (-not $BatchDir) { $BatchDir = Join-Path $PSScriptRoot '..\work\local-strata-batch5-20261215' }
if (-not $ReportPath) { $ReportPath = Join-Path $PSScriptRoot '..\work\codex-sprint-20261215-wave4\LocalDraftsBatch5_AuditReport.md' }
$utf8 = New-Object Text.UTF8Encoding($false, $true)
$outputDir = Join-Path $BatchDir 'outputs'
$queuePath = Join-Path $BatchDir 'queue.json'
$logPath = Join-Path $BatchDir 'runner.log'
function Read-Snapshot([string]$path, [IO.FileShare]$share) {
    $f = [IO.File]::Open($path, [IO.FileMode]::Open, [IO.FileAccess]::Read, $share)
    try {
        if ($f.Length -gt 8MB) { throw 'Input exceeds size limit.' }
        $m = New-Object IO.MemoryStream
        try { $f.CopyTo($m); return ,$m.ToArray() } finally { $m.Dispose() }
    } finally { $f.Dispose() }
}
function Digest([byte[]]$bytes) {
    $h = [Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($h.ComputeHash($bytes))).Replace('-', '') } finally { $h.Dispose() }
}
function Reject-Excluded([string]$value) {
    if ($value -match $excluded) { throw 'Excluded content rejected.' }
}
$excluded = '(?i)(?<![A-Za-z])anomal(?:y|ous)(?![A-Za-z])|アノマリー|\bshamblers?\b|\bfleshbeasts?\b|肉塊獣'
# Finite screening dictionary, not a proof of language; common Japanese shinjitai excluded where possible.
$simplified = '[艺协汉语龙门风云铁还继发说这为东乐书车长术实传录遗产历现过时样缝剂纹丝档仪组数净扫洁关处递辉护库义险质营场升叠条错异属认证灭复师药热优选达进众权仅临视络统踪杀敌伤坏运设须对获际劳层尔拥项连细伟夺疗责约惊挥费宝亲变动线态围团结务饰导码电蓝声灵兽绘块诊锤资报员链个们则并从应该让战军两开闭问间观测经级释业习惯杂计议验]'
$alias = '(?i:星塚|星墳|鉄の樹|鉄木|鍛冶場|白い冠|潮の環|空の標|還元群体|還元の群れ|継承領域|Star\s+Mound|Iron\s+Tree|White\s+Crown|Tide\s+Ring|Sky\s+Mark|Reduction\s+Swarms|Inheritance\s+Circle)'
$queueBytes = Read-Snapshot $queuePath ([IO.FileShare]::Read)
$queue = $utf8.GetString($queueBytes).TrimStart([char]0xfeff) | ConvertFrom-Json
$jobs = @{}; foreach ($job in $queue.Jobs) {
    if ($job.Id -notmatch '^[A-Za-z0-9_]+$' -or $jobs.ContainsKey($job.Id)) { throw 'Unsafe or duplicate job ID.' }
    $jobs[$job.Id] = $job
}
if ($jobs.Count -gt 450) { throw 'Queue exceeds 450 jobs.' }
# Log may be appended concurrently. Only complete lines containing the producer's OK record count.
$logBytes = Read-Snapshot $logPath ([IO.FileShare]::ReadWrite)
$log = $utf8.GetString($logBytes).TrimStart([char]0xfeff)
$completed = @{}
foreach ($m in [regex]::Matches($log, '(?m)^\[[^\r\n]+\] OK \[\d+/\d+\] ([A-Za-z0-9_]+) [^\r\n]* finish=([A-Za-z_]+)\r?\n')) { $completed[$m.Groups[1].Value] = $m.Groups[2].Value }
$results = New-Object 'System.Collections.Generic.List[object]'
$issues = New-Object 'System.Collections.Generic.List[object]'
$skipped = New-Object 'System.Collections.Generic.List[string]'
$candidates = New-Object 'System.Collections.Generic.List[object]'
$files = @(Get-ChildItem -LiteralPath $outputDir -File | Sort-Object Name)
foreach ($file in $files) {
    $id = [IO.Path]::GetFileNameWithoutExtension($file.Name)
    if ($file.Extension -ne '.md' -or -not $jobs.ContainsKey($id) -or -not $completed.ContainsKey($id) -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)) { $skipped.Add($file.Name + ' (unconfirmed/unsafe)'); continue }
    try { $bytes = Read-Snapshot $file.FullName ([IO.FileShare]::Read) } catch { $skipped.Add($file.Name + ' (busy/unreadable)'); continue }
    try { $body = $utf8.GetString($bytes).TrimStart([char]0xfeff) } catch { $skipped.Add($file.Name + ' (invalid UTF-8)'); continue }
    $head = [regex]::Match($body, '\A<!-- LOCAL TIER-3 UNVERIFIED DRAFT \| Job=([A-Za-z0-9_]+) \| Model=[^|\r\n]+ \| Finish=([A-Za-z_]+) \|[^\r\n]*-->')
    if (-not $head.Success -or $head.Groups[1].Value -cne $id -or $head.Groups[2].Value -cne $completed[$id]) { $skipped.Add($file.Name + ' (completion marker mismatch)'); continue }
    $finish = $head.Groups[2].Value
    $rejected = $false
    try { Reject-Excluded $body } catch { if ($_.Exception.Message -ne 'Excluded content rejected.') { throw }; $rejected = $true }
    $path = 'work/local-strata-batch5-20261215/outputs/' + $file.Name
    $gene = $jobs[$id].Category -eq 'gene_encyclopedia_300'
    $expected = if ($gene -and $id -match '^G\d{3}_(INH_Gene_[A-Za-z0-9_]+)$') { $Matches[1] } else { '' }
    $defs = @([regex]::Matches($body, '(?i)<defname\s*>\s*([^<\s]+)\s*</defname\s*>|(?:^|\n)\s*(?:\*\*)?defname(?:\*\*)?\s*[:：]\s*`?([A-Za-z0-9_]+)', 'Multiline') | ForEach-Object { if ($_.Groups[1].Success) { $_.Groups[1].Value } else { $_.Groups[2].Value } })
    $defStatus = if (-not $gene) { 'N/A' } elseif (-not $expected) { 'queue-invalid' } elseif ($defs.Count -eq 0) { 'missing' } elseif (@($defs | Where-Object { $_ -cne $expected }).Count) { 'mismatch' } else { 'match' }
    $ja = $body -match '(?im)<(?:JA|Japanese)\b|<(?:[A-Za-z]*Ja|[A-Za-z]*Japanese)>|\*\*(?:JA|Japanese|日本語)\s*[:：]?\*\*|^\s*#{1,6}\s*(?:JA|Japanese|日本語)\b'
    $en = $body -match '(?im)<(?:EN|English)\b|<(?:[A-Za-z]*En|[A-Za-z]*English)>|\*\*(?:EN|English|英語)\s*[:：]?\*\*|^\s*#{1,6}\s*(?:EN|English|英語)\b'
    $simpleCount = 0; $excludedCount = 0; $aliasCount = 0
    $lines = [regex]::Split($body, '\r?\n')
    for ($i=0; $i -lt $lines.Length; $i++) {
        foreach ($item in @(@('simplified',$simplified),@('excluded',$excluded),@('alias',$alias))) {
            $hits = [regex]::Matches($lines[$i], $item[1])
            if ($hits.Count -eq 0) { continue }
            switch ($item[0]) { 'simplified' { $simpleCount += $hits.Count } 'excluded' { $excludedCount += $hits.Count } 'alias' { $aliasCount += $hits.Count } }
            # Never reproduce prohibited content in the report.
            $detail = if ($item[0] -eq 'excluded') { 'REJECTED' } else { (@($hits | ForEach-Object { $_.Value + '@' + ($_.Index + 1) }) -join ', ') }
            $issues.Add([pscustomobject]@{Path=$path; Line=$i+1; Kind=$item[0]; Detail=$detail})
        }
    }
    $xmlState = 'none'; $fences = @([regex]::Matches($body, '(?is)```xml\s*\r?\n(.*?)```'))
    if ($body -match '(?i)```xml' -and $fences.Count -eq 0) { $xmlState = 'unclosed' }
    elseif ($fences.Count -gt 0) {
        $xmlState = 'valid'
        foreach ($fence in $fences) {
            $settings = New-Object System.Xml.XmlReaderSettings
            $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit; $settings.XmlResolver = $null
            $sr = New-Object IO.StringReader($fence.Groups[1].Value)
            try { $reader = [System.Xml.XmlReader]::Create($sr, $settings); try { while ($reader.Read()) {} } finally { $reader.Dispose() } } catch { $xmlState = 'invalid' } finally { $sr.Dispose() }
        }
    }
    $score = 0
    if (-not $gene -or $defStatus -eq 'match') { $score += 25 }
    if ($simpleCount -eq 0) { $score += 20 }
    if ($excludedCount -eq 0) { $score += 20 }
    if ($aliasCount -eq 0) { $score += 10 }
    if ($ja) { $score += 5 }; if ($en) { $score += 5 }
    if ($finish -eq 'stop') { $score += 10 }
    if ($xmlState -eq 'valid' -or $xmlState -eq 'none') { $score += 5 }
    $r = [pscustomobject]@{ Path=$path; Category=$jobs[$id].Category; Expected=$expected; Def=$defStatus; JA=$ja; EN=$en; Simple=$simpleCount; Excluded=$excludedCount; Alias=$aliasCount; Finish=$finish; Xml=$xmlState; Score=$score; Rejected=$rejected; Hash=(Digest $bytes) }
    $results.Add($r)
    if ($gene -and -not $rejected -and $score -eq 100 -and $xmlState -eq 'valid') {
        # Only closed, explicitly labelled Japanese description fields; never accept prohibited text.
        foreach ($m in [regex]::Matches($body, '(?is)<(?:descriptionJa|descriptionJapanese|JapaneseDescription)>\s*([^<>]{15,500}?)\s*</(?:descriptionJa|descriptionJapanese|JapaneseDescription)>')) {
            $sample = ($m.Groups[1].Value -replace '\s+', ' ').Trim()
            try { Reject-Excluded $sample } catch { continue }
            if ($sample -notmatch $simplified -and $sample -notmatch $alias -and $sample -notmatch '版本' -and $sample -match '[ぁ-ん]' -and $sample -notmatch '[A-Za-z]{2}') {
                $line = 1 + [regex]::Matches($body.Substring(0,$m.Index), "`n").Count
                $candidates.Add([pscustomobject]@{Path=$path; Line=$line; Text=$sample; Def=$expected}); break
            }
        }
    }
}
$sb = New-Object Text.StringBuilder
function Add-Line([string]$s) { [void]$sb.AppendLine($s) }
Add-Line '# Batch 5 ローカル草案の検疫（未検収）'
Add-Line ''
Add-Line ('監査 UTC: {0}; queue {1} 件、出力一覧 {2} 件、監査 {3} 件、保留 {4} 件。' -f [DateTime]::UtcNow.ToString('u'),$jobs.Count,$files.Count,$results.Count,$skipped.Count)
Add-Line ('queue SHA-256: `{0}`; runner.log 読取スナップショット SHA-256: `{1}`。' -f (Digest $queueBytes),(Digest $logBytes))
Add-Line '完了判定は改行済み OK 記録と草案先頭の Job / Finish 一致。共有読み取りで開けないファイルは保留。各行の SHA-256 は読み取ったバイト列の値で、監査後の同一性や古い OK に続く再生成を保証しない。length は生成終了済みでも内容が途中切れの可能性がある。'
Add-Line '採点（100点）：遺伝子の明示 defName がキューIDに完全一致 25（他カテゴリは対象外として25）、限定簡体字候補なし20、禁止対象なし20、限定別表記なし10、JA/ENマーカー各5、finish=stop 10、XMLが整形式またはXMLなし5。欠けた defName や不一致は0。点数は文章品質や実装仕様の正しさを保証しない。'
Add-Line '簡体字と別表記は限定辞書による候補で、誤検出・見逃しがある。EN/JAはマーカー検査で、各節の対訳や内容の完全性は未確認。遺伝子名はキューIDとの一致であり、実装定義・効果値との照合ではない。XMLは閉じた xml フェンスのみDTD禁止で構文検査する。禁止対象は検出位置のみ記録し、本文・候補への取り込みを例外で拒否する。'
Add-Line ('遺伝子 {0} 件（defName 一致 {1}、欠落 {2}、不一致 {3}）、簡体字候補 {4} ファイル、禁止対象 {5} ファイル、EN/JA 両マーカー {6} ファイル、length {7} ファイル、XML不正・未閉鎖 {8} ファイル。' -f @($results | Where-Object Category -eq 'gene_encyclopedia_300').Count,@($results | Where-Object Def -eq 'match').Count,@($results | Where-Object Def -eq 'missing').Count,@($results | Where-Object Def -eq 'mismatch').Count,@($results | Where-Object Simple -gt 0).Count,@($results | Where-Object Excluded -gt 0).Count,@($results | Where-Object { $_.JA -and $_.EN }).Count,@($results | Where-Object Finish -eq 'length').Count,@($results | Where-Object { $_.Xml -in @('invalid','unclosed') }).Count)
Add-Line ''; Add-Line '## 遺伝子解説サンプル候補（機械選別、要原本確認）'; Add-Line ''
Add-Line '100点・XML整形式・明示的な日本語説明欄のみから抽出。自然さ、対訳、効果値および正準名称は人手で要確認。該当がなければ無理に補わない。'
if (@($candidates | Where-Object Def -eq 'INH_Gene_Forge_H7_FieldAdaptation').Count -gt 0) { Add-Line 'G016の「第七階層」は対応する入力パケットの tier=Improved から確認できず、採用前に修正または根拠確認が必要。' }
if ($candidates.Count -eq 0) { Add-Line '基準を満たす抽出候補なし。' }
foreach ($c in $candidates) { Add-Line ('- `{0}:{1}` `{2}`: {3}' -f $c.Path,$c.Line,$c.Def,($c.Text -replace '\|','\|')) }
Add-Line ''; Add-Line '## 全監査結果'; Add-Line ''
Add-Line '| 草案 | 分類 | 点 | defName | JA/EN | 簡体字候補 | 禁止対象 | 別表記 | Finish | XML | SHA-256 |'
Add-Line '|---|---|---:|---|---|---:|---:|---:|---|---|---|'
foreach ($r in $results) { Add-Line ('| `{0}` | {1} | {2} | {3} | {4}/{5} | {6} | {7} | {8} | {9} | {10} | `{11}` |' -f $r.Path,$r.Category,$r.Score,$r.Def,[int]$r.JA,[int]$r.EN,$r.Simple,$r.Excluded,$r.Alias,$r.Finish,$r.Xml,$r.Hash) }
Add-Line ''; Add-Line '## 検出位置'; Add-Line ''
foreach ($item in $issues) { Add-Line ('- `{0}:{1}` {2}: {3}' -f $item.Path,$item.Line,$item.Kind,($item.Detail -replace '\|','\|')) }
Add-Line ''; Add-Line '## 保留'; Add-Line ''
if ($skipped.Count -eq 0) { Add-Line 'なし。' } else { foreach ($s in $skipped) { Add-Line ('- ' + $s) } }
Add-Line ''; Add-Line 'Tier 3 草案の静的検疫であり、ゲーム内挙動・製品採用・Tier 1 最終検収を示さない。使用量取得ツールは利用できず開始・終了とも欠測。'
$parent = Split-Path -Parent $ReportPath
if (-not (Test-Path -LiteralPath $parent)) { [void](New-Item -ItemType Directory -Path $parent -Force) }
[IO.File]::WriteAllText($ReportPath, $sb.ToString(), (New-Object Text.UTF8Encoding($true)))
Write-Output ('Audited {0}; skipped {1}; sample candidates {2}; report {3}' -f $results.Count,$skipped.Count,$candidates.Count,$ReportPath)
