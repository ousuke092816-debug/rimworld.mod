$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$relativeSources = @(
    'Source\Core\CultureContentCatalogueModel.cs',
    'Source\Core\CultureExchangeAndStartsModel.cs',
    'Source\Core\GeneLibraryModel.cs',
    'Source\Core\GeneLibraryExpansion108.cs',
    'Source\Core\GeneLibraryExpansion180.cs',
    'Source\Core\GeneLibraryExpansion300.cs',
    'Source\Core\LocalizationGlossaryAndParityAuditor.cs',
    'Source\Core\RichLoreLocalizationModel.cs',
    'Tests\Batch70A\RichLoreSemanticTests.cs'
)
$outputDir = Join-Path $root 'work\batch70a-tests'
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
$exe = Join-Path $outputDir ('RichLoreSemanticTests-' + $PID + '.exe')
$arguments = @('/nologo', '/langversion:5', '/warnaserror+', '/optimize+', '/target:exe',
    ('/out:' + $exe), '/reference:System.dll', '/reference:System.Core.dll', '/reference:System.Xml.dll')
$arguments += @($relativeSources | ForEach-Object { Join-Path $root $_ })
& $compiler @arguments
if ($LASTEXITCODE -ne 0) { throw "Batch 70A test compilation failed: $LASTEXITCODE" }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$result = [int]$assembly.EntryPoint.Invoke($null, $null)
if ($result -ne 0) { throw "Batch 70A tests failed: $result" }
