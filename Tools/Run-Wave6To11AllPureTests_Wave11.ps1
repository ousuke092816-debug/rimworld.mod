param([int]$TimeoutSeconds = 180)
$ErrorActionPreference = 'Stop'
if ($TimeoutSeconds -lt 1) { throw 'TimeoutSeconds must be positive.' }
$root = Split-Path $PSScriptRoot -Parent
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$summary = Join-Path $root 'work\codex-terra-wave11\510a-All106PureTestsSummary.md'
$run = Join-Path $root ('work\codex-terra-wave11\510a-runs\' + [guid]::NewGuid().ToString('N'))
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
$tests = @(Get-ChildItem (Join-Path $root 'Tests') -Directory | Where-Object { $_.Name -match '^Batch(\d+)$' -and (([int]$Matches[1] -ge 242 -and [int]$Matches[1] -le 271) -or ([int]$Matches[1] -ge 282 -and [int]$Matches[1] -le 311) -or ([int]$Matches[1] -ge 322 -and [int]$Matches[1] -le 366) -or [int]$Matches[1] -eq 509) } | ForEach-Object { Get-ChildItem -LiteralPath $_.FullName -Recurse -File -Filter '*.cs' } | Sort-Object FullName)
$discovered = $tests.Count
$batch509 = @($tests | Where-Object { $_.FullName.Substring($root.Length + 1) -match '^Tests[\\/]Batch0*509[\\/]' })
$rows = New-Object 'System.Collections.Generic.List[object]'
foreach ($test in $tests) {
    $relative = $test.FullName.Substring($root.Length + 1)
    $id = [int]([regex]::Match($relative, '[\\/]Batch(\d+)[\\/]').Groups[1].Value)
    $tag = 'Batch' + $id + '-' + $test.BaseName
    $exe = Join-Path $run ($tag + '.exe')
    $compileLog = Join-Path $run ($tag + '.compile.log')
    $outLog = Join-Path $run ($tag + '.stdout.log')
    $errLog = Join-Path $run ($tag + '.stderr.log')
    $count = 0; $failedCount = 0; $status = 'UNMAPPED'; $detail = 'No dependency mapping'; $sources = @()
    if ($id -eq 509 -and ($relative -cne 'Tests\Batch509\Wave11TrueTenModel500YAnd2000FuzzTests.cs' -or $batch509.Count -ne 1)) {
        $detail = 'Expected exactly one canonical Batch509 test'
    }
    elseif ($id -eq 509) {
        $models509 = @(
            'Source\World\CulturalDiplomacyTreatyLedgerModel.cs'
            'Source\World\ReductionSwarmInvasionDoctrineModel.cs'
            'Source\World\LiraNarrativeTensionPacingModel.cs'
            'Source\World\SphereBorderFrictionAndCorridorModel.cs'
            'Source\World\SphereEconomicInflationAndTaxModel.cs'
            'Source\World\RefugeeEvacuationFlowAndShelterModel.cs'
            'Source\Colony\SixSpeciesCrossCultureInheritanceModel.cs'
            'Source\Colony\DelegatedColonyQuotaAndCrisisModel.cs'
            'Source\Colony\HomeOnThisWorldVictoryMilestoneModel.cs'
            'Source\Core\SaveSchemaV1ToV9MigrationPlannerModel.cs'
        )
        $sources = @($models509 | ForEach-Object { Join-Path $root $_ })
        $absent = @($sources | Where-Object { -not (Test-Path -LiteralPath $_ -PathType Leaf) })
        if ($absent.Count -gt 0) {
            $detail = 'Missing model sources: ' + ($absent -join ', ')
            $sources = @()
        }
    }
    else {
        $modelName = ($test.BaseName -replace 'Tests$', '') + '.cs'
        $matches = @(Get-ChildItem (Join-Path $root 'Source') -Recurse -File -Filter $modelName)
        if ($matches.Count -eq 1) { $sources = @($matches[0].FullName) }
        else { $detail = "Expected one model source named $modelName; found $($matches.Count)" }
    }
    if ($sources.Count -gt 0) {
        $cscArgs = @('/nologo','/langversion:5','/warnaserror+','/target:exe',('/out:' + $exe),'/reference:System.Xml.dll', $test.FullName) + $sources
        if ($id -eq 509) { $cscArgs += '/checked+' }
        $old = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
        try { $diagnostics = @(& $compiler @cscArgs 2>&1 | ForEach-Object { $_.ToString() }); $compileCode = $LASTEXITCODE } finally { $ErrorActionPreference = $old }
        [IO.File]::WriteAllLines($compileLog, [string[]]$diagnostics, (New-Object Text.UTF8Encoding($false)))
        if ($compileCode -ne 0 -or $diagnostics.Count -gt 0) { $status = 'COMPILE FAIL'; $detail = 'See compile log' }
        else {
            $process = Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile','-NonInteractive','-ExecutionPolicy','Bypass','-File',('"' + $hostScript + '"'),'-Executable',('"' + $exe + '"')) -WorkingDirectory $root -RedirectStandardOutput $outLog -RedirectStandardError $errLog -PassThru -WindowStyle Hidden
            $null = $process.Handle
            if (-not $process.WaitForExit($TimeoutSeconds * 1000)) { $process.Kill(); $process.WaitForExit(); $status = 'TIMEOUT'; $detail = $TimeoutSeconds.ToString() + ' seconds' }
            else {
                $process.WaitForExit(); $output = [IO.File]::ReadAllText($outLog)
                $reports = [regex]::Matches($output, '(?im)^\s*(?:[^\r\n]*?:\s*)?(?:(\d+)\s+passed\s*[,/]\s*(\d+)\s+failed|(?:passed|assertions)\s*[:=]\s*(\d+)\s*[,;]?\s*failed\s*[:=]\s*(\d+))(?:\s*[,;]\s*assertions\s*[:=]\s*\d+)?\s*$')
                if ($reports.Count -eq 1) { $m = $reports[0]; if ($m.Groups[1].Success) { $count = [int]$m.Groups[1].Value; $failedCount = [int]$m.Groups[2].Value } else { $count = [int]$m.Groups[3].Value; $failedCount = [int]$m.Groups[4].Value } }
                $valid = $process.ExitCode -eq 0 -and $reports.Count -eq 1 -and $count -gt 0 -and $failedCount -eq 0 -and
                    $output -notmatch '(?im)^\s*FAIL(?:\s|:)' -and (Get-Item -LiteralPath $errLog).Length -eq 0
                if ($id -eq 509) {
                    $valid = $valid -and $count -eq 62002 -and
                        $output -cmatch '(?m)^Years=500 Seasons=2000 Steps=60000 ' -and
                        $output -cmatch '(?m)^Final SHA-256=[a-f0-9]{64}\r?$'
                    foreach ($index in 1..10) {
                        $valid = $valid -and $output -cmatch ("(?m)^Model" + $index + ' rejected=200/200\r?$')
                    }
                }
                if ($valid) { $status = 'PASS' } else { $status = 'FAIL' }
                $detail = (($output -split '\r?\n' | Where-Object { $_ -match '(passed|failed|FAIL|UNEXPECTED)' } | Select-Object -Last 2) -join '; ')
                $detail = 'Exit ' + $process.ExitCode + '; ' + $detail
                if (-not $detail) { $detail = 'Exit code ' + $process.ExitCode + '; see logs' }
            }
        }
    }
    $rows.Add([pscustomobject]@{ Test=$relative; Status=$status; Count=$count; Failed=$failedCount; Detail=$detail; Log=$tag })
    Write-Host ($relative + ': ' + $status + ' ' + $detail)
}
foreach ($id in (@(242..271) + @(282..311) + @(322..366) + @(509)) ) {
    if (-not @($rows | Where-Object { $_.Test -match ("^Tests[\\/]Batch" + $id + "[\\/]") }).Count) {
        $rows.Add([pscustomobject]@{ Test=('Tests/Batch' + $id); Status='MISSING'; Count=0; Failed=0; Detail='No C# test discovered'; Log='' })
    }
}
$pass = @($rows | Where-Object { $_.Status -eq 'PASS' }).Count
$bad = $rows.Count - $pass
$total = ($rows | Measure-Object -Property Count -Sum).Sum
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 6, 7, 8 and 11 independent C# tests')
$lines.Add('')
$lines.Add(('UTC: ' + [DateTime]::UtcNow.ToString('u') + '  |  Suites: ' + $rows.Count + '  |  PASS: ' + $pass + '  |  Other: ' + $bad))
$timer.Stop()
$lines.Add(('Elapsed seconds: ' + $timer.Elapsed.TotalSeconds.ToString('F3', [Globalization.CultureInfo]::InvariantCulture)))
$failedAssertions = ($rows | Measure-Object -Property Failed -Sum).Sum
$lines.Add(('Discovered: ' + $discovered + '/106; passed assertions: ' + $total + '; failed assertions: ' + $failedAssertions + '; total reported assertions: ' + ($total + $failedAssertions)))
$lines.Add(('Logs and executables: `' + $run + '`'))
$lines.Add('Discovery: Batch242-271, 282-311, 322-366 and 509. MISSING = no test. UNMAPPED = invalid path, ambiguous suite or missing dependency.')
$lines.Add('Each test is compiled separately using Framework csc /langversion:5 /warnaserror+ and System.Xml; a fresh Windows PowerShell .NET host invokes its Main. Per-suite output, errors and compiler diagnostics are retained in the run directory. Batch509 uses ten explicit model paths. Other sources are matched by filename; ambiguous or missing matches fail.')
$lines.Add('These are offline model tests, not native gameplay or save-compatibility validation.')
$lines.Add('The mandatory product build is a separate check; inspect its output for the actual RimWorld reference version.')
$lines.Add('')
$lines.Add('| Test | Status | Output |')
$lines.Add('| --- | --- | --- |')
foreach ($row in $rows) { $lines.Add(('| ' + $row.Test + ' | ' + $row.Status + ' | ' + ($row.Detail -replace '\|','\|' -replace '[\r\n]+',' ') + ' |')) }
[IO.File]::WriteAllLines($summary, $lines.ToArray(), (New-Object Text.UTF8Encoding($false)))
Write-Host ('Summary: ' + $summary)
if ($bad -gt 0 -or $discovered -ne 106 -or $rows.Count -ne 106) { exit 1 }
exit 0
