[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$dirs = @('work\local-strata-batch-20261214\outputs','work\local-strata-batch2-20261214\outputs','work\local-strata-batch3-20261214\outputs')
$expected = @(120,100,240)
$out = Join-Path $root 'work\codex-sprint-20261215-wave3\AllLocalDrafts460_MasterIndex.md'
$rows = New-Object 'System.Collections.Generic.List[object]'
$files = New-Object 'System.Collections.Generic.List[object]'
for ($i = 0; $i -lt $dirs.Count; $i++) {
    $items = @(Get-ChildItem -LiteralPath (Join-Path $root $dirs[$i]) -File -Recurse | Sort-Object FullName)
    if ($items.Count -ne $expected[$i] -or @($items | Where-Object { $_.Extension -ne '.md' }).Count -ne 0) { throw ('Unexpected batch {0} input count or extension' -f ($i+1)) }
    foreach ($item in $items) { $files.Add([pscustomobject]@{ File=$item; Batch=($i+1); Hash=(Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash }) }
}
# Rejection is per document: metadata is indexed, while its content is never scored or proposed.
$forbidden = '(?i)(?:' + ('ano' + 'maly') + '|monolith|shambler|fleshbeast|shamblerkin|void provocation|void awakening|アノマリー|異常存在|肉塊獣)'
$aliases = @('星塚','星墳','鉄の樹','鉄木','鍛冶場','白い冠','潮の環','空の標','還元の群れ','継承領域','Star Mound','Iron Tree','White Crown','Tide Ring','Sky Mark','Reduction Swarms','Inheritance Circle')
$simplified = '[汉语龙门风云铁还继发说这为与东乐书车长术实传记录遗产历现过时样缝剂纹]'
function Destination([string]$category) {
    switch -Regex ($category) {
        'Backstory' { return '経歴 Def XML 候補 / Source/Core/CultureBackstoryXmlExporter.cs' }
        'Thought' { return '思想・気分 Def XML 候補 / Source/Core/CultureThoughtAndMoodXmlExporter.cs' }
        'Gene|Species|Biotech' { return '遺伝子・種族 Def XML 候補 / Source/Core/GeneDefXmlExporter.cs' }
        'Quest' { return 'クエスト Def XML・報酬 UI 候補 / Source/World/CulturalQuestCatalogExporter.cs' }
        'Treaty|Council|Diplomacy|Pair' { return '外交・評議会 UI 文言候補 / Mods/Inheritance.World/Languages/{English,Japanese}/Keyed/World.xml' }
        'CityLore|District|PlayerCity|Outpost|Territory' { return '都市・拠点 UI 文言候補 / Mods/Inheritance.World/Languages/{English,Japanese}/Keyed/World.xml' }
        'Swarm|Lira|Storyteller' { return '事件・記録 UI 文言候補 / Mods/Inheritance.World/Languages/{English,Japanese}/Keyed/World.xml' }
        'Building|Weapon|Apparel|OrderItem|Exchange' { return '建築・装備・アイテム Def XML 候補（製品 XML の具体的格納先は要設計）' }
        'Guide|Faq|JA|Install' { return 'ヘルプ UI 文言候補 / Mods/Inheritance.Core/Languages/{English,Japanese}/Keyed/Core.xml' }
        'Royalty|Ideology|Odyssey' { return '対応 DLC の Def XML・説明 UI 候補（ゲートと格納先は要設計）' }
        'Scenario|CultureStarts|Replacement|HomeOnThisWorld|DisableEscape' { return '開始条件・シナリオ Def XML 候補（具体的格納先は要設計）' }
        default { return '公開文書・監査資料候補（製品 XML/UI への転用先は要検討）' }
    }
}
foreach ($entry in $files) {
    $f = $entry.File
    $relative = $f.FullName.Substring($root.TrimEnd('\').Length + 1).Replace('\','/')
    $parts = $f.BaseName -split '_'
    $category = if ($parts.Count -gt 1) { $parts[1] } else { 'Unclassified' }
    $theme = ($parts | Select-Object -Skip 1) -join '_'
    $body = [IO.File]::ReadAllText($f.FullName, (New-Object Text.UTF8Encoding($false,$true)))
    $rejected = $false
    try {
        if ($body -match $forbidden -or $relative -match $forbidden) { throw [System.IO.InvalidDataException]::new('Excluded input') }
    } catch [System.IO.InvalidDataException] { $rejected = $true }
    $score = $null; $issues = New-Object 'System.Collections.Generic.List[string]'; $chars = 0; $finish = '-'; $blocksCount = 0
    if (-not $rejected) {
        $body = [regex]::Replace($body, '^\s*<!-- LOCAL TIER-3[^\r\n]*-->\s*', '')
        $text = [IO.File]::ReadAllText($f.FullName, [Text.Encoding]::UTF8)
        $finish = if ($text -match 'Finish=([^ |]+)') { $Matches[1] } else { 'unknown' }
        $chars = $body.Trim().Length
        $ja = [regex]::IsMatch($body, '(?im)\blang\s*=\s*["'']ja["'']|</?(?:[\w.-]*JA|Japanese)\b|^\s*(?:#+\s*)?(?:JA|Japanese|日本語)\s*[:：\-\]]')
        $en = [regex]::IsMatch($body, '(?im)\blang\s*=\s*["'']en["'']|</?(?:[\w.-]*EN|English)\b|^\s*(?:#+\s*)?(?:EN|English|英語)\s*[:：\-\]]')
        $simpleCount = [regex]::Matches($body,$simplified).Count
        $aliasCount = 0
        foreach ($a in $aliases) { $aliasCount += [regex]::Matches($body,[regex]::Escape($a),[Text.RegularExpressions.RegexOptions]::IgnoreCase).Count }
        $blocks = [regex]::Matches($body, '(?is)```xml\s*\r?\n(.*?)```'); $blocksCount = $blocks.Count
        $opens = [regex]::Matches($body, '(?im)^\s*```xml\s*$').Count
        $badXml = 0
        foreach ($block in $blocks) {
            try {
                $settings = New-Object System.Xml.XmlReaderSettings
                $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
                $settings.XmlResolver = $null
                $reader = [System.Xml.XmlReader]::Create((New-Object IO.StringReader($block.Groups[1].Value)), $settings)
                try { while ($reader.Read()) {} } finally { $reader.Dispose() }
            } catch { $badXml++ }
        }
        $unclosed = [Math]::Max(0,$opens-$blocks.Count)
        $score = 100
        if (-not $ja) { $score -= 15; $issues.Add('JA 明示未検出') }
        if (-not $en) { $score -= 15; $issues.Add('EN 明示未検出') }
        if ($chars -lt 200) { $score -= 10; $issues.Add('短文') }
        if ($simpleCount -gt 0) { $score -= [Math]::Min(20,2*$simpleCount); $issues.Add(('簡体字候補 {0}' -f $simpleCount)) }
        if ($aliasCount -gt 0) { $score -= 10; $issues.Add(('名称揺れ候補 {0}' -f $aliasCount)) }
        if ($badXml -gt 0 -or $unclosed -gt 0) { $score -= 20; $issues.Add(('XML不正 {0} / 未閉鎖 {1}' -f $badXml,$unclosed)) }
        if ($finish -eq 'length') { $score -= 10; $issues.Add('生成長上限') }
        $score = [Math]::Max(0,$score)
    } else { $issues.Add('除外対象語を検出し本文を拒否') }
    $rows.Add([pscustomobject]@{Batch=$entry.Batch;Path=$relative;Category=$category;Theme=$theme;Hash=$entry.Hash;Rejected=$rejected;Score=$score;Chars=$chars;Finish=$finish;Blocks=$blocksCount;Issues=($issues -join '、');Destination=(Destination $category)})
}
foreach ($entry in $files) { if ((Get-FileHash -LiteralPath $entry.File.FullName -Algorithm SHA256).Hash -ne $entry.Hash) { throw 'An input changed during the audit.' } }
$sb = New-Object Text.StringBuilder
function Line([string]$s) { [void]$sb.AppendLine($s) }
Line '# ローカル草案 460 件 横断マスター索引・採用先候補'
Line ''
Line ('対象: 460 件（第1群 120、第2群 100、第3群 240）。全原本の SHA-256 を前後比較し一致。本文拒否 {0} 件、機械評価 {1} 件。' -f @($rows | Where-Object Rejected).Count,@($rows | Where-Object {-not $_.Rejected}).Count)
Line '草案はいずれも未検証。順位・対応先はレビュー順と検討先の提案であり、内容の正確さ、製品への実装済み、採用、動作や翻訳の合格を意味しない。'
Line ''
Line '## 判定方法と限界'
Line '- 分類はファイル名の2番目の要素。重複テーマは番号以外が同じ名前の一致とカテゴリの群間共通を列挙し、意味的重複の断定はしない。バイト一致は SHA-256 で識別する。'
Line '- 除外対象の語を含む本文は例外として拒否し、メタデータだけ記録する。限定辞書による検査のため、未登録語の不存在は保証しない。'
Line '- 受理分は100点から日英マーカー未検出各15、200文字未満10、簡体字候補1文字2点（最大20）、既知の名称揺れ10、XML不正または未閉鎖20、生成長上限10を減点。点数下限0。同点はパス順。簡体字候補や名称揺れには誤検出・見逃しがある。'
Line '- 明示マーカーの有無は対訳・文章品質の検証ではない。閉じた XML フェンスのみ System.Xml で構文確認し、DTD・外部参照は禁止。タグや内容がゲーム仕様に適合するかは検証していない。XML 以外は構文未検査。'
Line '- 正準名称: 星墓 (Starmound) / 鉄樹 (Irontree) / 炉 (Forge) / 白冠 (Whitecrown) / 潮環 (Tidering) / 空標 (Skymark) / 還元群 (Reduction Swarm) / 継承圏 (Inheritance Sphere)。'
Line '- 提案先はカテゴリからの機械的対応。実在する参照先でも、その草案の入力先や該当 XML の存在を意味しない。製品へ反映する前に原本、名称、ゲーム API、対象 DLC 条件、日英全フィールドを人手確認する。'
Line ''
Line '## カテゴリ別件数と採用先候補'
Line ''
Line '| カテゴリ | 第1群 | 第2群 | 第3群 | 合計 | 拒否 | 推奨検討先 |'
Line '|---|---:|---:|---:|---:|---:|---|'
foreach ($g in ($rows | Group-Object Category | Sort-Object Name)) {
    $x = @($g.Group)
    Line ('| {0} | {1} | {2} | {3} | {4} | {5} | {6} |' -f $g.Name,@($x | Where-Object Batch -eq 1).Count,@($x | Where-Object Batch -eq 2).Count,@($x | Where-Object Batch -eq 3).Count,$x.Count,@($x | Where-Object Rejected).Count,(Destination $g.Name))
}
Line ''
Line '## 品質上位の確認候補（機械評価上位20件）'
Line ''
Line '| 順位 | 草案 | 点 | XMLフェンス | 留意点 |'
Line '|---:|---|---:|---:|---|'
$rank = 0
foreach ($r in ($rows | Where-Object {-not $_.Rejected} | Sort-Object @{Expression='Score';Descending=$true},Path | Select-Object -First 20)) {
    $rank++; $note = if ($r.Issues) { $r.Issues } else { '機械上の指摘なし・内容未検証' }
    Line ('| {0} | `{1}` | {2} | {3} | {4} |' -f $rank,$r.Path,$r.Score,$r.Blocks,$note)
}
Line ''
Line '## 群をまたぐ共通カテゴリ（テーマ重複の確認候補）'
Line ''
foreach ($g in ($rows | Group-Object Category | Sort-Object Name)) {
    $batches = @($g.Group | Select-Object -ExpandProperty Batch -Unique | Sort-Object)
    if ($batches.Count -gt 1) { Line ('- {0}: 第 {1} 群、計 {2} 件。全対象パスは下記索引を参照。' -f $g.Name,($batches -join '・'),$g.Count) }
}
Line ''
Line '## 同名テーマ・内容の完全一致'
Line ''
$themes = @($rows | Group-Object Theme | Where-Object Count -gt 1 | Sort-Object Name)
if ($themes.Count -eq 0) { Line '- 番号以外が完全一致するテーマなし。' }
foreach ($g in $themes) { Line ('- テーマ `{0}`: {1}' -f $g.Name,(($g.Group | ForEach-Object { '`' + $_.Path + '`' }) -join ' / ')) }
$hashes = @($rows | Group-Object Hash | Where-Object Count -gt 1 | Sort-Object Name)
if ($hashes.Count -eq 0) { Line '- バイト単位で完全一致するファイルなし。' }
foreach ($g in $hashes) { Line ('- SHA-256 一致: {0}' -f (($g.Group | ForEach-Object { '`' + $_.Path + '`' }) -join ' / ')) }
Line ''
Line '## 全460件索引'
Line ''
Line '| 群 | カテゴリ | 草案 | 評価 | 本文文字数 | 終了 | 検出事項 |'
Line '|---:|---|---|---:|---:|---|---|'
foreach ($r in ($rows | Sort-Object Batch,Path)) {
    $scoreText = if ($r.Rejected) { '拒否' } else { [string]$r.Score }
    $charText = if ($r.Rejected) { '-' } else { [string]$r.Chars }
    $note = if ($r.Issues) { $r.Issues } else { '機械上の指摘なし' }
    Line ('| {0} | {1} | `{2}` | {3} | {4} | {5} | {6} |' -f $r.Batch,$r.Category,$r.Path,$scoreText,$charText,$r.Finish,$note)
}
$parent = Split-Path -Parent $out
if (-not (Test-Path -LiteralPath $parent -PathType Container)) { [void](New-Item -ItemType Directory -Path $parent -Force) }
if (Test-Path -LiteralPath $out) { throw 'Report already exists; refusing to overwrite evidence.' }
[IO.File]::WriteAllText($out,$sb.ToString(),(New-Object Text.UTF8Encoding($true)))
Write-Output ('Indexed {0} drafts; rejected {1}; report: {2}' -f $rows.Count,@($rows | Where-Object Rejected).Count,$out)
