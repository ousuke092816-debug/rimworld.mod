[CmdletBinding()]
param(
    [string]$StagingRoot,
    [string]$ZipPath
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
Add-Type -AssemblyName System.IO.Compression.FileSystem

if (-not $StagingRoot) { $StagingRoot = Join-Path $PSScriptRoot '..\..\work\staging-mods-175036' }
if (-not $ZipPath) {
    $releaseDir = Join-Path $PSScriptRoot '..\..\work\release-package-175037'
    $latest = Get-ChildItem -LiteralPath $releaseDir -Filter 'InheritanceSphere*.zip' -File |
        Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
    if (-not $latest) { throw "No release ZIP found in $releaseDir" }
    $ZipPath = $latest.FullName
}
$StagingRoot = (Resolve-Path -LiteralPath $StagingRoot).Path
$ZipPath = (Resolve-Path -LiteralPath $ZipPath).Path
$mods = @('Inheritance.Core', 'Inheritance.World', 'Inheritance.Colony')
$archive = [IO.Compression.ZipFile]::OpenRead($ZipPath)
$sha = [Security.Cryptography.SHA256]::Create()
$issues = New-Object 'System.Collections.Generic.List[string]'
try {
    Write-Host "Staging: $StagingRoot"
    Write-Host "ZIP: $ZipPath"
    foreach ($mod in $mods) {
        $root = Join-Path $StagingRoot $mod
        if (-not (Test-Path -LiteralPath $root -PathType Container)) { throw "Missing staging MOD: $root" }
        $root = (Resolve-Path -LiteralPath $root).Path.TrimEnd('\')
        $staged = @{}
        foreach ($file in Get-ChildItem -LiteralPath $root -File -Recurse -Force) {
            $relative = $file.FullName.Substring($root.Length + 1).Replace('\', '/')
            if ($relative -match '(^|/)Anomaly(/|$)') { throw "Anomaly path rejected: $relative" }
            if ($staged.ContainsKey($relative)) { throw "Duplicate staging path: $mod/$relative" }
            $stream = $file.OpenRead()
            try { $staged[$relative] = [BitConverter]::ToString($sha.ComputeHash($stream)) }
            finally { $stream.Dispose() }
        }
        $zipped = @{}
        foreach ($entry in $archive.Entries) {
            $path = $entry.FullName.Replace('\', '/')
            if (-not $path.StartsWith($mod + '/', [StringComparison]::OrdinalIgnoreCase)) { continue }
            $relative = $path.Substring($mod.Length + 1)
            if ($relative -match '(^|/)Anomaly(/|$)') { throw "Anomaly path rejected: $path" }
            if (-not $relative -or $relative.EndsWith('/')) { continue }
            if ($relative -match '(^|/)(\.|\.\.)(/|$)' -or $relative.Contains('//')) { throw "Invalid ZIP path: $path" }
            if ($zipped.ContainsKey($relative)) { throw "Duplicate ZIP path: $path" }
            $stream = $entry.Open()
            try { $zipped[$relative] = [BitConverter]::ToString($sha.ComputeHash($stream)) }
            finally { $stream.Dispose() }
        }
        if ($staged.Count -eq 0 -or $zipped.Count -eq 0) { $issues.Add("$mod has no files on one or both sides") }
        foreach ($key in $staged.Keys) {
            if (-not $zipped.ContainsKey($key)) { $issues.Add("ZIP missing: $mod/$key") }
            elseif ($staged[$key] -ne $zipped[$key]) { $issues.Add("SHA-256 differs: $mod/$key") }
        }
        foreach ($key in $zipped.Keys) {
            if (-not $staged.ContainsKey($key)) { $issues.Add("ZIP extra: $mod/$key") }
        }
        Write-Host ("{0}: staging={1}, ZIP={2}" -f $mod, $staged.Count, $zipped.Count)
    }
    if ($issues.Count) {
        $issues | Sort-Object | ForEach-Object { Write-Host "FAIL: $_" }
        throw "Parity failed: $($issues.Count) difference(s)."
    }
    Write-Host 'PASS: all MOD paths and SHA-256 hashes match.'
}
finally {
    $sha.Dispose()
    $archive.Dispose()
}
