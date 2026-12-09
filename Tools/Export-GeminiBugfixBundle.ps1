[CmdletBinding()]
param(
    [string]$BugTitle = 'RimWorld 1.7.5033 Bugfix / Review Handoff',
    [string]$Summary = 'Review the Inheritance Sphere C# 5 mod source for RimWorld 1.7.5033 rev1153 and propose minimal, verified fixes.',
    [string[]]$LogPaths = @(),
    [int]$MaxLogBytes = 262144,
    [switch]$IncludeTests,
    [string]$OutputZip
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$projectRoot = Split-Path $PSScriptRoot -Parent
$bundleDir = Join-Path $projectRoot 'work\gemini-bundles'
New-Item -ItemType Directory -Path $bundleDir -Force | Out-Null

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
if ([string]::IsNullOrWhiteSpace($OutputZip)) {
    $OutputZip = Join-Path $bundleDir ("inheritance-gemini-bundle-$stamp.zip")
}
if (Test-Path -LiteralPath $OutputZip) { throw "Output ZIP already exists: $OutputZip" }

$gitBranch = 'unknown'
$gitCommit = 'unknown'
$gitRemote = 'https://github.com/ousuke092816-debug/rimworld.mod.git'
try {
    $gitBranch = (& git -C $projectRoot rev-parse --abbrev-ref HEAD 2>$null | Select-Object -First 1)
    $gitCommit = (& git -C $projectRoot rev-parse --short HEAD 2>$null | Select-Object -First 1)
    $r = (& git -C $projectRoot remote get-url origin 2>$null | Select-Object -First 1)
    if ($r) { $gitRemote = $r }
} catch {}

$utf8 = [Text.UTF8Encoding]::new($false)
$included = [Collections.Generic.List[string]]::new()

function Add-TextEntry($Archive, [string]$EntryPath, [string]$Text) {
    $entry = $Archive.CreateEntry($EntryPath.Replace('\', '/'), [IO.Compression.CompressionLevel]::Optimal)
    $stream = $entry.Open()
    try {
        $bytes = $utf8.GetBytes($Text)
        $stream.Write($bytes, 0, $bytes.Length)
    } finally { $stream.Dispose() }
    $included.Add($EntryPath.Replace('\', '/'))
}

function Add-FileEntry($Archive, [string]$FullPath, [string]$EntryPath) {
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($Archive, $FullPath, $EntryPath.Replace('\', '/'), [IO.Compression.CompressionLevel]::Optimal)
    $included.Add($EntryPath.Replace('\', '/'))
}

$zip = [IO.Compression.ZipFile]::Open($OutputZip, [IO.Compression.ZipArchiveMode]::Create)
try {
    # 1. Core docs
    foreach ($doc in @('Docs\ContextSummary.md', 'Docs\CurrentStatus.md', 'Docs\WorkflowMultiAI.md', 'Docs\DevelopmentBaseline.md', 'Docs\RimWorld17Migration.md')) {
        $p = Join-Path $projectRoot $doc
        if (Test-Path -LiteralPath $p -PathType Leaf) { Add-FileEntry $zip $p $doc }
    }

    # 2. Build scripts
    foreach ($b in Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Build') -Filter '*.ps1' -File -ErrorAction SilentlyContinue) {
        Add-FileEntry $zip $b.FullName ('Build/' + $b.Name)
    }

    # 3. Source (Core / Colony / World)
    foreach ($src in Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Source') -Recurse -File -Filter '*.cs') {
        $rel = $src.FullName.Substring($projectRoot.Length + 1)
        Add-FileEntry $zip $src.FullName $rel
    }

    # 4. Mod definitions / XML / Translations (strict text allowlist; excludes all binaries)
    $modAllowedExts = @('.xml', '.txt', '.md', '.json', '.cs')
    foreach ($mf in (Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Mods') -Recurse -File | Where-Object { $_.Extension.ToLowerInvariant() -in $modAllowedExts })) {
        $rel = $mf.FullName.Substring($projectRoot.Length + 1)
        Add-FileEntry $zip $mf.FullName $rel
    }

    # 5. Optional Tests source (explicit allowlist; -Include is ignored with -LiteralPath in PS 5.1)
    if ($IncludeTests) {
        foreach ($tf in (Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Tests') -Recurse -File | Where-Object { $_.Extension.ToLowerInvariant() -in @('.cs', '.xml', '.ps1') })) {
            $rel = $tf.FullName.Substring($projectRoot.Length + 1)
            Add-FileEntry $zip $tf.FullName $rel
        }
    }

    # 6. Optional logs (strict text allowlist; safely truncated to tail if larger than MaxLogBytes)
    $logAllowedExts = @('.log', '.txt', '.md', '.json', '.xml', '.diff', '.patch')
    $logIndex = 0
    foreach ($lp in $LogPaths) {
        if ([string]::IsNullOrWhiteSpace($lp) -or -not (Test-Path -LiteralPath $lp -PathType Leaf)) { continue }
        $fi = Get-Item -LiteralPath $lp
        if ($fi.Extension.ToLowerInvariant() -notin $logAllowedExts) {
            throw "Unsupported non-text log file extension: $($fi.FullName)"
        }
        $name = ('Logs/{0:D2}-{1}' -f $logIndex, $fi.Name)
        if ($fi.Length -le $MaxLogBytes) {
            Add-FileEntry $zip $fi.FullName $name
        } else {
            $fs = [IO.File]::OpenRead($fi.FullName)
            try {
                [void]$fs.Seek(-$MaxLogBytes, [IO.SeekOrigin]::End)
                $buf = New-Object byte[] $MaxLogBytes
                $read = $fs.Read($buf, 0, $buf.Length)
                $tail = "[TRUNCATED TO LAST $read BYTES OF $($fi.Length) FROM $($fi.Name)]`n" + $utf8.GetString($buf, 0, $read)
                Add-TextEntry $zip $name $tail
            } finally { $fs.Dispose() }
        }
        $logIndex++
    }

    # 7. Auto-generated Web Gemini handoff prompt (literal here-string preserves Markdown backticks)
    $promptTemplate = @'
# Web Gemini バグ修正・コードレビュー依頼：継承圏 (Inheritance Sphere)

- **件名**: __BUG_TITLE__
- **対象環境**: RimWorld **1.7.5033 rev1153** (WaylithCLR / .NET 10.0)
- **言語制約**: **C# 5 (`/langversion:5`)**、`csc.exe` ビルド（`Build/Build-1.7.ps1`）
- **製品版管理番号**: 0.4.17（製品3モジュール: `Source/Core`, `Source/Colony`, `Source/World`）
- **GitHub**: __GIT_REMOTE__ (branch: `__GIT_BRANCH__`, commit: `__GIT_COMMIT__`)
- **対象DLC**: Royalty / Ideology / Biotech / Odyssey（Anomaly は対象外）

## 依頼内容
__SUMMARY__

## 回答フォーマット（手元の Antigravity / Codex が即座に検証・適用できるよう厳守）
1. **根本原因**: 該当ファイルパス・クラス・メソッド名・行の根拠を明示
2. **修正案**: C# 5 構文互換の **unified diff** または **置換前・置換後コードブロック**（新規構文 `?.`, `$""`, `=>` プロパティ、タプル、`switch` 式などは不可）
3. **副作用と検証項目**: セーブ互換・他モジュール影響・`Build-1.7.ps1` および実機確認ポイント

## 同梱ファイル数
計 __FILE_COUNT__ ファイル（`Source/`, `Mods/` XML/翻訳, `Build/`, 主要 `Docs/`, 指定ログ）
'@
    $prompt = $promptTemplate.
        Replace('__BUG_TITLE__', $BugTitle).
        Replace('__GIT_REMOTE__', $gitRemote).
        Replace('__GIT_BRANCH__', [string]$gitBranch).
        Replace('__GIT_COMMIT__', [string]$gitCommit).
        Replace('__SUMMARY__', $Summary).
        Replace('__FILE_COUNT__', [string]$included.Count)
    Add-TextEntry $zip 'HANDOFF_PROMPT.md' $prompt
} finally {
    $zip.Dispose()
}

$outFile = Get-Item -LiteralPath $OutputZip
[pscustomobject]@{
    Path = $outFile.FullName
    Bytes = $outFile.Length
    KB = [math]::Round($outFile.Length / 1KB, 1)
    Files = $included.Count
    SHA256 = (Get-FileHash -LiteralPath $outFile.FullName -Algorithm SHA256).Hash
} | ConvertTo-Json -Depth 4
