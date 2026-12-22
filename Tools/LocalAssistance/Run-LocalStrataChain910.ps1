$ErrorActionPreference = "Stop"
$runner = "C:\Inheritance\Tools\LocalAssistance\Run-LocalStrataBatch.ps1"
foreach ($dir in @(
    "C:\Inheritance\work\local-strata-batch9-20261217",
    "C:\Inheritance\work\local-strata-batch10-20261217"
)) {
    $name = Split-Path -Leaf $dir
    Write-Host "[$(Get-Date -Format 'HH:mm:ss')] === STARTING $name ==="
    & powershell -NoProfile -ExecutionPolicy Bypass -File $runner -BatchDir $dir
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    Write-Host "[$(Get-Date -Format 'HH:mm:ss')] === COMPLETED $name ==="
    Start-Sleep -Seconds 3
}
Write-Host "[$(Get-Date -Format 'HH:mm:ss')] CHAIN_9_10_ALL_DONE"
