[CmdletBinding()]
param(
    [ValidateSet('low', 'medium', 'high', 'xhigh')]
    [string]$ReasoningEffort = 'high',
    [int]$MaxParallel = 20,
    [int]$MaxTransientRetries = 2,
    [string[]]$ParallelPhase1Batches = @(
        # Pillar 1: #20..#29 Real RimWorld 1.7 UI Controllers
        '382a','383a','384a','385a','386a','387a','388a','389a','390a','391a',
        # Pillar 2: 30 Real RimWorld 1.7 In-Game Runtime Classes
        '392a','393a','394a','395a','396a','397a','398a','399a','400a','401a',
        '402a','403a','404a','405a','406a','407a','408a','409a','410a','411a',
        '412a','413a','414a','415a','416a','417a','418a','419a','420a','421a',
        # Pillar 3: 15 Direct Wave 8 Go/No-Go Gap Fixes & v2 Auditors
        '422a','423a','424a','425a','426a','427a','428a','429a','430a','431a',
        '432a','433a','434a','435a','436a',
        # Pillar 4: 15 Playable RimWorld 1.7 XML Content Expansion Packs
        '437a','438a','439a','440a','441a','442a','443a','444a','445a','446a',
        '447a','448a','449a','450a','451a'
    ),
    [string[]]$ParallelPhase2Batches = @(
        '382b','383b','384b','385b','386b','387b','388b','389b','390b','391b',
        '392b','393b','394b','395b','396b','397b','398b','399b','400b','401b',
        '402b','403b','404b','405b','406b','407b','408b','409b','410b','411b',
        '412b','413b','414b','415b','416b','417b','418b','419b','420b','421b',
        '422b','423b','424b','425b','426b','427b','428b','429b','430b','431b',
        '432b','433b','434b','435b','436b',
        '437b','438b','439b','440b','441b','442b','443b','444b','445b','446b',
        '447b','448b','449b','450b','451b'
    ),
    [string[]]$SequentialTailBatches = @(
        '452a','452b','453a','453b','454a','454b','455a','455b','456a','456b'
    ),
    [switch]$SkipFinalBundle
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$sprintDir = Join-Path $projectRoot 'work\codex-sprint-20261218-wave9'
$invokeScript = Join-Path $projectRoot 'Tools\Invoke-CodexTerra.ps1'
$pureTestScript = Join-Path $projectRoot 'Build\Run-PureTests.ps1'
$buildScript = Join-Path $projectRoot 'Build\Build-1.7.ps1'
$bundleScript = Join-Path $projectRoot 'Tools\Export-GeminiBugfixBundle.ps1'

if (-not (Test-Path -LiteralPath (Join-Path $sprintDir 'prompt-456b.txt'))) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Build-CodexSprint20261218_Wave9.ps1') -SprintDir $sprintDir
}

foreach ($sub in @('patches', 'curated-xml', 'content-xml')) {
    $subPath = Join-Path $sprintDir $sub
    if (-not (Test-Path -LiteralPath $subPath)) { New-Item -ItemType Directory -Path $subPath -Force | Out-Null }
}

$summaryLog = Join-Path $sprintDir ('pro-hyper-wave9-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')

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

Write-Log "=== CODEX PRO HYPER-TURBO WAVE 9 STARTED (150 batches, Effort=$ReasoningEffort, MaxParallel=$MaxParallel) ==="
Run-ParallelPool $ParallelPhase1Batches 'Wave9-Phase1-10UIs-30Runtimes-15Fixes-15XmlPacks'
if (-not $limitReached) { Run-ParallelPool $ParallelPhase2Batches 'Wave9-Phase2-70IndependentVerifiers' }

if (-not $limitReached) {
    Write-Log "=== Wave9-Phase3-SequentialTail (Master Verifier / 10-Model 500Y & 2000-Fuzz / Strict WarnAsError / Dashboard Wiring / Go-NoGo) ==="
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
try { & powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir (Join-Path $projectRoot 'work\build-codex-w9-final') | Out-Null; Write-Log "Build-1.7.ps1 exit=$LASTEXITCODE" } catch { Write-Log "Build-1.7.ps1 error: $_" }
try { & powershell -NoProfile -ExecutionPolicy Bypass -File $pureTestScript | Out-Null; Write-Log "Run-PureTests.ps1 exit=$LASTEXITCODE" } catch { Write-Log "Run-PureTests.ps1 error: $_" }
if (-not $SkipFinalBundle) {
    try { & powershell -NoProfile -ExecutionPolicy Bypass -File $bundleScript | Out-Null; Write-Log "Export-GeminiBugfixBundle.ps1 exit=$LASTEXITCODE" } catch { Write-Log "Export-GeminiBugfixBundle.ps1 error: $_" }
}
Write-Log "=== CODEX PRO HYPER-TURBO WAVE 9 FINISHED (completed=$completedCount, failed=$failedCount, limitReached=$limitReached) ==="
