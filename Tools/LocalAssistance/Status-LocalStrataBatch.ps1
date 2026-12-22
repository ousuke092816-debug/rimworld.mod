[CmdletBinding()]
param([string]$BatchDir = "C:\Inheritance\work\local-strata-batch-20261214")
$ErrorActionPreference = "Stop"
$statusPath = Join-Path $BatchDir "status.json"
$logPath = Join-Path $BatchDir "runner.log"
if (Test-Path -LiteralPath $statusPath) {
    $st = Get-Content -LiteralPath $statusPath -Raw -Encoding UTF8 | ConvertFrom-Json
    Write-Host "=== Local Strata Batch Status ==="
    Write-Host "Batch:     $($st.BatchId)"
    Write-Host "Model:     $($st.Model)"
    Write-Host "Progress:  $($st.Completed) / $($st.TotalJobs) (Failed: $($st.Failed), Skipped: $($st.Skipped))"
    Write-Host "Updated:   $($st.UpdatedUtc)"
} else {
    Write-Host "status.json not yet written."
}
if (Test-Path -LiteralPath $logPath) {
    Write-Host "`n--- Latest 12 log lines ---"
    Get-Content -LiteralPath $logPath -Encoding UTF8 | Select-Object -Last 12
}
