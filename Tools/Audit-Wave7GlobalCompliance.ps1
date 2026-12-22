param(
    [string]$ProjectRoot = (Split-Path $PSScriptRoot -Parent),
    [string]$ReportPath,
    [string[]]$Dlc = @('Royalty','Ideology','Biotech','Odyssey')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
foreach ($item in $Dlc) {
    if (@('Royalty','Ideology','Biotech','Odyssey') -cnotcontains $item) { throw "Unsupported DLC: $item" }
}
$root = [IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\')
if (-not $ReportPath) { $ReportPath = Join-Path $root 'work\codex-sprint-20261218-wave7\319b-GlobalComplianceReport.md' }
$report = [IO.Path]::GetFullPath($ReportPath)
$work = [IO.Path]::GetFullPath((Join-Path $root 'work')).TrimEnd('\') + '\'
if (-not $report.StartsWith($work, [StringComparison]::OrdinalIgnoreCase)) { throw 'Report must be inside work.' }
$dirs = @((Join-Path $root 'Source'), (Join-Path $root 'Docs\Release'))
foreach ($dir in $dirs) { if (-not (Test-Path -LiteralPath $dir -PathType Container)) { throw "Missing directory: $dir" } }
$files = @(foreach ($dir in $dirs) { Get-ChildItem -LiteralPath $dir -File -Recurse -Force }) | Sort-Object FullName
if ($files.Count -eq 0) { throw 'No input files.' }
$canonical = [ordered]@{ '星墓'='Starmound'; '鉄樹'='Irontree'; '炉'='Forge'; '白冠'='Whitecrown'; '潮環'='Tidering'; '空標'='Skymark'; '還元群'='Reduction Swarm'; '継承圏'='Inheritance Sphere'; 'リラ・継ぎ手'='Lira, the Inheritor'; 'この星の家'='Home on This World' }
$simplified = '这为们没个发实选进过还应对关开闭产龙风门长东无从时说话让动电线组继传变类资级觉观标环铁树归众联议协权战场护备务启项优预设满员总览监测检验构获爱'
$utf8 = New-Object System.Text.UTF8Encoding($false,$true)
$hits = New-Object 'System.Collections.Generic.List[object]'
$inventory = New-Object 'System.Collections.Generic.List[object]'
function Add-Hit($kind,$path,$line,$evidence) { $hits.Add([pscustomobject]@{Kind=$kind; Path=$path; Line=$line; Evidence=$evidence}) }
function Cell([string]$s) { return ($s -replace '\|','&#124;' -replace '[\r\n\t]',' ' -replace '`','&#96;') }
foreach ($file in $files) {
    $path = $file.FullName.Substring($root.Length + 1).Replace('\','/')
    $bytes = [IO.File]::ReadAllBytes($file.FullName)
    $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    try { $text = $utf8.GetString($bytes) } catch { throw "Cannot decode UTF-8: $path" }
    if ($text.IndexOf([char]0) -ge 0) { throw "Binary or unsupported encoding: $path" }
    if ($file.Extension -ieq '.xml') {
        $settings = New-Object System.Xml.XmlReaderSettings
        $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
        $settings.XmlResolver = $null
        $reader = [System.Xml.XmlReader]::Create($file.FullName, $settings)
        try { while ($reader.Read()) {} } finally { $reader.Dispose() }
    }
    $lines = [regex]::Split($text, '\r?\n')
    for ($i=0; $i -lt $lines.Length; $i++) {
        $line = $lines[$i]
        if ($line -match '(?i)anomaly|ludeon\.rimworld\.anomaly') { Add-Hit '対象外 DLC 言及（要文脈確認）' $path ($i+1) $line.Trim() }
        $found = @([regex]::Matches($line, '[' + $simplified + ']') | ForEach-Object { $_.Value } | Select-Object -Unique)
        if ($found.Count -gt 0) { Add-Hit ('簡体字候補 [' + ($found -join '') + ']') $path ($i+1) $line.Trim() }
        foreach ($ja in $canonical.Keys) {
            $pair = '"' + [regex]::Escape($ja) + '"\s*(?:,|:)\s*"([^"\r\n]*)"'
            foreach ($m in [regex]::Matches($line,$pair)) {
                if ($m.Groups[1].Value -cne $canonical[$ja]) { Add-Hit '正準名隣接対の不一致候補' $path ($i+1) $line.Trim() }
            }
        }
    }
    if ((Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash -ne $hash) { throw "Input changed during audit: $path" }
    $inventory.Add([pscustomobject]@{Path=$path; Hash=$hash; Lines=$lines.Length})
}
$out = New-Object 'System.Collections.Generic.List[string]'
$out.Add('# Wave 7 Batch 319b 横断コンプライアンス監査')
$out.Add('')
$out.Add(('UTC: {0} / 対象: {1} ファイル / 検出行: {2}' -f [DateTime]::UtcNow.ToString('u'),$files.Count,$hits.Count))
$out.Add('判定: 要レビュー。機械検出のみでは正準名称・簡体字ゼロ・全入力の DLC 拒否を証明できない。対象外 DLC の言及は除外説明や拒否コードを含むため、行ごとに原本を確認する。')
$out.Add('Source と Docs/Release の全ファイルを再帰的に UTF-8 で読み、前後の SHA-256 を照合。未対応文字コード・バイナリは失敗扱い。XML が存在する場合は DTD と外部リゾルバーを禁止して構文確認する。')
$out.Add('正準名は完全一致する日本語文字列に隣接する英語文字列のみ比較。簡体字は有限の候補文字列を使用し、日本語や識別子の誤検出・一覧外の見逃しがある。DLC は名称の出現を列挙するだけで実行経路の拒否を検証しない。動的生成、エスケープ、別行の対、意味上の別名やゲーム実行は未検証。')
$out.Add('対象 DLC 引数は Royalty / Ideology / Biotech / Odyssey のみ受理し、それ以外は例外。入力原本を変更しない。Tier 1 による最終検収は未実施。')
$out.Add('')
$out.Add('## 正準名')
foreach ($ja in $canonical.Keys) { $out.Add(('- {0} / {1}' -f $ja,$canonical[$ja])) }
$out.Add('')
$out.Add('## 検出全件')
$out.Add('| 種別 | ファイル:行 | 原文 |'); $out.Add('|---|---|---|')
foreach ($h in $hits) { $out.Add(('| {0} | {1}:{2} | {3} |' -f (Cell $h.Kind),(Cell $h.Path),$h.Line,(Cell $h.Evidence))) }
$out.Add('')
$out.Add('## 対象全ファイルと SHA-256')
$out.Add('| ファイル | 行数 | SHA-256 |'); $out.Add('|---|---:|---|')
foreach ($f in $inventory) { $out.Add(('| {0} | {1} | {2} |' -f (Cell $f.Path),$f.Lines,$f.Hash)) }
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($report)) | Out-Null
[IO.File]::WriteAllLines($report,$out,(New-Object System.Text.UTF8Encoding($true)))
Write-Output ("Audited {0} files; {1} candidate lines. Report: {2}" -f $files.Count,$hits.Count,$report)
