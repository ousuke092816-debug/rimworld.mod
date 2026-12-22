$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$output = Join-Path $root 'work\batch240a'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$exe = Join-Path $output 'stress.exe'
$inputs = @(
    'Tests\Batch240\SixtyYearFullSphereStressTests.cs',
    'Source\World\SwarmFourStageMembraneModel.cs',
    'Source\World\GenerationalLineageContinuityModel.cs',
    'Source\World\CityHospitalityAndMarketCycleModel.cs',
    'Source\Core\CampaignPresetScalingContractModel.cs',
    'Source\Colony\DelegatedCrisisLogisticsTimingModel.cs'
) | ForEach-Object { Join-Path $root $_ }
& $compiler /nologo /langversion:5 /warnaserror+ /checked+ /target:exe ("/out:" + $exe) /reference:System.Xml.dll $inputs
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$entry = [Reflection.Assembly]::LoadFrom($exe).EntryPoint
if ($null -eq $entry -or $entry.ReturnType -ne [int]) { throw 'Expected integer Main.' }
exit [int]$entry.Invoke($null, $null)
