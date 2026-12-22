$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$output = Join-Path $root 'work\batch77a-tests'
New-Item -ItemType Directory -Force -Path $output | Out-Null
$exe = Join-Path $output 'Batch77ATests.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$models = @('Source\World\WorldDiplomacyAndGrowthModel.cs', 'Source\World\FactionReplacementAndSwarmModel.cs', 'Source\World\ReductionSwarmFrontlineModel.cs', 'Source\World\SwarmWaveTacticalSimulatorModel.cs') | ForEach-Object { Join-Path $root $_ }
& $compiler /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe ('/out:' + $exe) /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll $models (Join-Path $PSScriptRoot 'Batch77ATests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Batch 77A compilation failed.' }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$result = [int]$assembly.EntryPoint.Invoke($null, $null)
if ($result -ne 0) { throw 'Batch 77A tests failed.' }
