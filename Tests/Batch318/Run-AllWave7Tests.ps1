param([int]$TimeoutSeconds = 180)
$ErrorActionPreference = 'Stop'
if ($TimeoutSeconds -lt 1) { throw 'TimeoutSeconds must be positive.' }
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$summary = Join-Path $root 'work\codex-sprint-20261218-wave7\318a-Wave7TestSummary.md'
$run = Join-Path $root ('work\batch318a-runs\' + [guid]::NewGuid().ToString('N'))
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
$tests = @(Get-ChildItem (Join-Path $root 'Tests') -Directory | Where-Object { $_.Name -match '^Batch(\d+)$' -and [int]$Matches[1] -ge 282 -and [int]$Matches[1] -le 311 } | ForEach-Object { Get-ChildItem -LiteralPath $_.FullName -Recurse -File -Filter '*.cs' } | Sort-Object FullName)
$rows = New-Object 'System.Collections.Generic.List[object]'
foreach ($test in $tests) {
    $id = [int]([regex]::Match($test.FullName, '[\\/]Batch(\d+)[\\/]').Groups[1].Value)
    $relative = $test.FullName.Substring($root.Length + 1)
    $tag = 'Batch' + $id + '-' + $test.BaseName
    $exe = Join-Path $run ($tag + '.exe')
    $compileLog = Join-Path $run ($tag + '.compile.log')
    $outLog = Join-Path $run ($tag + '.stdout.log')
    $errLog = Join-Path $run ($tag + '.stderr.log')
    $status = 'UNMAPPED'; $detail = 'No dependency mapping'; $sources = @()
    $modelName = ($test.BaseName -replace 'Tests$', '') + '.cs'
    $matches = @(Get-ChildItem (Join-Path $root 'Source') -Recurse -File -Filter $modelName)
    if ($matches.Count -eq 1) { $sources = @($matches[0].FullName) }
    else { $detail = "Expected one model source named $modelName; found $($matches.Count)" }
    if ($sources.Count -gt 0) {
        $cscArgs = @('/nologo','/langversion:5','/warnaserror+','/target:exe',('/out:' + $exe),'/reference:System.Xml.dll', $test.FullName) + $sources
        $old = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
        try { $diagnostics = @(& $compiler @cscArgs 2>&1 | ForEach-Object { $_.ToString() }); $compileCode = $LASTEXITCODE } finally { $ErrorActionPreference = $old }
        [IO.File]::WriteAllLines($compileLog, [string[]]$diagnostics, (New-Object Text.UTF8Encoding($false)))
        if ($compileCode -ne 0) { $status = 'COMPILE FAIL'; $detail = 'See compile log' }
        else {
            $process = Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile','-NonInteractive','-ExecutionPolicy','Bypass','-File',('"' + $hostScript + '"'),'-Executable',('"' + $exe + '"')) -WorkingDirectory $root -RedirectStandardOutput $outLog -RedirectStandardError $errLog -PassThru -WindowStyle Hidden
            $null = $process.Handle
            if (-not $process.WaitForExit($TimeoutSeconds * 1000)) { $process.Kill(); $process.WaitForExit(); $status = 'TIMEOUT'; $detail = $TimeoutSeconds.ToString() + ' seconds' }
            else {
                $process.WaitForExit(); $output = [IO.File]::ReadAllText($outLog)
                if ($process.ExitCode -eq 0) { $status = 'PASS' } else { $status = 'FAIL' }
                $detail = (($output -split '\r?\n' | Where-Object { $_ -match '(passed|failed|FAIL|UNEXPECTED)' } | Select-Object -Last 2) -join '; ')
                $detail = 'Exit ' + $process.ExitCode + '; ' + $detail
                if (-not $detail) { $detail = 'Exit code ' + $process.ExitCode + '; see logs' }
            }
        }
    }
    $rows.Add([pscustomobject]@{ Test=$relative; Status=$status; Detail=$detail; Log=$tag })
    Write-Host ($relative + ': ' + $status + ' ' + $detail)
}
foreach ($id in 282..311) {
    if (-not @($rows | Where-Object { $_.Test -match ("^Tests[\\/]Batch" + $id + "[\\/]") }).Count) {
        $rows.Add([pscustomobject]@{ Test=('Tests/Batch' + $id); Status='MISSING'; Detail='No C# test discovered'; Log='' })
    }
}
$pass = @($rows | Where-Object { $_.Status -eq 'PASS' }).Count
$bad = $rows.Count - $pass
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 7 independent C# tests')
$lines.Add('')
$lines.Add(('UTC: ' + [DateTime]::UtcNow.ToString('u') + '  |  Suites: ' + $rows.Count + '  |  PASS: ' + $pass + '  |  Other: ' + $bad))
$lines.Add(('Logs and executables: `' + $run + '`'))
$lines.Add('Discovery: all C# files recursively under Tests/Batch282 through Batch311; missing batches are failures.')
$lines.Add('Each test is compiled separately using Framework csc /langversion:5 /warnaserror+ and System.Xml; a fresh Windows PowerShell .NET host invokes its Main. Per-suite output, errors and compiler diagnostics are retained in the run directory. Model sources are matched by filename; ambiguous or missing matches fail.')
$lines.Add('These are offline model tests, not native gameplay or save-compatibility validation.')
$lines.Add('The mandatory product build is a separate check; inspect its output for the actual RimWorld reference version.')
$lines.Add('')
$lines.Add('| Test | Status | Output |')
$lines.Add('| --- | --- | --- |')
foreach ($row in $rows) { $lines.Add(('| ' + $row.Test + ' | ' + $row.Status + ' | ' + ($row.Detail -replace '\|','\|' -replace '[\r\n]+',' ') + ' |')) }
[IO.File]::WriteAllLines($summary, $lines.ToArray(), (New-Object Text.UTF8Encoding($false)))
Write-Host ('Summary: ' + $summary)
if ($bad -gt 0 -or $rows.Count -eq 0) { exit 1 }
exit 0
