[CmdletBinding()]
param(
    [string[]]$Batches = @(
        '50a', '50b', '51a', '51b', '52a', '52b', '53a', '53b', '54a', '54b',
        '55a', '55b', '56a', '56b', '57a', '57b', '58a', '58b', '59a', '59b',
        '60a', '60b', '61a', '61b', '62a', '62b', '63a', '63b', '64a', '64b'
    ),
    [ValidateSet('low', 'medium', 'high', 'xhigh')]
    [string]$ReasoningEffort = 'high',
    [switch]$WaitForExistingCodex,
    [switch]$SkipFinalBundle,
    [int]$MaxAutoFixRetries = 1
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$sprintDir = Join-Path $projectRoot 'work\codex-sprint-20261210'
$invokeScript = Join-Path $projectRoot 'Tools\Invoke-CodexTerra.ps1'
$pureTestScript = Join-Path $projectRoot 'Build\Run-PureTests.ps1'
$buildScript = Join-Path $projectRoot 'Build\Build-1.7.ps1'
$bundleScript = Join-Path $projectRoot 'Tools\Export-GeminiBugfixBundle.ps1'
$summaryLog = Join-Path $sprintDir ('queue-run-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')

function Write-Log([string]$msg) {
    $line = '[{0}] {1}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $msg
    Write-Host $line
    Add-Content -LiteralPath $summaryLog -Value $line -Encoding UTF8
}

function Invoke-CodexBatch([string]$tag, [string]$promptPath, [string]$reportPath, [string]$rawLogPath) {
    $stdoutLog = Join-Path $sprintDir ("$tag-stdout.log")
    $stderrLog = Join-Path $sprintDir ("$tag-stderr.log")
    $argList = @(
        '-NoProfile',
        '-ExecutionPolicy', 'Bypass',
        '-File', "`"$invokeScript`"",
        '-Sandbox', 'workspace-write',
        '-ReasoningEffort', $ReasoningEffort,
        '-PromptFile', "`"$promptPath`"",
        '-OutputFile', "`"$reportPath`""
    )
    $startTime = Get-Date
    $proc = Start-Process -FilePath 'powershell.exe' -ArgumentList $argList -NoNewWindow -Wait -PassThru `
        -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog
    $exitCode = $proc.ExitCode
    $elapsed = [int]((Get-Date) - $startTime).TotalSeconds

    $rawText = ''
    if (Test-Path -LiteralPath $stdoutLog) { $rawText += (Get-Content -LiteralPath $stdoutLog -Raw -ErrorAction SilentlyContinue) }
    if (Test-Path -LiteralPath $stderrLog) { $rawText += "`n" + (Get-Content -LiteralPath $stderrLog -Raw -ErrorAction SilentlyContinue) }
    Set-Content -LiteralPath $rawLogPath -Value $rawText -Encoding UTF8

    $hitLimit = ($exitCode -ne 0 -and $rawText -match '(?i)(usage limit|rate limit|quota exceeded|too many requests|429|5-hour|weekly limit|limit reached)')
    return @{ ExitCode = $exitCode; Elapsed = $elapsed; HitLimit = $hitLimit; RawText = $rawText }
}

function Run-PureTestCheck() {
    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    $pureOut = & powershell -NoProfile -ExecutionPolicy Bypass -File $pureTestScript 2>&1
    $pureExit = $LASTEXITCODE
    $ErrorActionPreference = $prevEap
    $summaryLines = @($pureOut | Select-String -Pattern '^(Tests:|FAIL|.*error CS)' | ForEach-Object { $_.Line })
    return @{ ExitCode = $pureExit; Summary = ($summaryLines -join ' | '); FullText = ($pureOut -join "`n") }
}

Write-Log "=== Inheritance Codex Unattended Queue Started (Batches: $($Batches -join ', ')) ==="

if ($WaitForExistingCodex) {
    while ($true) {
        $running = @(Get-CimInstance Win32_Process -Filter "Name = 'codex.exe'" -ErrorAction SilentlyContinue | Where-Object { $_.CommandLine -match '\bexec\b' })
        if ($running.Count -eq 0) { break }
        Write-Log "Waiting for existing codex exec process(es) ($($running.Count)) to finish..."
        Start-Sleep -Seconds 15
    }
    Write-Log "No running codex exec detected. Proceeding with queue."
}

$completed = @()
$stoppedReason = 'AllBatchesCompleted'

foreach ($b in $Batches) {
    $promptFile = Join-Path $sprintDir ("prompt-$b.txt")
    $reportFile = Join-Path $sprintDir ("$b-report.md")
    $rawLogFile = Join-Path $sprintDir ("$b-console.log")

    if (-not (Test-Path -LiteralPath $promptFile)) {
        Write-Log "SKIP: Prompt file not found: $promptFile"
        continue
    }

    Write-Log "--- Starting Batch $b ---"
    $res = Invoke-CodexBatch $b $promptFile $reportFile $rawLogFile
    if ($res.ExitCode -ne 0 -or $res.HitLimit) {
        Write-Log "STOP at Batch $b (exit=$($res.ExitCode), hitLimit=$($res.HitLimit), elapsed=$($res.Elapsed)s). See $rawLogFile"
        if ($res.HitLimit) { $stoppedReason = "CodexUsageLimitAt_$b" } else { $stoppedReason = "BatchFailedAt_$b" }
        break
    }

    Write-Log "Batch $b finished cleanly (exit=0, elapsed=$($res.Elapsed)s)."
    Write-Log "Running Run-PureTests.ps1 check after Batch $b..."
    $pt = Run-PureTestCheck
    Write-Log "PureTests after Batch $b (exit=$($pt.ExitCode)): $($pt.Summary)"

    $fixAttempt = 0
    while ($pt.ExitCode -ne 0 -and $fixAttempt -lt $MaxAutoFixRetries) {
        $fixAttempt++
        $fixTag = "${b}-autofix${fixAttempt}"
        $fixPromptPath = Join-Path $sprintDir ("prompt-$fixTag.txt")
        $fixReportPath = Join-Path $sprintDir ("$fixTag-report.md")
        $fixLogPath = Join-Path $sprintDir ("$fixTag-console.log")
        $fixPrompt = @"
Automated test-repair pass after Batch $b in C:\Inheritance (RimWorld 1.7.5033, C# 5 /langversion:5, System.Xml ONLY).
DO NOT modify any existing 39 legacy product files, Mods/, Tests/*Smoke/, or Build/Build-1.7.ps1.
Run-PureTests.ps1 failed with:
$($pt.Summary)

Inspect the failing test(s) and newly added files from Batch $b, fix the mismatch or bug minimally, then verify:
1. powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1 (0 failed)
2. powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175033-$fixTag-verify (0 warnings / 0 errors)
"@
        Set-Content -LiteralPath $fixPromptPath -Value $fixPrompt -Encoding UTF8
        Write-Log "--- Starting AutoFix $fixTag ---"
        $fixRes = Invoke-CodexBatch $fixTag $fixPromptPath $fixReportPath $fixLogPath
        if ($fixRes.ExitCode -ne 0 -or $fixRes.HitLimit) {
            Write-Log "STOP at AutoFix $fixTag (exit=$($fixRes.ExitCode), hitLimit=$($fixRes.HitLimit))."
            if ($fixRes.HitLimit) { $stoppedReason = "CodexUsageLimitAt_$fixTag" } else { $stoppedReason = "AutoFixFailedAt_$fixTag" }
            break
        }
        $pt = Run-PureTestCheck
        Write-Log "PureTests after AutoFix $fixTag (exit=$($pt.ExitCode)): $($pt.Summary)"
    }

    if ($stoppedReason -ne 'AllBatchesCompleted') { break }
    if ($pt.ExitCode -ne 0) {
        $stoppedReason = "PureTestsFailedAfter_$b"
        Write-Log "STOP: PureTests still failing after Batch $b."
        break
    }

    $completed += $b

    if (($completed.Count % 6) -eq 0 -and -not $SkipFinalBundle) {
        Write-Log "Checkpoint ($($completed.Count) batches completed): exporting intermediate Web Gemini ZIP..."
        $cpOut = & powershell -NoProfile -ExecutionPolicy Bypass -File $bundleScript `
            -BugTitle "RimWorld 1.7.5033 Checkpoint ($($completed.Count) batches: last=$b)" `
            -Summary "Automated checkpoint snapshot after completing [$($completed -join ', ')]." `
            -IncludeTests
        Write-Log "Checkpoint ZIP exit=$LASTEXITCODE"
    }
}

Write-Log "=== Queue Loop Ended: $stoppedReason (Completed: $($completed -join ', ')) ==="

Write-Log "Running final RimWorld 1.7.5033 6-target build verification..."
$finalBuildDir = Join-Path $projectRoot ('work\build-175033-queue-final-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$prevEap2 = $ErrorActionPreference
$ErrorActionPreference = 'Continue'
& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -WithSmokeTests -OutputDir $finalBuildDir
$buildExit = $LASTEXITCODE
$ErrorActionPreference = $prevEap2
Write-Log "Final Build-1.7.ps1 exit=$buildExit (OutputDir=$finalBuildDir)"

if (-not $SkipFinalBundle) {
    Write-Log "Exporting final Web Gemini bug-hunt ZIP bundle..."
    $bundleOut = & powershell -NoProfile -ExecutionPolicy Bypass -File $bundleScript `
        -BugTitle "RimWorld 1.7.5033 Post-Queue Bug Hunt ($stoppedReason)" `
        -Summary "Automated post-queue snapshot after completing batches [$($completed -join ', ')] for Web Gemini bug discovery." `
        -IncludeTests
    Write-Log "Web Gemini ZIP export exit=$LASTEXITCODE"
    $bundleOut | ForEach-Object { Write-Log "$_" }
}

Write-Log "=== Done. Full log: $summaryLog ==="
