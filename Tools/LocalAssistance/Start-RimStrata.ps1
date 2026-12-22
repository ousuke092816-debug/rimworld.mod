[CmdletBinding()]
param(
    [switch]$CheckOnly,
    [switch]$Stop,
    [switch]$Restart,
    [int]$TimeoutSec = 120
)
$ErrorActionPreference = 'Stop'

$configPath = Join-Path $PSScriptRoot 'StrataConfig.json'
if (-not (Test-Path -LiteralPath $configPath -PathType Leaf)) {
    throw "StrataConfig.json not found: $configPath"
}
$cfg = Get-Content -LiteralPath $configPath -Raw -Encoding UTF8 | ConvertFrom-Json

$strataCmd = Join-Path $env:LOCALAPPDATA 'Strata\terminal\current\bin\strata.cmd'
if (-not (Test-Path -LiteralPath $strataCmd -PathType Leaf)) {
    throw "Strata CLI not found at $strataCmd. Run the official Strata installer first."
}

$modelsUri = ($cfg.apiBase.TrimEnd('/')) + '/models'

function Test-StrataApi {
    try {
        $resp = Invoke-RestMethod -Uri $modelsUri -TimeoutSec 5
        return $resp
    } catch {
        return $null
    }
}

if ($Stop) {
    & $strataCmd launch --stop --preset $cfg.preset
    if ($LASTEXITCODE -ne 0) {
        & $strataCmd launch --stop
    }
    Write-Host "Stopped Strata preset: $($cfg.preset)"
    return
}

$existing = Test-StrataApi
if ($existing -and -not $Restart) {
    $ids = @($existing.data | ForEach-Object { $_.id }) -join ', '
    Write-Host "Ready: Strata ($($cfg.family)/$($cfg.modelVariant)) at $($cfg.apiBase) | models: $ids"
    return
}

if ($CheckOnly) {
    throw "Strata API is not reachable at $modelsUri"
}

$launchArgs = @(
    'launch',
    '--family', [string]$cfg.family,
    '--model', [string]$cfg.modelVariant,
    '--context', [string]$cfg.context,
    '--vision', [string]$cfg.vision,
    '--gpu', '1',
    '--tune', 'skip',
    '--access', 'local',
    '--port', [string]$cfg.port,
    '--save-preset', [string]$cfg.preset,
    '--no-tui',
    '--yes'
)
if ($Restart) { $launchArgs += '--restart' }

Write-Host "Starting Strata ($($cfg.family) / $($cfg.modelVariant)) on port $($cfg.port)..."
& $strataCmd @launchArgs
if ($LASTEXITCODE -ne 0) {
    throw "strata launch failed with exit code $LASTEXITCODE"
}

$deadline = (Get-Date).AddSeconds($TimeoutSec)
while ((Get-Date) -lt $deadline) {
    $resp = Test-StrataApi
    if ($resp) {
        $ids = @($resp.data | ForEach-Object { $_.id }) -join ', '
        Write-Host "Ready: Strata ($($cfg.family)/$($cfg.modelVariant)) at $($cfg.apiBase) | models: $ids"
        return
    }
    Start-Sleep -Seconds 2
}

throw "Strata launched but API did not become reachable within $TimeoutSec seconds: $modelsUri"
