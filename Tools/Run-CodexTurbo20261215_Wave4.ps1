[CmdletBinding()]
param(
    [ValidateSet('low', 'medium', 'high', 'xhigh')]
    [string]$ReasoningEffort = 'xhigh',
    [int]$MaxParallel = 8,
    [switch]$SkipWave3Remainder,
    [string[]]$ParallelModelBatches = @(
        '202a', '203a', '204a', '205a', '206a', '207a', '208a', '209a',
        '210a', '211a', '212a', '213a', '214a', '215a', '216a', '217a'
    ),
    [string[]]$ParallelTestAndAuditBatches = @(
        '202b', '203b', '204b', '205b', '206b', '207b', '208b', '209b',
        '210b', '211b', '212b', '213b', '214b', '215b', '216b', '217b',
        '218a', '218b', '220b'
    ),
    [string[]]$SequentialTailBatches = @(
        '219a', '219b', '220a', '221a', '221b'
    ),
    [switch]$SkipFinalBundle
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$sprintDir = Join-Path $projectRoot 'work\codex-sprint-20261215-wave4'
$invokeScript = Join-Path $projectRoot 'Tools\Invoke-CodexTerra.ps1'
$pureTestScript = Join-Path $projectRoot 'Build\Run-PureTests.ps1'
$buildScript = Join-Path $projectRoot 'Build\Build-1.7.ps1'
$bundleScript = Join-Path $projectRoot 'Tools\Export-GeminiBugfixBundle.ps1'

if (-not $SkipWave3Remainder) {
    $w3Runner = Join-Path $PSScriptRoot 'Run-CodexTurbo20261215_Wave3.ps1'
    $w3Final = Join-Path $projectRoot 'work\codex-sprint-20261215-wave3\201b-report.md'
    if ((Test-Path -LiteralPath $w3Runner) -and (-not (Test-Path -LiteralPath $w3Final) -or (Get-Item -LiteralPath $w3Final).Length -le 50)) {
        Write-Host "=== Finishing remaining Wave 3 batches (21/60 -> 60/60) first... ==="
        & powershell -NoProfile -ExecutionPolicy Bypass -File $w3Runner -ReasoningEffort $ReasoningEffort -MaxParallel $MaxParallel -SkipWave2Remainder -SkipFinalBundle
    }
}

if (-not (Test-Path -LiteralPath (Join-Path $sprintDir 'prompt-221b.txt'))) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Build-CodexSprint20261215_Wave4.ps1') -SprintDir $sprintDir
}

$summaryLog = Join-Path $sprintDir ('turbo-wave4-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')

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
    $proc = Start-Process -FilePath 'powershell.exe' -ArgumentList $argList -NoNewWindow -PassThru `
        -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog
    $null = $proc.Handle
    return [pscustomobject]@{
        Tag = $tag; Effort = $effort; Proc = $proc; StartTime = (Get-Date);
        StdoutLog = $stdoutLog; StderrLog = $stderrLog;
        RawLog = (Join-Path $sprintDir ("$tag-console.log"))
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
    return [pscustomobject]@{ Tag = $job.Tag; ExitCode = $exitCode; Elapsed = $elapsed; HitLimit = $hitLimit; BadEffort = $badEffort }
}

$script:activeEffort = $ReasoningEffort
$script:completed = @()
$script:limitReached = $false

function Run-ParallelWave([string]$waveTitle, [string[]]$tags) {
    if ($script:limitReached) { return }
    $pending = [System.Collections.Generic.Queue[string]]::new()
    foreach ($b in $tags) {
        $rp = Join-Path $sprintDir ("$b-report.md")
        if (Test-ReportComplete $rp) { Write-Log "SKIP already-reported: $b"; continue }
        if (Test-Path -LiteralPath (Join-Path $sprintDir ("prompt-$b.txt"))) { $pending.Enqueue($b) }
    }
    $active = [System.Collections.Generic.List[object]]::new()
    Write-Log "--- $waveTitle ($($pending.Count) queued, concurrency=$MaxParallel, effort=$($script:activeEffort)) ---"
    while (($pending.Count -gt 0 -and -not $script:limitReached) -or $active.Count -gt 0) {
        while (-not $script:limitReached -and $active.Count -lt $MaxParallel -and $pending.Count -gt 0) {
            $next = $pending.Dequeue()
            Write-Log "LAUNCH [Parallel] Batch $next ($($script:activeEffort))..."
            $active.Add((Start-CodexProc $next $script:activeEffort))
        }
        Start-Sleep -Seconds 2
        for ($i = $active.Count - 1; $i -ge 0; $i--) {
            $j = $active[$i]
            if ($j.Proc.HasExited) {
                $res = Finish-CodexProc $j
                $active.RemoveAt($i)
                if ($res.BadEffort -and $script:activeEffort -eq 'xhigh') {
                    Remove-EmptyReport $res.Tag
                    Write-Log "FALLBACK: xhigh rejected on $($res.Tag); switching to 'high' and re-queuing."
                    $script:activeEffort = 'high'
                    $pending.Enqueue($res.Tag)
                } elseif ($res.HitLimit) {
                    Remove-EmptyReport $res.Tag
                    Write-Log "LIMIT HIT on $($res.Tag) (exit=$($res.ExitCode), elapsed=$($res.Elapsed)s). Draining active jobs."
                    $script:limitReached = $true
                } elseif ($res.ExitCode -ne 0) {
                    Remove-EmptyReport $res.Tag
                    Write-Log "WARN [Parallel] Batch $($res.Tag) exited $($res.ExitCode) ($($res.Elapsed)s)."
                } else {
                    $script:completed += $res.Tag
                    Write-Log "DONE [Parallel] Batch $($res.Tag) (exit=0, elapsed=$($res.Elapsed)s)."
                }
            }
        }
    }
}

function Run-SequentialWave([string]$waveTitle, [string[]]$tags) {
    if ($script:limitReached) { return }
    Write-Log "--- $waveTitle (effort=$($script:activeEffort)) ---"
    foreach ($b in $tags) {
        if ($script:limitReached) { break }
        $rp = Join-Path $sprintDir ("$b-report.md")
        if (Test-ReportComplete $rp) { Write-Log "SKIP already-reported: $b"; continue }
        if (-not (Test-Path -LiteralPath (Join-Path $sprintDir ("prompt-$b.txt")))) { continue }
        Write-Log "LAUNCH [Sequential] Batch $b ($($script:activeEffort))..."
        $j = Start-CodexProc $b $script:activeEffort
        $res = Finish-CodexProc $j
        if ($res.BadEffort -and $script:activeEffort -eq 'xhigh') {
            Remove-EmptyReport $b
            $script:activeEffort = 'high'
            Write-Log "FALLBACK: switching to 'high' and retrying $b."
            $j = Start-CodexProc $b $script:activeEffort
            $res = Finish-CodexProc $j
        }
        if ($res.HitLimit) {
            Remove-EmptyReport $b
            Write-Log "LIMIT HIT on $b (exit=$($res.ExitCode), elapsed=$($res.Elapsed)s)."
            $script:limitReached = $true
            break
        } elseif ($res.ExitCode -ne 0) {
            Remove-EmptyReport $b
            Write-Log "WARN [Sequential] Batch $b exited $($res.ExitCode) ($($res.Elapsed)s)."
        } else {
            $script:completed += $b
            Write-Log "DONE [Sequential] Batch $b (exit=0, elapsed=$($res.Elapsed)s)."
        }
    }
}

Write-Log "=== CODEX TURBO WAVE 4 START (40 batches 202a..221b, effort=$ReasoningEffort, maxParallel=$MaxParallel) ==="
Run-ParallelWave 'Phase 1: 16 Design-Doc-Core Pure C# 5 Models (202a..217a)' $ParallelModelBatches
Run-ParallelWave 'Phase 2: 16 Unit Test Suites + 3 Local/Dot Audits (202b..217b, 218a, 218b, 220b)' $ParallelTestAndAuditBatches
Run-SequentialWave 'Phase 3: Master Runner, 40Y Grand Test, 192-Case Fuzz & Final Review (219a..221b)' $SequentialTailBatches

if (-not $SkipFinalBundle) {
    Write-Log "--- Final Compile Check ---"
    $verifyDir = Join-Path $projectRoot 'work\build-codex-w4-final'
    & powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -WithSmokeTests -OutputDir $verifyDir
    Write-Log "Build-1.7.ps1 exit=$LASTEXITCODE"
    if ($LASTEXITCODE -eq 0) {
        & powershell -NoProfile -ExecutionPolicy Bypass -File $pureTestScript
        Write-Log "Run-PureTests.ps1 exit=$LASTEXITCODE"
        & powershell -NoProfile -ExecutionPolicy Bypass -File $bundleScript
        Write-Log "Export-GeminiBugfixBundle.ps1 exit=$LASTEXITCODE"
    }
}

Write-Log "=== CODEX TURBO WAVE 4 FINISHED (completed=$($script:completed.Count), limitReached=$($script:limitReached)) ==="
Write-Host ("Summary log: {0}" -f $summaryLog)
