[CmdletBinding()]
param(
    [ValidateSet('low', 'medium', 'high', 'xhigh')]
    [string]$ReasoningEffort = 'xhigh',
    [int]$MaxParallel = 8,
    [string[]]$ParallelModelBatches = @(
        '130a', '131a', '132a', '133a', '134a', '135a',
        '136a', '137a', '138a', '139a', '140a', '141a'
    ),
    [string[]]$ParallelTestAndAuditBatches = @(
        '130b', '131b', '132b', '133b', '134b', '135b',
        '136b', '137b', '138b', '139b', '140b', '141b',
        '142a', '142b', '143a', '143b'
    ),
    [string[]]$SequentialTailBatches = @(
        '144a', '144b', '145a', '145b'
    ),
    [switch]$SkipFinalBundle
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$sprintDir = Join-Path $projectRoot 'work\codex-sprint-20261214'
$invokeScript = Join-Path $projectRoot 'Tools\Invoke-CodexTerra.ps1'
$pureTestScript = Join-Path $projectRoot 'Build\Run-PureTests.ps1'
$buildScript = Join-Path $projectRoot 'Build\Build-1.7.ps1'
$bundleScript = Join-Path $projectRoot 'Tools\Export-GeminiBugfixBundle.ps1'

if (-not (Test-Path -LiteralPath (Join-Path $sprintDir 'prompt-130a.txt'))) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Build-CodexSprint20261214.ps1') -SprintDir $sprintDir
}

$summaryLog = Join-Path $sprintDir ('turbo20261214-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')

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
                    Write-Log "WARN: Batch $($res.Tag) exited $($res.ExitCode) in $($res.Elapsed)s."
                } else {
                    Write-Log "DONE [Parallel] Batch $($res.Tag) (exit=0, elapsed=$($res.Elapsed)s)."
                    $script:completed += $res.Tag
                }
            }
        }
    }
}

Write-Log "=== Inheritance Codex Sprint 2026-12-14 TURBO Started (32 Batches, Effort=$($script:activeEffort), MaxParallel=$MaxParallel) ==="
Run-ParallelWave "Wave 1: 12 New Pure C# 5 Models (130a..141a)" $ParallelModelBatches
Run-ParallelWave "Wave 2: 12 Unit Test Suites + 4 Audit Tools (130b..143b)" $ParallelTestAndAuditBatches

if (-not $script:limitReached) {
    Write-Log "--- Wave 3: Sequential Integration, Fuzz & Tier-2 Review (144a..145b) ---"
    foreach ($b in $SequentialTailBatches) {
        $rp = Join-Path $sprintDir ("$b-report.md")
        if (Test-ReportComplete $rp) { Write-Log "SKIP already-reported: $b"; continue }
        if (-not (Test-Path -LiteralPath (Join-Path $sprintDir ("prompt-$b.txt")))) { continue }
        Write-Log "LAUNCH [Sequential] Batch $b ($($script:activeEffort))..."
        $res = Finish-CodexProc (Start-CodexProc $b $script:activeEffort)
        if ($res.BadEffort -and $script:activeEffort -eq 'xhigh') {
            Remove-EmptyReport $b
            $script:activeEffort = 'high'
            $res = Finish-CodexProc (Start-CodexProc $b $script:activeEffort)
        }
        if ($res.HitLimit) {
            Remove-EmptyReport $res.Tag
            Write-Log "LIMIT HIT on $($res.Tag). Stopping cleanly."
            $script:limitReached = $true
            break
        } elseif ($res.ExitCode -ne 0) {
            Remove-EmptyReport $res.Tag
            Write-Log "WARN: Batch $($res.Tag) exited $($res.ExitCode)."
        } else {
            Write-Log "DONE [Sequential] Batch $($res.Tag) (exit=0, elapsed=$($res.Elapsed)s)."
            $script:completed += $res.Tag
        }
    }
}

Write-Log "=== Sprint 2026-12-14 Ended (LimitReached=$($script:limitReached), Completed=$($script:completed.Count): $($script:completed -join ', ')) ==="

$prevEap = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
$pureOut = & powershell -NoProfile -ExecutionPolicy Bypass -File $pureTestScript 2>&1
$pureExit = $LASTEXITCODE
$summaryLine = ($pureOut | Select-String -Pattern '^(Tests:|FAIL|.*error CS)' | ForEach-Object { $_.Line }) -join ' | '
Write-Log "Final PureTests (exit=$pureExit): $summaryLine"
$finalBuildDir = Join-Path $projectRoot ('work\build-175037-codex20261214-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -WithSmokeTests -OutputDir $finalBuildDir
Write-Log "Final Build-1.7.ps1 exit=$LASTEXITCODE"
$ErrorActionPreference = $prevEap

if (-not $SkipFinalBundle) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $bundleScript `
        -BugTitle "RimWorld 1.7.5037 Post-Codex-Sprint-20261214 (Completed=$($script:completed.Count))" `
        -Summary "Post-sprint snapshot after completing [$($script:completed -join ', ')]." -IncludeTests | Out-Null
}
Write-Log "=== Done. Full log: $summaryLog ==="
