$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$outDir = Join-Path $root 'work\batch97a-tests'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$exe = Join-Path $outDir 'Batch97ATests.exe'
$models = @('GeneLibraryModel.cs', 'GeneLibraryExpansion108.cs', 'GeneLibraryExpansion180.cs', 'GeneLibraryExpansion300.cs', 'CultureContentCatalogueModel.cs', 'CultureExchangeAndStartsModel.cs', 'SixSpeciesProfileModel.cs', 'DlcProgressionModel.cs', 'ReleaseDocsGeneratorModel.cs') | ForEach-Object { Join-Path $root ('Source\Core\' + $_) }
& $compiler /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe "/out:$exe" /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll $models (Join-Path $PSScriptRoot 'Batch97ATests.cs')
if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $LASTEXITCODE" }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$null = $assembly.EntryPoint.Invoke($null, $null)
