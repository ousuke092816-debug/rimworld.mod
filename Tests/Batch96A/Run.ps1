$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$outputDir = Join-Path $root 'work\batch96a-tests'
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
$exe = Join-Path $outputDir 'Batch96ATests.exe'
& $compiler /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe "/out:$exe" /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\Core\TooltipBreakdownProjectionModel.cs') (Join-Path $PSScriptRoot 'Batch96ATests.cs')
if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $LASTEXITCODE" }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$code = [int]$assembly.EntryPoint.Invoke($null, $null)
if ($code -ne 0) { throw "Tests failed: $code" }
