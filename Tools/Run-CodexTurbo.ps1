[CmdletBinding()]
param(
    [ValidateSet('low', 'medium', 'high', 'xhigh')]
    [string]$ReasoningEffort = 'xhigh',
    [int]$MaxParallelA = 8,
    [string[]]$PreSequentialFixBatches = @('fix01', 'fix02', 'fix03', 'fix04', 'fix05', 'fix06', 'fix07'),
    [string[]]$ParallelABatches = @(
        '70a', '71a', '72a', '73a', '74a', '75a', '76a', '77a', '78a',
        '80a', '81a', '82a', '83a', '84a', '85a', '86a', '87a', '88a', '89a',
        '90a', '91a', '92a', '93a', '94a', '95a', '96a', '97a', '98a',
        '100a', '101a', '102a', '103a', '104a', '105a', '106a', '107a', '108a', '109a',
        '110a', '111a', '112a', '113a', '114a', '115a', '116a', '117a', '118a', '119a',
        '120a', '121a', '122a', '123a', '124a', '125a', '126a', '127a', '128a',
        '98b',
        '100b', '101b', '102b', '103b', '104b', '105b', '106b', '107b', '108b', '109b',
        '110b', '111b', '112b', '113b', '114b', '115b', '116b', '117b', '118b', '119b',
        '120b', '121b', '122b', '123b', '124b', '125b', '126b', '127b', '128b'
    ),
    [string[]]$SequentialTailBatches = @(
        '60b', '61b', '62b', '63a', '63b', '64b', '65b', '66b', '67b', '68b', '69b',
        '70b', '71b', '72b', '73b', '74b', '75b', '76b', '77b', '78b', '79a', '79b',
        '80b', '81b', '82b', '83b', '84b', '85b', '86b', '87b', '88b', '89b',
        '90b', '91b', '92b', '93b', '94b', '95b', '96b', '97b', '99a', '99b',
        'fix08', 'fix09', 'fix10', 'fix11', 'fix12',
        '129a', '129b'
    ),
    [switch]$SkipFinalBundle
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$sprintDir = Join-Path $projectRoot 'work\codex-sprint-20261210'
$invokeScript = Join-Path $projectRoot 'Tools\Invoke-CodexTerra.ps1'
$pureTestScript = Join-Path $projectRoot 'Build\Run-PureTests.ps1'
$buildScript = Join-Path $projectRoot 'Build\Build-1.7.ps1'
$bundleScript = Join-Path $projectRoot 'Tools\Export-GeminiBugfixBundle.ps1'
$summaryLog = Join-Path $sprintDir ('turbo-run-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')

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
        '-NoProfile',
        '-ExecutionPolicy', 'Bypass',
        '-File', "`"$invokeScript`"",
        '-Sandbox', 'workspace-write',
        '-ReasoningEffort', $effort,
        '-PromptFile', "`"$promptFile`"",
        '-OutputFile', "`"$reportFile`""
    )
    $proc = Start-Process -FilePath 'powershell.exe' -ArgumentList $argList -NoNewWindow -PassThru `
        -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog
    # Cache process handle immediately so PowerShell 5.1 always preserves ExitCode after exit!
    $null = $proc.Handle
    return [pscustomobject]@{
        Tag       = $tag
        Effort    = $effort
        Proc      = $proc
        StartTime = (Get-Date)
        StdoutLog = $stdoutLog
        StderrLog = $stderrLog
        RawLog    = (Join-Path $sprintDir ("$tag-console.log"))
    }
}

function Finish-CodexProc($job) {
    $job.Proc.WaitForExit()
    $exitCode = $job.Proc.ExitCode
    $elapsed = [int]((Get-Date) - $job.StartTime).TotalSeconds
    $rawText = ''
    if (Test-Path -LiteralPath $job.StdoutLog) { $rawText += (Get-Content -LiteralPath $job.StdoutLog -Raw -ErrorAction SilentlyContinue) }
    if (Test-Path -LiteralPath $job.StderrLog) { $rawText += "`n" + (Get-Content -LiteralPath $job.StderrLog -Raw -ErrorAction SilentlyContinue) }
    Set-Content -LiteralPath $job.RawLog -Value $rawText -Encoding UTF8
    $hitLimit = ($exitCode -ne 0 -and $rawText -match '(?i)(usage limit|rate limit|quota exceeded|too many requests|429|5-hour|weekly limit|limit reached)')
    $badEffort = ($exitCode -ne 0 -and $rawText -match '(?i)(invalid.*reasoning|unsupported.*xhigh|ValidateSet|model_reasoning_effort)')
    return [pscustomobject]@{
        Tag       = $job.Tag
        ExitCode  = $exitCode
        Elapsed   = $elapsed
        HitLimit  = $hitLimit
        BadEffort = $badEffort
    }
}

$activeEffort = $ReasoningEffort
Write-Log "=== TURBO Codex Runner v3 HYPER Started (Effort=$activeEffort, MaxParallel=$MaxParallelA) ==="

$completed = @()
$limitReached = $false

# Phase 0: Sequential Priority Bugfixes (Web Gemini P0/P1/P2 — zero edit races!)
if ($PreSequentialFixBatches.Count -gt 0) {
    Write-Log "--- Phase 0: Priority Web-Gemini Bugfix Batches ($($PreSequentialFixBatches -join ', ')) ---"
    foreach ($b in $PreSequentialFixBatches) {
        $reportPath = Join-Path $sprintDir ("$b-report.md")
        if (Test-ReportComplete $reportPath) {
            Write-Log "SKIP already-reported fix batch: $b"
            continue
        }
        if (-not (Test-Path -LiteralPath (Join-Path $sprintDir ("prompt-$b.txt")))) { continue }
        Write-Log "LAUNCH [Bugfix] Batch $b ($activeEffort)..."
        $job = Start-CodexProc $b $activeEffort
        $res = Finish-CodexProc $job
        if ($res.BadEffort -and $activeEffort -eq 'xhigh') {
            Write-Log "FALLBACK: xhigh rejected on Batch $b; retrying with 'high'..."
            $activeEffort = 'high'
            $job = Start-CodexProc $b $activeEffort
            $res = Finish-CodexProc $job
        }
        if ($res.HitLimit) {
            Write-Log "LIMIT HIT on Batch $($res.Tag) (exit=$($res.ExitCode), elapsed=$($res.Elapsed)s). Stopping cleanly."
            $limitReached = $true
            break
        } elseif ($res.ExitCode -ne 0) {
            Write-Log "WARN: Fix Batch $($res.Tag) exited $($res.ExitCode) in $($res.Elapsed)s. Continuing."
        } else {
            Write-Log "DONE [Bugfix] Batch $($res.Tag) (exit=0, elapsed=$($res.Elapsed)s)."
            $completed += $res.Tag
        }
    }
}

# Phase 1: Parallel independent batches (zero file overlap, max token throughput!)
$pendingA = [System.Collections.Generic.Queue[string]]::new()
if (-not $limitReached) {
    foreach ($b in $ParallelABatches) {
        $reportPath = Join-Path $sprintDir ("$b-report.md")
        if (Test-ReportComplete $reportPath) {
            Write-Log "SKIP already-reported batch: $b"
            continue
        }
        if (Test-Path -LiteralPath (Join-Path $sprintDir ("prompt-$b.txt"))) {
            $pendingA.Enqueue($b)
        }
    }
}

$active = [System.Collections.Generic.List[object]]::new()
Write-Log "--- Phase 1: Parallel Batches ($($pendingA.Count) queued, concurrency=$MaxParallelA, effort=$activeEffort) ---"

while (($pendingA.Count -gt 0 -and -not $limitReached) -or $active.Count -gt 0) {
    while (-not $limitReached -and $active.Count -lt $MaxParallelA -and $pendingA.Count -gt 0) {
        $nextTag = $pendingA.Dequeue()
        Write-Log "LAUNCH [Parallel] Batch $nextTag ($activeEffort)..."
        $active.Add((Start-CodexProc $nextTag $activeEffort))
    }

    Start-Sleep -Seconds 2

    for ($i = $active.Count - 1; $i -ge 0; $i--) {
        $j = $active[$i]
        if ($j.Proc.HasExited) {
            $res = Finish-CodexProc $j
            $active.RemoveAt($i)
            if ($res.BadEffort -and $activeEffort -eq 'xhigh') {
                Remove-EmptyReport $res.Tag
                Write-Log "FALLBACK: xhigh rejected by CLI on Batch $($res.Tag); switching to 'high' and re-queuing!"
                $activeEffort = 'high'
                $pendingA.Enqueue($res.Tag)
            } elseif ($res.HitLimit) {
                Remove-EmptyReport $res.Tag
                Write-Log "LIMIT HIT on Batch $($res.Tag) (exit=$($res.ExitCode), elapsed=$($res.Elapsed)s). Draining active jobs and stopping."
                $limitReached = $true
            } elseif ($res.ExitCode -ne 0) {
                Remove-EmptyReport $res.Tag
                Write-Log "WARN: Batch $($res.Tag) exited $($res.ExitCode) in $($res.Elapsed)s (continuing other parallel jobs)."
            } else {
                Write-Log "DONE [Parallel] Batch $($res.Tag) (exit=0, elapsed=$($res.Elapsed)s)."
                $completed += $res.Tag
            }
        }
    }
}

# Phase 2: Sequential capstone/shared-file batches
if (-not $limitReached) {
    Write-Log "--- Phase 2: Sequential $activeEffort Batches ---"
    foreach ($b in $SequentialTailBatches) {
        $reportPath = Join-Path $sprintDir ("$b-report.md")
        if (Test-ReportComplete $reportPath) {
            Write-Log "SKIP already-reported batch: $b"
            continue
        }
        if (-not (Test-Path -LiteralPath (Join-Path $sprintDir ("prompt-$b.txt")))) { continue }
        Write-Log "LAUNCH [Sequential] Batch $b ($activeEffort)..."
        $job = Start-CodexProc $b $activeEffort
        $res = Finish-CodexProc $job
        if ($res.BadEffort -and $activeEffort -eq 'xhigh') {
            Remove-EmptyReport $b
            Write-Log "FALLBACK: xhigh rejected on Batch $b; retrying with 'high'..."
            $activeEffort = 'high'
            $job = Start-CodexProc $b $activeEffort
            $res = Finish-CodexProc $job
        }
        if ($res.HitLimit) {
            Remove-EmptyReport $res.Tag
            Write-Log "LIMIT HIT on Batch $($res.Tag) (exit=$($res.ExitCode), elapsed=$($res.Elapsed)s). Stopping cleanly."
            $limitReached = $true
            break
        } elseif ($res.ExitCode -ne 0) {
            Remove-EmptyReport $res.Tag
            Write-Log "WARN: Batch $($res.Tag) exited $($res.ExitCode) in $($res.Elapsed)s. Continuing."
        } else {
            Write-Log "DONE [Sequential] Batch $($res.Tag) (exit=0, elapsed=$($res.Elapsed)s)."
            $completed += $res.Tag
        }
    }
}

Write-Log "=== TURBO Loop Ended (LimitReached=$limitReached, Completed=$($completed.Count): $($completed -join ', ')) ==="

Write-Log "Running final Run-PureTests.ps1 verification..."
$prevEap = $ErrorActionPreference
$ErrorActionPreference = 'Continue'
$pureOut = & powershell -NoProfile -ExecutionPolicy Bypass -File $pureTestScript 2>&1
$pureExit = $LASTEXITCODE
$summaryLine = ($pureOut | Select-String -Pattern '^(Tests:|FAIL|.*error CS)' | ForEach-Object { $_.Line }) -join ' | '
Write-Log "Final PureTests (exit=$pureExit): $summaryLine"

$finalBuildDir = Join-Path $projectRoot ('work\build-175033-turbo-final-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -WithSmokeTests -OutputDir $finalBuildDir
$buildExit = $LASTEXITCODE
$ErrorActionPreference = $prevEap
Write-Log "Final Build-1.7.ps1 exit=$buildExit (OutputDir=$finalBuildDir)"

if (-not $SkipFinalBundle) {
    Write-Log "Exporting final Web Gemini bug-hunt ZIP bundle..."
    $bundleOut = & powershell -NoProfile -ExecutionPolicy Bypass -File $bundleScript `
        -BugTitle "RimWorld 1.7.5033 Post-Turbo Bug Hunt (Completed=$($completed.Count))" `
        -Summary "Post-turbo $activeEffort snapshot after completing [$($completed -join ', ')] for Web Gemini bug discovery." `
        -IncludeTests
    Write-Log "Web Gemini ZIP export exit=$LASTEXITCODE"
    $bundleOut | ForEach-Object { Write-Log "$_" }
}

Write-Log "=== Turbo Done. Full log: $summaryLog ==="
