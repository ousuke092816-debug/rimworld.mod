[CmdletBinding()]
param(
    [ValidateSet('low', 'medium', 'high', 'xhigh')]
    [string]$ReasoningEffort = 'xhigh',
    [int]$MaxParallel = 8,
    [string[]]$ParallelModelBatches = @(
        '146a', '147a', '148a', '149a', '150a', '151a', '152a', '153a',
        '154a', '155a', '156a', '157a', '158a', '159a', '160a', '161a',
        '166a', '167a', '168a'
    ),
    [string[]]$ParallelTestAndAuditBatches = @(
        '146b', '147b', '148b', '149b', '150b', '151b', '152b', '153b',
        '154b', '155b', '156b', '157b', '158b', '159b', '160b', '161b',
        '166b', '167b', '168b', '162b', '163a', '163b', '169a', '169b',
        '170a', '170b'
    ),
    [string[]]$SequentialTailBatches = @(
        '162a', '164a', '164b', '171a', '171b'
    ),
    [switch]$SkipFinalBundle
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$sprintDir = Join-Path $projectRoot 'work\codex-sprint-20261214-wave2'
$invokeScript = Join-Path $projectRoot 'Tools\Invoke-CodexTerra.ps1'
$pureTestScript = Join-Path $projectRoot 'Build\Run-PureTests.ps1'
$buildScript = Join-Path $projectRoot 'Build\Build-1.7.ps1'
$bundleScript = Join-Path $projectRoot 'Tools\Export-GeminiBugfixBundle.ps1'

if (-not (Test-Path -LiteralPath (Join-Path $sprintDir 'prompt-171b.txt'))) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Build-CodexSprint20261214_Wave2.ps1') -SprintDir $sprintDir
}

$summaryLog = Join-Path $sprintDir ('turbo-wave2-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')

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

Write-Log "=== CODEX TURBO WAVE 2 MEGA-PACK START (50 batches 146a..171b, effort=$ReasoningEffort, maxParallel=$MaxParallel) ==="
Run-ParallelWave 'Phase 1: 19 Pure C# 5 Domain & QA Models (146a..161a, 166a..168a)' $ParallelModelBatches
Run-ParallelWave 'Phase 2: 19 Unit Test Suites + 7 Deep Audits & Verifiers (146b..161b, 166b..168b, 162b..163b, 169a..170b)' $ParallelTestAndAuditBatches
Run-SequentialWave 'Phase 3: Master Runner, 20Y Stress, 190-Case Fuzz & Final Review (162a, 164a..164b, 171a..171b)' $SequentialTailBatches

if (-not $SkipFinalBundle) {
    Write-Log "--- Final Compile Check ---"
    $verifyDir = Join-Path $projectRoot 'work\build-codex-w2-final'
    & powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -WithSmokeTests -OutputDir $verifyDir
    Write-Log "Build-1.7.ps1 exit=$LASTEXITCODE"
    if ($LASTEXITCODE -eq 0) {
        & powershell -NoProfile -ExecutionPolicy Bypass -File $pureTestScript
        Write-Log "Run-PureTests.ps1 exit=$LASTEXITCODE"
        & powershell -NoProfile -ExecutionPolicy Bypass -File $bundleScript
        Write-Log "Export-GeminiBugfixBundle.ps1 exit=$LASTEXITCODE"
    }
}

Write-Log "=== CODEX TURBO WAVE 2 FINISHED (completed=$($script:completed.Count), limitReached=$($script:limitReached)) ==="
Write-Host ("Summary log: {0}" -f $summaryLog)
