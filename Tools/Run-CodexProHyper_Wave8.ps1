[CmdletBinding()]
param(
    [ValidateSet('low', 'medium', 'high', 'xhigh')]
    [string]$ReasoningEffort = 'high',
    [int]$MaxParallel = 20,
    [int]$MaxTransientRetries = 1,
    [string[]]$ParallelPhase1Batches = @(
        '322a','323a','324a','325a','326a','327a','328a','329a','330a','331a',
        '332a','333a','334a','335a','336a','337a','338a','339a','340a','341a',
        '342a','343a','344a','345a','346a','347a','348a','349a','350a','351a',
        '352a','353a','354a','355a','356a','357a','358a','359a','360a','361a',
        '362a','363a','364a','365a','366a',
        '367a','368a','369a','370a','371a','372a','373a','374a','375a','376a','377a','378a'
    ),
    [string[]]$ParallelPhase2Batches = @(
        '322b','323b','324b','325b','326b','327b','328b','329b','330b','331b',
        '332b','333b','334b','335b','336b','337b','338b','339b','340b','341b',
        '342b','343b','344b','345b','346b','347b','348b','349b','350b','351b',
        '352b','353b','354b','355b','356b','357b','358b','359b','360b','361b',
        '362b','363b','364b','365b','366b',
        '367b','368b','369b','370b','371b','372b','373b','374b','375b','376b','377b','378b'
    ),
    [string[]]$SequentialTailBatches = @(
        '379a','379b','380a','380b','381a','381b'
    ),
    [switch]$SkipFinalBundle
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$sprintDir = Join-Path $projectRoot 'work\codex-sprint-20261218-wave8'
$invokeScript = Join-Path $projectRoot 'Tools\Invoke-CodexTerra.ps1'
$pureTestScript = Join-Path $projectRoot 'Build\Run-PureTests.ps1'
$buildScript = Join-Path $projectRoot 'Build\Build-1.7.ps1'
$bundleScript = Join-Path $projectRoot 'Tools\Export-GeminiBugfixBundle.ps1'

if (-not (Test-Path -LiteralPath (Join-Path $sprintDir 'prompt-381b.txt'))) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Build-CodexSprint20261218_Wave8.ps1') -SprintDir $sprintDir
}

foreach ($sub in @('patches', 'curated-xml')) {
    $subPath = Join-Path $sprintDir $sub
    if (-not (Test-Path -LiteralPath $subPath)) {
        New-Item -ItemType Directory -Path $subPath -Force | Out-Null
    }
}

$summaryLog = Join-Path $sprintDir ('pro-hyper-wave8-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')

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
    Write-Log "=== [PRO HYPER 20x] $phaseLabel : $($queue.Count) pending (MaxParallel=$MaxParallel, Effort=$ReasoningEffort) ==="

    $active = New-Object System.Collections.ArrayList
    while (($queue.Count -gt 0 -and -not $script:limitReached) -or $active.Count -gt 0) {
        while (-not $script:limitReached -and $queue.Count -gt 0 -and $active.Count -lt $MaxParallel) {
            $item = $queue.Dequeue()
            Write-Log "LAUNCH [$phaseLabel] Batch $($item.Tag) ($ReasoningEffort, try=$($item.Attempt)) [active=$($active.Count + 1)/$MaxParallel]"
            [void]$active.Add((Start-CodexProc $item.Tag $ReasoningEffort $item.Attempt))
            Start-Sleep -Milliseconds 100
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

Write-Log "=== CODEX PRO HYPER-TURBO WAVE 8 STARTED (120 batches, Effort=$ReasoningEffort, MaxParallel=$MaxParallel) ==="
Run-ParallelPool $ParallelPhase1Batches 'Wave8-Phase1-45ModelsAnd12Audits'
if (-not $limitReached) { Run-ParallelPool $ParallelPhase2Batches 'Wave8-Phase2-45TestsAnd12SelfTests' }

if (-not $limitReached) {
    Write-Log "=== Wave8-Phase3-SequentialTail (Master Runner / 500Y Stress & 1000-Fuzz / Go-NoGo 1.7.5041 / Final Review) ==="
    foreach ($t in $SequentialTailBatches) {
        if ($limitReached) { break }
        $rp = Join-Path $sprintDir ("$t-report.md")
        if (Test-ReportComplete $rp) { Write-Log "SKIP $t (already done)"; continue }
        Remove-EmptyReport $t
        if (-not (Test-Path -LiteralPath (Join-Path $sprintDir ("prompt-$t.txt")))) { continue }
        Write-Log "LAUNCH [Sequential] Batch $t ($ReasoningEffort)..."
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

Write-Log '--- Final Compile & Test Check ---'
try { & powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir (Join-Path $projectRoot 'work\build-codex-w8-final') | Out-Null; Write-Log "Build-1.7.ps1 exit=$LASTEXITCODE" } catch { Write-Log "Build-1.7.ps1 error: $_" }
try { & powershell -NoProfile -ExecutionPolicy Bypass -File $pureTestScript | Out-Null; Write-Log "Run-PureTests.ps1 exit=$LASTEXITCODE" } catch { Write-Log "Run-PureTests.ps1 error: $_" }
if (-not $SkipFinalBundle) {
    try { & powershell -NoProfile -ExecutionPolicy Bypass -File $bundleScript | Out-Null; Write-Log "Export-GeminiBugfixBundle.ps1 exit=$LASTEXITCODE" } catch { Write-Log "Export-GeminiBugfixBundle.ps1 error: $_" }
}
Write-Log "=== CODEX PRO HYPER-TURBO WAVE 8 FINISHED (completed=$completedCount, failed=$failedCount, limitReached=$limitReached) ==="
