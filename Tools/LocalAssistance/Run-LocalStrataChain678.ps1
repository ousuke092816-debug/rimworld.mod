[CmdletBinding()]
param(
    [string[]]$BatchDirs = @(
        "C:\Inheritance\work\local-strata-batch6-20261216",
        "C:\Inheritance\work\local-strata-batch7-20261216",
        "C:\Inheritance\work\local-strata-batch8-20261217"
    )
)

$ErrorActionPreference = "Stop"
$runner = "C:\Inheritance\Tools\LocalAssistance\Run-LocalStrataBatch.ps1"

Write-Host "[$(Get-Date -Format 'HH:mm:ss')] CHAIN_678_START batches=$($BatchDirs.Count)"
foreach ($dir in $BatchDirs) {
    $name = Split-Path -Leaf $dir
    Write-Host "[$(Get-Date -Format 'HH:mm:ss')] === STARTING $name ==="
    & powershell -NoProfile -ExecutionPolicy Bypass -File $runner -BatchDir $dir
    if ($LASTEXITCODE -ne 0) {
        Write-Host "[$(Get-Date -Format 'HH:mm:ss')] BATCH_ERROR $name exit=$LASTEXITCODE"
        exit $LASTEXITCODE
    }
    Write-Host "[$(Get-Date -Format 'HH:mm:ss')] === COMPLETED $name ==="
    Start-Sleep -Seconds 3
}
Write-Host "[$(Get-Date -Format 'HH:mm:ss')] CHAIN_678_ALL_DONE"
