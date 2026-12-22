$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$lines = Get-Content -LiteralPath (Join-Path $root 'Build\Run-PureTests.ps1')
$prefix = ($lines | Where-Object { $_ -match '^\$models\s*[+]?=' }) -join "`n"
Invoke-Expression $prefix
$models += 'Source\World\NationMilitaryAndReinforcementModel.cs'
$models += 'Source\World\ReductionSwarmFrontlineModel.cs'
$models += 'Source\World\MultiYearRegressionFuzzModel.cs'
$sources = @($models | ForEach-Object { Join-Path $root $_ }) + @((Join-Path $PSScriptRoot 'MultiYearRegressionFuzzTests.cs'))
$output = Join-Path $root 'work\batch64a-tests'
New-Item -ItemType Directory -Force -Path $output | Out-Null
$exe = Join-Path $output 'Batch64ATests.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
& $compiler /nologo /warnaserror+ /langversion:5 /optimize+ /target:exe ('/out:' + $exe) /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll $sources
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$result = [int]$assembly.EntryPoint.Invoke($null, $null)
if ($result -ne 0) { throw 'Tests failed.' }
