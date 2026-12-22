[CmdletBinding()]
param(
    [ValidateSet('low', 'medium', 'high', 'xhigh')]
    [string]$ReasoningEffort = 'xhigh',
    [int]$MaxParallel = 8,
    [switch]$SkipWave5Remainder,
    [string[]]$ParallelPhase1Batches = @(
        '242a','243a','244a','245a','246a','247a','248a','249a','250a','251a',
        '252a','253a','254a','255a','256a','257a','258a','259a','260a','261a',
        '262a','263a','264a','265a','266a','267a','268a','269a','270a','271a',
        '272a','273a','274a','275a','276a','277a','278a'
    ),
    [string[]]$ParallelPhase2Batches = @(
        '242b','243b','244b','245b','246b','247b','248b','249b','250b','251b',
        '252b','253b','254b','255b','256b','257b','258b','259b','260b','261b',
        '262b','263b','264b','265b','266b','267b','268b','269b','270b','271b',
        '272b','273b','274b','275b','276b','277b','278b'
    ),
    [string[]]$SequentialTailBatches = @(
        '279a','279b','280a','280b','281a','281b'
    ),
    [switch]$SkipFinalBundle
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$sprintDir = Join-Path $projectRoot 'work\codex-sprint-20261216-wave6'
$invokeScript = Join-Path $projectRoot 'Tools\Invoke-CodexTerra.ps1'
$pureTestScript = Join-Path $projectRoot 'Build\Run-PureTests.ps1'
$buildScript = Join-Path $projectRoot 'Build\Build-1.7.ps1'
$bundleScript = Join-Path $projectRoot 'Tools\Export-GeminiBugfixBundle.ps1'

if (-not $SkipWave5Remainder) {
    $w5Runner = Join-Path $PSScriptRoot 'Run-CodexTurbo20261216_Wave5.ps1'
    $w5Final = Join-Path $projectRoot 'work\codex-sprint-20261216-wave5\241b-report.md'
    if ((Test-Path -LiteralPath $w5Runner) -and (-not (Test-Path -LiteralPath $w5Final) -or (Get-Item -LiteralPath $w5Final).Length -le 50)) {
        Write-Host "=== Finishing remaining Wave 5 batches (8/40 -> 40/40) first... ==="
        & powershell -NoProfile -ExecutionPolicy Bypass -File $w5Runner -ReasoningEffort $ReasoningEffort -MaxParallel $MaxParallel -SkipWave4Remainder -SkipFinalBundle
    }
}

if (-not (Test-Path -LiteralPath (Join-Path $sprintDir 'prompt-281b.txt'))) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Build-CodexSprint20261216_Wave6.ps1') -SprintDir $sprintDir
}

$summaryLog = Join-Path $sprintDir ('turbo-wave6-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')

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
    Write-Log "=== $phaseLabel : $($queue.Count) pending (MaxParallel=$MaxParallel, Effort=$ReasoningEffort) ==="

    $active = New-Object System.Collections.ArrayList
    while (($queue.Count -gt 0 -and -not $script:limitReached) -or $active.Count -gt 0) {
        while (-not $script:limitReached -and $queue.Count -gt 0 -and $active.Count -lt $MaxParallel) {
            $nextTag = $queue.Dequeue()
            Write-Log "LAUNCH [$phaseLabel] Batch $nextTag ($ReasoningEffort)..."
            [void]$active.Add((Start-CodexProc $nextTag $ReasoningEffort))
            Start-Sleep -Milliseconds 300
        }
        Start-Sleep -Seconds 2
        for ($i = $active.Count - 1; $i -ge 0; $i--) {
            $job = $active[$i]
            if ($job.Proc.HasExited) {
                $job.Proc.WaitForExit()
                $elapsed = [int]((Get-Date) - $job.StartTime).TotalSeconds
                $code = $job.Proc.ExitCode
                if ($code -eq 0 -and (Test-ReportComplete $job.ReportFile)) {
                    $script:completedCount++
                    Write-Log "DONE $($job.Tag) in ${elapsed}s (total completed: $($script:completedCount))"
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

Write-Log "=== CODEX TURBO WAVE 6 STARTED (Effort=$ReasoningEffort, MaxParallel=$MaxParallel) ==="
Run-ParallelPool $ParallelPhase1Batches 'Wave6-Phase1-30ModelsAnd7Audits'
if (-not $limitReached) { Run-ParallelPool $ParallelPhase2Batches 'Wave6-Phase2-30TestsAnd7SelfTests' }

if (-not $limitReached) {
    Write-Log "=== Wave6-Phase3-SequentialTail (Master Runners / 100Y Stress / 300-Case Fuzz / Backlog / Final Review) ==="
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
            Write-Log "DONE $t in ${elapsed}s (total completed: $completedCount)"
        } else {
            Remove-EmptyReport $t
            if (Test-LimitHit $job $job.Proc.ExitCode) { Write-Log "LIMIT HIT on $t (exit=$($job.Proc.ExitCode)). Stopping."; $limitReached = $true; break }
            Write-Log "FAIL $t (exit=$($job.Proc.ExitCode)). Continuing."
        }
    }
}

Write-Log '--- Final Compile Check ---'
try { & powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir (Join-Path $projectRoot 'work\build-codex-w6-verify') | Out-Null; Write-Log "Build-1.7.ps1 exit=$LASTEXITCODE" } catch { Write-Log "Build-1.7.ps1 error: $_" }
try { & powershell -NoProfile -ExecutionPolicy Bypass -File $pureTestScript | Out-Null; Write-Log "Run-PureTests.ps1 exit=$LASTEXITCODE" } catch { Write-Log "Run-PureTests.ps1 error: $_" }
if (-not $SkipFinalBundle) {
    try { & powershell -NoProfile -ExecutionPolicy Bypass -File $bundleScript | Out-Null; Write-Log "Export-GeminiBugfixBundle.ps1 exit=$LASTEXITCODE" } catch { Write-Log "Export-GeminiBugfixBundle.ps1 error: $_" }
}
Write-Log "=== CODEX TURBO WAVE 6 FINISHED (completed=$completedCount, limitReached=$limitReached) ==="
