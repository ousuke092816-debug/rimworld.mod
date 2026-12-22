[CmdletBinding()]
param(
    [string]$SourcePath = "",
    [string]$WorkRoot = "C:\Inheritance\work"
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($SourcePath)) {
    $dl = Join-Path $env:USERPROFILE "Downloads"
    $cand = Get-ChildItem -LiteralPath $dl -Filter "outputs*.zip" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($null -eq $cand) {
        $cand = Get-ChildItem -LiteralPath $dl -Filter "*InheritanceColab*.zip" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    }
    if ($null -eq $cand) {
        throw "Google Drive からダウンロードした ZIP が見つかりません。-SourcePath に ZIP または解凍フォルダを指定してください。"
    }
    $SourcePath = $cand.FullName
}

$extractRoot = $SourcePath
$tempDir = $null
if ((Test-Path -LiteralPath $SourcePath -PathType Leaf) -and $SourcePath.EndsWith(".zip", [StringComparison]::OrdinalIgnoreCase)) {
    $tempDir = Join-Path $WorkRoot ("colab-import-tmp-" + (Get-Date -Format "yyyyMMdd-HHmmss"))
    New-Item -ItemType Directory -Force -Path $tempDir | Out-Null
    Expand-Archive -LiteralPath $SourcePath -DestinationPath $tempDir -Force
    $extractRoot = $tempDir
}

$copied = 0
$skipped = 0
foreach ($batchName in @("local-strata-batch9-20261217", "local-strata-batch10-20261217")) {
    $found = Get-ChildItem -LiteralPath $extractRoot -Recurse -Directory -Filter $batchName -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($null -eq $found) { continue }
    $srcOut = Join-Path $found.FullName "outputs"
    if (-not (Test-Path -LiteralPath $srcOut)) { continue }
    $dstOut = Join-Path (Join-Path $WorkRoot $batchName) "outputs"
    New-Item -ItemType Directory -Force -Path $dstOut | Out-Null
    foreach ($f in Get-ChildItem -LiteralPath $srcOut -Filter "*.md") {
        $dstFile = Join-Path $dstOut $f.Name
        if ((Test-Path -LiteralPath $dstFile) -and ((Get-Item -LiteralPath $dstFile).Length -gt 80)) {
            $skipped++
        } else {
            Copy-Item -LiteralPath $f.FullName -Destination $dstFile -Force
            $copied++
        }
    }
    $totalNow = (Get-ChildItem -LiteralPath $dstOut -Filter "*.md" | Where-Object { $_.Length -gt 80 }).Count
    Write-Host ("{0}: merged +{1} new (skipped {2}) -> total outputs={3}" -f $batchName, $copied, $skipped, $totalNow)
}

if ($tempDir -and (Test-Path -LiteralPath $tempDir)) {
    Remove-Item -LiteralPath $tempDir -Recurse -Force -ErrorAction SilentlyContinue
}
Write-Output ("COLAB_IMPORT_DONE copied={0} skipped={1}" -f $copied, $skipped)
