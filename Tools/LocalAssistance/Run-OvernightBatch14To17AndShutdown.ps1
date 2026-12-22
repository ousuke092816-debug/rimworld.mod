$ErrorActionPreference = "Stop"

$strataCmd = Join-Path $env:LOCALAPPDATA "Strata\terminal\current\bin\strata.cmd"
$profilePath = Join-Path $env:LOCALAPPDATA "Strata\launch\rx-test.json"
$runner = "C:\Inheritance\Tools\LocalAssistance\Run-LocalStrataBatch.ps1"
$modelsUri = "http://127.0.0.1:8092/v1/models"

function Test-StrataReady {
    try {
        $r = Invoke-RestMethod -Uri $modelsUri -TimeoutSec 3
        return ($null -ne $r -and $r.data.Count -gt 0)
    } catch {
        return $false
    }
}

$serverProc = $null
try {
    if (-not (Test-StrataReady)) {
        Write-Host "[$(Get-Date -Format 'HH:mm:ss')] Starting Strata RX 9070 XT server (rx-test.json)..."
        $serverProc = Start-Process -FilePath $strataCmd -ArgumentList @("serve", "--profile", $profilePath) -PassThru -WindowStyle Hidden
        $ready = $false
        for ($i = 0; $i -lt 45; $i++) {
            if (Test-StrataReady) { $ready = $true; break }
            Start-Sleep -Seconds 2
        }
        if (-not $ready) { throw "Strata server did not become ready at $modelsUri within 90s." }
        Write-Host "[$(Get-Date -Format 'HH:mm:ss')] STRATA_READY on 127.0.0.1:8092"
    } else {
        Write-Host "[$(Get-Date -Format 'HH:mm:ss')] STRATA_ALREADY_READY on 127.0.0.1:8092"
    }

    foreach ($dir in @(
        "C:\Inheritance\work\local-strata-batch14-20261218",
        "C:\Inheritance\work\local-strata-batch15-20261218",
        "C:\Inheritance\work\local-strata-batch16-20261218",
        "C:\Inheritance\work\local-strata-batch17-20261218"
    )) {
        $name = Split-Path -Leaf $dir
        Write-Host "[$(Get-Date -Format 'HH:mm:ss')] === STARTING $name ==="
        & powershell -NoProfile -ExecutionPolicy Bypass -File $runner -BatchDir $dir
        $doneCount = (Get-ChildItem -LiteralPath (Join-Path $dir "outputs") -Filter "*.md" -ErrorAction SilentlyContinue | Where-Object { $_.Length -gt 80 }).Count
        if ($doneCount -lt 600) {
            Write-Host "[$(Get-Date -Format 'HH:mm:ss')] Retrying remaining jobs in $name ($doneCount/600)..."
            Start-Sleep -Seconds 3
            & powershell -NoProfile -ExecutionPolicy Bypass -File $runner -BatchDir $dir
        }
        $finalCount = (Get-ChildItem -LiteralPath (Join-Path $dir "outputs") -Filter "*.md" -ErrorAction SilentlyContinue | Where-Object { $_.Length -gt 80 }).Count
        Write-Host "[$(Get-Date -Format 'HH:mm:ss')] === COMPLETED $name outputs=$finalCount/600 ==="
        Start-Sleep -Seconds 3
    }
    Write-Host "[$(Get-Date -Format 'HH:mm:ss')] OVERNIGHT_BATCH_14_TO_17_ALL_DONE"
}
finally {
    Write-Host "[$(Get-Date -Format 'HH:mm:ss')] Auto-stopping Strata GPU server to free RX 9070 XT VRAM..."
    if ($null -ne $serverProc -and -not $serverProc.HasExited) {
        Stop-Process -Id $serverProc.Id -Force -ErrorAction SilentlyContinue
    }
    Get-Process | Where-Object { $_.ProcessName -match 'strata-q4-lite|strata' } | Stop-Process -Force -ErrorAction SilentlyContinue
    Write-Host "[$(Get-Date -Format 'HH:mm:ss')] STRATA_AUTO_STOPPED_CLEAN"
}
