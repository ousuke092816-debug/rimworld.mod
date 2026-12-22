[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$inputDir = Join-Path $root 'work\local-strata-batch4-20261215\outputs'
$report = Join-Path $root 'work\codex-sprint-20261215-wave4\LocalDraftsBatch4_300_AuditReport.md'
$utf8 = New-Object System.Text.UTF8Encoding($false, $true)
$files = @(Get-ChildItem -LiteralPath $inputDir -File | Sort-Object Name)
if ($files.Count -ne 300 -or @($files | Where-Object Extension -ne '.md').Count -ne 0) { throw 'Expected exactly 300 Markdown files.' }
if (Test-Path -LiteralPath $report) { throw 'Report already exists; preserve existing evidence.' }

# These finite dictionaries flag evidence; absence of a match is not proof of correctness.
# Limit single-character flags to relatively diagnostic forms. Shared Japanese kanji cannot be classified mechanically.
$simplified = '[这为说还发长时过对进们与从实开关门东应样边种级认让规动务产汉语简习爱构队战处变换确无据设响备际闻场广将问点线选择达连运观谢泽见增编码携纤维钝证统领续断调积敌伤复属资源负责输传记议响补给护预应测显虽让护晓须图墙云网联终结击坚垒劳师历压质农矿铁树众紧张虑坚计败]' 
$badNames = '(?i)\b(?:Star\s+Mound|Iron\s+Tree|White\s+Crown|Tide\s+Ring|Sky\s+Mark|Inheritance\s+Circle|Reduction\s+Swarmers|The\s+Inheritor\s+Lira)\b|潮衡|遠標|継ぎ手リラ|星塚|鉄木|白王冠|還元スウォーム'
$excluded = '(?i)(?<![A-Za-z])Anomaly(?![A-Za-z])|アノマリー'
$rows = New-Object 'System.Collections.Generic.List[object]'
$candidates = New-Object 'System.Collections.Generic.List[object]'
$seen = @{}
foreach ($file in $files) {
    $before = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $raw = $utf8.GetString([System.IO.File]::ReadAllBytes($file.FullName))
    $issues = New-Object 'System.Collections.Generic.List[string]'
    $forbidden = $false
    try { if ($raw -match $excluded) { throw 'Excluded DLC detected in input.' } } catch { $forbidden = $true; $issues.Add('除外DLC検出・拒否') }
    $bad = @([regex]::Matches($raw, $badNames) | ForEach-Object { $_.Value } | Sort-Object -Unique)
    $zh = @([regex]::Matches($raw, $simplified) | ForEach-Object { $_.Value } | Sort-Object -Unique)
    if ($bad.Count) { $issues.Add('名称要確認:' + ($bad -join ',')) }
    if ($zh.Count) { $issues.Add('簡体字候補:' + ($zh -join ',')) }
    $hasEn = $raw -match '(?im)(<EN(?:\s|>)|\b(?:lang|locale)="en"|<[\w]+_en>|^\s*#{1,6}\s*(?:English|EN\b)|ENGLISH EDITION)'
    $hasJa = $raw -match '(?im)(<JA(?:\s|>)|\b(?:lang|locale)="ja"|<[\w]+_ja>|^\s*#{1,6}\s*(?:Japanese|JA\b|日本語)|日本語版)'
    if (-not $hasEn -or -not $hasJa) { $issues.Add('EN/JA構造不足または未認識') }
    $truncated = $raw -match 'Finish=length'
    if ($truncated) { $issues.Add('生成長上限・途中切れ疑い') }
    $xmlBlocks = @([regex]::Matches($raw, '(?s)```xml\s*\r?\n(.*?)```'))
    $xmlStart = $raw -match '(?m)^```xml\s*$'
    $xmlInvalid = $false
    if ($xmlStart -and $xmlBlocks.Count -eq 0) { $xmlInvalid = $true; $issues.Add('XMLコードブロック未完') }
    foreach ($block in $xmlBlocks) {
        try {
            $settings = New-Object System.Xml.XmlReaderSettings
            $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
            $settings.XmlResolver = $null
            $sr = New-Object System.IO.StringReader($block.Groups[1].Value)
            try { $reader = [System.Xml.XmlReader]::Create($sr, $settings); try { while ($reader.Read()) {} } finally { $reader.Dispose() } } finally { $sr.Dispose() }
        } catch { $xmlInvalid = $true; $issues.Add('XML不正またはDTD拒否') }
    }
    $latinMixed = $raw -match '(?m)[\p{IsHiragana}\p{IsKatakana}\p{IsCJKUnifiedIdeographs}][^\r\n<>]{0,80}\s[a-zA-Z]{4,}\s[^\r\n<>]{0,80}[\p{IsHiragana}\p{IsKatakana}\p{IsCJKUnifiedIdeographs}]'
    if ($latinMixed) { $issues.Add('日英混在候補') }
    $len = $raw.Length
    if ($len -lt 200 -or $len -gt 30000) { $issues.Add('文字数範囲外') }
    $score = 25 + 25 + 20 + 20 + 10
    if ($bad.Count) { $score -= 25 }; if ($zh.Count) { $score -= 25 }; if ($forbidden) { $score -= 20 }
    if (-not $hasEn -or -not $hasJa -or $xmlInvalid) { $score -= 20 } elseif ($latinMixed) { $score -= 10 }
    if ($truncated -or $len -lt 200 -or $len -gt 30000) { $score -= 10 }
    $rows.Add([pscustomobject]@{ Name=$file.Name; Score=$score; Length=$len; Issues=($issues -join ' / '); Hash=$before; Forbidden=$forbidden; Zh=($zh.Count -gt 0); Bad=($bad.Count -gt 0); EnJa=($hasEn -and $hasJa); Truncated=$truncated; XmlInvalid=$xmlInvalid; Mixed=$latinMixed })
    # Single complete Japanese sentences only; no cross-language alignment is inferred.
    if (-not $forbidden) {
        $lines = $raw -split '\r?\n'
        for ($i = 0; $i -lt $lines.Count; $i++) {
            $line = $lines[$i].Trim()
            if ($line -match '^\s*(?:<!--|#|\||```|<\?|</|[-*]\s|\d+[.)])') { continue }
            $line = [regex]::Replace($line, '^\s*<[A-Za-z][^>]*>', '')
            $line = [regex]::Replace($line, '</[A-Za-z][^>]*>\s*$', '')
            foreach ($match in [regex]::Matches($line, '[^。！？!?<>\r\n]{8,120}[。！？]')) {
                $phrase = $match.Value.Trim(' ', '　', '「', '」', '>', '*', '"', '“', '”')
                if ($phrase -match '[A-Za-z0-9０-９{}\[\]<>/\\=|#*`]' -or $phrase -match $simplified -or $phrase -match $badNames -or $phrase -match $excluded -or $phrase -match '[\p{IsHangulSyllables}]' -or $phrase -notmatch '[\p{IsHiragana}\p{IsKatakana}]' -or $phrase -match '^(?:本文|見出し|選択肢|結果|注記|第[一二三四五六七八九十]|以下|・)') { continue }
                if ($seen.ContainsKey($phrase)) { continue }; $seen[$phrase] = $true
                $candidates.Add([pscustomobject]@{ Text=$phrase; File=$file.Name; Line=($i+1); Score=$score })
            }
        }
    }
    $after = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    if ($before -ne $after) { throw ('Input changed while reading: ' + $file.Name) }
}
$out = New-Object 'System.Collections.Generic.List[string]'
$out.Add('# Batch 4 ローカル草案 300件 自動検疫レポート')
$out.Add('')
$out.Add('原本: `work/local-strata-batch4-20261215/outputs`。各ファイルを読み取り前後に SHA-256 照合。本文・原本は変更しない。')
$out.Add('採点: 名称25、簡体字候補なし25、除外DLCなし20、EN/JA構造20、文字数10。名称・簡体字は有限の検出語のみ、除外DLCは該当ファイルを例外で拒否して候補から除外。EN/JAは標識の検出であり対応関係や翻訳品質の証明ではない。XMLが不正・未完なら構造を0点、混在候補は構造を10点減点。長さは全文UTF-16文字数200〜30000、生成長上限の場合も0点。')
$out.Add('正準対照: 星墓 / Starmound、鉄樹 / Irontree、炉 / Forge、白冠 / Whitecrown、潮環 / Tidering、空標 / Skymark、還元群 / Reduction Swarm、継承圏 / Inheritance Sphere、リラ・継ぎ手 / Lira, the Inheritor、この星の家 / Home on This World。')
$out.Add('簡体字は日本語と字形を共有する字があり、有限字表の一致は疑い、一致なしもゼロの証明ではない。名称表も未知の誤表記を検出できない。機械点は内容・ゲーム仕様・翻訳・正準性の承認ではない。')
$out.Add('')
$out.Add('## 統計')
$out.Add(('- 件数: {0}; 平均点: {1:N1}; 最小/最大: {2}/{3}' -f $rows.Count, (($rows | Measure-Object Score -Average).Average), (($rows | Measure-Object Score -Minimum).Minimum), (($rows | Measure-Object Score -Maximum).Maximum)))
foreach ($item in @(@('名称要確認','Bad'),@('簡体字候補','Zh'),@('除外DLC拒否','Forbidden'),@('EN/JA標識両方','EnJa'),@('長さ上限','Truncated'),@('XML不正または未完','XmlInvalid'),@('日英混在候補','Mixed'))) {
    $n = @($rows | Where-Object { $_.($item[1]) }).Count
    $out.Add(('- {0}: {1}件' -f $item[0], $n))
}
$out.Add('- 点数分布:')
foreach ($group in @($rows | Group-Object Score | Sort-Object { [int]$_.Name } -Descending)) { $out.Add(('  - {0}点: {1}件' -f $group.Name,$group.Count)) }
$out.Add('')
$out.Add('## 要清掃・全件台帳')
$out.Add('検出なしも未検出を意味する。SHA-256 は入力同一性の照合用。')
$out.Add('')
$out.Add('| ファイル | 点 | 文字数 | 検出事項 | SHA-256 |')
$out.Add('|---|---:|---:|---|---|')
foreach ($row in $rows) { $issue = if ($row.Issues) { $row.Issues } else { '機械検出なし・要人手確認' }; $out.Add(('| {0} | {1} | {2} | {3} | `{4}` |' -f $row.Name,$row.Score,$row.Length,$issue,$row.Hash)) }
$out.Add('')
$out.Add('## 抽出上位60候補（自動選別・要原文確認）')
$out.Add('単独の日本語完結文を抽出。順位は元ファイル点の降順、同点はファイル名と行番号順。1ファイル最大2文。英訳との対応、自然さ、文脈、正準名称、ゲーム仕様は未検証のため、即採用を保証しない。途切れた草案からの部分抽出を含む。')
$out.Add('')
$perFile = @{}
$top = @($candidates | Sort-Object @{Expression='Score';Descending=$true}, File, Line | Where-Object { if (-not $perFile.ContainsKey($_.File)) { $perFile[$_.File] = 0 }; if ($perFile[$_.File] -ge 2) { return $false }; $perFile[$_.File]++; return $true } | Select-Object -First 60)
for ($i=0; $i -lt $top.Count; $i++) { $c=$top[$i]; $out.Add(('{0}. {1} — `{2}:{3}`（元ファイル {4}点）' -f ($i+1), $c.Text, $c.File, $c.Line, $c.Score)) }
$out.Add('')
$out.Add(('抽出可能候補: {0}件、掲載: {1}件。' -f $candidates.Count,$top.Count))
[System.IO.File]::WriteAllLines($report, $out, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ('Audited {0} files; candidates {1}; listed {2}; report {3}' -f $rows.Count,$candidates.Count,$top.Count,$report)
