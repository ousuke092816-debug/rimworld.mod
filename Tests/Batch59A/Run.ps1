$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$outDir = Join-Path $root 'work\batch59a-tests'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$exe = Join-Path $outDir 'BiomeAdaptationTests.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$names = @('GeneLibraryModel.cs', 'GeneLibraryExpansion108.cs', 'GeneLibraryExpansion180.cs', 'GeneLibraryExpansion300.cs', 'SixSpeciesProfileModel.cs', 'BiomeAndGeneAdaptationModel.cs')
$sources = @($names | ForEach-Object { Join-Path $root ('Source\Core\' + $_) }) + @((Join-Path $PSScriptRoot 'BiomeAdaptationTests.cs'))
& $compiler /nologo /warnaserror+ /langversion:5 /optimize+ /target:exe ("/out:" + $exe) /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll $sources
if ($LASTEXITCODE -ne 0) { throw 'Batch 59A test compilation failed.' }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$result = [int]$assembly.EntryPoint.Invoke($null, $null)
if ($result -ne 0) { throw 'Batch 59A tests failed.' }
