[CmdletBinding()]
param(
    [string]$Batch8Dir  = "C:\Inheritance\work\local-strata-batch8-20261217",
    [string]$Batch9Dir  = "C:\Inheritance\work\local-strata-batch9-20261217",
    [string]$Batch10Dir = "C:\Inheritance\work\local-strata-batch10-20261217",
    [int]$PollSeconds = 60
)

$ErrorActionPreference = "Stop"
$status8 = Join-Path $Batch8Dir "status.json"
$runner  = "C:\Inheritance\Tools\LocalAssistance\Run-LocalStrataBatch.ps1"

Write-Host "[$(Get-Date -Format 'HH:mm:ss')] WATCH_8_TO_9_10_START waiting for Batch 8 (600/600) completion..."
while ($true) {
    if (Test-Path -LiteralPath $status8) {
        try {
            $st = Get-Content -LiteralPath $status8 -Raw -Encoding UTF8 | ConvertFrom-Json
            if ($st.TotalJobs -gt 0 -and $st.Completed -ge $st.TotalJobs) {
                Write-Host "[$(Get-Date -Format 'HH:mm:ss')] BATCH8_COMPLETE ($($st.Completed)/$($st.TotalJobs)). Waiting 10s then launching Batch 9 -> Batch 10..."
                Start-Sleep -Seconds 10
                & powershell -NoProfile -ExecutionPolicy Bypass -File $runner -BatchDir $Batch9Dir
                if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
                Start-Sleep -Seconds 5
                & powershell -NoProfile -ExecutionPolicy Bypass -File $runner -BatchDir $Batch10Dir
                exit $LASTEXITCODE
            }
        } catch {
            # Ignore transient read during status.json update
        }
    }
    Start-Sleep -Seconds $PollSeconds
}
