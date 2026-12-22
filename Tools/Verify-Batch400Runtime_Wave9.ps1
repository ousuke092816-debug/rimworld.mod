$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root 'Source\Core\RimWorld17HediffComp_SwarmBossCorePhase.cs'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\400b-Verification.md'
$outDir = Join-Path $root 'work\build-codex-w9\b-400b'
$build = Join-Path $root 'Build\Build-1.7.ps1'
New-Item -ItemType Directory -Force (Split-Path -Parent $report) | Out-Null
$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# Batch 400b verification')
$lines.Add('')
$lines.Add('Result: BLOCKED. This is not a runtime or contract PASS.')
$lines.Add('')
$output = & powershell -NoProfile -ExecutionPolicy Bypass -File $build -WithWorld -WithColony -OutputDir $outDir 2>&1
$code = $LASTEXITCODE
if ($code -ne 0 -and (($output | Out-String) -match '(?i)being used by another process|sharing violation|used by another process')) {
    Start-Sleep -Seconds 3
    $output = & powershell -NoProfile -ExecutionPolicy Bypass -File $build -WithWorld -WithColony -OutputDir $outDir 2>&1
    $code = $LASTEXITCODE
}
$lines.Add("Build exit code: $code")
$lines.Add('```text')
foreach ($line in $output) { $lines.Add([string]$line) }
$lines.Add('```')
$diagnostics = @($output | Where-Object { [string]$_ -match '(?i)\b(warning|error)\s+[A-Z]+\d+\s*:' })
$lines.Add("Compiler diagnostic lines: $($diagnostics.Count). Build uses /langversion:5; it does not specify /warnaserror+.")
if (-not (Test-Path -LiteralPath $source -PathType Leaf)) {
    $lines.Add('Target source: MISSING. Batch 400a reports implementation deferred because its model is in World and the requested transition criteria differ.')
} else {
    $lines.Add('Target source now exists, but the substantive checks below have not been implemented. This script must be completed before it can report PASS.')
}
$lines.Add('Unverified: target C# syntax and warnings-as-errors; XML, Anomaly and language checks; dependency direction; Scribe key uniqueness; DLC safety; null handling; target DLL type, public methods and model connection.')
$lines.Add('A successful build of existing sources does not establish these properties or 0-DLC runtime behavior. No game was started.')
$lines.Add('Usage observation: get_usage_limits tool unavailable in this session.')
[IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
exit 1
