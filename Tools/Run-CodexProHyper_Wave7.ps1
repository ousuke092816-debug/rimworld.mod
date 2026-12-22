[CmdletBinding()]
param(
    [ValidateSet('low', 'medium', 'high', 'xhigh')]
    [string]$ReasoningEffort = 'high',
    [int]$MaxParallel = 16,
    [switch]$SkipPriorWaves,
    [string[]]$ParallelPhase1Batches = @(
        '282a','283a','284a','285a','286a','287a','288a','289a','290a','291a',
        '292a','293a','294a','295a','296a','297a','298a','299a','300a','301a',
        '302a','303a','304a','305a','306a','307a','308a','309a','310a','311a',
        '312a','313a','314a','315a','316a','317a','319a'
    ),
    [string[]]$ParallelPhase2Batches = @(
        '282b','283b','284b','285b','286b','287b','288b','289b','290b','291b',
        '292b','293b','294b','295b','296b','297b','298b','299b','300b','301b',
        '302b','303b','304b','305b','306b','307b','308b','309b','310b','311b',
        '312b','313b','314b','315b','316b','317b','319b'
    ),
    [string[]]$SequentialTailBatches = @(
        '318a','318b','320a','320b','321a','321b'
    ),
    [switch]$SkipFinalBundle
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$sprintDir = Join-Path $projectRoot 'work\codex-sprint-20261218-wave7'
$invokeScript = Join-Path $projectRoot 'Tools\Invoke-CodexTerra.ps1'
$pureTestScript = Join-Path $projectRoot 'Build\Run-PureTests.ps1'
$buildScript = Join-Path $projectRoot 'Build\Build-1.7.ps1'
$bundleScript = Join-Path $projectRoot 'Tools\Export-GeminiBugfixBundle.ps1'

# Automatically finish Wave 5 remainder (1 batch) + Wave 6 remainder (24 batches) at Pro 16-parallel speed first!
if (-not $SkipPriorWaves) {
    $w5Final = Join-Path $projectRoot 'work\codex-sprint-20261216-wave5\241b-report.md'
    $w5Runner = Join-Path $PSScriptRoot 'Run-CodexTurbo20261216_Wave5.ps1'
    if ((Test-Path -LiteralPath $w5Runner) -and (-not (Test-Path -LiteralPath $w5Final) -or (Get-Item -LiteralPath $w5Final).Length -le 50)) {
        Write-Host "=== [PRO 16x] Finishing Wave 5 remainder first... ==="
        & powershell -NoProfile -ExecutionPolicy Bypass -File $w5Runner -ReasoningEffort $ReasoningEffort -MaxParallel $MaxParallel -SkipWave4Remainder -SkipFinalBundle
    }
    $w6Final = Join-Path $projectRoot 'work\codex-sprint-20261216-wave6\281b-report.md'
    $w6Runner = Join-Path $PSScriptRoot 'Run-CodexTurbo20261216_Wave6.ps1'
    if ((Test-Path -LiteralPath $w6Runner) -and (-not (Test-Path -LiteralPath $w6Final) -or (Get-Item -LiteralPath $w6Final).Length -le 50)) {
        Write-Host "=== [PRO 16x] Finishing Wave 6 remainder first... ==="
        & powershell -NoProfile -ExecutionPolicy Bypass -File $w6Runner -ReasoningEffort $ReasoningEffort -MaxParallel $MaxParallel -SkipWave5Remainder -SkipFinalBundle
    }
}

if (-not (Test-Path -LiteralPath (Join-Path $sprintDir 'prompt-321b.txt'))) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Build-CodexSprint20261218_Wave7.ps1') -SprintDir $sprintDir
}

$summaryLog = Join-Path $sprintDir ('pro-hyper-wave7-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')

function Test-ReportComplete([string]$path) {
    return (Test-Path -LiteralPath $path) -and ((Get-Item -LiteralPath $path).Length -gt 50)
}
function Remove-EmptyReport([string]$tag) {
    $rp = Join-Path $sprintDir ("$tag-report.md")
    if ((Test-Path -LiteralPath $rp) -and ((Get-Item -LiteralPath $rp).Length -le 50)) {
        Remove-Item -LiteralPath $rp -Force -ErrorAction SilentlyContinue
    }
}
function Write-Log([string]$msg) {
    $line = '[{0}] {1}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $msg
    Write-Host $line
    Add-Content -LiteralPath $summaryLog -Value $line -Encoding UTF8
}
function Start-CodexProc([string]$tag, [string]$effort) {
    $promptFile = Join-Path $sprintDir ("prompt-$tag.txt")
    $reportFile = Join-Path $sprintDir ("$tag-report.md")
    $stdoutLog = Join-Path $sprintDir ("$tag-stdout.log")
    $stderrLog = Join-Path $sprintDir ("$tag-stderr.log")
    $argList = @(
        '-NoProfile', '-ExecutionPolicy', 'Bypass',
        '-File', "`"$invokeScript`"",
        '-Sandbox', 'workspace-write',
        '-ReasoningEffort', $effort,
        '-PromptFile', "`"$promptFile`"",
        '-OutputFile', "`"$reportFile`""
    )
    $proc = Start-Process -FilePath 'powershell.exe' -ArgumentList $argList -WorkingDirectory $projectRoot -PassThru -NoNewWindow -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog
    $null = $proc.Handle
    return @{
        Tag = $tag; Proc = $proc; StartTime = Get-Date
        ReportFile = $reportFile; StdoutLog = $stdoutLog; StderrLog = $stderrLog
    }
}
function Test-LimitHit([hashtable]$job, [int]$exitCode) {
    if ($exitCode -eq 0) { return $false }
    foreach ($lf in @($job.StdoutLog, $job.StderrLog)) {
        if (Test-Path -LiteralPath $lf) {
            $txt = Get-Content -LiteralPath $lf -Raw -ErrorAction SilentlyContinue
            if ($txt -match '(?i)(hit your usage limit|usage limit reached|rate limit exceeded|quota exceeded|too many requests|status 429|Try again at|5-hour limit|weekly limit)') {
                return $true
            }
        }
    }
    return $false
}

$completedCount = 0
$limitReached = $false

function Run-ParallelPool([string[]]$tags, [string]$phaseLabel) {
    $queue = New-Object System.Collections.Generic.Queue[string]
    foreach ($t in $tags) {
        $rp = Join-Path $sprintDir ("$t-report.md")
        if (Test-ReportComplete $rp) { Write-Log "SKIP $t (already done)"; continue }
        Remove-EmptyReport $t
        if (-not (Test-Path -LiteralPath (Join-Path $sprintDir ("prompt-$t.txt")))) { Write-Log "MISSING prompt-$t.txt"; continue }
        $queue.Enqueue($t)
    }
    if ($queue.Count -eq 0) { Write-Log "=== $phaseLabel : 0 pending ==="; return }
    Write-Log "=== [PRO HYPER] $phaseLabel : $($queue.Count) pending (MaxParallel=$MaxParallel, Effort=$ReasoningEffort) ==="

    $active = New-Object System.Collections.ArrayList
    while (($queue.Count -gt 0 -and -not $script:limitReached) -or $active.Count -gt 0) {
        while (-not $script:limitReached -and $queue.Count -gt 0 -and $active.Count -lt $MaxParallel) {
            $nextTag = $queue.Dequeue()
            Write-Log "LAUNCH [$phaseLabel] Batch $nextTag ($ReasoningEffort) [active=$($active.Count + 1)/$MaxParallel]"
            [void]$active.Add((Start-CodexProc $nextTag $ReasoningEffort))
            Start-Sleep -Milliseconds 120
        }
        Start-Sleep -Seconds 1
        for ($i = $active.Count - 1; $i -ge 0; $i--) {
            $job = $active[$i]
            if ($job.Proc.HasExited) {
                $job.Proc.WaitForExit()
                $elapsed = [int]((Get-Date) - $job.StartTime).TotalSeconds
                $code = $job.Proc.ExitCode
                if ($code -eq 0 -and (Test-ReportComplete $job.ReportFile)) {
                    $script:completedCount++
                    Write-Log "DONE $($job.Tag) in ${elapsed}s (completed: $($script:completedCount))"
                } else {
                    Remove-EmptyReport $job.Tag
                    if (Test-LimitHit $job $code) {
                        Write-Log "LIMIT HIT on $($job.Tag) (exit=$code, elapsed=${elapsed}s). Draining active jobs."
                        $script:limitReached = $true
                    } else {
                        Write-Log "FAIL $($job.Tag) (exit=$code, elapsed=${elapsed}s). Check $($job.StderrLog)"
                    }
                }
                $active.RemoveAt($i)
            }
        }
    }
}

Write-Log "=== CODEX PRO HYPER-TURBO WAVE 7 STARTED (Effort=$ReasoningEffort, MaxParallel=$MaxParallel) ==="
Run-ParallelPool $ParallelPhase1Batches 'Wave7-Phase1-30ModelsAnd7Audits'
if (-not $limitReached) { Run-ParallelPool $ParallelPhase2Batches 'Wave7-Phase2-30TestsAnd7SelfTests' }

if (-not $limitReached) {
    Write-Log "=== Wave7-Phase3-SequentialTail (Master Runner / 200Y Stress / 500-Case Fuzz / Go-NoGo / Final Review) ==="
    foreach ($t in $SequentialTailBatches) {
        if ($limitReached) { break }
        $rp = Join-Path $sprintDir ("$t-report.md")
        if (Test-ReportComplete $rp) { Write-Log "SKIP $t (already done)"; continue }
        Remove-EmptyReport $t
        if (-not (Test-Path -LiteralPath (Join-Path $sprintDir ("prompt-$t.txt")))) { continue }
        Write-Log "LAUNCH [Sequential] Batch $t ($ReasoningEffort)..."
        $job = Start-CodexProc $t $ReasoningEffort
        $job.Proc.WaitForExit()
        $elapsed = [int]((Get-Date) - $job.StartTime).TotalSeconds
        if ($job.Proc.ExitCode -eq 0 -and (Test-ReportComplete $job.ReportFile)) {
            $completedCount++
            Write-Log "DONE $t in ${elapsed}s (completed: $completedCount)"
        } else {
            Remove-EmptyReport $t
            if (Test-LimitHit $job $job.Proc.ExitCode) { Write-Log "LIMIT HIT on $t (exit=$($job.Proc.ExitCode)). Stopping."; $limitReached = $true; break }
            Write-Log "FAIL $t (exit=$($job.Proc.ExitCode)). Continuing."
        }
    }
}

Write-Log '--- Final Compile & Test Check ---'
try { & powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir (Join-Path $projectRoot 'work\build-codex-w7-final') | Out-Null; Write-Log "Build-1.7.ps1 exit=$LASTEXITCODE" } catch { Write-Log "Build-1.7.ps1 error: $_" }
try { & powershell -NoProfile -ExecutionPolicy Bypass -File $pureTestScript | Out-Null; Write-Log "Run-PureTests.ps1 exit=$LASTEXITCODE" } catch { Write-Log "Run-PureTests.ps1 error: $_" }
if (-not $SkipFinalBundle) {
    try { & powershell -NoProfile -ExecutionPolicy Bypass -File $bundleScript | Out-Null; Write-Log "Export-GeminiBugfixBundle.ps1 exit=$LASTEXITCODE" } catch { Write-Log "Export-GeminiBugfixBundle.ps1 error: $_" }
}
Write-Log "=== CODEX PRO HYPER-TURBO WAVE 7 FINISHED (completed=$completedCount, limitReached=$limitReached) ==="
