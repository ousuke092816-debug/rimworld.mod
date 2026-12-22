[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\Stage3TextChecks.ps1"
$root = Split-Path $PSScriptRoot
$out = "$root\work\stage3-lore-i18n-1219"
New-Item -ItemType Directory -Force $out | Out-Null
$manifest = "$PSScriptRoot\Stage3Lore300.tsv"
# Proper names and narrative voice were reviewed as a complete bilingual set.
# Pin that approval independently of BOM and platform line endings.
$lines = [IO.File]::ReadAllLines($manifest)
$sha = [Security.Cryptography.SHA256]::Create()
try {
    $bytes = [Text.Encoding]::UTF8.GetBytes(($lines -join "`n"))
    $digest = [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-','')
} finally { $sha.Dispose() }
if ($digest -ne '12abceab94f207f79c56c8aafdfc02cd58aba10c3bde0c7adf12dcc81627c350') {
    throw "Bilingual selections changed. Review names and prose before updating the digest ($digest)."
}
$inventory = @{}
$batchCount = @()
# Read drafts as text only, including markdown with incomplete XML examples.
foreach ($batch in 1..13) {
    $suffix = if ($batch -eq 1) { '' } else { "$batch" }
    $dirs = @(Get-ChildItem "$root\work\local-strata-batch$suffix-*" -Directory)
    if ($dirs.Count -ne 1) { throw "Batch $batch missing or ambiguous" }
    $files = @(Get-ChildItem $dirs[0].FullName -Filter *.md -File -Recurse)
    if (!$files.Count) { throw "No markdown in batch $batch" }
    $batchCount += $files.Count
    foreach ($f in $files) {
        $draft = [IO.File]::ReadAllText($f.FullName)
        if ($f.BaseName -notmatch '^([A-Z]+)(\d+)_') { continue }
        $id = $Matches[1] + [int]$Matches[2]
        $ref = "$batch/$id"
        if ($inventory.ContainsKey($ref)) { throw "Ambiguous ID $ref" }
        $inventory[$ref] = @{file=$f; valid=($draft -match 'LOCAL TIER-3' -and $draft.Contains($f.BaseName) -and $draft -match '[ぁ-ん]{2}')}
    }
}
# Editorial picks in display order, with bilingual rewrites. Never copy raw draft markup.
$src = @{CU=9; A=2; W=8; EV=9; TD=13; DI=9; CH=10; CR=11}
$category = @{CU='Flavor'; A='City'; W='City'; EV='City'; TD='Trade'; DI='Diplo'; CH='Lira'; CR='Craft'}
$counts=@{}
$rows=@()
$seen = New-Object 'Collections.Generic.HashSet[string]'
$trace=@('# Stage 3 出典台帳','','Batch 1〜13 の全 Markdown を読み込み、六文化の生活描写、24都市の対応、短く独立して読める題材を優先。反復、設定の衝突、翻訳残り、メタ文を避け、採用した主題を日英で再構成。原文の逐語引用ではない。生成が途中で切れた原稿も完結した題材だけを使用。','',
    "Batch 別件数 $($batchCount -join ' / ')、計 $(($batchCount | Measure-Object -Sum).Sum) 件。",
    "校閲台帳 SHA-256 $((Get-FileHash $manifest).Hash)",'','|Key|TSV 行|出典（作業ルート基準）|出典 SHA-256|','|---|---:|---|---|')
foreach ($line in $lines) {
    $id,$ja,$en,$extra=$line.Split("`t")
    if ($extra -or $id -cnotmatch '^([A-Z]+)\d+$') { throw "Malformed entry $id" }
    $prefix=$Matches[1]
    $cat=$category[$prefix]
    $item=$inventory["$($src[$prefix])/$id"]
    if (!$item.valid -or !$seen.Add($id)) { throw "Missing, invalid or duplicate source $id" }
    $counts[$cat]++
    $key='INH_Lore300_{0}_{1:000}' -f $cat,$counts[$cat]
    foreach ($v in $ja,$en) {
        Test-Stage3Text $v $key
        if (!$seen.Add($v) -or $v -match '([#*<>|`{}]|思考過程|以下に|承知しました|として回答|王国|帝国|共和国|連邦|公国|\b(think|AI|prompt|draft|kingdom|empire|republic)\b)') { throw "Unapproved text $key" }
    }
    if ($ja -notmatch '[ぁ-ん]' -or $ja -match '[a-z]' -or $en -cnotmatch '^[\x20-\x7e“”]+$' -or (Get-Stage3Slots $ja) -cne (Get-Stage3Slots $en)) { throw "Bad pair $key" }
    $rows += @{key=$key; JA=$ja; EN=$en}
    $file=$item.file
    $trace += "|$key|$($rows.Count)|$($file.FullName.Substring($root.Length+1))|$((Get-FileHash $file.FullName).Hash)|"
}
foreach ($cat in $category.Values) { if ($counts[$cat] -ne 50) { throw "Expected 50 $cat" } }
if ($rows.Count -ne 300) { throw 'Expected 300 pairs' }
foreach ($lang in 'Japanese','English') {
    $code = if ($lang -eq 'Japanese') {'JA'} else {'EN'}
    $path="$PSScriptRoot\ReviewedContent\Inheritance.World\Languages\$lang\Keyed\Stage3_CuratedLore300_$code.xml"
    $settings=New-Object System.Xml.XmlWriterSettings
    $settings.Indent=$true
    $settings.Encoding=New-Object Text.UTF8Encoding($false)
    $writer=[Xml.XmlWriter]::Create("$out\$code.xml",$settings)
    try {
        $writer.WriteStartElement('LanguageData')
        foreach ($row in $rows) { $writer.WriteElementString($row.key,$row[$code]) }
        $writer.WriteEndElement()
    } finally { $writer.Dispose() }
    $xml=Read-StagedXml "$out\$code.xml"
    if ($xml.DocumentElement.ChildNodes.Count -ne 300) { throw 'XML count' }
    foreach ($row in $rows) {
        if ($xml.DocumentElement[$row.key].InnerText -cne $row[$code]) { throw "Round trip $($row.key)" }
    }
    Copy-Item -LiteralPath "$out\$code.xml" -Destination $path -Force
}
[IO.File]::WriteAllLines("$out\Curated300Sources.md",[string[]]$trace)
Write-Output "Drafts=$(($batchCount | Measure-Object -Sum).Sum) categories=6x50 JA=300 EN=300"
