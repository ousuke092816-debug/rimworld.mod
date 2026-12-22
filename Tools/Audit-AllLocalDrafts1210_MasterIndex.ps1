[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$batchNames = @('local-strata-batch-20261214','local-strata-batch2-20261214','local-strata-batch3-20261214','local-strata-batch4-20261215','local-strata-batch5-20261215')
$report = Join-Path $root 'work\codex-sprint-20261216-wave5\AllLocalDrafts1210_MasterIndex.md'
$utf8 = New-Object Text.UTF8Encoding($false,$true)
$excluded = '(?i)(?<![A-Za-z])anomal(?:y|ous)(?![A-Za-z])|アノマリー|異常存在|\bmonoliths?\b|\bshamblers?\b|\bshamblerkin\b|\bfleshbeasts?\b|肉塊獣|void provocation|void awakening'
$simple = '[艺协汉语龙门风云铁还继发说这为东乐书车长术实传录遗产历现过时样缝剂纹丝档仪组数净扫洁关处递辉护库义险质营场升叠条错属认证灭复师药热优选达进众权仅临视络统踪杀敌伤坏运设须对获际劳层尔拥项连细伟夺疗责约惊挥费宝亲变线态围团结务饰导码电蓝声灵兽绘块诊锤资报员链个们则并从应该让战军两开闭问间观测经级释业习惯杂计议验]'
$garbled = '�|Ã.|Â.|â(?:€|€™|€œ)|(?:縺|繧|繝|螟|譁|險|蜃|髢|驛|邯|蝨|蠕|讀|莠|蟇|蟄|縲){2,}'
$alias = '(?i:星塚|星墳|鉄の樹|鉄木|鍛冶場|白い冠|潮の環|空の標|還元群体|還元の群れ|継承領域|Star\s+Mound|Iron\s+Tree|White\s+Crown|Tide\s+Ring|Sky\s+Mark|Reduction\s+Swarms|Inheritance\s+Circle)'
function Read-Bytes([string]$path) {
    $stream = [IO.File]::Open($path,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::ReadWrite)
    try { if ($stream.Length -gt 16MB) { throw 'Input too large' }; $mem = New-Object IO.MemoryStream; try { $stream.CopyTo($mem); return ,$mem.ToArray() } finally { $mem.Dispose() } } finally { $stream.Dispose() }
}
function Hash-Bytes([byte[]]$bytes) { $h = [Security.Cryptography.SHA256]::Create(); try { return ([BitConverter]::ToString($h.ComputeHash($bytes))).Replace('-','') } finally { $h.Dispose() } }
function Reject-Excluded([string]$value) { if ($value -match $excluded) { throw [IO.InvalidDataException]::new('Excluded input rejected') } }
function Family([string]$category) {
    switch -Regex ($category) {
        'gazette|chronicle|art_tale' { return '新聞・年代記' }
        'intrigue|betrayal|diplomacy|treaty|council|war|royalty' { return '外交・戦争・謀略' }
        'occupation|evacuation|city|district|traveler|guest|territory|siege' { return '都市・地区・訪問' }
        'outpost|delegated|crisis' { return '委任拠点・危機' }
        'swarm' { return '還元群' }
        'home|victory|legacy|space' { return 'この星の家・継承' }
        'gene|species|xenotype|biotech|hair' { return '遺伝子・種族・髪型' }
        'architecture|weapon|apparel|order|exchange|recipe|research|building|xml|balance' { return '建築・装備・研究' }
        'guide|codex|release|audit' { return 'ガイド・図鑑・資料' }
        'quest|scenario|storyteller|replacement|world-design' { return '事件・依頼・シナリオ' }
        'backstory|thought|ideology|persona|dialogue' { return '人物・思想・会話' }
        default { return 'その他・分類確認' }
    }
}
$rows = New-Object 'System.Collections.Generic.List[object]'
$issues = New-Object 'System.Collections.Generic.List[object]'
$missing = New-Object 'System.Collections.Generic.List[object]'
$batchInfo = New-Object 'System.Collections.Generic.List[object]'
for ($b=0; $b -lt $batchNames.Count; $b++) {
    $dir = Join-Path (Join-Path $root 'work') $batchNames[$b]
    $qb = Read-Bytes (Join-Path $dir 'queue.json'); $lb = Read-Bytes (Join-Path $dir 'runner.log')
    $queue = $utf8.GetString($qb).TrimStart([char]0xfeff) | ConvertFrom-Json
    $log = $utf8.GetString($lb).TrimStart([char]0xfeff)
    $jobs = @{}; foreach ($job in $queue.Jobs) { if ($job.Id -notmatch '^[A-Za-z0-9_]+$' -or $jobs.ContainsKey($job.Id)) { throw 'Unsafe or duplicate queue ID' }; $jobs[$job.Id] = $job }
    $completed = @{}; foreach ($m in [regex]::Matches($log,'(?m)^\[[^\r\n]+\] OK \[\d+/\d+\] ([A-Za-z0-9_]+) [^\r\n]* finish=([A-Za-z_]+)\r?\n')) { $completed[$m.Groups[1].Value] = $m.Groups[2].Value }
    $dirOut = Join-Path $dir 'outputs'
    if ((Get-Item -LiteralPath $dirOut).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Reparse-point output directory rejected' }
    $files = @(Get-ChildItem -LiteralPath $dirOut -File -Recurse | Sort-Object FullName)
    $seen = @{}
    foreach ($f in $files) {
        $path = $f.FullName.Substring($root.TrimEnd('\').Length+1).Replace('\','/')
        $id = $f.BaseName; $category = if ($jobs.ContainsKey($id)) { [string]$jobs[$id].Category } else { 'unknown' }
        $family = Family $category; $state = '未確認'; $finish = '-'; $score = $null; $xml = '-'; $hash = '-'; $flags = New-Object 'System.Collections.Generic.List[string]'
        if ($f.Extension -ne '.md' -or ($f.Attributes -band [IO.FileAttributes]::ReparsePoint) -or -not $jobs.ContainsKey($id) -or $seen.ContainsKey($id)) { $flags.Add('形式・ID・パス未確認') }
        else {
            $seen[$id] = $true
            try {
                $bytes = Read-Bytes $f.FullName; $hash = Hash-Bytes $bytes; $body = $utf8.GetString($bytes).TrimStart([char]0xfeff)
                $header = [regex]::Match($body,'\A<!-- LOCAL TIER-3 UNVERIFIED DRAFT \| Job=([A-Za-z0-9_]+) \| Model=[^|\r\n]+ \| Finish=([A-Za-z_]+) \|[^\r\n]*-->')
                if ([string]::IsNullOrWhiteSpace($body)) { $state = '空出力'; $flags.Add('ファイルが空') }
                elseif (-not $header.Success -or $header.Groups[1].Value -cne $id -or -not $completed.ContainsKey($id) -or $header.Groups[2].Value -cne $completed[$id]) { $flags.Add('完了記録・ヘッダー不一致') }
                else {
                    $finish = $header.Groups[2].Value
                    try { Reject-Excluded ($path + "`n" + $body); $state = '監査' } catch [IO.InvalidDataException] { $state = '拒否'; $flags.Add('除外語'); $issues.Add([pscustomobject]@{Path=$path;Line='-';Kind='除外語';Detail='本文全体を拒否'}) }
                    if ($state -eq '監査' -and [string]::IsNullOrWhiteSpace($body.Substring($header.Length))) { $state = '空出力'; $flags.Add('ヘッダー以降が空') }
                    if ($state -eq '監査') {
                        $lines = [regex]::Split($body,'\r?\n'); $counts = @{簡体字=0;文字化け=0;名称揺れ=0}
                        for ($i=0; $i -lt $lines.Length; $i++) {
                            foreach ($spec in @(@('簡体字',$simple),@('文字化け',$garbled),@('名称揺れ',$alias))) {
                                $hits = [regex]::Matches($lines[$i],$spec[1]); if ($hits.Count -gt 0) { $counts[$spec[0]] += $hits.Count; $issues.Add([pscustomobject]@{Path=$path;Line=($i+1);Kind=$spec[0];Detail=(($hits | ForEach-Object { $_.Value + '@' + ($_.Index+1) }) -join ', ')}) }
                            }
                        }
                        foreach ($key in @('簡体字','文字化け','名称揺れ')) { if ($counts[$key] -gt 0) { $flags.Add(('{0}候補 {1}' -f $key,$counts[$key])) } }
                        $blocks = @([regex]::Matches($body,'(?is)```xml[ \t]*\r?\n(.*?)```'))
                        $opens = [regex]::Matches($body,'(?im)^\s*```xml\s*$').Count
                        $xml = if ($opens -gt $blocks.Count) { '未閉鎖' } elseif ($blocks.Count -eq 0) { 'なし' } else { '整形式' }
                        foreach ($block in $blocks) {
                            $settings = New-Object System.Xml.XmlReaderSettings; $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit; $settings.XmlResolver = $null
                            $sr = New-Object IO.StringReader($block.Groups[1].Value)
                            try { $reader = [System.Xml.XmlReader]::Create($sr,$settings); try { while ($reader.Read()) {} } finally { $reader.Dispose() } } catch { $xml = '不正' } finally { $sr.Dispose() }
                        }
                        if ($xml -in @('未閉鎖','不正')) { $flags.Add(('XML {0}' -f $xml)) }
                        $ja = $body -match '(?im)<(?:JA|Japanese|[A-Za-z]+Ja)\b|\b(?:lang|locale)\s*=\s*["'']ja["'']|^\s*(?:#+\s*|\*\*)?(?:JA|Japanese|日本語)\s*[:：\-*]'
                        $en = $body -match '(?im)<(?:EN|English|[A-Za-z]+En)\b|\b(?:lang|locale)\s*=\s*["'']en["'']|^\s*(?:#+\s*|\*\*)?(?:EN|English|英語)\s*[:：\-*]'
                        $score = 100; if (-not $ja) { $score -= 10; $flags.Add('JA明示なし') }; if (-not $en) { $score -= 10; $flags.Add('EN明示なし') }
                        if ($counts['簡体字'] -gt 0) { $score -= 20 }; if ($counts['文字化け'] -gt 0) { $score -= 25 }; if ($counts['名称揺れ'] -gt 0) { $score -= 10 }
                        if ($xml -in @('未閉鎖','不正')) { $score -= 20 }; if ($finish -ne 'stop') { $score -= 15; $flags.Add('完結未確認') }; if ($body.Length -lt 200) { $score -= 10; $flags.Add('短文') }; $score = [Math]::Max(0,$score)
                    }
                }
                if ((Hash-Bytes (Read-Bytes $f.FullName)) -ne $hash) { $state = '未確認'; $score = $null; $flags.Add('読取中に変更') }
            } catch [Text.DecoderFallbackException] { $state = '未確認'; $flags.Add('UTF-8不正'); $issues.Add([pscustomobject]@{Path=$path;Line='-';Kind='文字化け';Detail='UTF-8不正'}) }
            catch { $state = '未確認'; $score = $null; $flags.Add('読取不可'); }
        }
        $rows.Add([pscustomobject]@{Batch=($b+1);Path=$path;Id=$id;Category=$category;Family=$family;State=$state;Score=$score;Finish=$finish;Xml=$xml;Flags=($flags -join '、');Hash=$hash})
    }
    foreach ($id in ($jobs.Keys | Sort-Object)) { if (-not $seen.ContainsKey($id)) { $missing.Add([pscustomobject]@{Batch=($b+1);Id=$id;Category=$jobs[$id].Category}) } }
    if ($jobs.Count -ne @(120,100,240,300,450)[$b]) { throw 'Unexpected queue size' }
    $batchInfo.Add([pscustomobject]@{Name=$batchNames[$b];Queue=$jobs.Count;Files=$files.Count;QueueHash=(Hash-Bytes $qb);LogHash=(Hash-Bytes $lb)})
}
$sb = New-Object Text.StringBuilder
function Line([string]$s) { [void]$sb.AppendLine($s) }
function Escape([string]$s) { return ($s -replace '\|','\|' -replace '[\r\n]',' ') }
Line '# ローカル草案 1,210 件 マスター索引・監査'; Line ''
Line ('UTC {0} の読取スナップショット。queue {1} 件、発見ファイル {2} 件、監査 {3} 件、除外語による拒否 {4} 件、未確認 {5} 件、未出力 {6} 件。' -f [DateTime]::UtcNow.ToString('u'),(($batchInfo | Measure-Object Queue -Sum).Sum),$rows.Count,@($rows | Where-Object State -eq '監査').Count,@($rows | Where-Object State -eq '拒否').Count,@($rows | Where-Object State -eq '未確認').Count,$missing.Count)
Line '稼働中の生成と並行した時点別スナップショット。queue・ログを先に読み、その後に出力一覧を取得するため、途中で完成したファイルは未確認になりうる。再実行で更新可能。原本は読み取り専用。各行の SHA-256 は読取バイト列、再読取一致は同時変更の完全な防止を意味しない。'
Line ('空出力（ヘッダー以降が空白のみ） {0} 件。' -f @($rows | Where-Object State -eq '空出力').Count)
Line '順位は機械的な確認優先度であり、最優良の意味的保証・採用・翻訳やゲーム仕様の合格を示さない。原文と対象 UI を人手確認する。'
Line '除外語の検出時は例外で本文全体を拒否し、本文を掲載・順位付けしない。辞書は限定的で漏れがありうる。簡体字・文字化け・名称揺れもヒューリスティックで誤検出と見逃しがある。'
Line '採点は100点から JA/EN マーカーなし各10、簡体字候補20、文字化け候補25、名称揺れ10、XML不正または未閉鎖20、finishがstop以外15、200文字未満10を減点し下限0。明示マーカーは対訳品質を保証しない。閉じた XML フェンスだけを System.Xml で DTD 禁止・外部参照無効の構文確認、ゲーム仕様は未確認。'
Line ('簡体字候補 {0} 件、文字化け候補（不正UTF-8を含む） {1} 件、名称揺れ候補 {2} 件。これらは重複する。除外語で拒否した本文は他の検査を行わないため、これらの数には含まれない。' -f @($rows | Where-Object Flags -match '簡体字').Count,@($rows | Where-Object Flags -match '文字化け|UTF-8').Count,@($rows | Where-Object Flags -match '名称揺れ').Count)
Line '正準名称: 星墓 (Starmound) / 鉄樹 (Irontree) / 炉 (Forge) / 白冠 (Whitecrown) / 潮環 (Tidering) / 空標 (Skymark) / 還元群 (Reduction Swarm) / 継承圏 (Inheritance Sphere) / リラ・継ぎ手 (Lira, the Inheritor) / この星の家 (Home on This World)。'; Line ''
Line '## バッチと入力スナップショット'; Line ''; Line '| 群 | queue | 出力 | queue SHA-256 | log SHA-256 |'; Line '|---|---:|---:|---|---|'
foreach ($x in $batchInfo) { Line ('| {0} | {1} | {2} | `{3}` | `{4}` |' -f $x.Name,$x.Queue,$x.Files,$x.QueueHash,$x.LogHash) }
Line ''; $top = @($rows | Where-Object State -eq '監査' | Sort-Object @{Expression='Score';Descending=$true},Path | Select-Object -First 100)
Line ('## 採用検討候補 Top {0}（全体順位を系統別に表示）' -f $top.Count); Line ''; Line '空出力・拒否・未確認を除き全体の点数順、同点はパス順。要原文確認であり低い点や検出ありのものも含みうる。'; Line ''
foreach ($g in ($top | Group-Object Family | Sort-Object Name)) {
    Line ('### {0}（Top 100 中 {1} 件）' -f $g.Name,$g.Count); Line ''; Line '| 系統内順位 | 草案 | 分類 | 点 | 留意点 |'; Line '|---:|---|---|---:|---|'; $rank=0
    foreach ($r in ($g.Group | Sort-Object @{Expression='Score';Descending=$true},Path)) { $rank++; Line ('| {0} | `{1}` | {2} | {3} | {4} |' -f $rank,(Escape $r.Path),(Escape $r.Category),$r.Score,(Escape $r.Flags)) }; Line ''
}
Line '## 全系統の上位100件'; Line ''; Line '| 順位 | 系統 | 草案 | 点 | 留意点 |'; Line '|---:|---|---|---:|---|'; $rank=0
foreach ($r in $top) { $rank++; Line ('| {0} | {1} | `{2}` | {3} | {4} |' -f $rank,$r.Family,(Escape $r.Path),$r.Score,(Escape $r.Flags)) }
Line ''; Line '## 全出力索引'; Line ''; Line '| 群 | 草案 | 分類 | 系統 | 状態 | 点 | 終了 | XML | 検出 | SHA-256 |'; Line '|---:|---|---|---|---|---:|---|---|---|---|'
foreach ($r in $rows) { Line ('| {0} | `{1}` | {2} | {3} | {4} | {5} | {6} | {7} | {8} | `{9}` |' -f $r.Batch,(Escape $r.Path),(Escape $r.Category),$r.Family,$r.State,$r.Score,$r.Finish,$r.Xml,(Escape $r.Flags),$r.Hash) }
Line ''; Line '## 検出位置'; Line ''; Line '除外語は本文を記録しない。その他は候補の一致文字と1始まりの行・列。'; Line ''
foreach ($x in $issues) { Line ('- `{0}:{1}` {2}: {3}' -f (Escape $x.Path),$x.Line,$x.Kind,(Escape $x.Detail)) }
Line ''; Line '## 未出力ジョブ'; Line ''
if ($missing.Count -eq 0) { Line 'なし。' } else { foreach ($x in $missing) { Line ('- 第{0}群 `{1}` ({2})' -f $x.Batch,(Escape $x.Id),(Escape $x.Category)) } }
$parent = Split-Path -Parent $report; if (-not (Test-Path -LiteralPath $parent)) { [void](New-Item -ItemType Directory -Path $parent -Force) }
if (Test-Path -LiteralPath $report) {
    $archive = Join-Path $parent ('AllLocalDrafts1210_MasterIndex-snapshot-{0}-{1}.md' -f [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ'),[Guid]::NewGuid().ToString('N'))
    [IO.File]::Copy($report,$archive,$false)
}
[IO.File]::WriteAllText($report,$sb.ToString(),(New-Object Text.UTF8Encoding($true)))
Write-Output ('Indexed {0}; rejected {1}; unconfirmed {2}; missing {3}; report {4}' -f $rows.Count,@($rows | Where-Object State -eq '拒否').Count,@($rows | Where-Object State -eq '未確認').Count,$missing.Count,$report)
