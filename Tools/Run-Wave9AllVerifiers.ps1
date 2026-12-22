param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261218-wave9'
$run = Join-Path $out ('452a-run-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $run | Out-Null
function Copy-Tree([string]$source, [string]$destination) {
    & robocopy $source $destination /E /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Copy failed: $source ($LASTEXITCODE)" }
}
foreach ($dir in @('Source','Mods','Build')) { Copy-Tree (Join-Path $root $dir) (Join-Path $run $dir) }
$tools = Join-Path $run 'Tools'
New-Item -ItemType Directory -Force -Path $tools | Out-Null
$work = Join-Path $run 'work\codex-sprint-20261218-wave9'
New-Item -ItemType Directory -Force -Path $work | Out-Null
Copy-Tree (Join-Path $out 'content-xml') (Join-Path $work 'content-xml')
$results = New-Object 'System.Collections.Generic.List[object]'
$ids = @(382..421) + @(437..451)
foreach ($id in $ids) {
    $pattern = if ($id -le 421) { "Verify-Batch${id}*_Wave9.ps1" } else { "Test-ContentPack${id}_Wave9.ps1" }
    $matches = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter $pattern -File)
    $log = Join-Path $work ("452a-${id}.log")
    $report = Join-Path $work ("${id}b-Verification.md")
    $code = -1
    $note = ''
    if ($matches.Count -eq 1) {
        $script = $matches[0]
        $copy = Join-Path $tools $script.Name
        $scriptText = [IO.File]::ReadAllText($script.FullName).Replace('C:\Inheritance', $run)
        [IO.File]::WriteAllText($copy, $scriptText, (New-Object Text.UTF8Encoding($true)))
        $oldBuild = Join-Path $root "work\build-codex-w9\b-${id}b"
        if (Test-Path -LiteralPath $oldBuild) { Copy-Tree $oldBuild (Join-Path $run "work\build-codex-w9\b-${id}b") }
        $ErrorActionPreference = 'Continue'
        $captured = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $copy 2>&1 | ForEach-Object { $_.ToString() })
        $code = $LASTEXITCODE
        $ErrorActionPreference = 'Stop'
        [IO.File]::WriteAllLines($log, [string[]]$captured, (New-Object Text.UTF8Encoding($false)))
        if (-not (Test-Path -LiteralPath $report)) { $note = 'Report missing'; $status = 'FAIL' }
        elseif ($code -ne 0) { $note = 'Nonzero exit'; $status = 'FAIL' }
        else { $status = 'PASS' }
    } else { $status = 'FAIL'; $note = "Expected one script; found $($matches.Count)"; $script = $null }
    $results.Add([pscustomobject]@{ Id=$id; Script=$(if ($script) {$script.Name} else {$pattern}); Status=$status; Exit=$code; Note=$note })
    Write-Host ("{0} {1} exit={2}" -f $id,$status,$code)
}
$summary = Join-Path $out '452a-Wave9MasterVerifierSummary.md'
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 9 master verifier summary')
$lines.Add('')
$lines.Add(('UTC: ' + [DateTime]::UtcNow.ToString('o')))
$lines.Add(('PASS: {0}; FAIL: {1}; total: {2}' -f @($results | Where-Object Status -eq 'PASS').Count, @($results | Where-Object Status -eq 'FAIL').Count, $results.Count))
$lines.Add(('Isolated run: ' + $run))
$lines.Add('PASS means process exit 0 and report present; it does not imply game or save compatibility. Reports may contain historical build statements; consult individual logs and reports for actual scope.')
$lines.Add('Usage limits tool unavailable; start/end observations missing.')
$lines.Add('')
$lines.Add('| Batch | Script | Result | Exit | Detail |')
$lines.Add('| --- | --- | --- | ---: | --- |')
foreach ($r in $results) { $lines.Add(('| {0}b | {1} | {2} | {3} | {4} |' -f $r.Id,$r.Script,$r.Status,$r.Exit,$r.Note)) }
[IO.File]::WriteAllLines($summary, $lines, (New-Object Text.UTF8Encoding($false)))
if (@($results | Where-Object Status -eq 'FAIL').Count -gt 0) { exit 1 }
