[CmdletBinding()]
param(
    [string]$Batch6Dir = "C:\Inheritance\work\local-strata-batch6-20261216",
    [string]$Batch7Dir = "C:\Inheritance\work\local-strata-batch7-20261216",
    [int]$PollSeconds = 60
)

$ErrorActionPreference = "Stop"
$status6 = Join-Path $Batch6Dir "status.json"
$runner  = "C:\Inheritance\Tools\LocalAssistance\Run-LocalStrataBatch.ps1"

Write-Host "[$(Get-Date -Format 'HH:mm:ss')] WATCH_START waiting for Batch 6 completion before launching Batch 7..."
while ($true) {
    if (Test-Path -LiteralPath $status6) {
        try {
            $st = Get-Content -LiteralPath $status6 -Raw -Encoding UTF8 | ConvertFrom-Json
            if ($st.TotalJobs -gt 0 -and $st.Completed -ge $st.TotalJobs) {
                Write-Host "[$(Get-Date -Format 'HH:mm:ss')] BATCH6_COMPLETE ($($st.Completed)/$($st.TotalJobs)). Waiting 10s then launching Batch 7..."
                Start-Sleep -Seconds 10
                & powershell -NoProfile -ExecutionPolicy Bypass -File $runner -BatchDir $Batch7Dir
                exit $LASTEXITCODE
            }
        } catch {
            # Ignore transient read while status.json is being rewritten
        }
    }
    Start-Sleep -Seconds $PollSeconds
}
