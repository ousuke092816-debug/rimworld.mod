$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path $PSScriptRoot -Parent
$zipPath = Join-Path $root 'work\release-package-175037\InheritanceSphere_0.4.17-rw1.7.5037.zip'
$out = Join-Path $root 'work\codex-sprint-20261218-wave8\patches\377a-AboutRefreshAndZipContract.md'
Add-Type -AssemblyName System.IO.Compression.FileSystem
function Read-SafeXml([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader); return $doc } finally { $reader.Dispose() }
}
function Assert-Description([string]$value) {
    if ($value -match '(?i)Anomaly|異常体|异常体') { throw 'Unsupported DLC in proposed description.' }
}
$descriptions = @{
    'inheritance.core' = '継承圏 v0.4.17 の共通基盤です。恒久ID、台帳、保管、保存と復旧の仕組みを提供します。World と Colony はこの Core に依存します。'
    'inheritance.world' = '継承圏 v0.4.17 の世界モジュールです。六国家、勢力圏、都市と状況図の試作を追加します。新規世界への生成は MOD 設定で有効化してください。地区訪問や戦争 AI は制作中です。Core が必要です。'
    'inheritance.colony' = '継承圏 v0.4.17 の拠点モジュールです。連絡局から住民・動物・物資の輸送、保管と返還、委任地点の管理を試作できます。一部機能は MOD 設定で有効化します。通常の委任生活と生産は制作中です。Core が必要です。'
}
$zip = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
try {
    $files = @{}; $directoryCount = 0
    foreach ($entry in $zip.Entries) {
        $name = $entry.FullName.Replace('\','/')
        if ($name.EndsWith('/')) { $directoryCount++; continue }
        if ($files.ContainsKey($name)) { throw "Duplicate ZIP file: $name" }
        $files[$name] = $entry
    }
    if (-not $files.ContainsKey('SHA256SUMS.txt')) { throw 'SHA256SUMS.txt missing' }
    $sr = New-Object System.IO.StreamReader($files['SHA256SUMS.txt'].Open())
    try { $manifest = $sr.ReadToEnd() } finally { $sr.Dispose() }
    $listed = @{}; $errors = New-Object System.Collections.Generic.List[string]
    foreach ($line in ($manifest -split "`r?`n")) {
        if ($line -eq '') { continue }
        if ($line -notmatch '^([0-9a-fA-F]{64})  (.+)$') { throw "Invalid manifest line: $line" }
        $hash = $Matches[1].ToUpperInvariant(); $name = $Matches[2].Replace('\','/')
        if ($listed.ContainsKey($name)) { throw "Duplicate manifest path: $name" }
        $listed[$name] = $true
        if ($name -eq 'SHA256SUMS.txt') { $errors.Add('manifest includes itself'); continue }
        if (-not $files.ContainsKey($name)) { $errors.Add("missing: $name"); continue }
        $stream = $files[$name].Open(); $sha = [System.Security.Cryptography.SHA256]::Create()
        try { $actual = ([BitConverter]::ToString($sha.ComputeHash($stream))).Replace('-','') } finally { $stream.Dispose(); $sha.Dispose() }
        if ($actual -ne $hash) { $errors.Add("hash mismatch: $name") }
    }
    foreach ($name in $files.Keys) { if ($name -ne 'SHA256SUMS.txt' -and -not $listed.ContainsKey($name)) { $errors.Add("unlisted: $name") } }
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add('# Batch 377a: ZIP 計数契約と About 改訂案')
    $lines.Add('')
    $lines.Add('## 監査結果と計数契約')
    $lines.Add(('ZIP SHA-256: `{0}`' -f (Get-FileHash -Algorithm SHA256 -LiteralPath $zipPath).Hash))
    $lines.Add(('ZIP 全エントリ {0}、ディレクトリエントリ {1}、通常ファイル {2}、SHA256SUMS の記載行 {3}、照合問題 {4}。' -f $zip.Entries.Count,$directoryCount,$files.Count,$listed.Count,$errors.Count))
    $lines.Add('計数仕様案：SHA256SUMS.txt 自身を除く通常ファイル数を「ハッシュ対象数」とし、空ディレクトリを含むディレクトリエントリを除外する。配布ファイル総数はハッシュ対象数に SHA256SUMS.txt の 1 を加える。ZIP エントリ総数にはディレクトリも含め、別に表記する。自己ハッシュは記載せず、各相対パスを一度ずつ記載し、欠落・余分・重複・内容不一致を拒否する。ZIP 自体のハッシュは外部に記録する。')
    foreach ($e in $errors) { $lines.Add(('- 問題: {0}' -f $e)) }
    $lines.Add('')
    $lines.Add('## About.xml 改訂案')
    $lines.Add('現行 XML の description のみ差し替える提案。依存関係、ロード順、対応版および modVersion は維持する。実機動作や配布可否の新規認定ではない。')
    $lines.Add('注意：ArtAndReleaseChecklist_JA.md は地区マップ入場を挙げる一方、現行 World About は地区訪問を未実装と記載する。本案は現行 About の慎重な表現を維持し、実装状況の判定は Tier 1 レビュー待ちとする。')
    $aboutPaths = @(Get-ChildItem -Path (Join-Path $root 'Mods\*\About\About.xml') -File | Sort-Object FullName)
    if ($aboutPaths.Count -ne 3) { throw 'Expected exactly three About files.' }
    foreach ($file in $aboutPaths) {
        $doc = Read-SafeXml $file.FullName
        $id = $doc.ModMetaData.packageId
        if (-not $descriptions.ContainsKey($id)) { throw "Unexpected package ID: $id" }
        if ($doc.ModMetaData.modVersion -ne '0.4.17') { throw "Unexpected version: $id" }
        Assert-Description $descriptions[$id]
        $doc.ModMetaData.description = $descriptions[$id]
        $lines.Add(''); $lines.Add(('### {0}' -f $id)); $lines.Add(('原本 SHA-256: `{0}`' -f (Get-FileHash -Algorithm SHA256 -LiteralPath $file.FullName).Hash)); $lines.Add('```xml'); $lines.Add($doc.OuterXml); $lines.Add('```')
    }
    $lines.Add(''); $lines.Add('## 参照したリリース文書')
    foreach ($file in (Get-ChildItem (Join-Path $root 'Docs\Release') -File -Recurse | Sort-Object FullName)) { $lines.Add(('- `{0}` SHA-256 `{1}`' -f $file.FullName.Substring($root.Length + 1),(Get-FileHash -Algorithm SHA256 -LiteralPath $file.FullName).Hash)) }
    $lines.Add(''); $lines.Add('対象 DLC は Royalty / Ideology / Biotech / Odyssey。提案説明文には対象外 DLC 名を記載しない。')
    [IO.Directory]::CreateDirectory((Split-Path $out -Parent)) | Out-Null
    [IO.File]::WriteAllLines($out, $lines, (New-Object System.Text.UTF8Encoding($false)))
    if ($errors.Count -gt 0) { throw 'ZIP manifest verification failed; see report.' }
    Write-Output "Report: $out; files=$($files.Count); manifest=$($listed.Count); directories=$directoryCount; errors=$($errors.Count)"
} finally { $zip.Dispose() }
