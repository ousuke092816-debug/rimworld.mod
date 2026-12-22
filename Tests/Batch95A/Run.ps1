$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$output = Join-Path $root 'work\batch95a-tests'
New-Item -ItemType Directory -Force -Path $output | Out-Null
$exe = Join-Path $output 'Batch95ATests.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
& $compiler /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe ('/out:' + $exe) /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\Core\ModLoadOrderCompatibilityModel.cs') (Join-Path $PSScriptRoot 'Batch95ATests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Batch 95A compilation failed.' }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$exitCode = [int]$assembly.EntryPoint.Invoke($null, $null)
if ($exitCode -ne 0) { throw "Batch 95A tests failed: $exitCode" }
