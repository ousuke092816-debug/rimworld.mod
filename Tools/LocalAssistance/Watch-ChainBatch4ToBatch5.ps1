[CmdletBinding()]
param(
    [string]$Batch4Dir = "C:\Inheritance\work\local-strata-batch4-20261215",
    [string]$Batch5Dir = "C:\Inheritance\work\local-strata-batch5-20261215",
    [int]$PollSeconds = 60
)

$ErrorActionPreference = "Stop"
$utf8 = New-Object System.Text.UTF8Encoding($false)
$chainLog = Join-Path $Batch5Dir "chain-watcher.log"
$stop4 = Join-Path $Batch4Dir "STOP"
$stop5 = Join-Path $Batch5Dir "STOP"
$status4 = Join-Path $Batch4Dir "status.json"
$runScript = Join-Path $PSScriptRoot "Run-LocalStrataBatch.ps1"

function Log-Chain([string]$m) {
    $line = "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] $m"
    Write-Host $line
    [IO.File]::AppendAllText($chainLog, $line + "`r`n", $utf8)
}

Log-Chain "WATCHER_START waiting for Batch 4 ($Batch4Dir) to finish before starting Batch 5 ($Batch5Dir)..."

while ($true) {
    if ((Test-Path -LiteralPath $stop4) -or (Test-Path -LiteralPath $stop5)) {
        Log-Chain "STOP sentinel detected; exiting chainer cleanly without launching Batch 5."
        exit 0
    }
    if (Test-Path -LiteralPath $status4) {
        try {
            $st = Get-Content -LiteralPath $status4 -Raw -Encoding UTF8 | ConvertFrom-Json
            $total = if ($null -ne $st.TotalJobs) { [int]$st.TotalJobs } else { [int]$st.Total }
            if ([int]$st.Completed -ge $total -and $total -gt 0) {
                Log-Chain "Batch 4 COMPLETED ($($st.Completed)/$total)! Waiting 10s then launching Batch 5..."
                Start-Sleep -Seconds 10
                break
            }
        } catch {}
    }
    Start-Sleep -Seconds $PollSeconds
}

if ((Test-Path -LiteralPath $stop4) -or (Test-Path -LiteralPath $stop5)) {
    Log-Chain "STOP sentinel detected before launch; exiting cleanly."
    exit 0
}

Log-Chain "LAUNCHING Batch 5 ($Batch5Dir)..."
& powershell -NoProfile -ExecutionPolicy Bypass -File $runScript -BatchDir $Batch5Dir
Log-Chain "Batch 5 finished with exit=$LASTEXITCODE."
