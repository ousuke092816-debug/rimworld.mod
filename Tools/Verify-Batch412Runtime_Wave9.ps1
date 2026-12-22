param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'Source\Colony\RimWorld17MapComp_CityLandmarkBonus.cs'
$out = Join-Path $root 'work\codex-sprint-20261218-wave9\412b-Verification.md'
$buildDir = Join-Path $root 'work\build-codex-w9\b-412b'
New-Item -ItemType Directory -Path (Split-Path $out -Parent) -Force | Out-Null
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 412b runtime verification')
$lines.Add('')
$lines.Add(('UTC: ' + [DateTime]::UtcNow.ToString('o')))
$lines.Add('')
$lines.Add('Overall: NOT VERIFIED')
if (Test-Path -LiteralPath $source -PathType Leaf) {
    $lines.Add(('Target source found; SHA256: ' + (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash))
    $lines.Add('The source contract, DLC safety, Scribe keys, null handling, assembly metadata and model linkage still require verification. This script does not certify them.')
} else {
    $lines.Add('BLOCKED: Source/Colony/RimWorld17MapComp_CityLandmarkBonus.cs does not exist. Source-specific checks and the expected type/method and model linkage checks cannot be performed.')
}
$lines.Add('')
$lines.Add('## Dedicated build')
$build = Join-Path $root 'Build\Build-1.7.ps1'
$output = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $build -WithWorld -WithColony -OutputDir $buildDir 2>&1 | ForEach-Object { $_.ToString() })
$code = $LASTEXITCODE
if ($code -ne 0 -and ($output -match '(?i)being used by another process|sharing violation|used by another process')) {
    Start-Sleep -Seconds 3
    $output += 'Retry after sharing violation:'
    $output += @(& powershell -NoProfile -ExecutionPolicy Bypass -File $build -WithWorld -WithColony -OutputDir $buildDir 2>&1 | ForEach-Object { $_.ToString() })
    $code = $LASTEXITCODE
}
$lines.Add(('Exit code: ' + $code))
$lines.Add('```text')
foreach ($line in $output) { $lines.Add($line) }
$lines.Add('```')
$lines.Add('Build output applies to the sources present at build time; it does not establish the missing target contract. The build script uses /langversion:5 but does not enable /warnaserror+.')
$lines.Add('Not run: game runtime, 0-DLC execution, save/load, 1.7.5037 compatibility, independent review. Static inspection cannot prove these.')
$lines.Add('Usage limits: get_usage_limits tool unavailable; start/end measurements missing.')
[IO.File]::WriteAllLines($out, $lines, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ('Report: ' + $out)
exit 1
