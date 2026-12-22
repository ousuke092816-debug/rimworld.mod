$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261219-wave10\481a-Verify408_417Report.md'
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
$report = New-Object 'System.Collections.Generic.List[string]'
$report.Add('# Batch 481a verification')
$failed = $false
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:failed = $true }
    $script:report.Add(('- {0}: {1}; {2}' -f $name, $status, $detail))
}
$paths = @('Source\Core\RimWorld17ThingComp_GenerationalHeirloom.cs', 'Source\Colony\RimWorld17PrisonerParoleRuntimeBridge.cs')
foreach ($path in $paths) {
    $full = Join-Path $root $path
    $s = [IO.File]::ReadAllText($full)
    $report.Add(('## {0}' -f $path))
    $report.Add(('SHA256: {0}' -f (Get-FileHash $full -Algorithm SHA256).Hash))
    $hits = [regex]::Matches($s, '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|System\.Xml\.Linq|\bAnomaly\b', 'IgnoreCase')
    Check 'Forbidden syntax and references (lexical)' ($hits.Count -eq 0) ('matches=' + $hits.Count)
    $keys = @([regex]::Matches($s, '"(INH_(?:Heirloom|ParoleRt)_[^"]+)"') | ForEach-Object { $_.Groups[1].Value })
    $expected = if ($path -like '*Heirloom*') { 4 } else { 5 }
    $duplicates = @($keys | Group-Object | Where-Object { $_.Count -gt 1 })
    Check 'Scribe key uniqueness within file' ($keys.Count -eq $expected -and $duplicates.Count -eq 0) ('keys=' + ($keys -join ', '))
}
$model = [IO.File]::ReadAllText((Join-Path $root 'Source\Colony\PrisonerParoleAndRansomOfferModel.cs'))
Check 'Parole model XML reader settings (lexical)' ($model -match 'DtdProcessing\s*=\s*DtdProcessing\.Prohibit' -and $model -match 'XmlResolver\s*=\s*null') 'Source patterns only; no malicious XML was executed.'
foreach ($entry in @(@('Core','Inheritance\.(World|Colony)'), @('Colony','Inheritance\.World'), @('World','Inheritance\.Colony'))) {
    $hits = @(Get-ChildItem (Join-Path $root ('Source\' + $entry[0])) -Filter '*.cs' -File | Select-String -Pattern ('\b' + $entry[1] + '\b'))
    Check ($entry[0] + ' dependency namespace scan') ($hits.Count -eq 0) ('matches=' + $hits.Count + '; lexical scan, not binary analysis')
}
$report.Add('')
$report.Add('Coverage is incomplete: behavior, all DLC combinations, Anomaly rejection, XML attack inputs, Scribe save/load, simplified Chinese, and full dependency analysis were not exercised. This report does not establish a clean runtime result.')
$report.Add('Usage snapshots unavailable: get_usage_limits is not available in this session.')
[IO.File]::WriteAllLines($out, $report, (New-Object Text.UTF8Encoding($false)))
$report | ForEach-Object { Write-Output $_ }
if ($failed) { exit 1 }
exit 2
