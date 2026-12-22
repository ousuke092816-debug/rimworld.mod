param([int]$TimeoutSeconds = 180, [bool]$UseWave19Batch253Fix = $true)
$ErrorActionPreference = 'Stop'
if ($TimeoutSeconds -lt 1) { throw 'TimeoutSeconds must be positive.' }
$root = Split-Path $PSScriptRoot -Parent
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$runId = [guid]::NewGuid().ToString('N')
$summary = Join-Path $root 'work\codex-terra-wave22\861a-MasterRunnerSummary.md'
$run = Join-Path $root ('work\codex-terra-wave22\861a-runs\' + $runId)
New-Item -ItemType Directory -Path $run -Force | Out-Null
$hostScript = Join-Path $run 'Host.ps1'
$hostSource = @'
param([string]$Executable)
$ErrorActionPreference = 'Stop'
try {
    $entry = [Reflection.Assembly]::LoadFrom($Executable).EntryPoint
    if ($null -eq $entry -or ($entry.ReturnType -ne [int] -and $entry.ReturnType -ne [void])) { throw 'Expected integer or void Main' }
    $p = $entry.GetParameters()
    if ($p.Count -eq 0) { $result = $entry.Invoke($null, $null) }
    elseif ($p.Count -eq 1 -and $p[0].ParameterType -eq [string[]]) {
        $a = New-Object object[] 1
        $a[0] = [string[]]@()
        $result = $entry.Invoke($null, $a)
    } else { throw 'Unsupported Main signature' }
    if ($entry.ReturnType -eq [void]) { exit [Environment]::ExitCode }
    exit [int]$result
} catch { [Console]::Error.WriteLine($_.Exception.ToString()); exit 1 }
'@
[IO.File]::WriteAllText($hostScript, $hostSource, (New-Object Text.UTF8Encoding($false)))
$timer = [Diagnostics.Stopwatch]::StartNew()
$oldIds = @(242..271) + @(282..311) + @(322..366) + @(645..654) + @(674..683) + @(737..746) + @(764..773)
$newIds = @(796) + @(799..808) + @(847..853) + @(867..870)
$tests = @(foreach ($id in $oldIds) {
    if ($id -eq 253 -and $UseWave19Batch253Fix) { continue }
    $dir = Join-Path $root ('Tests\Batch' + $id)
    if (Test-Path $dir) { Get-ChildItem -LiteralPath $dir -Recurse -File -Filter '*Tests.cs' }
}) + @(foreach ($id in $newIds) {
    $wave = if ($id -ge 867) { 22 } elseif ($id -ge 847) { 21 } else { 19 }
    $dir = Join-Path $root ('work\codex-terra-wave' + $wave + '\pure-models\' + $id)
    if (Test-Path $dir) { Get-ChildItem -LiteralPath $dir -Recurse -File -Filter '*Tests.cs' }
})
$discovered = $tests.Count
$rows = New-Object 'System.Collections.Generic.List[object]'
foreach ($test in $tests) {
    $idMatch = [regex]::Match($test.FullName, '[\\/](?:Batch|pure-models[\\/])(\d+)[\\/]')
    $id = [int]$idMatch.Groups[1].Value
    $relative = $test.FullName.Substring($root.Length + 1)
    $tag = 'Batch' + $id + '-' + $test.BaseName + '-' + [guid]::NewGuid().ToString('N')
    $testRun = Join-Path $run $tag
    New-Item -ItemType Directory -Path $testRun | Out-Null
    $exe = Join-Path $testRun 'test.exe'
    $compileLog = Join-Path $testRun 'compile.log'
    $outLog = Join-Path $testRun 'stdout.log'
    $errLog = Join-Path $testRun 'stderr.log'
    $count = 0; $failedCount = 0; $status = 'MISSING'; $detail = 'No dependency mapping'; $sources = @()
    $modelName = ($test.BaseName -replace 'Tests$', '') + '.cs'
    if ($id -ge 796) { $matches = @(Get-ChildItem -LiteralPath $test.DirectoryName -File -Filter $modelName) }
    else { $matches = @(Get-ChildItem (Join-Path $root 'Source') -Recurse -File -Filter $modelName) }
    if ($matches.Count -eq 1) { $sources = @($matches[0].FullName) }
    else { $detail = "Expected one model source named $modelName; found $($matches.Count)" }
    if ($sources.Count -gt 0) {
        $cscArgs = @('/nologo','/langversion:5','/warnaserror+','/target:exe',('/out:' + $exe),'/reference:System.Xml.dll', $test.FullName) + $sources
        $old = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
        try { $diagnostics = @(& $compiler @cscArgs 2>&1 | ForEach-Object { $_.ToString() }); $compileCode = $LASTEXITCODE } finally { $ErrorActionPreference = $old }
        [IO.File]::WriteAllLines($compileLog, [string[]]$diagnostics, (New-Object Text.UTF8Encoding($false)))
        if ($compileCode -ne 0) { $status = 'COMPILE_FAIL'; $detail = 'See compile log' }
        else {
            $process = Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile','-NonInteractive','-ExecutionPolicy','Bypass','-File',('"' + $hostScript + '"'),'-Executable',('"' + $exe + '"')) -WorkingDirectory $root -RedirectStandardOutput $outLog -RedirectStandardError $errLog -PassThru -WindowStyle Hidden
            $null = $process.Handle
            if (-not $process.WaitForExit($TimeoutSeconds * 1000)) { $process.Kill(); $process.WaitForExit(); $status = 'FAIL'; $detail = 'Timeout after ' + $TimeoutSeconds.ToString() + ' seconds' }
            else {
                $process.WaitForExit(); $output = [IO.File]::ReadAllText($outLog)
                $m = [regex]::Match($output, '(?im)^\s*(?:[^\r\n]*?:\s*)?(?:(\d+)\s+passed\s*[,/]\s*(\d+)\s+failed|(?:passed|assertions)\s*[:=]\s*(\d+)\s*[,;]?\s*failed\s*[:=]\s*(\d+))(?:\s*[,;]\s*assertions\s*[:=]\s*\d+)?\s*$')
                if ($m.Success) { if ($m.Groups[1].Success) { $count = [int]$m.Groups[1].Value; $failedCount = [int]$m.Groups[2].Value } else { $count = [int]$m.Groups[3].Value; $failedCount = [int]$m.Groups[4].Value } }
                $alt = [regex]::Match($output, '(?im)^\s*PASS(?:\s*:\s*|\s+)(?:assertions\s*=\s*(\d+)|(\d+)\s+assertions)')
                if (-not $m.Success -and $alt.Success) { if ($alt.Groups[1].Success) { $count = [int]$alt.Groups[1].Value } else { $count = [int]$alt.Groups[2].Value } }
                $triple = [regex]::Match($output, '(?im)^\s*assertions\s*:\s*(\d+)\s*;\s*passed\s*:\s*(\d+)\s*;\s*failed\s*:\s*(\d+)\s*$')
                if ($triple.Success -and [int]$triple.Groups[1].Value -eq ([int]$triple.Groups[2].Value + [int]$triple.Groups[3].Value)) { $count = [int]$triple.Groups[2].Value; $failedCount = [int]$triple.Groups[3].Value } else { $triple = $null }
                $assertionsFormat = [regex]::Match($output, '(?im)^\s*assertions\s*:\s*(\d+)\s*;\s*failures\s*:\s*(\d+)\s*$')
                if ($assertionsFormat.Success -and [int]$assertionsFormat.Groups[2].Value -le [int]$assertionsFormat.Groups[1].Value) {
                    $failedCount = [int]$assertionsFormat.Groups[2].Value
                    $count = [int]$assertionsFormat.Groups[1].Value - $failedCount
                } else { $assertionsFormat = $null }
                $stderr = [IO.File]::ReadAllText($errLog)
                if ($process.ExitCode -eq 0 -and ($m.Success -or $alt.Success -or $null -ne $triple -or $null -ne $assertionsFormat) -and $count -gt 0 -and $failedCount -eq 0 -and ($output + "`n" + $stderr) -notmatch '(?im)^\s*FAIL(?:\s|:)') { $status = 'PASS' } else { $status = 'FAIL' }
                $detail = ((($output + "`n" + $stderr) -split '\r?\n' | Where-Object { $_ -match '(passed|failed|FAIL|UNEXPECTED)' } | Select-Object -Last 2) -join '; ')
                $detail = 'Exit ' + $process.ExitCode + '; ' + $detail
                if (-not $detail) { $detail = 'Exit code ' + $process.ExitCode + '; see logs' }
            }
        }
    }
    $rows.Add([pscustomobject]@{ Test=$relative; Status=$status; Count=$count; Failed=$failedCount; Detail=$detail; Log=$tag })
    Write-Host ($relative + ': ' + $status + ' ' + $detail)
}
foreach ($id in ($oldIds + $newIds)) {
    if ($id -eq 253 -and $UseWave19Batch253Fix) { continue }
    if ($id -ge 796) { $wave = if ($id -ge 867) { 22 } elseif ($id -ge 847) { 21 } else { 19 }; $pattern = '^work[\\/]codex-terra-wave' + $wave + '[\\/]pure-models[\\/]' + $id + '[\\/]' } else { $pattern = '^Tests[\\/]Batch' + $id + '[\\/]' }
    if (-not @($rows | Where-Object { $_.Test -match $pattern }).Count) {
        $rows.Add([pscustomobject]@{ Test=('Batch' + $id); Status='MISSING'; Count=0; Failed=0; Detail='No C# test discovered'; Log='' })
    }
}
$pass = @($rows | Where-Object { $_.Status -eq 'PASS' }).Count
$bad = $rows.Count - $pass
$total = ($rows | Measure-Object -Property Count -Sum).Sum
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 6-19, 21 and 22 independent C# tests')
$lines.Add(('Batch 253 original: ' + $(if ($UseWave19Batch253Fix) { 'NOT RUN; substituted by Batch 796 V2; original status unknown in this run' } else { 'executed; see Batch253 row' })))
$lines.Add('')
$lines.Add(('UTC: ' + [DateTime]::UtcNow.ToString('u') + '  |  Suites: ' + $rows.Count + '  |  PASS: ' + $pass + '  |  Other: ' + $bad))
$timer.Stop()
$lines.Add(('Elapsed seconds: ' + $timer.Elapsed.TotalSeconds.ToString('F3', [Globalization.CultureInfo]::InvariantCulture)))
$failedAssertions = ($rows | Measure-Object -Property Failed -Sum).Sum
$lines.Add(('Discovered: ' + $discovered + '; passed assertions: ' + $total + '; failed assertions: ' + $failedAssertions + '; total reported assertions: ' + ($total + $failedAssertions)))
$lines.Add(('Logs and executables: `' + $run + '`'))
$lines.Add('Discovery: Batch242-271, 282-311, 322-366, 645-654, 674-683, 737-746, 764-773, 796, 799-808, 847-853, 867-870; missing batches are failures.')
$lines.Add('Each test is compiled separately using Framework csc /langversion:5 /warnaserror+ and System.Xml; a fresh Windows PowerShell .NET host invokes its Main. Per-suite output, errors and compiler diagnostics are retained in the run directory. Model sources are matched by filename; ambiguous or missing matches fail.')
$lines.Add('These are offline model tests, not native gameplay or save-compatibility validation.')
$lines.Add('Usage limits: unavailable in this environment; no observation recorded.')
$lines.Add('')
$lines.Add('| Test | Status | Output | Log directory |')
$lines.Add('| --- | --- | --- | --- |')
foreach ($row in $rows) { $lines.Add(('| ' + $row.Test + ' | ' + $row.Status + ' | ' + ($row.Detail -replace '\|','\|' -replace '[\r\n]+',' ') + ' | ' + $row.Log + ' |')) }
[IO.File]::WriteAllLines($summary, $lines.ToArray(), (New-Object Text.UTF8Encoding($false)))
Write-Host ('Summary: ' + $summary)
if ($bad -gt 0) { exit 1 }
exit 0
