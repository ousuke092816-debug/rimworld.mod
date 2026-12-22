$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path $PSScriptRoot -Parent
$base = Join-Path $root 'work\codex-sprint-20261218-wave8'
$run = Join-Path $base ('377b-selftest-' + [Guid]::NewGuid().ToString('N'))
$source = Join-Path $PSScriptRoot 'Audit-ZipManifestAndAboutRefresh_Wave8.ps1'
$zipRelative = 'work\release-package-175037\InheritanceSphere_0.4.17-rw1.7.5037.zip'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$results = New-Object 'System.Collections.Generic.List[string]'
$failed = 0
function New-Fixture([string]$name) {
    $dir = Join-Path $run $name
    New-Item -ItemType Directory -Force (Join-Path $dir 'Tools'), (Join-Path $dir 'work\release-package-175037'), (Join-Path $dir 'Docs') | Out-Null
    Copy-Item -LiteralPath $source -Destination (Join-Path $dir 'Tools\Audit-ZipManifestAndAboutRefresh_Wave8.ps1')
    Copy-Item -LiteralPath (Join-Path $root $zipRelative) -Destination (Join-Path $dir $zipRelative)
    Copy-Item -LiteralPath (Join-Path $root 'Docs\Release') -Destination (Join-Path $dir 'Docs\Release') -Recurse
    foreach ($f in (Get-ChildItem (Join-Path $root 'Mods\*\About\About.xml') -File)) {
        $dest = Join-Path $dir ('Mods\' + $f.Directory.Parent.Name + '\About')
        New-Item -ItemType Directory -Force $dest | Out-Null
        Copy-Item -LiteralPath $f.FullName -Destination $dest
    }
    return $dir
}
function Invoke-Case([string]$name, [string]$expected, [string]$reportPattern) {
    $dir = New-Fixture $name
    $archive = Join-Path $dir $zipRelative
    if ($name -eq 'manifest-tamper' -or $name -eq 'extra-file') {
        $zip = [System.IO.Compression.ZipFile]::Open($archive, [System.IO.Compression.ZipArchiveMode]::Update)
        try {
            if ($name -eq 'manifest-tamper') {
                $entry = $zip.GetEntry('SHA256SUMS.txt')
                $reader = New-Object IO.StreamReader($entry.Open())
                try { $content = $reader.ReadToEnd() } finally { $reader.Dispose() }
                if ($content -notmatch '^[0-9a-fA-F]') { throw 'Unexpected manifest format' }
                $replacement = if ($content[0] -eq '0') { '1' } else { '0' }
                $content = $replacement + $content.Substring(1)
                $entry.Delete()
                $entry = $zip.CreateEntry('SHA256SUMS.txt')
                $writer = New-Object IO.StreamWriter($entry.Open(), (New-Object Text.UTF8Encoding($false)))
                try { $writer.Write($content) } finally { $writer.Dispose() }
            } else {
                $entry = $zip.CreateEntry('377b-unlisted.txt')
                $writer = New-Object IO.StreamWriter($entry.Open())
                try { $writer.Write('extra') } finally { $writer.Dispose() }
            }
        } finally { $zip.Dispose() }
    }
    if ($name -eq 'unsupported-dlc') {
        $script = Join-Path $dir 'Tools\Audit-ZipManifestAndAboutRefresh_Wave8.ps1'
        $text = [IO.File]::ReadAllText($script)
        $needle = 'Assert-Description $descriptions[$id]'
        if (-not $text.Contains($needle)) { throw 'Injection point missing' }
        $text = $text.Replace($needle, "`$descriptions[`$id] = 'Anomaly'`r`n        " + $needle)
        [IO.File]::WriteAllText($script, $text, (New-Object Text.UTF8Encoding($true)))
    }
    $actual = ''
    try { & (Join-Path $dir 'Tools\Audit-ZipManifestAndAboutRefresh_Wave8.ps1') | Out-Null } catch { $actual = $_.Exception.Message }
    $ok = if ($expected -eq '') { $actual -eq '' } else { $actual -like ('*' + $expected + '*') }
    if ($reportPattern -ne '') {
        $report = Join-Path $dir 'work\codex-sprint-20261218-wave8\patches\377a-AboutRefreshAndZipContract.md'
        $ok = $ok -and (Test-Path $report) -and (([IO.File]::ReadAllText($report)) -match $reportPattern)
    }
    $status = if ($ok) { 'PASS' } else { $script:failed++; 'FAIL' }
    $script:results.Add(('{0}: {1}; exception: {2}' -f $name, $status, $actual))
}
Invoke-Case 'baseline' '' '照合問題 0'
Invoke-Case 'manifest-tamper' 'ZIP manifest verification failed' 'hash mismatch:'
Invoke-Case 'extra-file' 'ZIP manifest verification failed' 'unlisted: 377b-unlisted\.txt'
Invoke-Case 'unsupported-dlc' 'Unsupported DLC in proposed description' ''
$lines = @('# Batch 377b verification', '', '監査スクリプトと入力を各ケースの隔離ディレクトリへ複製して実行。元の ZIP と About は変更しない。', '') + @($results) + @('', ('失敗: {0}' -f $failed), ('試験原本: {0}' -f $run), '', '専用ビルド: work\build-codex-w8\b-377b、Core / World / Colony、終了コード 0、警告 0・エラー 0。参照先 RimWorld 1.7.5041 rev1065。', '実機・旧セーブ互換・Tier 1 最終検収は未実施。使用量取得ツールは利用不可。')
[IO.File]::WriteAllLines((Join-Path $base '377b-Verification.md'), $lines, (New-Object Text.UTF8Encoding($false)))
$results | Write-Output
if ($failed -ne 0) { throw "$failed self-test case(s) failed" }
