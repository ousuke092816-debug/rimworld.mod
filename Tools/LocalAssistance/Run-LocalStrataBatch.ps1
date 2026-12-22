[CmdletBinding()]
param(
    [string]$BatchDir = "C:\Inheritance\work\local-strata-batch-20261214",
    [string]$ApiBase = "",
    [int]$MaxJobs = 0,
    [int]$MaxConsecutiveErrors = 5,
    [switch]$ForceRerun
)

$ErrorActionPreference = "Stop"
$utf8 = New-Object System.Text.UTF8Encoding($false)
$queuePath = Join-Path $BatchDir "queue.json"
if (-not (Test-Path -LiteralPath $queuePath)) { throw "Queue not found: $queuePath" }

$cfgPath = Join-Path $PSScriptRoot "StrataConfig.json"
$cfg = Get-Content -LiteralPath $cfgPath -Raw -Encoding UTF8 | ConvertFrom-Json
$apiBase = if ([string]::IsNullOrWhiteSpace($ApiBase)) { $cfg.apiBase.TrimEnd('/') } else { $ApiBase.TrimEnd('/') }

# Auto-fallback: if default Strata port is unreachable, check LM Studio 127.0.0.1:1234/v1
$modelsResp = $null
try { $modelsResp = Invoke-RestMethod -Uri "$apiBase/models" -TimeoutSec 5 } catch {}
if ($null -eq $modelsResp -and [string]::IsNullOrWhiteSpace($ApiBase)) {
    try {
        $lmResp = Invoke-RestMethod -Uri "http://127.0.0.1:1234/v1/models" -TimeoutSec 5
        $lmModels = @($lmResp.data | Where-Object { $_.id -notmatch 'embed' })
        if ($lmModels.Count -gt 0) {
            $apiBase = "http://127.0.0.1:1234/v1"
            $modelsResp = [pscustomobject]@{ data = $lmModels }
        }
    } catch {}
}
if ($null -eq $modelsResp -or $modelsResp.data.Count -eq 0) {
    throw "No local LLM active at $apiBase/models (or LM Studio 127.0.0.1:1234/v1). Please load a model in LM Studio or wait for Strata RX 9070 XT fix."
}
$modelId = [string]$modelsResp.data[0].id

$queue = Get-Content -LiteralPath $queuePath -Raw -Encoding UTF8 | ConvertFrom-Json
$statusPath = Join-Path $BatchDir "status.json"
$logPath = Join-Path $BatchDir "runner.log"
$stopFile = Join-Path $BatchDir "STOP"

function Write-Log([string]$msg) {
    $line = "[$(Get-Date -Format 'HH:mm:ss')] $msg"
    Write-Host $line
    [IO.File]::AppendAllText($logPath, $line + "`r`n", $utf8)
}

Write-Log "START batch=$($queue.BatchId) model=$modelId total=$($queue.TotalJobs)"

$doneCount = 0
$skippedCount = 0
$failedCount = 0
$consecutiveErrors = 0
$processedThisRun = 0
$results = @()

function Invoke-Utf8JsonPost([string]$url, [byte[]]$bodyBytes, [int]$timeoutMs = 600000) {
    $req = [System.Net.HttpWebRequest]::Create($url)
    $req.Method = "POST"
    $req.ContentType = "application/json; charset=utf-8"
    $req.Timeout = $timeoutMs
    $req.ReadWriteTimeout = $timeoutMs
    $req.ContentLength = $bodyBytes.Length
    $reqStream = $req.GetRequestStream()
    try { $reqStream.Write($bodyBytes, 0, $bodyBytes.Length) } finally { $reqStream.Dispose() }
    $resp = $req.GetResponse()
    try {
        $sr = New-Object System.IO.StreamReader($resp.GetResponseStream(), [System.Text.Encoding]::UTF8)
        try { return ($sr.ReadToEnd() | ConvertFrom-Json) } finally { $sr.Dispose() }
    } finally { $resp.Dispose() }
}

foreach ($job in $queue.Jobs) {
    if (Test-Path -LiteralPath $stopFile) {
        Write-Log "STOP file detected; halting gracefully."
        break
    }
    if ($MaxJobs -gt 0 -and $processedThisRun -ge $MaxJobs) {
        Write-Log "Reached MaxJobs=$MaxJobs; stopping cleanly."
        break
    }
    if (-not $ForceRerun -and (Test-Path -LiteralPath $job.OutputPath) -and ((Get-Item -LiteralPath $job.OutputPath).Length -gt 80)) {
        $skippedCount++
        $doneCount++
        continue
    }

    $refText = Get-Content -LiteralPath $job.PacketPath -Raw -Encoding UTF8
    $sysPrompt = "あなたはRimWorld 1.7 MOD『継承圏』のTier 3ローカル制作補助（Strata / Qwen4-35B-A3B）です。対象DLCはRoyalty・Ideology・Biotech・Odyssey（Anomalyは厳禁）。思考過程や前置き・挨拶は一切書かず、指示された形式（XML/JSON/Markdown）の最終成果物のみを簡潔かつ正確に出力してください。"
    $userPrompt = "JOB: $($job.Id) (MODE: $($job.Mode))`nTASK: $($job.Task)`n`nREFERENCE:`n$refText"

    $payloadObj = @{
        model                = $modelId
        messages             = @(
            @{ role = "system"; content = $sysPrompt },
            @{ role = "user";   content = $userPrompt }
        )
        temperature          = [double]$cfg.temperature
        max_tokens           = [int]$job.MaxTokens
        stream               = $false
        chat_template_kwargs = @{ enable_thinking = $false }
        enable_thinking      = $false
    }
    $bodyBytes = $utf8.GetBytes(($payloadObj | ConvertTo-Json -Depth 8))

    $sw = [Diagnostics.Stopwatch]::StartNew()
    try {
        $resp = Invoke-Utf8JsonPost "$apiBase/chat/completions" $bodyBytes 600000
        $sw.Stop()
        $choice = $resp.choices[0]
        $content = [string]$choice.message.content
        $finish = [string]$choice.finish_reason
        if ([string]::IsNullOrWhiteSpace($content)) { throw "Empty assistant response (finish=$finish)" }

        $elapsed = [math]::Round($sw.Elapsed.TotalSeconds, 2)
        $compTok = if ($resp.usage -and $resp.usage.completion_tokens) { [int]$resp.usage.completion_tokens } else { 0 }
        $tps = if ($elapsed -gt 0 -and $compTok -gt 0) { [math]::Round($compTok / $elapsed, 1) } else { 0 }

        $header = "<!-- LOCAL TIER-3 UNVERIFIED DRAFT | Job=$($job.Id) | Model=$modelId | Finish=$finish | Elapsed=${elapsed}s | Tokens=$compTok (${tps} tok/s) -->`r`n`r`n"
        [IO.File]::WriteAllText($job.OutputPath, $header + $content, $utf8)

        $doneCount++
        $processedThisRun++
        $consecutiveErrors = 0
        Write-Log "OK [$doneCount/$($queue.TotalJobs)] $($job.Id) ${elapsed}s ${compTok}tok (${tps}t/s) finish=$finish"
        $results += [pscustomobject]@{ Id=$job.Id; Status="ok"; Elapsed=$elapsed; Tokens=$compTok; Tps=$tps; Finish=$finish }
    }
    catch {
        $sw.Stop()
        $failedCount++
        $consecutiveErrors++
        $errMsg = $_.Exception.Message
        Write-Log "ERR $($job.Id): $errMsg (consecutive=$consecutiveErrors)"
        [IO.File]::WriteAllText(($job.OutputPath + ".error.txt"), $errMsg, $utf8)
        $results += [pscustomobject]@{ Id=$job.Id; Status="error"; Error=$errMsg }
        if ($consecutiveErrors -ge $MaxConsecutiveErrors) {
            Write-Log "HALT: reached MaxConsecutiveErrors=$MaxConsecutiveErrors"
            break
        }
    }

    $summary = [pscustomobject]@{
        BatchId     = $queue.BatchId
        Model       = $modelId
        UpdatedUtc  = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
        TotalJobs   = $queue.TotalJobs
        Completed   = $doneCount
        Skipped     = $skippedCount
        Failed      = $failedCount
        Recent      = @($results | Select-Object -Last 10)
    }
    [IO.File]::WriteAllText($statusPath, ($summary | ConvertTo-Json -Depth 5), $utf8)
}

Write-Log "FINISHED completed=$doneCount/$($queue.TotalJobs) skipped=$skippedCount failed=$failedCount"
Write-Output "LOCAL_STRATA_BATCH_DONE completed=$doneCount total=$($queue.TotalJobs) failed=$failedCount"
