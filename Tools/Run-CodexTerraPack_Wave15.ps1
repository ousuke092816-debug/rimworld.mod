[CmdletBinding()]
param(
    [ValidateSet('low', 'medium', 'high', 'xhigh')]
    [string]$ReasoningEffort = 'high',
    [string]$Model = 'gpt-6.1-terra',
    [int]$MaxParallel = 16,
    [int]$MaxTransientRetries = 2,
    [string[]]$ParallelPhase1Batches = @(
        '666a','667a','668a','669a','670a','671a','672a','673a',
        '674a','675a','676a','677a','678a','679a','680a','681a','682a','683a',
        '684a','685a','686a','687a','688a','689a','690a','691a','692a'
    ),
    [string[]]$ParallelPhase2Batches = @(
        '666b','667b','668b','669b','670b','671b','672b','673b',
        '674b','675b','676b','677b','678b','679b','680b','681b','682b','683b',
        '684b','685b','686b','687b','688b','689b','690b','691b','692b'
    ),
    [string[]]$SequentialTailBatches = @(
        '693a','693b','694a','694b','695a','695b'
    )
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$sprintDir = Join-Path $projectRoot 'work\codex-terra-wave15'
$invokeScript = Join-Path $projectRoot 'Tools\Invoke-CodexTerra.ps1'

if (-not (Test-Path -LiteralPath (Join-Path $sprintDir 'prompt-695b.txt'))) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Build-CodexTerraPack_Wave15.ps1') -SprintDir $sprintDir
}

$summaryLog = Join-Path $sprintDir ('terra-wave15-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')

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
function Start-CodexProc([string]$tag, [string]$effort, [int]$attempt) {
    $promptFile = Join-Path $sprintDir ("prompt-$tag.txt")
    $reportFile = Join-Path $sprintDir ("$tag-report.md")
    $stdoutLog = Join-Path $sprintDir ("$tag-stdout.log")
    $stderrLog = Join-Path $sprintDir ("$tag-stderr.log")
    $argList = @(
        '-NoProfile', '-ExecutionPolicy', 'Bypass',
        '-File', "`"$invokeScript`"",
        '-Model', $Model,
        '-Sandbox', 'workspace-write',
        '-ReasoningEffort', $effort,
        '-PromptFile', "`"$promptFile`"",
        '-OutputFile', "`"$reportFile`""
    )
    $proc = Start-Process -FilePath 'powershell.exe' -ArgumentList $argList -WorkingDirectory $projectRoot -PassThru -NoNewWindow -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog
    $null = $proc.Handle
    return @{
        Tag = $tag; Proc = $proc; StartTime = Get-Date; Attempt = $attempt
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
$failedCount = 0
$limitReached = $false

function Run-ParallelPool([string[]]$tags, [string]$phaseLabel) {
    $queue = New-Object System.Collections.Generic.Queue[hashtable]
    foreach ($t in $tags) {
        $rp = Join-Path $sprintDir ("$t-report.md")
        if (Test-ReportComplete $rp) { Write-Log "SKIP $t (already done)"; continue }
        Remove-EmptyReport $t
        if (-not (Test-Path -LiteralPath (Join-Path $sprintDir ("prompt-$t.txt")))) { Write-Log "MISSING prompt-$t.txt"; continue }
        $queue.Enqueue(@{ Tag = $t; Attempt = 1 })
    }
    if ($queue.Count -eq 0) { Write-Log "=== $phaseLabel : 0 pending ==="; return }
    Write-Log "=== [TERRA WAVE 15] $phaseLabel : $($queue.Count) pending (Model=$Model, MaxParallel=$MaxParallel, Effort=$ReasoningEffort) ==="

    $active = New-Object System.Collections.ArrayList
    while (($queue.Count -gt 0 -and -not $script:limitReached) -or $active.Count -gt 0) {
        while (-not $script:limitReached -and $queue.Count -gt 0 -and $active.Count -lt $MaxParallel) {
            $item = $queue.Dequeue()
            Write-Log "LAUNCH [$phaseLabel] Batch $($item.Tag) ($Model / $ReasoningEffort, try=$($item.Attempt)) [active=$($active.Count + 1)/$MaxParallel]"
            [void]$active.Add((Start-CodexProc $item.Tag $ReasoningEffort $item.Attempt))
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
                    } elseif ($job.Attempt -le $MaxTransientRetries) {
                        $nextTry = $job.Attempt + 1
                        Write-Log "RETRY $($job.Tag) (exit=$code, elapsed=${elapsed}s) -> queueing try=$nextTry"
                        $queue.Enqueue(@{ Tag = $job.Tag; Attempt = $nextTry })
                    } else {
                        $script:failedCount++
                        Write-Log "FAIL $($job.Tag) after $($job.Attempt) tries (exit=$code, elapsed=${elapsed}s). Check $($job.StderrLog)"
                    }
                }
                $active.RemoveAt($i)
            }
        }
    }
}

Write-Log "=== CODEX TERRA WAVE 15 STARTED (60 batches, Model=$Model, Effort=$ReasoningEffort, MaxParallel=$MaxParallel) ==="
Run-ParallelPool $ParallelPhase1Batches 'Wave15-Phase1-8XmlPacks-10Models-4Locales-Hub-Tooling'
if (-not $limitReached) { Run-ParallelPool $ParallelPhase2Batches 'Wave15-Phase2-27IndependentVerifiers' }

if (-not $limitReached) {
    Write-Log "=== Wave15-Phase3-SequentialTail (10 PureTests / Content Master / Asset Index / Final Summary) ==="
    foreach ($t in $SequentialTailBatches) {
        if ($limitReached) { break }
        $rp = Join-Path $sprintDir ("$t-report.md")
        if (Test-ReportComplete $rp) { Write-Log "SKIP $t (already done)"; continue }
        Remove-EmptyReport $t
        if (-not (Test-Path -LiteralPath (Join-Path $sprintDir ("prompt-$t.txt")))) { continue }
        Write-Log "LAUNCH [Sequential] Batch $t ($Model / $ReasoningEffort)..."
        $job = Start-CodexProc $t $ReasoningEffort 1
        $job.Proc.WaitForExit()
        $elapsed = [int]((Get-Date) - $job.StartTime).TotalSeconds
        if ($job.Proc.ExitCode -eq 0 -and (Test-ReportComplete $job.ReportFile)) {
            $completedCount++
            Write-Log "DONE $t in ${elapsed}s (completed: $completedCount)"
        } else {
            Remove-EmptyReport $t
            if (Test-LimitHit $job $job.Proc.ExitCode) { Write-Log "LIMIT HIT on $t (exit=$($job.Proc.ExitCode)). Stopping."; $limitReached = $true; break }
            $failedCount++
            Write-Log "FAIL $t (exit=$($job.Proc.ExitCode)). Continuing."
        }
    }
}

Write-Log "=== CODEX TERRA WAVE 15 FINISHED (completed=$completedCount, failed=$failedCount, limitReached=$limitReached) ==="
