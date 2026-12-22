$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$run = Join-Path $root ('work\batch240b-runs\' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run -Force | Out-Null
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$exe = Join-Path $run 'fuzz.exe'
$sources = @(
    'Tests\Batch240\Wave5AdversarialFuzzTests.cs',
    'Source\World\SwarmFourStageMembraneModel.cs',
    'Source\World\GenerationalLineageContinuityModel.cs',
    'Source\World\CityHospitalityAndMarketCycleModel.cs',
    'Source\Core\CampaignPresetScalingContractModel.cs',
    'Source\Core\SixSpeciesHairManifestModel.cs',
    'Source\Core\WorkshopReleaseMetadataContractModel.cs',
    'Source\Colony\DelegatedCrisisLogisticsTimingModel.cs'
) | ForEach-Object { Join-Path $root $_ }
& $compiler /nologo /langversion:5 /warnaserror+ /target:exe ("/out:" + $exe) /reference:System.Xml.dll $sources
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$entry = [Reflection.Assembly]::LoadFrom($exe).EntryPoint
if ($null -eq $entry -or $entry.ReturnType -ne [int]) { throw 'Expected integer Main.' }
$result = [int]$entry.Invoke($null, $null)
Write-Host ("Run artifacts: " + $run)
exit $result
