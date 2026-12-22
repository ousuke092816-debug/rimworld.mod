[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Split-Path $PSScriptRoot -Parent
$zipPath = Join-Path $root 'work\release-package-175037\InheritanceSphere_0.4.17-rw1.7.5037.zip'
$sourceRoot = Join-Path $root 'Source'
$report = Join-Path $root 'work\codex-sprint-20261215-wave3\AnomalyGuardAudit_Report.md'
$rows = New-Object 'System.Collections.Generic.List[object]'
$utf8 = New-Object System.Text.UTF8Encoding($false, $true)
$latin = [Text.Encoding]::GetEncoding(28591)
$rx = @(
    @{ Name = 'ASCII/UTF-8'; Pattern = '(?i)anomaly' },
    @{ Name = 'UTF-16LE'; Pattern = '(?i)a\x00n\x00o\x00m\x00a\x00l\x00y\x00' },
    @{ Name = 'UTF-16BE'; Pattern = '(?i)\x00a\x00n\x00o\x00m\x00a\x00l\x00y' }
)

function Escape-Cell([string]$s) {
    return ($s -replace '\|', '&#124;' -replace '[\r\n\t]+', ' ' -replace '[\x00-\x1f\x7f]', '?')
}
function Add-Row([string]$scope, [string]$location, [string]$encoding, [string]$category, [string]$reason, [string]$evidence) {
    $rows.Add([pscustomobject]@{ Scope=$scope; Location=$location; Encoding=$encoding; Category=$category; Reason=$reason; Evidence=$evidence })
}
function Source-Class([string]$path, [string]$line) {
    $name = [IO.Path]::GetFileName($path)
    if ($name -eq 'SpentWitnessRetirementModel.cs' -or $line -match 'MovedToOtherHolderAnomaly') { return @('C', 'DLCと無関係の「異常」識別子') }
    if ($name -eq 'RimWorld17CodexWindow.cs' -or $name -eq 'ReleaseDocsGeneratorModel.cs' -and $line -match 'b\.Append|HAR is required' -or $name -eq 'SteamWorkshopPublishingPackModel.cs' -and $line -match 'b\.Append' -or $name -eq 'RimWorld17FourDlcHubController.cs') { return @('B', '除外を説明する文またはコメント') }
    if ($name -eq 'DlcProgressionModel.cs' -and $line -notmatch 'Invalid milestone ID') { return @('C', '検出・報告のみで例外拒否しない') }
    if ($name -eq 'RimWorld17PurePortAdapters.cs') { return @('C', 'strict=false で有効状態を観測し、例外拒否しない') }
    if ($name -eq 'RimWorldAdapterContracts.cs') {
        if ($line -match 'if \(anomaly && strict\)') { return @('A', 'strict=true の場合に例外を送出') }
        return @('C', '状態の保持・警告または非厳格経路。単独では拒否しない')
    }
    if ($name -eq 'FourDlcSynergyMatrixModel.cs') {
        if ($line -match 'return !anomalyRequested|Fail closed') { return @('A', '要求を false により拒否する判定') }
        return @('C', '監査状態の記録または要求の受け渡し。例外拒否ではない')
    }
    if ($name -eq 'WorldUiViewModelProjection.cs') { return @('C', '開始カードの無効化・警告。全入力の例外拒否ではない') }
    if ($name -match '^(DiagnosticSupportBundleModel|DeveloperDebugActionContract|RimWorld17DebugActionsBridge|FullDistributionVerificationModel|GrandMasterReleaseAuditV4Model|NativeSmokeScenarioSpecModel)\.cs$') { return @('C', '診断・未証明状態・試験記述であり強制ガードではない') }
    if ($name -eq 'SteamWorkshopPublishingPackModel.cs') { return @('C', '公開用の属性・除外宣言の生成。入力拒否ではない') }
    if ($name -eq 'ModLoadOrderCompatibilityModel.cs') { return @('C', 'ロード順診断の識別・警告。例外拒否ではない') }
    if ($name -eq 'PreLaunchModPackAuditModel.cs' -and $line -match 'Schema\(|rejection.Decision') { return @('C', '除外入力による負の監査フィクスチャ') }
    if ($name -eq 'FourDlcSynergyMatrixModel.cs' -or $name -eq 'RimWorld17FourDlcHubController.cs') { return @('C', '監査または説明') }
    if ($name -eq 'RimWorld17ColonyMapHost.cs') { return @('A', '対象パックを識別し在庫・研究の収集から除外。例外拒否ではない') }
    if ($name -eq 'CultureExchangeAndStartsModel.cs') { return @('A', '除外パッケージ ID と依存関係違反検出') }
    if ($name -eq 'RimWorld17DefCrossReferenceValidator.cs') { return @('A', '定義を走査して除外参照を検出しエラーにする') }
    if ($name -eq 'SaveSchemaMigrationAuditModel.cs') { return @('A', '移行要求を拒否結果にする。例外ではない') }
    if ($name -eq 'FactionReplacementAndSwarmModel.cs') { return @('A', '除外語を検出し例外または違反記録とする') }
    if ($line -match 'IndexOf\("anomaly"|P12Validation\.Anomaly\(|AnomalyPackageId|ExcludedInput|ANOMALY_REFERENCE') { return @('A', '除外参照の拒否または監査違反の検出') }
    return @('C', '防御強制または文書上の除外明記と確認できない参照')
}
function Bytes-Hash([byte[]]$bytes) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($sha.ComputeHash($bytes))).Replace('-', '') } finally { $sha.Dispose() }
}
function Zip-Scan([string]$name, [byte[]]$bytes) {
    $raw = $latin.GetString($bytes)
    $leOffsets = @{}
    foreach ($m in [regex]::Matches($raw, $rx[1].Pattern)) { $leOffsets[$m.Index] = $true }
    $binaryHash = Bytes-Hash $bytes
    foreach ($spec in $rx) {
        foreach ($hit in [regex]::Matches($raw, $spec.Pattern)) {
            # A UTF-16LE match preceded by a zero byte also resembles a BE match
            # shifted left one byte. It is one physical sequence, not two hits.
            if ($spec.Name -eq 'UTF-16BE' -and $leOffsets.ContainsKey($hit.Index + 1)) { continue }
            $category = 'C'; $reason = 'バイナリ等の文字列断片のみでは実行時の強制を証明できないため要確認'
            $start = [Math]::Max(0, $hit.Index - 35); $end = [Math]::Min($bytes.Length, $hit.Index + $hit.Length + 55)
            $hex = [BitConverter]::ToString($bytes, $start, $end - $start)
            $description = 'hex[' + $start + '..' + ($end - 1) + ']=' + $hex
            if ($name -like '*.dll' -and $spec.Name -eq 'ASCII/UTF-8') {
                $wordStart = $hit.Index; $wordEnd = $hit.Index + $hit.Length
                while ($wordStart -gt 0 -and [int]$raw[$wordStart - 1] -ge 32 -and [int]$raw[$wordStart - 1] -le 126) { $wordStart-- }
                while ($wordEnd -lt $raw.Length -and [int]$raw[$wordEnd] -ge 32 -and [int]$raw[$wordEnd] -le 126) { $wordEnd++ }
                $word = $raw.Substring($wordStart, $wordEnd - $wordStart)
                $description = $word + '; ' + $description
                $reason = 'DLL 内の識別子またはバイト列。実行時の強制は未確認'
                if ($word -eq 'MovedToOtherHolderAnomaly') { $reason = '所有先移動の異常を示す一般語の識別子' }
            }
            if ($name -like '*.dll' -and $spec.Name -eq 'UTF-16LE') {
                $sampleStart = [Math]::Max(0, $hit.Index - 60)
                if (($sampleStart % 2) -ne ($hit.Index % 2)) { $sampleStart++ }
                $sampleLength = [Math]::Min($bytes.Length - $sampleStart, 154); $sampleLength -= ($sampleLength % 2)
                $sample = [Text.Encoding]::Unicode.GetString($bytes, $sampleStart, $sampleLength) -replace '[^\x20-\x7e]', '.'
                $description = $sample + '; ' + $description
                # These offsets were inspected as explanatory text in these exact DLLs.
                # Other binaries or new offsets remain C rather than inheriting a guess.
                if (($binaryHash -eq 'CAAAC36E989D76975AD4919F4C4FB9BD6CAFC60D545CABBC8C4C73381C6F41B9' -and $hit.Index -in @(875538, 875662, 939468, 939552)) -or
                    ($binaryHash -eq '1B3B64B5A91F6EE1DDD9E951380CCFA9C8550FCD9F311950CC6246867CBD38C9' -and $hit.Index -in @(970445, 971820))) {
                    $category = 'B'; $reason = 'DLL 中の除外説明文。内容を確認した特定 SHA-256 とオフセット'
                }
            }
            if ($name -match '^(Docs[/\\]SteamWorkshop_Description_(EN|JA)\.md|README_JA\.txt)$' -and $spec.Name -eq 'ASCII/UTF-8') {
                $text = $utf8.GetString($bytes)
                $category = 'B'; $reason = '配布文書に除外または無効化前提を明記'
                $lineStart = $raw.LastIndexOf("`n", $hit.Index); $lineEnd = $raw.IndexOf("`n", $hit.Index)
                if ($lineStart -lt 0) { $lineStart = -1 }; if ($lineEnd -lt 0) { $lineEnd = $bytes.Length }
                $description = $utf8.GetString($bytes, $lineStart + 1, $lineEnd - $lineStart - 1).Trim()
                if ($description -notmatch '除外|非対応|無効|(?i)exclud') { $category = 'C'; $reason = '文書の該当行に除外表現を確認できない' }
            }
            Add-Row 'ZIP' ($name.Replace('\','/') + '@byte:' + $hit.Index) $spec.Name $category $reason $description
        }
    }
}

$zipBefore = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash
$files = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -File | Sort-Object FullName)
$sourceHashes = @{}
foreach ($file in $files) {
    $bytes = [IO.File]::ReadAllBytes($file.FullName)
    $sourceHashes[$file.FullName] = Bytes-Hash $bytes
    $relative = 'Source/' + $file.FullName.Substring($sourceRoot.Length + 1).Replace('\','/')
    if ($relative -match '(?i)anomaly') { Add-Row 'Source-path' $relative 'path' 'C' 'パス中の参照' $relative }
    if ($file.Extension -ne '.cs') { throw "Unreviewed non-C# Source file: $relative" }
    $text = $utf8.GetString($bytes).TrimStart([char]0xfeff)
    $lines = [regex]::Split($text, '\r\n|\n|\r')
    for ($i = 0; $i -lt $lines.Length; $i++) {
        $line = $lines[$i]
        foreach ($hit in [regex]::Matches($line, '(?i)anomaly')) {
            $class = Source-Class $relative $line
            Add-Row 'Source' ($relative + ':' + ($i + 1) + ':' + ($hit.Index + 1)) 'UTF-8' $class[0] $class[1] $line.Trim()
        }
    }
}
$z = [IO.Compression.ZipFile]::OpenRead($zipPath)
$entryCount = 0; $fileCount = 0
try {
    foreach ($e in $z.Entries) {
        $entryCount++
        if ($e.FullName -match '(?i)anomaly') { Add-Row 'ZIP-path' $e.FullName 'path' 'C' 'ZIP パス中の参照' $e.FullName }
        if ($e.FullName.EndsWith('/') -or $e.FullName.EndsWith('\')) { continue }
        $fileCount++
        $stream = $e.Open(); $memory = New-Object IO.MemoryStream
        try { $stream.CopyTo($memory); $bytes = $memory.ToArray() } finally { $stream.Dispose(); $memory.Dispose() }
        Zip-Scan $e.FullName $bytes
    }
} finally { $z.Dispose() }
if ((Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash -ne $zipBefore) { throw 'ZIP changed during audit.' }
$afterFiles = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -File)
if ($afterFiles.Count -ne $files.Count) { throw 'Source inventory changed during audit.' }
foreach ($file in $afterFiles) {
    if (-not $sourceHashes.ContainsKey($file.FullName) -or (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash -ne $sourceHashes[$file.FullName]) { throw "Source changed during audit: $($file.FullName)" }
}
$output = New-Object 'System.Collections.Generic.List[string]'
$output.Add('# Anomaly 文字列出現箇所監査 — Batch 198a')
$output.Add('')
$output.Add('対象: 配布 ZIP と作業時点の Source 全ファイル。元データは読み取り専用。行と列は 1 始まり、ZIP バイト位置は展開後の 0 始まり。英字の大文字小文字を区別しない。')
$output.Add('ZIP SHA-256: `' + $zipBefore + '`。ZIP エントリ ' + $entryCount + ' 件（ファイル ' + $fileCount + ' 件）、Source ファイル ' + $files.Count + ' 件。')
$output.Add('ASCII/UTF-8 および UTF-16 LE/BE の連続バイトを両方のアラインメントで全 ZIP ファイルに検索。LE の直前のゼロによる 1 バイトずれの BE 重複は同一箇所として 1 件にする。Source は厳格 UTF-8 の各出現を記録。パスも検索。圧縮ストリーム自体・圧縮された画像内部の意味・暗号化・他符号化や難読化表現は対象外。')
$output.Add('A は局所的な拒否・除外・違反検出を含む（例外とは限らない）。B は除外明記。C は意図しない参照の候補に加え、検出のみ・診断・負の試験・DLC と無関係な同綴語・バイナリだけでは判定不能なものを保守的に含み、C 全件が実際の不具合を意味するわけではない。')
$output.Add('DLL は逆コンパイルせず byte 断片を記録。現物 SHA-256 と位置で確認した除外説明のみ B とし、残りは実行時の強制を断定できないため C とした。ソースと ZIP は別標本であり、同一ビルド由来と仮定しない。従ってこの表はゲーム全体で例外拒否が強制される証明ではない。')
$output.Add('')
$output.Add('## 件数')
$output.Add('')
$output.Add('| 対象 | A | B | C | 合計 |')
$output.Add('| --- | ---: | ---: | ---: | ---: |')
foreach ($scope in @('ZIP', 'ZIP-path', 'Source', 'Source-path')) {
    $items = @($rows | Where-Object { $_.Scope -eq $scope })
    $counts = @(foreach ($cat in @('A','B','C')) { @($items | Where-Object { $_.Category -eq $cat }).Count })
    $output.Add(('| {0} | {1} | {2} | {3} | {4} |' -f $scope, $counts[0], $counts[1], $counts[2], $items.Count))
}
$output.Add('')
$output.Add('## 重要な観察')
$output.Add('')
$output.Add('- `Source/Core/RimWorldAdapterContracts.cs:25` は strict=true の場合のみ例外。`Source/Core/RimWorld17PurePortAdapters.cs:20` は strict=false を渡すため、その呼び出し自体は拒否しない。')
$output.Add('- `Source/Core/DlcProgressionModel.cs:160` の入力解析は状態を報告し、Anomaly で例外を送出しない。`Source/World/WorldUiViewModelProjection.cs:165` は開始カードを無効化するが全体的な拒否とは限らない。')
$output.Add('- `MovedToOtherHolderAnomaly` は所有先移動の異常を示す一般語で、DLC 名への参照ではない。')
$output.Add('- 事前に提示された ZIP 70 件と本監査の一致は仮定しない。集計単位は各符号化での文字列出現回数であり、行数・ファイル数とは異なる。')
$output.Add('')
$output.Add('## 全出現箇所')
$output.Add('')
$output.Add('| # | 対象 | 位置 | 符号化 | 区分 | 根拠・注意 | 原文または周辺 bytes |')
$output.Add('| ---: | --- | --- | --- | --- | --- | --- |')
$n = 0
foreach ($row in $rows) {
    $n++
    $output.Add(('| {0} | {1} | {2} | {3} | {4} | {5} | {6} |' -f $n, (Escape-Cell $row.Scope), (Escape-Cell $row.Location), (Escape-Cell $row.Encoding), $row.Category, (Escape-Cell $row.Reason), (Escape-Cell $row.Evidence)))
}
[IO.File]::WriteAllLines($report, $output, (New-Object Text.UTF8Encoding($false)))
Write-Output ('AUDIT_COMPLETE total={0} zip={1} source={2} report={3}' -f $rows.Count, @($rows | Where-Object Scope -eq 'ZIP').Count, @($rows | Where-Object Scope -eq 'Source').Count, $report)
