param([int]$TimeoutSeconds = 180)
$ErrorActionPreference = 'Stop'
if ($TimeoutSeconds -lt 1) { throw 'TimeoutSeconds must be positive.' }
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$summary = Join-Path $root 'work\codex-sprint-20261216-wave5\239a-Wave4And5TestSummary.md'
$run = Join-Path $root ('work\batch239a-runs\' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run -Force | Out-Null
$hostScript = Join-Path $run 'Host.ps1'
$hostSource = @'
param([string]$Executable)
$ErrorActionPreference = 'Stop'
try {
    $entry = [Reflection.Assembly]::LoadFrom($Executable).EntryPoint
    if ($null -eq $entry -or $entry.ReturnType -ne [int]) { throw 'Expected integer Main' }
    $p = $entry.GetParameters()
    if ($p.Count -eq 0) { $result = $entry.Invoke($null, $null) }
    elseif ($p.Count -eq 1 -and $p[0].ParameterType -eq [string[]]) {
        $a = New-Object object[] 1
        $a[0] = [string[]]@()
        $result = $entry.Invoke($null, $a)
    } else { throw 'Unsupported Main signature' }
    exit [int]$result
} catch { [Console]::Error.WriteLine($_.Exception.ToString()); exit 1 }
'@
[IO.File]::WriteAllText($hostScript, $hostSource, (New-Object Text.UTF8Encoding($false)))
$models = @{
  202='Core\GeneSearchFilterModel.cs'; 203='World\InterStateWarFrontlineEngineModel.cs'
  204='World\IntrigueEvidenceAndFalseFlagModel.cs'; 205='World\OccupationGovernanceSnapshotModel.cs'
  206='World\PlayerCityEvacuationAndRecaptureModel.cs'; 207='World\HomeOnThisWorldCharterModel.cs'
  208='World\InheritanceSphereBulletinModel.cs'; 209='World\PlayerSettlementFourTierModel.cs'
  210='World\DistrictPersistentMarketLedgerModel.cs'; 211='World\LiraSharedCrisisBudgetModel.cs'
  212='Core\NoEmpireRoyaltyProgressionModel.cs'; 213='World\EnemyReplacementReachabilityModel.cs'
  214='Core\OptionalLocalAiSanitizerModel.cs'; 215='Colony\DelegatedTransferCrisisModel.cs'
  216='Core\ModularDependencyMatrixModel.cs'; 217='World\SixNation15PairMonteCarloModel.cs'
  227='World\SwarmFourStageMembraneModel.cs'; 228='World\GenerationalLineageContinuityModel.cs'
  229='World\CityHospitalityAndMarketCycleModel.cs'; 230='Core\CampaignPresetScalingContractModel.cs'
  231='Core\SixSpeciesHairManifestModel.cs'; 232='Core\WorkshopReleaseMetadataContractModel.cs'
  233='Colony\DelegatedCrisisLogisticsTimingModel.cs'
}
$tests = @(Get-ChildItem (Join-Path $root 'Tests') -Directory | Where-Object { $_.Name -match '^Batch(\d+)$' -and [int]$Matches[1] -ge 202 -and [int]$Matches[1] -le 233 } | ForEach-Object { Get-ChildItem -LiteralPath $_.FullName -Recurse -File -Filter '*.cs' } | Sort-Object FullName)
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
    if ($id -eq 219 -or $id -eq 220) { $sources = @(202..217 | ForEach-Object { Join-Path $root ('Source\' + $models[$_]) }) }
    elseif ($models.ContainsKey($id)) { $sources = @((Join-Path $root ('Source\' + $models[$id]))) }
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
$pass = @($rows | Where-Object { $_.Status -eq 'PASS' }).Count
$bad = $rows.Count - $pass
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 4 and 5 independent C# tests')
$lines.Add('')
$lines.Add(('UTC: ' + [DateTime]::UtcNow.ToString('u') + '  |  Suites: ' + $rows.Count + '  |  PASS: ' + $pass + '  |  Other: ' + $bad))
$lines.Add(('Logs and executables: `' + $run + '`'))
$lines.Add('Discovery: all C# files recursively under Tests/Batch202 through Batch233. PowerShell audit scripts are outside this C# run. Batch 218 and 221 have no discovered C# tests.')
$lines.Add('Each test is compiled separately using Framework csc /langversion:5 /warnaserror+ and System.Xml; a fresh Windows PowerShell .NET host invokes its Main. Per-suite output, errors and compiler diagnostics are retained in the run directory. Dependency mappings are by batch; unmapped batches are failures, not skipped passes.')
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
