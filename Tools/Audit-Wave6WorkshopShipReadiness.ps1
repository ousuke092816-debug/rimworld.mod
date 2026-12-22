[CmdletBinding()]
param(
    [string]$DocsPath,
    [string]$StagePath,
    [string]$ReportPath
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
Add-Type -AssemblyName System.Drawing
$utf8 = New-Object System.Text.UTF8Encoding($false, $true)
$checks = New-Object 'System.Collections.Generic.List[object]'
$inputs = New-Object 'System.Collections.Generic.List[object]'
$accepted = @{}
$root = Split-Path $PSScriptRoot -Parent
if (-not $DocsPath) { $DocsPath = Join-Path $root 'Docs\Release' }
if (-not $StagePath) { $StagePath = Join-Path $root 'work\staging-mods-175036' }
if (-not $ReportPath) { $ReportPath = Join-Path $root 'work\codex-sprint-20261216-wave6\276a-WorkshopShipReadiness.md' }
$reportDir = [IO.Path]::GetFullPath((Join-Path $root 'work\codex-sprint-20261216-wave6')).TrimEnd('\') + '\'
$reportFull = [IO.Path]::GetFullPath($ReportPath)
if (-not $reportFull.StartsWith($reportDir, [StringComparison]::OrdinalIgnoreCase) -or [IO.Path]::GetExtension($reportFull) -ne '.md') { throw 'Report must be a Markdown file directly under the Wave 6 work directory.' }
if ((Split-Path $reportFull -Parent).TrimEnd('\') + '\' -ne $reportDir) { throw 'Report subdirectories are not allowed.' }
foreach ($inputRoot in @($DocsPath, $StagePath)) {
    $inputFull = [IO.Path]::GetFullPath($inputRoot).TrimEnd('\') + '\'
    if ($reportFull.StartsWith($inputFull, [StringComparison]::OrdinalIgnoreCase) -or $inputFull.StartsWith($reportDir, [StringComparison]::OrdinalIgnoreCase)) { throw 'Input and report directories must not overlap.' }
}
foreach ($p in @($root, (Join-Path $root 'work'), $reportDir.TrimEnd('\'), $reportFull)) {
    if ((Test-Path -LiteralPath $p) -and ((Get-Item -LiteralPath $p -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Report path contains a reparse point.' }
}
function Add-Check([string]$Name, [string]$Status, [string]$Evidence) {
    $checks.Add([pscustomobject]@{Name=$Name; Status=$Status; Evidence=$Evidence})
}
function Read-Input([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw '入力ファイルがありません' }
    if ([IO.Path]::GetFullPath($Path).Equals($reportFull, [StringComparison]::OrdinalIgnoreCase)) { throw 'レポートと入力が同一です' }
    $bytes = [IO.File]::ReadAllBytes($Path)
    $sha = [Security.Cryptography.SHA256]::Create()
    try { $hash = ([BitConverter]::ToString($sha.ComputeHash($bytes))).Replace('-', '') } finally { $sha.Dispose() }
    $inputs.Add([pscustomobject]@{Path=[IO.Path]::GetFullPath($Path); Hash=$hash; Bytes=$bytes.Length})
    return ,$bytes
}
function Assert-AllowedText([string]$Text) {
    $forbidden = -join ([char[]](65,110,111,109,97,108,121))
    $m = [regex]::Match($Text, [regex]::Escape($forbidden), [Text.RegularExpressions.RegexOptions]::IgnoreCase)
    if ($m.Success) { $line = 1 + ([regex]::Matches($Text.Substring(0,$m.Index), "`n")).Count; throw ('対象外 DLC の入力を拒否（行 {0}）' -f $line) }
}
function Read-SafeXml([byte[]]$Bytes) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $stream = New-Object IO.MemoryStream(,$Bytes)
    $reader = $null
    try {
        $reader = [System.Xml.XmlReader]::Create($stream, $settings)
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        $doc.Load($reader)
        Assert-AllowedText $doc.InnerText
        Assert-AllowedText $doc.OuterXml
        return $doc
    } finally { if ($reader) { $reader.Dispose() }; $stream.Dispose() }
}
function Cell([string]$Value) { return $Value.Replace('|','\|').Replace("`r",' ').Replace("`n",' ') }
function Check-BBCode([string]$Text) {
    $stack = New-Object 'System.Collections.Generic.Stack[string]'
    foreach ($m in [regex]::Matches($Text, '\[(/?)(h1|h2|h3|b|i|u|list|hr|\*)(?:=[^\]]+)?\]', 'IgnoreCase')) {
        $tag = $m.Groups[2].Value.ToLowerInvariant()
        if ($tag -eq '*') { if ($stack.Count -eq 0 -or $stack.Peek() -ne 'list') { throw 'list 外の項目' }; continue }
        if ($m.Groups[1].Value -eq '/') {
            if ($stack.Count -eq 0 -or $stack.Pop() -ne $tag) { throw ('閉じタグ不一致: ' + $tag) }
        } else { $stack.Push($tag) }
    }
    if ($stack.Count -gt 0) { throw ('閉じタグ欠落: ' + $stack.Peek()) }
}
$docs = @('SteamWorkshop_Description_JA.md','SteamWorkshop_Description_EN.md','SteamWorkshop_FAQ_ReleaseNotes_JA.md','SteamWorkshop_FAQ_ReleaseNotes_EN.md')
foreach ($name in $docs) {
    $path = Join-Path $DocsPath $name
    try {
        $bytes = Read-Input $path
        $body = $utf8.GetString($bytes).TrimStart([char]0xFEFF)
        Assert-AllowedText $body
        $accepted[$name] = $body
        Add-Check ("文書入力 $name") 'PASS' 'UTF-8 と対象外 DLC の拒否規則を確認'
        try { Check-BBCode $body; Add-Check ("BBCode $name") 'PASS' '主要タグの入れ子を確認' } catch { Add-Check ("BBCode $name") 'FAIL' $_.Exception.Message }
        $required = @('1.7','Royalty','Ideology','Biotech','Odyssey','Inheritance.Core','Inheritance.World','Inheritance.Colony')
        if ($name -like '*FAQ*') { $required += '0.4.17' }
        foreach ($word in $required) { if ($body.IndexOf($word,[StringComparison]::OrdinalIgnoreCase) -lt 0) { Add-Check ("文書要素 $name") 'FAIL' ("欠落: $word") } }
        if ($name -like '*Description*') {
            $names = if ($name -like '*_JA*') { @('星墓','鉄樹','炉','白冠','潮環','空標','還元群','継承圏','リラ・継ぎ手','この星の家') } else { @('Starmound','Irontree','Forge','Whitecrown','Tidering','Skymark','Reduction Swarm','Inheritance Sphere','Lira, the Inheritor','Home on This World') }
            foreach ($word in $names) { if (-not $body.Contains($word)) { Add-Check ("正準名称 $name") 'FAIL' ("欠落: $word") } }
        }
    } catch {
        Add-Check ("文書入力 $name") 'FAIL' $_.Exception.Message
        Add-Check ("文書内容 $name") 'BLOCKED' '拒否または読取失敗のため、BBCode・必須記載・正準名称を評価していない'
    }
}
$gateExpected = @{'Biotech'='Ludeon.RimWorld.Biotech';'Royalty'='Ludeon.RimWorld.Royalty';'Ideology'='Ludeon.RimWorld.Ideology';'Odyssey'='Ludeon.RimWorld.Odyssey';'HAR'='erdelf.HumanoidAlienRaces'}
foreach ($mod in @('Core','World','Colony')) {
    $base = Join-Path $StagePath ('Inheritance.' + $mod)
    $aboutPath = Join-Path $base 'About\About.xml'
    try {
        $xml = Read-SafeXml (Read-Input $aboutPath)
        $issues = New-Object 'System.Collections.Generic.List[string]'
        if ($xml.DocumentElement.LocalName -ne 'ModMetaData') { $issues.Add('ルート要素不正') }
        $expectedFields = @{ name=('継承圏 — ' + $mod); packageId=('inheritance.' + $mod.ToLowerInvariant()); modVersion='0.4.17' }
        foreach ($field in @('name','packageId','modVersion')) {
            $nodes = @($xml.SelectNodes('/ModMetaData/' + $field)); if ($nodes.Count -ne 1 -or $nodes[0].InnerText -cne $expectedFields[$field]) { $issues.Add(($field + ' 不一致')) }
        }
        foreach ($field in @('author','description')) { $nodes = @($xml.SelectNodes('/ModMetaData/' + $field)); if ($nodes.Count -ne 1 -or [string]::IsNullOrWhiteSpace($nodes[0].InnerText)) { $issues.Add(($field + ' 欠落')) } }
        $vers = @($xml.SelectNodes('/ModMetaData/supportedVersions/li') | ForEach-Object { $_.InnerText })
        if ($vers.Count -ne 1 -or $vers[0] -ne '1.7') { $issues.Add('対応版不一致') }
        $dependencies = @($xml.SelectNodes('/ModMetaData/modDependencies/li/packageId') | ForEach-Object { $_.InnerText })
        $after = @($xml.SelectNodes('/ModMetaData/loadAfter/li') | ForEach-Object { $_.InnerText })
        if ($mod -ne 'Core' -and (($dependencies -notcontains 'inheritance.core') -or ($after -notcontains 'inheritance.core'))) { $issues.Add('Core 依存またはロード順欠落') }
        if ($issues.Count -eq 0) { Add-Check ("$mod About.xml") 'PASS' '識別子・版・必須欄・Core 依存を確認' } else { Add-Check ("$mod About.xml") 'FAIL' ($issues -join '; ') }
        $description = $xml.SelectSingleNode('/ModMetaData/description')
        if ($description -and $description.InnerText -match '制作予定|制作中|地区訪問・戦争AIはまだ行いません') { Add-Check ("$mod 紹介文の整合性") 'FAIL' ('旧記述候補: ' + $Matches[0] + '。公開紹介文との照合と現物確認が必要') }
        else { Add-Check ("$mod 紹介文の整合性") 'BLOCKED' '記述の意味と実装の一致は自動判定できない' }
    } catch { Add-Check ("$mod About.xml") 'FAIL' $_.Exception.Message }
    try {
        $bytes = Read-Input (Join-Path $base 'About\Preview.png')
        $ms = New-Object IO.MemoryStream(,$bytes); $img = $null
        try {
            $img = [Drawing.Image]::FromStream($ms, $true, $true)
            if ($img.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Png.Guid -or $img.Width -ne 640 -or $img.Height -ne 360) { throw 'PNG 640×360 ではありません' }
            $bitmap = New-Object Drawing.Bitmap($img)
            try { $null = $bitmap.GetPixel(0,0) } finally { $bitmap.Dispose() }
            Add-Check ("$mod Preview.png") 'PASS' ('PNG デコード・640×360・{0} bytes' -f $bytes.Length)
        } finally { if ($img) { $img.Dispose() }; $ms.Dispose() }
    } catch { Add-Check ("$mod Preview.png") 'FAIL' $_.Exception.Message }
    $loadPath = Join-Path $base 'LoadFolders.xml'
    if (-not (Test-Path -LiteralPath $loadPath -PathType Leaf) -and $mod -eq 'Colony') {
        Add-Check "$mod LoadFolders.xml" 'INFO' 'ファイルなし。通常ロードを利用する構成として記録し、動作は未検証'
    } else {
        try {
            $xml = Read-SafeXml (Read-Input $loadPath)
            $issues = New-Object 'System.Collections.Generic.List[string]'
            if ($xml.DocumentElement.LocalName -ne 'loadFolders' -or @($xml.SelectNodes('/loadFolders/v1.7')).Count -ne 1) { $issues.Add('ルートまたは 1.7 節不正') }
            $nodes = @($xml.SelectNodes('/loadFolders/v1.7/li'))
            if (@($nodes | Where-Object { $_.InnerText -eq '/' -and -not $_.HasAttribute('IfModActive') }).Count -ne 1) { $issues.Add('基底フォルダー不正') }
            $seen = @{}
            foreach ($node in $nodes) {
                $folder = $node.InnerText.Trim(); if ($folder -eq '/') { continue }
                if ($folder -notmatch '^Compat/(Biotech|Royalty|Ideology|Odyssey|HAR)$') { $issues.Add(('未知または不正なフォルダー: ' + $folder)); continue }
                $key = $Matches[1]
                if ($seen.ContainsKey($key)) { $issues.Add(('重複: ' + $folder)) }; $seen[$key] = $true
                if ($node.GetAttribute('IfModActive') -ne $gateExpected[$key]) { $issues.Add(('条件不一致: ' + $folder)) }
                if (-not (Test-Path -LiteralPath (Join-Path $base $folder) -PathType Container)) { $issues.Add(('フォルダー欠落: ' + $folder)) }
            }
            $expected = if ($mod -eq 'Core') { @('Biotech','Royalty','Ideology','HAR') } elseif ($mod -eq 'World') { @('Odyssey') } else { @() }
            foreach ($key in $expected) { if (-not $seen.ContainsKey($key)) { $issues.Add(('条件欠落: ' + $key)) } }
            if ($issues.Count -eq 0) { Add-Check "$mod LoadFolders.xml" 'PASS' ('安全な XML、ロード条件とフォルダーを確認: ' + ($seen.Keys -join ', ')) } else { Add-Check "$mod LoadFolders.xml" 'FAIL' ($issues -join '; ') }
        } catch { Add-Check "$mod LoadFolders.xml" 'FAIL' $_.Exception.Message }
    }
}
Add-Check '公開可否の人手検証' 'BLOCKED' '実機・全 DLC 組合せ・セーブ移行・説明の真実性・画像目視・Workshop 表示・Tier 1 最終検収は本監査の対象外'
foreach ($input in $inputs) {
    if (-not (Test-Path -LiteralPath $input.Path -PathType Leaf) -or (Get-FileHash -LiteralPath $input.Path -Algorithm SHA256).Hash -ne $input.Hash) { Add-Check '入力の安定性' 'FAIL' ('監査中に変更または欠落: ' + $input.Path) }
}
$failures = @($checks | Where-Object { $_.Status -eq 'FAIL' }).Count
$blocked = @($checks | Where-Object { $_.Status -eq 'BLOCKED' }).Count
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 6 Batch 276a Steam Workshop 公開前監査')
$lines.Add('')
$lines.Add(('結果: **{0}**。FAIL {1} 件、BLOCKED {2} 件。生成 UTC: {3:yyyy-MM-dd HH:mm:ss}。' -f $(if ($failures -gt 0) {'不適合'} elseif ($blocked -gt 0) {'未確認あり'} else {'静的項目に不適合なし'}),$failures,$blocked,[DateTime]::UtcNow))
$lines.Add('')
$lines.Add('対象は指定された 4 文書と 3 MOD の About.xml・Preview.png・LoadFolders.xml のみ。対象外 DLC の記載を含む入力は例外で拒否し、内容検査へ進まない。拒否は掲載内容の是非や実機互換性の判定ではない。')
$lines.Add('')
$lines.Add('| 検査 | 状態 | 根拠・制限 |')
$lines.Add('| --- | --- | --- |')
foreach ($check in $checks) { $lines.Add(('| {0} | {1} | {2} |' -f (Cell $check.Name),$check.Status,(Cell $check.Evidence))) }
$lines.Add('')
$lines.Add('## 読み取った入力の SHA-256')
$lines.Add('')
$lines.Add('| パス | bytes | SHA-256 |')
$lines.Add('| --- | ---: | --- |')
foreach ($input in $inputs) { $lines.Add(('| {0} | {1} | `{2}` |' -f (Cell $input.Path),$input.Bytes,$input.Hash)) }
$lines.Add('')
$lines.Add('主要 BBCode の入れ子、有限の必須語・正準語のみを検査する。未知タグ、誤訳、主張の真実性、ZIP と Workshop への反映は保証しない。PNG は画像表示の品質を検収しない。不存在ファイルは表中の FAIL / INFO を参照。')
$null = New-Item -ItemType Directory -Path $reportDir -Force
[IO.File]::WriteAllText($reportFull, ($lines -join "`r`n") + "`r`n", (New-Object Text.UTF8Encoding($true)))
Write-Output ("Report: {0}; FAIL={1}; BLOCKED={2}" -f $reportFull,$failures,$blocked)
if ($failures -gt 0 -or $blocked -gt 0) { exit 1 }
