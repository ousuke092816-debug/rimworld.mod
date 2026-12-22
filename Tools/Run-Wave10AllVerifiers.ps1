[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root 'work\codex-sprint-20261219-wave10'
$run = Join-Path $work ('483a-run-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($run)
$source = [IO.File]::ReadAllText((Join-Path $root 'Tools\Build-CodexSprint20261219_Wave10.ps1'))
$tasks = [regex]::Matches($source, "(?m)^\s*TaskB='([^\r\n]*)'")
$safe = @(464,465,467,468,469,470,474)
$rows = New-Object 'System.Collections.Generic.List[string]'
$pass = 0
for ($id = 457; $id -le 482; $id++) {
    $task = if (($id - 457) -lt $tasks.Count) { $tasks[$id - 457].Groups[1].Value } else { '' }
    $matches = [regex]::Matches($task, 'Tools\\([^`\s]+\.ps1)')
    $name = if ($matches.Count) { $matches[$matches.Count - 1].Groups[1].Value } else { '' }
    $candidates = @()
    if ($name) {
        $candidates = @((Join-Path $root ('Tools\' + $name)), (Join-Path $work ('Tools\' + $name)) | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf })
    }
    $status = 'BLOCKED'; $detail = 'No verifier specified or found'
    if ($candidates.Count -gt 1) { $detail = 'Ambiguous verifier paths' }
    elseif ($candidates.Count -eq 1) {
        $detail = $candidates[0].Substring($root.Length + 1)
        if ($id -in $safe) {
            $argsList = @('-NoProfile','-ExecutionPolicy','Bypass','-File',$candidates[0])
            if ($id -eq 465) { $argsList += @('-Report',(Join-Path $run '465b-report.md')) }
            if ($id -eq 474) { $argsList += @('-ReportPath',(Join-Path $run '474b-report.md')) }
            $ErrorActionPreference = 'Continue'
            $output = @(& powershell.exe @argsList 2>&1 | ForEach-Object { $_.ToString() })
            $code = $LASTEXITCODE
            $ErrorActionPreference = 'Stop'
            [IO.File]::WriteAllLines((Join-Path $run ($id.ToString() + 'b.log')), [string[]]$output, (New-Object System.Text.UTF8Encoding($false)))
            if ($code -eq 0) { $status = 'PASS'; $pass++ } else { $status = 'FAIL' }
            $detail += "; exit=$code; log=${id}b.log"
        } else { $detail += '; not run: writes shared artifacts or execution contract not isolated' }
    }
    $rows.Add("| ${id}b | $status | $detail |")
}
$lines = @('# Wave 10 master verification', '', "Result: $pass/26 PASS; gate FAIL.", '', "Run artifacts: $run", '', 'Only verifiers with reviewed isolated or read-only output contracts were executed. BLOCKED is not PASS. Discovery uses the Batch TaskB declarations; batches without a named script are reported missing.', '', '| Batch | Result | Evidence |', '| --- | --- | --- |') + $rows.ToArray() + @('', 'The existing scripts may test only a subset of their batch requirements; exit 0 is not proof of game runtime, save compatibility, or full language coverage.', 'Usage-limit tool unavailable; start/end observations missing.')
[IO.File]::WriteAllLines((Join-Path $work '483a-Wave10MasterVerifierSummary.md'), [string[]]$lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | Write-Output
if ($pass -ne 26) { exit 1 }
